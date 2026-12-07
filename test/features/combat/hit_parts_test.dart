import 'package:alas_del_reino/features/combat/domain/action_fight.dart';
import 'package:alas_del_reino/features/combat/domain/hit_parts.dart';
import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  test('cada cuerpo da cabeza, torso, patas y cola (§18.12)', () {
    final species = [
      for (final s in codexSpecies)
        if (s.implemented && s.plan != BodyPlan.bird) s,
    ].take(12);
    for (final s in species) {
      final b = CreatureBody(CreatureGenome(s, 2), position: Vector3.zero());
      for (var i = 0; i < 60; i++) {
        b.step(1 / 60);
      }
      final parts = b.hitSpheres();
      expect(parts.first.$1, JointKind.head, reason: s.name);
      expect(parts.where((p) => p.$1 == JointKind.spine), isNotEmpty);
      final legs = parts.where((p) => p.$1 == JointKind.thigh).length;
      expect(legs, s.legCount, reason: s.name);
      if (s.tailCount > 0) {
        expect(parts.where((p) => p.$1 == JointKind.tail), isNotEmpty);
      }
      for (final (_, c, r) in parts) {
        expect(r, greaterThan(0.02));
        expect(c.x.isFinite && c.y.isFinite && c.z.isFinite, isTrue);
      }
      // La cabeza es la del cuerpo y el centro cae dentro de alguna.
      expect(parts.first.$2.distanceTo(b.headPosition), lessThan(1e-9));
      expect(
        parts.any((p) => p.$2.distanceTo(b.center) <= p.$3 + 1e-6),
        isTrue,
        reason: s.name,
      );
    }
  });

  test('la hoja toca la parte por donde pasa; la más metida gana', () {
    final parts = <PartSphere>[
      (part: BodyPart.head, center: Vector3(0, 1, 2), radius: 0.2),
      (part: BodyPart.torso, center: Vector3(0, 0.6, 3), radius: 0.4),
      (part: BodyPart.leg, center: Vector3(0, 0.2, 2.6), radius: 0.1),
    ];
    final eye = Vector3.zero();
    // Un tajo de derecha a izquierda a la altura de la cabeza.
    Vector3 dir(double x, double y) => Vector3(x, y, 2)..normalize();
    final head = HitParts.sweep(
      eye: eye,
      hand0: dir(1, 0.5),
      tip0: dir(1.5, 1),
      hand1: dir(-1, 0.5),
      tip1: dir(-1.5, 1),
      reach: 2.4,
      parts: parts,
    );
    expect(head?.part, BodyPart.head);
    // Bajo, por las patas.
    final leg = HitParts.sweep(
      eye: eye,
      hand0: dir(0.6, 0.06),
      tip0: dir(0.8, 0.2),
      hand1: dir(-0.6, 0.06),
      tip1: dir(-0.8, 0.2),
      reach: 2.7,
      parts: parts,
    );
    expect(leg?.part, BodyPart.leg);
    // Por arriba de todo, nada.
    final none = HitParts.sweep(
      eye: eye,
      hand0: dir(1, 2),
      tip0: dir(1.5, 2.5),
      hand1: dir(-1, 2),
      tip1: dir(-1.5, 2.5),
      reach: 2.4,
      parts: parts,
    );
    expect(none, isNull);
    expect(HitParts.nearest(parts, Vector3(0, 0.9, 2)), BodyPart.head);
    expect(HitParts.nearest(parts, Vector3(0, 0.6, 3.3)), BodyPart.torso);
  });

  test('la parte cambia el daño y el desequilibrio', () {
    const hit = PlayerHit(base: 10, mult: 1.5, poise: 2, heavy: true);
    final h = hit.scaled(BodyPart.head.damage, BodyPart.head.poise);
    expect(h.mult, closeTo(1.5 * 1.3, 1e-9));
    expect(h.poise, closeTo(2 * 1.2, 1e-9));
    expect(h.heavy, isTrue);
    expect(BodyPart.head.damage, greaterThan(BodyPart.torso.damage));
    expect(BodyPart.tail.damage, lessThan(BodyPart.leg.damage));
    expect(BodyPart.leg.poise, greaterThan(1), reason: 'las patas tumban');
  });
}
