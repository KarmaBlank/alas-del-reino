import 'package:alas_del_reino/features/scenery/data/tree_geometry.dart';
import 'package:flutter_test/flutter_test.dart';

/// Etapa 4 de la vegetación matemática (`scenery_v2.md` §26.4).
void main() {
  group('árbol de hoja (§26.4)', () {
    for (var seed = 1; seed <= 4; seed++) {
      test('semilla $seed: entra en los topes y las partes cubren la malla', () {
        final t = buildTree(seed);
        expect(t.lod0.mesh.triangleCount, lessThanOrEqualTo(treeBudget.lod0));
        expect(t.lod1.mesh.triangleCount, lessThanOrEqualTo(treeBudget.lod1));
        for (final lod in [t.lod0, t.lod1]) {
          // Partes en orden, contiguas y sin huecos: la tala parte por
          // rangos de índices.
          expect(lod.parts.map((p) => p.name),
              ['tocon', 'tronco', 'ramas', 'raices', 'copa']);
          var at = 0;
          for (final p in lod.parts) {
            expect(p.start, at);
            at = p.end;
          }
          expect(at, lod.mesh.indices.length);
          expect(lod.part('tocon').triangles, greaterThan(0));
          expect(lod.part('copa').triangles, greaterThan(lod.mesh.triangleCount ~/ 2));
        }
      });
    }
    test('misma semilla, misma malla', () {
      expect(buildTree(3).lod0.mesh.positions, buildTree(3).lod0.mesh.positions);
    });
  });
}
