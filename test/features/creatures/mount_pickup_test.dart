import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_pickup.dart';
import 'package:alas_del_reino/features/interaction/domain/interact_target.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `combate.md` §17.10.5: la compañera llamada con X llega a montarte.
void main() {
  test('el costado al que corre queda dentro del alcance de montar', () {
    for (final size in [0.4, 0.8, 1.0, 1.5, 2.0, 3.0]) {
      // El centro del cuerpo va a ~1 × tamaño del suelo (el lomo).
      final d = math.sqrt(
        math.pow(MountPickup.gap(size), 2) + math.pow(size * 1.0, 2),
      );
      expect(d, lessThan(MountPickup.reach(size) * 0.8), reason: '$size');
    }
  });

  test('el puesto de seguir quedaba fuera (por qué no llegaba)', () {
    // Detrás y al costado: (1,5 + 1,2 × tamaño) × √1,25, más el lomo.
    final size = 1.0;
    final follow = (1.5 + 1.2 * size) * math.sqrt(1.25);
    final d = math.sqrt(follow * follow + size * size);
    expect(d, greaterThan(MountPickup.reach(size)));
  });

  test('corre a tope lejos y frena al llegar sin quedarse quieta', () {
    expect(MountPickup.pace(20), 1.0);
    expect(MountPickup.pace(0.5), inInclusiveRange(0.25, 0.3));
    expect(MountPickup.pace(0), greaterThan(0));
  });

  mountAimTests();
}

/// `criaturas.md` §7.2.2: montar es fácil con cualquier tamaño (dueño,
/// obra-v3: «montar es difícil con criaturas altas»).
void mountAimTests() {
  final tall =
      codexSpecies
          .where(
            (s) =>
                s.implemented &&
                s.rideable &&
                s.plan != BodyPlan.bird &&
                s.mount == MountKind.land,
          )
          .toList()
        ..sort((a, b) => b.maxSize.compareTo(a.maxSize));
  final some = [tall.first, tall[tall.length ~/ 2], tall.last];

  for (final s in some) {
    group(s.name, () {
      late CreatureBody b;
      late double size;
      setUp(() {
        final g = CreatureGenome(s, 1);
        size = g.size;
        b = CreatureBody(g, position: Vector3.zero());
        for (var i = 0; i < 60; i++) {
          b.step(1 / 60);
        }
      });
      List<(Vector3, double)> spheres() => [
        for (final (_, p, r) in b.hitSpheres()) (p, r),
      ];
      // El jugador a su costado, a 0,3 u del borde de su flanco.
      (Vector3, Vector3) beside() {
        final c = b.center;
        final side = b.forward.cross(Vector3(0, 1, 0))..normalize();
        var edge = 0.0;
        for (final (p, r) in spheres()) {
          final d = (p - c).dot(side) + r;
          if (d > edge) edge = d;
        }
        final me = Vector3(c.x, 0, c.z) + side * (edge + 0.3);
        // El suelo de la prueba es el plano y = 0 y «arriba» es +y; el
        // planeta mide arriba desde el centro: se corre lejos del origen.
        return (me, side);
      }

      Vector3 lift(Vector3 p) => p + Vector3(0, 1000, 0);
      List<(Vector3, double)> lifted() => [
        for (final (p, r) in spheres()) (lift(p), r),
      ];

      test('a su lado, mirándola de frente aunque el lomo vaya alto', () {
        final (me, side) = beside();
        final eye = me + Vector3(0, 0.44, 0);
        final r = MountPickup.aim(
          lifted(),
          eye: lift(eye),
          forward: -side,
          traveler: lift(me),
          size: size,
        );
        expect(r, isNotNull);
        // La E la elige: queda en el cono.
        final o = InteractOffer(
          key: 'm',
          point: r!.$1,
          radius: r.$2,
          reach: lift(me).distanceTo(r.$1) + 0.05 - r.$2,
          shyNear: lift(me).distanceTo(r.$1) + 0.05,
          label: 'E  Montar',
          name: s.name,
          act: () => true,
        );
        expect(
          InteractPicker.pick(
            [o],
            eye: lift(eye),
            forward: -side,
            traveler: lift(me),
          ),
          same(o),
        );
        expect(o.inReach(lift(me)), isTrue);
      });

      test('a su lado, mirando hacia arriba a su lomo o abajo a una pata', () {
        final (me, side) = beside();
        final eye = me + Vector3(0, 0.44, 0);
        for (final pitch in [-0.9, -0.4, 0.4, 0.9]) {
          final f = (-side + Vector3(0, pitch, 0))..normalize();
          expect(
            MountPickup.aim(
              lifted(),
              eye: lift(eye),
              forward: f,
              traveler: lift(me),
              size: size,
            ),
            isNotNull,
            reason: 'cabeceo $pitch',
          );
        }
      });

      test('de espaldas o lejos, no', () {
        final (me, side) = beside();
        final eye = me + Vector3(0, 0.44, 0);
        expect(
          MountPickup.aim(
            lifted(),
            eye: lift(eye),
            forward: side,
            traveler: lift(me),
            size: size,
          ),
          isNull,
        );
        final far = me + side * 3;
        expect(
          MountPickup.aim(
            lifted(),
            eye: lift(far + Vector3(0, 0.44, 0)),
            forward: -side,
            traveler: lift(far),
            size: size,
          ),
          isNull,
        );
      });
    });
  }
}
