import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'combat_items.dart';

/// Qué juego de armas es (`combate.md` §17.1): cuántas manos usa en la
/// vista y cómo se defiende.
enum WeaponKind {
  /// Una mano (o nada): la izquierda libre (la antorcha puede ir).
  oneHand,

  /// Espada y escudo: el escudo en la izquierda.
  shield,

  /// A dos manos: la izquierda sobre el pomo.
  twoHand,

  /// Arco: el arco en la izquierda, la cuerda en la derecha.
  bow,

  /// Bastón o varita: la izquierda es la mano de hechizos.
  caster;

  /// Ocupa la mano izquierda (no se lleva la antorcha).
  bool get usesLeftHand => this != oneHand;
}

/// Cómo pega lo que llevas en la mano (`combate.md` §4.5). Datos fijos.
class WeaponProfile {
  const WeaponProfile({
    required this.id,
    required this.damage,
    required this.speed,
    required this.reach,
    required this.arcDeg,
    required this.poise,
    required this.blockPass,
    this.burns = false,
    this.isBow = false,
    this.choppingTool = false,
    this.kind = WeaponKind.oneHand,
    this.parryWindow = 0.18,
    this.blockStamina = 1,
    this.staminaMult = 1,
    this.sweepScale = 1,
  });

  /// Id del objeto ('' para la mano vacía o algo que no es arma).
  final String id;

  /// Daño base de un golpe débil.
  final double damage;

  /// Velocidad: > 1 es más rápido (divide los tiempos del golpe).
  final double speed;

  /// Alcance desde los ojos o el pecho (u).
  final double reach;

  /// Ancho del arco del golpe (grados).
  final double arcDeg;

  /// Quiebre (postura) que suma un golpe débil.
  final double poise;

  /// Fracción del daño que pasa al bloquear (0,2 = deja pasar el 20 %).
  final double blockPass;

  /// La antorcha deja una pila de Quemadura.
  final bool burns;

  /// El arco: no golpea, se tensa (§5).
  final bool isBow;

  /// Hacha y pico: sin criatura delante, el clic tala o pica (§4.5).
  final bool choppingTool;

  /// El juego de armas (§17.1).
  final WeaponKind kind;

  /// La ventana de parry (s; 0 = sin parry, el bastón, §17.4).
  final double parryWindow;

  /// Cuánta estamina gasta un golpe bloqueado (× la de §4.1).
  final double blockStamina;

  /// Cuánta estamina gastan sus golpes (× la de §4.1).
  final double staminaMult;

  /// Cuánto más ancho barre la pose (el mandoble, ×1,3).
  final double sweepScale;

  /// Lanza hechizos (bastón o varita).
  bool get isCaster => kind == WeaponKind.caster;

  /// La varita carga ×1,3 y hace ×0,8 (§17.4).
  double get castSpeed => id == CombatItems.varita ? 1.3 : 1;
  double get spellPower => id == CombatItems.varita ? 0.8 : 1;

  /// El bastón suma 10 u de alcance a los proyectiles (§17.4).
  double get spellReach => id == CombatItems.baston ? 10 : 0;

  /// Coseno de la mitad del arco (para medir si un blanco cae dentro).
  double get halfArcCos => math.cos(arcDeg / 2 * math.pi / 180);
}

/// El catálogo de §4.5: cualquier cosa en la mano tiene un perfil.
abstract final class Weapons {
  static const fists = WeaponProfile(
    id: '',
    damage: 3,
    speed: 1.15,
    reach: 1.1,
    arcDeg: 70,
    poise: 1,
    blockPass: 0.35,
  );

  static const List<WeaponProfile> all = [
    WeaponProfile(
      id: 'antorcha',
      damage: 4,
      speed: 1.05,
      reach: 1.4,
      arcDeg: 80,
      poise: 1,
      blockPass: 0.3,
      burns: true,
    ),
    WeaponProfile(
      id: 'cana',
      damage: 3,
      speed: 1.0,
      reach: 1.6,
      arcDeg: 90,
      poise: 1,
      blockPass: 0.25,
    ),
    WeaponProfile(
      id: 'hacha_piedra',
      damage: 7,
      speed: 0.9,
      reach: 1.5,
      arcDeg: 90,
      poise: 2,
      blockPass: 0.25,
      choppingTool: true,
    ),
    WeaponProfile(
      id: 'pico_piedra',
      damage: 7,
      speed: 0.85,
      reach: 1.5,
      arcDeg: 70,
      poise: 2.5,
      blockPass: 0.25,
      choppingTool: true,
    ),
    // Hachas y picos de metal (§4.5): un poco más por tier, siempre
    // por debajo de la espada (daño × velocidad < 8).
    WeaponProfile(
      id: 'hacha_roca',
      damage: 7.5,
      speed: 0.9,
      reach: 1.5,
      arcDeg: 90,
      poise: 2,
      blockPass: 0.25,
      choppingTool: true,
    ),
    WeaponProfile(
      id: 'hacha_cobre',
      damage: 8,
      speed: 0.9,
      reach: 1.5,
      arcDeg: 90,
      poise: 2,
      blockPass: 0.25,
      choppingTool: true,
    ),
    WeaponProfile(
      id: 'hacha_hierro',
      damage: 8.5,
      speed: 0.9,
      reach: 1.5,
      arcDeg: 90,
      poise: 2,
      blockPass: 0.25,
      choppingTool: true,
    ),
    WeaponProfile(
      id: 'pico_cobre',
      damage: 7.5,
      speed: 0.85,
      reach: 1.5,
      arcDeg: 70,
      poise: 2.5,
      blockPass: 0.25,
      choppingTool: true,
    ),
    WeaponProfile(
      id: 'pico_hierro',
      damage: 8,
      speed: 0.85,
      reach: 1.5,
      arcDeg: 70,
      poise: 2.5,
      blockPass: 0.25,
      choppingTool: true,
    ),
    WeaponProfile(
      id: CombatItems.espada,
      damage: 8,
      speed: 1.0,
      reach: 1.8,
      arcDeg: 100,
      poise: 1.5,
      blockPass: 0.2,
    ),
    // Espada y escudo (§17.2): combo rápido, el escudo bloquea mejor.
    WeaponProfile(
      id: CombatItems.espadaEscudo,
      // 7 de nuevo con las fases de §18.8 (con 8 quedaba 15 % arriba).
      damage: 7,
      speed: 1.15,
      reach: 1.7,
      arcDeg: 100,
      poise: 1.3,
      blockPass: 0.05,
      kind: WeaponKind.shield,
      parryWindow: 0.22,
      blockStamina: 0.5,
      staminaMult: 0.9,
    ),
    // Mandoble (§17.2): lento, pesado, más daño y alcance; peor parry.
    WeaponProfile(
      id: CombatItems.mandoble,
      // 9 desde §4.1 (era 10): con el arco pagando estamina, quedaba
      // arriba de la media.
      damage: 9,
      speed: 0.7,
      reach: 2.6,
      arcDeg: 130,
      poise: 3,
      blockPass: 0.3,
      kind: WeaponKind.twoHand,
      parryWindow: 0.10,
      blockStamina: 1.2,
      staminaMult: 1.4,
      sweepScale: 1.3,
    ),
    WeaponProfile(
      id: CombatItems.lanza,
      damage: 9,
      speed: 0.9,
      reach: 2.4,
      arcDeg: 40,
      poise: 1.5,
      blockPass: 0.25,
    ),
    WeaponProfile(
      id: CombatItems.maza,
      damage: 11,
      speed: 0.75,
      reach: 1.6,
      arcDeg: 90,
      poise: 3,
      blockPass: 0.2,
    ),
    // Bastón y varita (§17.4): golpean suave, sin parry; lanzan.
    WeaponProfile(
      id: CombatItems.baston,
      damage: 5,
      speed: 1.0,
      reach: 1.8,
      arcDeg: 80,
      poise: 1,
      blockPass: 0.35,
      kind: WeaponKind.caster,
      parryWindow: 0,
    ),
    WeaponProfile(
      id: CombatItems.varita,
      damage: 2,
      speed: 1.1,
      reach: 1.2,
      arcDeg: 70,
      poise: 0.5,
      blockPass: 0.35,
      kind: WeaponKind.caster,
      parryWindow: 0,
    ),
    WeaponProfile(
      id: CombatItems.arco,
      damage: 0,
      speed: 1.0,
      reach: 0,
      arcDeg: 0,
      poise: 0,
      blockPass: 1,
      isBow: true,
      kind: WeaponKind.bow,
    ),
    WeaponProfile(
      id: CombatItems.arcoCobre,
      damage: 0,
      speed: 1.0,
      reach: 0,
      arcDeg: 0,
      poise: 0,
      blockPass: 1,
      isBow: true,
      kind: WeaponKind.bow,
    ),
    WeaponProfile(
      id: CombatItems.arcoHierro,
      damage: 0,
      speed: 1.0,
      reach: 0,
      arcDeg: 0,
      poise: 0,
      blockPass: 1,
      isBow: true,
      kind: WeaponKind.bow,
    ),
  ];

  static final Map<String, WeaponProfile> _byId = {
    for (final w in all) w.id: w,
  };

  /// El perfil de [itemId] (null o desconocido: la mano, como un puño).
  static WeaponProfile of(String? itemId) => _byId[itemId] ?? fists;

  /// Si [target] (centro, con [targetRadius]) cae en el golpe de
  /// [weapon] dado desde [eye] mirando a [look] (normalizado). El alcance
  /// se mide hasta el borde del blanco.
  static bool inArc(
    WeaponProfile weapon,
    Vector3 eye,
    Vector3 look,
    Vector3 target,
    double targetRadius,
  ) {
    final to = target - eye;
    final d = to.length;
    if (d - targetRadius > weapon.reach) return false;
    if (d < 1e-6 || d <= targetRadius) return true;
    // El cono se abre un poco con el tamaño del blanco.
    final c = to.dot(look) / d;
    final widen = math.asin((targetRadius / d).clamp(0.0, 1.0));
    final half = math.acos(weapon.halfArcCos) + widen;
    return c >= math.cos(math.min(math.pi, half));
  }
}
