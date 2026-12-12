import 'dart:convert';

import 'package:alas_del_reino/features/villages/domain/culture.dart';
import 'package:alas_del_reino/features/creatures/domain/codex.dart';
import 'package:alas_del_reino/features/creatures/domain/companion.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_brain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_state_codec.dart';
import 'package:alas_del_reino/features/creatures/domain/spawn_table.dart';
import 'package:alas_del_reino/features/creatures/domain/trust.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  group('Genoma (§2)', () {
    test('misma semilla, mismo individuo', () {
      final s = speciesByNumber(15)!;
      final a = CreatureGenome(s, 42), b = CreatureGenome(s, 42);
      expect(a.size, b.size);
      expect(a.hueShift, b.hueShift);
      expect(a.statPotentials, b.statPotentials);
    });

    test('1000 individuos dentro de sus rangos; la rara sale ~1/256', () {
      for (final s in codexSpecies.where((s) => s.implemented)) {
        var rare = 0;
        for (var seed = 0; seed < 1000; seed++) {
          final g = CreatureGenome(s, seed);
          expect(g.size, inInclusiveRange(s.minSize, s.maxSize));
          expect(g.lengthScale, inInclusiveRange(0.92, 1.08));
          expect(g.hueShift.abs(), lessThanOrEqualTo(0.03));
          if (g.rare) rare++;
          if (s.rideable) {
            expect(g.statPotentials, hasLength(4));
            expect(g.statPotentials.every((v) => v >= 1 && v <= 5), isTrue);
          }
        }
        expect(rare, inInclusiveRange(0, 12));
      }
    });

    test('el Códice va del #001 al #143, con números únicos', () {
      final nums = codexSpecies.map((s) => s.number).toList();
      expect(nums.toSet().length, nums.length);
      expect(nums.toSet(), {for (var n = 1; n <= 143; n++) n});
      // Fase 10 (§16.4): todas hechas salvo las aves #005–#011.
      expect(
        codexSpecies.where((s) => !s.implemented).map((s) => s.number),
        [5, 6, 7, 8, 9, 10, 11],
      );
    });
  });

  group('Confianza (§6.1)', () {
    test('acercarse agachado suma +2/s; de espaldas no', () {
      final s = TrustState();
      TrustRules.tick(
        s,
        Temperament.territorial,
        const TrustContext(distance: 5, crouched: true),
        1,
      );
      expect(s.value, closeTo(2, 1e-9));
      TrustRules.tick(
        s,
        Temperament.territorial,
        const TrustContext(distance: 5, crouched: true, behind: true),
        1,
      );
      expect(s.value, closeTo(2, 1e-9));
    });

    test('la tímida huye y pierde 15 si corres cerca', () {
      final s = TrustState(value: 40);
      final r = TrustRules.tick(
        s,
        Temperament.shy,
        const TrustContext(distance: 6, abrupt: true),
        0.1,
      );
      expect(r, TrustReaction.flee);
      expect(s.value, 25);
    });

    test('la favorita suma 20 (un corazón) una vez cada 10 s', () {
      final s = TrustState();
      expect(TrustRules.feed(s, Food.honey, Food.honey), 20);
      expect(TrustRules.feed(s, Food.honey, Food.honey), 0);
      TrustRules.tick(s, Temperament.curious, const TrustContext(distance: 50), 10);
      expect(TrustRules.feed(s, Food.berries, Food.honey), 5);
    });

    test('la calma tras pelear multiplica ×4', () {
      final s = TrustState();
      TrustRules.tick(
        s,
        Temperament.territorial,
        const TrustContext(distance: 5, crouched: true, calmWindow: true),
        1,
      );
      expect(s.value, closeTo(8, 1e-9));
    });

    test('al alejarse baja, pero si llegó a 40 recuerda 20 (§17.1)', () {
      final s = TrustState(value: 30);
      TrustRules.feed(s, Food.fish, Food.fish);
      expect(s.memory, 20);
      TrustRules.tick(s, Temperament.curious, const TrustContext(distance: 99), 1000);
      expect(s.value, 20);
      final j = TrustState.fromJson(
        (jsonDecode(jsonEncode(s.toJson())) as Map).cast<String, Object?>(),
      );
      expect(j.memory, 20);
    });
  });

  group('Códice (§8)', () {
    test('vista → conocida → vinculada, nunca baja, con hitos', () {
      final c = Codex();
      expect(c.markSeen(13), isTrue);
      expect(c.markSeen(13), isFalse);
      c.markKnown(13, sawEating: true);
      expect(c.entry(13).favoriteKnown, isTrue);
      c.markSeen(13);
      expect(c.levelOf(13), CodexLevel.known);
      int? milestone;
      for (var n = 12; n < 22; n++) {
        milestone = c.markBonded(n) ?? milestone;
      }
      expect(milestone, 10);
      final back = Codex.fromJson(
        (jsonDecode(jsonEncode(c.toJson())) as Map).cast<String, Object?>(),
      );
      expect(back.levelOf(13), CodexLevel.bonded);
      expect(back.bondedSpecies, 10);
    });

    test('las reservadas se ven como ???', () {
      expect(Codex.displayName(speciesByNumber(7)!, CodexLevel.bonded), '???');
      expect(Codex.displayName(speciesByNumber(15)!, CodexLevel.seen),
          'Nuevefaroles');
    });
  });

  group('Aparición (§5.1)', () {
    Habitat? forest(Vector3 p) => Habitat.forest;

    test('misma semilla y celda, mismas criaturas en dos máquinas', () {
      final a = SpawnTable(1234), b = SpawnTable(1234);
      for (var s = 0; s < SpawnTable.slotsPerCell; s++) {
        final pa = a.slot(3, 0, -2, s, 0, DayPhase.night, forest);
        final pb = b.slot(3, 0, -2, s, 0, DayPhase.night, forest);
        expect(pa?.id, pb?.id);
        expect(pa?.species.number, pb?.species.number);
        expect(pa?.seed, pb?.seed);
      }
    });

    test('en un bosque de tierra japonesa salen sobre todo zorros; '
        'nunca más de 48 activas', () {
      final pop = WildPopulation(SpawnTable(7));
      final (added, _) = pop.update(
        [Vector3(0, 0, 0), Vector3(900, 0, 0)],
        0,
        DayPhase.night,
        forest,
        cultureAt: (_) => CultureId.japan,
      );
      expect(pop.active.length, lessThanOrEqualTo(48));
      expect(added, isNotEmpty);
      final foxes = added
          .where((p) => p.species.family == CreatureFamilyId.foxSpirits)
          .length;
      expect(foxes / added.length, greaterThan(0.5));
      // Y las de otras tierras también salen, raras.
      expect(
        added.every((p) => p.species.habitats.contains(Habitat.forest)),
        isTrue,
      );
    });

    test('el repoblado no mira el hábitat de lo lejano y da lo mismo '
        'que contar todas las ranuras', () {
      var looked = 0;
      Habitat? counted(Vector3 p) {
        looked++;
        return Habitat.forest;
      }

      final player = Vector3(300, -200, 100);
      final pop = WildPopulation(SpawnTable(11));
      final (added, _) =
          pop.update([player], 0, DayPhase.day, counted);
      // Las 875 ranuras del cubo de celdas, sin filtro.
      final table = SpawnTable(11);
      final (cx, cy, cz) = SpawnTable.cellOf(player);
      final all = <int, (SpawnPlan, double)>{};
      for (var dx = -2; dx <= 2; dx++) {
        for (var dy = -2; dy <= 2; dy++) {
          for (var dz = -2; dz <= 2; dz++) {
            for (var s = 0; s < SpawnTable.slotsPerCell; s++) {
              final plan = table.slot(cx + dx, cy + dy, cz + dz, s, 0,
                  DayPhase.day, (_) => Habitat.forest);
              if (plan == null) continue;
              final d = plan.position.distanceTo(player);
              if (d < WildPopulation.activateRadius) all[plan.id] = (plan, d);
            }
          }
        }
      }
      final want = (all.values.toList()..sort((a, b) => a.$2.compareTo(b.$2)))
          .take(WildPopulation.maxActive)
          .map((w) => w.$1.id)
          .toSet();
      expect(added.map((p) => p.id).toSet(), want);
      expect(looked, lessThan(875 * 0.4));
    });

    test('una domada no vuelve a salir', () {
      final pop = WildPopulation(SpawnTable(7));
      pop.update([Vector3.zero()], 0, DayPhase.night, forest);
      final id = pop.active.keys.first;
      pop.spent.add(id);
      final (_, leaving) =
          pop.update([Vector3.zero()], 0, DayPhase.night, forest);
      expect(leaving, contains(id));
      expect(pop.active.containsKey(id), isFalse);
    });
  });

  group('Cerebro (§5.2)', () {
    CreatureBrain brain(Temperament t) => CreatureBrain(
      temperament: t,
      active: ActiveTime.always,
      home: Vector3.zero(),
      size: 0.5,
      seed: 1,
    );

    test('la tímida huye del jugador que corre', () {
      final b = brain(Temperament.shy);
      b.decide(0.1, Vector3.zero(), Vector3(0, 0, 1), [
        PlayerSighting(position: Vector3(0, 0, 5), motion: PlayerMotion.running),
      ]);
      expect(b.state, BrainState.flee);
      expect(b.desiredVelocity.z, lessThan(0));
    });

    test('la dormilona no se despierta con el jugador agachado', () {
      final b = CreatureBrain(
        temperament: Temperament.sleepy,
        active: ActiveTime.day,
        home: Vector3.zero(),
        size: 0.5,
        seed: 1,
      );
      b.decide(0.1, Vector3.zero(), Vector3(0, 0, 1), [], nightness: 1);
      expect(b.state, BrainState.sleep);
      b.decide(0.1, Vector3.zero(), Vector3(0, 0, 1), [
        PlayerSighting(position: Vector3(0, 0, 2), motion: PlayerMotion.crouched),
      ], nightness: 1);
      expect(b.state, BrainState.sleep);
    });

    test('la territorial amaga y a los 3 s se aparta', () {
      final b = brain(Temperament.territorial);
      final p = [
        PlayerSighting(position: Vector3(0, 0, 4), motion: PlayerMotion.running),
      ];
      b.decide(0.1, Vector3.zero(), Vector3(0, 0, 1), p);
      expect(b.state, BrainState.warn);
      final walking = [
        PlayerSighting(position: Vector3(0, 0, 4), motion: PlayerMotion.walking),
      ];
      for (var i = 0; i < 31; i++) {
        b.decide(0.1, Vector3.zero(), Vector3(0, 0, 1), walking);
      }
      expect(b.state, BrainState.flee);
    });
  });

  group('Compañeras (§7)', () {
    test('grupo de 4 y el resto al establo; ida y vuelta', () {
      final party = CompanionParty();
      for (var i = 0; i < 6; i++) {
        party.add(Companion(
          genome: CreatureGenome(speciesByNumber(13)!, i),
          name: 'Zorro $i',
        ));
      }
      expect(party.party, hasLength(4));
      expect(party.stable, hasLength(2));
      expect(party.toggle()?.name, 'Zorro 0');
      expect(party.toggle(), isNull);
      final back = CompanionParty.fromJson(
        (jsonDecode(jsonEncode(party.toJson())) as Map).cast<String, Object?>(),
      );
      expect(back.party[3].genome.seed, 3);
      expect(back.stable[1].name, 'Zorro 5');
    });

    test('una acuática no sale en tierra seca', () {
      expect(CompanionParty.canBeAt(speciesByNumber(25)!, Terrain.dry), isFalse);
      expect(CompanionParty.canBeAt(speciesByNumber(25)!, Terrain.deepWater),
          isTrue);
      expect(CompanionParty.canBeAt(speciesByNumber(17)!, Terrain.deepWater),
          isFalse);
    });

    test('la terrestre en el agua: 70 %, 35 %, 10 %', () {
      expect(MountWater.landMountInWater(0.35), closeTo(0.7, 1e-9));
      expect(MountWater.landMountInWater(0.7), closeTo(0.35, 1e-9));
      expect(MountWater.landMountInWater(1.5), closeTo(0.1, 1e-9));
      expect(
        MountWater.factor(speciesByNumber(25)!, Terrain.dry, 0),
        MountWater.waterMountOnLand,
      );
    });
  });

  group('Coop (§9)', () {
    test('salvaje: 16 bytes de ida y vuelta', () {
      final s = WildCreatureState(
        id: 0xdeadbeef,
        x: 12.5,
        y: -3.25,
        z: 100,
        heading: 1.0,
        speed: 4,
        brainState: BrainState.flee.index,
        lookTarget: 77,
        topTrust: 64,
        flags: WildFlags.rare | WildFlags.asleep,
      );
      final bytes = s.encode();
      expect(bytes, hasLength(16));
      final d = WildCreatureState.decode(bytes);
      expect(d.id, 0xdeadbeef);
      expect(d.x, closeTo(12.5, 1 / 64));
      expect(d.y, closeTo(-3.25, 1 / 64));
      expect(d.z, closeTo(100, 1 / 64));
      expect(d.heading, closeTo(1.0, 0.03));
      expect(d.speed, closeTo(4, 0.2));
      expect(d.brainState, BrainState.flee.index);
      expect(d.lookTarget, 77);
      expect(d.topTrust, 64);
      expect(d.flags, WildFlags.rare | WildFlags.asleep);
    });

    test('compañera: 12 bytes de ida y vuelta', () {
      final c = CompanionSnapshot(
        species: 25,
        seed: 123456789,
        mode: 2,
        dx: -1.5,
        dy: 0.25,
        dz: 3,
        heading: -2,
      );
      final bytes = c.encode();
      expect(bytes, hasLength(12));
      final d = CompanionSnapshot.decode(bytes);
      expect(d.species, 25);
      expect(d.seed, 123456789);
      expect(d.mode, 2);
      expect(d.dx, closeTo(-1.5, 1 / 16));
      expect(d.dz, closeTo(3, 1 / 16));
      expect(d.heading, closeTo(-2, 0.03));
    });
  });
}
