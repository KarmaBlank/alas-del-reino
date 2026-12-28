import 'dart:math' as math;

import 'package:flutter_scene/src/render/light_culling.dart';
import 'package:flutter_scene/src/render/projection_params.dart';
import 'package:flutter_scene/src/render/punctual_lights.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Worldloom: la tabla de luces con un número por celda es, byte a byte, la
/// de las listas (`rendimiento.md` §10.8).
void main() {
  test('un número por celda da la misma tabla que las listas', () {
    final rng = math.Random(7);
    double r(double a) => (rng.nextDouble() * 2 - 1) * a;
    for (var run = 0; run < 300; run++) {
      final lights = [
        for (var i = 0; i < rng.nextInt(20); i++)
          () {
            final p = Vector3(r(30), r(30), r(30));
            final range = rng.nextInt(8) == 0 ? 0.0 : 0.5 + rng.nextDouble() * 25;
            return CullableLight(i * 3 + 1, lightInfluenceBounds(p, range),
                worldPosition: rng.nextInt(12) == 0 ? null : p);
          }(),
      ];
      final f = Vector3(r(1), r(1), r(1) + 0.01)..normalize();
      final right = f.cross(Vector3(0, 1, 0.1))..normalize();
      final up = right.cross(f)..normalize();
      ({List<double> d, int h, int o}) go(bool lists) {
        final x = PunctualLightBuffer.computeFroxelData(
          lights: lights,
          cameraPosition: Vector3(r(0), 1, 2),
          forward: f,
          right: right,
          up: up,
          projection: ProjectionParams(
            scaleX: 0.9,
            scaleY: 0.5,
            offsetX: 0,
            offsetY: 0,
            orthographic: run % 5 == 4,
            near: 0.1,
            far: 1000,
          ),
          maxPerFroxel: kMaxFroxelLights,
          debugLists: lists,
        );
        return (d: x.data, h: x.height, o: x.overflowedFroxels);
      }

      final a = go(true), b = go(false);
      expect(b.h, a.h);
      expect(b.o, a.o);
      expect(b.d, a.d, reason: 'vuelta $run');
    }
  });
}
