import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../scenery/data/mesh_arrays.dart';

/// Mallas facetadas de las carreras de tierra y agua y de las arenas
/// (`carreras_tierra_agua.md` §1, §3, §6). Marco local: y arriba, z hacia
/// donde va el circuito (la normal de la puerta), x de costado. El origen
/// es el suelo (o el agua) bajo el centro.
abstract final class GateMeshes {
  static final _stone = Vector3(0.62, 0.6, 0.55);
  static final _stoneDark = Vector3(0.48, 0.47, 0.44);
  static final _moss = Vector3(0.42, 0.52, 0.3);
  static final _wood = Vector3(0.62, 0.43, 0.26);
  static final _woodDark = Vector3(0.42, 0.29, 0.17);
  static final _buoy = Vector3(0.92, 0.42, 0.26);
  static final _white = Vector3(0.95, 0.93, 0.88);
  static final _gold = Vector3(1.0, 0.78, 0.3);

  /// Medio ancho del arco (u): el aro que cuenta mide 4,5 × 1,3.
  static const archHalf = 4.8;

  /// Arco de piedra: dos menhires y un dintel (~120 triángulos). El
  /// centro de la puerta queda a [lift] u del suelo.
  static MeshArrays arch({double lift = 1.6, int seed = 0}) {
    final b = MeshBuilder();
    // El dintel va sobre el aro dorado (radio 4,5) que marca la próxima.
    final top = lift + 4.9;
    for (final s in const [-1.0, 1.0]) {
      _rock(
        b,
        Vector3(s * archHalf, -0.6, 0),
        Vector3(1.1, top + 0.6, 1.0),
        _stone,
        seed + (s > 0 ? 1 : 2),
        taper: 0.75,
      );
      // Una piedra chica al pie.
      _rock(
        b,
        Vector3(s * (archHalf + 1.1), -0.3, 0.6),
        Vector3(0.7, 0.8, 0.7),
        _stoneDark,
        seed + (s > 0 ? 3 : 4),
      );
    }
    _rock(
      b,
      Vector3(0, top, 0),
      Vector3(archHalf * 2 + 1.6, 0.9, 1.2),
      _stone,
      seed + 5,
    );
    // Musgo encima del dintel.
    _rock(
      b,
      Vector3(-1.2, top + 0.85, 0),
      Vector3(3.2, 0.18, 1.0),
      _moss,
      seed + 6,
    );
    return b.build();
  }

  /// Par de boyas con una cinta de luz entre ellas (~80 triángulos). El
  /// origen está en el agua.
  static MeshArrays buoys({int seed = 0}) {
    final b = MeshBuilder();
    for (final s in const [-1.0, 1.0]) {
      final x = s * archHalf;
      _cone(b, Vector3(x, -0.6, 0), 0.9, 0.5, 1.6, 7, _buoy);
      _cone(b, Vector3(x, 1.0, 0), 0.5, 0.15, 1.2, 7, _white);
    }
    // La cinta, alta y fina: brilla con el material.
    _box(b, Vector3(0, 2.3, 0), Vector3(archHalf * 2, 0.25, 0.08), _gold);
    return b.build();
  }

  /// Poste de salida: un tronco con banderín.
  static MeshArrays post() {
    final b = MeshBuilder();
    _cone(b, Vector3(0, -0.4, 0), 0.22, 0.18, 3.6, 6, _wood);
    _box(b, Vector3(0.55, 2.8, 0), Vector3(1.0, 0.6, 0.05), _buoy);
    _rock(b, Vector3(0, -0.2, 0), Vector3(0.9, 0.5, 0.9), _stoneDark, 11);
    return b.build();
  }

  /// Muelle: tablas sobre pilotes que entran al agua por z.
  static MeshArrays dock() {
    final b = MeshBuilder();
    for (var k = 0; k < 6; k++) {
      final tint = k.isEven ? _wood : _woodDark;
      _box(b, Vector3(0, 0.5, k * 0.8), Vector3(2.4, 0.12, 0.72), tint);
    }
    for (final x in const [-1.1, 1.1]) {
      for (final z in const [0.0, 4.0]) {
        _cone(b, Vector3(x, -2, z), 0.14, 0.12, 2.8, 5, _woodDark);
      }
    }
    _cone(b, Vector3(1.1, 0.4, 4.0), 0.12, 0.1, 2.6, 5, _wood);
    _box(b, Vector3(1.55, 2.6, 4.0), Vector3(0.8, 0.5, 0.05), _buoy);
    return b.build();
  }

  /// Arena: un círculo de piedras de [radius] u y dos estandartes de
  /// color [banner].
  static MeshArrays arena({
    required double radius,
    required Vector3 banner,
    int seed = 0,
  }) {
    final b = MeshBuilder();
    const stones = 18;
    for (var k = 0; k < stones; k++) {
      final a = k * 2 * math.pi / stones;
      final tall = k % 3 == 0;
      _rock(
        b,
        Vector3(math.cos(a) * radius, -0.4, math.sin(a) * radius),
        Vector3(1.2, tall ? 2.6 : 1.3, 1.0),
        k.isEven ? _stone : _stoneDark,
        seed + k,
        taper: 0.7,
      );
    }
    for (final s in const [-1.0, 1.0]) {
      final x = s * (radius + 1.5);
      _cone(b, Vector3(x, -0.3, 0), 0.16, 0.13, 5.5, 6, _woodDark);
      _box(b, Vector3(x, 3.9, 0.6), Vector3(0.06, 2.2, 1.1), banner);
    }
    return b.build();
  }

  // ── Piezas ──────────────────────────────────────────────────────────

  static double _hash(int a, int b) {
    var h = (a * 374761393 + b * 668265263) & 0x7fffffff;
    h = ((h ^ (h >> 13)) * 1274126177) & 0x7fffffff;
    return (h & 0xffff) / 0xffff;
  }

  /// Caja con los vértices de arriba movidos un poco (piedra tallada),
  /// angostada arriba por [taper], con una normal por triángulo.
  static void _rock(
    MeshBuilder b,
    Vector3 base,
    Vector3 size,
    Vector3 color,
    int seed, {
    double taper = 0.9,
  }) {
    final hx = size.x / 2, hz = size.z / 2;
    Vector3 corner(int i, bool up) {
      final sx = (i & 1) == 0 ? -1.0 : 1.0, sz = (i & 2) == 0 ? -1.0 : 1.0;
      final k = up ? taper : 1.0;
      final j = up ? 0.18 : 0.08;
      return Vector3(
        base.x +
            sx * hx * k +
            (_hash(seed, i * 3 + (up ? 1 : 0)) - 0.5) * j * size.x,
        base.y + (up ? size.y * (0.9 + 0.15 * _hash(seed, i + 20)) : 0),
        base.z +
            sz * hz * k +
            (_hash(seed, i * 5 + (up ? 2 : 0)) - 0.5) * j * size.z,
      );
    }

    final lo = [for (var i = 0; i < 4; i++) corner(i, false)];
    final hi = [for (var i = 0; i < 4; i++) corner(i, true)];
    final inside = base + Vector3(0, size.y * 0.45, 0);
    // Caras: arriba, y los cuatro costados (el fondo no se ve).
    _quad(b, hi[0], hi[2], hi[3], hi[1], color * 1.05, inside);
    _quad(b, lo[0], lo[1], hi[1], hi[0], color, inside);
    _quad(b, lo[1], lo[3], hi[3], hi[1], color * 0.95, inside);
    _quad(b, lo[3], lo[2], hi[2], hi[3], color, inside);
    _quad(b, lo[2], lo[0], hi[0], hi[2], color * 0.92, inside);
  }

  static void _box(MeshBuilder b, Vector3 c, Vector3 size, Vector3 color) {
    final h = size / 2;
    Vector3 p(double x, double y, double z) =>
        Vector3(c.x + x * h.x, c.y + y * h.y, c.z + z * h.z);
    _quad(b, p(-1, 1, -1), p(-1, 1, 1), p(1, 1, 1), p(1, 1, -1), color, c);
    _quad(b, p(-1, -1, -1), p(1, -1, -1), p(1, -1, 1), p(-1, -1, 1), color, c);
    _quad(b, p(-1, -1, -1), p(-1, 1, -1), p(1, 1, -1), p(1, -1, -1), color, c);
    _quad(b, p(1, -1, 1), p(1, 1, 1), p(-1, 1, 1), p(-1, -1, 1), color, c);
    _quad(b, p(-1, -1, 1), p(-1, 1, 1), p(-1, 1, -1), p(-1, -1, -1), color, c);
    _quad(b, p(1, -1, -1), p(1, 1, -1), p(1, 1, 1), p(1, -1, 1), color, c);
  }

  /// Tronco de cono facetado de [sides] lados, con tapa.
  static void _cone(
    MeshBuilder b,
    Vector3 base,
    double r0,
    double r1,
    double height,
    int sides,
    Vector3 color,
  ) {
    Vector3 ring(int k, double r, double y) {
      final a = k * 2 * math.pi / sides;
      return Vector3(
        base.x + math.cos(a) * r,
        base.y + y,
        base.z + math.sin(a) * r,
      );
    }

    final top = base + Vector3(0, height, 0);
    for (var k = 0; k < sides; k++) {
      final a0 = ring(k, r0, 0), a1 = ring(k + 1, r0, 0);
      final b0 = ring(k, r1, height), b1 = ring(k + 1, r1, height);
      final inside = base + Vector3(0, height / 2, 0);
      _quad(b, a0, b0, b1, a1, k.isEven ? color : color * 0.93, inside);
      _tri(b, top, b1, b0, color * 1.05, base);
    }
  }

  static void _quad(
    MeshBuilder b,
    Vector3 p0,
    Vector3 p1,
    Vector3 p2,
    Vector3 p3,
    Vector3 color,
    Vector3 inside,
  ) {
    _tri(b, p0, p1, p2, color, inside);
    _tri(b, p0, p2, p3, color, inside);
  }

  /// Un triángulo de cara hacia afuera de [inside] (lo da vuelta si hace
  /// falta: la normal y el orden siempre de acuerdo).
  static void _tri(
    MeshBuilder b,
    Vector3 a,
    Vector3 c,
    Vector3 d,
    Vector3 color,
    Vector3 inside,
  ) {
    var n = (c - a).cross(d - a);
    if (n.length2 < 1e-12) return;
    n.normalize();
    if (n.dot((a + c + d) / 3 - inside) < 0) {
      (c, d) = (d, c);
      n = -n;
    }
    final i = b.vertex(a, n, color, SurfaceMark.stone);
    final j = b.vertex(c, n, color, SurfaceMark.stone);
    final k = b.vertex(d, n, color, SurfaceMark.stone);
    b.triangle(i, j, k);
  }
}
