import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../player/domain/traveler_body.dart';

/// Un volumen que la hoja puede tocar: el segmento [a]–[b] engordado
/// [radius] (cápsula). Un tronco en pie va de la base a la copa; un
/// arbusto, del suelo a su alto; un tronco caído, de punta a punta.
typedef BladeTarget = ({Vector3 a, Vector3 b, double radius});

/// Dónde tocó la hoja (`combate.md` §19, `recursos.md` §5.14).
class BladeHit {
  const BladeHit({
    required this.k,
    required this.sweep,
    required this.point,
    required this.along,
  });

  /// Qué fracción del tramo del paso había barrido (0–1) al tocar.
  final double k;

  /// El barrido del hacha al tocar (rad, como [ChopPose.sweep]).
  final double sweep;

  /// El punto de la superficie del blanco donde entró el filo.
  final Vector3 point;

  /// Cuánto del eje del blanco, desde [BladeTarget.a] (u): en un tronco
  /// en pie, la altura del corte sobre su base.
  final double along;
}

/// La hoja del hacha como volumen (`combate.md` §19, pedido del dueño
/// 2026-12-13: «el filo del hacha tiene su volumen y pega solo donde
/// toca»). Antes el tajo era un área: un arco de ±75° evaluado una vez en
/// el impacto (`ToolSweep`). Ahora la hoja es una **cápsula** que sigue
/// el barrido de la animación ([ChopSwing]): radial al cuerpo, de
/// [inner] a [outer] del eje, a la altura del tajo, y gira con el
/// barrido. Cada paso fijo se barre del ángulo del paso anterior al de
/// ahora en subpasos de ≤ [maxStepAngle] (un tajo rápido no atraviesa
/// un tronco fino) y el primer contacto gana. Dart puro.
class ChopBlade {
  ChopBlade({
    required this.center,
    required Vector3 up,
    required Vector3 forward,
    required this.height,
  }) : up = up.normalized(),
       forward = _flat(forward, up.normalized()) {
    // Como la cámara y el combate (`HandView`, `_bladeWorld`): derecha =
    // arriba × adelante. Al revés quedaba espejado y la muesca salía a la
    // izquierda (dueño, 2026-12-13).
    right = this.up.cross(this.forward)..normalize();
  }

  /// Centro del cuerpo físico del viajero.
  final Vector3 center;
  final Vector3 up;

  /// El frente del tajo (barrido 0), en el plano del suelo.
  final Vector3 forward;

  /// La derecha del viajero (barrido +: atrás a la derecha).
  late final Vector3 right;

  /// Altura de la hoja sobre los pies (u).
  final double height;

  /// Del eje del cuerpo: donde empieza la parte que corta (la mano y el
  /// mango cerca de la cabeza) y la punta del filo (u).
  static const inner = 0.3, outer = 0.72;

  /// Medio grosor de la cabeza del hacha (u).
  static const thickness = 0.05;

  /// Lo más que gira la hoja entre dos pruebas (rad, ~3,4°: a 0,72 u del
  /// eje son 4 cm; el tronco más fino mide ~6).
  static const maxStepAngle = 0.06;

  static Vector3 _flat(Vector3 f, Vector3 up) {
    final v = f - up * f.dot(up);
    if (v.length2 > 1e-10) return v.normalized();
    return up.cross(up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0))
      ..normalize();
  }

  /// La hoja con el barrido [sweep]: de [inner] a [outer] por el rumbo
  /// del brazo, a [height] sobre los pies.
  (Vector3, Vector3) segment(double sweep) {
    final dir = forward * math.cos(sweep) + right * math.sin(sweep);
    final mid = center + up * (height - TravelerBody.feetBelowCenter);
    return (mid + dir * inner, mid + dir * outer);
  }

  /// El primer contacto al barrer de [from] a [to] (rad) contra
  /// [target]; null si no lo toca. Prueba el comienzo, cada subpaso y el
  /// final.
  BladeHit? sweepTo(double from, double to, BladeTarget target) {
    final n = math.max(1, ((to - from).abs() / maxStepAngle).ceil());
    return sweepPath([
      for (var i = 0; i <= n; i++)
        (
          k: i / n,
          sweep: from + (to - from) * i / n,
          seg: segment(from + (to - from) * i / n),
        ),
    ], target);
  }

  /// Cuántas pruebas hacen falta para barrer de [from] a [to] (rad).
  static int stepsFor(double from, double to) =>
      math.max(1, ((to - from).abs() / maxStepAngle).ceil());

  /// Como [sweepTo], con la hoja dada pose por pose (dueño, 2026-12-15:
  /// «todavía está por aproximación»): [path] es el filo de verdad del
  /// hacha en la mano en cada prueba (`CampController._filoAt`), no un
  /// segmento ideal alrededor del eje. El primer contacto gana.
  BladeHit? sweepPath(
    List<({double k, double sweep, (Vector3, Vector3) seg})> path,
    BladeTarget target, {
    double edge = thickness,
  }) {
    for (final p in path) {
      final (a, b) = p.seg;
      final (onBlade, onTarget, along) =
          closestSegments(a, b, target.a, target.b);
      final gap = onBlade - onTarget;
      final d = gap.length;
      if (d > target.radius + edge) continue;
      // El punto de la superficie que mira a la hoja.
      final Vector3 out;
      if (d > 1e-6) {
        out = gap / d;
      } else {
        // La hoja pasa por el eje: el lado que mira al viajero.
        final back = center - onTarget;
        out = back - up * back.dot(up);
        if (out.length2 < 1e-10) out.setFrom(-forward);
        out.normalize();
      }
      return BladeHit(
        k: p.k,
        sweep: p.sweep,
        point: onTarget + out * target.radius,
        along: along,
      );
    }
    return null;
  }

  /// Los puntos más cercanos entre [p1]–[q1] y [p2]–[q2], y cuánto del
  /// segundo (u desde [p2]).
  static (Vector3, Vector3, double) closestSegments(
    Vector3 p1,
    Vector3 q1,
    Vector3 p2,
    Vector3 q2,
  ) {
    final d1 = q1 - p1, d2 = q2 - p2, r = p1 - p2;
    final a = d1.length2, e = d2.length2, f = d2.dot(r);
    double s, t;
    if (a < 1e-12 && e < 1e-12) {
      s = t = 0;
    } else if (a < 1e-12) {
      s = 0;
      t = (f / e).clamp(0.0, 1.0);
    } else {
      final c = d1.dot(r);
      if (e < 1e-12) {
        t = 0;
        s = (-c / a).clamp(0.0, 1.0);
      } else {
        final b = d1.dot(d2);
        final denom = a * e - b * b;
        s = denom > 1e-12 ? ((b * f - c * e) / denom).clamp(0.0, 1.0) : 0;
        t = (b * s + f) / e;
        if (t < 0) {
          t = 0;
          s = (-c / a).clamp(0.0, 1.0);
        } else if (t > 1) {
          t = 1;
          s = ((b - c) / a).clamp(0.0, 1.0);
        }
      }
    }
    return (p1 + d1 * s, p2 + d2 * t, t * math.sqrt(e));
  }
}
