import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// El chorro del balde (`water.md` §12.12): el agua sale de la boca
/// inclinada, cae en una parábola hasta donde se echa y recién al llegar
/// moja (el charco nace donde cae el chorro, no al hacer clic). Dart puro.
abstract final class PourArc {
  /// Desde el clic hasta que el agua asoma por la boca (s): el balde ya
  /// pasó la mitad de su inclinación (`HangPose.tilt`).
  static const delay = 0.14;

  /// Cuánto tiempo sigue saliendo agua (s): el balde vuelve después. Es
  /// lo más que tarda en caer ([fallTime]): así hay un momento en que el
  /// chorro va entero de la boca al suelo.
  static const flow = 0.6;

  /// Gravedad del chorro (u/s²).
  static const gravity = 9.0;

  /// Lo que tarda el agua en caer de la boca al suelo, [drop] u más abajo
  /// (entre 0,12 y 0,6 s: de cerca se ve igual que cae).
  static double fallTime(double drop) =>
      math.sqrt(2 * drop.abs().clamp(0.05, 20.0) / gravity).clamp(0.12, 0.6);

  /// Cuándo toca el suelo la punta del chorro (s desde el clic).
  static double landAt(double fall) => delay + fall;

  /// Cuándo termina todo (s desde el clic): la cola ya cayó.
  static double endAt(double fall) => delay + flow + fall;

  /// El tramo del chorro a [t] s del clic, como fracciones de la curva
  /// (0 boca, 1 suelo): de la cola a la punta. Vacío (cola = punta) antes
  /// de salir y después de caer.
  static (double tail, double head) span(double t, double fall) {
    final head = ((t - delay) / fall).clamp(0.0, 1.0);
    final tail = ((t - delay - flow) / fall).clamp(0.0, 1.0);
    return (tail, head);
  }

  /// El punto [s] (0..1) del chorro de [mouth] a [land] con el arriba
  /// [up]: sale casi de lado y cae cada vez más parado (lo de lado avanza
  /// parejo, lo de arriba abajo crece con s²).
  static Vector3 point(Vector3 mouth, Vector3 land, Vector3 up, double s) {
    final u = up.normalized();
    final d = land - mouth;
    final drop = d.dot(u);
    final side = d - u * drop;
    return mouth + side * s + u * (drop * s * s);
  }

  /// Radio del chorro al llegar al suelo (u).
  static const landRadius = 0.03;

  /// El grosor del chorro (radio, u) en [s]: en la boca, lo que mide la
  /// boca que se ve [mouth] × 0,7 (en 1.ª persona el balde de la vista está
  /// pegado al ojo y es chico en el mundo); abajo, [landRadius].
  static double radius(double s, double mouth) {
    final k = s.clamp(0.0, 1.0);
    final m = mouth * 0.7;
    return m + (landRadius - m) * math.sqrt(k);
  }

  /// En las fotos el chorro se queda a media caída: así se ve entero.
  static double heldAt(double fall) => delay + flow;
}
