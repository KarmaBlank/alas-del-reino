import 'package:vector_math/vector_math.dart';

import '../../player/domain/traveler_body.dart';

/// El imán de los objetos sueltos (`recursos.md` §6.2, pedido del dueño
/// 2026-12-09: «paso por encima y no los puedo agarrar»). Se mide contra
/// el **cuerpo** del viajero (un segmento de los pies al pecho), no contra
/// su centro: así lo que está en el suelo, rodando, en una pendiente o
/// medio enterrado se recoge igual al pasar por encima o al lado. La
/// posición del objeto es **la que se ve** (la de su caída, §6.1), no
/// donde lo soltó el anfitrión. Dart puro.
abstract final class DropMagnet {
  /// A esta distancia del cuerpo se recoge.
  static const pickRadius = 0.3;

  /// A esta distancia empieza a volar hacia el pecho.
  static const pullRadius = 0.6;

  /// Distancia de [item] al cuerpo del viajero con centro [center] y
  /// "arriba" [up]: al segmento de los pies (un poco hundidos, por la
  /// pendiente) al pecho.
  static double distance(Vector3 item, Vector3 center, Vector3 up) {
    final a = center - up * (TravelerBody.feetBelowCenter + 0.04);
    final b = center + up * TravelerBody.chestAboveCenter;
    final ab = b - a;
    final t = ((item - a).dot(ab) / ab.length2).clamp(0.0, 1.0);
    return (a + ab * t).distanceTo(item);
  }

  /// Cuánto tira (0 lejos, 1 pegado al cuerpo).
  static double pull(double distance) =>
      (1 - distance / pullRadius).clamp(0.0, 1.0);

  static bool picks(double distance) => distance <= pickRadius;
}
