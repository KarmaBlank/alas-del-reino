import 'dart:math' as math;

import 'package:alas_del_reino/features/flight/domain/flight_abilities.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:alas_del_reino/features/flight/domain/thermal_field.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const radius = 100.0;

/// Mundo de prueba: suelo liso a [ground] sobre el mar, con una meseta
/// opcional en el polo norte y corrientes opcionales.
class FakeWorld implements FlightWorld {
  FakeWorld({this.ground = 1, this.plateau, this.thermals});
  final double ground;
  final double? plateau;
  final ThermalField? thermals;

  @override
  double get seaRadius => radius;

  double _ground(Vector3 d) =>
      plateau != null && d.y > 0.999 ? plateau! : ground;

  @override
  double surfaceRadius(Vector3 d) => radius + math.max(_ground(d), 0);

  @override
  double floorRadius(Vector3 d) => radius + _ground(d);

  @override
  bool isWater(Vector3 d) => _ground(d) <= 0;

  @override
  double updraft(Vector3 p) => thermals?.lift(p) ?? 0;

  /// Un poste (opcional) que sale del suelo en [post], para probar choques.
  Vector3? post;

  @override
  Vector3? obstaclePush(Vector3 p, double r) {
    final c = post;
    if (c == null) return null;
    final up = c.normalized();
    final d = p - c;
    final lateral = d - up * d.dot(up);
    final len = lateral.length;
    if (len >= 0.5 + r || d.dot(up) > 20) return null;
    return lateral.normalized() * (0.5 + r - len);
  }
}

FlightState airborne({double altitude = 8, int charges = 0}) => FlightState(
  position: Vector3(0, radius + altitude, 0),
  forward: Vector3(0, 0, 1),
  mode: MotionMode.airborne,
  speed: 4.5,
  charges: charges.toDouble(),
);

FlightState standing({double altitude = 1.12}) => FlightState(
  position: Vector3(0, radius + altitude, 0),
  forward: Vector3(0, 0, 1),
);

void run(FlightPhysics p, FlightState s, FlightInput input, double seconds) {
  for (var t = 0.0; t < seconds; t += 1 / 60) {
    p.step(s, input, 1 / 60);
  }
}

void tap(FlightPhysics p, FlightState s) {
  p.step(s, const FlightInput(action: true), 1 / 60);
  p.step(s, FlightInput.none, 1 / 60);
}

double alt(FlightState s) => s.position.length - radius;

void main() {
  group('en el suelo', () {
    test('caminar avanza y se queda pegado al suelo', () {
      final p = FlightPhysics(world: FakeWorld());
      final s = standing();
      run(p, s, const FlightInput(pitch: 1), 2);
      expect(s.isGrounded, isTrue);
      expect(s.position.z, greaterThan(3));
      expect(alt(s), closeTo(1 + const FlightTuning().groundOffset, 1e-4));
    });

    test('correr es más rápido que caminar', () {
      final p = FlightPhysics(world: FakeWorld());
      final walk = standing();
      final runner = standing();
      run(p, walk, const FlightInput(pitch: 1), 2);
      run(p, runner, const FlightInput(pitch: 1, boost: true), 2);
      expect(runner.position.z, greaterThan(walk.position.z * 1.5));
    });

    test('en el suelo se recargan los aleteos', () {
      final p = FlightPhysics(world: FakeWorld());
      final s = standing();
      run(p, s, FlightInput.none, 2);
      expect(s.charges, p.abilities.flapCharges);
    });

    test('saltar despega, y al bajar aterriza solo', () {
      final p = FlightPhysics(world: FakeWorld());
      final s = standing();
      tap(p, s);
      expect(s.isGrounded, isFalse);
      run(p, s, FlightInput.none, 0.3);
      expect(alt(s), greaterThan(1.5));
      run(p, s, FlightInput.none, 15);
      expect(s.isGrounded, isTrue);
    });

    test('caminar fuera de un risco te pone a planear', () {
      // Meseta de 6 en el polo; alrededor el suelo está a 1.
      final p = FlightPhysics(world: FakeWorld(plateau: 6));
      final s = standing(altitude: 6.12);
      run(p, s, const FlightInput(pitch: 1, boost: true), 2.5);
      expect(s.isGrounded, isFalse);
      expect(alt(s), greaterThan(2)); // sigue en el aire, planeando
    });
  });

  group('rocas y árboles', () {
    double gap(FlightState s, Vector3 post) {
      final up = post.normalized();
      final d = s.position - post;
      return (d - up * d.dot(up)).length;
    }

    test('caminando no se atraviesa un tronco: se rodea', () {
      final post = Vector3(0.1, radius + 1, 3);
      final p = FlightPhysics(world: FakeWorld()..post = post);
      final s = standing();
      for (var t = 0.0; t < 4; t += 1 / 60) {
        p.step(s, const FlightInput(pitch: 1), 1 / 60);
        expect(gap(s, post), greaterThan(0.6));
      }
      // Lo pasó por el costado.
      expect(s.position.z, greaterThan(4));
    });

    test('volando tampoco, y el golpe frena', () {
      final post = Vector3(0.05, radius + 8, 4);
      final world = FakeWorld()..post = post;
      final p = FlightPhysics(world: world);
      final s = airborne();
      var hit = false;
      for (var t = 0.0; t < 2; t += 1 / 60) {
        p.step(s, FlightInput.none, 1 / 60);
        expect(gap(s, post), greaterThan(0.6));
        if (world.obstaclePush(s.position, 0.2) != null) hit = true;
      }
      expect(hit, isTrue);
    });
  });

  group('en el aire', () {
    test('picar acelera mucho y la rapidez se conserva al nivelar', () {
      final p = FlightPhysics(world: FakeWorld(ground: -400));
      final s = airborne(altitude: 300)..speed = 4.5;
      run(p, s, const FlightInput(pitch: -1), 3);
      expect(s.speed, greaterThan(16), reason: 'picada');
      final fast = s.speed;
      run(p, s, FlightInput.none, 2);
      // Planeando recto sigue yendo rápido (no vuelve de golpe a crucero).
      expect(s.speed, greaterThan(fast * 0.55));
      expect(s.speed, greaterThan(p.tuning.cruiseSpeed + 4));
    });

    test('la rapidez de una picada se cambia por altura', () {
      final p = FlightPhysics(world: FakeWorld(ground: -400));
      final slow = airborne(altitude: 200)..speed = 4.5;
      final fast = airborne(altitude: 200)..speed = 20;
      run(p, slow, const FlightInput(pitch: 1), 2);
      run(p, fast, const FlightInput(pitch: 1), 2);
      expect(alt(fast) - alt(slow), greaterThan(8));
    });

    test('el aleteo es suave: la subida crece sin tirones', () {
      final p = FlightPhysics(world: FakeWorld(ground: 0));
      final s = airborne(charges: 1);
      run(p, s, FlightInput.none, 1); // planeo estable
      final start = alt(s);
      var prev = s.climb;
      p.step(s, const FlightInput(action: true), 1 / 60);
      var maxJump = (s.climb - prev).abs();
      var top = alt(s);
      for (var i = 0; i < 90; i++) {
        prev = s.climb;
        p.step(s, FlightInput.none, 1 / 60);
        maxJump = math.max(maxJump, (s.climb - prev).abs());
        top = math.max(top, alt(s));
      }
      // Sube de verdad...
      expect(top - start, greaterThan(0.4));
      // ...pero ningún cuadro cambia la velocidad vertical de golpe.
      expect(maxJump, lessThan(0.15));
    });

    test('planear avanza mucho más de lo que baja', () {
      final p = FlightPhysics(world: FakeWorld(ground: 0));
      final s = airborne(altitude: 10);
      run(p, s, FlightInput.none, 3);
      final dropped = 10 - alt(s);
      expect(dropped, greaterThan(0));
      expect(s.position.z / dropped, greaterThan(5)); // fineza de planeo
    });

    test('mejor nivel = planeo más largo', () {
      final p1 = FlightPhysics(world: FakeWorld(ground: 0));
      final p5 = FlightPhysics(
        world: FakeWorld(ground: 0),
        abilities: FlightAbilities.forLevel(5),
      );
      final a = airborne(altitude: 10);
      final b = airborne(altitude: 10);
      run(p1, a, FlightInput.none, 4);
      run(p5, b, FlightInput.none, 4);
      expect(alt(b), greaterThan(alt(a)));
    });

    test('cada aleteo gasta una carga; sin cargas no hay impulso', () {
      final p = FlightPhysics(world: FakeWorld(ground: 0));
      final s = airborne(charges: 1);
      tap(p, s);
      expect(s.charges, lessThan(1));
      run(p, s, FlightInput.none, 0.3);
      final lift = s.lift;
      expect(lift, greaterThan(1));
      run(p, s, FlightInput.none, 2);
      tap(p, s);
      run(p, s, FlightInput.none, 0.3);
      expect(s.lift, lessThan(lift / 2));
    });

    test('mantener presionado no da impulsos infinitos', () {
      final p = FlightPhysics(
        world: FakeWorld(ground: 0),
        abilities: FlightAbilities.forLevel(5),
      );
      final s = airborne(charges: 10);
      run(p, s, const FlightInput(action: true), 1);
      expect(s.charges, greaterThan(8.5));
    });

    test('el techo es suave: no se puede pasar, pero no castiga', () {
      final p = FlightPhysics(world: FakeWorld(ground: 0));
      final s = airborne(altitude: 13, charges: 2);
      tap(p, s);
      // Cerca del techo el aleteo rinde poco.
      expect(s.flapPower, lessThan(p.abilities.flapLift * 0.5));
      final s2 = airborne(altitude: 14.5);
      run(p, s2, FlightInput.none, 1);
      expect(alt(s2), lessThan(14.5));
    });

    test('las corrientes ascendentes elevan y recargan', () {
      final column = Thermal(
        direction: Vector3(0, 1, 0),
        radius: 50,
        strength: 4,
        baseRadius: radius,
        height: 40,
      );
      final p = FlightPhysics(
        world: FakeWorld(ground: 0, thermals: ThermalField([column])),
      );
      final s = airborne(altitude: 5);
      run(p, s, FlightInput.none, 2);
      expect(alt(s), greaterThan(7));
      expect(s.charges, greaterThan(1));
    });

    test('nunca atraviesa el suelo, aunque pique', () {
      final p = FlightPhysics(world: FakeWorld());
      final s = airborne(altitude: 3);
      run(p, s, const FlightInput(pitch: -1), 5);
      expect(alt(s), greaterThanOrEqualTo(1));
      expect(s.isGrounded, isTrue);
    });

    test('girar a la derecha se mueve hacia la derecha', () {
      final p = FlightPhysics(world: FakeWorld(ground: 0));
      final s = airborne();
      final right = s.right;
      run(p, s, const FlightInput(turn: 1), 1);
      expect(s.position.dot(right), greaterThan(0.5));
    });

    test('adelante sigue unitario y tangente tras volar lejos', () {
      final p = FlightPhysics(
        world: FakeWorld(ground: 0),
        abilities: FlightAbilities.forLevel(5),
      );
      final s = airborne(altitude: 20);
      run(p, s, const FlightInput(boost: true), 30);
      expect(s.forward.length, closeTo(1, 1e-6));
      expect(s.forward.dot(s.up), closeTo(0, 1e-6));
    });
  });

  test('ThermalField.generate pone corrientes sobre tierra', () {
    final field = ThermalField.generate(
      seed: 1,
      elevationAt: (d) => d.y, // "tierra" en el hemisferio norte
      surfaceRadius: (_) => radius,
      count: 20,
    );
    expect(field.thermals, hasLength(20));
    expect(field.thermals.every((t) => t.direction.y >= 0.05), isTrue);
  });

  group('en el agua', () {
    // Mar de 8 de profundidad.
    FlightPhysics sea() => FlightPhysics(world: FakeWorld(ground: -8));

    test('planear suave sobre el agua: quedas nadando en la superficie', () {
      final p = sea();
      final s = airborne(altitude: 1);
      run(p, s, FlightInput.none, 4);
      expect(s.isGrounded, isTrue);
      expect(s.inWater, isTrue);
    });

    test('picar con velocidad: te zambulles y bajas', () {
      final p = sea();
      final s = airborne(altitude: 4)..speed = 8;
      run(p, s, const FlightInput(pitch: -1), 1.8);
      expect(s.isDiving, isTrue);
      expect(alt(s), lessThan(0));
    });

    test('bajo el agua no atraviesas el fondo', () {
      final p = sea();
      final s = airborne(altitude: 4)..speed = 10;
      run(p, s, const FlightInput(pitch: -1), 6);
      expect(alt(s), greaterThan(-8));
    });

    test('salir rápido del agua te lanza al aire con impulso', () {
      final p = sea();
      final s = airborne(altitude: 4)..speed = 8;
      run(p, s, const FlightInput(pitch: -1), 1.8);
      expect(s.isDiving, isTrue);
      // Brazadas y apuntar hacia arriba.
      for (var i = 0; i < 4; i++) {
        tap(p, s);
        run(p, s, const FlightInput(pitch: 1), 0.25);
      }
      var top = alt(s);
      for (var i = 0; i < 240 && !s.isGrounded; i++) {
        p.step(s, const FlightInput(pitch: 1), 1 / 60);
        top = math.max(top, alt(s));
      }
      expect(top, greaterThan(1.5));
    });
  });
}
