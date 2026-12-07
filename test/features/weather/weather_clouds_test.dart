import 'package:alas_del_reino/features/sky/domain/cloud_field.dart';
import 'package:alas_del_reino/features/weather/domain/weather_field.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  const base = CloudField(seaRadius: 12500, seed: 3);

  test('copyWith solo cambia cobertura y base', () {
    final c = base.copyWith(coverage: 0.8, bottom: 32);
    expect(c.coverage, 0.8);
    expect(c.bottom, 32);
    expect(c.top, base.top);
    expect(c.seedOffset, base.seedOffset);
    expect(c.coverageScale, base.coverageScale);
  });

  test('con el clima cargado hay más nube en el cielo', () {
    final storm = base.copyWith(
        coverage: WeatherField.fromIntensity(0.95).cloudCover, bottom: 32);
    var clear = 0.0, dark = 0.0;
    for (var i = 0; i < 400; i++) {
      final p = Vector3(i * 37.0, 12500 + 60 + (i % 7) * 12.0, i * 11.0);
      clear += base.density(p, 0);
      dark += storm.density(p, 0);
    }
    expect(dark, greaterThan(clear * 1.5));
  });

  test('cielo limpio: la capa de siempre', () {
    expect(WeatherField.fromIntensity(0).cloudCover, base.coverage);
  });
}
