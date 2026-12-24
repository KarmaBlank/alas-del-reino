import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../creatures/domain/creature_family.dart';
import '../../creatures/domain/creature_genome.dart';
import '../../creatures/domain/body/creature_body.dart';
import 'game_animals.dart';

/// El perfil de fauna (`fauna_por_planeta.md` §6, F3a): cada animal de
/// caza o de granja se arma con el mismo generador de cuerpos que las
/// criaturas del Códice (`CreatureBody` + `CreatureMesh`), con sus propios
/// parámetros de plan, largo, cuello, patas, cola, cabeza y cobertura. Su
/// tamaño sale de la altura a la cruz real, junto al viajero.
///
/// No entran al Códice: su número va desde [firstNumber]. Por ahora son
/// fijos; F3b los genera por semilla con estos mismos parámetros.
abstract final class FaunaSpecies {
  /// Números fuera del Códice (1–151).
  static const firstNumber = 900;

  /// La semilla del cuerpo y de la malla: una malla por especie (el
  /// cuerpo tiene que ser el mismo genoma que la malla).
  static const meshSeed = 1;

  /// La especie del cuerpo de [kind], o null si ese animal sigue con el
  /// dibujo simple (cangrejo).
  static SpeciesDef? of(AnimalKind kind) => _cache[kind] ??= _make(kind);

  static final Map<AnimalKind, SpeciesDef?> _cache = {};

  /// La oveja esquilada: el mismo cuerpo (tamaño y esqueleto) sin el
  /// volumen de lana. Para los demás, la de siempre.
  static SpeciesDef? shornOf(AnimalKind kind) {
    final s = of(kind);
    if (s == null || s.coat != CoatStyle.wool) return s;
    return _shorn[kind] ??= _shape(kind, size: s.minSize, shorn: true);
  }

  static final Map<AnimalKind, SpeciesDef?> _shorn = {};

  /// Altura a la cruz (u) de cada animal: el viajero mide 0,486 u (1,75 m).
  static double withers(AnimalKind kind) => switch (kind) {
    AnimalKind.deer => 0.33,
    AnimalKind.aurochs => 0.44,
    AnimalKind.sheep => 0.21,
    AnimalKind.goat => 0.2,
    AnimalKind.pig => 0.22,
    AnimalKind.boar => 0.25,
    // Aves: el lomo (gallina ~30 cm, faisán ~25 cm).
    AnimalKind.hen => 0.085,
    AnimalKind.pheasant => 0.075,
    // Zorro ~36 cm; conejo ~21 cm.
    AnimalKind.fox => 0.1,
    AnimalKind.rabbit => 0.058,
    _ => 0,
  };

  static SpeciesDef? _make(AnimalKind kind) {
    final base = _shape(kind);
    if (base == null) return null;
    // La cruz crece lineal con el tamaño: se mide a tamaño 1 y se escala.
    final probe = CreatureGenome(base, 1);
    var chest = 0.0;
    for (final r in probe.spineRadii()) {
      chest = math.max(chest, r);
    }
    final stand = base.foot == FootStyle.paw ? 0.85 : CreatureBody.hoofStand;
    final at1 = probe.legLength * stand + chest;
    final size = withers(kind) / at1;
    final first = _shape(kind, size: size);
    if (first == null || first.foot != FootStyle.talon) return first;
    // Ave: el pecho sube con el cuello y la cadera queda al centro; la
    // estimación no alcanza. Se mide el cuerpo asentado y se corrige.
    final b = CreatureBody(
      CreatureGenome(first, meshSeed),
      position: Vector3.zero(),
    );
    for (var i = 0; i < 60; i++) {
      b.step(1 / 60);
    }
    final at = b.legAnchors.first.round();
    final top = b.spine.point(at).y + b.spine.radii[at];
    if (top <= 0) return first;
    return _shape(kind, size: size * withers(kind) / top);
  }

  static SpeciesDef? _shape(
    AnimalKind kind, {
    double size = 1,
    bool shorn = false,
  }) {
    final i = kind.index;
    SpeciesDef hoof(
      String name, {
      required List<double> profile,
      required double legs,
      required double neck,
      required double snout,
      required (int, int, int) colors,
      double thickness = 0.1,
      double tail = 0.3,
      TailTip tip = TailTip.plain,
      EarStyle ears = EarStyle.pointed,
      HornStyle horns = HornStyle.none,
      double bodyLength = 1.0,
      CoatStyle coat = CoatStyle.short,
      SnoutTip snoutTip = SnoutTip.plain,
      bool tusks = false,
      double? hump,
      ManeStyle mane = ManeStyle.none,
      bool bird = false,
      bool comb = false,
      FootStyle? foot,
      bool bounds = false,
      double earSize = 1,
    }) => SpeciesDef(
      number: firstNumber + i,
      name: name,
      family: CreatureFamilyId.moss,
      plan: bird ? BodyPlan.biped : BodyPlan.quadruped,
      elements: const [CreatureElement.earth],
      minSize: size,
      maxSize: size,
      spineProfile: profile,
      bodyLength: bodyLength,
      legLength: legs,
      legThickness: thickness,
      tailSegments: 4,
      tailLength: tail,
      tailStiffness: 0.6,
      tailTip: tip,
      neckLength: neck,
      snout: snout,
      ears: ears,
      horns: horns,
      foot: foot ?? (bird ? FootStyle.talon : FootStyle.hoof),
      bounds: bounds,
      earSize: earSize,
      comb: comb,
      coat: coat,
      snoutTip: snoutTip,
      tusks: tusks,
      hump: hump,
      mane: mane,
      palette: CreaturePalette(
        base: colors.$1,
        belly: colors.$2,
        marks: colors.$3,
        eye: 0x1a1410,
      ),
    );

    return switch (kind) {
      AnimalKind.deer => hoof(
        'Ciervo',
        profile: const [0.4, 0.72, 0.68, 0.3],
        legs: 0.95,
        neck: 0.45,
        snout: 0.4,
        horns: HornStyle.antlers,
        tail: 0.2,
        colors: (0xa8703e, 0xe9d3b0, 0x4a3524),
      ),
      AnimalKind.aurochs => hoof(
        'Uro',
        profile: const [0.7, 1.0, 0.9, 0.45],
        legs: 0.6,
        neck: 0.2,
        snout: 0.35,
        thickness: 0.13,
        tail: 0.6,
        tip: TailTip.tuft,
        ears: EarStyle.droopy,
        horns: HornStyle.curved,
        colors: (0x6b4a33, 0xcdb59a, 0x3a2a1e),
      ),
      AnimalKind.sheep => hoof(
        'Oveja',
        // Lana: cuerpo hondo y redondo sobre patas cortas (pesadez 0,7).
        profile: const [0.45, 1.0, 1.0, 0.5],
        legs: 0.55,
        neck: 0.18,
        snout: 0.3,
        tail: 0.15,
        ears: EarStyle.droopy,
        coat: shorn ? CoatStyle.short : CoatStyle.wool,
        hump: 0,
        colors: (0xefe8d6, 0xf6f1e4, 0x3b3330),
      ),
      AnimalKind.goat => hoof(
        'Cabra',
        profile: const [0.4, 0.75, 0.7, 0.35],
        legs: 0.75,
        neck: 0.32,
        snout: 0.35,
        tail: 0.15,
        horns: HornStyle.straight,
        colors: (0xd8cbb2, 0xeee4d0, 0x4a3f36),
      ),
      AnimalKind.pig => hoof(
        'Cerdo',
        // Barril: torso corto, grueso y redondo; patas muy cortas; la
        // cabeza sale del torso, con disco y orejas caídas adelante.
        profile: const [0.5, 1.0, 1.0, 0.75],
        bodyLength: 0.8,
        legs: 0.3,
        neck: 0.05,
        snout: 0.25,
        thickness: 0.12,
        tail: 0.2,
        ears: EarStyle.flop,
        snoutTip: SnoutTip.disc,
        hump: 0,
        colors: (0xc98a76, 0xe8a898, 0x6e4a3a),
      ),
      AnimalKind.boar => hoof(
        'Jabalí',
        // Como el cerdo, con cruz alta (giba), lomo oscuro y colmillos.
        profile: const [0.55, 1.0, 0.85, 0.6],
        bodyLength: 0.85,
        legs: 0.38,
        neck: 0.05,
        snout: 0.4,
        thickness: 0.12,
        tail: 0.2,
        ears: EarStyle.round,
        snoutTip: SnoutTip.disc,
        tusks: true,
        hump: 0.8,
        colors: (0x5b4636, 0x7a6352, 0x2e241c),
      ),
      // Aves de corral (paso (d)): bípedas, pico, alas plegadas y cola de
      // abanico; el cuerpo se inclina hacia adelante y el cuello sube.
      AnimalKind.hen => hoof(
        'Gallina',
        bird: true,
        comb: true,
        profile: const [0.36, 0.9, 0.85, 0.5],
        bodyLength: 1.25,
        legs: 0.9,
        neck: 0.35,
        snout: 0,
        thickness: 0.06,
        tail: 0.55,
        tip: TailTip.fan,
        ears: EarStyle.none,
        colors: (0xf2ece0, 0xfaf6ee, 0xc9893a),
      ),
      AnimalKind.pheasant => hoof(
        'Faisán',
        bird: true,
        profile: const [0.34, 0.85, 0.75, 0.4],
        bodyLength: 1.3,
        legs: 0.85,
        neck: 0.38,
        snout: 0,
        thickness: 0.05,
        tail: 2.0,
        tip: TailTip.fan,
        ears: EarStyle.none,
        colors: (0xb4552f, 0xd9a070, 0x2f6b55),
      ),
      // De almohadilla (§8.3): el mismo cuerpo que las criaturas.
      AnimalKind.fox => hoof(
        'Zorro',
        foot: FootStyle.paw,
        profile: const [0.4, 0.6, 0.55, 0.42],
        bodyLength: 1.1,
        legs: 0.62,
        neck: 0.22,
        snout: 0.5,
        thickness: 0.08,
        tail: 0.95,
        colors: (0xc8642a, 0xf2e8d8, 0x2e2420),
      ),
      AnimalKind.rabbit => hoof(
        'Conejo',
        foot: FootStyle.paw,
        bounds: true,
        profile: const [0.5, 0.75, 0.95, 0.6],
        bodyLength: 0.85,
        legs: 0.5,
        neck: 0.08,
        snout: 0.15,
        thickness: 0.1,
        tail: 0.12,
        earSize: 1.8,
        colors: (0x9c8268, 0xe8dccb, 0x5a4636),
      ),
      _ => null,
    };
  }
}
