import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_sampler.dart';

/// Qué hay en una celda del mapa de costo (`colosales.md` §1).
enum CellKind { land, shallow, deep, lake }

/// Un círculo donde un colosal no entra (aldea, santuario, nido, base).
class ProtectedZone {
  const ProtectedZone(this.x, this.y, this.z, this.radius);
  ProtectedZone.at(Vector3 dir, this.radius) : x = dir.x, y = dir.y, z = dir.z;

  /// Dirección unitaria del centro.
  final double x, y, z;

  /// Radio en u.
  final double radius;
}

/// Cómo camina (o nada) un colosal: decide qué pasos puede dar.
class ColossusGait {
  const ColossusGait({
    required this.sea,
    required this.maxSlope,
    this.wades = false,
    this.swims = false,
  });

  /// Uno de tierra del [size] dado (alto en u): cuanto más grande, más
  /// tendido tiene que ser el suelo (chico 0,45, grande 0,3).
  factory ColossusGait.land(
    double size, {
    bool wades = false,
    bool swims = false,
  }) => ColossusGait(
    sea: false,
    maxSlope: (0.55 - 0.005 * size).clamp(0.3, 0.45),
    wades: wades || swims,
    swims: swims,
  );

  /// Uno de tierra domado (`colosales.md` §11.4): además cruza el mar
  /// nadando, caro ([swimCost]): prefiere tierra y bajíos.
  factory ColossusGait.tamed(double size) =>
      ColossusGait.land(size, swims: true);

  /// Cuánto cuesta un tramo nadando (por u) frente a uno en llano.
  static const swimCost = 6.0;

  /// Uno de mar: solo agua honda.
  static const ocean = ColossusGait(sea: true, maxSlope: double.infinity);

  /// Si solo va por agua honda.
  final bool sea;

  /// Pendiente máxima (tangente) entre celdas.
  final double maxSlope;

  /// Si uno de tierra puede cruzar agua baja.
  final bool wades;

  /// Si uno de tierra puede cruzar agua honda nadando (los domados).
  final bool swims;
}

/// Un corredor ancho de llanura o valle (§2).
class Corridor {
  const Corridor(this.continent, this.cells, this.length, this.a, this.b);
  final int continent;

  /// Celdas núcleo del corredor.
  final Int32List cells;

  /// Distancia más grande entre dos de sus celdas (u).
  final double length;

  /// Las dos celdas de las puntas.
  final int a, b;
}

/// Mapa de costo del terreno para los colosales (`colosales.md` §1–2).
///
/// Rejilla cubo-esfera de 6 × [n] × [n] celdas en arreglos planos: se
/// arma una vez por semilla (en un isolate) y se copia barato.
class TerrainCostMap {
  TerrainCostMap._(
    this.n,
    this.planetRadius,
    this.dirs,
    this.heights,
    this.kinds,
    this.continents,
    this.protected,
    this.neighbors,
  ) : cellSize = math.pi / 2 * planetRadius / n {
    _findCorridors();
  }

  /// Celdas por lado de cada cara.
  final int n;
  final double planetRadius;

  /// Lado aproximado de una celda (u).
  final double cellSize;

  /// Dirección unitaria del centro de cada celda (x, y, z).
  final Float64List dirs;

  /// Altura del suelo en el centro (u sobre el mar).
  final Float32List heights;

  /// [CellKind.index] de cada celda.
  final Uint8List kinds;

  /// Continente de cada celda (id de la placa).
  final Uint8List continents;

  /// 1 si la celda está en una zona protegida.
  final Uint8List protected;

  /// 8 vecinas por celda (−1 si no hay).
  final Int32List neighbors;

  /// El corredor más largo de cada continente (por id).
  final Map<int, Corridor> corridors = {};

  int get cellCount => 6 * n * n;

  /// Pendiente máxima de una celda abierta (llanura o valle, §2).
  static const openSlope = 0.25;

  /// Vecinas abiertas que necesita una celda núcleo (§2).
  static const coreNeighbors = 6;

  /// Arma el mapa para la semilla de [config] (con su atlas, si lo trae).
  /// ~1 s con `n = 96`: llamarlo en un isolate.
  static TerrainCostMap build(
    PlanetConfig config, {
    Iterable<ProtectedZone> zones = const [],
    int n = 96,
  }) {
    final sampler = TerrainSampler(config);
    final count = 6 * n * n;
    final dirs = Float64List(count * 3);
    final heights = Float32List(count);
    final kinds = Uint8List(count);
    final continents = Uint8List(count);
    final p = Vector3.zero();
    for (var c = 0; c < count; c++) {
      _dirOf(n, c, p);
      dirs[c * 3] = p.x;
      dirs[c * 3 + 1] = p.y;
      dirs[c * 3 + 2] = p.z;
      final h = sampler.elevation(p.x, p.y, p.z) * config.maxElevation;
      heights[c] = h;
      final lake = h > 0 ? sampler.lakeLevel(p.x, p.y, p.z) : null;
      kinds[c] =
          (lake != null && h < lake
                  ? CellKind.lake
                  : h < -7
                  ? CellKind.deep
                  : h < 0
                  ? CellKind.shallow
                  : CellKind.land)
              .index;
      continents[c] = sampler.plates.continentAt(p.x, p.y, p.z).id;
    }
    final neighbors = Int32List(count * 8)..fillRange(0, count * 8, -1);
    final q = Vector3.zero();
    for (var f = 0; f < 6; f++) {
      for (var j = 0; j < n; j++) {
        for (var i = 0; i < n; i++) {
          final c = (f * n + j) * n + i;
          var k = 0;
          for (var dj = -1; dj <= 1; dj++) {
            for (var di = -1; di <= 1; di++) {
              if (di == 0 && dj == 0) continue;
              _faceDir(n, f, i + di, j + dj, q);
              final o = _cellOf(n, q.x, q.y, q.z);
              if (o == c) continue;
              var dup = false;
              for (var m = 0; m < k; m++) {
                if (neighbors[c * 8 + m] == o) dup = true;
              }
              if (!dup) neighbors[c * 8 + k++] = o;
            }
          }
        }
      }
    }
    final map = TerrainCostMap._(
      n,
      config.radius,
      dirs,
      heights,
      kinds,
      continents,
      Uint8List(count),
      neighbors,
    );
    for (final z in zones) {
      for (final c in map.cellsWithin(z)) {
        map.protected[c] = 1;
      }
    }
    if (zones.isNotEmpty) map._findCorridors();
    return map;
  }

  /// La celda de la dirección (x, y, z) (no hace falta que sea unitaria).
  int cellOf(double x, double y, double z) => _cellOf(n, x, y, z);

  Vector3 direction(int c) =>
      Vector3(dirs[c * 3], dirs[c * 3 + 1], dirs[c * 3 + 2]);

  CellKind kindOf(int c) => CellKind.values[kinds[c]];

  /// Distancia en u entre los centros de dos celdas (sobre la esfera).
  double distance(int a, int b) =>
      distanceTo(a, dirs[b * 3], dirs[b * 3 + 1], dirs[b * 3 + 2]);

  /// Distancia en u del centro de [a] a la dirección unitaria (x, y, z).
  double distanceTo(int a, double x, double y, double z) {
    final d = dirs[a * 3] * x + dirs[a * 3 + 1] * y + dirs[a * 3 + 2] * z;
    return math.acos(d.clamp(-1.0, 1.0)) * planetRadius;
  }

  /// Celdas cuyo centro queda a ≤ radio + media celda de la zona.
  List<int> cellsWithin(ProtectedZone z) {
    final reach = z.radius + cellSize * 0.5;
    final start = cellOf(z.x, z.y, z.z);
    final out = <int>[start];
    final seen = {start};
    for (var k = 0; k < out.length; k++) {
      final c = out[k];
      for (var m = 0; m < 8; m++) {
        final o = neighbors[c * 8 + m];
        if (o < 0 || !seen.add(o)) continue;
        if (distanceTo(o, z.x, z.y, z.z) <= reach) out.add(o);
      }
    }
    return out;
  }

  /// Si [gait] puede estar en la celda [c] (sin mirar la pendiente).
  bool standable(int c, ColossusGait gait, [Set<int>? blocked]) {
    if (protected[c] != 0) return false;
    if (blocked != null && blocked.contains(c)) return false;
    final k = kinds[c];
    if (gait.sea) return k == CellKind.deep.index;
    if (k == CellKind.land.index) return true;
    if (gait.swims && k == CellKind.deep.index) return true;
    return gait.wades && k == CellKind.shallow.index;
  }

  /// Si [c] es agua de mar (baja u honda).
  bool isSea(int c) =>
      kinds[c] == CellKind.deep.index || kinds[c] == CellKind.shallow.index;

  /// Si la pendiente de [a] a [b] le sirve a [gait]: el que nada no mira
  /// el fondo (entra y sale del agua por la orilla).
  bool slopeOk(int a, int b, ColossusGait gait) {
    if (gait.sea) return true;
    if (gait.swims && (isSea(a) || isSea(b))) return true;
    final d = distance(a, b);
    return d <= 0 || (heights[b] - heights[a]).abs() / d <= gait.maxSlope;
  }

  /// Costo de pasar de [a] a su vecina [b] (§1): infinito si no se puede.
  double stepCost(int a, int b, ColossusGait gait, [Set<int>? blocked]) {
    if (!standable(b, gait, blocked)) return double.infinity;
    final d = distance(a, b);
    // Un paso en diagonal roza la esquina de las otras dos celdas: no
    // puede cortar por una prohibida.
    if (d > cellSize * 1.2) {
      for (final t in const [0.45, 0.5, 0.55]) {
        final x = dirs[a * 3] * (1 - t) + dirs[b * 3] * t;
        final y = dirs[a * 3 + 1] * (1 - t) + dirs[b * 3 + 1] * t;
        final z = dirs[a * 3 + 2] * (1 - t) + dirs[b * 3 + 2] * t;
        final m = cellOf(x, y, z);
        if (m != a && m != b && !standable(m, gait, blocked)) {
          return double.infinity;
        }
      }
    }
    if (gait.sea) return d;
    if (gait.swims && kinds[b] == CellKind.deep.index) {
      return d * ColossusGait.swimCost;
    }
    if (gait.swims && (isSea(a) || isSea(b))) return d * 1.5;
    final slope = (heights[b] - heights[a]).abs() / d;
    if (slope > gait.maxSlope) return double.infinity;
    return d * (1 + 6 * slope * slope);
  }

  /// Pendiente más alta de [c] con sus vecinas de tierra.
  double steepness(int c) {
    var s = 0.0;
    for (var m = 0; m < 8; m++) {
      final o = neighbors[c * 8 + m];
      if (o < 0) continue;
      s = math.max(s, (heights[o] - heights[c]).abs() / distance(c, o));
    }
    return s;
  }

  /// Si la celda es llanura o fondo de valle (§2).
  bool isOpen(int c) =>
      kinds[c] == CellKind.land.index &&
      protected[c] == 0 &&
      steepness(c) <= openSlope;

  void _findCorridors() {
    corridors.clear();
    final count = cellCount;
    final open = Uint8List(count);
    for (var c = 0; c < count; c++) {
      if (isOpen(c)) open[c] = 1;
    }
    final core = Uint8List(count);
    for (var c = 0; c < count; c++) {
      if (open[c] == 0) continue;
      var opened = 0;
      for (var m = 0; m < 8; m++) {
        final o = neighbors[c * 8 + m];
        if (o >= 0 && open[o] != 0) opened++;
      }
      final all = opened >= coreNeighbors;
      if (all) core[c] = 1;
    }
    final seen = Uint8List(count);
    for (var c = 0; c < count; c++) {
      if (core[c] == 0 || seen[c] != 0) continue;
      final group = <int>[c];
      seen[c] = 1;
      for (var k = 0; k < group.length; k++) {
        final g = group[k];
        for (var m = 0; m < 8; m++) {
          final o = neighbors[g * 8 + m];
          if (o < 0 || core[o] == 0 || seen[o] != 0) continue;
          seen[o] = 1;
          group.add(o);
        }
      }
      // Dos barridos: la más lejana de una cualquiera, y la más lejana
      // de esa.
      int farthest(int from) {
        var best = from;
        var bd = -1.0;
        for (final g in group) {
          final d = distance(from, g);
          if (d > bd) {
            bd = d;
            best = g;
          }
        }
        return best;
      }

      final a = farthest(c);
      final b = farthest(a);
      final length = distance(a, b);
      // El continente que más celdas tiene en el grupo.
      final votes = <int, int>{};
      for (final g in group) {
        votes[continents[g]] = (votes[continents[g]] ?? 0) + 1;
      }
      final cont = votes.entries
          .reduce((x, y) => x.value >= y.value ? x : y)
          .key;
      final old = corridors[cont];
      if (old == null || length > old.length) {
        corridors[cont] = Corridor(
          cont,
          Int32List.fromList(group),
          length,
          a,
          b,
        );
      }
    }
  }

  // ---------------------------------------------------------------------
  // Rejilla cubo-esfera.

  static const _normals = [
    [1.0, 0.0, 0.0],
    [-1.0, 0.0, 0.0],
    [0.0, 1.0, 0.0],
    [0.0, -1.0, 0.0],
    [0.0, 0.0, 1.0],
    [0.0, 0.0, -1.0],
  ];
  static const _e1 = [
    [0.0, 0.0, -1.0],
    [0.0, 0.0, 1.0],
    [1.0, 0.0, 0.0],
    [1.0, 0.0, 0.0],
    [1.0, 0.0, 0.0],
    [-1.0, 0.0, 0.0],
  ];
  static const _e2 = [
    [0.0, 1.0, 0.0],
    [0.0, 1.0, 0.0],
    [0.0, 0.0, -1.0],
    [0.0, 0.0, 1.0],
    [0.0, 1.0, 0.0],
    [0.0, 1.0, 0.0],
  ];

  static void _dirOf(int n, int c, Vector3 out) {
    final f = c ~/ (n * n);
    final r = c % (n * n);
    _faceDir(n, f, r % n, r ~/ n, out);
  }

  /// Dirección unitaria del centro de (i, j) en la cara [f]; fuera de
  /// 0..n−1 sigue de largo por el plano de la cara (para las vecinas).
  static void _faceDir(int n, int f, int i, int j, Vector3 out) {
    final u = math.tan(((i + 0.5) / n * 2 - 1) * math.pi / 4);
    final v = math.tan(((j + 0.5) / n * 2 - 1) * math.pi / 4);
    final no = _normals[f], a = _e1[f], b = _e2[f];
    out.setValues(
      no[0] + a[0] * u + b[0] * v,
      no[1] + a[1] * u + b[1] * v,
      no[2] + a[2] * u + b[2] * v,
    );
    out.normalize();
  }

  static int _cellOf(int n, double x, double y, double z) {
    final ax = x.abs(), ay = y.abs(), az = z.abs();
    final int f;
    if (ax >= ay && ax >= az) {
      f = x > 0 ? 0 : 1;
    } else if (ay >= az) {
      f = y > 0 ? 2 : 3;
    } else {
      f = z > 0 ? 4 : 5;
    }
    final no = _normals[f], a = _e1[f], b = _e2[f];
    final dn = x * no[0] + y * no[1] + z * no[2];
    final u = (x * a[0] + y * a[1] + z * a[2]) / dn;
    final v = (x * b[0] + y * b[1] + z * b[2]) / dn;
    int idx(double t) =>
        ((math.atan(t) / (math.pi / 4) + 1) / 2 * n).floor().clamp(0, n - 1);
    return (f * n + idx(v)) * n + idx(u);
  }
}
