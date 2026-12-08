import 'dart:math' as math;

import 'package:alas_del_reino/core/math/head_aim.dart';
import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `criaturas.md` §4.5.5: la cabeza no gira a lo loco.
void main() {
  const eps = 1e-9;

  /// 60 s con metas al azar que cambian a ratos y a veces cada cuadro;
  /// ni el ángulo ni la velocidad angular pasan del tope.
  void soak(HeadAim aim, double hz, int seed) {
    final rnd = math.Random(seed);
    final l = aim.limits;
    final dt = 1 / hz;
    var wy = 0.0, wp = 0.0, hold = 0.0;
    for (var i = 0; i < (60 * hz).round(); i++) {
      hold -= dt;
      if (hold <= 0) {
        wy = (rnd.nextDouble() * 2 - 1) * math.pi * 1.2;
        wp = (rnd.nextDouble() * 2 - 1) * 1.5;
        hold = rnd.nextDouble() < 0.3 ? 0 : rnd.nextDouble() * 1.5;
      }
      final py = aim.yaw, pp = aim.pitch;
      aim.step(
        dt,
        wantYaw: wy + (rnd.nextDouble() - 0.5) * 0.2,
        wantPitch: wp,
        bodyTurn: (rnd.nextDouble() - 0.5) * 0.02,
      );
      expect(aim.yaw.abs(), lessThanOrEqualTo(l.yawMax + eps));
      expect(aim.pitch, lessThanOrEqualTo(l.pitchUp + eps));
      expect(aim.pitch, greaterThanOrEqualTo(-l.pitchDown - eps));
      expect(aim.angularSpeed, lessThanOrEqualTo(l.maxSpeed + eps));
      // Lo que se movió en el paso, sin contar el giro del cuerpo.
      final dy = aim.yaw - py, dp = aim.pitch - pp;
      expect(
        math.sqrt(dy * dy + dp * dp) / dt,
        lessThanOrEqualTo(l.maxSpeed + 0.02 / dt),
      );
    }
  }

  test('60 s de metas al azar: nunca pasa los topes, a 60, 30 y 15 Hz', () {
    for (final hz in [60.0, 30.0, 15.0, 7.0]) {
      for (final size in [0.4, 1.0, 3.0]) {
        final aim = HeadAim(const HeadLimits(yawMax: 1.4).scaled(size));
        soak(aim, hz, (hz * 10 + size * 7).round());
      }
    }
  });

  test('a 15 Hz no oscila: llega a la meta y se queda', () {
    final aim = HeadAim(const HeadLimits(yawMax: 1.4));
    for (var i = 0; i < 30; i++) {
      aim.step(1 / 15, wantYaw: 1.0);
    }
    expect(aim.yaw, closeTo(1.0, 1e-3));
    expect(aim.angularSpeed, lessThan(1e-2));
    // Sin pasarse en el camino (resorte crítico).
    final b = HeadAim(const HeadLimits(yawMax: 1.4));
    var most = 0.0;
    for (var i = 0; i < 60; i++) {
      b.step(1 / 15, wantYaw: 1.0);
      most = math.max(most, b.yaw);
    }
    expect(most, lessThanOrEqualTo(1.0 + 1e-6));
  });

  test('da lo mismo el paso: 60 Hz y 15 Hz terminan igual', () {
    final a = HeadAim(const HeadLimits(yawMax: 1.4));
    final b = HeadAim(const HeadLimits(yawMax: 1.4));
    for (var i = 0; i < 60; i++) {
      a.step(1 / 60, wantYaw: 0.8, wantPitch: 0.3);
    }
    for (var i = 0; i < 15; i++) {
      b.step(1 / 15, wantYaw: 0.8, wantPitch: 0.3);
    }
    expect(b.yaw, closeTo(a.yaw, 1e-3));
    expect(b.pitch, closeTo(a.pitch, 1e-3));
  });

  test('meta detrás que cruza ±180°: no salta de un tope al otro', () {
    final aim = HeadAim(const HeadLimits(yawMax: 1.4));
    for (var i = 0; i < 60; i++) {
      aim.step(1 / 60, wantYaw: 1.2);
    }
    // Detrás, temblando entre +179° y −179°.
    for (var i = 0; i < 300; i++) {
      final w = math.pi - 0.02 + (i.isEven ? 0 : 0.04);
      aim.step(1 / 60, wantYaw: w);
      expect(aim.yaw, greaterThan(1.0));
    }
    // Del otro lado y claramente adelante: ahora sí cambia.
    for (var i = 0; i < 120; i++) {
      aim.step(1 / 60, wantYaw: -1.0);
    }
    expect(aim.yaw, closeTo(-1.0, 1e-2));
  });

  test('dos metas que se alternan a 10 Hz no la hacen ir y venir', () {
    final aim = HeadAim(const HeadLimits(yawMax: 1.4));
    var swings = 0;
    var lastSign = 0;
    for (var i = 0; i < 600; i++) {
      final w = (i ~/ 6).isEven ? 1.1 : -1.1;
      aim.step(1 / 60, wantYaw: w);
      final s = aim.yaw > 0.5 ? 1 : (aim.yaw < -0.5 ? -1 : 0);
      if (s != 0 && s != lastSign) {
        swings++;
        lastSign = s;
      }
    }
    expect(swings, lessThanOrEqualTo(1));
  });

  test('una meta que tiembla poco no mueve la cabeza', () {
    final aim = HeadAim(const HeadLimits(yawMax: 1.4));
    for (var i = 0; i < 120; i++) {
      aim.step(1 / 60, wantYaw: 0.5);
    }
    final rnd = math.Random(4);
    var most = 0.0;
    for (var i = 0; i < 600; i++) {
      aim.step(1 / 60, wantYaw: 0.5 + (rnd.nextDouble() - 0.5) * 0.06);
      most = math.max(most, aim.angularSpeed);
    }
    expect(most, lessThan(1e-3));
  });

  test('el cuello hace parte del giro y la cabeza el resto', () {
    final aim = HeadAim(const HeadLimits(yawMax: 1.4, neckShare: 0.5));
    for (var i = 0; i < 120; i++) {
      aim.step(1 / 60, wantYaw: 1.2);
    }
    expect(aim.neckYaw, closeTo(0.6, 1e-3));
    expect(aim.headYaw, closeTo(0.6, 1e-3));
  });

  test('las grandes giran más lento, con un piso', () {
    const l = HeadLimits(yawMax: 1.4);
    expect(l.scaled(0.5).maxSpeed, l.maxSpeed);
    expect(l.scaled(4).maxSpeed, closeTo(math.pi, 1e-9));
    expect(l.scaled(100).maxSpeed, closeTo(math.pi * 0.75, 1e-9));
    expect(l.scaled(100).omega, 6);
  });

  test('criaturas a 15 Hz con metas al azar 60 s: dentro de sus topes', () {
    final picks = [
      for (final plan in BodyPlan.values)
        if (plan != BodyPlan.bird)
          ...codexSpecies.where((s) => s.implemented && s.plan == plan).take(1),
    ];
    expect(picks, isNotEmpty);
    for (final s in picks) {
      for (final hz in [60.0, 15.0]) {
        final b = CreatureBody(CreatureGenome(s, 2), position: Vector3.zero());
        final l = b.headLimits;
        final rnd = math.Random(s.name.hashCode);
        var hold = 0.0;
        final dt = 1 / hz;
        for (var i = 0; i < (60 * hz).round(); i++) {
          hold -= dt;
          if (hold <= 0) {
            final a = rnd.nextDouble() * 2 * math.pi;
            b.lookTarget = rnd.nextDouble() < 0.15
                ? null
                : b.center +
                      Vector3(
                            math.sin(a),
                            rnd.nextDouble() * 2 - 1,
                            math.cos(a),
                          ) *
                          (1 + rnd.nextDouble() * 6);
            b.desiredVelocity.setValues(
              rnd.nextDouble() < 0.5 ? 0 : rnd.nextDouble() - 0.5,
              0,
              rnd.nextDouble() - 0.5,
            );
            hold = rnd.nextDouble() * 1.2;
          }
          b.step(dt);
          expect(b.lookYaw.abs(), lessThanOrEqualTo(l.yawMax + eps));
          expect(b.lookPitch, lessThanOrEqualTo(l.pitchUp + eps));
          expect(b.lookPitch, greaterThanOrEqualTo(-l.pitchDown - eps));
          expect(
            b.headAim.angularSpeed,
            lessThanOrEqualTo(l.maxSpeed + eps),
            reason: '${s.name} a $hz Hz',
          );
        }
      }
    }
  });
}
