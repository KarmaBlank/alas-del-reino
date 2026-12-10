import 'dart:math' as math;

import 'package:alas_del_reino/features/trailer/domain/trailer_plan.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart' as vm;

// El tráiler (`trailer.md`): curvas sin tirones y la orilla del lago.
void main() {
  group('curvas', () {
    test('el easing va de 0 a 1 y arranca y termina quieto', () {
      expect(TrailerPlan.ease(0), 0);
      expect(TrailerPlan.ease(1), 1);
      expect(TrailerPlan.ease(0.5), closeTo(0.5, 1e-9));
      // Pendiente casi cero en los extremos.
      expect(TrailerPlan.ease(0.01), lessThan(0.001));
      expect(1 - TrailerPlan.ease(0.99), lessThan(0.001));
    });

    test('el timelapse va siempre hacia adelante, de la tarde a la mañana',
        () {
      expect(TrailerPlan.nightHour(0), closeTo(TrailerPlan.startHour, 1e-9));
      expect(TrailerPlan.nightHour(1), closeTo(TrailerPlan.endHour, 1e-9));
      var prev = TrailerPlan.startHour;
      var passed = 0.0;
      for (var i = 1; i <= 400; i++) {
        final h = TrailerPlan.nightHour(i / 400);
        final step = (h - prev + 24) % 24;
        // Ni salta para atrás ni da pasos de más de 25 min por cuadro.
        expect(step, lessThan(0.45), reason: 'k=${i / 400}');
        passed += step;
        prev = h;
      }
      expect(passed,
          closeTo(24 - TrailerPlan.startHour + TrailerPlan.endHour, 1e-6));
    });

    test('la subida pasa la capa alta y no frena de golpe', () {
      expect(TrailerPlan.climbAltitude(8, 0), 8);
      expect(TrailerPlan.climbAltitude(8, 1), TrailerPlan.releaseAboveSea);
      expect(TrailerPlan.releaseAboveSea, greaterThan(510));
      // Velocidad por cuadro (8 s a 60 FPS): nunca más de 2 u (120 u/s).
      var prev = TrailerPlan.climbAltitude(8, 0);
      const frames = TrailerPlan.climbSec * 60;
      for (var i = 1; i <= frames; i++) {
        final a = TrailerPlan.climbAltitude(8, i / frames);
        expect(a - prev, inInclusiveRange(0, 2));
        prev = a;
      }
    });

    test('la bajada llega a su altura y no sube nunca', () {
      var prev = TrailerPlan.descendAltitude(400, 10, 0);
      expect(prev, 400);
      for (var i = 1; i <= 100; i++) {
        final a = TrailerPlan.descendAltitude(400, 10, i / 100);
        expect(a, lessThanOrEqualTo(prev + 1e-9));
        prev = a;
      }
      expect(prev, closeTo(10, 1e-9));
    });

    test('la cámara de la caída se aleja con easing', () {
      expect(TrailerPlan.fallCamDistance(0), TrailerPlan.fallCamFrom);
      expect(TrailerPlan.fallCamDistance(99), TrailerPlan.fallCamTo);
      expect(TrailerPlan.fallCamDistance(TrailerPlan.fallCamSec / 2),
          closeTo((TrailerPlan.fallCamFrom + TrailerPlan.fallCamTo) / 2, 1e-9));
    });

    test('el guion dura entre 35 y 45 s', () {
      const total = TrailerPlan.stillSec +
          TrailerPlan.daySec +
          TrailerPlan.nightSec +
          2 + // montar
          TrailerPlan.climbSec +
          5.5 + // la caída hasta que te atrapa
          TrailerPlan.descendSec +
          2 + // posarse y bajarse
          2 + // caminar a la orilla
          TrailerPlan.chargeSec +
          TrailerPlan.endShotSec;
      expect(total, inInclusiveRange(35, 45));
    });

    test('el timelapse se queda en la noche y nunca va para atrás', () {
      for (final (from, to) in const [(8.0, 9.25), (16.85, 7.4), (7.0, 8.25)]) {
        var prev = from, passed = 0.0, night = 0;
        const n = 600;
        for (var i = 1; i <= n; i++) {
          final h = TrailerPlan.timelapseHour(i / n, from, to);
          final step = (h - prev + 24) % 24;
          expect(step, lessThan(0.6), reason: '$from→$to k=${i / n}');
          passed += step;
          prev = h;
          if (h > 21 || h < 4) night++;
        }
        var span = (to - from) % 24;
        if (span < 6) span += 24;
        expect(passed, closeTo(span, 1e-6));
        // Noche cerrada (21–4 h) al menos un cuarto del tiempo.
        expect(night / n, greaterThan(0.25), reason: '$from→$to');
      }
    });
  });

  group('la orilla', () {
    // Un planeta de prueba: un lago redondo de 60 u de radio a 300 u del
    // inicio, en un llano 1 u sobre el agua; el resto es tierra.
    const radius = 12500.0;
    final start = vm.Vector3(0, 1, 0);
    final lakeCenter =
        (start * radius + vm.Vector3(300, 0, 0)).normalized();
    double lakeDist(vm.Vector3 d) =>
        (d * radius).distanceTo(lakeCenter * radius);
    bool lake(vm.Vector3 d) => lakeDist(d) < 60;
    double ground(vm.Vector3 d) => radius + (lake(d) ? 0 : 1);

    test('encuentra la orilla, en tierra, mirando al lago', () {
      final f = ShoreFinder(
          isLake: lake, isWater: lake, ground: ground, radius: radius);
      final s = f.find(start);
      expect(s, isNotNull);
      final stand = s!.stand.normalized();
      expect(lake(stand), isFalse);
      // A unos 3 u de la orilla.
      expect(lakeDist(stand), inInclusiveRange(60, 68));
      expect(lake(s.lake.normalized()), isTrue);
      expect(s.lakeShare, greaterThanOrEqualTo(ShoreFinder.minShare));
      // Mira hacia el centro del lago.
      final toLake = (s.lake - s.stand)..normalize();
      final toCenter = (lakeCenter * radius - s.stand)..normalize();
      expect(toLake.dot(toCenter), greaterThan(math.cos(0.3)));
    });

    test('sin lago (solo mar o tierra) no hay orilla', () {
      final f = ShoreFinder(
          isLake: (_) => false,
          isWater: lake,
          ground: ground,
          radius: radius);
      expect(f.find(start), isNull);
    });

    test('un charco no sirve', () {
      bool puddle(vm.Vector3 d) => lakeDist(d) < 16;
      final f = ShoreFinder(
          isLake: puddle,
          isWater: puddle,
          ground: (d) => radius + (puddle(d) ? 0 : 1),
          radius: radius);
      expect(f.find(start), isNull);
    });

    test('un titán cerca sube el puntaje', () {
      final far = ShoreFinder(
          isLake: lake, isWater: lake, ground: ground, radius: radius);
      final near = ShoreFinder(
          isLake: lake,
          isWater: lake,
          ground: ground,
          radius: radius,
          titans: [lakeCenter * radius]);
      expect(near.find(start)!.score, greaterThan(far.find(start)!.score));
    });
  });
}
