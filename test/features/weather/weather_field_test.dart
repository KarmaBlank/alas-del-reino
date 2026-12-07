import 'package:alas_del_reino/features/weather/domain/weather_field.dart';
import 'package:alas_del_reino/features/weather/domain/weather_state.dart';
import 'package:alas_del_reino/features/weather/domain/weather_tracker.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Reparto de etapas a lo largo de [hours] horas en un punto.
Map<WeatherStage, double> stages(WeatherField f, Vector3 p,
    {double hours = 40, double humidity = 0.6}) {
  final out = {for (final s in WeatherStage.values) s: 0.0};
  const step = 10.0;
  final n = (hours * 3600 / step).round();
  for (var k = 0; k < n; k++) {
    final i = f.intensityAt(p, k * step, humidity: humidity);
    out[WeatherField.stageOf(i)] = out[WeatherField.stageOf(i)]! + 1 / n;
  }
  return out;
}

void main() {
  final p = Vector3(12500, 300, -800);

  test('misma semilla, tiempo y lugar: el mismo clima', () {
    final a = WeatherField(seed: 42), b = WeatherField(seed: 42);
    for (final t in [0.0, 333.3, 5000.0, 123456.0]) {
      expect(a.sample(p, t).intensity, b.sample(p, t).intensity);
      expect(a.sample(p, t).wetness, b.sample(p, t).wetness);
    }
  });

  test('otra semilla, otro clima', () {
    final a = WeatherField(seed: 1), b = WeatherField(seed: 2);
    var diff = 0.0;
    for (var t = 0.0; t < 20000; t += 500) {
      diff += (a.intensityAt(p, t) - b.intensityAt(p, t)).abs();
    }
    expect(diff, greaterThan(1));
  });

  test('pasa por todas las etapas y casi siempre está despejado o nublado',
      () {
    final s = stages(WeatherField(seed: 7), p, humidity: 0.85);
    for (final st in WeatherStage.values) {
      expect(s[st], greaterThan(0.01), reason: '$st: $s');
    }
    expect(s[WeatherStage.clear]! + s[WeatherStage.cloudy]!,
        greaterThan(0.6), reason: '$s');
  });

  test('el desierto no llega a llover', () {
    final s = stages(WeatherField(seed: 7), p, humidity: 0);
    expect(s[WeatherStage.rain]! + s[WeatherStage.storm]!, 0);
  });

  test('los cambios son suaves: en 1 s la intensidad casi no se mueve', () {
    final f = WeatherField(seed: 3);
    for (var t = 0.0; t < 30000; t += 37) {
      expect((f.intensityAt(p, t + 1) - f.intensityAt(p, t)).abs(),
          lessThan(0.01));
    }
  });

  test('en el espacio no hay bordes: a 20 u el clima casi no cambia', () {
    final f = WeatherField(seed: 3);
    final q = p + Vector3(14, 0, 14);
    for (var t = 0.0; t < 30000; t += 211) {
      expect((f.intensityAt(p, t) - f.intensityAt(q, t)).abs(),
          lessThan(0.03));
    }
  });

  test('la tormenta oscurece, cubre, sube las olas y llueve', () {
    final s = WeatherField.fromIntensity(0.95);
    expect(s.stage, WeatherStage.storm);
    expect(s.cloudCover, greaterThan(0.8));
    expect(s.rain, closeTo(1, 0.01));
    expect(s.storm, greaterThan(0.9));
    expect(s.waves, greaterThan(0.9));
    expect(s.gloom, greaterThan(0.9));
    final c = WeatherField.fromIntensity(0);
    expect(c.cloudCover, WeatherField.clearCover);
    expect(c.rain + c.storm + c.waves + c.gloom, 0);
  });

  test('con frío, nieva en vez de llover', () {
    final s = WeatherField.fromIntensity(0.8, temperature: -0.5);
    expect(s.snow, greaterThan(0.9));
    expect(s.rain, lessThan(0.01));
  });

  test('el suelo se moja al llover y se seca despacio al parar', () {
    final f = WeatherField(seed: 11);
    // Busca un momento con lluvia y luego uno despejado poco después.
    double? rainy;
    for (var t = 0.0; t < 200000; t += 30) {
      if (f.sample(p, t).rain > 0.9) {
        rainy = t;
        break;
      }
    }
    expect(rainy, isNotNull);
    final wet = f.sample(p, rainy!).wetness;
    expect(wet, greaterThan(0.85));
    // Avanza hasta que pare de llover.
    var t = rainy;
    while (f.sample(p, t).rain > 0) {
      t += 30;
    }
    final justAfter = f.sample(p, t + 120).wetness;
    final later = f.sample(p, t + 20 * 60).wetness;
    expect(justAfter, greaterThan(0.3));
    expect(later, lessThan(justAfter));
  });

  group('estado (coop)', () {
    test('ida y vuelta por JSON', () {
      final s = WeatherState(seed: 9)..force(0.95, 100, seconds: 300);
      final back = WeatherState.fromJson(s.toJson());
      expect(back.seed, 9);
      expect(back.override!.intensity, 0.95);
      expect(back.override!.until, 400);
    });

    test('el clima forzado entra con fundido y moja', () {
      final f = WeatherField(seed: 5, region: const UniformWeatherRegion(humidity: 0));
      final s = WeatherState(seed: 5)..force(0.95, 1000, seconds: 600);
      expect(s.sample(f, p, 999).rain, 0);
      expect(s.sample(f, p, 1000 + WeatherState.fade).rain, closeTo(1, 0.01));
      expect(s.sample(f, p, 1000 + 120).wetness, greaterThan(0.9));
      // Después del fundido de salida vuelve el clima de siempre (desierto).
      expect(s.sample(f, p, 1600 + WeatherState.fade + 1).rain, 0);
    });
  });

  test('el seguidor suaviza y mide cada medio segundo', () {
    final f = WeatherField(seed: 5, region: const UniformWeatherRegion(humidity: 0));
    final st = WeatherState(seed: 5);
    final tr = WeatherTracker(f, st);
    tr.update(1 / 60, p, 0);
    st.force(1, 0, seconds: 1e6);
    var last = tr.current.intensity;
    for (var k = 1; k < 600; k++) {
      final now = tr.update(1 / 60, p, k / 60 + WeatherState.fade).intensity;
      expect(now - last, lessThan(0.05));
      last = now;
    }
    expect(last, greaterThan(0.9));
  });
}
