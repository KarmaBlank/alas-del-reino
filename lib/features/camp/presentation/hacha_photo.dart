import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../resources/domain/resource_nodes.dart';
import 'camp_controller.dart';

/// `--foto-hacha <carpeta>` (`recursos.md` §5.18): en 1.ª persona, da
/// tajos a un árbol desde varias distancias, lo tala y sigue con el tronco
/// caído. En cada contacto detiene el tajo, mide a cuánto de la corteza
/// está el filo **dibujado** y anuncia la foto en `estado.txt`. Lo medido
/// y los clics que pegaron van a `medidas.txt`.
class HachaPhoto {
  HachaPhoto._();

  static String? dir;
  static HachaPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = HachaPhoto._();
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      if (!run._tick(dt.clamp(0.0, 0.1))) t.cancel();
    });
  }

  /// Distancia del ojo a la corteza (u, de costado) y altura de la mira.
  static const _views = [
    ('cerca', 0.3, 0.3),
    ('medio', 0.6, 0.3),
    ('limite', 0.95, 0.3),
    ('alto', 0.6, 0.48),
    ('bajo', 0.6, 0.1),
    ('lejos', 1.5, 0.3),
  ];

  double _clock = 0, _at = 0;
  int _phase = 0, _view = 0, _clicks = 0, _hits = 0, _offered = 0;
  ResourceNode? _tree;
  vm.Vector3? _toward;
  bool _clicked = false, _shot = false, _wasOffered = false;

  bool _tick(double dt) {
    final camp = CampController.live;
    if (camp == null) return true;
    final game = camp.game;
    if (!game.loadTimes.containsKey('shaders')) return true;
    _clock += dt;
    final rider = game.localState.rider;
    final since = _clock - _at;
    void next() {
      _phase++;
      _at = _clock;
      _clicked = _shot = false;
    }

    switch (_phase) {
      case 0:
        if (_clock < 14 || game.localState.mounted) return true;
        bool thick(ResourceNode n) =>
            n.trunkRadius * n.scale >= 0.09 && n.height >= 3;
        final best = camp.nearestTree(rider.position,
            math.min(60 + 30 * (_clock - 14), 400.0),
            where: thick);
        if (best == null) return _clock < 60 || _end('Sin árbol.');
        _tree = best;
        final up = best.base.normalized();
        var a = rider.position - best.base;
        a = (a - up * a.dot(up))..normalize();
        if (best.base.distanceTo(rider.position) > 4) {
          final there = (best.base + a * 2)..normalize();
          game.carry(there * (game.flightWorld.surfaceRadius(there) + 0.1) -
              rider.position);
        }
        _toward = -a;
        _log('Árbol de ${(best.trunkRadius * best.scale).toStringAsFixed(2)} '
            'u de radio.');
        next();
      case 1:
        camp.select(0);
        _stand(camp, 0.6);
        if (game.firstPersonAmount < 0.5 && since > 0.3) game.zoom(-40);
        if (since > 7 && game.firstPersonAmount > 0.99) next();
      case 2:
        final (name, d, h) = _views[_view];
        if (!_clicked) {
          _stand(camp, d);
          _lookAt(camp, _tree!.base + _tree!.up * h);
          if (since < 1.2) return true;
          _click(camp, hold: 1.6);
          return true;
        }
        if (_land(camp, name)) return true;
        if (since < 4) return true;
        _score(name);
        _at = _clock;
        _clicked = _shot = false;
        if (++_view >= _views.length) next();
      case 3:
        // Hasta que cae, sin detener el tajo.
        if (camp.nearestLog(rider.position, 8) != null) {
          next();
          return true;
        }
        if (since > 25) return _end('No cayó en 25 s.');
        _stand(camp, 0.6);
        _lookAt(camp, _tree!.base + _tree!.up * 0.3);
        if (!camp.swinging && since > 1) _click(camp);
      case 4:
        if (since < 6) return true;
        next();
      case 5:
        final log = camp.nearestLog(rider.position, 12);
        if (log == null) return _end('');
        if (!_clicked) {
          final up = log.at.normalized();
          final side = up.cross(log.axis)..normalize();
          final p = (log.at + side * (log.radius + 0.35)).normalized();
          _place(camp, p, -side);
          _lookAt(camp, log.at);
          if (since < 1.2) return true;
          _click(camp, hold: 1.6);
          return true;
        }
        if (_land(camp, 'tronco')) return true;
        if (since < 4) return true;
        _score('tronco');
        return _end('');
    }
    return true;
  }

  void _click(CampController camp, {double hold = 0}) {
    _wasOffered = camp.hasTarget;
    CampController.photoHoldOnHit = hold;
    CampController.lastFiloHit = null;
    if (_wasOffered) _offered++;
    _clicks++;
    _clicked = true;
    camp.use();
  }

  /// En el contacto: mide y anuncia la foto. True mientras mide.
  bool _land(CampController camp, String name) {
    if (_shot || CampController.lastFiloHit == null) return false;
    _settle++;
    if (_settle < 4) return true;
    _settle = 0;
    _shot = true;
    final g = camp.edgeGap;
    _log('$name: el filo dibujado, a '
        '${g == null ? '¿?' : g.toStringAsFixed(3)} u de la corteza.');
    _write('estado.txt', name);
    return false;
  }

  int _settle = 0;

  void _score(String name) {
    final hit = CampController.lastFiloHit != null;
    if (hit) _hits++;
    _log('$name: aviso ${_wasOffered ? 'sí' : 'no'}, golpe '
        '${hit ? 'sí' : 'no'}.');
    if (!hit) _write('estado.txt', '${name}_falla');
  }

  bool _end(String why) {
    _log('$why Clics $_clicks, con aviso $_offered; medidos con golpe $_hits.');
    _write('estado.txt', 'fin');
    Future<void>.delayed(const Duration(seconds: 2), () => exit(0));
    return false;
  }

  void _stand(CampController camp, double d) {
    final t = _tree!;
    final at = t.base - _toward! * (t.trunkRadius * t.scale + d);
    _place(camp, at.normalized(), _toward!);
  }

  void _place(CampController camp, vm.Vector3 up, vm.Vector3 face) {
    final game = camp.game;
    final rider = game.localState.rider;
    rider.position.setFrom(up * (game.flightWorld.surfaceRadius(up) + 0.12));
    rider.forward = (face - up * face.dot(up))..normalize();
    rider.speed = 0;
    rider.mode = MotionMode.grounded;
  }

  void _lookAt(CampController camp, vm.Vector3 p) {
    final game = camp.game;
    final eye = game.cameraPosition;
    final up = eye.normalized();
    final h = game.cameraHeading;
    final v = p - eye;
    final flat = v - up * v.dot(up);
    if (h.length2 < 1e-8 || flat.length2 < 1e-8) return;
    final w = flat.normalized();
    final yaw = math.atan2(h.cross(w).dot(up), h.dot(w));
    final pitch = math.atan2(-v.dot(up), flat.length);
    game.look(yaw / FollowCamera.sensitivity,
        (pitch - game.lookPitch) / FollowCamera.sensitivity);
  }

  void _log(String text) => _write('medidas.txt', '$text\n', append: true);

  void _write(String file, String text, {bool append = false}) {
    try {
      File('${dir!}${Platform.pathSeparator}$file').writeAsStringSync(text,
          mode: append ? FileMode.append : FileMode.write);
    } on FileSystemException {
      // Sin carpeta.
    }
  }
}
