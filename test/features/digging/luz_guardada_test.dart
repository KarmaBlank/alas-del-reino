import 'package:alas_del_reino/features/digging/data/cave_v3_switch.dart';
import 'package:alas_del_reino/features/digging/data/dig_base.dart';
import 'package:alas_del_reino/features/digging/data/dig_chunk_mesher.dart';
import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `rendimiento.md` §10.13: guardar la densidad de las celdas de luz entre
/// trabajos no cambia ninguna malla, y armar secciones vecinas cuesta menos.
void main() {
  test('las mallas salen idénticas y más baratas', () {
    const config = PlanetConfig(seed: 42);
    final base = DigBase.shared(config);
    final field = caveFieldOf(config, base);
    final sea = config.radius;
    Vector3? up;
    for (var a = 20; a < 40 && up == null; a++) {
      final u = -1 + (a + 0.5) * 2 / 48, v = -1 + 25.5 * 2 / 48;
      if (base.radiusAt(0, u, v) > sea + 20) {
        up = VoxelGrid.direction(0, u, v);
      }
    }
    final e1 = up!.cross(Vector3(0, 0, 1)).normalized();
    final keys = <int>[];
    for (var a = -10; a <= 10; a++) {
      final dir = (up * sea + e1 * (a * 2.4)).normalized();
      final f = VoxelGrid.faceUv(dir);
      final k = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
      final g = base.radiusAt(f.face, f.u, f.v);
      for (final s in sectionsBetween(sea, g - 60, g - 20)) {
        keys.add(VoxelGrid.sectionKey(k, s));
      }
    }
    var solid = 0;
    for (final stride in [4, 2]) {
      final slow = Stopwatch()..start();
      final alone = [
        for (final k in keys)
          withLightCells(() => buildDigSection(base, field, k, const [], 15,
              stride: stride)),
      ];
      slow.stop();
      final fast = Stopwatch()..start();
      final kept = [
        for (final k in keys)
          buildDigChunks((
            config: config,
            caves: true,
            chunks: [
              (
                section: k,
                sides: 15,
                ops: const [],
                cave: false,
                stride: stride,
                skirt: 0
              )
            ],
          )).single,
      ];
      fast.stop();
      for (var i = 0; i < keys.length; i++) {
        final a = alone[i], b = kept[i];
        expect(b.positions, a.positions);
        expect(b.normals, a.normals);
        expect(b.colors, a.colors);
        expect(b.uvs, a.uvs);
        expect(b.indices, a.indices);
        expect(b.spots, a.spots);
        if (!a.isEmpty) solid++;
      }
      // ignore: avoid_print
      print('x$stride: ${keys.length} secciones, '
          '${(slow.elapsedMicroseconds / keys.length).round()} µs → '
          '${(fast.elapsedMicroseconds / keys.length).round()} µs');
    }
    expect(solid, greaterThan(20));
  });
}
