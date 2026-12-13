import 'package:alas_del_reino/features/weather/domain/wind_waves.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

// Las olas de la brisa (clima.md §11.7).
void main() {
  const radius = 12500.0;
  final wind = Vector3(3.2, 0, 1.1);
  // Un lugar donde el viento del mundo apunta casi hacia arriba (como el
  // de aparición): ahí el viejo `dot(posición, rumbo)` daba ~0.
  final up = Vector3(0.94, 0.34, 0).normalized();
  final cam = up * radius;

  test('la ola corre a favor del viento a ~5 u/s', () {
    final w = WindWaves()..advance(cam, 100, wind);
    // La cresta más cercana delante de la cámara.
    double crestAt(WindWaves w) {
      var best = 0.0, at = 0.0;
      for (var s = 0.0; s < 20; s += 0.05) {
        final v = WindWaves.valueAt(s, 0, w.phase1, w.phase2, w.phase3);
        if (v > best) {
          best = v;
          at = s;
        }
      }
      return at;
    }

    final a = crestAt(w);
    w.advance(cam, 100.4, wind);
    final b = crestAt(w);
    final speed = (b - a) / 0.4;
    expect(speed, closeTo(WindWaves.w1 / WindWaves.k1, 0.6));
  });

  test('cambia de un lugar a otro del prado (no todo a la vez)', () {
    final w = WindWaves()..advance(cam, 50, wind);
    final values = [
      for (var s = 0.0; s < 30; s += 1) w.at(w.axis * s),
    ];
    final lo = values.reduce((a, b) => a < b ? a : b);
    final hi = values.reduce((a, b) => a > b ? a : b);
    expect(hi - lo, greaterThan(0.3));
    expect(lo, greaterThanOrEqualTo(0));
    expect(hi, lessThanOrEqualTo(1));
  });

  test('moviendo la cámara, la ola de un punto fijo no salta', () {
    final w = WindWaves()..advance(cam, 10, wind);
    final spot = cam + w.axis * 6 + w.side * 3;
    final before = w.at(spot - cam);
    // La cámara anda 8 u de costado y 5 a favor, en el mismo instante.
    var c = cam.clone();
    for (var i = 0; i < 40; i++) {
      c = (c + w.side * 0.2 + w.axis * 0.125).normalized() * radius;
      w.advance(c, 10, wind);
    }
    final after = w.at(spot - c);
    expect((after - before).abs(), lessThan(0.03));
  });

  test('con viento de fondo se nota más; en calma igual corre', () {
    expect(WindWaves.amplitude(0), greaterThan(0.4));
    expect(WindWaves.amplitude(0.7), closeTo(1, 1e-9));
  });
}
