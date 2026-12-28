import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../mount/data/mesh_arrays.dart';

/// La única malla de la fauna y los peces (`pesca_y_cocina.md` §2.1): un
/// elipsoide facetado de radio 1, blanco (el color va por instancia).
/// Cada pieza de cada animal es una instancia escalada de esta malla.
abstract final class PartMesh {
  /// Un tubo abierto de radio 1 entre y = −1 y 1, sin luz propia: los
  /// hilos (`santuarios_y_mazmorras.md` §3) se unen sin puntas.
  static MeshArrays tube({int sides = 6}) {
    final m = MeshArrays();
    final white = Vector3.all(1);
    Vector3 at(int i, double y) {
      final a = 2 * math.pi * i / sides;
      return Vector3(math.cos(a), y, math.sin(a));
    }

    for (var i = 0; i < sides; i++) {
      m
        ..tri(at(i, -1), at(i, 1), at(i + 1, 1), white, white, white)
        ..tri(at(i, -1), at(i + 1, 1), at(i + 1, -1), white, white, white);
    }
    return m;
  }

  /// 8 lados × 5 anillos: ~64 triángulos, caras planas (facetado).
  static MeshArrays ellipsoid({int sides = 8, int rings = 5}) {
    final m = MeshArrays();
    final white = Vector3(1, 1, 1);
    // Un poco más oscuro abajo: sombra pintada en el vientre.
    final under = Vector3(0.82, 0.82, 0.85);
    Vector3 at(int ring, int side) {
      final phi = math.pi * ring / rings;
      final th = 2 * math.pi * side / sides;
      return Vector3(math.sin(phi) * math.cos(th), math.cos(phi),
          math.sin(phi) * math.sin(th));
    }

    for (var r = 0; r < rings; r++) {
      final col = r >= rings - 2 ? under : white;
      for (var s = 0; s < sides; s++) {
        final a = at(r, s), b = at(r, s + 1);
        final c = at(r + 1, s), d = at(r + 1, s + 1);
        if (r != 0) m.tri(a, b, c, col, col, col);
        if (r != rings - 1) m.tri(b, d, c, col, col, col);
      }
    }
    return m;
  }
}
