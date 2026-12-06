import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import 'worldgen/continents.dart';

/// Puntos de interés mayores (`worldgen.md` §12): se ven de lejos.
enum LandmarkKind {
  /// Aguja de roca (o pico-nido) sobre un pico.
  spire,

  /// Arco de roca: malla propia, se vuela por debajo.
  arch,

  /// Cascada que cae del borde de un lago.
  waterfall,

  /// Isla alta de paredes verticales en mar medio.
  flagshipIsland,

  /// Farallón: pilar de roca en el mar, cerca de la costa.
  seaStack,

  /// Cañón con paredes en terrazas.
  canyon,

  /// Lago de montaña (o lago cráter, o la poza al pie de una cascada).
  mountainLake,

  /// Volcán suave con cráter.
  volcano,
}

/// Sitios reservados (§14): no se dibujan en esta fase.
enum SiteKind { settlement, ruin, sanctuary, nest, track, arena, giantTree }

/// Puntos útiles de un punto de interés para poner cosas encima.
enum AnchorKind { top, archEye, waterfallFoot, shore, foot }

/// Un ancla: dirección unitaria y altura sobre el mar.
class Anchor {
  const Anchor(this.kind, this.x, this.y, this.z, this.height);
  final AnchorKind kind;
  final double x, y, z, height;
  Vector3 get direction => Vector3(x, y, z);
}

/// Un punto de interés mayor. Los parámetros de forma [a]–[d] dependen del
/// tipo (ver [WorldAtlas.shape]).
class Landmark {
  Landmark({
    required this.kind,
    required this.x,
    required this.y,
    required this.z,
    required this.radius,
    required this.topHeight,
    required this.continentId,
    this.a = 0,
    this.b = 0,
    this.c = 0,
    this.d = 0,
    Float64List? path,
    this.parent = -1,
    this.anchors = const [],
  }) : path = path ?? Float64List(0);

  /// Estable para la misma semilla y [WorldAtlas.version] (índice en la
  /// lista del atlas).
  int id = -1;
  final LandmarkKind kind;

  /// Centro (dirección unitaria).
  final double x, y, z;

  /// Alcance horizontal en unidades del mundo.
  final double radius;

  /// Altura de lo más alto sobre el mar.
  final double topHeight;
  final int continentId;

  /// Parámetros de forma:
  /// - aguja: a = cuánto sube, b = altura base del pico.
  /// - isla y farallón: a = altura de la cima, b = fase del contorno.
  /// - volcán: a = alto del cono, b = altura base, c = radio del cráter,
  ///   d = hondura del cráter.
  /// - lago: a = nivel del agua, b = hondura, c = alto del borde,
  ///   d = 1 si tiene salida (el borde baja hacia [path] 0..2).
  /// - cañón: a = ancho del fondo, b = hondura.
  /// - cascada: a = ancho.
  /// - arco: a = alto del ojo sobre el pie más alto, b = grosor.
  final double a, b, c, d;

  /// Polilínea (x, y, z, h por punto): cañón, cascada, pies del arco. En
  /// un lago con salida: la dirección de la salida (x, y, z, 0).
  final Float64List path;

  /// El punto de interés del que sale (lago de una cascada, poza, lago
  /// cráter), o −1.
  final int parent;
  final List<Anchor> anchors;

  Vector3 get direction => Vector3(x, y, z);
  int get pathPoints => path.length ~/ 4;

  /// Si el tipo cambia la forma del terreno.
  bool get shapesTerrain => kind != LandmarkKind.arch;
}

/// Un sitio reservado para otra feature.
class Site {
  Site({
    required this.kind,
    required this.x,
    required this.y,
    required this.z,
    required this.radius,
    required this.flatness,
    required this.height,
    this.landmarkId = -1,
  });

  int id = -1;
  final SiteKind kind;
  final double x, y, z;
  double radius;

  /// 1 = plano del todo.
  final double flatness;

  /// Altura del suelo sobre el mar (de la forma grande).
  final double height;

  /// El punto de interés al que está pegado, o −1.
  final int landmarkId;
  Vector3 get direction => Vector3(x, y, z);
}

/// La capa de puntos de interés y sitios del planeta (`worldgen.md` §12–§15).
///
/// Función pura de la semilla y de [version]: no tiene estado que guardar.
/// Lo arma `AtlasBuilder` al cargar y viaja dentro de `PlanetConfig`.
class WorldAtlas {
  WorldAtlas({
    required this.seed,
    required this.radius,
    required this.landmarks,
    required this.sites,
    required this.continents,
  }) {
    for (var i = 0; i < landmarks.length; i++) {
      landmarks[i].id = i;
    }
    for (var i = 0; i < sites.length; i++) {
      sites[i].id = i;
    }
    _shapeCells = _index(
      [for (final l in landmarks) if (l.shapesTerrain) l],
      (l) => _reach(l),
    );
    _allHash = SpatialHash(radius);
    for (final l in landmarks) {
      _allHash.add(l.id, l.x, l.y, l.z);
    }
    _siteHash = SpatialHash(radius);
    for (final st in sites) {
      _siteHash.add(st.id, st.x, st.y, st.z);
    }
  }

  /// Sube cuando cambia el algoritmo: entra en el saludo del coop.
  static const version = 1;

  /// Celdas por arista de cada cara del cubo (~700 u).
  static const cellsPerFace = 28;
  static const cellCount = 6 * cellsPerFace * cellsPerFace;

  final int seed;
  final double radius;
  final List<Landmark> landmarks;
  final List<Site> sites;
  final Continents continents;

  late final List<Int32List?> _shapeCells;
  late final SpatialHash _allHash, _siteHash;

  // ---------------------------------------------------------------------
  // Consultas (API de §14).

  Continent continentAt(Vector3 dir) {
    final n = dir.normalized();
    return continents.continentAt(n.x, n.y, n.z);
  }

  Landmark landmark(int id) => landmarks[id];
  Site site(int id) => sites[id];

  /// Puntos de interés cuyo centro está a ≤ [range] u de [dir], del más
  /// cercano al más lejano.
  List<Landmark> landmarksNear(Vector3 dir, double range,
      {Set<LandmarkKind>? kinds}) {
    final n = dir.normalized();
    final found = <(double, Landmark)>[];
    _allHash.visit(n.x, n.y, n.z, range, (i) {
      final l = landmarks[i];
      if (kinds != null && !kinds.contains(l.kind)) return;
      final d = _dist(n.x, n.y, n.z, l.x, l.y, l.z);
      if (d <= range) found.add((d, l));
    });
    found.sort((p, q) => p.$1.compareTo(q.$1));
    return [for (final f in found) f.$2];
  }

  /// Sitios reservados a ≤ [range] u de [dir], del más cercano al más lejano.
  List<Site> sitesNear(Vector3 dir, double range, {Set<SiteKind>? kinds}) {
    final n = dir.normalized();
    final found = <(double, Site)>[];
    _siteHash.visit(n.x, n.y, n.z, range, (i) {
      final s = sites[i];
      if (kinds != null && !kinds.contains(s.kind)) return;
      final d = _dist(n.x, n.y, n.z, s.x, s.y, s.z);
      if (d <= range) found.add((d, s));
    });
    found.sort((p, q) => p.$1.compareTo(q.$1));
    return [for (final f in found) f.$2];
  }

  /// El punto de interés más cercano (busca en anillos crecientes).
  Landmark? nearestLandmark(Vector3 dir, {Set<LandmarkKind>? kinds}) {
    for (var r = 1500.0; r < math.pi * radius * 1.01; r *= 2) {
      final l = landmarksNear(dir, r, kinds: kinds);
      if (l.isNotEmpty) return l.first;
    }
    return null;
  }

  // ---------------------------------------------------------------------
  // El terreno (lo usa TerrainSampler).

  /// Nivel (altura sobre el mar) del lago de montaña en esa dirección, si
  /// la dirección cae dentro de su disco de agua; si no, null.
  double? lakeLevel(double x, double y, double z) {
    final list = _shapeCells[cellOf(x, y, z)];
    if (list == null) return null;
    for (final i in list) {
      final l = landmarks[i];
      if (l.kind != LandmarkKind.mountainLake) continue;
      if (_dist(x, y, z, l.x, l.y, l.z) < l.radius) return l.a;
    }
    return null;
  }

  /// Cuánto apagar el relieve chico en (x, y, z), de 0 a 1: el fondo y el
  /// borde de un lago, la canaleta de una cascada, el fondo de un cañón.
  double calm(double x, double y, double z) {
    final list = _shapeCells[cellOf(x, y, z)];
    if (list == null) return 0;
    var calm = 0.0;
    for (final i in list) {
      final l = landmarks[i];
      switch (l.kind) {
        case LandmarkKind.mountainLake:
          final dist = _dist(x, y, z, l.x, l.y, l.z);
          final edge = l.radius * 1.05;
          final fade = edge + lakeBlend(l) * 0.6;
          if (dist >= fade) continue;
          // Sin relieve en el agua y su orilla; vuelve de a poco afuera.
          calm = math.max(calm, _smooth(fade, edge, dist));
        case LandmarkKind.volcano:
          final dist = _dist(x, y, z, l.x, l.y, l.z);
          if (dist < l.c * 1.2) {
            calm = math.max(calm, _smooth(l.c * 1.2, l.c, dist));
          }
        case LandmarkKind.waterfall:
          if (_dist(x, y, z, l.x, l.y, l.z) > l.radius + 20) continue;
          final (side, _, _) = _toPath(l, x, y, z);
          final w = l.a / 2;
          calm = math.max(calm, _smooth(w + 20, w + 6, side));
        case LandmarkKind.canyon:
          if (_dist(x, y, z, l.x, l.y, l.z) > l.radius) continue;
          final (side, _, _) = _toPath(l, x, y, z);
          calm = math.max(calm, 0.8 * _smooth(l.a / 2 + l.b * 0.8, l.a / 2, side));
        default:
          break;
      }
      if (calm >= 1) return 1;
    }
    return calm;
  }

  /// Aplica los modificadores de forma a la altura del suelo [h] en
  /// (x, y, z) (unitaria) y devuelve la altura nueva.
  double shape(double x, double y, double z, double h) {
    final list = _shapeCells[cellOf(x, y, z)];
    if (list == null) return h;
    for (final i in list) {
      final l = landmarks[i];
      final dist = _dist(x, y, z, l.x, l.y, l.z);
      switch (l.kind) {
        case LandmarkKind.spire:
          if (dist >= l.radius) continue;
          final t = 1 - dist / l.radius;
          h += l.a * math.pow(t, 1.8);
        case LandmarkKind.flagshipIsland:
        case LandmarkKind.seaStack:
          final reach = _outline(l, x, y, z, dist);
          if (dist >= reach) continue;
          final wall = l.kind == LandmarkKind.seaStack ? 0.12 : 0.2;
          final s = _smooth(reach, reach * (1 - wall), dist);
          final top = l.a + 3 * (1 - (dist / reach) * (dist / reach));
          h = math.max(h, h + (top - h) * s);
        case LandmarkKind.volcano:
          if (dist >= l.radius) continue;
          final rimTop =
              l.b + l.a * math.pow(1 - l.c / l.radius, 1.3).toDouble();
          if (dist < l.c) {
            final q = dist / l.c;
            h = rimTop - l.d * (1 - q * q);
          } else {
            final cone = l.b + l.a * math.pow(1 - dist / l.radius, 1.3);
            h = math.max(h, cone);
          }
        case LandmarkKind.mountainLake:
          final r = l.radius;
          final edge = r * 1.05;
          final blendRun = lakeBlend(l);
          if (dist >= edge + blendRun) continue;
          var rim = l.c;
          if (l.d > 0) {
            // La salida: el borde baja hasta el nivel del agua.
            final dot = _towards(l, x, y, z, dist);
            rim *= 1 - _smooth(0.9, 0.99, dot);
          }
          final level = l.a;
          final q = math.min(dist / edge, 1.0);
          final inside = level - l.b + (l.b + rim) * q * q;
          if (l.c <= 0) {
            // Lago cráter: las paredes del volcán ya lo encierran.
            final blend = _smooth(r * 1.3, r * 0.9, dist);
            h = math.max(h, inside) + (inside - math.max(h, inside)) * blend;
          } else if (dist <= edge) {
            h = inside;
          } else {
            // Afuera se funde con el terreno en una franja ancha (nunca un
            // escalón ni una terraza plana): pendiente suave de la orilla.
            final t = _smooth(edge + blendRun, edge, dist);
            h += (level + rim - h) * t;
          }
        case LandmarkKind.canyon:
          if (dist > l.radius) continue;
          final (side, along, total) = _toPath(l, x, y, z);
          final half = l.a / 2;
          final wallRun = l.b * 0.8;
          if (side >= half + wallRun) continue;
          var f = 1.0;
          if (side > half) {
            final t = 1 - (side - half) / wallRun;
            final s = t * 4;
            f = (s.floorToDouble() + _smooth(0.75, 1, s - s.floorToDouble())) /
                4;
          }
          // Se cierra suave en las puntas.
          f *= _smooth(0, 150, along) * _smooth(0, 150, total - along);
          if (f <= 0) continue;
          // Fondo a ≥ 4 u: con el relieve chico que vuelve encima (20 %)
          // no baja del mar.
          final carved = math.max(h - l.b * f, 4.0);
          if (carved < h) h = carved;
        case LandmarkKind.waterfall:
          if (dist > l.radius) continue;
          final (side, along, _) = _toPath(l, x, y, z);
          final w = l.a / 2;
          if (side >= w + 20) continue;
          // Una canaleta para que el agua corra por dentro.
          final groove = _smooth(w + 2, w * 0.4, side) * _smooth(0, 6, along);
          h -= 1.2 * groove;
        case LandmarkKind.arch:
          break;
      }
    }
    return h;
  }

  // ---------------------------------------------------------------------
  // Geometría.

  /// Distancia (u) entre dos direcciones unitarias (cuerda × radio).
  double _dist(double ax, double ay, double az, double bx, double by,
      double bz) {
    final dx = ax - bx, dy = ay - by, dz = az - bz;
    return math.sqrt(dx * dx + dy * dy + dz * dz) * radius;
  }

  double distance(Vector3 a, Vector3 b) => _dist(a.x, a.y, a.z, b.x, b.y, b.z);

  /// Radio del contorno irregular de una isla en la dirección del punto.
  double _outline(Landmark l, double x, double y, double z, double dist) {
    if (dist < 1e-9) return l.radius;
    // Ángulo en el plano tangente.
    final (e1, e2) = _basis(l.x, l.y, l.z);
    final dx = x - l.x, dy = y - l.y, dz = z - l.z;
    final u = dx * e1[0] + dy * e1[1] + dz * e1[2];
    final v = dx * e2[0] + dy * e2[1] + dz * e2[2];
    final th = math.atan2(v, u);
    return l.radius *
        (1 + 0.16 * math.sin(3 * th + l.b) + 0.09 * math.sin(5 * th + l.b * 2.3));
  }

  /// Coseno entre (punto − centro) y la salida de un lago.
  double _towards(Landmark l, double x, double y, double z, double dist) {
    if (dist < 1e-6 || l.path.length < 3) return 0;
    final dx = x - l.x, dy = y - l.y, dz = z - l.z;
    final len = math.sqrt(dx * dx + dy * dy + dz * dz);
    return (dx * l.path[0] + dy * l.path[1] + dz * l.path[2]) / len;
  }

  /// Distancia lateral a la polilínea, posición a lo largo y largo total
  /// (todo en u).
  (double, double, double) _toPath(Landmark l, double x, double y, double z) {
    final p = l.path;
    final n = p.length ~/ 4;
    var best = double.infinity, bestAlong = 0.0, acc = 0.0;
    for (var i = 0; i < n - 1; i++) {
      final ax = p[i * 4], ay = p[i * 4 + 1], az = p[i * 4 + 2];
      final bx = p[i * 4 + 4], by = p[i * 4 + 5], bz = p[i * 4 + 6];
      final sx = bx - ax, sy = by - ay, sz = bz - az;
      final len2 = sx * sx + sy * sy + sz * sz;
      var t = len2 < 1e-18
          ? 0.0
          : ((x - ax) * sx + (y - ay) * sy + (z - az) * sz) / len2;
      t = t.clamp(0.0, 1.0);
      final qx = ax + sx * t - x, qy = ay + sy * t - y, qz = az + sz * t - z;
      final d2 = qx * qx + qy * qy + qz * qz;
      final segLen = math.sqrt(len2) * radius;
      if (d2 < best) {
        best = d2;
        bestAlong = acc + t * segLen;
      }
      acc += segLen;
    }
    return (math.sqrt(best) * radius, bestAlong, acc);
  }

  static (List<double>, List<double>) _basis(double x, double y, double z) {
    var ax = 0.0, ay = 1.0, az = 0.0;
    if (y.abs() > 0.9) {
      ax = 1;
      ay = 0;
    }
    var e1x = ay * z - az * y, e1y = az * x - ax * z, e1z = ax * y - ay * x;
    final l = math.sqrt(e1x * e1x + e1y * e1y + e1z * e1z);
    e1x /= l;
    e1y /= l;
    e1z /= l;
    return (
      [e1x, e1y, e1z],
      [y * e1z - z * e1y, z * e1x - x * e1z, x * e1y - y * e1x],
    );
  }

  /// Ancho de la franja en que un lago se funde con el terreno: el doble
  /// de su radio, entre 40 u (pozas) y 300 u.
  static double lakeBlend(Landmark l) => (l.radius * 2).clamp(40.0, 300.0);

  static double _smooth(double e0, double e1, double v) {
    final t = ((v - e0) / (e1 - e0)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }

  /// Hasta dónde llega un punto de interés (para las celdas).
  double _reach(Landmark l) => switch (l.kind) {
    LandmarkKind.flagshipIsland || LandmarkKind.seaStack => l.radius * 1.3,
    LandmarkKind.mountainLake => l.radius * 1.05 + lakeBlend(l),
    LandmarkKind.canyon || LandmarkKind.waterfall => l.radius + 20,
    _ => l.radius,
  };

  // ---------------------------------------------------------------------
  // Celdas sobre el cubo-esfera.

  /// La celda de una dirección (no hace falta que sea unitaria).
  static int cellOf(double x, double y, double z) {
    final ax = x.abs(), ay = y.abs(), az = z.abs();
    int face;
    double u, v;
    if (ax >= ay && ax >= az) {
      face = x > 0 ? 0 : 1;
      u = y / ax;
      v = z / ax;
    } else if (ay >= az) {
      face = y > 0 ? 2 : 3;
      u = x / ay;
      v = z / ay;
    } else {
      face = z > 0 ? 4 : 5;
      u = x / az;
      v = y / az;
    }
    const n = cellsPerFace;
    final i = ((u + 1) * 0.5 * n).floor().clamp(0, n - 1);
    final j = ((v + 1) * 0.5 * n).floor().clamp(0, n - 1);
    return (face * n + i) * n + j;
  }

  /// Dirección unitaria del punto (fu, fv) ∈ [0,1]² de la celda.
  static Vector3 cellPoint(int cell, double fu, double fv) {
    const n = cellsPerFace;
    final face = cell ~/ (n * n);
    final i = (cell ~/ n) % n, j = cell % n;
    final u = (i + fu) / n * 2 - 1, v = (j + fv) / n * 2 - 1;
    final p = switch (face) {
      0 => Vector3(1, u, v),
      1 => Vector3(-1, u, v),
      2 => Vector3(u, 1, v),
      3 => Vector3(u, -1, v),
      4 => Vector3(u, v, 1),
      _ => Vector3(u, v, -1),
    };
    return p..normalize();
  }

  /// Celdas que pueden tener algo a ≤ [range] u de (x, y, z), muestreando
  /// un disco con paso menor que media celda.
  Iterable<int> _cellsAround(double x, double y, double z, double range) {
    final out = <int>{cellOf(x, y, z)};
    final (e1, e2) = _basis(x, y, z);
    // Paso chico: en las esquinas del cubo las celdas se angostan.
    const step = 110.0;
    final steps = (range / step).ceil();
    for (var a = -steps; a <= steps; a++) {
      for (var b = -steps; b <= steps; b++) {
        final da = a * step, db = b * step;
        if (da * da + db * db > (range + step) * (range + step)) continue;
        final k = 1 / radius;
        out.add(cellOf(
          x + (e1[0] * da + e2[0] * db) * k,
          y + (e1[1] * da + e2[1] * db) * k,
          z + (e1[2] * da + e2[2] * db) * k,
        ));
      }
    }
    return out;
  }

  /// Celdas que toca un punto de interés: el disco de su alcance, o un
  /// tubo alrededor de su polilínea.
  Set<int> _cellsOf(Landmark l, double reach) {
    if (l.path.length >= 8 &&
        (l.kind == LandmarkKind.canyon || l.kind == LandmarkKind.waterfall)) {
      final out = <int>{};
      final p = l.path;
      for (var i = 0; i < p.length ~/ 4; i++) {
        out.addAll(_cellsAround(p[i * 4], p[i * 4 + 1], p[i * 4 + 2],
            reach - l.radius + 150));
      }
      // Puntos intermedios de tramos largos.
      for (var i = 0; i < p.length ~/ 4 - 1; i++) {
        for (var t = 0.25; t < 1; t += 0.25) {
          final mx = p[i * 4] + (p[i * 4 + 4] - p[i * 4]) * t;
          final my = p[i * 4 + 1] + (p[i * 4 + 5] - p[i * 4 + 1]) * t;
          final mz = p[i * 4 + 2] + (p[i * 4 + 6] - p[i * 4 + 2]) * t;
          out.addAll(_cellsAround(mx, my, mz, reach - l.radius + 150));
        }
      }
      return out;
    }
    return _cellsAround(l.x, l.y, l.z, reach).toSet();
  }

  List<Int32List?> _index(List<Landmark> list, double Function(Landmark) r) {
    final cells = List<List<int>?>.filled(cellCount, null);
    for (final l in list) {
      for (final c in _cellsOf(l, r(l))) {
        (cells[c] ??= []).add(l.id);
      }
    }
    return [for (final c in cells) c == null ? null : Int32List.fromList(c)];
  }

  /// Todo el atlas en números (para comparar mundos byte a byte y para
  /// guardarlo en caché).
  Float64List encode() {
    final out = <double>[version.toDouble(), landmarks.length.toDouble()];
    for (final l in landmarks) {
      out.addAll([
        l.kind.index.toDouble(), l.x, l.y, l.z, l.radius, l.topHeight,
        l.continentId.toDouble(), l.a, l.b, l.c, l.d, l.parent.toDouble(),
        l.path.length.toDouble(), ...l.path, l.anchors.length.toDouble(),
        for (final a in l.anchors) ...[
          a.kind.index.toDouble(), a.x, a.y, a.z, a.height,
        ],
      ]);
    }
    out.add(sites.length.toDouble());
    for (final s in sites) {
      out.addAll([
        s.kind.index.toDouble(), s.x, s.y, s.z, s.radius, s.flatness,
        s.height, s.landmarkId.toDouble(),
      ]);
    }
    return Float64List.fromList(out);
  }

  /// Lo inverso de [encode] (null si la versión no coincide).
  static WorldAtlas? decode(
      Float64List data, int seed, double radius, Continents continents) {
    var k = 0;
    double next() => data[k++];
    if (data.isEmpty || next().toInt() != version) return null;
    final ls = <Landmark>[];
    for (var n = next().toInt(); n > 0; n--) {
      final kind = LandmarkKind.values[next().toInt()];
      final x = next(), y = next(), z = next(), r = next(), top = next();
      final cont = next().toInt();
      final a = next(), b = next(), c = next(), d = next();
      final parent = next().toInt();
      final pl = next().toInt();
      final path = Float64List.fromList(data.sublist(k, k + pl));
      k += pl;
      final anchors = <Anchor>[
        for (var m = next().toInt(); m > 0; m--)
          Anchor(AnchorKind.values[next().toInt()], next(), next(), next(),
              next()),
      ];
      ls.add(Landmark(
        kind: kind, x: x, y: y, z: z, radius: r, topHeight: top,
        continentId: cont, a: a, b: b, c: c, d: d, path: path,
        parent: parent, anchors: anchors,
      ));
    }
    final ss = <Site>[];
    for (var n = next().toInt(); n > 0; n--) {
      ss.add(Site(
        kind: SiteKind.values[next().toInt()], x: next(), y: next(),
        z: next(), radius: next(), flatness: next(), height: next(),
        landmarkId: next().toInt(),
      ));
    }
    return WorldAtlas(
      seed: seed, radius: radius, landmarks: ls, sites: ss,
      continents: continents,
    );
  }
}

/// Rejilla 3D de cubos de [size] u para buscar por cercanía (sin los
/// bordes raros de las caras del cubo-esfera).
class SpatialHash {
  SpatialHash(this.radius, {this.size = 2500});
  final double radius, size;
  final _cells = <int, List<int>>{};

  int _key(int i, int j, int k) =>
      ((i + 1024) * 2048 + (j + 1024)) * 2048 + (k + 1024);

  void add(int id, double x, double y, double z) {
    final k = _key((x * radius / size).floor(), (y * radius / size).floor(),
        (z * radius / size).floor());
    (_cells[k] ??= []).add(id);
  }

  /// Llama a [f] con cada id de los cubos que pueden tener algo a
  /// ≤ [range] u (sin repetir: cada id está en un solo cubo).
  void visit(double x, double y, double z, double range, void Function(int) f) {
    final px = x * radius, py = y * radius, pz = z * radius;
    final i0 = ((px - range) / size).floor(), i1 = ((px + range) / size).floor();
    final j0 = ((py - range) / size).floor(), j1 = ((py + range) / size).floor();
    final k0 = ((pz - range) / size).floor(), k1 = ((pz + range) / size).floor();
    for (var i = i0; i <= i1; i++) {
      for (var j = j0; j <= j1; j++) {
        for (var k = k0; k <= k1; k++) {
          final list = _cells[_key(i, j, k)];
          if (list == null) continue;
          for (final id in list) {
            f(id);
          }
        }
      }
    }
  }

  /// Las listas de los cubos que pueden tener algo a ≤ [range] u.
  Iterable<List<int>> around(double x, double y, double z, double range) sync* {
    final px = x * radius, py = y * radius, pz = z * radius;
    final i0 = ((px - range) / size).floor(), i1 = ((px + range) / size).floor();
    final j0 = ((py - range) / size).floor(), j1 = ((py + range) / size).floor();
    final k0 = ((pz - range) / size).floor(), k1 = ((pz + range) / size).floor();
    for (var i = i0; i <= i1; i++) {
      for (var j = j0; j <= j1; j++) {
        for (var k = k0; k <= k1; k++) {
          final list = _cells[_key(i, j, k)];
          if (list != null) yield list;
        }
      }
    }
  }
}
