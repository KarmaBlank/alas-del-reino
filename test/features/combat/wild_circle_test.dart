import 'dart:math' as math;

import 'package:alas_del_reino/features/combat/domain/action_fight.dart';
import 'package:alas_del_reino/features/combat/domain/combatant.dart';
import 'package:alas_del_reino/features/combat/domain/fixed_step.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const dt = CombatStep.dt;
const r = 12500.0;

/// `combate.md` §18.2: la salvaje ronda de frente, no te rodea (si te
/// rodea, el bloqueo de frente no sirve).
void main() {
  test('una salvaje no te rodea: queda en ~45° de donde empezó', () {
    for (final seed in [1, 2, 3, 4, 5]) {
      final c = Combatant(
        id: 'w0',
        side: Side.wild,
        species: 2,
        seed: seed,
        level: 3,
        elements: const [CreatureElement.fire],
        maxHp: 5000,
        atk: 5,
        def: 0,
        spd: 6,
        techniques: const [],
      );
      final f = ActionFight(zoneId: 1, wild: [Fighter(c, size: 1)], seed: seed)
        ..firstStrikePending = false;
      f.join('a');
      final me = Vector3(0, r, 0);
      final w = f.fighters['w0']!;
      w.pos.setValues(0, r, 3);
      var widest = 0.0;
      for (var i = 0; i < 60 * 20; i++) {
        f.players['a']!.pos.setFrom(me);
        f.step(dt);
        final to = w.goal - w.pos;
        final step = w.speed * dt;
        w.pos.add(to.length > step ? to.normalized() * step : to);
        final ang = math.atan2(w.pos.x, w.pos.z).abs();
        if (ang > widest) widest = ang;
      }
      expect(widest * 180 / math.pi, lessThan(45), reason: 'semilla $seed');
    }
  });
}
