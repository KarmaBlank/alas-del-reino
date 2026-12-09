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
final _genome = BirdGenome.fromSeed(3);

/// Viajero en el polo; el ave posada a [flat] u sobre el suelo (en +z).
RideState _scene(double flat) {
  final rider = FlightState(
    position: Vector3(0, radius + 1 + 0.12, 0),
    forward: Vector3(1, 0, 0),
  );
  final dir = Vector3(0, radius, flat).normalized();
  return RideState(
    rider: rider,
    bird: BirdState(
      genome: _genome,
      body: FlightState(
        position: dir * (radius + 1 + _genome.groundOffset),
        forward: Vector3(1, 0, 0),
      ),
    ),
  );
}

double _flat(RideState r) {
  final up = r.rider.position.normalized();
  final d = r.bird.body.position - r.rider.position;
  return (d - up * d.dot(up)).length;
}

double _alt(FlightState s) => s.position.length - (radius + 1);

void _run(Ride ride, RideState r, double seconds,
    [void Function(double t)? each]) {
  for (var i = 0; i < seconds * 120; i++) {
    each?.call(i * _dt);
    ride.step(r, FlightInput.none, _dt);
  }
}

/// Lleva al viajero (sin física: como si caminara) a [flat] u del polo
/// hacia −x, a [speed] u/s.
void _walkTo(RideState r, double x) {
  final dir = Vector3(x, radius, 0).normalized();
  r.rider.position = dir * (radius + 1 + 0.12);
}

/// `mount.md` §15: radio de estancia, escolta por arriba y llamada.
void main() {
  test('dentro del radio se queda quieta donde está', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _scene(10);
    final before = r.bird.body.position.clone();
    _run(ride, r, 20);
    expect(r.bird.mode, BirdMode.waiting);
    expect(r.bird.body.position.distanceTo(before), lessThan(1e-6));
  });

  test('nunca se pega a ti: posada no te sigue a la par', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _scene(3);
    final before = r.bird.body.position.clone();
    // Te alejas 7 u: sigue dentro del radio y no te va detrás.
    _walkTo(r, -7);
    _run(ride, r, 10);
    expect(r.bird.mode, BirdMode.waiting);
    expect(r.bird.body.position.distanceTo(before), lessThan(1e-6));
  });

  test('si sales del radio se acerca con un vuelo corto, sin pegarse', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _scene(20);
    _run(ride, r, 0.1);
    expect(r.bird.mode, BirdMode.landing);
    _run(ride, r, 15);
    expect(r.bird.mode, BirdMode.waiting);
    expect(r.bird.body.isGrounded, isTrue);
    expect(_flat(r), inInclusiveRange(Ride.restDistance - 1, Ride.stayRadius));
    expect(ride.canMount(r), isFalse, reason: 'no queda a la par');
  });

  test('muy lejos te sigue por arriba y, quieto, baja cerca', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _scene(80);
    _run(ride, r, 0.1);
    expect(r.bird.mode, BirdMode.escort);
    // Caminas: va arriba de ti, bien alto.
    var x = 0.0;
    _run(ride, r, 12, (t) {
      x -= 4 * _dt;
      _walkTo(r, x);
      r.rider.speed = 4;
    });
    expect(r.bird.mode, BirdMode.escort);
    expect(_flat(r), lessThan(Ride.escortRadius + 6));
    expect(_alt(r.bird.body), greaterThan(Ride.escortHeight * 0.7));
    // Te quedas quieto: a los 5 s baja a posarse cerca.
    r.rider.speed = 0;
    _run(ride, r, 25);
    expect(r.bird.mode, BirdMode.waiting);
    expect(_flat(r), inInclusiveRange(Ride.restDistance - 1, Ride.stayRadius));
  });

  test('X la llama desde arriba: llega rapidito a tu lado', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _scene(80);
    _run(ride, r, 3);
    expect(r.bird.mode, BirdMode.escort);
    ride.call(r);
    expect(r.bird.mode, BirdMode.coming);
    var t = 0.0;
    while (r.bird.mode == BirdMode.coming && t < 20) {
      ride.step(r, FlightInput.none, _dt);
      t += _dt;
    }
    printOnFailure('llegó en ${t.toStringAsFixed(1)} s');
    expect(r.bird.mode, BirdMode.waiting);
    expect(t, lessThan(8));
    expect(ride.canMount(r), isTrue);
  });

  test('montado, la X no hace nada', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _scene(1.5);
    ride.mountNow(r);
    ride.call(r);
    expect(r.bird.mode, BirdMode.mounted);
  });

  test('la decisión no depende de los FPS (paso fijo)', () {
    Vector3 at(double fps) {
      final ride = Ride(world: FakeWorld(), genome: _genome);
      final r = _scene(20);
      final clock = FixedStep();
      for (var i = 0; i < fps * 6; i++) {
        final n = clock.advance(1 / fps);
        for (var k = 0; k < n; k++) {
          ride.step(r, FlightInput.none, clock.step);
        }
      }
      return r.bird.body.position;
    }

    expect(at(30).distanceTo(at(144)), lessThan(1e-6));
  });

  test('llamada desde lo alto: entra a tu altura, no a ras del suelo', () {
    // En el lomo de un titán del cielo (`colosales.md` §12.6.1).
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _scene(10);
    r.rider.position = Vector3(0, radius + 700, 0);
    ride.call(r);
    expect(r.bird.mode, BirdMode.coming);
    expect(r.bird.body.position.length, greaterThan(r.rider.position.length));
    expect(_flat(r), inInclusiveRange(300.0, Ride.farCall));
  });
}
