import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/leg_ik.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_lod.dart';
import 'package:alas_del_reino/features/wildlife/domain/animal_agent.dart';
import 'package:alas_del_reino/features/wildlife/domain/animal_rig.dart';
import 'package:alas_del_reino/features/wildlife/domain/fauna_bridge.dart';
import 'package:alas_del_reino/features/wildlife/domain/fauna_species.dart';
import 'package:alas_del_reino/features/wildlife/domain/game_animals.dart';
import 'package:alas_del_reino/features/wildlife/domain/wild_spawner.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Huir a su medida, sin partes sueltas ni desaparecer
/// (`criaturas.md` §5.2.5, `fauna_por_planeta.md` §8.3).
const _all = [
  ...Animals.all,
  Animals.hen,
  Animals.sheep,
  Animals.goat,
  Animals.pig,
];

/// Corre 5 s y devuelve lo más que se estiró un hueso de pata y un tramo
/// del lomo (fracción de su largo).
(double, double) _run(AnimalDef def, double amp, double fps) {
  double hill(double z) => amp * math.sin(z * 0.5);
  Vector3 at(Vector3 p) => Vector3(p.x, hill(p.z), p.z);
  final b =
      CreatureBody(
          CreatureGenome(FaunaSpecies.of(def.kind)!, FaunaSpecies.meshSeed),
          position: Vector3.zero(),
        )
        ..footQuery = at
        ..groundSource = (p, r) =>
            LocalGround.fit(p, at, up: Vector3(0, 1, 0), reach: r);
  final (su, sl, _) = CreatureBody.legShares(b.threeBone);
  final leg = b.genome.legLength;
  final a = FaunaInput(1, def.kind);
  final clock = StepClock(1);
  var z = 0.0, bone = 0.0, back = 0.0;
  Vector3 p(int j) =>
      Vector3(b.frames[j * 12], b.frames[j * 12 + 1], b.frames[j * 12 + 2]);
  for (var i = 0; i < 5 * fps; i++) {
    a.speed = math.min(def.fleeSpeed, a.speed + def.fleeSpeed * 6 / fps);
    z += a.speed / fps;
    a
      ..position.setValues(0, hill(z), z)
      ..heading.setValues(0, 0, 1);
    FaunaBridge.drive(a, b);
    final n = clock.advance(1 / fps, 60);
    for (var s = 0; s < n; s++) {
      b.step(1 / 60);
    }
    if (i < fps) continue;
    for (var j = 0; j < b.joints.length; j++) {
      if (b.joints[j].kind != JointKind.thigh) continue;
      bone = math.max(bone, p(j).distanceTo(p(j + 1)) / (leg * su) - 1);
      if (b.threeBone) {
        bone = math.max(bone, p(j + 1).distanceTo(p(j + 2)) / (leg * sl) - 1);
      }
    }
    for (var k = 1; k < b.spine.count; k++) {
      final d = b.spine.point(k).distanceTo(b.spine.point(k - 1));
      back = math.max(back, d / b.spine.lengths[k - 1] - 1);
    }
  }
  return (bone, back);
}

void main() {
  test('huyendo, ninguna pata se despega ni se parte el lomo', () {
    for (final def in _all) {
      if (FaunaSpecies.of(def.kind) == null) continue;
      for (final amp in [0.0, 0.8, 1.5]) {
        for (final fps in [60.0, 25.0]) {
          final (bone, back) = _run(def, amp, fps);
          final why = '${def.name} loma $amp a $fps';
          expect(bone, lessThan(0.05), reason: 'pata: $why');
          expect(back, lessThan(0.45), reason: 'lomo: $why');
        }
      }
    }
  });

  test('un paso corto se suaviza entero; uno largo, casi nada', () {
    final p = StepPlanner(legCount: 4, legLength: 0.2);
    expect(p.softFor(0.1), 1);
    // El atraso queda en [swingLag] patas sin importar la zancada.
    for (final far in [0.5, 1.5, 4.0]) {
      expect(
        p.softFor(far) * 0.0962 * far,
        closeTo(StepPlanner.swingLag * 0.2, 1e-9),
      );
    }
  });

  test('corriendo se alcanza a todos (4,2 u/s) y nadie huye al paso', () {
    for (final d in _all) {
      expect(d.fleeSpeed, lessThan(4.2), reason: d.name);
      expect(d.fleeSpeed, greaterThan(d.walkSpeed * 1.8), reason: d.name);
    }
  });

  test('no desaparece junto al jugador aunque su casa quede lejos', () {
    for (final homeNear in [true, false]) {
      expect(WildSpawner.leaves(2, 36, homeNear: homeNear), isFalse);
      expect(WildSpawner.leaves(36, 36, homeNear: homeNear), isFalse);
      expect(WildSpawner.leaves(60, 36, homeNear: homeNear), isTrue);
    }
    expect(WildSpawner.leaves(43, 36, homeNear: false), isTrue);
  });

  test('dibujo simple: al saltar, las patas suben con el cuerpo', () {
    for (final d in [Animals.rabbit, Animals.fox]) {
      final parts = AnimalRig.parts[d.kind]!;
      final out = [for (final _ in parts) PartPose()];
      double gapAt(double gait) {
        AnimalRig.pose(d,
            len: 1,
            speed: d.fleeSpeed,
            gait: gait,
            headDown: 0,
            alertness: 0,
            t: 0,
            out: out);
        final body = out[0];
        var worst = -1.0;
        for (var i = 0; i < parts.length; i++) {
          if (parts[i].role != PartRole.leg) continue;
          final top = out[i].y + out[i].sy * math.cos(out[i].pitch);
          worst = math.max(worst, (body.y - body.sy) - top);
        }
        return worst;
      }

      for (var g = 0.0; g < 2; g += 0.05) {
        expect(gapAt(g), lessThan(0.02), reason: '${d.name} paso $g');
      }
    }
  });

  test('el ritmo de patas no se dispara', () {
    for (final d in _all) {
      final a = AnimalAgent(
          id: 1, def: d, home: Vector3(0, 100, 0), size: 1, seed: 1);
      expect(d.fleeSpeed / a.strideAt(d.fleeSpeed), lessThan(6.5),
          reason: d.name);
      expect(a.strideAt(d.walkSpeed * 0.3), closeTo(d.length * 1.4, 1e-9));
    }
  });
}
