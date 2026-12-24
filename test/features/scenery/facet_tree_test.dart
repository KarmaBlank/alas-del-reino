import 'package:alas_del_reino/features/scenery/data/mesh_arrays.dart';
import 'package:alas_del_reino/features/scenery/data/plant_generator.dart';
import 'package:alas_del_reino/features/scenery/data/tree_geometry.dart';
import 'package:flutter_test/flutter_test.dart';

/// Roble facetado (§3.16 de vegetacion_matematica.md).
void main() {
  for (final seed in [1, 3, 11]) {
    test('roble facetado $seed: copa sin recorte, vértices compartidos', () {
      final t = buildFacetTree(seed);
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
      // Más barato que el roble de planos de cerca (§3.16: 2 236–2 357
      // triángulos y 102–107 KB).
      int bytes(MeshArrays m) => m.vertexCount * 48 + m.indices.length * 4;
      expect(t.lod0.mesh.triangleCount, lessThan(2236));
      expect(bytes(t.lod0.mesh), lessThan(102 * 1024));
      // El tronco es el del roble de planos: la tala corta lo mismo.
      expect(t.lod0.part('tocon').triangles, greaterThan(0));
    });

    test('el roble del juego es el facetado $seed', () {
      final p = buildPlant(PlantKind.oak, seed, 0);
      var facets = 0;
      for (var i = 0; i < p.lod0.vertexCount; i++) {
        final a = p.lod0.colors[i * 4 + 3];
        expect(SurfaceMark.isCard(a), isFalse);
        if ((a - SurfaceMark.facetLeaves).abs() < 1e-4) facets++;
      }
      expect(facets, greaterThan(100));
      expect(p.masses, inInclusiveRange(5, 8));
    });
  }

  for (final (seed, variant) in [(1, 0), (3, 1)]) {
    test('pino facetado $seed/$variant: los pisos del de frondas, sin recorte', () {
      final f = buildFacetPine(seed, variant);
      // Es el pino del juego, con la silueta del de frondas: sus pisos
      // y sus medidas.
      final m0 = measurePlant(PlantKind.pine, seed, variant);
      expect(buildPlant(PlantKind.pine, seed, variant).lod0.positions,
          f.lod0.positions);
      expect(f.tiers, inInclusiveRange(12, 18));
      expect(f.crownRadii, m0.crownRadii);
      for (final m in [f.lod0, f.lod1]) {
        var leaves = 0;
        for (var i = 0; i < m.vertexCount; i++) {
          final a = m.colors[i * 4 + 3];
          if (a > 0.8 && a < 0.97) {
            expect(a, closeTo(SurfaceMark.facetLeaves, 1e-4));
            leaves++;
          }
        }
        expect(leaves, greaterThan(0));
      }
      // Costo parecido al de frondas de cerca (§3.16: 1 176–1 216
      // triángulos, ≤ 1,5×) y menos memoria de lejos (89–90 KB).
      int bytes(MeshArrays m) => m.vertexCount * 48 + m.indices.length * 4;
      expect(f.lod0.triangleCount, lessThan(1176 * 1.5));
      expect(bytes(f.lod1), lessThan(89 * 1024));
    });
  }

  for (final kind in [PlantKind.birch, PlantKind.tallForest, PlantKind.willow]) {
    for (final (seed, variant) in [(1, 0), (3, 1)]) {
      test('${kind.name} facetado $seed/$variant: las masas de siempre, sin recorte',
          () {
        final f = buildFacetPlant(kind, seed, variant);
        // Es el árbol del juego, con las medidas de su especie.
        expect(buildPlant(kind, seed, variant).lod0.positions, f.lod0.positions);
        expect(f.masses, greaterThan(0));
        expect(f.crownRadii, measurePlant(kind, seed, variant).crownRadii);
        for (final m in [f.lod0, f.lod1]) {
          var leaves = 0;
          for (var i = 0; i < m.vertexCount; i++) {
            final a = m.colors[i * 4 + 3];
            if (a > 0.8 && a < 0.97) {
              expect(a, closeTo(SurfaceMark.facetLeaves, 1e-4));
              leaves++;
            }
          }
          expect(leaves, greaterThan(0));
        }
        // Contra el de tarjetas (§3.16, el más grande de cada especie):
        // memoria ≤ 1,3× y LOD1 ≤ 1,8×.
        int bytes(MeshArrays m) => m.vertexCount * 48 + m.indices.length * 4;
        final (kb, tri1) = switch (kind) {
          PlantKind.birch => (87, 292),
          PlantKind.tallForest => (104, 372),
          _ => (117, 424),
        };
        expect(bytes(f.lod0), lessThan(kb * 1024 * 1.3));
        expect(f.lod1.triangleCount, lessThan(tri1 * 1.8));
      });
    }
  }
}
