import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../creatures/domain/creature_family.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../fishing/domain/fish_catalog.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';

/// `--foto-mano-quieta <carpeta>` (`primera_persona.md` §12, `criaturas.md`
/// §17.10.1): con `--prueba`, en un llano: bayas y un pez en la mano en
/// 1.ª y 3.ª persona; el aviso de cómo se doma con su botón, cerrado con
/// «Entendido» y, otra vez, cerrándose solo (mide cuánto dura); y una
/// carrera con el hacha en 1.ª persona que salta y se desliza, en cámara
/// lenta, con un cuadro cada 0,3 s para la hoja de la mano quieta. Cada
/// vista va a `estado.txt` y lo medido a `medidas.txt`.
class ManoPhoto {
  ManoPhoto._(this.dir);

  final String dir;

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? on;

  /// La salvaje que hace salir el aviso: el Colafarol (#13).
  static const wildSpecies = 13;

  /// Cámara lenta de la carrera con salto.
  static const slow = 0.25;

  static void start() {
    final d = on;
    if (d == null) return;
    final run = ManoPhoto._(d);
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      if (!run._tick(dt.clamp(0.0, 0.1))) t.cancel();
    });
  }

  double _clock = 0, _at = 0, _wait = 0, _waitLog = 0;
  int _phase = 0;
  vm.Vector3? _eye, _look, _spot, _dir;
  void Function(double dt)? _hook;
  String? _key;
  double _shownAt = -1, _frameAt = 0, _slideAt = -1;
  int _frame = 0;
  bool _jumped = false, _wasAir = false;

  /// Cuánto se mueve la mano (u, alto y de lado) pisando, en el aire y
  /// deslizando.
  final _range = <String, List<double>>{};

  bool _tick(double dt) {
    _wait += dt;
    final cc = CreatureController.live;
    final camp = CampController.live;
    if (cc == null || camp == null) return _waiting('sin controladores');
    final game = cc.game;
    if (!game.loadTimes.containsKey('shaders')) {
      return _waiting('sombreadores sin cargar');
    }
    _clock += dt;
    if (_hook == null || !identical(game.onBuildFrame, _hook)) {
      final previous = game.onBuildFrame;
      _hook = (dt) {
        previous?.call(dt);
        if (_eye != null) {
          game.followOverride(_eye, (_look! - _eye!)..normalize(), 1);
        }
      };
      game.onBuildFrame = _hook;
    }
    final w = game.flightWorld;
    final r = game.localState.rider;
    final t = _clock - _at;
    switch (_phase) {
      case 0:
        if (_clock < 12) return true;
        if (game.localState.mounted) return _waiting('montado en el ave');
        final flat = _flatSpot(w, r.position);
        if (flat == null) return _fail('Sin llano a < 600 u.');
        _spot = flat.$1;
        _dir = flat.$2;
        // Que el aviso no salga antes de tiempo.
        cc.codex.tameIntroSeen = true;
        _stand(w, r);
        _log('1.ª persona: ${game.firstPersonAmount.toStringAsFixed(2)}.');
        _next(1);
      case 1:
        _stand(w, r);
        if (game.firstPersonAmount < 0.99) {
          game.zoom(-40);
          return true;
        }
        if (t < 1) return true;
        _hold(camp, Items.baya);
        _next(2);
      case 2:
        _stand(w, r);
        if (t > 1.5) _shot('01_bayas_1a_persona');
        if (t < 2) return true;
        _hold(camp, FishCatalog.all[1].itemId);
        _next(3);
      case 3:
        _stand(w, r);
        if (t > 1.5) _shot('02_pez_1a_persona');
        if (t < 2) return true;
        game.zoom(40);
        _next(4);
      case 4:
        _stand(w, r);
        _closeUp(r);
        if (t > 2) _shot('03_pez_3a_persona');
        if (t < 2.5) return true;
        _hold(camp, Items.baya);
        _next(5);
      case 5:
        _stand(w, r);
        _closeUp(r);
        if (t > 1.5) _shot('04_bayas_3a_persona');
        if (t < 2) return true;
        // El aviso: una salvaje delante y la cámara detrás del viajero,
        // mirándola (el aviso pide que esté a la vista).
        _hold(camp, null);
        final sp = codexSpecies.firstWhere((s) => s.number == wildSpecies);
        final at = (_spot! + _dir! * 4).normalized();
        final wild = at * w.surfaceRadius(at);
        _key = cc.debugSpawnWild(sp, wild, seed: 1616);
        final up = _spot!.normalized();
        _eye = r.position - _tangentTo(up, _dir!) * 2.2 + up * 1.1;
        _look = wild + up * 0.3;
        cc.codex.tameIntroSeen = false;
        _shownAt = -1;
        _next(6);
      case 6:
        _stand(w, r);
        if (cc.tameIntro.value && _shownAt < 0) _shownAt = _clock;
        if (_shownAt < 0) {
          if (t > 15) return _fail('El aviso no salió.');
          return true;
        }
        if (_clock - _shownAt > 1.2) _shot('05_cartel_con_boton');
        if (_clock - _shownAt < 2) return true;
        final closed = cc.closeTameIntro();
        _log(
          'Aviso cerrado con «Entendido» a los '
          '${(_clock - _shownAt).toStringAsFixed(1)} s: '
          '${closed ? 'sí' : 'NO'}.',
        );
        _next(7);
      case 7:
        _stand(w, r);
        if (t > 0.8) _shot('06_cartel_cerrado');
        if (t < 1.2) return true;
        // Otra vez, y ahora que se cierre solo: otra salvaje, sin
        // confianza y más lejos (si le sube un corazón el aviso se va en
        // 1,5 s, §17.10.1, y no se mediría el tiempo).
        cc.debugRemoveWild(_key!);
        final sp = codexSpecies.firstWhere((s) => s.number == wildSpecies);
        final up = _spot!.normalized();
        final at = (_spot! + _dir! * 10).normalized();
        final wild = at * w.surfaceRadius(at);
        _key = cc.debugSpawnWild(sp, wild, seed: 1717);
        cc.debugSetTrust(_key!, 0);
        _look = wild + up * 0.3;
        cc.codex.tameIntroSeen = false;
        _shownAt = -1;
        _next(8);
      case 8:
        _stand(w, r);
        if (cc.tameIntro.value && _shownAt < 0) _shownAt = _clock;
        if (_shownAt >= 0 && !cc.tameIntro.value) {
          _log(
            'Sin tocarlo se cerró solo a los '
            '${(_clock - _shownAt).toStringAsFixed(1)} s.',
          );
          cc.debugRemoveWild(_key!);
          _next(9);
        } else if (t > 30) {
          return _fail('El aviso no se cerró solo en 30 s.');
        }
      case 9:
        // La carrera con el hacha en 1.ª persona.
        _eye = null;
        _stand(w, r);
        if (game.firstPersonAmount < 0.99) {
          game.zoom(-40);
          return true;
        }
        if (t < 1) return true;
        _hold(camp, Items.hacha);
        _next(10);
      case 10:
        if (t < 1.5) {
          _stand(w, r);
          return true;
        }
        game
          ..debugWalk = _tangentTo(r.position.normalized(), _dir!)
          ..debugBoost = true;
        if (t < 3.5) return true;
        game.debugTimeScale = slow;
        _frame = 0;
        _frameAt = _clock;
        _jumped = false;
        _wasAir = false;
        _next(11);
      case 11:
        game.debugWalk = _tangentTo(r.position.normalized(), _dir!);
        final air = !r.isGrounded;
        _measure(camp, r.sliding ? 'deslizando' : (air ? 'aire' : 'suelo'));
        if (t > 0.9 && !_jumped) {
          _jumped = true;
          game.debugJump = true;
        }
        if (air) {
          game.debugJump = false;
          _wasAir = true;
        }
        if (_clock - _frameAt >= 0.3) {
          _frameAt = _clock;
          _frame++;
          final tag = r.sliding ? 'deslizando' : (air ? 'aire' : 'suelo');
          _shot('salto_${_frame.toString().padLeft(2, '0')}_$tag');
        }
        // Ya aterrizó: corre un poco y se desliza con C.
        if (_wasAir && !air && _slideAt < 0) {
          _slideAt = _clock + 0.8;
        }
        if (_slideAt >= 0 && _clock >= _slideAt) game.crouchHeld = true;
        if (_slideAt >= 0 && _clock - _slideAt > 2.4) {
          game
            ..crouchHeld = false
            ..debugWalk = null
            ..debugBoost = false
            ..debugTimeScale = 1;
          for (final e in _range.entries) {
            final v = e.value;
            _log(
              'Mano ${e.key}: se mueve ${((v[1] - v[0]) * 1000).toStringAsFixed(1)} mm '
              'de alto y ${((v[3] - v[2]) * 1000).toStringAsFixed(1)} mm de lado '
              '(${v[4].toInt()} cuadros).',
            );
          }
          _log('Fin.');
          _write('estado.txt', 'fin');
          return false;
        }
    }
    return true;
  }

  void _next(int phase) {
    _phase = phase;
    _at = _clock;
  }

  /// Junta cuánto se mueve la mano en cada estado (salteando los
  /// primeros cuadros de cada cambio: el resorte).
  String? _lastTag;
  double _tagAt = 0;
  void _measure(CampController camp, String tag) {
    final s = camp.debugHandSway;
    if (s == null) return;
    if (tag != _lastTag) {
      _lastTag = tag;
      _tagAt = _clock;
    }
    if (_clock - _tagAt < 0.25 / slow * 0.25 + 0.06) return;
    final v = _range.putIfAbsent(
      tag,
      () => [
        double.infinity,
        -double.infinity,
        double.infinity,
        -double.infinity,
        0,
      ],
    );
    v[0] = math.min(v[0], s.y);
    v[1] = math.max(v[1], s.y);
    v[2] = math.min(v[2], s.x);
    v[3] = math.max(v[3], s.x);
    v[4]++;
  }

  /// [item] en la última casilla de la barra, elegida (null: vacía).
  void _hold(CampController camp, String? item) {
    const slot = Inventory.hotbarSize - 1;
    camp.inventory.slots[slot] = item == null ? null : ItemStack(item, 6);
    camp.select(slot);
  }

  /// Cámara cerca, de costado (la derecha del viajero) y un poco
  /// adelante: se ve la mano que ofrece.
  void _closeUp(FlightState r) {
    final up = r.position.normalized();
    final f = (r.forward - up * r.forward.dot(up))..normalize();
    final right = f.cross(up)..normalize();
    _eye = r.position + right * 1.0 + f * 0.45 + up * 0.25;
    _look = r.position + f * 0.12 + up * 0.15;
  }

  void _stand(FlightWorld w, FlightState r) {
    final up = _spot!.normalized();
    r
      ..position = up * (w.surfaceRadius(up) + 0.3)
      ..forward = _tangentTo(up, _dir!)
      ..speed = 0
      ..mode = MotionMode.grounded
      ..inWater = false;
  }

  static vm.Vector3 _tangentTo(vm.Vector3 up, vm.Vector3 dir) =>
      (dir - up * dir.dot(up))..normalize();

  /// Un llano cerca de [from]: 30 u sin agua y con la tierra a ±0,4 u.
  (vm.Vector3, vm.Vector3)? _flatSpot(FlightWorld w, vm.Vector3 from) {
    final up0 = from.normalized();
    final t0 = _tangent(up0), b0 = up0.cross(t0)..normalize();
    for (var rad = 0.0; rad < 600; rad += 8) {
      final n = math.max(1, (2 * math.pi * rad / 8).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = from + t0 * (rad * math.cos(a)) + b0 * (rad * math.sin(a));
        final up = p.normalized();
        if (w.isWater(up)) continue;
        final h0 = w.surfaceRadius(up);
        final t = _tangent(up), b = up.cross(t)..normalize();
        for (var j = 0; j < 8; j++) {
          final c = 2 * math.pi * j / 8;
          final dir = t * math.cos(c) + b * math.sin(c);
          final side = up.cross(dir)..normalize();
          var worst = 0.0;
          for (var x = -4.0; x <= 30 && worst <= 0.4; x += 2) {
            for (final y in [-4.0, 0.0, 4.0]) {
              final q = (up * h0 + dir * x + side * y).normalized();
              worst = w.isWater(q)
                  ? 99
                  : math.max(worst, (w.surfaceRadius(q) - h0).abs());
            }
          }
          if (worst <= 0.4) return (up * h0, dir);
        }
      }
    }
    return null;
  }

  static vm.Vector3 _tangent(vm.Vector3 up) =>
      up.cross(up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0))
        ..normalize();

  bool _waiting(String why) {
    if (_wait - _waitLog >= 10) {
      _waitLog = _wait;
      _log('Esperando (${_wait.toStringAsFixed(0)} s): $why.');
    }
    return true;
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
    try {
      File('$dir${Platform.pathSeparator}$file').writeAsStringSync(
        text,
        mode: append ? FileMode.append : FileMode.write,
      );
    } on FileSystemException {
      // Sin carpeta.
    }
  }
}
