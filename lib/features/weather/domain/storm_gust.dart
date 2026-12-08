import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Ráfagas de tormenta en el vuelo (`clima.md` §10.9): un empujón que
/// sopla con el viento de las nubes, sube y baja a golpes y no pasa de
/// [maxSpeed]. Función pura del reloj del mundo: en coop todos sienten la
/// misma ráfaga al mismo tiempo (cada PC mueve lo suyo).
abstract final class StormGust {
  /// Tope de la ráfaga (u/s). El crucero del ave es 4,5 u/s: empuja y se
  /// nota, pero siempre se puede volar contra ella.
  static const maxSpeed = 1.3;

  /// Tope de lo que sube o baja (u/s): bandazos, no caídas.
  static const maxLift = 0.45;

  /// Desde esta tormenta (0..1) empiezan las ráfagas; plenas en [full].
  static const from = 0.15, full = 0.85;

  /// Aleteos por segundo que cuesta volar en tormenta plena (el ave tiene
  /// 2–4): uno cada ~12 s de más.
  static const drain = 0.08;

  /// La ráfaga en el punto de arriba [up] (normalizado) al tiempo [t], con
  /// el viento de las nubes [wind] (u/s, mundo) y la tormenta [storm].
  static Vector3 at(double t, Vector3 up, Vector3 wind, double storm) {
    final k = _smooth(from, full, storm);
    if (k <= 0) return Vector3.zero();
    // Rumbo del viento en el plano del suelo (si sopla vertical, uno fijo).
    var along = wind - up * wind.dot(up);
    if (along.length2 < 1e-8) {
      along = up.cross(Vector3(0, 0, 1));
      if (along.length2 < 1e-8) along = up.cross(Vector3(1, 0, 0));
    }
    along.normalize();
    final side = up.cross(along)..normalize();
    // Golpes: sumas de senos de períodos que no se repiten seguido; la
    // parte positiva da ráfagas con respiros entre medio.
    final burst = math.max(
      0.0,
      0.55 * math.sin(t * 0.71 + 1.3) +
          0.35 * math.sin(t * 1.93 + 0.4) +
          0.25 * math.sin(t * 3.7 + 2.1),
    );
    const steady = 0.3;
    final push = math.min(1.0, steady + burst) * maxSpeed * k;
    final sway = 0.3 * math.sin(t * 1.27 + 0.8) * maxSpeed * k;
    final lift =
        (0.7 * math.sin(t * 1.11 + 2.6) + 0.3 * math.sin(t * 2.9)).clamp(
          -1.0,
          1.0,
        ) *
        maxLift *
        k;
    final g = along * push + side * sway + up * lift;
    final flat = g - up * g.dot(up);
    if (flat.length > maxSpeed) {
      return flat.normalized() * maxSpeed + up * lift;
    }
    return g;
  }

  static double _smooth(double e0, double e1, double x) {
    final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }
}
