import 'dart:math' as math;

import 'package:alas_del_reino/features/combat/domain/action_fight.dart';
import 'package:alas_del_reino/features/combat/domain/combatant.dart';
import 'package:alas_del_reino/features/combat/domain/mount_moves.dart';
import 'package:alas_del_reino/features/combat/domain/techniques.dart';
import 'package:alas_del_reino/features/cooking/domain/cooking.dart';
import 'package:alas_del_reino/features/cooking/domain/skewer.dart';
import 'package:alas_del_reino/features/cooking/domain/stew_pot.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/flight/domain/flight_input.dart';
import 'package:alas_del_reino/features/flight/domain/flight_physics.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/flight/domain/flight_world.dart';
import 'package:alas_del_reino/features/inventory/domain/inventory.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/villages/domain/harvest_barter.dart';
import 'package:alas_del_reino/features/villages/domain/village.dart';
import 'package:alas_del_reino/features/villages/domain/village_progress.dart';
import 'package:alas_del_reino/features/villages/domain/village_rules.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Cocina inmersiva y comida que sirve (`pesca_y_cocina.md` §6).

DishDef dish(String id) => Dishes.byId(id)!;

/// Avanza la brocheta [seconds] a 60 cuadros por segundo, girándola
/// [turnEvery] s un cuarto de vuelta (0: nunca).
void cook(Skewer s, double seconds, {double turnEvery = 0}) {
  const dt = 1 / 60;
  var t = 0.0, next = turnEvery;
  for (var i = 0; i < (seconds / dt).round(); i++) {
    t += dt;
    if (turnEvery > 0 && t >= next) {
      s.quarterTurn();
      next += turnEvery;
    }
    s.step(dt);
  }
}

bool isFish(String id) => id.startsWith('pez_');

/// Una llanura sin agua.
class _Flat implements FlightWorld {
  static const r = 400.0;
  @override
  double get seaRadius => r - 5;
  @override
  double surfaceRadius(Vector3 d) => r;
  @override
  double floorRadius(Vector3 d) => r;
  @override
  bool isWater(Vector3 d) => false;
  @override
  double updraft(Vector3 p) => 0;
  @override
  Vector3? obstaclePush(Vector3 p, double r) => null;
}

Combatant creature(String id, Side side, {String owner = ''}) => Combatant(
      id: id,
      side: side,
      species: 1,
      seed: 3,
      level: 4,
      elements: const [CreatureElement.fire],
      maxHp: 300,
      atk: 16,
      def: 5,
      spd: 8,
      techniques: [
        for (final t in Techniques.loadout(const [CreatureElement.fire], 10))
          t.id,
      ],
      owner: owner,
    );

ActionFight ridden({FightMeal? meal}) {
  final f = ActionFight(
    zoneId: 1,
    wild: [
      Fighter(creature('w0', Side.wild))..pos.setFrom(Vector3(2, 12500, 0)),
    ],
    ambush: true,
    seed: 3,
  );
  f.join(
    'a',
    creature: Fighter(creature('p:a:1', Side.party, owner: 'a'), owner: 'a')
      ..pos.setFrom(Vector3(0, 12500, 0)),
    mounted: true,
  );
  if (meal != null) f.meals = {'a': meal};
  return f;
}

Villager person(String id, VillagerRole role) => Villager(
      id: id,
      name: 'Brudha',
      role: role,
      temper: Temper.kind,
      home: Vector3.zero(),
      work: Vector3.zero(),
      plaza: Vector3.zero(),
      legs: const [],
      team: const [],
      level: 1,
      shift: 0,
      tint: 0,
    );

void main() {
  group('brocheta (§6.3): punto por tiempo y lado', () {
    test('el lado que mira al fuego se cocina más que el de arriba', () {
      final s = Skewer('carne', dish('brocheta'));
      cook(s, 4);
      expect(s.cook[0], greaterThan(s.cook[4] * 4));
      expect(Skewer.donenessOf(s.cook[4]), Doneness.raw);
    });

    test('pasa por crudo, dorado, en su punto y quemado con el tiempo', () {
      final s = Skewer('carne', dish('brocheta'));
      final seen = <Doneness>[];
      for (var i = 0; i < 200; i++) {
        cook(s, 0.25);
        final d = Skewer.donenessOf(s.cook[0]);
        if (seen.isEmpty || seen.last != d) seen.add(d);
      }
      expect(seen, [
        Doneness.raw,
        Doneness.golden,
        Doneness.perfect,
        Doneness.burnt,
      ]);
    });

    test('sin girar se quema abajo y queda crudo arriba', () {
      final s = Skewer('pez_trucha', dish('pescado_asado'));
      cook(s, Skewer.secondsFacing * 2);
      expect(s.most, greaterThanOrEqualTo(Skewer.burntAt));
      expect(s.least, lessThan(Skewer.rawBelow));
      expect(s.grade, DishGrade.burnt);
    });

    test('girándolo parejo sale fino; si se olvida, quemado', () {
      final s = Skewer('pez_trucha', dish('pescado_asado'));
      const dt = 1 / 60;
      var t = 0.0, next = 1.2, fineFrom = -1.0, fineTo = -1.0;
      for (var i = 0; i < 45 * 60; i++) {
        t += dt;
        if (t >= next) {
          s.quarterTurn();
          next += 1.2;
        }
        s.step(dt);
        if (t > 7.9 && t < 8) expect(s.grade, DishGrade.raw);
        if (s.grade == DishGrade.fine) {
          if (fineFrom < 0) fineFrom = t;
          fineTo = t;
        }
      }
      // Fino entre ~15 y ~25 s, con unos segundos para sacarlo.
      expect(fineFrom, inInclusiveRange(12, 22));
      expect(fineTo - fineFrom, greaterThan(2));
      expect(s.grade, DishGrade.burnt);
    });

    test('perdona unos segundos sin girar al principio, no cinco', () {
      bool fineAfter(double wait) {
        final s = Skewer('pez_trucha', dish('pescado_asado'));
        const dt = 1 / 60;
        var t = 0.0;
        while (t < wait) {
          s.step(dt);
          t += dt;
        }
        s
          ..quarterTurn()
          ..quarterTurn();
        var last = t;
        while (t < 60) {
          s.step(dt);
          t += dt;
          if (t - last > 1.2) {
            last = t;
            s.quarterTurn();
          }
          if (s.grade == DishGrade.fine) return true;
          if (s.grade == DishGrade.burnt) return false;
        }
        return false;
      }

      expect(fineAfter(3), isTrue);
      expect(fineAfter(5), isFalse);
    });

    test('el giro se da de a poco (se ve girar) y el color cambia', () {
      final s = Skewer('carne', dish('brocheta'))..quarterTurn();
      s.step(1 / 60);
      expect(s.angle, greaterThan(0));
      expect(s.angle, lessThan(math.pi / 2));
      cook(s, 1);
      expect(s.angle, closeTo(math.pi / 2, 1e-6));
      final raw = Skewer.colorOf(0, fish: false);
      final done = Skewer.colorOf(1, fish: false);
      final burnt = Skewer.colorOf(2, fish: false);
      expect(done.$1, lessThan(raw.$1));
      expect(burnt.$1, lessThan(0.2));
    });

    test('chisporrotea más cuanto más se dora la cara de abajo', () {
      final s = Skewer('carne', dish('brocheta'));
      final cold = s.sizzle;
      cook(s, 5);
      expect(s.sizzle, greaterThan(cold + 0.4));
    });
  });

  group('olla (§6.4)', () {
    StewPot sopa() => StewPot(isFish: isFish)
      ..add('pez_trucha')
      ..add('pez_sardina')
      ..add('hoja')
      ..add('hoja');

    test('lo echado arma la receta; lo que falta se avisa', () {
      final p = StewPot(isFish: isFish)..add('carne');
      expect(p.recipe, isNull);
      // Lo más cercano a una carne sola es el estofado
      // (`fauna_por_planeta.md` §4).
      expect(p.missing, {'papa_piedra': 1, 'nabo_claro': 1});
      p
        ..add('carne')
        ..add('baya')
        ..add('baya')
        ..add('baya');
      expect(p.recipe!.id, 'guiso_cazador');
      expect(sopa().recipe!.id, 'sopa_pescador');
    });

    test('revolviendo sale fina; sin revolver se pega y sale quemada', () {
      final good = sopa();
      final lazy = sopa();
      for (var i = 0; i < 20 * 60; i++) {
        good.step(1 / 60);
        lazy.step(1 / 60);
        if (i % (4 * 60) == 0) good.stir();
      }
      expect(good.grade, DishGrade.fine);
      for (var i = 0; i < 12 * 60; i++) {
        lazy.step(1 / 60);
      }
      expect(lazy.stuck, greaterThan(StewPot.burntStuck));
      expect(lazy.grade, DishGrade.burnt);
    });

    test('antes de tiempo está crudo; pasada, quemada', () {
      final p = sopa();
      for (var i = 0; i < 5 * 60; i++) {
        p.step(1 / 60);
      }
      expect(p.grade, DishGrade.raw);
      for (var i = 0; i < 40 * 60; i++) {
        p.step(1 / 60);
        if (i % 120 == 0) p.stir();
      }
      expect(p.grade, DishGrade.burnt);
    });

    test('color y vapor cambian al cocinarse', () {
      final p = sopa();
      final c0 = p.color, s0 = p.steam;
      for (var i = 0; i < 18 * 60; i++) {
        p.step(1 / 60);
        if (i % 120 == 0) p.stir();
      }
      expect(p.steam, greaterThan(s0 + 0.5));
      expect((p.color.$1 - c0.$1).abs() + (p.color.$2 - c0.$2).abs(),
          greaterThan(0.1));
    });

    test('lo que sobra no deja el fino; echar frío baja la cocción', () {
      final p = sopa()..add('baya');
      for (var i = 0; i < 20 * 60; i++) {
        p.step(1 / 60);
        if (i % 120 == 0) p.stir();
      }
      expect(p.grade, DishGrade.normal);
      final before = p.cook;
      p.add('hoja');
      expect(p.cook, closeTo(before - StewPot.coolPerItem, 1e-9));
    });
  });

  group('platos para la montura y la compañera (§6.5)', () {
    test('cada uno con lo suyo; el fino rinde 1,5×', () {
      final m = CreatureMeals();
      m.mount.eat(dish('pescado_asado'), grade: DishGrade.fine, creature: true);
      m.companion.eat(dish('caldo_hueso'), creature: true);
      expect(m.mountStaminaBonus, closeTo(0.375, 1e-9));
      expect(m.mount.strength, 0);
      expect(m.companion.strength, closeTo(0.15, 1e-9));
      expect(m.companion.endurance, closeTo(0.1, 1e-9));
      final back = CreatureMeals()..loadJson(m.toJson());
      expect(back.mountStaminaBonus, closeTo(0.375, 1e-9));
      expect(back.companion.strength, closeTo(0.15, 1e-9));
      m.step(1000);
      expect(m.mountStaminaBonus, 0);
    });

    test('la montura lee la velocidad: corre más con boost', () {
      final m = CreatureMeals()
        ..mount.eat(dish('tortilla'), creature: true);
      expect(m.mountSpeedScale, closeTo(1.15, 1e-9));
      double runFor(double scale) {
        const t = FlightTuning();
        final p = FlightPhysics(world: _Flat(), tuning: t, canFly: false)
          ..runScale = scale;
        final s = FlightState(
          position: Vector3(0, _Flat.r + t.groundOffset, 0),
          forward: Vector3(1, 0, 0),
        );
        for (var i = 0; i < 180; i++) {
          p.step(s, FlightInput(walk: Vector3(1, 0, 0), boost: true), 1 / 60);
        }
        return s.speed.abs();
      }

      expect(runFor(m.mountSpeedScale), greaterThan(runFor(1) * 1.1));
    });

    test('la pelea lee el ataque y el aguante (montada y compañera)', () {
      FightMeal meal(double str, double end) =>
          FightMeal(mountStrength: str, mountEndurance: end);
      double dealt(FightMeal? m) {
        final f = ridden(meal: m);
        final w = f.fighters['w0']!;
        final hp = w.c.hp;
        f.mountMove('a', MountMove.basic, ['w0']);
        return hp - w.c.hp;
      }

      double taken(FightMeal? m) {
        final f = ridden(meal: m);
        final mine = f.fighters['p:a:1']!;
        final hp = mine.c.hp;
        f.mountHit('a', 'w0', 1);
        return hp - mine.c.hp;
      }

      final base = dealt(null);
      expect(base, greaterThan(0));
      expect(dealt(meal(0.5, 0)), greaterThan(base * 1.3));
      final hurt = taken(null);
      expect(hurt, greaterThan(0));
      expect(taken(meal(0, 0.4)), lessThan(hurt * 0.75));
      // La de a pie lee lo de la compañera, no lo de la montura.
      const pal = FightMeal(companionStrength: 0.3);
      expect(pal.damageScale(ridden: false), closeTo(1.3, 1e-9));
      expect(pal.damageScale(ridden: true), 1);
      expect(const FightMeal(companionEndurance: 0.9)
          .takenScale(ridden: false), 0.5);
    });

    test('lo de la pelea viaja en el coop', () {
      const m = FightMeal(
          mountStrength: 0.15,
          mountEndurance: 0.1,
          companionStrength: 0.2,
          companionEndurance: 0.05);
      expect(FightMeal.fromJson(m.toJson()), m);
      expect(FightMeal.fromJson('basura'), FightMeal.none);
      expect(FightMeal.fromJson([9, -1, double.nan, 0.2]).mountStrength, 1);
    });
  });

  group('trueque con los aldeanos (§6.6)', () {
    test('cosecha por semilla rara y pescado por equipo de montura', () {
      final t = person('aldea1:p3', VillagerRole.trader);
      final offers = HarvestBarter.offers(t);
      expect(offers.map((o) => o.id), offers.map((o) => o.id).toSet());
      expect(HarvestBarter.offers(t).first.give, offers.first.give);
      final crop = offers[0], fish = offers[1];
      expect(HarvestBarter.crops, contains(crop.give));
      expect(HarvestBarter.rareSeeds, contains(crop.get));
      expect(HarvestBarter.fish, contains(fish.give));
      expect(HarvestBarter.gear, contains(fish.get));
      for (final id in [crop.give, crop.get, fish.give, fish.get]) {
        expect(Items.isKnown(id), isTrue, reason: id);
      }
      final inv = Inventory()..add(fish.give, fish.giveCount);
      final p = VillageProgress();
      expect(VillageRules.trade(crop, t, p, inv, 1), isFalse);
      expect(VillageRules.trade(fish, t, p, inv, 1), isTrue);
      expect(inv.count(fish.give), 0);
      expect(inv.count(fish.get), 1);
      expect(p.friendOf(t.id), VillageRules.tradeGain);
    });

    test('encargo «tráeme N»: se acepta, se entrega y paga', () {
      // Algún vecino de la aldea tiene encargo de comida.
      final who = [
        for (var i = 0; i < 40; i++) person('aldea2:p$i', VillagerRole.neighbor),
      ].firstWhere((v) => HarvestBarter.quest(v.id) != null);
      final q = HarvestBarter.quest(who.id)!;
      expect(VillageRules.questText(q), startsWith('Tráeme ${q.count} '));
      final p = VillageProgress();
      final inv = Inventory()..add(q.item!, q.count - 1);
      expect(VillageRules.questStatus(who, p, quest: q), QuestStatus.offered);
      VillageRules.accept(who, p, quest: q);
      expect(VillageRules.turnIn(who, p, inv, null, quest: q), isNull);
      inv.add(q.item!, 1);
      expect(VillageRules.turnIn(who, p, inv, null, quest: q), isNotNull);
      expect(inv.count(q.item!), 0);
      expect(inv.count(q.rewardItem), q.rewardCount);
      expect(VillageRules.questStatus(who, p, quest: q), QuestStatus.done);
      // Su encargo de siempre no se toca.
      expect(VillageRules.questStatus(who, p), QuestStatus.done);
    });
  });
}
