import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// El rayo del catalejo (`mapa_y_marcas.md` §6.2): desde [eye] por
/// [view] hasta el primer punto bajo el suelo o el agua, a lo sumo
/// [reach] u. [ground] da el radio del suelo o del agua (el mayor) en una
/// dirección unitaria. Devuelve el punto (en el suelo) o null.
Vector3? spyRay(
  Vector3 eye,
  Vector3 view,
  double Function(Vector3 dir) ground, {
  double reach = 4000,
}) {
  final v = view.normalized();
  bool below(Vector3 p) {
    final l = p.length;
    return l < 1e-6 || l <= ground(p / l);
  }

  if (below(eye)) return null;
  var t = 0.0;
  var prev = 0.0;
  while (t < reach) {
    // Paso que crece con la distancia: fino cerca, ~1 % lejos.
    final step = math.max(1.0, t * 0.01);
    prev = t;
    t = math.min(t + step, reach);
    if (below(eye + v * t)) {
      // Afina entre el último punto arriba y este.
      var lo = prev, hi = t;
      for (var k = 0; k < 16; k++) {
        final mid = (lo + hi) / 2;
        if (below(eye + v * mid)) {
          hi = mid;
        } else {
          lo = mid;
        }
      }
      final p = eye + v * hi;
      final d = p.normalized();
      return d * ground(d);
    }
  }
  return null;
}
