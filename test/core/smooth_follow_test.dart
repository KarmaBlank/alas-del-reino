import 'dart:math' as math;

import 'package:alas_del_reino/core/math/smooth_follow.dart';
import 'package:flutter_test/flutter_test.dart';

/// `camera.md` §8: la cámara montada no tiembla.
void main() {
  /// Corre [seconds] s a [fps] siguiendo [f] y devuelve el error máximo
  /// (valor − f) después de [settle] s.
  (double, double) run(
    double Function(double t) f, {
    double fps = 60,
    double seconds = 6,
    double settle = 2,
    SmoothFollow? sf,
  }) {
    final s = sf ?? SmoothFollow();
    final dt = 1 / fps;
    var lo = double.infinity, hi = -double.infinity;
    for (var i = 0; i <= seconds * fps; i++) {
      final t = i * dt;
      final v = s.step(dt, f(t));
      if (t >= settle) {
        final e = v - f(t);
        lo = math.min(lo, e);
        hi = math.max(hi, e);
      }
    }
    return (lo, hi);
  }

  test('una pendiente se sigue sin atraso', () {
    // Subiendo una loma: 3,6 u/s hacia arriba (12 u/s con 30 %).
    final (lo, hi) = run((t) => 3.6 * t, settle: 3);
    expect(lo.abs(), lessThan(0.02));
    expect(hi.abs(), lessThan(0.02));
  });

  test('el rebote de los pasos casi no pasa: un balanceo leve', () {
    // Pasos a 3 Hz de ±0,1 u sobre una pendiente.
    double f(double t) => 2 * t + 0.1 * math.sin(2 * math.pi * 3 * t);
    final s = SmoothFollow();
    final dt = 1 / 60;
    var lo = double.infinity, hi = -double.infinity;
    for (var i = 0; i <= 6 * 60; i++) {
      final t = i * dt;
      final v = s.step(dt, f(t));
      if (t >= 2) {
        // Lo que queda del rebote: el valor contra la pendiente sola.
        final e = v - 2 * t;
        lo = math.min(lo, e);
        hi = math.max(hi, e);
      }
    }
    expect((hi - lo) / 2, lessThan(0.02)); // ≤ 20 % de ±0,1
  });

  test('facetas rápidas (8 Hz) casi no se ven', () {
    double f(double t) => 0.05 * (2 * ((8 * t) % 1) - 1).abs();
    final s = SmoothFollow();
    var lo = double.infinity, hi = -double.infinity;
    for (var i = 0; i <= 360; i++) {
      final v = s.step(1 / 60, f(i / 60));
      if (i > 120) {
        lo = math.min(lo, v);
        hi = math.max(hi, v);
      }
    }
    expect(hi - lo, lessThan(0.05 * 0.15));
  });

  test('da casi lo mismo a 30 y a 144 cuadros por segundo', () {
    double f(double t) => 2 * t + 0.1 * math.sin(2 * math.pi * 3 * t);
    final a = SmoothFollow(), b = SmoothFollow();
    for (var i = 0; i < 30 * 3; i++) {
      a.step(1 / 30, f((i + 1) / 30));
    }
    for (var i = 0; i < 144 * 3; i++) {
      b.step(1 / 144, f((i + 1) / 144));
    }
    expect(a.value, closeTo(b.value, 0.02));
  });

  test('nunca se aparta más del tope; un salto grande la recoloca', () {
    final s = SmoothFollow(maxLag: 0.2);
    s.reset(0);
    for (var i = 0; i < 60; i++) {
      final v = s.step(1 / 60, i < 30 ? 0 : 1.5);
      expect((v - (i < 30 ? 0 : 1.5)).abs(), lessThanOrEqualTo(0.2 + 1e-9));
    }
    s.step(1 / 60, 50);
    expect(s.value, 50);
  });
}
