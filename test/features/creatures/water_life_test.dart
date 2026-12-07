import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_brain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/mount/domain/bird.dart';
import 'package:alas_del_reino/features/mount/domain/bird_genome.dart';
import 'package:alas_del_reino/features/mount/domain/bird_pilot.dart';
import 'package:alas_del_reino/features/mount/domain/ride.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import '../flight/flight_physics_test.dart' show FakeWorld, radius;

/// Tierra en x < 2 u del polo; mar de 5 u de hondo del otro lado.
class _Shore extends FakeWorld {
  _Shore() : super();
  static bool _sea(Vector3 d) => d.x * radius > 2;
  @override
  double surfaceRadius(Vector3 d) => _sea(d) ? radius : radius + 1;
  @override
  double floorRadius(Vector3 d) => _sea(d) ? radius - 5 : radius + 1;
  @override
  bool isWater(Vector3 d) => _sea(d);
}

final _bird = BirdGenome.fromSeed(3);

/// `mount.md` §18 y `criaturas.md` §18.
void main() {
  group('El ave no se para en el agua (mount.md §18)', () {
    test('busca tierra cerca; sin tierra, nada', () {
      final pilot = BirdPilot(_Shore());
      final overSea = Vector3(5, radius, 0).normalized() * radius;
      final dry = pilot.dryNear(overSea, 0.2)!;
      expect(_Shore._sea(dry.normalized()), isFalse);
      expect(dry.distanceTo(overSea), lessThan(15));
      final open = BirdPilot(FakeWorld(ground: -5));
      expect(open.dryNear(Vector3(0, radius, 0), 0.2), isNull);
    });

    test('sola sobre el agua queda suspendida, sin bajar a ella', () {
      final ride = Ride(world: _Shore(), genome: _bird);
      final dir = Vector3(6, radius, 0).normalized();
      final r = RideState(
        rider: FlightState(
          position: Vector3(-1, radius + 1.12, 0),
          forward: Vector3(1, 0, 0),
        ),
        bird: BirdState(
          genome: _bird,
          body: FlightState(
            position: dir * (radius + 1),
            forward: Vector3(0, 0, 1),
            mode: MotionMode.airborne,
          ),
        ),
      );
      ride.pilot.settle(r.bird);
      expect(r.bird.body.isGrounded, isFalse);
      var lowest = double.infinity;
      for (var i = 0; i < 120 * 5; i++) {
        ride.step(r, FlightInput.none, 1 / 120);
        final b = r.bird.body;
        expect(b.isGrounded, isFalse);
        lowest = math.min(
          lowest,
          b.position.length - radius - _bird.groundOffset,
        );
      }
      expect(lowest, greaterThan(BirdPilot.hoverLift(_bird.size) - 0.3));
    });

    test('montada, baja despacio al agua y la roza sin posarse', () {
      final p = FlightPhysics(
        world: FakeWorld(ground: -5),
        tuning: _bird.tuning,
      );
      final s = FlightState(
        position: Vector3(0, radius + 1.5, 0),
        forward: Vector3(0, 0, 1),
        mode: MotionMode.airborne,
        speed: 4,
      );
      for (var i = 0; i < 60 * 6; i++) {
        p.step(s, FlightInput.none, 1 / 60);
        expect(s.isGrounded, isFalse);
        expect(
          s.position.length,
          greaterThanOrEqualTo(radius + _bird.groundOffset - 1e-6),
        );
      }
    });
  });

  group('Montura de agua: bucear con C (mount.md §18.4)', () {
    final water = codexSpecies.firstWhere(
      (s) => s.implemented && s.mount == MountKind.water,
    );
    final land = codexSpecies.firstWhere(
      (s) => s.implemented && s.mount == MountKind.land,
    );

    FlightState swim(double offset) => FlightState(
      position: Vector3(0, radius + offset, 0),
      forward: Vector3(0, 0, 1),
    )..inWater = true;

    test('C en la superficie bucea solo en las de agua', () {
      final t = MountTuning.forGenome(CreatureGenome(water, 2))!;
      expect(t.surfaceDive, isTrue);
      final p = FlightPhysics(
        world: FakeWorld(ground: -10),
        tuning: t,
        canFly: false,
      );
      final s = swim(t.groundOffset);
      for (var i = 0; i < 30; i++) {
        p.step(s, const FlightInput(descend: true), 1 / 60);
      }
      expect(s.mode, MotionMode.diving);
      expect(s.position.length, lessThan(radius));

      final tl = MountTuning.forGenome(CreatureGenome(land, 2))!;
      final pl = FlightPhysics(
        world: FakeWorld(ground: -10),
        tuning: tl,
        canFly: false,
      );
      final sl = swim(tl.groundOffset);
      for (var i = 0; i < 30; i++) {
        pl.step(sl, const FlightInput(descend: true), 1 / 60);
      }
      expect(sl.mode, MotionMode.grounded);
    });
  });

  group('Criaturas y agua (criaturas.md §18)', () {
    final walker = codexSpecies.firstWhere(
      (s) =>
          s.implemented &&
          s.plan == BodyPlan.quadruped &&
          !s.aquatic &&
          s.legCount == 4,
    );

    double midHeight(CreatureBody b) {
      final m = b.spine.point(b.spine.count ~/ 2);
      return b.ground.heightOf(m.x, m.y, m.z);
    }

    test('en agua honda flota con el lomo a ras y no se hunde', () {
      final g = CreatureGenome(walker, 5);
      final b = CreatureBody(
        g,
        position: Vector3.zero(),
        ground: LocalGround(waterHeight: 6),
      );
      for (var i = 0; i < 60 * 10; i++) {
        b.desiredVelocity.setValues(0, 0, i < 300 ? 1 : 0);
        b.step(1 / 60);
      }
      expect(b.swimming, isTrue);
      final r = b.spine.radii[b.spine.count ~/ 2];
      expect(
        midHeight(b),
        closeTo(6 - r * CreatureBody.floatSink, math.max(r * 0.6, 0.1)),
      );
    });

    test('en agua baja camina por el fondo', () {
      final g = CreatureGenome(walker, 5);
      final dry = CreatureBody(g, position: Vector3.zero());
      final wet = CreatureBody(
        g,
        position: Vector3.zero(),
        ground: LocalGround(waterHeight: 0.05),
      );
      for (var i = 0; i < 60 * 3; i++) {
        dry.step(1 / 60);
        wet.step(1 / 60);
      }
      expect(wet.swimming, isFalse);
      expect(midHeight(wet), closeTo(midHeight(dry), 0.02));
    });

    test('al pasear evita el agua', () {
      double maxX({bool Function(Vector3)? avoid}) {
        final brain = CreatureBrain(
          temperament: Temperament.curious,
          active: ActiveTime.always,
          home: Vector3.zero(),
          size: 1,
          seed: 11,
        )..avoid = avoid;
        final p = Vector3.zero();
        var most = 0.0;
        for (var i = 0; i < 10 * 400; i++) {
          brain.decide(0.1, p, Vector3(0, 0, 1), const []);
          p.addScaled(brain.desiredVelocity, 0.1);
          most = math.max(most, p.x);
        }
        return most;
      }

      expect(maxX(), greaterThan(5)); // sin evitar, cruza
      expect(maxX(avoid: (p) => p.x > 2), lessThan(2.5));
    });

    test('la nadadora en nado de superficie sube hasta el jinete', () {
      // La nadadora más grande (en una chica la diferencia no se ve).
      final fish =
          (codexSpecies
                  .where(
                    (s) =>
                        s.implemented &&
                        s.aquatic &&
                        (s.plan == BodyPlan.fish ||
                            s.plan == BodyPlan.manta ||
                            s.plan == BodyPlan.serpent),
                  )
                  .toList()
                ..sort((a, b) => b.maxSize.compareTo(a.maxSize)))
              .first;
      double top({required bool surface}) {
        final b = CreatureBody(
          CreatureGenome(fish, 3),
          position: Vector3(0, 8, 0),
          ground: LocalGround(waterHeight: 10),
        )..surfaceSwim = surface;
        for (var i = 0; i < 60 * 15; i++) {
          final h = b.headPosition;
          b.desiredVelocity.setValues(1, (9.95 - h.y).clamp(-1, 1), 0);
          b.step(1 / 60);
        }
        return b.headPosition.y;
      }

      final r = CreatureBody(
        CreatureGenome(fish, 3),
        position: Vector3.zero(),
      ).spine.radii[0];
      expect(top(surface: false), lessThanOrEqualTo(10 - r * 1.5 + 0.05));
      expect(top(surface: true), greaterThan(10 - r * 1.5 + 0.1));
    });
  });
}
