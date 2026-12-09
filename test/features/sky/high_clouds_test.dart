import 'package:alas_del_reino/features/sky/domain/cloud_field.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  const sea = 12500.0;
  const low = CloudField(seaRadius: sea, seed: 4);
  final high = low.high;

  // Puntos en una grilla sobre el planeta a la altura [h].
  Iterable<Vector3> at(double h) sync* {
    for (var i = 0; i < 60; i++) {
      for (var j = 0; j < 60; j++) {
        final dir = Vector3(1, (i - 30) * 0.004, (j - 30) * 0.004)
          ..normalize();
        yield dir * (sea + h);
      }
    }
  }

  test('fuera de su cáscara y apagada no hay nube', () {
    expect(high.density(Vector3(sea + 300, 0, 0), 0), 0);
    expect(high.density(Vector3(sea + 700, 0, 0), 0), 0);
    final off = HighClouds(seaRadius: sea, coverage: 0);
    expect(at(450).every((p) => off.density(p, 0) == 0), isTrue);
  });

  test('más rala que la capa baja', () {
    double share(double Function(Vector3) d, double h) {
      final all = at(h).toList();
      return all.where((p) => d(p) > 0.05).length / all.length;
    }

    var lowShare = 0.0, highShare = 0.0;
    for (final h in [80.0, 110.0, 140.0]) {
      lowShare += share((p) => low.density(p, 0), h);
    }
    for (final h in [420.0, 460.0, 500.0]) {
      highShare += share((p) => high.density(p, 0), h);
    }
    expect(highShare, greaterThan(0));
    expect(highShare, lessThan(lowShare));
  });

  test('a la altura de los titanes: unas nubes abajo y otras arriba', () {
    // Cada mancha flota a su altura: hay bases bajo los 450 u y sobre ellos.
    // La cima de un domo llega a ~82 % del alto.
    var below = 0, above = 0;
    for (var i = 0; i < 400; i++) {
      final q = Vector3(i * 37.0, i * 11.0, i * 23.0);
      final base = 450 - HighClouds.heightIn(q, 450) * HighClouds.thickness;
      if (base + HighClouds.thickness * 0.82 < 450) below++;
      if (base > 455) above++;
    }
    expect(below, greaterThan(20));
    expect(above, greaterThan(20));
    // Y nunca se salen de la cáscara.
    expect(
      HighClouds.baseLow + HighClouds.baseSpan + HighClouds.thickness,
      lessThanOrEqualTo(HighClouds.top),
    );
  });

  test('la misma semilla y hora, la misma nube (coop)', () {
    const other = CloudField(seaRadius: sea, seed: 4);
    for (final p in at(460).take(200)) {
      expect(other.high.density(p, 1234), high.density(p, 1234));
    }
  });

  test('sigue al clima, a la mitad', () {
    expect(HighClouds.coverageFor(0.45), closeTo(HighClouds.baseCoverage, 1e-9));
    expect(HighClouds.coverageFor(0.85), greaterThan(HighClouds.baseCoverage));
    expect(HighClouds.coverageFor(0.1), greaterThanOrEqualTo(0.25));
    expect(low.copyWith(coverage: 0.85).high.coverage,
        HighClouds.coverageFor(0.85));
  });
}
