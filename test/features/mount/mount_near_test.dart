import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/mount/domain/bird.dart';
import 'package:alas_del_reino/features/mount/domain/bird_genome.dart';
import 'package:alas_del_reino/features/mount/domain/ride.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import '../flight/flight_physics_test.dart' show FakeWorld, radius;

/// `mount.md` §15.7: montar se mide al cuerpo del ave (≤ [Ride.mountGap])
/// y solo si es el objetivo bajo el punto de mira.
void main() {
  /// El ave de costado al viajero, con su cuerpo a [gap] de él.
  RideState near(BirdGenome g, double gap) {
    final rider = FlightState(
      position: Vector3(0, radius + 1 + 0.12, 0),
      forward: Vector3(1, 0, 0),
    );
    final flat = gap + 0.8 * g.bodyRadius;
    final dir = Vector3(0, radius, flat).normalized();
    return RideState(
      rider: rider,
      bird: BirdState(
        genome: g,
        body: FlightState(
          position: dir * (radius + 1 + g.groundOffset),
          forward: Vector3(1, 0, 0),
        ),
      ),
    );
  }

  test('a 0,4 u de su cuerpo, mirándola, la E monta (todos los tamaños)', () {
    for (final seed in [1, 2, 3, 4, 5, 6, 7, 8]) {
      final g = BirdGenome.fromSeed(seed);
      final ride = Ride(world: FakeWorld(), genome: g);
      final r = near(g, 0.4);
      expect(Ride.bodyGap(r.rider.position, r.bird), closeTo(0.4, 0.02));
      expect(ride.canMount(r), isTrue, reason: 'semilla $seed');
      ride.aimed = true;
      ride.step(r, const FlightInput(interact: true), 1 / 120);
      expect(r.mounting, isTrue);
    }
  });

  test('a 0,7 u de su cuerpo ya no hay «E Montar»', () {
    for (final seed in [1, 4, 8]) {
      final g = BirdGenome.fromSeed(seed);
      final ride = Ride(world: FakeWorld(), genome: g);
      expect(ride.canMount(near(g, 0.7)), isFalse, reason: 'semilla $seed');
    }
  });

  test('sin mirarla, la E no la monta ni la trae a tu lado', () {
    // El caso de v0.4.0: intentabas recoger algo y el ave, detrás,
    // se quedaba con la E.
    final g = BirdGenome.fromSeed(1);
    final ride = Ride(world: FakeWorld(), genome: g)..aimed = false;
    for (final gap in [0.3, 3.0, 10.0]) {
      final r = near(g, gap);
      ride.step(r, const FlightInput(interact: true), 1 / 120);
      expect(r.mounting, isFalse, reason: '$gap');
      expect(r.bird.mode, BirdMode.waiting, reason: '$gap');
    }
  });

  test('sin mirarla y lejos, la E la sigue llamando', () {
    final g = BirdGenome.fromSeed(1);
    final ride = Ride(world: FakeWorld(), genome: g)..aimed = false;
    final r = near(g, Ride.leaveRadius + 2);
    ride.step(r, const FlightInput(interact: true), 1 / 120);
    expect(r.bird.mode, BirdMode.coming);
  });

  test('mirándola pero lejos, la E la llama', () {
    final g = BirdGenome.fromSeed(1);
    final ride = Ride(world: FakeWorld(), genome: g);
    final r = near(g, 3);
    ride.step(r, const FlightInput(interact: true), 1 / 120);
    expect(r.mounting, isFalse);
    expect(r.bird.mode, BirdMode.coming);
  });
}
