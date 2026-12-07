import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Lo que se ve al recoger (`recursos.md` §5.9, `primera_persona.md`
/// §11): el objeto vuela en arco a la mano, se achica al llegar y ahí
/// late un destello; en 1.ª persona la mano hace el gesto de agarrar.
/// Fórmulas puras (Dart puro, sin reservar).
abstract final class PickupFlight {
  /// Lo que tarda el vuelo (s).
  static const duration = 0.38;

  /// Alto del arco sobre la recta (u, a la escala del viajero).
  static const arc = 0.12;

  /// Posición en [t] s del vuelo de [from] a [to] (que puede moverse:
  /// la mano), con [up] arriba. Sale suave y llega rápido (se «chupa»).
  static void position(
      double t, Vector3 from, Vector3 to, Vector3 up, Vector3 out) {
    final k = (t / duration).clamp(0.0, 1.0);
    final e = k * k * (3 - 2 * k) * 0.4 + k * k * 0.6;
    out
      ..setFrom(from)
      ..scale(1 - e)
      ..addScaled(to, e)
      ..addScaled(up, arc * 4 * e * (1 - e));
  }

  /// Escala del objeto: crece un poco al despegar y se achica al llegar.
  static double scale(double t) {
    final k = (t / duration).clamp(0.0, 1.0);
    final pop = 1 + 0.25 * math.sin(math.min(1.0, k / 0.3) * math.pi);
    final shrink = k < 0.6 ? 1.0 : 1 - _smooth((k - 0.6) / 0.4) * 0.85;
    return pop * shrink;
  }

  /// Terminó (en ese cuadro late el destello y suena el enganche).
  static bool done(double t) => t >= duration;

  static double _smooth(double u) {
    final x = u.clamp(0.0, 1.0);
    return x * x * (3 - 2 * x);
  }
}

/// El gesto de agarrar en 1.ª persona: la mano se estira hacia lo que
/// tomas, cierra el puño y vuelve. [reach] 0..1 (cuánto se estira),
/// [close] 0..1 (puño cerrado).
abstract final class GrabGesture {
  static const duration = 0.6;

  /// Cuando se cierra la mano: el objeto llega ahí ([PickupFlight]).
  static const closeAt = 0.36;

  static double reach(double t) {
    if (t < 0 || t >= duration) return 0;
    if (t < closeAt) return _smooth(t / closeAt);
    return 1 - _smooth((t - closeAt) / (duration - closeAt));
  }

  static double close(double t) {
    if (t < 0 || t >= duration) return 0;
    final up = _smooth((t - closeAt * 0.7) / 0.08);
    final down = _smooth((t - duration + 0.1) / 0.1);
    return up * (1 - down);
  }

  static double _smooth(double u) {
    final x = u.clamp(0.0, 1.0);
    return x * x * (3 - 2 * x);
  }
}
