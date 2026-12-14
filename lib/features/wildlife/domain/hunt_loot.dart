import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Dónde cae el botín de un animal cazado (dueño, 2026-12-13: «el loot
/// del animal no queda donde murió»). Antes iba directo a la mochila y lo
/// que no cabía caía a los pies del jugador. Ahora cae donde estaba el
/// cuerpo al morir, apoyado en el suelo de ahí (si murió en el aire, cae
/// al suelo de abajo; en el agua, a su superficie, donde flota).
abstract final class HuntLoot {
  /// Las piezas se reparten en un círculo de este radio (u) alrededor del
  /// cuerpo, para no apilarse.
  static const spread = 0.15;

  /// [count] lugares para el botín del cuerpo en [body]: sobre el suelo de
  /// cada dirección ([ground]: radio del suelo o del agua), en el plano
  /// del suelo y a ≤ [spread] u del cuerpo. El primero, justo debajo.
  static List<Vector3> spots(
    Vector3 body,
    int count,
    double Function(Vector3 unitDir) ground, {
    int seed = 0,
  }) {
    final up = body.normalized();
    final side = up.cross(Vector3(up.y, -up.x, 0.3)).normalized();
    final other = up.cross(side)..normalize();
    final out = <Vector3>[];
    for (var i = 0; i < count; i++) {
      final a = (seed * 0.61803 + i / math.max(1, count)) * 2 * math.pi;
      final r = i == 0 ? 0.0 : spread;
      final p = body + (side * math.cos(a) + other * math.sin(a)) * r;
      final d = p.normalized();
      out.add(d * ground(d));
    }
    return out;
  }
}
