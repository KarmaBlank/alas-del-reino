import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../scenery/data/mesh_arrays.dart';
import '../domain/base_grid.dart';
import '../domain/pieces.dart';

/// Las mallas de las piezas (`construccion.md` §4, §11), en el marco de la
/// pieza: x a lo largo (este con giro 0), y arriba, z de frente; el origen
/// es el punto del suelo bajo su centro. Facetadas y pintadas con las
/// marcas de `scenery.fmat`: madera = corteza (veta), piedra = piedra
/// (vetas y musgo), paja = corteza dorada, el resto color liso.
abstract final class PieceMeshes {
  static const _c = BaseRules.cell, _h = BaseRules.wallHeight;

  /// Bajo tierra, para que en pendientes suaves no se vean huecos.
  static const skirt = 0.15;

  static final _wood = Vector3(0.66, 0.46, 0.28);
  static final _woodLight = Vector3(0.78, 0.58, 0.36);
  static final _woodDark = Vector3(0.45, 0.3, 0.18);
  static final _stone = Vector3(0.66, 0.64, 0.58);
  static final _straw = Vector3(0.86, 0.72, 0.4);
  static final _strawDark = Vector3(0.7, 0.55, 0.28);
  static final _shutter = Vector3(0.36, 0.55, 0.52);
  static final _iron = Vector3(0.28, 0.27, 0.3);
  static final _clay = Vector3(0.78, 0.45, 0.3);
  static final _soil = Vector3(0.3, 0.2, 0.13);
  static final _glow = Vector3(1.0, 0.86, 0.5);
  static final _cloth = Vector3(0.82, 0.36, 0.3);

  static MeshArrays build(String id) {
    final b = MeshBuilder();
    switch (id) {
      case Pieces.suelo:
        _floor(b, stone: false);
      case Pieces.sueloPiedra:
        _floor(b, stone: true);
      case Pieces.pared:
        _wall(b);
      case Pieces.paredPiedra:
        _stoneWall(b);
      case Pieces.ventana:
        _window(b);
      case Pieces.puerta:
        _door(b);
      case Pieces.techo:
        _roof(b);
      case Pieces.cerca:
        _fence(b);
      case Pieces.establo:
        _stable(b);
      case Pieces.nido:
        _nest(b);
      case Pieces.mesa:
        _workbench(b);
      case Pieces.cofre:
        _chest(b);
      case Pieces.maceta:
        _pot(b);
      case Pieces.farol:
        _lantern(b);
      case Pieces.altar:
        _altar(b);
    }
    return b.build();
  }

  // ── Piezas ─────────────────────────────────────────────────────────

  static void _floor(MeshBuilder b, {required bool stone}) {
    const half = _c / 2, top = 0.03;
    if (stone) {
      box(b, Vector3(-half, -skirt, -half), Vector3(half, 0.0, half),
          _stone * 0.85, SurfaceMark.stone);
      for (var i = 0; i < 2; i++) {
        for (var j = 0; j < 2; j++) {
          final x0 = -half + i * half + 0.006, z0 = -half + j * half + 0.006;
          final t = top - 0.008 * ((i + 2 * j) % 3);
          box(b, Vector3(x0, 0, z0), Vector3(x0 + half - 0.012, t, z0 + half - 0.012),
              _stone * (0.95 + 0.05 * ((i + j) % 2)), SurfaceMark.stone);
        }
      }
      return;
    }
    // Tablas a lo largo de x, con una viga debajo que llega al suelo.
    box(b, Vector3(-half, -skirt, -half + 0.02), Vector3(half, 0, -half + 0.06),
        _woodDark, SurfaceMark.bark);
    box(b, Vector3(-half, -skirt, half - 0.06), Vector3(half, 0, half - 0.02),
        _woodDark, SurfaceMark.bark);
    const n = 4;
    for (var k = 0; k < n; k++) {
      final z0 = -half + k * _c / n + 0.003;
      final tint = k.isEven ? _wood : _woodLight;
      box(b, Vector3(-half, 0, z0), Vector3(half, top - 0.004 * (k % 2), z0 + _c / n - 0.006),
          tint, SurfaceMark.bark);
    }
  }

  static void _post(MeshBuilder b, double x, double z, double top,
      {double w = 0.028, Vector3? color}) {
    box(b, Vector3(x - w, -skirt, z - w), Vector3(x + w, top, z + w),
        color ?? _woodDark, SurfaceMark.bark);
  }

  static void _planks(MeshBuilder b, double x0, double x1, double y0, double y1,
      {double t = 0.022}) {
    const rows = 5;
    final dy = (y1 - y0) / rows;
    for (var k = 0; k < rows; k++) {
      final ya = y0 + k * dy, yb = ya + dy - 0.004;
      final off = (k.isEven ? 0.003 : -0.003);
      box(b, Vector3(x0, ya, -t + off), Vector3(x1, yb, t + off),
          k.isEven ? _wood : _woodLight, SurfaceMark.bark);
    }
  }

  static void _wall(MeshBuilder b) {
    const half = _c / 2;
    box(b, Vector3(-half, -skirt, -0.03), Vector3(half, 0.02, 0.03), _woodDark,
        SurfaceMark.bark);
    _planks(b, -half + 0.02, half - 0.02, 0.02, _h - 0.03);
    _post(b, -half, 0, _h);
    _post(b, half, 0, _h);
    box(b, Vector3(-half - 0.01, _h - 0.035, -0.032),
        Vector3(half + 0.01, _h, 0.032), _woodDark, SurfaceMark.bark);
  }

  static void _stoneWall(MeshBuilder b) {
    const half = _c / 2, rows = 5, t = 0.034;
    box(b, Vector3(-half, -skirt, -t), Vector3(half, 0, t), _stone * 0.8,
        SurfaceMark.stone);
    final dy = _h / rows;
    for (var k = 0; k < rows; k++) {
      final ya = k * dy, yb = ya + dy - 0.006;
      final split = k.isEven ? -0.05 : 0.07;
      final shade = 0.9 + 0.1 * (k % 3) / 2;
      box(b, Vector3(-half, ya, -t), Vector3(split - 0.004, yb, t),
          _stone * shade, SurfaceMark.stone);
      box(b, Vector3(split + 0.004, ya, -t + 0.004), Vector3(half, yb, t - 0.002),
          _stone * (1.9 - shade), SurfaceMark.stone);
    }
  }

  static void _window(MeshBuilder b) {
    const half = _c / 2, lo = 0.16, hi = 0.33, side = 0.09;
    box(b, Vector3(-half, -skirt, -0.03), Vector3(half, 0.02, 0.03), _woodDark,
        SurfaceMark.bark);
    _planks(b, -half + 0.02, half - 0.02, 0.02, lo);
    _planks(b, -half + 0.02, half - 0.02, hi, _h - 0.03);
    _planks(b, -half + 0.02, -side, lo, hi);
    _planks(b, side, half - 0.02, lo, hi);
    // Marco y cruz del vidrio (abierto: se ve adentro).
    box(b, Vector3(-side, lo - 0.012, -0.034), Vector3(side, lo, 0.034),
        _woodLight, SurfaceMark.bark);
    box(b, Vector3(-0.006, lo, -0.008), Vector3(0.006, hi, 0.008), _woodDark,
        SurfaceMark.bark);
    box(b, Vector3(-side, (lo + hi) / 2 - 0.006, -0.008),
        Vector3(side, (lo + hi) / 2 + 0.006, 0.008), _woodDark,
        SurfaceMark.bark);
    // Postigos abiertos a los lados.
    for (final s in [-1.0, 1.0]) {
      final x0 = s * (side + 0.002), x1 = s * (side + 0.07);
      box(b, Vector3(math.min(x0, x1), lo, 0.03), Vector3(math.max(x0, x1), hi, 0.042),
          _shutter, SurfaceMark.plain);
    }
    _post(b, -half, 0, _h);
    _post(b, half, 0, _h);
    box(b, Vector3(-half - 0.01, _h - 0.035, -0.032),
        Vector3(half + 0.01, _h, 0.032), _woodDark, SurfaceMark.bark);
  }

  static void _door(MeshBuilder b) {
    const half = _c / 2, open = 0.11, top = 0.32;
    box(b, Vector3(-half, -skirt, -0.03), Vector3(-open, 0.02, 0.03), _woodDark,
        SurfaceMark.bark);
    box(b, Vector3(open, -skirt, -0.03), Vector3(half, 0.02, 0.03), _woodDark,
        SurfaceMark.bark);
    _planks(b, -half + 0.02, -open, 0.02, _h - 0.03);
    _planks(b, open, half - 0.02, 0.02, _h - 0.03);
    _planks(b, -open, open, top, _h - 0.03);
    _post(b, -open, 0, top, w: 0.016, color: _woodLight);
    _post(b, open, 0, top, w: 0.016, color: _woodLight);
    _post(b, -half, 0, _h);
    _post(b, half, 0, _h);
    box(b, Vector3(-half - 0.01, _h - 0.035, -0.032),
        Vector3(half + 0.01, _h, 0.032), _woodDark, SurfaceMark.bark);
    // La hoja de la puerta, entreabierta hacia adentro (−z).
    final panel = MeshBuilder();
    box(panel, Vector3(0, 0.005, -0.009), Vector3(2 * open - 0.01, top - 0.006, 0.009),
        _cloth * 0.55 + _wood * 0.5, SurfaceMark.plain);
    box(panel, Vector3(2 * open - 0.04, 0.15, 0.009), Vector3(2 * open - 0.028, 0.17, 0.018),
        _iron, SurfaceMark.plain);
    _appendTransformed(b, panel.build(),
        Matrix4.translationValues(-open, 0, 0)..rotateY(0.7));
  }

  static void _roof(MeshBuilder b) {
    // Un faldón: bajo en −z (con alero), alto en +z (el caballete, que
    // encaja con el faldón de la celda vecina girado 180°).
    const half = _c / 2, over = 0.07, rise = 0.24, t = 0.05;
    final lowY = _h - 0.02, highY = _h + rise;
    final z0 = -half - over, z1 = half;
    Vector3 p(double x, double z, double dy) {
      final k = (z - z0) / (z1 - z0);
      return Vector3(x, lowY + (highY - lowY) * k + dy, z);
    }

    // Tres capas de paja escalonadas (se ve el borde de cada una).
    const layers = 3;
    for (var l = 0; l < layers; l++) {
      final za = z0 + (z1 - z0) * l / layers - 0.02,
          zb = z0 + (z1 - z0) * (l + 1) / layers;
      final col = l.isEven ? _straw : _straw * 0.93 + _strawDark * 0.07;
      _slab(b, [
        p(-half - 0.02, za, 0.012 * (layers - l)),
        p(half + 0.02, za, 0.012 * (layers - l)),
        p(half + 0.02, zb, 0),
        p(-half - 0.02, zb, 0),
      ], t, col);
    }
    // Viga del caballete.
    box(b, Vector3(-half - 0.02, highY - 0.01, half - 0.025),
        Vector3(half + 0.02, highY + 0.035, half + 0.005), _woodDark,
        SurfaceMark.bark);
  }

  static void _fence(MeshBuilder b) {
    const half = _c / 2;
    _post(b, -half + 0.02, 0, 0.2, w: 0.018);
    _post(b, half - 0.02, 0, 0.2, w: 0.018);
    for (final y in [0.08, 0.16]) {
      box(b, Vector3(-half, y - 0.012, -0.01), Vector3(half, y + 0.012, 0.01),
          _wood, SurfaceMark.bark);
    }
  }

  static void _stable(MeshBuilder b) {
    const s = 2 * _c; // de −2c a 2c: 4×4 celdas (caben las criaturas)
    const h = 0.62;
    for (final x in [-s + 0.03, s - 0.03]) {
      for (final z in [-s + 0.03, s - 0.03]) {
        _post(b, x, z, h);
      }
    }
    // Paredes bajas atrás y a los lados; el frente (+z) abierto.
    final back = MeshBuilder();
    _planks(back, -s + 0.03, s - 0.03, 0.0, 0.3, t: 0.018);
    _appendTransformed(b, back.build(), Matrix4.translationValues(0, 0, -s + 0.03));
    for (final x in [-s + 0.03, s - 0.03]) {
      _appendTransformed(b, back.build(),
          Matrix4.translationValues(x, 0, 0)..rotateY(math.pi / 2));
    }
    // Techo a dos aguas de paja, con el caballete a lo largo de x.
    const over = 0.1, rise = 0.32;
    for (final side in [-1.0, 1.0]) {
      final zEdge = side * (s + over), zTop = 0.0;
      _slab(b, [
        Vector3(-s - 0.05, h - 0.03, zEdge),
        Vector3(s + 0.05, h - 0.03, zEdge),
        Vector3(s + 0.05, h + rise, zTop),
        Vector3(-s - 0.05, h + rise, zTop),
      ], 0.05, side < 0 ? _straw : _straw * 0.95);
    }
    box(b, Vector3(-s - 0.05, h + rise - 0.02, -0.02),
        Vector3(s + 0.05, h + rise + 0.03, 0.02), _woodDark, SurfaceMark.bark);
    // Heno y un comedero.
    box(b, Vector3(-s + 0.06, 0, -s + 0.06), Vector3(s - 0.06, 0.035, s - 0.2),
        _straw * 1.05, SurfaceMark.bark);
    box(b, Vector3(-0.3, 0.0, s - 0.24), Vector3(0.3, 0.1, s - 0.1),
        _woodLight, SurfaceMark.bark);
  }

  static void _nest(MeshBuilder b) {
    const n = 10;
    for (var k = 0; k < n; k++) {
      final a = k * 2 * math.pi / n;
      final m = Matrix4.translationValues(math.cos(a) * 0.075, 0.025, math.sin(a) * 0.075)
        ..rotateY(-a)
        ..rotateX(0.35);
      final stick = MeshBuilder();
      box(stick, Vector3(-0.012, -0.02, -0.035), Vector3(0.012, 0.02, 0.035),
          k.isEven ? _strawDark : _wood, SurfaceMark.bark);
      _appendTransformed(b, stick.build(), m);
    }
    box(b, Vector3(-0.06, 0, -0.06), Vector3(0.06, 0.03, 0.06), _straw,
        SurfaceMark.bark);
  }

  static void _workbench(MeshBuilder b) {
    const hx = 0.13, hz = 0.08, top = 0.14;
    box(b, Vector3(-hx, top - 0.025, -hz), Vector3(hx, top, hz), _woodLight,
        SurfaceMark.bark);
    for (final x in [-hx + 0.02, hx - 0.02]) {
      for (final z in [-hz + 0.02, hz - 0.02]) {
        box(b, Vector3(x - 0.012, -0.05, z - 0.012), Vector3(x + 0.012, top - 0.025, z + 0.012),
            _woodDark, SurfaceMark.bark);
      }
    }
    box(b, Vector3(-hx + 0.02, 0.04, -hz + 0.02), Vector3(hx - 0.02, 0.05, hz - 0.02),
        _wood, SurfaceMark.bark);
    // Herramientas: un mazo y una sierra.
    box(b, Vector3(0.03, top, -0.03), Vector3(0.09, top + 0.025, 0.0), _iron,
        SurfaceMark.plain);
    box(b, Vector3(-0.1, top, 0.01), Vector3(-0.02, top + 0.006, 0.05), _iron * 1.6,
        SurfaceMark.plain);
  }

  static void _chest(MeshBuilder b) {
    const hx = 0.09, hz = 0.06, h = 0.08;
    box(b, Vector3(-hx, -0.02, -hz), Vector3(hx, h, hz), _wood, SurfaceMark.bark);
    box(b, Vector3(-hx - 0.004, h, -hz - 0.004), Vector3(hx + 0.004, h + 0.035, hz + 0.004),
        _woodLight, SurfaceMark.bark);
    for (final x in [-hx + 0.03, hx - 0.03]) {
      box(b, Vector3(x - 0.008, -0.02, -hz - 0.006), Vector3(x + 0.008, h + 0.04, hz + 0.006),
          _iron, SurfaceMark.plain);
    }
    box(b, Vector3(-0.012, h - 0.02, hz + 0.004), Vector3(0.012, h + 0.01, hz + 0.01),
        _glow * 0.8, SurfaceMark.plain);
  }

  static void _pot(MeshBuilder b) {
    _cylinder(b, 0.045, 0.06, -0.01, 0.07, 8, _clay, SurfaceMark.plain);
    _cylinder(b, 0.064, 0.066, 0.06, 0.075, 8, _clay * 0.9, SurfaceMark.plain);
    _cylinder(b, 0.055, 0.055, 0.07, 0.072, 8, _soil, SurfaceMark.plain);
  }

  static void _lantern(MeshBuilder b) {
    _post(b, 0, 0, 0.3, w: 0.014);
    box(b, Vector3(-0.004, 0.27, -0.01), Vector3(0.07, 0.285, 0.01), _woodDark,
        SurfaceMark.bark);
    box(b, Vector3(0.04, 0.19, -0.024), Vector3(0.088, 0.25, 0.024), _glow,
        SurfaceMark.plain);
    box(b, Vector3(0.036, 0.25, -0.028), Vector3(0.092, 0.262, 0.028), _iron,
        SurfaceMark.plain);
    box(b, Vector3(0.036, 0.18, -0.028), Vector3(0.092, 0.19, 0.028), _iron,
        SurfaceMark.plain);
  }

  static void _altar(MeshBuilder b) {
    box(b, Vector3(-0.14, -0.05, -0.1), Vector3(0.14, 0.04, 0.1), _stone * 0.85,
        SurfaceMark.stone);
    box(b, Vector3(-0.1, 0.04, -0.07), Vector3(0.1, 0.09, 0.07), _stone,
        SurfaceMark.stone);
    for (final x in [-0.08, 0.08]) {
      box(b, Vector3(x - 0.02, 0.09, -0.02), Vector3(x + 0.02, 0.33, 0.02),
          _stone * 0.95, SurfaceMark.stone);
    }
    box(b, Vector3(-0.11, 0.33, -0.025), Vector3(0.11, 0.37, 0.025), _stone,
        SurfaceMark.stone);
    // Banderines de carrera.
    box(b, Vector3(-0.06, 0.24, -0.004), Vector3(0.06, 0.32, 0.004), _cloth,
        SurfaceMark.plain);
  }

  // ── Plantas (§10) ──────────────────────────────────────────────────

  /// Hojas de la planta madura (escala 1, ~0,13 u de alto): tarjetas de
  /// hojas con el recorte de la escenografía (`LeafShape.frond`).
  static MeshArrays plantLeaves() {
    final b = MeshBuilder();
    final green = Vector3(0.38, 0.62, 0.3);
    const n = 6;
    for (var k = 0; k < n; k++) {
      final a = k * 2 * math.pi / n + 0.3;
      final len = 0.07 + 0.015 * (k % 3);
      final tilt = 0.75 + 0.15 * (k % 2);
      final dir = Vector3(math.cos(a), 0, math.sin(a));
      final side = Vector3(-dir.z, 0, dir.x);
      final base = Vector3(0, 0.07, 0);
      final tip = base + dir * (len * math.cos(tilt)) + Vector3(0, len * math.sin(tilt), 0);
      final w = side * 0.025;
      final up = (tip - base).cross(side)..normalize();
      final seed = k % leafSeeds;
      final corners = [
        (base - w, -1.0, -1.0),
        (base + w, -1.0, 1.0),
        (tip + w, 1.0, 1.0),
        (tip - w, 1.0, -1.0),
      ];
      final ids = [
        for (final (p, x, y) in corners)
          b.vertex(p, up, green * (0.9 + 0.1 * (k % 2)), SurfaceMark.leaves,
              u: leafUv(x, y, LeafShape.frond, seed).$1,
              v: leafUv(x, y, LeafShape.frond, seed).$2),
      ];
      b
        ..triangle(ids[0], ids[1], ids[2])
        ..triangle(ids[0], ids[2], ids[3])
        ..triangle(ids[0], ids[2], ids[1])
        ..triangle(ids[0], ids[3], ids[2]);
    }
    // Tallo.
    _cylinder(b, 0.006, 0.006, 0.07, 0.12, 5, green * 0.8, SurfaceMark.plain);
    return b.build();
  }

  /// El fruto o la flor, blanco: el color de cada planta va en el tono de
  /// la instancia.
  static MeshArrays plantFruit() {
    final b = MeshBuilder();
    final white = Vector3(1, 1, 1);
    for (var k = 0; k < 3; k++) {
      final a = k * 2.1;
      final c = Vector3(math.cos(a) * 0.022, 0.12 + 0.012 * k, math.sin(a) * 0.022);
      _gem(b, c, 0.016, white);
    }
    return b.build();
  }

  // ── Ayudas ─────────────────────────────────────────────────────────

  /// Una caja con sus seis caras planas.
  static void box(MeshBuilder b, Vector3 lo, Vector3 hi, Vector3 color,
      double mark) {
    final p = [
      for (var i = 0; i < 8; i++)
        Vector3(i & 1 == 0 ? lo.x : hi.x, i & 2 == 0 ? lo.y : hi.y,
            i & 4 == 0 ? lo.z : hi.z),
    ];
    // Caras (antihorario visto desde afuera) y su normal.
    const faces = [
      ([0, 4, 6, 2], -1, 0, 0),
      ([1, 3, 7, 5], 1, 0, 0),
      ([0, 1, 5, 4], 0, -1, 0),
      ([2, 6, 7, 3], 0, 1, 0),
      ([0, 2, 3, 1], 0, 0, -1),
      ([4, 5, 7, 6], 0, 0, 1),
    ];
    for (final (q, nx, ny, nz) in faces) {
      final n = Vector3(nx.toDouble(), ny.toDouble(), nz.toDouble());
      // Arriba un poco más claro (luz pintada), abajo más oscuro.
      final shade = ny > 0 ? 1.06 : (ny < 0 ? 0.8 : 1.0);
      final ids = [for (final i in q) b.vertex(p[i], n, color * shade, mark)];
      b
        ..triangle(ids[0], ids[1], ids[2])
        ..triangle(ids[0], ids[2], ids[3]);
    }
  }

  /// Una losa de grosor [t] bajo el cuadrilátero [top].
  static void _slab(MeshBuilder b, List<Vector3> top, double t, Vector3 color) {
    final n = (top[1] - top[0]).cross(top[3] - top[0])..normalize();
    final up = n.y < 0 ? -n : n;
    final bot = [for (final p in top) p - up * t];
    final center = Vector3.zero();
    for (final p in [...top, ...bot]) {
      center.add(p / 8);
    }
    _quadOut(b, top, center, color, SurfaceMark.bark);
    _quadOut(b, bot, center, color * 0.7, SurfaceMark.bark);
    for (var i = 0; i < 4; i++) {
      final j = (i + 1) % 4;
      _quadOut(b, [top[i], top[j], bot[j], bot[i]], center, color * 0.85,
          SurfaceMark.bark);
    }
  }

  /// Un cuadrilátero con la cara hacia afuera de [center].
  static void _quadOut(MeshBuilder b, List<Vector3> q, Vector3 center,
      Vector3 color, double mark) {
    var n = (q[1] - q[0]).cross(q[2] - q[0]);
    if (n.length2 < 1e-14) n = (q[2] - q[0]).cross(q[3] - q[0]);
    if (n.length2 < 1e-14) return;
    final mid = (q[0] + q[1] + q[2] + q[3]) * 0.25;
    final order = n.dot(mid - center) >= 0 ? q : q.reversed.toList();
    final nn = n.dot(mid - center) >= 0 ? n : -n;
    nn.normalize();
    final ids = [for (final p in order) b.vertex(p, nn, color, mark)];
    b
      ..triangle(ids[0], ids[1], ids[2])
      ..triangle(ids[0], ids[2], ids[3]);
  }

  static void _cylinder(MeshBuilder b, double r0, double r1, double y0,
      double y1, int sides, Vector3 color, double mark) {
    for (var k = 0; k < sides; k++) {
      final a0 = k * 2 * math.pi / sides, a1 = (k + 1) * 2 * math.pi / sides;
      final p00 = Vector3(math.cos(a0) * r0, y0, math.sin(a0) * r0);
      final p01 = Vector3(math.cos(a1) * r0, y0, math.sin(a1) * r0);
      final p10 = Vector3(math.cos(a0) * r1, y1, math.sin(a0) * r1);
      final p11 = Vector3(math.cos(a1) * r1, y1, math.sin(a1) * r1);
      final n = (p11 - p00).cross(p01 - p00)..normalize();
      final out = n.dot(Vector3(math.cos(a0 + 0.5 * (a1 - a0)), 0,
                  math.sin(a0 + 0.5 * (a1 - a0)))) <
              0
          ? -n
          : n;
      final ids = [
        b.vertex(p00, out, color, mark),
        b.vertex(p10, out, color, mark),
        b.vertex(p11, out, color, mark),
        b.vertex(p01, out, color, mark),
      ];
      b
        ..triangle(ids[0], ids[1], ids[2])
        ..triangle(ids[0], ids[2], ids[3]);
      // Tapa de arriba.
      final up = Vector3(0, 1, 0);
      final c = b.vertex(Vector3(0, y1, 0), up, color, mark);
      final t0 = b.vertex(p10, up, color, mark), t1 = b.vertex(p11, up, color, mark);
      b.triangle(c, t1, t0);
    }
  }

  /// Un octaedro (fruto o botón facetado).
  static void _gem(MeshBuilder b, Vector3 c, double r, Vector3 color) {
    final xs = [Vector3(r, 0, 0), Vector3(-r, 0, 0)];
    final ys = [Vector3(0, r * 1.2, 0), Vector3(0, -r, 0)];
    final zs = [Vector3(0, 0, r), Vector3(0, 0, -r)];
    for (final x in xs) {
      for (final y in ys) {
        for (final z in zs) {
          final p = [c + x, c + y, c + z];
          var n = (p[1] - p[0]).cross(p[2] - p[0]);
          final out = (p[0] + p[1] + p[2]) / 3 - c;
          final tri = n.dot(out) >= 0 ? p : [p[0], p[2], p[1]];
          if (n.dot(out) < 0) n = -n;
          n.normalize();
          final ids = [
            for (final v in tri) b.vertex(v, n, color, SurfaceMark.plain),
          ];
          b.triangle(ids[0], ids[1], ids[2]);
        }
      }
    }
  }

  static void _appendTransformed(MeshBuilder b, MeshArrays m, Matrix4 t) {
    final rot = t.getRotation();
    for (var k = 0; k < m.indices.length; k += 3) {
      final ids = <int>[];
      for (var j = 0; j < 3; j++) {
        final i = m.indices[k + j];
        final p = t.transformed3(m.position(i));
        final n = rot.transformed(m.normal(i))..normalize();
        ids.add(b.vertex(
          p,
          n,
          Vector3(m.colors[i * 4], m.colors[i * 4 + 1], m.colors[i * 4 + 2]),
          m.colors[i * 4 + 3],
          u: m.uvs[i * 2],
          v: m.uvs[i * 2 + 1],
        ));
      }
      b.triangle(ids[0], ids[1], ids[2]);
    }
  }
}
