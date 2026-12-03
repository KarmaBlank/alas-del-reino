import 'dart:math' as math;

import 'package:alas_del_reino/features/sky/domain/cloud_field.dart';
import 'package:alas_del_reino/features/sky/domain/day_cycle.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  group('CloudField', () {
    const field = CloudField(seaRadius: 2500, seed: 42);
    final rng = math.Random(3);
    Vector3 randomDir() {
      while (true) {
        final v = Vector3(
          rng.nextDouble() * 2 - 1,
          rng.nextDouble() * 2 - 1,
          rng.nextDouble() * 2 - 1,
        );
        if (v.length2 > 0.01 && v.length2 < 1) return v.normalized();
      }
    }

    test('fuera de la capa no hay nube', () {
      for (var i = 0; i < 200; i++) {
        final d = randomDir();
        expect(field.density(d * (2500 + 20), 0), 0);
        expect(field.density(d * (2500 + 185), 0), 0);
      }
    });

    test('cielo medio cubierto: hay nube y hay claros', () {
      var cloudy = 0;
      const n = 3000;
      for (var i = 0; i < n; i++) {
        final d = randomDir();
        // A cualquier altura de la capa (las torres no llegan todas arriba).
        final h = 55 + rng.nextDouble() * 60;
        if (field.density(d * (2500 + h), 0) > 0.05) cloudy++;
      }
      final fraction = cloudy / n;
      expect(fraction, inExclusiveRange(0.04, 0.6));
    });

    test('el viento mueve las nubes y es determinista', () {
      final p = randomDir() * 2575;
      expect(field.density(p, 10), field.density(p, 10));
      var changed = 0;
      for (var i = 0; i < 300; i++) {
        final q = randomDir() * 2575;
        if ((field.density(q, 0) - field.density(q, 60)).abs() > 0.01) {
          changed++;
        }
      }
      expect(changed, greaterThan(10));
    });

    test('el ruido queda en [0, 1]', () {
      for (var i = 0; i < 500; i++) {
        final p = randomDir() * 40.0 * rng.nextDouble();
        expect(CloudField.noise(p), inInclusiveRange(0, 1));
      }
    });
  });

  group('CloudTrail', () {
    const field = CloudField(seaRadius: 2500);

    test('solo anota dentro de la capa y el hueco se cierra solo', () {
      final trail = CloudTrail(heal: 6);
      trail.record(Vector3(0, 2510, 0), 0, field); // bajo la capa
      expect(trail.active(0).every((t) => t.w == 0), isTrue);
      trail.record(Vector3(0, 2580, 0), 0, field);
      expect(trail.active(0).last.w, 1);
      expect(trail.active(3).last.w, closeTo(0.5, 1e-9));
      expect(trail.active(7).last.w, 0);
      expect(trail.active(0).length, trail.capacity);
    });
  });

  group('DayCycle', () {
    const cycle = DayCycle();

    test('un día completo vuelve al mismo sol', () {
      final a = cycle.sunDirection(100);
      final b = cycle.sunDirection(100 + cycle.dayLength);
      expect(a.distanceTo(b), lessThan(1e-5));
    });

    test('a mediodía el sol queda en el meridiano de referencia', () {
      final noon = (12 - cycle.startHour) / 24 * cycle.dayLength;
      final midnight = noon + cycle.dayLength / 2;
      final sunNoon = cycle.sunDirection(noon);
      final sunMidnight = cycle.sunDirection(midnight);
      // El mismo punto: de día en uno, de noche en el otro.
      expect(sunNoon.dot(sunMidnight), closeTo(-1, 1e-6));
      expect(cycle.hourAt(noon), closeTo(12, 1e-9));
    });

    test('al arrancar es de mañana donde aparece el viajero', () {
      final spawn = cycle.sunDirection(
        (12 - cycle.startHour) / 24 * cycle.dayLength,
      );
      final elevation = cycle.sunDirection(0).dot(spawn);
      expect(elevation, inExclusiveRange(0.3, 0.8));
    });
  });
}
