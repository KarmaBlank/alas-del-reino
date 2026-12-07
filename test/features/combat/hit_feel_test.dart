import 'package:alas_del_reino/features/combat/domain/action_fight.dart';
import 'package:alas_del_reino/features/combat/domain/combatant.dart';
import 'package:alas_del_reino/features/combat/domain/hit_feedback.dart';
import 'package:alas_del_reino/features/combat/domain/melee.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/spawn_table.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `combate.md` §4.2, §4.6 y §4.8: lo que hace que un golpe se sienta.
void main() {
  group('feedback (§4.6)', () {
    test('parón entre 40 y 70 ms; el fuerte el más largo', () {
      for (final k in SwingKind.values) {
        expect(HitFeedback.hitStop(k), inInclusiveRange(0.04, 0.07));
      }
      expect(
        HitFeedback.hitStop(SwingKind.heavy),
        greaterThan(HitFeedback.hitStop(SwingKind.light1)),
      );
      expect(HitFeedback.knockback(SwingKind.heavy), 1.0);
      expect(HitFeedback.knockback(SwingKind.light1), 0.4);
    });

    test('el material sale del cuerpo y el elemento', () {
      expect(
        HitFeedback.materialOf(BodyPlan.quadruped, [CreatureElement.fire]),
        HitMaterial.flesh,
      );
      expect(
        HitFeedback.materialOf(BodyPlan.biped, [CreatureElement.stone]),
        HitMaterial.hard,
      );
      expect(
        HitFeedback.materialOf(BodyPlan.fish, [CreatureElement.fire]),
        HitMaterial.wet,
      );
      expect(
        HitFeedback.materialOf(BodyPlan.serpent, [CreatureElement.plant]),
        HitMaterial.hard,
      );
    });
  });

  group('la salvaje se encoge con un débil (§4.2)', () {
    ActionFight make() {
      final c = Combatant(
        id: 'w0',
        side: Side.wild,
        species: 1,
        seed: 1,
        level: 5,
        elements: const [CreatureElement.fire],
        maxHp: 60,
        atk: 6,
        def: 4,
        spd: 5,
        techniques: const [],
      );
      final f = ActionFight(
        zoneId: 1,
        wild: [Fighter(c)..pos.setFrom(Vector3(3, 12500, 0))],
        seed: 3,
      );
      f.join('a');
      f.players['a']!.pos.setFrom(Vector3(0, 12500, 0));
      f.firstStrikePending = false;
      return f;
    }

    test('se encoge sin quedar tambaleada (no da ×1,5 ni combo)', () {
      final f = make();
      f.playerHit('a', 'w0', const PlayerHit(base: 8));
      final w = f.fighters['w0']!;
      expect(w.flinch, ActionFight.lightFlinch);
      expect(w.stagger, 0);
      expect(w.openByPlayer, isFalse);
    });

    test('las flechas también la encogen (§17.3)', () {
      final f = make();
      f.playerHit('a', 'w0', const PlayerHit(base: 8, arrow: true));
      expect(f.fighters['w0']!.flinch, ActionFight.lightFlinch);
    });
  });

  group('salvaje de práctica (§4.8)', () {
    test('es de tierra; sin hábitat igual hay una', () {
      final a = SpawnTable.practiceSpecies(Habitat.forest);
      expect(a, isNotNull);
      expect(a!.aquatic, isFalse);
      final b = SpawnTable.practiceSpecies(null);
      expect(b, isNotNull);
      expect(b!.aquatic, isFalse);
    });
  });
}
