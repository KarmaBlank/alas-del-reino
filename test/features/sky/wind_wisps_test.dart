import 'package:alas_del_reino/features/sky/domain/breeze.dart';
import 'package:alas_del_reino/features/sky/domain/wind_wisps.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  final center = Vector3(0, 2500, 0);
  final wind = Vector3(1, 0, 0.35);
  // Un poco después de empezar la primera brisa (`Breeze`).
  final (start, length) = Breeze.window(0);
  final inBreeze = start + length * 0.3;

  test('en la brisa, los hilos nacen cerca del viajero y no todos a la vez',
      () {
    final wisps = WindWisps();
    wisps.update(inBreeze, center, wind);
    final first = wisps.active(inBreeze);
    expect(first.every((w) => w.xyz.distanceTo(center) < 9), isTrue);
    // Escalonados: algunos todavía no se ven (edad < 0).
    expect(first.where((w) => w.w < 0).length, greaterThan(0));
  });

  /// Cuántos hilos empiezan a verse entre [from] y [to] (s).
  int births(double from, double to) {
    final wisps = WindWisps();
    var n = 0;
    for (var t = from; t < to; t += 1 / 30) {
      wisps.update(t, center, wind);
      n += wisps.takeBirths().length;
    }
    return n;
  }

  test('nacen sobre todo con la brisa; en calma, pocos', () {
    final (s1, _) = Breeze.window(1);
    // La calma entre la primera brisa y la segunda: al menos 16 s.
    final calm = births(start + length + 1, s1 - 1) / (s1 - start - length - 2);
    final breeze = births(start, start + length) / length;
    expect(breeze, greaterThan(0.8));
    expect(calm, lessThan(0.35));
    expect(breeze, greaterThan(calm * 3));
  });

  test('la ráfaga puede venir de afuera (el clima)', () {
    int count(double gust) {
      final wisps = WindWisps();
      var n = 0;
      for (var t = 0.0; t < 20; t += 1 / 30) {
        wisps.update(t, center, wind, breeze: gust);
        n += wisps.takeBirths().length;
      }
      return n;
    }

    expect(count(1), greaterThan(count(0) * 3));
  });

  test('si el viajero se va lejos, renacen junto a él', () {
    final wisps = WindWisps();
    wisps.update(inBreeze, center, wind);
    final away = Vector3(40, 2500, 0);
    wisps.update(inBreeze + 0.1, away, wind);
    expect(
        wisps.active(inBreeze + 0.1).every((w) => w.xyz.distanceTo(away) < 9),
        isTrue);
  });
}
