import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// A dónde va el tajo del hacha (`recursos.md` §5.18): el punto de la
/// corteza que cruza la mira y el paso corto para que el filo llegue. El
/// aviso y el tajo preguntan aquí, así cada clic que el aviso ofrece pega.
/// Dart puro.
abstract final class ChopAim {
  /// Lo más lejos del ojo que llega el filo estirando el brazo (u).
  static const reach = 0.68;

  /// Entre cuánto y cuánto queda el ojo de la corteza tras el paso (u).
  static const near = 0.3, far = 0.55;

  /// Lo más que se mueve el viajero hacia el tronco y hacia atrás (u).
  static const stepMax = 0.5, backMax = 0.15;

  /// Cuánto sigue el brazo al blanco si giras durante el tajo (u); más
  /// allá, el filo pasa de largo.
  static const follow = 0.3;

  /// El punto de la corteza del tronco [a]–[b] de [radius] frente a [eye],
  /// a la altura del eje más cercana a [aim].
  static Vector3 bark(
      Vector3 a, Vector3 b, double radius, Vector3 aim, Vector3 eye) {
    final ab = b - a;
    final l2 = ab.length2;
    final t = l2 < 1e-12 ? 0.0 : ((aim - a).dot(ab) / l2).clamp(0.0, 1.0);
    final axis = a + ab * t.toDouble();
    final out = eye - axis;
    if (l2 > 1e-12) out.sub(ab * (out.dot(ab) / l2));
    if (out.length2 < 1e-10) return axis;
    return axis + out.normalized() * radius;
  }

  /// Cuánto se mueve el viajero (u, + hacia el tronco) para que [bark]
  /// quede cómodo a [eye]; null si ni así llega el filo.
  static double? step(Vector3 eye, Vector3 bark, Vector3 up) {
    final v = bark - eye;
    final y = v.dot(up);
    final flat = math.sqrt(math.max(0.0, v.length2 - y * y));
    double flatFor(double d) => math.sqrt(math.max(0.0, d * d - y * y));
    final lo = flatFor(near), hi = flatFor(far);
    final s = flat > hi
        ? math.min(flat - hi, stepMax)
        : flat < lo
            ? math.max(flat - lo, -backMax)
            : 0.0;
    final left = flat - s;
    return math.sqrt(left * left + y * y) > reach ? null : s;
  }
}
