import 'package:alas_del_reino/features/scenery/data/mesh_arrays.dart';
import 'package:alas_del_reino/features/scenery/data/plant_generator.dart';
import 'package:alas_del_reino/features/scenery/data/tree_geometry.dart';
import 'package:flutter_test/flutter_test.dart';

/// Roble facetado (§3.16 de vegetacion_matematica.md).
void main() {
  for (final seed in [1, 3, 11]) {
    test('roble facetado $seed: copa sin recorte, vértices compartidos', () {
      final t = buildFacetTree(seed);
      final card = buildPlant(PlantKind.oak, seed, 0);
      for (final lod in [t.lod0, t.lod1]) {
        final m = lod.mesh;
        final copa = lod.part('copa');
        final seen = <int>{};
        for (var k = copa.start; k < copa.end; k++) {
          seen.add(m.indices[k]);
        }
        expect(seen, isNotEmpty);
        for (final i in seen) {
          // Marca de pieza facetada; uv = fase y peso del vaivén, en 0..1.
          expect(m.colors[i * 4 + 3], closeTo(SurfaceMark.facetLeaves, 1e-4));
          expect(m.uvs[i * 2], inInclusiveRange(0.0, 1.0));
          expect(m.uvs[i * 2 + 1], inInclusiveRange(0.0, 1.0));
        }
        // Vértices compartidos: menos vértices que triángulos en la copa.
        expect(seen.length, lessThan(copa.triangles));
      }
      // Más barato que el roble de planos de cerca (triángulos y memoria).
      int bytes(MeshArrays m) => m.vertexCount * 48 + m.indices.length * 4;
      expect(t.lod0.mesh.triangleCount, lessThan(card.lod0.triangleCount));
      expect(bytes(t.lod0.mesh), lessThan(bytes(card.lod0)));
      // El tronco es el del roble de planos: la tala corta lo mismo.
      expect(t.lod0.part('tocon').triangles, greaterThan(0));
    });
  }
}
