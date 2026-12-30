import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/biome.dart';
import '../../planet/domain/planet_config.dart';
import '../domain/cave_field.dart';
import '../domain/dig_materials.dart';
import '../domain/dig_ops.dart';
import '../domain/dig_ores.dart';
import '../domain/voxel_grid.dart';
import 'cave_light.dart';
import 'cave_v3_switch.dart';
import 'dig_base.dart';

/// Vecinos re-mallados de un trozo (bits): −i, +i, −j, +j. Del lado sin
/// vecino, la malla se lleva al borde y a la altura del suelo natural
/// para tocar el parche en la misma arista (`picar.md` §5).
abstract final class DigSides {
  static const lowI = 1, highI = 2, lowJ = 4, highJ = 8;

  /// Abajo y arriba (solo en [DigChunkMesh.touches]).
  static const low = 16, high = 32;
}

/// Las uniones por aire entre los 6 lados de una sección (`cuevas_v2.md`
/// §5): el bit `a * 6 + b` (y el `b * 6 + a`) dice que del lado a se llega
/// al b sin cruzar roca. Los lados, en el orden de [DigSides]: 0 lowI,
/// 1 highI, 2 lowJ, 3 highJ, 4 abajo, 5 arriba.
abstract final class DigLinks {
  /// Toda de aire (o sin saber todavía): todo se une con todo.
  static const all = (1 << 36) - 1;

  /// Toda de roca: nada se une.
  static const none = 0;

  static bool joins(int links, int a, int b) => (links >> (a * 6 + b)) & 1 != 0;

  /// Las uniones de una rejilla de densidad ([f], roca > 0) en la caja de
  /// puntos [p0]..[p1] × [q0]..[q1] × [l0]..[l1] (inclusive) de una rejilla
  /// de [np] × [np] puntos por capa: relleno por inundación de cada bolsa
  /// de aire y, por bolsa, los lados que toca.
  static int of(Float64List f, int np, int p0, int p1, int q0, int q1,
      int l0, int l1) {
    final w = p1 - p0 + 1, h = q1 - q0 + 1, d = l1 - l0 + 1;
    final seen = _seen(w * h * d), stack = _stack;
    var links = 0;
    for (var start = 0; start < w * h * d; start++) {
      if (seen[start] != 0) continue;
      final sp = start % w, sq = (start ~/ w) % h, sl = start ~/ (w * h);
      if (f[((l0 + sl) * np + q0 + sq) * np + p0 + sp] > 0) {
        seen[start] = 1;
        continue;
      }
      var sides = 0, top = 0;
      stack[top++] = start;
      seen[start] = 1;
      while (top > 0) {
        final k = stack[--top];
        final p = k % w, q = (k ~/ w) % h, l = k ~/ (w * h);
        if (p == 0) sides |= 1;
        if (p == w - 1) sides |= 2;
        if (q == 0) sides |= 4;
        if (q == h - 1) sides |= 8;
        if (l == 0) sides |= 16;
        if (l == d - 1) sides |= 32;
        // Las seis vecinas sin una función adentro: era un objeto por
        // celda de aire (`rendimiento.md` §10.21).
        final at = ((l0 + l) * np + q0 + q) * np + p0 + p;
        if (p > 0) top = _visit(f, seen, stack, top, k - 1, at - 1);
        if (p < w - 1) top = _visit(f, seen, stack, top, k + 1, at + 1);
        if (q > 0) top = _visit(f, seen, stack, top, k - w, at - np);
        if (q < h - 1) top = _visit(f, seen, stack, top, k + w, at + np);
        if (l > 0) top = _visit(f, seen, stack, top, k - w * h, at - np * np);
        if (l < d - 1) {
          top = _visit(f, seen, stack, top, k + w * h, at + np * np);
        }
      }
      for (var a = 0; a < 6; a++) {
        if (sides & (1 << a) == 0) continue;
        for (var b = 0; b < 6; b++) {
          if (sides & (1 << b) != 0) links |= 1 << (a * 6 + b);
        }
      }
    }
    return links;
  }

  /// Anota la celda [k] (el punto [at] de la rejilla) si es de aire y no
  /// se vio; devuelve cuántas quedan por mirar.
  @pragma('vm:prefer-inline')
  static int _visit(Float64List f, Uint8List seen, Int32List stack, int top,
      int k, int at) {
    if (seen[k] != 0) return top;
    seen[k] = 1;
    if (f[at] > 0) return top;
    stack[top] = k;
    return top + 1;
  }

  static Uint8List _seenRoom = Uint8List(0);
  static Int32List _stack = Int32List(0);

  static Uint8List _seen(int n) {
    if (_seenRoom.length < n) {
      _seenRoom = Uint8List(n);
      _stack = Int32List(n);
    } else {
      _seenRoom.fillRange(0, n, 0);
    }
    return _seenRoom;
  }
}

/// Las rejillas grandes de una sección (cientos de KB), guardadas en este
/// hilo de una a la otra: armarlas de nuevo cada vez llenaba la memoria y
/// la limpieza frena a todos los hilos, también al que dibuja
/// (`rendimiento.md` §10.21). Quien las pide escribe lo que usa.
///
/// Campos sueltos y no un mapa por tamaño: al sacar la lista de un mapa el
/// compilador pierde su clase exacta y cada número leído es un objeto (de
/// 0,8 a 3,2 MB por sección, medido).
Float64List _densityRoom = Float64List(0);
Int32List _vertexRoom = Int32List(0);
Float64List _latticeRoom = Float64List(0);

Float64List _latticeValues(int size) => _latticeRoom.length >= size
    ? _latticeRoom
    : _latticeRoom = Float64List(size);

/// Lo que sube la malla re-mallada sobre el parche para no pelear en
/// profundidad (`picar.md` §5). Los vértices del borde del conjunto (los
/// que se llevan a la línea del borde) no suben: así tocan el parche en
/// la misma arista, sin una rendija por donde se viera lo hundido (una
/// línea negra en el pasto).
const digLift = 0.008;

/// La malla de una sección re-mallada (`cuevas_v2.md` §5), relativa a
/// [origin] (para no perder precisión a radio 12 500). Con uv para
/// `terrain.fmat` (sin copas). [chunk] es la clave de la sección
/// ([VoxelGrid.sectionKey]) o, en [buildDigChunk], la del trozo.
///
/// [touches]: los costados donde la superficie llega al borde (bits de
/// [DigSides] y [DigSides.low]/[DigSides.high] para abajo y arriba): ahí
/// hace falta la sección vecina para no dejar la cueva abierta al vacío.
class DigChunkMesh {
  DigChunkMesh(this.chunk, this.origin, this.positions, this.normals,
      this.colors, this.uvs, this.indices,
      {this.touches = 0,
      this.buildUs = 0,
      Float32List? spots,
      this.links = DigLinks.all,
      this.water})
      : spots = spots ?? Float32List(0);
  final int chunk;
  final Vector3 origin;
  final Float32List positions, normals, colors, uvs;
  final Uint32List indices;
  final int touches;

  /// Qué lados se unen por aire dentro de la sección ([DigLinks]): para la
  /// oclusión por conectividad (`cuevas_v2.md` §5).
  final int links;

  /// Lo que tardó en el isolate (µs).
  final int buildUs;

  /// Los puntos de piso y de techo de las cuevas de ruido de la sección
  /// (`cuevas_v2.md` §7): de a 4 (x, y, z, tipo), tipo [spotFloor] o
  /// [spotCeiling]. Salen solo del campo (sin lo picado): iguales en todas
  /// las PCs y no se mueven al picar.
  final Float32List spots;
  /// La superficie de los lagos de la sección (`cuevas_v2.md` §8), o
  /// null.
  final DigWater? water;

  int get triangleCount => indices.length ~/ 3;
  bool get isEmpty => indices.isEmpty;
}

/// La superficie del agua de los acuíferos en una sección (`cuevas_v2.md`
/// §8), para `lake.fmat`: posiciones relativas a [origin]; uv = el
/// punto en el plano (u, cada 512 u vuelve a 0); color: r = 125 (sin
/// orilla: el disco de la poza mide 1000 u), g y b = 100 (sin cascada), a
/// = 0,3 hondo, 1 donde hay roca a menos de 0,6 u debajo (más claro).
class DigWater {
  DigWater(this.origin, this.positions, this.normals, this.colors, this.uvs,
      this.indices);
  final Vector3 origin;
  final Float32List positions, normals, colors, uvs;
  final Uint32List indices;
}

/// La superficie del agua en la rejilla [f] de una sección: un cuadro por
/// celda entre columnas vecinas cuyas 4 esquinas están en la misma celda
/// de acuífero, con el nivel dentro de las capas propias ([lo0]..[hi0]),
/// a más de [CaveField.aquiferDry] u bajo el suelo ([b]) y con hueco al
/// nivel en alguna esquina (las demás quedan dentro de la roca, que las
/// tapa). [p0]..[p1]: las columnas propias (cada sección pone los cuadros
/// de sus columnas hacia la siguiente).
DigWater? _waterOf(CaveField field, Float64List f, int layers, Float64List b,
    List<Vector3> dirs, int np, int p0, int p1, double lo, double layer,
    double lo0, double hi0, double Function(int) uP, double Function(int) vP) {
  final n = p1 - p0 + 2;
  final level = Float64List(n * n), rho = Float64List(n * n);
  final wet = Uint8List(n * n);
  var any = false;
  for (var q = 0; q < n; q++) {
    for (var p = 0; p < n; p++) {
      final k = (q + p0) * np + p + p0;
      final d = dirs[k];
      final l = field.waterLevel(d.x * lo, d.y * lo, d.z * lo);
      level[q * n + p] = l;
      if (l < lo0 || l >= hi0 || l > b[k] - CaveField.aquiferDry) {
        level[q * n + p] = double.nan;
        continue;
      }
      double at(double r) {
        final x = (r - lo) / layer;
        final i = math.min(layers - 2, math.max(0, x.floor()));
        final t = x - i;
        return f[(i * np + q + p0) * np + p + p0] * (1 - t) +
            f[((i + 1) * np + q + p0) * np + p + p0] * t;
      }

      // Un túnel que cortó el lecho: sin agua colgando sobre él.
      final bed = l - CaveField.lakeDepth - 0.5;
      if (bed >= lo && at(l) <= 0 && at(bed) <= 0) {
        level[q * n + p] = double.nan;
        continue;
      }
      if (at(l) <= 0) {
        wet[q * n + p] = 1;
        any = true;
      }
      rho[q * n + p] = at(l - 0.6) > 0 ? 1 : 0.3;
    }
  }
  if (!any) return null;
  final pos = <double>[], nor = <double>[], col = <double>[], uv = <double>[];
  final idx = <int>[];
  final vix = Int32List(n * n)..fillRange(0, n * n, -1);
  Vector3? origin;
  int vertex(int p, int q) {
    final k = q * n + p;
    if (vix[k] >= 0) return vix[k];
    final d = dirs[(q + p0) * np + p + p0];
    final w = d * level[k];
    origin ??= Vector3((w.x / originGrid).roundToDouble() * originGrid,
        (w.y / originGrid).roundToDouble() * originGrid,
        (w.z / originGrid).roundToDouble() * originGrid);
    final o = origin!;
    pos.addAll([w.x - o.x, w.y - o.y, w.z - o.z]);
    nor.addAll([d.x, d.y, d.z]);
    col.addAll([125, 100, 100, rho[k]]);
    final arc = field.sea * math.pi / 4;
    uv.addAll([
      ((uP(p + p0) + 1) * arc) % 512 / caveWaterSpan,
      ((vP(q + p0) + 1) * arc) % 512 / caveWaterSpan,
    ]);
    return vix[k] = pos.length ~/ 3 - 1;
  }

  for (var q = 0; q < n - 1; q++) {
    for (var p = 0; p < n - 1; p++) {
      final a = q * n + p, b1 = a + 1, c = a + n, e = a + n + 1;
      final l = level[a];
      if (l.isNaN || level[b1] != l || level[c] != l || level[e] != l) {
        continue;
      }
      if (wet[a] + wet[b1] + wet[c] + wet[e] == 0) continue;
      final va = vertex(p, q), vb = vertex(p + 1, q);
      final vc = vertex(p, q + 1), ve = vertex(p + 1, q + 1);
      idx.addAll([va, vb, ve, va, ve, vc]);
    }
  }
  if (idx.isEmpty) return null;
  return DigWater(origin!, Float32List.fromList(pos), Float32List.fromList(nor),
      Float32List.fromList(col), Float32List.fromList(uv),
      Uint32List.fromList(idx));
}

/// Lo que se manda al isolate: el planeta, las secciones, sus vecinos y
/// las operaciones que las tocan (en orden). [caves]: con las cuevas de
/// ruido (`cuevas_v2.md`).
typedef DigChunkJob = ({
  PlanetConfig config,
  bool caves,
  List<
          ({
            int section,
            int sides,
            List<List<num>> ops,
            bool cave,
            int stride,
            int skirt
          })>
      chunks,
});

/// Corre en un isolate: re-malla las secciones del trabajo.
List<DigChunkMesh> buildDigChunks(DigChunkJob job) {
  final base = DigBase.shared(job.config);
  final field = job.caves ? caveFieldOf(job.config, base) : null;
  // Las secciones vecinas pisan sus cajas de luz casi enteras (2,4 u de
  // sección contra 24 u de margen): la densidad natural de cada celda
  // queda guardada en este hilo de un trabajo al otro
  // (`rendimiento.md` §10.13). Solo depende de la semilla.
  final last = _keptCells;
  final cells = last != null &&
          identical(last.base, base) &&
          identical(last.field, field)
      ? last
      : _keptCells = LightCells(base, field);
  return withLightCells(() => _buildAll(job, base, field), cells);
}

LightCells? _keptCells;

/// La densidad natural (suelo, densidad) de las celdas de la rejilla de
/// luz ya muestreadas (§13.1), en una tabla de tamaño fijo: 64³ celdas
/// (128 u de lado sin pisarse); otra celda en el mismo lugar la reemplaza.
class LightCells {
  LightCells([this.base, this.field]);

  final DigBase? base;
  final CaveField? field;

  final Int64List _keys = Int64List(1 << 18);
  final Float64List _values = Float64List(2 << 18);

  static int _slot(int i, int j, int k) =>
      (i & 63) | (j & 63) << 6 | (k & 63) << 12;

  static int _key(int i, int j, int k) =>
      ((i + 32768) << 32) | ((j + 32768) << 16) | (k + 32768);

  /// El lugar de la celda si está guardada, o −1.
  int find(int i, int j, int k) {
    final s = _slot(i, j, k);
    return _keys[s] == _key(i, j, k) ? s : -1;
  }

  double groundAt(int s) => _values[s * 2];
  double densityAt(int s) => _values[s * 2 + 1];

  int put(int i, int j, int k, double ground, double density) {
    final s = _slot(i, j, k);
    _keys[s] = _key(i, j, k);
    _values[s * 2] = ground;
    _values[s * 2 + 1] = density;
    return s;
  }
}

/// Corre [f] con la densidad de las celdas de luz guardada entre
/// secciones (un trabajo de mallado).
T withLightCells<T>(T Function() f, [LightCells? cells]) {
  final old = _lightCells;
  _lightCells = cells ?? old ?? LightCells();
  try {
    return f();
  } finally {
    _lightCells = old;
  }
}

LightCells? _lightCells;

List<DigChunkMesh> _buildAll(DigChunkJob job, DigBase base, CaveField? field) {
  return [
    for (final c in job.chunks)
      buildDigSection(
          base,
          field,
          c.section,
          [
            for (final o in c.ops) ?DigOp.fromList(o),
          ],
          c.sides,
          cave: c.cave,
          stride: c.stride,
          skirt: c.skirt),
  ];
}

/// El rango de radios que hay que mallar en el trozo [chunk] por el suelo
/// y las operaciones [ops] (como antes de las secciones): del fondo de lo
/// picado hasta el aire sobre lo sumado.
({double lo, double hi}) digRangeOf(
    DigBase base, int chunk, List<DigOp> ops) {
  const n = VoxelGrid.chunk;
  final face = VoxelGrid.faceOfChunk(chunk);
  final i0 = VoxelGrid.ciOf(chunk) * n, j0 = VoxelGrid.cjOf(chunk) * n;
  var lo = double.infinity, hi = -double.infinity;
  for (var q = 0; q <= n; q += n ~/ 4) {
    for (var p = 0; p <= n; p += n ~/ 4) {
      final r = base.radiusAt(
          face, VoxelGrid.edge(i0 + p), VoxelGrid.edge(j0 + q));
      lo = math.min(lo, r);
      hi = math.max(hi, r);
    }
  }
  final minB = lo, maxB = hi;
  lo -= 0.45;
  hi += 0.45;
  for (final o in ops) {
    final len = o.center.length;
    switch (o.kind) {
      case DigOpKind.dig:
      case DigOpKind.carve:
        lo = math.min(lo, len - o.radius - 0.3);
      case DigOpKind.add:
        hi = math.max(hi, len + o.radius + 0.3);
      case DigOpKind.flat:
      case DigOpKind.flatCut:
        lo = math.min(lo, o.plane - 0.3);
        hi = math.max(hi, o.plane + 0.3);
      // Una entrada (§13.7): [windowReach] u bajo el suelo (desde afuera,
      // lo que se ve hacia adentro; las secciones de cueva de siempre
      // cargan solo alrededor del viajero ya bajo tierra).
      case DigOpKind.window:
        lo = math.min(lo, len - windowReach);
    }
  }
  lo = math.max(lo, minB - DigOps.maxDepth - 0.6);
  hi = math.min(hi, maxB + 3.6);
  return (lo: lo, hi: hi);
}

/// Las secciones del trozo [chunk] entre los radios [lo] y [hi] en un
/// planeta de radio [radius].
Iterable<int> sectionsBetween(double radius, double lo, double hi) sync* {
  final a = VoxelGrid.sectionOfLayer(((lo - radius) / VoxelGrid.layer).floor());
  final b = VoxelGrid.sectionOfLayer(((hi - radius) / VoxelGrid.layer).floor());
  for (var s = a; s <= b; s++) {
    yield s;
  }
}

/// El trozo [chunk] entero (todas las secciones de su rango) en una malla:
/// para las pruebas y lo que necesite la columna junta.
DigChunkMesh buildDigChunk(
    DigBase base, int chunk, List<DigOp> ops, int sides,
    {bool cave = false, CaveField? field}) {
  final range = digRangeOf(base, chunk, ops);
  final parts = [
    for (final s in sectionsBetween(base.planetRadius, range.lo, range.hi))
      buildDigSection(base, field, VoxelGrid.sectionKey(chunk, s), ops, sides,
          cave: cave),
  ];
  return mergeDigMeshes(chunk, parts);
}

/// Junta [parts] en una malla (con el origen de la primera).
DigChunkMesh mergeDigMeshes(int chunk, List<DigChunkMesh> parts) {
  final spots = Float32List.fromList([for (final m in parts) ...m.spots]);
  final full = [for (final m in parts) if (!m.isEmpty) m];
  if (full.isEmpty) {
    return DigChunkMesh(chunk, parts.isEmpty ? Vector3.zero() : parts.first.origin,
        Float32List(0), Float32List(0), Float32List(0), Float32List(0),
        Uint32List(0));
  }
  if (full.length == 1) {
    final m = full.first;
    return DigChunkMesh(chunk, m.origin, m.positions, m.normals, m.colors,
        m.uvs, m.indices, touches: m.touches, spots: spots);
  }
  final origin = full.first.origin;
  var vc = 0, ic = 0;
  for (final m in full) {
    vc += m.positions.length ~/ 3;
    ic += m.indices.length;
  }
  final pos = Float32List(vc * 3), nor = Float32List(vc * 3);
  final col = Float32List(vc * 4), uv = Float32List(vc * 2);
  final idx = Uint32List(ic);
  var v0 = 0, i0 = 0, touches = 0;
  for (final m in full) {
    final n = m.positions.length ~/ 3;
    final d = m.origin - origin;
    for (var k = 0; k < n; k++) {
      pos[(v0 + k) * 3] = m.positions[k * 3] + d.x;
      pos[(v0 + k) * 3 + 1] = m.positions[k * 3 + 1] + d.y;
      pos[(v0 + k) * 3 + 2] = m.positions[k * 3 + 2] + d.z;
    }
    nor.setRange(v0 * 3, (v0 + n) * 3, m.normals);
    col.setRange(v0 * 4, (v0 + n) * 4, m.colors);
    uv.setRange(v0 * 2, (v0 + n) * 2, m.uvs);
    for (var k = 0; k < m.indices.length; k++) {
      idx[i0 + k] = m.indices[k] + v0;
    }
    v0 += n;
    i0 += m.indices.length;
    touches |= m.touches;
  }
  return DigChunkMesh(chunk, origin, pos, nor, col, uv, idx,
      touches: touches, spots: spots);
}

/// Re-malla la sección [key] ([VoxelGrid.sectionKey]) desde la densidad
/// (`picar.md` §2, §5; `cuevas_v2.md` §5): surface nets sobre puntos en
/// los centros de las columnas (el trozo más una columna de cada lado) y
/// capas de 0,15 u alineadas al radio del planeta (64 por sección, más una
/// de cada lado). Cada sección emite solo sus aristas: dos vecinas, al
/// costado o arriba, no se pisan ni dejan rendija.
///
/// [field]: las cuevas de ruido (null: solo el suelo y las operaciones).
/// [cave]: el trozo tiene una cueva (las menas son más ricas, §14).
/// [stride]: 2 malla a media resolución (puntos cada 2 columnas y 2 capas,
/// 0,3 u): las secciones solo de cueva (`cuevas_v2.md` §5), con 4 veces
/// menos triángulos. Sus puntos caen en la misma rejilla que los de las
/// vecinas de media resolución (columnas y capas pares desde el borde).
/// [skirt]: los lados ([DigSides]) donde la vecina es de resolución
/// entera: ahí la malla de media se estira una celda dentro de la vecina
/// (un faldón que tapa la rendija entre resoluciones).
DigChunkMesh buildDigSection(DigBase base, CaveField? field, int key,
    List<DigOp> ops, int sides,
    {bool cave = false, int stride = 1, int skirt = 0}) {
  final watch = Stopwatch()..start();
  final chunk = VoxelGrid.chunkOfSection(key);
  final section = VoxelGrid.sectionIndex(key);
  final seed = base.sampler.config.seed;
  final radius = base.planetRadius;
  final st = stride;
  // A media resolución, un punto más de cada lado (para el faldón).
  final pad = st > 1 ? 1 : 0;
  const full = VoxelGrid.chunk;
  final n = full ~/ st;
  final np = n + 2 + 2 * pad; // puntos: −1..16 (de a st columnas)
  final sl = VoxelGrid.sectionLayers ~/ st;
  final layer = VoxelGrid.layer * st;
  final face = VoxelGrid.faceOfChunk(chunk);
  final i0 = VoxelGrid.ciOf(chunk) * full, j0 = VoxelGrid.cjOf(chunk) * full;
  const cs = VoxelGrid.cellSize;
  double uP(int p) => VoxelGrid.edge(i0 + (p - 1 - pad) * st) + cs / 2;
  double vP(int q) => VoxelGrid.edge(j0 + (q - 1 - pad) * st) + cs / 2;
  // Puntos radiales: de la capa L0 − st a L0 + 64 (66 puntos; 34 a media
  // resolución, más el faldón).
  final l0 = section * VoxelGrid.sectionLayers - st * (1 + pad);
  final nl = sl + 2 + 2 * pad;
  final lo = radius + l0 * VoxelGrid.layer;
  final hi = lo + (nl - 1) * layer;

  DigWater? water;
  DigChunkMesh empty([int links = DigLinks.none]) => DigChunkMesh(
      key, Vector3.zero(), Float32List(0), Float32List(0), Float32List(0),
      Float32List(0), Uint32List(0),
      buildUs: watch.elapsedMicroseconds, links: links, water: water);

  // Suelo natural en cada punto de costado.
  final b = Float64List(np * np);
  var minB = double.infinity, maxB = -double.infinity;
  for (var q = 0; q < np; q++) {
    for (var p = 0; p < np; p++) {
      final r = base.radiusAt(face, uP(p), vP(q));
      b[q * np + p] = r;
      minB = math.min(minB, r);
      maxB = math.max(maxB, r);
    }
  }
  // Lo que puede cambiar la densidad aquí: la superficie, las cuevas de
  // ruido o una operación.
  final surface = hi >= minB - 0.6 && lo <= maxB + 0.6;
  // Una entrada de las cuevas (§13.7): el techo de las cuevas sube hasta
  // el suelo en sus columnas.
  final windowed =
      field != null && ops.any((o) => o.kind == DigOpKind.window);
  final caves = field != null &&
      (lo < maxB - field.ceiling || windowed) &&
      hi > minB - field.floorDepth;
  var touchedByOps = false;
  for (final o in ops) {
    final len = o.center.length;
    final top = len + o.radius + 0.3,
        bottom = o.kind == DigOpKind.window
            ? len - windowReach
            : len - o.radius - 0.3;
    final r = o.kind == DigOpKind.flat || o.kind == DigOpKind.flatCut
        ? (o.plane - 0.3 <= hi && o.plane + 0.3 >= lo)
        : (bottom <= hi && top >= lo);
    if (r) {
      touchedByOps = true;
      break;
    }
  }
  if (!surface && !caves && !touchedByOps) {
    return empty(lo > maxB ? DigLinks.all : DigLinks.none);
  }
  // Bajo la roca dura no hay nada que mallar.
  if (hi < minB - DigOps.maxDepth - 0.6) return empty();

  // Direcciones y densidad en cada punto.
  final dirs = List<Vector3>.generate(np * np, (k) {
    final p = k % np, q = k ~/ np;
    return VoxelGrid.direction(face, uP(p), vP(q));
  });
  // El techo de las cuevas en cada columna (más arriba en una entrada).
  final ceiling = field?.ceiling ?? CaveField.top;
  final colTop = Float64List(np * np)..fillRange(0, np * np, ceiling);
  if (windowed) {
    for (var k = 0; k < np * np; k++) {
      final d = dirs[k];
      colTop[k] = field.topAt(
          d.x, d.y, d.z, base.radiusAt(face, uP(k % np), vP(k ~/ np)));
    }
  }
  CaveLattice? lattice;
  if (caves) {
    var x0 = double.infinity, y0 = double.infinity, z0 = double.infinity;
    var x1 = -double.infinity, y1 = -double.infinity, z1 = -double.infinity;
    for (final k in [0, np - 1, np * (np - 1), np * np - 1]) {
      for (final r in [lo, hi]) {
        final w = dirs[k] * r;
        x0 = math.min(x0, w.x);
        y0 = math.min(y0, w.y);
        z0 = math.min(z0, w.z);
        x1 = math.max(x1, w.x);
        y1 = math.max(y1, w.y);
        z1 = math.max(z1, w.z);
      }
    }
    lattice = CaveLattice(field, x0 - 0.1, y0 - 0.1, z0 - 0.1, x1 + 0.1,
        y1 + 0.1, z1 + 0.1,
        room: _latticeValues);
  }
  final v3 = field?.v3 != null;
  if (_densityRoom.length < np * np * nl) {
    _densityRoom = Float64List(np * np * nl);
  }
  final f = _densityRoom;
  int fi(int p, int q, int l) => (l * np + q) * np + p;
  var pos0 = 0, neg0 = 0;
  for (var q = 0; q < np; q++) {
    for (var p = 0; p < np; p++) {
      final d = dirs[q * np + p], br = b[q * np + p];
      for (var l = 0; l < nl; l++) {
        final r = lo + l * layer;
        final x = d.x * r, y = d.y * r, z = d.z * r;
        var v = br - r;
        if (lattice != null && v > colTop[q * np + p]) {
          // La pared de ruido se muestrea en un punto corrido al azar hasta
          // [caveJitter] × la celda: un tubo cortado por la rejilla repetía
          // las mismas caras columna tras columna y se leía con anillos
          // (`cuevas_v2.md` §7). Del punto global: las secciones vecinas
          // (y las de la otra resolución) ven lo mismo en la costura.
          final h = _spotHash((face << 24) ^ (i0 + (p - 1 - pad) * st),
              j0 + (q - 1 - pad) * st, l0 + l * st, 0x51ED);
          // En v3 no: el campo ya es la rejilla de 0,5 u interpolada.
          final amp = v3 ? 0.0 : 2 * caveJitter * VoxelGrid.layer;
          final jx = ((h & 0x3FF) / 1023 - 0.5) * amp,
              jy = (((h >> 10) & 0x3FF) / 1023 - 0.5) * amp,
              jz = (((h >> 20) & 0x3FF) / 1023 - 0.5) * amp;
          v = math.min(v, -lattice.air(x + jx, y + jy, z + jz, br));
        }
        if (ops.isNotEmpty) v = DigOps.applyAll(v, x, y, z, r, ops);
        f[fi(p, q, l)] = v;
        if (v > 0) {
          pos0++;
        } else {
          neg0++;
        }
      }
    }
  }
  // El agua de los acuíferos (§8): solo con el campo de cuevas.
  final ownLo = lo + (1 + pad) * layer, ownHi = ownLo + sl * layer;
  water = field == null || !caves
      ? null
      : _waterOf(field, f, nl, b, dirs, np, 1 + pad, pad + n, lo, layer, ownLo,
          ownHi, uP, vP);
  if (pos0 == 0) return empty(DigLinks.all);
  if (neg0 == 0) return empty();
  // Los puntos propios de la sección: sin el borde (ni el faldón).
  final links = DigLinks.of(
      f, np, 1 + pad, pad + n, 1 + pad, pad + n, 1 + pad, pad + sl);

  // Un vértice por celda que cruza la superficie, en (p, q, l) fraccional.
  final nc = np - 1; // celdas: 0..16 (la k va del punto k al k+1)
  final ncl = nl - 1;
  if (_vertexRoom.length < nc * nc * ncl) {
    _vertexRoom = Int32List(nc * nc * ncl);
  }
  final vIndex = _vertexRoom..fillRange(0, nc * nc * ncl, -1);
  int ci(int p, int q, int l) => (l * nc + q) * nc + p;
  final vp = <double>[]; // p, q, l fraccionales
  final vcell = <int>[]; // la celda (p, q) de cada vértice
  final vlayer = <int>[]; // y su capa
  const corners = [
    [0, 0, 0], [1, 0, 0], [0, 1, 0], [1, 1, 0],
    [0, 0, 1], [1, 0, 1], [0, 1, 1], [1, 1, 1],
  ];
  const edges = [
    [0, 1], [2, 3], [4, 5], [6, 7], // a lo largo de p
    [0, 2], [1, 3], [4, 6], [5, 7], // de q
    [0, 4], [1, 5], [2, 6], [3, 7], // de l
  ];
  final cv = Float64List(8);
  for (var l = 0; l < ncl; l++) {
    for (var q = 0; q < nc; q++) {
      for (var p = 0; p < nc; p++) {
        var inside = 0;
        for (var k = 0; k < 8; k++) {
          final c = corners[k];
          cv[k] = f[fi(p + c[0], q + c[1], l + c[2])];
          if (cv[k] > 0) inside++;
        }
        if (inside == 0 || inside == 8) continue;
        var sp = 0.0, sq = 0.0, sll = 0.0;
        var count = 0;
        for (final e in edges) {
          final a = cv[e[0]], bb = cv[e[1]];
          if ((a > 0) == (bb > 0)) continue;
          final t = a / (a - bb);
          final ca = corners[e[0]], cb = corners[e[1]];
          sp += ca[0] + (cb[0] - ca[0]) * t;
          sq += ca[1] + (cb[1] - ca[1]) * t;
          sll += ca[2] + (cb[2] - ca[2]) * t;
          count++;
        }
        vIndex[ci(p, q, l)] = vp.length ~/ 3;
        vp.addAll([p + sp / count, q + sq / count, l + sll / count]);
        vcell.addAll([p, q]);
        vlayer.add(l);
      }
    }
  }

  // Posiciones: (u, v, r). Del lado sin vecino, la primera y la última
  // celda de la superficie del suelo se llevan a la línea del borde y al
  // suelo natural (las paredes de las cuevas, no: esas las cierra la
  // sección vecina).
  final vc = vp.length ~/ 3;
  final center = VoxelGrid.direction(face, VoxelGrid.edge(i0 + full ~/ 2),
      VoxelGrid.edge(j0 + full ~/ 2));
  // El origen, en una rejilla de [originGrid] u: los trozos vecinos
  // comparten el mismo (casi siempre) y cada uno es exacto en float32, así
  // la costura entre trozos no abre rendijas de redondeo (líneas negras).
  final c0 = center *
      base.radiusAt(
          face, VoxelGrid.edge(i0 + full ~/ 2), VoxelGrid.edge(j0 + full ~/ 2));
  double snap(double x) => (x / originGrid).roundToDouble() * originGrid;
  final origin = Vector3(snap(c0.x), snap(c0.y), snap(c0.z));
  final snappedV = Uint8List(vc);
  final pos = Float32List(vc * 3), nor = Float32List(vc * 3);
  final col = Float32List(vc * 4), uv = Float32List(vc * 2);
  final world = List<Vector3>.filled(vc, Vector3.zero());
  // Para la roca por pendiente: cuánto bajo el suelo natural y el color
  // de la piedra en cada vértice.
  final belowV = Float64List(vc), rockV = Float32List(vc * 3);
  final openV = Uint8List(vc);
  // La mena que asoma en la pared (§13.4): ni el tono de roca la tapa.
  final oreV = Uint8List(vc);
  // Cuánto bajo el suelo natural (u), si es pared de cueva y si es nieve
  // (para oscurecer la boca por hondura y no dejarla blanca, §13.10).
  final depthV = Float64List(vc);
  final caveV = Uint8List(vc), snowV = Uint8List(vc);
  // Roca a cielo abierto (revisión v2.1): en una boca o un barranco de
  // las cuevas, hasta dónde baja el aire desde el cielo en cada columna
  // (el radio de la primera roca bajo el suelo natural). Lo que queda a
  // la vista del cielo es piedra cálida con estratos y relieve; lo de
  // adentro, la roca de cueva.
  // Una ventana de 9 × 9 columnas a 1 u (más ancha que la sección: bajo
  // una saliente de la pared el cielo se ve de costado).
  Float64List? skyTo;
  const skyN = 9, skyHalf = 4;
  final skyStep = cs / VoxelGrid.layer; // ~1 u en u, v
  final uMid = VoxelGrid.edge(i0 + full ~/ 2), vMid = VoxelGrid.edge(j0 + full ~/ 2);
  if (cave) {
    final axis = VoxelGrid.direction(face, uMid, vMid);
    final near = [
      for (final o in ops)
        if (o.kind == DigOpKind.carve &&
            (o.center - axis * o.center.dot(axis)).length < o.radius + 6.5)
          o,
    ];
    skyTo = Float64List(skyN * skyN);
    for (var j = 0; j < skyN; j++) {
      for (var i = 0; i < skyN; i++) {
        final u = uMid + (i - skyHalf) * skyStep, v = vMid + (j - skyHalf) * skyStep;
        final d = VoxelGrid.direction(face, u, v);
        final br = base.radiusAt(face, u, v);
        var r = br + 0.2;
        if (near.isNotEmpty) {
          while (r > lo - 1) {
            if (DigOps.applyAll(br - r, d.x * r, d.y * r, d.z * r, r, near) >
                0) {
              break;
            }
            r -= 0.5;
          }
        }
        skyTo[j * skyN + i] = r;
      }
    }
  }
  // Si el punto (u, v, r) ve el cielo: alguna columna a menos de 3 u baja
  // abierta hasta su altura.
  bool openSky(double u, double v, double r) {
    final sky = skyTo;
    if (sky == null) return false;
    final fi = (u - uMid) / skyStep + skyHalf, fj = (v - vMid) / skyStep + skyHalf;
    final i0 = math.max(0, (fi - 3).ceil()), i1 = math.min(skyN - 1, (fi + 3).floor());
    final j0 = math.max(0, (fj - 3).ceil()), j1 = math.min(skyN - 1, (fj + 3).floor());
    for (var j = j0; j <= j1; j++) {
      for (var i = i0; i <= i1; i++) {
        final di = i - fi, dj = j - fj;
        if (di * di + dj * dj > 9) continue;
        if (r >= sky[j * skyN + i] - 1.0) return true;
      }
    }
    return false;
  }

  final uEdge0 = VoxelGrid.edge(i0), uEdge1 = VoxelGrid.edge(i0 + full);
  final vEdge0 = VoxelGrid.edge(j0), vEdge1 = VoxelGrid.edge(j0 + full);
  var touches = 0;
  final rgb = Float64List(3), shade = Float64List(3);
  for (var k = 0; k < vc; k++) {
    final fp = vp[k * 3], fq = vp[k * 3 + 1], fl = vp[k * 3 + 2];
    var u = uP(0) + fp * cs * st, v = vP(0) + fq * cs * st;
    var r = lo + fl * layer;
    var snapped = false;
    final cellP = vcell[k * 2], cellQ = vcell[k * 2 + 1];
    final cellL = vlayer[k];
    final g0 = base.radiusAt(face, u, v);
    // Solo la superficie del suelo (y lo picado cerca de ella) se pega al
    // parche del costado.
    final nearGround = r > g0 - 1.0;
    if (nearGround) {
      if (cellP <= pad && sides & DigSides.lowI == 0) {
        u = uEdge0;
        snapped = true;
      } else if (cellP >= nc - 1 - pad && sides & DigSides.highI == 0) {
        u = uEdge1;
        snapped = true;
      }
      if (cellQ <= pad && sides & DigSides.lowJ == 0) {
        v = vEdge0;
        snapped = true;
      } else if (cellQ >= nc - 1 - pad && sides & DigSides.highJ == 0) {
        v = vEdge1;
        snapped = true;
      }
    }
    if (!snapped) {
      // Solo la celda que cruza el borde: las de más afuera (el punto de
      // más de la media resolución) están enteras en la vecina, y
      // marcarlas traía vecinas vacías (`cuevas_v2.md` §5).
      if (cellP == pad) touches |= DigSides.lowI;
      if (cellP == nc - 1 - pad) touches |= DigSides.highI;
      if (cellQ == pad) touches |= DigSides.lowJ;
      if (cellQ == nc - 1 - pad) touches |= DigSides.highJ;
    }
    if (cellL == pad) touches |= DigSides.low;
    if (cellL == ncl - 1 - pad) touches |= DigSides.high;
    final g = base.at(face, u, v);
    if (snapped) {
      r = g.radius;
      snappedV[k] = 1;
    }
    final d = VoxelGrid.direction(face, u, v);
    final w = d * (snapped ? r : r + digLift);
    world[k] = w;
    pos
      ..[k * 3] = w.x - origin.x
      ..[k * 3 + 1] = w.y - origin.y
      ..[k * 3 + 2] = w.z - origin.z;
    // Color: el del terreno cerca de la superficie natural; más hondo (o
    // sumado), el del material (§3).
    final above = r - g.radius;
    // Las paredes y el techo de un hoyo son del material de adentro
    // aunque estén cerca de la superficie (si no, quedaban verdes y a la
    // sombra casi negras); lo aplanado, de la capa de arriba sin pasto.
    final (m: m0, :added, dug: dug0) = DigOps.materialWith(
        w.x,
        w.y,
        w.z,
        g.radius,
        ops,
        (depth) => DigRules.layer(g.biome, g.color, depth),
        DigRules.flatTop(g.biome, g.color));
    // La pared de una cueva de ruido es roca de cueva (`cuevas_v2.md` §7).
    // Lo que ve el cielo (una boca, un barranco) no es pared de cueva
    // aunque esté hondo.
    final open = openSky(u, v, r);
    // En una entrada (§13.7), todo lo que está bajo el suelo natural es
    // pared de la cueva (roca; al cielo, roca al aire).
    final entrance = windowed &&
        !added &&
        -above > 0.4 &&
        field.topAt(w.x, w.y, w.z, g.radius) < CaveField.top - 0.5;
    final noiseWall =
        !added && !open && (-above > ceiling - 1 || entrance);
    final dug = noiseWall || entrance ? math.max(dug0, 1.0) : dug0;
    final inCave = (cave || noiseWall) && !open;
    // Las vetas de la piedra (§14), en el punto de la superficie.
    final m = DigOres.refine(seed, m0, added, w.x, w.y, w.z, -above,
        cave: inCave ? 1 : 0);
    _color(m, g.color, above, added, dug, rgb);
    // En la pared de una cueva la mena asoma en puntos aislados (§15.3):
    // fuera de ellos, piedra.
    final speck = DigOres.wallSpeck(w.x, w.y, w.z);
    if (inCave && dug > 0 && m != m0 && !speck) {
      _color(m0, g.color, above, added, dug, rgb);
    }
    var cr = rgb[0], cg = rgb[1], cb = rgb[2];
    DigOres.wallShadeInto(w.x, w.y, w.z, shade);
    final kr = shade[0], kg = shade[1], kb = shade[2];
    final ore = inCave && dug > 0 && m != m0 && speck;
    if (ore) oreV[k] = 1;
    // Y la piedra de la pared varía de tono: se lee como roca (§15.3).
    if (inCave && dug > 0 && m0 == DigMaterial.stone) {
      // Más oscura y fría que la piedra de afuera: roca de cueva, no el
      // lila claro de antes (`cuevas_v2.md` §7).
      cr *= kr * caveRockShade.$1;
      cg *= kg * caveRockShade.$2;
      cb *= kb * caveRockShade.$3;
    }
    // A cielo abierto: gris tibio con estratos (bandas por la altura, que
    // ondulan con el tono de la pared).
    if (open && dug > 0 && m0 == DigMaterial.stone) {
      final strata =
          0.88 + 0.12 * math.sin(r * (2 * math.pi / 1.7) + kr * 9.0);
      cr *= kr * openRockWarm.$1 * strata;
      cg *= kg * openRockWarm.$2 * strata;
      cb *= kb * openRockWarm.$3 * strata;
    }
    belowV[k] = inCave ? -1 : -above;
    depthV[k] = -above;
    if (inCave) caveV[k] = 1;
    if (m0 == DigMaterial.snow ||
        (m0 == DigMaterial.sod && DigRules.looks(g.color) == DigMaterial.snow)) {
      snowV[k] = 1;
    }
    if (open) openV[k] = 1;
    {
      final (sr, sg, sb) = DigRules.color(DigMaterial.stone, g.color);
      // A cielo abierto, gris tibio con estratos.
      final (wr, wg, wb) = open ? openRockWarm : (1.0, 1.0, 1.0);
      final strata = open
          ? 0.88 + 0.12 * math.sin(r * (2 * math.pi / 1.7) + kr * 9.0)
          : 1.0;
      rockV
        ..[k * 3] = sr * kr * wr * strata
        ..[k * 3 + 1] = sg * kg * wg * strata
        ..[k * 3 + 2] = sb * kb * wb * strata;
    }
    col
      ..[k * 4] = cr
      ..[k * 4 + 1] = cg
      ..[k * 4 + 2] = cb
      // La pared de una cueva va por la piedra tallada de `terrain.fmat`
      // (alfa 0,55; las rocas de la escenografía van con 0,6): caras
      // planas que se marcan aun sin sol, vetas y grietas; con el alfa 1
      // del suelo se veía lisa (§15.3).
      ..[k * 4 + 3] = inCave && (dug >= 0.25 || added)
          ? (ore ? oreAlpha : 0.55)
          : open && (dug >= 0.25 || added)
              ? openRockAlpha
              : 1;
    uv
      ..[k * 2] = 0
      ..[k * 2 + 1] = 10; // terreno sin copas (`scenery_v2.md` §19)
  }

  // Caras: por cada arista propia que cruza la superficie, un cuadro con
  // los vértices de las 4 celdas de alrededor, de frente al aire.
  final idx = <int>[];
  final nacc = List<Vector3>.generate(vc, (_) => Vector3.zero());
  Vector3 pointAt(int p, int q, int l) => dirs[q * np + p] * (lo + l * layer);

  // Hacia dónde mira cada cuadro sale de la rejilla (de qué lado está la
  // roca y si (p, q, l) es derecha o zurda en esta cara), no de la normal
  // de su primer triángulo: en el borde de un hoyo el cuadro se dobla, esa
  // normal salía al revés y las dos caras quedaban de espaldas; el motor no
  // las dibuja y se veía a través del suelo (`picar.md` §5.2).
  final o0 = pointAt(0, 0, 0);
  final right = (pointAt(1, 0, 0) - o0)
          .cross(pointAt(0, 1, 0) - o0)
          .dot(pointAt(0, 0, 1) - o0) >
      0;
  // Tres vectores para todos los triángulos (`rendimiento.md` §10.21).
  final ea = Vector3.zero(), eb = Vector3.zero(), fn = Vector3.zero();
  void tri(int a, int b, int c) {
    final x = world[a];
    ea
      ..setFrom(world[b])
      ..sub(x);
    eb
      ..setFrom(world[c])
      ..sub(x);
    ea.crossInto(eb, fn);
    // En una pendiente la superficie cruza varias capas en la misma
    // columna del borde: al llevarlas todas a la línea del borde y al
    // suelo, sus triángulos se doblan y miran hacia abajo (negros, y
    // oscurecían las normales de alrededor). Esos van dados vuelta, de
    // cara al aire, y sin sumar a las normales: sin ellos quedaba una
    // rendija junto al borde por donde se veía el parche hundido (el
    // borde de un trozo es la normal del suelo natural igual).
    if (snappedV[a] + snappedV[b] + snappedV[c] > 0 && fn.dot(x) <= 0) {
      if (fn.length2 > 1e-14) {
        idx
          ..add(a)
          ..add(c)
          ..add(b);
      }
      return;
    }
    idx
      ..add(a)
      ..add(b)
      ..add(c);
    nacc[a].add(fn);
    nacc[b].add(fn);
    nacc[c].add(fn);
  }

  void quad(int a, int b2, int c, int d, bool flip) {
    if (a < 0 || b2 < 0 || c < 0 || d < 0) return;
    // Todo sobre la línea del borde: un cuadro sin área (volteado al azar).
    if (snappedV[a] + snappedV[b2] + snappedV[c] + snappedV[d] == 4) return;
    if (flip) {
      tri(a, c, b2);
      tri(a, d, c);
    } else {
      tri(a, b2, c);
      tri(a, c, d);
    }
  }

  // Las aristas propias: capas 1..64 (la 0 y la 65 son de las vecinas);
  // con faldón, también la primera fila de la vecina de ese lado.
  int from(int side) => 1 + pad - (skirt & side != 0 ? 1 : 0);
  int to(int side, int last) => last + pad + (skirt & side != 0 ? 1 : 0);
  final pFrom = from(DigSides.lowI), pTo = to(DigSides.highI, n);
  final qFrom = from(DigSides.lowJ), qTo = to(DigSides.highJ, n);
  final lFrom = from(DigSides.low), lTo = to(DigSides.high, sl);
  for (var l = lFrom; l <= lTo; l++) {
    for (var q = qFrom; q <= qTo; q++) {
      for (var p = pFrom; p <= pTo; p++) {
        final f0 = f[fi(p, q, l)];
        // Radial: (p, q, l)–(p, q, l+1).
        final f1 = f[fi(p, q, l + 1)];
        if ((f0 > 0) != (f1 > 0)) {
          quad(vIndex[ci(p - 1, q - 1, l)], vIndex[ci(p, q - 1, l)],
              vIndex[ci(p, q, l)], vIndex[ci(p - 1, q, l)],
              (f0 > 0) != right);
        }
        // A lo largo de p: (p, q, l)–(p+1, q, l).
        if (p + 1 < np) {
          final f2 = f[fi(p + 1, q, l)];
          if ((f0 > 0) != (f2 > 0)) {
            quad(vIndex[ci(p, q - 1, l - 1)], vIndex[ci(p, q, l - 1)],
                vIndex[ci(p, q, l)], vIndex[ci(p, q - 1, l)],
                (f0 > 0) != right);
          }
        }
        // A lo largo de q: (p, q, l)–(p, q+1, l).
        if (q + 1 < np) {
          final f2 = f[fi(p, q + 1, l)];
          if ((f0 > 0) != (f2 > 0)) {
            quad(vIndex[ci(p - 1, q, l - 1)], vIndex[ci(p, q, l - 1)],
                vIndex[ci(p, q, l)], vIndex[ci(p - 1, q, l)],
                (f0 > 0) == right);
          }
        }
      }
    }
  }
  dropLooseTriangles(idx, vc, vcell, nc,
      layers: vlayer, ncl: ncl, border: 1 + pad);
  if (idx.isEmpty) return empty(links);
  for (var k = 0; k < vc; k++) {
    final v = nacc[k];
    if (snappedV[k] == 1) {
      // En el borde, la normal del suelo natural: la misma que el parche
      // vecino (sin costura de luz) y sin los dobleces de la pendiente.
      v.setFrom(_baseNormal(base, face, world[k]));
    } else if (v.length2 > 1e-30) {
      v.normalize();
    } else {
      v.setFrom(world[k].normalized());
    }
    nor
      ..[k * 3] = v.x
      ..[k * 3 + 1] = v.y
      ..[k * 3 + 2] = v.z;
    // Roca por pendiente (`cuevas_v2.md` §4): una pared de más de ~50°
    // a más de 2 u bajo el suelo (barranco, boca, hoyo hondo) es piedra
    // tallada, no pasto ni tierra; el pasto queda en el borde de arriba.
    final below = belowV[k];
    // Desde 2 u bajo el suelo (un hoyo del jugador sigue de su material);
    // en una boca o un barranco de las cuevas, desde 0,3 u: el labio es
    // de roca y se lee de lejos (§13.10).
    final from = openV[k] == 1 || windowed ? rimFrom : 2.0;
    if (below > from) {
      final w = world[k];
      final len = w.length;
      final slope = (v.x * w.x + v.y * w.y + v.z * w.z) / len;
      final t = (1 - _unit((slope - 0.6) / 0.2)) * _unit(below - from);
      if (t > 0 && oreV[k] == 0) {
        for (var c = 0; c < 3; c++) {
          col[k * 4 + c] += (rockV[k * 3 + c] - col[k * 4 + c]) * t;
        }
        // La de una boca o un barranco, roca al sol (`terrain.fmat`).
        if (t > 0.5) col[k * 4 + 3] = openV[k] == 1 ? openRockAlpha : 0.55;
      }
    }
    // En una boca, la nieve (también la de la pared de cueva, que va con
    // el material de la capa) pasa a roca aunque sea poco empinada: si no,
    // la boca se leía como un cuenco blanco (§13.10).
    if (windowed && snowV[k] == 1 && oreV[k] == 0 && depthV[k] > rimFrom) {
      final t = _unit(depthV[k] - rimFrom);
      for (var c = 0; c < 3; c++) {
        col[k * 4 + c] += (rockV[k * 3 + c] - col[k * 4 + c]) * t;
      }
      if (t > 0.5) col[k * 4 + 3] = openV[k] == 1 ? openRockAlpha : 0.55;
    }
    // Una entrada se oscurece hacia adentro, por la hondura bajo el suelo
    // natural: de afuera se lee como boca negra, no como roca al sol
    // (§13.10).
    if (windowed && caveV[k] == 1 && oreV[k] == 0) {
      final x = _unit((depthV[k] - mouthDarkFrom) / mouthDarkSpan);
      final dark = 1 - mouthDarkest * x * x * (3 - 2 * x);
      for (var c = 0; c < 3; c++) {
        col[k * 4 + c] *= dark;
      }
    }
  }
  // La luz horneada (§13): si hay roca (de cueva o al aire), en el canal
  // `uv` de sus vértices; y los puntos de cueva (hongos) de la rejilla de
  // luz.
  Float32List? spots;
  var rock = false;
  for (var k = 0; k < vc && !rock; k++) {
    if (col[k * 4 + 3] < 0.8) rock = true;
  }
  if ((rock || lattice != null) && digBakeLight) {
    final (light, own) = _bakeLight(base, field, ops, dirs, np, ownLo, ownHi,
        seed, chunk, section);
    if (rock) {
      final lit = Float64List(2);
      for (var k = 0; k < vc; k++) {
        if (col[k * 4 + 3] >= 0.8) continue;
        final w = world[k];
        light.vertexInto(w.x, w.y, w.z, nor[k * 3], nor[k * 3 + 1],
            nor[k * 3 + 2], lit);
        // uv.y entre 2 y 3: la marca de roca horneada (`terrain.fmat`; la
        // alfombra de copas va con 10 o más; las hojas, de 0 a 1).
        uv
          ..[k * 2] = lit[0]
          ..[k * 2 + 1] = bakedMark + lit[1];
      }
    }
    spots = own;
  }
  final hem = _hem(idx, snappedV, world, origin, pos, nor, col, uv, st);
  return DigChunkMesh(
      key, origin, hem.pos, hem.nor, hem.col, hem.uv, Uint32List.fromList(idx),
      touches: touches,
      buildUs: watch.elapsedMicroseconds,
      spots: spots,
      links: links,
      water: water);
}

/// Cuánto baja la falda del borde de los trozos (u) en una malla de
/// resolución [stride] (`cuevas_v2.md` §13.12): de más lejos, el terreno de
/// al lado es más grueso y se separa más.
double digHemDepth(int stride) => 0.4 * stride;

/// Cuelga una falda de las aristas sueltas del borde con el terreno (sus
/// dos vértices llevados a la línea del borde, [snapped]): el terreno de
/// alturas de al lado es más grueso, no pasa por los mismos puntos y,
/// mirando de costado, por esa rendija se veía por debajo del suelo.
/// Agrega sus triángulos a [idx] y devuelve los vértices con los suyos.
({Float32List pos, Float32List nor, Float32List col, Float32List uv}) _hem(
    List<int> idx,
    Uint8List snapped,
    List<Vector3> world,
    Vector3 origin,
    Float32List pos,
    Float32List nor,
    Float32List col,
    Float32List uv,
    int stride) {
  final edges = <(int, int)>{};
  for (var t = 0; t < idx.length; t += 3) {
    for (var q = 0; q < 3; q++) {
      final a = idx[t + q], b = idx[t + (q + 1) % 3];
      if (snapped[a] == 0 || snapped[b] == 0) continue;
      // La misma arista al revés: la comparten dos triángulos.
      if (!edges.remove((b, a))) edges.add((a, b));
    }
  }
  if (edges.isEmpty) return (pos: pos, nor: nor, col: col, uv: uv);
  final low = <int, int>{};
  for (final (a, b) in edges) {
    low[a] ??= snapped.length + low.length;
    low[b] ??= snapped.length + low.length;
  }
  Float32List grow(Float32List a, int n) {
    final b = Float32List(a.length + low.length * n)..setAll(0, a);
    for (final e in low.entries) {
      for (var c = 0; c < n; c++) {
        b[e.value * n + c] = a[e.key * n + c];
      }
    }
    return b;
  }

  final p = grow(pos, 3);
  final depth = digHemDepth(stride);
  for (final e in low.entries) {
    final w = world[e.key] * (1 - depth / world[e.key].length);
    p
      ..[e.value * 3] = w.x - origin.x
      ..[e.value * 3 + 1] = w.y - origin.y
      ..[e.value * 3 + 2] = w.z - origin.z;
  }
  for (final (a, b) in edges) {
    idx.addAll([a, low[a]!, b, b, low[a]!, low[b]!]);
  }
  return (pos: p, nor: grow(nor, 3), col: grow(col, 4), uv: grow(uv, 2));
}

/// Cuánto se corre al azar la pared de una cueva de ruido en cada punto
/// de la rejilla (× el lado de la celda fina, 0,15 u).
const caveJitter = 0.3;

/// Tipos de [DigChunkMesh.spots].
const spotFloor = 0.0, spotCeiling = 1.0;

/// Lado de la celda de los puntos de cueva (columnas): una columna al azar
/// por celda.
const spotCell = 8;

/// Probabilidad de un punto en cada piso (y techo) que cruza esa columna.
// v2.1: con más hueco hay mucho más piso; antes 0,4 y 0,35 (los hongos
// costaban ~9 ms del cuadro caminando).
// v3 (§13.3): por celda de la rejilla de luz (2 u, 4 u² de piso contra
// 1,44 de antes): la misma cantidad por área (antes 0,25 y 0,2).
const spotFloorOdds = 0.69, spotCeilingOdds = 0.56;

/// Hueco mínimo sobre un piso (y bajo un techo) para que cuente (capas).
const spotRoom = 8;

/// Qué parte de los puntos de cueva alumbra (luz de bloque, §13.3).
const spotGlowOdds = 0.3;

/// Hasta qué hondura se mallan los trozos de una entrada (u bajo el
/// suelo, `cuevas_v2.md` §13.7).
const windowReach = CaveField.topFull + 16;

/// El alfa de la mena en la pared de una cueva (`terrain.fmat`, §13.4):
/// facetas con brillo, no la mancha del color del vértice.
const oreAlpha = 0.52;

/// La marca de la roca horneada en uv.y (más la luz de bloque, de 0 a 1).
const bakedMark = 2.0;

/// Si se hornea la luz (para medir cuánto cuesta; siempre true en el
/// juego).
bool digBakeLight = true;

/// Hornea la luz de la sección (§13.1) en la caja de sus puntos propios
/// ([ownLo]..[ownHi] de radio en las columnas [dirs]) más el margen, y
/// devuelve también sus puntos de cueva (§13.3): los de la rejilla de
/// luz cuyo lugar cae en esta sección (x, y, z, piso 0 / techo 1).
(CaveLight, Float32List?) _bakeLight(
    DigBase base,
    CaveField? field,
    List<DigOp> ops,
    List<Vector3> dirs,
    int np,
    double ownLo,
    double ownHi,
    int seed,
    int chunk,
    int section) {
  var x0 = double.infinity, y0 = double.infinity, z0 = double.infinity;
  var x1 = -double.infinity, y1 = -double.infinity, z1 = -double.infinity;
  for (final k in [0, np - 1, np * (np - 1), np * np - 1]) {
    for (final r in [ownLo, ownHi]) {
      final w = dirs[k] * r;
      x0 = math.min(x0, w.x);
      y0 = math.min(y0, w.y);
      z0 = math.min(z0, w.z);
      x1 = math.max(x1, w.x);
      y1 = math.max(y1, w.y);
      z1 = math.max(z1, w.z);
    }
  }
  final d = Vector3.zero();
  // El suelo natural y la densidad sin lo picado (las cuevas de ruido).
  // [fine]: con el campo suavizado (la pared de verdad, para poner los
  // hongos); si no, el aproximado de la rejilla de luz.
  // Quedan en [nat]: el suelo y la densidad (sin un registro por celda).
  final nat = Float64List(2), uvAt = Float64List(2);
  void natural(double x, double y, double z, {bool fine = false}) {
    d.setValues(x, y, z);
    final r = d.length;
    d.scale(1 / r);
    final face = VoxelGrid.faceUvInto(d, uvAt);
    final br = base.radiusAt(face, uvAt[0], uvAt[1]);
    var v = br - r;
    if (field != null &&
        v > CaveField.entranceTop &&
        (v > CaveField.top || v > field.topAt(x, y, z, br))) {
      v = math.min(v,
          -(fine ? field.air(x, y, z, br) : field.airCoarse(x, y, z, br)));
    }
    nat[0] = br;
    nat[1] = v;
  }

  // En el centro de una celda, con la de este trabajo si ya se muestreó.
  // Devuelve su lugar en la tabla (un entero: sin basura por celda).
  final cells = _lightCells ?? LightCells();
  int cellNatural(int gi, int gj, int gk) {
    final hit = cells.find(gi, gj, gk);
    if (hit >= 0) return hit;
    natural((gi + 0.5) * CaveLight.cell, (gj + 0.5) * CaveLight.cell,
        (gk + 0.5) * CaveLight.cell);
    return cells.put(gi, gj, gk, nat[0], nat[1]);
  }

  int cellAt(int gi, int gj, int gk) {
    final s = cellNatural(gi, gj, gk);
    var v = cells.densityAt(s);
    // Roca maciza y sin nada picado: ni la raíz.
    if (ops.isEmpty && v > 0) return 0;
    final x = (gi + 0.5) * CaveLight.cell,
        y = (gj + 0.5) * CaveLight.cell,
        z = (gk + 0.5) * CaveLight.cell;
    final r = math.sqrt(x * x + y * y + z * z);
    if (ops.isNotEmpty) v = DigOps.applyAll(v, x, y, z, r, ops);
    if (v > 0) return 0;
    return r > cells.groundAt(s) ? 2 : 1;
  }

  final own = <double>[];
  List<(int, int, int)> emitters(CaveLight l) {
    if (field == null) return const [];
    final out = <(int, int, int)>[];
    for (var k = 0; k < l.nz; k++) {
      for (var j = 0; j < l.ny; j++) {
        for (var i = 0; i < l.nx; i++) {
          if (l.air[l.index(i, j, k)] == 0) continue;
          final gi = l.gx0 + i, gj = l.gy0 + j, gk = l.gz0 + k;
          // Primero la suerte (barata): la de piso o la de techo.
          final hf = _spotHash(seed, gi, gj, gk * 4 + 1);
          final hc = _spotHash(seed, gi, gj, gk * 4 + 2);
          final maybeFloor = (hf & 0xFFFF) / 0x10000 < spotFloorOdds;
          final maybeCeiling = (hc & 0xFFFF) / 0x10000 < spotCeilingOdds;
          if (!maybeFloor && !maybeCeiling) continue;
          // De las cuevas de ruido, sin lo picado (picar no los mueve).
          final cx = l.cx(i), cy = l.cy(j), cz = l.cz(k);
          final s = cellNatural(gi, gj, gk);
          final br = cells.groundAt(s);
          if (cells.densityAt(s) > 0) continue;
          final len = math.sqrt(cx * cx + cy * cy + cz * cz);
          if (br - len < CaveField.top + 1) continue;
          bool rockAt((int, int, int) c) =>
              cells.densityAt(cellNatural(c.$1, c.$2, c.$3)) > 0;
          final below = CaveLight.below(gi, gj, gk);
          final above = CaveLight.above(gi, gj, gk);
          final rockBelow = rockAt(below), rockAbove = rockAt(above);
          // Piso: roca abajo y hueco arriba; techo: al revés.
          final floor = maybeFloor && rockBelow && !rockAbove;
          final ceiling = !floor && maybeCeiling && rockAbove && !rockBelow;
          if (!floor && !ceiling) continue;
          // No todos alumbran: [spotGlowOdds] (los hongos que brillan); la
          // luz queda en charcos y lo demás a oscuras (§13.3).
          if ((_spotHash(seed, gi, gj, gk * 4 + 3) & 0xFFFF) <
              spotGlowOdds * 0x10000) {
            out.add((gi, gj, gk));
          }
          // Su lugar (solo si puede ser de esta sección: a menos de una
          // celda de su caja): la pared a lo largo de la vertical
          // (bisección).
          const pad = CaveLight.cell;
          if (cx < x0 - pad ||
              cx > x1 + pad ||
              cy < y0 - pad ||
              cy > y1 + pad ||
              cz < z0 - pad ||
              cz > z1 + pad) {
            continue;
          }
          final up = Vector3(cx, cy, cz)..scale(1 / len);
          final sign = floor ? -1.0 : 1.0;
          var a = 0.0, b = CaveLight.cell * 1.2;
          // La celda es hueco en la aproximada; en la de verdad, también.
          natural(cx, cy, cz, fine: true);
          if (nat[1] > 0) continue;
          natural(cx + up.x * sign * b, cy + up.y * sign * b,
              cz + up.z * sign * b, fine: true);
          if (nat[1] <= 0) continue;
          for (var it = 0; it < 10; it++) {
            final m = (a + b) / 2;
            natural(cx + up.x * sign * m, cy + up.y * sign * m,
                cz + up.z * sign * m, fine: true);
            if (nat[1] > 0) {
              b = m;
            } else {
              a = m;
            }
          }
          final px = cx + up.x * sign * a,
              py = cy + up.y * sign * a,
              pz = cz + up.z * sign * a;
          final pd = Vector3(px, py, pz);
          final pr = pd.length;
          final f = VoxelGrid.faceUv(pd..scale(1 / pr));
          if (VoxelGrid.chunkAtUv(f.face, f.u, f.v) != chunk) continue;
          if (VoxelGrid.sectionOfLayer(
                  VoxelGrid.layerAt(base.planetRadius, pr)) !=
              section) {
            continue;
          }
          own.addAll([px, py, pz, floor ? spotFloor : spotCeiling]);
        }
      }
    }
    return out;
  }

  final light = CaveLight.bake(x0, y0, z0, x1, y1, z1,
      cellAt: cellAt, emitters: emitters);
  return (light, own.isEmpty ? null : Float32List.fromList(own));
}

int _spotHash(int a, int b, int c, int d) {
  var h = 0x27D4EB2F ^ a;
  h = (h ^ b) * 0x9E3779B1 & 0x3FFFFFFF;
  h ^= h >> 15;
  h = (h ^ c) * 0x9E3779B1 & 0x3FFFFFFF;
  h ^= h >> 15;
  h = (h ^ d) * 0x9E3779B1 & 0x3FFFFFFF;
  return h ^ (h >> 15);
}

/// Pedazos de malla sueltos de menos de este número de triángulos que
/// no tocan el borde del trozo no se emiten (`picar.md` §3): láminas de
/// suelo colgando del borde de un cráter en una loma.
const looseMaxTriangles = 24;

/// Quita de [idx] los pedazos sueltos (unidos por vértices compartidos)
/// chicos y lejos del borde del trozo ([vcell]: la celda (p, q) de cada
/// vértice; las celdas 0 y [nc] − 1 son el borde).
///
/// [layers] (con [ncl] capas de celdas): las capas de cada vértice; las
/// del borde de arriba y de abajo de una sección también son borde.
void dropLooseTriangles(List<int> idx, int vc, List<int> vcell, int nc,
    {List<int>? layers, int ncl = 0, int border = 1}) {
  final parent = List<int>.generate(vc, (k) => k);
  int find(int a) {
    while (parent[a] != a) {
      parent[a] = parent[parent[a]];
      a = parent[a];
    }
    return a;
  }

  for (var t = 0; t < idx.length; t += 3) {
    final a = find(idx[t]);
    for (var s = 1; s < 3; s++) {
      final b = find(idx[t + s]);
      if (a != b) parent[b] = a;
    }
  }
  final count = <int, int>{};
  final edge = <int>{};
  for (var t = 0; t < idx.length; t += 3) {
    final r = find(idx[t]);
    count[r] = (count[r] ?? 0) + 1;
  }
  for (var k = 0; k < vc; k++) {
    final p = vcell[k * 2], q = vcell[k * 2 + 1];
    if (p <= border ||
        q <= border ||
        p >= nc - 1 - border ||
        q >= nc - 1 - border) {
      edge.add(find(k));
    } else if (layers != null &&
        (layers[k] <= border || layers[k] >= ncl - 1 - border)) {
      edge.add(find(k));
    }
  }
  if (count.length < 2) return;
  final out = <int>[];
  for (var t = 0; t < idx.length; t += 3) {
    final r = find(idx[t]);
    if (count[r]! < looseMaxTriangles && !edge.contains(r)) continue;
    out.addAll([idx[t], idx[t + 1], idx[t + 2]]);
  }
  idx
    ..clear()
    ..addAll(out);
}

/// La normal del suelo natural en [p] (diferencias de 0,15 u en la base).
Vector3 _baseNormal(DigBase base, int face, Vector3 p) {
  final up = p.normalized();
  final f = VoxelGrid.faceUv(up);
  const e = VoxelGrid.cellSize / 2;
  Vector3 at(double u, double v) =>
      VoxelGrid.direction(face, u, v) * base.radiusAt(face, u, v);
  final du = at(f.u + e, f.v) - at(f.u - e, f.v);
  final dv = at(f.u, f.v + e) - at(f.u, f.v - e);
  final n = du.cross(dv);
  if (n.length2 < 1e-30) return up;
  n.normalize();
  return n.dot(up) < 0 ? -n : n;
}

/// Rejilla del origen de los trozos (u): múltiplos exactos en float32.
const originGrid = 64.0;

/// Color lineal de un vértice: el del terreno [top] en la superficie
/// natural, que pasa al del material entre 0,05 y 0,15 u de hondura, o en
/// cuanto lo cava una operación ([dug], su peso: el borde del hoyo se
/// funde); o el del material sumado.
/// Cuánto se oscurece la piedra de la pared de una cueva: gris tibio
/// (`cuevas_v2.md` §7, §13.4; antes fría, 0,62 / 0,64 / 0,70, y con la
/// luz del cielo salía azul).
const caveRockShade = (0.7, 0.66, 0.6);

/// El alfa de la roca a cielo abierto de una boca o un barranco
/// (`terrain.fmat`: piedra con estratos, normal suave con relieve, al sol).
/// 0,57: se funde con la de cueva (0,55) sin pasar por la piedra de la
/// escenografía (0,6; con 0,66 salían vetas azules, `cuevas_v2.md` §13.5).
const openRockAlpha = 0.57;

/// Desde cuánto bajo el suelo natural (u) la pared empinada de una boca o
/// un barranco de las cuevas es roca (`cuevas_v2.md` §13.10).
const rimFrom = 0.3;

/// La pared de una entrada se oscurece desde [mouthDarkFrom] u bajo el
/// suelo natural, a lo largo de [mouthDarkSpan] u, hasta quedar en
/// 1 − [mouthDarkest] de su color (§13.10).
const mouthDarkFrom = 2.0, mouthDarkSpan = 10.0, mouthDarkest = 0.8;

/// El tono cálido de esa roca (gris tibio, no el azul de la cueva).
const openRockWarm = (1.06, 1.0, 0.9);

///
/// Queda en [out].
void _color(DigMaterial m, LinearColor top, double above, bool added,
    double dug, Float64List out) {
  final (mr, mg, mb) = DigRules.color(m, top);
  if (added && above > 0.03) {
    out[0] = mr;
    out[1] = mg;
    out[2] = mb;
    return;
  }
  final t = math.max(_unit((-above - 0.05) / 0.1), _unit(dug / 0.25));
  out[0] = top.r + (mr - top.r) * t;
  out[1] = top.g + (mg - top.g) * t;
  out[2] = top.b + (mb - top.b) * t;
}

/// Entre 0 y 1, sin `clamp` (deja basura, `rendimiento.md` §10.21).
double _unit(double x) => x <= 0 ? 0.0 : (x > 1 ? 1.0 : x);
