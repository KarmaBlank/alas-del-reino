import 'dig_materials.dart';
import 'voxel_grid.dart';

/// Los cambios de los jugadores al terreno (`picar.md` §4): solo los
/// cubitos que difieren del mundo de la semilla. Un cubito picado queda
/// como aire; uno puesto, con su material. Es todo lo que se guarda y lo
/// que se manda en coop (nunca la malla). Dart puro.
class TerrainEdits {
  /// Clave del cubito → material ([DigMaterial.index]; 0 aire).
  final Map<int, int> _cells = {};

  /// Trozos que tienen algún cambio (con cuántos).
  final Map<int, int> _perChunk = {};

  /// Cuántos cubitos cambiados hay.
  int get length => _cells.length;

  /// El material cambiado del cubito [cell], o null si es el natural.
  DigMaterial? at(int cell) {
    final m = _cells[cell];
    return m == null ? null : DigMaterial.values[m];
  }

  /// Trozos con cambios.
  Iterable<int> get chunks => _perChunk.keys;

  /// Los cubitos cambiados (clave, material) del trozo [chunk].
  Iterable<(int, DigMaterial)> inChunk(int chunk) sync* {
    if (!_perChunk.containsKey(chunk)) return;
    for (final e in _cells.entries) {
      if (VoxelGrid.chunkOfColumn(VoxelGrid.columnOf(e.key)) == chunk) {
        yield (e.key, DigMaterial.values[e.value]);
      }
    }
  }

  /// Pone [m] en [cell]; [natural] es lo que habría sin cambios: si
  /// coincide, el cambio se borra (volver a poner lo que había no ocupa).
  void set(int cell, DigMaterial m, DigMaterial natural) {
    final chunk = VoxelGrid.chunkOfColumn(VoxelGrid.columnOf(cell));
    final had = _cells.containsKey(cell);
    if (m == natural) {
      if (had) {
        _cells.remove(cell);
        final n = (_perChunk[chunk] ?? 1) - 1;
        n <= 0 ? _perChunk.remove(chunk) : _perChunk[chunk] = n;
      }
      return;
    }
    _cells[cell] = m.index;
    if (!had) _perChunk[chunk] = (_perChunk[chunk] ?? 0) + 1;
  }

  void clear() {
    _cells.clear();
    _perChunk.clear();
  }

  // ── Guardado y coop ────────────────────────────────────────────────

  /// `{"v":1,"c":[clave, material, clave, material, …]}`.
  Map<String, Object?> toJson() => {
        'v': 1,
        'c': [
          for (final e in _cells.entries) ...[e.key, e.value],
        ],
      };

  /// Carga lo guardado (reemplaza lo que había).
  void loadJson(Map<String, Object?> j) {
    clear();
    final c = j['c'];
    if (c is! List) return;
    for (var k = 0; k + 1 < c.length; k += 2) {
      final key = (c[k] as num).toInt();
      final m = (c[k + 1] as num).toInt();
      if (m < 0 || m >= DigMaterial.values.length) continue;
      _cells[key] = m;
      final chunk = VoxelGrid.chunkOfColumn(VoxelGrid.columnOf(key));
      _perChunk[chunk] = (_perChunk[chunk] ?? 0) + 1;
    }
  }

  /// El mensaje de coop de un cambio (`coop.md`): `{"k":"voxel",
  /// "c":clave,"m":material}`.
  static Map<String, Object?> message(int cell, DigMaterial m) =>
      {'k': 'voxel', 'c': cell, 'm': m.index};

  /// Lee un mensaje de [message] (null si no es uno).
  static (int, DigMaterial)? readMessage(Map<String, Object?> d) {
    if (d['k'] != 'voxel') return null;
    final c = d['c'], m = d['m'];
    if (c is! num || m is! num) return null;
    final mi = m.toInt();
    if (mi < 0 || mi >= DigMaterial.values.length) return null;
    return (c.toInt(), DigMaterial.values[mi]);
  }
}
