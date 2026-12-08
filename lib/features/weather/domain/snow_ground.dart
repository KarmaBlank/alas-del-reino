import 'dart:math' as math;

import 'weather_field.dart';

/// La nieve en el suelo (`clima.md` §10.8), lo mismo que dibuja el shader
/// del terreno: la fresca cubre sobre la cota de nieve; la de siempre (la
/// de las cimas) viene del color del terreno.
abstract final class SnowGround {
  /// Ancho (u) de la transición alrededor de la cota (igual que el shader).
  static const band = 8.0;

  /// Cuánto frena la nieve honda al caminar (1 = honda del todo).
  static const slowdown = 0.3;

  /// La nieve de siempre cuenta como esta parte de honda (es nieve vieja,
  /// apretada: se camina mejor).
  static const oldDepth = 0.5;

  /// Nieve fresca (0..1) a [altitude] u sobre el mar con el clima [w].
  static double fresh(WeatherSample w, double altitude) =>
      w.snowCover * _smooth(w.snowLine - band, w.snowLine + band, altitude);

  /// Qué tan honda es la nieve (0..1): la fresca o la de siempre [old].
  static double depth(WeatherSample w, double altitude, {double old = 0}) =>
      math.max(fresh(w, altitude), old * oldDepth);

  /// La nieve de siempre según el color del terreno (el blanco de las
  /// cimas, `BiomePalette.snow`): el canal más bajo.
  static double oldFromColor(double r, double g, double b) =>
      _smooth(0.76, 0.86, math.min(r, math.min(g, b)));

  /// Rapidez al caminar en nieve de [depth].
  static double walkScale(double depth) => 1 - slowdown * depth.clamp(0.0, 1.0);

  static double _smooth(double e0, double e1, double x) {
    final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }
}
