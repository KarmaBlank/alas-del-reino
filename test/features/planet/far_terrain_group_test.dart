import 'dart:typed_data';

import 'package:alas_del_reino/features/planet/data/terrain_patch_builder.dart';
import 'package:alas_del_reino/features/planet/presentation/far_terrain_group.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('los índices del grupo apuntan a los vértices de su parche '
      '(rendimiento.md §9.10)', () {
    const res = 8, verts = (res + 1) * (res + 1) + 4 * res;
    final one = terrainPatchIndices(res);
    final all = FarTerrainGroup.repeatedIndices(one, verts, 3);
    expect(all.length, one.length * 3);
    for (var p = 0; p < 3; p++) {
      final part = Uint32List.sublistView(
          all, p * one.length, (p + 1) * one.length);
      for (var i = 0; i < one.length; i++) {
        expect(part[i], one[i] + p * verts);
      }
      expect(part.every((v) => v >= p * verts && v < (p + 1) * verts), isTrue);
    }
  });
}
