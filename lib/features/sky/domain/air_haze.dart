import 'dart:math' as math;

/// La neblina del aire que baja con la altura (`lighting.md`, «Neblina que
/// baja con la altura»). La niebla del motor es pareja: este factor dice
/// cuánto de la densidad de siempre usar este cuadro, según la altura de
/// la cámara y hacia dónde mira.
abstract final class AirHaze {
  /// Escala de altura del aire (u): la densidad cae a 1/e cada [scale].
  static const scale = 160.0;

  /// Largo del rayo típico de la vista (u).
  static const reach = 600.0;

  /// Lo que se ignora de la altura de la cámara (a pie, montado y en vuelo
  /// bajo no cambia nada).
  static const slack = 20.0;

  /// Nunca menos que esto de la densidad de siempre.
  static const floor = 0.12;

  /// El factor (de [floor] a 1) con la cámara a [height] u del suelo o del
  /// mar, mirando con una elevación [elevation] (rad, + arriba) y un campo
  /// de visión vertical [fovY] (rad).
  static double factor(double height, double elevation, double fovY) {
    final h = math.max(0.0, height - slack);
    final s = math.sin(elevation - 0.25 * fovY);
    final x = reach * s / scale;
    // g(x) = (1 − e^(−x)) / x, con g(0) = 1.
    final g = x.abs() < 1e-4 ? 1.0 - 0.5 * x : (1 - math.exp(-x)) / x;
    return (math.exp(-h / scale) * g).clamp(floor, 1.0);
  }
}
