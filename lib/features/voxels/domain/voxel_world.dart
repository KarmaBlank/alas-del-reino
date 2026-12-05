import 'dart:typed_data';

import 'voxel_material.dart';

/// Tamaño de un voxel en unidades del mundo (`micro_voxels.md` §8: el
/// viajero, de 0,2 u, mide 16 voxels). La superficie además dibuja
/// granos 10 veces más chicos (solo en el shader).
const voxelSize = 0.0125;

/// Voxels por arista de un trozo.
const chunkSize = 32;
const _chunkVolume = chunkSize * chunkSize * chunkSize;

/// Un trozo de 32³ voxels. Si todo es del mismo material (aire o roca
/// maciza, lo más común) no guarda arreglo: solo [fill].
class VoxelChunk {
  VoxelChunk.uniform(this.fill);
  VoxelChunk.data(Uint8List this.materials) : fill = -1;

  /// Material de todo el trozo, o −1 si cada voxel tiene el suyo.
  int fill;
  Uint8List? materials;

  /// Cuánta agua hay en cada celda (0 a 255), o null si no hay nada.
  Uint8List? water;

  bool get isUniform => materials == null;

  static int index(int x, int y, int z) => (x * chunkSize + y) * chunkSize + z;

  int material(int x, int y, int z) =>
      materials == null ? fill : materials![index(x, y, z)];

  void setMaterial(int x, int y, int z, int m) {
    if (materials == null) {
      if (m == fill) return;
      materials = Uint8List(_chunkVolume)..fillRange(0, _chunkVolume, fill);
      fill = -1;
    }
    materials![index(x, y, z)] = m;
  }

  int waterAt(int x, int y, int z) =>
      water == null ? 0 : water![index(x, y, z)];

  void setWater(int x, int y, int z, int amount) {
    if (water == null) {
      if (amount == 0) return;
      water = Uint8List(_chunkVolume);
    }
    water![index(x, y, z)] = amount;
  }
}

/// Una caja de voxels partida en trozos de 32³ (la parcela de prueba,
/// `micro_voxels.md` §7.1). Coordenadas en voxels: x, z de 0 a [sizeX] y
/// [sizeZ]; y hacia arriba de 0 a [sizeY].
///
/// Fuera de la caja no hay nada: [material] da −1 y cada quien decide
/// (la física lo trata como pared; el dibujo, como aire).
class VoxelWorld {
  VoxelWorld({
    required this.chunksX,
    required this.chunksY,
    required this.chunksZ,
  }) : chunks = List.generate(
         chunksX * chunksY * chunksZ,
         (_) => VoxelChunk.uniform(VoxelMaterial.air),
       );

  final int chunksX, chunksY, chunksZ;
  final List<VoxelChunk> chunks;

  int get sizeX => chunksX * chunkSize;
  int get sizeY => chunksY * chunkSize;
  int get sizeZ => chunksZ * chunkSize;

  /// Trozos que cambiaron y hay que volver a dibujar.
  final Set<int> dirty = {};

  int chunkIndex(int cx, int cy, int cz) => (cx * chunksY + cy) * chunksZ + cz;

  bool inside(int x, int y, int z) =>
      x >= 0 && y >= 0 && z >= 0 && x < sizeX && y < sizeY && z < sizeZ;

  VoxelChunk _chunkOf(int x, int y, int z) => chunks[chunkIndex(
    x ~/ chunkSize,
    y ~/ chunkSize,
    z ~/ chunkSize,
  )];

  int material(int x, int y, int z) {
    if (!inside(x, y, z)) return -1;
    return _chunkOf(x, y, z).material(
      x % chunkSize,
      y % chunkSize,
      z % chunkSize,
    );
  }

  int water(int x, int y, int z) {
    if (!inside(x, y, z)) return 0;
    return _chunkOf(x, y, z).waterAt(x % chunkSize, y % chunkSize, z % chunkSize);
  }

  void setMaterial(int x, int y, int z, int m) {
    if (!inside(x, y, z)) return;
    _chunkOf(x, y, z).setMaterial(x % chunkSize, y % chunkSize, z % chunkSize, m);
    _touch(x, y, z);
  }

  void setWater(int x, int y, int z, int amount) {
    if (!inside(x, y, z)) return;
    _chunkOf(x, y, z).setWater(
      x % chunkSize,
      y % chunkSize,
      z % chunkSize,
      amount,
    );
    _touch(x, y, z);
  }

  /// Marca el trozo (y el vecino, si el voxel está en el borde: su cara
  /// compartida puede aparecer o desaparecer) para volver a dibujarlo.
  void _touch(int x, int y, int z) {
    final cx = x ~/ chunkSize, cy = y ~/ chunkSize, cz = z ~/ chunkSize;
    dirty.add(chunkIndex(cx, cy, cz));
    final lx = x % chunkSize, ly = y % chunkSize, lz = z % chunkSize;
    void near(int dx, int dy, int dz) {
      final nx = cx + dx, ny = cy + dy, nz = cz + dz;
      if (nx < 0 || ny < 0 || nz < 0) return;
      if (nx >= chunksX || ny >= chunksY || nz >= chunksZ) return;
      dirty.add(chunkIndex(nx, ny, nz));
    }

    if (lx == 0) near(-1, 0, 0);
    if (lx == chunkSize - 1) near(1, 0, 0);
    if (ly == 0) near(0, -1, 0);
    if (ly == chunkSize - 1) near(0, 1, 0);
    if (lz == 0) near(0, 0, -1);
    if (lz == chunkSize - 1) near(0, 0, 1);
  }

  /// Copia el trozo con un voxel de borde de sus vecinos (34³), para
  /// mallarlo en otro hilo sin acceso al mundo. Fuera de la caja: aire.
  ({Uint8List materials, Uint8List water}) padded(int cx, int cy, int cz) {
    const p = chunkSize + 2;
    final mats = Uint8List(p * p * p);
    final wat = Uint8List(p * p * p);
    final x0 = cx * chunkSize - 1, y0 = cy * chunkSize - 1, z0 = cz * chunkSize - 1;
    // Adentro: copia directa del trozo (rápido, es casi todo).
    final c = chunks[chunkIndex(cx, cy, cz)];
    final cm = c.materials, cw = c.water;
    for (var x = 0; x < chunkSize; x++) {
      for (var y = 0; y < chunkSize; y++) {
        final row = ((x + 1) * p + (y + 1)) * p + 1;
        final src = VoxelChunk.index(x, y, 0);
        if (cm != null) {
          mats.setRange(row, row + chunkSize, cm, src);
        } else if (c.fill > 0) {
          mats.fillRange(row, row + chunkSize, c.fill);
        }
        if (cw != null) wat.setRange(row, row + chunkSize, cw, src);
      }
    }
    // El borde de un voxel: de los trozos vecinos.
    var i = 0;
    for (var x = 0; x < p; x++) {
      final bx = x == 0 || x == p - 1;
      for (var y = 0; y < p; y++) {
        final by = bx || y == 0 || y == p - 1;
        for (var z = 0; z < p; z++, i++) {
          if (!by && z != 0 && z != p - 1) continue;
          final m = material(x0 + x, y0 + y, z0 + z);
          if (m > 0) mats[i] = m;
          final w = water(x0 + x, y0 + y, z0 + z);
          if (w > 0) wat[i] = w;
        }
      }
    }
    return (materials: mats, water: wat);
  }

  /// Si el trozo no tiene nada que dibujar (aire sin agua).
  bool emptyChunk(int index) {
    final c = chunks[index];
    return c.isUniform && c.fill == VoxelMaterial.air && c.water == null;
  }

  /// Si el trozo es roca maciza rodeada de roca maciza (no se ve).
  bool buriedChunk(int cx, int cy, int cz) {
    bool full(int x, int y, int z) {
      if (x < 0 || y < 0 || z < 0 || x >= chunksX || y >= chunksY || z >= chunksZ) {
        return y < 0; // abajo de la caja no se ve; a los lados, sí
      }
      final c = chunks[chunkIndex(x, y, z)];
      return c.isUniform && VoxelMaterial.solid(c.fill);
    }

    return full(cx, cy, cz) &&
        full(cx - 1, cy, cz) &&
        full(cx + 1, cy, cz) &&
        full(cx, cy - 1, cz) &&
        full(cx, cy + 1, cz) &&
        full(cx, cy, cz - 1) &&
        full(cx, cy, cz + 1);
  }
}
