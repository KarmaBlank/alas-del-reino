import 'dart:math' as math;

import 'package:alas_del_reino/features/scenery/data/leaf_atlas.dart';
import 'package:alas_del_reino/features/scenery/data/leaf_geometry.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Atlas de matas (`scenery_v2.md` §26.5).
void main() {
  group('atlas de matas (§26.5)', () {
    final a = buildClumpAtlas(LeafKind.oak, size: 256);

    test('4 matas, alfa de recorte (0 o 255) y cada casilla bien llena', () {
      expect(a.variants, 4);
      final cell = a.size ~/ a.tiles;
      for (var v = 0; v < 4; v++) {
        var on = 0;
        for (var y = 0; y < cell; y++) {
          for (var x = 0; x < cell; x++) {
            final o = (((v ~/ 2) * cell + y) * a.size + (v % 2) * cell + x) * 4;
            final alpha = a.rgba[o + 3];
            expect(alpha == 0 || alpha == 255, isTrue);
            if (alpha == 255) on++;
          }
        }
        expect(on / (cell * cell), inInclusiveRange(0.45, 0.9), reason: 'mata $v');
      }
    });

    test('el contorno abraza todas las hojas', () {
      final cell = a.size ~/ a.tiles;
      for (var v = 0; v < 4; v++) {
        final poly = a.outlines[v];
        expect(poly, hasLength(outlineSides));
        for (var y = 0; y < cell; y++) {
          for (var x = 0; x < cell; x++) {
            final o = (((v ~/ 2) * cell + y) * a.size + (v % 2) * cell + x) * 4;
            if (a.rgba[o + 3] == 0) continue;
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
  });
}
