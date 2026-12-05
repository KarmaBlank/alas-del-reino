import 'dart:math' as math;

/// Zona muerta radial de un stick (`flight.md`, control): bajo [dead] es
/// cero (los sticks gastados derivan) y de ahí a 1 se reescala para que
/// no haya un salto. Devuelve (x, y) con largo ≤ 1.
(double, double) stickDeadzone(double x, double y, {double dead = 0.18}) {
  final len = math.sqrt(x * x + y * y);
  if (len <= dead) return (0, 0);
  final out = math.min(1.0, (len - dead) / (1 - dead));
  return (x / len * out, y / len * out);
}
