import 'package:alas_del_reino/features/flight/domain/fixed_step.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/mount/domain/bird.dart';
import 'package:alas_del_reino/features/mount/domain/bird_genome.dart';
import 'package:alas_del_reino/features/mount/domain/ride.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import '../flight/flight_physics_test.dart' show FakeWorld, radius;

const _dt = 1 / 120;

/// Un ave grande (semilla fija) para que las pruebas no dependan del azar.
final _genome = BirdGenome.fromSeed(3);

RideState _onGround({Vector3? birdAt}) {
  final rider = FlightState(
    position: Vector3(0, radius + 1 + 0.12, 0),
    forward: Vector3(1, 0, 0),
  );
  // Al lado: su cuerpo a 0,4 u (`mount.md` §15.7).
  final birdPos = (birdAt ??
          Vector3(0, radius, 0.8 * _genome.bodyRadius + 0.4))
      .normalized();
  final bird = BirdState(
    genome: _genome,
    body: FlightState(
      position: birdPos * (radius + 1 + _genome.groundOffset),
      forward: Vector3(1, 0, 0),
    ),
  );
  return RideState(rider: rider, bird: bird);
}

double _altitude(FlightState s) => s.position.length - (radius + 1);

void _run(Ride ride, RideState r, double seconds,
    [FlightInput input = FlightInput.none]) {
  for (var i = 0; i < seconds * 120; i++) {
    ride.step(r, input, _dt);
  }
}

void main() {
  test('caída libre: ~12 u/s abierto, ~30 en picada (W)', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _onGround();
    r.rider
      ..position = Vector3(0, radius + 900, 0)
      ..mode = MotionMode.falling;
    _run(ride, r, 6);
    expect(-r.rider.climb, closeTo(12, 0.5));
    _run(ride, r, 10, const FlightInput(pitch: 1));
    expect(-r.rider.climb, closeTo(30, 1));
    expect(r.rider.pitchAngle, lessThan(-1.1)); // de cabeza
  });

  test('el viajero salta ~0,7 y no aletea', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _onGround(birdAt: Vector3(0, radius, 30));
    ride.step(r, const FlightInput(action: true), _dt);
    expect(r.rider.mode, MotionMode.falling);
    var top = 0.0;
    for (var i = 0; i < 240; i++) {
      // Espacio otra vez en el aire: no aletea ni sube.
      ride.step(r, FlightInput(action: i > 30), _dt);
      final a = _altitude(r.rider);
      if (a > top) top = a;
    }
    expect(top - 0.12, closeTo(0.7, 0.12));
    expect(r.rider.isGrounded, isTrue);
  });

  test('saltar caminando con W no pone al viajero de cabeza', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _onGround(birdAt: Vector3(0, radius, 30));
    const w = FlightInput(pitch: 1, action: true);
    ride.step(r, w, _dt);
    expect(r.rider.mode, MotionMode.falling);
    var lowest = 0.0;
    for (var i = 0; i < 240 && !r.rider.isGrounded; i++) {
      ride.step(r, const FlightInput(pitch: 1), _dt);
      if (r.rider.pitchAngle < lowest) lowest = r.rider.pitchAngle;
    }
    expect(lowest, greaterThan(-0.2));
  });

  test('sin alas: Espacio cayendo no frena la caída', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _onGround(birdAt: Vector3(0, radius, 30));
    r.rider
      ..position = Vector3(0, radius + 60, 0)
      ..mode = MotionMode.falling;
    _run(ride, r, 3, const FlightInput(action: true));
    expect(-r.rider.climb, greaterThan(10));
  });

  test('caer fuerte da una voltereta, sin daño', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _onGround(birdAt: Vector3(0, radius, 30));
    r.rider
      ..position = Vector3(0, radius + 30, 0)
      ..mode = MotionMode.falling;
    var tumbled = false;
    for (var i = 0; i < 600 && !tumbled; i++) {
      ride.step(r, FlightInput.none, _dt);
      tumbled = r.rider.tumble > 0;
    }
    expect(tumbled, isTrue);
    expect(r.rider.isGrounded, isTrue);
    _run(ride, r, 1);
    expect(r.rider.tumble, 0);
  });

  test('en el suelo camina hacia donde dice la cámara', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _onGround(birdAt: Vector3(0, radius, 30));
    final walk = Vector3(0, 0, 1); // a la "derecha" del que mira a +x
    _run(ride, r, 1.5, FlightInput(pitch: 1, walk: walk));
    expect(r.rider.forward.dot(walk), greaterThan(0.95));
    expect(r.rider.position.z, greaterThan(1.5));
  });

  test('montar con E junto al ave, en ~0,4 s y por el costado', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _onGround();
    expect(ride.canMount(r), isTrue);
    // Con Espacio en el mismo paso: igual se sube (no salta).
    ride.step(r, const FlightInput(interact: true, action: true), _dt);
    expect(r.mounting, isTrue);
    _run(ride, r, 0.45);
    expect(r.mounted, isTrue);
    expect(r.bird.mode, BirdMode.mounted);
    expect(
      r.rider.position.distanceTo(r.bird.saddle),
      lessThan(1e-6),
    );
  });

  test('montado vuela rápido; E en el aire te suelta en caída libre', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _onGround();
    ride.mountNow(r);
    ride.step(r, const FlightInput(action: true), _dt);
    for (var i = 0; i < 600; i++) {
      ride.step(r, FlightInput(action: i % 40 == 0, boost: true), _dt);
    }
    expect(r.bird.body.mode, MotionMode.airborne);
    expect(r.bird.body.speed, greaterThan(7));
    final v = r.bird.body.velocity;
    ride.step(r, const FlightInput(interact: true), _dt);
    expect(r.mounted, isFalse);
    expect(r.rider.mode, MotionMode.falling);
    expect(r.rider.velocity.distanceTo(v), lessThan(0.5));
    expect(r.bird.mode, BirdMode.circling);
  });

  test('llamada en el suelo: el ave viene y se posa a tu lado', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _onGround(birdAt: Vector3(0, radius, 40));
    ride.step(r, const FlightInput(interact: true), _dt);
    expect(r.bird.mode, BirdMode.coming);
    _run(ride, r, 20);
    expect(r.bird.mode, BirdMode.waiting);
    printOnFailure('ave a ${r.bird.body.position.distanceTo(r.rider.position)} '
        'alt ${_altitude(r.bird.body)}');
    // A un paso: su cuerpo dentro del alcance de montar, sin quedar
    // pegada (`mount.md` §15.7).
    expect(Ride.bodyGap(r.rider.position, r.bird),
        inInclusiveRange(0.15, Ride.mountGap));
    expect(ride.canMount(r), isTrue);
  });

  // Soltarse a 60 u y llamarla: te atrapa antes del suelo, igual a
  // cualquier FPS (`mount.md` §11).
  RideState dropAndCall(double fps) {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _onGround(birdAt: Vector3(0, radius, 5));
    r.rider
      ..position = Vector3(0, radius + 61, 0)
      ..mode = MotionMode.falling
      ..speed = 6;
    final clock = FixedStep();
    var called = false;
    for (var i = 0; i < fps * 8 && !r.mounted; i++) {
      final n = clock.advance(1 / fps);
      for (var k = 0; k < n && !r.mounted; k++) {
        ride.step(
          r,
          FlightInput(interact: !called, pitch: 1),
          clock.step,
        );
        called = true;
      }
    }
    return r;
  }

  test('el ave atrapa al viajero que cae en picada', () {
    final r = dropAndCall(60);
    expect(r.mounted, isTrue);
    expect(_altitude(r.bird.body), greaterThan(0));
  });

  test('la atrapada da lo mismo a 30 y a 144 FPS', () {
    final a = dropAndCall(30), b = dropAndCall(144);
    expect(a.mounted && b.mounted, isTrue);
    expect(a.bird.body.position.distanceTo(b.bird.body.position),
        lessThan(1e-6));
  });
}
