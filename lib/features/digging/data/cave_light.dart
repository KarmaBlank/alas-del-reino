import 'dart:collection';
import 'dart:math' as math;
import 'dart:typed_data';

/// Luz horneada de las cuevas (`cuevas_v2.md` §13), como Minecraft: una
/// rejilla de celdas cúbicas de [cell] u alineada al mundo; luz de cielo
/// y de bloque de 0 a [full] que se propaga por las 6 vecinas de aire
/// bajando [fall] por celda (un llenado por anchura).
///
/// Se hornea al mallar cada sección (en su isolate), en la caja de la
/// sección más [margin] celdas de cada lado. La celda es la misma para
/// todas las secciones: en la costura ven lo mismo.
class CaveLight {
  CaveLight._(this.gx0, this.gy0, this.gz0, this.nx, this.ny, this.nz)
      : sky = Uint8List(nx * ny * nz),
        block = Uint8List(nx * ny * nz),
        air = Uint8List(nx * ny * nz);

  /// Lado de la celda (u).
  static const cell = 2.0;

  /// Celdas de margen alrededor de la caja de la sección.
  static const margin = 6;

  /// La luz más alta (cielo abierto) y lo que baja por celda.
  static const full = 15, fall = 3;

  /// Lo que emite un punto de cueva (hongo).
  static const glow = 12;

  /// La primera celda (índices enteros del mundo) y el tamaño.
  final int gx0, gy0, gz0, nx, ny, nz;

  /// Luz de cielo y de bloque por celda, y si la celda es aire (1).
  final Uint8List sky, block, air;

  int index(int i, int j, int k) => (k * ny + j) * nx + i;

  /// El centro de la celda (i, j, k) de la caja.
  double cx(int i) => (gx0 + i + 0.5) * cell;
  double cy(int j) => (gy0 + j + 0.5) * cell;
  double cz(int k) => (gz0 + k + 0.5) * cell;

  /// Hornea la luz para la caja (x0..x1, y0..y1, z0..z1) más el margen.
  ///
  /// [density] (> 0 roca) en un punto; [open]: si un punto de aire está
  /// a cielo abierto (sobre el suelo natural). En vez de las dos, [cellAt]:
  /// la celda del mundo es roca (0), aire (1) o cielo abierto (2); con
  /// enteros no deja basura (`rendimiento.md` §10.13). [sources]: las celdas que
  /// emiten luz de bloque (índices del mundo), de [emitters] si viene
  /// (recibe la luz ya con el aire puesto).
  static CaveLight bake(
    double x0,
    double y0,
    double z0,
    double x1,
    double y1,
    double z1, {
    double Function(double x, double y, double z)? density,
    bool Function(double x, double y, double z)? open,
    int Function(int gi, int gj, int gk)? cellAt,
    List<(int, int, int)> Function(CaveLight light)? emitters,
  }) {
    final gx0 = (x0 / cell).floor() - margin,
        gy0 = (y0 / cell).floor() - margin,
        gz0 = (z0 / cell).floor() - margin;
    final nx = (x1 / cell).floor() + margin - gx0 + 1,
        ny = (y1 / cell).floor() + margin - gy0 + 1,
        nz = (z1 / cell).floor() + margin - gz0 + 1;
    final l = CaveLight._(gx0, gy0, gz0, nx, ny, nz);
    final queue = ListQueue<int>();
    for (var k = 0; k < nz; k++) {
      final z = l.cz(k);
      for (var j = 0; j < ny; j++) {
        final y = l.cy(j);
        for (var i = 0; i < nx; i++) {
          final n = l.index(i, j, k);
          final bool sky;
          if (cellAt != null) {
            final c = cellAt(gx0 + i, gy0 + j, gz0 + k);
            if (c == 0) continue;
            sky = c == 2;
          } else {
            final x = l.cx(i);
            if (density!(x, y, z) > 0) continue;
            sky = open!(x, y, z);
          }
          l.air[n] = 1;
          if (sky) {
            l.sky[n] = full;
            queue.add(n);
          }
        }
      }
    }
    l._spread(l.sky, queue, down: true);
    final src = emitters?.call(l) ?? const [];
    for (final (gi, gj, gk) in src) {
      final i = gi - gx0, j = gj - gy0, k = gk - gz0;
      if (i < 0 || j < 0 || k < 0 || i >= nx || j >= ny || k >= nz) continue;
      final n = l.index(i, j, k);
      if (l.block[n] < glow) {
        l.block[n] = glow;
        queue.add(n);
      }
    }
    l._spread(l.block, queue);
    l._fillRock(l.sky);
    l._fillRock(l.block);
    return l;
  }

  /// El llenado por anchura desde [queue] (las celdas ya puestas). Con
  /// [down] (la de cielo), la luz entera baja derecho sin perder (como
  /// Minecraft: un pozo o un barranco abierto queda iluminado hasta el
  /// fondo; lo que dobla a un costado se apaga de a poco).
  void _spread(Uint8List v, ListQueue<int> queue, {bool down = false}) {
    final plane = nx * ny;
    while (queue.isNotEmpty) {
      final n = queue.removeFirst();
      final i = n % nx, j = (n ~/ nx) % ny, k = n ~/ plane;
      var downN = -1;
      if (down && v[n] == full) {
        final (bi, bj, bk) = below(gx0 + i, gy0 + j, gz0 + k);
        final di = bi - gx0, dj = bj - gy0, dk = bk - gz0;
        if (di >= 0 && dj >= 0 && dk >= 0 && di < nx && dj < ny && dk < nz) {
          downN = index(di, dj, dk);
          if (air[downN] == 1 && v[downN] < full) {
            v[downN] = full;
            queue.add(downN);
          }
        }
      }
      final next = v[n] - fall;
      if (next <= 0) continue;
      if (i > 0) _to(v, queue, n - 1, downN, next);
      if (i < nx - 1) _to(v, queue, n + 1, downN, next);
      if (j > 0) _to(v, queue, n - nx, downN, next);
      if (j < ny - 1) _to(v, queue, n + nx, downN, next);
      if (k > 0) _to(v, queue, n - plane, downN, next);
      if (k < nz - 1) _to(v, queue, n + plane, downN, next);
    }
  }

  void _to(Uint8List v, ListQueue<int> queue, int m, int downN, int next) {
    if (m != downN && air[m] == 1 && v[m] < next) {
      v[m] = next;
      queue.add(m);
    }
  }

  /// Las celdas de roca toman la mayor de sus vecinas de aire: junto a la
  /// pared la interpolación no se oscurece.
  void _fillRock(Uint8List v) {
    final plane = nx * ny;
    final out = Uint8List.fromList(v);
    for (var n = 0; n < v.length; n++) {
      if (air[n] == 1) continue;
      final i = n % nx, j = (n ~/ nx) % ny, k = n ~/ plane;
      var best = 0;
      if (i > 0) best = _best(v, n - 1, best);
      if (i < nx - 1) best = _best(v, n + 1, best);
      if (j > 0) best = _best(v, n - nx, best);
      if (j < ny - 1) best = _best(v, n + nx, best);
      if (k > 0) best = _best(v, n - plane, best);
      if (k < nz - 1) best = _best(v, n + plane, best);
      out[n] = best;
    }
    v.setAll(0, out);
  }

  int _best(Uint8List v, int m, int best) =>
      air[m] == 1 && v[m] > best ? v[m] : best;

  static int _in(int i, int most) => i < 0 ? 0 : (i > most ? most : i);
  static double _unit(double x) => x <= 0 ? 0.0 : (x > 1 ? 1.0 : x);

  /// Trilineal de [v] (o del aire si [v] es null) en (x, y, z).
  double sample(double x, double y, double z, [Uint8List? v]) {
    final fx = x / cell - gx0 - 0.5,
        fy = y / cell - gy0 - 0.5,
        fz = z / cell - gz0 - 0.5;
    final i = _in(fx.floor(), nx - 2),
        j = _in(fy.floor(), ny - 2),
        k = _in(fz.floor(), nz - 2);
    final tx = _unit(fx - i), ty = _unit(fy - j), tz = _unit(fz - k);
    final a = v ?? air;
    // La celda y sus vecinas: +1 en x, +nx en y, +plane en z. Sin una
    // función adentro ni `clamp` (basura, `rendimiento.md` §10.21).
    final o = index(i, j, k), p = o + nx, q = o + nx * ny, r = q + nx;
    final c00 = a[o] + (a[o + 1] - a[o]) * tx;
    final c10 = a[p] + (a[p + 1] - a[p]) * tx;
    final c01 = a[q] + (a[q + 1] - a[q]) * tx;
    final c11 = a[r] + (a[r + 1] - a[r]) * tx;
    final c0 = c00 + (c10 - c00) * ty, c1 = c01 + (c11 - c01) * ty;
    return c0 + (c1 - c0) * tz;
  }

  /// El canal del vértice (§13.2) en (x, y, z) con normal (ux, uy, uz):
  /// (cielo × AO, bloque × AO), de 0 a 1 (se interpolan bien en el
  /// triángulo; empacados en un número no).
  (double, double) vertex(
      double x, double y, double z, double ux, double uy, double uz) {
    vertexInto(x, y, z, ux, uy, uz, _out);
    return (_out[0], _out[1]);
  }

  static final Float64List _out = Float64List(2);

  /// [vertex] en [out], sin crear nada.
  void vertexInto(double x, double y, double z, double ux, double uy,
      double uz, Float64List out) {
    final s = _unit(sample(x, y, z, sky) / full);
    final b = _unit(sample(x, y, z, block) / full);
    final ao = this.ao(x, y, z, ux, uy, uz);
    out[0] = s * ao;
    out[1] = b * ao;
  }

  /// El AO del vértice: el aire de la rejilla [aoOffset] u afuera por la
  /// normal (de [aoFloor] en un rincón cerrado a 1 al aire).
  double ao(double x, double y, double z, double ux, double uy, double uz) {
    final a = _unit(
        sample(x + ux * aoOffset, y + uy * aoOffset, z + uz * aoOffset));
    return aoFloor + (1 - aoFloor) * a;
  }

  static const aoOffset = 0.75, aoFloor = 0.45;

  /// La celda del mundo de (x, y, z).
  static (int, int, int) cellOf(double x, double y, double z) =>
      ((x / cell).floor(), (y / cell).floor(), (z / cell).floor());

  /// Si la celda del mundo (gi, gj, gk) está en la caja.
  bool has(int gi, int gj, int gk) =>
      gi >= gx0 &&
      gj >= gy0 &&
      gk >= gz0 &&
      gi < gx0 + nx &&
      gj < gy0 + ny &&
      gk < gz0 + nz;

  /// Si la celda del mundo es aire (false fuera de la caja).
  bool isAir(int gi, int gj, int gk) =>
      has(gi, gj, gk) && air[index(gi - gx0, gj - gy0, gk - gz0)] == 1;

  /// La vecina de abajo (hacia el centro del planeta) de la celda del
  /// mundo: el eje que más apunta hacia abajo.
  static (int, int, int) below(int gi, int gj, int gk, [int sign = -1]) {
    final x = (gi + 0.5), y = (gj + 0.5), z = (gk + 0.5);
    final ax = x.abs(), ay = y.abs(), az = z.abs();
    if (ax >= ay && ax >= az) return (gi + sign * x.sign.toInt(), gj, gk);
    if (ay >= az) return (gi, gj + sign * y.sign.toInt(), gk);
    return (gi, gj, gk + sign * z.sign.toInt());
  }

  /// La de arriba.
  static (int, int, int) above(int gi, int gj, int gk) =>
      below(gi, gj, gk, 1);

  /// Distancia (en celdas) que alcanza una luz de [from]: hasta 0.
  static int reach(int from) => (from / fall).ceil();

  /// Para pruebas: la luz máxima (cielo o bloque) de la celda del mundo.
  int lightAt(int gi, int gj, int gk) {
    if (!has(gi, gj, gk)) return 0;
    final n = index(gi - gx0, gj - gy0, gk - gz0);
    return math.max(sky[n], block[n]);
  }
}
