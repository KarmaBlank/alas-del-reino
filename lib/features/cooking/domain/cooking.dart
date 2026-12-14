// Cocina (`pesca_y_cocina.md` §6). Datos y reglas puras: los platos, cómo
// salen (crudo, quemado, a punto, fino), sus efectos y los efectos activos
// de quien los come (MealBuffs): el jugador, la montura o la compañera.

import 'dart:math' as math;

import '../../building/domain/plants.dart';

/// Qué hace un plato.
enum MealEffectKind {
  /// Vida 2× más rápido (jugador).
  regen,

  /// Oxígeno ×2 bajo el agua (jugador).
  breath,

  /// Halo de luz de noche (jugador).
  nightSight,

  /// Estamina del boost de Shift (criatura): dura más y recarga más
  /// rápido, en fracción (0,25 = +25 %). La estamina de las monturas la
  /// hace Criaturas; hoy se lee en `WorldGame.creatureMeals`.
  stamina,

  /// Rapidez montada (criatura), en fracción: el boost y la carrera.
  speed,

  /// Ataque en pelea (criatura), en fracción del daño.
  strength,

  /// Aguante en pelea (criatura): fracción del daño que no le entra.
  endurance,
}

/// Un efecto con su fuerza y duración.
class MealEffect {
  const MealEffect(this.kind, {this.seconds = 0, this.amount = 0});
  final MealEffectKind kind;
  final double seconds;

  /// Fracción (0,2 = +20 %) para las de criatura.
  final double amount;
}

/// Dónde se cocina (§6.1).
enum CookMethod {
  /// En un palo sobre la fogata, girándolo (§6.3).
  skewer,

  /// En la olla, echando y revolviendo (§6.4).
  pot,
}

/// Cómo salió un plato (§6.2).
enum DishGrade {
  /// Todavía crudo: no sale plato (vuelve el ingrediente).
  raw,

  /// Quemado o pegado: se come igual, rinde la mitad.
  burnt,

  /// Bien hecho.
  normal,

  /// En su punto justo: dura y rinde 1,5×.
  fine,
}

/// Un plato (§6.1). [ingredients] usa ids de objetos o la etiqueta `#pez`
/// (cualquier pez).
class DishDef {
  const DishDef(this.id, this.name, this.ingredients,
      {required this.method,
      required this.player,
      required this.creature,
      this.color = 0xFFC98B4E});

  final String id;
  final String name;
  final Map<String, int> ingredients;
  final CookMethod method;

  /// Lo que le hace al jugador si lo come.
  final List<MealEffect> player;

  /// Lo que le hace a la montura o a la compañera si se lo das.
  final List<MealEffect> creature;

  /// Color del plato (ícono y olla).
  final int color;

  String get fineId => '${id}_fino';
  String get burntId => '${id}_quemado';

  String idFor(DishGrade g) => switch (g) {
        DishGrade.fine => fineId,
        DishGrade.burnt => burntId,
        _ => id,
      };
}

abstract final class Dishes {
  static const fishTag = '#pez';

  /// Cuánto rinde (tiempo y fuerza) cada punto.
  static double factor(DishGrade g) => switch (g) {
        DishGrade.fine => 1.5,
        DishGrade.burnt => 0.5,
        DishGrade.normal => 1,
        DishGrade.raw => 0,
      };

  static const all = <DishDef>[
    DishDef('pescado_asado', 'Pescado asado', {fishTag: 1},
        method: CookMethod.skewer,
        player: [MealEffect(MealEffectKind.regen, seconds: 180)],
        creature: [
          MealEffect(MealEffectKind.stamina, seconds: 180, amount: 0.25),
        ],
        color: 0xFFC98B4E),
    DishDef('brocheta', 'Brocheta de caza', {'carne': 1},
        method: CookMethod.skewer,
        player: [MealEffect(MealEffectKind.regen, seconds: 180)],
        creature: [
          MealEffect(MealEffectKind.strength, seconds: 180, amount: 0.15),
        ],
        color: 0xFF8E4A32),
    DishDef('sopa_pescador', 'Sopa del pescador', {fishTag: 2, 'hoja': 2},
        method: CookMethod.pot,
        player: [MealEffect(MealEffectKind.breath, seconds: 300)],
        creature: [
          MealEffect(MealEffectKind.speed, seconds: 300, amount: 0.1),
          MealEffect(MealEffectKind.stamina, seconds: 300, amount: 0.15),
        ],
        color: 0xFFB7C99A),
    DishDef('guiso_cazador', 'Guiso del cazador', {'carne': 2, 'baya': 3},
        method: CookMethod.pot,
        player: [MealEffect(MealEffectKind.regen, seconds: 300)],
        creature: [
          MealEffect(MealEffectKind.stamina, seconds: 300, amount: 0.25),
          MealEffect(MealEffectKind.endurance, seconds: 300, amount: 0.15),
        ],
        color: 0xFF9C4F3A),
    DishDef('caldo_hueso', 'Caldo de hueso', {'hueso': 2, 'hoja': 2},
        method: CookMethod.pot,
        player: [],
        creature: [
          MealEffect(MealEffectKind.strength, seconds: 300, amount: 0.15),
          MealEffect(MealEffectKind.endurance, seconds: 300, amount: 0.1),
        ],
        color: 0xFFE2C98E),
    DishDef('tortilla', 'Tortilla silvestre', {'huevo': 2, 'baya': 1},
        method: CookMethod.pot,
        player: [MealEffect(MealEffectKind.nightSight, seconds: 300)],
        creature: [
          MealEffect(MealEffectKind.speed, seconds: 300, amount: 0.15),
        ],
        color: 0xFFF2CF5A),
    // Con cultivos de la huerta (`fauna_por_planeta.md` §4): llenan más
    // la saciedad ([cropFill]).
    DishDef('pan', 'Pan de palo', {'harina': 1},
        method: CookMethod.skewer,
        player: [MealEffect(MealEffectKind.regen, seconds: 150)],
        creature: [
          MealEffect(MealEffectKind.stamina, seconds: 150, amount: 0.15),
        ],
        color: 0xFFD9A55E),
    DishDef('papa_asada', 'Papa asada', {'papa_piedra': 1},
        method: CookMethod.skewer,
        player: [MealEffect(MealEffectKind.regen, seconds: 150)],
        creature: [
          MealEffect(MealEffectKind.endurance, seconds: 150, amount: 0.1),
        ],
        color: 0xFFB0763C),
    DishDef('calabaza_asada', 'Calabaza asada', {'calabaza_sendero': 1},
        method: CookMethod.skewer,
        player: [MealEffect(MealEffectKind.nightSight, seconds: 200)],
        creature: [
          MealEffect(MealEffectKind.stamina, seconds: 150, amount: 0.2),
        ],
        color: 0xFFD97A2A),
    DishDef('guiso_verduras', 'Guiso de verduras',
        {'papa_piedra': 1, 'nabo_claro': 1, 'cebolla_cobre': 1},
        method: CookMethod.pot,
        player: [MealEffect(MealEffectKind.regen, seconds: 360)],
        creature: [
          MealEffect(MealEffectKind.stamina, seconds: 360, amount: 0.25),
        ],
        color: 0xFFA9B86A),
    DishDef('estofado', 'Estofado',
        {'carne': 1, 'papa_piedra': 1, 'nabo_claro': 1},
        method: CookMethod.pot,
        player: [MealEffect(MealEffectKind.regen, seconds: 420)],
        creature: [
          MealEffect(MealEffectKind.strength, seconds: 360, amount: 0.2),
          MealEffect(MealEffectKind.endurance, seconds: 360, amount: 0.15),
        ],
        color: 0xFF8A4B2E),
    DishDef('sopa_calabaza', 'Sopa de calabaza', {'calabaza_sendero': 2},
        method: CookMethod.pot,
        player: [MealEffect(MealEffectKind.breath, seconds: 360)],
        creature: [
          MealEffect(MealEffectKind.speed, seconds: 300, amount: 0.15),
        ],
        color: 0xFFE89A3A),
    DishDef('pastel_frutilla', 'Pastel de frutilla',
        {'harina': 1, 'huevo': 1, 'leche': 1, 'frutilla_rocio': 2},
        method: CookMethod.pot,
        player: [
          MealEffect(MealEffectKind.regen, seconds: 480),
          MealEffect(MealEffectKind.nightSight, seconds: 480),
        ],
        creature: [
          MealEffect(MealEffectKind.speed, seconds: 480, amount: 0.2),
          MealEffect(MealEffectKind.stamina, seconds: 480, amount: 0.3),
        ],
        color: 0xFFE8838E),
  ];

  /// La harina (`fauna_por_planeta.md` §4): trigo molido en la mesa.
  /// Cuenta como cultivo.
  static const harina = 'harina';

  /// Cuánto más llena un plato con cultivos (`fauna_por_planeta.md` §4).
  static const cropFill = 1.5;

  /// Si [d] lleva algún cultivo de la huerta.
  static bool hasCrop(DishDef d) =>
      d.ingredients.keys.any((k) => k == harina || Plants.of(k) != null);

  /// Cuánto llena [d] hecho así, en platos (× `PlayerHunger.dish`).
  static double fill(DishDef d, DishGrade g) =>
      factor(g) * (hasCrop(d) ? cropFill : 1);

  /// Lo que se puede echar a la olla: lo que pide alguna receta de olla
  /// (los peces los mira quien llama, con el catálogo).
  static bool potIngredient(String id) => all.any((d) =>
      d.method == CookMethod.pot && d.ingredients.containsKey(id));

  /// Color crudo en el palo de un cultivo (null si no es uno).
  static int? rawColorOf(String food) => switch (food) {
        'papa_piedra' => 0xC9B48A,
        'calabaza_sendero' => 0xF0A040,
        harina => 0xEFE3C8,
        _ => null,
      };

  static DishDef? byId(String id) {
    for (final d in all) {
      if (d.id == id) return d;
    }
    return null;
  }

  /// El plato de un objeto y cómo salió.
  static (DishDef, DishGrade)? ofItem(String itemId) {
    for (final d in all) {
      if (d.id == itemId) return (d, DishGrade.normal);
      if (d.fineId == itemId) return (d, DishGrade.fine);
      if (d.burntId == itemId) return (d, DishGrade.burnt);
    }
    return null;
  }

  /// El plato del palo para [food] (un pez o carne), o null.
  static DishDef? forSkewer(String food, {required bool isFish}) {
    if (isFish) return byId('pescado_asado');
    for (final d in all) {
      if (d.method == CookMethod.skewer &&
          d.ingredients.length == 1 &&
          d.ingredients.keys.single == food) {
        return d;
      }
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

/// Efectos activos de quien come (§6.5): el jugador, la montura o la
/// compañera, cada uno con los suyos. El mismo efecto no se suma: se
/// renueva al mayor tiempo y fuerza. Hasta [maxActive] a la vez; uno nuevo
/// reemplaza al más viejo.
class MealBuffs {
  static const maxActive = 4;

  final List<ActiveMeal> active = [];
  int _order = 0;

  /// Sube con cada cambio (para la UI y el coop).
  int revision = 0;

  /// Lo de [dish] para el jugador ([creature] false) o para una criatura,
  /// con el rinde de [grade]. Devuelve los efectos que tomó.
  List<MealEffect> eat(DishDef dish,
      {DishGrade grade = DishGrade.normal, bool creature = false}) {
    final k = Dishes.factor(grade);
    final list = creature ? dish.creature : dish.player;
    for (final e in list) {
      _apply(e.kind, e.seconds * k, e.amount * k);
    }
    revision++;
    return list;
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

  double amountOf(MealEffectKind k) {
    for (final a in active) {
      if (a.kind == k) return a.amount;
    }
    return 0;
  }

  /// × de la recuperación de vida (2 con el efecto).
  double get regenMultiplier => has(MealEffectKind.regen) ? 2 : 1;

  /// × del oxígeno (2 con la sopa).
  double get breathMultiplier => has(MealEffectKind.breath) ? 2 : 1;

  bool get nightSight => has(MealEffectKind.nightSight);

  /// Criatura (§6.5): fracciones que leen la montura y la pelea.
  double get stamina => amountOf(MealEffectKind.stamina);
  double get speed => amountOf(MealEffectKind.speed);
  double get strength => amountOf(MealEffectKind.strength);
  double get endurance => amountOf(MealEffectKind.endurance);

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

/// Lo que comieron las criaturas del jugador (§6.5): la montura (lo que
/// montes: ave o criatura) y la compañera que anda afuera. Vive en
/// `WorldGame.creatureMeals` para que lo lean la física montada, la pelea
/// y, cuando exista, la estamina de las monturas.
class CreatureMeals {
  final MealBuffs mount = MealBuffs();
  final MealBuffs companion = MealBuffs();

  void step(double dt) {
    mount.step(dt);
    companion.step(dt);
  }

  int get revision => mount.revision + companion.revision;

  /// × del boost y la carrera montado (1 sin efecto).
  double get mountSpeedScale => 1 + mount.speed;

  /// Para la estamina de las monturas: el boost dura más y recarga más
  /// rápido (× 1 + esto).
  double get mountStaminaBonus => mount.stamina;

  Map<String, Object> toJson() =>
      {'montura': mount.toJson(), 'compania': companion.toJson()};

  void loadJson(Object? data) {
    if (data is! Map) return;
    mount.loadJson(data['montura']);
    companion.loadJson(data['compania']);
  }
}

/// Ataque y aguante de comida de las criaturas de un jugador en una pelea
/// (§6.5): la montada lee los de la montura; la que pelea a pie, los de la
/// compañera. Lo pone el dueño; en coop viaja al anfitrión (`f6comida`).
class FightMeal {
  const FightMeal({
    this.mountStrength = 0,
    this.mountEndurance = 0,
    this.companionStrength = 0,
    this.companionEndurance = 0,
  });

  final double mountStrength, mountEndurance;
  final double companionStrength, companionEndurance;

  static const none = FightMeal();

  factory FightMeal.of(CreatureMeals m) => FightMeal(
        mountStrength: m.mount.strength,
        mountEndurance: m.mount.endurance,
        companionStrength: m.companion.strength,
        companionEndurance: m.companion.endurance,
      );

  /// × del daño que hace una criatura ([ridden]: la montada).
  double damageScale({required bool ridden}) =>
      1 + (ridden ? mountStrength : companionStrength);

  /// × del daño que le entra (el aguante nunca pasa de la mitad).
  double takenScale({required bool ridden}) =>
      1 - math.min(0.5, ridden ? mountEndurance : companionEndurance);

  bool get isNone =>
      mountStrength == 0 &&
      mountEndurance == 0 &&
      companionStrength == 0 &&
      companionEndurance == 0;

  List<double> toJson() =>
      [mountStrength, mountEndurance, companionStrength, companionEndurance];

  static FightMeal fromJson(Object? j) {
    if (j is! List || j.length < 4) return none;
    double at(int i) {
      final v = j[i];
      return v is num && v.isFinite ? v.toDouble().clamp(0.0, 1.0) : 0;
    }

    return FightMeal(
      mountStrength: at(0),
      mountEndurance: at(1),
      companionStrength: at(2),
      companionEndurance: at(3),
    );
  }

  @override
  bool operator ==(Object other) =>
      other is FightMeal &&
      (other.mountStrength - mountStrength).abs() < 1e-6 &&
      (other.mountEndurance - mountEndurance).abs() < 1e-6 &&
      (other.companionStrength - companionStrength).abs() < 1e-6 &&
      (other.companionEndurance - companionEndurance).abs() < 1e-6;

  @override
  int get hashCode => Object.hash(
      (mountStrength * 1000).round(),
      (mountEndurance * 1000).round(),
      (companionStrength * 1000).round(),
      (companionEndurance * 1000).round());
}
