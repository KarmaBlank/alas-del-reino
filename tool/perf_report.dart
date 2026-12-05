// Junta `perf_medicion.json` (el juego con `--medir`) y el CSV de
// `nvidia-smi` y escribe el reporte en `docs/perf/` (`rendimiento.md`).
//
// dart run tool/perf_report.dart <perf_medicion.json> <gpu.csv> <salida.md>
import 'dart:convert';
import 'dart:io';

import 'package:alas_del_reino/features/world/domain/gpu_model.dart';
import 'package:alas_del_reino/features/world/domain/perf_stats.dart';

/// PassMark de un núcleo (`rendimiento.md` §6).
const _cpuRef = 3360.0; // Ryzen 5 5600
const _cpuTargets = {
  'Ryzen 5 2600': 2280.0,
  'i5-8400': 2370.0,
  'i5-4460': 1960.0,
};

void main(List<String> args) {
  if (args.length < 3) {
    stderr.writeln('uso: perf_report.dart medicion.json gpu.csv salida.md');
    exit(64);
  }
  final m = jsonDecode(File(args[0]).readAsStringSync()) as Map;
  final samples = _readGpu(File(args[1]));
  final maxClock = samples.isEmpty
      ? 1.0
      : samples.map((s) => s.$2.clockMhz).reduce((a, b) => a > b ? a : b);
  final maxClockCard = samples.isEmpty ? maxClock : samples.first.$3;
  final pixels = (m['ancho'] as num).toInt() * (m['alto'] as num).toInt();
  final scale = (m['escala'] as num).toDouble();

  final out = StringBuffer()
    ..writeln('# Medición de rendimiento ${m['fecha']}')
    ..writeln()
    ..writeln('Calidad **${m['calidad']}** (escala ${_f(scale, 2)}), '
        'ventana ${m['ancho']}×${m['alto']}, ${m['cpu_nucleos']} hilos. '
        'GPU medida: RTX 5070 (reloj máx. ${maxClockCard.round()} MHz). '
        'Ver `docs/specs/rendimiento.md`.')
    ..writeln()
    ..writeln('## Cuadro y CPU por escenario')
    ..writeln()
    ..writeln('| Escenario | cuadros | p50 ms | p95 | p99 | máx | 1 % low FPS '
        '| tick p95 | laps p95 más caros |')
    ..writeln('|---|---|---|---|---|---|---|---|---|');
  final total = m['total'] as Map;
  final gpuRows = <(String, PerfSummary, double)>[];
  final renderRows = <String>[];
  for (final e in (m['escenarios'] as List).cast<Map>()) {
    final c = e['cuadro'] as Map;
    final all = (e['laps_p95'] as Map).cast<String, num>();
    final laps = all.entries
        .where((l) => !l.key.startsWith('#') && l.key != 'render')
        .toList()
      ..sort((a, b) => b.value.compareTo(a.value));
    renderRows.add(
        '| ${e['nombre']} | ${_f(all['render'] ?? 0, 2)} | ${all['#draws'] ?? '-'} '
        '| ${all['#binds'] ?? '-'} | ${all['#builds'] ?? '-'} '
        '| ${laps.where((l) => l.key.startsWith('pase ')).take(4).map((l) => '${l.key.substring(5)} ${_f(l.value, 2)} (${(all['#d ${l.key.substring(5)}'] ?? 0).round()} draws)').join(', ')} |');
    out.writeln('| ${e['nombre']} | ${c['n']} | ${_f(c['p50'])} '
        '| ${_f(c['p95'])} | ${_f(c['p99'])} | ${_f(c['max'])} '
        '| ${_f(c['low1'], 0)} | ${_f((e['tick'] as Map)['p95'], 2)} '
        '| ${laps.where((l) => !l.key.startsWith('pase ')).take(3).map((l) => '${l.key} ${_f(l.value, 2)}').join(', ')} |');
    // Muestras de la GPU dentro de los tramos de este escenario.
    final spans = (e['tramos'] as List)
        .map((t) => ((t as List)[0] as int, t[1] as int))
        .toList();
    final frameMs = (c['media'] as num).toDouble();
    final busy = [
      for (final (_, s, _) in samples)
        if (spans.any((sp) => s.wallMs >= sp.$1 && s.wallMs <= sp.$2))
          GpuModel.busyMsAtMaxClock(s, frameMs, maxClockCard),
    ];
    if (busy.isNotEmpty) {
      gpuRows.add((e['nombre'] as String, PerfSummary.of(busy), frameMs));
    }
  }
  out
    ..writeln('| **todo** | ${total['n']} | ${_f(total['p50'])} '
        '| ${_f(total['p95'])} | ${_f(total['p99'])} | ${_f(total['max'])} '
        '| ${_f(total['low1'], 0)} | ${_f((m['tick'] as Map)['p95'], 2)} | |')
    ..writeln()
    ..writeln('Flutter (FrameTiming): build p95 '
        '${_f((m['flutter_build'] as Map)['p95'], 2)} ms, raster p95 '
        '${_f((m['flutter_raster'] as Map)['p95'], 2)} ms.')
    ..writeln();

  out
    ..writeln('## Dibujo en la CPU (flutter_scene, p95 por cuadro)')
    ..writeln()
    ..writeln('| Escenario | render ms | draws | binds | pipelines nuevos | pases más caros (ms) |')
    ..writeln('|---|---|---|---|---|---|')
    ..writeAll(renderRows, '\n')
    ..writeln()
    ..writeln();
  final tick95 = ((m['tick'] as Map)['p95'] as num).toDouble();
  out
    ..writeln('CPU (lógica, hilo principal) p95 escalada por núcleo: ')
    ..writeln(_cpuTargets.entries
        .map((c) => '${c.key} ${_f(tick95 * _cpuRef / c.value, 2)} ms')
        .join(' · '))
    ..writeln(' (tope 4 ms).')
    ..writeln();

  if (gpuRows.isEmpty) {
    out.writeln('Sin muestras de `nvidia-smi`: no hay estimación de GPU.');
  } else {
    out
      ..writeln('## GPU')
      ..writeln()
      ..writeln('ms ocupada por cuadro en la RTX 5070 normalizada al reloj '
          'máximo (media / p95), y FPS estimados a 1080p con la escala de '
          'cada calidad usando el p95 (±25 %).')
      ..writeln();
    final qualities = {'Alta': 1.0, 'Media': 0.7, 'Baja': 0.5};
    for (final (name, s, _) in gpuRows) {
      out
        ..writeln('### $name — ${_f(s.mean, 2)} / ${_f(s.p95, 2)} ms')
        ..writeln()
        ..writeln('| GPU | ${qualities.keys.join(' | ')} |')
        ..writeln('|---|${qualities.keys.map((_) => '---').join('|')}|');
      for (final g in GpuSpec.targets) {
        final cells = qualities.values.map((q) {
          final ms = GpuModel.estimate(
              refMs: s.p95,
              from: GpuSpec.rtx5070,
              to: g,
              measuredPixels: pixels,
              measuredScale: scale,
              renderScale: q);
          final fps = GpuModel.fps(ms);
          return '${_f(ms)} ms (${fps.round()}${fps >= 60 ? ' ✓' : ''})';
        });
        out.writeln('| ${g.name} | ${cells.join(' | ')} |');
      }
      out.writeln();
    }
  }
  File(args[2])
    ..parent.createSync(recursive: true)
    ..writeAsStringSync(out.toString());
  stdout.writeln('Reporte: ${args[2]}');
}

/// Filas de `nvidia-smi --query-gpu=timestamp,utilization.gpu,clocks.gr,
/// clocks.max.gr,... --format=csv,noheader,nounits`.
List<(int, GpuSample, double)> _readGpu(File f) {
  if (!f.existsSync()) return [];
  final out = <(int, GpuSample, double)>[];
  for (final line in f.readAsLinesSync()) {
    final c = line.split(',').map((s) => s.trim()).toList();
    if (c.length < 4) continue;
    final t = DateTime.tryParse(c[0].replaceAll('/', '-'));
    final util = double.tryParse(c[1]);
    final clock = double.tryParse(c[2]);
    final maxClock = double.tryParse(c[3]);
    if (t == null || util == null || clock == null || maxClock == null) {
      continue;
    }
    out.add((
      0,
      GpuSample(
          wallMs: t.millisecondsSinceEpoch,
          utilization: util / 100,
          clockMhz: clock),
      maxClock,
    ));
  }
  return out;
}

String _f(Object? v, [int d = 1]) => (v as num).toStringAsFixed(d);
