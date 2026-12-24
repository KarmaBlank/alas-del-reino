import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../creatures/presentation/creature_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../resources/data/scenery_tree_source.dart';
import '../../resources/domain/resource_nodes.dart';
import '../../scenery/data/plant_generator.dart';
import '../../world/presentation/world_game.dart';
import 'camp_controller.dart';

/// `--foto-pareja <carpeta>` (`vegetacion_matematica.md` §3.16): con
/// `--prueba`, busca en la pradera un roble y un abedul juntos (la escena
/// que reclamó el dueño, «¿no íbamos a unificar el estilo?») y los saca
/// de día y de noche, desde donde caben los dos. Cada vista se anuncia en
/// `estado.txt` y desde dónde se sacó va a `medidas.txt`.
class ParejaPhoto {
  ParejaPhoto._();

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? dir;

  static ParejaPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = ParejaPhoto._();
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      if (!run._tick(dt.clamp(0.0, 0.1))) t.cancel();
    });
  }

  static int _code(PlantKind k) => k == PlantKind.pine ? 0 : k.index + 1;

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
    final cc = CreatureController.live;
    cc?.closeTameIntro();
    if (cc != null && cc.party.outIndex != null) cc.toggleCompanion();
    final t = _clock - _at;
    switch (_phase) {
      case 0:
        if (_clock < 14 || game.localState.mounted) return true;
        game.weather?.windBaseOverride = 0.15;
        _trees ??= SceneryTreeSource(game.flightWorld.sampler);
        final here = game.localState.rider.position;
        final reach = math.min(80 + 40 * (_clock - 14), 900.0);
        final all = [
          for (final n in _trees!.near(here, reach))
            if (n.kind == NodeKind.tree) n,
        ];
        final oak = _code(PlantKind.oak), birch = _code(PlantKind.birch);
        // Un roble y un abedul a 4–14 u, con pocos árboles más cerca
        // (pradera): el par con menos vecinos, y el más cercano.
        ({ResourceNode a, ResourceNode b, int crowd})? best;
        for (final a in all) {
          if (a.species != oak) continue;
          if (game.flightWorld.isWater(a.base.normalized())) continue;
          for (final b in all) {
            if (b.species != birch) continue;
            final d = a.base.distanceTo(b.base);
            if (d < 4 || d > 14) continue;
            final mid = (a.base + b.base) / 2;
            var crowd = 0;
            for (final o in all) {
              if (o.base.distanceToSquared(mid) < 18 * 18) crowd++;
            }
            if (best == null || crowd < best.crowd) {
              best = (a: a, b: b, crowd: crowd);
            }
          }
        }
        if ((best == null || best.crowd > 4) && _clock < 60) return true;
        if (best == null) {
          _log('No encontré un roble y un abedul juntos.');
          _write('estado.txt', 'fin');
          return false;
        }
        final a = best.a, b = best.b;
        final mid = (a.base + b.base) / 2;
        final up = mid.normalized();
        var side = (b.base - a.base).cross(up)..normalize();
        final sep = a.base.distanceTo(b.base);
        final away = sep * 1.1 + 9;
        // Del lado sin árboles delante.
        bool clear(vm.Vector3 s) {
          final eye = mid + s * away;
          for (final o in all) {
            if (o.id == a.id || o.id == b.id) continue;
            final k = (o.base - eye).dot(mid - eye) / (mid - eye).length2;
            if (k <= 0 || k >= 1) continue;
            final on = eye + (mid - eye) * k;
            if (on.distanceTo(o.base) < 3) return false;
          }
          return true;
        }

        if (!clear(side) && clear(-side)) side = -side;
        _eye = _lift(game, mid + side * away, 1.7);
        _look = _lift(game, mid, math.max(a.height, b.height) * 0.45);
        _put(game, _eye!);
        _log('Roble ${a.id} (alto ${a.height.toStringAsFixed(1)}) y abedul '
            '${b.id} (alto ${b.height.toStringAsFixed(1)}) a '
            '${sep.toStringAsFixed(1)} u; ${best.crowd} árboles a 18 u; '
            'cámara a ${away.toStringAsFixed(1)} u.');
        _next(1);
      case 1:
        _put(game, _eye!);
        if (t > 6) _shot('pareja_dia');
        if (t > 7) {
          game.setHour(22.5);
          _next(2);
        }
      case 2:
        _put(game, _eye!);
        if (t > 5) _shot('pareja_noche');
        if (t > 6) {
          _write('estado.txt', 'fin');
          return false;
        }
    }
    return true;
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
