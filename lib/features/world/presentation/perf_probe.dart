import 'dart:async';
import 'dart:io';
import 'dart:math' as math;
import 'dart:ui' show FramePhase, FrameTiming, Size;

import 'package:flutter/scheduler.dart';
import 'package:flutter_scene/scene.dart';
import 'package:flutter/services.dart' show LogicalKeyboardKey;
import 'package:vector_math/vector_math.dart' as vm;

import '../../../core/perf/young_heap.dart';
import '../../../core/display/draw_distance.dart';
import '../../../core/perf/mem_log.dart';
import '../../../core/perf/stall_watch.dart';
import '../../../core/perf/vm_probe.dart';
import '../../../core/workers/worker_pool.dart';
import '../../building/domain/build_materials.dart';
import '../../building/domain/pieces.dart';
import '../../building/presentation/building_controller.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../digging/domain/dig_materials.dart';
import '../../digging/presentation/dig_controller.dart';
import '../../flight/domain/flight_input.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../player/domain/traveler_body.dart';
import '../../resources/domain/resource_nodes.dart';
import '../../scenery/presentation/scenery_renderer.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';
import 'branch_cost.dart';
import 'node_census.dart';
import 'toma_fija.dart';
import 'world_game.dart';

/// `--prueba-rendimiento <carpeta> [--minutos N]` (`rendimiento.md` §9.3):
/// juega sola en el arenero (quieta, caminando, con el hacha, el pico y el
/// martillo, de día y de noche) y cada 30 s anota los FPS, el cuadro p95 y
/// el peor, la memoria privada y lo que crece (las cachés de [MemLog]).
/// Al final escribe el veredicto en `prueba_rendimiento.txt` y se cierra:
/// código 0 si pasa, 1 si el promedio baja de [minFps] o la memoria crece
/// sin techo.
abstract final class PerfProbe {
  static String? dir;

  /// Minutos que juega (`--minutos`).
  static double minutes = 12;

  /// El promedio mínimo (después del primer minuto).
  static const minFps = 58.0;

  /// Lo que puede subir la memoria privada entre el segundo y el último
  /// tercio de la corrida (MB) sin que cuente como «sin techo».
  static const maxGrowthMb = 150;

  /// Segundos de cada fase.
  static final phaseSec =
      double.tryParse(Platform.environment['ALAS_FASE_S'] ?? '') ?? 40.0;

  /// Lo que se acomoda al empezar y no cuenta (s).
  static final _warm = Platform.environment['ALAS_FASE_S'] == null ? 60 : phaseSec;

  /// Cada parte de la lógica y del render por fase: suma, peor y cuántas.
  static final Map<String, Map<String, List<double>>> _phaseLaps = {};

  static final _phases = [
    // `ALAS_FASE=caminar`: solo esa (o varias con comas), para un A/B
    // corto. `bosque-quieto`, `bosque-caminar` y `bosque-correr` empiezan
    // cada vez en el bosque más tupido (`rendimiento.md` §10.13).
    if (Platform.environment['ALAS_FASE'] case final only?)
      ...only.split(',')
    else ...['quieto', 'caminar', 'hacha', 'pico', 'martillo'],
  ];

  static final StringBuffer _log = StringBuffer(), _hitchLines = StringBuffer();

  // ── CPU por fase (`rendimiento.md` §10, etapa 0) ────────────────────
  static final Map<String, List<List<double>>> _phaseMs = {};

  /// Tick, render y dibujos de un cuadro, a la fase en curso. Los primeros
  /// 5 s de cada fase no cuentan (el cambio de herramienta y de sitio).
  static void _phaseSample(Map<String, double> l, double dt, double hour) {
    if (_t < _warm || _t % phaseSec < 5) return;
    final t = l['tick'], r = l['render'];
    if (t == null || r == null) return;
    if (WorldGame.lapPasses) {
      _rows.add({
        ...l,
        'hueco': _gapWatch.elapsedMicroseconds / 1000,
        '#limpieza': YoungHeap.swept() ? 1 : 0,
      });
      _gapWatch
        ..reset()
        ..start();
    }
    final night = hour < 6 || hour > 19;
    final v = _phaseMs[
            '${night ? 'noche' : 'día'} ${_phases[_phase % _phases.length]}'] ??=
        [[], [], [], []];
    final laps = _phaseLaps[_phases[_phase % _phases.length]] ??= {};
    l.forEach((k, x) {
      final s = laps[k] ??= [0, 0, 0];
      s[0] += x;
      s[1] = math.max(s[1], x);
      s[2]++;
    });
    v[0].add(t);
    v[1].add(r);
    v[2].add(l['#draws'] ?? 0);
    v[3].add(dt * 1000);
  }

  /// `ALAS_CUADROS=1`: todas las partes de cada cuadro, a `cuadros.csv`, para
  /// ver qué tienen en común los lentos (`rendimiento.md` §10.21).
  static final List<Map<String, double>> _rows = [];
  static final Stopwatch _gapWatch = Stopwatch();

  static void _writeRows() {
    if (_rows.isEmpty) return;
    final keys = {for (final r in _rows) ...r.keys}.toList()..sort();
    final out = StringBuffer(keys.join(';'))..writeln();
    for (final r in _rows) {
      out.writeln([for (final k in keys) (r[k] ?? 0).toStringAsFixed(3)]
          .join(';'));
    }
    File('$dir${_sep}cuadros.csv').writeAsStringSync('$out');
  }

  static double _branchClock = 0;

  static void _writePhases() {
    _writeRows();
    if (BranchCost.instance?.toJson() case final cost?) {
      File('$dir${_sep}ramas.json').writeAsStringSync('$cost');
    }
    final out = StringBuffer(
        'fase;cuadros;tick_m;tick95;render_m;render95;suma95;draws;hueco95\n');
    double mean(List<double> v) => v.reduce((a, b) => a + b) / v.length;
    double p95(List<double> v) =>
        ([...v]..sort())[(v.length * 0.95).floor().clamp(0, v.length - 1)];
    for (final e in _phaseMs.entries) {
      final [t, r, d, g] = e.value;
      final sum = [for (var i = 0; i < t.length; i++) t[i] + r[i]];
      out.writeln([
        e.key,
        t.length,
        for (final x in [mean(t), p95(t), mean(r), p95(r), p95(sum), mean(d), p95(g)])
          x.toStringAsFixed(2),
      ].join(';'));
    }
    final parts = StringBuffer('fase;parte;media;peor\n');
    for (final e in _phaseLaps.entries) {
      final rows = e.value.entries.toList()
        ..sort((a, b) => b.value[0].compareTo(a.value[0]));
      for (final r in rows) {
        parts.writeln('${e.key};${r.key};'
            '${(r.value[0] / r.value[2]).toStringAsFixed(3)};'
            '${r.value[1].toStringAsFixed(2)}');
      }
    }
    File('$dir${_sep}secciones.txt').writeAsStringSync(
        [for (final e in DigController.tally.entries) '${e.key}: ${e.value}']
            .join('\n'));
    File('$dir${_sep}partes.csv').writeAsStringSync('$parts');
    File('$dir${_sep}fases.csv').writeAsStringSync('$out');
  }

  static void _nodesLine(WorldGame game) {
    final c = NodeCensus()..step(game.scene);
    SchedulerBinding.instance.addPostFrameCallback((_) {
      final n = c.step(game.scene);
      if (n == null) return;
      final rows = n.entries.toList()
        ..sort((a, b) =>
            (b.value['nodos'] ?? 0).compareTo(a.value['nodos'] ?? 0));
      final sent = InstancedMeshComponent.uploads ??= {};
      final most = sent.entries.toList()
        ..sort((a, b) => b.value.compareTo(a.value));
      File('$dir${_sep}subidas.txt').writeAsStringSync(
          'fase=${_phases[math.max(0, _phase) % _phases.length]}\n'
          '${most.take(60).map((e) => '${e.value} ${e.key}').join('\n')}\n',
          mode: FileMode.append);
      sent.clear();
      File('$dir${_sep}nodos.txt').writeAsStringSync(
          'fase=${_phases[math.max(0, _phase) % _phases.length]} '
          '${rows.map((e) => '${e.key}:${e.value}').join(' ')}\n',
          mode: FileMode.append);
    });
  }
  static String get _sep => Platform.pathSeparator;

  static void _line(String s) {
    _log.writeln(s);
    try {
      File('$dir${_sep}prueba_rendimiento.txt').writeAsStringSync('$_log');
    } catch (_) {}
  }

  static double _t = 0, _useAt = 0, _treeAt = 0;
  static int _phase = -1;

  // ── Desglose del costo por rama (`rendimiento.md` §9.8) ─────────────
  // `ALAS_DESGLOSE=1`: cada 30 s, una captura del grafo de render (draws,
  // triángulos y CPU por pase y por rama) en `desglose.txt`; y en cada
  // fase quieta, la vegetación y el pasto se esconden 6 s cada uno entre
  // tramos de base, anotando la hora de cada tramo en `tramos.txt` (para
  // cruzarla con el uso de la GPU que anota nvidia-smi afuera).

  // ── Distancia de dibujado (§9.8, etapa C) ───────────────────────────
  // `ALAS_AB_DIST=1`: cada vuelta entera usa una distancia (Media, Corta,
  // Larga, …) para medir su costo en la misma partida. En cada fase
  // quieta, la misma vista con Media, Corta, Larga y otra vez Media
  // (`distancia.txt` anota la de cada muestra).

  static bool get _distAb => Platform.environment['ALAS_AB_DIST'] == '1';
  static double _distStep = -1;

  static DrawDistance get _cycleDistance => const [
        DrawDistance.medium,
        DrawDistance.short,
        DrawDistance.long,
      ][(math.max(0, _phase) ~/ _phases.length) % 3];

  static void _distanceStep(String name) {
    final local = _t - _phase * phaseSec;
    final cycle = _phase ~/ _phases.length;
    if (local < _distStep) _distStep = -1;
    void at(double s, void Function() f) {
      if (local >= s && _distStep < s) f();
    }

    if (name != 'quieto') {
      DrawDistance.current = _cycleDistance;
    } else {
      at(0, () => DrawDistance.current = DrawDistance.medium);
      at(4, () => _photo('d${cycle}_1media'));
      at(4.2, () => DrawDistance.current = DrawDistance.short);
      at(6, () => _photo('d${cycle}_2corta'));
      at(6.2, () => DrawDistance.current = DrawDistance.long);
      at(8, () => _photo('d${cycle}_3larga'));
      at(8.2, () => DrawDistance.current = DrawDistance.medium);
      at(10, () => _photo('d${cycle}_4media'));
      at(10.2, () => DrawDistance.current = _cycleDistance);
    }
    _distStep = local;
  }

  /// Pide una foto de la ventana (la saca un script de afuera al ver el
  /// archivo `<nombre>.pedir`).
  static void _photo(String name) {
    final d = dir;
    if (d != null) File('$d$_sep$name.pedir').writeAsStringSync('');
  }

  static bool get _breakdownOn =>
      Platform.environment['ALAS_DESGLOSE'] == '1';

  static int _winFrames = 0, _winBuild = 0, _winRaster = 0;
  static String? _winTag;
  static DateTime _winStart = DateTime.now();
  static Node? _hidden;

  /// Los tramos de la fase quieta (segundos desde que empieza).
  static const _sweep = [
    (6.0, 'base'),
    (12.0, 'sin-scenery'),
    (18.0, 'base'),
    (24.0, 'sin-grass-v2'),
    (30.0, 'base'),
    (36.0, null),
  ];

  static void _hideSweep(WorldGame game) {
    final local = _t - _phase * phaseSec;
    String? tag;
    var started = false;
    for (final (at, name) in _sweep) {
      if (local >= at) {
        tag = name;
        started = true;
      }
    }
    if (!started || tag == _winTag) return;
    _closeWindow();
    _hidden?.visible = true;
    _hidden = null;
    _winTag = tag;
    if (tag == null) return;
    if (tag.startsWith('sin-')) {
      final branch = tag.substring(4);
      for (final n in game.scene.root.children) {
        if (n.name == branch) {
          _hidden = n..visible = false;
          break;
        }
      }
    }
    _winFrames = _winBuild = _winRaster = 0;
    _winStart = DateTime.now();
  }

  static void _closeWindow() {
    final tag = _winTag, d = dir;
    if (tag == null || d == null || _winFrames == 0) return;
    // Se descarta el primer medio segundo (el cambio recién hecho).
    File('$d${_sep}tramos.txt').writeAsStringSync(
        '${_winStart.toIso8601String()} ${DateTime.now().toIso8601String()} '
        'fase=${_phase ~/ _phases.length} tramo=$tag cuadros=$_winFrames '
        'buildUs=${_winBuild ~/ _winFrames} rasterUs=${_winRaster ~/ _winFrames}\n',
        mode: FileMode.append);
  }

  static Future<void> _captureBreakdown(WorldGame game, Stopwatch watch) async {
    final d = dir;
    if (d == null || _hidden != null) return;
    try {
      Scene.debugAllowRenderGraphCapture = true;
      final r = await game.scene.captureRenderGraph(
          request: const RenderGraphCaptureRequest(captureImages: false));
      // Por rama: draws y triángulos de color (opaco + translúcido) y de
      // sombra/profundidad.
      final by = <String, List<int>>{};
      final passes = <String>[];
      final top = <(int, String)>[];
      for (final p in r.passes) {
        passes.add('${p.name}:${(p.cpuMicros / 100).round() / 10}');
        for (final dr in p.draws) {
          final parts = (dr.nodePath ?? '-').split('/');
          final branch = parts.length > 1 ? parts[1] : parts[0];
          // 0 color (opaco + translúcido), 1 sombra, 2 profundidad previa.
          final k = switch (dr.phase) {
            DrawPhase.opaque || DrawPhase.translucent => 0,
            DrawPhase.shadow => 1,
            _ => 2,
          };
          final tris = dr.vertexCount ~/ 3 * math.max<int>(1, dr.instanceCount);
          final v = by.putIfAbsent(branch, () => List.filled(6, 0));
          v[k * 2]++;
          v[k * 2 + 1] += tris;
          top.add((tris, '${dr.phase.name}:${dr.nodePath}'
              ' v=${dr.vertexCount} i=${dr.instanceCount}'));
        }
      }
      final rows = by.entries.toList()
        ..sort((a, b) => (b.value[1] + b.value[3] + b.value[5])
            .compareTo(a.value[1] + a.value[3] + a.value[5]));
      top.sort((a, b) => b.$1.compareTo(a.$1));
      File('$d${_sep}desglose.txt').writeAsStringSync(
          't=${(watch.elapsedMilliseconds / 60000).toStringAsFixed(1)}min '
          'fase=${_phases[math.max(0, _phase) % _phases.length]} '
          'pases[ms] ${passes.join(' ')} | ramas[draws/tris color, sombra, '
          'profundidad] ${rows.map((e) => '${e.key}:${e.value[0]}/${e.value[1]},'
              '${e.value[2]}/${e.value[3]},${e.value[4]}/${e.value[5]}').join(' ')}'
          ' | instancias ${SceneryRenderer.current?.debugLayers.map((l) => l.debugInstances).join(' ') ?? '-'}'
          ' | mayores ${top.take(12).map((e) => '${e.$1}=${e.$2}').join(' ; ')}\n',
          mode: FileMode.append);
    } catch (e) {
      File('$d${_sep}desglose.txt')
          .writeAsStringSync('error $e\n', mode: FileMode.append);
    }
  }

  /// El árbol que está talando (fase «hacha») y hacia dónde lo mira.
  static ResourceNode? _tree;
  static vm.Vector3? _toward;
  static int felled = 0;

  /// Lo llama la página del juego al terminar de cargar.
  static Future<void> pageReady(WorldGame game) async {
    if (dir == null) return;
    Directory(dir!).createSync(recursive: true);
    WorldGame.lapPasses = Platform.environment['ALAS_CUADROS'] == '1';
    _line('Prueba de rendimiento (rendimiento.md §9.3), ${DateTime.now()}');
    _line('$minutes min; fases de ${phaseSec.toStringAsFixed(0)} s: '
        '${_phases.join(', ')}; cada vuelta, +3 h de reloj');
    // Que se acomode antes de jugar.
    await Future<void>.delayed(const Duration(seconds: 10));
    // Tick + render de flutter_scene por cuadro (acumulado), para
    // compararlo con el build de Flutter (buildMs10): la diferencia es lo
    // de los widgets.
    var gameSum = 0.0, gameFrames = 0;
    MemLog.size('juegoMs10',
        () => gameFrames == 0 ? 0 : (gameSum / gameFrames * 10).round());
    game.scriptInput = (dt) {
      final l = game.lastLaps;
      _phaseSample(l, dt, game.hour.value);
      // `ALAS_RAMAS` a pie: lo que cuesta cada rama (§10.8).
      _branchClock += dt;
      BranchCost.instance?.frame(
          game.scene, _branchClock, l['render'] ?? 0, l['#draws'] ?? 0);
      if (l['tick'] case final t?) {
        gameSum += t + (l['render'] ?? 0);
        gameFrames++;
      }
      return _input(game, dt);
    };
    // Los tirones, con sus partes, a `tirones.txt`.
    final hitches = File('$dir${_sep}tirones.txt');
    final clock = Stopwatch()..start();
    // Testigos del GC grande (§9.6.1): cada 100 ms un objeto que vive
    // 4 s (pasa a la generación vieja) y después se suelta. Solo los
    // junta un GC de la generación vieja: su finalizador dice cuándo.
    unawaited(VmProbe.start(dir!));
    // Cola de cada pool (acumulado): trabajos que esperaron más de 250 ms
    // y la peor espera. Si suben, los trozos cercanos tardan en salir
    // (`rendimiento.md` §9.6.2).
    MemLog.size('distancia', () => (DrawDistance.scale * 10).round());
    MemLog.size('colaTrozos250', () => WorkerPool.shared.waitsOver250);
    MemLog.size('colaTrozosPeorMs', () => WorkerPool.shared.maxWaitMs);
    MemLog.size('colaLenta250', () => WorkerPool.heavy.waitsOver250);
    MemLog.size('colaLentaPeorMs', () => WorkerPool.heavy.maxWaitMs);
    // Recorre todos los hilos de Windows 20 veces por segundo: gasta casi
    // un núcleo, así que solo se prende a pedido (`rendimiento.md` §10.13).
    if (Platform.environment['ALAS_VIGIA'] == '1') {
      unawaited(StallWatch.start('$dir${_sep}parado.txt'));
    }
    final gcFile = File('$dir${_sep}gc.txt');
    var gcLast = -1.0;
    var gcBatch = 0;
    final gcSeen = Finalizer<int>((_) {
      final now = clock.elapsedMilliseconds / 1000;
      if (now - gcLast > 0.5 && gcBatch > 0) {
        try {
          gcFile.writeAsStringSync(
              't=${(gcLast / 60).toStringAsFixed(2)}min testigos=$gcBatch\n',
              mode: FileMode.append);
        } catch (_) {}
        gcBatch = 0;
      }
      gcLast = now;
      gcBatch++;
    });
    final witnesses = <Object>[];
    Timer.periodic(const Duration(milliseconds: 100), (_) {
      final w = Object();
      gcSeen.attach(w, 0);
      witnesses.add(w);
      if (witnesses.length > 40) witnesses.removeAt(0);
    });
    WorldGame.hitchLog = (line) {
      try {
        final now = clock.elapsedMilliseconds / 1000;
        // En memoria hasta el final: escribir al disco en cada cuadro lento
        // hacía otro (`rendimiento.md` §10.14).
        _hitchLines.write(
            't=${(clock.elapsedMilliseconds / 60000).toStringAsFixed(2)}min '
            'fase=${_phases[math.max(0, _phase) % _phases.length]} $line '
            'gcViejoHace=${gcLast < 0 ? '-' : (now - gcLast).toStringAsFixed(1)}s\n');
      } catch (_) {}
    };

    // ¿El hilo de Dart estuvo parado? Un timer de 5 ms que se atrasa
    // dice que sí; si no se atrasa, el cuadro esperó al raster.
    final beat = Stopwatch()..start();
    var beatLast = 0;
    Timer.periodic(const Duration(milliseconds: 5), (_) {
      final now = beat.elapsedMilliseconds;
      if (now - beatLast > 200) {
        WorldGame.hitchLog?.call('dart parado=${now - beatLast}ms');
      }
      beatLast = now;
    });
    // Acumulados desde el inicio (memlog.txt también lee estas cifras:
    // si se reiniciaran al leerlas, cada archivo vería la mitad).
    var slowBuild = 0, slowRaster = 0, slowWait = 0;
    MemLog.size('lentosUI', () => slowBuild);
    MemLog.size('lentosRaster', () => slowRaster);
    MemLog.size('lentosEspera', () => slowWait);
    // Promedio del build de la UI y del raster (ms ×10) desde el inicio.
    // El build es el tick, el render de flutter_scene y los widgets:
    // restando tickMs10 y renderMs10 queda lo de los widgets.
    var buildSum = 0, rasterSum = 0, timedFrames = 0;
    MemLog.size('buildMs10',
        () => timedFrames == 0 ? 0 : (buildSum / timedFrames / 100).round());
    MemLog.size('rasterMs10',
        () => timedFrames == 0 ? 0 : (rasterSum / timedFrames / 100).round());
    FrameTiming? prevTiming;
    final stamps = <int>[];
    void onTimings(List<FrameTiming> t) {
      for (final f in t) {
        final pf = prevTiming;
        prevTiming = f;
        if (pf != null && f.totalSpan.inMilliseconds > WorldGame.hitchOver * 1000) {
          int us(FrameTiming x, FramePhase p) => x.timestampInMicroseconds(p);
          WorldGame.hitchLog?.call('fases '
              'rasterAnteriorTermina=${((us(pf, FramePhase.rasterFinish) - us(f, FramePhase.vsyncStart)) / 1000).round()} '
              'buildEmpieza=${((us(f, FramePhase.buildStart) - us(f, FramePhase.vsyncStart)) / 1000).round()} '
              'rasterEmpieza=${((us(f, FramePhase.rasterStart) - us(f, FramePhase.vsyncStart)) / 1000).round()} '
              'rasterAnterior=${pf.rasterDuration.inMilliseconds}');
        }
        stamps.add(f.timestampInMicroseconds(FramePhase.vsyncStart));
        // Cuadros que pasan de 16 ms, por la fase culpable (§9.6.2).
        if (f.buildDuration.inMicroseconds > 16000) slowBuild++;
        buildSum += f.buildDuration.inMicroseconds;
        rasterSum += f.rasterDuration.inMicroseconds;
        _winFrames++;
        _winBuild += f.buildDuration.inMicroseconds;
        _winRaster += f.rasterDuration.inMicroseconds;
        timedFrames++;
        if (f.rasterDuration.inMicroseconds > 16000) slowRaster++;
        if (f.vsyncOverhead.inMicroseconds > 16000) slowWait++;
        // Un cuadro lento según Flutter: cuánto fue del hilo de la UI
        // (build: el tick, el render de flutter_scene y lo de Dart) y
        // cuánto del de raster (el driver GL, las subidas a la GPU).
        if (f.totalSpan.inMilliseconds > WorldGame.hitchOver * 1000) {
          WorldGame.hitchLog?.call('flutter total=${f.totalSpan.inMilliseconds}ms '
              'build=${f.buildDuration.inMilliseconds} '
              'raster=${f.rasterDuration.inMilliseconds} '
              'espera=${f.vsyncOverhead.inMilliseconds}');
        }
      }
    }

    SchedulerBinding.instance.addTimingsCallback(onTimings);
    final windows = <(double fps, int mb)>[];
    final watch = Stopwatch()..start();
    var windowStart = 0;
    while (watch.elapsedMilliseconds < minutes * 60000) {
      await Future<void>.delayed(const Duration(seconds: 30));
      final s = stamps.sublist(windowStart)..sort();
      windowStart = stamps.length;
      final gaps = [
        for (var i = 1; i < s.length; i++) (s[i] - s[i - 1]) / 1000,
      ]..sort();
      final span = s.length < 2 ? 1 : (s.last - s.first) / 1e6;
      final fps = s.length < 2 ? 0.0 : (s.length - 1) / span;
      final p95 = gaps.isEmpty ? 0 : gaps[(gaps.length * 0.95).floor()];
      final worst = gaps.isEmpty ? 0 : gaps.last;
      final mb = MemLog.privateBytes() >> 20;
      windows.add((fps, mb));
      if (_breakdownOn) unawaited(_captureBreakdown(game, watch));
      _nodesLine(game);
      // Qué se dibuja, por rama de la escena: mallas, en la vista, con
      // sombra e instancias (para el culling, §9.7).
      try {
        final c = game.census().entries.toList()
          ..sort((a, b) =>
              (b.value['mallas'] ?? 0).compareTo(a.value['mallas'] ?? 0));
        File('$dir${_sep}censo.txt').writeAsStringSync(
            't=${(watch.elapsedMilliseconds / 60000).toStringAsFixed(1)}min '
            'fase=${_phases[math.max(0, _phase) % _phases.length]} '
            '${c.map((e) => '${e.key}:${e.value['mallas'] ?? 0}/${e.value['vista'] ?? 0}/${e.value['sombra'] ?? 0}').join(' ')}\n',
            mode: FileMode.append);
      } catch (_) {}
      if (DrawCensus.on) {
        try {
          File('$dir${_sep}dibujos.csv').writeAsStringSync(DrawCensus.take());
        } catch (_) {}
      }
      try {
        File('$dir${_sep}censo_lejos.txt').writeAsStringSync(
            't=${(watch.elapsedMilliseconds / 60000).toStringAsFixed(1)}min '
            'fase=${_phases[math.max(0, _phase) % _phases.length]} '
            '${_distanceCensus(game)}\n',
            mode: FileMode.append);
      } catch (_) {}
      _line('t=${(watch.elapsedMilliseconds / 60000).toStringAsFixed(1)}min '
          'fase=${_phases[math.max(0, _phase) % _phases.length]} '
          'hora=${game.hour.value.toStringAsFixed(1)} '
          'fps=${fps.toStringAsFixed(1)} p95=${p95.toStringAsFixed(1)}ms '
          'peor=${worst.toStringAsFixed(0)}ms privada=${mb}MB '
          'taladosPrueba=$felled '
          '| ${MemLog.sizesLine()}');
    }
    SchedulerBinding.instance.removeTimingsCallback(onTimings);
    game.scriptInput = null;
    _writePhases();

    // El veredicto: sin el primer minuto (se acomoda).
    final rest = windows.skip(2).toList();
    final avg = rest.isEmpty
        ? 0.0
        : rest.map((w) => w.$1).reduce((a, b) => a + b) / rest.length;
    final third = (rest.length / 3).floor();
    double meanMb(Iterable<(double, int)> w) =>
        w.isEmpty ? 0 : w.map((x) => x.$2).reduce((a, b) => a + b) / w.length;
    final mid = meanMb(rest.skip(third).take(third));
    final last = meanMb(rest.skip(rest.length - third));
    final growth = last - mid;
    final fpsOk = avg >= minFps;
    final memOk = third == 0 || growth <= maxGrowthMb;
    _line('');
    _line('FPS promedio ${avg.toStringAsFixed(1)} (mínimo $minFps): '
        '${fpsOk ? 'bien' : 'MAL'}');
    _line('Memoria: tercio del medio ${mid.toStringAsFixed(0)} MB, último '
        '${last.toStringAsFixed(0)} MB, sube ${growth.toStringAsFixed(0)} '
        '(tope $maxGrowthMb): ${memOk ? 'bien' : 'MAL'}');
    hitches.writeAsStringSync(_hitchLines.toString());
    _line(fpsOk && memOk ? 'PASA' : 'FALLA');
    exit(fpsOk && memOk ? 0 : 1);
  }

  /// La entrada de cada cuadro: camina, gira y usa la herramienta de la
  /// fase.
  static FlightInput? _input(WorldGame game, double dt) {
    _t += dt;
    final phase = (_t / phaseSec).floor();
    final camp = CampController.live;
    if (phase != _phase) {
      _phase = phase;
      final name = _phases[phase % _phases.length];
      if (name.startsWith('bosque-')) TomaFija.stand(game);
      // Cada vuelta entera, 3 h más: pasa por el día y la noche.
      if (phase > 0 && phase % _phases.length == 0) game.advanceHours(3);
      final tool = switch (name) {
        'hacha' => Items.hacha,
        'pico' => DigItems.pico,
        'martillo' => BuildMaterials.martillo,
        _ => null,
      };
      if (camp != null) {
        var slot = -1;
        for (var i = 0; i < Inventory.hotbarSize; i++) {
          if (tool != null && camp.inventory.slots[i]?.id == tool) slot = i;
        }
        // Sin herramienta: una casilla vacía (o la última).
        if (slot < 0) {
          slot = Inventory.hotbarSize - 1;
          for (var i = 0; i < Inventory.hotbarSize; i++) {
            if (camp.inventory.slots[i] == null) {
              slot = i;
              break;
            }
          }
        }
        camp.select(slot);
      }
    }
    final name = _phases[phase % _phases.length];
    if (name == 'quieto' && _breakdownOn) _hideSweep(game);
    if (_distAb) _distanceStep(name);
    final every = switch (name) {
      'hacha' => 0.9,
      'pico' => 0.5,
      'martillo' => 1.5,
      _ => 0.0,
    };
    // Con el hacha, parada delante de un árbol de verdad: lo tala entero
    // (deja tocón y troncos, como al jugar) y sigue con el próximo.
    if (name == 'hacha' && camp != null) {
      if (!_chopTree(game, camp)) return const FlightInput();
    }
    if ((name == 'pico' || name == 'martillo') && game.lookPitch < 0.5) {
      // El pico y el martillo, mirando al suelo de delante (positivo:
      // hacia abajo).
      game.look(0, (0.6 - game.lookPitch) / FollowCamera.sensitivity);
    }
    if (every > 0 && _t - _useAt >= every) {
      _useAt = _t;
      if (name == 'martillo') {
        // El clic del martillo lo toma la obra: coloca la pieza que mira
        // (un piso por clic, mientras alcancen los materiales).
        final b = BuildingController.live;
        if (b != null) {
          // Primera mitad de la fase, pisos; después paredes, y a cada
          // pared que mira le abre un hueco con X (`construccion_v3.md`
          // §5), como hace el dueño.
          final half = (_t % phaseSec) > phaseSec / 2;
          final want = Pieces.all.indexWhere(
              (d) => d.id == (half ? Pieces.pared : Pieces.suelo));
          if (want >= 0) b.selected.value = want;
          b.primary();
          scheduleMicrotask(b.release);
          if (half) {
            b.hammerKey(LogicalKeyboardKey.keyX, shift: false, ctrl: false);
          }
        }
      } else {
        camp?.use();
        // Soltar al cuadro siguiente (el clic, no mantenido).
        scheduleMicrotask(() => camp?.useUp());
      }
    }
    return switch (name) {
      'quieto' || 'hacha' || 'bosque-quieto' => const FlightInput(),
      // En círculo, para no salirse del bosque.
      'bosque-caminar' => const FlightInput(turn: 0.25, pitch: 1),
      'bosque-correr' => const FlightInput(turn: 0.25, pitch: 1, boost: true),
      'caminar' => const FlightInput(turn: 0.25, pitch: 1),
      // Con herramienta: paso lento y giro suave, para dar con árboles,
      // roca y suelo distintos.
      _ => const FlightInput(turn: 0.12, pitch: 0.35),
    };
  }

  /// Busca el árbol de pie más cercano, se para delante mirándolo a la
  /// altura del tajo y vuelve true cuando ya puede golpear.
  static bool _chopTree(WorldGame game, CampController camp) {
    final rider = game.localState.rider;
    var t = _tree;
    // ¿Sigue de pie? Si no, el próximo.
    if (t != null && camp.nearestTree(t.base, 0.3) == null) {
      felled++;
      t = _tree = null;
    }
    if (t == null || _t - _treeAt > 30) {
      // Cada vez más lejos: el prado se queda sin árboles.
      t = camp.nearestTree(rider.position, 80, beyond: 0.5) ??
          camp.nearestTree(rider.position, 250, beyond: 0.5);
      if (t == null) return false;
      _tree = t;
      _treeAt = _t;
      final away = rider.position - t.base;
      final flat = away - t.up * away.dot(t.up);
      _toward = flat.length2 > 1e-6
          ? -flat.normalized()
          : t.up.cross(vm.Vector3(0, 1, 0.3)).normalized();
    }
    final toward = _toward!;
    final r = t.trunkRadius * t.scale;
    final at = t.base - toward * (r + 0.42);
    final up = at.normalized();
    rider.position.setFrom(up * (game.flightWorld.surfaceRadius(up) + 0.12));
    final f = toward - up * toward.dot(up);
    rider.forward = f.normalized();
    rider.speed = 0;
    rider.mode = MotionMode.grounded;
    // La vista hacia el tronco, a la altura del tajo.
    final h = game.cameraHeading;
    var want = toward - up * toward.dot(up);
    if (h.length2 > 1e-8 && want.length2 > 1e-8) {
      want = want.normalized();
      final angle = math.atan2(h.cross(want).dot(up), h.dot(want));
      final eyeH = TravelerBody.feetBelowCenter + TravelerBody.eyeAboveCenter();
      final pitch = math.atan2(eyeH - t.hitHeight, r + 0.42);
      game.look(angle / FollowCamera.sensitivity,
          (pitch - game.lookPitch) / FollowCamera.sensitivity);
    }
    return _t - _treeAt > 0.6;
  }
}

/// Mallas en la vista por rama y por distancia a la cámara (§9.7): cuáles
/// se dibujan lejos y podrían no dibujarse. Tramos: <100 u, <300, <800,
/// más lejos y sin caja (se dibujan siempre). Rama:c/m/l/ll/sc.
String _distanceCensus(WorldGame game) {
  final cam = game.scene.camera;
  if (cam == null) return '';
  final eye = cam.position;
  final out = <String, List<int>>{};
  void walk(Node n, List<int> into) {
    if (!n.visible) return;
    final mesh = n.mesh;
    final inst = n.getComponent<InstancedMeshComponent>();
    final draws = (mesh?.primitives.length ?? 0) + (inst == null ? 0 : 1);
    if (draws > 0 && n.isVisibleTo(cam, const Size(1920, 1080))) {
      final b = mesh?.localBounds;
      if (b == null || inst != null) {
        into[4] += draws;
      } else {
        final c = n.globalTransform.transformed3(b.center);
        final d = c.distanceTo(eye);
        into[d < 100 ? 0 : d < 300 ? 1 : d < 800 ? 2 : 3] += draws;
      }
    }
    for (final c in n.children) {
      walk(c, into);
    }
  }

  for (final top in game.scene.root.children) {
    walk(top, out[top.name.isEmpty ? '(sin nombre)' : top.name] ??= [0, 0, 0, 0, 0]);
  }
  final e = out.entries.where((e) => e.value.any((v) => v > 0)).toList()
    ..sort((a, b) => (b.value[2] + b.value[3]).compareTo(a.value[2] + a.value[3]));
  return e.map((e) => '${e.key}:${e.value.join('/')}').join(' ');
}
