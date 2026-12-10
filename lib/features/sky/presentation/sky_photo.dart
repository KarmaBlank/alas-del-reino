import 'dart:io';
import 'dart:ui' as ui;

import 'package:flutter/scheduler.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../world/presentation/world_game.dart';

/// `--foto-cielo <carpeta>` (`lighting.md`, «Sol de verdad y estrellas»):
/// con `--prueba`, pone la hora y mira al cielo desde el viajero. Saca
/// `sol_manana` (sol a media altura), `sol_atardecer` (sol a ~3° del
/// horizonte), `sol_ocaso` (tocándolo), `noche_estrellas` (alto, lejos de
/// la luna) y `noche_luna`, y anota en `medidas.txt` la altura del sol y
/// los ms de raster de cada una. Con `--sin-sol --sin-estrellas`, lo
/// mismo sin ellos (para comparar fotos y ms). Como `--foto-rocas`: el
/// nombre de cada vista va a `estado.txt` y un script de afuera saca la
/// captura.
class SkyPhoto {
  SkyPhoto(this.game);

  /// Carpeta de las fotos (null: apagado).
  static String? dir;

  final WorldGame game;

  double _clock = 0;
  bool _hooked = false;
  bool _done = false;
  vm.Vector3? _look;
  int _view = 0;
  double _since = 0;
  double _hour = 0;
  List<double>? _ms;

  /// (nombre, hora inicial, altura del sol buscada o null, mirar a).
  static const _views = <(String, double, double?, String)>[
    ('sol_manana', 9.5, null, 'sol'),
    ('sol_atardecer', 16.5, 0.05, 'sol'),
    ('sol_ocaso', 16.5, 0.0, 'sol'),
    ('noche_estrellas', 23.5, null, 'cielo'),
    ('noche_luna', 23.5, null, 'luna'),
  ];

  void tick(double dt) {
    if (_done) return;
    _clock += dt;
    if (!_hooked) {
      _hooked = true;
      SchedulerBinding.instance.addTimingsCallback(_onTimings);
      final previous = game.onBuildFrame;
      game.onBuildFrame = (dt) {
        previous?.call(dt);
        final look = _look;
        if (look != null) {
          final up = game.localState.active.position.normalized();
          final eye = game.localState.active.position + up * 1.8;
          game.followOverride(eye, look, 1);
        }
      };
    }
    if (_clock < 25) return;
    if (_view >= _views.length) return;
    final (name, startHour, target, aim) = _views[_view];
    final up = game.localState.active.position.normalized();
    if (_since == 0) {
      _hour = startHour;
      game.setHour(_hour);
    }
    _since += dt;
    final sun = game.sunDirection.normalized();
    final h = sun.dot(up);
    // Busca la hora en que el sol queda a la altura pedida (bajando).
    if (target != null && h > target + 0.004 && _since < 20) {
      _hour = (_hour + 0.02) % 24;
      game.setHour(_hour);
      return;
    }
    _look = switch (aim) {
      'sol' => sun,
      'luna' => -sun,
      _ => _skyAway(up, -sun),
    };
    final settle = target != null ? _since > 3 && _searchDone(h, target) : _since > 4;
    if (_since > 2 && _ms == null) _ms = [];
    if (!settle) return;
    _log(name, h);
    _write(name);
    _view++;
    _since = 0;
    if (_view >= _views.length) {
      Future<void>.delayed(const Duration(seconds: 2), _finish);
    }
  }

  bool _searchDone(double h, double target) => h <= target + 0.004;

  /// Alto en el cielo y lejos de la luna (para ver las estrellas).
  vm.Vector3 _skyAway(vm.Vector3 up, vm.Vector3 moon) {
    var side = moon - up * moon.dot(up);
    if (side.length2 < 1e-6) side = vm.Vector3(1, 0, 0) - up * up.x;
    side.normalize();
    return (up * 0.8 - side * 0.6).normalized();
  }

  void _finish() {
    _done = true;
    _look = null;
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

  void _log(String name, double sunHeight) {
    final ms = _ms;
    _ms = null;
    final hour = _hour.toStringAsFixed(2);
    final sun = sunHeight.toStringAsFixed(3);
    if (ms == null || ms.isEmpty) {
      _note('$name · hora $hour · sol $sun');
      return;
    }
    ms.sort();
    final avg = ms.reduce((a, b) => a + b) / ms.length;
    final p95 = ms[(ms.length * 0.95).floor().clamp(0, ms.length - 1)];
    _note('$name · hora $hour · sol $sun · raster ${avg.toStringAsFixed(2)} '
        'ms (p95 ${p95.toStringAsFixed(2)}) · ${ms.length} cuadros');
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
