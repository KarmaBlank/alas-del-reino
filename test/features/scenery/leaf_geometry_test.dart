import 'package:alas_del_reino/features/scenery/data/leaf_geometry.dart';
import 'package:flutter_test/flutter_test.dart';

/// Etapa 1 de la vegetación matemática (`scenery_v2.md` §26.1).
void main() {
  group('hoja paramétrica (§26.1)', () {
    test('cuesta pocos triángulos por especie', () {
      expect(buildLeaf(LeafParams.oak).triangleCount, 28);
      expect(buildLeaf(LeafParams.pointed).triangleCount, 20);
      expect(buildLeaf(LeafParams.needle, petiole: 0).triangleCount, 8);
    });

    test('el contorno nace y termina en punta, y es más ancho al medio', () {
      for (final k in LeafKind.values) {
        final p = LeafParams.of(k);
        expect(p.halfWidth(0), 0, reason: k.name);
        expect(p.halfWidth(1), 0, reason: k.name);
        expect(p.halfWidth(0.5), greaterThan(p.halfWidth(0.05)), reason: k.name);
      }
    });

    test('el roble tiene lóbulos: el borde sube y baja', () {
      final p = LeafParams.oak;
      var turns = 0;
      double? last;
      for (var i = 1; i < 100; i++) {
        final d = p.halfWidth((i + 1) / 100) - p.halfWidth(i / 100);
        if (last != null && d.sign != last.sign && d.abs() > 1e-6) turns++;
        last = d;
      }
      // Tres crestas: subir, bajar, subir… (5 cambios o más).
      expect(turns, greaterThanOrEqualTo(5));
      final pointed = LeafParams.pointed;
      expect(pointed.halfWidth(0.3) > pointed.halfWidth(0.9), isTrue);
    });

    test('la cara de arriba mira arriba y la mitad simétrica', () {
      for (final k in LeafKind.values) {
        final m = buildLeaf(LeafParams.of(k));
        var left = 0.0, right = 0.0;
        for (var i = 0; i < m.vertexCount; i++) {
          expect(m.normal(i).y, greaterThan(0), reason: k.name);
          final z = m.position(i).z;
          if (z < 0) left -= z;
          if (z > 0) right += z;
          // Largo 1 desde el origen (más el pecíolo).
          expect(m.position(i).x, inInclusiveRange(-0.2, 1.0001));
        }
        expect(left, closeTo(right, 1e-4), reason: k.name);
      }
    });

    test('el pliegue del nervio: las dos mitades inclinadas en V', () {
      final m = buildLeaf(LeafParams.pointed, petiole: 0);
      // Mismo punto del nervio, una normal por mitad, inclinadas hacia
      // lados opuestos.
      var opposite = false;
      for (var i = 0; i < m.vertexCount && !opposite; i++) {
        for (var j = i + 1; j < m.vertexCount; j++) {
          if (m.position(i).distanceTo(m.position(j)) < 1e-6 &&
              m.normal(i).z * m.normal(j).z < -0.01) {
            opposite = true;
            break;
          }
        }
      }
      expect(opposite, isTrue);
    });

    test('los triángulos miran arriba (orden antihorario)', () {
      for (final k in LeafKind.values) {
        final m = buildLeaf(LeafParams.of(k));
        for (var t = 0; t < m.indices.length; t += 3) {
          final a = m.position(m.indices[t]), b = m.position(m.indices[t + 1]);
          final c = m.position(m.indices[t + 2]);
          expect((b - a).cross(c - a).y, greaterThanOrEqualTo(-1e-9), reason: k.name);
        }
      }
    });
  });
}
