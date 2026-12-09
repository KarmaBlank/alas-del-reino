import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/mount/domain/bird.dart';
import 'package:alas_del_reino/features/mount/domain/bird_genome.dart';
import 'package:alas_del_reino/features/mount/domain/ride.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import '../flight/flight_physics_test.dart' show FakeWorld, radius;

/// `criaturas.md` §7.1.1: guardar e invocar al ave con V.
final _genome = BirdGenome.fromSeed(3);
const _dt = 1 / 120;

RideState _scene({double birdZ = 6}) {
  final rider = FlightState(
    position: Vector3(0, radius + 1 + 0.12, 0),
    forward: Vector3(1, 0, 0),
  );
  final birdPos = Vector3(0, radius, birdZ).normalized();
  return RideState(
    rider: rider,
    bird: BirdState(
      genome: _genome,
      body: FlightState(
        position: birdPos * (radius + 1 + _genome.groundOffset),
        forward: Vector3(1, 0, 0),
      ),
    ),
  );
}

void _run(
  Ride ride,
  RideState r,
  double s, [
  FlightInput i = FlightInput.none,
]) {
  for (var k = 0; k < s / _dt; k++) {
    ride.step(r, i, _dt);
  }
}

void main() {
  test('guardarla la quita al momento; la E ya no la monta ni la llama', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _scene();
    expect(ride.store(r), isTrue);
    expect(r.status, BirdStatus.resting);
    expect(Ride.hidden(r), isTrue);
    _run(ride, r, 1, const FlightInput(interact: true));
    expect(r.mounting, isFalse);
    expect(r.status, BirdStatus.resting);
  });

  test('montada no se guarda; salvaje tampoco', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _scene();
    ride.mountNow(r);
    expect(ride.store(r), isFalse);
    expect(r.status, BirdStatus.tame);
    final w = _scene()..status = BirdStatus.wild;
    expect(ride.store(w), isFalse);
  });

  test('invocarla en el suelo: posada donde se pidió, lista para montar', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _scene();
    ride.store(r);
    // Delante, con su cuerpo a un paso.
    final at = Vector3(0.9, radius, 0).normalized() * (radius + 1);
    expect(ride.summon(r, at, Vector3(0, 0, 1)), isTrue);
    expect(r.status, BirdStatus.tame);
    expect(Ride.hidden(r), isFalse);
    expect(r.bird.mode, BirdMode.waiting);
    _run(ride, r, 0.5);
    final flat = r.bird.body.position.normalized() * (radius + 1) - at;
    expect(flat.length, lessThan(0.05));
    expect(r.bird.body.isGrounded, isTrue);
  });

  test('cayendo, invocarla la trae a atraparte', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _scene();
    ride.store(r);
    r.rider
      ..position = Vector3(0, radius + 61, 0)
      ..mode = MotionMode.falling
      ..speed = 6;
    final at = Vector3(3, radius + 61, 0);
    expect(ride.summon(r, at, Vector3(1, 0, 0), air: true), isTrue);
    var t = 0.0;
    while (!r.mounted && t < 8) {
      ride.step(r, const FlightInput(pitch: 1), _dt);
      t += _dt;
    }
    expect(r.mounted, isTrue);
  });
}
