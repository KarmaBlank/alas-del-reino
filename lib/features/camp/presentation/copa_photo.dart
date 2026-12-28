import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../creatures/presentation/creature_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../resources/data/scenery_tree_source.dart';
import '../../resources/domain/resource_nodes.dart';
import '../../scenery/data/plant_generator.dart';
import '../../scenery/presentation/scenery_renderer.dart';
import '../../weather/presentation/weather_rig.dart';
import '../../world/presentation/world_game.dart';
import 'camp_controller.dart';

/// `--foto-copa <carpeta>` (`vegetacion_matematica.md` §3.17): con
/// `--prueba`, busca el árbol de hoja ancha más alto de la pradera y lo mira
/// desde abajo, como quien se acuesta al pie, a contraluz y con el sol alto.
/// Cada vista sale dos veces, sin y con el sol a través de las hojas. Cada
/// una se anuncia en `estado.txt`; desde dónde se sacó va a `medidas.txt`.
class CopaPhoto {
  CopaPhoto._();

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? dir;

  static CopaPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = CopaPhoto._();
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
  SceneryTreeSource? _trees;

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
        if (_clock < 14 || game.localState.mounted) return true;
        game.weather?.windBaseOverride = 0.15;
        WeatherRig.photoCoverage = 0;
        _trees ??= SceneryTreeSource(game.flightWorld.sampler);
        final here = game.localState.rider.position;
        final reach = math.min(80 + 40 * (_clock - 14), 900.0);
        final all = [
          for (final n in _trees!.near(here, reach))
            if (n.kind == NodeKind.tree) n,
        ];
        final broad = [
          for (final k in const [PlantKind.tallForest, PlantKind.oak])
            k.index + 1,
        ];
        ResourceNode? best;
        for (final n in all) {
          if (!broad.contains(n.species)) continue;
          if (game.flightWorld.isWater(n.base.normalized())) continue;
          if (best == null || n.height > best.height) best = n;
        }
        if ((best == null || reach < 400) && _clock < 40) return true;
        if (best == null) {
          _log('No encontré un árbol de hoja ancha.');
          _write('estado.txt', 'fin');
          return false;
        }
        _tree = best;
        _log('Árbol ${best.id}, especie ${best.species}, alto '
            '${best.height.toStringAsFixed(1)} u.');
        _put(game, best.base + _side(best.up) * 1.5);
        _next(1);
      case 1:
        // Cada vista: 3 s sin y 3 s con.
        final i = (t / 6).floor();
        if (i >= _views.length) {
          game.setHour(12);
          _next(2);
          return true;
        }
        final (name, hour) = _views[i];
        final s = t - i * 6;
        if (_framed != i) {
          _framed = i;
          game.setHour(hour);
        }
        final on = s >= 3;
        SceneryRenderer.leafGlow = on ? 1 : 0;
        _aim(game, name);
        if (s > 2.4 && !on || s > 5.4) _shot('${name}_${on ? 'con' : 'sin'}');
      case 2:
        // El costo: la copa llena la pantalla y la luz se prende y se
        // apaga cada 3 s. `costo.txt` anota cuándo; quien saca las fotos lo
        // cruza con el uso de la placa de video.
        _aim(game, 'tronco');
        if (t < 3) return true;
        final turn = ((t - 3) / 3).floor();
        if (turn >= 14) {
          SceneryRenderer.leafGlow = 1;
          _write('costo.txt', '${DateTime.now().toIso8601String()} fin\n',
              append: true);
          _write('estado.txt', 'fin');
          return false;
        }
        if (turn != _turn) {
          _turn = turn;
          final on = turn.isOdd;
          SceneryRenderer.leafGlow = on ? 1 : 0;
          _write('costo.txt',
              '${DateTime.now().toIso8601String()} ${on ? 'con' : 'sin'}\n',
              append: true);
        }
    }
    return true;
  }

  int _turn = -1;

  /// Nombre y hora local de cada vista.
  static const _views = [
    // La primera se repite: al llegar, el árbol todavía se está armando.
    ('llegada', 10.0),
    ('contraluz', 10.0),
    ('tronco', 12.0),
    ('lado', 9.0),
    ('tarde', 16.5),
    ('suelo', 11.0),
    ('lejos', 9.0),
    // A cada lado del relevo malla → impostor (80–92 u).
    ('malla', 9.0),
    ('impostor', 9.0),
  ];

  ResourceNode? _tree;
  int _framed = -1;

  static vm.Vector3 _side(vm.Vector3 up) =>
      up.cross(up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0))
        ..normalize();

  /// Pone el ojo y la mira de la vista [name], según dónde está el sol.
  void _aim(WorldGame game, String name) {
    final o = _tree!, up = o.up, sun = game.sunDirection;
    final flat = sun - up * sun.dot(up);
    final away = flat.length2 < 1e-6 ? _side(up) : (flat..normalize());
    final crown = o.base + up * (o.height * 0.66);
    vm.Vector3 at(double d, double h) => _lift(game, o.base - away * d, h);
    switch (name) {
      // Acostado, con la copa justo delante del sol.
      case 'llegada' || 'contraluz' || 'tarde':
        final high = math.max(sun.dot(up), 0.2);
        final run = o.height * 0.66 * math.sqrt(1 - high * high) / high;
        _eye = at(run.clamp(1.2, 5.0), 0.5);
        _look = crown;
      case 'tronco':
        _eye = at(0.9, 0.4);
        _look = o.base + up * (o.height * 0.9) + away * 0.6;
      case 'lado':
        _eye = at(o.height * 1.3, 1.5);
        _look = o.base + up * (o.height * 0.55);
      case 'suelo':
        _eye = at(7, 3);
        _look = o.base - away * 1.5;
      case 'lejos' || 'malla' || 'impostor':
        _eye = at(name == 'malla' ? 76 : (name == 'impostor' ? 96 : 84), 8);
        _look = crown;
    }
    _put(game, _eye!);
  }

  static vm.Vector3 _lift(WorldGame game, vm.Vector3 p, double h) {
    final d = p.normalized();
    return d * (game.flightWorld.surfaceRadius(d) + h);
  }

  void _put(WorldGame game, vm.Vector3 at) {
    final rider = game.localState.rider;
    final up = at.normalized();
    rider.position.setFrom(up * (game.flightWorld.surfaceRadius(up) + 0.12));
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
