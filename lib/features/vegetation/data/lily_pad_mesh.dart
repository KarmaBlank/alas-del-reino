import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../mount/data/mesh_arrays.dart';

/// Mallas de los nenúfares (`water.md` §13.3), facetadas, de radio 1 en
/// el plano XZ (se escalan por hoja), +Y hacia arriba.
abstract final class LilyPadMesh {
  /// La hoja: disco de 12 caras con su muesca, apenas abombado (el centro
  /// 6 % más alto) y el borde algo más oscuro. Por las dos caras (se ve
  /// desde abajo al bucear).
  static MeshArrays pad() {
    final m = MeshArrays();
    const segs = 12;
    const notch = 0.55; // ancho de la muesca (rad)
    final center = Vector3(0, 0.06, 0);
    final mid = Vector3(0.24, 0.5, 0.17), rim = Vector3(0.17, 0.38, 0.13);
    final heart = Vector3(0.3, 0.56, 0.2);
    final a0 = notch / 2, span = 2 * math.pi - notch;
    Vector3 at(int k, double r) {
      final a = a0 + span * k / segs;
      return Vector3(math.cos(a) * r, 0.03 * (1 - r), math.sin(a) * r);
    }
    for (var k = 0; k < segs; k++) {
      final i0 = at(k, 0.55), i1 = at(k + 1, 0.55);
      final o0 = at(k, 1), o1 = at(k + 1, 1);
      final shade = k.isEven ? mid : mid * 0.92;
      m.tri2(center, i1, i0, heart, shade, shade);
      m.tri2(i0, i1, o1, shade, shade, rim);
      m.tri2(i0, o1, o0, shade, rim, rim);
    }
    return m;
  }

  /// La flor: 6 pétalos blancos con punta rosa alrededor de un centro
  /// amarillo; se apoya en el centro de la hoja.
  static MeshArrays flower() {
    final m = MeshArrays();
    final base = Vector3(0, 0.05, 0);
    final white = Vector3(0.95, 0.92, 0.94), pink = Vector3(0.95, 0.62, 0.78);
    final yellow = Vector3(0.98, 0.84, 0.3);
    for (var ring = 0; ring < 2; ring++) {
      final lean = ring == 0 ? 0.55 : 0.32;
      final len = ring == 0 ? 0.5 : 0.38;
      for (var k = 0; k < 6; k++) {
        final a = (k + 0.5 * ring) * math.pi / 3;
        final d = Vector3(math.cos(a), 0, math.sin(a));
        final side = Vector3(-d.z, 0, d.x);
        final tip = base + d * (len * lean) + Vector3(0, len * (1 - lean * 0.6), 0);
        final w = base + d * (len * 0.25) + Vector3(0, len * 0.3, 0);
        m.tri2(base, w + side * 0.1, tip, white, white, pink);
        m.tri2(base, tip, w - side * 0.1, white, pink, white);
      }
    }
    // El centro.
    for (var k = 0; k < 5; k++) {
      final a0 = k * 2 * math.pi / 5, a1 = (k + 1) * 2 * math.pi / 5;
      m.tri(base + Vector3(0, 0.16, 0),
          base + Vector3(math.cos(a1) * 0.08, 0.08, math.sin(a1) * 0.08),
          base + Vector3(math.cos(a0) * 0.08, 0.08, math.sin(a0) * 0.08),
          yellow, yellow, yellow);
    }
    return m;
  }
}
