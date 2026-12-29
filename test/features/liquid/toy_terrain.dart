import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/liquid/domain/liquid_sim.dart';

/// Un terreno de juguete: suelo plano con la capa de arriba en [top],
/// celdas picadas y puestas, y columnas con agua natural.
class ToyTerrain implements LiquidTerrain {
  int top = 0;
  bool stone = false;
  final Set<int> dug = {}, placed = {};

  /// Columna → (capa de arriba del fondo, última capa bajo el agua).
  final Map<int, (int, int)> wet = {};

  int topOf(int col) => wet[col]?.$1 ?? top;

  @override
  int sourceBottom(int column) => -100000;

  @override
  bool ready(int cell) => true;

  @override
  bool solid(int cell) {
    if (placed.contains(cell)) return true;
    if (dug.contains(cell)) return false;
    return VoxelGrid.layerOf(cell) <= topOf(VoxelGrid.columnOf(cell));
  }

  @override
  int? sourceTop(int column) => wet[column]?.$2;

  @override
  bool soaks(int cell) =>
      !stone &&
      !dug.contains(cell) &&
      !placed.contains(cell) &&
      VoxelGrid.layerOf(cell) == topOf(VoxelGrid.columnOf(cell));
}

int col(int i, int j) => VoxelGrid.columnKey(0, 5000 + i, 5000 + j);
int cell(int i, int j, int l) => VoxelGrid.cellKey(col(i, j), l);
