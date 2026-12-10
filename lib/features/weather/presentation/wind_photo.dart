import 'dart:io';
import 'dart:ui' as ui;

import 'package:flutter/scheduler.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../world/presentation/world_game.dart';
import '../domain/wind_field.dart';

/// `--foto-rafaga <carpeta>` (`clima.md` §11.5): con `--prueba`, fija el
/// viento (el de `WL_VIENTO` o «ventoso»), pone la cámara baja sobre el
/// prado mirando a favor del viento y espera la próxima ráfaga fuerte que
/// pase por delante. Saca `rafaga_antes`, `rafaga_llega`, `rafaga_cumbre`,
/// `rafaga_pasa` y `rafaga_despues`, más una secuencia `seq_NN` cada
/// 0,6 s alrededor de la cumbre (para ver el movimiento). En calma
/// (fondo < 0,2) saca solo la secuencia `calma_NN`. Anota en
/// `medidas.txt` la ráfaga y los ms de raster. Como `--foto-rocas`: el nombre de cada vista va a
/// `estado.txt` y un script de afuera saca la captura.
class WindPhoto {
  WindPhoto(this.game);

  /// Carpeta de las fotos (null: apagado).
  static String? dir;

  /// El viento de fondo de las fotos si `WL_VIENTO` no dice otro.
  static const defaultBase = 0.65;

  /// Separación de los cuadros de la secuencia (s).
  static const seqStep = 0.6;

  double? _base;

  final WorldGame game;

  double _clock = 0;
  bool _hooked = false;
  bool _done = false;
  vm.Vector3? _eye, _look, _dir;
  final List<(String, double)> _shots = [];
  int _shot = 0;
  List<double>? _ms;

  void tick(double dt) {
    if (_done) return;
    _clock += dt;
    final weather = game.weather;
    if (!_hooked) {
      _hooked = true;
      SchedulerBinding.instance.addTimingsCallback(_onTimings);
      final previous = game.onBuildFrame;
      game.onBuildFrame = (dt) {
        previous?.call(dt);
        final eye = _eye;
        if (eye != null) {
          game.followOverride(eye, (_look! - eye)..normalize(), 1);
        }
      };
    }
    if (weather == null) return;
    final base = _base ??= weather.windBaseOverride ?? defaultBase;
    weather.windBaseOverride = base;
    if (_shots.isEmpty) {
      if (_clock < 25) return;
      _plan(weather.seed, base);
      if (_shots.isEmpty) {
        _note('sin ráfaga en los próximos 3 min');
        _finish();
      }
      return;
    }
    final now = game.worldTime;
    if (_shot >= _shots.length) return;
    final (name, at) = _shots[_shot];
    // Las hojas en el suelo (`clima.md` §11.6): mirando abajo, a favor
    // del viento.
    final dir = _dir;
    if (name == 'hojas_suelo' && now > at - 1.5 && dir != null) {
      final p = game.localState.active.position;
      final up = p.normalized();
      _eye = p - dir * 0.45 + up * 0.55;
      _look = p + dir * 0.5;
    }
    if (now > at - 2 && _ms == null) _ms = [];
    if (now < at) return;
    _log(name);
    _write(name);
    _shot++;
    if (_shot >= _shots.length) {
      Future<void>.delayed(const Duration(seconds: 2), _finish);
    }
  }

  /// La cámara y la próxima ráfaga que pasa por donde mira.
  void _plan(int seed, double base) {
    final player = game.localState.active.position;
    final up = player.normalized();
    final dir = WindField.direction - up * WindField.direction.dot(up);
    if (dir.length2 < 1e-8) return;
    dir.normalize();
    _dir = dir.clone();
    final world = game.flightWorld;
    vm.Vector3 over(vm.Vector3 p, double high) {
      final d = p.normalized();
      return d * (world.floorRadius(d) + high);
    }

    _eye = over(player - dir * 3, 0.9);
    _look = over(player + dir * 9, 0.1);
    // El punto donde se mira la ráfaga: un poco delante del viajero.
    final spot = over(player + dir * 4, 0);
    final now = game.worldTime;
    if (base < 0.2) {
      for (var i = 0; i < 12; i++) {
        _shots.add(('calma_${'$i'.padLeft(2, '0')}', now + 5 + i * seqStep));
      }
      _note('calma (fondo $base): secuencia de 12 cuadros cada $seqStep s');
      return;
    }
    double? start, peakAt, end;
    var peak = 0.0;
    for (var t = now + 8; t < now + 180; t += 0.1) {
      final g = WindField.gustAt(spot, t, base, seed: seed);
      if (start == null) {
        if (g > 0.05) start = t;
        continue;
      }
      if (g > peak) {
        peak = g;
        peakAt = t;
      }
      if (g < 0.05) {
        end = t;
        if (peak < 0.35) {
          // Floja: a buscar la siguiente.
          start = null;
          peak = 0;
          continue;
        }
        break;
      }
    }
    if (start == null || peakAt == null || end == null) return;
    _shots
      ..add(('rafaga_antes', start - 3))
      ..add(('rafaga_llega', start + (peakAt - start) * 0.5))
      ..add(('rafaga_cumbre', peakAt))
      ..add(('rafaga_pasa', peakAt + (end - peakAt) * 0.6))
      ..add(('rafaga_despues', end + 3))
      ..add(('hojas_suelo', end + 9));
    for (var i = 0; i < 13; i++) {
      _shots.add(
          ('seq_${'$i'.padLeft(2, '0')}', peakAt - 3.6 + i * seqStep + 0.05));
    }
    _shots.sort((a, b) => a.$2.compareTo(b.$2));
    // Cuánto giraba la fase del temblor de hojas de antes (eaf5bf2:
    // sin(time·(2,7 + 4·ráfaga))) contra el de ahora (2,7 rad/s fijo).
    var spin = 0.0;
    for (var t = start; t < end; t += 0.05) {
      final g0 = WindField.gustAt(spot, t, base, seed: seed);
      final g1 = WindField.gustAt(spot, t + 0.05, base, seed: seed);
      final rate = (t + 0.05) * (2.7 + 4 * g1) - t * (2.7 + 4 * g0);
      spin = rate.abs() / 0.05 > spin ? rate.abs() / 0.05 : spin;
    }
    _note('temblor de hojas: antes hasta ${spin.toStringAsFixed(0)} rad/s '
        '(reloj ${now.toStringAsFixed(0)} s), ahora 2,7 rad/s fijos');
    _note('ráfaga de ${peak.toStringAsFixed(2)}, '
        '${(end - start).toStringAsFixed(1)} s, en '
        '${(start - now).toStringAsFixed(0)} s (fondo $base)');
  }

  void _finish() {
    _done = true;
    _eye = null;
    game.followOverride(null, null, 0);
    _write('fin');
  }

  void _onTimings(List<ui.FrameTiming> list) {
    final ms = _ms;
    if (ms == null) return;
    for (final f in list) {
      ms.add(f.rasterDuration.inMicroseconds / 1000);
    }
  }

  void _log(String name) {
    final ms = _ms;
    _ms = null;
    if (ms == null || ms.isEmpty) return;
    ms.sort();
    final avg = ms.reduce((a, b) => a + b) / ms.length;
    final p95 = ms[(ms.length * 0.95).floor().clamp(0, ms.length - 1)];
    final leaves = game.leaves?.census;
    _note('$name · raster ${avg.toStringAsFixed(2)} ms (p95 '
        '${p95.toStringAsFixed(2)}) · ${ms.length} cuadros'
        '${leaves == null ? '' : ' · hojas: $leaves'}');
  }

  void _note(String line) {
    final d = dir;
    if (d == null) return;
    try {
      File('$d${Platform.pathSeparator}medidas.txt')
          .writeAsStringSync('$line\n', mode: FileMode.append);
    } on FileSystemException {
      // Sin carpeta.
    }
  }

  void _write(String text) {
    final d = dir;
    if (d == null) return;
    try {
      File('$d${Platform.pathSeparator}estado.txt').writeAsStringSync(text);
    } on FileSystemException {
      // Sin carpeta: no hay fotos.
    }
  }
}
