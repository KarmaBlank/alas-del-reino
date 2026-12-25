import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_codex.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:alas_del_reino/features/mount/domain/bird.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Un llano seco y enorme.
class _Flat implements FlightWorld {
  static const r = 20000.0;
  @override
  double get seaRadius => r - 5;
  @override
  double surfaceRadius(Vector3 d) => r;
  @override
  double floorRadius(Vector3 d) => r;
  @override
  bool isWater(Vector3 d) => false;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) => null;
}

const _dt = 1 / 120;

/// La física del jinete montado en [g], como en el juego (`Ride`).
FlightPhysics mounted(CreatureGenome g) {
  final wings = MountTuning.abilities(g);
  return FlightPhysics(
    world: _Flat(),
    tuning: MountTuning.forGenome(g)!,
    abilities: wings ?? walkerAbilities,
    canFly: wings != null,
  );
}

double altitude(FlightPhysics p, FlightState s) =>
    s.position.length - _Flat.r - p.tuning.groundOffset;

FlightState onGround(FlightPhysics p, double speed) => FlightState(
  position: Vector3(0, _Flat.r + p.tuning.groundOffset, 0),
  forward: Vector3(1, 0, 0),
  speed: speed,
);

/// Espacio cada vez que rinde, [flaps] veces, yendo a [speed]; después,
/// nariz derecha y sin teclas. Lo más alto que llegó y si sigue volando a
/// los 6 s.
(double, bool) takeOff(
  CreatureGenome g, {
  required int flaps,
  required double speed,
}) {
  final p = mounted(g);
  final s = onGround(p, speed);
  var done = 0, top = 0.0, last = 0.0;
  for (var i = 0; i < 120 * 6; i++) {
    final press = done < flaps && i % 4 < 2;
    p.step(s, FlightInput(action: press), _dt);
    if (s.flapPower > last + 0.5) done++;
    last = s.flapPower;
    top = math.max(top, altitude(p, s));
  }
  return (top, !s.isGrounded);
}

void main() {
  // `criaturas.md` §20.3: las que vuelan con jinete, de varios planetas.
  final flyers = <SpeciesDef>[];
  for (final seed in const [1000, 8919, 16838]) {
    final c = PlanetCodex.generate(seed);
    flyers.addAll(
      [
        ...c.species,
        ...c.legends.map((l) => l.species),
      ].where(MountTuning.flies),
    );
  }

  test('hay 5 por planeta', () => expect(flyers.length, 15));

  for (final sp in flyers) {
    final g = CreatureGenome(sp, 7);
    final heavy = MountTuning.heavyFlyer(g);
    final p = mounted(g);

    test('${sp.name} (#${sp.number}): al galope despega con 2 aletazos', () {
      final (top, flying) = takeOff(g, flaps: 3, speed: p.tuning.runSpeed);
      expect(flying, isTrue, reason: 'alto ${top.toStringAsFixed(1)}');
      expect(top, greaterThan(3));
    });

    test('${sp.name}: parada, un aletazo no basta', () {
      final (_, flying) = takeOff(g, flaps: 1, speed: 0);
      expect(flying, isFalse);
    });

    test('${sp.name}: sin techo, pasa los picos más altos (> 220 u) y '
        'vuelve al crucero ${heavy ? 5.5 : 6}', () {
      // §20.3 (el dueño, 2026-12-23): sube tan alto como el ave. Los picos
      // llegan a 200 u (`PlanetConfig.maxElevation`). Prueba traída de
      // heavy_flyer_test (61528a68).
      expect(p.abilities.ceiling, birdAbilities.ceiling);
      final s = onGround(p, p.tuning.runSpeed);
      var top = 0.0;
      for (var i = 0; i < 120 * 240 && top < 220; i++) {
        p.step(
          s,
          FlightInput(action: i % 60 < 2, pitch: 0.6, boost: true),
          _dt,
        );
        top = math.max(top, altitude(p, s));
      }
      expect(top, greaterThan(220), reason: sp.name);
      // Sin teclas, vuelve a su crucero.
      for (var i = 0; i < 120 * 40; i++) {
        p.step(s, const FlightInput(), _dt);
      }
      expect(s.speed, closeTo(p.tuning.cruiseSpeed, 0.6));
    });

    test('${sp.name}: el tope con Shift, más lento que el ave', () {
      final s = FlightState(
        position: Vector3(0, _Flat.r + 30, 0),
        forward: Vector3(1, 0, 0),
        mode: MotionMode.airborne,
        speed: p.tuning.cruiseSpeed,
      );
      for (var i = 0; i < 120 * 30; i++) {
        p.step(s, FlightInput(action: i % 60 < 2, boost: true), _dt);
      }
      final top = MountTuning.airTop * (heavy ? 0.75 : 0.85);
      expect(s.speed, lessThanOrEqualTo(top + 1e-6));
      expect(s.speed, greaterThan(top * 0.75 - 0.5));
    });

    test('${sp.name}: aterriza sin daño y sigue corriendo', () {
      final s = onGround(p, p.tuning.runSpeed);
      for (var i = 0; i < 120 * 5; i++) {
        p.step(s, FlightInput(action: i % 60 < 2, pitch: 0.3), _dt);
      }
      for (var i = 0; i < 120 * 60 && !s.isGrounded; i++) {
        p.step(s, const FlightInput(pitch: -0.6), _dt);
      }
      expect(s.isGrounded, isTrue);
      expect(s.speed, lessThanOrEqualTo(p.tuning.runSpeed + 1e-6));
    });
  }

  test('las que no vuelan no despegan', () {
    final c = PlanetCodex.generate(1000);
    final land = c.species.firstWhere(
      (s) => s.mount == MountKind.land && s.airStyle == AirStyle.none,
    );
    expect(MountTuning.abilities(CreatureGenome(land, 1)), isNull);
  });
}
