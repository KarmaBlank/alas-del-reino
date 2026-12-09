import 'dart:io';
import 'dart:ui' as ui;

import 'package:flutter/scheduler.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../world/presentation/world_game.dart';
import '../domain/wind_field.dart';

/// `--foto-rafaga <carpeta>` (`clima.md` §11.5): con `--prueba`, fija el
/// viento en «ventoso», pone la cámara baja sobre el prado mirando a favor
/// del viento y espera la próxima ráfaga fuerte que pase por delante.
/// Saca `rafaga_antes`, `rafaga_llega`, `rafaga_cumbre`, `rafaga_pasa` y
/// `rafaga_despues`; anota en `medidas.txt` la ráfaga y los ms de raster
/// de cada una. Como `--foto-rocas`: el nombre de cada vista va a
/// `estado.txt` y un script de afuera saca la captura.
class WindPhoto {
  WindPhoto(this.game);

  /// Carpeta de las fotos (null: apagado).
  static String? dir;

  /// El viento de fondo de las fotos (ventoso).
  static const base = 0.65;

  final WorldGame game;

  double _clock = 0;
  bool _hooked = false;
  bool _done = false;
  vm.Vector3? _eye, _look;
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
    weather?.windBaseOverride = base;
    if (_shots.isEmpty) {
      if (_clock < 25 || weather == null) return;
      _plan(weather.seed);
      if (_shots.isEmpty) {
        _note('sin ráfaga en los próximos 3 min');
        _finish();
      }
      return;
    }
    final now = game.worldTime;
    if (_shot >= _shots.length) return;
    final (name, at) = _shots[_shot];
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
  void _plan(int seed) {
    final player = game.localState.active.position;
    final up = player.normalized();
    final dir = WindField.direction - up * WindField.direction.dot(up);
    if (dir.length2 < 1e-8) return;
    dir.normalize();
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
      ..add(('rafaga_despues', end + 3));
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
    _note('$name · raster ${avg.toStringAsFixed(2)} ms (p95 '
        '${p95.toStringAsFixed(2)}) · ${ms.length} cuadros');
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
