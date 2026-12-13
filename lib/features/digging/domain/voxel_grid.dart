import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/terrain_lod.dart';

/// La rejilla de voxels del planeta (`picar.md` §2): cada cara del cubo
/// (la misma proyección «spherify» que los parches del terreno,
/// `terrain_lod.dart`) partida en [cells] × [cells] columnas, y cada
/// columna en capas de [layer] u de radio. Con radio 12 500 la columna
/// mide ~0,15 u: el viajero (~0,5 u) mide unos 3 cubitos.
///
/// Las columnas se agrupan en trozos de [chunk] × [chunk] (~2,4 u): un
/// trozo se vuelve voxels (se dibuja con cubitos y el terreno de alturas
/// se hunde debajo) cuando alguien lo pica o pone algo cerca.
///
/// Un cubito se nombra con una clave entera estable (cara, columna, capa)
/// igual en todas las PCs: es lo único que se guarda y se comparte.
/// Dart puro.
abstract final class VoxelGrid {
  /// Columnas por lado de una cara (2^17).
  static const cells = 1 << 17;

  /// Columnas por lado de un trozo.
  static const chunk = 16;

  /// Trozos por lado de una cara.
  static const chunks = cells ~/ chunk;

  /// Alto de una capa (u).
  static const layer = 0.15;

  /// Capa más baja que se puede nombrar (bajo el mar) y cuántas hay.
  static const minLayer = -1024;
  static const layerCount = 4096;

  /// Capas que se hunde el terreno de alturas bajo un trozo picado (12 u,
  /// lo que era la roca dura de `picar.md` §3.1). La roca dura ahora está
  /// a 80 u (`cuevas_v2.md` §2, [DigOps.maxDepth]); el hundido no baja
  /// más: las cuevas de ruido empiezan a 14 u y así nunca lo ven.
  static const maxDepth = 80;

  /// Cuánto se hunde el terreno de alturas bajo un trozo de voxels (u).
  static const sink = (maxDepth + 2) * layer;

  // ── Secciones (`cuevas_v2.md` §5) ──────────────────────────────────

  /// Capas por sección: un trozo de 16 × 16 columnas × 64 capas (9,6 u).
  static const sectionLayers = 64;

  /// La sección que contiene la capa [l].
  static int sectionOfLayer(int l) => (l / sectionLayers).floor();

  /// Clave de la sección [s] del trozo [chunk] (s de −16 a 47).
  static int sectionKey(int chunk, int s) => ((s + 32) << 29) | chunk;
  static int chunkOfSection(int key) => key & ((1 << 29) - 1);
  static int sectionIndex(int key) => (key >> 29) - 32;

  /// Ancho de una columna en coordenadas de cara (−1..1).
  static const cellSize = 2 / cells;

  // ── Claves ─────────────────────────────────────────────────────────

  /// Clave de la columna (cara, i, j).
  static int columnKey(int face, int i, int j) => (face << 34) | (i << 17) | j;
  static int faceOfColumn(int c) => c >> 34;
  static int iOf(int c) => (c >> 17) & (cells - 1);
  static int jOf(int c) => c & (cells - 1);

  /// Clave del cubito: columna y capa.
  static int cellKey(int column, int layerIndex) =>
      (column << 12) | (layerIndex - minLayer);
  static int columnOf(int cell) => cell >> 12;
  static int layerOf(int cell) => (cell & (layerCount - 1)) + minLayer;

  /// Clave del trozo (cara, ci, cj).
  static int chunkKey(int face, int ci, int cj) => (face << 26) | (ci << 13) | cj;
  static int chunkOfColumn(int c) =>
      chunkKey(faceOfColumn(c), iOf(c) ~/ chunk, jOf(c) ~/ chunk);
  static int faceOfChunk(int k) => k >> 26;
  static int ciOf(int k) => (k >> 13) & (chunks - 1);
  static int cjOf(int k) => k & (chunks - 1);

  /// El trozo que contiene el punto (u, v) de la cara [face].
  static int chunkAtUv(int face, double u, double v) {
    final ci = (((u + 1) / 2) * chunks).floor().clamp(0, chunks - 1);
    final cj = (((v + 1) / 2) * chunks).floor().clamp(0, chunks - 1);
    return chunkKey(face, ci, cj);
  }

  // ── Geometría ──────────────────────────────────────────────────────

  /// Coordenada de cara del borde [i] (0..cells).
  static double edge(int i) => -1 + i * cellSize;

  /// Dirección unitaria del punto (u, v) de la cara [face].
  static Vector3 direction(int face, double u, double v) {
    final f = cubeFaces[face];
    return cubeToSphere(
      f.n.x + u * f.a.x + v * f.b.x,
      f.n.y + u * f.a.y + v * f.b.y,
      f.n.z + u * f.a.z + v * f.b.z,
    );
  }

  /// Centro de la columna [c] (dirección unitaria).
  static Vector3 columnDirection(int c) => direction(faceOfColumn(c),
      edge(iOf(c)) + cellSize / 2, edge(jOf(c)) + cellSize / 2);

  /// Radio del fondo de la capa [l] con el planeta de radio [radius].
  static double layerBottom(double radius, int l) => radius + l * layer;

  /// La capa que contiene el radio [r].
  static int layerAt(double radius, double r) =>
      ((r - radius) / layer).floor().clamp(minLayer, minLayer + layerCount - 1);

  /// Capa de la superficie natural: la última sólida (su tapa queda en
  /// el suelo o hasta una capa encima, nunca debajo).
  static int naturalTop(double radius, double groundRadius) =>
      layerAt(radius, groundRadius);

  /// La cara y las coordenadas (u, v) de la dirección [d]: la inversa de
  /// [direction] (Newton sobre la proyección, 3 pasos bastan).
  static ({int face, double u, double v}) faceUv(Vector3 d) {
    final ax = d.x.abs(), ay = d.y.abs(), az = d.z.abs();
    final int face;
    if (ax >= ay && ax >= az) {
      face = d.x > 0 ? 0 : 1;
    } else if (ay >= az) {
      face = d.y > 0 ? 2 : 3;
    } else {
      face = d.z > 0 ? 4 : 5;
    }
    final f = cubeFaces[face];
    final dn = d.dot(f.n);
    // Primera aproximación: proyección gnomónica.
    var u = (d.dot(f.a) / dn).clamp(-1.0, 1.0);
    var v = (d.dot(f.b) / dn).clamp(-1.0, 1.0);
    const h = 1e-6;
    for (var k = 0; k < 4; k++) {
      final p = direction(face, u, v);
      final eu = p.dot(f.a) - d.dot(f.a), ev = p.dot(f.b) - d.dot(f.b);
      if (eu.abs() < 1e-12 && ev.abs() < 1e-12) break;
      final pu = direction(face, u + h, v), pv = direction(face, u, v + h);
      final a11 = (pu.dot(f.a) - p.dot(f.a)) / h;
      final a21 = (pu.dot(f.b) - p.dot(f.b)) / h;
      final a12 = (pv.dot(f.a) - p.dot(f.a)) / h;
      final a22 = (pv.dot(f.b) - p.dot(f.b)) / h;
      final det = a11 * a22 - a12 * a21;
      if (det.abs() < 1e-15) break;
      u -= (eu * a22 - ev * a12) / det;
      v -= (ev * a11 - eu * a21) / det;
      u = u.clamp(-1.0, 1.0);
      v = v.clamp(-1.0, 1.0);
    }
    return (face: face, u: u, v: v);
  }

  /// La columna de la dirección [d].
  static int columnAt(Vector3 d) {
    final f = faceUv(d);
    final i = (((f.u + 1) / cellSize).floor()).clamp(0, cells - 1);
    final j = (((f.v + 1) / cellSize).floor()).clamp(0, cells - 1);
    return columnKey(f.face, i, j);
  }

  /// Las columnas del trozo [k], fila por fila.
  static Iterable<int> columnsOf(int k) sync* {
    final face = faceOfChunk(k);
    final i0 = ciOf(k) * chunk, j0 = cjOf(k) * chunk;
    for (var j = 0; j < chunk; j++) {
      for (var i = 0; i < chunk; i++) {
        yield columnKey(face, i0 + i, j0 + j);
      }
    }
  }

  /// Los trozos a menos de [margin] columnas del borde que toca la
  /// columna [c] (incluido el suyo): los que hay que volver voxels para
  /// que el hoyo nunca quede pegado al terreno de alturas.
  static Set<int> chunksAround(int c, int margin) {
    final face = faceOfColumn(c), i = iOf(c), j = jOf(c);
    final out = <int>{};
    for (var dj = -margin; dj <= margin; dj += margin) {
      for (var di = -margin; di <= margin; di += margin) {
        final ii = (i + di).clamp(0, cells - 1), jj = (j + dj).clamp(0, cells - 1);
        out.add(chunkKey(face, ii ~/ chunk, jj ~/ chunk));
      }
    }
    if (margin == 0) out.add(chunkOfColumn(c));
    return out;
  }

  /// Ancho aproximado de una columna (u) en un planeta de [radius].
  static double columnWidth(double radius) =>
      radius * math.pi / 2 * cellSize;

  /// Ancho de verdad de la columna [c] (u) en un planeta de [radius]: el
  /// menor de sus dos lados, medido. [columnWidth] lo pasa ~2 veces (0,30
  /// contra 0,11–0,19 u: más angostas hacia las esquinas de la cara), así
  /// que para saber cuántas columnas toca una esfera se usa este
  /// (`picar.md` §5; si no, una sala de cueva dejaba trozos sin re-mallar).
  static double localColumnWidth(int c, double radius) {
    final face = faceOfColumn(c);
    final u = edge(iOf(c)) + cellSize / 2, v = edge(jOf(c)) + cellSize / 2;
    final p = direction(face, u, v);
    final a = direction(face, u + cellSize, v).distanceTo(p);
    final b = direction(face, u, v + cellSize).distanceTo(p);
    return math.min(a, b) * radius;
  }
}
