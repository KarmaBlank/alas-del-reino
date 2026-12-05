import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import 'bird.dart';

/// Piloto del ave cuando vuela sola (`mount.md` §7): un "seguidor" con
/// aceleración limitada. Quiere ir a [target] llevando [targetVelocity]
/// (la del viajero que cae, para atraparlo), sin bajar del suelo.
///
/// Corre en el bucle de paso fijo como toda la física. Además deja en
/// [BirdState.body] la inclinación, el alabeo y el aleteo que le tocan a
/// ese movimiento, para que el dibujo salga de lo que de verdad hace.
class BirdPilot {
  BirdPilot(this.world);

  FlightWorld world;

  /// Aceleración máxima (u/s²): gira y frena firme, nunca en seco.
  static const maxAccel = 28.0;

  /// Qué tanto corrige la distancia que falta (1/s).
  static const gain = 1.5;

  /// Altura mínima sobre el suelo mientras no esté posándose.
  static const clearance = 4.0;

  void fly(
    BirdState b,
    double dt, {
    required Vector3 target,
    required Vector3 targetVelocity,
    required double maxSpeed,
    bool landing = false,
  }) {
    final s = b.body;
    final v = b.velocity;
    var up = s.position.normalized();

    final toTarget = target - s.position;
    final flat = toTarget - up * toTarget.dot(up);
    final desired = targetVelocity + toTarget * gain;
    final altitude = s.position.length - world.surfaceRadius(up);
    if (!(landing && flat.length < 8) && altitude < clearance) {
      desired.addScaled(up, (clearance - altitude) * 3);
    }
    if (desired.length > maxSpeed) desired.scale(maxSpeed / desired.length);

    final accel = desired - v;
    final most = maxAccel * dt;
    if (accel.length > most) accel.scale(most / accel.length);
    v.add(accel);
    s.position = s.position + v * dt;

    // Ni bajo tierra ni dentro de rocas y árboles.
    var dir = s.position.normalized();
    final minR = world.surfaceRadius(dir) + b.genome.groundOffset;
    if (s.position.length < minR) {
      s.position = dir * minR;
      final into = v.dot(dir);
      if (into < 0) v.addScaled(dir, -into);
    }
    final push = world.obstaclePush(s.position, b.genome.bodyRadius);
    if (push != null) s.position = s.position + push;

    // Lo que se ve: rumbo, inclinación, alabeo y aleteo según el movimiento.
    up = s.position.normalized();
    final vertical = v.dot(up);
    final horizontal = v - up * vertical;
    final hs = horizontal.length;
    var turnRate = 0.0;
    if (hs > 0.3) {
      final f = horizontal / hs;
      final before = s.forward - up * s.forward.dot(up);
      if (before.length2 > 1e-9) {
        before.normalize();
        final angle = math.atan2(before.cross(f).dot(up), before.dot(f));
        turnRate = dt > 0 ? angle / dt : 0;
      }
      s.forward = f;
    } else {
      s.forward = (s.forward - up * s.forward.dot(up))..normalize();
    }
    s
      ..mode = MotionMode.airborne
      ..speed = math.sqrt(hs * hs + vertical * vertical)
      ..climb = vertical
      ..inWater = false;
    final pitch = math.atan2(vertical, math.max(hs, 0.5)).clamp(-1.3, 1.0);
    s.pitchAngle += (pitch - s.pitchAngle) * _ease(6, dt);
    final bank = (turnRate * 0.35).clamp(-0.8, 0.8);
    s.bank += (bank - s.bank) * _ease(4, dt);
    // Aletea para subir, para frenar o si va lento; planea si baja rápido.
    final needLift = accel.dot(up) / math.max(dt, 1e-6) > 2 ||
        (hs < 5 && vertical > -2) ||
        vertical > 1;
    s.flapPower = needLift ? 3.5 : 0;
    s.lift += (s.flapPower - s.lift) * _ease(6, dt);
    s.wingPhase += dt * (s.lift > 1 ? 11 : 2.2);
    s.updraft = 0;
  }

  /// Se posa en el suelo donde está y queda esperando.
  void settle(BirdState b, {Vector3? face}) {
    final s = b.body;
    final dir = s.position.normalized();
    s
      ..position = dir * (world.surfaceRadius(dir) + b.genome.groundOffset)
      ..mode = MotionMode.grounded
      ..inWater = world.isWater(dir)
      ..speed = 0
      ..climb = 0
      ..pitchAngle = 0
      ..lift = 0
      ..flapPower = 0;
    if (face != null) {
      final f = face - s.position;
      f.addScaled(dir, -f.dot(dir));
      if (f.length2 > 1e-6) s.forward = f.normalized();
    }
    s.forward = (s.forward - dir * s.forward.dot(dir))..normalize();
    b
      ..mode = BirdMode.waiting
      ..timer = 0
      ..velocity.setZero();
  }

  static double _ease(double rate, double dt) => 1 - math.exp(-rate * dt);
}
