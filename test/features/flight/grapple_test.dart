import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:alas_del_reino/features/flight/domain/grapple.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// El planeta de verdad: con uno chico, 40 u ya son otra vertical.
const radius = 12500.0;

/// Suelo plano y, desde x = [wallAt], una meseta de [wallHeight] u.
class _World implements FlightWorld {
  _World({this.wallAt = 1e9, this.wallHeight = 0});
  final double wallAt, wallHeight;

  @override
  double get seaRadius => radius - 100;
  @override
  double surfaceRadius(Vector3 d) =>
      radius + (d.x * radius > wallAt ? wallHeight : 0);
  @override
  double floorRadius(Vector3 d) => surfaceRadius(d);
  @override
  bool isWater(Vector3 d) => false;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) => null;
}

/// El gancho y el planeo a pie (`santuarios_y_mazmorras.md` §3.1–3.2).
void main() {
  const t = FlightTuning.traveler;
  final up = Vector3(0, 1, 0), east = Vector3(1, 0, 0);

  FlightPhysics walker([FlightWorld? w]) =>
      FlightPhysics(world: w ?? _World(), tuning: t, canFly: false)
        ..footGlide = FootGlide.levels.first;

  FlightState at(double height, {double speed = 0, double climb = 0}) =>
      FlightState(
        position: up * (radius + t.groundOffset + height),
        forward: east.clone(),
        speed: speed,
        climb: climb,
        mode: height > 0 ? MotionMode.falling : MotionMode.grounded,
      );

  double height(FlightState s) => s.position.length - radius - t.groundOffset;

  GrappleLine line(Vector3 to, FlightState s, [int level = 1]) =>
      GrappleLine(() => to, to.distanceTo(s.position),
          reel: GrappleTuning.level(level)!.reel);

  group('gancho', () {
    test('desde el suelo te levanta y llega al ancla', () {
      final p = walker(), s = at(0);
      p.grapple = line(s.position + east * 25 + up * 15, s);
      var time = 0.0;
      while (!p.grappleArrived && time < 6) {
        p.step(s, FlightInput.none, 1 / 120);
        time += 1 / 120;
      }
      expect(p.grappleArrived, isTrue);
      expect(time, lessThan(3));
      expect(p.grapple, isNull);
      expect(s.climb, greaterThan(2), reason: 'un saltito para subir el borde');
    });

    test('el tirón entra suave, sin golpe', () {
      final p = walker(), s = at(0);
      p.grapple = line(s.position + east * 25 + up * 15, s);
      p.step(s, FlightInput.none, 1 / 120);
      var before = s.velocity;
      for (var i = 0; i < 60; i++) {
        p.step(s, FlightInput.none, 1 / 120);
        expect(s.velocity.distanceTo(before), lessThan(0.5));
        before = s.velocity;
      }
    });

    test('al soltarlo se conserva el impulso', () {
      final p = walker(), s = at(20);
      p.grapple = line(s.position + east * 40 + up * 10, s);
      for (var i = 0; i < 120; i++) {
        p.step(s, FlightInput.none, 1 / 120);
      }
      final before = s.velocity.length;
      expect(before, greaterThan(12));
      p.releaseGrapple(s);
      expect(s.fling, isTrue);
      expect(s.velocity.length, closeTo(before, 1e-6));
      final flat = s.speed;
      for (var i = 0; i < 60; i++) {
        p.step(s, FlightInput.none, 1 / 120);
      }
      expect(s.speed, greaterThan(flat * 0.94), reason: 'medio segundo después');
    });

    test('el hilo no se estira: quien se aleja se columpia', () {
      final p = walker(), s = at(30, speed: 14);
      final to = s.position + up * 12;
      p.grapple = line(to, s);
      var most = 0.0;
      for (var i = 0; i < 40; i++) {
        p.step(s, FlightInput.none, 1 / 120);
        most = most > s.position.distanceTo(to) ? most : s.position.distanceTo(to);
      }
      expect(most, lessThan(12.05));
      expect(s.velocity.length, greaterThan(12), reason: 'no pierde rapidez');
    });

    test('igual a 30 que a 120 pasos por segundo', () {
      Vector3 run(int hz) {
        final p = walker(), s = at(20, speed: 6);
        p.grapple = line(s.position + east * 30 + up * 14, s);
        for (var i = 0; i < hz; i++) {
          p.step(s, FlightInput.none, 1 / hz);
        }
        return s.position;
      }

      expect(run(60).distanceTo(run(240)), lessThan(0.5));
    });

    test('contra una pared trepa y queda arriba', () {
      final p = walker(_World(wallAt: 12, wallHeight: 10)), s = at(0);
      p.grapple = line(s.position + east * 13 + up * 10, s);
      for (var i = 0; i < 480 && !p.grappleArrived; i++) {
        p.step(s, FlightInput(walk: east), 1 / 120);
      }
      expect(p.grappleArrived, isTrue);
      for (var i = 0; i < 180; i++) {
        p.step(s, FlightInput(walk: east, pitch: 1), 1 / 120);
      }
      expect(height(s), greaterThan(9.5));
    });

    test('persigue un ancla que se mueve (tu criatura)', () {
      final p = walker(), s = at(10);
      final to = s.position + east * 20;
      p.grapple = GrappleLine(() => to, 20, arrive: 1.2);
      for (var i = 0; i < 600 && !p.grappleArrived; i++) {
        to.addScaled(east, 6 / 120);
        p.step(s, FlightInput.none, 1 / 120);
      }
      expect(p.grappleArrived, isTrue);
    });
  });

  group('planeo a pie', () {
    const open = FlightInput(action: true);

    test('solo baja, y despacio', () {
      final p = walker(), s = at(30);
      p.step(s, FlightInput.none, 1 / 120);
      var last = 1e9;
      for (var i = 0; i < 1200; i++) {
        p.step(s, open, 1 / 120);
        expect(height(s), lessThanOrEqualTo(last + 1e-6));
        last = height(s);
      }
      expect(s.gliding, isTrue);
      expect(s.climb, closeTo(-1.3, 0.05));
      expect(30 - height(s), inInclusiveRange(11, 16));
    });

    test('frena una caída larga y no pega', () {
      final p = walker(), s = at(30, climb: -18);
      p.step(s, FlightInput.none, 1 / 120);
      for (var i = 0; i < 120; i++) {
        p.step(s, open, 1 / 120);
      }
      expect(s.climb, greaterThan(-1.6));
      expect(height(s), greaterThan(20));
    });

    test('sin el hilo de Viento, Espacio no hace nada', () {
      final p = walker()..footGlide = null, s = at(30);
      p.step(s, FlightInput.none, 1 / 120);
      p.step(s, open, 1 / 120);
      expect(s.gliding, isFalse);
    });

    test('un salto normal no lo abre', () {
      final p = walker(), s = at(0.2);
      p.step(s, FlightInput.none, 1 / 120);
      p.step(s, open, 1 / 120);
      expect(s.gliding, isFalse);
    });

    test('soltar Espacio la cierra y sigues con tu impulso', () {
      final p = walker(), s = at(40, speed: 7);
      p.step(s, FlightInput.none, 1 / 120);
      for (var i = 0; i < 120; i++) {
        p.step(s, open, 1 / 120);
      }
      final v = s.speed;
      p.step(s, FlightInput.none, 1 / 120);
      expect(s.gliding, isFalse);
      expect(s.speed, closeTo(v, 0.1));
    });

    test('cada nivel llega más lejos', () {
      double reach(int level) {
        final p = walker()..footGlide = FootGlide.level(level), s = at(20);
        p.step(s, FlightInput.none, 1 / 120);
        final from = s.position.clone();
        for (var i = 0; i < 6000 && s.isFalling; i++) {
          p.step(s, FlightInput(action: true, pitch: 1, walk: east), 1 / 120);
        }
        return s.position.distanceTo(from);
      }

      final a = reach(1), b = reach(2), c = reach(3);
      expect(a, inInclusiveRange(90, 130));
      expect(b, greaterThan(a * 1.3));
      expect(c, greaterThan(b * 1.3));
    });
  });
}
