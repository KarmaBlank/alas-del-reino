import 'dart:io';
import 'dart:math' as math;
import 'dart:ui' as ui;

import 'package:flutter/scheduler.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../world/presentation/world_game.dart';
import 'scenery_renderer.dart';
import 'slab_photo.dart';

/// `--foto-rocas <carpeta>` (`scenery_v2.md` §20.4): con `--prueba`, pasa
/// por vistas fijas de las piedras cerca del inicio (de cerca, de lado,
/// la pradera a la altura de los ojos y de lejos desde arriba). Cuando
/// cada vista está lista escribe su nombre en `estado.txt` para que un
/// script de afuera saque la captura; al final escribe «fin». Anota en
/// `medidas.txt` los ms de raster de cada vista (como `--foto-titanes`).
class RockPhoto {
  RockPhoto(this.game);

  /// Carpeta de las fotos (null: apagado).
  static String? dir;

  final WorldGame game;

  static const _views = ['cerca', 'cerca_lado', 'pradera', 'lejos'];

  double _clock = 0;
  int _view = -1;
  double _viewAt = 0;
  bool _shot = false;
  bool _hooked = false;
  vm.Vector3? _eye, _look;
  List<({vm.Vector3 ground, double width})> _rocks = const [];
  List<double>? _ms;

  SlabPhoto? _slab;

  void tick(double dt, SceneryRenderer? scenery) {
    // `--foto-losa`: pegado a una losa (§20.6).
    if (SlabPhoto.dir != null) {
      (_slab ??= SlabPhoto(game)).tick(dt);
      return;
    }
    _clock += dt;
    if (!_hooked) {
      _hooked = true;
      SchedulerBinding.instance.addTimingsCallback(_onTimings);
      // La cámara libre se pone después de la construcción (que la apaga
      // cada cuadro).
      final previous = game.onBuildFrame;
      game.onBuildFrame = (dt) {
        previous?.call(dt);
        if (_eye != null) {
          game.followOverride(_eye, (_look! - _eye!)..normalize(), 1);
        }
      };
    }
    if (_view < 0) {
      // Espera a que el mundo cargue alrededor.
      if (_clock < 25 || scenery == null) return;
      final here = game.cameraPosition;
      final all = scenery.rocksNear(here, 150);
      if (all.isEmpty) {
        _write('fin');
        _view = _views.length;
        return;
      }
      // Primero las grandes (se leen mejor), después las chicas.
      final big = [for (final r in all) if (r.width >= 1.6) r];
      _rocks = [...big.take(2), ...all.where((r) => r.width < 1.6).take(2), ...all];
      _view = 0;
      _start();
      return;
    }
    if (_view >= _views.length) return;
    final t = _clock - _viewAt;
    if (t > 2 && t <= 5) _ms ??= [];
    if (!_shot && t > 5) {
      _shot = true;
      _log(_views[_view]);
      _write(_views[_view]);
    } else if (t > 7) {
      _view++;
      if (_view >= _views.length) {
        _eye = null;
        game.followOverride(null, null, 0);
        _write('fin');
        return;
      }
      _start();
    }
  }

  void _start() {
    _viewAt = _clock;
    _shot = false;
    final name = _views[_view];
    // La vista de cerca y la de lado, de piedras distintas (la segunda
    // chica); la pradera y la de lejos, desde la primera.
    final wantSmall = name == 'cerca_lado';
    for (final rock in [
      for (final r in _rocks) if ((r.width < 1.6) == wantSmall) r,
      ..._rocks,
    ]) {
      final g = rock.ground;
      final up = g.normalized();
      var side = up.cross(vm.Vector3(0, 1, 0));
      if (side.length2 < 1e-6) side = up.cross(vm.Vector3(1, 0, 0));
      side.normalize();
      final w = rock.width;
      final look = g + up * (0.3 * w);
      // Prueba ocho rumbos alrededor hasta que nada del terreno tape.
      for (var k = 0; k < 8; k++) {
        final a = k / 8 * 2 * math.pi;
        final fwd = (side * math.cos(a) + up.cross(side) * math.sin(a))
          ..normalize();
        final (eye, at) = switch (name) {
          'cerca' || 'cerca_lado' => (_at(g, fwd, 2.0 + 2.0 * w, 1.5 + 0.5 * w), look),
          'pradera' => (_at(g, fwd, 16 + 2 * w, 1.8), look),
          _ => (_at(g, fwd, 55, 16), g),
        };
        if (_clear(eye, at)) {
          _eye = eye;
          _look = at;
          return;
        }
      }
    }
  }

  /// Un punto a [back] de [g] hacia [dir], a [high] sobre el suelo.
  vm.Vector3 _at(vm.Vector3 g, vm.Vector3 dir, double back, double high) {
    final p = g + dir * back;
    final floor = game.flightWorld.floorRadius(p.normalized());
    return p.normalized() * (floor + high);
  }

  /// Nada del suelo entre [a] y [b] (muestreando la recta).
  bool _clear(vm.Vector3 a, vm.Vector3 b) {
    for (var i = 1; i < 20; i++) {
      final p = a + (b - a) * (i / 20);
      if (game.flightWorld.floorRadius(p.normalized()) > p.length - 0.1) {
        return false;
      }
    }
    return true;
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
    final d = dir;
    if (ms == null || ms.isEmpty || d == null) return;
    ms.sort();
    final avg = ms.reduce((a, b) => a + b) / ms.length;
    final p95 = ms[(ms.length * 0.95).floor().clamp(0, ms.length - 1)];
    try {
      File('$d${Platform.pathSeparator}medidas.txt').writeAsStringSync(
        '$name · raster ${avg.toStringAsFixed(2)} ms (p95 '
        '${p95.toStringAsFixed(2)}) · ${ms.length} cuadros\n',
        mode: FileMode.append,
      );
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
