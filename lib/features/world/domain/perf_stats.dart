/// Estadística de la medición de rendimiento (`rendimiento.md` §4).
/// Dart puro.
library;

/// Resumen de una serie de tiempos en milisegundos.
class PerfSummary {
  const PerfSummary({
    required this.count,
    required this.mean,
    required this.p50,
    required this.p95,
    required this.p99,
    required this.max,
    required this.onePercentLowFps,
  });

  final int count;
  final double mean, p50, p95, p99, max;

  /// FPS del promedio del 1 % de cuadros más lentos.
  final double onePercentLowFps;

  static const empty = PerfSummary(
      count: 0, mean: 0, p50: 0, p95: 0, p99: 0, max: 0, onePercentLowFps: 0);

  factory PerfSummary.of(Iterable<double> ms) {
    final s = ms.toList()..sort();
    if (s.isEmpty) return empty;
    final mean = s.reduce((a, b) => a + b) / s.length;
    final n = (s.length / 100).ceil();
    final slow = s.sublist(s.length - n);
    final slowMean = slow.reduce((a, b) => a + b) / n;
    return PerfSummary(
      count: s.length,
      mean: mean,
      p50: percentile(s, 0.5),
      p95: percentile(s, 0.95),
      p99: percentile(s, 0.99),
      max: s.last,
      onePercentLowFps: slowMean > 0 ? 1000 / slowMean : 0,
    );
  }

  Map<String, Object> toJson() => {
        'n': count,
        'media': mean,
        'p50': p50,
        'p95': p95,
        'p99': p99,
        'max': max,
        'low1': onePercentLowFps,
      };
}

/// Percentil [q] (0–1) de una lista **ya ordenada**, por interpolación
/// lineal entre los dos vecinos.
double percentile(List<double> sorted, double q) {
  if (sorted.isEmpty) return 0;
  final pos = q.clamp(0.0, 1.0) * (sorted.length - 1);
  final i = pos.floor();
  final f = pos - i;
  if (i + 1 >= sorted.length) return sorted.last;
  return sorted[i] + (sorted[i + 1] - sorted[i]) * f;
}

/// Un cuadro medido.
class PerfFrame {
  const PerfFrame({
    required this.wallMs,
    required this.frameMs,
    required this.scenario,
    this.tickMs = 0,
    this.laps = const {},
  });

  /// Hora de reloj (ms desde la época), para cruzar con `nvidia-smi`.
  final int wallMs;
  final double frameMs;
  final String scenario;

  /// Lógica del juego en el hilo principal.
  final double tickMs;
  final Map<String, double> laps;
}

/// Junta los cuadros de una medición y los resume por escenario.
class PerfRecorder {
  final List<PerfFrame> frames = [];

  /// Tiempos de Flutter (`FrameTiming`) en ms: construcción y raster.
  final List<double> buildMs = [], rasterMs = [];

  void add(PerfFrame f) => frames.add(f);

  /// Escenarios en orden de aparición.
  List<String> get scenarios {
    final seen = <String>[];
    for (final f in frames) {
      if (!seen.contains(f.scenario)) seen.add(f.scenario);
    }
    return seen;
  }

  /// Resumen de [scenario] (null: todos los cuadros).
  PerfSummary frameSummary([String? scenario]) => PerfSummary.of(
      _of(scenario).map((f) => f.frameMs));

  PerfSummary tickSummary([String? scenario]) =>
      PerfSummary.of(_of(scenario).map((f) => f.tickMs));

  /// Percentil [q] de cada lap (de todos los cuadros; un lap que no
  /// corrió en un cuadro cuenta 0).
  Map<String, double> lapQuantile(double q) {
    final by = <String, List<double>>{};
    for (final f in frames) {
      for (final e in f.laps.entries) {
        if (e.key.startsWith('#')) continue;
        (by[e.key] ??= []).add(e.value);
      }
    }
    return {
      for (final e in by.entries)
        e.key: percentile(
          (e.value..addAll(List.filled(frames.length - e.value.length, 0)))
            ..sort(),
          q,
        ),
    };
  }

  /// La media de cada lap en todos los cuadros (`media`) y en el 5 % más
  /// lento (`lentos`): lo que más sube entre una y otra es lo que causa los
  /// bajones (`rendimiento.md` §4.9).
  Map<String, Map<String, double>> lapMeans() {
    if (frames.isEmpty) return const {};
    final sorted = List.of(frames)
      ..sort((a, b) => b.frameMs.compareTo(a.frameMs));
    final slow = sorted.take((frames.length / 20).ceil()).toList();
    Map<String, double> mean(List<PerfFrame> of) {
      final sum = <String, double>{};
      for (final f in of) {
        for (final e in f.laps.entries) {
          sum[e.key] = (sum[e.key] ?? 0) + e.value;
        }
      }
      return {
        for (final e in sum.entries)
          e.key: (e.value / of.length * 100).roundToDouble() / 100,
      };
    }

    return {'media': mean(frames), 'lentos': mean(slow)};
  }

  /// p95 de cada lap del escenario.
  Map<String, double> lapP95([String? scenario]) {
    final by = <String, List<double>>{};
    for (final f in _of(scenario)) {
      for (final e in f.laps.entries) {
        (by[e.key] ??= []).add(e.value);
      }
    }
    return {
      for (final e in by.entries)
        e.key: percentile(e.value..sort(), 0.95),
    };
  }

  /// Rango de hora de reloj [desde, hasta] de cada escenario (puede
  /// repetirse un escenario en tramos separados: se dan todos).
  Map<String, List<(int, int)>> spans() {
    final out = <String, List<(int, int)>>{};
    String? cur;
    var start = 0, last = 0;
    for (final f in frames) {
      if (f.scenario != cur) {
        if (cur != null) (out[cur] ??= []).add((start, last));
        cur = f.scenario;
        start = f.wallMs;
      }
      last = f.wallMs;
    }
    if (cur != null) (out[cur] ??= []).add((start, last));
    return out;
  }

  Iterable<PerfFrame> _of(String? s) =>
      s == null ? frames : frames.where((f) => f.scenario == s);

  /// Lo que de verdad llega a la pantalla en [s] (null: todo): el % de
  /// cuadros que no dibujaron (se volvió a presentar la imagen anterior)
  /// y los cuadros nuevos por segundo (`rendimiento.md` §4.7).
  Map<String, double> presented([String? s]) {
    var n = 0, skipped = 0;
    var ms = 0.0;
    for (final f in _of(s)) {
      n++;
      ms += f.frameMs;
      if ((f.laps['#salteado'] ?? 0) > 0) skipped++;
    }
    if (n == 0) return {'salteados_pct': 0, 'presentados_por_s': 0};
    return {
      'salteados_pct': (skipped / n * 1000).roundToDouble() / 10,
      'presentados_por_s':
          ms == 0 ? 0 : ((n - skipped) / (ms / 1000) * 10).roundToDouble() / 10,
    };
  }

  Map<String, Object> toJson({Map<String, Object> meta = const {}}) => {
        ...meta,
        'total': frameSummary().toJson(),
        'presentado': presented(),
        'tick': tickSummary().toJson(),
        'flutter_build': PerfSummary.of(buildMs).toJson(),
        'flutter_raster': PerfSummary.of(rasterMs).toJson(),
        // Cada parte en todo el recorrido: p99 y máximo (`rendimiento.md`
        // §4.4).
        'laps_p99': lapQuantile(0.99),
        'laps_max': lapQuantile(1),
        'laps_medias': lapMeans(),
        // Los cuadros más lentos con todo su detalle (para cazar picos).
        'peores': [
          for (final f in (List.of(frames)
                ..sort((a, b) => b.frameMs.compareTo(a.frameMs)))
              .take(12))
            {
              'ms': f.frameMs,
              'escenario': f.scenario,
              'reloj': f.wallMs,
              'tick': f.tickMs,
              'laps': {
                for (final e in f.laps.entries)
                  if (e.value >= 0.5 || e.key.startsWith('#')) e.key: e.value,
              },
            },
        ],
        'escenarios': [
          for (final s in scenarios)
            {
              'nombre': s,
              'cuadro': frameSummary(s).toJson(),
              'presentado': presented(s),
              'tick': tickSummary(s).toJson(),
              'laps_p95': lapP95(s),
              'tramos': [
                for (final (a, b) in spans()[s]!) [a, b]
              ],
            },
        ],
      };
}
