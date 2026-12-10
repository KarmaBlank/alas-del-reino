import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:alas_del_reino/features/flight/domain/foot_momentum.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import 'flight_physics_test.dart' show FakeWorld, radius;

/// Una loma recta: baja [grade] u por cada u hacia +x.
class _Slope implements FlightWorld {
  _Slope(this.grade);
  final double grade;
  @override
  double get seaRadius => radius;
  double _h(Vector3 d) => 20 - grade * d.x * radius;
  @override
  double surfaceRadius(Vector3 d) => radius + _h(d);
  @override
  double floorRadius(Vector3 d) => radius + _h(d);
  @override
  bool isWater(Vector3 d) => false;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) => null;
}

/// Deslizarse con C (`flight.md` «Deslizarse con C»).
void main() {
  const dt = 1 / 60;
  const t = FlightTuning.traveler;
  final east = Vector3(1, 0, 0);

  FlightPhysics walker(FlightWorld w) =>
      FlightPhysics(world: w, tuning: t, canFly: false);

  FlightState runningOn(FlightPhysics p) {
    final d = Vector3(0, 1, 0);
    final s = FlightState(
      position: d * (p.world.surfaceRadius(d) + t.groundOffset),
      forward: Vector3(1, 0, 0),
    );
    for (var i = 0; i < 120; i++) {
      p.step(s, FlightInput(walk: east, boost: true), dt);
    }
    return s;
  }

  FlightInput slide({bool c = true, bool jump = false}) =>
      FlightInput(walk: east, boost: true, descend: c, action: jump);

  test('corriendo con C se desliza y pierde rapidez de a poco en llano', () {
    final p = walker(_Slope(0));
    final s = runningOn(p);
    final v0 = s.speed;
    p.step(s, slide(), dt);
    expect(s.sliding, isTrue);
    for (var i = 0; i < 60; i++) {
      p.step(s, slide(), dt);
    }
    // Un segundo después: bajó lo del roce (1,3 u/s²), no se frenó.
    expect(s.speed, closeTo(v0 - FootSlide.friction * 61 / 60, 0.05));
    // Y al final se levanta solo.
    var sec = 0.0;
    while (s.sliding && sec < 6) {
      p.step(s, slide(), dt);
      sec += dt;
    }
    expect(s.sliding, isFalse);
    expect(sec, lessThan(3));
  });

  test('caminando, C no desliza (es agacharse)', () {
    final p = walker(_Slope(0));
    final d = Vector3(0, 1, 0);
    final s = FlightState(
      position: d * (p.world.surfaceRadius(d) + t.groundOffset),
      forward: Vector3(1, 0, 0),
    );
    for (var i = 0; i < 120; i++) {
      p.step(s, FlightInput(walk: east, descend: true), dt);
    }
    expect(s.sliding, isFalse);
  });

  test('en pendiente gana rapidez mientras mantienes C', () {
    final p = walker(_Slope(0.4));
    final s = runningOn(p);
    p.step(s, slide(), dt);
    final v0 = s.speed;
    for (var i = 0; i < 90; i++) {
      p.step(s, slide(), dt);
    }
    expect(s.sliding, isTrue);
    expect(s.speed, greaterThan(v0 + 0.5));
  });

  test('soltar C lo levanta y sigue corriendo', () {
    final p = walker(_Slope(0));
    final s = runningOn(p);
    for (var i = 0; i < 20; i++) {
      p.step(s, slide(), dt);
    }
    p.step(s, slide(c: false), dt);
    expect(s.sliding, isFalse);
    expect(s.speed, greaterThan(3));
  });

  test('saltar deslizando conserva el impulso', () {
    final p = walker(_Slope(0.4));
    final s = runningOn(p);
    for (var i = 0; i < 60; i++) {
      p.step(s, slide(), dt);
    }
    final v = s.speed;
    p.step(s, slide(jump: true), dt);
    expect(s.isFalling, isTrue);
    expect(s.sliding, isFalse);
    expect(s.speed, greaterThan(v * 0.98));
  });

  test('solo corrige un poco la dirección', () {
    final p = walker(_Slope(0));
    final s = runningOn(p);
    p.step(s, slide(), dt);
    final north = Vector3(0, 0, 1);
    for (var i = 0; i < 30; i++) {
      p.step(s, FlightInput(walk: north, boost: true, descend: true), dt);
    }
    // Medio segundo a 1,2 rad/s: ~0,6 rad, no se da vuelta.
    expect(s.forward.dot(east), greaterThan(0.75));
  });

  test('en el agua C sigue buceando (no desliza)', () {
    final p = walker(FakeWorld(ground: -5));
    final s = FlightState(
      position: Vector3(0, radius + t.groundOffset, 0),
      forward: Vector3(1, 0, 0),
    );
    for (var i = 0; i < 120; i++) {
      p.step(s, FlightInput.none, dt);
    }
    s.speed = 4;
    p.step(s, const FlightInput(descend: true), dt);
    expect(s.sliding, isFalse);
    expect(s.isDiving, isTrue);
  });
}
