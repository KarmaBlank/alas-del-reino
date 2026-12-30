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
///
/// **Barato de copiar entre isolates** (`worldgen.md` §13.4): sus campos son
/// solo arreglos planos (los números de [encode], dónde empieza cada
/// registro y el índice de celdas). Los objetos [Landmark] y [Site] y las
/// rejillas de búsqueda se arman a pedido en cada isolate y se guardan
/// fuera del objeto (en un caché estático), así que `Isolate.run` copia
/// unos cientos de KB con memcpy en vez de miles de objetos.
class WorldAtlas {
  WorldAtlas({
    required this.seed,
    required this.radius,
    required List<Landmark> landmarks,
    required List<Site> sites,
    required this.continents,
  }) : _data = _encode(landmarks, sites) {
    for (var i = 0; i < landmarks.length; i++) {
      landmarks[i].id = i;
    }
    for (var i = 0; i < sites.length; i++) {
      sites[i].id = i;
    }
    _offsets = _scan(_data);
    _landmarkCount = _data[1].toInt();
    // Este isolate ya tiene los objetos: no hace falta rearmarlos.
    final live = _Live(_landmarkCount, _offsets.length - _landmarkCount)
      ..landmarks.setAll(0, landmarks)
      ..sites.setAll(0, sites);
    _remember(live);
    final (start, ids) = _index(
      [for (final l in landmarks) if (l.shapesTerrain) l],
      _reach,
    );
    _cellStart = start;
    _cellIds = ids;
  }

  WorldAtlas._decoded(this.seed, this.radius, this.continents, this._data) {
    _offsets = _scan(_data);
    _landmarkCount = _data[1].toInt();
    final ls = [for (var i = 0; i < _landmarkCount; i++) landmark(i)];
    final (start, ids) = _index(
      [for (final l in ls) if (l.shapesTerrain) l],
      _reach,
    );
    _cellStart = start;
    _cellIds = ids;
  }

  /// Sube cuando cambia el algoritmo: entra en el saludo del coop.
  static const version = 1;

  /// Celdas por arista de cada cara del cubo (~700 u).
  static const cellsPerFace = 28;
  static const cellCount = 6 * cellsPerFace * cellsPerFace;

  final int seed;
  final double radius;
  final Continents continents;

  /// Todo el atlas en números (ver [encode]).
  final Float64List _data;

  /// Dónde empieza en [_data] cada punto de interés y luego cada sitio.
  late final Int32List _offsets;
  late final int _landmarkCount;

  /// Puntos de interés que cambian el terreno, por celda (CSR: los de la
  /// celda c son `_cellIds[_cellStart[c] .. _cellStart[c + 1]]`).
  late final Int32List _cellStart, _cellIds;

  int get landmarkCount => _landmarkCount;
  int get siteCount => _offsets.length - _landmarkCount;

  /// Todos los puntos de interés (se arman en este isolate la primera vez).
  List<Landmark> get landmarks {
    final live = _live;
    for (var i = 0; i < _landmarkCount; i++) {
      if (live.landmarks[i] == null) landmark(i);
    }
    return live.landmarks.cast<Landmark>();
  }

  /// Todos los sitios reservados.
  List<Site> get sites {
    final live = _live;
    for (var i = 0; i < siteCount; i++) {
      if (live.sites[i] == null) site(i);
    }
    return live.sites.cast<Site>();
  }

  // ---------------------------------------------------------------------
  // Objetos por isolate, fuera del atlas (no viajan al copiarlo).

  static WorldAtlas? _lastAtlas;
  static _Live? _lastLive;
  static final _lives = Expando<_Live>('atlas');

  _Live get _live {
    if (identical(_lastAtlas, this)) return _lastLive!;
    final live = _lives[this] ??=
        _Live(_landmarkCount, _offsets.length - _landmarkCount);
    _lastAtlas = this;
    _lastLive = live;
    return live;
  }

  /// Rejillas de búsqueda (se arman de los números, sin objetos).
  SpatialHash get _allHash => _live.all ??= _hash(0, _landmarkCount);
  SpatialHash get _siteHash =>
      _live.site ??= _hash(_landmarkCount, _offsets.length);

  SpatialHash _hash(int from, int to) {
    final h = SpatialHash(radius);
    for (var i = from; i < to; i++) {
      final k = _offsets[i];
      h.add(i - from, _data[k + 1], _data[k + 2], _data[k + 3]);
    }
    return h;
  }

  void _remember(_Live live) {
    _lives[this] = live;
    _lastAtlas = this;
    _lastLive = live;
  }

  // ---------------------------------------------------------------------
  // Consultas (API de §14).

  Continent continentAt(Vector3 dir) {
    final n = dir.normalized();
    return continents.continentAt(n.x, n.y, n.z);
  }

  Landmark landmark(int id) {
    final live = _live;
    return live.landmarks[id] ??= _readLandmark(id);
  }

  Site site(int id) {
    final live = _live;
    return live.sites[id] ??= _readSite(id);
  }

  /// Puntos de interés cuyo centro está a ≤ [range] u de [dir], del más
  /// cercano al más lejano.
  List<Landmark> landmarksNear(Vector3 dir, double range,
      {Set<LandmarkKind>? kinds}) {
    final n = dir.normalized();
    final found = <(double, Landmark)>[];
    _allHash.visit(n.x, n.y, n.z, range, (i) {
      final l = landmark(i);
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
      final s = site(i);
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
    final c = cellOf(x, y, z);
    final end = _cellStart[c + 1];
    if (_cellStart[c] == end) return null;
    final ls = _live.landmarks;
    // Donde se tocan dos (la poza al pie de una cascada y el lago de
    // arriba), el más alto: es el agua que se ve encima. Antes mandaba el
    // primero de la lista.
    double? level;
    for (var k = _cellStart[c]; k < end; k++) {
      final i = _cellIds[k];
      final l = ls[i] ?? landmark(i);
      if (l.kind != LandmarkKind.mountainLake) continue;
      if (_dist(x, y, z, l.x, l.y, l.z) >= l.radius) continue;
      if (level == null || l.a > level) level = l.a;
    }
    return level;
  }

  /// Cuánto apagar el relieve chico en (x, y, z), de 0 a 1: el fondo y el
  /// borde de un lago, la canaleta de una cascada, el fondo de un cañón.
  double calm(double x, double y, double z) {
    final c = cellOf(x, y, z);
    final end = _cellStart[c + 1];
    if (_cellStart[c] == end) return 0;
    final ls = _live.landmarks;
    var calm = 0.0;
    for (var k = _cellStart[c]; k < end; k++) {
      final i = _cellIds[k];
      final l = ls[i] ?? landmark(i);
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
          _toPath(l, x, y, z);
          final side = _path[0];
          final w = l.a / 2;
          calm = math.max(calm, _smooth(w + 20, w + 6, side));
        case LandmarkKind.canyon:
          if (_dist(x, y, z, l.x, l.y, l.z) > l.radius) continue;
          _toPath(l, x, y, z);
          final side = _path[0];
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
    final c = cellOf(x, y, z);
    final end = _cellStart[c + 1];
    if (_cellStart[c] == end) return h;
    final ls = _live.landmarks;
    for (var k = _cellStart[c]; k < end; k++) {
      final i = _cellIds[k];
      final l = ls[i] ?? landmark(i);
      final dist = _dist(x, y, z, l.x, l.y, l.z);
      switch (l.kind) {
        case LandmarkKind.spire:
          if (dist >= l.radius) continue;
          final t = 1 - dist / l.radius;
          h += l.a * math.pow(t, 1.8);
        case LandmarkKind.seaStack:
          // Núcleo de roca (75 % del alto) y talud (25 %) que ensancha la
          // base y la une al fondo: nunca un cilindro (§13.5).
          final reach = _outline(l, x, y, z, dist);
          if (dist >= reach) continue;
          final s = 0.75 * _smooth(reach * 0.75, reach * 0.25, dist) +
              0.25 * _smooth(reach, reach * 0.6, dist);
          final top = l.a + 2 * (1 - (dist / reach) * (dist / reach));
          h = math.max(h, h + (top - h) * s);
        case LandmarkKind.flagshipIsland:
          final reach = _outline(l, x, y, z, dist);
          if (dist >= reach) continue;
          // La pared ocupa al menos la mitad del alto en horizontal (§13.5).
          final wall = math.min(math.max(0.2 * reach, 0.5 * l.a), 0.6 * reach);
          final s = _smooth(reach, reach - wall, dist);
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
          if (dist >= edge + blendRun + 14) continue;
          final level = l.a;
          final lip = _lip(l, x, y, z, dist);
          var rim = l.c;
          if (l.d > 0) {
            // La salida: el borde baja hasta el labio (la cascada sale ahí).
            rim *= 1 - _smooth(0.9, 0.99, _towards(l, x, y, z, dist));
          }
          // La cuenca llega a nivel + labio justo en el radio del agua
          // (§13.3: el agua nunca flota) y sube hasta el reborde en 1,05 r.
          // De r al reborde la orilla sube suave (pendiente ≤ 0,3): con
          // 0,05 r quedaba una banda empinada y oscura alrededor del agua.
          final top = math.max(rim, lip);
          final shoreEnd = math.max(edge, r + (top - lip) / 0.3);
          final double inside;
          if (dist <= r) {
            final q = dist / r;
            final deep = lakeDepth(l);
            inside = level - deep + (deep + lip) * q * q;
          } else {
            final t = math.min((dist - r) / (shoreEnd - r), 1.0);
            inside = level + lip + (top - lip) * t;
          }
          if (l.c <= 0) {
            // Lago cráter: las paredes del volcán ya lo encierran.
            final blend = _smooth(r * 1.3, r * 0.9, dist);
            h = math.max(h, inside) + (inside - math.max(h, inside)) * blend;
          } else if (dist <= shoreEnd) {
            h = inside;
          } else {
            // Afuera se funde con el terreno en una franja ancha (nunca un
            // escalón ni una terraza plana): pendiente suave de la orilla.
            final t = _smooth(shoreEnd + blendRun, shoreEnd, dist);
            h += (level + top - h) * t;
          }
        case LandmarkKind.canyon:
          if (dist > l.radius) continue;
          _toPath(l, x, y, z);
          final side = _path[0], along = _path[1], total = _path[2];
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
          _toPath(l, x, y, z);
          final side = _path[0], along = _path[1];
          final w = l.a / 2;
          if (side >= w + 20) continue;
          // Una canaleta para que el agua corra por dentro.
          final groove = _smooth(w + 2, w * 0.4, side) * _smooth(0, 6, along);
          h -= 1.2 * groove;
        case LandmarkKind.arch:
          break;
      }
    }
    // Guarda (§13.3): ningún otro modificador (la poza de una cascada
    // corta, un cañón) deja la orilla de un lago bajo su agua.
    for (var k = _cellStart[c]; k < end; k++) {
      final i = _cellIds[k];
      final l = ls[i] ?? landmark(i);
      if (l.kind != LandmarkKind.mountainLake) continue;
      final dist = _dist(x, y, z, l.x, l.y, l.z);
      final r = l.radius, edge = r * 1.05;
      if (dist > edge + 40) continue;
      final lip = _lip(l, x, y, z, dist);
      // Dentro de la cuenca, su propio perfil (la poza de abajo no la
      // muerde); afuera, nivel + labio bajando 4:1.
      final double floor;
      if (dist <= r) {
        final q = dist / r;
        final deep = lakeDepth(l);
        floor = l.a - deep + (deep + lip) * q * q;
      } else {
        floor = l.a + lip - math.max(0.0, dist - edge) * 4;
      }
      if (h < floor) h = floor;
    }
    return h;
  }

  /// Cuánto queda la orilla sobre el agua en el radio del lago: 0,8 u, y
  /// 0,4 u del lado de la salida de la cascada (§13.3).
  /// Hondura del lago (`worldgen.md` §13.3): [Landmark.b], pero el fondo
  /// nunca baja de [lakeFloorAboveSea] sobre el mar. Una poza baja al pie
  /// de una cascada junto a la costa llegaba a −1,3 u: bajo cero el
  /// terreno y la física la tomaban por mar, y el agua se «hundía» en el
  /// hoyo (lo que nadaba se caía y volvía a subir).
  static double lakeDepth(Landmark l) =>
      math.max(0.0, math.min(l.b, l.a - lakeFloorAboveSea));

  /// Lo mínimo que el fondo de un lago queda sobre el nivel del mar (u).
  static const lakeFloorAboveSea = 0.3;

  double _lip(Landmark l, double x, double y, double z, double dist) {
    if (l.d <= 0) return 0.8;
    return 0.8 - 0.4 * _smooth(0.9, 0.99, _towards(l, x, y, z, dist));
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
    final e = _axes;
    _basisInto(l.x, l.y, l.z, e);
    final dx = x - l.x, dy = y - l.y, dz = z - l.z;
    final u = dx * e[0] + dy * e[1] + dz * e[2];
    final v = dx * e[3] + dy * e[4] + dz * e[5];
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
  /// (todo en u). Los deja en [_path].
  void _toPath(Landmark l, double x, double y, double z) {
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
      if (t < 0) t = 0;
      if (t > 1) t = 1;
      final qx = ax + sx * t - x, qy = ay + sy * t - y, qz = az + sz * t - z;
      final d2 = qx * qx + qy * qy + qz * qz;
      final segLen = math.sqrt(len2) * radius;
      if (d2 < best) {
        best = d2;
        bestAlong = acc + t * segLen;
      }
      acc += segLen;
    }
    _path[0] = math.sqrt(best) * radius;
    _path[1] = bestAlong;
    _path[2] = acc;
  }

  /// De trabajo, uno por isolate: el terreno pregunta cientos de miles de
  /// veces por segundo y no puede dejar objetos (`rendimiento.md` §10.21).
  static final _axes = Float64List(6), _path = Float64List(3);

  static (List<double>, List<double>) _basis(double x, double y, double z) {
    final e = Float64List(6);
    _basisInto(x, y, z, e);
    return (Float64List.sublistView(e, 0, 3), Float64List.sublistView(e, 3));
  }

  static void _basisInto(double x, double y, double z, Float64List out) {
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
    out[0] = e1x;
    out[1] = e1y;
    out[2] = e1z;
    out[3] = y * e1z - z * e1y;
    out[4] = z * e1x - x * e1z;
    out[5] = x * e1y - y * e1x;
  }

  /// Ancho de la franja en que un lago se funde con el terreno: el doble
  /// de su radio, entre 40 u (pozas) y 300 u.
  static double lakeBlend(Landmark l) => (l.radius * 2).clamp(40.0, 300.0);

  static double _smooth(double e0, double e1, double v) {
    var t = (v - e0) / (e1 - e0);
    if (t < 0) t = 0;
    if (t > 1) t = 1;
    return t * t * (3 - 2 * t);
  }

  /// Hasta dónde llega un punto de interés (para las celdas).
  double _reach(Landmark l) => switch (l.kind) {
    LandmarkKind.flagshipIsland || LandmarkKind.seaStack => l.radius * 1.3,
    // + 14: la orilla suave puede pasar de 1,05 r (reborde de 4 u).
    LandmarkKind.mountainLake => l.radius * 1.05 + lakeBlend(l) + 14,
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
    var i = ((u + 1) * 0.5 * n).floor(), j = ((v + 1) * 0.5 * n).floor();
    if (i > n - 1) i = n - 1;
    if (j > n - 1) j = n - 1;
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

  (Int32List, Int32List) _index(
      List<Landmark> list, double Function(Landmark) r) {
    final cells = List<List<int>?>.filled(cellCount, null);
    for (final l in list) {
      for (final c in _cellsOf(l, r(l))) {
        (cells[c] ??= []).add(l.id);
      }
    }
    final start = Int32List(cellCount + 1);
    for (var c = 0; c < cellCount; c++) {
      start[c + 1] = start[c] + (cells[c]?.length ?? 0);
    }
    final ids = Int32List(start[cellCount]);
    for (var c = 0; c < cellCount; c++) {
      final l = cells[c];
      if (l != null) ids.setAll(start[c], l);
    }
    return (start, ids);
  }


  /// Todo el atlas en números (para comparar mundos byte a byte y para
  /// guardarlo en caché). Es el mismo arreglo que viaja entre isolates: no
  /// lo modifiques.
  Float64List encode() => _data;

  static Float64List _encode(List<Landmark> landmarks, List<Site> sites) {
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

  /// Dónde empieza cada registro (puntos de interés y luego sitios).
  static Int32List _scan(Float64List data) {
    final nl = data[1].toInt();
    final out = <int>[];
    var k = 2;
    for (var n = 0; n < nl; n++) {
      out.add(k);
      k += 12;
      k += data[k].toInt() + 1; // polilínea
      k += data[k].toInt() * 5 + 1; // anclas
    }
    final ns = data[k++].toInt();
    for (var n = 0; n < ns; n++) {
      out.add(k);
      k += 8;
    }
    return Int32List.fromList(out);
  }

  Landmark _readLandmark(int id) {
    final data = _data;
    var k = _offsets[id];
    double next() => data[k++];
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
    return Landmark(
      kind: kind, x: x, y: y, z: z, radius: r, topHeight: top,
      continentId: cont, a: a, b: b, c: c, d: d, path: path,
      parent: parent, anchors: anchors,
    )..id = id;
  }

  Site _readSite(int id) {
    final data = _data;
    var k = _offsets[_landmarkCount + id];
    double next() => data[k++];
    return Site(
      kind: SiteKind.values[next().toInt()], x: next(), y: next(),
      z: next(), radius: next(), flatness: next(), height: next(),
      landmarkId: next().toInt(),
    )..id = id;
  }

  /// Lo inverso de [encode] (null si la versión no coincide).
  static WorldAtlas? decode(
      Float64List data, int seed, double radius, Continents continents) {
    if (data.length < 2 || data[0].toInt() != version) return null;
    return WorldAtlas._decoded(seed, radius, continents, data);
  }
}

/// Los objetos de un atlas armados en un isolate (no viajan con él).
class _Live {
  _Live(int landmarks, int sites)
    : landmarks = List<Landmark?>.filled(landmarks, null),
      sites = List<Site?>.filled(sites, null);

  final List<Landmark?> landmarks;
  final List<Site?> sites;
  SpatialHash? all, site;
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
