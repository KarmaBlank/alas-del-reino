import 'dart:math' as math;
import 'dart:typed_data';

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
    var ci = (((u + 1) / 2) * chunks).floor();
    var cj = (((v + 1) / 2) * chunks).floor();
    if (ci < 0) ci = 0;
    if (ci > chunks - 1) ci = chunks - 1;
    if (cj < 0) cj = 0;
    if (cj > chunks - 1) cj = chunks - 1;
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
  ///
  /// Sin crear vectores: se llama miles de veces por sección mallada y la
  /// basura frena a todos los hilos (`rendimiento.md` §10.13). Los puntos
  /// intermedios pasan por float32 ([_uvTmp]), como en un [Vector3].
  static ({int face, double u, double v}) faceUv(Vector3 d) {
    final face = faceUvInto(d, _uvOut);
    return (face: face, u: _uvOut[0], v: _uvOut[1]);
  }

  static final Float64List _uvOut = Float64List(2);

  /// [faceUv] sin crear nada: devuelve la cara y deja (u, v) en [out].
  static int faceUvInto(Vector3 d, Float64List out) {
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
    final da = d.dot(f.a), db = d.dot(f.b);
    var u = _unit(da / dn), v = _unit(db / dn);
    const h = 1e-6;
    for (var k = 0; k < 4; k++) {
      _project(f, u, v);
      final pa = _uvTmp[0], pb = _uvTmp[1];
      final eu = pa - da, ev = pb - db;
      if (eu.abs() < 1e-12 && ev.abs() < 1e-12) break;
      _project(f, u + h, v);
      final a11 = (_uvTmp[0] - pa) / h;
      final a21 = (_uvTmp[1] - pb) / h;
      _project(f, u, v + h);
      final a12 = (_uvTmp[0] - pa) / h;
      final a22 = (_uvTmp[1] - pb) / h;
      final det = a11 * a22 - a12 * a21;
      if (det.abs() < 1e-15) break;
      u -= (eu * a22 - ev * a12) / det;
      v -= (ev * a11 - eu * a21) / det;
      u = _unit(u);
      v = _unit(v);
    }
    out[0] = u;
    out[1] = v;
    return face;
  }

  static double _unit(double x) => x < -1.0 ? -1.0 : (x > 1.0 ? 1.0 : x);

  /// Lo que deja [_project]: la parte en `a` y en `b`.
  static final Float64List _uvTmp = Float64List(2);
  static final Float32List _uvDir = Float32List(3);

  /// La dirección de (u, v) ([direction]), proyectada en los ejes de [f].
  static void _project(CubeFace f, double u, double v) {
    final x = f.n.x + u * f.a.x + v * f.b.x;
    final y = f.n.y + u * f.a.y + v * f.b.y;
    final z = f.n.z + u * f.a.z + v * f.b.z;
    final x2 = x * x, y2 = y * y, z2 = z * z;
    _uvDir[0] = x * math.sqrt(1 - y2 / 2 - z2 / 2 + y2 * z2 / 3);
    _uvDir[1] = y * math.sqrt(1 - z2 / 2 - x2 / 2 + z2 * x2 / 3);
    _uvDir[2] = z * math.sqrt(1 - x2 / 2 - y2 / 2 + x2 * y2 / 3);
    final px = _uvDir[0], py = _uvDir[1], pz = _uvDir[2];
    _uvTmp[0] = px * f.a.x + py * f.a.y + pz * f.a.z;
    _uvTmp[1] = px * f.b.x + py * f.b.y + pz * f.b.z;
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
