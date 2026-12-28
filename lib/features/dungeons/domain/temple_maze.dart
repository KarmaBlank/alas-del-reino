import 'dart:math' as math;

/// Las galerías de una mazmorra (`mazmorras.md` §2.1): pasillos de dos
/// celdas en una cuadrícula de [size] × [size], distintos en cada una. Puro
/// y con la semilla: igual en todas las PC.
class TempleMaze {
  TempleMaze(int seed) {
    final r = math.Random(seed * 2654435761 % 0x7fffffff);
    // Un árbol: siempre hay camino, y uno solo, del portal al fondo.
    final seen = {_key(door, 0)};
    final stack = [(door, 0)];
    while (stack.isNotEmpty) {
      final (a, b) = stack.last;
      final next = [
        for (final (da, db) in _dirs)
          if (_in(a + da, b + db) && !seen.contains(_key(a + da, b + db)))
            (a + da, b + db),
      ];
      if (next.isEmpty) {
        stack.removeLast();
        continue;
      }
      final to = next[r.nextInt(next.length)];
      _links
        ..add((_key(a, b), _key(to.$1, to.$2)))
        ..add((_key(to.$1, to.$2), _key(a, b)));
      seen.add(_key(to.$1, to.$2));
      stack.add(to);
    }
    path = _way((door, 0), (door, size - 1));
    // El rincón: el final sin salida más lejos de la luz del camino.
    final lit = {for (final (a, b) in path) _key(a, b)};
    var best = -1;
    for (var a = 0; a < size; a++) {
      for (var b = 0; b < size; b++) {
        if (lit.contains(_key(a, b)) || _doors(a, b) != 1) continue;
        final w = _way((a, b), (door, 0));
        final dark = w.indexWhere((c) => lit.contains(_key(c.$1, c.$2)));
        if (dark > best) {
          best = dark;
          nook = (a, b);
        }
      }
    }
  }

  static const size = 7;

  /// La columna por la que se entra y se sale.
  static const door = 3;

  static const _dirs = [(1, 0), (-1, 0), (0, 1), (0, -1)];
  static int _key(int a, int b) => a * size + b;
  static bool _in(int a, int b) => a >= 0 && b >= 0 && a < size && b < size;

  final Set<(int, int)> _links = {};

  /// El camino del portal al fondo.
  late final List<(int, int)> path;

  /// Dónde está escondido el cofre chico.
  (int, int) nook = (0, 0);

  /// Si se pasa de (a, b) a la vecina (c, d).
  bool open(int a, int b, int c, int d) =>
      _links.contains((_key(a, b), _key(c, d)));

  int _doors(int a, int b) =>
      _dirs.where((d) => open(a, b, a + d.$1, b + d.$2)).length;

  List<(int, int)> _way((int, int) from, (int, int) to) {
    final back = <int, (int, int)>{};
    final queue = [from];
    final seen = {_key(from.$1, from.$2)};
    for (var i = 0; i < queue.length; i++) {
      final (a, b) = queue[i];
      if ((a, b) == to) break;
      for (final (da, db) in _dirs) {
        final c = a + da, d = b + db;
        if (!_in(c, d) || !open(a, b, c, d) || !seen.add(_key(c, d))) continue;
        back[_key(c, d)] = (a, b);
        queue.add((c, d));
      }
    }
    final out = [to];
    while (out.last != from) {
      out.add(back[_key(out.last.$1, out.last.$2)]!);
    }
    return out.reversed.toList();
  }

  /// Las antorchas del camino: (columna, fila, lado del muro). Cada tres
  /// pasos, contra un muro cerrado; lo oscuro no lleva a la salida.
  List<(int, int, int, int)> get torches {
    final out = <(int, int, int, int)>[];
    var since = 2;
    for (final (a, b) in path) {
      if (++since < 3) continue;
      for (final (da, db) in _dirs) {
        final portal = a == door && (b == 0 && db < 0 || b == size - 1 && db > 0);
        if (portal || _in(a + da, b + db) && open(a, b, a + da, b + db)) {
          continue;
        }
        out.add((a, b, da, db));
        since = 0;
        break;
      }
    }
    return out;
  }
}
