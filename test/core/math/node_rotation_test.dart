import 'dart:math' as math;

import 'package:alas_del_reino/core/math/node_rotation.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  test('rotateLikeNode gira como Matrix4.compose (rotated, al revés)', () {
    final rng = math.Random(11);
    Vector3 any() => Vector3(
      rng.nextDouble() - 0.5,
      rng.nextDouble() - 0.5,
      rng.nextDouble() - 0.5,
    );
    for (var i = 0; i < 40; i++) {
      final q = Quaternion.axisAngle(any()..normalize(), rng.nextDouble() * 3);
      final v = any();
      final node = Matrix4.compose(Vector3.zero(), q, Vector3.all(1));
      expect(
        rotateLikeNode(q, v).distanceTo(node.transformed3(v.clone())),
        lessThan(1e-5),
      );
      // rotated gira con el conjugado: por eso no se mezcla con nodos.
      expect(
        q.rotated(v).distanceTo(rotateLikeNode(q.conjugated(), v)),
        lessThan(1e-5),
      );
    }
  });
}
