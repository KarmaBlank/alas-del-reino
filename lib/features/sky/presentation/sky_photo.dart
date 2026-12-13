import 'dart:io';
import 'dart:math' as math;
import 'dart:ui' as ui;

import 'package:flutter/scheduler.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../world/presentation/world_game.dart';

/// `--foto-cielo <carpeta>` (`lighting.md`, «Sol de verdad y estrellas»):
/// con `--prueba`, pone la hora y mira al cielo desde el viajero. Saca
/// `sol_manana` (sol a media altura), `sol_atardecer` (sol a ~3° del
/// horizonte), `sol_ocaso` (tocándolo), `noche_estrellas` (alto, lejos de
/// la luna), `noche_luna`, y el prado de noche desde atrás del viajero
/// sin antorcha (`noche_prado`) y con ella (`noche_antorcha`), y anota en `medidas.txt` la altura del sol y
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

  /// Tiempo que la vista se queda quieta después de pedir la foto (s): la
  /// captura de afuera llega ~0,2 s tarde, y si la vista siguiente ya
  /// había cambiado la hora o la antorcha, salía en la foto anterior.
  static const hold = 1.2;
  double _holding = 0;

  /// (nombre, hora inicial, altura del sol buscada o null, mirar a).
  static const _sky = <(String, double, double?, String)>[
    ('sol_manana', 9.5, null, 'sol'),
    ('sol_atardecer', 16.5, 0.05, 'sol'),
    ('sol_ocaso', 16.5, 0.0, 'sol'),
    ('noche_estrellas', 23.5, null, 'cielo'),
    ('noche_luna', 23.5, null, 'luna'),
    ('noche_prado', 23.5, null, 'viajero'),
    ('noche_antorcha', 23.5, null, 'antorcha'),
    ('noche_valle', 23.5, null, 'valle'),
  ];

  /// `WL_CIELO=subida`: en vez del cielo, la cámara sube derecho desde el
  /// suelo hasta pasar la capa de nubes (`clouds.md` §14), una foto por
  /// escalón, mirando al horizonte del lado contrario al sol.
  static final climb = Platform.environment['WL_CIELO'] == 'subida';

  /// `WL_CIELO=vuelo`: la misma subida pero seguida, como volando (sube
  /// 12 u/s y avanza 10 u/s), con una foto cada 0,6 s: lo que se corta
  /// en movimiento se ve de una foto a la siguiente.
  static final flight = Platform.environment['WL_CIELO'] == 'vuelo';
  double _flyT = -1, _flyShot = 0;
  bool _flyDone = false;
  int _flyN = 0;
  vm.Vector3? _flyFrom;
  static const climbSteps = 24;
  static final _views = climb
      ? [
          for (var i = 0; i < climbSteps; i++)
            ('subida_${i.toString().padLeft(2, '0')}', 11.0, null, 'subida'),
        ]
      : _sky;

  /// Alto de la cámara en el escalón [i] de la subida: de 2 u sobre el
  /// suelo hasta 60 u sobre el tope de la capa.
  double _climbHeight(int i, double ground) {
    final f = game.cloudField;
    final top = (f?.outerRadius ?? ground + 200) + 60;
    final k = i / (climbSteps - 1);
    return ground + 2 + (top - ground - 2) * k;
  }

  vm.Vector3? _climbDir;

  /// Ojo para mirar al viajero desde atrás y arriba (null: desde él).
  vm.Vector3? _eye;

  void tick(double dt) {
    if (_done) return;
    // El reloj corre desde que terminó la carga: con la carga lenta, la
    // primera foto salía en la pantalla de carga.
    if (game.planetLoading) return;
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
          final eye = _eye ?? game.localState.active.position + up * 1.8;
          game.followOverride(eye, look, 1);
        }
      };
    }
    if (_clock < 12) return;
    if (flight) {
      _flightTick(dt);
      return;
    }
    if (_view >= _views.length) return;
    if (_holding > 0) {
      _holding -= dt;
      if (_holding > 0) return;
      _view++;
      _since = 0;
      if (_view >= _views.length) {
        Future<void>.delayed(const Duration(seconds: 2), _finish);
      }
      return;
    }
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
    final pos = game.localState.active.position;
    final onPlayer = aim == 'viajero' || aim == 'antorcha';
    CampController.photoTorch = onPlayer ? aim == 'antorcha' : null;
    if (aim == 'subida') {
      // Del lado contrario al sol, apenas bajo el horizonte; el mismo
      // rumbo en toda la subida.
      final dir = _climbDir ??= () {
        var away = -sun - up * (-sun).dot(up);
        if (away.length2 < 1e-6) away = vm.Vector3(1, 0, 0) - up * up.x;
        return away.normalized();
      }();
      _eye = up * _climbHeight(_view, pos.length);
      _look = (dir - up * 0.12).normalized();
    } else if (aim == 'valle') {
      // Desde 20 u de alto hacia la luna, algo hacia abajo: lomas y
      // árboles recortados contra el cielo y la neblina en lo bajo.
      var toMoon = -sun - up * (-sun).dot(up);
      if (toMoon.length2 < 1e-6) toMoon = vm.Vector3(1, 0, 0) - up * up.x;
      toMoon.normalize();
      _eye = pos + up * 20;
      _look = (toMoon - up * 0.15).normalized();
    } else if (onPlayer) {
      // Atrás y arriba del viajero, del lado contrario a la luna: el
      // prado iluminado solo por la luna (o por la antorcha).
      var back = sun - up * sun.dot(up);
      if (back.length2 < 1e-6) back = vm.Vector3(1, 0, 0) - up * up.x;
      back.normalize();
      _eye = pos + back * 2.6 + up * 1.3;
      _look = (pos + up * 0.1 - _eye!).normalized();
    } else {
      _eye = null;
      _look = switch (aim) {
        'sol' => sun,
        'luna' => -sun,
        _ => _skyAway(up, -sun),
      };
    }
    final settle = target != null ? _since > 3 && _searchDone(h, target) : _since > 4;
    if (_since > 2 && _ms == null) _ms = [];
    if (!settle) return;
    _log(name, h);
    _write(name);
    _holding = hold;
  }

  void _flightTick(double dt) {
    if (_flyDone) return;
    final pos = game.localState.active.position;
    final up = (_flyFrom ?? pos).normalized();
    if (_flyT < 0) {
      game.setHour(11);
      _flyFrom = pos.clone();
      _flyT = 0;
      _ms = [];
    }
    _flyT += dt;
    final sun = game.sunDirection.normalized();
    final dir = _climbDir ??= () {
      var away = -sun - up * (-sun).dot(up);
      if (away.length2 < 1e-6) away = vm.Vector3(1, 0, 0) - up * up.x;
      return away.normalized();
    }();
    // 3 s quieto abajo (que cargue), después la subida.
    final t = (_flyT - 3).clamp(0.0, 1e9);
    final top = (game.cloudField?.outerRadius ?? pos.length + 200) + 80;
    final h = math.min(_flyFrom!.length + 2 + 12 * t, top);
    final ahead = _flyFrom!.normalized() + dir * (10 * t / pos.length);
    _eye = ahead.normalized() * h;
    _look = (dir - up * 0.12).normalized();
    if (_flyT > 3 && _flyT - _flyShot >= 0.6) {
      _flyShot = _flyT;
      _write('vuelo_${(_flyN++).toString().padLeft(2, '0')}');
    }
    if (h >= top && _flyT > 6) {
      _log('vuelo', 0);
      _flyDone = true;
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
    _eye = null;
    CampController.photoTorch = null;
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
