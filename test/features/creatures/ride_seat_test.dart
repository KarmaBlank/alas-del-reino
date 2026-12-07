import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:alas_del_reino/features/creatures/domain/spawn_table.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/player/domain/traveler_body.dart';
import 'package:alas_del_reino/features/wildlife/domain/surface_cells.dart';
import 'package:alas_del_reino/features/wildlife/domain/wild_spawner.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import '../flight/flight_physics_test.dart' show FakeWorld, radius;

/// `criaturas.md` §7.3.1 (silla), §7.3.2 (salto) y §5.1 (densidad).
void main() {
  final mounts = [
    for (final s in codexSpecies)
      if (s.implemented && s.mount == MountKind.land && s.legCount == 4) s,
  ];

  group('Silla sobre la columna (§7.3.1)', () {
    test('ni flota ni se hunde: va sobre el lomo real mientras camina', () {
      for (final s in mounts.take(6)) {
        final g = CreatureGenome(s, 4);
        final b = CreatureBody(g, position: Vector3.zero());
        final p = Vector3.zero(), up = Vector3.zero(), fwd = Vector3.zero();
        final prev = Vector3.zero();
        var maxJump = 0.0;
        const gap = 0.05;
        for (var i = 0; i < 60 * 6; i++) {
          final t = i / 60;
          b.desiredVelocity.setValues(
            math.sin(t * 0.7) * 1.2 * g.size,
            0,
            math.cos(t * 0.7) * 1.2 * g.size,
          );
          b.step(1 / 60);
          b.saddleFrom(b.frames, p, up, fwd, gap: gap);
          // Lo que queda entre la silla y la línea de la columna en ese
          // punto es justo el lomo más el hueco: ni más (flota) ni menos
          // (atraviesa).
          final n = b.spine.count;
          final at = b.saddleAt;
          final i0 = at.floor(), k = math.min(i0 + 1, n - 1);
          final f = at - i0;
          final line = b.spine.point(i0) * (1 - f) + b.spine.point(k) * f;
          final h = (p - line).dot(up);
          expect(
            h,
            closeTo(b.saddleGirth * CreatureBody.backTop + gap, 0.02),
            reason: s.name,
          );
          expect(up.dot(Vector3(0, 1, 0)), greaterThan(0.8));
          if (i > 60) maxJump = math.max(maxJump, p.distanceTo(prev));
          prev.setFrom(p);
        }
        // Sin saltos: se mueve como mucho lo que avanza el cuerpo.
        expect(maxJump, lessThan(0.06 * g.size + 0.03), reason: s.name);
      }
    });

    test('la silla va en la cruz: entre los hombros y el medio', () {
      for (final s in mounts) {
        final b = CreatureBody(CreatureGenome(s, 1), position: Vector3.zero());
        final mid = (b.spine.count - 1) / 2;
        expect(b.saddleAt, greaterThan(b.legAnchors[0]), reason: s.name);
        expect(b.saddleAt, lessThan(mid), reason: s.name);
      }
    });

    test('las piernas se abren con el lomo y no lo atraviesan', () {
      final bird = TravelerBody.rideLegs(0.02);
      expect(bird.spread, closeTo(0.45, 1e-9));
      expect(bird.knee, closeTo(2.2, 1e-9));
      var last = 0.0;
      for (final girth in [0.05, 0.08, 0.1, 0.13, 0.2, 0.4]) {
        final out = TravelerBody.kneeOut(girth);
        expect(out, greaterThanOrEqualTo(last), reason: '$girth');
        last = out;
      }
      // Hasta donde da el muslo, la rodilla sale por fuera del costado.
      expect(TravelerBody.kneeOut(0.1), greaterThan(0.1));
      expect(TravelerBody.saddleGap, greaterThan(TravelerBody.ridePelvisDrop));
    });
  });

  group('Saltar montado (§7.3.2)', () {
    CreatureGenome g(String name) =>
        CreatureGenome(codexSpecies.firstWhere((s) => s.name == name), 1);

    test('ciervo y caballo saltan; tortuga y elefante no', () {
      expect(MountTuning.jumps(g('Ciervo de cedro')), isTrue);
      expect(MountTuning.jumps(g('Caballo alado')), isTrue);
      expect(MountTuning.jumps(g('Tortuga gigante')), isFalse);
      expect(MountTuning.jumps(g('Elefante blanco')), isFalse);
      expect(MountTuning.jumpLift(g('Elefante blanco')), 0);
      // Patas largas, más alto que patas cortas.
      expect(
        MountTuning.jumpLift(g('Ciervo de cedro')),
        greaterThan(MountTuning.jumpLift(g('Oso de escarcha'))),
      );
      for (final n in MountTuning.noJump) {
        expect(speciesByNumber(n), isNotNull, reason: '#$n');
      }
    });

    FlightState onGround(FlightTuning t) => FlightState(
      position: Vector3(0, radius + 1 + t.groundOffset, 0),
      forward: Vector3(1, 0, 0),
    );

    double peak(CreatureGenome genome) {
      final t = MountTuning.forGenome(genome)!;
      final p = FlightPhysics(world: FakeWorld(), canFly: false, tuning: t);
      final s = onGround(t);
      final base = s.position.length;
      var top = 0.0;
      // Paso fijo de 120 Hz, como el juego.
      for (var i = 0; i < 240; i++) {
        p.step(s, FlightInput(action: i < 3), 1 / 120);
        top = math.max(top, s.position.length - base);
      }
      return top;
    }

    test('montado salta y vuelve al suelo; la que no salta, no', () {
      final deer = peak(g('Ciervo de cedro'));
      expect(deer, greaterThan(0.8));
      expect(deer, lessThan(3));
      expect(peak(g('Tortuga gigante')), lessThan(1e-6));
    });
  });

  group('Densidad (§5.1 y fauna §13.6)', () {
    test('Códice: ~5,3 por celda (antes ~3,9), tope igual', () {
      final t = SpawnTable(11);
      var filled = 0, total = 0;
      for (var c = 0; c < 400; c++) {
        for (var s = 0; s < SpawnTable.slotsPerCell; s++) {
          total++;
          final p = t.slot(c, 0, 3, s, 0, DayPhase.day, (_) => Habitat.meadow);
          if (p != null) filled++;
        }
      }
      final perCell = filled / 400;
      expect(perCell, greaterThan(4.6));
      expect(perCell, lessThan(6.0));
      expect(total, 400 * 7);
      expect(WildPopulation.maxActive, 48);
    });

    test('fauna: más celdas con animales', () {
      var withAnimals = 0;
      for (var i = 0; i < 600; i++) {
        final cell = SurfaceCell(1, i, 3);
        if (WildSpawner.spawnsIn(5, cell, heightAboveSea: 20).isNotEmpty) {
          withAnimals++;
        }
      }
      expect(withAnimals / 600, greaterThan(0.6));
    });
  });
}
