import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:alas_del_reino/features/flight/domain/foot_momentum.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import 'flight_physics_test.dart' show radius;

/// Una loma recta: baja [grade] u por cada u hacia +x (− sube).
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

/// El viajero a pie con inercia (`flight.md` «Momentum a pie»).
void main() {
  const dt = 1 / 60;
  const t = FlightTuning.traveler;

  FlightPhysics walker({double grade = 0, FlightTuning tuning = t}) =>
      FlightPhysics(world: _Slope(grade), tuning: tuning, canFly: false);

  FlightState standing(FlightPhysics p) {
    final d = Vector3(0, 1, 0);
    return FlightState(
      position: d * (p.world.surfaceRadius(d) + t.groundOffset),
      forward: Vector3(1, 0, 0),
    );
  }

  final east = Vector3(1, 0, 0), north = Vector3(0, 0, 1);
  FlightInput go(Vector3 w, {bool run = true, bool jump = false}) =>
      FlightInput(walk: w, boost: run, action: jump);

  double secondsTo(FlightPhysics p, FlightState s, FlightInput input,
      bool Function() done) {
    for (var i = 1; i < 600; i++) {
      p.step(s, input, dt);
      if (done()) return i * dt;
    }
    return double.infinity;
  }

  group('curva de arranque y frenada', () {
    test('de quieto a correr: nada instantáneo, 90 % en ~0,5 s', () {
      final p = walker();
      final s = standing(p);
      p.step(s, go(east), dt);
      expect(s.speed, lessThan(0.2), reason: 'un paso no llega a nada');
      final sec = secondsTo(p, s, go(east), () => s.speed >= 0.9 * t.runSpeed);
      expect(sec, inInclusiveRange(0.35, 0.7));
    });

    test('caminar llega al 90 % en menos de 0,45 s (preciso para pelear)',
        () {
      final p = walker();
      final s = standing(p);
      final sec = secondsTo(
          p, s, go(east, run: false), () => s.speed >= 0.9 * t.walkSpeed);
      expect(sec, lessThan(0.45));
    });

    test('al soltar corriendo resbala un poco y se para firme', () {
      final p = walker();
      final s = standing(p);
      for (var i = 0; i < 120; i++) {
        p.step(s, go(east), dt);
      }
      final from = s.position.clone();
      final sec = secondsTo(p, s, FlightInput.none, () => s.speed == 0);
      final slid = s.position.distanceTo(from);
      expect(sec, lessThan(0.75));
      expect(slid, inInclusiveRange(0.3, 0.8));
    });

    test('soltar Shift baja al paso enseguida (no arrastra la carrera)', () {
      final p = walker();
      final s = standing(p);
      for (var i = 0; i < 120; i++) {
        p.step(s, go(east), dt);
      }
      final sec = secondsTo(p, s, go(east, run: false),
          () => s.speed <= t.walkSpeed * 1.1);
      expect(sec, lessThan(0.3));
    });

    test('la curva nunca se pasa del objetivo', () {
      var v = 0.0;
      for (var i = 0; i < 200; i++) {
        v = FootMomentum.approach(v, 4.2, dt);
        expect(v, lessThanOrEqualTo(4.2));
      }
      for (var i = 0; i < 200; i++) {
        v = FootMomentum.approach(v, 0, dt);
        expect(v, greaterThanOrEqualTo(0));
      }
      expect(v, 0);
    });
  });

  group('giro corriendo', () {
    test('gira más ancho corriendo que caminando', () {
      expect(FootMomentum.turnRate(1), 10);
      expect(FootMomentum.turnRate(4.2), inInclusiveRange(4.5, 6.5));
    });

    test('un giro de 90° derrapa: sigue un poco hacia donde iba', () {
      final p = walker();
      final s = standing(p);
      for (var i = 0; i < 120; i++) {
        p.step(s, go(east), dt);
      }
      final x0 = s.position.x;
      for (var i = 0; i < 30; i++) {
        p.step(s, go(north), dt);
      }
      // Sin inercia apenas seguiría al este (gira a 10 rad/s); con ella,
      // el derrape lo lleva más allá.
      final mp = walker(tuning: const FlightTuning(swimDepth: 0.3));
      final m = standing(mp);
      for (var i = 0; i < 120; i++) {
        mp.step(m, go(east), dt);
      }
      final m0 = m.position.x;
      for (var i = 0; i < 30; i++) {
        mp.step(m, go(north), dt);
      }
      expect(s.position.x - x0, greaterThan((m.position.x - m0) + 0.15));
      // Y el derrape se apaga solo.
      for (var i = 0; i < 40; i++) {
        p.step(s, go(north), dt);
      }
      expect(s.drift.length, lessThan(0.1));
      expect(s.forward.dot(north), greaterThan(0.99));
    });

    test('media vuelta corriendo: frena, se da vuelta y sale', () {
      final p = walker();
      final s = standing(p);
      for (var i = 0; i < 120; i++) {
        p.step(s, go(east), dt);
      }
      final west = -east;
      final sec = secondsTo(p, s, go(west),
          () => s.forward.dot(west) > 0.99 && s.velocity.dot(west) > 2);
      expect(sec, inInclusiveRange(0.4, 1.4));
    });
  });

  group('laderas', () {
    test('cuesta abajo gana rapidez; cuesta arriba pierde', () {
      double steady(double grade) {
        final p = walker(grade: grade);
        final s = standing(p);
        for (var i = 0; i < 180; i++) {
          p.step(s, go(east), dt);
        }
        return s.speed;
      }

      expect(steady(0), closeTo(t.runSpeed, 0.05));
      expect(steady(0.5), greaterThan(t.runSpeed * 1.2));
      expect(steady(-0.5), lessThan(t.runSpeed * 0.9));
    });

    test('lo ganado bajando se lleva un rato al llano', () {
      final down = walker(grade: 0.6);
      final s = standing(down);
      for (var i = 0; i < 180; i++) {
        down.step(s, go(east), dt);
      }
      final fast = s.speed;
      expect(fast, greaterThan(t.runSpeed * 1.25));
      // Mismo estado, ahora en llano.
      final flat = walker();
      final d = s.position.normalized();
      s.position = d * (flat.world.surfaceRadius(d) + t.groundOffset);
      for (var i = 0; i < 30; i++) {
        flat.step(s, go(east), dt);
      }
      expect(s.speed, greaterThan(t.runSpeed * 1.1),
          reason: 'medio segundo después sigue más rápido que correr');
    });
  });

  group('saltar y aterrizar', () {
    test('saltando corriendo se conserva la rapidez en el aire', () {
      final p = walker();
      final s = standing(p);
      for (var i = 0; i < 120; i++) {
        p.step(s, go(east), dt);
      }
      final v0 = s.speed;
      p.step(s, go(east, jump: true), dt);
      expect(s.isFalling, isTrue);
      var air = 0.0;
      while (s.isFalling && air < 3) {
        p.step(s, go(east), dt);
        air += dt;
      }
      expect(air, greaterThan(0.5));
      // Aterriza y sigue corriendo sin frenar de golpe.
      expect(s.isGrounded, isTrue);
      expect(s.speed, greaterThan(0.9 * v0));
    });

    test('una caída fuerte cuesta rapidez al aterrizar, no la corta', () {
      expect(FootMomentum.landKeep(3), 1);
      expect(FootMomentum.landKeep(8), closeTo(0.8, 1e-9));
      expect(FootMomentum.landKeep(40), closeTo(0.6, 1e-9));
    });
  });

  test('las monturas siguen con su resorte (sin inercia a pie)', () {
    const mount = FlightTuning(groundResponse: 8, groundBrake: 8);
    expect(mount.footMomentum, isFalse);
    final p = walker(tuning: mount);
    final s = standing(p);
    for (var i = 0; i < 18; i++) {
      p.step(s, go(east), dt);
    }
    // 0,3 s con resorte 8: ~91 % de correr, como antes.
    expect(s.speed, closeTo(t.runSpeed * 0.91, 0.05));
    expect(s.drift.length, 0);
  });
}
