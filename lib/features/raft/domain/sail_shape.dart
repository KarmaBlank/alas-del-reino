import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// La vela por fórmula (`balsa_y_viento.md` §4): un paño que cuelga de la
/// verga; el viento lo infla como una parábola en los dos sentidos y una
/// onda corre hacia abajo cuando hay poco aire. Marco: x a lo largo de la
/// verga, y arriba, z hacia donde sopla; el origen, el pie del mástil (u).
abstract final class SailShape {
  static const top = 1.95, height = 1.35, half = 0.62;
  static const columns = 6, rows = 7;

  /// El punto en [a] (−1..1 a lo ancho) y [b] (0 la verga, 1 abajo), con
  /// la vela izada [open] (0..1), llena [fill] (0..1) al tiempo [t].
  static Vector3 point(double a, double b, double open, double fill, double t) {
    final drop = b * height * (0.06 + 0.94 * open);
    final belly = (1 - a * a * 0.75) * math.sin(math.pi * (0.12 + 0.8 * b));
    final flap = 0.035 *
        open *
        (1 - 0.7 * fill) *
        b *
        math.sin(t * 5.5 - b * 5 + a * 1.7);
    // Recogida, queda en un rollo bajo la verga.
    final roll = (1 - open) * 0.045 * math.sin(b * math.pi * 4);
    return Vector3(
      a * half * (0.86 + 0.14 * b * open),
      top - drop,
      0.03 + 0.42 * fill * open * belly + flap + roll,
    );
  }
}
