import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body_fit.dart';
import 'package:alas_del_reino/features/creatures/domain/codex.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Proporciones creíbles (`criaturas.md` §19.2), sobre el Códice entero.
void main() {
  final legged = [
    for (final s in codexSpecies)
      if (s.implemented && s.legCount > 0 && s.plan != BodyPlan.bird) s,
  ];

  test('hay muchas con patas', () => expect(legged.length, greaterThan(80)));

  for (final seed in [1, 2, 3]) {
    test('patas que levantan y sostienen el cuerpo (semilla $seed)', () {
      for (final s in legged) {
        final g = CreatureGenome(s, seed);
        final radii = g.spineRadii();
        final torso = radii.reduce(math.max);
        final k = s.shell ? BodyFit.minLegToTorsoShell : BodyFit.minLegToTorso;
        expect(
          g.legLength,
          greaterThanOrEqualTo(k * torso - 1e-9),
          reason: '${s.name}: pata ${g.legLength} con torso $torso',
        );
        final need = BodyFit.needed(
          BodyFit.volume(radii, g.spineLength),
          s.legCount,
          density: BodyFit.density(s),
        );
        final cap = math.min(
          BodyFit.maxToTorso * torso,
          BodyFit.maxToLeg * g.legLength,
        );
        final old = BodyFit.rawLegRadius(g.legLength, s.legThickness);
        // Sostiene el peso (o llega al tope, sin adelgazar la que ya era
        // gruesa).
        expect(
          g.legRadius,
          greaterThanOrEqualTo(math.min(need, cap) - 1e-9),
          reason: '${s.name}: grosor ${g.legRadius}, hace falta $need',
        );
        expect(g.legRadius, greaterThanOrEqualTo(old - 1e-9));
        // Nada de pilares: el tope solo lo pasa la que ya era así.
        expect(
          g.legRadius,
          lessThanOrEqualTo(math.max(cap, old) + 1e-9),
          reason: s.name,
        );
      }
    });
  }

  test('las grandes tienen la pata más gruesa en proporción (alometría)', () {
    final small = CreatureGenome(speciesByNumber(45)!, 1); // Cachorro de jade
    final big = CreatureGenome(speciesByNumber(46)!, 1); // Jaguar de jade
    double ratio(CreatureGenome g) =>
        g.legRadius / g.spineRadii().reduce(math.max);
    expect(ratio(big), greaterThan(ratio(small)));
  });

  test('el centro de masa queda entre hombros y caderas', () {
    var tight = 0;
    for (final s in legged) {
      final b = CreatureBody(CreatureGenome(s, 1), position: Vector3.zero());
      final com = BodyFit.massCenter(b.spine.radii);
      final anchors = b.legAnchors;
      if (s.legCount == 2) {
        // La bípeda: la cadera bajo el centro de masa (o en la mitad).
        final n = b.spine.count;
        expect(
          (anchors.first - com).abs(),
          lessThanOrEqualTo(math.max(0.0, (n - 1) * 0.5 - com) + 1e-9),
          reason: s.name,
        );
        expect(anchors.first, lessThan(n - 1 + 1e-9));
        continue;
      }
      final front = anchors.first, hind = anchors.last;
      final span = hind - front;
      expect(span, greaterThan(0), reason: s.name);
      // Nunca delante de los hombros (5 % de holgura: las cabezonas de
      // cuerpo corto, con el hombro en el tope del 42 %) ni encima de la
      // cadera; con un 10 % de margen salvo donde la cabeza no deja
      // adelantar los hombros.
      expect(
        com,
        inInclusiveRange(front - 0.05 * span, hind - 0.1 * span + 1e-9),
        reason: '${s.name}: centro $com entre $front y $hind',
      );
      if (com < front + 0.1 * span - 1e-9) tight++;
    }
    // ignore: avoid_print
    print('Con el centro de masa a < 10 % de los hombros: $tight');
  });

  test('cuáles se montan: texto claro para todas (§19.4)', () {
    for (final s in codexSpecies) {
      final l = Codex.rideLabel(s);
      expect(l.startsWith('✓ Se monta'), s.rideable, reason: s.name);
      if (!s.rideable) expect(l, 'No se monta');
    }
    expect(Codex.rideLabel(speciesByNumber(13)!), 'No se monta');
  });

  test('sin patas no cambia nada', () {
    for (final s in codexSpecies) {
      if (s.legCount > 0 && s.plan != BodyPlan.bird) continue;
      final g = CreatureGenome(s, 1);
      expect(g.fit.legFactor, 1);
      expect(g.fit.girthFactor, 1);
    }
  });
}
