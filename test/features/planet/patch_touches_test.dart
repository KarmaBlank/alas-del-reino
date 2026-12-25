import 'dart:math';

import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:alas_del_reino/features/planet/presentation/planet_renderer.dart';
import 'package:flutter_test/flutter_test.dart';

/// Buscar los trozos de un parche da lo mismo que recorrerlos todos
/// (`rendimiento.md` §4.9).
void main() {
  bool slow(PatchKey k, Set<int> chunks) {
    const w = 2 / VoxelGrid.chunks;
    return chunks.any((c) {
      final u = -1 + VoxelGrid.ciOf(c) * w, v = -1 + VoxelGrid.cjOf(c) * w;
      return VoxelGrid.faceOfChunk(c) == k.face &&
          u + w > k.u0 &&
          u < k.u0 + k.size &&
          v + w > k.v0 &&
          v < k.v0 + k.size;
    });
  }

  test('al azar y en los bordes de la cara', () {
    final rnd = Random(3);
    const n = VoxelGrid.chunks;
    var yes = 0, no = 0;
    for (var round = 0; round < 400; round++) {
      final ci = [0, n - 1, rnd.nextInt(n)][round % 3];
      final cj = [n - 1, rnd.nextInt(n), 0][round % 3];
      final spread = 1 + rnd.nextInt(40);
      final chunks = {
        for (var i = 0; i < 1 + rnd.nextInt(300); i++)
          VoxelGrid.chunkKey(
              rnd.nextInt(8) == 0 ? 3 : 2,
              (ci + rnd.nextInt(2 * spread) - spread).clamp(0, n - 1),
              (cj + rnd.nextInt(2 * spread) - spread).clamp(0, n - 1)),
      };
      for (var level = 0; level < 10; level++) {
        final side = 1 << level;
        final x = ci * side ~/ n, y = cj * side ~/ n;
        for (var dx = -2; dx <= 2; dx++) {
          final k = PatchKey(2, level, (x + dx).clamp(0, side - 1),
              (y + rnd.nextInt(5) - 2).clamp(0, side - 1));
          final want = slow(k, chunks);
          want ? yes++ : no++;
          expect(TerrainRenderer.patchTouches(k, chunks), want);
        }
      }
    }
    expect(yes, greaterThan(1000));
    expect(no, greaterThan(1000));
  });
}
