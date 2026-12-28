import 'dart:math' as math;

import 'package:flutter_scene/src/render/bvh.dart';
import 'package:flutter_scene/src/render/render_scene.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

class _Item extends Fake implements RenderItem {
  _Item(this.worldBounds);
  @override
  Aabb3? worldBounds;
  @override
  int bvhNode = -1;
}

/// Worldloom: refrescar solo lo que se movió deja el árbol igual que
/// refrescarlo entero (`rendimiento.md` §10.8).
void main() {
  Aabb3 box(math.Random r) {
    final c = Vector3(r.nextDouble() * 200, r.nextDouble() * 50, r.nextDouble() * 200);
    final h = Vector3.all(0.1 + r.nextDouble() * 4);
    return Aabb3.minMax(c - h, c + h);
  }

  test('refrescar solo lo movido = refrescar todo', () {
    for (var seed = 0; seed < 20; seed++) {
      final r = math.Random(seed);
      final items = <RenderItem>[
        for (var i = 0; i < 1 + r.nextInt(300); i++) _Item(box(r)),
      ];
      final tree = Bvh.build(items);
      for (var frame = 0; frame < 30; frame++) {
        final moved = <RenderItem>[
          for (var k = 0; k < r.nextInt(12); k++) items[r.nextInt(items.length)],
        ];
        for (final m in moved) {
          (m as _Item).worldBounds = box(r);
        }
        tree.refit(moved);
        final partial = [...tree.debugBounds];
        tree.refit();
        expect(partial, tree.debugBounds, reason: '$seed/$frame');
      }
    }
  });
}
