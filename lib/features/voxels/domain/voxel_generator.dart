import 'dart:collection';
import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/noise.dart';

import 'voxel_material.dart';
import 'voxel_world.dart';

/// Arma la parcela de prueba (`micro_voxels.md` §7.1): lomas de pasto,
/// un lago alto en una cuenca cerrada, una hondonada seca más abajo (para
/// abrirle paso al agua), rocas, árboles y briznas de cubitos.
///
/// Corre en un isolate: son decenas de millones de voxels.
class VoxelGenerator {
  VoxelGenerator({this.seed = 7, this.chunksX = 20, this.chunksY = 7, this.chunksZ = 20});

  final int seed;
  final int chunksX, chunksY, chunksZ;

  /// Dónde quedó el lago (para poner la cámara mirándolo).
  late double lakeLevel;

  VoxelWorld build() {
    final world = VoxelWorld(chunksX: chunksX, chunksY: chunksY, chunksZ: chunksZ);
    final sx = world.sizeX, sz = world.sizeZ;
    // El paisaje se diseñó para una parcela de 16 u; [k] lo escala al
    // tamaño real (con voxels de 0,0125 u la parcela mide 8 u): mismas
    // formas, más finas.
    final k = sx * voxelSize / 16;
    const widthU = 16.0, depthU = 16.0;

    final hills = FastNoiseLite(seed: seed)
      ..noiseType = NoiseType.openSimplex2
      ..fractalType = FractalType.fbm
      ..octaves = 3
      ..frequency = 1 / 7;
    final bumps = FastNoiseLite(seed: seed + 1)
      ..noiseType = NoiseType.openSimplex2
      ..fractalType = FractalType.fbm
      ..octaves = 2
      ..frequency = 1 / 1.1;
    final rocky = FastNoiseLite(seed: seed + 2)
      ..noiseType = NoiseType.openSimplex2
      ..frequency = 1 / 3.5;
    final soil = FastNoiseLite(seed: seed + 3)
      ..noiseType = NoiseType.openSimplex2
      ..frequency = 1 / 2;

    // Cuencas: el lago alto y la hondonada seca, del otro lado de una loma.
    final lakeC = (widthU * 0.32, depthU * 0.34);
    final dryC = (widthU * 0.72, depthU * 0.7);
    double basin(double x, double z, (double, double) c, double r, double deep) {
      final d = math.sqrt(math.pow(x - c.$1, 2) + math.pow(z - c.$2, 2));
      final t = ((r - d) / r).clamp(0.0, 1.0);
      return -deep * t * t * (3 - 2 * t);
    }

    // Alto del suelo (en voxels) por columna.
    final top = Int32List(sx * sz);
    for (var x = 0; x < sx; x++) {
      for (var z = 0; z < sz; z++) {
        final ux = x * voxelSize / k, uz = z * voxelSize / k;
        var h = 2.4 +
            hills.getNoise2(ux, uz) * 0.8 +
            bumps.getNoise2(ux, uz) * 0.08 +
            basin(ux, uz, lakeC, 3.4, 1.5) +
            basin(ux, uz, dryC, 3.0, 1.9);
        // Una loma entre las dos cuencas: hace de dique natural.
        final along = ((ux - lakeC.$1) + (uz - lakeC.$2)) / math.sqrt2;
        final ridge = math.exp(-math.pow((along - 3.9) / 0.9, 2));
        h += ridge * 0.55;
        top[x * sz + z] = (h * k / voxelSize).round().clamp(4, world.sizeY - 40);
      }
    }

    // Nivel del lago: el más alto que no se desborda de su cuenca.
    final lakeCells = _fillLake(top, sx, sz, (lakeC.$1 * k, lakeC.$2 * k), 4.6 * k);

    // Material de cada columna: superficie, capa de tierra, roca abajo.
    final surface = Uint8List(sx * sz);
    final soilDepth = Uint8List(sx * sz);
    final level = (lakeLevel / voxelSize).round();
    for (var x = 0; x < sx; x++) {
      for (var z = 0; z < sz; z++) {
        final i = x * sz + z;
        final ux = x * voxelSize / k, uz = z * voxelSize / k;
        final t = top[i];
        // Pendiente: donde cambia mucho de alto, piedra a la vista.
        var slope = 0;
        if (x > 0 && x < sx - 1 && z > 0 && z < sz - 1) {
          slope = math.max(
            (top[i + sz] - top[i - sz]).abs(),
            (top[i + 1] - top[i - 1]).abs(),
          );
        }
        final rock = rocky.getNoise2(ux, uz);
        int m;
        if (slope > 5 || rock > 0.62) {
          m = VoxelMaterial.stone;
        } else if (t < level + 5 && lakeCells.contains(i) ||
            (t < level + 7 && _near(lakeCells, x, z, sz, 10))) {
          m = VoxelMaterial.sand;
        } else if (basin(ux, uz, dryC, 2.2, 1) < -0.6) {
          m = VoxelMaterial.gravel;
        } else {
          m = VoxelMaterial.grass;
        }
        surface[i] = m;
        soilDepth[i] = (14 + soil.getNoise2(ux, uz) * 8).round().clamp(4, 30);
      }
    }

    // Llenar los trozos directo (mucho más rápido que voxel por voxel).
    for (var cx = 0; cx < chunksX; cx++) {
      for (var cz = 0; cz < chunksZ; cz++) {
        for (var cy = 0; cy < chunksY; cy++) {
          final data = Uint8List(chunkSize * chunkSize * chunkSize);
          var first = -1;
          var uniform = true;
          for (var lx = 0; lx < chunkSize; lx++) {
            final x = cx * chunkSize + lx;
            for (var lz = 0; lz < chunkSize; lz++) {
              final z = cz * chunkSize + lz;
              final i = x * sz + z;
              final t = top[i], s = surface[i], d = soilDepth[i];
              final under = s == VoxelMaterial.grass ? VoxelMaterial.dirt : s;
              for (var ly = 0; ly < chunkSize; ly++) {
                final y = cy * chunkSize + ly;
                int m;
                if (y >= t) {
                  m = VoxelMaterial.air;
                } else if (y == t - 1) {
                  m = s;
                } else if (y >= t - d) {
                  m = s == VoxelMaterial.stone ? VoxelMaterial.stone : under;
                } else {
                  m = VoxelMaterial.stone;
                }
                data[VoxelChunk.index(lx, ly, lz)] = m;
                if (first < 0) first = m;
                if (m != first) uniform = false;
              }
            }
          }
          world.chunks[world.chunkIndex(cx, cy, cz)] =
              uniform ? VoxelChunk.uniform(first) : VoxelChunk.data(data);
        }
      }
    }

    // Agua del lago, celdas llenas hasta su nivel.
    for (final i in lakeCells) {
      final x = i ~/ sz, z = i % sz;
      for (var y = top[i]; y < level; y++) {
        world.setWater(x, y, z, 255);
      }
    }

    final rng = math.Random(seed);
    _boulders(world, top, surface, rng, lakeCells);
    _trees(world, top, surface, rng, lakeCells);
    _grassTufts(world, top, surface, rng);
    world.dirty.clear();
    return world;
  }

  /// Inunda la cuenca del lago desde su centro con el nivel más alto que no
  /// se escape hacia afuera. Devuelve las columnas con agua.
  Set<int> _fillLake(
    Int32List top,
    int sx,
    int sz,
    (double, double) center,
    double maxRadius,
  ) {
    final cx = (center.$1 / voxelSize).round(), cz = (center.$2 / voxelSize).round();
    final maxR = (maxRadius / voxelSize).round();
    var level = top[cx * sz + cz] + 120;
    while (level > top[cx * sz + cz]) {
      final seen = <int>{};
      final queue = Queue<int>()..add(cx * sz + cz);
      var escaped = false;
      while (queue.isNotEmpty && !escaped) {
        final i = queue.removeFirst();
        if (!seen.add(i)) continue;
        final x = i ~/ sz, z = i % sz;
        if ((x - cx).abs() > maxR || (z - cz).abs() > maxR ||
            x <= 0 || z <= 0 || x >= sx - 1 || z >= sz - 1) {
          escaped = true;
          break;
        }
        for (final j in [i + sz, i - sz, i + 1, i - 1]) {
          if (!seen.contains(j) && top[j] < level) queue.add(j);
        }
      }
      if (!escaped) {
        lakeLevel = level * voxelSize;
        return seen;
      }
      level -= 2;
    }
    lakeLevel = 0;
    return {};
  }

  static bool _near(Set<int> cells, int x, int z, int sz, int r) {
    for (var dx = -r; dx <= r; dx += r) {
      for (var dz = -r; dz <= r; dz += r) {
        if (cells.contains((x + dx) * sz + z + dz)) return true;
      }
    }
    return false;
  }

  /// Rocas: bultos de piedra apoyados en el suelo, algo hundidos.
  void _boulders(VoxelWorld w, Int32List top, Uint8List surface,
      math.Random rng, Set<int> lake) {
    final sz = w.sizeZ;
    final lumps = FastNoiseLite(seed: seed + 9)
      ..noiseType = NoiseType.openSimplex2
      ..frequency = 1 / 6.0; // en voxels: bordes mordidos
    for (var n = 0; n < 9; n++) {
      final x = 40 + rng.nextInt(w.sizeX - 80), z = 40 + rng.nextInt(sz - 80);
      if (lake.contains(x * sz + z)) continue;
      final rx = 10 + rng.nextInt(18), ry = 7 + rng.nextInt(12), rz = 10 + rng.nextInt(18);
      final base = top[x * sz + z] - ry ~/ 3;
      for (var dx = -rx - 3; dx <= rx + 3; dx++) {
        for (var dy = -ry - 3; dy <= ry + 3; dy++) {
          for (var dz = -rz - 3; dz <= rz + 3; dz++) {
            final e = math.pow(dx / rx, 2) + math.pow(dy / ry, 2) + math.pow(dz / rz, 2);
            final edge = lumps.getNoise3(
                  (x + dx).toDouble(), (base + dy).toDouble(), (z + dz).toDouble()) *
                0.25;
            // La cara de arriba casi plana (losa, como la referencia).
            if (e < 1 + edge && dy < ry * 0.7) {
              w.setMaterial(x + dx, base + dy, z + dz, VoxelMaterial.stone);
            }
          }
        }
      }
    }
  }

  /// Árboles de cubitos: tronco de madera, unas ramas y copas de hojas con
  /// huecos (se ve a través, como follaje, no una bola).
  void _trees(VoxelWorld w, Int32List top, Uint8List surface, math.Random rng,
      Set<int> lake) {
    final sz = w.sizeZ;
    final holes = FastNoiseLite(seed: seed + 11)
      ..noiseType = NoiseType.openSimplex2
      ..frequency = 1 / 4.0;
    var placed = 0;
    for (var tries = 0; tries < 200 && placed < 7; tries++) {
      final x = 50 + rng.nextInt(w.sizeX - 100), z = 50 + rng.nextInt(sz - 100);
      if (surface[x * sz + z] != VoxelMaterial.grass) continue;
      if (_near(lake, x, z, sz, 40)) continue;
      placed++;
      final ground = top[x * sz + z];
      final height = 60 + rng.nextInt(30); // 1,5–2,25 u
      final radius = 2.2 + rng.nextDouble();
      // Tronco que se afina, con raíces anchas abajo.
      for (var y = -6; y < height; y++) {
        final r = radius * (1 - 0.35 * y / height) + (y < 4 ? 1.5 : 0);
        final ri = r.ceil();
        for (var dx = -ri; dx <= ri; dx++) {
          for (var dz = -ri; dz <= ri; dz++) {
            if (dx * dx + dz * dz <= r * r) {
              w.setMaterial(x + dx, ground + y, z + dz, VoxelMaterial.wood);
            }
          }
        }
      }
      // Copas: varias bolas de hojas alrededor de la punta, con ramas.
      final crowns = 4 + rng.nextInt(3);
      for (var k = 0; k < crowns; k++) {
        final a = rng.nextDouble() * 2 * math.pi;
        final out = k == 0 ? 0.0 : 8 + rng.nextDouble() * 10;
        final cx = x + (math.cos(a) * out).round();
        final cz = z + (math.sin(a) * out).round();
        final cy = ground + height - 6 + rng.nextInt(14) - (k == 0 ? -6 : 0);
        final cr = 11 + rng.nextInt(8);
        // Rama del tronco a la copa.
        final from = ground + (height * 0.65).round();
        const steps = 24;
        for (var s = 0; s <= steps; s++) {
          final t = s / steps;
          final bx = (x + (cx - x) * t).round();
          final by = (from + (cy - from) * t).round();
          final bz = (z + (cz - z) * t).round();
          for (var d = 0; d < 2; d++) {
            w.setMaterial(bx + d, by, bz, VoxelMaterial.wood);
            w.setMaterial(bx, by + d, bz, VoxelMaterial.wood);
          }
        }
        for (var dx = -cr; dx <= cr; dx++) {
          for (var dy = -cr; dy <= cr; dy++) {
            for (var dz = -cr; dz <= cr; dz++) {
              final d2 = (dx * dx + dy * dy * 1.6 + dz * dz) / (cr * cr);
              if (d2 > 1) continue;
              // Huecos hacia el borde: follaje ralo afuera, lleno adentro.
              final n = holes.getNoise3(
                (cx + dx).toDouble(),
                (cy + dy).toDouble(),
                (cz + dz).toDouble(),
              );
              if (n < -0.55 + 0.9 * d2 * d2) continue;
              if (w.material(cx + dx, cy + dy, cz + dz) == VoxelMaterial.air) {
                w.setMaterial(cx + dx, cy + dy, cz + dz, VoxelMaterial.leaves);
              }
            }
          }
        }
      }
    }
  }

  /// Briznas: cubitos de pasto de 1 a 3 voxels de alto sobre el pasto, y
  /// alguna flor.
  void _grassTufts(VoxelWorld w, Int32List top, Uint8List surface, math.Random rng) {
    final sz = w.sizeZ;
    for (var x = 0; x < w.sizeX; x++) {
      for (var z = 0; z < sz; z++) {
        final i = x * sz + z;
        if (surface[i] != VoxelMaterial.grass) continue;
        final r = rng.nextDouble();
        if (r > 0.22) continue;
        final t = top[i];
        if (w.material(x, t, z) != VoxelMaterial.air) continue;
        if (r < 0.004) {
          w.setMaterial(x, t, z, VoxelMaterial.tallGrass);
          w.setMaterial(x, t + 1, z, VoxelMaterial.tallGrass);
          w.setMaterial(x, t + 2, z, VoxelMaterial.flower);
          continue;
        }
        // Casi todas de 1 cubito; pocas de 2 y 3 (si no, se ve un erizo).
        final h = r < 0.03 ? 3 : (r < 0.08 ? 2 : 1);
        for (var y = 0; y < h; y++) {
          w.setMaterial(x, t + y, z, VoxelMaterial.tallGrass);
        }
      }
    }
  }
}
