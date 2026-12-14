import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_diary.dart';
import 'package:alas_del_reino/features/villages/domain/culture.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `codice_v2.md` §4.
void main() {
  test('el nombre del planeta sale de la semilla, siempre el mismo', () {
    expect(PlanetNames.of(42), PlanetNames.of(42));
    final names = {for (var s = 0; s < 200; s++) PlanetNames.of(s)};
    expect(names.length, greaterThan(100));
    for (final n in names) {
      expect(n.length, inInclusiveRange(3, 12), reason: n);
      expect(n[0], n[0].toUpperCase(), reason: n);
    }
  });

  test('especies posibles: poco a poco, ⊂ Códice, con sus etapas', () {
    Habitat? world(Vector3 p) =>
        p.y > 0.3 ? Habitat.frost : (p.y < -0.3 ? null : Habitat.meadow);
    CultureId? noCulture(Vector3 p) => null;
    final s = PlanetSurvey(samples: 200);
    expect(s.step(50, habitatAt: world, cultureAt: noCulture), isFalse);
    expect(s.possible, isNull);
    expect(s.progress, closeTo(0.25, 1e-9));
    while (!s.step(50, habitatAt: world, cultureAt: noCulture)) {}
    final got = s.possible!;
    expect(got, isNotEmpty);
    final all = {for (final x in codexSpecies) x.number};
    expect(all.containsAll(got), isTrue);
    // Nada de lo que solo vive en el mar.
    for (final n in got) {
      final sp = speciesByNumber(n)!;
      final ok =
          sp.habitats.any((h) => h == Habitat.frost || h == Habitat.meadow) ||
          codexSpecies.any(
            (o) =>
                (o.adult == n || sp.adult == o.number) &&
                got.contains(o.number),
          );
      expect(ok, isTrue, reason: sp.name);
    }
    // Una cría posible trae a su adulta.
    for (final x in codexSpecies) {
      if (x.adult != null && got.contains(x.number)) {
        expect(got, contains(x.adult), reason: x.name);
      }
    }
  });

  test('la espiral reparte puntos en la esfera unidad', () {
    for (var i = 0; i < 100; i++) {
      expect(PlanetSurvey.fibonacci(i, 100).length, closeTo(1, 1e-6));
    }
  });
}
