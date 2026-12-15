import 'package:alas_del_reino/features/scenery/data/cluster_geometry.dart';
import 'package:alas_del_reino/features/scenery/data/leaf_geometry.dart';
import 'package:alas_del_reino/features/scenery/data/mesh_arrays.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Etapa 2 de la vegetación matemática (`scenery_v2.md` §26.2).
void main() {
  group('ramita y roseta (§26.2)', () {
    test('la ramita reparte las hojas por el ángulo áureo', () {
      final leaves = twigLeaves(start: Vector3.zero(), dir: Vector3(1, 0, 0), count: 6);
      expect(leaves, hasLength(7));
      // De a lo largo del tallo, hacia la punta.
      for (var i = 1; i < 6; i++) {
        expect(leaves[i].base.x, greaterThan(leaves[i - 1].base.x));
      }
      // Hojas sucesivas hacia lados distintos (no todas en fila).
      final sides = {for (final l in leaves.take(6)) l.axis.z.sign};
      expect(sides, containsAll([1.0, -1.0]));
      // Más chicas en la base que al medio.
      expect(leaves[0].size, lessThan(leaves[3].size));
    });

    test('la roseta: verticilos cada vez más chicos y más parados', () {
      final leaves = rosetteLeaves(center: Vector3.zero(), rings: const [8, 6, 5]);
      expect(leaves, hasLength(19));
      expect(leaves.first.size, greaterThan(leaves.last.size));
      expect(leaves.last.axis.y, greaterThan(leaves.first.axis.y));
    });

    test('appendLeaf conserva los triángulos de la hoja', () {
      final leaf = buildLeaf(LeafParams.pointed);
      final b = MeshBuilder();
      appendLeaf(b, leaf, LeafPlacement(Vector3(1, 2, 3), Vector3(0, 0, 1), Vector3(0, 1, 0), 2));
      expect(b.build().triangleCount, leaf.triangleCount);
    });
  });

  group('racimo fusionado (§26.2)', () {
    for (final k in [LeafKind.oak, LeafKind.pointed]) {
      test('${k.name}: cada LOD en su tope y con menos que el anterior', () {
        for (var seed = 1; seed <= 4; seed++) {
          final c = buildCluster(k, seed);
          final n = [c.lod0.triangleCount, c.lod1.triangleCount, c.lod2.triangleCount];
          for (var l = 0; l < 3; l++) {
            expect(n[l], lessThanOrEqualTo(clusterBudget[l]), reason: 'lod$l');
          }
          expect(n[0], greaterThan(n[1]));
          expect(n[1], greaterThan(n[2]));
          // LOD0 aprovecha casi todo el tope (hojas, no casco solo).
          expect(n[0], greaterThan(clusterBudget[0] * 0.8));
        }
      });
    }

    test('misma semilla, mismo racimo; otra semilla, otro', () {
      final a = buildCluster(LeafKind.oak, 3), b = buildCluster(LeafKind.oak, 3);
      final c = buildCluster(LeafKind.oak, 4);
      expect(a.lod0.positions, b.lod0.positions);
      expect(a.lod0.positions, isNot(c.lod0.positions));
    });

    test('luz de racimo: la normal mira afuera de la envolvente', () {
      final c = buildCluster(LeafKind.oak, 1);
      final m = c.lod0;
      var out = 0;
      for (var i = 0; i < m.vertexCount; i++) {
        if (m.normal(i).dot(m.position(i) - c.center) > 0) out++;
      }
      expect(out / m.vertexCount, greaterThan(0.9));
    });

    test('rayo contra triángulo (Möller–Trumbore)', () {
      final a = Vector3(0, 0, 1), b = Vector3(1, 0, 1), c = Vector3(0, 1, 1);
      expect(rayHitsTriangle(Vector3(0.2, 0.2, 0), Vector3(0, 0, 1), a, b, c), isTrue);
      expect(rayHitsTriangle(Vector3(0.2, 0.2, 0), Vector3(0, 0, -1), a, b, c), isFalse);
      expect(rayHitsTriangle(Vector3(0.9, 0.9, 0), Vector3(0, 0, 1), a, b, c), isFalse);
    });
  });
}
