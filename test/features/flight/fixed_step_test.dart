import 'package:alas_del_reino/features/flight/domain/fixed_step.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import 'flight_physics_test.dart' show FakeWorld, radius;

void main() {
  test('el reloj da 120 pasos por segundo a cualquier FPS', () {
    for (final fps in [30.0, 60.0, 144.0, 240.0, 17.0]) {
      final clock = FixedStep();
      var steps = 0;
      for (var i = 0; i < fps * 10; i++) {
        steps += clock.advance(1 / fps);
      }
      expect(steps, inInclusiveRange(1199, 1200), reason: '$fps FPS');
    }
  });

  test('a 144 FPS hay cuadros sin paso y el alfa interpola', () {
    final clock = FixedStep();
    final counts = [for (var i = 0; i < 6; i++) clock.advance(1 / 144)];
    expect(counts, contains(0));
    expect(clock.alpha, inInclusiveRange(0.0, 1.0));
  });

  test('una pausa larga se descarta (no se simulan segundos de golpe)', () {
    final clock = FixedStep();
    expect(clock.advance(5), 30); // 0,25 s como mucho
  });

  test('la misma entrada da el mismo vuelo a 30 y a 144 FPS', () {
    FlightState fly(double fps) {
      final physics = FlightPhysics(world: FakeWorld());
      final s = FlightState(
        position: Vector3(0, radius + 20, 0),
        forward: Vector3(1, 0, 0),
        mode: MotionMode.airborne,
        speed: 8,
      );
      final clock = FixedStep();
      for (var i = 0; i < fps * 3; i++) {
        final n = clock.advance(1 / fps);
        for (var k = 0; k < n; k++) {
          physics.step(s, const FlightInput(turn: 0.5, pitch: -0.3), clock.step);
        }
      }
      return s;
    }

    final a = fly(30), b = fly(144);
    expect(a.position.distanceTo(b.position), lessThan(1e-6));
    expect(a.speed, closeTo(b.speed, 1e-9));
  });

  test('setLerp queda entre los dos estados', () {
    final a = FlightState(position: Vector3(0, 100, 0), forward: Vector3(1, 0, 0));
    final b = FlightState(
      position: Vector3(1, 100, 0),
      forward: Vector3(0, 0, 1),
      bank: 1,
    );
    final m = a.copy()..setLerp(a, b, 0.5);
    expect(m.position.x, closeTo(0.5, 1e-9));
    expect(m.bank, closeTo(0.5, 1e-9));
    expect(m.forward.length, closeTo(1, 1e-6));
    expect(m.forward.dot(m.up), closeTo(0, 1e-6));
  });
}
