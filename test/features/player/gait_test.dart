import 'package:alas_del_reino/features/audio/domain/sfx_rules.dart';
import 'package:alas_del_reino/features/player/domain/gait.dart';
import 'package:flutter_test/flutter_test.dart';

/// Correr no es caminar rápido (`flight.md`, `audio.md` §10.2).
void main() {
  test('al doble de rapidez, la cadencia sube solo 20–30 %', () {
    final walk = Gait.cycles(2.2), twice = Gait.cycles(4.4);
    expect(twice / walk, inInclusiveRange(1.2, 1.3));
  });

  test('correr (4,2) da menos de 4,5 pasos por segundo', () {
    expect(2 * Gait.cycles(4.2), lessThan(4.5));
  });

  test('la rapidez sale de la zancada: el paso corriendo es ≥ 1,5 × más largo',
      () {
    expect(Gait.stepLength(4.2) / Gait.stepLength(2.2), greaterThan(1.5));
    expect(Gait.swing(4.2), greaterThan(Gait.swing(2.2) * 1.5));
    expect(Gait.swing(2.2), closeTo(0.45, 1e-9));
  });

  test('caminando no cambia y la curva es continua', () {
    expect(Gait.cycles(2), closeTo(1.6, 1e-9));
    expect(Gait.cycles(2.2001), closeTo(Gait.cycles(2.2), 1e-3));
    for (var v = 0.0; v < 8; v += 0.1) {
      expect(Gait.cycles(v + 0.1), greaterThan(Gait.cycles(v)));
    }
  });

  test('las pisadas siguen la misma cadencia que el dibujo', () {
    for (final v in [1.0, 2.2, 4.2, 6.0]) {
      expect(SfxRules.travelerCycles(v), Gait.cycles(v));
    }
  });

  test('corriendo hay fase en el aire; caminando no', () {
    expect(Gait.flight(2.0), 0);
    expect(Gait.flight(4.2), greaterThan(0.2));
  });
}
