import 'dig_ops.dart';
import 'voxel_grid.dart';

/// Las operaciones de un trozo repartidas en celdas de [size] u
/// (`rendimiento.md` §10.8). Cada celda guarda solo las que la tocan, en
/// su orden; la mayoría guarda **cero**: ahí manda el suelo natural y no
/// hay nada que revisar. Preguntar por un punto lee su celda, no las de al
/// lado ni las operaciones del trozo entero.
///
/// El resultado es exacto: fuera de su alcance una operación no cambia ni
/// la densidad ni el material. Dart puro.
class OpCells {
  OpCells(this.all);

  /// Todas las del trozo, en orden.
  final List<DigOp> all;

  /// Lado de una celda: algo más que el hueco de un golpe.
  static const size = 0.75;

  /// Con tan pocas no vale la pena repartir.
  static const few = 4;

  /// Lo más lejos de su radio donde una operación cuenta: la pared de un
  /// golpe ([DigOp.apply], una capa; [DigOps.materialWith], 0,1 u) y un
  /// respiro para el redondeo.
  static const slack = VoxelGrid.layer + 0.01;

  static const _none = <DigOp>[];
  final Map<int, List<DigOp>> _cells = {};

  /// Cuántas celdas tienen su lista armada (para medir).
  int get length => _cells.length;

  static int _key(int i, int j, int k) =>
      ((i & 0xfffff) << 40) | ((j & 0xfffff) << 20) | (k & 0xfffff);

  /// Las que pueden cambiar algo en (x, y, z).
  List<DigOp> at(double x, double y, double z) {
    if (all.length <= few) return all;
    final i = (x / size).floor(), j = (y / size).floor(), k = (z / size).floor();
    return _cells[_key(i, j, k)] ??= _fill(i, j, k);
  }

  List<DigOp> _fill(int i, int j, int k) {
    final x0 = i * size, y0 = j * size, z0 = k * size;
    List<DigOp>? out;
    for (final o in all) {
      final dx = _gap(o.x, x0), dy = _gap(o.y, y0), dz = _gap(o.z, z0);
      final r = o.radius + slack;
      if (dx * dx + dy * dy + dz * dz <= r * r) (out ??= []).add(o);
    }
    return out ?? _none;
  }

  /// Distancia de [c] al tramo de la celda que empieza en [from].
  static double _gap(double c, double from) => c < from
      ? from - c
      : c > from + size
          ? c - from - size
          : 0;
}
