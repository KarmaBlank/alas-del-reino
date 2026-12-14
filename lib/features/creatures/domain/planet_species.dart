import 'dart:math' as math;

import 'creature_family.dart';
import 'planet_names.dart';

/// Dónde vive una especie: tierra, agua o aire (`fauna_por_planeta.md` §6).
enum Realm { land, water, air }

/// Qué papel tiene en el planeta.
enum NicheRole { mount, companion, fauna }

/// El nicho de una especie: bioma × reino × rol.
class Niche {
  const Niche(this.biome, this.realm, this.role);
  final Habitat biome;
  final Realm realm;
  final NicheRole role;
}

/// El gusto de la fauna de un planeta (§6): lo que tienen en común sus
/// especies, además del bioma. Es lo que hace que dos planetas no se
/// parezcan aunque compartan biomas. Sale solo de la semilla.
class PlanetFaunaStyle {
  PlanetFaunaStyle._({
    required this.hueShift,
    required this.saturation,
    required this.horns,
    required this.hornKind,
    required this.neck,
    required this.legs,
    required this.tail,
    required this.spine,
    required this.heft,
    required this.patterns,
    required this.ears,
    required this.whiskers,
    required this.mane,
    required this.biped,
    required this.markHue,
  });

  factory PlanetFaunaStyle.of(int planetSeed) {
    final r = math.Random(mixSeed(planetSeed, 0xfa0a));
    double around(double spread) => (r.nextDouble() * 2 - 1) * spread;
    final patterns = [
      SkinPattern.gradient,
      SkinPattern.stripes,
      SkinPattern.spots,
      SkinPattern.rings,
      SkinPattern.zigzagBands,
    ]..shuffle(r);
    final ears = [EarStyle.pointed, EarStyle.round, EarStyle.droopy]
      ..shuffle(r);
    return PlanetFaunaStyle._(
      hueShift: around(0.22),
      saturation: 0.8 + 0.9 * r.nextDouble(),
      horns: r.nextDouble(),
      hornKind: [
        HornStyle.curved,
        HornStyle.straight,
        HornStyle.antlers,
        HornStyle.nubs,
      ][r.nextInt(4)],
      neck: around(0.15),
      legs: around(0.14),
      tail: 0.55 + 0.9 * r.nextDouble(),
      spine: r.nextInt(3) - 1,
      heft: around(0.25),
      patterns: patterns.take(2).toList(),
      ears: ears.first,
      whiskers: r.nextDouble() < 0.4,
      mane: r.nextDouble() * 0.6,
      biped: r.nextDouble() * 0.25,
      markHue: around(0.5),
    );
  }

  /// Giro del tono de todas sus especies (vueltas) y su saturación.
  final double hueShift, saturation;

  /// Cuánto le gustan los cuernos (0–1) y de qué tipo.
  final double horns;
  final HornStyle hornKind;

  /// Sesgos del cuello, las patas y la masa, y × del largo de cola.
  final double neck, legs, heft, tail;

  /// Eslabones de más o de menos.
  final int spine;

  /// Sus dos dibujos de piel preferidos.
  final List<SkinPattern> patterns;

  /// Sus orejas típicas (fuera del frío y el desierto).
  final EarStyle ears;
  final bool whiskers;

  /// Probabilidad de crin y de que una especie de tierra sea bípeda.
  final double mane, biped;

  /// Tono de las marcas respecto de la base (vueltas).
  final double markHue;
}

/// El generador de especies por semilla (`fauna_por_planeta.md` §6). Una
/// especie sale de (semilla del planeta, ranura, nicho): el mismo
/// planeta da siempre la misma. Dart puro.
abstract final class PlanetSpecies {
  /// La región (cultura de nombres) de cada bioma.
  static int regionOf(Habitat h) => switch (h) {
    Habitat.frost || Habitat.peaks => 0,
    Habitat.dryland || Habitat.rocky => 1,
    Habitat.forest || Habitat.wetland => 2,
    Habitat.meadow => 3,
    Habitat.shallowSea || Habitat.bay => 4,
  };

  static SpeciesDef make(int planetSeed, int slot, Niche niche) {
    final style = PlanetFaunaStyle.of(planetSeed);
    final r = math.Random(mixSeed(planetSeed, 0x51e5 + slot * 104729));
    double u(double a, double b) => a + (b - a) * r.nextDouble();
    bool chance(double p) => r.nextDouble() < p;
    final b = niche.biome;
    final cold = b == Habitat.frost;
    final dry = b == Habitat.dryland;
    final wet = b == Habitat.wetland;
    final high = b == Habitat.peaks || b == Habitat.rocky;
    final mount = niche.role == NicheRole.mount;

    // ── El plan ──
    final plan = switch (niche.realm) {
      Realm.water =>
        mount
            ? (chance(0.5) ? BodyPlan.manta : BodyPlan.serpent)
            : (chance(0.55) ? BodyPlan.quadruped : BodyPlan.serpent),
      Realm.air => BodyPlan.quadruped,
      Realm.land =>
        !mount && chance(style.biped)
            ? BodyPlan.biped
            : (!mount && !cold && chance(0.08)
                  ? BodyPlan.serpent
                  : BodyPlan.quadruped),
    };
    final swimmer = niche.realm == Realm.water;

    // ── Masa y patas (las reglas del bioma, §6) ──
    final heft =
        (u(0, 1) +
                style.heft +
                (cold ? 0.35 : 0) +
                (dry ? -0.3 : 0) +
                (high ? 0.1 : 0) +
                (mount ? -0.15 : 0))
            .clamp(0.0, 1.0);
    final hoof =
        plan == BodyPlan.quadruped &&
        !swimmer &&
        chance(
          (b == Habitat.meadow || dry || high || cold ? 0.55 : 0.25) +
              (mount ? 0.15 : 0),
        );
    var legs =
        u(0.4, 0.95) +
        style.legs +
        (dry ? 0.2 : 0) +
        (wet ? 0.1 : 0) +
        (cold ? -0.1 : 0) -
        0.2 * heft;
    if (hoof) legs = math.max(legs, u(0.78, 1.0));
    if (swimmer) legs *= 0.55;
    legs = legs.clamp(0.25, 1.2);
    final neck =
        (u(0.08, 0.42) + style.neck + (hoof ? 0.12 : 0) + (wet ? 0.1 : 0))
            .clamp(0.05, 0.6);

    // ── Tamaño ──
    final size =
        switch (niche.role) {
          NicheRole.mount => u(1.1, 1.9),
          NicheRole.companion => u(0.3, 0.9),
          NicheRole.fauna => u(0.15, 1.1),
        } *
        (cold ? 1.12 : 1) *
        (plan == BodyPlan.serpent ? 1.4 : 1);

    // ── Cola, cabeza, orejas ──
    final tailLength =
        (u(0.15, 1.0) * style.tail * (cold ? 0.6 : 1) * (hoof ? 0.6 : 1)).clamp(
          0.08,
          1.4,
        );
    final tip = swimmer
        ? TailTip.fin
        : hoof && chance(0.6)
        ? TailTip.tuft
        : (b == Habitat.forest && chance(0.15)
              ? TailTip.lantern
              : TailTip.plain);
    final ears = swimmer
        ? EarStyle.none
        : cold
        ? EarStyle.round
        : dry
        ? EarStyle.pointed
        : (hoof && chance(0.5) ? EarStyle.droopy : style.ears);
    final earSize = dry
        ? u(1.6, 2.2)
        : cold
        ? u(0.6, 0.8)
        : u(0.8, 1.3);

    // ── Silueta ──
    final hornsP =
        style.horns * (high ? 1.5 : 1) * (hoof ? 1.6 : 0.5) * (mount ? 1.2 : 1);
    final horns = !swimmer && chance(hornsP)
        ? (hoof ? style.hornKind : HornStyle.nubs)
        : HornStyle.none;
    final mane = !swimmer && chance(style.mane * (mount ? 1.4 : 0.6))
        ? ManeStyle.mane
        : ManeStyle.none;
    final coat = cold && !swimmer && (heft > 0.55 || chance(0.4))
        ? CoatStyle.wool
        : CoatStyle.short;
    final wings = niche.realm == Realm.air;

    // ── Columna ──
    final spineCount = switch (plan) {
      BodyPlan.serpent => 10 + r.nextInt(4),
      BodyPlan.manta => 5,
      BodyPlan.biped => 3,
      _ => (5 + r.nextInt(3) + style.spine).clamp(4, 9),
    };
    final h = heft;
    final profile = switch (plan) {
      BodyPlan.serpent => [0.45, 0.6, 0.55, 0.3],
      BodyPlan.manta => [0.4, 1.0, 0.9, 0.3],
      BodyPlan.biped => [0.85, 0.55 + 0.2 * h, 0.5 + 0.2 * h, 0.3],
      _ => [0.42 + 0.3 * h, 0.7 + 0.35 * h, 0.64 + 0.3 * h, 0.3 + 0.2 * h],
    };

    // ── Color (§6): el bioma da el tono, el planeta lo gira ──
    final palette = _palette(r, b, style);
    final pattern = cold && chance(0.6)
        ? SkinPattern.gradient
        : (b == Habitat.forest && chance(0.5)
              ? SkinPattern.stripes
              : style.patterns[r.nextInt(2)]);

    // ── Nombre (§6) ──
    final region = regionOf(b);
    final name = Phonotactics.of(planetSeed, region).name(r);

    final def = SpeciesDef(
      number: slot,
      name: name,
      family: _family(b),
      plan: plan,
      elements: _elements(b, r),
      minSize: size * 0.88,
      maxSize: size * 1.12,
      spineCount: spineCount,
      spineProfile: profile,
      bodyLength: plan == BodyPlan.serpent ? u(1.8, 2.6) : u(0.85, 1.3),
      legLength: legs,
      legThickness: hoof ? 0.05 + 0.04 * h : 0.06 + 0.08 * h,
      tailCount: 1,
      tailSegments: plan == BodyPlan.serpent ? 4 : 3 + r.nextInt(6),
      tailLength: tailLength,
      tailStiffness: u(0.3, 0.8),
      tailTip: tip,
      neckLength: neck,
      snout: hoof ? u(0.35, 0.5) : u(0.15, 0.5),
      ears: ears,
      earSize: earSize,
      whiskers: style.whiskers && !hoof ? 2 + r.nextInt(2) : 0,
      finCount: swimmer ? 2 + r.nextInt(3) : 0,
      palette: palette,
      pattern: pattern,
      temperament: Temperament.values[r.nextInt(Temperament.values.length)],
      active: chance(0.25) ? ActiveTime.night : ActiveTime.day,
      group: mount || chance(0.4) ? GroupStyle.pack : GroupStyle.solitary,
      groupMin: mount ? 2 : 1,
      groupMax: mount ? 4 : 3,
      favorite: _food(b, r),
      mount: !mount
          ? MountKind.none
          : swimmer
          ? MountKind.water
          : MountKind.land,
      habitats: [b],
      horns: horns,
      mane: mane,
      wings: wings,
      foot: hoof ? FootStyle.hoof : FootStyle.paw,
      coat: coat,
    );
    return _withMyth(def, niche);
  }

  /// El descriptor que va debajo del nombre (§6): «montura de pradera,
  /// pelaje denso».
  static String describe(SpeciesDef s, Niche n) {
    final role = switch (n.role) {
      NicheRole.mount => 'montura',
      NicheRole.companion => 'compañera',
      NicheRole.fauna => 'fauna',
    };
    final where = switch (n.biome) {
      Habitat.forest => 'de bosque',
      Habitat.peaks => 'de cumbres',
      Habitat.shallowSea => 'de mar somero',
      Habitat.bay => 'de bahía',
      Habitat.meadow => 'de pradera',
      Habitat.dryland => 'de meseta seca',
      Habitat.frost => 'de tundra',
      Habitat.wetland => 'de pantano',
      Habitat.rocky => 'de roquedal',
    };
    final trait = s.coat == CoatStyle.wool
        ? 'pelaje denso'
        : s.wings
        ? 'alada, planea'
        : s.plan == BodyPlan.serpent
        ? 'cuerpo de serpiente'
        : s.plan == BodyPlan.manta
        ? 'nada con alas de aleta'
        : s.finCount > 0
        ? 'con aletas'
        : s.earSize > 1.5
        ? 'orejas grandes'
        : s.horns != HornStyle.none
        ? 'cornuda'
        : s.legLength > 0.95
        ? 'patas largas'
        : s.neckLength > 0.45
        ? 'cuello largo'
        : s.plan == BodyPlan.biped
        ? 'anda en dos patas'
        : 'pelo corto';
    return '$role $where, $trait';
  }

  static SpeciesDef _withMyth(SpeciesDef s, Niche n) => SpeciesDef(
    number: s.number,
    name: s.name,
    family: s.family,
    plan: s.plan,
    elements: s.elements,
    mythIdea: describe(s, n),
    minSize: s.minSize,
    maxSize: s.maxSize,
    spineCount: s.spineCount,
    spineProfile: s.spineProfile,
    bodyLength: s.bodyLength,
    legLength: s.legLength,
    legThickness: s.legThickness,
    tailCount: s.tailCount,
    tailSegments: s.tailSegments,
    tailLength: s.tailLength,
    tailStiffness: s.tailStiffness,
    tailTip: s.tailTip,
    neckLength: s.neckLength,
    snout: s.snout,
    ears: s.ears,
    earSize: s.earSize,
    whiskers: s.whiskers,
    finCount: s.finCount,
    palette: s.palette,
    pattern: s.pattern,
    temperament: s.temperament,
    active: s.active,
    group: s.group,
    groupMin: s.groupMin,
    groupMax: s.groupMax,
    favorite: s.favorite,
    mount: s.mount,
    habitats: s.habitats,
    horns: s.horns,
    mane: s.mane,
    wings: s.wings,
    foot: s.foot,
    coat: s.coat,
  );

  static CreatureFamilyId _family(Habitat h) => switch (h) {
    Habitat.frost => CreatureFamilyId.frost,
    Habitat.dryland => CreatureFamilyId.sun,
    Habitat.forest => CreatureFamilyId.jade,
    Habitat.meadow => CreatureFamilyId.moss,
    Habitat.peaks => CreatureFamilyId.andes,
    Habitat.wetland => CreatureFamilyId.river,
    Habitat.rocky => CreatureFamilyId.bronze,
    Habitat.shallowSea || Habitat.bay => CreatureFamilyId.reef,
  };

  static List<CreatureElement> _elements(Habitat h, math.Random r) {
    final pool = switch (h) {
      Habitat.frost => [CreatureElement.water, CreatureElement.stone],
      Habitat.dryland => [CreatureElement.fire, CreatureElement.earth],
      Habitat.forest => [CreatureElement.plant, CreatureElement.light],
      Habitat.meadow => [CreatureElement.wind, CreatureElement.plant],
      Habitat.peaks => [CreatureElement.wind, CreatureElement.stone],
      Habitat.wetland => [CreatureElement.water, CreatureElement.plant],
      Habitat.rocky => [CreatureElement.stone, CreatureElement.earth],
      Habitat.shallowSea ||
      Habitat.bay => [CreatureElement.water, CreatureElement.light],
    };
    return r.nextDouble() < 0.35 ? pool : [pool[r.nextInt(2)]];
  }

  static Food _food(Habitat h, math.Random r) => switch (h) {
    Habitat.shallowSea || Habitat.bay => Food.kelp,
    Habitat.wetland => r.nextBool() ? Food.fish : Food.kelp,
    Habitat.forest => r.nextBool() ? Food.mushrooms : Food.berries,
    Habitat.meadow || Habitat.dryland => Food.seeds,
    _ => r.nextBool() ? Food.berries : Food.fruit,
  };

  /// Tono (vueltas), saturación y valor del bioma.
  static (double, double, double) _biomeHsv(Habitat h) => switch (h) {
    Habitat.frost => (0.58, 0.14, 0.88),
    Habitat.dryland => (0.08, 0.55, 0.78),
    Habitat.forest => (0.24, 0.45, 0.48),
    Habitat.meadow => (0.1, 0.5, 0.62),
    Habitat.peaks => (0.05, 0.32, 0.58),
    Habitat.wetland => (0.17, 0.45, 0.45),
    Habitat.rocky => (0.62, 0.22, 0.52),
    Habitat.shallowSea || Habitat.bay => (0.52, 0.55, 0.58),
  };

  static CreaturePalette _palette(
    math.Random r,
    Habitat h,
    PlanetFaunaStyle st,
  ) {
    final (h0, s0, v0) = _biomeHsv(h);
    double j(double a) => (r.nextDouble() * 2 - 1) * a;
    final hue = (h0 + st.hueShift + j(0.05)) % 1.0;
    final sat = (s0 * st.saturation + j(0.08)).clamp(0.03, 0.85);
    final val = (v0 + j(0.12)).clamp(0.2, 0.95);
    final base = _hsv(hue, sat, val);
    final belly = _hsv(hue, sat * 0.4, math.min(1, val + 0.3));
    final marks = _hsv((hue + st.markHue * 0.3) % 1.0, sat * 1.1, val * 0.45);
    return CreaturePalette(
      base: base,
      belly: belly,
      marks: marks,
      eye: _hsv((hue + 0.5) % 1.0, 0.6, 0.25),
    );
  }

  static int _hsv(double h, double s, double v) {
    final i = (h * 6).floor() % 6;
    final f = h * 6 - (h * 6).floor();
    final p = v * (1 - s), q = v * (1 - f * s), t = v * (1 - (1 - f) * s);
    final (rr, gg, bb) = switch (i) {
      0 => (v, t, p),
      1 => (q, v, p),
      2 => (p, v, t),
      3 => (p, q, v),
      4 => (t, p, v),
      _ => (v, p, q),
    };
    int c(double x) => (x.clamp(0.0, 1.0) * 255).round();
    return (c(rr) << 16) | (c(gg) << 8) | c(bb);
  }

  /// Los nichos de la foto temprana (§6): uno por bioma y papel típico.
  static const sampler = [
    Niche(Habitat.meadow, Realm.land, NicheRole.mount),
    Niche(Habitat.frost, Realm.land, NicheRole.mount),
    Niche(Habitat.dryland, Realm.land, NicheRole.companion),
    Niche(Habitat.forest, Realm.land, NicheRole.fauna),
    Niche(Habitat.wetland, Realm.land, NicheRole.companion),
    Niche(Habitat.peaks, Realm.air, NicheRole.mount),
    Niche(Habitat.bay, Realm.water, NicheRole.mount),
  ];
}
