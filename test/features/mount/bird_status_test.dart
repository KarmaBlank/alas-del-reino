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

RideState _near({double? birdZ}) {
  final rider = FlightState(
    position: Vector3(0, radius + 1 + 0.12, 0),
    forward: Vector3(1, 0, 0),
  );
  // Al lado: su cuerpo a 0,4 u (`mount.md` §15.7).
  final birdPos = Vector3(
    0,
    radius,
    birdZ ?? 0.8 * _genome.bodyRadius + 0.4,
  ).normalized();
  final bird = BirdState(
    genome: _genome,
    body: FlightState(
      position: birdPos * (radius + 1 + _genome.groundOffset),
      forward: Vector3(1, 0, 0),
    ),
  );
  return RideState(rider: rider, bird: bird);
}

/// Con una roca de 3 u.
class _RockWorld extends FakeWorld {
  Vector3? rock;
  @override
  Vector3? obstaclePush(Vector3 p, double radius) {
    final c = rock;
    if (c == null || p.distanceTo(c) > radius + 3) return null;
    return p.normalized();
  }
}

/// Del tamaño del planeta: mar de un lado y lomas del otro.
class _BigWorld extends FakeWorld {
  static const r = 12500.0;
  @override
  bool isWater(Vector3 d) => d.x < 0;
  @override
  double surfaceRadius(Vector3 d) =>
      isWater(d) ? r + 500 : r + 20 * (d.x * 300 % 1);
}

void _run(Ride ride, RideState r, double seconds,
    [FlightInput input = FlightInput.none]) {
  for (var i = 0; i < seconds * 120; i++) {
    ride.step(r, input, _dt);
  }
}

/// `mount.md` §16: el ave salvaje, domada o descansando.
void main() {
  test('por defecto es tuya (partidas viejas y --medir)', () {
    expect(_near().status, BirdStatus.tame);
  });

  test('salvaje: no se monta, no viene con la X ni con la E', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _near()..status = BirdStatus.wild;
    r.nest = r.bird.body.position.clone();
    expect(ride.canMount(r), isFalse);
    ride.call(r);
    expect(r.bird.mode, isNot(BirdMode.coming));
    _run(ride, r, 0.5, const FlightInput(interact: true));
    expect(r.mounted || r.mounting, isFalse);
    expect(r.status, BirdStatus.wild);
  });

  test('salvaje: cerca se puede domar; ya domada se monta', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _near()..status = BirdStatus.wild;
    _run(ride, r, 0.2);
    expect(ride.canTame(r), isTrue);
    ride.tame(r);
    expect(r.status, BirdStatus.tame);
    expect(ride.canTame(r), isFalse);
    expect(ride.canMount(r), isTrue);
  });

  test('salvaje lejos: no se puede domar', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _near(birdZ: 20)..status = BirdStatus.wild;
    expect(ride.canTame(r), isFalse);
  });

  test('salvaje apartada vuelve a su nido', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _near(birdZ: 8)..status = BirdStatus.wild;
    final nestDir = Vector3(0, radius, 2).normalized();
    r.nest = nestDir * (radius + 1 + _genome.groundOffset);
    _run(ride, r, 8);
    expect(r.bird.body.position.distanceTo(r.nest!), lessThan(1));
  });

  test('descansando: se va, desaparece y no te atrapa', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _near();
    ride.rest(r);
    expect(r.status, BirdStatus.resting);
    expect(ride.canMount(r), isFalse);
    _run(ride, r, Ride.restFade + 0.1);
    expect(Ride.hidden(r), isTrue);
    expect(Ride.fade(r), 0);
    // E no la llama ni la monta.
    _run(ride, r, 0.2, const FlightInput(interact: true));
    expect(r.status, BirdStatus.resting);
  });

  test('descansando: la X la vuelve tuya y viene', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _near();
    ride.rest(r);
    _run(ride, r, Ride.restFade + 0.1);
    ride.call(r);
    expect(r.status, BirdStatus.tame);
    expect(r.bird.mode, BirdMode.coming);
    expect(Ride.hidden(r), isFalse);
  });

  test('montada no se va a descansar', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _near();
    ride.mountNow(r);
    ride.rest(r);
    expect(r.status, BirdStatus.tame);
  });

  test('el nido: igual con la misma semilla y sobre el suelo', () {
    final world = FakeWorld();
    final start = Vector3(0, radius + 1, 0);
    final a = Ride.nestFor(world, start, 42, 0.5);
    final b = Ride.nestFor(world, start, 42, 0.5);
    final c = Ride.nestFor(world, start, 43, 0.5);
    expect(a, b);
    expect(a, isNot(c));
    expect(a.length, closeTo(radius + 1 + 0.5, 1e-3));
  });

  test('el nido queda a 300–700 u, en la cima y nunca en el agua', () {
    final world = _BigWorld();
    final start = Vector3(0, _BigWorld.r, 0);
    for (var s = 0; s < 10; s++) {
      final d = Ride.nestFor(world, start, s, 0.5).distanceTo(start);
      expect(d, inInclusiveRange(Ride.nestMin * 0.9, Ride.nestMax * 1.02));
      expect(world.isWater(Ride.nestFor(world, start, s, 0.5).normalized()),
          isFalse);
    }
  });

  test('si la cima tiene una roca, el nido se corre al claro', () {
    final world = _RockWorld();
    final ride = Ride(world: world, genome: _genome);
    final r = _near(birdZ: 20)..status = BirdStatus.wild;
    r.nest = r.bird.body.position.clone();
    world.rock = r.nest!.clone();
    _run(ride, r, 15);
    expect(r.nest!.distanceTo(world.rock!), greaterThan(Ride.nestClear));
    expect(r.bird.body.position.distanceTo(r.nest!), lessThan(1.5));
  });

  test('en la prueba se monta pero no es tuya hasta el final', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _near()..status = BirdStatus.wild;
    r.nest = r.bird.body.position.clone();
    expect(ride.tryWild(r), isTrue);
    _run(ride, r, 1);
    expect(r.mounted, isTrue);
    expect(r.status, BirdStatus.wild);
    ride.endWild(r, tamed: true);
    expect(r.mounted, isTrue);
    expect(r.status, BirdStatus.tame);
  });

  test('si te tira, ruedas y vuelve a su nido', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _near()..status = BirdStatus.wild;
    r.nest = r.bird.body.position.clone();
    ride.tryWild(r);
    _run(ride, r, 1);
    ride.endWild(r, tamed: false, thrown: true);
    expect(r.mounted, isFalse);
    expect(r.rider.tumble, greaterThan(0));
    expect(r.status, BirdStatus.wild);
    _run(ride, r, 10);
    expect(r.bird.body.position.distanceTo(r.nest!), lessThan(1.5));
  });

  test('de lejos se la ve dar vueltas sobre su cima', () {
    final ride = Ride(world: FakeWorld(), genome: _genome);
    final r = _near(birdZ: 100)..status = BirdStatus.wild;
    r.nest = r.bird.body.position.clone();
    final ground = r.nest!.length;
    _run(ride, r, Ride.nestCycle - 5);
    expect(r.bird.body.position.length - ground, greaterThan(15));
    _run(ride, r, 25);
    expect(r.bird.body.position.distanceTo(r.nest!), lessThan(1.5));
  });

  test('copiar conserva el estado y el nido', () {
    final r = _near()
      ..status = BirdStatus.wild
      ..nest = Vector3(1, 2, 3);
    final c = r.copy();
    expect(c.status, BirdStatus.wild);
    expect(c.nest, Vector3(1, 2, 3));
  });
}
