import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import 'terrain_cost_map.dart';

/// Una ruta de colosal: puntos (direcciones unitarias) y el largo
/// acumulado hasta cada uno, en u (`colosales.md` §3).
class ColossusRoute {
  ColossusRoute(this.points, this.planetRadius, {this.sightingDistance = 0})
    : lengths = Float64List(points.length) {
    for (var k = 1; k < points.length; k++) {
      final d = points[k - 1].dot(points[k]).clamp(-1.0, 1.0);
      lengths[k] = lengths[k - 1] + math.acos(d) * planetRadius;
    }
  }

  final List<Vector3> points;
  final Float64List lengths;
  final double planetRadius;

  /// Largo del camino hasta el punto de paso a la vista (solo en las rutas
  /// de [ColossusPathfinder.firstSighting] y `approach`; si no, 0).
  final double sightingDistance;

  double get length => lengths.isEmpty ? 0 : lengths.last;

  /// El punto (dirección unitaria) a [distance] u del inicio.
  Vector3 at(double distance) {
    if (points.length == 1 || distance <= 0) return points.first.clone();
    if (distance >= length) return points.last.clone();
    var lo = 0, hi = lengths.length - 1;
    while (hi - lo > 1) {
      final mid = (lo + hi) >> 1;
      if (lengths[mid] <= distance) {
        lo = mid;
      } else {
        hi = mid;
      }
    }
    final span = lengths[hi] - lengths[lo];
    final t = span <= 0 ? 0.0 : (distance - lengths[lo]) / span;
    return (points[lo] * (1 - t) + points[hi] * t)..normalize();
  }
}

/// Busca caminos baratos sobre un [TerrainCostMap] (`colosales.md` §3–4).
class ColossusPathfinder {
  ColossusPathfinder(this.map, {this.seed = 0});

  final TerrainCostMap map;

  /// Para desempatar candidatos igual en cualquier máquina.
  final int seed;

  /// Celdas bloqueadas por zonas extra (las bases del jugador).
  Set<int> blockedBy(Iterable<ProtectedZone> zones) => {
    for (final z in zones) ...map.cellsWithin(z),
  };

  /// A* de [from] a [to] (direcciones). Null si no hay camino.
  ColossusRoute? findPath(
    Vector3 from,
    Vector3 to,
    ColossusGait gait, {
    Iterable<ProtectedZone> extraZones = const [],
    bool smooth = true,
  }) {
    final blocked = blockedBy(extraZones);
    final a = map.cellOf(from.x, from.y, from.z);
    final b = map.cellOf(to.x, to.y, to.z);
    final cells = _astar(a, b, gait, blocked);
    if (cells == null) return null;
    return _route(cells, gait, blocked, smooth);
  }

  /// A* de [from] hasta la primera celda que se puede pisar a ≤ [slack] u
  /// de [to] (la más barata de alcanzar: un bolsón de agua encerrado
  /// cerca del destino no la engaña). Null si no llega.
  ColossusRoute? findPathNear(
    Vector3 from,
    Vector3 to,
    ColossusGait gait,
    double slack,
  ) {
    final t = to.normalized();
    final a = map.cellOf(from.x, from.y, from.z);
    final cells = _astar(
      a,
      map.cellOf(t.x, t.y, t.z),
      gait,
      const {},
      goal: (c) => map.distanceTo(c, t.x, t.y, t.z) <= slack,
      slack: slack,
    );
    if (cells == null) return null;
    return _route(cells, gait, const {}, true);
  }

  /// La ruta que pasa a la vista de [viewer] (dirección) en los primeros
  /// 10–20 min a [speed] u/s (§4). Null si no hay dónde.
  ColossusRoute? firstSighting(
    Vector3 viewer,
    ColossusGait gait, {
    double speed = 3,
    Iterable<ProtectedZone> extraZones = const [],
  }) {
    final blocked = blockedBy(extraZones);
    final v = viewer.normalized();
    for (final w in _sightPoints(v, gait, blocked).take(6)) {
      final tree = _dijkstra(w, gait, blocked, v, 8000);
      // Aparición: el camino hasta W mide 10–20 min (lo más cerca de 15)
      // y empieza a ≥ 4 km del espectador.
      var spawn = -1;
      var best = double.infinity;
      for (final e in tree.length.entries) {
        if (e.value < speed * 600 || e.value > speed * 1200) continue;
        if (map.distanceTo(e.key, v.x, v.y, v.z) < 4000) continue;
        final score = (e.value - speed * 900).abs() + _jitter(e.key) * 50;
        if (score < best) {
          best = score;
          spawn = e.key;
        }
      }
      if (spawn < 0) continue;
      // Salida: a 5–7 km del espectador, lo más lejos de la aparición.
      var exit = -1;
      var far = -1.0;
      for (final c in tree.length.keys) {
        final dv = map.distanceTo(c, v.x, v.y, v.z);
        if (dv < 5000 || dv > 7000) continue;
        final d = map.distance(c, spawn);
        if (d > far) {
          far = d;
          exit = c;
        }
      }
      final toW = tree.pathTo(spawn).reversed.toList(); // S … W
      final out = exit < 0 ? <int>[w] : tree.pathTo(exit); // W … X
      final first = _route(toW, gait, blocked, true);
      final second = _route(out, gait, blocked, true);
      return ColossusRoute(
        [...first.points, ...second.points.skip(1)],
        map.planetRadius,
        sightingDistance: first.length,
      );
    }
    return null;
  }

  /// Si el jugador viajó: ruta desde [from] (el colosal) hasta un punto a
  /// 1–3 km de [viewer] (§4). Null si no llega.
  ColossusRoute? approach(
    Vector3 from,
    Vector3 viewer,
    ColossusGait gait, {
    Iterable<ProtectedZone> extraZones = const [],
  }) {
    final blocked = blockedBy(extraZones);
    final v = viewer.normalized();
    final a = map.cellOf(from.x, from.y, from.z);
    for (final w in _sightPoints(v, gait, blocked).take(6)) {
      final cells = _astar(a, w, gait, blocked);
      if (cells == null) continue;
      final r = _route(cells, gait, blocked, true);
      return ColossusRoute(
        r.points,
        map.planetRadius,
        sightingDistance: r.length,
      );
    }
    return null;
  }

  // ---------------------------------------------------------------------

  /// Celdas a 1–3 km de [v] donde se puede estar, las mejores primero
  /// (cerca de 2 km y de un corredor).
  List<int> _sightPoints(Vector3 v, ColossusGait gait, Set<int> blocked) {
    final center = map.cellOf(v.x, v.y, v.z);
    final out = <(double, int)>[];
    final seen = {center};
    final queue = [center];
    final corridor = <int>{for (final c in map.corridors.values) ...c.cells};
    for (var k = 0; k < queue.length; k++) {
      final c = queue[k];
      for (var m = 0; m < 8; m++) {
        final o = map.neighbors[c * 8 + m];
        if (o < 0 || !seen.add(o)) continue;
        final d = map.distanceTo(o, v.x, v.y, v.z);
        if (d > 3000 + map.cellSize) continue;
        queue.add(o);
        if (d < 1000 || d > 3000) continue;
        if (!map.standable(o, gait, blocked)) continue;
        final score =
            (d - 2000).abs() / 1000 +
            (corridor.contains(o) ? 0 : 0.5) +
            _jitter(o) * 0.2;
        out.add((score, o));
      }
    }
    out.sort((x, y) => x.$1.compareTo(y.$1));
    return [for (final e in out) e.$2];
  }

  double _jitter(int c) {
    var h = (c * 0x9E3779B1 + seed * 0x85EBCA6B) & 0xffffffff;
    h ^= h >> 15;
    h = (h * 0x2C1B3C6D) & 0xffffffff;
    h ^= h >> 12;
    return h / 0xffffffff;
  }

  List<int>? _astar(
    int a,
    int b,
    ColossusGait gait,
    Set<int> blocked, {
    bool Function(int c)? goal,
    double slack = 0,
  }) {
    if (!map.standable(a, gait, blocked)) return null;
    if (goal == null && !map.standable(b, gait, blocked)) return null;
    final done = goal ?? (int c) => c == b;
    final bx = map.dirs[b * 3],
        by = map.dirs[b * 3 + 1],
        bz = map.dirs[b * 3 + 2];
    final g = <int, double>{a: 0};
    final parent = <int, int>{};
    double guess(int c) => math.max(0, map.distanceTo(c, bx, by, bz) - slack);
    final heap = _Heap()..push(guess(a), a);
    final closed = <int>{};
    while (heap.isNotEmpty) {
      final c = heap.pop();
      if (done(c)) {
        final path = [c];
        var k = c;
        while (k != a) {
          k = parent[k]!;
          path.add(k);
        }
        return path.reversed.toList();
      }
      if (!closed.add(c)) continue;
      final gc = g[c]!;
      for (var m = 0; m < 8; m++) {
        final o = map.neighbors[c * 8 + m];
        if (o < 0 || closed.contains(o)) continue;
        final step = map.stepCost(c, o, gait, blocked);
        if (step == double.infinity) continue;
        final ng = gc + step;
        if (ng < (g[o] ?? double.infinity)) {
          g[o] = ng;
          parent[o] = c;
          heap.push(ng + guess(o), o);
        }
      }
    }
    return null;
  }

  /// Dijkstra desde [a] hasta [range] u de [v]. Guarda el largo (u) del
  /// camino más barato a cada celda.
  _Tree _dijkstra(
    int a,
    ColossusGait gait,
    Set<int> blocked,
    Vector3 v,
    double range,
  ) {
    final cost = <int, double>{a: 0};
    final length = <int, double>{a: 0};
    final parent = <int, int>{};
    final heap = _Heap()..push(0, a);
    final closed = <int>{};
    while (heap.isNotEmpty) {
      final c = heap.pop();
      if (!closed.add(c)) continue;
      for (var m = 0; m < 8; m++) {
        final o = map.neighbors[c * 8 + m];
        if (o < 0 || closed.contains(o)) continue;
        if (map.distanceTo(o, v.x, v.y, v.z) > range) continue;
        final step = map.stepCost(c, o, gait, blocked);
        if (step == double.infinity) continue;
        final nc = cost[c]! + step;
        if (nc < (cost[o] ?? double.infinity)) {
          cost[o] = nc;
          length[o] = length[c]! + map.distance(c, o);
          parent[o] = c;
          heap.push(nc, o);
        }
      }
    }
    return _Tree(a, length, parent);
  }

  /// Ruta por los centros de [cells], alisada si [smooth] (§3).
  ColossusRoute _route(
    List<int> cells,
    ColossusGait gait,
    Set<int> blocked,
    bool smooth,
  ) {
    final keep = <int>[cells.first];
    if (smooth) {
      var i = 0;
      while (i < cells.length - 1) {
        var j = math.min(i + 24, cells.length - 1);
        while (j > i + 1 && !_clear(cells[i], cells[j], gait, blocked)) {
          j--;
        }
        keep.add(cells[j]);
        i = j;
      }
    } else {
      keep.addAll(cells.skip(1));
    }
    return ColossusRoute([
      for (final c in keep) map.direction(c),
    ], map.planetRadius);
  }

  /// Si el tramo directo de [a] a [b] se puede caminar: muestreado cada
  /// octavo de celda (y a 0,15 celda de cada lado), sin celdas prohibidas
  /// ni pendientes de más.
  bool _clear(int a, int b, ColossusGait gait, Set<int> blocked) {
    final pa = map.direction(a), pb = map.direction(b);
    final steps = (map.distance(a, b) / (map.cellSize * 0.125)).ceil();
    // Mira también a 0,15 celda de cada lado: una celda que el tramo
    // apenas roza en la esquina no se escapa entre dos muestras.
    final side = pa.cross(pb);
    if (side.length2 > 0) {
      side.normalize();
      side.scale(map.cellSize * 0.15 / map.planetRadius);
    }
    var prev = a;
    for (var k = 1; k <= steps; k++) {
      final t = k / steps;
      final p = (pa * (1 - t) + pb * t)..normalize();
      for (final q in [p + side, p - side]) {
        if (!map.standable(map.cellOf(q.x, q.y, q.z), gait, blocked)) {
          return false;
        }
      }
      final c = map.cellOf(p.x, p.y, p.z);
      if (c == prev) continue;
      if (!map.standable(c, gait, blocked)) return false;
      if (!map.slopeOk(prev, c, gait)) return false;
      prev = c;
    }
    return true;
  }
}

class _Tree {
  _Tree(this.root, this.length, this.parent);
  final int root;
  final Map<int, double> length;
  final Map<int, int> parent;

  /// De la raíz a [c].
  List<int> pathTo(int c) {
    final out = [c];
    var k = c;
    while (k != root) {
      k = parent[k]!;
      out.add(k);
    }
    return out.reversed.toList();
  }
}

/// Montículo mínimo de (prioridad, celda).
class _Heap {
  final _p = <double>[];
  final _c = <int>[];

  bool get isNotEmpty => _p.isNotEmpty;

  void push(double p, int c) {
    _p.add(p);
    _c.add(c);
    var i = _p.length - 1;
    while (i > 0) {
      final up = (i - 1) >> 1;
      if (_p[up] <= _p[i]) break;
      _swap(i, up);
      i = up;
    }
  }

  int pop() {
    final top = _c[0];
    final lastP = _p.removeLast(), lastC = _c.removeLast();
    if (_p.isNotEmpty) {
      _p[0] = lastP;
      _c[0] = lastC;
      var i = 0;
      while (true) {
        final l = 2 * i + 1, r = l + 1;
        var m = i;
        if (l < _p.length && _p[l] < _p[m]) m = l;
        if (r < _p.length && _p[r] < _p[m]) m = r;
        if (m == i) break;
        _swap(i, m);
        i = m;
      }
    }
    return top;
  }

  void _swap(int a, int b) {
    final tp = _p[a];
    _p[a] = _p[b];
    _p[b] = tp;
    final tc = _c[a];
    _c[a] = _c[b];
    _c[b] = tc;
  }
}
