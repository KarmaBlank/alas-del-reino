import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import '../flight/flight_physics_test.dart' show FakeWorld, radius;

const _dt = 1 / 60;

/// Una montura de agua montada en mar hondo (10 u): la física del jinete
/// y el cuerpo llevado como en `CreatureController._carry` (resorte a la
/// silla con lo vertical, salto bajo el jinete a más de 3 u y la cara
/// hacia donde mira el jinete).
class _Ridden {
  _Ridden(SpeciesDef s)
    : g = CreatureGenome(s, 1),
      tuning = MountTuning.forGenome(CreatureGenome(s, 1))! {
    physics = FlightPhysics(
      world: FakeWorld(ground: -10),
      tuning: tuning,
      canFly: false,
    );
    rider = FlightState(
      position: Vector3(0, radius + tuning.groundOffset, 0),
      forward: Vector3(0, 0, 1),
    )..inWater = true;
    final seat = MountTuning.saddleHeight(g);
    body = CreatureBody(
      g,
      position: rider.position - Vector3(0, seat, 0),
      ground: LocalGround(point: Vector3(0, radius - 10, 0), waterHeight: 10),
    );
    // Que se acomode bajo el jinete.
    for (var i = 0; i < 120; i++) {
      carry();
      body.step(_dt);
    }
  }

  final CreatureGenome g;
  final FlightTuning tuning;
  late final FlightPhysics physics;
  late final FlightState rider;
  late final CreatureBody body;

  double get seat => MountTuning.saddleHeight(g);

  /// Lo que falta para que la silla quede bajo el jinete (u).
  Vector3 get gap {
    final up = rider.position.normalized();
    return (rider.position - up * seat) - body.saddleSpine;
  }

  void carry() {
    final up = rider.position.normalized();
    final err = gap;
    if (err.length > 3) {
      body.teleport(body.center + err);
      return;
    }
    final fwd = rider.forward - up * rider.forward.dot(up);
    if (fwd.length2 > 1e-8) fwd.normalize();
    body
      ..ridden = true
      ..desiredVelocity.setFrom(rider.velocity + err * 6)
      ..faceTarget = body.center + rider.forward * 10
      ..lookTarget = body.headPosition + fwd * 5;
  }

  void step(FlightInput input) {
    physics.step(rider, input, _dt);
    carry();
    body.step(_dt);
  }
}

/// `criaturas.md` §7.3.8: montada en el agua no gira sola y, con C,
/// bucea con el jinete.
void main() {
  final water = [
    for (final s in codexSpecies)
      if (s.implemented && s.rideable && s.mount == MountKind.water) s,
  ];

  test('hay acuáticas montables y las anfibias no bucean', () {
    expect(water, isNotEmpty);
    for (final s in codexSpecies.where(
      (s) => s.mount == MountKind.amphibious,
    )) {
      expect(
        MountTuning.forGenome(CreatureGenome(s, 1))!.surfaceDive,
        isFalse,
        reason: s.name,
      );
    }
  });

  for (final s in water) {
    test('${s.name}: montada y sin tocar nada, 30 s quieta', () {
      final r = _Ridden(s);
      final f0 = r.body.forward.clone();
      final r0 = r.rider.forward.clone();
      var worst = 0.0;
      for (var i = 0; i < 30 * 60; i++) {
        r.step(const FlightInput());
        final f = r.body.forward;
        worst = math.max(worst, math.acos(f.dot(f0).clamp(-1.0, 1.0)));
      }
      final riderTurn = math.acos(r.rider.forward.dot(r0).clamp(-1.0, 1.0));
      expect(riderTurn, lessThan(5 * math.pi / 180), reason: s.name);
      expect(worst, lessThan(5 * math.pi / 180), reason: s.name);
    });

    test('${s.name}: montado, C bucea con la criatura', () {
      final r = _Ridden(s);
      final top0 = r.rider.position.length;
      var worstGap = 0.0;
      for (var i = 0; i < 4 * 60; i++) {
        r.step(const FlightInput(descend: true));
        worstGap = math.max(worstGap, r.gap.length);
      }
      expect(r.rider.mode, MotionMode.diving, reason: s.name);
      expect(top0 - r.rider.position.length, greaterThan(0.8), reason: s.name);
      // La criatura baja con él todo el tiempo: lo dibujado del jinete va
      // a su silla y se corre a lo más 0,6 × tamaño (`_seatRider`).
      expect(worstGap, lessThan(0.6 * r.g.size), reason: s.name);
    });
  }
}
