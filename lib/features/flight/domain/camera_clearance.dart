import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// La cámara de 3.ª persona no entra en rocas, troncos ni lomas
/// (`primera_persona.md` §3.1): se acerca al viajero hasta lo primero
/// que tapa. Dart puro.
abstract final class CameraClearance {
  /// Muestras a lo largo del brazo de la cámara.
  static const samples = 8;

  /// Cuánto del brazo de [pivot] a [eye] queda libre (0–1): la última
  /// muestra antes de la primera que [blocked] dice tapada, con un
  /// margen de media muestra. 1 si nada tapa.
  static double reach(
    Vector3 pivot,
    Vector3 eye,
    bool Function(Vector3 p) blocked,
  ) {
    final arm = eye - pivot;
    for (var i = 1; i <= samples; i++) {
      final k = i / samples;
      if (blocked(pivot + arm * k)) {
        return ((i - 1.5) / samples).clamp(0.0, 1.0);
      }
    }
    return 1;
  }

  /// Como [reach], pero continuo (`primera_persona.md` §3.1, 2026-12-09):
  /// entre la última muestra libre y la primera tapada busca el borde por
  /// bisección, y deja [margin] del brazo antes. Con [reach] el resultado
  /// saltaba de a 1/8 del brazo y, en un hoyo (el suelo detrás del
  /// viajero), la cámara temblaba de un salto al otro cada cuadro.
  ///
  /// [maxStep] (u): si se da, más muestras para que ninguna quede a más
  /// de eso de la otra (bajo tierra una pared fina de cueva cabía entre
  /// dos de las 8, `cuevas_v2.md` §7).
  static double reachFine(
    Vector3 pivot,
    Vector3 eye,
    bool Function(Vector3 p) blocked, {
    double margin = 0.5 / samples,
    double? maxStep,
  }) {
    final arm = eye - pivot;
    final n = maxStep == null
        ? samples
        : math.max(samples, (arm.length / maxStep).ceil());
    for (var i = 1; i <= n; i++) {
      final k = i / n;
      if (!blocked(pivot + arm * k)) continue;
      var free = (i - 1) / n, hit = k;
      for (var n = 0; n < 8; n++) {
        final m = (free + hit) / 2;
        if (blocked(pivot + arm * m)) {
          hit = m;
        } else {
          free = m;
        }
      }
      return (free - margin).clamp(0.0, 1.0);
    }
    return 1;
  }

  /// Cuánto del brazo se usa ahora, desde [prev], si lo libre es [free]:
  /// se acerca al instante y se vuelve a alejar suave ([outRate] por s).
  /// Así no se arma un vaivén entre lo que tapa y lo que no.
  static double follow(double prev, double free, double dt,
      {double outRate = 4}) {
    if (free <= prev) return free;
    return prev + (free - prev) * (1 - math.exp(-outRate * dt));
  }

  /// Bajo el suelo (`pesca_y_cocina.md` §4.2.12): el ojo de 3.ª se acerca
  /// a [pivot] por la línea de vista (85 %, 70 %… hasta 25 % del brazo)
  /// hasta el primer punto sobre el suelo ([above]); null si ninguno lo
  /// está (entonces se sube en vertical, como antes). Al pie de un
  /// barranco subirla la dejaba en la cima, lejos y alta.
  static Vector3? pullIn(
    Vector3 pivot,
    Vector3 eye,
    bool Function(Vector3 p) above,
  ) {
    for (var k = 0.85; k > 0.2; k -= 0.15) {
      final c = pivot + (eye - pivot) * k;
      if (above(c)) return c;
    }
    return null;
  }
}
