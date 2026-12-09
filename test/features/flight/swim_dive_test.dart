import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import 'flight_physics_test.dart' show FakeWorld, radius;

/// Nadar y bucear a pie (`pesca_y_cocina.md` §5.4 y §5.5).
void main() {
  const dt = 1 / 60;
  const t = FlightTuning.traveler;

  FlightPhysics physics(double ground, {FlightTuning tuning = t}) =>
      FlightPhysics(
        world: FakeWorld(ground: ground),
        tuning: tuning,
        canFly: false,
      );

  FlightState onWater() => FlightState(
    position: Vector3(0, radius + t.groundOffset, 0),
    forward: Vector3(1, 0, 0),
  );

  void run(FlightPhysics p, FlightState s, FlightInput input, double sec) {
    for (var i = 0; i < (sec / dt).round(); i++) {
      p.step(s, input, dt);
    }
  }

  double feetBelowSurface(FlightState s) =>
      radius - (s.position.length - t.groundOffset);

  test('en agua honda flota hundido hasta el pecho, no encima', () {
    final p = physics(-5);
    final s = onWater();
    run(p, s, FlightInput.none, 2);
    expect(s.isGrounded, isTrue);
    expect(s.inWater, isTrue);
    expect(s.afloat, isTrue);
    expect(feetBelowSurface(s), closeTo(t.swimDepth, 1e-3));
  });

  test('en agua baja camina por el fondo (vadea)', () {
    final p = physics(-0.15);
    final s = onWater();
    run(p, s, FlightInput.none, 2);
    expect(s.inWater, isTrue);
    expect(s.afloat, isFalse);
    expect(s.position.length, closeTo(radius - 0.15 + t.groundOffset, 1e-3));
  });

  test('C se sumerge y baja; sin teclas sube despacio y vuelve a flotar', () {
    final p = physics(-5);
    final s = onWater();
    run(p, s, FlightInput.none, 2);
    run(p, s, const FlightInput(descend: true), 1.5);
    expect(s.isDiving, isTrue);
    final deep = feetBelowSurface(s);
    expect(deep, greaterThan(t.swimDepth + 0.5));
    // Suelta: sube a 0,15 u/s, y al llegar flota sin salir disparado.
    run(p, s, FlightInput.none, 2);
    expect(s.climb, closeTo(t.swimFloat, 0.02));
    run(p, s, FlightInput.none, 40);
    expect(s.isGrounded, isTrue);
    expect(s.afloat, isTrue);
    expect(feetBelowSurface(s), closeTo(t.swimDepth, 1e-3));
  });

  test('no se sumerge en agua poco honda', () {
    final p = physics(-0.6);
    final s = onWater();
    run(p, s, FlightInput.none, 2);
    run(p, s, const FlightInput(descend: true), 1);
    expect(s.isDiving, isFalse);
  });

  test('W mirando abajo baja, mirando arriba sube; Espacio sube', () {
    final p = physics(-8);
    final s = onWater();
    run(p, s, FlightInput.none, 2);
    run(p, s, const FlightInput(descend: true), 2);
    expect(s.isDiving, isTrue);
    final down = (Vector3(1, -1, 0)..normalize());
    final r0 = s.position.length;
    run(p, s, FlightInput(walk: down), 1.5);
    expect(s.position.length, lessThan(r0 - 0.6));
    expect(s.speed, greaterThan(0.5));
    final r1 = s.position.length;
    final upward = (Vector3(1, 1, 0)..normalize());
    run(p, s, FlightInput(walk: upward), 1);
    expect(s.position.length, greaterThan(r1));
    final r2 = s.position.length;
    run(p, s, const FlightInput(action: true), 0.5);
    expect(s.position.length, greaterThan(r2 + 0.2));
    // La cámara no se inclina con el nado: sin cabeceo.
    expect(s.pitchAngle.abs(), lessThan(0.05));
  });

  test('subiendo rápido a la superficie, flota (no sale volando)', () {
    final p = physics(-8);
    final s = onWater();
    run(p, s, FlightInput.none, 2);
    run(p, s, const FlightInput(descend: true), 2);
    var left = false;
    for (var i = 0; i < 600; i++) {
      p.step(
        s,
        FlightInput(walk: Vector3(0, 1, 0), action: true, boost: true),
        dt,
      );
      if (s.isFalling || s.mode == MotionMode.airborne) left = true;
    }
    expect(left, isFalse);
    expect(s.afloat, isTrue);
  });

  test('no atraviesa el fondo', () {
    final p = physics(-2);
    final s = onWater();
    run(p, s, FlightInput.none, 2);
    run(p, s, const FlightInput(descend: true), 10);
    expect(s.isDiving, isTrue);
    expect(
      s.position.length,
      greaterThanOrEqualTo(radius - 2 + t.groundOffset - 1e-6),
    );
  });

  test('las monturas (sin freeSwim) nadan como antes, encima', () {
    const mount = FlightTuning();
    final p = physics(-5, tuning: mount);
    final s = onWater();
    run(p, s, const FlightInput(descend: true), 2);
    expect(s.isDiving, isFalse);
    expect(s.afloat, isFalse);
    expect(s.position.length, closeTo(radius + mount.groundOffset, 1e-4));
  });
}
