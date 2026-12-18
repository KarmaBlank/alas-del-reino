import 'dart:async';
import 'dart:io';
import 'dart:ui' show FramePhase, FrameTiming;

import 'package:flutter/scheduler.dart';

import '../../../app/native_loading.dart';
import '../../../core/perf/mem_log.dart';
import '../../../core/save/save_paths.dart';
import '../../world/presentation/world_game.dart';
import 'worlds.dart';

/// `--prueba-mundos <carpeta>` (`mundos.md` §8.6): crea dos mundos y va y
/// viene entre ellos y el de arranque sin cerrar el juego. En cada cambio
/// anota cuánto tardó, el peor cuadro de la carga, los FPS del mundo ya
/// cargado y la memoria privada; las fotos las saca un script de afuera
/// cuando cambia `estado.txt`. Escribe `prueba_mundos.txt` y se cierra.
abstract final class WorldSwitchProbe {
  static String? dir;

  /// Las semillas fijas de los dos mundos de la prueba.
  static const seeds = (918273, 55501);

  /// Cuántos cambios hace (A, B, arranque, A, B, arranque).
  static const switches = 6;

  static final StringBuffer _log = StringBuffer();
  static final List<String> _order = [];
  static final List<int> _privateMb = [];

  /// La memoria privada de cada visita a cada mundo después de un cambio
  /// (id → MB): se compara cada mundo consigo mismo, porque cada semilla
  /// pesa distinto.
  static final Map<String, List<int>> _byWorld = {};
  static final Stopwatch _switchWatch = Stopwatch();
  static int _done = 0;
  static double _loadWorstMs = 0;
  static double _allLoadWorstMs = 0;
  static double _worstFpsAvg = 1e9;
  static double _worstFrameMs = 0;
  static bool _seedsOk = true;
  static int _settled = 0;

  static String get _sep => Platform.pathSeparator;

  static void _state(String s) {
    try {
      File('$dir${_sep}estado.txt').writeAsStringSync(s);
    } catch (_) {}
  }

  static void _line(String s) {
    _log.writeln(s);
    try {
      File('$dir${_sep}prueba_mundos.txt').writeAsStringSync('$_log');
    } catch (_) {}
  }

  static Future<void> _wait(double s) =>
      Future<void>.delayed(Duration(milliseconds: (s * 1000).round()));

  static int _mb(int b) => (b / (1 << 20)).round();

  /// Los cuadros de [seconds] s: (FPS media, peor ms).
  static Future<(double, double)> _frames(double seconds) async {
    final stamps = <int>[];
    void onTimings(List<FrameTiming> t) {
      for (final f in t) {
        stamps.add(f.timestampInMicroseconds(FramePhase.vsyncStart));
      }
    }

    SchedulerBinding.instance.addTimingsCallback(onTimings);
    final until = DateTime.now().add(
        Duration(milliseconds: (seconds * 1000).round()));
    // Pedir cuadros todo el rato: el juego dibuja siempre, pero por las
    // dudas.
    while (DateTime.now().isBefore(until)) {
      SchedulerBinding.instance.scheduleFrame();
      await SchedulerBinding.instance.endOfFrame;
    }
    SchedulerBinding.instance.removeTimingsCallback(onTimings);
    stamps.sort();
    if (stamps.length < 2) return (0.0, 0.0);
    var worst = 0.0;
    for (var i = 1; i < stamps.length; i++) {
      final ms = (stamps[i] - stamps[i - 1]) / 1000;
      if (ms > worst) worst = ms;
    }
    final span = (stamps.last - stamps.first) / 1e6;
    return ((stamps.length - 1) / span, worst);
  }

  /// Lo llama cada página del juego al terminar de cargar.
  static Future<void> pageReady(WorldGame game) async {
    if (dir == null) return;
    if (Worlds.switches == 0) {
      _line('Prueba de mundos (mundos.md §8.6), ${DateTime.now()}');
      _line('Arranque en «${Worlds.current.name}» (semilla '
          '${Worlds.current.seed}), carpeta ${SavePaths.world}');
      final a = Worlds.create('Prueba A', seeds.$1);
      final b = Worlds.create('Prueba B', seeds.$2);
      _order
        ..clear()
        ..addAll([a.id, b.id, Worlds.current.id, a.id, b.id, Worlds.current.id]);
    } else {
      final took = _switchWatch.elapsedMilliseconds;
      _switchWatch.stop();
      _line('  listo en ${(took / 1000).toStringAsFixed(1)} s; peor cuadro de '
          'la carga ${_loadWorstMs.toStringAsFixed(0)} ms');
    }
    final seedOk = game.config?.seed == Worlds.current.seed;
    if (!seedOk) _seedsOk = false;
    _line('Mundo «${Worlds.current.name}»: semilla del planeta '
        '${game.config?.seed} (${seedOk ? 'bien' : 'MAL'}), '
        'guarda en ${SavePaths.world}');
    // Que se acomode (pasto, piedras y sombras alrededor) antes de medir.
    await _wait(10);
    final (fps, worst) = await _frames(5);
    if (fps < _worstFpsAvg) _worstFpsAvg = fps;
    if (worst > _worstFrameMs) _worstFrameMs = worst;
    final priv = _mb(MemLog.privateBytes());
    _privateMb.add(priv);
    if (Worlds.switches > 0) {
      (_byWorld[Worlds.current.id] ??= []).add(priv);
    }
    _line('  FPS ${fps.toStringAsFixed(1)}, peor cuadro '
        '${worst.toStringAsFixed(1)} ms; memoria privada $priv MB '
        '(rss ${_mb(ProcessInfo.currentRss)} MB)');
    _state('mundo_${Worlds.switches}');
    await _wait(1.5);
    _settled++;
    if (_done >= switches) {
      _finish();
      return;
    }
    final next = _order[_done];
    _done++;
    final name = Worlds.list.byId(next)?.name ?? next;
    _line('');
    _line('Cambio $_done: de «${Worlds.current.name}» a «$name»');
    _loadWorstMs = 0;
    var last = 0;
    void onTimings(List<FrameTiming> t) {
      for (final f in t) {
        final at = f.timestampInMicroseconds(FramePhase.vsyncStart);
        if (last != 0) {
          final ms = (at - last) / 1000;
          if (ms > _loadWorstMs) _loadWorstMs = ms;
        }
        last = at;
      }
    }

    SchedulerBinding.instance.addTimingsCallback(onTimings);
    void stopWhenFaded() {
      if (NativeLoading.overlay.value != null) return;
      NativeLoading.overlay.removeListener(stopWhenFaded);
      SchedulerBinding.instance.removeTimingsCallback(onTimings);
      if (_loadWorstMs > _allLoadWorstMs) _allLoadWorstMs = _loadWorstMs;
    }

    _switchWatch
      ..reset()
      ..start();
    unawaited(Worlds.open(next));
    NativeLoading.overlay.addListener(stopWhenFaded);
    // La foto de la carga, a mitad de camino.
    await _wait(1.2);
    _state('carga_$_done');
  }

  static void _finish() {
    final last = _privateMb.last;
    final mid = _privateMb.length > 3 ? _privateMb[3] : last;
    // Lo que creció cada mundo de su primera a su última visita tras un
    // cambio (la del arranque no cuenta: todavía no llenó las cachés).
    var growth = 0;
    final perWorld = <String>[];
    for (final MapEntry(:key, :value) in _byWorld.entries) {
      if (value.length < 2) continue;
      final g = value.last - value.first;
      if (g > growth) growth = g;
      perWorld.add('${Worlds.list.byId(key)?.name ?? key}: ${value.join(' → ')}');
    }
    _line('');
    _line('Resumen');
    _line('  memoria privada por mundo cargado (MB): ${_privateMb.join(', ')}');
    _line('  antes de los cambios: ${_privateMb.first} MB; tras 3 cambios: '
        '$mid MB; tras 6: $last MB');
    _line('  cada mundo, visita tras visita (MB): ${perWorld.join('; ')}');
    _line('  lo más que creció un mundo entre visitas: $growth MB '
        '(límite 150 MB)');
    _line('  peor FPS media ${_worstFpsAvg.toStringAsFixed(1)}; peor cuadro '
        'jugando ${_worstFrameMs.toStringAsFixed(1)} ms; peor cuadro de carga '
        '${_allLoadWorstMs.toStringAsFixed(0)} ms');
    final ok = _seedsOk && growth <= 150 && _settled == switches + 1;
    _line('  semillas ${_seedsOk ? 'bien' : 'MAL'}; resultado: '
        '${ok ? 'PASA' : 'NO PASA'}');
    _state('fin');
    Timer(const Duration(seconds: 2), () => exit(0));
  }
}
