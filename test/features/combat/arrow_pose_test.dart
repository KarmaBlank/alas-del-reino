import 'dart:math' as math;

import 'package:alas_del_reino/features/combat/domain/bow.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Dueño, 2026-12-15: «a veces queda clavada pero girada en vertical».
/// 20 tiros desde varios ángulos a una diana: la clavada apunta siempre
/// como la velocidad del impacto y las plumas (+Y) quedan del lado de
/// arriba del planeta, sin giro al azar.
void main() {
  const r = 1000.0;
  final center = Vector3(0, r + 0.5, 0);

  test('20 tiros: la clavada mira como la velocidad del impacto, sin voltearse',
      () {
    final f = ArrowFlight();
    final rand = math.Random(3);
    var shots = 0;
    for (var i = 0; i < 20; i++) {
      final yaw = i / 20 * 2 * math.pi;
      final dist = 3 + rand.nextDouble() * 15;
      final lift = rand.nextDouble() * 2.5 - 0.3;
      final from = center +
          Vector3(math.cos(yaw) * dist, lift, math.sin(yaw) * dist);
      final draw = 0.85 + 0.15 * (i % 3) / 2;
      f.shoot(from, ArrowFlight.aimFor(from, center, draw), draw);
      ArrowHit? hit;
      for (var k = 0; k < 600 && hit == null; k++) {
        final hits = f.step(1 / 60,
            ground: (_) => r,
            targets: [(key: 'diana', center: center, radius: 0.3)]);
        if (hits.isNotEmpty) hit = hits.first;
      }
      expect(hit, isNotNull, reason: 'tiro $i');
      expect(hit!.key, 'diana', reason: 'tiro $i: ${hit.at} draw $draw dist $dist lift $lift');
      shots++;
      final a = hit.arrow;
      final v = a.velocity.normalized();
      final q = ArrowPose.rotation(a.velocity, a.position);
      final m = q.asRotationMatrix();
      final z = m.transformed(Vector3(0, 0, 1));
      final y = m.transformed(Vector3(0, 1, 0));
      expect(z.dot(v), closeTo(1, 1e-6), reason: 'tiro $i: la punta');
      // Las plumas, del lado de arriba (nunca volteadas).
      final up = a.position.normalized();
      expect(y.dot(up), greaterThanOrEqualTo(-1e-9), reason: 'tiro $i');
      expect(y.dot(z), closeTo(0, 1e-6));
      // Siempre igual para la misma entrada (no se recalcula distinto).
      final again = ArrowPose.rotation(a.velocity.clone(), a.position.clone());
      expect(again.asRotationMatrix().transformed(Vector3(0, 1, 0)).distanceTo(y),
          lessThan(1e-9));
      // Clavada no cambia: otro paso la deja igual.
      final before = a.velocity.clone();
      f.step(1 / 60, ground: (_) => r);
      expect(a.velocity, before);
    }
    expect(shots, 20);
  });

  test('vertical (hacia abajo) no se rompe', () {
    final at = Vector3(0, r, 0);
    final q = ArrowPose.rotation(Vector3(0, -1, 0), at);
    expect(q.asRotationMatrix().transformed(Vector3(0, 0, 1)).y,
        closeTo(-1, 1e-6));
  });
}
