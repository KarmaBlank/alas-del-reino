import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../world/presentation/world_game.dart';
import '../domain/flight_physics.dart';
import '../domain/flight_state.dart';
import '../domain/flight_world.dart';

/// `--foto-correr <carpeta>` (`flight.md` «Momentum a pie»): con
/// `--prueba`, busca un llano abierto y corre de costado a la cámara:
/// arranca, corre, gira 90° derrapando, salta corriendo, aterriza, frena
/// y rueda (en cámara lenta × 0,15 para que se vea la bolita); luego baja
/// una loma si hay, corriendo y deslizándose con C. Cada vista se anuncia en `estado.txt` (el script de
/// afuera saca la foto) y lo medido va a `medidas.txt`.
class CorrerPhoto {
  CorrerPhoto._();

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? dir;

  static CorrerPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = CorrerPhoto._();
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      if (!run._tick(dt.clamp(0.0, 0.1))) t.cancel();
    });
  }

  static const _tuning = FlightTuning.traveler;

  double _clock = 0, _at = 0;
  int _phase = 0;
  void Function(double dt)? _hook;

  /// Hacia dónde corre (tangente) y el lado de la cámara.
  vm.Vector3? _dir, _side;
  vm.Vector3? _mark;
  double _best = 0, _peak = 0, _lowHead = 1e9, _lowPelvis = 1e9;
  double? _reached, _takeoffSpeed, _airSpeed;
  bool _jumped = false, _landed = false;
  int _step = 0;

  bool _tick(double dt) {
    final camp = CampController.live;
    if (camp == null) return true;
    final game = camp.game;
    if (!game.loadTimes.containsKey('shaders')) return true;
    _clock += dt;
    final w = game.flightWorld;
    final r = game.localState.rider;
    final up = r.position.normalized();
    if (_hook == null || !identical(game.onBuildFrame, _hook)) {
      final previous = game.onBuildFrame;
      _hook = (dt) {
        previous?.call(dt);
        final side = _side;
        if (side == null) return;
        // De costado, siguiéndolo, a la altura de la cadera.
        final me = game.localState.rider.position;
        final u = me.normalized();
        final eye = me + side * 2.4 + u * 0.35;
        game.followOverride(eye, (me + u * 0.08 - eye)..normalize(), 1);
      };
      game.onBuildFrame = _hook;
    }
    final t = _clock - _at;
    switch (_phase) {
      case 0:
        if (_clock < 12 || game.localState.mounted) return true;
        if (game.firstPersonAmount > 0.01) {
          game.zoom(40);
          return true;
        }
        final flat = _openFlat(w, r.position);
        if (flat == null) return _fail('Sin llano abierto a < 600 u.');
        final d = flat.$1.normalized();
        _dir = flat.$2;
        _side = d.cross(_dir!)..normalize();
        r.position.setFrom(d * (w.surfaceRadius(d) + _tuning.groundOffset));
        r
          ..forward = _dir!.clone()
          ..speed = 0
          ..climb = 0
          ..mode = MotionMode.grounded;
        r.drift.setZero();
        _log('Llano a ${flat.$1.distanceTo(game.cameraPosition).toStringAsFixed(0)} u '
            'del inicio.');
        _next(1);
      case 1:
        // Quieto un momento; luego arranca corriendo.
        if (t < 2) return true;
        game
          ..debugWalk = _tangentTo(up, _dir!)
          ..debugBoost = true;
        _next(2);
      case 2:
        game.debugWalk = _tangentTo(up, _dir!);
        if (t > 0.2) _shot('1_arranque');
        if (_reached == null && r.speed >= 0.9 * _tuning.runSpeed) {
          _reached = t;
          _log('Arranque: 90 % de correr (${_tuning.runSpeed} u/s) a los '
              '${t.toStringAsFixed(2)} s.');
        }
        if (t > 2) _shot('2_corriendo');
        if (t > 3) {
          _log('Corriendo: ${r.speed.toStringAsFixed(2)} u/s (sin gastar '
              'estamina).');
          _best = 0;
          _next(3);
        }
      case 3:
        // Giro de 90° hacia la cámara... no: hacia el otro lado, para que
        // el derrape se vea de costado.
        final turnTo = _tangentTo(up, -_side!);
        game.debugWalk = turnTo;
        _best = math.max(_best, r.drift.length);
        if (t > 0.18) _shot('3_giro_derrape');
        if (t > 1.2) {
          _log('Giro de 90° corriendo: derrape de hasta '
              '${_best.toStringAsFixed(2)} u/s.');
          // Vuelve a correr hacia el rumbo de antes.
          _next(4);
        }
      case 4:
        game.debugWalk = _tangentTo(up, _dir!);
        if (t > 1.6 && !_jumped) {
          _jumped = true;
          _takeoffSpeed = r.speed;
          game.debugJump = true;
          _peak = 0;
        }
        if (_jumped && !_landed) {
          if (r.isFalling) {
            game.debugJump = false;
            final above = r.position.length -
                w.surfaceRadius(up) -
                _tuning.groundOffset;
            if (above > _peak) {
              _peak = above;
            } else if (above < _peak - 0.02) {
              _shot('4_salto_en_el_aire');
            }
            _airSpeed = r.speed;
          } else if (_airSpeed != null) {
            _landed = true;
            _log('Salto corriendo: ${_takeoffSpeed!.toStringAsFixed(2)} u/s al '
                'saltar, ${_airSpeed!.toStringAsFixed(2)} u/s en el aire, '
                '${r.speed.toStringAsFixed(2)} u/s al aterrizar; alto '
                '${_peak.toStringAsFixed(2)} u.');
            _at = _clock;
          }
        }
        if (_landed) {
          _shot('5_aterrizaje');
          if (_clock - _at > 1.2) _next(5);
        }
      case 5:
        // Suelta: frena.
        if (_step == 0) {
          _step = 1;
          game.debugWalk = null;
          _mark = r.position.clone();
        }
        if (t > 0.12) _shot('6_frenada');
        if (r.speed == 0 && _mark != null) {
          _log('Frenada: se para en ${t.toStringAsFixed(2)} s y '
              '${r.position.distanceTo(_mark!).toStringAsFixed(2)} u.');
          _mark = null;
        }
        if (t > 2) {
          _step = 0;
          _next(6);
        }
      case 6:
        // Corre y rueda en cámara lenta.
        game.debugWalk = _tangentTo(up, -_dir!);
        if (t > 1.5 && _step == 0) {
          _step = 1;
          game.debugTimeScale = 0.15;
          game.dodge();
        }
        if (_step == 1) {
          final k = 1 - r.dodge / _tuning.dodgeTime;
          if (r.dodge > 0) {
            _measureBall(game, w);
            if (k > 0.2) _shot('7_rodada_25');
            if (k > 0.45) _shot('8_rodada_50');
            if (k > 0.7) _shot('9_rodada_75');
          } else if (k >= 1 && t > 2) {
            game.debugTimeScale = 1;
            _log('Rodada (× 0,15): coronilla a ${_lowHead.toStringAsFixed(3)} u '
                'del suelo como mucho abajo, pelvis a '
                '${_lowPelvis.toStringAsFixed(3)} u.');
            _step = 0;
            _next(7);
          }
        }
      case 7:
        game.debugWalk = null;
        if (t < 1) return true;
        final hill = _slope(w, r.position);
        if (hill == null) {
          _log('Sin loma (pendiente ≥ 0,3) a < 400 u: sin vista de bajada.');
          return _end(game);
        }
        final d = hill.$1.normalized();
        _dir = hill.$2;
        _side = d.cross(_dir!)..normalize();
        r.position.setFrom(d * (w.surfaceRadius(d) + _tuning.groundOffset));
        r
          ..forward = _dir!.clone()
          ..speed = 0
          ..mode = MotionMode.grounded;
        r.drift.setZero();
        _best = 0;
        _next(8);
      case 8:
        if (t < 1.5) return true;
        game
          ..debugWalk = _tangentTo(up, _dir!)
          ..debugBoost = true;
        _best = math.max(_best, r.speed);
        if (t > 3.2) _shot('10_bajando_loma');
        if (t > 4) {
          _log('Bajando la loma: hasta ${_best.toStringAsFixed(2)} u/s '
              '(correr en llano: ${_tuning.runSpeed}).');
          _best = 0;
          _next(9);
        }
      case 9:
        // Sigue bajando, ahora deslizándose con C.
        game
          ..debugWalk = _tangentTo(up, _dir!)
          ..crouchHeld = true;
        _best = math.max(_best, r.speed);
        if (t > 0.7) _shot('11_deslizando');
        if (t > 2.5 || (t > 0.5 && !r.sliding)) {
          _log('Deslizando loma abajo: ${r.sliding ? 'sigue' : 'se levantó'}'
              ', hasta ${_best.toStringAsFixed(2)} u/s.');
          game.crouchHeld = false;
          return _end(game);
        }
    }
    return true;
  }

  void _next(int phase) {
    _phase = phase;
    _at = _clock;
  }

  bool _end(WorldGame game) {
    game
      ..debugWalk = null
      ..debugBoost = false
      ..debugJump = false
      ..debugTimeScale = 1;
    _side = null;
    game.followOverride(null, null, 0);
    _write('estado.txt', 'fin');
    _log('Fin.');
    return false;
  }

  /// Lo más bajo de la coronilla y la pelvis sobre el suelo al rodar.
  void _measureBall(WorldGame game, FlightWorld w) {
    final head = game.traveler.head.globalTransform
        .transformed3(vm.Vector3(0, 0.062, 0));
    final pelvis =
        game.traveler.torso.globalTransform.transformed3(vm.Vector3.zero());
    double above(vm.Vector3 p) => p.length - w.surfaceRadius(p.normalized());
    _lowHead = math.min(_lowHead, above(head));
    _lowPelvis = math.min(_lowPelvis, above(pelvis));
  }

  static vm.Vector3 _tangentTo(vm.Vector3 up, vm.Vector3 v) =>
      (v - up * v.dot(up))..normalize();

  static vm.Vector3 _tangent(vm.Vector3 up) =>
      up.cross(up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0))
        ..normalize();

  /// Un punto de tierra con 14 u parejas (± 0,5) y sin obstáculos en una
  /// cruz de 8 u, y el rumbo para correr.
  (vm.Vector3, vm.Vector3)? _openFlat(FlightWorld w, vm.Vector3 from) {
    final up = from.normalized();
    final t = _tangent(up), b = up.cross(t)..normalize();
    for (var r = 0.0; r < 600; r += 10) {
      final n = math.max(1, (2 * math.pi * r / 10).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = (from + t * (r * math.cos(a)) + b * (r * math.sin(a)))
            .normalized();
        if (w.isWater(p)) continue;
        final h = w.surfaceRadius(p);
        final pt = p * h;
        var ok = true;
        for (final o in [t, -t, b, -b]) {
          for (var s = 2.0; s <= 14 && ok; s += 2) {
            final q = (pt + o * s).normalized();
            if (w.isWater(q) || (w.surfaceRadius(q) - h).abs() > 0.5) {
              ok = false;
            }
            if (s <= 8 &&
                w.obstaclePush(q * (w.surfaceRadius(q) + 0.12), 0.4) != null) {
              ok = false;
            }
          }
        }
        if (ok) return (pt, t.clone());
      }
    }
    return null;
  }

  /// Un punto en lo alto de una loma que baja ≥ 0,3 por u durante 8 u
  /// (sin agua ni obstáculos), y el rumbo de bajada.
  (vm.Vector3, vm.Vector3)? _slope(FlightWorld w, vm.Vector3 from) {
    final up = from.normalized();
    final t = _tangent(up), b = up.cross(t)..normalize();
    for (var r = 0.0; r < 400; r += 8) {
      final n = math.max(1, (2 * math.pi * r / 8).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = (from + t * (r * math.cos(a)) + b * (r * math.sin(a)))
            .normalized();
        if (w.isWater(p)) continue;
        final pt = p * w.surfaceRadius(p);
        for (var j = 0; j < 8; j++) {
          final ang = j * math.pi / 4;
          final o = t * math.cos(ang) + b * math.sin(ang);
          var ok = true;
          var last = w.surfaceRadius(p);
          for (var s = 1.0; s <= 8 && ok; s += 1) {
            final q = (pt + o * s).normalized();
            final h = w.surfaceRadius(q);
            final drop = last - h;
            if (w.isWater(q) || drop < 0.3 || drop > 0.9) ok = false;
            if (w.obstaclePush(q * (h + 0.12), 0.4) != null) ok = false;
            last = h;
          }
          if (ok) return (pt, o);
        }
      }
    }
    return null;
  }

  bool _fail(String why) {
    _log(why);
    _write('estado.txt', 'fin');
    return false;
  }

  String? _lastShot;

  void _shot(String name) {
    if (_lastShot == name) return;
    _lastShot = name;
    _write('estado.txt', name);
  }

  void _log(String text) => _write('medidas.txt', '$text\n', append: true);

  void _write(String file, String text, {bool append = false}) {
    final d = dir;
    if (d == null) return;
    try {
      File('$d${Platform.pathSeparator}$file').writeAsStringSync(
        text,
        mode: append ? FileMode.append : FileMode.write,
      );
    } on FileSystemException {
      // Sin carpeta.
    }
  }
}
