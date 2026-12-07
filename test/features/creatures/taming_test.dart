import 'dart:convert';

import 'package:alas_del_reino/features/creatures/domain/companion.dart';
import 'package:alas_del_reino/features/creatures/domain/companion_boosts.dart';
import 'package:alas_del_reino/features/creatures/domain/companion_sheet.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_brain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_gear.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_upgrades.dart';
import 'package:alas_del_reino/features/creatures/domain/trust.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Doma v2 y ficha de la criatura (`criaturas.md` §17).
void main() {
  final rideable = codexSpecies.firstWhere(
    (s) => s.implemented && s.mount == MountKind.land,
  );
  final small = codexSpecies.firstWhere(
    (s) => s.implemented && s.mount == MountKind.none,
  );

  Companion pal(SpeciesDef s, {int level = 1, double bond = 60}) =>
      Companion(genome: CreatureGenome(s, 7), name: s.name, level: level)
        ..bond = bond;

  Map<String, Object?> roundTrip(Map<String, Object> j) =>
      (jsonDecode(jsonEncode(j)) as Map).cast<String, Object?>();

  group('Corazones y comida (§17.1, §17.2)', () {
    test('5 corazones de 20', () {
      expect(Hearts.of(0), 0);
      expect(Hearts.of(39.9), 1);
      expect(Hearts.of(60), 3);
      expect(Hearts.of(100), 5);
      expect(Hearts.progress(50), closeTo(0.5, 1e-9));
    });

    test('tres favoritas la dejan domable; te sigue 45 s', () {
      final s = TrustState();
      for (var i = 0; i < 3; i++) {
        expect(s.ready, isFalse);
        TrustRules.feed(s, Food.honey, Food.honey);
        expect(s.following, isTrue);
        TrustRules.tick(
          s,
          Temperament.curious,
          const TrustContext(distance: 4),
          TrustRules.foodCooldown,
        );
      }
      expect(s.hearts, 3);
      expect(s.ready, isTrue);
      TrustRules.tick(
        s,
        Temperament.curious,
        const TrustContext(distance: 4),
        TrustRules.followTime,
      );
      expect(s.following, isFalse);
    });

    test('deja de seguirte lejos o si la asustas', () {
      final far = TrustState();
      TrustRules.feed(far, Food.fish, Food.fish);
      TrustRules.tick(
        far,
        Temperament.curious,
        const TrustContext(distance: 40),
        0.1,
      );
      expect(far.following, isFalse);
      final shy = TrustState();
      TrustRules.feed(shy, Food.fish, Food.fish);
      final r = TrustRules.tick(
        shy,
        Temperament.shy,
        const TrustContext(distance: 5, abrupt: true),
        0.1,
      );
      expect(r, TrustReaction.flee);
      expect(shy.following, isFalse);
    });

    test('el cerebro sigue a quien le dio de comer, fuera de su terreno', () {
      final b = CreatureBrain(
        temperament: Temperament.territorial,
        active: ActiveTime.always,
        home: Vector3.zero(),
        size: 1,
        seed: 3,
      );
      final me = Vector3(60, 0, 0); // lejos de su territorio (30 u)
      b.trail = me;
      final pos = Vector3(45, 0, 0);
      b.decide(0.1, pos, Vector3(1, 0, 0), const []);
      expect(b.state, isNot(BrainState.wander));
      expect(b.desiredVelocity.x, greaterThan(0));
      // Ya a su lado: se queda quieta.
      b.decide(0.1, Vector3(58, 0, 0), Vector3(1, 0, 0), const []);
      expect(b.desiredVelocity.length, 0);
    });
  });

  group('Vínculo de la compañera (§17.3, §17.4)', () {
    test('absorbida empieza en 2 corazones; por comida, en 3', () {
      expect(Hearts.of(BondRules.absorbed), 2);
      expect(Hearts.of(BondRules.start), 3);
    });

    test('comida, pelea y tiempo suben el vínculo; nunca pasa de 100', () {
      final c = pal(rideable, bond: 60)..satiety = 10;
      expect(BondRules.feed(c, rideable.favorite), BondRules.favoriteFood);
      expect(c.satiety, 40);
      expect(BondRules.feed(c, rideable.favorite, sinceLast: 2), 0);
      c.gainXp(10);
      expect(c.bond, closeTo(60 + 4 + 3, 1e-9));
      BondRules.timeOut(c, 120);
      expect(c.bond, closeTo(68, 1e-9));
      BondRules.timeOut(c, 1e6);
      expect(c.bond, 100);
    });

    test('nivel tope 30', () {
      final c = pal(small, level: 29);
      final up = c.gainXp(100000);
      expect(up, [30]);
      expect(c.level, Companion.maxLevel);
      expect(c.xpToNext, 0);
      expect(c.gainXp(50), isEmpty);
    });
  });

  group('Mejoras (§17.6)', () {
    test('un punto por nivel y tope por corazones', () {
      final c = pal(small, level: 4, bond: 40); // 3 puntos, 2 corazones
      expect(c.upgradePoints, 3);
      expect(c.raise(CreatureStat.strength), isTrue);
      expect(c.raise(CreatureStat.strength), isTrue);
      expect(c.raise(CreatureStat.strength), isFalse); // tope 2 ♥
      expect(c.raise(CreatureStat.guard), isTrue);
      expect(c.raise(CreatureStat.speed), isFalse); // sin puntos
      expect(c.upgradePoints, 0);
      final b = CompanionBoosts.of(c);
      expect(b.damage, closeTo(1.10, 1e-9));
      expect(b.damageTaken, closeTo(0.95, 1e-9));
    });
  });

  group('Equipo (§17.7)', () {
    test('la silla solo en montables; devuelve lo que se quitó', () {
      final c = pal(rideable);
      final (ok, old) = c.equip(CreatureGear.sillaCuero);
      expect(ok, isTrue);
      expect(old, isNull);
      final (ok2, old2) = c.equip(CreatureGear.sillaViaje);
      expect(ok2, isTrue);
      expect(old2, CreatureGear.sillaCuero);
      final s = pal(small);
      expect(s.equip(CreatureGear.sillaCuero).$1, isFalse);
      expect(s.equip(CreatureGear.cascabel).$1, isTrue);
      expect(CompanionBoosts.of(s).abilityCharge, closeTo(1.2, 1e-9));
      expect(s.unequip(CreatureSlot.charm), CreatureGear.cascabel);
      expect(s.unequip(CreatureSlot.charm), isNull);
    });

    test('peto de escamas: menos daño, algo más lenta', () {
      final c = pal(rideable)..equip(CreatureGear.petoEscamas);
      final b = CompanionBoosts.of(c);
      expect(b.damageTaken, closeTo(0.8, 1e-9));
      expect(b.speed, closeTo(0.95, 1e-9));
    });
  });

  group('Ficha para el menú (§17.9)', () {
    test('progreso, corazones, casillas, mejoras y habilidades', () {
      final c = pal(rideable, level: 6, bond: 70)..xp = 30;
      final s = CompanionSheet.of(c);
      expect(s.levelProgress, closeTo(30 / 120, 1e-9));
      expect(s.hearts, 3);
      expect(s.heartsLabel, '♥♥♥♡♡');
      expect(s.slots, hasLength(3));
      expect(s.slots.first.usable, isTrue);
      expect(s.slots.first.options, isNotEmpty);
      expect(s.points, 5);
      expect(s.upgrades.every((u) => u.cap == 3 && u.canRaise), isTrue);
      expect(s.nextTechniques.map((t) => t.level), everyElement(10));
      final abilities = s.abilities;
      expect(abilities, isNotEmpty);
      for (final a in abilities) {
        expect(a.what, isNotEmpty);
        expect(a.helps, isNotEmpty);
      }
      final uses = {for (final a in abilities) ...a.uses};
      expect(uses, containsAll(AbilityUse.values));
      expect(s.fieldAbilities.first.ready, isTrue); // la monta
    });

    test('una que no se monta: sin usos montados ni silla', () {
      final s = CompanionSheet.of(pal(small));
      expect(s.slots.first.usable, isFalse);
      expect(s.slots.first.options, isEmpty);
      final uses = {for (final a in s.abilities) ...a.uses};
      expect(uses.contains(AbilityUse.mountedPrimary), isFalse);
      expect(uses, contains(AbilityUse.release));
    });
  });

  group('Guardado (§17.10)', () {
    test('ida y vuelta por JSON', () {
      final c = pal(rideable, level: 5, bond: 55)
        ..equip(CreatureGear.sillaJuncos)
        ..equip(CreatureGear.cintaRoja)
        ..raise(CreatureStat.vigor);
      final back = Companion.fromJson(roundTrip(c.toJson()));
      expect(back.bond, 55);
      expect(back.upgrades.rank(CreatureStat.vigor), 1);
      expect(back.gear[CreatureSlot.saddle], CreatureGear.sillaJuncos);
      expect(back.gear[CreatureSlot.charm], CreatureGear.cintaRoja);
    });

    test('partida vieja: 3 corazones, sin mejoras ni equipo', () {
      final j = pal(small).toJson()
        ..remove('bond')
        ..remove('up')
        ..remove('gear');
      final back = Companion.fromJson(roundTrip(j));
      expect(back.hearts, 3);
      expect(back.upgrades.spent, 0);
      expect(back.gear[CreatureSlot.armor], isNull);
    });
  });
}
