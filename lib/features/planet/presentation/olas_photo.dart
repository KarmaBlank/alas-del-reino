import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../weather/presentation/weather_rig.dart';
import '../../world/presentation/world_game.dart';
import '../domain/sea_waves.dart';

/// `--foto-olas <carpeta>` (`water.md` §19.3): con `--prueba`, busca mar
/// abierto y lo fotografía en cada etapa de las olas ([SeaWaves.stage])
/// desde los mismos lugares. Cada foto se anuncia en `estado.txt`; el lugar
/// y las alturas van a `medidas.txt`. Al final prende y apaga las olas cada
/// 3 s para medir su costo (`costo.txt`).
class OlasPhoto {
  OlasPhoto._();

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? dir;

  static OlasPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = OlasPhoto._();
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      if (!run._tick(dt.clamp(0.0, 0.1))) t.cancel();
    });
  }

  double _clock = 0, _at = 0;
  int _phase = 0;
  void Function(double)? _hook;
  vm.Vector3? _eye, _look;
  vm.Vector3? _sea;
  int _shown = -1, _turn = -1;

  bool _tick(double dt) {
    final camp = CampController.live;
    if (camp == null) return true;
    final game = camp.game;
    if (!game.loadTimes.containsKey('shaders')) return true;
    _clock += dt;
    if (_hook == null || !identical(game.onBuildFrame, _hook)) {
      final previous = game.onBuildFrame;
      _hook = (dt) {
        previous?.call(dt);
        final eye = _eye;
        if (eye != null) {
          game.followOverride(eye, (_look! - eye)..normalize(), 1);
        }
      };
      game.onBuildFrame = _hook;
    }
    if (camp.hudVisible.value) camp.hudVisible.value = false;
    final cc = CreatureController.live;
    cc?.closeTameIntro();
    if (cc != null && cc.party.outIndex != null) cc.toggleCompanion();
    final t = _clock - _at;
    switch (_phase) {
      case 0:
        if (_clock < 12 || game.localState.mounted) return true;
        _sea = _openSea(game, game.localState.rider.position.normalized());
        if (_sea == null) {
          _log('No encontré mar abierto.');
          _write('estado.txt', 'fin');
          return false;
        }
        _log('Mar abierto: hondura ${_depth(game, _sea!).toStringAsFixed(1)} u.');
        // Con poca nube: su reflejo gris tapaba la forma de las olas.
        if (!_storm) WeatherRig.photoCoverage = 0;
        game.setHour(10);
        _next(1);
      case 1:
        // Llegar: que se arme el lugar.
        _aim(game, 'alto');
        if (t > (_storm ? 30 : 14)) _next(2);
      case 2:
        const each = 2.6;
        final i = (t / each).floor();
        if (i >= _views.length * _stages.length) {
          SeaWaves.stage = 3;
          _next(3);
          return true;
        }
        final (name, hour) = _views[i ~/ _stages.length];
        final stage = _stages[i % _stages.length];
        if (_shown != i) {
          _shown = i;
          SeaWaves.stage = stage;
          // Cambiar la hora vuelve a empezar el temporal.
          if (!_storm) game.setHour(hour);
        }
        _aim(game, name);
        if (_logged != i) {
          _logged = i;
          _log('${name}_$stage: tormenta '
              '${game.flightWorld.waves.storm.toStringAsFixed(2)}');
        }
        if (t - i * each > each - 0.5) _shot('${name}_$stage');
      case 3:
        // El costo: el mar llena la pantalla.
        _aim(game, 'alto');
        if (t < 3) return true;
        final turn = ((t - 3) / 3).floor();
        if (turn >= 14) {
          SeaWaves.stage = 3;
          _write('costo.txt', '${DateTime.now().toIso8601String()} fin\n',
              append: true);
          _write('estado.txt', 'fin');
          return false;
        }
        if (turn != _turn) {
          _turn = turn;
          SeaWaves.stage = turn.isOdd ? 3 : 0;
          _write(
              'costo.txt',
              '${DateTime.now().toIso8601String()} '
              '${turn.isOdd ? 'con' : 'sin'}\n',
              append: true);
        }
    }
    return true;
  }

  int _logged = -1;

  /// Con `WL_CLIMA=tormenta` se deja el cielo del temporal.
  static final _storm = Platform.environment['WL_CLIMA'] == 'tormenta';

  static const _stages = [0, 1, 2, 3];
  static const _views = [
    ('ras', 10.0),
    ('frente', 10.0),
    ('alto', 10.0),
    ('contraluz', 16.5),
    ('lejos', 10.0),
    // La costa: se repite porque al llegar todavía se arma el lugar.
    ('costa_llegada', 10.0),
    ('costa', 10.0),
    ('costa_tierra', 10.0),
  ];

  static double _depth(WorldGame game, vm.Vector3 d) {
    final s = game.flightWorld.sampler;
    return -s.elevation(d.x, d.y, d.z) * s.config.maxElevation;
  }

  /// El lugar más cercano con más de 16 u de hondura a 250 u a la redonda.
  static vm.Vector3? _openSea(WorldGame game, vm.Vector3 from) {
    final r = game.flightWorld.sampler.config.radius;
    final e1 = _side(from), e2 = from.cross(e1);
    bool deep(vm.Vector3 c) {
      if (_depth(game, c) < 16) return false;
      for (var k = 0; k < 12; k++) {
        final a = k * math.pi / 6;
        final p = (c + (e1 * math.cos(a) + e2 * math.sin(a)) * (250 / r))
          ..normalize();
        if (_depth(game, p) < 14) return false;
      }
      return true;
    }

    for (var arc = 200.0; arc < 9000; arc += 120) {
      for (var k = 0; k < 32; k++) {
        final a = k * math.pi / 16;
        final c = (from * math.cos(arc / r) +
            (e1 * math.cos(a) + e2 * math.sin(a)) * math.sin(arc / r))
          ..normalize();
        if (deep(c)) return c;
      }
    }
    return null;
  }

  (vm.Vector3, vm.Vector3)? _coast;

  /// La playa más cercana: un punto con 2–5 u de agua y tierra a ≤ 40 u.
  static (vm.Vector3, vm.Vector3)? _findCoast(WorldGame game, vm.Vector3 from) {
    final r = game.flightWorld.sampler.config.radius;
    final e1 = _side(from), e2 = from.cross(e1);
    for (var arc = 100.0; arc < 9000; arc += 20) {
      for (var k = 0; k < 32; k++) {
        final a = k * math.pi / 16;
        final way = e1 * math.cos(a) + e2 * math.sin(a);
        vm.Vector3 at(double s) =>
            (from * math.cos(s / r) + way * math.sin(s / r))..normalize();
        final d = _depth(game, at(arc));
        if (d < 2 || d > 5) continue;
        final land = at(arc + 40);
        if (_depth(game, land) < -0.5 && _depth(game, at(arc - 150)) > 8) {
          return (at(arc), land);
        }
      }
    }
    return null;
  }

  void _aimCoast(WorldGame game, {required bool fromLand}) {
    final (sea, land) = _coast ??= _findCoast(game, _sea!) ?? (_sea!, _sea!);
    final r = game.flightWorld.sampler.config.radius;
    // Desde la arena hacia el mar, o desde el mar hacia la playa.
    final (at, to) = fromLand ? (land, sea) : (sea, land);
    final up = at.normalized();
    final ahead = (to - at) - up * (to - at).dot(up);
    if (ahead.length2 < 1e-12) ahead.setFrom(_side(up));
    ahead.normalize();
    _eye = up * (math.max(game.flightWorld.surfaceRadius(up), r) + 3);
    _look = _eye! + ahead * 10 - up * 1.6;
    final rider = game.localState.rider;
    rider.position.setFrom(_eye! + up * 60.0 - ahead * 60.0);
    rider.speed = 0;
    rider.mode = MotionMode.grounded;
  }

  static vm.Vector3 _side(vm.Vector3 up) =>
      up.cross(up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0))
        ..normalize();

  void _aim(WorldGame game, String name) {
    if (name.startsWith('costa')) {
      _aimCoast(game, fromLand: name == 'costa_tierra');
      return;
    }
    final up = _sea!, sun = game.sunDirection;
    final sea = game.flightWorld.sampler.config.radius;
    final flat = sun - up * sun.dot(up);
    final toSun = flat.length2 < 1e-6 ? _side(up) : (flat..normalize());
    // De costado al sol se lee el volumen; el contraluz lo mira de frente.
    // 'frente' mira hacia donde vienen las olas, a la altura de una montura.
    final roll = game.flightWorld.waves.waves[2].direction;
    final ahead = switch (name) {
      'contraluz' => toSun,
      'frente' => (roll - up * roll.dot(up))..normalize(),
      _ => up.cross(toSun)..normalize(),
    };
    // La altura del ojo sigue al agua en 'ras' (como quien flota) y es fija
    // en las demás.
    final water = game.flightWorld.surfaceRadius(up);
    final (high, drop) = switch (name) {
      'ras' => (water - sea + 0.6, 0.05),
      'frente' || 'contraluz' => (water - sea + 1.6, 0.06),
      'lejos' => (22.0, 0.22),
      _ => (6.0, 0.16),
    };
    _eye = up * (sea + high);
    _look = _eye! + ahead * 10 - up * (10 * drop);
    final rider = game.localState.rider;
    // Lejos y en el aire: flotando, sus ondas salían en la foto.
    rider.position.setFrom(_eye! + up * 60.0 - ahead * 60.0);
    rider.speed = 0;
    rider.mode = MotionMode.grounded;
  }

  void _next(int phase) {
    _phase = phase;
    _at = _clock;
  }

  String? _last;
  void _shot(String name) {
    if (_last == name) return;
    _last = name;
    _write('estado.txt', name);
  }

  void _log(String text) => _write('medidas.txt', '$text\n', append: true);

  void _write(String file, String text, {bool append = false}) {
    final d = dir;
    if (d == null) return;
    try {
      File('$d/$file').writeAsStringSync(text,
          mode: append ? FileMode.append : FileMode.write);
    } catch (_) {}
  }
}
