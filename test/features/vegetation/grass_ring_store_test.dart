import 'dart:math';
import 'dart:typed_data';

import 'package:alas_del_reino/features/vegetation/data/grass_ring_store.dart';
import 'package:alas_del_reino/features/vegetation/data/grass_tile_data.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// El almacén del anillo da lo mismo que armar todo de nuevo, como hacía el
/// motor (`rendimiento.md` §4.10).
void main() {
  final rnd = Random(4);
  Matrix4 random() {
    final m = Matrix4.compose(
        Vector3(rnd.nextDouble() * 100, 600, rnd.nextDouble() * 100),
        Quaternion.random(rnd),
        Vector3(0.6, 1, 0.6));
    // En algunas caras del planeta la tesela sale espejada.
    if (rnd.nextInt(3) == 0) m.scaleByVector3(Vector3(-1, 1, 1));
    return m;
  }

  Float32List tile() => Float32List.fromList(
      [for (var i = 0; i < grassTileFloats; i++) rnd.nextDouble()]);

  final (cx, cy, cz) = GrassRingStore.boxCenter;
  final (hx, hy, hz) = GrassRingStore.boxHalf;
  final box = Aabb3.centerAndHalfExtents(
      Vector3(cx, cy, cz), Vector3(hx, hy, hz));

  for (final source in [false, true]) {
    test('poner, mover y quitar al azar (malla al revés: $source)', () {
      final store = GrassRingStore(sourceFlipped: source);
      final want = <int, (Float32List, Matrix4)>{};
      for (var step = 0; step < 6000; step++) {
        final id = rnd.nextInt(900);
        final m = random();
        final had = want[id];
        if (had == null) {
          final d = tile();
          store.add(id, d, m.storage);
          want[id] = (d, m);
        } else if (rnd.nextBool()) {
          store.setTransform(id, m.storage);
          want[id] = (had.$1, m);
        } else {
          store.remove(id);
          want.remove(id);
        }
      }
      expect(store.ids.toSet(), want.keys.toSet());
      expect(store.records.length, want.length * 32);
      expect(store.flipped.length, want.length);
      final planes = [
        for (var i = 0; i < 6; i++)
          Plane.normalconstant(
              Vector3.random(rnd)..sub(Vector3.all(0.5)), rnd.nextDouble() * 20),
      ];
      final flat = Float64List.fromList([
        for (final p in planes) ...[...p.normal.storage, p.constant],
      ]);
      final seen = <int>[];
      store.visible(flat, seen);
      for (var i = 0; i < store.length; i++) {
        final (d, m) = want[store.ids[i]]!;
        expect(store.slotOf(store.ids[i]), i);
        expect(store.records.sublist(i * 32, i * 32 + 32),
            [...m.storage, d[28], d[29], d[30], 1.0, ...d.sublist(16, 28)]);
        expect(store.flipped[i], source != (m.determinant() < 0) ? 1 : 0);
        final b = Aabb3.copy(box)..transform(m);
        for (var k = 0; k < 3; k++) {
          expect(store.bounds[i * 6 + k], closeTo(b.min[k], 1e-3));
          expect(store.bounds[i * 6 + 3 + k], closeTo(b.max[k], 1e-3));
        }
        final out = planes.any((p) =>
            [
              for (final x in [b.min.x, b.max.x])
                for (final y in [b.min.y, b.max.y])
                  for (final z in [b.min.z, b.max.z])
                    p.distanceToVector3(Vector3(x, y, z))
            ].reduce(max) <
            0);
        expect(seen.contains(i), !out);
      }
    });
  }
}
