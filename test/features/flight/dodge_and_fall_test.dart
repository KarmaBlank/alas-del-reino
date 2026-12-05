import 'package:alas_del_reino/features/flight/domain/fall_pose.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import 'flight_physics_test.dart' show FakeWorld, radius;

const dt = 1 / 120;

FlightState standing(FlightPhysics p) => FlightState(
      position: Vector3(0, radius + 1 + p.tuning.groundOffset, 0),
      forward: Vector3(0, 0, 1),
    );

/// Distancia sobre la superficie entre dos puntos (cerca uno del otro).
double flat(Vector3 a, Vector3 b) {
  final up = a.normalized();
  final d = b - a;
  return (d - up * d.dot(up)).length;
}

void main() {
  group('Esquiva (loop_criaturas.md §14)', () {
    test('sin dirección: paso atrás de ~2 u en 0,35 s, sin girarse', () {
      final p = FlightPhysics(world: FakeWorld(), canFly: false);
      final s = standing(p);
      final start = s.position.clone();
      p.step(s, const FlightInput(dodge: true), dt);
      expect(s.dodge, greaterThan(0));
      expect(p.invulnerable(s), isTrue);
      var t = dt;
      while (s.dodge > 0) {
        p.step(s, const FlightInput(), dt);
        t += dt;
      }
      expect(t, closeTo(p.tuning.dodgeTime, 2 * dt));
      expect(flat(start, s.position), closeTo(p.tuning.dodgeDistance, 0.1));
      // Fue hacia atrás: mira igual que antes.
      expect(s.forward.z, closeTo(1, 1e-3));
      expect((s.position - start).z, lessThan(0));
    });

    test('con dirección: gira hacia ella y rueda hacia allá', () {
      final p = FlightPhysics(world: FakeWorld(), canFly: false);
      final s = standing(p);
      final start = s.position.clone();
      final walk = Vector3(1, 0, 0);
      p.step(s, FlightInput(dodge: true, walk: walk), dt);
      expect(s.forward.x, closeTo(1, 1e-6));
      while (s.dodge > 0) {
        p.step(s, FlightInput(walk: walk), dt);
      }
      expect((s.position - start).x, greaterThan(1.8));
    });

    test('solo es invulnerable al principio y hay que esperar para repetir',
        () {
      final p = FlightPhysics(world: FakeWorld(), canFly: false);
      final s = standing(p);
      p.step(s, const FlightInput(dodge: true), dt);
      for (var i = 0; i < 30; i++) {
        p.step(s, const FlightInput(), dt); // 0,25 s
      }
      expect(p.invulnerable(s), isFalse);
      while (s.dodge > 0) {
        p.step(s, const FlightInput(), dt);
      }
      // Recién terminó: Ctrl no hace nada todavía.
      p.step(s, const FlightInput(dodge: true), dt);
      expect(s.dodge, 0);
      for (var i = 0; i < 0.6 * 120; i++) {
        p.step(s, const FlightInput(), dt);
      }
      p.step(s, const FlightInput(dodge: true), dt);
      expect(s.dodge, greaterThan(0));
    });

    test('en el agua no se esquiva', () {
      final p = FlightPhysics(world: FakeWorld(ground: -2), canFly: false);
      final s = FlightState(
        position: Vector3(0, radius + p.tuning.groundOffset, 0),
        forward: Vector3(0, 0, 1),
        inWater: true,
      );
      p.step(s, const FlightInput(dodge: true), dt);
      expect(s.dodge, 0);
    });
  });

  group('Impacto al aterrizar (para el daño por caída, §14.1)', () {
    test('un salto aterriza suave', () {
      final p = FlightPhysics(world: FakeWorld(), canFly: false);
      final s = standing(p);
      p.step(s, const FlightInput(action: true), dt);
      var impact = 0.0;
      for (var i = 0; i < 400 && !s.isGrounded; i++) {
        p.step(s, const FlightInput(), dt);
        impact = s.impact > 0 ? s.impact : impact;
      }
      expect(s.isGrounded, isTrue);
      expect(impact, lessThan(5));
    });

    test('caer desde muy alto en picada golpea fuerte', () {
      final p = FlightPhysics(world: FakeWorld(), canFly: false);
      final s = FlightState(
        position: Vector3(0, radius + 200, 0),
        forward: Vector3(0, 0, 1),
        mode: MotionMode.falling,
      );
      var impact = 0.0;
      for (var i = 0; i < 120 * 30 && !s.isGrounded; i++) {
        p.step(s, const FlightInput(pitch: 1), dt);
        if (s.impact > 0) impact = s.impact;
      }
      expect(impact, greaterThan(20));
      // El valor dura un solo paso.
      p.step(s, const FlightInput(), dt);
      expect(s.impact, 0);
    });

    test('caer al agua no golpea', () {
      final p = FlightPhysics(world: FakeWorld(ground: 0), canFly: false);
      final s = FlightState(
        position: Vector3(0, radius + 100, 0),
        forward: Vector3(0, 0, 1),
        mode: MotionMode.falling,
      );
      for (var i = 0; i < 120 * 30 && s.isFalling; i++) {
        p.step(s, const FlightInput(pitch: 1), dt);
        expect(s.impact, 0);
      }
    });
  });

  group('Paracaídas o caída normal (§14)', () {
    test('un salto es caída normal', () {
      final p = FlightPhysics(world: FakeWorld(), canFly: false);
      final s = standing(p);
      final pose = FallPose();
      p.step(s, const FlightInput(action: true), dt);
      var ever = false;
      for (var i = 0; i < 400 && !s.isGrounded; i++) {
        p.step(s, const FlightInput(), dt);
        pose.update(s);
        ever |= pose.skydiving;
      }
      expect(ever, isFalse);
    });

    test('desde más de 3 u pasa a paracaídas y vuelve al tocar suelo', () {
      final p = FlightPhysics(world: FakeWorld(), canFly: false);
      final s = FlightState(
        position: Vector3(0, radius + 1 + 10, 0),
        forward: Vector3(0, 0, 1),
        mode: MotionMode.falling,
      );
      final pose = FallPose();
      var dropWhenOn = -1.0;
      while (!s.isGrounded) {
        p.step(s, const FlightInput(), dt);
        pose.update(s);
        if (pose.skydiving && dropWhenOn < 0) dropWhenOn = pose.drop;
      }
      expect(dropWhenOn, closeTo(3, 0.2));
      expect(pose.skydiving, isFalse);
    });

    test('montado nunca es paracaídas', () {
      final s = FlightState(
        position: Vector3(0, radius + 50, 0),
        forward: Vector3(0, 0, 1),
        mode: MotionMode.falling,
      );
      final pose = FallPose()..update(s, riding: true);
      s.position = Vector3(0, radius + 40, 0);
      pose.update(s, riding: true);
      expect(pose.skydiving, isFalse);
    });
  });
}
