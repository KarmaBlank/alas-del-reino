import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `criaturas.md` §4.7.2: las del Códice no atraviesan rocas, troncos ni
/// cercas: se resbalan por el costado. Suelo plano (y = 0).

/// Un tronco (cápsula de pie), una roca (elipsoide) o una cerca (cápsula
/// acostada a lo largo de z, baja).
SceneryObstacles solidsOf(List<Obstacle> shapes) {
  final out = <double>[];
  for (final o in shapes) {
    o.writeTo(out);
  }
  return SceneryObstacles()..put('x', Float32List.fromList(out));
}

/// Tronco, roca y cerca (lo que choca, como en el juego).
Obstacle trunk(double x, double z) =>
    Obstacle(Vector3(x, 1.5, z), Vector3(0, 1, 0), 0.3, halfLength: 1.5);
Obstacle rock(double x, double z) =>
    Obstacle(Vector3(x, 0.3, z), Vector3(0, 1, 0), 0.9, squash: 0.6);
/// Como la del corral (`PieceRecords.solids`): ~0,34 u de alto, con
/// ~0,16 u libres por debajo.
Obstacle fence(double x) => Obstacle(
  Vector3(x, 0.25, 0),
  Vector3(0, 0, 1),
  0.09,
  halfLength: 30,
);

/// Cuánto queda adentro de lado (la altura la manda el suelo: un lomo
/// grande sobre una roca baja la toca por arriba).
double side(Vector3? push) =>
    push == null ? 0 : (push - Vector3(0, 1, 0) * push.y).length;

/// Lo más que un eslabón probado (o su esfera de patas) quedó dentro de
/// lo sólido (u), caminando [seconds] s hacia +x.
({double inside, double x, int hits}) walkInto(
  SpeciesDef s,
  SceneryObstacles? w, {
  double seconds = 5,
  double hz = 60,
}) {
  final b = CreatureBody(
    CreatureGenome(s, 1),
    position: Vector3(0, 1, 0),
    heading: Vector3(1, 0, 0),
    ground: LocalGround(),
  );
  if (w != null) b.solids = w.push;
  final sp = 2.0 * math.max(0.6, s.maxSize);
  var inside = 0.0;
  final n = b.spine.count;
  final up = Vector3(0, 1, 0);
  for (var i = 0; i < seconds * hz; i++) {
    b.desiredVelocity.setValues(sp, 0, 0);
    b.step(1 / hz);
    if (w == null) continue;
    for (final k in {0, n ~/ 4, n ~/ 2}) {
      final p = b.spine.point(k);
      final r = b.spine.radii[k];
      inside = math.max(inside, side(w.push(p, r)));
      final h = b.spine.heightAt(b.ground, k);
      final rl = math.max(r, CreatureBody.solidFeet);
      if (rl > r || h > rl + 0.02) {
        inside = math.max(inside, side(w.push(p - up * (h - rl), rl)));
      }
    }
  }
  return (inside: inside, x: b.center.x, hits: b.solidHits);
}

void main() {
  final legged = codexSpecies
      .where((s) => s.plan == BodyPlan.quadruped || s.plan == BodyPlan.biped)
      .toList()
    ..sort((a, b) => a.maxSize.compareTo(b.maxSize));
  // La más chica, una del medio y la más grande.
  final some = [legged.first, legged[legged.length ~/ 2], legged.last];

  test('sin choques, la atraviesa (el control)', () {
    for (final s in some) {
      final r = walkInto(s, null);
      expect(r.x, greaterThan(5), reason: s.name);
    }
  });

  test('un tronco de frente: se resbala por el costado y sigue', () {
    for (final s in some) {
      for (final hz in [60.0, 30.0]) {
        // Un poco corrido: así sabe para qué lado resbalar.
        final w = solidsOf([trunk(4, 0.15)]);
        final r = walkInto(s, w, seconds: 8, hz: hz);
        expect(r.hits, greaterThan(0), reason: s.name);
        expect(r.inside, lessThan(0.05), reason: '${s.name} a $hz Hz');
        // Rodeó: no quedó pegada al tronco.
        expect(r.x, greaterThan(5), reason: '${s.name} a $hz Hz');
      }
    }
  });

  test('una roca: no se mete adentro', () {
    for (final s in some) {
      final r = walkInto(s, solidsOf([rock(4, 0.3)]), seconds: 8);
      expect(r.inside, lessThan(0.05), reason: s.name);
    }
  });

  test('una cerca baja y larga: no pasa por encima ni a través', () {
    for (final s in some) {
      final r = walkInto(s, solidsOf([fence(4)]));
      expect(r.inside, lessThan(0.05), reason: s.name);
      // El centro queda de este lado (la cabeza va adelante).
      expect(r.x, lessThan(4), reason: s.name);
    }
  });
}
