import 'dart:convert';
import 'dart:io';
import 'dart:ui' as ui;

import 'package:flutter/scheduler.dart';

import '../domain/frame_cadence.dart';
import '../domain/perf_stats.dart';
import '../domain/render_quality.dart';

/// Medición fija (`--medir`, `rendimiento.md` §3): graba cada cuadro del
/// vuelo del autopiloto con su escenario y, al terminar, escribe
/// `perf_medicion.json` y cierra el juego.
class PerfMeasurement {
  PerfMeasurement(this.quality, {this.loadTimes = const {}}) {
    SchedulerBinding.instance.addTimingsCallback(_onTimings);
  }

  final QualityMode quality;

  /// ms de cada etapa de la carga del planeta.
  final Map<String, int> loadTimes;

  /// Segundos del autopiloto que no cuentan (carga, despegue).
  static const warmup = 8.0;

  /// Un ciclo de 70 s de día y otro de noche.
  static const nightAt = warmup + 70;
  static const end = nightAt + 2 + 70;

  final recorder = PerfRecorder();
  bool _night = false;
  bool _done = false;

  /// Hay que poner la noche (lo hace el juego con `setHour`).
  bool get wantsNight => !_night;

  void _onTimings(List<ui.FrameTiming> timings) {
    if (_done) return;
    for (final t in timings) {
      recorder.buildMs.add(t.buildDuration.inMicroseconds / 1000);
      recorder.rasterMs.add(t.rasterDuration.inMicroseconds / 1000);
      if (_counting) {
        _cadence.add((
          vsync: t.timestampInMicroseconds(ui.FramePhase.vsyncStart),
          buildStart: t.timestampInMicroseconds(ui.FramePhase.buildStart),
          buildEnd: t.timestampInMicroseconds(ui.FramePhase.buildFinish),
          rasterStart: t.timestampInMicroseconds(ui.FramePhase.rasterStart),
          rasterEnd: t.timestampInMicroseconds(ui.FramePhase.rasterFinish),
        ));
      }
    }
  }

  /// Los tiempos del motor de los cuadros medidos (`rendimiento.md` §4.9).
  final List<CadenceFrame> _cadence = [];
  bool _counting = false;

  /// Etiqueta del tramo del ciclo de 70 s del autopiloto.
  static String phase(double t) {
    final c = t % 70;
    if (c < 25) return 'vuelo bajo';
    if (c < 28 || (c >= 48 && c < 51)) return 'giro';
    if (c < 48) return 'subida a nubes';
    return 'picada';
  }

  /// Un cuadro de [frameMs] a la hora [clock] del autopiloto. Devuelve
  /// `true` cuando hay que poner la noche.
  bool frame({
    required double clock,
    required double frameMs,
    required double tickMs,
    required Map<String, double> laps,
    required double renderScale,
  }) {
    if (_done || clock < warmup) return false;
    if (clock >= end) {
      _finish(renderScale);
      return false;
    }
    if (clock >= nightAt && !_night) {
      _night = true;
      return true;
    }
    // Los 2 s después de cambiar la hora no cuentan (la luz se asienta).
    if (clock >= nightAt && clock < nightAt + 2) {
      _counting = false;
      return false;
    }
    _counting = true;
    recorder.add(PerfFrame(
      wallMs: DateTime.now().millisecondsSinceEpoch,
      frameMs: frameMs,
      scenario: '${_night ? 'noche' : 'día'} ${phase(clock)}',
      tickMs: tickMs,
      laps: Map.of(laps),
    ));
    return false;
  }

  /// Por rama de la escena: lo más que hubo de mallas visibles, de las
  /// que dan sombra y de instancias (`WorldGame` lo llena cada 5 s).
  final Map<String, Map<String, int>> census = {};
  final Map<String, Map<String, int>> _censusSum = {};
  int _censusCount = 0;

  /// La media de cada número del censo.
  Map<String, Map<String, double>> get censusMean => {
        for (final e in _censusSum.entries)
          e.key: {
            for (final v in e.value.entries)
              v.key: (v.value / (_censusCount == 0 ? 1 : _censusCount) * 10)
                      .roundToDouble() /
                  10,
          },
      };

  /// Suma un censo: se queda con el máximo de cada número.
  void addCensus(Map<String, Map<String, int>> now) {
    _censusCount++;
    for (final e in now.entries) {
      final sum = _censusSum[e.key] ??= {};
      for (final v in e.value.entries) {
        sum[v.key] = (sum[v.key] ?? 0) + v.value;
      }
    }
    for (final e in now.entries) {
      final m = census[e.key] ??= {};
      for (final v in e.value.entries) {
        if (v.value > (m[v.key] ?? 0)) m[v.key] = v.value;
      }
    }
  }

  void _finish(double renderScale) {
    _done = true;
    SchedulerBinding.instance.removeTimingsCallback(_onTimings);
    final view = ui.PlatformDispatcher.instance.views.first;
    final json = recorder.toJson(meta: {
      'fecha': DateTime.now().toIso8601String(),
      'calidad': quality.name,
      'escala': renderScale,
      'ancho': view.physicalSize.width.round(),
      'alto': view.physicalSize.height.round(),
      'cpu_nucleos': Platform.numberOfProcessors,
      'carga_ms': loadTimes,
      // Mallas visibles por rama de la escena (lo más que hubo): cuántos
      // dibujos pone cada sistema (`rendimiento.md` §4.4).
      'mallas': census,
      'mallas_media': censusMean,
      // De dónde sale el vaivén entre cuadros (`rendimiento.md` §4.9).
      'cadencia': FrameCadence(_cadence,
              tickMs: [for (final f in recorder.frames) f.frameMs])
          .toJson(),
    });
    File('perf_medicion.json')
        .writeAsStringSync(const JsonEncoder.withIndent(' ').convert(json));
    exit(0);
  }
}
