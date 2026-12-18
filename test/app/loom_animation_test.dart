import 'package:alas_del_reino/app/loom_animation.dart';
import 'package:flutter_test/flutter_test.dart';

/// El telar de la carga a todo el ancho (`mundos.md` §8.4).
void main() {
  test('los hilos van de borde a borde', () {
    expect(LoomAnimation.x(0), 0);
    expect(LoomAnimation.x(1), 1);
  });

  test('en los bordes los hilos todavía ondulan', () {
    // Lo más que se aparta un hilo de su línea en el borde, a lo largo de
    // un rato: al menos un tercio de lo que se aparta en el medio.
    double reach(double u) {
      var most = 0.0;
      for (var t = 0.0; t < 10; t += 0.05) {
        final rest = LoomAnimation.centerY;
        most = (LoomAnimation.y(3, u, t) - rest).abs() > most
            ? (LoomAnimation.y(3, u, t) - rest).abs()
            : most;
      }
      return most;
    }

    expect(reach(0.0), greaterThan(reach(0.5) / 3));
    expect(reach(1.0), greaterThan(reach(0.5) / 3));
  });

  test('la lanzadera cruza casi todo el ancho', () {
    var lo = 1.0, hi = 0.0;
    for (var t = 0.0; t < 10; t += 0.01) {
      final x = LoomAnimation.x(LoomAnimation.shuttleU(t));
      if (x < lo) lo = x;
      if (x > hi) hi = x;
    }
    expect(lo, lessThan(0.05));
    expect(hi, greaterThan(0.95));
  });

  test('los hilos no se salen de la banda del medio', () {
    for (var i = 0; i < LoomAnimation.threads; i++) {
      for (var u = 0.0; u <= 1; u += 0.01) {
        final y = LoomAnimation.y(i, u, 3.7);
        expect(y, inInclusiveRange(0.45, 0.67));
      }
    }
  });
}
