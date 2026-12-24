import 'dart:math' as math;

import '../../villages/domain/legendaries.dart';
import 'creature_family.dart';
import 'planet_flight.dart';
import 'planet_names.dart';
import 'planet_species.dart';

/// Cómo arma su Códice un planeta (`fauna_por_planeta.md` §6).
enum CodexMode {
  /// El Códice fijo de siempre: las partidas que ya existían.
  classic,

  /// Las 151 ranuras generadas por la semilla: los planetas nuevos.
  planet,
}

/// Una sección del libro del Códice: su título y sus especies.
class CodexSection {
  const CodexSection(this.title, this.species);
  final String title;
  final List<SpeciesDef> species;
}

/// El Códice de un planeta: sus 143 especies (#001–#143) y sus 8
/// legendarios (#144–#151). Dart puro y determinista: la misma semilla da
/// el mismo Códice en cualquier máquina (el coop solo comparte la semilla
/// y el modo).
class PlanetCodex {
  PlanetCodex._(this.seed, this.mode, this.species, this.legends);

  final int seed;
  final CodexMode mode;
  final List<SpeciesDef> species;
  final List<Legend> legends;

  bool get isClassic => mode == CodexMode.classic;

  /// Ranuras de especies comunes y de legendarios.
  static const commonSlots = 143, legendSlots = 8;

  static final PlanetCodex classic = PlanetCodex._(
    0,
    CodexMode.classic,
    classicSpecies,
    classicLegends,
  );

  /// El del planeta cargado. Por defecto, el clásico (y en las pruebas).
  static PlanetCodex get active => _active;
  static PlanetCodex _active = classic;

  /// Cuántas veces cambió (los cachés de las tablas lo miran).
  static int get generation => _generation;
  static int _generation = 0;

  /// Pone el Códice de [seed] en [mode]. Llamar al cargar el planeta,
  /// antes de que nada mire las especies.
  static void use(int seed, CodexMode mode) {
    final next = mode == CodexMode.classic ? classic : generate(seed);
    if (identical(next, _active)) return;
    _active = next;
    _generation++;
  }

  static final Map<int, PlanetCodex> _cache = {};

  /// El Códice generado de [seed] (con caché).
  static PlanetCodex generate(int seed) => _cache[seed] ??= _build(seed);

  /// Biomas y cuántas ranuras tiene cada uno (143 en total), en el orden
  /// del Códice. Se reparten en montura, compañera y fauna.
  static const _plan = <(Habitat, int)>[
    (Habitat.meadow, 20),
    (Habitat.forest, 20),
    (Habitat.dryland, 18),
    (Habitat.frost, 18),
    (Habitat.wetland, 16),
    (Habitat.rocky, 16),
    (Habitat.peaks, 17),
    (Habitat.bay, 18),
  ];

  /// Los nichos de las 143 ranuras de [seed].
  static List<Niche> niches(int seed) {
    final out = <Niche>[];
    for (final (b, n) in _plan) {
      final r = math.Random(mixSeed(seed, 0xc0de + b.index));
      for (var i = 0; i < n; i++) {
        final t = i / n;
        // ~20 % monturas, ~30 % compañeras, el resto fauna.
        final role = t < 0.2
            ? NicheRole.mount
            : t < 0.5
            ? NicheRole.companion
            : NicheRole.fauna;
        final realm = switch (b) {
          Habitat.bay || Habitat.shallowSea => Realm.water,
          // Las cumbres: la mitad vuela.
          Habitat.peaks => i.isEven ? Realm.air : Realm.land,
          // Algunas aladas en el bosque y la pradera, nadadoras en el
          // pantano.
          Habitat.forest ||
          Habitat.meadow => r.nextDouble() < 0.12 ? Realm.air : Realm.land,
          Habitat.wetland => r.nextDouble() < 0.2 ? Realm.water : Realm.land,
          _ => Realm.land,
        };
        final biome = b == Habitat.bay && i.isOdd ? Habitat.shallowSea : b;
        out.add(Niche(biome, realm, role));
      }
    }
    return out;
  }

  static PlanetCodex _build(int seed) {
    final ns = niches(seed);
    final (raw, legends) = unassigned(seed);
    return PlanetCodex._(
      seed,
      CodexMode.planet,
      List.unmodifiable(PlanetFlight.assign(ns, raw)),
      List.unmodifiable(PlanetFlight.assignLegends(legends)),
    );
  }

  /// Las especies y legendarias de [seed] antes de darles el aire
  /// (`criaturas.md` §20.6): la prueba de que el aire no cambia nombres,
  /// colores ni tamaños las compara con las del Códice.
  static (List<SpeciesDef>, List<Legend>) unassigned(int seed) {
    final ns = niches(seed);
    return (
      [
        for (var i = 0; i < ns.length; i++)
          PlanetSpecies.make(seed, i + 1, ns[i]),
      ],
      _legends(seed),
    );
  }

  /// Las secciones del libro del Códice (§6.2), sin ninguna vacía:
  /// - en modo clásico, las familias de siempre («Zorros… · Japón»);
  /// - en un planeta generado, rol × bioma («Se monta · Pradera»): si se
  ///   monta, si no se monta o si es fauna, y después dónde vive.
  List<CodexSection> sections() {
    if (isClassic) {
      return [
        for (final f in CreatureFamilyId.values)
          if (species.any((s) => s.family == f))
            CodexSection('${f.label} · ${f.culture}', [
              for (final s in species)
                if (s.family == f) s,
            ]),
      ];
    }
    // Primero si se monta (`loop_criaturas.md` §5.1), luego el bioma.
    final ns = niches(seed);
    final out = <CodexSection>[];
    for (final role in NicheRole.values) {
      for (final (b, _) in _plan) {
        final list = [
          for (var i = 0; i < species.length && i < ns.length; i++)
            if (_sameBiome(ns[i].biome, b) && ns[i].role == role) species[i],
        ];
        if (list.isEmpty) continue;
        out.add(CodexSection('${roleTitle(role)} · ${biomeTitle(b)}', list));
      }
    }
    return out;
  }

  static bool _sameBiome(Habitat a, Habitat b) =>
      a == b || (b == Habitat.bay && a == Habitat.shallowSea);

  static String biomeTitle(Habitat h) => switch (h) {
    Habitat.meadow => 'Pradera',
    Habitat.forest => 'Bosque',
    Habitat.dryland => 'Meseta seca',
    Habitat.frost => 'Tundra',
    Habitat.wetland => 'Pantano',
    Habitat.rocky => 'Roquedal',
    Habitat.peaks => 'Cumbres',
    Habitat.bay || Habitat.shallowSea => 'Bahía y mar',
  };

  static String roleTitle(NicheRole r) => switch (r) {
    NicheRole.mount => 'Se monta',
    NicheRole.companion => 'No se monta',
    NicheRole.fauna => 'Fauna',
  };

  /// Los 8 legendarios (§6): reglas más estrictas que las comunes.
  /// - Tamaño de 2,6 a 3,2 (las monturas comunes llegan a 2,1).
  /// - Un aura: brillo propio en las marcas.
  /// - La condición de aparición de cada ranura es la del modo clásico
  ///   (la luna, la melodía, la noche nublada…), así las aldeas y los
  ///   sabios funcionan igual.
  static List<Legend> _legends(int seed) {
    const biomes = [
      Habitat.forest,
      Habitat.peaks,
      Habitat.frost,
      Habitat.dryland,
      Habitat.meadow,
      Habitat.bay,
      Habitat.wetland,
      Habitat.rocky,
    ];
    final out = <Legend>[];
    for (var i = 0; i < legendSlots; i++) {
      final number = commonSlots + 1 + i;
      final b = biomes[i];
      final realm = b == Habitat.bay
          ? Realm.water
          : (b == Habitat.peaks ? Realm.air : Realm.land);
      final base = PlanetSpecies.make(
        seed,
        number,
        Niche(b, realm, NicheRole.mount),
      );
      final r = math.Random(mixSeed(seed, 0x1e6e + i));
      final size = 2.6 + 0.6 * r.nextDouble();
      final p = base.palette;
      final glow = _auras[r.nextInt(_auras.length)];
      final classicOne = classicLegends[i];
      final species = PlanetSpecies.copy(
        base,
        number: number,
        mythIdea: 'legendario ${base.mythIdea.split(',').first}'.replaceFirst(
          'legendario montura',
          'legendario',
        ),
        minSize: size * 0.97,
        maxSize: size,
        palette: CreaturePalette(
          base: p.base,
          belly: p.belly,
          marks: p.marks,
          eye: p.eye,
          glow: glow,
        ),
        temperament: classicOne.species.temperament,
        active: classicOne.species.active,
        group: GroupStyle.solitary,
      );
      out.add(
        Legend(
          species,
          classicOne.condition,
          bondedNeeded: classicOne.bondedNeeded,
        ),
      );
    }
    return out;
  }

  /// Auras suaves (oro, jade, cielo, rosa), nunca neón.
  static const _auras = [0xffe6a0, 0x9affc0, 0xa0d8ff, 0xffb8d0];
}
