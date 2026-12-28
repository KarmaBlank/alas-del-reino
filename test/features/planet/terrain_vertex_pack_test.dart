import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/data/terrain_patch_builder.dart';
import 'package:alas_del_reino/features/planet/data/terrain_vertex_pack.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:flutter_test/flutter_test.dart';

/// El vértice compacto del terreno (`rendimiento.md` §7.4): 32 B, y lo
/// que el shader desarma es lo que se armó.
void main() {
  const config = PlanetConfig(seed: 42);
  final sampler = TerrainSampler(config);

  test('normales, color y alfa sobreviven al empaque', () {
    // Un parche de verdad (con relieve y la falda) y, además, normales al
    // azar en toda la esfera (también las de abajo, z < 0).
    final key = const PatchKey(2, 9, 300, 211);
    final m = buildTerrainPatch(sampler, key, 16);
    final rng = math.Random(5);
    final extra = 500;
    final n = m.vertexCount + extra;
    final pos = Float32List(n * 3)..setAll(0, m.positions);
    final nor = Float32List(n * 3)..setAll(0, m.normals);
    final col = Float32List(n * 4)..setAll(0, m.colors);
    for (var v = m.vertexCount; v < n; v++) {
      final x = rng.nextDouble() * 2 - 1, y = rng.nextDouble() * 2 - 1;
      final z = rng.nextDouble() * 2 - 1;
      final l = math.sqrt(x * x + y * y + z * z);
      nor.setAll(v * 3, [x / l, y / l, z / l]);
      col.setAll(v * 4, [rng.nextDouble(), rng.nextDouble(), rng.nextDouble(),
        rng.nextBool() ? 1.0 : 0.0]);
    }
    final packed = TerrainVertexPack.pack(pos, nor, col, null);
    expect(packed.length, n * TerrainVertexPack.floatsPerVertex);
    var worstDeg = 0.0, worstColor = 0.0;
    for (var v = 0; v < n; v++) {
      final u = TerrainVertexPack.unpack(packed, v);
      // La posición, tal cual.
      for (var c = 0; c < 3; c++) {
        expect(packed[v * 8 + c], pos[v * 3 + c]);
      }
      // Enteros exactos en un float32 y la marca.
      for (var c = 3; c < 6; c++) {
        expect(packed[v * 8 + c], packed[v * 8 + c].roundToDouble());
        expect(packed[v * 8 + c], lessThan(1 << 24));
      }
      expect(packed[v * 8 + 5], greaterThan(1000000));
      final dot = u.normal[0] * nor[v * 3] +
          u.normal[1] * nor[v * 3 + 1] +
          u.normal[2] * nor[v * 3 + 2];
      worstDeg =
          math.max(worstDeg, math.acos(dot.clamp(-1.0, 1.0)) * 180 / math.pi);
      for (var c = 0; c < 3; c++) {
        worstColor = math.max(worstColor,
            (u.color[c] - col[v * 4 + c].clamp(0.0, 1.0)).abs());
      }
      expect(u.color[3], col[v * 4 + 3] > 0.5 ? 1 : 0);
    }
    // ignore: avoid_print
    print('peor normal ${worstDeg.toStringAsFixed(3)}°, '
        'peor color ${worstColor.toStringAsFixed(5)}');
    expect(worstDeg, lessThan(0.1));
    expect(worstColor, lessThanOrEqualTo(0.5 / 4095 + 1e-6));
    // Los colores del terreno ya están en 0..1 (no se recorta nada).
    for (final c in m.colors) {
      expect(c, inInclusiveRange(0, 1));
    }
  });

  test('sin hundidos, los índices son los de la rejilla compartida', () {
    final key = const PatchKey(2, 9, 300, 211);
    for (final res in [8, 16, 64]) {
      final m = buildTerrainPatch(sampler, key, res);
      expect(m.sharedIndices, isTrue);
      expect(m.indices, terrainPatchIndices(res));
    }
  });

  test('con hundidos, índices propios (sin los triángulos hundidos)', () {
    final key = const PatchKey(2, 9, 300, 211);
    final chunk = VoxelGrid.chunkAtUv(
        2, key.u0 + key.size / 2, key.v0 + key.size / 2);
    final m = buildTerrainPatch(sampler, key, 64, sinkChunks: {chunk});
    expect(m.sharedIndices, isFalse);
    // Sin contar la falda de lo hundido (`cuevas_v2.md` §13.12), cuyos
    // vértices van al final.
    const own = 65 * 65 + 4 * 64;
    var ground = 0;
    for (var t = 0; t < m.indices.length; t += 3) {
      if (m.indices.sublist(t, t + 3).every((v) => v < own)) ground += 3;
    }
    expect(ground, lessThan(terrainPatchIndices(64).length));
    expect(m.indices.length, greaterThan(ground));
  });
}
