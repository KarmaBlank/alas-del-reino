import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/mount/domain/bird.dart';
import 'package:alas_del_reino/features/mount/domain/bird_genome.dart';
import 'package:alas_del_reino/features/mount/domain/ride.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import '../flight/flight_physics_test.dart' show FakeWorld, radius;

/// Con el ave al lado (≤ 2 u), la E la monta en vez de llamarla
/// (`recursos.md` §5.1), sea del tamaño que sea.
void main() {
  RideState near(BirdGenome g, double flat) {
    final rider = FlightState(
      position: Vector3(0, radius + 1 + 0.12, 0),
      forward: Vector3(1, 0, 0),
    );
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

  test('a 1,8 u la E monta, también el ave más chica', () {
    for (final seed in [1, 2, 3, 4, 5, 6, 7, 8]) {
      final g = BirdGenome.fromSeed(seed);
      expect(Ride.mountReach(g), greaterThanOrEqualTo(Ride.mountNear));
      final ride = Ride(world: FakeWorld(), genome: g);
      final r = near(g, 1.8);
      expect(ride.canMount(r), isTrue, reason: 'semilla $seed');
      ride.step(r, const FlightInput(interact: true), 1 / 120);
      expect(r.mounting, isTrue);
      expect(r.bird.mode, isNot(BirdMode.coming));
    }
  });

  test('a 3 u la E la sigue llamando', () {
    final g = BirdGenome.fromSeed(1);
    final ride = Ride(world: FakeWorld(), genome: g);
    final r = near(g, 3);
    if (Ride.mountReach(g) < 3) {
      ride.step(r, const FlightInput(interact: true), 1 / 120);
      expect(r.mounting, isFalse);
      expect(r.bird.mode, BirdMode.coming);
    }
  });
}
