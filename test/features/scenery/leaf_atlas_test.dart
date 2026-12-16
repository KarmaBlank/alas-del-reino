import 'dart:math' as math;

import 'package:alas_del_reino/features/scenery/data/leaf_atlas.dart';
import 'package:alas_del_reino/features/scenery/data/leaf_geometry.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Atlas de matas (`scenery_v2.md` §26.5).
void main() {
  group('atlas de matas (§26.5)', () {
    final a = buildClumpAtlas(LeafKind.oak, size: 512);

    test('4 matas, alfa SDF (borde en 0,5) y cada plano bien lleno', () {
      expect(a.variants, 4);
      final cell = a.size ~/ a.tiles;
      for (var v = 0; v < 4; v++) {
        var on = 0;
        for (var y = 0; y < cell; y++) {
          for (var x = 0; x < cell; x++) {
            final o = (((v ~/ a.tiles) * cell + y) * a.size + (v % a.tiles) * cell + x) * 4;
            if (a.rgba[o + 3] >= 128) on++;
          }
        }
        // Contra el área del plano (el contorno), no de la casilla: lo que
        // cuesta es el plano sin hojas.
        final poly = a.outlines[v];
        var area = 0.0;
        for (var k = 0; k < poly.length; k++) {
          area += poly[k].cross(poly[(k + 1) % poly.length]);
        }
        area = area.abs() / 2;
        expect(on / (cell * cell) / area, inInclusiveRange(0.5, 0.95),
            reason: 'mata $v');
      }
    });

    test('hojas sueltas (§3.9): 8 casillas, hexágono ajustado y bien lleno', () {
      expect(a.leafVariants, 8);
      final cell = a.size ~/ a.tiles;
      bool inside(List<Vector2> poly, Vector2 p) {
        for (var k = 0; k < poly.length; k++) {
          final e = poly[(k + 1) % poly.length] - poly[k];
          if (e.cross(p - poly[k]) < -1e-9) return false;
        }
        return true;
      }

      for (var i = 0; i < a.leafVariants; i++) {
        final v = a.leafTile(i);
        final poly = a.outlines[v];
        expect(poly, hasLength(outlineSides));
        var on = 0, out = 0;
        for (var y = 0; y < cell; y++) {
          for (var x = 0; x < cell; x++) {
            final o = (((v ~/ a.tiles) * cell + y) * a.size + (v % a.tiles) * cell + x) * 4;
            if (a.rgba[o + 3] < 128) continue;
            if (!inside(poly, Vector2((x + 0.5) / cell, (y + 0.5) / cell))) out++;
            on++;
          }
        }
        expect(out, 0, reason: 'hoja $i fuera de su hexágono');
        var area = 0.0;
        for (var k = 0; k < poly.length; k++) {
          area += poly[k].cross(poly[(k + 1) % poly.length]);
        }
        area = area.abs() / 2;
        // El hexágono pinta poco hueco: la hoja cubre al menos el 50 %.
        expect(on / (cell * cell) / area, greaterThan(0.5), reason: 'hoja $i');
      }
    });

    test('el contorno abraza todas las hojas', () {
      final cell = a.size ~/ a.tiles;
      for (var v = 0; v < 4; v++) {
        final poly = a.outlines[v];
        expect(poly, hasLength(outlineSides));
        for (var y = 0; y < cell; y++) {
          for (var x = 0; x < cell; x++) {
            final o = (((v ~/ a.tiles) * cell + y) * a.size + (v % a.tiles) * cell + x) * 4;
            if (a.rgba[o + 3] < 128) continue;
            final p = Vector2((x + 0.5) / cell, (y + 0.5) / cell);
            for (var k = 0; k < poly.length; k++) {
              final e = poly[(k + 1) % poly.length] - poly[k];
              expect(e.cross(p - poly[k]), greaterThanOrEqualTo(-1e-6));
            }
          }
        }
      }
    });

    test('matas de 15 a 20 hojas en filotaxis', () {
      final rng = math.Random(3);
      final leaves = clumpLeaves(18, rng);
      expect(leaves, hasLength(18));
      // Las del borde, más bajas que las del centro (un montoncito).
      final outer = leaves.first, inner = leaves.last;
      expect(outer.base.y, lessThan(inner.base.y));
    });

    test('el alfa sube hacia el centro de cada hoja y el umbral sube de canto', () {
      var deep = 0;
      for (var i = 3; i < a.rgba.length; i += 4) {
        if (a.rgba[i] > 240) deep++;
      }
      expect(deep, greaterThan(100));
      expect(erosionThreshold(1), closeTo(0.5, 1e-9));
      // De canto no queda nada (ni el corazón de alpha 1).
      expect(erosionThreshold(0), greaterThan(1));
      expect(erosionThreshold(0.3), inExclusiveRange(0.5, 1));
    });
  });
}
