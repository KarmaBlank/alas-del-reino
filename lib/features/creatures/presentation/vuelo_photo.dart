import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/domain/flight_input.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import '../../world/presentation/world_game.dart';
import '../domain/companion.dart';
import '../domain/creature_family.dart';
import '../domain/creature_genome.dart';
import '../domain/mount_tuning.dart';
import '../domain/planet_codex.dart';
import 'creature_controller.dart';

/// `--foto-vuelo <carpeta>` (`criaturas.md` §20.3), con `--prueba` y
/// `--codice planeta`: en un llano, monta la primera montura del planeta
/// que vuela con jinete, galopa, despega a aletazos, sube alto, va a
/// su crucero, prueba el impulso con Shift y aterriza. Cada vista va a
/// `estado.txt` (la captura la saca el script con PrintWindow) y lo medido
/// a `medidas.txt`.
class VueloPhoto {
  VueloPhoto._(this.dir);

  final String dir;

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? on;

  /// `--planeo` (§20.4): en vez de la voladora, la planeadora de la
  /// pradera junto a una corriente térmica: planea, gira en la columna y
  /// sube, cierra y abre las alas, remonta con Shift y aterriza.
  static bool glide = false;

  /// `--parte <membrane|ribSail|shortWings>`: qué planeadora (§20.4).
  static GlidePart part = GlidePart.shortWings;

  static void start() {
    final d = on;
    if (d == null) return;
    final run = VueloPhoto._(d);
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      final step = dt.clamp(0.0, 0.1);
      if (!(glide ? run._tickGlide(step) : run._tick(step))) t.cancel();
    });
  }

  double _clock = 0, _at = 0, _wait = 0, _waitLog = 0;
  int _phase = 0;
  vm.Vector3? _eye, _look, _spot, _dir;
  void Function(double dt)? _hook;
  SpeciesDef? _sp;
  CreatureGenome? _g;
  final _fps = <double>[];
  double _top = 0, _ground = 0, _maxSpeed = 0, _sum = 0, _n = 0;

  bool _tick(double dt) {
    _wait += dt;
    final cc = CreatureController.live;
    if (cc == null) return _waiting('sin controladores');
    final game = cc.game;
    if (!game.loadTimes.containsKey('shaders')) {
      return _waiting('sombreadores sin cargar');
    }
    _clock += dt;
    if (_hook == null || !identical(game.onBuildFrame, _hook)) {
      final previous = game.onBuildFrame;
      _hook = (dt) {
        previous?.call(dt);
        if (_eye != null) {
          game.followOverride(_eye, (_look! - _eye!)..normalize(), 1);
        } else {
          game.followOverride(null, null, 0);
        }
      };
      game.onBuildFrame = _hook;
    }
    final w = game.flightWorld;
    final r = game.localState.rider;
    final t = _clock - _at;
    if (_clock > 14) _fps.add(game.fps.value);
    final up = r.position.normalized();
    final alt = r.position.length - w.surfaceRadius(up);
    // Un aletazo cada 0,5 s (Espacio apretado un instante).
    final flap = (t * 2) % 1 < 0.12;
    switch (_phase) {
      case 0:
        if (_clock < 12) return true;
        if (game.localState.mounted) return _waiting('montado en el ave');
        if (game.firstPersonAmount > 0.01) {
          game.zoom(40);
          return true;
        }
        final all = [
          ...PlanetCodex.active.species,
          ...PlanetCodex.active.legends.map((l) => l.species),
        ];
        final fly = all.where(MountTuning.flies).toList();
        if (fly.isEmpty) return _fail('Ninguna vuela (¿--codice planeta?).');
        _sp = fly.first;
        _g = CreatureGenome(_sp!, 3);
        final flat = _flatSpot(w, r.position);
        if (flat == null) return _fail('Sin llano a < 600 u.');
        _spot = flat.$1;
        _dir = flat.$2;
        _stand(w, r, _spot!, _dir!);
        final party = cc.party.party;
        if (party.length >= CompanionParty.size) party.removeLast();
        cc.party.add(Companion(genome: _g!, name: _sp!.name));
        cc.debugSummon(party.length - 1);
        _log(
          'Monta ${_sp!.name} (#${_sp!.number}), tamaño '
          '${_g!.size.toStringAsFixed(2)}, pesada '
          '${MountTuning.heavyFlyer(_g!)}, ${_sp!.ways.label}.',
        );
        _next(1);
      case 1:
        if (t < 3) return true;
        cc.debugMount();
        if (!cc.riding) {
          if (t > 8) return _fail('No se pudo montar.');
          return true;
        }
        _next(2);
      case 2:
        // Quieta, de lado: alas plegadas.
        _side(r, 5, 1.2);
        if (t > 2) _shot('01_quieta_de_lado');
        if (t < 3) return true;
        _eye = null;
        _next(3);
      case 3:
        // Galope 3 s y despega a aletazos.
        _drive(game, r, boost: true);
        game.debugJump = t > 3 && flap;
        if (!r.isGrounded && r.mode == MotionMode.airborne) {
          _ground = t;
          _log(
            'Despegó a los ${(t - 3).toStringAsFixed(2)} s de aletear, a '
            '${r.speed.toStringAsFixed(1)} u/s.',
          );
          _next(4);
        } else if (t > 12) {
          return _fail('No despegó en 9 s de aletazos.');
        }
      case 4:
        game
          ..debugJump = false
          ..debugWalk = null
          ..debugBoost = false
          ..debugAir = FlightInput(action: flap, pitch: 0.35);
        if (t > 0.6) _shot('02_despega');
        if (t > 1.2) {
          _side(r, 6, 0.5);
          _shot('03_despega_de_lado');
        }
        if (t > 2.4) _eye = null;
        _top = math.max(_top, alt);
        if (t > 8) _shot('04_sube');
        if (t < 45) return true;
        _log(
          'Sube aleteando 45 s: llega a ${_top.toStringAsFixed(1)} u sobre '
          'el suelo (techo: ${MountTuning.flyCeiling?.round() ?? 'ninguno'}).',
        );
        _shot('05_arriba');
        _next(5);
      case 5:
        // Sin teclas: a su crucero.
        game.debugAir = const FlightInput();
        if (t > 8) {
          _sum += r.speed;
          _n++;
        }
        if (t > 9) _shot('06_crucero');
        if (t < 14) return true;
        _log(
          'Crucero: ${(_sum / math.max(1, _n)).toStringAsFixed(2)} u/s '
          '(spec ${MountTuning.forGenome(_g!)!.cruiseSpeed}).',
        );
        _next(6);
      case 6:
        game.debugAir = FlightInput(action: flap && alt < 40, boost: true);
        _maxSpeed = math.max(_maxSpeed, r.speed);
        if (t > 6) _shot('07_impulso');
        if (t < 15) return true;
        _log(
          'Impulso 15 s con Shift: tope ${_maxSpeed.toStringAsFixed(1)} '
          'u/s (spec ${MountTuning.forGenome(_g!)!.maxSpeed.toStringAsFixed(1)}).',
        );
        _next(7);
      case 7:
        // Pica y aterriza.
        game.debugAir = const FlightInput(pitch: -0.6);
        if (r.isGrounded) {
          _log(
            'Aterrizó en ${t.toStringAsFixed(1)} s, corriendo a '
            '${r.speed.toStringAsFixed(1)} u/s.',
          );
          _side(r, 6, 1);
          _next(8);
        } else if (t > 60) {
          return _fail('No aterrizó en 60 s.');
        }
      case 8:
        game.debugAir = null;
        _drive(game, r, boost: false, stop: true);
        if (t > 1.5) _shot('08_aterrizo');
        if (t < 2.5) return true;
        final s = [..._fps]..sort();
        final avg = _fps.isEmpty
            ? 0
            : _fps.reduce((a, b) => a + b) / _fps.length;
        _log(
          'FPS: promedio ${avg.toStringAsFixed(1)}, el 5 % más bajo '
          '${s.isEmpty ? 0 : s[s.length ~/ 20].toStringAsFixed(1)}. '
          '(desde el despegue: ${_ground.toStringAsFixed(1)} s)',
        );
        _write('estado.txt', 'fin');
        return false;
    }
    return true;
  }

  vm.Vector3? _axis;
  double _a0 = 0, _maxSink = 0;

  bool _tickGlide(double dt) {
    _wait += dt;
    final cc = CreatureController.live;
    if (cc == null) return _waiting('sin controladores');
    final game = cc.game;
    if (!game.loadTimes.containsKey('shaders')) {
      return _waiting('sombreadores sin cargar');
    }
    _clock += dt;
    if (_hook == null || !identical(game.onBuildFrame, _hook)) {
      final previous = game.onBuildFrame;
      _hook = (dt) {
        previous?.call(dt);
        if (_eye != null) {
          game.followOverride(_eye, (_look! - _eye!)..normalize(), 1);
        } else {
          game.followOverride(null, null, 0);
        }
      };
      game.onBuildFrame = _hook;
    }
    final w = game.flightWorld;
    final r = game.localState.rider;
    final t = _clock - _at;
    if (_clock > 14) _fps.add(game.fps.value);
    final up = r.position.normalized();
    final alt =
        r.position.length -
        w.surfaceRadius(up) -
        MountTuning.saddleHeight(_g ?? CreatureGenome(_glider(), 1));
    switch (_phase) {
      case 0:
        if (_clock < 12) return true;
        if (game.localState.mounted) return _waiting('montado en el ave');
        if (game.firstPersonAmount > 0.01) {
          game.zoom(40);
          return true;
        }
        _sp = _glider();
        _g = CreatureGenome(_sp!, 3);
        // La térmica más cercana sobre tierra.
        final me = r.position.normalized();
        final th = w.thermals.thermals.toList()
          ..sort((a, b) => me.dot(b.direction).compareTo(me.dot(a.direction)));
        if (th.isEmpty) return _fail('Sin térmicas.');
        final c = th.first;
        _axis = c.direction.clone();
        final tan = _tangent(_axis!);
        final ground = _axis! * w.surfaceRadius(_axis!) + tan * 16;
        _dir = (-tan).clone();
        _stand(w, r, ground, _dir!);
        final party = cc.party.party;
        if (party.length >= CompanionParty.size) party.removeLast();
        cc.party.add(Companion(genome: _g!, name: _sp!.name));
        cc.debugSummon(party.length - 1);
        _log(
          'Monta ${_sp!.name} (#${_sp!.number}), tamaño '
          '${_g!.size.toStringAsFixed(2)}, ${_sp!.glidePart.name}, '
          '${_sp!.ways.label}. Térmica: radio ${c.radius.toStringAsFixed(1)}, '
          'empuje ${c.strength.toStringAsFixed(1)}, alto '
          '${c.height.toStringAsFixed(0)} u, a '
          '${(me.angleTo(c.direction) * w.seaRadius).toStringAsFixed(0)} u.',
        );
        _next(1);
      case 1:
        if (t < 3) return true;
        cc.debugMount();
        if (!cc.riding) {
          if (t > 8) return _fail('No se pudo montar.');
          return true;
        }
        _next(2);
      case 2:
        _side(r, 5, 1.2);
        if (t > 2) _shot('p01_quieta_de_lado');
        if (t < 3) return true;
        // A 25 u, 16 u afuera de la columna, mirando hacia ella.
        r
          ..position = up * (r.position.length + 25)
          ..mode = MotionMode.falling
          ..hop = false
          ..climb = 0
          ..speed = MountTuning.glideSpeed(_g!);
        _a0 = 25;
        _next(3);
      case 3:
        game.debugAir = const FlightInput();
        if (t > 1.5) _maxSink = math.max(_maxSink, -r.climb);
        if (t > 1.2) {
          _side(r, 5, 0.6);
          _shot('p02_planea_de_lado');
        }
        if (t > 2.4) _eye = null;
        if (t > 3) _shot('p03_planea');
        final d = _flatDist(r.position, _axis!);
        if (d > 2.5 && t < 8) return true;
        _log(
          'Planeando hacia la columna: baja a lo más '
          '${_maxSink.toStringAsFixed(2)} u/s a '
          '${r.speed.toStringAsFixed(1)} u/s.',
        );
        _a0 = alt;
        _next(4);
      case 4:
        // Gira en la columna (A apretada, como el jugador).
        game.debugAir = const FlightInput(turn: 1);
        if (t > 10) _shot('p04_gira_en_la_termica');
        if (t > 11) {
          _behind(r, 9, 6);
          _shot('p05_termica_desde_atras');
        }
        if (t > 12) _eye = null;
        if (t < 30) return true;
        _log(
          '30 s girando en la térmica: de ${_a0.toStringAsFixed(1)} a '
          '${alt.toStringAsFixed(1)} u sobre el suelo.',
        );
        _next(5);
      case 5:
        // Espacio cierra las alas; 1,5 s después, otra vez las abre.
        game.debugAir = FlightInput(action: t < 0.1 || (t > 1.5 && t < 1.6));
        if (t > 0.8 && t < 1.4) {
          _maxSink = math.max(_maxSink, -r.climb);
          _shot('p06_alas_cerradas');
        }
        if (t < 4) return true;
        _log(
          'Con Espacio cierra las alas (cae a ${_maxSink.toStringAsFixed(1)} '
          'u/s) y las vuelve a abrir: ahora ${(-r.climb).toStringAsFixed(2)} '
          'u/s, cerradas ${r.wingsShut}.',
        );
        _a0 = alt;
        _next(6);
      case 6:
        game.debugAir = const FlightInput(boost: true);
        if (t > 2) _shot('p07_remonta');
        if (t < 4) return true;
        _log(
          'Remonta 4 s con Shift: ${(alt - _a0).toStringAsFixed(1)} u '
          '(estamina ${game.mountStamina.value.toStringAsFixed(0)}).',
        );
        _next(7);
      case 7:
        game.debugAir = const FlightInput(pitch: -1);
        if (t > 2) _shot('p08_pica');
        if (r.isGrounded) {
          _log(
            'Aterrizó picando en ${t.toStringAsFixed(1)} s, a '
            '${r.speed.toStringAsFixed(1)} u/s, golpe ${r.impact.toStringAsFixed(1)}.',
          );
          _side(r, 6, 1);
          _next(8);
        } else if (t > 60) {
          return _fail('No aterrizó en 60 s.');
        }
      case 8:
        game.debugAir = null;
        if (t > 1.5) _shot('p09_aterrizo');
        if (t < 2.5) return true;
        final s = [..._fps]..sort();
        final avg = _fps.isEmpty
            ? 0
            : _fps.reduce((a, b) => a + b) / _fps.length;
        _log(
          'FPS: promedio ${avg.toStringAsFixed(1)}, el 5 % más bajo '
          '${s.isEmpty ? 0 : s[s.length ~/ 20].toStringAsFixed(1)}.',
        );
        _write('estado.txt', 'fin');
        return false;
    }
    return true;
  }

  /// La planeadora con la parte de [part] (alas cortas: la de la pradera,
  /// que siempre hay).
  SpeciesDef _glider() {
    final all = PlanetCodex.active.species;
    return all.firstWhere(
      (s) =>
          s.airStyle == AirStyle.glide &&
          s.glidePart == part &&
          (part != GlidePart.shortWings || s.habitats.contains(Habitat.meadow)),
      orElse: () => all.firstWhere(
        (s) => s.airStyle == AirStyle.glide && s.glidePart == part,
        orElse: () => all.firstWhere((s) => s.airStyle == AirStyle.glide),
      ),
    );
  }

  static double _flatDist(vm.Vector3 p, vm.Vector3 axis) =>
      p.normalized().angleTo(axis) * p.length;

  void _behind(FlightState r, double back, double high) {
    final up = r.position.normalized();
    final f = (r.forward - up * r.forward.dot(up))..normalize();
    _eye = r.position - f * back + up * high;
    _look = r.position;
  }

  void _side(FlightState r, double out, double high) {
    final up = r.position.normalized();
    final f = (r.forward - up * r.forward.dot(up))..normalize();
    final side = up.cross(f)..normalize();
    _eye = r.position + side * out - f * 1.5 + up * high;
    _look = r.position - up * 0.3;
  }

  void _drive(
    WorldGame game,
    FlightState r, {
    required bool boost,
    bool stop = false,
  }) {
    final up = r.position.normalized();
    final f = _dir! - up * _dir!.dot(up);
    game
      ..debugBoost = boost && !stop
      ..debugWalk = stop ? null : f.normalized();
  }

  void _next(int phase) {
    _phase = phase;
    _at = _clock;
  }

  void _stand(FlightWorld w, FlightState r, vm.Vector3 at, vm.Vector3 dir) {
    final up = at.normalized();
    final f = dir - up * dir.dot(up);
    r
      ..position = up * (w.surfaceRadius(up) + 0.3)
      ..forward = f.normalized()
      ..speed = 0
      ..mode = MotionMode.grounded
      ..inWater = false;
  }

  /// Un llano cerca de [from]: 120 u por delante sin agua y la tierra a
  /// ±1,2 u (para galopar y despegar).
  (vm.Vector3, vm.Vector3)? _flatSpot(FlightWorld w, vm.Vector3 from) {
    final up0 = from.normalized();
    final t0 = _tangent(up0), b0 = up0.cross(t0)..normalize();
    for (var rad = 0.0; rad < 600; rad += 8) {
      final n = math.max(1, (2 * math.pi * rad / 8).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = from + t0 * (rad * math.cos(a)) + b0 * (rad * math.sin(a));
        final up = p.normalized();
        if (w.isWater(up)) continue;
        final h0 = w.surfaceRadius(up);
        final t = _tangent(up), b = up.cross(t)..normalize();
        for (var j = 0; j < 8; j++) {
          final c = 2 * math.pi * j / 8;
          final dir = t * math.cos(c) + b * math.sin(c);
          final side = up.cross(dir)..normalize();
          var worst = 0.0;
          for (var x = -6.0; x <= 120 && worst <= 1.2; x += 3) {
            for (final y in [-5.0, 0.0, 5.0]) {
              final q = (up * h0 + dir * x + side * y).normalized();
              worst = w.isWater(q)
                  ? 99
                  : math.max(worst, (w.surfaceRadius(q) - h0).abs());
            }
          }
          if (worst <= 1.2) return (up * h0, dir);
        }
      }
    }
    return null;
  }

  static vm.Vector3 _tangent(vm.Vector3 up) =>
      up.cross(up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0))
        ..normalize();

  bool _waiting(String why) {
    if (_wait - _waitLog >= 10) {
      _waitLog = _wait;
      _log('Esperando (${_wait.toStringAsFixed(0)} s): $why.');
    }
    return true;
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
    try {
      File('$dir${Platform.pathSeparator}$file').writeAsStringSync(
        text,
        mode: append ? FileMode.append : FileMode.write,
      );
    } on FileSystemException {
      // Sin carpeta.
    }
  }
}
