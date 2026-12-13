import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../cooking/domain/cooking.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import '../../world/presentation/world_game.dart';
import '../domain/companion.dart';
import '../domain/creature_family.dart';
import '../domain/creature_genome.dart';
import '../domain/tame_diet.dart';
import '../domain/trust.dart';
import 'creature_controller.dart';

/// `--foto-monturas <carpeta>` (`loop_criaturas.md` §4.2, `criaturas.md`
/// §17.12): con `--prueba`, en un llano, el Caballo alado (#68, raro: pide
/// trigo dorado). Le ofrece bayas (las huele y no las quiere) y trigo («¡Le
/// encanta!»), abre el Códice con las pistas, lo doma, lo monta y galopa
/// con Shift hasta vaciar la estamina (y sigue a su velocidad normal);
/// luego le da un plato de estamina (arco dorado y más largo). Cada vista
/// va a `estado.txt` y lo medido a `medidas.txt`.
class MonturasPhoto {
  MonturasPhoto._(this.dir);

  final String dir;

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? on;

  static const species = 68;

  /// `--alas` (`criaturas.md` §17.13.1): en vez de la doma, montado en el
  /// Caballo alado quieto (las alas plegadas) y luego en el aire a 25 u
  /// sobre el llano: vuela sin teclas, planeando, hasta posarse.
  static bool alas = false;

  static void start() {
    final d = on;
    if (d == null) return;
    final run = MonturasPhoto._(d);
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      final step = dt.clamp(0.0, 0.1);
      if (!(alas ? run._tickAlas(step) : run._tick(step))) t.cancel();
    });
  }

  double _maxSink = 0, _glideFrom = 0;
  vm.Vector3? _launch;
  bool _sawGlide = false;

  bool _tickAlas(double dt) {
    _wait += dt;
    final cc = CreatureController.live;
    if (cc == null) return _waiting('sin controladores');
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
        } else {
          game.followOverride(null, null, 0);
        }
      };
      game.onBuildFrame = _hook;
    }
    final w = game.flightWorld;
    final r = game.localState.rider;
    final t = _clock - _at;
    if (_clock > 14) _fps.add(game.fps.value);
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
        _stand(w, r, _spot!, _dir!);
        final party = cc.party.party;
        if (party.length >= CompanionParty.size) party.removeLast();
        cc.party.add(Companion(genome: CreatureGenome(_sp, 1), name: _sp.name));
        cc.debugSummon(party.length - 1);
        _next(1);
      case 1:
        if (t < 3) return true;
        cc.debugMount();
        if (!cc.riding) {
          if (t > 8) return _fail('No se pudo montar.');
          return true;
        }
        _next(2);
      case 2:
        // Quieto, de lado: las alas plegadas, del largo del cuerpo.
        final up = r.position.normalized();
        final f = (_dir! - up * _dir!.dot(up))..normalize();
        final side = up.cross(f)..normalize();
        _eye = r.position + side * 5 - f * 1.5 + up * 1.4;
        _look = r.position - up * 0.4;
        if (t > 2) _shot('08_caballo_alado_quieto');
        if (t < 3) return true;
        // Desde 25 u (como saltar de un risco alto), corriendo.
        _launch = r.position.clone();
        _glideFrom = 25;
        r
          ..position = r.position + up * _glideFrom
          ..mode = MotionMode.airborne
          ..climb = 0
          ..speed = 10;
        _next(3);
      case 3:
        _drive(game, r, boost: false);
        final up = r.position.normalized();
        final f = (r.forward - up * r.forward.dot(up))..normalize();
        final side = up.cross(f)..normalize();
        _eye = r.position + side * 4.5 - f * 3 + up * 0.6;
        _look = r.position + f * 1.5;
        if (t > 1.5 && !r.isGrounded) {
          _maxSink = math.max(_maxSink, -r.climb);
        }
        _sawGlide = _sawGlide || (cc.debugCompanion?.airborne ?? false);
        if (t > 2.5) _shot('09_planea_alas_abiertas');
        if (!r.isGrounded && t < 30) return true;
        final a = _launch!.normalized(), b = r.position.normalized();
        _log(
          'Desde ${_glideFrom.round()} u: baja a lo más '
          '${_maxSink.toStringAsFixed(2)} u/s, avanza '
          '${(a.angleTo(b) * r.position.length).toStringAsFixed(1)} u en '
          '${t.toStringAsFixed(1)} s; alas abiertas: $_sawGlide.',
        );
        _next(4);
      case 4:
        _drive(game, r, boost: false, stop: true);
        if (t < 1.5) return true;
        final s = [..._fps]..sort();
        final avg = _fps.isEmpty
            ? 0
            : _fps.reduce((a, b) => a + b) / _fps.length;
        _log(
          'FPS: promedio ${avg.toStringAsFixed(1)}, '
          'el 5 % más bajo ${s.isEmpty ? 0 : s[s.length ~/ 20].toStringAsFixed(1)}.',
        );
        _write('estado.txt', 'fin');
        return false;
    }
    return true;
  }

  double _clock = 0, _at = 0, _wait = 0, _waitLog = 0;
  int _phase = 0, _party = 0;
  bool _offered = false;
  vm.Vector3? _eye, _look, _spot, _dir, _lastPos;
  void Function(double dt)? _hook;
  String? _key;
  double _speedSum = 0, _speedN = 0;
  final _fps = <double>[];

  SpeciesDef get _sp => speciesByNumber(species)!;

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
        } else {
          game.followOverride(null, null, 0);
        }
      };
      game.onBuildFrame = _hook;
    }
    final w = game.flightWorld;
    final r = game.localState.rider;
    final key = _key;
    final wild = key == null ? null : cc.debugWild(key);
    final t = _clock - _at;
    if (_clock > 14) _fps.add(game.fps.value);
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
        _stand(w, r, _spot!, _dir!);
        // El Códice: dos raras vistas y sin conocer (la pista).
        cc.codex.markSeen(2, at: const [0, 0, 0], day: 1);
        cc.codex.markSeen(4, at: const [0, 0, 0], day: 1);
        cc.codex.tameIntroSeen = true;
        _next(1);
      case 1:
        _stand(w, r, _spot!, _dir!);
        if (t < 2) return true;
        final at = (_spot! + _dir! * 3.2).normalized();
        _key = cc.debugSpawnWild(_sp, at * w.surfaceRadius(at), seed: 6868);
        cc.debugSetTrust(_key!, 25);
        camp.debugHold('baya', 5);
        game.crouchHeld = true;
        _log(
          'Salvaje: ${_sp.name} (#$species), pide '
          '${TameDiet.favoriteLabel(_sp)}.',
        );
        _next(2);
      case 2:
        // Agachado, la baya en la mano: la huele y no la quiere.
        _stand(w, r, _spot!, _dir!);
        if (wild != null) _frame(r, wild.center);
        if (t < 2.5) return true;
        if (!_offered) {
          _offered = true;
          final ok = cc.offerFood(Food.berries, 'baya');
          _log(
            'Bayas: ${ok ? 'las come' : 'las huele y no las quiere'} '
            '(confianza ${wild?.trust.toStringAsFixed(1)}).',
          );
        }
        if (t > 3.2) _shot('01_la_huele_y_no_la_quiere');
        if (t < 4.5) return true;
        camp.debugHold('trigo_dorado', 5);
        _next(3);
      case 3:
        _stand(w, r, _spot!, _dir!);
        if (wild != null) _frame(r, wild.center);
        if (t > 1.2) _shot('02_ofrece_trigo');
        if (t < 2) return true;
        final before = wild?.trust ?? 0;
        final ok = cc.offerFood(Food.seeds, 'trigo_dorado');
        _log(
          'Trigo dorado: ${ok ? 'lo come' : 'no lo come'} '
          '(confianza ${before.toStringAsFixed(1)} → '
          '${cc.debugWild(key!)?.trust.toStringAsFixed(1)}).',
        );
        if (!ok) return _fail('No comió el trigo.');
        _next(4);
      case 4:
        if (wild != null) _frame(r, wild.center);
        if (t > 0.6) _shot('03_le_encanta');
        if (t < 2) return true;
        game.crouchHeld = false;
        cc.toggleCodex();
        cc.turnPage(1);
        _next(5);
      case 5:
        if (t > 1.5) _shot('04_codice_pista');
        if (t < 2.5) return true;
        cc.toggleCodex();
        _party = cc.party.party.length;
        cc.debugSetTrust(key!, TrustRules.tameAt + 2);
        _next(6);
      case 6:
        // A su lado y H: domado.
        if (wild == null) return _fail('Se fue.');
        final up = wild.center.normalized();
        var to = wild.center - r.position;
        to -= up * to.dot(up);
        _stand(
          w,
          r,
          r.position + to.normalized() * math.max(0, wild.gap - 1),
          to.normalized(),
        );
        if (t < 1) return true;
        cc.setBondHeld(true);
        if (cc.party.party.length > _party) {
          cc.setBondHeld(false);
          _key = null;
          _log('Domado.');
          _next(7);
        } else if (t > 10) {
          return _fail('No se domó con H.');
        }
      case 7:
        if (t < 2) return true;
        cc.debugSummon(cc.party.party.length - 1);
        _next(8);
      case 8:
        if (t < 3) return true;
        _eye = _look = null;
        cc.debugMount();
        if (!cc.riding) {
          if (t > 8) return _fail('No se pudo montar.');
          return true;
        }
        _log(
          'Montado: estamina ${game.mountStamina.value.round()} / '
          '${game.mountStamina.max.round()}.',
        );
        _next(9);
      case 9:
        // Al paso sin Shift: la rapidez normal.
        _drive(game, r, boost: false);
        if (t > 1.5) _measure(r, dt);
        if (t < 3.5) return true;
        _log('Al paso (sin Shift): ${_avg()} u/s.');
        _next(10);
      case 10:
        // Galope con Shift: gasta.
        _drive(game, r, boost: true);
        if (t > 0.8 && t < 2.4) _measure(r, dt);
        if (t > 2.0) _shot('05_galope_gasta_estamina');
        if (t > 2.4 && _speedN > 0) {
          _log(
            'Galope (con estamina): ${_avg()} u/s, '
            'estamina ${game.mountStamina.value.round()}.',
          );
        }
        if (!game.mountStamina.exhausted) {
          if (t > 12) return _fail('No se vació la estamina.');
          return true;
        }
        _log('Vacía a los ${t.toStringAsFixed(1)} s de galope.');
        _next(11);
      case 11:
        // Shift sostenido sin estamina: sigue a su rapidez normal.
        _drive(game, r, boost: true);
        // Tras 1 s casi no queda impulso del galope (a los ~2 s vuelve el
        // boost: recargó 20).
        if (t > 1.0 && t < 1.95) _measure(r, dt);
        if (t > 0.9) _shot('06_sin_estamina_sigue_normal');
        if (t < 1.95) return true;
        _log(
          'Shift sin estamina: ${_avg()} u/s (parpadea: '
          '${game.mountStaminaHud.value?.exhausted}).',
        );
        _next(12);
      case 12:
        // Un plato de estamina para la montura: más máxima y recarga.
        _drive(game, r, boost: false);
        if (!_offered) {
          _offered = true;
          final dish = Dishes.all.firstWhere((d) => d.id == 'pescado_asado');
          game.creatureMeals.mount.eat(dish, creature: true);
          game.mountStamina.eat();
          _log(
            'Pescado asado: estamina +'
            '${(game.creatureMeals.mountStaminaBonus * 100).round()} % '
            'por un rato; un bocado recarga 30.',
          );
        }
        if (t < 8) return true;
        _log(
          'Con comida: máxima ${game.mountStamina.max.round()}, '
          'estamina ${game.mountStamina.value.round()}.',
        );
        _next(13);
      case 13:
        _drive(game, r, boost: true);
        if (t > 1.6) _shot('07_estamina_con_comida');
        if (t < 2.2) return true;
        _drive(game, r, boost: false, stop: true);
        final s = [..._fps]..sort();
        final avg = _fps.isEmpty
            ? 0
            : _fps.reduce((a, b) => a + b) / _fps.length;
        _log(
          'FPS: promedio ${avg.toStringAsFixed(1)}, '
          'el 5 % más bajo ${s.isEmpty ? 0 : s[s.length ~/ 20].toStringAsFixed(1)}.',
        );
        _log('Fin.');
        _write('estado.txt', 'fin');
        return false;
    }
    return true;
  }

  void _drive(
    WorldGame game,
    FlightState r, {
    required bool boost,
    bool stop = false,
  }) {
    // Por el camino medido sin agua ([_dir]), no hacia donde mira.
    final up = r.position.normalized();
    final f = _dir! - up * _dir!.dot(up);
    game
      ..debugBoost = boost && !stop
      ..debugWalk = stop ? null : f.normalized();
  }

  void _measure(FlightState r, double dt) {
    final p = r.position.clone();
    final last = _lastPos;
    _lastPos = p;
    if (last == null || dt <= 0) return;
    _speedSum += p.distanceTo(last) / dt;
    _speedN++;
  }

  String _avg() {
    final v = _speedN == 0 ? 0 : _speedSum / _speedN;
    _speedSum = 0;
    _speedN = 0;
    _lastPos = null;
    return v.toStringAsFixed(2);
  }

  void _next(int phase) {
    _phase = phase;
    _at = _clock;
    _lastPos = null;
    _offered = false;
  }

  /// Cámara sobre el hombro: la mano con la comida y la salvaje delante.
  void _frame(FlightState r, vm.Vector3 wild) {
    final up = r.position.normalized();
    var along = wild - r.position;
    along -= up * along.dot(up);
    final dir = along.normalized();
    final side = up.cross(dir)..normalize();
    _eye = r.position - dir * 0.9 - side * 0.45 + up * 0.35;
    _look = r.position + along * 0.6 + up * 0.15;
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

  /// Un llano cerca de [from]: 120 u por delante sin agua y la tierra a
  /// ±1,2 u (para galopar sin meterse en un lago).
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
          for (var x = -6.0; x <= 120 && worst <= 1.2; x += 3) {
            for (final y in [-5.0, 0.0, 5.0]) {
              final q = (up * h0 + dir * x + side * y).normalized();
              worst = w.isWater(q)
                  ? 99
                  : math.max(worst, (w.surfaceRadius(q) - h0).abs());
            }
          }
          if (worst <= 1.2) return (up * h0, dir);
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
