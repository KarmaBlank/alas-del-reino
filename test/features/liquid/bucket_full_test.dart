import 'dart:math' as math;

import 'package:alas_del_reino/features/liquid/domain/bucket_slosh.dart';
import 'package:alas_del_reino/features/liquid/domain/liquid_items.dart';
import 'package:alas_del_reino/features/resources/data/resource_meshes.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  group('balde abierto (water.md §12.4)', () {
    test('las caras miran afuera: paredes, adentro hacia el centro', () {
      final m = ResourceMeshes.held(LiquidItems.balde)!;
      final p = m.positions, n = m.normals;
      var outer = 0, inner = 0, wrong = 0;
      for (var i = 0; i < p.length; i += 9) {
        // El centro del triángulo y su normal.
        final c = Vector3(
          (p[i] + p[i + 3] + p[i + 6]) / 3,
          (p[i + 1] + p[i + 4] + p[i + 7]) / 3,
          (p[i + 2] + p[i + 5] + p[i + 8]) / 3,
        );
        final nn = Vector3(n[i], n[i + 1], n[i + 2]);
        final rad = math.sqrt(c.x * c.x + c.z * c.z);
        if (nn.y.abs() > 0.9) continue; // tapas y fondos
        if (c.y > -ResourceMeshes.bucketRim + 0.002) continue; // el asa
        if (rad < 0.0185) {
          inner++;
          if (nn.x * c.x + nn.z * c.z > 0) wrong++;
        } else {
          outer++;
          if (nn.x * c.x + nn.z * c.z < 0) wrong++;
        }
      }
      expect(outer, greaterThan(0));
      expect(inner, greaterThan(0));
      expect(wrong, 0);
    });

    test('el agua va adentro, bajo el borde y cabe entre las paredes', () {
      expect(ResourceMeshes.bucketWaterAt, greaterThan(ResourceMeshes.bucketRim));
      final w = ResourceMeshes.bucketWater().positions;
      for (var i = 0; i < w.length; i += 3) {
        expect(math.sqrt(w[i] * w[i] + w[i + 2] * w[i + 2]),
            lessThan(ResourceMeshes.bucketInner));
        expect(w[i + 1], 0);
      }
    });
  });

  group('chapoteo', () {
    final up = Vector3(0, 1, 0);

    test('quieto queda nivelado', () {
      final s = BucketSlosh();
      for (var k = 0; k < 120; k++) {
        s.step(1 / 60, Vector3(0, 1, 0), up);
      }
      expect(s.lean.length, lessThan(1e-9));
      expect(s.surfaceNormal(up, up).distanceTo(up), lessThan(1e-9));
    });

    test('al arrancar se ladea hacia atrás, se mece y se calma', () {
      final s = BucketSlosh();
      final at = Vector3(0, 1, 0);
      // Quieto, luego acelera hacia +X un rato y sigue a velocidad pareja.
      var v = 0.0, maxBack = 0.0, crossings = 0;
      var prev = 0.0;
      for (var k = 0; k < 240; k++) {
        if (k > 10 && k < 25) v += 4 / 60;
        at.x += v / 60;
        s.step(1 / 60, at, up);
        maxBack = math.min(maxBack, s.lean.x);
        if (k > 25 && (s.lean.x > 0) != (prev > 0)) crossings++;
        prev = s.lean.x;
      }
      expect(maxBack, lessThan(-0.05)); // hacia atrás
      expect(crossings, greaterThan(0)); // se mece
      expect(s.lean.length, lessThan(0.01)); // y se calma (4 s)
      expect(s.lean.y, closeTo(0, 1e-9)); // siempre de lado
    });

    test('nunca pasa el tope ni atraviesa las paredes', () {
      final s = BucketSlosh();
      final at = Vector3.zero();
      for (var k = 0; k < 60; k++) {
        at.x += (k.isEven ? 1 : -1) * 0.5;
        s.step(1 / 60, at, up);
        expect(s.lean.length, lessThanOrEqualTo(BucketSlosh.maxLean + 1e-9));
      }
      // Con el balde inclinado (echando), el agua no se aparta del eje
      // más que el tope.
      final axis = Vector3(1, 1, 0)..normalize();
      final n = s.surfaceNormal(axis, up);
      expect(math.acos(n.dot(axis).clamp(-1.0, 1.0)),
          lessThanOrEqualTo(BucketSlosh.maxFromAxis + 1e-6));
    });
  });
}
