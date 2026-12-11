import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import '../domain/creature_family.dart';
import '../domain/trust.dart';
import 'creature_controller.dart';

/// `--foto-doma-clara <carpeta>` (`criaturas.md` §17.10.6): en un llano,
/// una salvaje curiosa (el Colafarol, #13) y la doma de principio a fin:
/// el aviso de la primera vez, un corazón que sube, ella que te mira, se
/// aparta si corres, se deja acariciar, «¡Le encanta!» con su comida, el
/// Códice con lo que le encanta y la doma con H. Cada vista va a
/// `estado.txt` (para la captura de afuera) y lo medido a `medidas.txt`.
class DomaClaraPhoto {
  DomaClaraPhoto(this.dir);

  final String dir;

  /// Encendido por `main.dart`.
  static bool on = false;

  /// La especie: curiosa, de tierra, le encantan las bayas.
  static const species = 13;

  double _clock = 0, _at = 0, _wait = 0, _waitLog = 0;
  int _phase = 0;
  vm.Vector3? _eye, _look, _spot, _dir;
  void Function(double dt)? _hook;
  String? _key;
  double _gapBefore = 0;

  SpeciesDef get _sp => codexSpecies.firstWhere((s) => s.number == species);

  /// Un paso; false cuando terminó.
  bool tick(double dt) {
    _wait += dt;
    final cc = CreatureController.live;
    if (cc == null) return _waiting('sin CreatureController');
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
    final key = _key;
    final wild = key == null ? null : cc.debugWild(key);
    if (key != null && wild == null) return _fail('La salvaje se fue.');
    if (wild != null) _frame(r, wild.center);
    switch (_phase) {
      case 0:
        if (_clock < 12) return true;
        if (game.localState.mounted) return _waiting('montado en el ave');
        if (game.firstPersonAmount > 0.01) {
          game.zoom(40);
          return true;
        }
        final flat = _flatSpot(w, r.position);
        if (flat == null) return _fail('Sin llano a < 600 u.');
        _spot = flat.$1;
        _dir = flat.$2;
        _log(
          'Llano a ${flat.$1.distanceTo(r.position).toStringAsFixed(0)} u '
          'del inicio.',
        );
        _stand(w, r, _spot!, _dir!);
        _phase = 1;
        _at = _clock;
      case 1:
        // Quieto un rato en el llano; luego la salvaje a 7 u, delante.
        _stand(w, r, _spot!, _dir!);
        if (_clock - _at < 2) return true;
        final up = _spot!.normalized();
        final at = (_spot! + _dir! * 7).normalized();
        cc.codex.tameIntroSeen = false;
        _key = cc.debugSpawnWild(_sp, at * w.surfaceRadius(at), seed: 1313);
        cc.debugSetTrust(_key!, 0);
        _log('Salvaje: ${_sp.name} (#$species), a 7 u, confianza 0.');
        _eye = _spot! + up * 2.5 - _dir! * 4;
        _phase = 2;
        _at = _clock;
      case 2:
        // El aviso grande de la primera vez (§17.10.1).
        _stand(w, r, _spot!, _dir!);
        if (cc.tameIntro.value && _clock - _at > 1) {
          _log(
            'Aviso de la primera vez a los '
            '${(_clock - _at).toStringAsFixed(1)} s de verla.',
          );
          _phase = 3;
          _at = _clock;
        } else if (_clock - _at > 15) {
          return _fail('No salió el aviso de cómo se doma.');
        }
      case 3:
        _stand(w, r, _spot!, _dir!);
        if (_clock - _at > 1.2) _shot('01_aviso');
        if (_clock - _at < 3) return true;
        // Casi un corazón: quieto cerca, sube solo.
        cc.debugSetTrust(key!, 18.5);
        _phase = 4;
        _at = _clock;
      case 4:
        _stand(w, r, _spot!, _dir!);
        if (wild!.trust >= Hearts.each) {
          // Cámara lenta para ver el salto del corazón.
          game.slowTime(4, 0.2);
          _log(
            'Subió el 1.er corazón a los '
            '${(_clock - _at).toStringAsFixed(1)} s, quieto a '
            '${wild.gap.toStringAsFixed(1)} u.',
          );
          _phase = 5;
          _at = _clock;
        } else if (_clock - _at > 40) {
          return _fail('No subió el corazón (confianza ${wild.trust}).');
        }
      case 5:
        _stand(w, r, _spot!, _dir!);
        // Este reloj es de verdad; el juego va a 1/5: 1,2 s son 0,24 s de
        // juego (el corazón, casi en lo más alto del salto).
        if (_clock - _at > 1.2) _shot('02_corazon_sube');
        if (_clock - _at > 4.8) _shot('03_te_mira');
        if (_clock - _at < 5.2) return true;
        _phase = 6;
        _at = _clock;
      case 6:
        // A su lado, a 1 u del borde de su cuerpo: «E  Acariciar».
        if (_clock - _at < 2.5) {
          _stand(w, r, _spot!, _dir!);
          return true;
        }
        final up = wild!.center.normalized();
        var to = wild.center - r.position;
        to -= up * to.dot(up);
        final pos = r.position + to.normalized() * math.max(0, wild.gap - 1);
        _stand(w, r, pos, to.normalized());
        if (_clock - _at < 3.5) return true;
        final offers = cc.interactOffers().where(
          (o) => '${o.key}'.startsWith('acariciar:'),
        );
        if (offers.isEmpty) {
          if (_clock - _at > 8) return _fail('No salió «E  Acariciar».');
          return true;
        }
        final before = cc.debugWild(key!)!.trust;
        offers.first.act();
        final after = cc.debugWild(key)!.trust;
        _log(
          'Acariciar: ${before.toStringAsFixed(1)} → '
          '${after.toStringAsFixed(1)}.',
        );
        _phase = 7;
        _at = _clock;
      case 7:
        if (_clock - _at > 0.5) _shot('04_acariciar');
        if (_clock - _at < 2) return true;
        // Un paso atrás y su comida favorita.
        _gapBefore = wild!.gap;
        final ok = cc.offerFood(_sp.favorite);
        _log('Le da ${_sp.favorite.name}: ${ok ? 'la come' : 'no la come'}.');
        if (!ok) return _fail('No comió.');
        _phase = 8;
        _at = _clock;
      case 8:
        if (_clock - _at > 0.6) _shot('05_le_encanta');
        if (_clock - _at < 2) return true;
        // Se aleja el viajero 6 u: ella viene detrás (§17.10.3).
        final back = r.position - r.forward * 6;
        _stand(w, r, back, r.forward.clone());
        _gapBefore = cc.debugWild(key!)!.gap;
        _phase = 9;
        _at = _clock;
      case 9:
        if (_clock - _at > 4) _shot('06_se_acerca');
        if (_clock - _at < 5) return true;
        _log(
          'Tras comer: a ${_gapBefore.toStringAsFixed(1)} u al alejarte; '
          'a ${wild!.gap.toStringAsFixed(1)} u 5 s después.',
        );
        _gapBefore = wild.gap;
        _phase = 10;
        _at = _clock;
      case 10:
        // Corre hacia ella: se asusta y se aparta.
        var to = wild!.center - r.position;
        final up = r.position.normalized();
        to -= up * to.dot(up);
        game
          ..debugBoost = true
          ..debugWalk = to.normalized();
        if (_clock - _at < 2.5 && wild.gap > 1.5) return true;
        game
          ..debugWalk = null
          ..debugBoost = false;
        _phase = 11;
        _at = _clock;
      case 11:
        if (_clock - _at > 0.8) _shot('07_se_aparta');
        if (_clock - _at < 1.6) return true;
        _log(
          'Corriendo hacia ella: a ${wild!.gap.toStringAsFixed(1)} u 1,6 s '
          'después (confianza ${wild.trust.toStringAsFixed(1)}).',
        );
        cc.toggleCodex();
        cc.turnPage(1);
        _phase = 12;
        _at = _clock;
      case 12:
        if (_clock - _at > 1.2) _shot('08_codice');
        if (_clock - _at < 2.5) return true;
        cc.toggleCodex();
        // Lista para domar: a su lado, mantén H.
        cc.debugSetTrust(key!, TrustRules.tameAt + 2);
        _phase = 13;
        _at = _clock;
      case 13:
        if (_clock - _at < 1.5) return true;
        final up = wild!.center.normalized();
        var to = wild.center - r.position;
        to -= up * to.dot(up);
        final pos = r.position + to.normalized() * math.max(0, wild.gap - 1);
        _stand(w, r, pos, to.normalized());
        if (_clock - _at < 2.5) return true;
        _shot('09_mantener_h');
        cc.setBondHeld(true);
        _phase = 14;
        _at = _clock;
      case 14:
        cc.setBondHeld(true);
        final done = cc.debugWild(key!);
        if (done == null || done.tamed) {
          _log('Domada con H.');
          _key = null;
          _phase = 15;
          _at = _clock;
        } else if (_clock - _at > 6) {
          return _fail('No se domó con H (a ${done.gap.toStringAsFixed(1)}).');
        }
      case 15:
        if (_clock - _at > 0.6) _shot('10_domada');
        if (_clock - _at < 3) return true;
        _log('Fin.');
        _write('estado.txt', 'fin');
        return false;
    }
    return true;
  }

  /// Cámara de lado: el viajero y la salvaje, los dos en el cuadro.
  void _frame(FlightState r, vm.Vector3 wild) {
    final mid = (r.position + wild) * 0.5;
    final up = mid.normalized();
    var along = wild - r.position;
    along -= up * along.dot(up);
    final span = math.max(3.0, along.length);
    final side = up.cross(along.normalized())..normalize();
    _eye = mid + side * (2.2 + 0.9 * span) + up * 1.6 - along * 0.25;
    _look = mid + up * 0.7;
  }

  void _stand(FlightWorld w, FlightState r, vm.Vector3 at, vm.Vector3 dir) {
    final up = at.normalized();
    final f = dir - up * dir.dot(up);
    r
      ..position = up * (w.surfaceRadius(up) + 0.3)
      ..forward = f.normalized()
      ..speed = 0
      ..mode = MotionMode.grounded
      ..inWater = false;
  }

  /// Un llano cerca de [from]: 14 u sin agua y con la tierra a ±0,3 u.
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
          for (var x = -8.0; x <= 14 && worst <= 0.3; x += 2) {
            for (final y in [-6.0, 0.0, 6.0]) {
              final q = (up * h0 + dir * x + side * y).normalized();
              worst = w.isWater(q)
                  ? 99
                  : math.max(worst, (w.surfaceRadius(q) - h0).abs());
            }
          }
          if (worst <= 0.3) return (up * h0, dir);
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
