import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/data/dig_chunk_mesher.dart';
import 'package:alas_del_reino/features/digging/domain/dig_materials.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ores.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Las menas (`picar.md` §14): vetas de cobre y hierro y racimos de
/// cristal en la piedra, iguales en todas las máquinas, más ricas hondo y
/// junto a las cuevas.
void main() {
  test('los códigos que se guardan no cambian', () {
    expect(DigMaterial.clay.index, 7);
    expect(DigMaterial.copper.index, 8);
    expect(DigMaterial.iron.index, 9);
    expect(DigMaterial.crystal.index, 10);
    final op = DigOp.add(Vector3(0, 12500, 0), DigMaterial.crystal);
    expect(DigOp.fromList(op.toList()), op);
  });

  test('golpes, lo que dan y color propio', () {
    expect(DigRules.hits(DigMaterial.copper), 4);
    expect(DigRules.hits(DigMaterial.iron), 5);
    expect(DigRules.hits(DigMaterial.crystal), 3);
    expect(DigRules.yieldOf(DigMaterial.copper), 'mena_cobre');
    expect(DigRules.yieldOf(DigMaterial.iron), 'mena_hierro');
    expect(DigRules.yieldOf(DigMaterial.crystal), 'cristal');
    const top = LinearColor(0.2, 0.4, 0.1);
    final stone = DigRules.color(DigMaterial.stone, top);
    for (final m in [DigMaterial.copper, DigMaterial.iron, DigMaterial.crystal]) {
      expect(DigRules.isRock(m), isTrue);
      final c = DigRules.color(m, top);
      final diff = (c.$1 - stone.$1).abs() +
          (c.$2 - stone.$2).abs() +
          (c.$3 - stone.$3).abs();
      expect(diff, greaterThan(0.2), reason: '$m se confunde con la piedra');
    }
    expect(DigRules.isRock(DigMaterial.soil), isFalse);
  });

  test('deterministas por semilla y punto', () {
    var same = 0, differ = 0;
    for (var k = 0; k < 2000; k++) {
      final x = k * 0.37, y = 12500.0 + k % 7, z = k * 0.11;
      final a = DigOres.at(7, x, y, z, 6);
      expect(DigOres.at(7, x, y, z, 6), a);
      if (a == DigOres.at(8, x, y, z, 6)) {
        same++;
      } else {
        differ++;
      }
    }
    expect(differ, greaterThan(50));
    expect(same, greaterThan(differ));
  });

  test('ninguna arriba; más ricas hondo; hierro y cristal solo hondo', () {
    for (final m in [DigMaterial.copper, DigMaterial.iron, DigMaterial.crystal]) {
      expect(DigOres.share(7, m, 0.5), 0);
    }
    // Hierro y cristal: bolsas con el centro desde 2 u (§15.2) y radio
    // ≤ 0,9 u; las vetas de hierro, desde 4 u.
    expect(DigOres.share(7, DigMaterial.iron, 1.05), 0);
    expect(DigOres.share(7, DigMaterial.crystal, 1.05), 0);
    final copper2 = DigOres.share(7, DigMaterial.copper, 2);
    final copper11 = DigOres.share(7, DigMaterial.copper, 11);
    expect(copper2, inInclusiveRange(0.02, 0.08));
    expect(copper11, greaterThan(copper2));
    final iron10 = DigOres.share(7, DigMaterial.iron, 10);
    expect(iron10, inInclusiveRange(0.04, 0.14));
    // El cristal, más raro que el metal.
    final crystal10 = DigOres.share(7, DigMaterial.crystal, 10);
    expect(crystal10, inInclusiveRange(0.01, 0.07));
    expect(crystal10, lessThan(iron10));
  });

  test('junto a una cueva hay más', () {
    var plain = 0, cave = 0;
    for (var k = 0; k < 6000; k++) {
      final x = k * 0.53, y = 12500.0 + (k % 31) * 0.4, z = k * 0.29;
      if (DigOres.at(3, x, y, z, 5) != null) plain++;
      if (DigOres.at(3, x, y, z, 5, cave: 1) != null) cave++;
    }
    expect(cave, greaterThan(plain * 1.3));
  });

  test('solo la piedra natural es mena: lo sumado y la tierra no', () {
    var found = false;
    for (var k = 0; k < 4000 && !found; k++) {
      final x = k * 0.41, y = 12500.0, z = k * 0.17;
      final m = DigOres.refine(7, DigMaterial.stone, false, x, y, z, 8);
      if (m != DigMaterial.stone) {
        found = true;
        expect(DigOres.refine(7, DigMaterial.stone, true, x, y, z, 8),
            DigMaterial.stone);
        expect(DigOres.refine(7, DigMaterial.soil, false, x, y, z, 8),
            DigMaterial.soil);
      }
    }
    expect(found, isTrue);
  });

  test('las vetas se ven en la pared de un pozo hondo', () {
    final base = DigBase.of(const PlanetConfig(seed: 42));
    final chunk = VoxelGrid.chunkKey(2, 3000, 3100);
    final face = VoxelGrid.faceOfChunk(chunk);
    final i = VoxelGrid.ciOf(chunk) * VoxelGrid.chunk + 8;
    final j = VoxelGrid.cjOf(chunk) * VoxelGrid.chunk + 8;
    final dir = VoxelGrid.columnDirection(VoxelGrid.columnKey(face, i, j));
    final f = VoxelGrid.faceUv(dir);
    final top = base.radiusAt(f.face, f.u, f.v);
    // Un pozo de 1,1 u de radio hasta 10 u.
    final ops = [
      for (var k = 0; k < 40; k++)
        DigOp.carve(dir * (top - 0.3 - 0.25 * k), radius: 1.1),
    ];
    final m = buildDigChunk(base, chunk, ops, 0);
    final colors = <DigMaterial, (double, double, double)>{
      for (final o in [DigMaterial.copper, DigMaterial.iron, DigMaterial.crystal])
        o: DigRules.color(o, const LinearColor(0, 0, 0)),
    };
    var ore = 0;
    for (var k = 0; k < m.colors.length ~/ 4; k++) {
      final c = (m.colors[k * 4], m.colors[k * 4 + 1], m.colors[k * 4 + 2]);
      for (final o in colors.values) {
        if ((c.$1 - o.$1).abs() < 1e-3 &&
            (c.$2 - o.$2).abs() < 1e-3 &&
            (c.$3 - o.$3).abs() < 1e-3) {
          ore++;
        }
      }
    }
    expect(ore, greaterThan(5));
  });
}
