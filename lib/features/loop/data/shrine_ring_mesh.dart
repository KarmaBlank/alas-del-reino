import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../mount/data/mesh_arrays.dart';

/// Un anillo de piedra roto, de bloques sueltos (`santuarios_y_mazmorras.md`
/// §1.1): cada bloque es un tramo de arco con las orillas en chaflán; el
/// largo, el corrimiento y los que faltan salen del ruido de su número.
abstract final class ShrineRingMesh {
  /// [radius] al centro del bloque, [blocks] tramos, [thick] de alto y
  /// ancho; el eje es Y.
  static MeshArrays build(double radius, int blocks, double thick, int seed) {
    final m = MeshArrays();
    double n(int i, int salt) {
      final v = math.sin(i * 127.1 + salt * 311.7 + seed * 74.7) * 43758.5453;
      return v - v.floorToDouble();
    }

    final gap = 2 * math.pi / blocks;
    for (var i = 0; i < blocks; i++) {
      if (n(i, 1) < 0.14) continue; // se cayó
      final half = gap * (0.36 + 0.09 * n(i, 2));
      final mid = gap * i;
      final r = radius + (n(i, 3) - 0.5) * thick * 0.35;
      final y = (n(i, 4) - 0.5) * thick * 0.3;
      final w = thick * (0.85 + 0.3 * n(i, 5));
      final tone = 0.52 + 0.14 * n(i, 6);
      const cuts = 3;
      List<Vector3> section(double t) {
        final a = mid + half * t;
        // Las puntas del bloque, un poco más angostas.
        final k = t.abs() > 0.99 ? 0.8 : 1.0;
        final h = w * 0.5 * k, c = h * 0.45;
        Vector3 at(double dr, double dy) =>
            Vector3((r + dr) * math.cos(a), y + dy, (r + dr) * math.sin(a));
        return [
          at(h, -c), at(h, c), at(c, h), at(-c, h), //
          at(-h, c), at(-h, -c), at(-c, -h), at(c, -h),
        ];
      }

      Vector3 col(double k) =>
          Vector3(tone * k, tone * 0.97 * k, tone * 0.9 * k);
      final rings = [
        for (var j = 0; j <= cuts; j++) section(-1 + 2 * j / cuts),
      ];
      for (var j = 0; j < cuts; j++) {
        for (var k = 0; k < 8; k++) {
          final a = rings[j][k], b = rings[j][(k + 1) % 8];
          final c = rings[j + 1][(k + 1) % 8], d = rings[j + 1][k];
          // La cara de adentro lleva una veta clara: el hilo del telar.
          final s = k == 4 ? col(1.45) : col(1);
          m
            ..tri(a, b, c, s, s, s)
            ..tri(a, c, d, s, s, s);
        }
      }
      for (var k = 1; k < 7; k++) {
        final e = col(0.8);
        m
          ..tri(rings[0][0], rings[0][k + 1], rings[0][k], e, e, e)
          ..tri(rings[cuts][0], rings[cuts][k], rings[cuts][k + 1], e, e, e);
      }
    }
    return m;
  }
}
