import 'package:alas_del_reino/features/planet/domain/sea_waves.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  test('con calma, el mar de siempre', () {
    final w = SeaWaves.calm();
    for (var i = 0; i < w.waves.length; i++) {
      expect(w.amplitudeOf(i), w.waves[i].amplitude);
    }
  });

  test('con tormenta las olas crecen, las largas mucho más', () {
    final w = SeaWaves.calm();
    final calm = w.maxHeight;
    w.storm = 1;
    expect(w.maxHeight, greaterThan(calm * 1.8));
    expect(w.maxHeight, lessThan(2.5)); // ~7 viajeros: grande, no absurdo
    final first = w.amplitudeOf(0) / w.waves[0].amplitude;
    final last = w.amplitudeOf(7) / w.waves[7].amplitude;
    expect(first, greaterThan(last));
  });

  test('flotar sigue al dibujo: la altura usa las amplitudes del clima', () {
    final w = SeaWaves.calm();
    final p = Vector3(12500, 3, 7);
    var calm = 0.0, storm = 0.0;
    for (var t = 0.0; t < 60; t += 0.37) {
      calm += w.height(p, t).abs();
    }
    w.storm = 1;
    for (var t = 0.0; t < 60; t += 0.37) {
      storm += w.height(p, t).abs();
    }
    expect(storm, greaterThan(calm * 1.6));
  });
}
