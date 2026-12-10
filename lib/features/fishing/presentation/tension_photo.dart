import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../wildlife/presentation/wild_controller.dart';
import '../../world/presentation/world_game.dart';
import '../domain/fishing_minigame.dart';

/// `--foto-tension <carpeta>` (`pesca_y_cocina.md` §4.2.10): con
/// `--prueba`, se para en una orilla mirando al agua, saca la caña, lanza
/// y clava; en la pelea fija lo que jalas y la tensión y pasa por
/// izquierda, centro y derecha con tensión baja y alta (3.ª persona), el
/// cruce de derecha a izquierda (el rebote) y los dos lados en 1.ª
/// persona. Cada vista se anuncia en `estado.txt` (el script de afuera
/// saca la foto) y lo medido va a `medidas.txt`.
class TensionPhoto {
  TensionPhoto._();

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? dir;

  static TensionPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = TensionPhoto._();
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      if (!run._tick(dt.clamp(0.0, 0.1))) t.cancel();
    });
  }

  /// Las vistas de la pelea: (nombre, jalar, tensión, 1.ª persona).
  static const _views = [
    ('1_izquierda_baja', -1.0, 0.25, false),
    ('2_centro_baja', 0.0, 0.25, false),
    ('3_derecha_baja', 1.0, 0.25, false),
    ('4_izquierda_alta', -1.0, 0.92, false),
    ('5_centro_alta', 0.0, 0.92, false),
    ('6_derecha_alta', 1.0, 0.92, false),
    // El cruce: viene de la derecha; la foto sale al pasar de largo.
    ('7_cruce_a_la_izquierda', -1.0, 0.92, false),
    ('8_1a_izquierda_alta', -1.0, 0.92, true),
    ('9_1a_derecha_alta', 1.0, 0.92, true),
  ];

  static const _hold = 1.6;

  double _clock = 0, _at = 0;
  int _phase = 0, _view = 0;
  double _minLean = 0;

  bool _tick(double dt) {
    final camp = CampController.live;
    final wild = WildController.live;
    if (camp == null || wild == null) return true;
    final game = camp.game;
    if (!game.loadTimes.containsKey('shaders')) return true;
    _clock += dt;
    final w = game.flightWorld;
    final rider = game.localState.rider;
    final fishing = wild.fishing;
    switch (_phase) {
      case 0:
        if (_clock < 12 || game.localState.mounted) return true;
        if (game.firstPersonAmount > 0.01) {
          game.zoom(40);
          return true;
        }
        if (camp.hudVisible.value) camp.hudVisible.value = false;
        final shore = _shore(w, rider.position);
        if (shore == null) return _fail('Sin orilla con agua honda a < 1500 u.');
        final (at, toWater) = shore;
        final d = at.normalized();
        rider.position.setFrom(d * (w.surfaceRadius(d) + 0.12));
        rider.forward = toWater;
        rider
          ..speed = 0
          ..climb = 0
          ..mode = MotionMode.grounded;
        final inv = camp.inventory;
        if (inv.count(Items.cana) == 0) inv.add(Items.cana, 1);
        final slot =
            inv.bringToBar(Items.cana, swapWith: () => camp.selected.value);
        if (slot != null) camp.select(slot);
        _next(1);
      case 1:
        // Quieto mirando al agua; la cámara se pone detrás.
        game.debugWalk = rider.forward * 0.01;
        if (_clock - _at < 2.5) return true;
        game.debugWalk = null;
        wild.debugCast(0.45);
        _next(2);
      case 2:
        // Espera la picada (la adelanta) y clava.
        if (fishing.phase == FishPhase.waiting &&
            fishing.biteAt > fishing.phaseTime + 0.3) {
          fishing.biteAt = fishing.phaseTime + 0.3;
          fishing.nibbles.clear();
        }
        if (fishing.phase == FishPhase.lost || fishing.phase == FishPhase.idle) {
          return _fail('Se perdió el lance: ${fishing.lostReason}.');
        }
        if (wild.debugHook()) {
          _log('Clavado a ${fishing.distance.toStringAsFixed(1)} u.');
          wild
            ..debugPull = 1
            ..debugTension = 0.92;
          _next(3);
        } else if (_clock - _at > 15) {
          return _fail('No picó en 15 s.');
        }
      case 3:
        if (!fishing.fighting) return _fail('Se acabó la pelea antes de tiempo.');
        final (name, pull, tension, first) = _views[_view];
        // El cruce empieza a la derecha (lo dejó la vista anterior).
        wild
          ..debugPull = pull
          ..debugTension = tension;
        final t = _clock - _at;
        if (first && game.firstPersonAmount < 0.5) {
          game.zoom(-40);
          _at = _clock;
          return true;
        }
        final aim = wild.debugRodAim;
        final crossing = name.startsWith('7_');
        if (crossing) {
          _minLean = math.min(_minLean, aim.lean);
          // La foto, en lo más pasado de largo.
          if (t > 0.05 && aim.lean > _minLean + 0.01 && _minLean < -1) {
            _shot(name);
            _measure(name, wild);
            _advance();
          }
          if (t > _hold) {
            _shot(name);
            _measure(name, wild);
            _advance();
          }
          return true;
        }
        if (t > _hold) {
          _shot(name);
          _measure(name, wild);
          _advance();
        }
      case 4:
        if (_clock - _at > 1) return _end(game, wild);
    }
    return true;
  }

  void _advance() {
    _view++;
    _minLean = 0;
    _at = _clock;
    if (_view >= _views.length) _next(4);
  }

  void _measure(String name, WildController wild) {
    final a = wild.debugRodAim;
    String f(double v) => v.toStringAsFixed(3);
    _log('$name: lado ${f(a.lean)}, tensión ${f(a.strain)}, sedal tenso '
        '${f(a.taut)}, doblez ${f(a.bend(_clock))}, tronco giro '
        '${f(a.torsoYaw)} incl ${f(a.torsoRoll)}, cámara giro '
        '${f(a.camYaw)} incl ${f(a.camRoll)} rad.');
  }

  void _next(int phase) {
    _phase = phase;
    _at = _clock;
  }

  bool _end(WorldGame game, WildController wild) {
    wild
      ..debugPull = null
      ..debugTension = null;
    wild.fishing.reelIn();
    _write('estado.txt', 'fin');
    _log('Fin.');
    return false;
  }

  static vm.Vector3 _tangent(vm.Vector3 up) =>
      up.cross(up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0))
        ..normalize();

  /// Un punto de tierra con agua de ≥ 1,2 u de hondo de 1,5 a 7 u hacia
  /// un lado (para lanzar ahí), y ese rumbo.
  (vm.Vector3, vm.Vector3)? _shore(FlightWorld w, vm.Vector3 from) {
    final up = from.normalized();
    final t = _tangent(up), b = up.cross(t)..normalize();
    for (var r = 0.0; r < 1500; r += 6) {
      final n = math.max(1, (2 * math.pi * r / 6).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = (from + t * (r * math.cos(a)) + b * (r * math.sin(a)))
            .normalized();
        if (w.isWater(p)) continue;
        final pt = p * w.surfaceRadius(p);
        if (w.obstaclePush(pt + p * 0.12, 0.3) != null) continue;
        for (var j = 0; j < 8; j++) {
          final ang = j * math.pi / 4;
          final o = t * math.cos(ang) + b * math.sin(ang);
          var ok = true;
          for (var s = 1.5; s <= 7 && ok; s += 0.5) {
            final q = (pt + o * s).normalized();
            if (!w.isWater(q) || w.surfaceRadius(q) - w.floorRadius(q) < 1.2) {
              ok = false;
            }
          }
          if (ok) return (pt, o);
        }
      }
    }
    return null;
  }

  bool _fail(String why) {
    _log(why);
    _write('estado.txt', 'fin');
    return false;
  }

  String? _lastShot;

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
      File('$d${Platform.pathSeparator}$file').writeAsStringSync(
        text,
        mode: append ? FileMode.append : FileMode.write,
      );
    } on FileSystemException {
      // Sin carpeta.
    }
  }
}
