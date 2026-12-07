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
  /// Compacto (§2.1): todo a ≤ 6 u del armero y del estandarte.
  Vector3 get rack => center.clone();
  Vector3 get dummyA => center + side * 2.5;
  Vector3 get dummyB => center - side * 2.5;
  Vector3 get armDummy => center + forward * 3.5;
  Vector3 get target => center - forward * 5.5;
}

/// El claro de práctica: determinista por la semilla, en tierra firme, de
/// poca pendiente y sin escenografía cerca (§2). Dart puro: lo que sabe
/// del mundo entra por funciones.
abstract final class PracticeClearing {
  static const minDistance = 12.0, maxDistance = 24.0;
  static const clearRadius = 6.0;

  /// Pendiente máxima (tangente de 15°).
  static final maxSlope = math.tan(15 * math.pi / 180);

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

  /// El claro cerca de [start]: de los candidatos en tierra con
  /// pendiente < 15° a [clearRadius], **el más plano a la vista** desde
  /// el inicio (sin una loma en medio); si ninguno está a la vista, el
  /// más plano; si ninguno sirve, el inicio. A igual pendiente, el
  /// primero. La escenografía no pone nada en él (`SceneryKeepout`).
  /// [surface]: radio del suelo en una dirección; [water]: si es agua.
  static ClearingLayout find({
    required Vector3 start,
    required int seed,
    required double Function(Vector3 dir) surface,
    required bool Function(Vector3 dir) water,
  }) {
    final ok = [
      for (final dir in candidates(start, seed))
        if (!water(dir)) (dir, slopeAt(dir, surface)),
    ].where((c) => c.$2 <= maxSlope).toList();
    Vector3? best(Iterable<(Vector3, double)> cs) {
      (Vector3, double)? b;
      for (final c in cs) {
        // Por pasos de 1°: casi igual de plano cuenta igual (gana el
        // primero, determinista).
        if (b == null || _deg(c.$2) < _deg(b.$2)) b = c;
      }
      return b?.$1;
    }

    final dir = best(ok.where((c) => inSight(start, c.$1, surface))) ??
        best(ok);
    if (dir != null) return layout(dir * surface(dir), start);
    return layout(start.clone(), start);
  }

  /// Desde los ojos en [start] ([eye] u sobre el suelo) se ve el armero
  /// del claro en [dir] (a [eye] u sobre su suelo): ningún punto del
  /// terreno entre los dos tapa la línea.
  static bool inSight(
    Vector3 start,
    Vector3 dir,
    double Function(Vector3 dir) surface, {
    double eye = 0.45,
  }) {
    final from = start + start.normalized() * eye;
    final to = dir * (surface(dir) + eye);
    for (var i = 1; i < 12; i++) {
      final p = from + (to - from) * (i / 12);
      final d = p.normalized();
      if (surface(d) > p.length) return false;
    }
    return true;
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

  static int _deg(double tan) => (math.atan(tan) * 180 / math.pi).floor();

  /// La pendiente (tangente) más fuerte del claro: 8 direcciones, a 3 y
  /// a [clearRadius] u del centro.
  static double slopeAt(Vector3 dir, double Function(Vector3) surface) {
    final h0 = surface(dir);
    var e1 = dir.cross(Vector3(0, 1, 0));
    if (e1.length2 < 1e-6) e1 = dir.cross(Vector3(1, 0, 0));
    e1.normalize();
    final e2 = dir.cross(e1)..normalize();
    var worst = 0.0;
    for (var k = 0; k < 8; k++) {
      final a = k * math.pi / 4;
      final e = e1 * math.cos(a) + e2 * math.sin(a);
      for (final r in [3.0, clearRadius]) {
        final d = (dir + e * (r / h0)).normalized();
        worst = math.max(worst, (surface(d) - h0).abs() / r);
      }
    }
    return worst;
  }
}
