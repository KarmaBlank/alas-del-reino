import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Los cuerpos no se atraviesan (`combate.md` §18.10): el jugador (una
/// cápsula vertical de radio [playerRadius], de los pies a los ojos)
/// contra las esferas de una criatura. Dart puro.
abstract final class BodyContact {
  /// Radio del jugador a pie (u) y margen extra para que la cámara (en sus
  /// ojos) nunca entre en la malla.
  static const playerRadius = 0.3, cameraMargin = 0.12;

  /// La cápsula del viajero desde su centro físico: hasta los pies
  /// ([below]) y hasta los ojos con margen ([above]); así una criatura a
  /// la altura de la cámara también lo empuja.
  static const below = 0.12, above = 0.45;

  /// Las esferas del cuerpo se agrandan esto para cubrir la malla que se
  /// ve (el pelaje, la piel sobre la columna).
  static const visibleScale = 1.15;

  /// Cuánto hay que correr al jugador en [me] (en el plano del suelo,
  /// según [up]) para que salga de la esfera [center]/[radius]. El
  /// jugador es el segmento de [me] − [down] a [me] + [rise] (según [up])
  /// con radio [myRadius]. Cero si no la toca o si está muy arriba o
  /// abajo (vuela, salta encima). [fallback]: hacia dónde sale si los
  /// centros coinciden.
  static Vector3 push(
    Vector3 me,
    double myRadius,
    Vector3 center,
    double radius,
    Vector3 up, {
    Vector3? fallback,
    double down = 0,
    double rise = 0,
  }) {
    final off = me - center;
    final h0 = off.dot(up);
    // El punto del segmento más cercano a la altura de la esfera.
    final h = h0 - down > 0 ? h0 - down : (h0 + rise < 0 ? h0 + rise : 0.0);
    final reach = radius + myRadius;
    // Por encima o por debajo de la esfera: no hay choque de costado.
    if (h > reach || h < -reach) return Vector3.zero();
    final flat = off - up * h0;
    // El radio de la esfera a esa altura (un corte horizontal).
    final r2 = reach * reach - h * h;
    if (r2 <= 0) return Vector3.zero();
    final need = math.sqrt(r2);
    final d = flat.length;
    if (d >= need) return Vector3.zero();
    Vector3 dir;
    if (d > 1e-5) {
      dir = flat / d;
    } else {
      final f = fallback ?? Vector3(1, 0, 0);
      dir = f - up * f.dot(up);
      if (dir.length2 < 1e-10) dir = Vector3(0, 0, 1) - up * up.z;
      dir.normalize();
    }
    return dir * (need - d);
  }

  /// La suma de [push] contra varias esferas, en hasta 3 pasadas (salir de
  /// una puede meterte en otra).
  static Vector3 pushAll(
    Vector3 me,
    double myRadius,
    List<(Vector3, double)> spheres,
    Vector3 up, {
    Vector3? fallback,
    double down = 0,
    double rise = 0,
  }) {
    final total = Vector3.zero();
    final p = me.clone();
    for (var pass = 0; pass < 3; pass++) {
      var moved = false;
      for (final (c, r) in spheres) {
        final d = push(p, myRadius, c, r, up,
            fallback: fallback, down: down, rise: rise);
        if (d.length2 > 0) {
          p.add(d);
          total.add(d);
          moved = true;
        }
      }
      if (!moved) break;
    }
    return total;
  }

  /// Hasta dónde llega un cuerpo desde su [center], medido sobre el suelo
  /// ([up]): la esfera más lejana más su radio (con [visibleScale]). Una
  /// salvaje larga frena a esto del jugador, no a su radio nominal, para
  /// que la cabeza no le pase por encima.
  static double extent(
    Vector3 center,
    Iterable<(Vector3, double)> spheres,
    Vector3 up,
  ) {
    var far = 0.0;
    for (final (c, r) in spheres) {
      final off = c - center;
      final d = (off - up * off.dot(up)).length + r * visibleScale;
      if (d > far) far = d;
    }
    return far;
  }
}
