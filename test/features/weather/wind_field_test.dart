import 'package:alas_del_reino/features/weather/domain/weather_field.dart';
import 'package:alas_del_reino/features/weather/domain/wind_field.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  final here = Vector3(12500, 0, 0);

  // Cuántos segundos de [seconds] hay ráfaga (> 0,1) en [p] con [base].
  double gustyShare(Vector3 p, double base, {double seconds = 6000}) {
    var on = 0;
    var n = 0;
    for (var t = 0.0; t < seconds; t += 0.5, n++) {
      if (WindField.gustAt(p, t, base) > 0.1) on++;
    }
    return on / n;
  }

  test('pocas ráfagas en calma (§11.7); seguidas en tormenta', () {
    final calm = gustyShare(here, 0);
    final breeze = gustyShare(here, 0.3);
    final storm = gustyShare(here, 1);
    expect(calm, lessThan(0.1));
    expect(calm, greaterThan(0.01));
    expect(breeze, greaterThan(calm));
    expect(storm, greaterThan(breeze * 2));
    expect(storm, greaterThan(0.2));
  });

  test('con mal tiempo, más fuertes', () {
    double strongest(double base) {
      var best = 0.0;
      for (var t = 0.0; t < 3000; t += 0.25) {
        final g = WindField.gustAt(here, t, base);
        if (g > best) best = g;
      }
      return best;
    }

    expect(strongest(1), greaterThan(strongest(0.3)));
    expect(strongest(1), lessThanOrEqualTo(1));
  });

  test('una ráfaga sube, llega a su cumbre y baja sin saltos', () {
    var prev = 0.0;
    var maxJump = 0.0;
    for (var t = 0.0; t < 2000; t += 0.05) {
      final g = WindField.gustAt(here, t, 0.8);
      maxJump = (g - prev).abs() > maxJump ? (g - prev).abs() : maxJump;
      prev = g;
    }
    expect(maxJump, lessThan(0.1));
  });

  test('el frente avanza con el viento', () {
    // Lo que pasa aquí pasa 80 u más adelante 10 s después.
    final ahead = here + WindField.direction * 80;
    for (var t = 100.0; t < 400; t += 1.3) {
      expect(
        WindField.gustAt(ahead, t + 80 / WindField.frontSpeed, 0.9),
        // Vector3 guarda en float32: a 12 500 u del centro, ~1e-3 s.
        closeTo(WindField.gustAt(here, t, 0.9), 1e-3),
      );
    }
  });

  test('de costado cubre franjas, no todo', () {
    final f = WindField.front(3, 1)!;
    var inside = 0;
    for (var s = 0.0; s < WindField.sidePeriod; s += 1) {
      if (f.lateral(s) > 0.5) inside++;
    }
    expect(inside, greaterThan(20));
    expect(inside, lessThan(WindField.sidePeriod));
  });

  test('determinista (coop): la misma semilla, el mismo viento', () {
    for (final t in [10.0, 777.0, 4321.5]) {
      expect(WindField.gustAt(here, t, 0.6, seed: 5),
          WindField.gustAt(here, t, 0.6, seed: 5));
    }
  });

  test('los frentes cercanos incluyen la ráfaga del jugador', () {
    for (var t = 0.0; t < 3000; t += 3.7) {
      final g = WindField.gustAt(here, t, 0.9);
      if (g <= 0) continue;
      final fronts = WindField.frontsNear(here, t, 0.9);
      final tau = WindField.frontTime(here, t);
      final side = here.dot(WindField.sideAxis);
      final best = fronts
          .map((f) => f.at(tau, side))
          .fold(0.0, (a, b) => a > b ? a : b);
      expect(best, closeTo(g, 1e-9));
    }
  });

  test('el fondo sigue al clima y a veces sopla con sol', () {
    final storm = WeatherField.fromIntensity(1);
    final clear = WeatherField.fromIntensity(0);
    expect(WindField.baseAt(storm, here, 0), 1);
    var windyClear = 0, calmClear = 0;
    for (var i = 0; i < 400; i++) {
      final p = Vector3(12500, i * 397.0, i * 211.0);
      final b = WindField.baseAt(clear, p, i * 300.0);
      if (b > 0.3) windyClear++;
      if (b < 0.15) calmClear++;
    }
    expect(windyClear, greaterThan(10));
    expect(calmClear, greaterThan(100));
    expect(WindField.sample(storm, here, 0).label, 'tormenta');
  });
}
