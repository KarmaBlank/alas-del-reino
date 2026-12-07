import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/liquid/data/liquid_mesher.dart';
import 'package:alas_del_reino/features/liquid/data/planet_liquid_terrain.dart';
import 'package:alas_del_reino/features/liquid/domain/liquid_sim.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:flutter_test/flutter_test.dart';

import 'toy_terrain.dart';

void main() {
  test('un laguito: tapas arriba y nada de cascada', () {
    final t = ToyTerrain();
    for (var i = 0; i < 3; i++) {
      for (var j = 0; j < 3; j++) {
        t.dug.add(cell(i, j, 0));
      }
    }
    final s = LiquidSim(t)..pour(cell(1, 1, 0), 9 * 64);
    s.runTicks(50);
    final m = buildLiquidMesh(LiquidSim.chunkOf(cell(0, 0, 0)), s, 12500);
    expect(m.isEmpty, isFalse);
    var tops = 0, falls = 0;
    for (var v = 3; v < m.colors.length; v += 4) {
      if (m.colors[v] == LiquidFace.top) tops++;
      if (m.colors[v] == LiquidFace.fall) falls++;
    }
    expect(tops, 9 * 4); // 9 tapas de 4 vértices
    expect(falls, 0);
    expect(m.feet, isEmpty);
    // Relativa al origen: nada lejos (precisión a radio 12 500).
    for (final x in m.positions) {
      expect(x.abs(), lessThan(5));
    }
  });

  test('agua que cae: cortina de cascada con pie', () {
    final t = ToyTerrain()..stone = true;
    for (var l = 1; l <= 5; l++) {
      t.placed.add(cell(0, 0, l));
    }
    final s = LiquidSim(t)..pour(cell(1, 0, 5), 64);
    s.runTicks(1); // a medio caer
    final m = buildLiquidMesh(LiquidSim.chunkOf(cell(1, 0, 4)), s, 12500);
    var falls = 0;
    for (var v = 3; v < m.colors.length; v += 4) {
      if (m.colors[v] == LiquidFace.fall) falls++;
    }
    expect(falls, greaterThan(0));
  });

  test('el planeta: el mar es fuente y la tierra firme no', () {
    final sampler = TerrainSampler(const PlanetConfig(seed: 7));
    final t = PlanetLiquidTerrain(sampler, (_) => null);
    var sea = 0, land = 0;
    for (var k = 0; k < 400; k++) {
      final col = VoxelGrid.columnKey(
          k % 6, 3000 + k * 317 % 120000, 9000 + k * 7919 % 110000);
      final st = t.sourceTop(col);
      final top = t.naturalTop(col);
      if (st != null) {
        sea++;
        expect(t.soaks(VoxelGrid.cellKey(col, top)), isFalse);
      } else {
        land++;
        // Lo de arriba de lo natural es aire; lo de abajo, sólido.
        expect(t.solid(VoxelGrid.cellKey(col, top)), isTrue);
        expect(t.solid(VoxelGrid.cellKey(col, top + 1)), isFalse);
      }
    }
    expect(sea, greaterThan(0));
    expect(land, greaterThan(0));
  });
}
