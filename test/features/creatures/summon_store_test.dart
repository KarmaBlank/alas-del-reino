import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/companion.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/summon_spot.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `criaturas.md` §7.1.1: guardar e invocar.
void main() {
  Companion comp(int n) {
    final s = codexSpecies[n];
    return Companion(genome: CreatureGenome(s, 7 + n), name: s.name);
  }

  test('quién está afuera y la última se guardan en la partida', () {
    final p = CompanionParty()
      ..add(comp(0))
      ..add(comp(1));
    p.choose(1, Terrain.dry);
    var back = CompanionParty.fromJson(p.toJson());
    expect(back.outIndex, 1);
    expect(back.last, 1);
    expect(back.birdLast, isFalse);
    // Guardada y el ave la última: nada afuera, V invoca al ave.
    p
      ..outIndex = null
      ..birdLast = true;
    back = CompanionParty.fromJson(p.toJson());
    expect(back.outIndex, isNull);
    expect(back.birdLast, isTrue);
    expect(back.last, 1);
  });

  test('una partida vieja (sin «out») no saca a nadie', () {
    final p = CompanionParty()..add(comp(0));
    final j = p.toJson()
      ..remove('out')
      ..remove('last');
    final back = CompanionParty.fromJson(j);
    expect(back.outIndex, isNull);
    expect(back.last, 0);
  });

  test('el cuerpo viaja con el lomo sin perder el paso', () {
    final s = codexSpecies.firstWhere(
      (s) => s.plan == BodyPlan.quadruped && !s.aquatic,
    );
    final b = CreatureBody(
      CreatureGenome(s, 1),
      position: Vector3(0, 1, 0),
      heading: Vector3(1, 0, 0),
      ground: LocalGround(),
    );
    b.desiredVelocity.setValues(1, 0, 0);
    for (var i = 0; i < 60; i++) {
      b.step(1 / 60);
    }
    final c0 = b.center.clone();
    final v0 = b.velocity.clone();
    final feet0 = [for (final f in b.feet) f.position.clone()];
    final delta = Vector3(0.3, 0.05, -0.2);
    b.carry(delta);
    // La columna se guarda en float32: 1e-6 es el redondeo, no un error.
    expect(b.center.distanceTo(c0 + delta), lessThan(1e-6));
    expect(b.velocity.distanceTo(v0), lessThan(1e-9));
    for (var k = 0; k < b.feet.length; k++) {
      expect(b.feet[k].position.distanceTo(feet0[k] + delta), lessThan(1e-6));
    }
  });

  test('la medida de cada criatura sale de su cuerpo', () {
    for (final s in codexSpecies) {
      final need = SummonNeed.of(CreatureGenome(s, 3));
      expect(need.length, greaterThan(0), reason: s.name);
      expect(need.width, greaterThan(0), reason: s.name);
      expect(need.height, greaterThan(0), reason: s.name);
      expect(need.walks || need.swims || need.flies, isTrue, reason: s.name);
      if (s.aquatic) expect(need.walks, isFalse, reason: s.name);
    }
  });
}
