import 'dart:async';
import 'dart:io';
import 'dart:math' as math;
import 'dart:ui' as ui;

import 'package:flutter/scheduler.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../resources/data/scenery_tree_source.dart';
import '../../resources/domain/chopping.dart';
import '../../resources/domain/resource_nodes.dart';
import '../../scenery/presentation/scenery_renderer.dart';
import 'camp_controller.dart';

/// `--foto-piedra <carpeta>` (`recursos.md` §5.12): con `--prueba`, busca
/// la piedra mediana (o enorme, con `--foto-piedra-grande`) más cercana
/// al inicio, se para delante con el pico en 1.ª persona y la pica de
/// verdad (los mismos clics que el jugador). Las vistas: antes, a medio
/// picar (en 1.ª y de cerca), partiéndose, el botín y después. Cada vista
/// se anuncia en `estado.txt` y los ms de raster de la rotura van a
/// `medidas.txt`.
class PiedraPhoto {
  PiedraPhoto._();

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? dir;

  /// Una piedra enorme (≥ 1,8 u) en vez de una mediana.
  static bool big = false;

  static PiedraPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = PiedraPhoto._();
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      if (!run._tick(dt.clamp(0.0, 0.1))) t.cancel();
    });
  }

  double _clock = 0;
  int _phase = 0;
  double _at = 0;
  ResourceNode? _rock;
  SceneryTreeSource? _source;
  vm.Vector3? _toward;
  double _brokeAt = 0;
  bool _hooked = false;
  bool _reported = false;
  int? _hits0;
  vm.Vector3? _eye, _look;
  List<double>? _ms;

  /// Un golpe de pico (s).

  bool _tick(double dt) {
    final camp = CampController.live;
    if (camp == null) return true;
    final game = camp.game;
    if (!game.loadTimes.containsKey('shaders')) return true;
    _clock += dt;
    if (!_hooked) {
      _hooked = true;
      SchedulerBinding.instance.addTimingsCallback(_onTimings);
      final previous = game.onBuildFrame;
      game.onBuildFrame = (dt) {
        previous?.call(dt);
        if (_eye != null) {
          game.followOverride(_eye, (_look! - _eye!)..normalize(), 1);
        }
      };
    }
    final rider = game.localState.rider;
    switch (_phase) {
      case 0:
        if (_clock < 14 || game.localState.mounted) return true;
        _source ??= SceneryTreeSource(game.flightWorld.sampler);
        ResourceNode? best;
        var bestD = double.infinity;
        final reach = math.min(45 + 30 * (_clock - 6), 600.0);
        for (final n in _source!.near(rider.position, reach)) {
          if (n.kind != NodeKind.rock) continue;
          final w = n.scale;
          if (big ? w < 1.8 : (w < 0.8 || w > 1.6)) continue;
          if (game.flightWorld.isWater(n.base.normalized())) continue;
          // Mejor una con pasto encima (`scenery_v2.md` §20.7), si hay
          // alguna a menos de 60 u más.
          final rec = SceneryRenderer.current?.rockRecord(n.id, far: true);
          final grassy = rec != null && rec[23] > 1;
          final d = n.base.distanceTo(rider.position) + (grassy ? 0 : 150);
          if (d < bestD) {
            bestD = d;
            best = n;
          }
        }
        if (best == null) {
          if (_clock > 40) {
            _write('estado.txt', 'fin');
            _log('No encontré una piedra cerca del inicio.');
            return false;
          }
          return true;
        }
        _rock = best;
        final away = rider.position - best.base;
        final flat = away - best.up * away.dot(best.up);
        _toward = flat.length2 > 1e-6 ? -flat.normalized() : _anyTangent(best.up);
        final rec = SceneryRenderer.current?.rockRecord(best.id);
        _log('Pasto encima: ${rec != null && rec[23] > 1 ? 'sí' : 'no'}.');
        if (rec != null) {
          _log('Registro: fundido ${[for (var i = 16; i < 20; i++) rec[i].toStringAsFixed(2)]}'
              ' variante ${rec[28]} alto ${rec[29].toStringAsFixed(2)}'
              ' musgo ${rec[23].toStringAsFixed(2)}');
        }
        _log('Piedra ${best.id}: ${best.scale.toStringAsFixed(2)} u de ancho, '
            '${best.height.toStringAsFixed(2)} u de alto, '
            '${RockTuning.hitsToBreak(best.scale)} golpes.');
        _phase = 1;
        _at = _clock;
      case 1:
        _stand(camp);
        camp.select(1);
        if (game.firstPersonAmount < 0.5 && _clock - _at > 0.3) game.zoom(-40);
        if (_clock - _at > 6 && game.firstPersonAmount > 0.99) {
          _closeUp();
          _phase = 2;
          _at = _clock;
        }
      case 2:
        if (_clock - _at > 1.5) _shot('antes');
        if (_clock - _at > 3) {
          _eye = _look = null;
          game.followOverride(null, null, 0);
          _stand(camp);
          _aim(camp);
          _phase = 3;
          _at = _clock;
        }
      case 3:
        if (_clock - _at > 0.6) {
          final t = _rock!;
          final d = t.scale * 0.85 + 0.3;
          final want = math.atan2(0.17 - t.height * 0.45, d);
          game.look(0, (want - game.lookPitch) / FollowCamera.sensitivity);
          _phase = 4;
          _at = _clock;
        }
      case 4:
        // Hasta pasar la mitad de los golpes.
        final half = (RockTuning.hitsToBreak(_rock!.scale) / 2).ceil();
        _stand(camp);
        // Cuenta los golpes que llegaron, no el tiempo (el pico va a su
        // propio ritmo).
        _hits0 ??= camp.rockHits;
        if (camp.rockHits - _hits0! < half) {
          if (!_reported) {
            _reported = true;
            _log('Mano: ${camp.aimReport(_rock!.id)}');
          }
          camp
            ..use()
            // Clic suelto: mantenido, el pico sigue solo (`picar.md` §1).
            ..useUp();
          _at = _clock;
          return true;
        }
        if (_clock - _at > 1.2) {
          _shot('a_medio');
          _log('A medio: ${camp.aimReport(_rock!.id)}');
          _phase = 5;
          _at = _clock;
        }
      case 5:
        if (_clock - _at > 2.2) {
          _closeUp();
          _phase = 6;
          _at = _clock;
        }
      case 6:
        if (_clock - _at > 1.5) _shot('a_medio_cerca');
        if (_clock - _at > 3.5) {
          _eye = _look = null;
          game.followOverride(null, null, 0);
          _phase = 7;
          _at = _clock;
        }
      case 7:
        if (_clock - _at < 1.2) {
          _stand(camp);
          return true;
        }
        final breaks = SceneryRenderer.current?.breaks;
        if (breaks != null && breaks.breaking(_rock!.id)) {
          _brokeAt = _clock;
          _ms = [];
          _closeUp(far: true);
          _phase = 8;
          return true;
        }
        _stand(camp);
        camp
            ..use()
            // Clic suelto: mantenido, el pico sigue solo (`picar.md` §1).
            ..useUp();
        if (_clock - _at > 30) {
          _log('Mano: ${camp.aimReport(_rock!.id)}');
          _log('No se partió en 30 s.');
          _write('estado.txt', 'fin');
          return false;
        }
      case 8:
        if (_clock - _brokeAt > 0.2) _shot('partiendo');
        if (_clock - _brokeAt > 0.9) {
          _shot('partiendo_2');
          _phase = 9;
        }
      case 9:
        if (_clock - _brokeAt > 4.0) {
          _logMs('rotura');
          _lootView(camp);
          _phase = 10;
          _at = _clock;
        }
      case 10:
        if (_clock - _at > 2.5) {
          _shot('botin');
          _reportLoot(camp);
          _phase = 11;
          _at = _clock;
        }
      case 11:
        if (_clock - _at > 2.5) {
          _closeUp(far: true);
          _phase = 12;
          _at = _clock;
        }
      case 12:
        if (_clock - _at > 1.5) _shot('despues');
        if (_clock - _at > 3) {
          _eye = _look = null;
          game.followOverride(null, null, 0);
          _write('estado.txt', 'fin');
          _log('Piedra ${_rock!.id} picada.');
          return false;
        }
    }
    return true;
  }

  /// Delante de la piedra, a tiro de pico, mirándola.
  void _stand(CampController camp) {
    final t = _rock!;
    final game = camp.game;
    final rider = game.localState.rider;
    // La cara de la piedra está a 0,8–1,2 anchos del eje.
    final at = t.base - _toward! * (t.scale * 1.25 + 0.2);
    final up = at.normalized();
    rider.position.setFrom(up * (game.flightWorld.surfaceRadius(up) + 0.12));
    final f = _toward! - up * _toward!.dot(up);
    rider.forward = f.normalized();
    rider.speed = 0;
    rider.mode = MotionMode.grounded;
  }

  vm.Vector3 get _side => _rock!.up.cross(_toward!).normalized();

  /// La cámara de costado y algo arriba, con la piedra entera a la vista.
  void _closeUp({bool far = false}) {
    final t = _rock!;
    final k = far ? 1.6 : 1.0;
    final mid = t.base + t.up * (t.height * 0.4);
    _eye = mid -
        _toward! * ((t.scale * 1.2 + 0.45) * k) +
        _side * ((t.scale * 0.5 + 0.2) * k) +
        t.up * ((t.height * 0.7 + 0.35) * k);
    _look = mid;
  }

  /// Lo que soltó la piedra, de cerca y un poco desde arriba.
  void _lootView(CampController camp) {
    final t = _rock!;
    final near = [
      for (final d in camp.drops.values)
        if (d.position.distanceTo(t.base) < t.scale * 2 + 1) d.position,
    ];
    if (near.isEmpty) {
      _closeUp(far: true);
      return;
    }
    final mid = near.fold(vm.Vector3.zero(), (s, p) => s + p) /
        near.length.toDouble();
    final up = mid.normalized();
    _eye = mid + _side * 0.6 - _toward! * 0.6 + up * 0.5;
    _look = mid;
  }

  void _reportLoot(CampController camp) {
    final t = _rock!;
    final game = camp.game;
    final near = [
      for (final d in camp.drops.values)
        if (d.position.distanceTo(t.base) < t.scale * 2 + 1) d,
    ];
    final lines = [
      for (final d in near)
        '  ${d.item} ×${d.count}: a '
            '${(d.position.length - game.flightWorld.surfaceRadius(d.position.normalized())).toStringAsFixed(2)} u '
            'del suelo',
    ];
    _log('Botín: ${near.length} sueltos\n${lines.join('\n')}');
  }

  String? _lastShot;

  void _shot(String name) {
    if (_lastShot == name) return;
    _lastShot = name;
    _write('estado.txt', name);
  }

  void _aim(CampController camp) {
    final game = camp.game;
    final up = game.localState.rider.position.normalized();
    final h = game.cameraHeading;
    var want = _toward! - up * _toward!.dot(up);
    if (h.length2 < 1e-8 || want.length2 < 1e-8) return;
    want = want.normalized();
    final angle = math.atan2(h.cross(want).dot(up), h.dot(want));
    game.look(angle / FollowCamera.sensitivity, 0);
  }

  static vm.Vector3 _anyTangent(vm.Vector3 up) =>
      up.cross(up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0))
        ..normalize();

  void _onTimings(List<ui.FrameTiming> list) {
    final ms = _ms;
    if (ms == null) return;
    for (final f in list) {
      ms.add(f.rasterDuration.inMicroseconds / 1000);
    }
  }

  void _logMs(String name) {
    final ms = _ms;
    _ms = null;
    if (ms == null || ms.isEmpty) return;
    ms.sort();
    final avg = ms.reduce((a, b) => a + b) / ms.length;
    final p95 = ms[(ms.length * 0.95).floor().clamp(0, ms.length - 1)];
    _log('$name · raster ${avg.toStringAsFixed(2)} ms (p95 '
        '${p95.toStringAsFixed(2)}) · ${ms.length} cuadros');
  }

  void _log(String text) => _write('medidas.txt', '$text\n', append: true);

  void _write(String file, String text, {bool append = false}) {
    final d = dir;
    if (d == null) return;
    try {
      File('$d${Platform.pathSeparator}$file').writeAsStringSync(text,
          mode: append ? FileMode.append : FileMode.write);
    } on FileSystemException {
      // Sin carpeta.
    }
  }
}
