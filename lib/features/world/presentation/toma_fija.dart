import 'dart:async';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_lod.dart';
import '../../scenery/data/scenery_objects.dart';
import 'world_game.dart';

/// `--toma-bosque` con `--medir` (`rendimiento.md` §3): en vez del vuelo
/// del autopiloto, la cámara queda quieta en el bosque más tupido de la
/// cara 0 del planeta, a la altura de los ojos, mirando por la tangente.
/// La misma cuenta en cualquier rama: sirve para medir dos ramas en la
/// misma toma (`scenery_v2.md` §26.5, roble nuevo contra main).
class TomaFija {
  TomaFija._();

  static bool on = false;
  static TomaFija? _run;

  static void start() {
    if (!on || _run != null) return;
    final run = _run = TomaFija._();
    Timer.periodic(const Duration(milliseconds: 16), (_) => run._tick());
  }

  vm.Vector3? _eye, _look;
  void Function(double)? _hook;

  void _tick() {
    final game = CampController.live?.game;
    if (game == null || !game.loadTimes.containsKey('shaders')) return;
    final config = game.config;
    if (config == null) return;
    if (_eye == null) _choose(game, config);
    final eye = _eye!, look = _look!;
    if (_hook == null || !identical(game.onBuildFrame, _hook)) {
      final previous = game.onBuildFrame;
      _hook = (dt) {
        previous?.call(dt);
        game.followOverride(eye, (look - eye)..normalize(), 1);
      };
      game.onBuildFrame = _hook;
    }
    // El viajero bajo la cámara (el pasto y lo cercano se arman ahí).
    final rider = game.localState.rider;
    final up = eye.normalized();
    rider.position.setFrom(up * (game.flightWorld.sampler.surfaceRadius(up.x, up.y, up.z) + 0.12));
    rider.speed = 0;
    rider.mode = MotionMode.grounded;
  }

  void _choose(WorldGame game, PlanetConfig config) {
    final sampler = game.flightWorld.sampler;
    final level = sceneryPatchLevel(config);
    final n = 1 << level;
    int trees(PatchKey k) => sceneryObjects(sampler, k)
        .where((o) => o.kind == SceneryObjectKind.tree)
        .length;
    var best = PatchKey(0, level, n ~/ 2, n ~/ 2);
    var most = -1;
    for (var y = n ~/ 8; y < n; y += n ~/ 8) {
      for (var x = n ~/ 8; x < n; x += n ~/ 8) {
        final k = PatchKey(0, level, x, y);
        final c = trees(k);
        if (c > most) {
          most = c;
          best = k;
        }
      }
    }
    final coarse = best;
    for (var dy = -6; dy <= 6; dy += 2) {
      for (var dx = -6; dx <= 6; dx += 2) {
        final k = PatchKey(0, level, coarse.x + dx, coarse.y + dy);
        final c = trees(k);
        if (c > most) {
          most = c;
          best = k;
        }
      }
    }
    final center = best.centerDirection * config.radius;
    final near = <SceneryObject>[
      for (var dy = -1; dy <= 1; dy++)
        for (var dx = -1; dx <= 1; dx++)
          ...sceneryObjects(sampler, PatchKey(0, level, best.x + dx, best.y + dy))
              .where((o) => o.kind == SceneryObjectKind.tree),
    ]..sort((a, b) => a.base.distanceTo(center).compareTo(b.base.distanceTo(center)));
    final t = near.first;
    final up = t.up;
    final side = up.cross(vm.Vector3(0, 0, 1))..normalize();
    final foot = t.base + side * 3;
    final fd = foot.normalized();
    final eye = fd * (sampler.surfaceRadius(fd.x, fd.y, fd.z) + 1.7);
    final fwd = up.cross(vm.Vector3(1, 0, 0))..normalize();
    _eye = eye;
    // Mirando por la tangente, apenas arriba del horizonte.
    _look = eye + (fwd + up * math.tan(4 * math.pi / 180)) * 50;
  }
}
