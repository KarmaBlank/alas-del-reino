import 'package:alas_del_reino/features/combat/domain/action_fight.dart';
import 'package:alas_del_reino/features/combat/domain/combatant.dart';
import 'package:alas_del_reino/features/combat/domain/fixed_step.dart';
import 'package:alas_del_reino/features/combat/domain/wild_moves.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const dt = CombatStep.dt;
const r = 12500.0;

Combatant wolf(int species) => Combatant(
  id: 'w0',
  side: Side.wild,
  species: species,
  seed: 3,
  level: 3,
  elements: const [CreatureElement.water],
  maxHp: 500,
  atk: 5,
  def: 0,
  spd: 6,
  techniques: const [],
);

void main() {
  test('patrón: 2 o 3 ataques, la mordida primero, fijo por especie', () {
    for (var sp = 0; sp < 20; sp++) {
      for (final size in [0.6, 1.0, 1.6]) {
        final p = WildMoves.patternOf(sp, size);
        expect(p.length, inInclusiveRange(2, 3));
        expect(p.first, same(WildMoves.bite));
        expect(WildMoves.patternOf(sp, size), p);
      }
    }
    for (final m in WildMoves.all) {
      expect(m.recover, greaterThan(0.5), reason: 'ventana para castigar');
      expect(m.windup, greaterThanOrEqualTo(0.45), reason: 'se ve venir');
    }
  });

  test('ataca en orden y cierra la vuelta con su técnica', () {
    final f = Fighter(wolf(2), size: 1);
    final seen = <String>[];
    for (var i = 0; i < 8; i++) {
      seen.add(f.techniqueNext ? 'técnica' : f.move.name);
      f.attacks++;
    }
    expect(seen, [
      'Mordida', 'Zarpazo', 'Embestida', 'técnica',
      'Mordida', 'Zarpazo', 'Embestida', 'técnica',
    ]);
  });

  test('pelea de frente: nunca se pega al jugador (ni embistiendo)', () {
    final f = ActionFight(
      zoneId: 1,
      wild: [Fighter(wolf(2), size: 1)],
      seed: 1,
    )..firstStrikePending = false;
    f.join('a');
    final me = Vector3(0, r, 0);
    final w = f.fighters['w0']!;
    w.pos.setValues(0, r, 8);
    var closest = double.infinity;
    final kinds = <WildMoveKind>{};
    for (var i = 0; i < 60 * 20; i++) {
      f.players['a']!.pos.setFrom(me);
      f.step(dt);
      // El cuerpo va hacia su meta (como lo haría el controlador).
      final to = w.goal - w.pos;
      final step = w.speed * dt;
      if (to.length > step) {
        w.pos.add(to.normalized() * step);
      } else {
        w.pos.setFrom(w.goal);
      }
      closest = closest < w.pos.distanceTo(me) ? closest : w.pos.distanceTo(me);
      if (w.state == BrainState.recover) kinds.add(w.lastMove.kind);
    }
    expect(closest, greaterThanOrEqualTo(w.minGap - 0.05));
    expect(kinds, containsAll([WildMoveKind.bite, WildMoveKind.sweep, WildMoveKind.lunge]));
  });

  test('el ataque que le toca viaja en la sala (coop)', () {
    final f = ActionFight(zoneId: 1, wild: [Fighter(wolf(2), size: 1)], seed: 1)
      ..firstStrikePending = false;
    final w = f.fighters['w0']!..attacks = 2; // le toca la embestida
    expect(w.move, same(WildMoves.lunge));
    final back = Fighter.fromJson(w.toJson());
    expect(back.move, same(WildMoves.lunge));
  });
}
