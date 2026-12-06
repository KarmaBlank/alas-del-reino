import 'package:alas_del_reino/features/creatures/data/creature_mesh.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  for (final s in codexSpecies.where(
    (s) => s.implemented && s.plan != BodyPlan.bird,
  )) {
    test('#${s.number} ${s.name}: malla dentro del presupuesto (§10.2)', () {
      for (final seed in [0, 7, 99]) {
        final g = CreatureGenome(s, seed);
        final a = CreatureMesh(g);
        final b = CreatureMesh(g, reduced: true);
        final tris = a.main.triangleCount + a.glow.triangleCount;
        expect(tris, inInclusiveRange(900, 5000));
        expect(
          b.main.triangleCount + b.glow.triangleCount,
          lessThan(tris + 1),
        );
        final joints = a.body.joints.length;
        expect(a.main.jointOfVertex.every((j) => j >= 0 && j < joints), isTrue);
        expect(a.main.positions.every((v) => v.isFinite), isTrue);
        final inter = a.main.interleaved();
        expect(inter.length, a.main.vertexCount * 26);
      }
    });
  }
}
