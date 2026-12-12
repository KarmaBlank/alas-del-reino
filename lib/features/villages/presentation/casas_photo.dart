import 'dart:io';
import 'dart:math' as math;
import 'dart:ui' as ui;

import 'package:flutter/scheduler.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/domain/flight_state.dart';
import '../../player/domain/traveler_body.dart';
import '../../world/presentation/world_game.dart';
import '../domain/village.dart';
import 'village_controller.dart';

/// `--foto-casas <carpeta>` (`aldeas_y_liga.md` §14.11): con `--prueba`,
/// busca el asentamiento cercano con más casas en ladera, se para en su
/// plaza y saca 3 casas de frente y de lado (zócalo de piedra y
/// escalones). Cada vista se anuncia en `estado.txt`; los FPS y el
/// desnivel de cada casa van a `medidas.txt`.
class CasasPhoto {
  CasasPhoto({required this.game, required this.villages});

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? dir;

  final WorldGame game;
  final VillageController villages;

  double _clock = 0, _at = 0;
  int _step = 0;
  bool _hooked = false;
  Village? _village;
  List<Building> _houses = const [];
  vm.Vector3? _eye, _look;
  final List<double> _ms = [];
  final List<double> _fps = [];

  void frame(double dt) {
    _clock += dt;
    if (!_hooked) {
      _hooked = true;
      SchedulerBinding.instance.addTimingsCallback(_onTimings);
    }
    final eye = _eye, look = _look;
    if (eye != null && look != null) {
      game.followOverride(eye, (look - eye)..normalize(), 1);
    }
    if (_step >= 99) return;
    final t = _clock - _at;
    switch (_step) {
      case 0:
        final rider = game.localState.rider;
        if (_clock < 18 ||
            game.localState.mounted ||
            rider.mode != MotionMode.grounded ||
            villages.world == null) {
          return;
        }
        if (!_pick()) return _finish();
        _next();
      case 1:
        // Que carguen la malla, la gente y la escenografía alrededor.
        if (t < 12) return;
        _next();
      default:
        final shot = _step - 2;
        if (shot >= _houses.length * 2) return _finish();
        if (t < 0.1) _frame(shot);
        if (t > 0.3) _fps.add(game.fps.value);
        if (t > 2.2) {
          _say(shot.isEven ? 'casa${shot ~/ 2 + 1}_frente' : 'casa${shot ~/ 2 + 1}_lado');
        }
        if (t > 3.2) _next();
    }
  }

  void _next() {
    _step++;
    _at = _clock;
  }

  /// Cuánto desnivel tapa el zócalo de [b] (u).
  static double _drop(Building b, Village v) =>
      b.floor - b.base - 0.35 * v.scale;

  bool _pick() {
    final world = villages.world!;
    final r = game.config!.radius;
    final me = game.localState.rider.position.normalized();
    final near = [
      for (final v in world.villages)
        if (v.inhabited && v.scale > 1)
          (math.acos(v.direction.dot(me).clamp(-1.0, 1.0)) * r, v),
    ]..sort((a, b) => a.$1.compareTo(b.$1));
    var best = -1.0;
    for (final (_, v) in near.take(20)) {
      final hs = [
        for (final b in v.buildings)
          if (b.kind == BuildingKind.house) b,
      ]..sort((a, b) => _drop(b, v).compareTo(_drop(a, v)));
      if (hs.length < 3) continue;
      final score = _drop(hs[0], v) + _drop(hs[1], v) + _drop(hs[2], v);
      if (score > best) {
        best = score;
        _village = v;
        _houses = hs.take(3).toList();
      }
    }
    final v = _village;
    if (v == null) {
      _log('No hay un asentamiento con 3 casas cerca.');
      return false;
    }
    _log('${v.kindLabel} ${v.name} · ${v.people.length} personas');
    for (var i = 0; i < _houses.length; i++) {
      final b = _houses[i];
      _log('casa${i + 1}: desnivel ${_drop(b, v).toStringAsFixed(2)} u · '
          'escalones ${(b.floor - b.door).toStringAsFixed(2)} u · '
          'pared ${b.height.toStringAsFixed(2)} u');
    }
    // De pie en la plaza.
    final dir = v.at(0, 1.2 * v.scale, r);
    final foot = dir * game.flightWorld.floorRadius(dir);
    game.carry(foot + dir * TravelerBody.feetBelowCenter -
        game.localState.rider.position);
    return true;
  }

  /// La cámara a la altura de los ojos, de frente (par) o de lado (impar).
  void _frame(int shot) {
    final v = _village!, b = _houses[shot ~/ 2];
    final r = game.config!.radius;
    final (e1, e2) = v.basis;
    final up = v.at(b.u, b.v, r);
    var f = e1 * math.cos(b.yaw) + e2 * math.sin(b.yaw);
    f = (f - up * f.dot(up))..normalize();
    final s = up.cross(f)..normalize();
    final side = shot.isOdd;
    final away = side ? s : f;
    final reach = (side ? b.width : b.depth) / 2 + 3.2;
    final center = up * (r + b.floor);
    var eye = center + away * reach + (side ? f * 0.8 : s * 0.8);
    final ground = game.flightWorld.floorRadius(eye.normalized());
    eye = eye.normalized() * math.max(eye.length + 0.5, ground + 0.9);
    _eye = eye;
    _look = center + up * (b.height * 0.25);
  }

  void _say(String name) {
    if (_said == name) return;
    _said = name;
    final ms = [..._ms]..sort();
    final avg = ms.isEmpty ? 0 : ms.reduce((a, b) => a + b) / ms.length;
    final fps = _fps.isEmpty ? 0 : _fps.reduce((a, b) => a + b) / _fps.length;
    _log('$name · ${fps.toStringAsFixed(0)} FPS · raster '
        '${avg.toStringAsFixed(2)} ms (peor '
        '${ms.isEmpty ? 0 : ms.last.toStringAsFixed(1)})');
    _ms.clear();
    _fps.clear();
    _write('estado.txt', name);
  }

  String? _said;

  void _finish() {
    _step = 99;
    _eye = _look = null;
    game.followOverride(null, null, 0);
    _write('estado.txt', 'fin');
  }

  void _onTimings(List<ui.FrameTiming> list) {
    for (final f in list) {
      _ms.add(f.rasterDuration.inMicroseconds / 1000);
    }
  }

  void _log(String text) => _write('medidas.txt', '$text\n', append: true);

  void _write(String file, String text, {bool append = false}) {
    final d = dir;
    if (d == null) return;
    try {
      Directory(d).createSync(recursive: true);
      File('$d${Platform.pathSeparator}$file').writeAsStringSync(text,
          mode: append ? FileMode.append : FileMode.write);
    } on FileSystemException {
      // Sin carpeta.
    }
  }
}
