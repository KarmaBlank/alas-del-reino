// Cocina (`pesca_y_cocina.md` §6). Datos y reglas puras: los platos, sus
// efectos y los efectos activos del jugador (MealBuffs).

import 'dart:math' as math;

/// Qué hace un plato.
enum MealEffectKind {
  /// Vida 2× más rápido (jugador).
  regen,

  /// Aliento ×2 bajo el agua (jugador).
  breath,

  /// Halo de luz de noche (jugador).
  nightSight,

  /// Estamina máxima extra (montura), en fracción.
  mountStamina,

  /// Aguante en combate (compañera), en fracción.
  companionEndurance,

  /// Fuerza en combate (compañera), en fracción.
  companionStrength,
}

/// Un efecto con su fuerza y duración.
class MealEffect {
  const MealEffect(this.kind, {this.seconds = 0, this.amount = 0});
  final MealEffectKind kind;
  final double seconds;

  /// Fracción (0,2 = +20 %) para montura y compañera.
  final double amount;
}

/// Un plato (§6.1). [ingredients] usa ids de objetos o la etiqueta `#pez`
/// (cualquier pez).
class DishDef {
  const DishDef(this.id, this.name, this.ingredients,
      {required this.effects,
      this.mountSatiety = 0,
      this.alwaysFine = false,
      required this.learnedBy});

  final String id;
  final String name;
  final Map<String, int> ingredients;
  final List<MealEffect> effects;

  /// Saciedad que da a la montura si se come montado.
  final double mountSatiety;

  /// Siempre sale fino (lleva huevo).
  final bool alwaysFine;

  /// Tener alguno de estos lo enseña.
  final Set<String> learnedBy;

  String get fineId => '${id}_fino';
}

abstract final class Dishes {
  static const fishTag = '#pez';

  /// Un plato fino dura y rinde esto más.
  static const fineFactor = 1.5;

  static const all = <DishDef>[
    DishDef('pescado_asado', 'Pescado asado', {fishTag: 1},
        effects: [MealEffect(MealEffectKind.regen, seconds: 180)],
        mountSatiety: 30,
        learnedBy: {fishTag}),
    DishDef('brocheta', 'Brocheta de caza', {'carne': 1, 'palo': 1},
        effects: [MealEffect(MealEffectKind.regen, seconds: 180)],
        mountSatiety: 30,
        learnedBy: {'carne'}),
    DishDef('sopa_pescador', 'Sopa del pescador', {fishTag: 2, 'hoja': 2},
        effects: [MealEffect(MealEffectKind.breath, seconds: 300)],
        learnedBy: {fishTag}),
    DishDef('guiso_cazador', 'Guiso del cazador', {'carne': 2, 'baya': 3},
        effects: [
          MealEffect(MealEffectKind.regen, seconds: 300),
          MealEffect(MealEffectKind.mountStamina, seconds: 300, amount: 0.2),
          MealEffect(MealEffectKind.companionEndurance,
              seconds: 300, amount: 0.15),
        ],
        learnedBy: {'carne'}),
    DishDef('caldo_hueso', 'Caldo de hueso', {'hueso': 2, 'hoja': 2},
        effects: [
          MealEffect(MealEffectKind.companionStrength,
              seconds: 300, amount: 0.15),
        ],
        learnedBy: {'hueso'}),
    DishDef('tortilla', 'Tortilla silvestre', {'huevo': 2, 'baya': 1},
        effects: [MealEffect(MealEffectKind.nightSight, seconds: 300)],
        alwaysFine: true,
        learnedBy: {'huevo'}),
  ];

  /// El plato de un objeto (normal o fino), y si es fino.
  static (DishDef, bool)? ofItem(String itemId) {
    for (final d in all) {
      if (d.id == itemId) return (d, false);
      if (d.fineId == itemId) return (d, true);
    }
    return null;
  }
}

/// Un efecto activo: cuánto le queda y su fuerza.
class ActiveMeal {
  ActiveMeal(this.kind, this.left, this.amount, this.order);
  final MealEffectKind kind;
  double left;
  double amount;

  /// Para saber cuál es el más viejo.
  int order;
}

/// Efectos activos del jugador (§6.1, §6.2). El mismo efecto no se suma:
/// se renueva al mayor tiempo. Hasta [maxActive] a la vez; uno nuevo
/// reemplaza al más viejo.
class MealBuffs {
  static const maxActive = 3;

  final List<ActiveMeal> active = [];
  int _order = 0;

  /// Saciedad que espera a que la fase 1 la dé a la montura.
  double pendingMountSatiety = 0;

  /// Sube con cada cambio (para la UI).
  int revision = 0;

  /// Come [dish] ([fine]: 1,5× de tiempo y fuerza). [mounted]: la parte
  /// de montura va a la montura.
  void eat(DishDef dish, {bool fine = false, bool mounted = false}) {
    final k = fine ? Dishes.fineFactor : 1.0;
    for (final e in dish.effects) {
      _apply(e.kind, e.seconds * k, e.amount * k);
    }
    if (mounted) pendingMountSatiety += dish.mountSatiety * k;
    revision++;
  }

  void _apply(MealEffectKind kind, double seconds, double amount) {
    for (final a in active) {
      if (a.kind == kind) {
        a
          ..left = math.max(a.left, seconds)
          ..amount = math.max(a.amount, amount)
          ..order = _order++;
        return;
      }
    }
    if (active.length >= maxActive) {
      active.sort((a, b) => a.order.compareTo(b.order));
      active.removeAt(0);
    }
    active.add(ActiveMeal(kind, seconds, amount, _order++));
  }

  void step(double dt) {
    if (active.isEmpty) return;
    final before = active.length;
    for (final a in active) {
      a.left -= dt;
    }
    active.removeWhere((a) => a.left <= 0);
    if (active.length != before) revision++;
  }

  bool has(MealEffectKind k) => active.any((a) => a.kind == k);

  double _amount(MealEffectKind k) {
    for (final a in active) {
      if (a.kind == k) return a.amount;
    }
    return 0;
  }

  /// × de la recuperación de vida (2 con el efecto).
  double get regenMultiplier => has(MealEffectKind.regen) ? 2 : 1;

  /// × del aliento (2 con la sopa).
  double get breathMultiplier => has(MealEffectKind.breath) ? 2 : 1;

  bool get nightSight => has(MealEffectKind.nightSight);

  /// Para las fases 1 y 6 (§6.2).
  double get mountStaminaBonus => _amount(MealEffectKind.mountStamina);
  double get companionEndurance => _amount(MealEffectKind.companionEndurance);
  double get companionStrength => _amount(MealEffectKind.companionStrength);

  List<Object> toJson() => [
        for (final a in active)
          {'k': a.kind.name, 't': a.left, if (a.amount > 0) 'a': a.amount},
      ];

  void loadJson(Object? data) {
    active.clear();
    if (data is! List) return;
    for (final e in data) {
      if (e is! Map) continue;
      final k = MealEffectKind.values.where((v) => v.name == e['k']);
      final t = e['t'];
      if (k.isEmpty || t is! num || !t.isFinite || t <= 0) continue;
      final a = e['a'];
      active.add(ActiveMeal(k.first, t.toDouble(),
          a is num && a.isFinite ? a.toDouble() : 0, _order++));
      if (active.length >= maxActive) break;
    }
    revision++;
  }
}
