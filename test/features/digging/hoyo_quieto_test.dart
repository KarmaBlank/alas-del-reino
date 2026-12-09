import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:alas_del_reino/features/digging/domain/dig_materials.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Parado quieto en lo picado (`picar.md` §6, 2026-12-09: «me meto en el
/// hoyito que hice, empiezo a temblar muchísimo»): el suelo es el de la
/// densidad, como `DigController` (cerca del viajero, la primera
/// superficie bajo sus pies + 0,35 u), en una ladera suave.
const radius = 12500.0;

class DigWorld implements FlightWorld {
  DigWorld(this.ops, {this.slope = 0.1});
  final List<DigOp> ops;
  final double slope;
  FlightState? me;

  double base(Vector3 d) => radius + d.x / d.y * radius * slope;

  double ground(Vector3 d) {
    final b = base(d);
    final s = me;
    // Como `DigController._ground`: cerca del viajero, bajo sus pies.
    var from = b + 3.6;
    if (s != null) {
      final p = s.position;
      final along = p.dot(d);
      if (p.length2 - along * along < 1.0) {
        from = p.length - const FlightTuning().groundOffset + 0.35;
      }
    }
    return DigOps.surfaceBelow(
            (r) => DigOps.densityWith(b, d.x * r, d.y * r, d.z * r, ops),
            from,
            b - 3) ??
        b;
  }

  @override
  double get seaRadius => radius - 10;
  @override
  double surfaceRadius(Vector3 d) => ground(d);
  @override
  double floorRadius(Vector3 d) => ground(d);
  @override
  bool isWater(Vector3 d) => false;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) => null;
}

Vector3 at(double x, double z, double r) =>
    Vector3(x, radius, z).normalized() * r;

void main() {
  /// Llega caminando desde 1,5 u, se para en (0, 0) y se queda 3 s:
  /// cuánto se mueve el último segundo.
  double settle(List<DigOp> ops, {double slope = 0.1}) {
    final w = DigWorld(ops, slope: slope);
    final start = Vector3(-1.5, radius, 0).normalized();
    final s = FlightState(
      position: start * (w.ground(start) + 0.12),
      forward: Vector3(1, 0, 0),
    );
    w.me = s;
    final p = FlightPhysics(world: w);
    // Camina hasta el centro.
    for (var i = 0; i < 600 && s.position.x < 0; i++) {
      p.step(s, const FlightInput(pitch: 0.5), 1 / 120);
    }
    for (var i = 0; i < 240; i++) {
      p.step(s, FlightInput.none, 1 / 120);
    }
    var most = 0.0;
    var prev = s.position.clone();
    for (var i = 0; i < 120; i++) {
      p.step(s, FlightInput.none, 1 / 120);
      most = math.max(most, s.position.distanceTo(prev));
      prev = s.position.clone();
    }
    expect(s.isGrounded, isTrue);
    // Llegó: está en lo picado, no se quedó en el borde.
    expect(s.position.x.abs(), lessThan(0.3));
    final d = s.position.normalized();
    if (ops.first.kind == DigOpKind.dig) {
      expect(w.ground(d), lessThan(w.base(d) - 0.1));
    }
    return most;
  }

  final c = at(0, 0, radius);
  test('quieto en un cráter de un golpe', () {
    expect(settle([DigOp.dig(c + c.normalized() * -0.08)]), lessThan(1e-4));
  });

  test('quieto en un hoyo hondo (8 golpes)', () {
    final ops = [
      for (var k = 0; k < 8; k++)
        DigOp.dig(c + c.normalized() * (-0.08 - k * 0.25)),
    ];
    expect(settle(ops), lessThan(1e-4));
  });

  test('quieto en una zanja de 6 golpes', () {
    final ops = [
      for (var k = 0; k < 6; k++)
        DigOp.dig(at(-0.75 + k * 0.3, 0, radius - 0.08)),
    ];
    expect(settle(ops), lessThan(1e-4));
  });

  test('quieto sobre un montículo y sobre lo aplanado', () {
    expect(settle([DigOp.add(c, DigMaterial.soil)]), lessThan(1e-4));
    expect(settle([DigOp.flat(c, radius - 0.2)], slope: 0.27),
        lessThan(1e-4));
  });
}
