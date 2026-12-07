/// Cómo se prepara un ataque en el cuerpo (`combate.md` §18.2).
enum WildTell {
  /// Echa la cabeza atrás (mordida).
  rearBack,

  /// Se agacha y se carga a un lado (zarpazo).
  crouch,

  /// Baja la cabeza y raspa el suelo (embestida).
  lowerHead,

  /// Se agacha hondo (salto).
  coil,
}

/// Los ataques propios de las salvajes (§18.2).
enum WildMoveKind { bite, sweep, lunge, leap }

/// Un ataque de salvaje: preparación legible, golpe y recuperación.
class WildMove {
  const WildMove(
    this.kind,
    this.name, {
    required this.windup,
    required this.reach,
    required this.weight,
    required this.recover,
    required this.tell,
    this.dash = 0,
    this.arcDeg = 90,
  });

  final WildMoveKind kind;
  final String name;

  /// Preparación y recuperación (s, antes de la rapidez).
  final double windup, recover;

  /// Alcance como múltiplo del zarpazo de la criatura.
  final double reach;

  /// Cuánto se lanza al golpear (u): la embestida y el salto.
  final double dash;

  /// Peso del golpe (daño y postura).
  final double weight;

  /// Ancho del golpe (grados, frente a la salvaje).
  final double arcDeg;

  final WildTell tell;

  /// Hasta dónde llega desde el centro de una salvaje con zarpazo [base].
  double rangeFor(double base) => base * reach + dash;
}

/// El catálogo y el patrón de cada especie (§18.2). Dart puro y
/// determinista: el mismo patrón en todas las PCs.
abstract final class WildMoves {
  static const bite = WildMove(WildMoveKind.bite, 'Mordida',
      windup: 0.45, reach: 1.0, weight: 0.8, recover: 0.55,
      tell: WildTell.rearBack, arcDeg: 70);
  static const sweep = WildMove(WildMoveKind.sweep, 'Zarpazo',
      windup: 0.65, reach: 1.25, weight: 1.1, recover: 0.7,
      tell: WildTell.crouch, arcDeg: 160);
  static const lunge = WildMove(WildMoveKind.lunge, 'Embestida',
      windup: 0.9, reach: 1.0, dash: 4.0, weight: 1.4, recover: 1.0,
      tell: WildTell.lowerHead, arcDeg: 60);
  static const leap = WildMove(WildMoveKind.leap, 'Salto',
      windup: 0.8, reach: 1.0, dash: 5.5, weight: 1.3, recover: 1.1,
      tell: WildTell.coil, arcDeg: 360);

  static const all = [bite, sweep, lunge, leap];

  /// El patrón de la especie [species] de tamaño [size]: la mordida
  /// siempre; ≥ 1 de tamaño suma el zarpazo; la especie elige embestida o
  /// salto.
  static List<WildMove> patternOf(int species, double size) {
    final big = species.isEven ? lunge : leap;
    return size >= 1 ? [bite, sweep, big] : [bite, big];
  }
}
