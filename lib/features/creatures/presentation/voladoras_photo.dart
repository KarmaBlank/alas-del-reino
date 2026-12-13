import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/domain/flight_input.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import '../domain/companion.dart';
import '../domain/creature_family.dart';
import '../domain/creature_genome.dart';
import 'creature_controller.dart';

/// `--foto-voladoras <carpeta> <etiqueta>` (`criaturas.md` §17.13.1): con
/// `--prueba`, en un llano, cada una de las 5 monturas aladas montada:
/// quieta de lado y con las alas abiertas en el aire. Después (si la
/// etiqueta no es `antes`), el Caballo alado despega al galope (una
/// secuencia de cuadros) y gira con A apretada (el radio medido). Cada
/// vista va a `estado.txt` (la captura la saca quien la lanzó) y lo
/// medido a `medidas.txt`. La etiqueta (antes, despues) encabeza cada
/// foto.
class VoladorasPhoto {
  VoladorasPhoto._(this.dir, this.tag);

  final String dir, tag;

  /// Carpeta y etiqueta (null: apagado). Las pone `main.dart`.
  static String? on;
  static String label = 'foto';

  /// Las 5 monturas aladas: Esfinge menor, Caballo alado, Grifo, León
  /// alado y Toro alado.
  static const numbers = [58, 68, 70, 134, 135];

  static void start() {
    final d = on;
    if (d == null) return;
    final run = VoladorasPhoto._(d, label);
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      if (!run._tick(dt.clamp(0.0, 0.1))) t.cancel();
    });
  }

  double _clock = 0, _at = 0, _wait = 0, _waitLog = 0;
  int _phase = 0, _index = 0;
  vm.Vector3? _eye, _look, _spot, _dir;
  void Function(double)? _hook;
  final List<double> _fps = [];
  vm.Vector3? _turnUp, _side;
  int _flaps = 0, _shotAt = 0;
  double _lastFlap = 0;
  double _turnLo1 = 0, _turnHi1 = 0, _turnLo2 = 0, _turnHi2 = 0;

  bool get _before => tag == 'antes';

  double _altitude(FlightWorld w, FlightState r) =>
      r.position.length - w.surfaceRadius(r.position.normalized());

  SpeciesDef get _sp => speciesByNumber(numbers[_index])!;

  String get _slug => _sp.name
      .toLowerCase()
      .replaceAll('ó', 'o')
      .replaceAll('é', 'e')
      .replaceAll('á', 'a')
      .replaceAll(' ', '_');

  String _name(String what) => '${tag}_${numbers[_index]}_${_slug}_$what';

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
    final size = CreatureGenome(_sp, 1).size;
    switch (_phase) {
      case 0:
        if (_clock < 12) return true;
        if (game.localState.mounted) return _waiting('montado en el ave');
        if (game.firstPersonAmount > 0.01) {
          game.zoom(40);
          return true;
        }
        final flat = _flatSpot(w, r.position);
        if (flat == null) return _fail('Sin llano a < 600 u.');
        _spot = flat.$1;
        _dir = flat.$2;
        _next(1);
      case 1:
        // La siguiente: a la ronda, afuera y montada.
        _stand(w, r, _spot!, _dir!);
        final party = cc.party.party;
        // Sin las aladas de antes: la ronda tiene lugar y no se confunde.
        party.removeWhere((c) => numbers.contains(c.species.number));
        if (party.length >= CompanionParty.size) party.removeLast();
        cc.party.add(Companion(genome: CreatureGenome(_sp, 1), name: _sp.name));
        cc.debugSummon(party.indexWhere((c) => c.species.number == _sp.number));
        _next(2);
      case 2:
        if (t < 3) return true;
        cc.debugMount();
        if (!cc.riding) {
          if (t > 8) return _fail('No se pudo montar ${_sp.name}.');
          return true;
        }
        if (cc.debugCompanion?.genome.species.number != _sp.number) {
          return _fail('Salió otra en vez de ${_sp.name}.');
        }
        _next(3);
      case 3:
        // Quieta, de lado: las alas plegadas.
        final up = r.position.normalized();
        final f = (_dir! - up * _dir!.dot(up))..normalize();
        final side = up.cross(f)..normalize();
        final d = 2.2 + 2.6 * size;
        _eye = r.position + side * d - f * (0.3 * d) + up * (0.35 * d);
        _look = r.position - up * (0.35 * size);
        if (t > 2.5) _shot(_name('quieta'));
        if (t < 3.5) return true;
        // Al aire a 25 u, avanzando: las alas abiertas. Antes caía
        // planeando; ahora vuela sin teclas, planeando.
        r
          ..position = r.position + up * 25
          ..mode = _before ? MotionMode.falling : MotionMode.airborne
          ..hop = _before
          ..climb = 0
          ..speed = 10;
        _next(4);
      case 4:
        final up = r.position.normalized();
        final f = (r.forward - up * r.forward.dot(up))..normalize();
        final side = up.cross(f)..normalize();
        final d = 2.5 + 3.2 * size;
        // De frente y algo arriba: se ve la envergadura entera.
        _eye = r.position + f * (0.9 * d) + side * (0.45 * d) + up * (0.45 * d);
        _look = r.position - up * (0.3 * size);
        if (t > 2.2) _shot(_name('alas_abiertas'));
        if (t < 3 || (!r.isGrounded && t < 14)) return true;
        _log('${_sp.name}: ${t.toStringAsFixed(1)} s en el aire.');
        // De vuelta al suelo montada: se posa antes de guardarla (si no,
        // la que sigue no sale mientras esta vuela).
        _stand(w, r, _spot!, _dir!);
        _eye = null;
        _next(5);
      case 5:
        // Montada, V cambia de montura: primero se baja (E) y después se
        // guarda.
        if (t < 2) return true;
        if (cc.riding) {
          cc.tryMount();
          return true;
        }
        if (t < 2.6) return true;
        cc.toggleCompanion();
        _index++;
        if (_index >= numbers.length) {
          if (_before) {
            _next(9);
          } else {
            _index = numbers.indexOf(68);
            _next(10);
          }
        } else {
          _next(6);
        }
      case 6:
        if (t < 2.5) return true;
        _next(1);
      case 10:
        if (t < 2) return true;
        _stand(w, r, _spot!, _dir!);
        final party = cc.party.party;
        // Sin las aladas de antes: la ronda tiene lugar y no se confunde.
        party.removeWhere((c) => numbers.contains(c.species.number));
        if (party.length >= CompanionParty.size) party.removeLast();
        cc.party.add(Companion(genome: CreatureGenome(_sp, 1), name: _sp.name));
        cc.debugSummon(party.indexWhere((c) => c.species.number == _sp.number));
        _next(11);
      case 11:
        if (t < 3) return true;
        cc.debugMount();
        if (!cc.riding) {
          if (t > 8) return _fail('No se pudo montar ${_sp.name}.');
          return true;
        }
        // Cámara fija de lado: se ve el galope, los aletazos y la subida.
        final up = r.position.normalized();
        final f = (_dir! - up * _dir!.dot(up))..normalize();
        final side = up.cross(f)..normalize();
        _side = side;
        _eye = r.position + side * 14 + up * 2;
        _look = r.position + up * 3;
        game
          ..debugWalk = f
          ..debugBoost = true;
        _next(12);
      case 12:
        // Al galope 2,5 s; después Espacio (rinde cuando el aletazo de
        // antes se apagó) con la nariz algo arriba.
        final up = r.position.normalized();
        _eye = r.position + _side! * 10 + up * 2;
        _look = r.position + up * 2;
        if (t < 2.5) return true;
        _flaps = 0;
        _lastFlap = 0;
        game.scriptInput = (_) => FlightInput(
          action: _clock - _at < 3.4 && (_clock * 8).floor().isEven,
          pitch: 0.35,
          boost: true,
        );
        _next(13);
      case 13:
        // De lado, a la par y desde el suelo: se ve cuánto sube.
        final gu = r.position.normalized();
        final g = gu * w.surfaceRadius(gu);
        _eye = g + _side! * 10 + gu * 2.5;
        _look = g + gu * 4;
        if (r.flapPower > _lastFlap + 1) _flaps++;
        _lastFlap = r.flapPower;
        const frames = [0.05, 0.45, 0.9, 1.35, 1.8, 2.4, 3.1, 3.9];
        for (var k = 0; k < frames.length; k++) {
          if (t > frames[k] && _shotAt <= k) {
            _shotAt = k + 1;
            _shot('${tag}_despegue_${k + 1}');
            _log(
              'Despegue cuadro ${k + 1} (${t.toStringAsFixed(2)} s): '
              '${_altitude(w, r).toStringAsFixed(1)} u de alto, '
              '${r.speed.toStringAsFixed(1)} u/s, ${r.mode.name}, '
              'aletazos $_flaps.',
            );
          }
        }
        if (t < 4.3) return true;
        game
          ..debugWalk = null
          ..debugBoost = false;
        // El giro: a 40 u, A apretada, la nariz apenas arriba.
        final up = r.position.normalized();
        r
          ..position = up * (w.surfaceRadius(up) + 40)
          ..mode = MotionMode.airborne
          ..climb = 0
          ..speed = 9.5;
        _turnUp = up;
        _turnLo1 = _turnLo2 = double.infinity;
        _turnHi1 = _turnHi2 = -double.infinity;
        game.scriptInput = (_) => const FlightInput(turn: 1, pitch: 0.15);
        _next(14);
      case 14:
        final up = r.position.normalized();
        final f = (r.forward - up * r.forward.dot(up))..normalize();
        final side = up.cross(f)..normalize();
        _eye = r.position - f * 7 + up * 2.5 - side * 3;
        _look = r.position + f * 2;
        if (t > 4) _shot('${tag}_giro_inclinada');
        if (t > 3) {
          final e1 = _tangent(_turnUp!), e2 = _turnUp!.cross(e1);
          final a = r.position.dot(e1), b = r.position.dot(e2);
          _turnLo1 = math.min(_turnLo1, a);
          _turnHi1 = math.max(_turnHi1, a);
          _turnLo2 = math.min(_turnLo2, b);
          _turnHi2 = math.max(_turnHi2, b);
        }
        if (t < 18) return true;
        final radius = (_turnHi1 - _turnLo1 + _turnHi2 - _turnLo2) / 4;
        _log(
          'Giro con A en el juego (${_sp.name}, '
          '${r.speed.toStringAsFixed(1)} u/s): radio '
          '${radius.toStringAsFixed(1)} u.',
        );
        // Patas en el aire (§4.3.3): recto y aleteando, de lado.
        game.scriptInput = (_) =>
            FlightInput(pitch: 0.1, action: (_clock * 1.2) % 1 < 0.1);
        _next(15);
      case 15:
        _sideCam(r.position, r.forward, 6 + 3 * size);
        if (t > 3) _shot('${tag}_patas_pesada_de_lado');
        if (t < 3.6) return true;
        game.scriptInput = null;
        _stand(w, r, _spot!, _dir!);
        _eye = null;
        _next(16);
      case 16:
        if (t < 2) return true;
        if (cc.riding) {
          cc.tryMount();
          return true;
        }
        if (t < 2.6) return true;
        cc.toggleCompanion();
        _next(17);
      case 17:
        if (t < 2) return true;
        final up = _spot!.normalized();
        game.placeForRace(up * (w.surfaceRadius(up) + 30), _dir!);
        game.scriptInput = (_) =>
            FlightInput(pitch: 0.1, action: (_clock * 2) % 1 < 0.1);
        _next(18);
      case 18:
        final b = game.localState.bird.body;
        _sideCam(b.position, b.forward, 4);
        if (t > 3) _shot('${tag}_patas_ave_de_lado');
        if (t < 3.6) return true;
        game.scriptInput = null;
        _eye = null;
        _next(9);
      case 9:
        if (t < 1) return true;
        final s = [..._fps]..sort();
        final avg = _fps.isEmpty
            ? 0
            : _fps.reduce((a, b) => a + b) / _fps.length;
        _log(
          'FPS ($tag): promedio ${avg.toStringAsFixed(1)}, '
          'el 5 % más bajo '
          '${s.isEmpty ? 0 : s[s.length ~/ 20].toStringAsFixed(1)}.',
        );
        _write('estado.txt', 'fin');
        return false;
    }
    return true;
  }

  /// Cámara de lado a [dist] u de [at], a la misma altura.
  void _sideCam(vm.Vector3 at, vm.Vector3 forward, double dist) {
    final up = at.normalized();
    final f = (forward - up * forward.dot(up))..normalize();
    final side = up.cross(f)..normalize();
    _eye = at + side * dist + up * 0.3;
    _look = at.clone();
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
      ..climb = 0
      ..mode = MotionMode.grounded
      ..inWater = false;
  }

  /// Un llano cerca de [from]: 120 u por delante sin agua y la tierra a
  /// ±1,2 u.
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
