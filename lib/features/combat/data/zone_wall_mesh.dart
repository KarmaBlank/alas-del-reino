import 'dart:math' as math;
import 'dart:typed_data';

/// Arreglos planos de una malla (posiciones, normales, color RGBA e
/// índices), sin motor: se prueban y se arman en cualquier lado.
class WallArrays {
  final List<double> pos = [], nrm = [], col = [];
  final List<int> idx = [];

  Float32List get positions => Float32List.fromList(pos);
  Float32List get normals => Float32List.fromList(nrm);
  Float32List get colors => Float32List.fromList(col);
  int get triangles => idx.length ~/ 3;

  void _quad(
    List<double> a,
    List<double> b,
    List<double> c,
    List<double> d,
    double alphaLow,
    double alphaHigh,
    double glow,
  ) {
    // Facetado: cada cara con su normal; por las dos caras.
    for (final flip in [false, true]) {
      final o = pos.length ~/ 3;
      final vs = flip ? [b, a, d, c] : [a, b, c, d];
      final ux = vs[1][0] - vs[0][0],
          uy = vs[1][1] - vs[0][1],
          uz = vs[1][2] - vs[0][2];
      final vx = vs[3][0] - vs[0][0],
          vy = vs[3][1] - vs[0][1],
          vz = vs[3][2] - vs[0][2];
      var nx = uy * vz - uz * vy,
          ny = uz * vx - ux * vz,
          nz = ux * vy - uy * vx;
      final l = math.sqrt(nx * nx + ny * ny + nz * nz);
      if (l > 1e-12) {
        nx /= l;
        ny /= l;
        nz /= l;
      }
      for (var k = 0; k < 4; k++) {
        pos.addAll(vs[k]);
        nrm.addAll([nx, ny, nz]);
        final high = k >= 2;
        col.addAll([glow, glow, glow, high ? alphaHigh : alphaLow]);
      }
      idx.addAll([o, o + 1, o + 2, o, o + 2, o + 3]);
    }
  }
}

/// La pared de luz de una zona (`combate.md` §3.5), en coordenadas
/// locales (Y arriba, centro en el origen). 32 caras alrededor, en 4
/// filas; algunas caras son **runas** (más brillantes), elegidas por
/// [seed]. El alfa baja hacia arriba: nace del suelo y se pierde.
abstract final class ZoneWallMesh {
  static const sides = 32, rows = 4;

  /// Tierra: [ground] trae la altura del suelo (sobre el centro) en cada
  /// uno de los [sides] puntos del borde; la pared sube [height] desde ahí.
  static WallArrays ring(
    double radius,
    double height,
    List<double> ground, {
    int seed = 1,
  }) => _band(radius, height, (i) => ground[i % sides] - 0.3, seed);

  /// Agua: cilindro desde [bottom] (negativo) hasta [top].
  static WallArrays cylinder(
    double radius,
    double bottom,
    double top, {
    int seed = 1,
  }) => _band(radius, top - bottom, (_) => bottom, seed);

  static WallArrays _band(
    double radius,
    double height,
    double Function(int i) base,
    int seed,
  ) {
    final m = WallArrays();
    final r = math.Random(seed);
    for (var i = 0; i < sides; i++) {
      final a0 = i * 2 * math.pi / sides, a1 = (i + 1) * 2 * math.pi / sides;
      final x0 = math.cos(a0) * radius, z0 = math.sin(a0) * radius;
      final x1 = math.cos(a1) * radius, z1 = math.sin(a1) * radius;
      final b0 = base(i), b1 = base(i + 1);
      for (var row = 0; row < rows; row++) {
        final h0 = height * row / rows, h1 = height * (row + 1) / rows;
        final f0 = 1 - row / rows, f1 = 1 - (row + 1) / rows;
        final rune = row < 2 && r.nextDouble() < 0.18;
        final k = rune ? 2.2 : 1.0;
        m._quad(
          [x0, b0 + h0, z0],
          [x1, b1 + h0, z1],
          [x1, b1 + h1, z1],
          [x0, b0 + h1, z0],
          math.min(1.0, 0.32 * f0 * f0 * k),
          math.min(1.0, 0.32 * f1 * f1 * k),
          rune ? 1.6 : 1.0,
        );
      }
    }
    return m;
  }

  /// Aire: esfera facetada (16 × 10) de radio [radius]; runas en el
  /// ecuador.
  static WallArrays sphere(double radius, {int seed = 1}) {
    final m = WallArrays();
    final r = math.Random(seed);
    const lon = 16, lat = 10;
    List<double> p(int i, int j) {
      final th = j * math.pi / lat, ph = i * 2 * math.pi / lon;
      return [
        math.sin(th) * math.cos(ph) * radius,
        math.cos(th) * radius,
        math.sin(th) * math.sin(ph) * radius,
      ];
    }

    for (var j = 0; j < lat; j++) {
      for (var i = 0; i < lon; i++) {
        final eq = (j - lat / 2 + 0.5).abs() / (lat / 2);
        final rune = eq < 0.3 && r.nextDouble() < 0.25;
        final a = (0.08 + 0.16 * (1 - eq)) * (rune ? 2.2 : 1);
        m._quad(
          p(i, j),
          p(i + 1, j),
          p(i + 1, j + 1),
          p(i, j + 1),
          a,
          a,
          rune ? 1.6 : 1.0,
        );
      }
    }
    return m;
  }

  /// Disco plano de radio 1 (marcas en el suelo): centro opaco, borde
  /// suave.
  static WallArrays disk(int segments) {
    final m = WallArrays();
    m.pos.addAll([0, 0, 0]);
    m.nrm.addAll([0, 1, 0]);
    m.col.addAll([1, 1, 1, 0.55]);
    for (var k = 0; k < segments; k++) {
      final t = k * 2 * math.pi / segments;
      m.pos.addAll([math.cos(t), 0, math.sin(t)]);
      m.nrm.addAll([0, 1, 0]);
      m.col.addAll([1, 1, 1, 0.9]);
    }
    for (var k = 0; k < segments; k++) {
      final n = (k + 1) % segments;
      m.idx.addAll([0, 1 + n, 1 + k]);
    }
    return m;
  }

  /// Anillo plano de radio 1 (el impacto de un hechizo, `combate.md`
  /// §18.31): de [inner] a 1, opaco en el medio de la banda y suave en
  /// los dos bordes.
  static WallArrays flatRing(int segments, double inner) {
    final m = WallArrays();
    final mid = (1 + inner) / 2;
    for (var k = 0; k < segments; k++) {
      final t = k * 2 * math.pi / segments;
      final c = math.cos(t), s = math.sin(t);
      for (final (r, a) in [(inner, 0.0), (mid, 1.0), (1.0, 0.0)]) {
        m.pos.addAll([c * r, 0, s * r]);
        m.nrm.addAll([0, 1, 0]);
        m.col.addAll([1, 1, 1, a]);
      }
    }
    for (var k = 0; k < segments; k++) {
      final a = k * 3, b = ((k + 1) % segments) * 3;
      for (var j = 0; j < 2; j++) {
        // Las dos caras: se ve desde arriba y desde abajo.
        m.idx.addAll([a + j, b + j, a + j + 1, b + j, b + j + 1, a + j + 1]);
        m.idx.addAll([a + j, a + j + 1, b + j, b + j, a + j + 1, b + j + 1]);
      }
    }
    return m;
  }
}
