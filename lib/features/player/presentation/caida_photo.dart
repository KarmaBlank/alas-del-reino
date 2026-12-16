import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import '../../inventory/domain/item_catalog.dart';
import '../domain/health.dart';

/// `--foto-caida <carpeta>` (`loop_criaturas.md` §14.1, `recursos.md`
/// §9.4): con `--prueba`, en un llano: pone una fogata, la mira (el aviso
/// con «R  Fijar reaparición») y la fija como con R; cae de 25 m (la vida
/// baja un cuarto); se aleja y cae de 80 m (fundido) y reaparece junto
/// a la fogata. Después, a 25 u, la P (`volver_a_la_fogata.md`) lo
/// lleva a la fogata. Cada vista va a `estado.txt` y lo medido a
/// `medidas.txt`.
class CaidaPhoto {
  CaidaPhoto._(this.dir);

  final String dir;

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? on;

  static void start() {
    final d = on;
    if (d == null) return;
    final run = CaidaPhoto._(d);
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
  vm.Vector3? _eye, _look, _spot, _dir, _fire, _away;
  void Function(double dt)? _hook;
  double _hp = 0;

  bool _tick(double dt) {
    _wait += dt;
    final camp = CampController.live;
    if (camp == null) return _waiting('sin campamento');
    final game = camp.game;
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
        } else {
          game.followOverride(null, null, 0);
        }
      };
      game.onBuildFrame = _hook;
    }
    final w = game.flightWorld;
    final r = game.localState.rider;
    final t = _clock - _at;
    switch (_phase) {
      case 0:
        if (_clock > 3) _shot('00_primeros_pasos');
        if (_clock < 12) return true;
        if (game.localState.mounted) return _waiting('montado en el ave');
        final flat = _flatSpot(w, r.position);
        if (flat == null) return _fail('Sin llano a < 600 u.');
        _spot = flat.$1;
        _dir = flat.$2;
        final up = _spot!.normalized();
        // La fogata 0,6 u delante de donde se para (al alcance de la E).
        final f = (_spot! + _tangentTo(up, _dir!) * 0.6).normalized();
        _fire = f * w.surfaceRadius(f);
        camp.placeForProbe(Items.fogata, _fire!);
        _next(1);
      case 1:
        _stand(w, r, _spot!);
        if (game.firstPersonAmount > 0.01) {
          game.zoom(40);
          return true;
        }
        // Mira la fogata desde atrás del viajero (la mira de la E sale
        // de la cámara).
        final up = _spot!.normalized();
        final fw = _tangentTo(up, _dir!);
        final side = up.cross(fw)..normalize();
        // Desde arriba y de lado: detrás de la fogata solo hay suelo (un
        // arbusto en la línea de la vista se queda con la mira).
        _eye = r.position - fw * 0.3 + side * 0.6 + up * 1.1;
        _look = _fire! + up * 0.02;
        if ((t * 2).floor() != ((t - dt) * 2).floor()) {
          _log(
            't ${t.toStringAsFixed(1)}: cámara a '
            '${game.cameraPosition.distanceTo(_fire!).toStringAsFixed(2)} u '
            'de la fogata, viajero a ${r.position.distanceTo(_fire!).toStringAsFixed(2)} u, '
            'suelo ${r.isGrounded}, aviso «${camp.prompt.value}».',
          );
        }
        if (t > 2.5) _shot('01_fogata_aviso_fijar');
        if (t < 3) return true;
        final fires = camp.placed.where((p) => p.type == Items.fogata);
        _log(
          'Fogatas: ${[for (final p in fires) p.position.distanceTo(_fire!).toStringAsFixed(2)]} u de la pedida; '
          'aviso: «${camp.prompt.value}».',
        );
        final ok = camp.fixRespawnHere();
        _log(
          'R mirando la fogata: ${ok ? 'la fijó' : 'NO la miraba'}; '
          'reaparición: ${camp.respawnSpot == null ? 'el prado' : 'fogata a ${camp.respawnSpot!.position.distanceTo(_fire!).toStringAsFixed(2)} u'}.',
        );
        _next(2);
      case 2:
        _stand(w, r, _spot!);
        if (t > 0.5) _shot('02_fogata_fijada');
        if (t < 2) return true;
        // Prueba de 25 m: arriba de un punto a 12 u de la fogata.
        _eye = null;
        _hp = game.health.value;
        _dropFrom(w, r, 12, 25);
        _log('Cae de 25 m con ${_hp.toStringAsFixed(0)} de vida.');
        _next(3);
      case 3:
        if (!r.isGrounded) {
          if (t > 8) return _fail('No aterrizó.');
          return true;
        }
        _log(
          'Aterrizó: cayó ${(game.lastFallDrop * HealthTuning.metersPerUnit).toStringAsFixed(1)} m; '
          'vida ${_hp.toStringAsFixed(0)} → ${game.health.value.toStringAsFixed(0)}.',
        );
        _next(4);
      case 4:
        if (t > 0.6) _shot('03_vida_tras_25m');
        if (t < 1.2) return true;
        // Prueba de 80 m, herido por la de 25 m (75 de vida): mata y
        // reaparece en la fogata (sano no mataría: solo 100 m, §14.1).
        _dropFrom(w, r, 14, 80);
        _log('Cae de 80 m.');
        _next(5);
      case 5:
        if (game.whiteout.value > 0.6) _shot('04_fundido');
        if (game.health.isDead) _hp = 0;
        if (t > 3 && game.whiteout.value == 0 && r.isGrounded) {
          final d = r.position.distanceTo(_fire!);
          _log(
            'Reapareció a ${d.toStringAsFixed(2)} u de la fogata '
            '(${(d * HealthTuning.metersPerUnit).toStringAsFixed(1)} m), '
            'vida ${game.health.value.toStringAsFixed(0)}.',
          );
          _next(6);
        } else if (t > 15) {
          return _fail('No reapareció.');
        }
      case 6:
        // De costado: el viajero junto a la fogata.
        final up = r.position.normalized();
        final mid = (r.position + _fire!) * 0.5;
        // Desde atrás del viajero, alto: él y la fogata delante.
        final along = _tangentTo(up, _fire! - r.position);
        _eye = r.position - along * 1.3 + up * 1.0;
        _look = mid + up * 0.1;
        if (t > 1.2) _shot('05_reaparece_en_la_fogata');
        if (t < 1.8) return true;
        // P (`volver_a_la_fogata.md`): a 25 u de la fogata, quieto.
        _eye = null;
        _away = (_spot! - _tangentTo(_spot!.normalized(), _dir!) * 25)
            .normalized();
        _stand(w, r, _away!);
        _log('A ${r.position.distanceTo(_fire!).toStringAsFixed(1)} u de la '
            'fogata, vida ${game.health.value.toStringAsFixed(0)}: P.');
        camp.startRecall();
        _next(7);
      case 7:
        // Quieto mientras canaliza (moverse la corta).
        if (r.position.distanceTo(_fire!) > 5) {
          r
            ..speed = 0
            ..mode = MotionMode.grounded;
        }
        if (t > 1.5) _shot('06_canalizando_P');
        if (camp.recallHint.value != null && (t * 2).floor() != ((t - dt) * 2).floor()) {
          _log('t ${t.toStringAsFixed(1)}: «${camp.recallHint.value}».');
        }
        final d = r.position.distanceTo(_fire!);
        if (d < 5 && game.whiteout.value == 0 && t > 1) {
          _log('Llegó con P: a ${d.toStringAsFixed(2)} u de la fogata '
              '(${t.toStringAsFixed(1)} s).');
          _next(8);
        } else if (t > 20) {
          return _fail('P no lo llevó (a ${d.toStringAsFixed(1)} u).');
        }
      case 8:
        final up = r.position.normalized();
        final along = _tangentTo(up, _fire! - r.position);
        _eye = r.position - along * 1.3 + up * 1.0;
        _look = (r.position + _fire!) * 0.5 + up * 0.1;
        if (t > 1.2) _shot('07_llego_con_P');
        if (t < 1.8) return true;
        _eye = null;
        _log('Fin.');
        _write('estado.txt', 'fin');
        return false;
    }
    return true;
  }

  void _next(int phase) {
    _phase = phase;
    _at = _clock;
  }

  /// Lo suelta a [meters] m sobre el suelo, [away] u del llano.
  void _dropFrom(FlightWorld w, FlightState r, double away, double meters) {
    final p = (_spot! - _tangentTo(_spot!.normalized(), _dir!) * away)
        .normalized();
    r
      ..position =
          p * (w.surfaceRadius(p) + 0.3 + meters / HealthTuning.metersPerUnit)
      ..speed = 0
      ..climb = 0
      ..mode = MotionMode.falling
      ..inWater = false;
  }

  void _stand(FlightWorld w, FlightState r, vm.Vector3 at) {
    final up = at.normalized();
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
          for (var x = -16.0; x <= 4 && worst <= 0.4; x += 2) {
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
