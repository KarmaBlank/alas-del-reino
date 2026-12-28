import 'dart:math' as math;

/// Cuánto empuja el viento una vela (`balsa_y_viento.md` §4). Dart puro.
abstract final class RaftWind {
  /// En el agua siempre hay algo de brisa.
  static const seaBreeze = 0.2;

  /// Con viento de tormenta y de atrás (u/s).
  static const topSpeed = 7.0;

  /// A menos de este ángulo del viento de frente la vela no empuja.
  static const deadAngle = 40 * math.pi / 180, fullAngle = 80 * math.pi / 180;

  /// 0..1: lo que aprovecha la vela con [along] = proa · viento (1: el
  /// viento viene de atrás; −1: de frente).
  static double efficiency(double along) {
    final off = math.acos((-along).clamp(-1.0, 1.0));
    final t = ((off - deadAngle) / (fullAngle - deadAngle)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }

  /// La rapidez a la que llega una vela con viento [strength] (0..1).
  static double speed(double strength, double along) =>
      topSpeed *
      math.pow(strength.clamp(0.0, 1.0), 0.7) *
      efficiency(along);

  /// Lo que suman [n] velas: 1, 1,6, 2,1…
  static double sails(int n) => n <= 0 ? 0 : math.pow(n, 0.68).toDouble();
}
