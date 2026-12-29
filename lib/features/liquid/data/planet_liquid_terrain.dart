import 'dart:math' as math;

import '../../digging/domain/dig_materials.dart';
import '../../digging/domain/voxel_grid.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../domain/liquid_sim.dart';

/// El terreno que ve el agua de celdas (`water.md` §12.1): lo natural de
/// la semilla (capa de arriba, agua natural, si el suelo absorbe) más los
/// cubitos cambiados del picado ([edit]). Lo natural de cada columna se
/// calcula una vez y se guarda; las columnas nuevas, de a
/// [newPerFrame] por cuadro (`water.md` §12.8).
class PlanetLiquidTerrain implements LiquidTerrain {
  PlanetLiquidTerrain(this.sampler, this.edit);

  final TerrainSampler sampler;

  /// El material cambiado de un cubito (null: el natural).
  final DigMaterial? Function(int cell) edit;

  /// Columnas nuevas por cuadro como mucho.
  static const newPerFrame = 24;

  /// Columnas guardadas como mucho (pasado esto se olvidan todas).
  static const maxColumns = 100000;

  // Columna → capa de arriba + 4096 (13 bits) | última capa bajo el agua
  // natural + 4096 (13 bits, << 13) | 1 << 26 con agua | 1 << 27 absorbe.
  final Map<int, int> _info = {};
  int _left = newPerFrame;

  /// Al empezar cada cuadro: vuelve a dar presupuesto.
  void beginFrame() => _left = newPerFrame;

  double get radius => sampler.config.radius;

  int _column(int col) {
    final hit = _info[col];
    if (hit != null) return hit;
    if (_info.length >= maxColumns) _info.clear();
    final d = VoxelGrid.columnDirection(col);
    final s = sampler.sample(d.x, d.y, d.z);
    final r = radius, top = sampler.config.maxElevation;
    final ground = r + math.max(s.elevation, 0.0) * top;
    final natural = VoxelGrid.naturalTop(r, ground);
    final lake = sampler.lakeLevel(d.x, d.y, d.z);
    double? surface;
    if (s.elevation <= 0.0005) {
      surface = r;
    } else if (lake != null && s.elevation * top < lake) {
      surface = r + lake;
    }
    final source = surface == null
        ? 0
        : ((surface - r) / VoxelGrid.layer - 0.5).floor().clamp(-4095, 4095);
    final soaks = DigRules.natural(s.biome, 0) != DigMaterial.stone;
    final packed = (natural.clamp(-4095, 4095) + 4096) |
        ((source + 4096) << 13) |
        (surface != null ? 1 << 26 : 0) |
        (soaks ? 1 << 27 : 0);
    return _info[col] = packed;
  }

  static int _top(int p) => (p & 0x1fff) - 4096;
  static int _source(int p) => ((p >> 13) & 0x1fff) - 4096;

  /// La capa natural de arriba de la columna [col].
  int naturalTop(int col) => _top(_column(col));

  bool _known(int col) {
    if (_info.containsKey(col)) return true;
    if (_left <= 0) return false;
    _left--;
    _column(col);
    return true;
  }

  @override
  bool ready(int cell) {
    if (!_known(VoxelGrid.columnOf(cell))) return false;
    for (var k = 0; k < 4; k++) {
      final s = LiquidSim.sideOf(cell, k);
      if (s != null && !_known(VoxelGrid.columnOf(s))) return false;
    }
    return true;
  }

  @override
  bool solid(int cell) {
    final e = edit(cell);
    if (e != null) return e != DigMaterial.air;
    return VoxelGrid.layerOf(cell) <= _top(_column(VoxelGrid.columnOf(cell)));
  }

  @override
  int? sourceTop(int column) {
    final p = _column(column);
    return (p >> 26) & 1 == 1 ? _source(p) : null;
  }

  /// Cuánto por debajo del lecho sigue contando como agua (capas, 1,5 u):
  /// un canal cavado en la orilla más hondo que el lecho de al lado se
  /// llena igual.
  static const bedMargin = 10;

  @override
  int sourceBottom(int column) => naturalTop(column) - bedMargin;

  @override
  bool soaks(int cell) {
    if (edit(cell) != null) return false;
    final p = _column(VoxelGrid.columnOf(cell));
    if ((p >> 27) & 1 == 0 || (p >> 26) & 1 == 1) return false;
    return VoxelGrid.layerOf(cell) == _top(p);
  }

  void clear() => _info.clear();
}
