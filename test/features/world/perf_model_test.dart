import 'package:alas_del_reino/features/world/domain/gpu_model.dart';
import 'package:alas_del_reino/features/world/domain/perf_stats.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  group('percentiles (rendimiento.md §4)', () {
    test('interpola entre vecinos', () {
      final s = <double>[10, 20, 30, 40, 50];
      expect(percentile(s, 0), 10);
      expect(percentile(s, 0.5), 30);
      expect(percentile(s, 1), 50);
      expect(percentile(s, 0.9), closeTo(46, 1e-9));
      expect(percentile([], 0.5), 0);
    });

    test('1 % low: el promedio de los cuadros más lentos', () {
      // 99 cuadros a 16,7 ms y uno de 50: el 1 % low son 20 FPS.
      final ms = [for (var i = 0; i < 99; i++) 16.7, 50.0];
      final s = PerfSummary.of(ms);
      expect(s.count, 100);
      expect(s.max, 50);
      expect(s.onePercentLowFps, closeTo(20, 1e-9));
      expect(s.p50, closeTo(16.7, 1e-9));
    });

    test('vacío no rompe', () {
      expect(PerfSummary.of([]).count, 0);
    });
  });

  group('grabador por escenario', () {
    test('la media de cada parte, en todos y en el 5 % más lento (§4.9)', () {
      final r = PerfRecorder();
      for (var i = 0; i < 40; i++) {
        final slow = i == 7 || i == 30;
        r.add(PerfFrame(
            wallMs: i * 16,
            frameMs: slow ? 30 : 16,
            scenario: 'vuelo',
            tickMs: 1,
            laps: {'render': slow ? 20 : 10, if (slow) 'pasto': 4}));
      }
      expect(r.lapMeans(), {
        'media': {'render': 10.5, 'pasto': 0.2},
        'lentos': {'render': 20.0, 'pasto': 4.0},
      });
      expect(PerfRecorder().lapMeans(), isEmpty);
    });

    test('resume cada escenario y sus tramos de reloj', () {
      final r = PerfRecorder();
      var t = 1000;
      void add(String s, double ms, {Map<String, double> laps = const {}}) {
        r.add(PerfFrame(
            wallMs: t, frameMs: ms, scenario: s, tickMs: ms / 10, laps: laps));
        t += ms.round();
      }

      for (var i = 0; i < 10; i++) {
        add('día vuelo bajo', 16, laps: {'pasto': 1.0 + i});
      }
      for (var i = 0; i < 10; i++) {
        add('día picada', 20);
      }
      add('día vuelo bajo', 30);

      expect(r.scenarios, ['día vuelo bajo', 'día picada']);
      expect(r.frameSummary('día picada').mean, 20);
      expect(r.frameSummary('día vuelo bajo').max, 30);
      expect(r.frameSummary().count, 21);
      expect(r.lapP95('día vuelo bajo')['pasto'], closeTo(9.55, 1e-9));
      // Dos tramos separados del mismo escenario.
      expect(r.spans()['día vuelo bajo']!.length, 2);
      expect(r.spans()['día picada']!.single.$1, 1160);
      final json = r.toJson(meta: {'calidad': 'alta'});
      expect(json['calidad'], 'alta');
      expect((json['escenarios'] as List).length, 2);
    });
  });

  test('cuadros salteados y tasa presentada (rendimiento.md §4.7)', () {
    final r = PerfRecorder();
    for (var i = 0; i < 10; i++) {
      r.add(PerfFrame(
        wallMs: i,
        frameMs: 100,
        scenario: 'a',
        laps: {'#salteado': i.isEven ? 1 : 0},
      ));
    }
    r.add(const PerfFrame(wallMs: 10, frameMs: 1000, scenario: 'b'));
    expect(r.presented('a'), {'salteados_pct': 50.0, 'presentados_por_s': 5.0});
    expect(r.presented('b'), {'salteados_pct': 0.0, 'presentados_por_s': 1.0});
    expect(r.toJson()['presentado'], isA<Map<String, double>>());
  });

  group('modelo de GPU (rendimiento.md §5)', () {
    test('normaliza al reloj máximo', () {
      // 60 % de uso a media velocidad = 30 % del trabajo a tope.
      const s = GpuSample(wallMs: 0, utilization: 0.6, clockMhz: 1545);
      expect(GpuModel.busyMsAtMaxClock(s, 16.67, 3090), closeTo(5.0, 0.01));
    });

    test('la RTX 5070 rinde unas 4 veces una GTX 1060', () {
      final k = GpuModel.scale(GpuSpec.rtx5070, GpuSpec.gtx1060);
      // 0,5·(30,9·0,6/4,4) + 0,5·(672/192) = 0,5·4,214 + 0,5·3,5.
      expect(k, closeTo(3.857, 0.01));
      expect(GpuModel.scale(GpuSpec.gtx1060, GpuSpec.gtx1060), 1);
    });

    test('las objetivo van de la más fuerte a la más débil', () {
      final k = [
        for (final g in GpuSpec.targets) GpuModel.scale(GpuSpec.rtx5070, g)
      ];
      // La 1660 y la 1060 empatan casi (misma memoria): basta que la
      // 2060 sea la más rápida y la Iris Xe la más lenta.
      expect(k.first, lessThan(k.skip(1).reduce((a, b) => a < b ? a : b)));
      expect(k.last, greaterThan(k.take(k.length - 1).reduce((a, b) => a > b ? a : b)));
    });

    test('escala con los píxeles dibujados', () {
      final full = GpuModel.estimate(
          refMs: 4, from: GpuSpec.rtx5070, to: GpuSpec.gtx1060);
      final half = GpuModel.estimate(
          refMs: 4,
          from: GpuSpec.rtx5070,
          to: GpuSpec.gtx1060,
          renderScale: 0.5);
      // 3/4 escala con los píxeles (÷4) y 1/4 es fijo.
      expect(half, closeTo(full * (0.75 / 4 + 0.25), 1e-9));
      // Medido en 1440p: a 1080p cuesta menos.
      final at1440 = GpuModel.estimate(
          refMs: 4,
          from: GpuSpec.rtx5070,
          to: GpuSpec.gtx1060,
          measuredPixels: 2560 * 1440);
      expect(at1440,
          closeTo(full * (0.75 * 1920 * 1080 / (2560 * 1440) + 0.25), 1e-9));
    });

    test('FPS con vsync', () {
      expect(GpuModel.fps(10), 60);
      expect(GpuModel.fps(25), 40);
    });
  });
}
