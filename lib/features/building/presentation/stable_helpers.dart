import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../creatures/data/creature_world_adapter.dart';
import '../../creatures/domain/body/creature_body.dart';
import '../../creatures/domain/companion.dart';
import '../../creatures/domain/creature_family.dart';
import '../../creatures/presentation/creature_model.dart';
import '../domain/plants.dart';
import '../domain/stable_help.dart';

/// Una compañera que pasea por la base (`construccion.md` §9).
class _Walker {
  _Walker(this.companion, this.body);

  final Companion companion;
  final CreatureBody body;
  CreatureModel? model;
  late final Float64List shown = Float64List(body.frames.length);
  double fade = 0, stepAcc = 0, groundAcc = 0, think = 0, rest = 0;
  bool leaving = false;
  int beat = 0;
  vm.Vector3? goal;

  /// Va a su punto de trabajo; [worked]: acaba de trabajar (la próxima
  /// vez pasea). [goalT]: segundos yendo a la meta (a los 25 la deja).
  bool working = false, worked = false;
  double goalT = 0;
}

/// Adónde va a trabajar [c] (`granja.md` §9.1), o null si no tiene nada
/// que hacer: entonces pasea.
typedef WorkPoint = vm.Vector3? Function(Companion c);

/// Las compañeras del establo que pasean (hasta [StableHelp.maxWalking]),
/// con el cuerpo procedural de la fase 5: caminan a otro punto cerca del
/// establo, se quedan comiendo o sentadas un rato y siguen. Solo cerca de
/// la cámara; entran y salen con fundido (nada aparece de golpe).
class StableWalkers {
  StableWalkers(this.scene, this.world);

  final Scene scene;
  final FlightCreatureWorld world;
  final Map<String, _Walker> _live = {};

  static const showReach = 45.0, fadeTime = 0.6, hz = 30.0;

  int get count => _live.length;

  /// El punto de trabajo de cada una (lo engancha la granja).
  WorkPoint? workPoint;

  /// Llegó a su punto de trabajo (`granja.md` §9.3): ahí pasa el trabajo.
  void Function(Companion c, vm.Vector3 at)? onWork;

  /// Las que se ven ahora y dónde están (para asignarles tarea con E).
  Iterable<({Companion c, vm.Vector3 at})> get shown sync* {
    for (final w in _live.values) {
      if (!w.leaving && w.fade > 0.5) {
        yield (c: w.companion, at: w.body.center.clone());
      }
    }
  }

  /// [stable]: dónde está el establo (null: no hay o está lejos).
  void update(double dt, List<Companion> companions, vm.Vector3? stable,
      vm.Vector3 camera) {
    final want = <String, Companion>{};
    if (stable != null && stable.distanceTo(camera) < showReach) {
      for (final c in companions) {
        if (want.length >= StableHelp.maxWalking) break;
        final plan = c.species.plan;
        // Las aves y las que nadan no pasean por tierra.
        if (plan == BodyPlan.bird ||
            plan == BodyPlan.fish ||
            plan == BodyPlan.manta ||
            plan == BodyPlan.serpent) {
          continue;
        }
        // Con el tamaño: si una cría crece, se rearma con fundido.
        want['${c.species.number}:${c.genome.seed}:${c.genome.growth}'] = c;
      }
    }
    for (final e in want.entries) {
      if (_live.containsKey(e.key)) continue;
      _live[e.key] = _spawn(e.value, stable!, e.key.hashCode);
    }
    for (final e in _live.entries) {
      e.value.leaving = !want.containsKey(e.key);
    }
    final gone = <String>[];
    for (final e in _live.entries) {
      final w = e.value;
      _tick(w, dt, stable, camera);
      if (w.leaving && w.fade <= 0) gone.add(e.key);
    }
    for (final k in gone) {
      _live.remove(k)?.model?.dispose();
    }
  }

  _Walker _spawn(Companion c, vm.Vector3 stable, int salt) {
    final r = math.Random(salt);
    final up = stable.normalized();
    final at = world.groundPoint(stable + _tangent(up, r.nextDouble() * 6.3) *
        (1.2 + r.nextDouble() * 2));
    final g = world.localGround(at);
    final body = CreatureBody(
      c.genome,
      position: g.point,
      heading: _tangent(up, r.nextDouble() * 6.3),
      ground: g,
      reduced: true,
    );
    final w = _Walker(c, body)..think = r.nextDouble();
    final glow = c.genome.palette.glow ?? c.genome.palette.marks;
    CreatureMeshData.buildAsync(c.species.number, c.genome.seed, true,
            c.genome.growth, c.genome.rareOdds)
        .then((data) {
      if (w.leaving && w.fade <= 0) return;
      final m = CreatureModel(
        data,
        glowColor: vm.Vector3(((glow >> 16) & 255) / 255,
            ((glow >> 8) & 255) / 255, (glow & 255) / 255),
      );
      w.model = m;
      scene.add(m.root);
    });
    return w;
  }

  void _tick(_Walker w, double dt, vm.Vector3? stable, vm.Vector3 camera) {
    final target = w.leaving || w.model == null ? 0.0 : 1.0;
    w.fade =
        (w.fade + (target > w.fade ? dt : -dt) / fadeTime).clamp(0.0, 1.0);
    final center = w.body.center;

    // Suelo a 10 Hz.
    w.groundAcc += dt;
    if (w.groundAcc >= 0.1) {
      w.groundAcc = 0;
      final g = world.localGround(center);
      w.body.ground.point.setFrom(g.point);
      w.body.ground.normal.setFrom(g.normal);
      w.body.ground.waterHeight = g.waterHeight;
    }

    // Cerebro a 2 Hz: ir a un punto cerca del establo y quedarse un rato.
    w.think -= dt;
    if (w.think <= 0 && stable != null) {
      w.think = 0.5;
      final seed = mixRoll(w.companion.genome.seed, ++w.beat);
      if (w.rest > 0) {
        w.rest -= 0.5;
        w.body.desiredVelocity.setZero();
      } else {
        final goal = w.goal;
        if (goal != null) w.goalT += 0.5;
        if (goal == null || goal.distanceTo(center) < 0.4 || w.goalT > 25) {
          if (goal != null) {
            if (w.working && goal.distanceTo(center) < 0.6) {
              onWork?.call(w.companion, goal);
            }
            // Trabajando se queda 4–8 s, con la cabeza gacha (§9.1).
            w.rest = (w.working ? 4.0 : 3.0) + (seed % 5);
            w.body.gesture = w.working || seed.isEven
                ? BodyGesture.eat
                : BodyGesture.sit;
            w.goal = null;
            w.worked = w.working;
            w.working = false;
          } else {
            final work = w.worked ? null : workPoint?.call(w.companion);
            w.worked = false;
            w.goalT = 0;
            if (work != null) {
              w.goal = world.groundPoint(work);
              w.working = true;
            } else {
              final up = stable.normalized();
              w.goal = world.groundPoint(stable +
                  _tangent(up, (seed % 628) / 100) *
                      (0.8 +
                          (seed ~/ 7 % 100) / 100 * (StableHelp.roam - 1)));
            }
            w.body.gesture = BodyGesture.stand;
          }
        }
        final g = w.goal;
        if (g != null) {
          final to = g - center;
          final speed = 0.25 + 0.35 * w.companion.genome.size;
          if (to.length2 > 1e-6) {
            w.body.desiredVelocity.setFrom(to.normalized() * speed);
          }
          w.body.lookTarget = g;
        } else {
          w.body.desiredVelocity.setZero();
        }
      }
    }

    // Cuerpo a paso fijo (30 Hz), solo mientras se ve.
    var alpha = 1.0;
    if (w.fade > 0) {
      const step = 1 / hz;
      w.stepAcc += dt;
      var steps = 0;
      while (w.stepAcc >= step && steps < 3) {
        w.body.step(step);
        w.stepAcc -= step;
        steps++;
      }
      if (w.stepAcc > step) w.stepAcc = 0;
      alpha = w.stepAcc / step;
    }
    final m = w.model;
    if (m != null) {
      m.root.visible = w.fade > 0;
      if (w.fade > 0) {
        m.castShadow = center.distanceTo(camera) < 25;
        w.body.interpolatedFrames(alpha, w.shown);
        final ease = w.fade * w.fade * (3 - 2 * w.fade);
        m.pose(w.shown, ease, center);
      }
    }
  }

  static vm.Vector3 _tangent(vm.Vector3 up, double angle) {
    final ref = up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0);
    final t1 = up.cross(ref)..normalize();
    final t2 = up.cross(t1)..normalize();
    return t1 * math.cos(angle) + t2 * math.sin(angle);
  }

  void dispose() {
    for (final w in _live.values) {
      w.model?.dispose();
    }
    _live.clear();
  }
}
