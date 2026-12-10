import 'dart:math' as math;

/// La voltereta en 3.ª persona hecha bolita (`flight.md` «Momentum a
/// pie», dueño 2026-12-09: «el rodar se ve horrible, muy barato»). Antes
/// el cuerpo daba una vuelta sobre la pelvis, a 0,22 u del suelo: la
/// cabeza se hundía en el suelo y la bolita flotaba. Ahora gira sobre el
/// centro de la bolita, que rueda apoyada en el suelo. Dart puro.
abstract final class RollPose {
  /// El centro de la bolita en el modelo sin escalar (desde la pelvis:
  /// a media espalda y algo adelante, hacia las rodillas dobladas).
  static const centerUp = 0.045, centerFwd = 0.02;

  /// Radio de la bolita en el mundo (u, ya × 1,8): su centro va a esta
  /// altura del suelo. La espalda no se curva (el modelo no tiene
  /// columna), así que es lo que hay del centro a la coronilla con el
  /// mentón al pecho (~0,1 del modelo): la cabeza no se hunde.
  static const radius = 0.19;

  /// Vueltas de la esquiva: recorre ~2 u en 0,35 s, como una bola de
  /// radio 0,19 que rueda casi sin patinar (2π·0,19 ≈ 1,2 u por vuelta).
  static const dodgeTurns = 2;

  /// Vueltas de la voltereta al caer fuerte (lenta, casi en el lugar).
  static const tumbleTurns = 1;

  /// Ángulo girado (rad) a la fracción [u] (0..1) de la rodada: arranca
  /// despacio, va más rápido en medio y se frena al pararse. Empieza en 0
  /// y termina en vueltas enteras (queda de pie).
  static double spin(double u, int turns) {
    final x = u.clamp(0.0, 1.0);
    return 2 * math.pi * turns * (x - 0.12 * math.sin(2 * math.pi * x));
  }

  /// Cabeza al pecho (rad, + adelante) hecha bolita.
  static const chin = 0.7;
}
