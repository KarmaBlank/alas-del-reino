import 'package:alas_del_reino/features/sky/domain/wind_wisps.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  final center = Vector3(0, 2500, 0);
  final wind = Vector3(1, 0, 0.35);

  test('los hilos nacen cerca del viajero y no todos a la vez', () {
    final wisps = WindWisps();
    wisps.update(0, center, wind);
    final first = wisps.active(0);
    expect(first.every((w) => w.xyz.distanceTo(center) < 9), isTrue);
    // Escalonados: algunos todavía no se ven (edad < 0).
    expect(first.where((w) => w.w < 0).length, greaterThan(0));
  });

  test('cada hilo vive, descansa y vuelve a nacer', () {
    final wisps = WindWisps(count: 1);
    var seen = 0, reborn = 0;
    var last = -1.0;
    for (var t = 0.0; t < 30; t += 0.1) {
      wisps.update(t, center, wind);
      final age = wisps.active(t).single.w;
      if (age >= 0 && age <= 1) seen++;
      if (age < last) reborn++;
      last = age;
    }
    expect(seen, greaterThan(50));
    expect(reborn, greaterThan(2));
  });

  test('si el viajero se va lejos, renacen junto a él', () {
    final wisps = WindWisps();
    wisps.update(0, center, wind);
    final away = Vector3(40, 2500, 0);
    wisps.update(0.1, away, wind);
    expect(wisps.active(0.1).every((w) => w.xyz.distanceTo(away) < 9), isTrue);
  });
}
