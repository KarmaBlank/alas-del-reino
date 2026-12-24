/// Fauna de caza (`pesca_y_cocina.md` §3.1). Datos puros.
library;

/// Dónde vive cada especie (§3.1). [edge]: el borde del bosque (§13.1).
enum AnimalHabitat { forest, meadow, beach, edge }

/// Las cuatro del final son de granja (`granja.md` §5): no salen como
/// caza (no están en [Animals.all]); las arma la granja.
enum AnimalKind {
  rabbit,
  deer,
  boar,
  pheasant,
  crab,
  aurochs,
  fox,
  hen,
  sheep,
  goat,
  pig,
}

/// Cuándo anda despierta una especie (§13.4).
enum AnimalActivity { day, night, always }

/// Una especie de fauna común: no se doma ni pelea, huye.
class AnimalDef {
  const AnimalDef({
    required this.kind,
    required this.name,
    required this.length,
    required this.habitats,
    required this.groupMin,
    required this.groupMax,
    required this.alert,
    required this.fleeSpeed,
    required this.walkSpeed,
    required this.hits,
    required this.loot,
    required this.colors,
    this.eggChance = 0,
    this.small = false,
    this.activity = AnimalActivity.always,
  });

  final AnimalKind kind;
  final String name;

  /// Largo del cuerpo (u), a la escala del viajero (0,2 u). Del largo
  /// salen el alto del rig, el paso, el alcance del golpe y la trampa.
  final double length;
  final Set<AnimalHabitat> habitats;
  final int groupMin, groupMax;

  /// Distancia de alerta (u); la mitad si el jugador va despacio.
  final double alert;
  final double fleeSpeed, walkSpeed;

  /// Golpes de hacha para cazarlo.
  final int hits;

  /// Botín seguro (objeto → cantidad).
  final Map<String, int> loot;

  /// Probabilidad de un huevo además del botín.
  final double eggChance;

  /// Colores (RGB hex): base, segundo y acento.
  final List<int> colors;

  /// Cabe en una trampa (§3.5).
  final bool small;

  /// De día, de noche o siempre (§13.4).
  final AnimalActivity activity;
}

abstract final class Animals {
  static const rabbit = AnimalDef(
    kind: AnimalKind.rabbit,
    name: 'Conejo',
    // Escala del viajero ×1,8 (`primera_persona.md` §2).
    length: 0.12,
    habitats: {AnimalHabitat.forest, AnimalHabitat.meadow, AnimalHabitat.edge},
    groupMin: 1,
    groupMax: 2,
    alert: 2.5,
    fleeSpeed: 2.8,
    walkSpeed: 0.5,
    hits: 1,
    loot: {'carne': 1, 'cuero': 1},
    colors: [0x9c8268, 0xe8dccb, 0x5a4636],
    small: true,
  );
  static const deer = AnimalDef(
    kind: AnimalKind.deer,
    name: 'Ciervo',
    // ~1,2 m a la cruz junto al viajero dibujado (0,486 u = 1,75 m,
    // `fauna_por_planeta.md` §8.2); antes 0,35 (1,0 m).
    length: 0.42,
    habitats: {AnimalHabitat.edge, AnimalHabitat.forest},
    groupMin: 2,
    groupMax: 4,
    alert: 4,
    fleeSpeed: 3.8,
    walkSpeed: 0.7,
    hits: 2,
    loot: {'carne': 3, 'cuero': 2, 'hueso': 2},
    colors: [0xa8703e, 0xe9d3b0, 0x4a3524],
    activity: AnimalActivity.day,
  );
  static const boar = AnimalDef(
    kind: AnimalKind.boar,
    name: 'Jabalí',
    // Escala del viajero ×1,8 (`primera_persona.md` §2).
    length: 0.36,
    habitats: {AnimalHabitat.forest},
    groupMin: 1,
    groupMax: 2,
    alert: 3,
    fleeSpeed: 2.8,
    walkSpeed: 0.55,
    hits: 3,
    loot: {'carne': 3, 'cuero': 1, 'hueso': 1},
    colors: [0x5b4636, 0x7a6352, 0xe9e2cf],
  );
  static const pheasant = AnimalDef(
    kind: AnimalKind.pheasant,
    name: 'Faisán',
    // Escala del viajero ×1,8 (`primera_persona.md` §2).
    length: 0.14,
    habitats: {AnimalHabitat.meadow, AnimalHabitat.edge},
    groupMin: 1,
    groupMax: 3,
    alert: 2.5,
    fleeSpeed: 1.8,
    walkSpeed: 0.45,
    hits: 1,
    loot: {'carne': 1, 'pluma': 3},
    eggChance: 0.5,
    colors: [0xb4552f, 0x2f6b55, 0xd9b23f],
    small: true,
    activity: AnimalActivity.day,
  );
  static const crab = AnimalDef(
    kind: AnimalKind.crab,
    name: 'Cangrejo',
    length: 0.045,
    habitats: {AnimalHabitat.beach},
    groupMin: 2,
    groupMax: 4,
    alert: 1.2,
    fleeSpeed: 0.5,
    walkSpeed: 0.25,
    hits: 1,
    loot: {'carne': 1, 'concha': 1},
    colors: [0xd0573a, 0xf0a070, 0x3a2a22],
    small: true,
  );

  /// Uro: el herbívoro grande de las praderas, en manada (§13.1).
  static const aurochs = AnimalDef(
    kind: AnimalKind.aurochs,
    name: 'Uro',
    // ~1,6 m a la cruz (`fauna_por_planeta.md` §8.2); antes 0,75 (2,2 m).
    length: 0.55,
    habitats: {AnimalHabitat.meadow},
    groupMin: 4,
    groupMax: 7,
    alert: 5,
    fleeSpeed: 3.0,
    walkSpeed: 0.45,
    hits: 4,
    loot: {'carne': 4, 'cuero': 3, 'hueso': 2},
    colors: [0x6b4a33, 0xcdb59a, 0xe6dcc4],
    activity: AnimalActivity.day,
  );

  /// Zorro: de noche, en el bosque y su borde (§13.1).
  static const fox = AnimalDef(
    kind: AnimalKind.fox,
    name: 'Zorro',
    // Escala del viajero ×1,8 (`primera_persona.md` §2).
    length: 0.2,
    habitats: {AnimalHabitat.forest, AnimalHabitat.edge},
    groupMin: 1,
    groupMax: 1,
    alert: 3,
    fleeSpeed: 3.2,
    walkSpeed: 0.6,
    hits: 2,
    loot: {'carne': 1, 'cuero': 2},
    colors: [0xc8642a, 0xf2e8d8, 0x2e2420],
    activity: AnimalActivity.night,
  );

  static const all = [rabbit, deer, boar, pheasant, crab, aurochs, fox];

  // ── Granja (`granja.md` §5.1): mansos, de día, mueren de un golpe ──

  static const hen = AnimalDef(
    kind: AnimalKind.hen,
    name: 'Gallina de monte',
    length: 0.13,
    habitats: {AnimalHabitat.meadow, AnimalHabitat.edge},
    groupMin: 2,
    groupMax: 4,
    alert: 1.6,
    fleeSpeed: 1.4,
    walkSpeed: 0.4,
    hits: 1,
    loot: {'carne': 1, 'pluma': 2},
    colors: [0xf2ece0, 0xd9a441, 0xd8382f],
    small: true,
    activity: AnimalActivity.day,
  );
  static const sheep = AnimalDef(
    kind: AnimalKind.sheep,
    name: 'Oveja de pradera',
    // ~0,8 m a la cruz (`fauna_por_planeta.md` §8.2); antes 0,34 (1 m).
    length: 0.28,
    habitats: {AnimalHabitat.meadow},
    groupMin: 2,
    groupMax: 4,
    alert: 2,
    fleeSpeed: 1.9,
    walkSpeed: 0.45,
    hits: 1,
    loot: {'carne': 2, 'lana': 2},
    colors: [0xefe8d6, 0x3b3330, 0xd9c2b0],
    activity: AnimalActivity.day,
  );
  static const goat = AnimalDef(
    kind: AnimalKind.goat,
    name: 'Cabra de risco',
    length: 0.3,
    habitats: {AnimalHabitat.edge, AnimalHabitat.forest},
    groupMin: 1,
    groupMax: 3,
    alert: 2.4,
    fleeSpeed: 2.2,
    walkSpeed: 0.55,
    hits: 1,
    loot: {'carne': 2, 'cuero': 1},
    colors: [0xd8cbb2, 0x7c6a58, 0x4a3f36],
    activity: AnimalActivity.day,
  );
  static const pig = AnimalDef(
    kind: AnimalKind.pig,
    name: 'Cerdo trufero',
    // ~0,85 m a la cruz (`fauna_por_planeta.md` §8.2); antes 0,32 (0,66 m).
    length: 0.41,
    habitats: {AnimalHabitat.forest, AnimalHabitat.edge},
    groupMin: 1,
    groupMax: 3,
    alert: 2,
    fleeSpeed: 1.7,
    walkSpeed: 0.45,
    hits: 1,
    loot: {'carne': 3, 'cuero': 1},
    colors: [0xc98a76, 0x6e4a3a, 0xe8a898],
    activity: AnimalActivity.day,
  );

  /// Los de granja, en el orden de su [AnimalKind].
  static const farm = [hen, sheep, goat, pig];

  /// Va en manada: al huir uno, huyen los de su grupo (§13.3).
  static bool herds(AnimalDef a) =>
      a.kind == AnimalKind.aurochs || a.kind == AnimalKind.deer;

  static AnimalDef of(AnimalKind k) =>
      k.index < all.length ? all[k.index] : farm[k.index - all.length];

  /// Las que viven en [h].
  static List<AnimalDef> livingIn(AnimalHabitat h) =>
      [for (final a in all) if (a.habitats.contains(h)) a];

  /// El botín de un animal cazado: lo seguro más un huevo con
  /// [AnimalDef.eggChance] ([roll] en [0, 1)).
  static Map<String, int> lootOf(AnimalDef a, double roll) => {
        ...a.loot,
        if (roll < a.eggChance) 'huevo': 1,
      };

  /// Hábitat por la altura del suelo sobre el mar (u) y un número de la
  /// celda en [0, 1) que elige pradera (< 0,30), borde del bosque
  /// (0,30–0,45) o bosque (§13.1). Null: ahí no hay fauna (agua o picos).
  static AnimalHabitat? habitatAt(double heightAboveSea, double cellRoll) {
    if (heightAboveSea <= 0) return null;
    if (heightAboveSea <= 1.5) return AnimalHabitat.beach;
    if (heightAboveSea > 140) return null;
    if (cellRoll < 0.30) return AnimalHabitat.meadow;
    return cellRoll < 0.45 ? AnimalHabitat.edge : AnimalHabitat.forest;
  }

  /// Despierta con la noche en [night] (0 día, 1 noche) y el umbral propio
  /// del individuo [threshold] (0,35–0,65, §13.4).
  static bool awake(AnimalDef a, double night, double threshold) =>
      switch (a.activity) {
        AnimalActivity.always => true,
        AnimalActivity.day => night < threshold,
        AnimalActivity.night => night >= threshold,
      };
}
