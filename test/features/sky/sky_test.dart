import 'dart:math' as math;

import 'package:alas_del_reino/features/sky/domain/cloud_field.dart';
import 'package:alas_del_reino/features/sky/domain/cloud_wake.dart';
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

  group('CloudWakes', () {
    const field = CloudField(seaRadius: 2500);
    final up = Vector3(0, 1, 0);

    test('solo anota dentro de la capa y el hueco se cierra solo', () {
      final wakes = CloudWakes(heal: 8);
      wakes.update([(id: 'a', position: Vector3(0, 2510, 0), size: 1)], 0,
          field); // bajo la capa
      expect(wakes.count, 0);
      final p = Vector3(0, 2580, 0);
      wakes.update([(id: 'a', position: p, size: 1)], 0, field);
      final segs = wakes.segments(p, 0);
      expect(segs, isNotEmpty);
      final drift = CloudField.wind * 4;
      // Recién abierto, el centro es hueco.
      expect(CloudWakes.carve(p, up, segs).$1, closeTo(0, 1e-6));
      // A los 4 s sigue abierto (viajó con el viento) y a los 8 se cerró.
      expect(CloudWakes.carve(p - drift, up, wakes.segments(p, 4)).$1,
          lessThan(0.5));
      wakes.update(const [], 8.1, field);
      expect(wakes.count, 0);
    });

    test('es un tubo: entre dos puntos lejanos no hay nube', () {
      final wakes = CloudWakes();
      final a = Vector3(0, 2580, 0);
      for (var t = 0.0; t <= wakes.interval + 0.01; t += 0.05) {
        // 40 u/s: puntos fijos a más de 60 u.
        final drift = CloudField.wind * t;
        wakes.update(
            [(id: 'ave', position: a + Vector3(40.0 * t, 0, 0) - drift, size: 1.2)],
            t,
            field);
      }
      final now = wakes.interval + 0.01;
      final mid = a + Vector3(40.0 * now / 2, 0, 0) - CloudField.wind * now;
      expect(CloudWakes.carve(mid, up, wakes.segments(mid, now)).$1,
          lessThan(0.2));
    });

    test('el ¡pum! abre más al principio y amontona nube en el borde', () {
      expect(CloudWakes.radius(1, 1), closeTo(6.5 * 1.5, 1e-9));
      expect(CloudWakes.radius(0.5, 1), closeTo(6.5 * 0.7071, 1e-3));
      final seg = (a: Vector4(0, 0, 0, 1), b: Vector4(0, 0, 0, 1), size: 1.0);
      final r = CloudWakes.radius(1, 1);
      final c = up * (r * CloudWakes.lift(1));
      final (keep, rim) = CloudWakes.carve(c + Vector3(r, 0, 0), up, [seg]);
      expect(keep, closeTo(1, 1e-9));
      expect(rim, closeTo(1, 1e-9));
    });

    test('viajero y ave por separado; montado solo el ave', () {
      final wakes = CloudWakes();
      final p = Vector3(0, 2580, 0);
      wakes.update([
        (id: 'viajero', position: p, size: 0.8),
        (id: 'ave', position: p + Vector3(30, 0, 0), size: 1.2),
        (id: 'otro jugador', position: p + Vector3(0, 0, 30), size: 0.8),
      ], 0, field);
      expect(wakes.count, 3);
    });

    test('manda como mucho 12 tubos, los más cercanos', () {
      final wakes = CloudWakes();
      for (var t = 0.0; t < 6; t += 0.1) {
        wakes.update([
          for (var i = 0; i < 4; i++)
            (id: i, position: Vector3(i * 50.0 + t * 30, 2580, 0), size: 1.0),
        ], t, field);
      }
      final segs = wakes.segments(Vector3(0, 2580, 0), 6);
      expect(segs.length, CloudWakes.maxSegments);
      final b = CloudWakes.bounds(segs);
      for (final s in segs) {
        expect(s.a.xyz.distanceTo(b.xyz), lessThanOrEqualTo(b.w));
      }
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
