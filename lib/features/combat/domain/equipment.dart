import 'combat_items.dart';

/// Las tres casillas de equipo (`combate.md` §6): armadura, mano (la
/// barra: no se guarda aquí) y complemento. Dart puro y serializable.
class Equipment {
  Equipment({this.armor, this.trinket});

  /// Id de la armadura puesta (null: ropa de viaje).
  String? armor;

  /// Id del complemento puesto (null: ninguno).
  String? trinket;

  static bool isArmor(String? id) => CombatItems.armors.contains(id);
  static bool isTrinket(String? id) => CombatItems.trinkets.contains(id);
  static bool isGear(String? id) => isArmor(id) || isTrinket(id);

  /// Se pone [id]. Devuelve lo que se quitó (vuelve al inventario), o null.
  /// Si [id] no es equipo, no hace nada y devuelve null.
  String? wear(String id) {
    if (isArmor(id)) {
      final old = armor;
      armor = id;
      return old;
    }
    if (isTrinket(id)) {
      final old = trinket;
      trinket = id;
      return old;
    }
    return null;
  }

  /// Se quita la armadura (o, si no hay, el complemento). Devuelve el id.
  String? takeOff() {
    final a = armor;
    if (a != null) {
      armor = null;
      return a;
    }
    final t = trinket;
    trinket = null;
    return t;
  }

  /// Se quita solo la armadura ([armor]) o solo el complemento (la
  /// pantalla de personaje, `ui.md` §13.7). Devuelve el id, o null.
  String? takeOffSlot({required bool armor}) {
    final old = armor ? this.armor : trinket;
    if (armor) {
      this.armor = null;
    } else {
      trinket = null;
    }
    return old;
  }

  // ── Lo que hace cada cosa (§6.1, §6.2) ──

  /// Fracción del daño que la armadura resta.
  double get damageReduction => switch (armor) {
    CombatItems.petoCorteza => 0.15,
    CombatItems.cotaCuero => 0.25,
    CombatItems.cotaEscamas => 0.35,
    CombatItems.mantoPlumas => 0.10,
    _ => 0,
  };

  /// Multiplica la rapidez al caminar (la cota de escamas pesa).
  double get walkFactor => armor == CombatItems.cotaEscamas ? 0.92 : 1;

  /// Multiplica el daño de las caídas (manto de plumas: la mitad).
  double get fallFactor => armor == CombatItems.mantoPlumas ? 0.5 : 1;

  /// Multiplica el daño cuerpo a cuerpo (Colmillo).
  double get meleeFactor => trinket == CombatItems.colmillo ? 1.15 : 1;

  /// Cuánto menos sube la postura al bloquear (Pluma ligera).
  double get postureRelief => trinket == CombatItems.plumaLigera ? 0.3 : 0;

  /// Segundos sin daño antes de recuperar vida (Brote: 2; si no, 5).
  double? get regenDelay => trinket == CombatItems.brote ? 2 : null;

  /// Multiplica la carga de la habilidad de la criatura (Lazo).
  double get abilityFactor => trinket == CombatItems.lazo ? 1.3 : 1;

  /// Ojo de halcón: el arco tensa más rápido y la flecha cae la mitad.
  bool get hawkEye => trinket == CombatItems.ojoHalcon;

  Map<String, Object> toJson() => {
    'armadura': ?armor,
    'complemento': ?trinket,
  };

  factory Equipment.fromJson(Map<String, Object?> j) {
    final a = j['armadura'] as String?;
    final t = j['complemento'] as String?;
    return Equipment(
      armor: isArmor(a) ? a : null,
      trinket: isTrinket(t) ? t : null,
    );
  }
}
