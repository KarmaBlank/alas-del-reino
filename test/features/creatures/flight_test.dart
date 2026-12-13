import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_flight.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/spawn_table.dart';
import 'package:flutter_test/flutter_test.dart';

/// `combate.md` §18.19: las salvajes con alas pelean en el aire.
void main() {
  test('vuelan las de alas; las demás no', () {
    final grifo = speciesByNumber(70)!, leon = speciesByNumber(134)!;
    expect(CreatureFlight.canFly(grifo), isTrue);
    expect(CreatureFlight.canFly(leon), isTrue);
    // La serpiente emplumada también (`criaturas.md` §17.13: toda ala
    // sirve; antes tenía alas y no volaba).
    expect(CreatureFlight.canFly(speciesByNumber(49)!), isTrue);
    for (final s in codexSpecies) {
      if (!s.wings) expect(CreatureFlight.canFly(s), isFalse, reason: s.name);
    }
  });

  test('despega con la meta alta y aterriza recién cerca del suelo', () {
    bool f(double g, double b, bool was) =>
        CreatureFlight.airborne(goalAlt: g, bodyAlt: b, was: was);
    expect(f(1.0, 0, false), isFalse);
    expect(f(2.0, 0, false), isTrue);
    // Volando, la meta baja pero ella sigue alta: no cae de golpe.
    expect(f(0.2, 4, true), isTrue);
    expect(f(0.2, 0.5, true), isFalse);
    // Sin parpadeo: entre aterrizar y despegar sigue como estaba.
    expect(f(1.0, 2, true), isTrue);
  });

  test('en el aire alcanza al ave planeando, no a la picada', () {
    for (final size in [0.5, 1.0, 1.5, 2.5]) {
      final v = CreatureFlight.speed(size);
      expect(v, inInclusiveRange(10.0, 15.0));
    }
  });

  test('la voladora de práctica es un grifo o un león alado territorial', () {
    final s = SpawnTable.practiceFlier()!;
    expect(CreatureFlight.canFly(s), isTrue);
    expect(s.plan, BodyPlan.quadruped);
    expect(s.temperament, Temperament.territorial);
  });

  test('el cuerpo sube, se mantiene entero y baja a pisar', () {
    final body = CreatureBody(
      CreatureGenome(speciesByNumber(70)!, 3),
      ground: LocalGround(),
    )..airborne = true;
    // 3 s subiendo y avanzando.
    for (var i = 0; i < 180; i++) {
      body.desiredVelocity.setValues(4, 3, 0);
      body.step(1 / 60);
    }
    expect(body.center.y, greaterThan(5));
    for (final v in body.frames) {
      expect(v.isFinite, isTrue);
    }
    // El lomo va parejo detrás de la cabeza (no cuelga la cola).
    final head = body.spine.point(0).y,
        tail = body.spine.point(body.spine.count - 1).y;
    expect((head - tail).abs(), lessThan(body.genome.size * 1.2));
    // Las patas recogidas: lejos del suelo.
    for (final f in body.feet) {
      expect(f.position.y, greaterThan(2));
    }
    // Baja planeando y al tocar fondo deja de volar.
    for (var i = 0; i < 600 && body.airborne; i++) {
      body.desiredVelocity.setValues(2, -3, 0);
      body.step(1 / 60);
      final alt = body.center.y;
      if (alt < CreatureFlight.landBody) body.airborne = false;
    }
    expect(body.airborne, isFalse);
    for (var i = 0; i < 120; i++) {
      body.desiredVelocity.setZero();
      body.step(1 / 60);
    }
    // Ya en el suelo, nada se hunde.
    expect(body.center.y, inInclusiveRange(0.0, 2.0));
    for (final v in body.frames) {
      expect(v.isFinite, isTrue);
    }
  });
}
