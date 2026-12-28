import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/data/creature_world_adapter.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/hold_on.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_class.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_codex.dart';
import 'package:alas_del_reino/features/creatures/domain/spawn_table.dart';
import 'package:alas_del_reino/features/creatures/domain/tame_diet.dart';
import 'package:alas_del_reino/features/creatures/presentation/creature_controller.dart';
import 'package:alas_del_reino/features/flight/domain/spawn_point.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:alas_del_reino/features/mount/domain/bird_genome.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/sky/domain/day_cycle.dart';
import 'package:alas_del_reino/features/world/data/planet_flight_world.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Se inclina bien desde [late] s después del aviso.
HoldOn play(HoldOn h, double late) {
  var seen = 0.0;
  Buck? was;
  for (var t = 0.0; t < 90 && h.result == HoldResult.going; t += 1 / 60) {
    if (h.buck != was) {
      was = h.buck;
      seen = 0;
    }
    seen += 1 / 60;
    final b = seen >= late ? h.buck : null;
    h.step(1 / 60, b?.x ?? 0, b?.y ?? 0);
  }
  return h;
}

/// `progreso_doma.md`.
void main() {
  tearDown(() => PlanetCodex.use(0, CodexMode.classic));
  const seeds = [7, 42, 99, 777, 2024, 31337];

  test('todos los mundos tienen 9 chicas, 11 medianas, 8 grandes y 4 '
      'gigantes', () {
    for (var seed = 1; seed <= 30; seed++) {
      final r = MountClass.rank(PlanetCodex.generate(seed * 101).species);
      expect([
        for (final c in MountClass.values) r.values.where((x) => x == c).length,
      ], [9, 11, 8, 4], reason: 'semilla $seed');
    }
  });

  test('las legendarias son gigantes; la que no se monta no tiene clase', () {
    for (final seed in seeds) {
      PlanetCodex.use(seed, CodexMode.planet);
      for (final l in PlanetCodex.active.legends) {
        if (!l.species.rideable) continue;
        expect(MountClass.of(l.species), MountClass.giant);
        expect(Reins.needed(l.species), 3);
      }
      for (final s in PlanetCodex.active.species) {
        expect(MountClass.of(s) == null, !s.rideable, reason: s.name);
      }
    }
  });

  test('las riendas: la mejor que llevas y las que pide cada clase', () {
    expect(Reins.best((_) => 0), 0);
    expect(Reins.best((id) => id == Reins.fibra ? 1 : 0), 1);
    expect(Reins.best((_) => 1), 3);
    PlanetCodex.use(7, CodexMode.planet);
    for (final s in PlanetCodex.active.species.where((s) => s.rideable)) {
      final base = MountClass.of(s)!.index;
      expect(
        Reins.needed(s),
        MountTuning.flies(s) ? (base + 1).clamp(0, 3) : base,
      );
    }
    for (final id in Reins.ids) {
      expect(Items.isKnown(id), isTrue);
      final r = Recipes.all.where((r) => r.result == id).single;
      for (final i in r.ingredients.keys) {
        expect(Items.isKnown(i), isTrue, reason: i);
      }
    }
  });

  test('con una clase de menos no se gana ni jugando perfecto; con las '
      'justas, sí', () {
    for (var seed = 0; seed < 1000; seed++) {
      for (final d in const [0.0, 0.5]) {
        expect(
          play(HoldOn(seed: seed, difficulty: d, missing: 1), 0).result,
          HoldResult.thrown,
        );
        expect(
          play(HoldOn(seed: seed, difficulty: d), 0.35).result,
          HoldResult.tamed,
        );
      }
    }
  });

  test('cada linaje se gana atendiendo y no con una tecla', () {
    for (final l in BirdLineage.values) {
      final f = WildRide.flightOf(l);
      var idle = 0;
      for (var seed = 0; seed < 300; seed++) {
        HoldOn h() =>
            HoldOn(seed: seed, difficulty: f.difficulty, style: f.style);
        expect(play(h(), 0.35).result, HoldResult.tamed, reason: '$l $seed');
        for (final b in Buck.values) {
          final k = h();
          for (var t = 0.0; t < 60 && k.result == HoldResult.going; t += .05) {
            k.step(0.05, b.x, b.y);
          }
          if (k.result == HoldResult.tamed) idle++;
        }
      }
      expect(idle / 900, lessThan(0.02), reason: '$l');
    }
  });

  test('comida: cruda, plato y plato en su punto', () {
    PlanetCodex.use(7, CodexMode.planet);
    SpeciesDef a(MountClass c) => PlanetCodex.active.species.firstWhere(
      (s) =>
          MountClass.of(s) == c &&
          !TameDiet.isRare(s) &&
          s.favorite == s.favorite,
    );
    String raw(SpeciesDef s) => switch (s.favorite) {
      Food.berries => Items.baya,
      Food.fruit => 'nabo_claro',
      Food.fish => 'pez_trucha',
      Food.seeds => 'trigo_dorado',
      Food.mushrooms => 'seta_reloj',
      Food.kelp => 'helecho_dulce',
      Food.honey => 'flor_cristal',
    };
    final small = a(MountClass.small), big = a(MountClass.large);
    final giant = a(MountClass.giant);
    expect(TameDiet.taste(small, raw(small)), Taste.loved);
    expect(TameDiet.taste(big, raw(big)), Taste.half);
    expect(TameDiet.taste(big, 'brocheta'), Taste.loved);
    expect(TameDiet.taste(big, 'brocheta_quemado'), Taste.liked);
    expect(TameDiet.taste(giant, raw(giant)), Taste.small);
    expect(TameDiet.taste(giant, 'brocheta'), Taste.half);
    expect(TameDiet.taste(giant, 'brocheta_fino'), Taste.loved);
    expect(TameDiet.taste(giant, 'brocheta_quemado'), Taste.small);
    // La cría come como siempre.
    expect(TameDiet.taste(giant, raw(giant), grown: false), Taste.loved);
  });

  test('el nivel sube con la distancia y la clase', () {
    PlanetCodex.use(7, CodexMode.planet);
    final sp = PlanetCodex.active.species;
    final small = sp.firstWhere((s) => MountClass.of(s) == MountClass.small);
    final giant = sp.firstWhere((s) => MountClass.of(s) == MountClass.giant);
    for (var seed = 0; seed < 30; seed++) {
      expect(WildLevel.of(seed, small, 50), inInclusiveRange(2, 4));
      expect(WildLevel.of(seed, giant, 1500), inInclusiveRange(11, 13));
      expect(WildLevel.of(seed, giant, 1e6), 20);
    }
  });

  /// El inicio de verdad de cada mundo.
  (TerrainSampler, FlightCreatureWorld, Vector3) world(int seed) {
    PlanetCodex.use(seed, CodexMode.planet);
    const cycle = DayCycle();
    final s = TerrainSampler(PlanetConfig(seed: seed));
    final fw = PlanetFlightWorld(s);
    final d = findSpawnDirection(
      elevationAt: (d) => s.elevation(d.x, d.y, d.z),
      preferred: cycle.sunDirection(
        (12 - cycle.startHour) / 24 * cycle.dayLength,
      ),
      seed: seed,
      accept: (d) => s.plates.continentAt(d.x, d.y, d.z).id == s.plates.startId,
    );
    return (s, FlightCreatureWorld(fw), d * fw.surfaceRadius(d));
  }

  test('30 mundos: el inicio da una chica de tierra y hay una gigante a '
      'menos de 4000 u', () {
    for (var seed = 1; seed <= 30; seed++) {
      final (s, w, start) = world(seed * 37);
      final t = SpawnTable(seed * 37, start: start);
      final first = t.starterMount(start, w.habitatAt);
      expect(first, isNotNull, reason: '$seed');
      expect(SpawnTable.isStarter(first!.species), isTrue);
      final up = start.normalized();
      final a = up.cross(Vector3(0, 1, 0))..normalize();
      final b = up.cross(a);
      var found = false;
      for (var r = 1500.0; r < 4000 && !found; r += 100) {
        for (var k = 0; k < 24 && !found; k++) {
          final c = k * math.pi / 12;
          final d = (start + (a * math.cos(c) + b * math.sin(c)) * r)
              .normalized();
          final p = d * s.config.radius;
          final h = w.habitatAt(p);
          if (h == null) continue;
          found = DayPhase.values.expand((f) => SpawnTable.candidates(h, f)).any(
            (o) => MountClass.of(o.$1) == MountClass.giant,
          );
        }
      }
      expect(found, isTrue, reason: 'mundo ${seed * 37}');
    }
  });

  test('en 6 mundos, lo que sale cerca: gigantes menos del 5 %', () {
    for (final seed in seeds) {
      final (_, w, start) = world(seed);
      final t = SpawnTable(seed, start: start);

      // Todo lo que sale a menos de 1200 u, con el código del juego.
      var near = 0, giants = 0;
      final (cx, cy, cz) = SpawnTable.cellOf(start);
      for (var x = -5; x <= 5; x++) {
        for (var y = -5; y <= 5; y++) {
          for (var z = -5; z <= 5; z++) {
            for (var k = 0; k < SpawnTable.slotsPerCell; k++) {
              final p = t.slot(
                cx + x, cy + y, cz + z, k, 0, DayPhase.day, w.habitatAt,
                near: (p) => p.distanceTo(start) < 1200,
              );
              final c = p == null ? null : MountClass.of(p.species);
              if (c == null) continue;
              near++;
              if (c == MountClass.giant) giants++;
            }
          }
        }
      }
      expect(giants / near, lessThan(0.05), reason: '$seed: $giants de $near');
    }
  });
}
