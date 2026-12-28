import 'dart:math' as math;

import 'package:alas_del_reino/features/combat/domain/action_fight.dart';
import 'package:alas_del_reino/features/combat/domain/body_contact.dart';
import 'package:alas_del_reino/features/combat/domain/combatant.dart';
import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `combate.md` §18.8: el cuerpo de verdad llega a tocar en el tiempo del
/// golpe (lo mide el controlador contra su cuerpo real).
void main() {
  test('desde su distancia, en biteTime el cuerpo queda a su alcance', () {
    final species = [
      for (final s in codexSpecies)
        if (s.implemented && s.legCount == 4) s,
    ].take(4);
    for (final s in species) {
      final g = CreatureGenome(s, 2);
      final b = CreatureBody(g, position: Vector3.zero());
      for (var i = 0; i < 120; i++) {
        b.step(1 / 60);
      }
      final f = Fighter(
        Combatant(
          id: 'w0',
          side: Side.wild,
          species: s.number,
          seed: 2,
          level: 3,
          elements: const [],
          maxHp: 50,
          atk: 5,
          def: 5,
          spd: 5,
          techniques: const [],
        ),
        size: g.size,
      );
      final me = b.center + Vector3(0, 0, f.strikeGap + 0.01);
      final goal = me - Vector3(0, 0, f.playerTouchGap);
      final speed = math.max(8.0, (f.strikeGap - f.playerTouchGap) / ActionFight.biteTime * 1.3);
      for (var t = 0.0; t < ActionFight.biteTime; t += 1 / 60) {
        b.accelScale = CreatureBody.dashAccel;
        final to = goal - b.center;
        to.y = 0;
        final dist = to.length;
        final v = math.min(speed, dist * 12);
        b.desiredVelocity.setFrom(dist < 0.15 ? Vector3.zero() : to * (v / dist));
        b.step(1 / 60);
      }
      final flat = me - b.center..y = 0;
      expect(flat.length, lessThanOrEqualTo(f.contactReach + 0.3), reason: s.name);
      // Y lo que se ve llega al cuerpo del jugador (`golpes_reales.md` §3.6).
      var gap = double.infinity;
      for (final (_, at, r) in b.hitSpheres()) {
        final d = Vector3(at.x - me.x, 0, at.z - me.z).length;
        gap = math.min(gap, d - r - BodyContact.playerRadius);
      }
      expect(gap, lessThanOrEqualTo(0.4), reason: '${s.name}: no me toca');
    }
  });
}
