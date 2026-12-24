import 'package:alas_del_reino/features/creatures/domain/codex.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_codex.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_species.dart';
import 'package:flutter_test/flutter_test.dart';

/// `criaturas.md` §20.2, §20.5 y §20.6.
void main() {
  final seeds = [for (var i = 0; i < 20; i++) 1000 + i * 7919];

  group('El aire no cambia la identidad (§20.6)', () {
    for (final seed in seeds) {
      test('semilla $seed: nombres, colores, tamaños y números iguales', () {
        final codex = PlanetCodex.generate(seed);
        final (raw, legends) = PlanetCodex.unassigned(seed);
        final all = [...codex.species, ...codex.legends.map((l) => l.species)];
        final before = [...raw, ...legends.map((l) => l.species)];
        expect(all.length, before.length);
        for (var i = 0; i < all.length; i++) {
          final a = all[i], b = before[i];
          expect(a.number, b.number);
          expect(a.name, b.name);
          expect(a.palette.base, b.palette.base);
          expect(a.palette.belly, b.palette.belly);
          expect(a.palette.marks, b.palette.marks);
          expect(a.minSize, b.minSize);
          expect(a.maxSize, b.maxSize);
          expect(a.plan, b.plan);
          expect(a.mount, b.mount);
          expect(a.favorite, b.favorite);
          expect(a.habitats, b.habitats);
          // Solo ganan aire las monturas.
          if (!b.rideable) expect(a.airStyle, AirStyle.none);
        }
      });
    }
  });

  group('Cuántas por planeta (§20.5)', () {
    test('5 vuelan y 6–9 planean; siempre una en la pradera', () {
      final glides = <int>[];
      for (final seed in seeds) {
        final codex = PlanetCodex.generate(seed);
        final ns = PlanetCodex.niches(seed);
        final all = [...codex.species, ...codex.legends.map((l) => l.species)];
        final fly = all.where((s) => s.airStyle == AirStyle.fly).length;
        final glide = all.where((s) => s.airStyle == AirStyle.glide).length;
        glides.add(glide);
        expect(fly, 5, reason: 'semilla $seed');
        expect(glide, inInclusiveRange(6, 9), reason: 'semilla $seed');
        // La de la pradera, alcanzable temprano.
        final meadow = [
          for (var i = 0; i < ns.length; i++)
            if (ns[i].biome == Habitat.meadow &&
                ns[i].role == NicheRole.mount &&
                codex.species[i].airStyle == AirStyle.glide)
              codex.species[i],
        ];
        expect(meadow, isNotEmpty, reason: 'semilla $seed');
        // Ninguna de tundra, pantano ni bahía con aire.
        for (var i = 0; i < ns.length; i++) {
          if (const [
            Habitat.frost,
            Habitat.wetland,
            Habitat.bay,
            Habitat.shallowSea,
          ].contains(ns[i].biome)) {
            expect(codex.species[i].airStyle, AirStyle.none);
          }
        }
        // Las que vuelan tienen alas; las que planean, su parte.
        for (final s in all) {
          if (s.airStyle == AirStyle.fly) expect(s.wings, isTrue);
          if (s.airStyle == AirStyle.glide) {
            expect(s.glidePart, isNot(GlidePart.none));
          }
        }
      }
      // ignore: avoid_print
      print('planean por planeta: $glides');
    });

    test('elige la más chica del bioma', () {
      final seed = seeds.first;
      final codex = PlanetCodex.generate(seed);
      final ns = PlanetCodex.niches(seed);
      final forest = [
        for (var i = 0; i < ns.length; i++)
          if (ns[i].biome == Habitat.forest &&
              ns[i].role == NicheRole.mount &&
              !codex.species[i].wings)
            codex.species[i],
      ];
      final membrane = forest
          .where((s) => s.glidePart == GlidePart.membrane)
          .map((s) => s.maxSize);
      final rest = forest
          .where((s) => s.glidePart != GlidePart.membrane)
          .map((s) => s.maxSize);
      for (final m in membrane) {
        for (final r in rest) {
          expect(m, lessThanOrEqualTo(r));
        }
      }
    });
  });

  group('Por dónde se monta (§20.2)', () {
    SpeciesDef sp(MountKind m, [AirStyle a = AirStyle.none]) =>
        PlanetSpecies.copy(
          PlanetCodex.generate(seeds.first).species.first,
          airStyle: a,
        ).withMount(m);

    test('cada combinación en palabras', () {
      expect(Codex.rideLabel(sp(MountKind.none)), 'No se monta');
      expect(Codex.rideLabel(sp(MountKind.land)), '✓ Se monta: tierra');
      expect(Codex.rideLabel(sp(MountKind.water)), '✓ Se monta: agua');
      expect(
        Codex.rideLabel(sp(MountKind.amphibious)),
        '✓ Se monta: agua y tierra',
      );
      expect(
        Codex.rideLabel(sp(MountKind.land, AirStyle.fly)),
        '✓ Se monta: tierra · vuela',
      );
      expect(
        Codex.rideLabel(sp(MountKind.land, AirStyle.glide)),
        '✓ Se monta: tierra · planea',
      );
      expect(
        Codex.rideLabel(sp(MountKind.amphibious, AirStyle.fly)),
        '✓ Se monta: agua y tierra · vuela',
      );
      expect(Codex.rideLabel(sp(MountKind.air)), '✓ Se monta: agua · vuela');
    });

    test('la pista dice el medio y dónde vive', () {
      final s = sp(MountKind.land, AirStyle.glide);
      expect(Codex.hints(s).first, startsWith('Se monta: tierra · planea'));
    });
  });
}

extension on SpeciesDef {
  SpeciesDef withMount(MountKind m) => SpeciesDef(
    number: number,
    name: name,
    family: family,
    plan: plan,
    elements: elements,
    mythIdea: mythIdea,
    minSize: minSize,
    maxSize: maxSize,
    spineCount: spineCount,
    spineProfile: spineProfile,
    bodyLength: bodyLength,
    legLength: legLength,
    legThickness: legThickness,
    palette: palette,
    mount: m,
    habitats: habitats,
    airStyle: airStyle,
  );
}
