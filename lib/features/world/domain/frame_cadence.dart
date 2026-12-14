import 'dart:math' as math;

/// Los tiempos de un cuadro según el motor (µs, de `FrameTiming`): el
/// vsync que lo arrancó, el build en el hilo del juego y el raster.
typedef CadenceFrame = ({
  int vsync,
  int buildStart,
  int buildEnd,
  int rasterStart,
  int rasterEnd,
});

/// La cadencia de los cuadros (`rendimiento.md` §4.9): de dónde sale el
/// vaivén de 17–20 ms entre cuadros cuando el trabajo cabe en ~11 ms.
///
/// Compara el intervalo que mide el juego (reloj de pared entre ticks) con
/// el del motor: entre vsyncs, entre fines de raster (lo más cerca de la
/// presentación que da Flutter), y cuánto tarda el build en arrancar
/// después de su vsync.
class FrameCadence {
  FrameCadence(List<CadenceFrame> frames, {List<double> tickMs = const []})
      : tick = List.of(tickMs),
        vsync = _deltas([for (final f in frames) f.vsync]),
        raster = _deltas([for (final f in frames) f.rasterEnd]),
        lag = [for (final f in frames) (f.buildStart - f.vsync) / 1000],
        build = [for (final f in frames) (f.buildEnd - f.buildStart) / 1000],
        rasterWork = [
          for (final f in frames) (f.rasterEnd - f.rasterStart) / 1000,
        ];

  /// Entre ticks del juego (reloj de pared, lo que se medía hasta ahora).
  final List<double> tick;

  /// Entre vsyncs que arrancaron un cuadro.
  final List<double> vsync;

  /// Entre fines de raster (lo más cerca de presentar).
  final List<double> raster;

  /// Del vsync al inicio del build (espera del hilo del juego).
  final List<double> lag;

  /// Lo que duran el build y el raster.
  final List<double> build, rasterWork;

  static List<double> _deltas(List<int> t) => [
        for (var i = 1; i < t.length; i++) (t[i] - t[i - 1]) / 1000,
      ];

  /// Los cortes del histograma (ms).
  static const edges = [15.0, 17.2, 17.5, 20.0, 25.0, 34.0];

  /// Cuántos caen en cada tramo de [edges] (uno más que cortes).
  static List<int> histogram(List<double> ms) {
    final out = List.filled(edges.length + 1, 0);
    for (final v in ms) {
      var k = 0;
      while (k < edges.length && v >= edges[k]) {
        k++;
      }
      out[k]++;
    }
    return out;
  }

  /// El percentil [p] (0..1) de [ms].
  static double pct(List<double> ms, double p) {
    if (ms.isEmpty) return 0;
    final s = List.of(ms)..sort();
    return s[math.min(s.length - 1, (p * (s.length - 1)).round())];
  }

  /// Una línea: mediana, p95, p99, cuántos sobre 25 ms y el histograma.
  static String describe(List<double> ms) {
    if (ms.isEmpty) return 'sin datos';
    String f(double v) => v.toStringAsFixed(1);
    final h = histogram(ms);
    final cuts = ['<15', '15–17,2', '17,2–17,5', '17,5–20', '20–25', '25–34',
        '≥34'];
    final hist = [for (var i = 0; i < h.length; i++) '${cuts[i]}: ${h[i]}']
        .join(', ');
    return '${ms.length} · mediana ${f(pct(ms, 0.5))}, p95 ${f(pct(ms, 0.95))}, '
        'p99 ${f(pct(ms, 0.99))}, ${ms.where((v) => v > 25).length} sobre '
        '25 ms · [$hist]';
  }

  /// Las líneas del informe (con [indent] delante).
  List<String> lines([String indent = '       ']) => [
        if (tick.isNotEmpty) '${indent}Intervalo del tick: ${describe(tick)}',
        '${indent}Intervalo de vsync: ${describe(vsync)}',
        '${indent}Intervalo de fin de raster: ${describe(raster)}',
        '${indent}Del vsync al build: ${describe(lag)}',
        '${indent}Build: ${describe(build)}',
        '${indent}Raster: ${describe(rasterWork)}',
      ];

  Map<String, Object> _stats(List<double> ms) => {
        'n': ms.length,
        'mediana': pct(ms, 0.5),
        'p95': pct(ms, 0.95),
        'p99': pct(ms, 0.99),
        'sobre_25': ms.where((v) => v > 25).length,
        'histograma': {
          'cortes': edges,
          'cuentas': histogram(ms),
        },
      };

  /// Para `perf_medicion.json`.
  Map<String, Object> toJson() => {
        'tick': _stats(tick),
        'vsync': _stats(vsync),
        'fin_raster': _stats(raster),
        'vsync_a_build': _stats(lag),
        'build': _stats(build),
        'raster': _stats(rasterWork),
      };
}
