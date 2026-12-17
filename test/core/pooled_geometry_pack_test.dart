import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/core/gpu/pooled_geometry.dart';
// ignore: implementation_imports
import 'package:flutter_scene/src/geometry/geometry.dart'
    // ignore: invalid_use_of_internal_member
    show kUnskinnedInstancedLayout;
// ignore: implementation_imports
import 'package:flutter_scene/src/geometry/interleaved_layout.dart';
import 'package:flutter_test/flutter_test.dart';

/// El formato intercalado del pool es el mismo de flutter_scene
/// (`packUnskinned`), byte a byte.
void main() {
  test('pack == packUnskinned (con y sin atributos)', () {
    final r = math.Random(3);
    const n = 257;
    Float32List rnd(int k) =>
        Float32List.fromList([for (var i = 0; i < n * k; i++) r.nextDouble()]);
    final pos = rnd(3), nor = rnd(3), col = rnd(4), uv = rnd(2);
    for (final full in [true, false]) {
      final mine = PooledGeometry.pack(
          pos, full ? nor : null, full ? col : null, full ? uv : null);
      final theirs = InterleavedLayoutAdapter.packUnskinned(
          positions: pos,
          vertexCount: n,
          normals: full ? nor : null,
          colors: full ? col : null,
          texCoords: full ? uv : null);
      expect(mine.buffer.asUint8List(), theirs);
    }
    final box = PooledGeometry.boundsOf(pos)!;
    expect(box.min.x, greaterThanOrEqualTo(0));
    expect(box.max.x, lessThanOrEqualTo(1));
  });

  test('la ranura de instancia del vértice compacto es la de flutter_scene',
      () {
    // ignore: invalid_use_of_internal_member
    expect(PooledGeometry.instanceSlot, kUnskinnedInstancedLayout.buffers.last);
  });
}
