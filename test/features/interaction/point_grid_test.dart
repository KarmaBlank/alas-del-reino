import 'dart:math' as math;

import 'package:alas_del_reino/features/interaction/domain/point_grid.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Rejilla del objetivo de la E (`recursos.md` §5.1).
void main() {
  test('encuentra todo lo que está en el radio, también con coordenadas '
      'negativas y del tamaño del planeta', () {
    final rand = math.Random(3);
    final grid = PointGrid<int>(4);
    final pts = <Vector3>[];
    final center = Vector3(-8000, 9000, -3500);
    for (var i = 0; i < 2000; i++) {
      final p = center +
          Vector3(rand.nextDouble() - 0.5, rand.nextDouble() - 0.5,
                  rand.nextDouble() - 0.5) *
              60;
      pts.add(p);
      grid.add(i, p);
    }
    expect(grid.length, 2000);
    for (var k = 0; k < 50; k++) {
      final at = pts[rand.nextInt(pts.length)] + Vector3(0.3, -0.2, 0.1);
      const r = 4.0;
      final seen = <int>{};
      grid.near(at, r, seen.add);
      for (var i = 0; i < pts.length; i++) {
        if (pts[i].distanceTo(at) <= r) expect(seen, contains(i));
      }
      // Mira pocas celdas, no todo.
      expect(seen.length, lessThan(pts.length ~/ 4));
    }
  });

  test('al limpiar no queda nada y se puede volver a llenar', () {
    final grid = PointGrid<String>(2)..add('a', Vector3(1, 1, 1));
    grid.clear();
    expect(grid.length, 0);
    final seen = <String>[];
    grid.near(Vector3(1, 1, 1), 3, seen.add);
    expect(seen, isEmpty);
    grid.add('b', Vector3(-1, -1, -1));
    grid.near(Vector3(0, 0, 0), 2, seen.add);
    expect(seen, ['b']);
  });
}
