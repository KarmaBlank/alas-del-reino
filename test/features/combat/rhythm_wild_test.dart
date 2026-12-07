import 'package:alas_del_reino/features/combat/domain/action_fight.dart';
import 'package:alas_del_reino/features/combat/domain/combatant.dart';
import 'package:alas_del_reino/features/combat/domain/fixed_step.dart';
import 'package:alas_del_reino/features/combat/domain/rhythm_log.dart';
import 'package:alas_del_reino/features/combat/domain/wild_moves.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const dt = CombatStep.dt;
const r = 12500.0;

Fighter rhythmWild() {
  final c = Combatant(
    id: 'w0',
    side: Side.wild,
    species: 2,
    seed: 3,
    level: 3,
    elements: const [CreatureElement.water],
    maxHp: 500,
    atk: 5,
    def: 0,
    spd: 6,
    techniques: const [],
  );
  return Fighter(c, size: 1)..rhythm = true;
}

void main() {
  test('la de ritmo muerde cada 2,5 s exactos y no se va de su sitio (§18.10)', () {
    final f = ActionFight(zoneId: 1, wild: [rhythmWild()], seed: 1)
      ..firstStrikePending = false;
    f.join('a');
    final me = Vector3(0, r, 0);
    final w = f.fighters['w0']!;
    w.pos.setValues(0, r, 3);
    final hits = <double>[];
    final windupAt = <double>[];
    var t = 0.0;
    var farthest = 0.0;
    var prev = w.state;
    for (var i = 0; i < 60 * 11; i++) {
      f.players['a']!.pos.setFrom(me);
      f.step(dt);
      t += dt;
      if (w.state == BrainState.windup && prev != BrainState.windup) {
        windupAt.add(t);
      }
      prev = w.state;
      final to = w.goal - w.pos;
      final step = w.speed * dt;
      w.pos.add(to.length > step ? to.normalized() * step : to);
      final off = w.pos - Vector3(0, r, 3);
      if (off.length > farthest) farthest = off.length;
      for (final e in f.events) {
        if (e.kind == FightEventKind.impact && e.actor == 'w0') {
          hits.add(t);
          expect(e.text, isEmpty, reason: 'nunca técnica');
          expect(w.lastMove, same(WildMoves.bite));
        }
      }
      f.events.clear();
    }
    expect(hits.length, 4);
    for (var k = 0; k < hits.length; k++) {
      expect(hits[k], closeTo((k + 1) * ActionFight.rhythmPeriod, dt + 1e-9));
    }
    // La preparación empieza 0,8 s + el tirón antes de cada golpe.
    for (var k = 0; k < 4; k++) {
      expect(
        windupAt[k],
        closeTo(
          (k + 1) * ActionFight.rhythmPeriod -
              ActionFight.rhythmWindup -
              ActionFight.biteTime,
          dt + 1e-9,
        ),
      );
    }
    // Clavada: nunca se mueve de su sitio (solo gira).
    expect(farthest, lessThan(1e-6));
  });

  test('viaja en la sala con su compás', () {
    final w = rhythmWild()..rhythmT = 1.7;
    w.home.setValues(1, 2, 3);
    final back = Fighter.fromJson(w.toJson());
    expect(back.rhythm, isTrue);
    expect(back.rhythmT, 1.7);
    expect(back.home, Vector3(1, 2, 3));
    expect(Fighter.fromJson(Fighter(w.c).toJson()).rhythm, isFalse);
  });

  test('la línea del registro', () {
    expect(
      RhythmLog.line(
        t: 5.0,
        result: RhythmResult.blocked,
        damage: 1.25,
        staminaBefore: 80,
        staminaAfter: 66,
      ),
      'golpe t=5.00 s → bloqueado, daño 1.3, estamina 80 → 66',
    );
    expect(RhythmResult.values.map((v) => v.label),
        ['bloqueado', 'parry', 'esquivado', 'recibido', 'fuera de alcance']);
  });

  test('si te alejas, se pone a 3 u de ti y vuelve a pegarte (§18.15)', () {
    final f = ActionFight(zoneId: 1, wild: [rhythmWild()], seed: 1)
      ..firstStrikePending = false;
    f.join('a');
    final w = f.fighters['w0']!;
    w.pos.setValues(0, r, 3);
    // Te fuiste a 7 u del otro lado.
    final me = Vector3(0, r, -4);
    var inReach = 0;
    for (var i = 0; i < 60 * 6; i++) {
      f.players['a']!.pos.setFrom(me);
      f.step(dt);
      final to = w.goal - w.pos;
      final step = w.speed * dt;
      w.pos.add(to.length > step ? to.normalized() * step : to);
      for (final e in f.events) {
        if (e.kind == FightEventKind.impact &&
            w.pos.distanceTo(me) <= ActionFight.rhythmReach) {
          inReach++;
        }
      }
      f.events.clear();
    }
    expect(w.pos.distanceTo(me), closeTo(ActionFight.rhythmGap, 0.1));
    expect(inReach, greaterThanOrEqualTo(2));
  });

  test('nunca se cansa: a la de ritmo se le repone el aguante', () {
    final f = ActionFight(zoneId: 1, wild: [rhythmWild()], seed: 1)
      ..firstStrikePending = false;
    f.join('a');
    final w = f.fighters['w0']!;
    w.pos.setValues(0, r, 3);
    f.players['a']!.pos.setValues(0, r, 0);
    for (var i = 0; i < 200; i++) {
      f.playerHit('a', 'w0', const PlayerHit(base: 60));
      f.step(dt);
      expect(w.tired, isFalse);
    }
    expect(f.result, isNull);
  });

  test('el registro dice cuánto hacía que alzaste el escudo', () {
    final base = (
      t: 5.0,
      result: RhythmResult.parried,
      damage: 0.0,
      staminaBefore: 80.0,
      staminaAfter: 80.0,
    );
    expect(
      RhythmLog.line(
        t: base.t,
        result: base.result,
        damage: base.damage,
        staminaBefore: base.staminaBefore,
        staminaAfter: base.staminaAfter,
        guard: 0.12,
        armed: true,
        withGuard: true,
      ),
      endsWith(', escudo arriba hace 0.12 s (parry armado)'),
    );
    expect(
      RhythmLog.line(
        t: base.t,
        result: RhythmResult.hit,
        damage: 2,
        staminaBefore: 80,
        staminaAfter: 80,
        withGuard: true,
      ),
      endsWith(', escudo abajo'),
    );
  });
}
