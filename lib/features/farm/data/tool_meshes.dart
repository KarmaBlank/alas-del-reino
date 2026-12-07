import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../mount/data/mesh_arrays.dart';

/// Las herramientas de la granja en la mano (`granja.md` §4.1), como el
/// pico (`DigMeshes.pick`): el mango a lo largo de −Y desde el puño
/// (y = 0) y el tamaño del hacha.
abstract final class FarmToolMeshes {
  static final _wood = Vector3(0.48, 0.32, 0.18),
      _woodDark = Vector3(0.32, 0.21, 0.12),
      _blade = Vector3(0.55, 0.55, 0.52),
      _bladeDark = Vector3(0.38, 0.38, 0.36),
      _tin = Vector3(0.5, 0.62, 0.66),
      _tinDark = Vector3(0.34, 0.44, 0.48);

  /// Azada: mango largo y una hoja ancha y fina en ángulo recto hacia +Z.
  static MeshArrays hoe() {
    final m = MeshArrays();
    _box(m, Vector3(-0.004, -0.1, -0.004), Vector3(0.004, 0.012, 0.004),
        _wood, _woodDark);
    // Cuello y hoja (ancha en x, fina en y).
    _box(m, Vector3(-0.005, -0.104, -0.004), Vector3(0.005, -0.096, 0.012),
        _bladeDark, _bladeDark);
    _box(m, Vector3(-0.02, -0.108, 0.012), Vector3(0.02, -0.103, 0.04),
        _blade, _bladeDark);
    return m;
  }

  /// Regadera: un tarro (prisma de 8 caras) con el asa arriba (por donde
  /// se toma) y el pico largo hacia +Z.
  static MeshArrays wateringCan() {
    final m = MeshArrays();
    const r = 0.022, y0 = -0.07, y1 = -0.03, n = 8;
    for (var k = 0; k < n; k++) {
      final a0 = k * 2 * math.pi / n, a1 = (k + 1) * 2 * math.pi / n;
      final p0 = Vector3(math.cos(a0) * r, 0, math.sin(a0) * r);
      final p1 = Vector3(math.cos(a1) * r, 0, math.sin(a1) * r);
      final b0 = p0 + Vector3(0, y0, 0), b1 = p1 + Vector3(0, y0, 0);
      final t0 = p0 + Vector3(0, y1, 0), t1 = p1 + Vector3(0, y1, 0);
      m.tri2(b0, t1, b1, _tin, _tin, _tinDark);
      m.tri2(b0, t0, t1, _tin, _tin, _tin);
      m.tri2(Vector3(0, y1, 0), t1, t0, _tin, _tin, _tin); // tapa
      m.tri2(Vector3(0, y0, 0), b0, b1, _tinDark, _tinDark, _tinDark);
    }
    // Asa: de la tapa al puño.
    _box(m, Vector3(-0.003, y1, -0.003), Vector3(0.003, 0.004, 0.003), _tinDark,
        _tinDark);
    // Pico: un listón que sale de abajo hacia adelante y arriba.
    final a = Vector3(0, y0 + 0.01, r * 0.8), b = Vector3(0, y1 + 0.006, 0.062);
    const w = 0.004;
    final s = Vector3(w, 0, 0), u = Vector3(0, w, 0);
    for (final (p, q) in [(s, u), (u, -s), (-s, -u), (-u, s)]) {
      m.tri2(a + p, b + p, b + q, _tin, _tin, _tinDark);
      m.tri2(a + p, b + q, a + q, _tin, _tinDark, _tinDark);
    }
    return m;
  }

  static void _box(MeshArrays m, Vector3 lo, Vector3 hi, Vector3 c, Vector3 d) {
    Vector3 p(int x, int y, int z) =>
        Vector3(x == 0 ? lo.x : hi.x, y == 0 ? lo.y : hi.y, z == 0 ? lo.z : hi.z);
    void quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 dd, Vector3 col) {
      m.tri(a, b, cc, col, col, col);
      m.tri(a, cc, dd, col, col, col);
    }

    quad(p(0, 1, 0), p(0, 1, 1), p(1, 1, 1), p(1, 1, 0), c);
    quad(p(0, 0, 0), p(1, 0, 0), p(1, 0, 1), p(0, 0, 1), d);
    quad(p(0, 0, 1), p(1, 0, 1), p(1, 1, 1), p(0, 1, 1), c * 0.9);
    quad(p(0, 0, 0), p(0, 1, 0), p(1, 1, 0), p(1, 0, 0), c * 0.9);
    quad(p(1, 0, 0), p(1, 1, 0), p(1, 1, 1), p(1, 0, 1), c * 0.85);
    quad(p(0, 0, 0), p(0, 0, 1), p(0, 1, 1), p(0, 1, 0), c * 0.85);
  }
}
