import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/data/creature_mesh.dart';
import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/leg_ik.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_regions.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `criaturas.md` §16: el resto del Códice.
void main() {
  final made = [
    for (final s in codexSpecies)
      if (s.implemented && s.plan != BodyPlan.bird) s,
  ];

  test('13 familias: 11 especies cada una (#001–#143), todas con tierra', () {
    for (final f in CreatureFamilyId.values) {
      final list = codexSpecies.where((s) => s.family == f).toList();
      expect(list.length, 11, reason: f.name);
      expect(CreatureRegions.homes[f], isNotEmpty, reason: f.name);
      expect(list.every((s) => s.habitats.isNotEmpty), isTrue);
      // Cada familia nueva tiene al menos una montura.
      if (f.index >= CreatureFamilyId.frost.index) {
        expect(list.any((s) => s.rideable), isTrue, reason: f.name);
      }
    }
  });

  test('las crías crecen hacia una especie de su familia', () {
    for (final s in codexSpecies) {
      final a = s.adult;
      if (a == null) continue;
      final adult = speciesByNumber(a)!;
      expect(adult.family, s.family, reason: s.name);
      expect(adult.maxSize, greaterThan(s.maxSize), reason: s.name);
    }
  });

  test('cada especie arma su cuerpo y su malla, dentro del presupuesto', () {
    var biggest = 0;
    for (final s in made) {
      final g = CreatureGenome(s, 11);
      final near = CreatureMesh(g);
      final far = CreatureMesh(g, reduced: true);
      final tris = near.main.triangleCount + near.glow.triangleCount;
      final farTris = far.main.triangleCount + far.glow.triangleCount;
      biggest = math.max(biggest, tris);
      expect(tris, lessThanOrEqualTo(6500), reason: s.name);
      expect(farTris, lessThan(tris), reason: s.name);
      expect(near.body.joints.length, lessThanOrEqualTo(64), reason: s.name);
    }
    // ignore: avoid_print
    print('${made.length} especies; la malla más grande: $biggest triángulos');
  });

  test('cada especie camina y corre sin romperse (nada de NaN ni saltos)', () {
    for (final s in made) {
      final b = CreatureBody(CreatureGenome(s, 5), position: Vector3.zero());
      final v = s.legCount > 0 ? 2.2 : 1.0;
      for (var i = 0; i < 150; i++) {
        b.desiredVelocity.setValues(0, 0, (i < 90 ? 1 : v) * s.maxSize);
        b.step(1 / 60);
      }
      for (var k = 0; k < b.frames.length; k++) {
        expect(b.frames[k].isFinite, isTrue, reason: s.name);
      }
      final c = b.center;
      for (var j = 0; j < b.joints.length; j++) {
        final p = Vector3(b.frames[j * 12], b.frames[j * 12 + 1],
            b.frames[j * 12 + 2]);
        expect(p.distanceTo(c), lessThan(s.maxSize * 6 + 1),
            reason: '${s.name}: articulación $j');
      }
    }
  });

  test('alas de plumas: plegadas quietas, abiertas al galope', () {
    final s = speciesByNumber(68)!; // Caballo alado
    expect(s.wings, isTrue);
    final b = CreatureBody(CreatureGenome(s, 3), position: Vector3.zero());
    final wing = b.joints.indexWhere(
      (j) => j.kind == JointKind.wing && j.side == 1,
    );
    expect(wing, greaterThan(0));
    double outward() {
      final z = Vector3(b.frames[wing * 12 + 9], b.frames[wing * 12 + 10],
          b.frames[wing * 12 + 11]);
      final right = Vector3(0, 1, 0).cross(b.forward)..normalize();
      return z.dot(right);
    }

    for (var i = 0; i < 60; i++) {
      b.step(1 / 60);
    }
    final rest = outward();
    for (var i = 0; i < 180; i++) {
      b.desiredVelocity.setValues(0, 0, 4 * s.maxSize);
      b.step(1 / 60);
    }
    expect(outward(), greaterThan(rest + 0.3));
  });

  test('a saltos: al trotar van juntas las traseras', () {
    final p = StepPlanner(legCount: 4, legLength: 1, bounds: true)
      ..gait = Gait.trot;
    expect(p.blockers(2), [0, 1]);
    final q = StepPlanner(legCount: 4, legLength: 1)..gait = Gait.trot;
    expect(q.blockers(2), [0, 3]);
  });

  test('la variante rara sin paleta propia sale clara y dorada', () {
    final s = speciesByNumber(35)!;
    expect(s.rarePalette, isNull);
    for (var seed = 0; seed < 4000; seed++) {
      final g = CreatureGenome(s, seed);
      if (!g.rare) continue;
      expect(g.palette.base, isNot(s.palette.base));
      expect(g.palette.glow, isNotNull);
      return;
    }
    fail('ninguna rara en 4000 semillas');
  });
}
