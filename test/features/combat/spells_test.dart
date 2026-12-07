import 'package:alas_del_reino/features/combat/domain/action_fight.dart';
import 'package:alas_del_reino/features/combat/domain/combat_items.dart';
import 'package:alas_del_reino/features/combat/domain/combat_net.dart';
import 'package:alas_del_reino/features/combat/domain/combatant.dart';
import 'package:alas_del_reino/features/combat/domain/elements.dart';
import 'package:alas_del_reino/features/combat/domain/fixed_step.dart';
import 'package:alas_del_reino/features/combat/domain/melee.dart';
import 'package:alas_del_reino/features/combat/domain/spells.dart';
import 'package:alas_del_reino/features/combat/domain/weapons.dart';
import 'package:alas_del_reino/features/combat/data/combat_store.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const dt = CombatStep.dt;

Combatant mon(String id, Side side,
        {String owner = '', List<CreatureElement> el = const [CreatureElement.plant]}) =>
    Combatant(
      id: id,
      side: side,
      species: 1,
      seed: id.hashCode,
      level: 3,
      elements: el,
      maxHp: 200,
      atk: 10,
      def: 0,
      spd: 5,
      techniques: const [],
      owner: owner,
    );

/// Mantiene [seconds] y suelta; devuelve lo que salió.
SpellCast? castFor(SpellHand h, Mana m, SpellDef s, double seconds,
    {double speed = 1}) {
  SpellCast? out;
  for (var i = 0; i < (seconds / dt).round(); i++) {
    out ??= h.step(dt, attack: true, block: false, spell: s, mana: m, speed: speed);
  }
  return out ?? h.step(dt, attack: false, block: false, spell: s, mana: m, speed: speed);
}

void main() {
  group('catálogo y objetos (§17.5–17.6)', () {
    test('13 hechizos con pergamino, objeto y receta en la mesa', () {
      expect(Spells.all, hasLength(13));
      for (final s in Spells.all) {
        expect(Items.isKnown(s.scroll), isTrue, reason: s.id);
        expect(Spells.ofScroll(s.scroll), same(s));
        final r = Recipes.all.firstWhere((x) => x.result == s.scroll);
        expect(r.station, Station.workbench);
        expect(r.ingredients[Items.hoja], 4);
      }
      expect(CombatItems.scrolls, [for (final s in Spells.all) s.scroll]);
      for (final id in [CombatItems.baston, CombatItems.varita]) {
        expect(Items.of(id).stack, 1);
        expect(Recipes.all.any((x) => x.result == id), isTrue);
        expect(Weapons.of(id).isCaster, isTrue);
        expect(Weapons.of(id).parryWindow, 0);
      }
    });

    test('daño ×2 con carga completa; la varita hace −20 %', () {
      final fuego = Spells.byId(Spells.fuego)!;
      expect(Spells.damageOf(fuego, 0), 10);
      expect(Spells.damageOf(fuego, 1), 20);
      expect(Spells.damageOf(fuego, 1, power: Weapons.of(CombatItems.varita).spellPower), 16);
      expect(Weapons.of(CombatItems.baston).spellReach, 10);
    });
  });

  group('maná y mano de hechizos (§17.4–17.5)', () {
    test('el maná vuelve 8/s tras 1 s', () {
      final m = Mana();
      expect(m.spend(40), isTrue);
      for (var i = 0; i < 60; i++) {
        m.step(dt);
      }
      expect(m.value, closeTo(60, 0.2));
      for (var i = 0; i < 60; i++) {
        m.step(dt);
      }
      expect(m.value, closeTo(68, 0.3));
      expect(m.spend(80), isFalse);
    });

    test('soltar antes de la carga mínima no lanza ni gasta', () {
      final m = Mana();
      final curar = Spells.byId(Spells.curar)!;
      expect(castFor(SpellHand(), m, curar, 0.5), isNull);
      expect(m.value, Mana.max);
      final c = castFor(SpellHand(), m, curar, 0.9);
      expect(c?.spell, same(curar));
      expect(m.value, closeTo(65, 1e-6));
    });

    test('la varita carga 30 % más rápido', () {
      final fuego = Spells.byId(Spells.fuego)!;
      final h = SpellHand();
      final c = castFor(h, Mana(), fuego, 0.5, speed: 1.3);
      expect(c!.charge, closeTo(0.65, 0.02));
    });

    test('sin maná no carga; la Barrera gasta 12/s y sin pergamino no sube', () {
      final m = Mana()..value = 10;
      final fuego = Spells.byId(Spells.fuego)!;
      final h = SpellHand();
      expect(castFor(h, m, fuego, 0.5), isNull);
      expect(h.charging, isFalse);
      final b = Mana();
      final h2 = SpellHand();
      for (var i = 0; i < 60; i++) {
        h2.step(dt, attack: false, block: true, spell: fuego, mana: b, knowsBarrier: true);
      }
      expect(h2.barrier, isTrue);
      expect(b.value, closeTo(88, 0.2));
      h2.step(dt, attack: false, block: true, spell: fuego, mana: b);
      expect(h2.barrier, isFalse);
    });

    test('con bastón no hay parry', () {
      final m = Melee(Weapons.of(CombatItems.baston));
      m.step(dt, attack: false, block: true);
      expect(m.receive(frontal: true, weight: 1), isNot(GuardResult.parried));
    });
  });

  group('efectos en la pelea (§17.6)', () {
    ActionFight fight({List<CreatureElement> el = const [CreatureElement.plant]}) {
      final f = ActionFight(zoneId: 1, wild: [Fighter(mon('w0', Side.wild, el: el))], seed: 1)
        ..firstStrikePending = false;
      f.join('a',
          creature: Fighter(mon('p:a:1', Side.party, owner: 'a'), owner: 'a'));
      return f;
    }

    test('fuego quema, hielo ralentiza, rayo aturde, agua moja y apaga', () {
      final f = fight();
      final w = f.fighters['w0']!;
      f.playerHit('a', 'w0', const PlayerHit(base: 10, spell: Spells.fuego, charge: 1));
      expect(w.c.statuses[Status.burn], 2);
      f.playerHit('a', 'w0', const PlayerHit(base: 6, spell: Spells.agua));
      expect(w.c.statuses[Status.burn], isNull);
      expect(w.c.statuses[Status.wet], 1);
      f.playerHit('a', 'w0', const PlayerHit(base: 8, spell: Spells.hielo));
      expect(w.slow, Spells.slowTime);
      f.step(dt);
      expect(w.slow, lessThan(Spells.slowTime));
      f.playerHit('a', 'w0', const PlayerHit(base: 9, spell: Spells.rayo));
      expect(w.stagger, greaterThanOrEqualTo(Spells.stunTime - dt));
      const h = PlayerHit(base: 8, spell: Spells.tierra, poise: 3);
      expect(PlayerHit.fromJson(h.toJson()).spell, Spells.tierra);
    });

    test('pasa por la afinidad: fuego a planta pega más que a agua', () {
      final a = fight(el: const [CreatureElement.plant]);
      final b = fight(el: const [CreatureElement.water]);
      const h = PlayerHit(base: 10, spell: Spells.fuego);
      expect(a.playerHit('a', 'w0', h), greaterThan(b.playerHit('a', 'w0', h)));
    });

    test('sanar y vigor a tu criatura; vigor ×1,5 a su próxima Q', () {
      final f = fight();
      final c = f.creatureOf('a')!;
      c.c.hp = 50;
      expect(f.healCreature('a', Spells.healCreature), closeTo(70, 1e-9));
      expect(f.invigorate('a'), isTrue);
      expect(c.vigor, Spells.vigorTime);
      expect(c.boostNext, isTrue);
      final back = Fighter.fromJson(c.toJson());
      expect(back.vigor, Spells.vigorTime);
      expect(back.boostNext, isTrue);
    });
  });

  group('proyectiles', () {
    test('vuelan recto, tocan a una criatura y mueren al final del alcance', () {
      const r = 12500.0;
      final bolts = SpellBolts();
      final fuego = Spells.byId(Spells.fuego)!;
      bolts.shoot(fuego, 0.5, Vector3(0, r + 1, 0), Vector3(0, 0, 1));
      final targets = [(key: 'w1', center: Vector3(0, r + 1, 8), radius: 0.6)];
      String? hit;
      for (var i = 0; i < 60 && hit == null; i++) {
        for (final h in bolts.step(dt, ground: (_) => r, targets: targets)) {
          hit = h.key;
        }
      }
      expect(hit, 'w1');
      bolts.shoot(fuego, 0, Vector3(0, r + 1, 0), Vector3(0, 0, 1), extraReach: 10);
      BoltHit? end;
      for (var i = 0; i < 200 && end == null; i++) {
        final hs = bolts.step(dt, ground: (_) => r);
        if (hs.isNotEmpty) end = hs.first;
      }
      expect(end!.key, isNull);
      // 1,4 s a 22 u/s más 10 u del bastón.
      expect(end.at.z, closeTo(22 * 1.4 + 10, 0.5));
    });
  });

  test('guardado y red: maná, hechizo y aura', () {
    final s = CombatSave(mana: 42, spell: Spells.rayo, aura: 10, auraTime: 4);
    final back = CombatSave.fromJson(s.toJson());
    expect(back.mana, 42);
    expect(back.spell, Spells.rayo);
    expect(back.aura, 10);
    expect(back.auraTime, 4);
    final m = CombatNet.spell(Spells.curar, [1, 2, 3], 0.5);
    expect(m['k'], 'f6hech');
    expect(m.containsKey('z'), isFalse);
  });
}
