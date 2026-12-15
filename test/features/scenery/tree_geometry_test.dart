import 'package:alas_del_reino/features/scenery/data/leaf_atlas.dart';
import 'package:alas_del_reino/features/scenery/data/leaf_geometry.dart';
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

  group('árbol con copa de planos (§26.5)', () {
    final atlas = buildClumpAtlas(LeafKind.oak, size: 256);
    for (var seed = 1; seed <= 3; seed++) {
      test('semilla $seed: topes, planos de 6 triángulos y UV dentro del atlas', () {
        final t = buildCardTree(seed, atlas);
        expect(t.lod0.faces, lessThanOrEqualTo(treeBudget.lod0));
        expect(t.lod1.faces, lessThanOrEqualTo(treeBudget.lod1));
        final copa0 = t.lod0.part('copa'), copa1 = t.lod1.part('copa');
        // Cada plano: 6 caras y sus 6 de atrás.
        expect(t.lod0.twins * 2, copa0.triangles);
        expect(copa0.triangles % 12, 0);
        expect(copa0.triangles ~/ 12, inInclusiveRange(25, 80));
        expect(copa1.triangles ~/ 12, lessThan(copa0.triangles ~/ 12));
        final uv = t.lod0.mesh.uvs;
        for (var i = copa0.start; i < copa0.end; i++) {
          final v = t.lod0.mesh.indices[i];
          expect(uv[v * 2], inInclusiveRange(0.0, 1.0));
          expect(uv[v * 2 + 1], inInclusiveRange(0.0, 1.0));
        }
      });
    }
  });
}
