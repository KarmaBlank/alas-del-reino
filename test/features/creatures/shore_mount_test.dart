import 'package:alas_del_reino/features/creatures/domain/codex.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/spawn_table.dart';
import 'package:alas_del_reino/features/guide/domain/controls.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `criaturas.md` §5.1.1 y §8.2.1: en la costa hay montura de agua
/// asegurada y el Códice (y F1) dicen dónde vive y cómo se doma.
void main() {
  final made = [
    for (final s in codexSpecies)
      if (s.implemented && s.plan != BodyPlan.bird) s,
  ];

  bool waterish(SpeciesDef s) =>
      s.mount == MountKind.water || s.mount == MountKind.amphibious;

  test('en el humedal, solo anfibias de peces; en la bahía, también '
      'las de agua que nadan', () {
    final wet = [
      for (final s in made)
        if (SpawnTable.isShoreMount(s, Habitat.wetland)) s.number,
    ];
    final bay = [
      for (final s in made)
        if (SpawnTable.isShoreMount(s, Habitat.bay)) s.number,
    ];
    expect(wet, contains(63)); // Guardián del juncal
    expect(bay, containsAll([27, 63, 82, 116, 124]));
    for (final n in [...wet, ...bay]) {
      final s = speciesByNumber(n)!;
      expect(s.implemented, isTrue);
      expect(waterish(s), isTrue);
      expect(s.favorite, Food.fish);
    }
    for (final n in wet) {
      expect(speciesByNumber(n)!.mount, MountKind.amphibious);
    }
    // Fuera de la orilla no aplica.
    expect(
      made.where((s) => SpawnTable.isShoreMount(s, Habitat.forest)),
      isEmpty,
    );
  });

  test('la ranura de la orilla en humedal o bahía siempre es una montura '
      'de agua de peces, la misma con la misma semilla', () {
    for (final h in [Habitat.wetland, Habitat.bay]) {
      var found = 0;
      for (var seed = 1; seed <= 40; seed++) {
        for (var cx = -3; cx <= 3; cx++) {
          final a = SpawnTable(seed)
              .slot(cx, 48, 0, SpawnTable.shoreSlot, 0, DayPhase.day, (_) => h);
          final b = SpawnTable(
            seed,
          ).slot(cx, 48, 0, SpawnTable.shoreSlot, 0, DayPhase.night, (_) => h);
          for (final p in [a, b]) {
            if (p == null) continue; // 25 % vacías
            found++;
            expect(SpawnTable.isShoreMount(p.species, h), isTrue);
          }
          if (a != null) {
            final again = SpawnTable(
              seed,
            ).slot(cx, 48, 0, SpawnTable.shoreSlot, 0, DayPhase.day, (_) => h);
            expect(again!.species, a.species);
            expect(again.seed, a.seed);
            expect(again.position, a.position);
          }
        }
      }
      expect(found, greaterThan(300));
    }
  });

  test('las otras ranuras siguen variadas', () {
    final species = <int>{};
    for (var seed = 1; seed <= 60; seed++) {
      final p = SpawnTable(seed)
          .slot(0, 48, 0, 1, 0, DayPhase.day, (_) => Habitat.wetland);
      if (p != null) species.add(p.species.number);
    }
    expect(species.length, greaterThan(3));
    expect(
      species.any(
        (n) => !SpawnTable.isShoreMount(speciesByNumber(n)!, Habitat.wetland),
      ),
      isTrue,
    );
  });

  test('cerca de una costa hay una montura de agua activa', () {
    // Medio mundo es orilla (x < 0), el otro bosque; el jugador, en la
    // raya. Con cualquier semilla aparece al menos una a < 400 u.
    final me = Vector3(0, 12500, 0);
    Habitat? habitatAt(Vector3 p) => p.x < 0 ? Habitat.wetland : Habitat.forest;
    for (var seed = 1; seed <= 20; seed++) {
      final pop = WildPopulation(SpawnTable(seed));
      final (added, _) = pop.update([me], 0, DayPhase.day, habitatAt);
      final water = added.where((p) => waterish(p.species)).length;
      expect(water, greaterThan(0), reason: 'semilla $seed');
    }
  });

  test('el Códice dice qué montura es, dónde vive y cómo se doma, aun '
      'sin verla', () {
    final juncal = speciesByNumber(63)!;
    expect(Codex.displayName(juncal, CodexLevel.unknown), '???');
    final h = Codex.hints(juncal);
    expect(h.first, startsWith('Se monta: agua y tierra'));
    expect(h.first, contains('pantanos y orillas'));
    expect(h.first, contains('bahías'));
    expect(h, contains('Se doma con peces (pesca con caña)'));

    final manta = speciesByNumber(25)!;
    expect(Codex.hints(manta).first, contains('Se monta: agua'));
    expect(Codex.hints(manta).first, contains('mar poco hondo'));

    // Las de algas: se pueden domar con lo que hay, más lento.
    expect(Codex.hints(speciesByNumber(26)!).last, contains('peces'));

    // Una de tierra: solo dónde vive. Las no montables, nada.
    final land = made.firstWhere((s) => s.mount == MountKind.land);
    expect(Codex.hints(land), hasLength(1));
    expect(Codex.hints(land).first, startsWith('Se monta: tierra'));
    expect(Codex.hints(made.firstWhere((s) => !s.rideable)), isEmpty);
    for (final s in made.where(waterish)) {
      expect(Codex.hints(s), hasLength(2), reason: s.name);
    }
  });

  test('F1 explica dónde está la montura de agua', () {
    final creatures = controlSections.firstWhere((s) => s.$1 == 'Criaturas');
    final line = creatures.$2.firstWhere((l) => l.$1 == 'Montura de agua');
    expect(line.$2, contains('orillas'));
    expect(line.$2, contains('peces'));
  });
}
