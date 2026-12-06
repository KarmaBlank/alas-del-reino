import 'package:vector_math/vector_math.dart';

/// Rejilla espacial de puntos (`recursos.md` §5.1): agrupa cosas por
/// celdas cúbicas de [cell] u para que el objetivo de la E mire solo las
/// celdas cerca del jugador y no todo lo cargado. Se arma al cambiar lo
/// cercano (no en cada cuadro) y reusa sus listas. Dart puro.
class PointGrid<T> {
  PointGrid(this.cell) : _inv = 1 / cell;

  final double cell;
  final double _inv;
  final Map<int, List<T>> _cells = {};
  final List<List<T>> _pool = [];
  int _count = 0;

  /// Cuántas cosas tiene.
  int get length => _count;

  void clear() {
    for (final l in _cells.values) {
      l.clear();
      _pool.add(l);
    }
    _cells.clear();
    _count = 0;
  }

  void add(T item, Vector3 at) {
    final k = _key(_q(at.x), _q(at.y), _q(at.z));
    (_cells[k] ??= _pool.isNotEmpty ? _pool.removeLast() : <T>[]).add(item);
    _count++;
  }

  /// Llama a [visit] con cada cosa de las celdas que tocan la esfera de
  /// [radius] alrededor de [at]. Puede incluir algunas un poco más lejos:
  /// quien llama filtra por distancia exacta.
  void near(Vector3 at, double radius, void Function(T item) visit) {
    final x0 = _q(at.x - radius), x1 = _q(at.x + radius);
    final y0 = _q(at.y - radius), y1 = _q(at.y + radius);
    final z0 = _q(at.z - radius), z1 = _q(at.z + radius);
    for (var x = x0; x <= x1; x++) {
      for (var y = y0; y <= y1; y++) {
        for (var z = z0; z <= z1; z++) {
          final l = _cells[_key(x, y, z)];
          if (l == null) continue;
          for (var i = 0; i < l.length; i++) {
            visit(l[i]);
          }
        }
      }
    }
  }

  int _q(double v) => (v * _inv).floor();

  /// 21 bits por eje: alcanza para ±10⁶ celdas.
  static int _key(int x, int y, int z) =>
      ((x & 0x1fffff) << 42) | ((y & 0x1fffff) << 21) | (z & 0x1fffff);
}
