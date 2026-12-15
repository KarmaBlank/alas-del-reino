import 'dart:math' as math;

/// La marca de las que te pueden atacar (`criaturas.md` §5.2.3): un
/// rombo chico y apagado sobre la cabeza de las salvajes territoriales
/// (de noche, también las nocturnas que cazan). Sale solo cerca o cuando
/// te notan, con fundido, y nunca más de [maxShown] a la vez. Dart puro.
abstract final class HostileMark {
  /// Cerca: se ve aunque no te haya notado (u).
  static const near = 12.0;

  /// Te notó (advierte o te caza): se ve hasta acá (u).
  static const noticedReach = 28.0;

  /// Tope de marcas a la vez (las más cercanas).
  static const maxShown = 6;

  /// Qué tan rápido aparece y se va (1/s).
  static const fadeIn = 3.0, fadeOut = 1.5;

  /// Opacidad a pleno: sutil, no un cartel.
  static const opacity = 0.7;

  /// Ocre rojizo apagado (rgb 0..1).
  static const color = (0.86, 0.38, 0.24);

  /// Si puede atacarte: salvaje territorial; las nocturnas, solo de
  /// noche ([night] 0..1).
  static bool canAttack({
    required bool territorial,
    required bool nocturnal,
    required double night,
  }) => territorial && (!nocturnal || night > 0.5);

  /// Cuánto debería verse ahora (0 o 1).
  static double target({
    required bool canAttack,
    required double distance,
    required bool noticed,
  }) {
    if (!canAttack) return 0;
    if (distance < near) return 1;
    return noticed && distance < noticedReach ? 1 : 0;
  }

  /// Un paso del fundido desde [was] hacia [want].
  static double step(double was, double want, double dt) {
    final k = 1 - math.exp(-(want > was ? fadeIn : fadeOut) * dt);
    return was + (want - was) * k;
  }

  /// Lado del rombo (u) para una criatura de tamaño [size]: chico aun
  /// sobre las grandes.
  static double side(double size) => 0.07 + 0.03 * math.min(size, 3);

  /// Altura sobre la coronilla (u).
  static double lift(double size) => 0.22 + 0.12 * math.min(size, 3);
}
