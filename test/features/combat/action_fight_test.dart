import 'package:alas_del_reino/features/combat/domain/action_fight.dart';
import 'package:alas_del_reino/features/combat/domain/combatant.dart';
import 'package:alas_del_reino/features/combat/domain/fixed_step.dart';
import 'package:alas_del_reino/features/combat/domain/melee.dart';
import 'package:alas_del_reino/features/combat/domain/mount_guard.dart';
import 'package:alas_del_reino/features/combat/domain/mount_moves.dart';
import 'package:alas_del_reino/features/combat/domain/techniques.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const dt = CombatStep.dt;
const r = 12500.0;

Combatant creature(
  String id,
  Side side, {
  int level = 4,
  List<CreatureElement> el = const [CreatureElement.fire],
  double spd = 8,
  String owner = '',
}) => Combatant(
  id: id,
  side: side,
  species: 1,
  seed: id.hashCode,
  level: level,
  elements: el,
  maxHp: 30 + 6 * level,
  atk: 8.0 + 2 * level,
  def: 2 + 0.8 * level,
  spd: spd,
  techniques: [for (final t in Techniques.loadout(el, 10)) t.id],
  owner: owner,
);

Vector3 at(double x, double z) => Vector3(x, r, z);

/// Una pelea con [n] salvajes a 3 u del jugador 'a' (en el origen).
ActionFight fight({int n = 1, bool ambush = false, bool companion = false}) {
  final f = ActionFight(
    zoneId: 1,
    wild: [
      for (var i = 0; i < n; i++)
        Fighter(creature('w$i', Side.wild))..pos.setFrom(at(3.0 + i, i * 1.0)),
    ],
    ambush: ambush,
    seed: 7,
  );
  f.join(
    'a',
    creature: companion
        ? (Fighter(creature('p:a:1', Side.party, owner: 'a'), owner: 'a')
            ..pos.setFrom(at(-1, 0)))
        : null,
  );
  f.players['a']!.pos.setFrom(at(0, 0));
  return f;
}

/// Mueve los cuerpos hacia su meta (como el controlador) y avanza.
void run(ActionFight f, double seconds, {void Function(FightEvent)? onEvent}) {
  final n = (seconds / dt).round();
  for (var i = 0; i < n; i++) {
    for (final x in f.fighters.values) {
      final d = x.goal - x.pos;
      final len = d.length;
      final stepLen = x.speed * dt;
      if (len > 1e-6 && (x.goal.length2 > 0)) {
        x.pos.add(d * (len <= stepLen ? 1 : stepLen / len));
      }
    }
    f.step(dt);
    if (onEvent != null) f.events.forEach(onEvent);
    f.events.clear();
  }
}

void main() {
  group('primer golpe y emboscada (§2)', () {
    test('tu primer golpe tambalea a la salvaje', () {
      final f = fight();
      final dmg = f.playerHit('a', 'w0', const PlayerHit(base: 8));
      expect(dmg, greaterThan(0));
      expect(f.fighters['w0']!.stagger, ActionFight.firstStrikeStagger);
      expect(f.firstStrikePending, isFalse);
    });

    test('en emboscada el primer golpe no tambalea', () {
      final f = fight(ambush: true);
      f.playerHit('a', 'w0', const PlayerHit(base: 8));
      expect(f.fighters['w0']!.stagger, 0);
    });
  });

  group('cerebro de la salvaje (§8)', () {
    test('se acerca, prepara con marca y golpea al jugador', () {
      final f = fight();
      final kinds = <FightEventKind>[];
      run(f, 3, onEvent: (e) {
        if (e.actor == 'w0') kinds.add(e.kind);
      });
      expect(kinds, contains(FightEventKind.windup));
      expect(kinds, contains(FightEventKind.impact));
      expect(
        kinds.indexOf(FightEventKind.windup),
        lessThan(kinds.indexOf(FightEventKind.impact)),
      );
    });

    test('la preparación es la de su primer ataque (mordida, §18.2)', () {
      final g = fight();
      double? windAt, hitAt;
      var t = 0.0;
      for (var i = 0; i < 240; i++) {
        run(g, dt, onEvent: (e) {
          if (e.actor != 'w0') return;
          if (e.kind == FightEventKind.windup) windAt ??= t;
          if (e.kind == FightEventKind.impact) hitAt ??= t;
        });
        t += dt;
      }
      // Mordida: 0,45 s × (0,85–1,1) según la rapidez, y el tirón hasta
      // tocar (§18.8).
      expect(
        hitAt! - windAt!,
        inInclusiveRange(0.38 + ActionFight.biteTime, 0.5 + ActionFight.biteTime + dt),
      );
    });

    test('tambaleada corta la preparación', () {
      final f = fight();
      var winding = false;
      for (var i = 0; i < 240 && !winding; i++) {
        run(f, dt, onEvent: (e) {
          if (e.kind == FightEventKind.windup && e.actor == 'w0') winding = true;
        });
      }
      expect(winding, isTrue);
      f.playerHit('a', 'w0', const PlayerHit(base: 8, heavy: true, poise: 3));
      expect(f.fighters['w0']!.state, BrainState.staggered);
    });

    test('atención: cambia de blanco solo con 30 % más', () {
      final f = fight(companion: true);
      final w = f.fighters['w0']!;
      w.attention['j:a'] = 10;
      w.target = 'j:a';
      w.attention['p:a:1'] = 12; // +20 %: no cambia
      run(f, 0.6);
      expect(w.target, 'j:a');
      w.attention['p:a:1'] = 40; // mucho más
      w.state = BrainState.approach;
      w.timer = 1;
      run(f, dt);
      expect(w.target, 'p:a:1');
    });

    test('como mucho 2 preparando contra el mismo blanco', () {
      final f = fight(n: 4);
      var maxWinding = 0;
      for (var i = 0; i < 300; i++) {
        run(f, dt);
        final n = f.wild
            .where((w) =>
                w.target == 'j:a' &&
                (w.state == BrainState.windup || w.state == BrainState.strike))
            .length;
        if (n > maxWinding) maxWinding = n;
      }
      expect(maxWinding, lessThanOrEqualTo(2));
    });

    test('parry: tambaleada 1,2 s y abierta', () {
      final f = fight();
      f.guardOutcome('a', 'w0', GuardResult.parried);
      final w = f.fighters['w0']!;
      expect(w.stagger, ActionFight.parryStagger);
      expect(w.openByPlayer, isTrue);
    });

    test('quebrada: el fuerte es golpe decisivo', () {
      final f = fight(ambush: true);
      final w = f.fighters['w0']!;
      final normal = f.playerHit('a', 'w0', const PlayerHit(base: 8, mult: 2.2));
      w.broken = 2;
      w.stagger = 2;
      final decisive = f.playerHit(
        'a',
        'w0',
        const PlayerHit(base: 8, mult: 2.2, heavy: true),
      );
      expect(decisive, greaterThanOrEqualTo(normal * 1.9));
    });
  });

  group('fin (§3.1)', () {
    test('victoria al cansar a todas', () {
      final f = fight();
      for (var i = 0; i < 60 && f.result == null; i++) {
        f.playerHit('a', 'w0', const PlayerHit(base: 20));
        run(f, 0.1);
      }
      expect(f.result, FightResult.victory);
      expect(f.fighters['w0']!.tired, isTrue);
    });

    test('derrota si no queda nadie dentro', () {
      final f = fight();
      f.leave('a');
      expect(f.result, FightResult.defeat);
    });

    test('la compañera cansada no termina la pelea', () {
      final f = fight(companion: true);
      f.fighters['p:a:1']!.c.hp = 0;
      run(f, 0.5);
      expect(f.result, isNull);
      expect(f.fighters['p:a:1']!.state, BrainState.tired);
    });
  });

  group('compañera (§7)', () {
    test('ataca sola a la salvaje que golpeaste', () {
      final f = fight(n: 2, companion: true);
      f.playerHit('a', 'w1', const PlayerHit(base: 1));
      run(f, 0.2);
      expect(f.fighters['p:a:1']!.target, 'w1');
      final hp0 = f.fighters['w1']!.c.hp;
      run(f, 4);
      expect(f.fighters['w1']!.c.hp, lessThan(hp0));
    });

    test('la carga se llena sola en 14 s y más rápido peleando', () {
      final f = fight(companion: true);
      final p = f.fighters['p:a:1']!;
      run(f, 7);
      expect(p.charge, greaterThan(0.5));
      final g = fight(companion: true);
      final q = g.fighters['p:a:1']!;
      for (var i = 0; i < 4; i++) {
        g.playerHit('a', 'w0', const PlayerHit(base: 1));
      }
      g.guardOutcome('a', 'w0', GuardResult.parried);
      expect(q.charge, closeTo(4 * 0.05 + 0.15, 1e-9));
    });

    test('Q a medias no hace nada', () {
      final f = fight(companion: true);
      expect(f.releaseAbility('a', 'w0'), isFalse);
    });

    test('combo: sobre una tambaleada por ti hace ×1,5 y la quiebra', () {
      double abilityDamage({required bool open}) {
        final f = fight(ambush: true, companion: true);
        final p = f.fighters['p:a:1']!;
        p.charge = 1;
        p.pos.setFrom(at(2.2, 0));
        if (open) f.guardOutcome('a', 'w0', GuardResult.parried);
        final w = f.fighters['w0']!;
        final hp0 = w.c.hp;
        expect(f.releaseAbility('a', 'w0'), isTrue);
        var combo = false;
        run(f, 0.6, onEvent: (e) {
          if (e.kind == FightEventKind.ability) combo = e.value == 1;
        });
        expect(combo, open);
        expect(w.exposed, greaterThan(0));
        if (open) expect(w.broken, greaterThan(0));
        return hp0 - w.c.hp;
      }

      final plain = abilityDamage(open: false);
      final combo = abilityDamage(open: true);
      expect(combo, greaterThan(plain * 1.2));
    });

    test('expuesta: tus golpes hacen ×1,3', () {
      final f = fight(ambush: true);
      final a = f.playerHit('a', 'w0', const PlayerHit(base: 20));
      f.fighters['w0']!.exposed = 3;
      final b = f.playerHit('a', 'w0', const PlayerHit(base: 20));
      expect(b / a, closeTo(1.3, 0.1));
    });
  });

  group('montado (§9)', () {
    ActionFight ridden() {
      final f = ActionFight(
        zoneId: 1,
        wild: [Fighter(creature('w0', Side.wild))..pos.setFrom(at(2, 0))],
        ambush: true,
        seed: 3,
      );
      f.join(
        'a',
        creature: Fighter(creature('p:a:1', Side.party, owner: 'a'), owner: 'a')
          ..pos.setFrom(at(0, 0)),
        mounted: true,
      );
      return f;
    }

    test('recargas: básica 0,7 s y segunda 4 s', () {
      final f = ridden();
      expect(f.mountMove('a', MountMove.basic, ['w0']), isTrue);
      expect(f.mountMove('a', MountMove.basic, ['w0']), isFalse);
      run(f, 0.75);
      expect(f.mountMove('a', MountMove.basic, ['w0']), isTrue);
      expect(f.mountMove('a', MountMove.second, ['w0']), isTrue);
      run(f, 1);
      expect(f.mountMove('a', MountMove.second, ['w0']), isFalse);
      expect(f.mountMove('a', MountMove.charged, ['w0']), isFalse);
    });

    test('quieto contra una salvaje más fuerte: avisa pasados 30 s y se '
        'cansa pasados 40 s (§9.2)', () {
      final f = ActionFight(
        zoneId: 1,
        wild: [Fighter(creature('w0', Side.wild, level: 6))..pos.setFrom(at(3, 0))],
        ambush: true,
        seed: 3,
      );
      f.join(
        'a',
        creature: Fighter(creature('p:a:1', Side.party, owner: 'a'), owner: 'a')
          ..pos.setFrom(at(0, 0)),
        mounted: true,
      );
      f.players['a']!.pos.setFrom(at(0, 0));
      final m = f.fighters['p:a:1']!;
      var t = 0.0;
      double? warnT, tiredT;
      while (t < 120 && tiredT == null) {
        // Como el controlador: cada mordida al jinete cae en la montura.
        final bites = <double>[];
        run(f, 0.1, onEvent: (e) {
          if (e.kind == FightEventKind.impact && e.actor == 'w0') {
            bites.add(e.value == 0 ? 1 : e.value);
          }
        });
        for (final w in bites) {
          f.mountHit('a', 'w0', w);
        }
        f.events.clear();
        t += 0.1;
        if (warnT == null && m.c.hp / m.c.maxHp <= MountGuard.warnAt) warnT = t;
        if (m.tired || m.c.hp <= 0) tiredT = t;
      }
      expect(warnT, isNotNull);
      expect(warnT!, greaterThan(30));
      expect(tiredT ?? 120, greaterThan(40));
    });

    test('la montura cansada te baja', () {
      final f = ridden();
      final m = f.fighters['p:a:1']!;
      m.c.hp = 1;
      var down = false;
      f.mountHit('a', 'w0', 1);
      for (final e in f.events) {
        if (e.kind == FightEventKind.dismount) down = true;
      }
      expect(down, isTrue);
      expect(f.players['a']!.mounted, isFalse);
    });

    test('el cerebro no mueve a la montura', () {
      final f = ridden();
      run(f, 1);
      expect(f.fighters['p:a:1']!.state, BrainState.approach);
    });
  });

  group('cambiar de criatura (§7.1)', () {
    test('la nueva llega sin carga y no se cambia otra vez en 8 s', () {
      final f = fight(companion: true);
      f.fighters['p:a:1']!.charge = 0.8;
      final next = Fighter(creature('p:a:2', Side.party, owner: 'a'), owner: 'a')
        ..charge = 0.9;
      expect(f.swapCreature('a', next), isTrue);
      expect(f.creatureOf('a')!.id, 'p:a:2');
      expect(next.charge, 0);
      expect(f.swapCreature('a', null), isFalse);
      run(f, 8.1);
      expect(f.swapCreature('a', null), isTrue);
    });
  });

  group('sala (§11)', () {
    test('ida y vuelta JSON', () {
      final f = fight(n: 2, companion: true);
      run(f, 1.5);
      f.playerHit('a', 'w1', const PlayerHit(base: 5, burn: true));
      final back = ActionFight.fromJson(f.toJson());
      expect(back.fighters.keys, f.fighters.keys);
      expect(back.fighters['w1']!.c.hp, f.fighters['w1']!.c.hp);
      expect(back.fighters['w0']!.state, f.fighters['w0']!.state);
      expect(back.players['a']!.creature, 'p:a:1');
      expect(back.firstStrikePending, isFalse);
      final e = FightEvent(FightEventKind.impact, actor: 'w0', at: at(1, 2), value: 1.5);
      final e2 = FightEvent.fromJson(e.toJson());
      expect(e2.kind, e.kind);
      expect(e2.at!.z, 2);
      expect(e2.value, 1.5);
    });

    test('un golpe a una cansada se ignora', () {
      final f = fight();
      f.fighters['w0']!.c.hp = 0;
      expect(f.playerHit('a', 'w0', const PlayerHit(base: 5)), 0);
    });

    test('PlayerHit ida y vuelta', () {
      const h = PlayerHit(base: 8, mult: 2.2, poise: 3, heavy: true, charge: 1);
      final b = PlayerHit.fromJson(h.toJson());
      expect(b.base, 8);
      expect(b.heavy, isTrue);
      expect(b.charge, 1);
    });
  });

  group('presupuesto (§13)', () {
    test('3 zonas × 4 salvajes + compañera: < 0,15 ms por cuadro', () {
      final fights = [for (var i = 0; i < 3; i++) fight(n: 4, companion: true)];
      final sw = Stopwatch()..start();
      const frames = 600;
      for (var i = 0; i < frames; i++) {
        for (final f in fights) {
          run(f, dt);
        }
      }
      sw.stop();
      final perFrame = sw.elapsedMicroseconds / frames / 1000;
      expect(perFrame, lessThan(0.15));
    });
  });
}
