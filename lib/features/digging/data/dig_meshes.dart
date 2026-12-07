import 'package:vector_math/vector_math.dart';

import '../../mount/data/mesh_arrays.dart';

/// Mallas del picado (`picar.md` §6), como arreglos (sin motor).
abstract final class DigMeshes {
  /// Pico de piedra en la mano: el mango a lo largo de −Y (como las
  /// herramientas de `ResourceMeshes`) y la cabeza cruzada en ±X, con una
  /// punta a cada lado. Mide lo mismo que el hacha.
  static MeshArrays pick() {
    final m = MeshArrays();
    final wood = Vector3(0.45, 0.3, 0.17), woodDark = Vector3(0.3, 0.2, 0.11);
    final stone = Vector3(0.52, 0.52, 0.5), stoneDark = Vector3(0.36, 0.36, 0.35);
    _box(m, Vector3(-0.004, -0.08, -0.004), Vector3(0.004, 0.01, 0.004), wood,
        woodDark);
    // Cabeza: un bloque al medio y dos puntas que se afinan.
    _box(m, Vector3(-0.012, -0.09, -0.006), Vector3(0.012, -0.076, 0.006),
        stone, stoneDark);
    for (final s in [-1.0, 1.0]) {
      final root = Vector3(0.012 * s, -0.083, 0);
      final tip = Vector3(0.042 * s, -0.09, 0);
      final a = root + Vector3(0, 0.007, 0.006),
          b = root + Vector3(0, 0.007, -0.006),
          c = root + Vector3(0, -0.007, -0.006),
          d = root + Vector3(0, -0.007, 0.006);
      final faces = s > 0
          ? [(a, b), (b, c), (c, d), (d, a)]
          : [(b, a), (c, b), (d, c), (a, d)];
      for (final (p, q) in faces) {
        m.tri(p, q, tip, stone, stone, stoneDark);
      }
    }
    return m;
  }

  /// Cubito blanco de lado 1 centrado (marca del golpe y fantasma).
  static MeshArrays cube() {
    final m = MeshArrays();
    _box(m, Vector3.all(-0.5), Vector3.all(0.5), Vector3.all(1),
        Vector3.all(0.8));
    return m;
  }

  static void _box(MeshArrays m, Vector3 lo, Vector3 hi, Vector3 c, Vector3 d) {
    Vector3 p(int x, int y, int z) =>
        Vector3(x == 0 ? lo.x : hi.x, y == 0 ? lo.y : hi.y, z == 0 ? lo.z : hi.z);
    void quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 dd, Vector3 col) {
      m.tri(a, b, cc, col, col, col);
      m.tri(a, cc, dd, col, col, col);
    }

    quad(p(0, 1, 0), p(0, 1, 1), p(1, 1, 1), p(1, 1, 0), c); // arriba
    quad(p(0, 0, 0), p(1, 0, 0), p(1, 0, 1), p(0, 0, 1), d); // abajo
    quad(p(0, 0, 1), p(1, 0, 1), p(1, 1, 1), p(0, 1, 1), c * 0.9); // +z
    quad(p(0, 0, 0), p(0, 1, 0), p(1, 1, 0), p(1, 0, 0), c * 0.9); // −z
    quad(p(1, 0, 0), p(1, 1, 0), p(1, 1, 1), p(1, 0, 1), c * 0.85); // +x
    quad(p(0, 0, 0), p(0, 0, 1), p(0, 1, 1), p(0, 1, 0), c * 0.85); // −x
  }
}
