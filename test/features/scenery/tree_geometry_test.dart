import 'package:vector_math/vector_math.dart';
import 'package:alas_del_reino/features/scenery/data/mesh_arrays.dart';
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
      test('semilla $seed: topes, planos de outlineSides−2 triángulos y UV dentro del atlas', () {
        final t = buildCardTree(seed, atlas);
        expect(t.lod0.faces, lessThanOrEqualTo(treeBudget.lod0));
        expect(t.lod1.faces, lessThanOrEqualTo(treeBudget.lod1));
        // Ramitas (§3.12): solo en el LOD0, con su tope.
        expect(t.lod0.twigFaces, inInclusiveRange(1, maxTwigFaces));
        expect(t.lod1.twigFaces, 0);
        final copa0 = t.lod0.part('copa'), copa1 = t.lod1.part('copa');
        // Cada plano: sus caras y las de atrás.
        const per = (outlineSides - 2) * 2;
        expect(t.lod0.twins * 2, copa0.triangles);
        expect(copa0.triangles % per, 0);
        expect(copa0.triangles ~/ per, inInclusiveRange(40, 120));
        expect(copa1.triangles ~/ per, lessThan(copa0.triangles ~/ per));
        // Las matas miran a la cámara (§3.10 de vegetacion_matematica.md):
        // cada una en su centro, y abierta hacia cualquier vista queda de
        // frente a ella.
        final m = t.lod0.mesh, uv = m.uvs;
        Vector3 at(MeshArrays mm, int v) => Vector3(mm.positions[v * 3],
            mm.positions[v * 3 + 1], mm.positions[v * 3 + 2]);
        for (final view in [Vector3(1, 0.2, 0.3), Vector3(-0.4, 0.1, -1)]) {
          view.normalize();
          final open = expandBillboards(m, view, atlas.tiles);
          for (var i = copa0.start; i < copa0.end; i += 3) {
            final ix = [for (var k = 0; k < 3; k++) m.indices[i + k]];
            expect(at(m, ix[0]).distanceTo(at(m, ix[1])), lessThan(1e-5));
            final fn = (at(open, ix[1]) - at(open, ix[0]))
                .cross(at(open, ix[2]) - at(open, ix[0]));
            if (fn.length2 < 1e-12) continue;
            expect(fn.normalized().dot(view).abs(), greaterThan(0.999));
            for (final v in ix) {
              expect(cardAtlasCoord(uv[v * 2]), inInclusiveRange(0.0, 1.0));
              expect(cardAtlasCoord(uv[v * 2 + 1]), inInclusiveRange(0.0, 1.0));
            }
          }
        }
        // Las hojas sueltas (§3.9): la parte entera es la normal del plano
        // (la del triángulo, salvo el redondeo de 64 pasos).
        final hojas = t.lod0.part('hojas');
        for (var i = hojas.start; i < hojas.end; i += 3) {
          final ix = [for (var k = 0; k < 3; k++) m.indices[i + k]];
          final fn = (at(m, ix[1]) - at(m, ix[0])).cross(at(m, ix[2]) - at(m, ix[0]));
          if (fn.length2 < 1e-12) continue;
          for (final v in ix) {
            expect(unpackCardNormal(uv[v * 2], uv[v * 2 + 1]).dot(fn.normalized()).abs(),
                greaterThan(0.98));
          }
        }
      });
    }
  });
}
