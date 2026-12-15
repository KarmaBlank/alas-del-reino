import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../creatures/domain/companion.dart';
import '../../creatures/domain/creature_family.dart';
import '../../creatures/domain/creature_genome.dart';
import '../../creatures/presentation/creature_controller.dart';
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
/// persona. Después pesca montado en el Guardián de la bahía (#027,
/// §4.2.11): pelea en 3.ª persona, espera meciéndose, avanza (guarda la
/// caña) y bucea (también). Cada vista se anuncia en `estado.txt` (el
/// script de afuera saca la foto) y lo medido va a `medidas.txt`.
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
    // El sedal flojo (§4.2.14): el pez descansa, poca tensión.
    ('0_sedal_flojo', 0.0, 0.1, false),
    ('1_izquierda_baja', -1.0, 0.25, false),
    ('2_centro_baja', 0.0, 0.25, false),
    ('3_derecha_baja', 1.0, 0.25, false),
    ('4_izquierda_alta', -1.0, 0.92, false),
    ('5_centro_alta', 0.0, 0.92, false),
    ('6_derecha_alta', 1.0, 0.92, false),
    // El cruce: viene de la derecha; la foto sale al pasar de largo.
    ('7_cruce_a_la_izquierda', -1.0, 0.92, false),
    // Pesca v3 (§4.2.15): el pez tira de lado con poca tensión y el
    // sedal va recto; flojo con viento (el pez descansa).
    ('p3_tenso_de_lado', 1.0, 0.4, false),
    ('p3_flojo_con_viento', 0.0, 0.1, false),
    // El pez pelea solo cerca de la orilla: nunca pisa tierra.
    ('p3_pez_cerca_orilla', 0.0, 0.5, false),
    ('8_1a_izquierda_alta', -1.0, 0.92, true),
    ('9_1a_derecha_alta', 1.0, 0.92, true),
  ];

  static const _hold = 1.6;

  /// Lo que espera tras la foto antes de cambiar de vista: la captura
  /// llega unos cuadros tarde y si no salía la vista siguiente.
  static const _settle = 0.6;

  /// Las vistas del sedal flojo duran más: se mide cuánto se mece el
  /// medio del sedal desde [_swayFrom] s (§4.2.15).
  static const _swayHold = 3.4, _swayFrom = 0.4;
  static bool _loose(String name) =>
      name.startsWith('0_') || name.contains('flojo');
  vm.Vector3? _swayRef;
  double _swayMax = 0;
  bool _brought = false;
  double _lastP3Log = 0;
  bool _swayLogged = false;
  bool _calmLogged = false;
  bool _placed = false;
  double _shotT = 0;

  /// Cuánta agua le queda al pez hasta la orilla: de lado o hacia el
  /// jugador (u, hasta 2).
  double _nearShore(FishingMinigame g) {
    final can = g.canSwim;
    if (can == null) return 2;
    var back = 2.0;
    for (var k = 1; k <= 8; k++) {
      if (!can(g.distance - 0.25 * k, g.lateral)) {
        back = 0.25 * (k - 1);
        break;
      }
    }
    return math.min(back, math.min(g.room(-1), g.room(1)));
  }
  double _swayLo = 1e9, _swayHi = -1e9;
  int _onLand = 0, _fightTicks = 0;

  /// Cuánto cuelga y cuánto hilo sobra esperando (para el registro).
  void _logLoose(String name, WildController wild, WorldGame game) {
    _log('$name: a ${wild.debugLineLength.toStringAsFixed(1)} u, cuelga '
        '${wild.debugLineSag.toStringAsFixed(3)} u, sobra '
        '${wild.debugLineSlack.toStringAsFixed(3)} u de hilo (viento '
        '${game.weather?.wind.strength.toStringAsFixed(2)}).');
  }

  /// El medio del sedal respecto de la recta de la punta al corcho: lo
  /// que se mece el sedal, sin lo que se mueve el corcho con el pez.
  void _sway(WildController wild, double t) {
    final m = wild.debugLineOffset;
    if (m == null) return;
    if (t < _swayFrom) {
      _swayRef = null;
      _swayMax = 0;
      return;
    }
    final r = _swayRef ??= m.clone();
    _swayMax = math.max(_swayMax, m.distanceTo(r));
  }

  double _clock = 0, _at = 0;
  int _phase = 0, _view = 0;
  bool _leftFirst = false;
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
        // A 3.ª persona con el acercamiento de siempre (no el tope: así
        // la ve quien pesca; `zoom(40)` repetido la alejaba al máximo).
        if (game.firstPersonAmount > 0.01) {
          if (!_leftFirst) {
            _leftFirst = true;
            game.zoom(1);
          }
          return true;
        }
        if (camp.hudVisible.value) camp.hudVisible.value = false;
        // Pies en seco (§4.2.15): antes salía una lengua de arena a ras
        // del mar, con agua detrás; las olas la tapaban y se veía parado
        // sobre el agua. De más exigente a menos.
        (vm.Vector3, vm.Vector3)? shore;
        for (final (dry, deep, from) in const [
          (0.25, 1.2, 1.5),
          (0.2, 0.6, 2.0),
          (0.15, 0.5, 2.5),
        ]) {
          shore = _shore(w, rider.position,
              dry: dry, deep: deep, deepFrom: from);
          if (shore != null) {
            _log('Orilla: pies $dry u sobre el agua, honda $deep u desde '
                '$from u.');
            break;
          }
        }
        if (shore == null) return _fail('Sin orilla con agua honda a < 1500 u.');
        final (at, toWater) = shore;
        final d = at.normalized();
        rider.position.setFrom(d * (w.surfaceRadius(d) + 0.12));
        _log('Orilla: los pies a '
            '${(w.surfaceRadius(d) - w.surfaceRadius((at + toWater * 2.5).normalized())).toStringAsFixed(2)} '
            'u sobre el agua a 2,5 u; en el agua: ${w.isWater(d)}.');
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
        // Espera la picada (la adelanta con un pez de la población, §4.2.15)
        // y clava.
        if (fishing.phase == FishPhase.waiting && fishing.phaseTime > 0.3) {
          wild.debugForceBite();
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
          ..debugTension = tension
          ..debugMood = _loose(name)
              ? FishMood.tired
              : (name == 'p3_tenso_de_lado' ? FishMood.run : null);
        final t = _clock - _at;
        game.weather?.windBaseOverride = name.contains('viento') ? 0.7 : null;
        _sway(wild, t);
        if (first && game.firstPersonAmount < 0.5) {
          game.zoom(-40);
          _at = _clock;
          return true;
        }
        // Toda la pelea: ¿el pez pisó tierra alguna vez? (§4.2.15)
        _fightTicks++;
        if (wild.debugFishOnLand) _onLand++;
        if (name == 'p3_pez_cerca_orilla') {
          // Sin jalar: el pez elige su rumbo. La foto, con él cerca de la
          // orilla (le queda poca agua hacia un lado).
          wild.debugPull = 0;
          if (!_placed) {
            // Que empiece cerca de la orilla: la primera distancia con
            // agua donde le queda poca hacia un lado.
            _placed = true;
            final can = fishing.canSwim;
            final keep = (fishing.distance, fishing.lateral);
            var found = false;
            for (var d = 2.0; d <= 8 && !found; d += 0.25) {
              final lim = 0.5 + 0.35 * d;
              for (var k = 0; k <= 2 * lim / 0.25 && !found; k++) {
                // De a 0,25 u hacia los dos lados: 0, +0,25, −0,25, …
                final l = (k.isOdd ? 1 : -1) * 0.25 * ((k + 1) ~/ 2);
                if (l.abs() > lim) continue;
                fishing
                  ..distance = d
                  ..lateral = l;
                if (can != null &&
                    can(d, l) &&
                    _nearShore(fishing) < 0.75) {
                  found = true;
                }
              }
            }
            if (!found) {
              fishing
                ..distance = keep.$1
                ..lateral = keep.$2;
            }
            _log('$name: empieza a ${fishing.distance.toStringAsFixed(2)} u, '
                'de lado ${fishing.lateral.toStringAsFixed(2)} u '
                '(cerca de la orilla: $found).');
          }
          final room = _nearShore(fishing);
          if (_lastShot == name) {
            if (t > _shotT + _settle) _advance();
          } else if ((t > 0.6 && room < 1.2) || t > 8) {
            _shotT = t;
            _shot(name);
            _measure(name, wild);
            _log('$name: le queda ${room.toStringAsFixed(2)} u de agua hasta '
                'la orilla (de lado o hacia atrás; sin salida: ${fishing.cornered}), a '
                '${fishing.distance.toStringAsFixed(1)} u, de lado '
                '${fishing.lateral.toStringAsFixed(2)} u.');
          }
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
        final done = _loose(name) ? _swayHold : _hold;
        if (t > done + _settle) {
          _advance();
        } else if (t > done && _lastShot != name) {
          _shot(name);
          _measure(name, wild);
          if (_loose(name)) {
            _log('$name: el medio del sedal (respecto de la recta) se mece '
                '${(_swayMax * 100).toStringAsFixed(1)} cm en '
                '${(_swayHold - _swayFrom).toStringAsFixed(1)} s (viento '
                '${game.weather?.wind.strength.toStringAsFixed(2)}).');
          }
        }
      case 4:
        if (_clock - _at > 1) {
          if (_fightTicks > 0) {
            _log('Pelea: el pez pisó tierra en $_onLand de $_fightTicks '
                'cuadros.');
            _fightTicks = 0;
          }
          wild
            ..debugPull = null
            ..debugTension = null;
          fishing.reelIn();
          if (game.firstPersonAmount > 0.01) game.zoom(1);
          game.weather?.windBaseOverride = null;
          _next(5);
        }
      case 5:
        // Pesca v3 (§4.2.15): el sedal flojo esperando, con un lance corto
        // y uno largo; el largo, en calma y con viento fuerte. Sin picada.
        if (_clock - _at > 1) {
          wild.debugNoBite = true;
          game.weather?.windBaseOverride = 0.0;
          wild.debugCast(0.1);
          _next(6);
        }
      case 6:
        final t = _clock - _at;
        if (fishing.phase != FishPhase.waiting) {
          if (t > 3) return _fail('p3: el corcho no quedó esperando (corto).');
          return true;
        }
        if (t > 5) _shot('p3_flojo_corto');
        if (t > 6.5) {
          _logLoose('p3_flojo_corto', wild, game);
          fishing.reelIn();
          _next(8);
        }
      case 8:
        if (_clock - _at > 1.5) {
          wild.debugCast(1.0);
          _swayLo = 1e9;
          _swayHi = -1e9;
          _brought = false;
          _lastP3Log = 0;
          _next(9);
        }
      case 9:
        final t = _clock - _at;
        if (fishing.phase != FishPhase.waiting) {
          if (t > 3) return _fail('p3: el corcho no quedó esperando (largo).');
          return true;
        }
        // Calma hasta los 6 s; viento fuerte (1,0) de 6 a 13 s.
        game.weather?.windBaseOverride = t < 6 ? 0.0 : (t < 13 ? 1.0 : null);
        if (t > 5.5 && t < 6) {
          _shot('p3_flojo_largo_calma');
          if (!_calmLogged) {
            _calmLogged = true;
            _logLoose('p3_flojo_largo_calma', wild, game);
          }
        }
        final side = wild.debugLineSide;
        if (side != null && t > 9 && t < 13) {
          _swayLo = math.min(_swayLo, side);
          _swayHi = math.max(_swayHi, side);
        }
        if (t > 12.5 && t < 13) {
          _shot('p3_flojo_largo_viento');
          if (!_swayLogged) {
            _swayLogged = true;
            _logLoose('p3_flojo_largo_viento', wild, game);
            _log('p3_flojo_largo_viento: el medio del sedal, de lado, entre '
                '${(_swayLo * 100).toStringAsFixed(1)} y '
                '${(_swayHi * 100).toStringAsFixed(1)} cm en 4 s.');
          }
        }
        if (t < 13.5) return true;
        final ap = wild.debugApproaching;
        if (t - _lastP3Log >= 3) {
          _lastP3Log = t;
          _log('p3 ${t.toStringAsFixed(0)} s: ${wild.debugBaitState}.');
        }
        if (ap == null && t > 20 && !_brought) {
          _brought = true;
          _log('p3: ningún pez fue solo en 20 s (a ≤ 4 u: '
              '${wild.debugFishNear(4)}); acerco uno a 2,5 u.');
          final id = wild.debugBringFish(2.5);
          _log('p3: acercado $id; a ≤ 4 u ahora: ${wild.debugFishNear(4)}.');
        }
        if (ap != null && ap.$2 < 1.6 && ap.$2 > 0.5) {
          _shot('p3_pez_al_cebo');
          _log('p3_pez_al_cebo: el pez ${ap.$1} va al corcho a '
              '${ap.$2.toStringAsFixed(2)} u, a los ${t.toStringAsFixed(1)} s; '
              'peces a ≤ 4 u: ${wild.debugFishNear(4)}, a ≤ 20 u: '
              '${wild.debugFishNear(20)}.');
          wild.debugNoBite = false;
          _next(7);
        } else if (t > 50) {
          _log('p3: ningún pez llegó cerca del corcho.');
          wild.debugNoBite = false;
          _next(7);
        }
      case 7:
        // Que pique solo (sin forzar): cuánto tarda y quién.
        final t = _clock - _at;
        if (fishing.phase == FishPhase.bite) {
          _log('p3: picó solo a los ${t.toStringAsFixed(1)} s más, el pez '
              '${wild.debugHookedId} (${fishing.fish?.def.name}, '
              '${fishing.fish?.sizeCm} cm).');
          fishing.reelIn();
          _next(10);
        } else if (fishing.phase != FishPhase.waiting || t > 30) {
          _log('p3: no picó en ${t.toStringAsFixed(1)} s (fase '
              '${fishing.phase.name}).');
          fishing.reelIn();
          _next(10);
        }
      default:
        return _mounted(game, wild, w, rider);
    }
    return true;
  }

  // ── Pescar montado (§4.2.11) ──
  double _bobMin = 1e9, _bobMax = -1e9, _summonAt = 0;

  bool _mounted(WorldGame game, WildController wild, FlightWorld w,
      FlightState rider) {
    final cc = CreatureController.live;
    if (cc == null) return _fail('Sin criaturas.');
    final fishing = wild.fishing;
    final t = _clock - _at;
    switch (_phase) {
      case 10:
        if (game.firstPersonAmount > 0.01) return true;
        final deep = _deepWater(w, rider.position, 3);
        if (deep == null) return _fail('Sin agua honda para montar.');
        final up = deep.normalized();
        rider
          ..position = up * (w.surfaceRadius(up) + 0.12)
          ..forward = _tangent(up)
          ..speed = 0
          ..mode = MotionMode.grounded;
        final sp = codexSpecies.firstWhere((s) => s.number == 27);
        cc.party.add(Companion(genome: CreatureGenome(sp, 1), name: sp.name));
        cc.debugSummon(cc.party.party.length - 1);
        _next(11);
      case 11:
        // La acuática sale nadando: se espera a que exista. Si el ave
        // estaba afuera, la primera vez solo la guarda: se vuelve a llamar.
        if (cc.debugCompanion == null) {
          if (t > 12) {
            return _fail('No salió el Guardián (ave afuera ${game.birdOut}, '
                'ocupada ${game.birdBusy}).');
          }
          if (t - _summonAt > 2) {
            _summonAt = t;
            cc.debugSummon(cc.party.party.length - 1);
          }
          return true;
        }
        if (t < 3) return true;
        cc.debugMount();
        if (!cc.riding) return _fail('No se pudo montar al Guardián.');
        _next(12);
      case 12:
        if (t < 3) return true;
        _log('Montado: en una de agua ${game.onSwimMount}, en el agua '
            '${rider.inWater}, rapidez ${rider.speed.abs().toStringAsFixed(2)} u/s.');
        wild.debugCast(0.45);
        _next(13);
      case 13:
        if (fishing.phase == FishPhase.waiting && fishing.phaseTime > 0.3) {
          wild.debugForceBite();
        }
        if (fishing.phase == FishPhase.lost ||
            fishing.phase == FishPhase.idle) {
          return _fail('Montado: se perdió el lance: ${fishing.lostReason}.');
        }
        if (wild.debugHook()) {
          wild
            ..debugPull = 1
            ..debugTension = 0.6;
          _next(14);
        } else if (t > 15) {
          return _fail('Montado: no picó en 15 s.');
        }
      case 14:
        if (t > _hold && t < _hold + 1) {
          _shot('10_montado_pelea');
        }
        if (t > _hold + 1) {
          _measure('10_montado_pelea', wild);
          _log('10_montado_pelea: ${wild.debugRodPose}.');
          wild
            ..debugPull = null
            ..debugTension = null;
          fishing.reelIn();
          _next(15);
        }
      case 15:
        // Lanza de nuevo y espera sin tocar nada: la montura se mece.
        if (t < 1) return true;
        if (!fishing.active) wild.debugCast(0.45);
        // Que no pique mientras se mide.
        wild.debugNoBite = true;
        if (t > 3) {
          // Respecto del agua de aquí (no del radio: el agua no es plana).
          final d = rider.position.normalized();
          final r = rider.position.length - w.surfaceRadius(d);
          _bobMin = math.min(_bobMin, r);
          _bobMax = math.max(_bobMax, r);
        }
        if (t > 7) {
          _shot('11_montado_esperando');
          wild.debugNoBite = false;
          _log('11_montado_esperando: línea afuera ${fishing.active}, '
              'caña visible ${wild.debugRodVisible}, vaivén '
              '${(_bobMax - _bobMin).toStringAsFixed(3)} u, rapidez '
              '${rider.speed.abs().toStringAsFixed(2)} u/s; altura sobre el '
              'agua ${_bobMin.toStringAsFixed(2)}…${_bobMax.toStringAsFixed(2)} '
              'u; ${wild.debugRodPose}.');
          _next(16);
        }
      case 16:
        // Avanza: la caña se guarda.
        game.debugWalk = rider.forward.clone();
        if (t > 2.5) {
          _shot('12_montado_avanza');
          _log('12_montado_avanza: rapidez '
              '${rider.speed.abs().toStringAsFixed(2)} u/s, línea afuera '
              '${fishing.active}, caña visible ${wild.debugRodVisible}.');
          game.debugWalk = null;
          _next(17);
        }
      case 17:
        // Quieta otra vez, lanza y bucea con C: la caña se guarda.
        if (t < 2.5) return true;
        if (t < 4) {
          if (!fishing.active) wild.debugCast(0.45);
          return true;
        }
        _log('Antes de bucear: línea afuera ${fishing.active}.');
        game.crouchHeld = true;
        _next(18);
      case 18:
        if (t > 2.5) {
          _shot('13_montado_buceando');
          _log('13_montado_buceando: buceando ${rider.isDiving}, línea '
              'afuera ${fishing.active}, caña visible ${wild.debugRodVisible}.');
          game.crouchHeld = false;
          _next(19);
        }
      case 19:
        if (t > 3) {
          if (cc.riding) cc.tryMount();
          return _end(game, wild);
        }
    }
    return true;
  }

  /// Agua de ≥ [depth] u de hondo con lo mismo a 10 u a los lados.
  vm.Vector3? _deepWater(FlightWorld w, vm.Vector3 from, double depth) {
    final up = from.normalized();
    final t = _tangent(up), b = up.cross(t)..normalize();
    for (var r = 0.0; r < 1500; r += 12) {
      final n = math.max(1, (2 * math.pi * r / 12).ceil());
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = (from + t * (r * math.cos(a)) + b * (r * math.sin(a)))
            .normalized();
        if (!w.isWater(p) || w.surfaceRadius(p) - w.floorRadius(p) < depth) {
          continue;
        }
        var open = true;
        for (final o in [t, -t, b, -b]) {
          final p2 = (p * w.surfaceRadius(p) + o * 10).normalized();
          if (!w.isWater(p2) ||
              w.surfaceRadius(p2) - w.floorRadius(p2) < depth * 0.7) {
            open = false;
            break;
          }
        }
        if (open) return p * w.surfaceRadius(p);
      }
    }
    return null;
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
    _log('$name: sedal cuelga ${f(wild.debugLineSag)} u.');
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
  (vm.Vector3, vm.Vector3)? _shore(FlightWorld w, vm.Vector3 from,
      {double dry = -1e9, double deep = 1.2, double deepFrom = 1.5}) {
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
          for (var s = deepFrom; s <= 7 && ok; s += 0.5) {
            final q = (pt + o * s).normalized();
            if (!w.isWater(q) || w.surfaceRadius(q) - w.floorRadius(q) < deep) {
              ok = false;
            }
          }
          // Orilla suave: detrás y a los lados (donde va la cámara de 3.ª
          // y lo que se ve en 1.ª) nada más de 0,5 u sobre los pies. Al pie
          // de un barranco la cámara subía a la cima y en 1.ª la pared
          // tapaba la izquierda (fotos de 7b04e9e).
          final side = up.cross(o)..normalize();
          final base = pt.length;
          // En seco: sobre el agua de adelante y con tierra detrás y a
          // los lados (no una lengua de arena con agua del otro lado).
          if (ok && dry > -1e8) {
            if (base - w.surfaceRadius((pt + o * deepFrom).normalized()) <
                dry) {
              ok = false;
            }
            for (final off in [-o * 1.0, -o * 2.5, side * 1.5, -side * 1.5]) {
              if (ok && w.isWater((pt + off).normalized())) ok = false;
            }
          }
          for (final off in [
            -o * 1.0, -o * 2.0, -o * 3.0, side * 1.5, -side * 1.5,
            (side - o) * 1.5, (-side - o) * 1.5,
          ]) {
            if (!ok) break;
            final q = (pt + off).normalized();
            if (w.surfaceRadius(q) - base > 0.5) ok = false;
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
