import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../building/domain/base_grid.dart';
import '../../building/domain/build_state.dart';
import '../../flight/domain/flight_world.dart';
import '../../wildlife/domain/animal_rig.dart';
import '../../wildlife/domain/fauna_bridge.dart';
import '../domain/farm_state.dart';
import '../domain/pens.dart';
import 'farm_bodies.dart';

/// Un animal del corral a la vista: su paseo y sus poses.
class PenBody {
  PenBody(this.animal, this.walker, int parts)
      : poses = [for (var i = 0; i < parts; i++) PartPose()];

  /// Se refresca cada cuadro desde el estado (puede recargarse entero).
  PenAnimal animal;
  final PenWalker walker;
  final List<PartPose> poses;
  double px = 0, pz = 0, ph = 0;

  /// Fundido de entrada y salida (0..1) y si se va.
  double fade = 0;
  bool leaving = false;

  /// Dónde se dibujó por última vez (para la E).
  final vm.Vector3 at = vm.Vector3.zero();

  /// Lo que lee su cuerpo de esqueleto (`fauna_por_planeta.md` §6). Los
  /// de corral van con su propio número (no chocan con los salvajes).
  late final FaunaInput input = FaunaInput(
    penIdBase + animal.id,
    animal.species.def.kind,
  );

  static const penIdBase = 1 << 24;
}

/// Los animales de los corrales cercanos (`granja.md` §6, §11): pasean a
/// 30 Hz con paso fijo y el dibujo interpola. Los corrales a > 45 u no se
/// simulan.
class FarmPens {
  FarmPens(this.world);

  final FlightWorld world;

  static const simRange = 45.0, drawRange = 60.0;

  /// Corral → animal → cuerpo.
  final Map<int, Map<int, PenBody>> bodies = {};
  double _acc = 0, _clock = 0;

  /// Un cuadro: agrega y quita cuerpos según [state] y avanza el paseo.
  void update(double dt, FarmState state, BuildState build, vm.Vector3 player,
      double night) {
    _clock += dt;
    // Altas y bajas.
    for (final e in state.pens.entries) {
      final piece = build.pieces[e.key];
      final base = piece == null ? null : build.bases[piece.base];
      if (piece == null || base == null) continue;
      final near = base.frame.toWorld(piece.x, piece.z, piece.h)
              .distanceTo(player) <
          simRange;
      final m = bodies.putIfAbsent(e.key, () => {});
      if (!near) {
        m.clear();
        continue;
      }
      for (final a in e.value.animals.values) {
        m[a.id]?.animal = a;
        m.putIfAbsent(
            a.id,
            () => PenBody(
                a,
                PenWalker(a.seed, walkSpeed: a.species.def.walkSpeed),
                AnimalRig.count(a.species.def.kind)));
      }
    }
    for (final e in bodies.entries) {
      final live = state.penAnimals(e.key);
      for (final b in e.value.values) {
        if (!live.containsKey(b.animal.id)) b.leaving = true;
      }
    }
    // Paso fijo.
    _acc = math.min(_acc + dt, 0.25);
    while (_acc >= PenWalker.step) {
      _acc -= PenWalker.step;
      for (final m in bodies.values) {
        for (final b in m.values) {
          b
            ..px = b.walker.x
            ..pz = b.walker.z
            ..ph = b.walker.heading;
          b.walker.advance(night);
          b.fade = (b.fade + (b.leaving ? -1 : 1) * PenWalker.step / 0.6)
              .clamp(0.0, 1.0);
        }
      }
    }
    for (final m in bodies.values) {
      m.removeWhere((_, b) => b.leaving && b.fade <= 0);
    }
    bodies.removeWhere((id, m) => m.isEmpty && !state.pens.containsKey(id));
  }

  /// Dibuja los animales de los corrales a la vista.
  void draw(
    FarmBodies out,
    BuildState build,
    vm.Vector3 camera,
    double now, {
    double Function(int id)? shownOf,
    List<FaunaInput>? inputs,
  }) {
    final alpha = _acc / PenWalker.step;
    for (final e in bodies.entries) {
      final piece = build.pieces[e.key];
      final base = piece == null ? null : build.bases[piece.base];
      if (piece == null || base == null) continue;
      final f = base.frame;
      for (final b in e.value.values) {
        final w = b.walker;
        final lx = b.px + (w.x - b.px) * alpha;
        final lz = b.pz + (w.z - b.pz) * alpha;
        var dh = w.heading - b.ph;
        if (dh > math.pi) dh -= 2 * math.pi;
        if (dh < -math.pi) dh += 2 * math.pi;
        final heading = b.ph + dh * alpha;
        final g = PenRules.toBase(piece, lx, lz);
        final d = f.toWorld(g.x, g.z, piece.h).normalized();
        final at = d * world.floorRadius(d);
        b.at.setFrom(at);
        if (at.distanceTo(camera) > drawRange) continue;
        if (inputs != null && !b.leaving) {
          final dir = f.direction(piece.yaw + heading);
          inputs.add(
            b.input
              ..position.setFrom(at)
              ..heading.setFrom(dir)
              ..speed = w.speed
              ..gesture = FaunaBridge.gestureOf(
                dead: false,
                sleep: w.sleepK,
                speed: w.speed,
                headDown: w.move == PenMove.graze ? 1 : 0.2,
              )
              ..fade = b.fade
              // La oveja se ve esquilada hasta que vuelve a tener lana (§8).
              ..shorn = b.animal.species.id == 'oveja' &&
                  b.animal.adult(now) &&
                  ProductRules.ready(b.animal, now) == 0,
          );
        }
        final k0 = b.fade * (1 - (shownOf?.call(b.input.id) ?? 0));
        final k = k0 * k0 * (3 - 2 * k0);
        if (k <= 0.001) continue;
        final def = b.animal.species.def;
        final len = def.length * b.animal.size(now);
        AnimalRig.pose(def,
            len: len,
            speed: w.speed,
            gait: w.speed / math.max(def.fleeSpeed, 0.1),
            headDown: w.move == PenMove.graze ? 1 : 0.2,
            alertness: 0,
            t: _clock + b.animal.id % 97,
            out: b.poses,
            sleep: w.sleepK);
        out.frame(at, f.direction(piece.yaw + heading));
        final ready = ProductRules.ready(b.animal, now);
        // La oveja se ve esquilada hasta que vuelve a tener lana (§8).
        final shorn = b.animal.species.id == 'oveja' &&
            b.animal.adult(now) &&
            ready == 0;
        out.body(b.poses, at, def, k, 0.9 + (b.animal.seed % 21) / 100,
            shorn: shorn);
        // Los huevos de la gallina, en el heno junto al comedero.
        if (b.animal.species.id == 'gallina') {
          for (var i = 0; i < ready; i++) {
            // Delante del comedero, que la malla agranda con la obra.
            const k = BaseRules.scale;
            final ex = -PenRules.half +
                (0.1 + ((b.animal.id * 3 + i) % 7) * 0.045) * k;
            final ez =
                -PenRules.half + (0.22 + ((b.animal.id + i) % 3) * 0.04) * k;
            final eg = PenRules.toBase(piece, ex, ez);
            final ed = f.toWorld(eg.x, eg.z, piece.h).normalized();
            out.ball(ed * (world.floorRadius(ed) + 0.012), 0.012, 0xf4ead8);
          }
        }
        // Enamorado (§7): dos corazones (bolitas rojas) que suben.
        if (b.animal.inLove(now)) {
          final up = d;
          for (var i = 0; i < 2; i++) {
            final ph = (_clock * 0.5 + i / 2) % 1;
            out.ball(at + up * (len * (0.8 + ph * 0.9)), 0.01 * (1 - ph * 0.4),
                0xe8465a);
          }
        }
      }
    }
  }

  /// El animal del corral más cercano a [at] a ≤ [radius] u.
  PenBody? nearest(vm.Vector3 at, double radius) {
    PenBody? best;
    var bd = radius;
    for (final m in bodies.values) {
      for (final b in m.values) {
        if (b.leaving) continue;
        final d = b.at.distanceTo(at);
        if (d < bd) {
          bd = d;
          best = b;
        }
      }
    }
    return best;
  }
}
