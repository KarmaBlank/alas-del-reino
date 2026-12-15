import 'dart:io';

import 'package:alas_del_reino/features/creatures/data/creature_mesh.dart';
import 'package:alas_del_reino/features/creatures/data/creature_store.dart';
import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/codex.dart';
import 'package:alas_del_reino/features/creatures/domain/codex_research.dart';
import 'package:alas_del_reino/features/creatures/domain/companion.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/eggs.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_codex.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_names.dart';
import 'package:alas_del_reino/features/creatures/domain/spawn_table.dart';
import 'package:alas_del_reino/features/farm/domain/farm_animals.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/villages/domain/legendaries.dart';
import 'package:alas_del_reino/features/wildlife/domain/game_animals.dart';
import 'package:flutter_test/flutter_test.dart';

/// El Códice por planeta (`fauna_por_planeta.md` §6, F3b).
void main() {
  tearDown(() => PlanetCodex.use(0, CodexMode.classic));

  const seeds = [20261214, 777001, 31337, 42];

  group('151 ranuras por semilla', () {
    for (final seed in seeds) {
      test('semilla $seed: 143 especies y 8 legendarios, #001–#151', () {
        final c = PlanetCodex.generate(seed);
        expect(c.species, hasLength(143));
        expect(c.legends, hasLength(8));
        final numbers = [
          for (final s in c.species) s.number,
          for (final l in c.legends) l.number,
        ];
        expect(numbers, [for (var i = 1; i <= 151; i++) i]);
      });
    }

    test('determinista: la misma semilla, el mismo Códice', () {
      final a = PlanetCodex.niches(777001);
      final b = PlanetCodex.niches(777001);
      expect(
        [for (final n in a) (n.biome, n.realm, n.role)],
        [for (final n in b) (n.biome, n.realm, n.role)],
      );
      final x = PlanetCodex.generate(777001).species;
      // Otra vez desde cero (sin el caché).
      for (var i = 0; i < 10; i++) {
        final again = PlanetCodex.generate(777001).species[i];
        expect(again.name, x[i].name);
        expect(again.palette.base, x[i].palette.base);
      }
    });

    test('dos semillas dan Códices distintos (nombres y colores)', () {
      final a = PlanetCodex.generate(20261214).species;
      final b = PlanetCodex.generate(777001).species;
      var sameName = 0, sameColor = 0;
      for (var i = 0; i < a.length; i++) {
        if (a[i].name == b[i].name) sameName++;
        if (a[i].palette.base == b[i].palette.base) sameColor++;
      }
      expect(sameName, lessThan(3));
      expect(sameColor, lessThan(3));
    });

    test('hay monturas de tierra, agua y aladas; compañeras y fauna', () {
      final c = PlanetCodex.generate(31337).species;
      expect(c.where((s) => s.mount == MountKind.land), isNotEmpty);
      expect(c.where((s) => s.mount == MountKind.water), isNotEmpty);
      expect(c.where((s) => s.wings), isNotEmpty);
      expect(c.where((s) => !s.rideable).length, greaterThan(90));
    });
  });

  group('reglas del bioma (§6)', () {
    final all = [for (final s in seeds) ...PlanetCodex.generate(s).species];

    test('ninguna es un pez: las acuáticas son nadadoras grandes', () {
      expect(all.where((s) => s.plan == BodyPlan.fish), isEmpty);
      for (final s in all.where((s) => s.finCount > 0 || s.aquatic)) {
        expect(s.maxSize, greaterThan(0.85), reason: s.name);
      }
      expect(all.where((s) => s.name == 'Carpa dorada'), isEmpty);
    });

    test('el frío da pelaje y masa; el desierto, orejas grandes', () {
      final cold = all.where((s) => s.habitats.first == Habitat.frost);
      final dry = all.where((s) => s.habitats.first == Habitat.dryland);
      final wool = cold.where((s) => s.coat == CoatStyle.wool).length;
      expect(wool / cold.length, greaterThan(0.3));
      for (final s in dry.where((s) => s.ears != EarStyle.none)) {
        expect(s.earSize, greaterThan(1.5), reason: s.name);
      }
    });

    test('cada una arma un cuerpo y una malla sanos', () {
      for (final s in PlanetCodex.generate(20261214).species.take(40)) {
        final g = CreatureGenome(s, 3);
        final m = CreatureMesh(g);
        expect(m.main.positions.every((v) => v.isFinite), isTrue);
        final tris = m.main.triangleCount + m.glow.triangleCount;
        expect(tris, inInclusiveRange(300, 6000), reason: s.name);
        expect(CreatureBody(g).joints, isNotEmpty);
      }
    });
  });

  group('nombres (§6)', () {
    test('se pronuncian: 2–3 sílabas, nunca 3 consonantes seguidas', () {
      for (final seed in seeds) {
        for (final s in PlanetCodex.generate(seed).species) {
          expect(Phonotactics.pronounceable(s.name), isTrue, reason: s.name);
          expect(
            RegExp('[^aeiou]{3}').hasMatch(s.name.toLowerCase()),
            isFalse,
            reason: s.name,
          );
        }
      }
      expect(Phonotactics.pronounceable('Theithdei'), isFalse);
      expect(Phonotactics.pronounceable('Velkari'), isTrue);
    });

    test('nunca el de un animal real', () {
      for (final seed in seeds) {
        for (final s in PlanetCodex.generate(seed).species) {
          expect(RealAnimals.matches(s.name), isFalse, reason: s.name);
        }
      }
    });

    test('casi todos distintos dentro de un planeta', () {
      final names = {for (final s in PlanetCodex.generate(42).species) s.name};
      expect(names.length, greaterThan(130));
    });

    test('debajo, el descriptor por rol y bioma', () {
      final s = PlanetCodex.generate(42).species.first;
      expect(s.mythIdea, startsWith('de pradera'));
      expect(s.mythIdea, endsWith('· se monta'));
    });
  });

  group('legendarios (§6): reglas más estrictas', () {
    test('grandes, con aura y con la condición de su ranura', () {
      final c = PlanetCodex.generate(777001);
      for (var i = 0; i < 8; i++) {
        final l = c.legends[i];
        expect(l.species.minSize, greaterThanOrEqualTo(2.5));
        expect(l.species.palette.glow, isNotNull);
        expect(l.condition, classicLegends[i].condition);
        expect(l.species.mythIdea, startsWith('legendario'));
      }
    });
  });

  group('el Códice activo', () {
    test('por defecto el clásico', () {
      expect(PlanetCodex.active.isClassic, isTrue);
      expect(identical(codexSpecies, classicSpecies), isTrue);
      expect(speciesByNumber(46)!.name, 'Jaguar de jade');
    });

    test('en un planeta nuevo: especies, legendarios, tareas y salidas', () {
      PlanetCodex.use(777001, CodexMode.planet);
      final c = PlanetCodex.generate(777001);
      expect(codexSpecies, same(c.species));
      expect(legends, same(c.legends));
      expect(speciesByNumber(46)!.name, c.species[45].name);
      expect(speciesByNumber(150)!.name, c.legends[6].species.name);
      expect(legendByNumber(144), same(c.legends.first));
      // Las tareas del Códice v2 salen de los datos de la especie.
      final s = speciesByNumber(1)!;
      expect(s.rideable, isTrue);
      expect(CodexResearch.tasksOf(s), contains(CodexTask.ride));
      expect(CodexResearch.totalTasks, greaterThan(143 * 3));
      // Salen en cada bioma.
      for (final h in [
        Habitat.meadow,
        Habitat.forest,
        Habitat.frost,
        Habitat.dryland,
        Habitat.wetland,
        Habitat.rocky,
        Habitat.peaks,
      ]) {
        final list = SpawnTable.candidates(h, DayPhase.day);
        expect(list, isNotEmpty, reason: '$h');
        expect(list.every((e) => e.$1.number <= 143), isTrue);
      }
      expect(EggNests.hatchable, isNotEmpty);
      expect(EggNests.hatchable.every((s) => c.species.contains(s)), isTrue);
    });

    test('volver al clásico limpia los cachés', () {
      PlanetCodex.use(777001, CodexMode.planet);
      final planet = SpawnTable.candidates(Habitat.meadow, DayPhase.day);
      PlanetCodex.use(0, CodexMode.classic);
      final classic = SpawnTable.candidates(Habitat.meadow, DayPhase.day);
      expect(classic.first.$1, isNot(same(planet.first.$1)));
      expect(classic.every((e) => classicSpecies.contains(e.$1)), isTrue);
    });
  });

  group('partidas guardadas (§6)', () {
    late Directory dir;
    setUp(() => dir = Directory.systemTemp.createTempSync('codice_'));
    tearDown(() => dir.deleteSync(recursive: true));

    test('una partida vieja sigue en modo clásico; una nueva genera', () {
      final f = File('${dir.path}/criaturas.json')
        ..writeAsStringSync('{"42": {"codice": {}, "grupo": {}}}');
      final store = CreatureStore(file: f);
      expect(store.modeOf(42), CodexMode.classic);
      expect(store.modeOf(9), CodexMode.planet);
    });

    test('el modo se guarda con la partida', () {
      final f = File('${dir.path}/criaturas.json');
      final store = CreatureStore(file: f);
      PlanetCodex.use(9, CodexMode.planet);
      store.save(9, Codex(), CompanionParty(), {});
      PlanetCodex.use(42, CodexMode.classic);
      store.save(42, Codex(), CompanionParty(), {});
      expect(store.modeOf(9), CodexMode.planet);
      expect(store.modeOf(42), CodexMode.classic);
    });
  });

  group('libro del Códice (§6.2)', () {
    test('clásico: por familia, sin secciones vacías', () {
      final secs = PlanetCodex.classic.sections();
      expect(secs.every((s) => s.species.isNotEmpty), isTrue);
      expect(secs.expand((s) => s.species).length, classicSpecies.length);
      expect(secs.first.title, contains('·'));
    });

    test('generado: por bioma y rol, todas las ranuras, ninguna vacía', () {
      for (final seed in seeds) {
        final c = PlanetCodex.generate(seed);
        final secs = c.sections();
        expect(secs.every((s) => s.species.isNotEmpty), isTrue);
        final shown = [for (final s in secs) ...s.species];
        expect(shown, hasLength(143));
        expect(shown.toSet(), hasLength(143));
        expect(secs.first.title, 'Se monta · Pradera');
        expect(secs.map((s) => s.title), contains('Se monta · Bahía y mar'));
        for (final s in secs) {
          expect(s.title, isNot(contains('Japón')));
        }
      }
    });
  });

  group('ganado (§6): nombre del planeta, rol de siempre', () {
    test('el animal cargado: «Tavua (gallina) dormida»', () {
      final item = FarmAnimals.hen.item;
      expect(Items.of(item).name, 'Gallina de monte (dormida)');
      PlanetCodex.use(777001, CodexMode.planet);
      final name = Items.of(item).name;
      expect(name, '${FarmAnimals.hen.name} dormida');
      expect(name, endsWith(' (gallina) dormida'));
      expect(Items.of(FarmAnimals.pig.item).name, endsWith('(cerdo) dormido'));
      expect(Items.of(item).stack, 1);
      // Los demás objetos no cambian.
      expect(Items.of('madera').name, 'Madera');
    });

    test('«Nombre (vaca)» en un planeta generado', () {
      expect(FarmAnimals.aurochs.name, Animals.aurochs.name);
      PlanetCodex.use(777001, CodexMode.planet);
      final cow = FarmAnimals.aurochs.name;
      expect(cow, endsWith(' (vaca)'));
      expect(FarmAnimals.sheep.name, endsWith(' (oveja)'));
      expect(FarmAnimals.pig.name, endsWith(' (cerdo)'));
      expect(FarmAnimals.hen.name, endsWith(' (gallina)'));
      final own = cow.substring(0, cow.indexOf(' ('));
      expect(Phonotactics.pronounceable(own), isTrue);
      // Lo que come y lo que da no cambia.
      expect(FarmAnimals.aurochs.id, 'uro');
      expect(FarmAnimals.aurochs.product, 'leche');
    });
  });
}
