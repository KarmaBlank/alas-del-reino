import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import 'village_mesh_builder.dart';

/// Bocanada de humo y punto de luz lejano (`aldeas_y_liga.md` §14.5):
/// mallas de radio 1 para una `InstancedMesh` cada una. Facetadas, como
/// todo el mundo.
class SmokeMesh {
  /// Icosaedro (20 caras), barato: blanco cálido arriba y gris azulado
  /// abajo (el sol dorado y la sombra azul de las nubes). Se dibuja chico
  /// y translúcido.
  static VillageMesh puff() {
    final tris = _icosphere(0);
    const top = [1.0, 0.97, 0.9], bottom = [0.62, 0.68, 0.8];
    return _faceted(tris, (y) {
      final t = (y * 0.5 + 0.5).clamp(0.0, 1.0);
      return [
        for (var i = 0; i < 3; i++) bottom[i] + (top[i] - bottom[i]) * t,
      ];
    });
  }

  /// Octaedro blanco (8 caras): la luz de una casa, vista de lejos.
  static VillageMesh light() => _faceted(_icosphere(0, octa: true), (_) {
    return const [1.0, 1.0, 1.0];
  });

  static List<List<Vector3>> _icosphere(int subdiv, {bool octa = false}) {
    List<List<Vector3>> tris;
    if (octa) {
      final p = [
        Vector3(1, 0, 0), Vector3(-1, 0, 0), Vector3(0, 1, 0),
        Vector3(0, -1, 0), Vector3(0, 0, 1), Vector3(0, 0, -1),
      ];
      tris = [
        for (final y in [2, 3])
          for (final (a, b) in [(0, 4), (4, 1), (1, 5), (5, 0)])
            [p[y], p[a], p[b]],
      ];
    } else {
      final t = (1 + math.sqrt(5)) / 2;
      final v = [
        Vector3(-1, t, 0), Vector3(1, t, 0), Vector3(-1, -t, 0),
        Vector3(1, -t, 0), Vector3(0, -1, t), Vector3(0, 1, t),
        Vector3(0, -1, -t), Vector3(0, 1, -t), Vector3(t, 0, -1),
        Vector3(t, 0, 1), Vector3(-t, 0, -1), Vector3(-t, 0, 1),
      ]..forEach((e) => e.normalize());
      const f = [
        [0, 11, 5], [0, 5, 1], [0, 1, 7], [0, 7, 10], [0, 10, 11],
        [1, 5, 9], [5, 11, 4], [11, 10, 2], [10, 7, 6], [7, 1, 8],
        [3, 9, 4], [3, 4, 2], [3, 2, 6], [3, 6, 8], [3, 8, 9],
        [4, 9, 5], [2, 4, 11], [6, 2, 10], [8, 6, 7], [9, 8, 1],
      ];
      tris = [
        for (final i in f) [v[i[0]], v[i[1]], v[i[2]]],
      ];
    }
    for (var s = 0; s < subdiv; s++) {
      final next = <List<Vector3>>[];
      for (final t in tris) {
        final ab = ((t[0] + t[1]) * 0.5)..normalize();
        final bc = ((t[1] + t[2]) * 0.5)..normalize();
        final ca = ((t[2] + t[0]) * 0.5)..normalize();
        next
          ..add([t[0], ab, ca])
          ..add([t[1], bc, ab])
          ..add([t[2], ca, bc])
          ..add([ab, bc, ca]);
      }
      tris = next;
    }
    return tris;
  }

  static VillageMesh _faceted(
    List<List<Vector3>> tris,
    List<double> Function(double y) color,
  ) {
    final pos = <double>[], nor = <double>[], col = <double>[];
    final idx = <int>[];
    for (final t in tris) {
      var a = t[0], b = t[1], c = t[2];
      final n = (b - a).cross(c - a)..normalize();
      final mid = (a + b + c) / 3;
      if (n.dot(mid) < 0) {
        final tmp = b;
        b = c;
        c = tmp;
        n.negate();
      }
      final k = color(mid.y);
      final first = pos.length ~/ 3;
      for (final p in [a, b, c]) {
        pos.addAll([p.x, p.y, p.z]);
        nor.addAll([n.x, n.y, n.z]);
        col.addAll([k[0], k[1], k[2], 1]);
      }
      idx.addAll([first, first + 1, first + 2]);
    }
    return VillageMesh(
      positions: Float32List.fromList(pos),
      normals: Float32List.fromList(nor),
      colors: Float32List.fromList(col),
      uvs: Float32List(pos.length ~/ 3 * 2),
      indices: Uint32List.fromList(idx),
    );
  }
}
