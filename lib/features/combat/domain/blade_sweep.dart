import 'package:vector_math/vector_math.dart';

/// El tajo del jugador se resuelve por contacto (`combate.md` §18.8): la
/// hoja visible, extendida a su alcance de juego, barre entre dos pasos y
/// toca o no la esfera del blanco. Dart puro.
abstract final class BladeSweep {
  /// Dónde empieza la hoja en el rayo de la mano (u desde el ojo).
  static const near = 0.35;

  /// Grosor de la hoja (radio, u).
  static const thickness = 0.08;

  /// Posiciones intermedias entre un paso y el siguiente.
  static const substeps = 4;

  /// La hoja en el mundo: de `eye + hand * near` a `eye + tip * reach`
  /// ([hand] y [tip]: direcciones desde el ojo, normalizadas).
  static (Vector3, Vector3) segment(
    Vector3 eye,
    Vector3 hand,
    Vector3 tip,
    double reach,
  ) =>
      (eye + hand * near, eye + tip * reach);

  /// El primer contacto del barrido de la hoja (de [hand0]/[tip0] a
  /// [hand1]/[tip1]) con la esfera [center]/[radius]: el punto de la hoja
  /// más cercano al centro, o null si no llega.
  static Vector3? sweep({
    required Vector3 eye,
    required Vector3 hand0,
    required Vector3 tip0,
    required Vector3 hand1,
    required Vector3 tip1,
    required double reach,
    required Vector3 center,
    required double radius,
  }) {
    final h = Vector3.zero(), t = Vector3.zero();
    for (var i = 0; i <= substeps; i++) {
      final k = i / substeps;
      _lerpDir(hand0, hand1, k, h);
      _lerpDir(tip0, tip1, k, t);
      final (a, b) = segment(eye, h, t, reach);
      final p = closestOnSegment(a, b, center);
      if (p.distanceTo(center) <= radius + thickness) return p;
    }
    return null;
  }

  static void _lerpDir(Vector3 a, Vector3 b, double k, Vector3 out) {
    out.setValues(
      a.x + (b.x - a.x) * k,
      a.y + (b.y - a.y) * k,
      a.z + (b.z - a.z) * k,
    );
    if (out.length2 < 1e-12) {
      out.setFrom(b);
    }
    out.normalize();
  }

  /// El punto de [a]–[b] más cercano a [p].
  static Vector3 closestOnSegment(Vector3 a, Vector3 b, Vector3 p) {
    final ab = b - a;
    final len2 = ab.length2;
    if (len2 < 1e-12) return a.clone();
    final k = ((p - a).dot(ab) / len2).clamp(0.0, 1.0);
    return a + ab * k;
  }
}
