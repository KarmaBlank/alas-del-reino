import 'dart:math' as math;

import 'package:alas_del_reino/features/combat/domain/action_fight.dart';
import 'package:alas_del_reino/features/combat/domain/body_contact.dart';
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

  test('pelea de frente: al golpear llega hasta ti y no te atraviesa (§18.8)', () {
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
    expect(closest, greaterThanOrEqualTo(w.playerTouchGap - 0.05));
    expect(closest, lessThanOrEqualTo(w.contactReach));
    expect(kinds, containsAll([WildMoveKind.bite, WildMoveKind.sweep, WildMoveKind.lunge]));
  });

  test('la mordida de la que te apartaste falla en el aire (§18.8)', () {
    for (final dodge in [false, true]) {
      final f = ActionFight(
        zoneId: 1,
        wild: [Fighter(wolf(2), size: 1)],
        seed: 1,
      )..firstStrikePending = false;
      f.join('a');
      final w = f.fighters['w0']!;
      w.pos.setValues(0, r, 3);
      final me = Vector3(0, r, 0);
      double? gap;
      for (var i = 0; i < 60 * 6 && gap == null; i++) {
        // Al lanzarse, si se aparta: 2 u al costado.
        if (dodge && w.lunging) me.setValues(2, r, 0);
        f.players['a']!.pos.setFrom(me);
        f.step(dt);
        final to = w.goal - w.pos;
        final step = w.speed * dt;
        w.pos.add(to.length > step ? to.normalized() * step : to);
        for (final e in f.events) {
          if (e.kind == FightEventKind.impact && e.actor == 'w0') {
            gap = me.distanceTo(w.pos);
          }
        }
        f.events.clear();
      }
      expect(gap, isNotNull);
      // Lo que mide el controlador: su cuerpo real contra tu radio (0,3).
      final hit = gap! <= w.contactReach + 0.3;
      expect(hit, !dodge, reason: dodge ? 'esquivada y pegó' : 'quieto y no llegó');
    }
  });

  test('el ataque que le toca viaja en la sala (coop)', () {
    final f = ActionFight(zoneId: 1, wild: [Fighter(wolf(2), size: 1)], seed: 1)
      ..firstStrikePending = false;
    final w = f.fighters['w0']!..attacks = 2; // le toca la embestida
    expect(w.move, same(WildMoves.lunge));
    final back = Fighter.fromJson(w.toJson());
    expect(back.move, same(WildMoves.lunge));
  });

  test('los cuerpos no se atraviesan en toda una pelea (§18.10)', () {
    for (final size in [0.6, 1.0, 1.6]) {
      final f = ActionFight(zoneId: 1, wild: [Fighter(wolf(2), size: size)], seed: 1)
        ..firstStrikePending = false;
      f.join('a');
      final me = Vector3(0, r, 0);
      final w = f.fighters['w0']!;
      w.pos.setValues(0, r, 8);
      var closest = double.infinity;
      var lunges = 0;
      for (var i = 0; i < 60 * 20; i++) {
        f.players['a']!.pos.setFrom(me);
        f.step(dt);
        if (w.lunging) lunges++;
        final to = w.goal - w.pos;
        final step = w.speed * dt;
        w.pos.add(to.length > step ? to.normalized() * step : to);
        // Lo que hace el controlador a paso fijo: me saca de su cuerpo.
        me.add(BodyContact.push(
          me,
          BodyContact.playerRadius,
          w.pos,
          w.radius,
          me.normalized(),
        ));
        final d = me.distanceTo(w.pos);
        if (d < closest) closest = d;
      }
      expect(lunges, greaterThan(0));
      expect(
        closest,
        greaterThanOrEqualTo(w.radius + BodyContact.playerRadius - 0.05),
        reason: 'tamaño $size',
      );
    }
  });

  test('si cae encima, sale hacia un costado, nunca queda adentro', () {
    final up = Vector3(0, 1, 0);
    final me = Vector3(0, 0, 0);
    final d = BodyContact.push(me, 0.3, Vector3(0, 0.2, 0), 0.9, up,
        fallback: Vector3(0, 0, -1));
    expect(d.length, closeTo(math.sqrt(1.2 * 1.2 - 0.04), 1e-6));
    expect(d.z, lessThan(0));
    expect(d.y, 0);
  });

  test('la cápsula va de los pies a los ojos: un cuerpo a la altura de la '
      'cámara también empuja', () {
    final up = Vector3(0, 1, 0);
    final me = Vector3(0, 0, 0);
    // Una esfera a la altura de los ojos (0,6 sobre el centro), pegada.
    final head = Vector3(0.2, 0.6, 0);
    expect(BodyContact.push(me, 0.3, head, 0.2, up).length, 0,
        reason: 'un punto no la ve');
    final d = BodyContact.push(me, 0.3, head, 0.2, up,
        down: BodyContact.below, rise: BodyContact.above);
    expect(d.x, closeTo(0.2 - math.sqrt(0.25 - 0.15 * 0.15), 1e-6));
    // Muy por encima de los ojos: no.
    expect(
        BodyContact.push(me, 0.3, Vector3(0.2, 1.5, 0), 0.2, up,
                down: BodyContact.below, rise: BodyContact.above)
            .length,
        0);
  });

  test('el largo de un cuerpo: la esfera más lejana sobre el suelo', () {
    final up = Vector3(0, 1, 0);
    final e = BodyContact.extent(Vector3.zero(), [
      (Vector3(0.9, 0.5, 0), 0.2),
      (Vector3(-0.3, 0, 0), 0.3),
    ], up);
    expect(e, closeTo(0.9 + 0.2 * BodyContact.visibleScale, 1e-6));
  });
}
