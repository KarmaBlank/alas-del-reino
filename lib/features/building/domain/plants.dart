import 'dart:math' as math;

/// Rareza de una planta (la de Ecos del Tiempo).
enum PlantRarity { common, rare, epic, legendary }

/// Una planta de maceta (`construccion.md` §10). Datos portados de
/// `farming_catalog.dart` de Ecos del Tiempo (solo lectura): nombre,
/// rareza y segundos de crecimiento. El color es el del fruto o la flor.
class PlantDef {
  const PlantDef(this.id, this.name, this.rarity, this.growSec, this.color);

  final String id;
  final String name;
  final PlantRarity rarity;
  final double growSec;

  /// 0xRRGGBB del fruto o la flor.
  final int color;

  /// El objeto semilla y el de la cosecha (`item_catalog.dart`).
  String get seed => 'semilla_$id';
  String get crop => id;
}

/// Las 12 plantas de la fase 9.
abstract final class Plants {
  static const List<PlantDef> all = [
    PlantDef('nabo_claro', 'Nabo del claro', PlantRarity.common, 150, 0xEDE3C4),
    PlantDef('trigo_dorado', 'Trigo dorado', PlantRarity.common, 200, 0xE3B84A),
    PlantDef('papa_piedra', 'Papa de piedra', PlantRarity.common, 240, 0xB48A55),
    PlantDef('calabaza_sendero', 'Calabaza del sendero', PlantRarity.common,
        300, 0xE8862E),
    PlantDef('helecho_dulce', 'Helecho dulce', PlantRarity.common, 260, 0x9BD46A),
    PlantDef('frutilla_rocio', 'Frutilla de rocío', PlantRarity.rare, 420,
        0xD93A4A),
    PlantDef('cebolla_cobre', 'Cebolla de cobre', PlantRarity.rare, 480,
        0xC0703A),
    PlantDef('arandano_sombra', 'Arándano de sombra', PlantRarity.rare, 520,
        0x4A5FB8),
    PlantDef('flor_cristal', 'Flor de cristal', PlantRarity.rare, 780, 0x9FE0F0),
    PlantDef('flor_runica', 'Flor rúnica', PlantRarity.epic, 840, 0x9A5AD8),
    PlantDef('seta_reloj', 'Seta del reloj', PlantRarity.epic, 960, 0xE0A040),
    PlantDef('rosa_reloj', 'Rosa del Reloj Quieto', PlantRarity.legendary, 1650,
        0xF08AB0),
  ];

  static final Map<String, PlantDef> _byId = {for (final p in all) p.id: p};
  static final Map<String, PlantDef> _bySeed = {for (final p in all) p.seed: p};

  static PlantDef? of(String id) => _byId[id];

  /// La planta de la semilla [item] (null si no es semilla).
  static PlantDef? ofSeed(String item) => _bySeed[item];

  /// Una planta «al azar» pero repetible: la misma [roll] da la misma.
  /// Las comunes salen más (pesos 6, 3, 1, 0 por rareza: las legendarias
  /// no se encuentran, solo se cosechan de semillas raras).
  static PlantDef pick(int roll) {
    const weights = [6, 3, 1, 0];
    var total = 0;
    for (final p in all) {
      total += weights[p.rarity.index];
    }
    var r = roll.abs() % total;
    for (final p in all) {
      r -= weights[p.rarity.index];
      if (r < 0) return p;
    }
    return all.first;
  }
}

/// Una maceta con su planta (`construccion.md` §10). El crecimiento sale
/// de la hora de plantar y de los ratos regados: sin estado que avance
/// cuadro a cuadro, así todas las PCs ven lo mismo.
class PotState {
  PotState({this.plant, this.plantedAt = 0, List<(double, double)>? watered})
      : watered = watered ?? [];

  /// Id de la planta (null: vacía).
  String? plant;
  double plantedAt;

  /// Ratos regados [desde, hasta), sin solaparse, en orden.
  final List<(double, double)> watered;

  static const wateredFor = 600.0, wateredBoost = 0.5;

  PlantDef? get def => plant == null ? null : Plants.of(plant!);

  /// 0..1 de crecida a la hora [now] (el reloj del mundo).
  double growth(double now) {
    final d = def;
    if (d == null) return 0;
    var t = now - plantedAt;
    for (final (a, b) in watered) {
      final lo = math.max(a, plantedAt), hi = math.min(b, now);
      if (hi > lo) t += (hi - lo) * wateredBoost;
    }
    return (t / d.growSec).clamp(0.0, 1.0);
  }

  /// Etapa: 0 brote, 1 hojas, 2 botón, 3 madura (-1 vacía).
  int stage(double now) {
    if (plant == null) return -1;
    final g = growth(now);
    if (g >= 1) return 3;
    return (g * 3).floor().clamp(0, 2);
  }

  bool ripe(double now) => stage(now) == 3;

  bool wateredAt(double now) => watered.any((w) => now >= w.$1 && now < w.$2);

  /// Riega desde [now] por [wateredFor] (junta con el rato que ya corre).
  void water(double now) {
    final end = now + wateredFor;
    if (watered.isNotEmpty && watered.last.$2 >= now) {
      final last = watered.removeLast();
      watered.add((last.$1, math.max(last.$2, end)));
    } else {
      watered.add((now, end));
    }
    // Lo viejo (antes de plantar) ya no sirve.
    watered.removeWhere((w) => w.$2 < plantedAt);
  }

  void plantNow(String id, double now) {
    plant = id;
    plantedAt = now;
    watered.clear();
  }

  void clear() {
    plant = null;
    watered.clear();
  }

  /// Lo que da al cosechar: 2 del fruto y 1–2 semillas (1 si es rara o
  /// más); [roll] lo decide de forma repetible.
  static Map<String, int> harvest(PlantDef p, int roll) {
    final seeds = p.rarity == PlantRarity.common ? 1 + (roll.abs() % 2) : 1;
    return {p.crop: 2, p.seed: seeds};
  }

  Map<String, Object?> toJson() => {
        'p': plant,
        't': plantedAt,
        'r': [for (final w in watered) [w.$1, w.$2]],
      };

  static PotState fromJson(Object? m) {
    if (m is! Map) return PotState();
    return PotState(
      plant: m['p'] as String?,
      plantedAt: (m['t'] as num?)?.toDouble() ?? 0,
      watered: [
        for (final w in (m['r'] as List?) ?? const [])
          if (w is List && w.length == 2)
            ((w[0] as num).toDouble(), (w[1] as num).toDouble()),
      ],
    );
  }
}

/// Mezcla repetible de enteros (para las tiradas de semillas y ayudas).
int mixRoll(int a, [int b = 0, int c = 0]) {
  var h = 0x2545F491 ^ a;
  for (final v in [b, c]) {
    h = (h ^ v) * 0x01000193 & 0x7fffffff;
    h ^= h >> 13;
  }
  h = (h * 0x5bd1e995) & 0x7fffffff;
  return h ^ (h >> 15);
}
