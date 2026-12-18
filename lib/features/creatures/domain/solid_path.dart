import 'dart:collection';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Si una criatura de pie en el punto del suelo [ground] toca algo
/// sólido (lo decide quien pregunta, con el ancho y el alto de su
/// cuerpo).
typedef GroundBlocked = bool Function(Vector3 ground);

/// El suelo bajo un punto (lo da el mundo).
typedef GroundUnder = Vector3 Function(Vector3 p);

/// El camino de la compañera alrededor de la obra (`criaturas.md`
/// §7.2.3). Dart puro.
///
/// Si algo sólido corta la línea de ella a su meta, arma un camino con A*
/// en una grilla local del plano del suelo y va al punto más lejano del
/// camino que ve derecho. Sin camino, se frena.
class SolidRoute {
  /// Cada cuánto mira si la línea a la meta está libre (s).
  static const checkEvery = 0.25;

  /// Cada cuánto rehace el camino mientras siga tapado (s), y cuánto
  /// tiene que moverse la meta para rehacerlo antes (u).
  static const replanEvery = 1.0, goalMoved = 1.5;

  /// Lo más que explora el A* (celdas).
  static const maxNodes = 1500;

  /// Cuánto más allá de la meta y de ella puede ir el camino (u).
  static const margin = 6.0;

  /// Qué parte de su medio ancho prueba el camino: el cuerpo se resbala
  /// un poco por los bordes (§4.7.5). Menos deja pasar el camino por
  /// rendijas donde el cuerpo no entra.
  static const widthShare = 0.85;

  double _check = 0, _age = double.infinity;
  bool _clear = true;
  List<Vector3>? _path;
  final Vector3 _goalAt = Vector3.zero();

  /// Si la última vez no encontró camino (la meta encerrada).
  bool get noPath => !_clear && _path == null;

  /// Si va siguiendo un camino (la línea derecha estaba tapada).
  bool get detouring => !_clear && _path != null;

  /// El camino de ahora (para las pruebas y el dibujo de depuración).
  List<Vector3>? get path => _path;

  void reset() {
    _check = 0;
    _age = double.infinity;
    _clear = true;
    _path = null;
  }

  /// Hacia dónde ir (tangente, unitaria) desde [from] a [goal], o null si
  /// no hay camino (se frena). [cell]: el lado de la celda de la grilla
  /// (u). [blocked] y [ground] los da el mundo.
  Vector3? steer(
    double dt, {
    required Vector3 from,
    required Vector3 goal,
    required Vector3 up,
    required double cell,
    required GroundBlocked blocked,
    required GroundUnder ground,
  }) {
    _check -= dt;
    _age += dt;
    if (_check <= 0) {
      _check = checkEvery;
      _clear = lineClear(from, goal, cell, blocked, ground);
      if (_clear) _path = null;
    }
    if (!_clear &&
        (_age >= replanEvery ||
            _goalAt.distanceTo(goal) > goalMoved ||
            (_path != null && _path!.isEmpty))) {
      _age = 0;
      _goalAt.setFrom(goal);
      _path = plan(
        from: from,
        goal: goal,
        up: up,
        cell: cell,
        blocked: blocked,
        ground: ground,
      );
    }
    Vector3 flat(Vector3 v) {
      final t = v - up * v.dot(up);
      return t.length2 < 1e-12 ? Vector3.zero() : t.normalized();
    }

    if (_clear) return flat(goal - from);
    final p = _path;
    if (p == null) return null;
    // Lo ya pasado se descarta; va al más lejano que ve derecho (de los
    // próximos 6).
    while (p.length > 1 && _flatDist(p.first, from, up) < cell * 0.75) {
      p.removeAt(0);
    }
    if (p.isEmpty) return flat(goal - from);
    var target = p.first;
    for (var k = math.min(p.length, 6) - 1; k > 0; k--) {
      if (lineClear(from, p[k], cell, blocked, ground)) {
        target = p[k];
        break;
      }
    }
    return flat(target - from);
  }

  static double _flatDist(Vector3 a, Vector3 b, Vector3 up) {
    final d = a - b;
    d.sub(up * d.dot(up));
    return d.length;
  }

  /// Si de [a] a [b] no hay nada sólido: muestras cada media celda, en el
  /// suelo (sin la punta de salida, que puede estar rozando una pared).
  static bool lineClear(
    Vector3 a,
    Vector3 b,
    double cell,
    GroundBlocked blocked,
    GroundUnder ground,
  ) {
    final d = b - a;
    final len = d.length;
    final n = (len / (cell * 0.5)).ceil();
    for (var i = 1; i <= n; i++) {
      final p = a + d * (i / n);
      if (blocked(ground(p))) return false;
    }
    return true;
  }

  /// Un camino de [from] a [goal] con A* en celdas de [cell] u del plano
  /// del suelo en [from] (8 vecinos). Los puntos van en el suelo; el
  /// último es la meta. null si no hay (la meta encerrada) o si explora
  /// más de [maxNodes]. La celda de salida cuenta como libre (puede estar
  /// rozando una pared) y llegar a ≤ 1,5 celdas de la meta es llegar.
  static List<Vector3>? plan({
    required Vector3 from,
    required Vector3 goal,
    required Vector3 up,
    required double cell,
    required GroundBlocked blocked,
    required GroundUnder ground,
  }) {
    final u = up.normalized();
    var east = u.cross(Vector3(0, 0, 1));
    if (east.length2 < 1e-6) east = u.cross(Vector3(1, 0, 0));
    east.normalize();
    final north = east.cross(u)..normalize();
    final g = goal - from;
    final gx = g.dot(east) / cell, gz = g.dot(north) / cell;
    final reach = math.sqrt(gx * gx + gz * gz) + margin / cell;

    int key(int i, int j) => (i + 4096) * 8192 + (j + 4096);
    final pointOf = <int, Vector3>{};
    final freeOf = <int, bool>{};
    Vector3 at(int i, int j) => pointOf.putIfAbsent(
      key(i, j),
      () => ground(from + east * (i * cell) + north * (j * cell)),
    );
    // Tapada en su centro, prueba corrida ⅓ de celda a cada lado: un
    // hueco más angosto que la celda (una puerta) casi nunca cae justo en
    // la grilla. El punto libre queda como el de la celda.
    const nudge = [(1.0, 0.0), (-1.0, 0.0), (0.0, 1.0), (0.0, -1.0)];
    bool free(int i, int j) {
      if (i == 0 && j == 0) return true;
      return freeOf.putIfAbsent(key(i, j), () {
        if (!blocked(at(i, j))) return true;
        for (final (a, b) in nudge) {
          final p = ground(
            from + east * ((i + a / 3) * cell) + north * ((j + b / 3) * cell),
          );
          if (!blocked(p)) {
            pointOf[key(i, j)] = p;
            return true;
          }
        }
        return false;
      });
    }

    double h(int i, int j) {
      final dx = (i - gx).abs(), dz = (j - gz).abs();
      return math.max(dx, dz) + (math.sqrt2 - 1) * math.min(dx, dz);
    }

    final cost = <int, double>{key(0, 0): 0};
    final cameFrom = <int, int>{};
    final open = SplayTreeMap<(double, int), (int, int)>(
      (a, b) => a.$1 != b.$1 ? a.$1.compareTo(b.$1) : a.$2.compareTo(b.$2),
    );
    var seq = 0;
    open[(h(0, 0), seq++)] = (0, 0);
    var explored = 0;
    while (open.isNotEmpty) {
      final first = open.firstKey()!;
      final (i, j) = open.remove(first)!;
      final k = key(i, j);
      final c = cost[k]!;
      // Una entrada vieja (ya se llegó más barato).
      if (first.$1 > c + h(i, j) + 1e-9) continue;
      if (h(i, j) <= 1.5) {
        final out = <Vector3>[];
        var at0 = k;
        while (at0 != key(0, 0)) {
          out.add(pointOf[at0]!);
          at0 = cameFrom[at0]!;
        }
        return out.reversed.toList()..add(goal.clone());
      }
      if (++explored > maxNodes) return null;
      for (var di = -1; di <= 1; di++) {
        for (var dj = -1; dj <= 1; dj++) {
          if (di == 0 && dj == 0) continue;
          final ni = i + di, nj = j + dj;
          if (math.sqrt(ni * ni + nj * nj) > reach) continue;
          if (!free(ni, nj)) continue;
          // En diagonal, sin cortar la esquina de una pared.
          if (di != 0 && dj != 0 && (!free(i + di, j) || !free(i, j + dj))) {
            continue;
          }
          final nk = key(ni, nj);
          final nc = c + (di != 0 && dj != 0 ? math.sqrt2 : 1.0);
          if (nc >= (cost[nk] ?? double.infinity)) continue;
          cost[nk] = nc;
          cameFrom[nk] = k;
          at(ni, nj);
          open[(nc + h(ni, nj), seq++)] = (ni, nj);
        }
      }
    }
    return null;
  }
}
