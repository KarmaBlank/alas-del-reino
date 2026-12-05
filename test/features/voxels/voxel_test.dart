import 'package:alas_del_reino/features/voxels/data/voxel_mesher.dart';
import 'package:alas_del_reino/features/voxels/domain/voxel_generator.dart';
import 'package:alas_del_reino/features/voxels/domain/voxel_material.dart';
import 'package:alas_del_reino/features/voxels/domain/voxel_ray.dart';
import 'package:alas_del_reino/features/voxels/domain/voxel_sim.dart';
import 'package:alas_del_reino/features/voxels/domain/voxel_world.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Caja de 2×2×2 trozos con piso de piedra hasta y = 10.
VoxelWorld floorWorld() {
  final w = VoxelWorld(chunksX: 2, chunksY: 2, chunksZ: 2);
  for (var x = 0; x < w.sizeX; x++) {
    for (var z = 0; z < w.sizeZ; z++) {
      for (var y = 0; y < 10; y++) {
        w.setMaterial(x, y, z, VoxelMaterial.stone);
      }
    }
  }
  w.dirty.clear();
  return w;
}

void run(VoxelSim sim, int steps) {
  for (var i = 0; i < steps; i++) {
    sim.step(budget: 1 << 30);
  }
}

void main() {
  test('la arena cae y se apila en talud', () {
    final w = floorWorld();
    final sim = VoxelSim(w);
    // Una columna de 12 granos en el aire.
    for (var y = 30; y < 42; y++) {
      w.setMaterial(20, y, 20, VoxelMaterial.sand);
      sim.wake(20, y, 20);
    }
    run(sim, 200);
    var grains = 0, maxY = 0;
    for (var x = 0; x < w.sizeX; x++) {
      for (var y = 0; y < w.sizeY; y++) {
        for (var z = 0; z < w.sizeZ; z++) {
          if (w.material(x, y, z) == VoxelMaterial.sand) {
            grains++;
            if (y > maxY) maxY = y;
          }
        }
      }
    }
    expect(grains, 12, reason: 'no se pierde ni se crea arena');
    expect(maxY, lessThan(14), reason: 'se desparrama, no queda una torre');
    expect(w.material(20, 10, 20), VoxelMaterial.sand);
  });

  test('el agua sale por una zanja y se nivela sin perderse', () {
    final w = floorWorld();
    final sim = VoxelSim(w);
    // Un muro en x = 20 con un estanque a la izquierda.
    for (var z = 0; z < w.sizeZ; z++) {
      for (var y = 10; y < 20; y++) {
        w.setMaterial(20, y, z, VoxelMaterial.stone);
      }
    }
    var total = 0;
    for (var x = 0; x < 20; x++) {
      for (var z = 0; z < w.sizeZ; z++) {
        for (var y = 10; y < 15; y++) {
          w.setWater(x, y, z, 255);
          total += 255;
        }
      }
    }
    run(sim, 20);
    expect(w.water(25, 10, 30), 0, reason: 'el muro aguanta');
    // Se excava una zanja en el muro.
    sim.dig(20, 12, 30, 3);
    run(sim, 600);
    expect(w.water(40, 10, 30), greaterThan(0), reason: 'pasó al otro lado');
    var after = 0;
    for (var x = 0; x < w.sizeX; x++) {
      for (var y = 0; y < w.sizeY; y++) {
        for (var z = 0; z < w.sizeZ; z++) {
          after += w.water(x, y, z);
        }
      }
    }
    // Solo se secan películas finísimas (≤ 3 por celda).
    expect(after, greaterThan(total * 0.9));
    expect(after, lessThanOrEqualTo(total));
  });

  test('la tierra cae derecho al quitarle el piso', () {
    final w = floorWorld();
    final sim = VoxelSim(w);
    w.setMaterial(5, 15, 5, VoxelMaterial.dirt);
    sim.wake(5, 15, 5);
    run(sim, 20);
    expect(w.material(5, 10, 5), VoxelMaterial.dirt);
    expect(w.material(5, 15, 5), VoxelMaterial.air);
  });

  test('el mallado une caras y mira hacia afuera', () {
    final w = floorWorld();
    final p = w.padded(0, 0, 0);
    final m = meshChunk(p.materials, p.water, (0, 0, 0)).solid!;
    // Piso plano de piedra: la cara de arriba es un solo rectángulo; los
    // lados hacia el trozo vecino no se ven (hay piedra) salvo en el borde
    // de la caja.
    expect(m.quadCount, lessThan(12));
    // Cada triángulo con la normal hacia afuera.
    for (var t = 0; t < m.indices.length; t += 3) {
      Vector3 v(int i) => Vector3(m.positions[i * 3], m.positions[i * 3 + 1],
          m.positions[i * 3 + 2]);
      final a = v(m.indices[t]), b = v(m.indices[t + 1]), c = v(m.indices[t + 2]);
      final n = Vector3(m.normals[m.indices[t] * 3], m.normals[m.indices[t] * 3 + 1],
          m.normals[m.indices[t] * 3 + 2]);
      expect((b - a).cross(c - a).dot(n), greaterThan(0));
    }
  });

  test('el rayo pega en el piso', () {
    final w = floorWorld();
    final hit = castVoxelRay(w, Vector3(0.4, 1.0, 0.4), Vector3(0, -1, 0))!;
    expect(hit.y, 9);
    expect(hit.py, 10);
  });

  test('la parcela trae lago, pasto, árboles y briznas', () {
    final g = VoxelGenerator();
    final w = g.build();
    expect(g.lakeLevel, greaterThan(0.5));
    final counts = List.filled(VoxelMaterial.count, 0);
    var water = 0;
    for (var x = 0; x < w.sizeX; x += 3) {
      for (var z = 0; z < w.sizeZ; z += 3) {
        for (var y = 0; y < w.sizeY; y++) {
          counts[w.material(x, y, z)]++;
          if (w.water(x, y, z) > 0) water++;
        }
      }
    }
    expect(water, greaterThan(1000));
    for (final m in [
      VoxelMaterial.grass,
      VoxelMaterial.sand,
      VoxelMaterial.stone,
      VoxelMaterial.wood,
      VoxelMaterial.leaves,
      VoxelMaterial.tallGrass,
    ]) {
      expect(counts[m], greaterThan(0), reason: 'material $m');
    }
    // El lago está quieto al empezar: nada que simular.
    final sim = VoxelSim(w);
    expect(sim.pending, 0);
  }, timeout: const Timeout(Duration(minutes: 2)));
}
