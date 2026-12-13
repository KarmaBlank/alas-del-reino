import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Pegado a la pared de un túnel (`picar.md` §6; pedido del dueño,
/// 2026-12-13: «al pegarme al borde del túnel me teletransporta arriba»).
/// El suelo es el de `DigController._ground` bajo tierra
/// ([DigOps.tunnelGround]; sin picado cerca, los pies) y la pared, la de
/// `_push` ([DigOps.wallPush]).
const radius = 12500.0;

/// El suelo natural, plano, 6 u sobre el mar.
const top = radius + 6;

/// El túnel: esferas de radio [tube] a lo largo de x, centro 3,5 u bajo
/// el suelo.
const tube = 1.4;
const axis = top - 3.5;

Vector3 at(double x, double z, double r) =>
    Vector3(x, radius, z).normalized() * r;

class TunnelWorld implements FlightWorld {
  TunnelWorld()
    : ops = [
        for (var k = -8; k <= 8; k++)
          DigOp.carve(at(k * 0.8, 0, axis), radius: tube),
      ];

  final List<DigOp> ops;
  FlightState? me;

  /// Con la regla vieja (sin pared y, fuera del túnel, el suelo de afuera).
  bool old = false;

  double density(Vector3 p) => DigOps.densityWith(top, p.x, p.y, p.z, ops);

  double ground(Vector3 d) {
    final s = me!;
    final p = s.position;
    // Como el controlador: la distancia al eje con [DigOps.offAxis] (con
    // |p|² − (p·d)² a radio 12 500 se pierde ~1 u²).
    final (:along, lat2: meLat2) = DigOps.offAxis(p.x, p.y, p.z, d);
    final nearMe = meLat2 < 1.0 && along > 0;
    var near = false;
    for (final op in ops) {
      final (along: a, :lat2) = DigOps.offAxis(op.x, op.y, op.z, d);
      if (a > 0 && lat2 < (op.radius + 0.05) * (op.radius + 0.05)) near = true;
    }
    final feet = p.length - const FlightTuning().groundOffset;
    final under = feet < top - 0.3;
    double dens(double r) => density(d * r);
    if (!near) return !old && nearMe && under ? feet : top;
    if (old || !nearMe || !under) {
      return DigOps.surfaceBelow(
            dens,
            nearMe ? feet + 0.35 : top + 3.6,
            top - 12,
          ) ??
          top;
    }
    return DigOps.tunnelGround(dens, feet, top - 12, inRock: density(p) > 0) ??
        top;
  }

  @override
  double get seaRadius => radius;
  @override
  double surfaceRadius(Vector3 d) => ground(d);
  @override
  double floorRadius(Vector3 d) => ground(d);
  @override
  bool isWater(Vector3 d) => false;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) {
    if (old || p.length > top - 0.3) return null;
    return DigOps.wallPush(density, p, r);
  }
}

void main() {
  /// Camina 5 s desde el fondo del túnel, de lado ([angle] 90°: derecho a
  /// la pared). Lo más alto que llegó sobre el eje y lo más lejos del eje.
  ({double rise, double side, bool grounded}) walk(
    double angle, {
    bool old = false,
    double seconds = 5,
  }) {
    final w = TunnelWorld()..old = old;
    final start = at(0, 0, 1).normalized();
    final floor0 = axis - tube;
    final s = FlightState(
      position: start * (floor0 + 0.12),
      forward: Vector3(
        math.cos(angle * math.pi / 180),
        0,
        math.sin(angle * math.pi / 180),
      ),
    );
    w.me = s;
    final p = FlightPhysics(world: w);
    // Asentarse.
    for (var i = 0; i < 60; i++) {
      p.step(s, FlightInput.none, 1 / 120);
    }
    var rise = -1e9, side = 0.0;
    var grounded = true;
    for (var i = 0; i < seconds * 120; i++) {
      p.step(s, const FlightInput(pitch: 1, boost: true), 1 / 120);
      rise = math.max(rise, s.position.length - axis);
      final d = s.position.normalized();
      side = math.max(side, (d.z * radius).abs());
      grounded &= s.isGrounded;
    }
    return (rise: rise, side: side, grounded: grounded);
  }

  test('contra la pared del túnel no sale a la superficie', () {
    // La regla vieja: sube por la curva y aparece arriba (el fallo).
    final before = walk(90, old: true);
    expect(
      before.rise,
      greaterThan(3.5 - 0.5),
      reason: 'la prueba ya no reproduce el fallo',
    );
    for (final a in const [90.0, 60.0, 30.0]) {
      final r = walk(a);
      // Dentro del túnel: los pies bajo el techo y sin salir del tubo.
      expect(r.rise, lessThan(tube - 0.3), reason: '$a°: subió ${r.rise}');
      expect(r.side, lessThan(tube), reason: '$a°: se fue ${r.side} de lado');
      expect(r.grounded, isTrue, reason: '$a°');
    }
  });

  test('a lo largo del túnel camina normal; quieto no resbala', () {
    final w = TunnelWorld();
    final s = FlightState(
      position:
          at(-3, 0.5, axis - tube + 0.2).normalized() * (axis - tube + 0.5),
      forward: Vector3(1, 0, 0),
    );
    w.me = s;
    final p = FlightPhysics(world: w);
    for (var i = 0; i < 120; i++) {
      p.step(s, FlightInput.none, 1 / 120);
    }
    final x0 = s.position.x;
    for (var i = 0; i < 240; i++) {
      p.step(s, const FlightInput(pitch: 1), 1 / 120);
    }
    // Avanzó a lo largo (≥ 2 u en 2 s).
    expect(s.position.x - x0, greaterThan(2));
    // Quieto en la cuesta del costado (z 0,5 u del eje): no se mueve.
    for (var i = 0; i < 120; i++) {
      p.step(s, FlightInput.none, 1 / 120);
    }
    var most = 0.0;
    var prev = s.position.clone();
    for (var i = 0; i < 120; i++) {
      p.step(s, FlightInput.none, 1 / 120);
      most = math.max(most, s.position.distanceTo(prev));
      prev = s.position.clone();
    }
    expect(most, lessThan(1e-4));
  });
}
