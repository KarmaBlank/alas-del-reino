/// Qué tan bien vuela el jugador. Sube con la progresión.
///
/// Filosofía: nunca castigar. Al principio dependes del planeo, de subir a
/// lugares altos y de las corrientes de aire; al final vuelas libremente.
class FlightAbilities {
  const FlightAbilities({
    required this.level,
    required this.flapCharges,
    required this.ceiling,
    required this.glideSink,
    required this.flapLift,
    required this.airRecharge,
    required this.canBoost,
  });

  final int level;

  /// Aleteos disponibles antes de tener que recargar.
  final int flapCharges;

  /// Altura máxima sobre el suelo. Es un techo suave: cerca de él los
  /// aleteos rinden menos, no hay un muro invisible. Infinito: sin techo.
  final double ceiling;

  /// Cuánto se cae por segundo al planear derecho (menos = planeo más largo).
  final double glideSink;

  /// Fuerza de cada aleteo.
  final double flapLift;

  /// Cargas recuperadas por segundo en pleno vuelo (0 = solo en tierra o en
  /// corrientes de aire).
  final double airRecharge;

  /// Si puede usar el impulso (Shift) en el aire.
  final bool canBoost;

  static const maxLevel = 5;

  static const List<FlightAbilities> levels = [
    FlightAbilities(
      level: 1,
      flapCharges: 2,
      ceiling: 16,
      glideSink: 0.6,
      flapLift: 2.6,
      airRecharge: 0,
      canBoost: false,
    ),
    FlightAbilities(
      level: 2,
      flapCharges: 3,
      ceiling: 24,
      glideSink: 0.5,
      flapLift: 2.8,
      airRecharge: 0,
      canBoost: false,
    ),
    FlightAbilities(
      level: 3,
      flapCharges: 4,
      ceiling: 36,
      glideSink: 0.42,
      flapLift: 3.0,
      airRecharge: 0.05,
      canBoost: true,
    ),
    FlightAbilities(
      level: 4,
      flapCharges: 6,
      ceiling: 52,
      glideSink: 0.34,
      flapLift: 3.2,
      airRecharge: 0.15,
      canBoost: true,
    ),
    FlightAbilities(
      level: 5,
      flapCharges: 10,
      // Al máximo se vuela libre: sin techo (visión del dueño).
      ceiling: double.infinity,
      glideSink: 0.25,
      flapLift: 3.5,
      airRecharge: 0.6,
      canBoost: true,
    ),
  ];

  static FlightAbilities forLevel(int level) =>
      levels[(level.clamp(1, maxLevel)) - 1];
}
