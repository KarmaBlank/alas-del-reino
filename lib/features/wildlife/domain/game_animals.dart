/// Fauna de caza (`pesca_y_cocina.md` §3.1). Datos puros.
library;

/// Dónde vive cada especie (§3.1).
enum AnimalHabitat { forest, meadow, beach }

enum AnimalKind { rabbit, deer, boar, pheasant, crab }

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
  });

  final AnimalKind kind;
  final String name;

  /// Largo del cuerpo (u), a la escala del viajero (0,2 u).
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
}

abstract final class Animals {
  static const rabbit = AnimalDef(
    kind: AnimalKind.rabbit,
    name: 'Conejo',
    length: 0.06,
    habitats: {AnimalHabitat.forest, AnimalHabitat.meadow},
    groupMin: 1,
    groupMax: 2,
    alert: 2.5,
    fleeSpeed: 5,
    walkSpeed: 0.5,
    hits: 1,
    loot: {'carne': 1, 'cuero': 1},
    colors: [0x9c8268, 0xe8dccb, 0x5a4636],
    small: true,
  );
  static const deer = AnimalDef(
    kind: AnimalKind.deer,
    name: 'Ciervo',
    length: 0.26,
    habitats: {AnimalHabitat.forest},
    groupMin: 2,
    groupMax: 3,
    alert: 4,
    fleeSpeed: 6,
    walkSpeed: 0.7,
    hits: 2,
    loot: {'carne': 3, 'cuero': 2, 'hueso': 2},
    colors: [0xa8703e, 0xe9d3b0, 0x4a3524],
  );
  static const boar = AnimalDef(
    kind: AnimalKind.boar,
    name: 'Jabalí',
    length: 0.18,
    habitats: {AnimalHabitat.forest},
    groupMin: 1,
    groupMax: 2,
    alert: 3,
    fleeSpeed: 4.5,
    walkSpeed: 0.55,
    hits: 3,
    loot: {'carne': 3, 'cuero': 1, 'hueso': 1},
    colors: [0x5b4636, 0x7a6352, 0xe9e2cf],
  );
  static const pheasant = AnimalDef(
    kind: AnimalKind.pheasant,
    name: 'Faisán',
    length: 0.07,
    habitats: {AnimalHabitat.meadow},
    groupMin: 1,
    groupMax: 3,
    alert: 2.5,
    fleeSpeed: 4,
    walkSpeed: 0.45,
    hits: 1,
    loot: {'carne': 1, 'pluma': 3},
    eggChance: 0.5,
    colors: [0xb4552f, 0x2f6b55, 0xd9b23f],
    small: true,
  );
  static const crab = AnimalDef(
    kind: AnimalKind.crab,
    name: 'Cangrejo',
    length: 0.04,
    habitats: {AnimalHabitat.beach},
    groupMin: 2,
    groupMax: 4,
    alert: 1.2,
    fleeSpeed: 1.2,
    walkSpeed: 0.25,
    hits: 1,
    loot: {'carne': 1, 'concha': 1},
    colors: [0xd0573a, 0xf0a070, 0x3a2a22],
    small: true,
  );

  static const all = [rabbit, deer, boar, pheasant, crab];

  static AnimalDef of(AnimalKind k) => all[k.index];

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
  /// celda en [0, 1) que elige bosque o pradera. Null: ahí no hay fauna
  /// (agua o picos).
  static AnimalHabitat? habitatAt(double heightAboveSea, double cellRoll) {
    if (heightAboveSea <= 0) return null;
    if (heightAboveSea <= 1.5) return AnimalHabitat.beach;
    if (heightAboveSea > 140) return null;
    return cellRoll < 0.35 ? AnimalHabitat.meadow : AnimalHabitat.forest;
  }
}
