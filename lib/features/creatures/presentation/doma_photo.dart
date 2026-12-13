import 'dart:async';
import 'dart:io';
import 'dart:math' as math;
import 'dart:ui' as ui;

import 'package:flutter/scheduler.dart';

import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import '../../world/presentation/world_game.dart';
import '../../wildlife/domain/pond_life.dart';
import '../../wildlife/presentation/wild_ambient.dart';
import '../domain/creature_family.dart';
import '../domain/trust.dart';
import 'air_bubble_view.dart';
import 'creature_controller.dart';
import 'cuerpos_photo.dart';
import 'doma_clara_photo.dart';
import 'rider_photo.dart';

/// `--foto-doma <carpeta>` (`criaturas.md` §6.1.1): con `--prueba`, va
/// al agua con patos más cercana y los fotografía junto al viajero;
/// luego, en agua honda, pone una acuática salvaje (el Guardián de la
/// bahía, #027), se le acerca nadando despacio, le da peces, mantiene H
/// hasta domarla y la saca con V. Cada vista se anuncia en `estado.txt`
/// (para la captura de afuera) y lo medido va a `medidas.txt`.
class DomaPhoto {
  DomaPhoto._();

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? dir;

  /// La especie que se doma (por número del Códice).
  static int species = 27;

  /// `--jinete 40,42,87,27`: en vez de la doma, el jinete montado en esas
  /// especies ([RiderPhoto], `criaturas.md` §7.3.7–§7.3.8).
  static List<int>? riders;

  static DomaPhoto? _run;

  /// Arranca el recorrido (con su propio reloj: no engancha otro código).
  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = DomaPhoto._();
    final rider = riders == null ? null : RiderPhoto(dir!, riders!);
    final clara = DomaClaraPhoto.on ? DomaClaraPhoto(dir!) : null;
    final cuerpos = CuerposPhoto.on ? CuerposPhoto(dir!) : null;
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      final step = dt.clamp(0.0, 0.1);
      final going =
          cuerpos?.tick(step) ??
          clara?.tick(step) ??
          rider?.tick(step) ??
          run._tick(step);
      if (!going) t.cancel();
    });
  }

  double _clock = 0, _at = 0, _fedAt = -100, _logAt = 0;
  int _phase = 0;
  void Function(double dt)? _hook;
  vm.Vector3? _eye, _look;

  /// Dónde flota el viajero (sobre el agua) y hacia dónde mira.
  vm.Vector3? _spot, _toward;
  String? _key;
  vm.Vector3? _duck;
  bool _duckLogged = false;
  bool _timed = false;
  int _partyBefore = 0;

  bool _tick(double dt) {
    final cc = CreatureController.live;
    if (cc == null) return true;
    final game = cc.game;
    if (!game.loadTimes.containsKey('shaders')) return true;
    _clock += dt;
    // Encima de lo que haya en `onBuildFrame` (la obra pone su cámara en
    // cada paso y se engancha tarde): si alguien lo cambió, de nuevo.
    if (!_timed) {
      _timed = true;
      SchedulerBinding.instance.addTimingsCallback(_onTimings);
    }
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
    final rider = game.localState.rider;
    switch (_phase) {
      case 0:
        if (_clock < 12 || game.localState.mounted) return true;
        // En 3.ª persona: en 1.ª no se dibuja el viajero.
        if (game.firstPersonAmount > 0.01) {
          game.zoom(40);
          return true;
        }
        final amb = WildAmbient.live;
        final ducks = amb?.duckWaterNear(rider.position, 900);
        if (ducks == null) {
          _log('Sin patos a < 900 u del inicio: salto a la doma.');
          _phase = 3;
          return true;
        }
        final up = ducks.normalized();
        final t = _tangent(up);
        _spot = _onWater(w, ducks + t * 1.4);
        _toward = -t;
        _log(
          'Patos a ${ducks.distanceTo(rider.position).toStringAsFixed(0)} u '
          'del inicio. Largo del pato: ${Duck.size} u; viajero ~0,49 u.',
        );
        _phase = 1;
        _at = _clock;
      case 1:
        _float(game, speed: 0);
        if (_clock - _at < 7) return true;
        final spots = WildAmbient.live?.duckSpots ?? const [];
        if (spots.isEmpty) {
          if (_clock - _at > 20) {
            _log('No aparecieron patos.');
            _phase = 3;
          }
          return true;
        }
        final me = rider.position;
        var near = spots.first;
        for (final p in spots) {
          if (p.distanceTo(me) < near.distanceTo(me)) near = p;
        }
        // Junto al pato (~3,4 u: más cerca se aleja nadando), mirándolo; la
        // cámara de costado.
        final up = near.normalized();
        var away = me - near;
        away -= up * away.dot(up);
        if (away.length2 < 1e-8) away = _tangent(up);
        away.normalize();
        _spot = _onWater(w, near + away * 3.4);
        _toward = -away;
        _duck = near;
        _log('Pato a 3,4 u del viajero (${spots.length} patos).');
        _phase = 2;
        _at = _clock;
      case 2:
        _float(game, speed: 0);
        final me = rider.position;
        final spots = WildAmbient.live?.duckSpots ?? const [];
        for (final p in spots) {
          if (p.distanceTo(me) < _duck!.distanceTo(me)) _duck = p;
        }
        final up = me.normalized();
        final mid = (me + _duck!) * 0.5;
        var side = (_duck! - me).cross(up);
        if (side.length2 < 1e-8) side = _tangent(up);
        side.normalize();
        final apart = _duck!.distanceTo(me);
        _eye = mid + side * (1.2 + 1.1 * apart) + up * (0.4 + 0.15 * apart);
        _look = mid + up * 0.15;
        if (_clock - _at > 2) {
          _shot('patos_junto_al_viajero');
          if (_lastShot == 'patos_junto_al_viajero' && !_duckLogged) {
            _duckLogged = true;
            _log(
              'Pato a ${_duck!.distanceTo(me).toStringAsFixed(2)} u al '
              'sacar la foto; cámara a ${_eye!.distanceTo(me).toStringAsFixed(1)} '
              'u del viajero y a ${[for (final p in spots) _eye!.distanceTo(p).toStringAsFixed(1)].join(', ')} '
              'u de los patos.',
            );
          }
        }
        if (_clock - _at > 3.5) {
          _eye = _look = null;
          game.followOverride(null, null, 0);
          _phase = 3;
        }
      case 3:
        // Agua honda (≥ 2,5 u) cerca: la acuática a media agua.
        final from = rider.position;
        final deep = _deepWater(w, from, 3.5);
        _anchor = deep;
        if (deep == null) {
          _log('Sin agua honda a < 1500 u.');
          _write('estado.txt', 'fin');
          return false;
        }
        final up = deep.normalized();
        final t = _tangent(up);
        _toward = t;
        final sp = codexSpecies.firstWhere((s) => s.number == species);
        final away = (deep + t * 10).normalized();
        final floor = w.floorRadius(away), surf = w.surfaceRadius(away);
        if (!w.isWater(away) || surf - floor < 2) {
          return _fail('El punto de la criatura no es hondo.');
        }
        _spot = _onWater(w, deep);
        _float(game, speed: 0);
        final at = away * (floor + 0.5 * (surf - floor));
        _key = cc.debugSpawnWild(sp, at);
        _partyBefore = cc.party.party.length;
        _log(
          '${sp.name} (#${sp.number}, ${sp.aquatic ? 'acuática' : 'no '
                    'acuática'}) a media agua, ${(surf - floor).toStringAsFixed(1)} u '
          'de hondo; el viajero a 10 u, nadando.',
        );
        _phase = 4;
        _at = _clock;
      case 4:
        // Se acerca nadando despacio (como el jugador) hasta ~4 u.
        final wild = cc.debugWild(_key!);
        if (wild == null) return _fail('La criatura se fue.');
        final gap = wild.gap;
        _approach(game, wild.center, gap > 4 ? 1.2 : 0, dt);
        _frame(game, wild.center);
        _every('acercándose', wild);
        if (gap < 5 && _clock - _at > 4) {
          _shot('pista');
          _phase = 5;
          _at = _clock;
        }
        if (_clock - _at > 40) return _fail('No llegó a 5 u.');
      case 5:
        // Peces cada 10,5 s (la regla) y quieto a su lado.
        final wild = cc.debugWild(_key!);
        if (wild == null) return _fail('La criatura se fue.');
        _approach(game, wild.center, 0, dt);
        _frame(game, wild.center);
        _every('confianza', wild);
        if (_clock - _fedAt > 10.5 && _clock - _at > 1.5) {
          final ok = cc.offerFood(Food.fish);
          _fedAt = _clock;
          _log(
            'Pez: ${ok ? 'lo comió' : 'no lo tomó'} '
            '(confianza ${cc.debugWild(_key!)!.trust.toStringAsFixed(0)}).',
          );
        }
        if (wild.trust >= TrustRules.tameAt) {
          _log('3 corazones a los ${(_clock - _at).toStringAsFixed(0)} s.');
          _phase = 6;
          _at = _clock;
        }
        if (_clock - _at > 90) return _fail('No llegó a 3 corazones.');
      case 6:
        final wild = cc.debugWild(_key!);
        if (wild == null) return _fail('La criatura se fue.');
        _approach(game, wild.center, 0, dt);
        _frame(game, wild.center);
        if (_clock - _at > 1.5) {
          _shot('corazones');
          _phase = 7;
          _at = _clock;
        }
      case 7:
        // Mantén H: se acerca nadando hasta su alcance.
        final wild = cc.debugWild(_key!);
        if (wild != null) {
          _approach(
            game,
            wild.center,
            wild.gap > TrustRules.bondReach - 0.6 ? 1.0 : 0,
            dt,
          );
          _frame(game, wild.center);
          _every('mantén H', wild);
        }
        cc.setBondHeld(true);
        if (cc.party.party.length > _partyBefore) {
          cc.setBondHeld(false);
          _log('Domada a los ${(_clock - _at).toStringAsFixed(1)} s de H.');
          _phase = 8;
          _at = _clock;
        }
        if (_clock - _at > 30) return _fail('H no la domó en 30 s.');
      case 8:
        _float(game, speed: 0);
        if (_clock - _at > 0.35) _shot('domada');
        if (_clock - _at > 4) {
          cc.debugSummon(cc.party.party.length - 1);
          _log(
            'V: afuera ${cc.party.out?.name ?? 'nadie'} '
            '(${cc.hud.value?.line ?? ''}).',
          );
          _phase = 9;
          _at = _clock;
        }
      case 9:
        _float(game, speed: 0);
        if (_clock - _at > 0.4) _shot('invocando');
        if (_clock - _at > 4) {
          _shot('invocada');
          _phase = 10;
          _at = _clock;
        }
      case 10:
        // Montada (E a su lado) y a bucear con C (§18.6).
        if (_clock - _at < 1.5) return true;
        _eye = _look = null;
        game.followOverride(null, null, 0);
        cc.debugMount();
        if (!cc.riding) return _fail('No se pudo montar.');
        _log('Montado en ${cc.party.out?.name}.');
        _phase = 11;
        _at = _clock;
      case 11:
        // C mantenida: baja hasta el fondo de la bahía y se queda.
        final r = game.localState.rider;
        final up = r.position.normalized();
        final depth = game.flightWorld.surfaceRadius(up) - r.position.length;
        game.crouchHeld = _clock - _at > 1;
        _steer(game);
        if (r.isDiving && _divedAt == null) {
          _divedAt = _clock;
          _log('Bajo el agua a los ${(_clock - _at).toStringAsFixed(1)} s.');
        }
        final at = _divedAt;
        // Adentro de la burbuja, detrás y arriba del jinete.
        if (at != null && _clock - at > 2) {
          final f = r.forward - up * r.forward.dot(up);
          if (f.length2 > 1e-8) f.normalize();
          final rad = cc.bubble.radius;
          _eye = r.position - f * (0.55 * rad) + up * (0.35 * rad);
          _look = r.position + f * 1.5;
        }
        if (at != null && _clock - at > 3) _shot('buceando_montado');
        if (at != null && _clock - at > 4) {
          final b = cc.bubble;
          _log(
            'Burbuja: radio ${b.radius.toStringAsFixed(2)} u, '
            'fundido ${b.fade.toStringAsFixed(2)}, hondo '
            '${depth.toStringAsFixed(2)} u.',
          );
          // De costado, fuera de la burbuja.
          final side = _tangent(up);
          _eye = b.center + side * (b.radius + 2.5) + up * 0.6;
          _look = b.center.clone();
          _phase = 12;
          _at = _clock;
        }
        if (_clock - _at > 25) return _fail('No buceó.');
      case 12:
        _holdDepth(game);
        if (_clock - _at > 1.5) _shot('burbuja_de_lado');
        // Control: la misma vista con la burbuja en alfa 0.
        AirBubbleView.debugZeroAlpha = _clock - _at > 2.2 && _clock - _at < 3;
        if (_clock - _at > 2.7) _shot('control_alfa_cero');
        if (_clock - _at > 3.2) {
          // Raster con la burbuja (vista de montar) y sin ella.
          _eye = _look = null;
          game.followOverride(null, null, 0);
          _ms = [];
          _phase = 13;
          _at = _clock;
        }
      case 13:
        _holdDepth(game);
        if (_clock - _at > 5) {
          _logMs('con burbuja (cámara de montar)');
          AirBubbleView.debugHidden = true;
          _ms = [];
          _phase = 14;
          _at = _clock;
        }
      case 14:
        _holdDepth(game);
        if (_clock - _at > 5) {
          _logMs('sin burbuja (misma vista)');
          AirBubbleView.debugHidden = false;
          game.crouchHeld = false;
          _phase = 15;
          _at = _clock;
        }
      case 15:
        // A la superficie: la burbuja se apaga con fundido.
        final r = game.localState.rider;
        if (!r.isDiving && _surfacedAt == null) _surfacedAt = _clock;
        final at = _surfacedAt;
        if (at != null && _clock - at > 0.25) _shot('saliendo');
        if (at != null && _clock - at > 2) {
          _log(
            'Burbuja al salir: fundido ${cc.bubble.fade.toStringAsFixed(2)}.',
          );
          _phase = 16;
          _at = _clock;
          _vMax = 0;
        }
        if (_clock - _at > 30) return _fail('No salió a la superficie.');
      case 16:
        // Vueltas nadando montado, a toda rapidez (§7.3.6).
        final r = game.localState.rider;
        final up = r.position.normalized();
        game
          ..debugBoost = true
          ..debugWalk = _circle(r.position, up);
        _ride(game, cc);
        if (_clock - _at > 4) _shot('nadando_montado');
        if (_clock - _at > 6) {
          final side = up.cross(r.forward)..normalize();
          _eye = r.position + side * 6 + up * 1.6 - r.forward * 1.5;
          _look = r.position + r.forward * 1.5;
        }
        if (_clock - _at > 7.5) _shot('nadando_de_lado');
        if (_clock - _at > 9) {
          _eye = _look = null;
          game.followOverride(null, null, 0);
          _logRide('Vueltas (9 s, con Shift)');
          final shore = _nearestLand(game.flightWorld, r.position, 260);
          if (shore == null) return _fail('Sin orilla a < 260 u.');
          _shore = shore;
          _log(
            'Orilla a ${shore.distanceTo(r.position).toStringAsFixed(0)} u: '
            'a toda rapidez hacia ella.',
          );
          _out = 0;
          _vMax = 0;
          _phase = 17;
          _at = _clock;
        }
      case 17:
        // Derecho a la playa: debe frenar en la orilla sin salir.
        final r = game.localState.rider;
        final up = r.position.normalized();
        var to = _shore! - r.position;
        to -= up * to.dot(up);
        final d = to.length;
        game
          ..debugBoost = true
          ..debugWalk = to.normalized();
        _ride(game, cc);
        if (!game.flightWorld.isWater(up)) _out++;
        if (d < 12 && _nearAt == null) _nearAt = _clock;
        final near = _nearAt;
        if (near != null && _clock - near > 4) _shot('contra_la_orilla');
        if (near != null && _clock - near > 5) {
          // De costado, desde el agua.
          final along = up.cross(to.normalized())..normalize();
          _eye = r.position + along * 7 - to.normalized() * 3 + up * 2.2;
          _look = r.position + to.normalized() * 2;
        }
        if (near != null && _clock - near > 6.5) _shot('orilla_de_lado');
        if (near != null && _clock - near > 7) {
          _eye = _look = null;
          game.followOverride(null, null, 0);
          final b = cc.debugRidden;
          final head = b == null
              ? -1.0
              : game.flightWorld.isWater(b.headPosition.normalized())
              ? 1.0
              : 0.0;
          _log(
            'Contra la orilla: a ${d.toStringAsFixed(1)} u del punto de '
            'tierra, rapidez ${r.speed.toStringAsFixed(2)} u/s, '
            '${_out == 0 ? 'nunca salió del agua' : 'SALIÓ $_out cuadros'}, '
            'cabeza ${head == 1
                ? 'en el agua'
                : head == 0
                ? 'EN TIERRA'
                : '?'}.',
          );
          _slideFrom = r.position.clone();
          _phase = 18;
          _at = _clock;
        }
        if (_clock - _at > 60) return _fail('No llegó a la orilla.');
      case 18:
        // En diagonal: se desliza a lo largo de la orilla.
        final r = game.localState.rider;
        final up = r.position.normalized();
        // La dirección se fija al empezar (si no, mirando a un punto fijo
        // de la orilla, al deslizarse empuja cada vez más de frente).
        if (_slideDir == null) {
          var to = _shore! - r.position;
          to -= up * to.dot(up);
          to.normalize();
          final along = up.cross(to)..normalize();
          _slideDir = (to + along).normalized();
        }
        final dir = _slideDir! - up * _slideDir!.dot(up);
        game
          ..debugBoost = true
          ..debugWalk = dir.normalized();
        _ride(game, cc);
        if (!game.flightWorld.isWater(up)) _out++;
        if (_clock - _at > 3) _shot('deslizando_por_la_orilla');
        if (_clock - _at > 5) {
          game
            ..debugWalk = null
            ..debugBoost = false;
          _log(
            'En diagonal 5 s: se deslizó '
            '${r.position.distanceTo(_slideFrom!).toStringAsFixed(1)} u, '
            '${_out == 0 ? 'nunca salió del agua' : 'SALIÓ $_out cuadros'}.',
          );
          _write('estado.txt', 'fin');
          _log('Fin.');
          return false;
        }
    }
    return true;
  }

  vm.Vector3? _shore, _slideFrom, _slideDir;
  double? _nearAt;
  int _out = 0;
  double _vMax = 0, _shiftMax = 0, _headSum = 0;
  int _headN = 0;

  /// Tangente a un círculo de 9 u alrededor del agua honda.
  vm.Vector3 _circle(vm.Vector3 p, vm.Vector3 up) {
    var to = _anchor! - p;
    to -= up * to.dot(up);
    final d = to.length;
    if (d < 1e-6) return _tangent(up);
    to.scale(1 / d);
    final side = up.cross(to);
    return (side + to * ((d - 9) / 9).clamp(-0.8, 0.8)).normalized();
  }

  /// Rapidez, cuánto se corre lo dibujado y de la silla a la cabeza.
  void _ride(WorldGame game, CreatureController cc) {
    final r = game.localState.rider;
    _vMax = math.max(_vMax, r.speed.abs());
    _shiftMax = math.max(_shiftMax, game.creatureSeatShift.length);
    final b = cc.debugRidden;
    if (b != null) {
      _headSum += b.headPosition.distanceTo(r.position);
      _headN++;
    }
  }

  void _logRide(String what) {
    _log(
      '$what: rapidez máx ${_vMax.toStringAsFixed(2)} u/s, jinete corrido '
      'hasta ${_shiftMax.toStringAsFixed(2)} u de la física, cabeza a '
      '${(_headSum / math.max(1, _headN)).toStringAsFixed(2)} u del jinete.',
    );
    _shiftMax = 0;
    _headSum = 0;
    _headN = 0;
  }

  /// El punto de tierra más cerca de [from] (en anillos de 3 u).
  vm.Vector3? _nearestLand(FlightWorld w, vm.Vector3 from, double most) {
    final up = from.normalized();
    final t = _tangent(up), b = up.cross(t)..normalize();
    for (var r = 3.0; r < most; r += 3) {
      final n = math.max(8, (2 * math.pi * r / 3).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = (from + t * (r * math.cos(a)) + b * (r * math.sin(a)))
            .normalized();
        if (!w.isWater(p)) return p * w.surfaceRadius(p);
      }
    }
    return null;
  }

  double? _divedAt, _surfacedAt;
  vm.Vector3? _anchor;
  List<double>? _ms;

  /// Sigue con C mantenida (sin C la flotación la sube y deja de
  /// bucear) y la dirige en círculo alrededor del agua honda: buceando
  /// nada sin parar, como el jugador que gira con el mouse.
  void _holdDepth(WorldGame game) {
    game.crouchHeld = true;
    _steer(game);
  }

  void _steer(WorldGame game) {
    final r = game.localState.rider;
    final up = r.position.normalized();
    var to = _anchor! - r.position;
    to -= up * to.dot(up);
    final d = to.length;
    if (d < 1e-6) return;
    to.scale(1 / d);
    final side = up.cross(to);
    final want = d > 7 ? to : (side * 0.8 + to * (0.6 * d / 7));
    if (want.length2 < 1e-8) return;
    r.forward = want.normalized();
  }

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
    _log(
      '$name · raster ${avg.toStringAsFixed(2)} ms (p95 '
      '${p95.toStringAsFixed(2)}) · ${ms.length} cuadros',
    );
  }

  bool _fail(String why) {
    _log(why);
    _write('estado.txt', 'fin');
    return false;
  }

  void _every(
    String what,
    ({vm.Vector3 center, double trust, bool tamed, double gap}) w,
  ) {
    if (_clock - _logAt < 1) return;
    _logAt = _clock;
    _log(
      '  $what: borde a ${w.gap.toStringAsFixed(2)} u, confianza '
      '${w.trust.toStringAsFixed(1)}',
    );
  }

  /// Quieto en [_spot] sobre el agua, mirando [_toward].
  void _float(WorldGame game, {required double speed}) {
    final rider = game.localState.rider;
    final up = _spot!.normalized();
    rider.position.setFrom(_onWater(game.flightWorld, _spot!));
    final f = _toward! - up * _toward!.dot(up);
    if (f.length2 > 1e-8) rider.forward = f.normalized();
    rider
      ..speed = speed
      ..mode = MotionMode.grounded;
  }

  /// Nada hacia [target] a [speed] u/s (en planta), sobre el agua.
  void _approach(WorldGame game, vm.Vector3 target, double speed, double dt) {
    final up = _spot!.normalized();
    var to = target - _spot!;
    to -= up * to.dot(up);
    if (to.length2 > 1e-8) {
      _toward = to.normalized();
      if (speed > 0) _spot = _spot! + _toward! * (speed * dt);
    }
    _float(game, speed: speed);
  }

  /// Tercera persona: detrás y arriba del viajero, mirando entre él y la
  /// criatura.
  void _frame(WorldGame game, vm.Vector3 target) {
    final me = game.localState.rider.position;
    final up = me.normalized();
    final mid = me * 0.45 + target * 0.55;
    var back = me - target;
    back -= up * back.dot(up);
    if (back.length2 < 1e-8) back = _tangent(up);
    back.normalize();
    final side = up.cross(back)..normalize();
    _eye = me + back * 2.6 + side * 1.1 + up * 1.4;
    _look = mid + up * 0.3;
  }

  vm.Vector3 _onWater(FlightWorld w, vm.Vector3 p) {
    final d = p.normalized();
    return d * (w.surfaceRadius(d) + 0.12);
  }

  /// El punto de agua con ≥ [depth] u de hondo más cerca de [from].
  vm.Vector3? _deepWater(FlightWorld w, vm.Vector3 from, double depth) {
    final up = from.normalized();
    final t = _tangent(up), b = up.cross(t)..normalize();
    for (var r = 0.0; r < 1500; r += 12) {
      final n = math.max(1, (2 * math.pi * r / 12).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = (from + t * (r * math.cos(a)) + b * (r * math.sin(a)))
            .normalized();
        if (!w.isWater(p)) continue;
        final d = w.surfaceRadius(p) - w.floorRadius(p);
        if (d < depth) continue;
        // Y que alrededor (12 u a los cuatro lados) también sea hondo: la
        // montura buceando nada sin parar y tiene que poder dar vueltas.
        var open = true;
        for (final o in [t, -t, b, -b]) {
          final p2 = (p * w.surfaceRadius(p) + o * 12).normalized();
          if (!w.isWater(p2) ||
              w.surfaceRadius(p2) - w.floorRadius(p2) < depth * 0.7) {
            open = false;
            break;
          }
        }
        if (!open) continue;
        return p * w.surfaceRadius(p);
      }
    }
    return null;
  }

  static vm.Vector3 _tangent(vm.Vector3 up) =>
      up.cross(up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0))
        ..normalize();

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
