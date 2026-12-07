import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `combate.md` §4.6.1 y `criaturas.md` §4.5.4: giros fluidos, encarar al
/// blanco y el retroceso de un golpe.
void main() {
  const dt = 1 / 60;
  final quad = codexSpecies.firstWhere((s) => s.implemented && s.legCount == 4);

  CreatureBody make() {
    final b = CreatureBody(CreatureGenome(quad, 3), position: Vector3.zero());
    for (var i = 0; i < 60; i++) {
      b.step(dt);
    }
    return b;
  }

  double headingOf(Vector3 v) => math.atan2(v.x, v.z);

  test('el cuerpo gira con aceleración: sin saltos de un cuadro a otro', () {
    final b = make();
    var last = headingOf(b.forward);
    var lastRate = 0.0;
    for (var i = 0; i < 120; i++) {
      // Se le pide ir hacia atrás de golpe.
      b.desiredVelocity.setValues(0, 0, -1);
      b.step(dt);
      final h = headingOf(b.forward);
      var d = h - last;
      if (d > math.pi) d -= 2 * math.pi;
      if (d < -math.pi) d += 2 * math.pi;
      final rate = d / dt;
      final top = CreatureBody.turnTop / math.max(0.6, b.genome.size);
      expect(rate.abs(), lessThanOrEqualTo(top + 1e-4));
      // La velocidad angular cambia como mucho lo que da la aceleración
      // (salvo al frenar justo en la meta).
      if (rate.abs() > 1e-3 && lastRate.abs() > 1e-3) {
        expect((rate - lastRate).abs(),
            lessThanOrEqualTo(CreatureBody.turnAccel * dt * 2 + 1e-6));
      }
      last = h;
      lastRate = rate;
    }
  });

  test('con faceTarget encara a su blanco aunque se mueva de lado', () {
    final b = make();
    final target = b.center + Vector3(0, 0, 6);
    b.faceTarget = target;
    for (var i = 0; i < 180; i++) {
      // Rodea: de lado, hacia +X.
      b.desiredVelocity.setValues(0.8, 0, 0);
      b.step(dt);
    }
    final to = (target - b.center)..y = 0;
    final f = b.forward.clone()..y = 0;
    expect(f.normalized().dot(to.normalized()), greaterThan(0.9));
  });

  test('la cabeza no se arrastra con el cuerpo: sigue mirando lo mismo', () {
    final b = make();
    final target = b.center + Vector3(3, 0.5, 4);
    b.lookTarget = target;
    for (var i = 0; i < 60; i++) {
      b.step(dt);
    }
    // El cuerpo da un giro brusco (a su derecha, dentro del cuello).
    final before = headingOf(b.forward) + b.lookYaw;
    b.desiredVelocity.setValues(1, 0, 0.3);
    var worst = 0.0;
    for (var i = 0; i < 30; i++) {
      b.step(dt);
      final world = headingOf(b.forward) + b.lookYaw;
      worst = math.max(worst, (world - before).abs());
    }
    // La mirada en el mundo casi no se mueve (antes giraba con el cuerpo).
    expect(worst, lessThan(0.35));
  });

  test('un golpe empuja la cabeza y vuelve, sin pasarse', () {
    final b = make();
    final head0 = b.headPosition.clone();
    b.recoil(Vector3(0, 0, -1), 0.2);
    var peak = 0.0;
    for (var i = 0; i < 40; i++) {
      b.step(dt);
      peak = math.max(peak, b.recoilOffset);
    }
    expect(peak, inInclusiveRange(0.12, 0.24));
    expect(b.recoilOffset, lessThan(0.02));
    expect(b.headPosition.distanceTo(head0), lessThan(0.15));
  });
}
