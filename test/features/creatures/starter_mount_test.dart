import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/spawn_table.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `combate.md` §14.3: cerca del inicio siempre hay una montura de tierra
/// o agua del lugar, la misma con la misma semilla.
void main() {
  final start = Vector3(0, 12500, 0);

  test('hay una montable de tierra o agua a < 150 u del inicio', () {
    for (final h in [Habitat.forest, Habitat.shallowSea]) {
      final plan = SpawnTable(7).starterMount(start, (_) => h);
      if (plan == null) continue; // sin montables en ese hábitat
      expect(plan.species.rideable, isTrue);
      expect(plan.species.mount, isNot(MountKind.air));
      expect(plan.species.habitats, contains(h));
      expect(plan.position.distanceTo(start), lessThan(150));
      expect(plan.position.distanceTo(start), greaterThan(30));
    }
    expect(SpawnTable(7).starterMount(start, (_) => Habitat.forest), isNotNull);
  });

  test('misma semilla, misma montura; su id no choca con las celdas', () {
    final a = SpawnTable(11).starterMount(start, (_) => Habitat.forest)!;
    final b = SpawnTable(11).starterMount(start, (_) => Habitat.forest)!;
    expect(a.species, b.species);
    expect(a.seed, b.seed);
    expect(a.position, b.position);
    expect(a.id, SpawnTable.starterId);
    // Las celdas usan las ranuras 0–5.
    expect(SpawnTable.idFor(0xffffff, 5, 31), isNot(SpawnTable.starterId));
  });

  test('donde no vive nada no hay montura', () {
    expect(SpawnTable(3).starterMount(start, (_) => null), isNull);
  });

  test('la población la activa cerca y no vuelve si se domó', () {
    final table = SpawnTable(11);
    final starter = table.starterMount(start, (_) => Habitat.forest)!;
    final pop = WildPopulation(table);
    final (added, _) = pop.update(
      [start],
      0,
      DayPhase.night,
      (_) => null,
      starter: starter,
    );
    expect(added.map((p) => p.id), contains(SpawnTable.starterId));
    final pop2 = WildPopulation(table)..spent.add(SpawnTable.starterId);
    final (again, _) = pop2.update(
      [start],
      0,
      DayPhase.day,
      (_) => null,
      starter: starter,
    );
    expect(again, isEmpty);
  });
}
