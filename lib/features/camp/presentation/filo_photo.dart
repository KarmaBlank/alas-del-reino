import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../player/domain/traveler_body.dart';
import '../../resources/domain/resource_nodes.dart';
import 'camp_controller.dart';

/// `--foto-filo <carpeta>` (`recursos.md` §5.17, dueño 2026-12-15): el
/// filo del hacha tocando el tronco de verdad. En 3.ª persona, se para
/// un poco fuera del alcance de un árbol (da el paso corto), tira un
/// tajo y, en el cuadro en que el filo toca, el tajo se queda quieto
/// ([CampController.photoHoldOnHit]) para fotografiarlo de costado y
/// desde arriba. Después, desde lejos (1,6 u del tronco): el tajo pasa
/// de largo. Cada vista va a `estado.txt`; lo medido, a `medidas.txt`.
class FiloPhoto {
  FiloPhoto._();

  static String? dir;
  static FiloPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = FiloPhoto._();
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      if (!run._tick(dt.clamp(0.0, 0.1))) t.cancel();
    });
  }

  double _clock = 0, _at = 0;
  int _phase = 0;
  ResourceNode? _tree;
  vm.Vector3? _toward, _eye, _look, _hit;
  bool _hooked = false;
  String? _lastShot;

  bool _tick(double dt) {
    final camp = CampController.live;
    if (camp == null) return true;
    final game = camp.game;
    if (!game.loadTimes.containsKey('shaders')) return true;
    _clock += dt;
    if (!_hooked) {
      _hooked = true;
      CampController.hitLog = _log;
      final previous = game.onBuildFrame;
      game.onBuildFrame = (dt) {
        previous?.call(dt);
        game.photoCam = _eye == null ? null : (_eye!, _look!);
        game.followOverride(null, null, 0);
      };
    }
    final rider = game.localState.rider;
    final since = _clock - _at;
    void next() {
      _phase++;
      _at = _clock;
    }

    switch (_phase) {
      case 0:
        if (_clock < 14 || game.localState.mounted) return true;
        // Lejos de la base de la prueba (ahí no hay árboles), de hoja
        // ancha si hay.
        final reach = math.min(60 + 30 * (_clock - 14), 400.0);
        // Un tronco que se lea (≥ 0,11 u) y con la copa alta: en uno fino
        // la cámara quedaba dentro de las hojas.
        bool thick(ResourceNode n) =>
            n.trunkRadius * n.scale >= 0.11 && n.height >= 3.5;
        final best = camp.nearestTree(rider.position, reach,
                broadleaf: true, where: thick) ??
            camp.nearestTree(rider.position, reach, where: thick) ??
            (_clock > 40 ? camp.nearestTree(rider.position, reach) : null);
        if (best == null) {
          if (_clock > 50) {
            _log('No encontré un árbol.');
            _write('estado.txt', 'fin');
            Future<void>.delayed(const Duration(seconds: 2), () => exit(0));
            return false;
          }
          return true;
        }
        _tree = best;
        // Al lado del árbol (el salto carga la escenografía de cerca).
        if (best.base.distanceTo(rider.position) > 4) {
          final up = best.base.normalized();
          var a = rider.position - best.base;
          a -= up * a.dot(up);
          a.normalize();
          final there = (best.base + a * 2)..normalize();
          game.carry(there * (game.flightWorld.surfaceRadius(there) + 0.1) -
              rider.position);
        }
        final away = rider.position - best.base;
        final flat = away - best.up * away.dot(best.up);
        _toward = -flat.normalized();
        _log('Árbol ${best.id}: tronco '
            '${(best.trunkRadius * best.scale).toStringAsFixed(2)} u.');
        next();
      case 1:
        // A 0,3 u de más: fuera del alcance del filo.
        _stand(camp, 0.62);
        camp.select(0);
        if (game.firstPersonAmount > 0.5 && since > 0.3) game.zoom(40);
        if (since > 6 && game.firstPersonAmount < 0.01) {
          _aimAt(camp, _toward!);
          _pitchTo(camp, 0.62);
          next();
        }
      case 2:
        if (since < 0.8) return true;
        _stand(camp, 0.62);
        final before = rider.position.clone();
        CampController.photoHoldOnHit = 3.2;
        CampController.lastFiloHit = null;
        camp.use();
        _before = before;
        next();
      case 3:
        final h = CampController.lastFiloHit;
        if (h != null && _hit == null) {
          _hit = h;
          final moved = rider.position.distanceTo(_before!);
          final filo = camp.filoNow;
          final t = _tree!;
          final axis = t.base + t.up * (h - t.base).dot(t.up);
          final gap = filo == null
              ? double.nan
              : _segPoint(filo.$1, filo.$2, axis).distanceTo(axis) -
                  t.trunkRadius * t.scale;
          _log('Tocó: paso corto de ${moved.toStringAsFixed(2)} u; el filo '
              'a ${gap.toStringAsFixed(3)} u de la corteza.');
          _sideView();
          _shot('filo_lado');
        }
        if (_hit != null && since > 1.4) {
          _topView();
          _shot('filo_arriba');
        }
        if (since > 5) {
          if (_hit == null) _log('El tajo no tocó el tronco.');
          _eye = _look = null;
          game.followOverride(null, null, 0);
          CampController.photoHoldOnHit = 0;
          next();
        }
      case 4:
        // Desde lejos: pasa de largo (y sin paso: está a 1 u de más).
        _stand(camp, 1.4);
        if (since < 1.2) return true;
        CampController.lastFiloHit = null;
        _before = rider.position.clone();
        camp.use();
        next();
      case 5:
        if (since > 0.3) _shot('filo_lejos_falla');
        if (since > 1.6) {
          _log(CampController.lastFiloHit == null
              ? 'Desde lejos: pasó de largo (se movió '
                  '${rider.position.distanceTo(_before!).toStringAsFixed(2)} u).'
              : 'Desde lejos: ¡tocó! (no debía)');
          _write('estado.txt', 'fin');
          Future<void>.delayed(const Duration(seconds: 2), () => exit(0));
          return false;
        }
    }
    return true;
  }

  vm.Vector3? _before;

  static vm.Vector3 _segPoint(vm.Vector3 a, vm.Vector3 b, vm.Vector3 p) {
    final d = b - a;
    final k = ((p - a).dot(d) / d.length2).clamp(0.0, 1.0);
    return a + d * k;
  }

  /// Delante del tronco, a [extra] u más de lo que llega la hoja ideal.
  void _stand(CampController camp, double extra) {
    final t = _tree!;
    final game = camp.game;
    final rider = game.localState.rider;
    final r = t.trunkRadius * t.scale;
    final at = t.base - _toward! * (r + 0.42 + extra - 0.42);
    final up = at.normalized();
    rider.position.setFrom(up * (game.flightWorld.surfaceRadius(up) + 0.12));
    final f = _toward! - up * _toward!.dot(up);
    rider.forward = f.normalized();
    rider.speed = 0;
    rider.mode = MotionMode.grounded;
  }

  /// La mira a la altura del tajo desde [d] u del tronco.
  void _pitchTo(CampController camp, double d) {
    final game = camp.game;
    final t = _tree!;
    final eyeH = TravelerBody.feetBelowCenter + TravelerBody.eyeAboveCenter();
    final want =
        math.atan2(eyeH - t.hitHeight, t.trunkRadius * t.scale + d);
    game.look(0, (want - game.lookPitch) / FollowCamera.sensitivity);
  }

  void _aimAt(CampController camp, vm.Vector3 dir) {
    final game = camp.game;
    final up = game.localState.rider.position.normalized();
    final h = game.cameraHeading;
    var want = dir - up * dir.dot(up);
    if (h.length2 < 1e-8 || want.length2 < 1e-8) return;
    want = want.normalized();
    final angle = math.atan2(h.cross(want).dot(up), h.dot(want));
    game.look(angle / FollowCamera.sensitivity, 0);
  }

  vm.Vector3 get _side => _tree!.up.cross(_toward!).normalized();

  /// De costado y un poco detrás, sobre el hombro: el viajero, el hacha
  /// y el filo en la corteza.
  void _sideView() {
    final h = _hit!, t = _tree!;
    // Del lado del contacto (el filo entra por la derecha del viajero).
    final out = (h - t.base)..sub(t.up * (h - t.base).dot(t.up));
    final s = out.dot(_side) >= 0 ? _side : -_side;
    _eye = _aboveGround(h + s * 0.8 - _toward! * 0.55 + t.up * 0.35);
    _look = h - _toward! * 0.12;
  }

  /// Desde arriba del contacto: el filo contra el borde del tronco.
  void _topView() {
    final h = _hit!, t = _tree!;
    _eye = _aboveGround(h + t.up * 0.9 - _toward! * 0.45 + _side * 0.2);
    _look = h;
  }

  /// [p], o lo más bajo a 0,3 u sobre el suelo.
  vm.Vector3 _aboveGround(vm.Vector3 p) {
    final w = CampController.live!.game.flightWorld;
    final d = p.normalized();
    final min = w.surfaceRadius(d) + 0.3;
    return p.length < min ? d * min : p;
  }

  void _shot(String name) {
    if (_lastShot == name) return;
    _lastShot = name;
    _write('estado.txt', name);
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
