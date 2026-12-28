import 'dart:math' as math;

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

  group('olas de mar abierto (water.md §19)', () {
    // El agua de un punto quieto y a dónde la lleva la ola: lo mismo que
    // hace el vértice de `water.fmat`.
    (Vector3, double) moved(
        SeaWaves w, Vector3 p, double t, double calm, double open) {
      final up = p.normalized();
      final at = p.clone();
      var h = 0.0;
      for (var i = 0; i < SeaWaves.count; i++) {
        final v = w.waves[i], d = v.direction;
        final a = v.k * d.dot(p) - v.omega * t + v.phase;
        final big = w.openAmplitudeOf(i);
        h += calm * (w.amplitudeOf(i) * (1 - open) + big * open) * math.sin(a);
        at.add((d - up * d.dot(up)) *
            (calm *
                (w.coastSlide / v.k * (1 - open) + big * w.openSlide * open) *
                math.cos(a)));
      }
      return (at, h);
    }

    test('lo que flota está donde se dibuja el agua (< 0,02 u)', () {
      final w = SeaWaves.calm();
      final r = math.Random(4);
      for (final storm in [0.0, 1.0]) {
        w.storm = storm;
        var worst = 0.0;
        for (var n = 0; n < 4000; n++) {
          final d = Vector3(r.nextDouble() - 0.5, r.nextDouble() - 0.5,
              r.nextDouble() - 0.5)
            ..normalize();
          final open = n.isEven ? 1.0 : r.nextDouble();
          final calm = n % 3 == 0 ? r.nextDouble() : 1.0;
          final t = r.nextDouble() * 500;
          final (at, h) = moved(w, d * 12500.0, t, calm, open);
          final f = w.surface(at, t, calm: calm, open: open);
          worst = math.max(worst, (f - h).abs());
        }
        expect(worst, lessThan(0.02), reason: 'tormenta $storm');
      }
    });

    test('más altas que en la costa, y la cresta junta el agua', () {
      final w = SeaWaves.calm();
      final r = math.Random(9);
      var coast = 0.0, open = 0.0, highest = 0.0;
      for (var n = 0; n < 6000; n++) {
        final d = Vector3(r.nextDouble() - 0.5, r.nextDouble() - 0.5,
            r.nextDouble() - 0.5)
          ..normalize();
        final t = r.nextDouble() * 500;
        coast += w.surface(d * 12500.0, t).abs();
        final h = w.surface(d * 12500.0, t, open: 1);
        open += h.abs();
        highest = math.max(highest, h);
      }
      expect(open, greaterThan(coast * 1.7));
      expect(highest, lessThan(2.7));
      // Crestas afiladas: con el corrimiento, el agua pasa más tiempo abajo
      // del nivel que arriba.
      var below = 0;
      for (var n = 0; n < 6000; n++) {
        final d = Vector3(r.nextDouble() - 0.5, r.nextDouble() - 0.5,
            r.nextDouble() - 0.5)
          ..normalize();
        if (w.surface(d * 12500.0, n * 0.7, open: 1) < 0) below++;
      }
      expect(below, greaterThan(3150));
    });

    test('en lo bajo no hay olas de mar abierto', () {
      expect(SeaWaves.openAt(0), 0);
      expect(SeaWaves.openAt(5), 0);
      expect(SeaWaves.openAt(14), 1);
      final w = SeaWaves.calm();
      expect(w.surface(Vector3(12500, 0, 0), 3, calm: 0, open: 1), 0);
    });
  });
}
