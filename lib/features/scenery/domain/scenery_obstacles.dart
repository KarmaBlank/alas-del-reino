import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import 'rock_hull.dart';

/// Formas sólidas de rocas y árboles (`scenery.md` §6), para que el viajero
/// choque con ellas. Cada una es una **cápsula** a lo largo de su "arriba"
/// (segmento de media longitud [halfLength] y radio [radius]) achatada en
/// ese eje por [squash] (< 1: elipsoide).
///
/// Las piedras usan el mismo registro con [squash] negativo: son su
/// poliedro exacto (`RockHull`, `scenery_v2.md` §20.6).
///
/// Se guardan empaquetadas en un `Float32List` de [stride] números por
/// forma, para cruzar del isolate que arma la escenografía sin copias.
class Obstacle {
  const Obstacle(this.center, this.up, this.radius,
      {this.halfLength = 0, this.squash = 1});

  final Vector3 center, up;
  final double radius, halfLength, squash;

  static const stride = 9;

  /// Una piedra de la [variant] (sus planos en `SceneryObstacles.rockHulls`)
  /// con el suelo en [ground], su "arriba" [up], [width] de ancho y girada
  /// [yaw] (como `addRock`).
  factory Obstacle.rock(Vector3 ground, Vector3 up, double width, int variant,
          double yaw) =>
      Obstacle(ground, up, width,
          halfLength: width * RockHull.reachBeyondWidth,
          squash: RockHull.tag(variant, yaw));

  bool get isRock => RockHull.isRock(squash);

  void writeTo(List<double> out) => out.addAll([
    center.x, center.y, center.z, up.x, up.y, up.z, radius, halfLength,
    squash,
  ]);

  /// Cuánto hay que mover una esfera de radio [r] en [p] para que quede
  /// fuera de la forma, o null si no la toca ([hulls]: los planos de las
  /// piedras).
  Vector3? push(Vector3 p, double r,
          [List<Float32List> hulls = const []]) =>
      _push(p, r, center.x, center.y, center.z, up.x, up.y, up.z, radius,
          halfLength, squash, hulls);
}

Vector3? _push(Vector3 p, double r, double cx, double cy, double cz,
    double ux, double uy, double uz, double radius, double half,
    double squash, List<Float32List> hulls, [Float32List? cuts]) {
  if (squash < 0) {
    // Partida: ya no hay piedra (los pedazos no chocan).
    if (cuts != null && cuts.isEmpty) return null;
    return RockHull.push(
        p, r, cx, cy, cz, ux, uy, uz, radius, squash, hulls, cuts);
  }
  final dx = p.x - cx, dy = p.y - cy, dz = p.z - cz;
  final along = dx * ux + dy * uy + dz * uz;
  // Rápido: fuera de la esfera que envuelve la forma.
  final reach = radius + half + r;
  if (dx * dx + dy * dy + dz * dz > reach * reach) return null;
  final lx = dx - ux * along, ly = dy - uy * along, lz = dz - uz * along;
  // En el espacio "des-achatado" la forma es una cápsula normal.
  final a = along / squash;
  final t = a.clamp(-half, half);
  final qa = a - t;
  final len2 = lx * lx + ly * ly + lz * lz + qa * qa;
  final need = radius + r;
  if (len2 >= need * need) return null;
  final len = math.sqrt(len2);
  if (len < 1e-6) return Vector3(ux, uy, uz) * need;
  final k = (need - len) / len;
  // Lo lateral sale tal cual; lo que va por el eje vuelve a achatarse.
  final pa = qa * k * squash;
  return Vector3(lx * k + ux * pa, ly * k + uy * pa, lz * k + uz * pa);
}

/// Las formas de un parche por casillas (`rendimiento.md` §10.13): cada
/// casilla del plano del parche guarda, en orden, las que pueden tocar una
/// esfera de hasta [maxProbe] u ahí. Preguntar mira una casilla, no las
/// cientos de formas de un bosque; el resultado es el mismo.
class _ObstacleGrid {
  factory _ObstacleGrid(Float32List f, Vector3 center) {
    final up = center.length2 < 1e-9 ? Vector3(0, 1, 0) : center.normalized();
    final a = (up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0))
        .cross(up)
      ..normalize();
    final b = up.cross(a);
    final n = f.length ~/ Obstacle.stride;
    // La huella de cada forma: nunca más chica que lo que toca.
    final box = Float64List(n * 4);
    var u0 = double.infinity, v0 = double.infinity;
    var u1 = -double.infinity, v1 = -double.infinity;
    for (var k = 0; k < n; k++) {
      final i = k * Obstacle.stride;
      final side = f[i + 6] + maxProbe, ball = side + f[i + 7];
      final squash = f[i + 8];
      final along = squash < 0 ? ball : math.min(ball, ball * squash);
      double half(Vector3 e) {
        if (squash < 0) return ball + _slack;
        final lean =
            (f[i + 3] * e.x + f[i + 4] * e.y + f[i + 5] * e.z).abs();
        return math.min(ball, side + lean * along) + _slack;
      }

      final u = f[i] * a.x + f[i + 1] * a.y + f[i + 2] * a.z;
      final v = f[i] * b.x + f[i + 1] * b.y + f[i + 2] * b.z;
      final hu = half(a), hv = half(b);
      box
        ..[k * 4] = u - hu
        ..[k * 4 + 1] = u + hu
        ..[k * 4 + 2] = v - hv
        ..[k * 4 + 3] = v + hv;
      u0 = math.min(u0, u - hu);
      u1 = math.max(u1, u + hu);
      v0 = math.min(v0, v - hv);
      v1 = math.max(v1, v + hv);
    }
    final cols = ((u1 - u0) / cell).floor() + 1;
    final rows = ((v1 - v0) / cell).floor() + 1;
    final start = Int32List(cols * rows + 1);
    void each(void Function(int cell, int k) put) {
      for (var k = 0; k < n; k++) {
        final i0 = ((box[k * 4] - u0) / cell).floor();
        final i1 = ((box[k * 4 + 1] - u0) / cell).floor();
        final j0 = ((box[k * 4 + 2] - v0) / cell).floor();
        final j1 = ((box[k * 4 + 3] - v0) / cell).floor();
        for (var j = j0; j <= j1; j++) {
          for (var i = i0; i <= i1; i++) {
            put(j * cols + i, k);
          }
        }
      }
    }

    each((c, _) => start[c + 1]++);
    for (var c = 0; c < cols * rows; c++) {
      start[c + 1] += start[c];
    }
    final at = Int32List.fromList(start);
    final items = Int32List(start.last);
    each((c, k) => items[at[c]++] = k * Obstacle.stride);
    return _ObstacleGrid._(a, b, u0, v0, cols, rows, start, items);
  }

  _ObstacleGrid._(this._a, this._b, this._u0, this._v0, this._cols, this._rows,
      this.start, this.items);

  static const cell = 2.0, maxProbe = 1.3, _slack = 0.01;

  final Vector3 _a, _b;
  final double _u0, _v0;
  final int _cols, _rows;

  /// Dónde empieza cada casilla en [items] (el lugar de la forma en los
  /// datos del parche, de menor a mayor).
  final Int32List start, items;

  /// La casilla de [p], o -1 si ahí no hay nada.
  int cellOf(Vector3 p) {
    final i = ((p.x * _a.x + p.y * _a.y + p.z * _a.z - _u0) / cell).floor();
    final j = ((p.x * _b.x + p.y * _b.y + p.z * _b.z - _v0) / cell).floor();
    return i < 0 || j < 0 || i >= _cols || j >= _rows ? -1 : j * _cols + i;
  }
}

class _Patch {
  _Patch(this.center, this.reach, this.data, this.ids);
  final Vector3 center;
  final double reach;
  final Float32List data;
  final Int64List? ids;

  /// Se arma la primera vez que algo pregunta cerca: la mayoría de los
  /// parches cargados nunca se tocan.
  late final _ObstacleGrid grid = _ObstacleGrid(data, center);
}

/// Todas las formas sólidas cargadas, por parche. La escenografía agrega
/// las de los parches cercanos y las quita cuando los olvida.
class SceneryObstacles {
  final Map<Object, _Patch> _patches = {};

  /// Para comparar con la cuenta entera (pruebas).
  bool useGrid = true;

  /// Las piedras picadas (`recursos.md` §5.12), por id: los planos de los
  /// cortes del pico (se suman a los de su variante; el choque sigue a lo
  /// que queda) o vacío si se partió (no choca más). Lo pone la vista de
  /// las piedras picadas con la misma forma que dibuja, que sale del
  /// estado compartido (coop) y guardado: al cargar, igual.
  final Map<int, Float32List> rockCuts = {};

  Float32List? _cutsOf(Int64List? ids, Float32List f, int i) {
    if (rockCuts.isEmpty || ids == null || f[i + 8] >= 0) return null;
    final k = i ~/ Obstacle.stride;
    return k < ids.length ? rockCuts[ids[k]] : null;
  }

  int get patchCount => _patches.length;

  /// Los planos de cada variante de piedra (nx, ny, nz, d; ancho 1), y sus
  /// caras para dibujarlas con `--choques`. Los pone la escenografía al
  /// armar las variantes de este mundo; sin ellos las piedras no chocan.
  List<Float32List> rockHulls = const [];
  List<List<List<Vector3>>> rockFaces = const [];

  /// Guarda las formas de un parche (una esfera que las envuelve a todas
  /// se calcula aquí, para descartar parches lejanos rápido).
  ///
  /// [ids]: el id de cada forma (para los cortes de [rockCuts]).
  void put(Object key, Float32List data, [Int64List? ids]) {
    if (data.length < Obstacle.stride) {
      _patches.remove(key);
      return;
    }
    final center = Vector3.zero();
    final n = data.length ~/ Obstacle.stride;
    for (var i = 0; i < data.length; i += Obstacle.stride) {
      center.add(Vector3(data[i], data[i + 1], data[i + 2]));
    }
    center.scale(1 / n);
    var reach = 0.0;
    for (var i = 0; i < data.length; i += Obstacle.stride) {
      final d = center.distanceTo(Vector3(data[i], data[i + 1], data[i + 2])) +
          data[i + 6] + data[i + 7];
      reach = math.max(reach, d);
    }
    _patches[key] = _Patch(center, reach, data, ids);
  }

  void remove(Object key) => _patches.remove(key);
  void clear() => _patches.clear();

  /// Cada forma a ≤ [r] u de [p] (para dibujarlas con `--choques`).
  void forEachNear(Vector3 p, double r, void Function(Obstacle o) f) {
    for (final patch in _patches.values) {
      final d = patch.reach + r;
      if (patch.center.distanceToSquared(p) > d * d) continue;
      final a = patch.data;
      for (var i = 0; i + Obstacle.stride <= a.length; i += Obstacle.stride) {
        final c = Vector3(a[i], a[i + 1], a[i + 2]);
        if (c.distanceTo(p) > r + a[i + 6] + a[i + 7]) continue;
        f(Obstacle(c, Vector3(a[i + 3], a[i + 4], a[i + 5]), a[i + 6],
            halfLength: a[i + 7], squash: a[i + 8]));
      }
    }
  }

  /// Empuje total para sacar una esfera de radio [r] en [p] de todo lo que
  /// toca (null si no toca nada). Se aplica dos veces por si al salir de
  /// una forma entra en otra (dos troncos juntos).
  Vector3? push(Vector3 p, double r) {
    Vector3? total;
    var at = p;
    for (var pass = 0; pass < 2; pass++) {
      Vector3? step;
      for (final patch in _patches.values) {
        final d = patch.reach + r;
        if (patch.center.distanceToSquared(at) > d * d) continue;
        final f = patch.data;
        if (useGrid && r <= _ObstacleGrid.maxProbe) {
          final g = patch.grid;
          var c = g.cellOf(at);
          if (c < 0) continue;
          var k = g.start[c], end = g.start[c + 1];
          while (k < end) {
            final i = g.items[k++];
            final s = _push(at, r, f[i], f[i + 1], f[i + 2], f[i + 3], f[i + 4],
                f[i + 5], f[i + 6], f[i + 7], f[i + 8], rockHulls,
                _cutsOf(patch.ids, f, i));
            if (s == null) continue;
            at = at + s;
            step = (step ?? Vector3.zero())..add(s);
            // Se movió: sigue desde la forma que viene, en su casilla nueva.
            c = g.cellOf(at);
            if (c < 0) break;
            k = g.start[c];
            end = g.start[c + 1];
            while (k < end && g.items[k] <= i) {
              k++;
            }
          }
          continue;
        }
        for (var i = 0; i + Obstacle.stride <= f.length; i += Obstacle.stride) {
          final s = _push(at, r, f[i], f[i + 1], f[i + 2], f[i + 3], f[i + 4],
              f[i + 5], f[i + 6], f[i + 7], f[i + 8], rockHulls,
              _cutsOf(patch.ids, f, i));
          if (s == null) continue;
          at = at + s;
          step = (step ?? Vector3.zero())..add(s);
        }
      }
      if (step == null) break;
      total = (total ?? Vector3.zero())..add(step);
    }
    return total;
  }

  /// Lo primero que toca una esfera de radio [r] que va de [a] a [b] (la
  /// flecha, `combate.md` §18.30): en qué fracción del tramo (0–1), la
  /// clave del parche y si es piedra. Se prueba cada [probe] u, solo con
  /// las formas que pasan cerca del tramo. null si no toca nada.
  ({double t, Object key, bool rock})? firstAlong(Vector3 a, Vector3 b,
      double r, {double probe = 0.05}) {
    final seg = b - a;
    final len = seg.length;
    final mid = (a + b)..scale(0.5);
    ({double t, Object key, bool rock})? best;
    final p = Vector3.zero();
    for (final e in _patches.entries) {
      final patch = e.value;
      final d = patch.reach + r + len / 2;
      if (patch.center.distanceToSquared(mid) > d * d) continue;
      final f = patch.data;
      for (var i = 0; i + Obstacle.stride <= f.length; i += Obstacle.stride) {
        // Rápido: el tramo contra la esfera que envuelve la forma.
        final reach = f[i + 6] + f[i + 7] + r;
        final cx = f[i] - a.x, cy = f[i + 1] - a.y, cz = f[i + 2] - a.z;
        final k = len < 1e-9
            ? 0.0
            : ((cx * seg.x + cy * seg.y + cz * seg.z) / (len * len))
                .clamp(0.0, 1.0);
        final qx = cx - seg.x * k, qy = cy - seg.y * k, qz = cz - seg.z * k;
        if (qx * qx + qy * qy + qz * qz > reach * reach) continue;
        final steps = math.max(1, (len / probe).ceil());
        final limit = best == null ? steps : (best.t * steps).floor();
        for (var s = 0; s <= limit; s++) {
          final t = s / steps;
          p
            ..setFrom(seg)
            ..scale(t)
            ..add(a);
          final hit = _push(p, r, f[i], f[i + 1], f[i + 2], f[i + 3],
              f[i + 4], f[i + 5], f[i + 6], f[i + 7], f[i + 8], rockHulls,
              _cutsOf(patch.ids, f, i));
          if (hit == null) continue;
          best = (t: t, key: e.key, rock: RockHull.isRock(f[i + 8]));
          break;
        }
      }
    }
    return best;
  }

  /// La primera forma que toca la esfera de radio [r] en [p]: su clave y
  /// si es piedra (el fuego busca árboles, `fuego.md` §2). null si nada.
  ({Object key, bool rock})? touching(Vector3 p, double r) {
    for (final e in _patches.entries) {
      final patch = e.value;
      final d = patch.reach + r;
      if (patch.center.distanceToSquared(p) > d * d) continue;
      final f = patch.data;
      for (var i = 0; i + Obstacle.stride <= f.length; i += Obstacle.stride) {
        final hit = _push(p, r, f[i], f[i + 1], f[i + 2], f[i + 3], f[i + 4],
            f[i + 5], f[i + 6], f[i + 7], f[i + 8], rockHulls,
            _cutsOf(patch.ids, f, i));
        if (hit != null) return (key: e.key, rock: RockHull.isRock(f[i + 8]));
      }
    }
    return null;
  }
}
