import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Dónde va cada pieza del claro de práctica (`tutorial_combate.md` §2).
class ClearingLayout {
  ClearingLayout(this.center, this.forward, this.up);

  /// Centro (el armero), hacia dónde mira (el inicio) y el arriba.
  final Vector3 center, forward, up;

  Vector3 get side => up.cross(forward)..normalize();

  /// Las piezas, con los pies al ras del centro (el que pone el mundo
  /// las baja o sube al suelo).
  Vector3 get rack => center.clone();
  Vector3 get dummyA => center + side * 3;
  Vector3 get dummyB => center - side * 3;
  Vector3 get armDummy => center + forward * 4;
  Vector3 get target => center - forward * 12;
}

/// El claro de práctica: determinista por la semilla, en tierra firme, de
/// poca pendiente y sin escenografía cerca (§2). Dart puro: lo que sabe
/// del mundo entra por funciones.
abstract final class PracticeClearing {
  static const minDistance = 12.0, maxDistance = 24.0;
  static const clearRadius = 6.0;

  /// Pendiente máxima (tangente de 15°).
  static final maxSlope = math.tan(15 * math.pi / 180);

  /// En `--prueba`: a esto al costado de la fogata del kit.
  static const besideFire = 6.0;

  /// Un número de 0 a 1 de la semilla (el ángulo de partida).
  static double _hash01(int seed) {
    var x = (seed * 0x9E3779B1 + 0x7F4A7C15) & 0xFFFFFFFF;
    x ^= x >> 15;
    x = (x * 0x2C1B3C6D) & 0xFFFFFFFF;
    x ^= x >> 12;
    return (x & 0xFFFFFF) / 0x1000000;
  }

  /// Los candidatos, en orden: anillos de 12 a 24 u, 8 por anillo, desde
  /// un ángulo que sale de la semilla.
  static List<Vector3> candidates(Vector3 start, int seed) {
    final up = start.normalized();
    final r = start.length;
    var e1 = up.cross(Vector3(0, 1, 0));
    if (e1.length2 < 1e-6) e1 = up.cross(Vector3(1, 0, 0));
    e1.normalize();
    final e2 = up.cross(e1)..normalize();
    final a0 = _hash01(seed) * 2 * math.pi;
    return [
      for (var d = minDistance; d <= maxDistance; d += 4)
        for (var k = 0; k < 8; k++)
          (up +
                  (e1 * math.cos(a0 + k * math.pi / 4) +
                          e2 * math.sin(a0 + k * math.pi / 4)) *
                      (d / r))
              .normalized(),
    ];
  }

  /// El claro cerca de [start]: el primer candidato en tierra, con
  /// pendiente < 15° y sin escenografía a [clearRadius]; si ninguno está
  /// vacío, el de menos cosas; si ninguno sirve, el inicio.
  /// [surface]: radio del suelo en una dirección; [water]: si es agua;
  /// [objectsNear]: cuántas cosas de la escenografía hay a 6 u de un
  /// punto.
  static ClearingLayout find({
    required Vector3 start,
    required int seed,
    required double Function(Vector3 dir) surface,
    required bool Function(Vector3 dir) water,
    required int Function(Vector3 at) objectsNear,
  }) {
    Vector3? best;
    var bestCount = 1 << 30;
    for (final dir in candidates(start, seed)) {
      if (water(dir) || !_gentle(dir, surface)) continue;
      final at = dir * surface(dir);
      final n = objectsNear(at);
      if (n < bestCount) {
        bestCount = n;
        best = at;
        if (n == 0) break;
      }
    }
    final c = best ?? start.clone();
    return layout(c, start);
  }

  /// Las piezas alrededor de [center], el armero mirando a [toward].
  static ClearingLayout layout(Vector3 center, Vector3 toward) {
    final up = center.normalized();
    var f = toward - center;
    f = f - up * f.dot(up);
    if (f.length2 < 1e-8) {
      f = up.cross(Vector3(0, 1, 0));
      if (f.length2 < 1e-8) f = up.cross(Vector3(1, 0, 0));
    }
    f.normalize();
    return ClearingLayout(center, f, up);
  }

  /// La pendiente en un radio de [clearRadius]: 4 muestras alrededor.
  static bool _gentle(Vector3 dir, double Function(Vector3) surface) {
    final h0 = surface(dir);
    var e1 = dir.cross(Vector3(0, 1, 0));
    if (e1.length2 < 1e-6) e1 = dir.cross(Vector3(1, 0, 0));
    e1.normalize();
    final e2 = dir.cross(e1)..normalize();
    for (final e in [e1, -e1, e2, -e2]) {
      final d = (dir + e * (clearRadius / h0)).normalized();
      if ((surface(d) - h0).abs() / clearRadius > maxSlope) return false;
    }
    return true;
  }
}
