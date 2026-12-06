/// Peces (`pesca_y_cocina.md` §4.3). Datos puros.
library;

/// Rareza de un pez.
enum FishRarity {
  common('común', 70),
  rare('raro', 22),
  epic('épico', 7),
  legendary('legendario', 1);

  const FishRarity(this.label, this.weight);
  final String label;

  /// Peso al tirar la rareza (como Ecos).
  final double weight;
}

/// Qué agua hay bajo la boya o el nadador (§4.3).
enum FishWater { fresh, bay, sea, deep }

/// Una especie de pez.
class FishDef {
  const FishDef(this.id, this.name, this.water, this.rarity,
      {required this.minCm,
      required this.maxCm,
      required this.color,
      this.nightOnly = false});

  final String id;
  final String name;
  final FishWater water;
  final FishRarity rarity;
  final int minCm, maxCm;

  /// Color del lomo (RGB hex), para el cuerpo bajo el agua.
  final int color;

  /// Solo pica de noche.
  final bool nightOnly;

  /// El objeto del inventario.
  String get itemId => 'pez_$id';
}

/// Un pez sacado: su especie y su tamaño.
class FishCatch {
  const FishCatch(this.def, this.sizeCm);
  final FishDef def;
  final int sizeCm;
}

abstract final class FishCatalog {
  static const all = <FishDef>[
    FishDef('trucha', 'Trucha', FishWater.fresh, FishRarity.common,
        minCm: 20, maxCm: 45, color: 0x7d8f6a),
    FishDef('carpa_dorada', 'Carpa dorada', FishWater.fresh, FishRarity.rare,
        minCm: 30, maxCm: 70, color: 0xd9a03a),
    FishDef('pez_luna', 'Pez luna de río', FishWater.fresh, FishRarity.epic,
        minCm: 15, maxCm: 30, color: 0xb9c7e8, nightOnly: true),
    FishDef('sardina', 'Sardina', FishWater.bay, FishRarity.common,
        minCm: 12, maxCm: 22, color: 0x8fa7b8),
    FishDef('lenguado', 'Lenguado', FishWater.bay, FishRarity.rare,
        minCm: 25, maxCm: 50, color: 0xa08a68),
    FishDef('caballa', 'Caballa', FishWater.sea, FishRarity.common,
        minCm: 25, maxCm: 45, color: 0x4f7f8f),
    FishDef('atun', 'Atún real', FishWater.sea, FishRarity.rare,
        minCm: 80, maxCm: 200, color: 0x34506e),
    FishDef('farol', 'Pez farol', FishWater.deep, FishRarity.epic,
        minCm: 30, maxCm: 60, color: 0x6a4f8f, nightOnly: true),
    FishDef('dragon', 'Pez dragón', FishWater.deep, FishRarity.legendary,
        minCm: 120, maxCm: 260, color: 0xb8473a),
  ];

  static FishDef? byItem(String itemId) {
    for (final f in all) {
      if (f.itemId == itemId) return f;
    }
    return null;
  }

  static bool isFish(String itemId) => itemId.startsWith('pez_');

  /// El agua según la superficie y el fondo, medidos sobre el mar (u):
  /// río y lago si la superficie está > 1 u sobre el mar; si no, por la
  /// hondura (§4.3).
  static FishWater waterOf({
    required double surfaceAboveSea,
    required double depth,
  }) {
    if (surfaceAboveSea > 1) return FishWater.fresh;
    if (depth <= 6) return FishWater.bay;
    if (depth <= 25) return FishWater.sea;
    return FishWater.deep;
  }

  /// Los que pican en [water] a esta hora.
  static List<FishDef> biting(FishWater water, {required bool night}) => [
        for (final f in all)
          if (f.water == water && (!f.nightOnly || night)) f,
      ];

  /// Tira un pez en [water]. [power] (0–1) es la carga del lance: al
  /// máximo suma 30 % a los no comunes. Si no hay de la rareza que salió,
  /// baja a la siguiente que haya. [r1] y [r2] son dos números al azar
  /// en [0, 1).
  static FishCatch roll(
    FishWater water, {
    required bool night,
    required double power,
    required double r1,
    required double r2,
    double r3 = 0.5,
  }) {
    final pool = biting(water, night: night);
    if (pool.isEmpty) {
      // Toda agua tiene al menos un común de día; por si acaso.
      final f = all.firstWhere((f) => f.water == water, orElse: () => all[0]);
      return FishCatch(f, _size(f, r2));
    }
    final bonus = 1 + 0.3 * power.clamp(0.0, 1.0);
    final present = {for (final f in pool) f.rarity};
    var total = 0.0;
    for (final r in present) {
      total += r.weight * (r == FishRarity.common ? 1 : bonus);
    }
    var x = r1 * total;
    var rarity = present.first;
    for (final r in FishRarity.values) {
      if (!present.contains(r)) continue;
      final w = r.weight * (r == FishRarity.common ? 1 : bonus);
      if (x < w) {
        rarity = r;
        break;
      }
      x -= w;
      rarity = r;
    }
    final some = [for (final f in pool) if (f.rarity == rarity) f];
    final f = some[(r3 * some.length).floor().clamp(0, some.length - 1)];
    return FishCatch(f, _size(f, r2));
  }

  static int _size(FishDef f, double r) =>
      (f.minCm + (f.maxCm - f.minCm) * r).round();
}
