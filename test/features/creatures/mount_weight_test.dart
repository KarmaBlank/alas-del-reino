import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/mount/domain/bird.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import '../flight/flight_physics_test.dart' show FakeWorld, radius;

/// `criaturas.md` §7.3.4: montada en una terrestre, el andar es firme y
/// con peso: arranca, frena y gira según el tamaño, traza curvas a toda
/// carrera y la esquiva es un salto lateral que no la da vuelta.
void main() {
  const dt = 1 / 120;

  ({FlightPhysics p, FlightState s}) rider(CreatureGenome g) {
    final t = MountTuning.forGenome(g)!;
    final p = FlightPhysics(
      world: FakeWorld(),
      abilities: walkerAbilities,
      tuning: t,
      canFly: false,
    );
    final s = FlightState(
      position: Vector3(0, radius + t.groundOffset, 0),
      forward: Vector3(1, 0, 0),
    );
    return (p: p, s: s);
  }

  /// Segundos hasta el 90 % del sprint.
  double timeToSprint(CreatureGenome g) {
    final r = rider(g);
    final top = r.p.tuning.runSpeed;
    for (var i = 0; i < 1200; i++) {
      r.p.step(r.s, FlightInput(walk: Vector3(1, 0, 0), boost: true), dt);
      if (r.s.speed >= 0.9 * top) return i * dt;
    }
    return double.infinity;
  }

  // La montura terrestre más chica y la más grande del Códice.
  final land = codexSpecies.where((s) => s.mount == MountKind.land).toList()
    ..sort((a, b) => a.maxSize.compareTo(b.maxSize));
  final small = CreatureGenome(land.first, 1);
  final big = CreatureGenome(land.last, 1);

  test(
    'arranca con peso: nada de 0 a tope al instante; la grande tarda más',
    () {
      final ts = timeToSprint(small), tb = timeToSprint(big);
      expect(ts, greaterThan(0.5));
      expect(tb, greaterThan(ts));
      expect(tb, lessThan(3));
    },
  );

  test('a toda carrera, un giro de 180° traza una curva (no pivota)', () {
    for (final g in [small, big]) {
      final r = rider(g);
      for (var i = 0; i < 600; i++) {
        r.p.step(r.s, FlightInput(walk: Vector3(1, 0, 0), boost: true), dt);
      }
      var maxRate = 0.0;
      var last = r.s.forward.clone();
      for (var i = 0; i < 600; i++) {
        r.p.step(r.s, FlightInput(walk: Vector3(-1, 0, 0), boost: true), dt);
        final f = r.s.forward;
        final a = math.acos(f.dot(last).clamp(-1.0, 1.0)) / dt;
        // Aceleración de lado = giro × rapidez, con el tope del agarre.
        maxRate = math.max(maxRate, a * r.s.speed.abs());
        last = f.clone();
      }
      expect(maxRate, lessThanOrEqualTo(MountTuning.grip(g) * 1.01));
      expect(r.s.forward.x, lessThan(-0.95), reason: 'terminó dada vuelta');
    }
  });

  test('la esquiva montada es lateral: no cambia hacia dónde mira', () {
    final r = rider(small);
    for (var i = 0; i < 240; i++) {
      r.p.step(r.s, FlightInput(walk: Vector3(1, 0, 0)), dt);
    }
    final f0 = r.s.forward.clone();
    final p0 = r.s.position.clone();
    r.p.step(r.s, FlightInput(walk: Vector3(0, 0, 1), dodge: true), dt);
    for (var i = 0; i < 60; i++) {
      r.p.step(r.s, const FlightInput(), dt);
    }
    expect(r.s.forward.dot(f0), greaterThan(0.99));
    final moved = r.s.position - p0;
    final side = r.s.up.cross(f0);
    expect(moved.dot(side).abs(), greaterThan(0.5));
  });
}
