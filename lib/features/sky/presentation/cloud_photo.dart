import 'dart:io';
import 'dart:math' as math;
import 'dart:ui' as ui;

import 'package:flutter/scheduler.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../world/presentation/world_game.dart';
import '../domain/cloud_field.dart';

/// `--foto-nubes <carpeta>` (`clouds.md` §13.1): con `--prueba`, busca
/// cerca del inicio un cerro que entre en la capa de nubes y al que le
/// llegue una nube en los próximos segundos, pone la cámara de costado
/// (la nube cruza de lado a lado) y saca tres fotos seguidas, cada 6 s
/// (la nube avanza ~20 u entre una y otra). Después, una de lejos y otra
/// mirando hacia arriba a la capa alta. Como `--foto-rocas`: escribe el
/// nombre de cada vista en `estado.txt` para que un script de afuera
/// saque la captura y anota los ms de raster en `medidas.txt`.
class CloudPhoto {
  CloudPhoto(this.game);

  /// Carpeta de las fotos (null: apagado).
  static String? dir;

  final WorldGame game;

  /// Vistas: nombre y segundos desde que se puso la cámara del cerro.
  static const _views = [
    // El cerro puede quedar a 3 km: espera a que cargue el terreno ahí.
    ('monte_0', 22.0),
    ('monte_1', 28.0),
    ('monte_2', 34.0),
    ('monte_lejos', 46.0),
    ('capa_alta', 58.0),
  ];

  double _clock = 0;
  double _startAt = -1;
  int _view = 0;
  bool _hooked = false;
  bool _done = false;
  vm.Vector3? _eye, _look;
  vm.Vector3? _peak, _side;
  List<double>? _ms;
  String _found = '';

  void tick(double dt) {
    if (_done) return;
    _clock += dt;
    if (!_hooked) {
      _hooked = true;
      SchedulerBinding.instance.addTimingsCallback(_onTimings);
      // La cámara libre después de la construcción (que la apaga cada
      // cuadro).
      final previous = game.onBuildFrame;
      game.onBuildFrame = (dt) {
        previous?.call(dt);
        final eye = _eye;
        if (eye != null) {
          game.followOverride(eye, (_look! - eye)..normalize(), 1);
        }
      };
    }
    if (_startAt < 0) {
      // Espera a que el mundo cargue alrededor.
      if (_clock < 25) return;
      final field = game.cloudField;
      if (field == null || !_findPeak(field)) {
        _note('sin cerro: $_found');
        _finish();
        return;
      }
      _note(_found);
      _startAt = _clock;
      _place('monte_0');
      return;
    }
    if (_view >= _views.length) return;
    final (name, at) = _views[_view];
    final t = _clock - _startAt;
    if (t > at - 3 && _ms == null) _ms = [];
    if (t < at) return;
    _log(name);
    _write(name);
    _view++;
    if (_view >= _views.length) {
      // Deja 2 s para la última captura.
      Future<void>.delayed(const Duration(seconds: 2), _finish);
      return;
    }
    _place(_views[_view].$1);
  }

  void _finish() {
    _done = true;
    _eye = null;
    game.followOverride(null, null, 0);
    _write('fin');
  }

  /// Pone la cámara para la vista [name].
  void _place(String name) {
    final peak = _peak!, side = _side!;
    final up = peak.normalized();
    switch (name) {
      case 'monte_lejos':
        _eye = _over(peak + side * 330, peak.length - 4);
        _look = peak;
      case 'capa_alta':
        // Desde la cima del cerro hacia arriba, de costado al sol: la
        // capa baja abajo y la alta encima.
        _eye = _over(peak - side * 40, peak.length + 30);
        _look = _eye! + up * 400 + side * 300;
      default:
        _eye = _over(peak + side * 150, peak.length - 6);
        _look = peak - up * 8;
    }
  }

  /// [p] llevado a [radius] del centro, nunca bajo el suelo.
  vm.Vector3 _over(vm.Vector3 p, double radius) {
    final dir = p.normalized();
    final floor = game.flightWorld.floorRadius(dir);
    return dir * math.max(radius, floor + 4);
  }

  /// Busca el cerro: cima dentro de la capa (60–165 u sobre el mar) a
  /// menos de 3 km, la que tenga más nube cruzándola entre los segundos
  /// 20 y 36 desde ahora (si ninguna, la más alta); la cámara de costado
  /// al viento con vista libre.
  bool _findPeak(CloudField field) {
    final world = game.flightWorld;
    final sea = world.seaRadius;
    final here = game.cameraPosition;
    final up = here.normalized();
    var east = up.cross(vm.Vector3(0, 1, 0));
    if (east.length2 < 1e-6) east = up.cross(vm.Vector3(1, 0, 0));
    east.normalize();
    final north = up.cross(east)..normalize();
    final now = game.worldTime;
    final wind = CloudField.wind - up * CloudField.wind.dot(up);
    if (wind.length2 < 1e-8) return false;
    wind.normalize();
    vm.Vector3? best;
    vm.Vector3? bestSide;
    var bestScore = -1.0;
    var peaks = 0;
    const step = 60.0, reach = 3000.0;
    for (var x = -reach; x <= reach; x += step) {
      for (var y = -reach; y <= reach; y += step) {
        final dir = (here + east * x + north * y).normalized();
        final r = world.floorRadius(dir);
        final h = r - sea;
        if (h < 60 || h > 165 || world.isWater(dir)) continue;
        // Cima: más alta que lo que la rodea a 40 u.
        final top = dir * r;
        var isPeak = true;
        for (var k = 0; k < 6 && isPeak; k++) {
          final a = k / 6 * 2 * math.pi;
          final p = top + east * (40 * math.cos(a)) + north * (40 * math.sin(a));
          if (world.floorRadius(p.normalized()) > r) isPeak = false;
        }
        if (!isPeak) continue;
        peaks++;
        // ¿Le llega una nube? La nube corre con el viento: lo que hay en
        // la cima al tiempo t es la densidad en ese punto a ese t.
        // Sin nube, gana la cima más alta (puntaje bajo, menor que 0,01).
        var score = h * 1e-5;
        for (var dt = 20.0; dt <= 36; dt += 4) {
          for (final lift in [-12.0, -4.0, 6.0]) {
            score += field.density(top + dir * lift, now + dt);
          }
        }
        if (score <= bestScore) continue;
        // De costado al viento, del lado con vista libre.
        final side = wind.cross(dir)..normalize();
        for (final s in [side, -side]) {
          final eye = _over(top + s * 150, r - 6);
          if (_clear(eye, top - dir * 8)) {
            best = top;
            bestSide = s;
            bestScore = score;
            break;
          }
        }
      }
    }
    if (best == null) {
      _found = '$peaks cimas en la capa a menos de 3 km, ninguna con vista '
          'libre';
      return false;
    }
    _peak = best;
    _side = bestSide;
    _found = '$peaks cimas en la capa; cerro a '
        '${(best - here).length.toStringAsFixed(0)} u, cima '
        '${(best.length - sea).toStringAsFixed(0)} u sobre el mar, nube '
        '${bestScore.toStringAsFixed(2)}';
    return true;
  }

  /// Nada del suelo entre [a] y [b] (muestreando la recta).
  bool _clear(vm.Vector3 a, vm.Vector3 b) {
    for (var i = 1; i < 24; i++) {
      final p = a + (b - a) * (i / 24);
      if (game.flightWorld.floorRadius(p.normalized()) > p.length + 1) {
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
