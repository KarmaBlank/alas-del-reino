import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Los cuerpos no se atraviesan (`combate.md` §18.10): el jugador (una
/// cápsula vertical de radio [playerRadius]) contra las esferas de una
/// criatura. Dart puro.
abstract final class BodyContact {
  /// Radio del jugador a pie (u) y margen extra para que la cámara (en sus
  /// ojos) nunca entre en la malla.
  static const playerRadius = 0.3, cameraMargin = 0.12;

  /// Cuánto hay que correr al jugador en [me] (en el plano del suelo,
  /// según [up]) para que salga de la esfera [center]/[radius]. Cero si
  /// no la toca o si está muy arriba o abajo (vuela, salta encima).
  /// [fallback]: hacia dónde sale si los centros coinciden.
  static Vector3 push(
    Vector3 me,
    double myRadius,
    Vector3 center,
    double radius,
    Vector3 up, {
    Vector3? fallback,
  }) {
    final off = me - center;
    final h = off.dot(up);
    final reach = radius + myRadius;
    // Por encima o por debajo de la esfera: no hay choque de costado.
    if (h > reach || h < -reach) return Vector3.zero();
    final flat = off - up * h;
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
  }) {
    final total = Vector3.zero();
    final p = me.clone();
    for (var pass = 0; pass < 3; pass++) {
      var moved = false;
      for (final (c, r) in spheres) {
        final d = push(p, myRadius, c, r, up, fallback: fallback);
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
}
