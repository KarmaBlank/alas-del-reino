import 'dart:async';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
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
    WorldGame.autopilotStill = true;
    final run = _run = TomaFija._();
    Timer.periodic(const Duration(milliseconds: 16), (_) => run._tick());
  }

  vm.Vector3? _eye, _look;

  static TomaFija? _spot;

  /// Para al viajero en el bosque más tupido, mirándolo, y lo deja libre
  /// (las fases `bosque-*` de la prueba de rendimiento).
  static void stand(WorldGame game) {
    final config = game.config;
    if (config == null) return;
    final t = _spot ??= TomaFija._();
    if (t._eye == null) t._choose(game, config);
    final rider = game.localState.rider;
    final up = t._eye!.normalized();
    rider.position.setFrom(up *
        (game.flightWorld.sampler.surfaceRadius(up.x, up.y, up.z) + 0.12));
    final to = t._look! - rider.position;
    rider
      ..forward = (to - up * to.dot(up)).normalized()
      ..speed = 0
      ..mode = MotionMode.grounded;
    t._aimAt(game, t._look!);
  }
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
    _aimAt(game, look);
  }

  /// Gira la vista de 1.ª persona hacia [target] (sin esto la cámara
  /// quedaba rodada).
  void _aimAt(WorldGame game, vm.Vector3 target) {
    final eye = game.cameraPosition;
    final up = eye.normalized();
    final to = target - eye;
    final flat = to - up * to.dot(up);
    final h = game.cameraHeading;
    if (flat.length2 < 1e-8 || h.length2 < 1e-8) return;
    final want = flat.normalized();
    final yaw = math.atan2(h.cross(want).dot(up), h.dot(want));
    final pitch = -math.atan2(to.dot(up), flat.length);
    game.look(yaw / FollowCamera.sensitivity,
        (pitch - game.lookPitch) / FollowCamera.sensitivity);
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
    final nearTrees = <SceneryObject>[
      for (var dy = -2; dy <= 2; dy++)
        for (var dx = -2; dx <= 2; dx++)
          ...sceneryObjects(sampler, PatchKey(0, level, best.x + dx, best.y + dy))
              .where((o) => o.kind == SceneryObjectKind.tree),
    ];
    vm.Vector3 ground(vm.Vector3 p, double lift) {
      final d = p.normalized();
      return d * (sampler.surfaceRadius(d.x, d.y, d.z) + lift);
    }

    // A 25 u del centro del bosque, mirándolo: el primer lugar (de 16
    // vueltas) a más de 5 u de todo tronco y fuera del agua.
    final up = center.normalized();
    final a = up.cross(vm.Vector3(1, 0, 0))..normalize();
    final b = up.cross(a)..normalize();
    var eye = ground(center + a * 25, 1.7);
    for (var k = 0; k < 16; k++) {
      final ang = k * math.pi / 8;
      final p = ground(center + (a * math.cos(ang) + b * math.sin(ang)) * 25, 1.7);
      if (game.flightWorld.isWater(p.normalized())) continue;
      if (nearTrees.every((o) => o.base.distanceTo(p) > 5)) {
        eye = p;
        break;
      }
    }
    _eye = eye;
    // Al centro del bosque, a 3 u del suelo (la mitad de las copas).
    _look = ground(center, 3);
  }
}
