import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../../core/perf/sub_laps.dart';
import '../../flight/domain/flight_input.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import '../../sky/presentation/wind_wisps_renderer.dart';
import '../../world/presentation/world_game.dart';
import '../domain/companion.dart';
import '../domain/creature_family.dart';
import '../domain/creature_genome.dart';
import '../domain/mount_tuning.dart';
import '../domain/planet_codex.dart';
import 'creature_controller.dart';

/// `--foto-vuelo <carpeta>` (`criaturas.md` §20.3, §20.9.6), con
/// `--prueba`: en un llano, monta una montura que vuela con jinete (la
/// primera del planeta, o la de `--especie`), galopa, despega a aletazos,
/// aletea, planea sin teclas, frena con W, pica con S, aterriza, vuelve a
/// despegar y te bajas en el aire. Cada vista va a `estado.txt` (la
/// captura la saca el script con PrintWindow) y lo medido a `medidas.txt`:
/// al final, una tabla por tramo con el costo del cuadro y la silla (si
/// el jinete se hunde o cabecea al aletear).
class VueloPhoto {
  VueloPhoto._(this.dir);

  final String dir;

  /// Carpeta de las fotos (null: apagado). La pone `main.dart`.
  static String? on;

  /// `--planeo` (§20.4): en vez de la voladora, una planeadora junto a una
  /// corriente térmica: planea, gira en la columna, frena, pica, cierra y
  /// abre las alas, remonta con Shift, aterriza y te bajas en el aire.
  static bool glide = false;

  /// `--parte <membrane|ribSail|shortWings>`: qué planeadora (§20.4).
  static GlidePart part = GlidePart.shortWings;

  /// `--especie <nombre|número>` (con `_` por espacio): cuál montar. Null:
  /// la primera que vuela del planeta (o la planeadora de [part]).
  static String? species;

  /// `--parado` (§4.3.5): la de `--especie` (también de los planetas 7,
  /// 42 y 1234) como compañera, parada y andando detrás del jinete, de
  /// costado: para ver las rodillas. Fotos `r01`–`r04`.
  static bool stand = false;

  static void start() {
    final d = on;
    if (d == null) return;
    final run = VueloPhoto._(d);
    // El costo de las criaturas propias (la montura) en cada cuadro.
    final previous = SubLaps.sink;
    SubLaps.sink = (name, ms) {
      previous?.call(name, ms);
      if (name == 'criaturas:propias') run._stat?.mount += ms;
      if (name.startsWith('criaturas:')) run._stat?.creatures += ms;
    };
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = now.difference(last).inMicroseconds / 1e6;
      last = now;
      final step = dt.clamp(0.0, 0.1);
      final going = stand
          ? run._tickStand(step)
          : glide
          ? run._tickGlide(step)
          : run._tick(step);
      if (!going) t.cancel();
    });
  }

  double _clock = 0, _at = 0, _wait = 0, _waitLog = 0;
  int _phase = 0;
  vm.Vector3? _eye, _look, _spot, _dir;
  void Function(double dt)? _hook;
  SpeciesDef? _sp;
  CreatureGenome? _g;
  final _fps = <double>[];
  double _top = 0, _maxSpeed = 0, _minSpeed = 0, _sum = 0, _n = 0, _v0 = 0;

  /// Tramos medidos, en orden.
  final _stats = <String, _Stat>{};
  _Stat? _stat;

  /// Desde ahora, los cuadros cuentan en el tramo [name] (null: ninguno).
  void _measure(String? name) {
    _stat = name == null ? null : _stats.putIfAbsent(name, _Stat.new);
    _seatFrom = _clock + 1.5;
  }

  /// La silla se mide desde 1,5 s después de empezar el tramo: el paso de
  /// uno a otro (despegar, aterrizar) no es cabeceo del aleteo.
  double _seatFrom = 0;

  /// La cámara fija (si hay) y la medida de cada cuadro dibujado.
  void _hookFrames(WorldGame game, CreatureController cc) {
    if (_hook != null && identical(game.onBuildFrame, _hook)) return;
    final previous = game.onBuildFrame;
    _hook = (dt) {
      previous?.call(dt);
      if (_eye != null) {
        // Al bajarte, el juego pasa a primera persona: atrás otra vez.
        if (game.firstPersonAmount > 0.01) game.zoom(40);
        game.followOverride(_eye, (_look! - _eye!)..normalize(), 1);
      } else {
        game.followOverride(null, null, 0);
      }
      final st = _stat;
      if (st == null) return;
      st.frame(dt);
      final ridden = cc.debugRidden;
      if (ridden != null) st.air(ridden.airborne);
      if (ridden == null || _g == null || _clock < _seatFrom) return;
      final up = game.localState.rider.position.normalized();
      final shift = game.creatureSeatShift;
      st.seat(
        shift.dot(up),
        game.creatureSeatPitch,
        dt,
        shift.length >= 0.6 * _g!.size - 1e-4,
      );
    };
    game.onBuildFrame = _hook;
  }

  bool _tick(double dt) {
    _wait += dt;
    final cc = CreatureController.live;
    if (cc == null) return _waiting('sin controladores');
    final game = cc.game;
    if (!game.loadTimes.containsKey('shaders')) {
      return _waiting('sombreadores sin cargar');
    }
    _clock += dt;
    _hookFrames(game, cc);
    final w = game.flightWorld;
    final r = game.localState.rider;
    final t = _clock - _at;
    if (_clock > 14) _fps.add(game.fps.value);
    final up = r.position.normalized();
    final alt = r.position.length - w.surfaceRadius(up);
    // Un aletazo cada 0,5 s (Espacio apretado un instante).
    final flap = (t * 2) % 1 < 0.12;
    switch (_phase) {
      case 0:
        if (_clock > 8) _measure('sin montura');
        if (_clock < 12) return true;
        if (game.localState.mounted) return _waiting('montado en el ave');
        if (game.firstPersonAmount > 0.01) {
          game.zoom(40);
          return true;
        }
        final all = [
          ...PlanetCodex.active.species,
          ...PlanetCodex.active.legends.map((l) => l.species),
        ];
        final fly = all.where(MountTuning.flies).toList();
        _sp = _named(MountTuning.flies) ?? (fly.isEmpty ? null : fly.first);
        if (_sp == null) return _fail('Ninguna vuela (¿--codice planeta?).');
        _g = CreatureGenome(_sp!, 3);
        final flat = _flatSpot(w, r.position);
        if (flat == null) return _fail('Sin llano a < 600 u.');
        _spot = flat.$1;
        _dir = flat.$2;
        _stand(w, r, _spot!, _dir!);
        _summon(cc);
        _log(
          'Monta ${_sp!.name} (#${_sp!.number}), tamaño '
          '${_g!.size.toStringAsFixed(2)}, pesada '
          '${MountTuning.heavyFlyer(_g!)}, ${_sp!.ways.label}.',
        );
        _measure(null);
        _next(1);
      case 1:
        if (t < 3) return true;
        cc.debugMount();
        if (!cc.riding) {
          if (t > 8) return _fail('No se pudo montar.');
          return true;
        }
        _measure('montada quieta');
        _next(2);
      case 2:
        // Quieta, de lado: alas plegadas.
        // La misma foto sin los hilos de viento: ¿las rayas son hilos?
        _side(r, 5, 1.2);
        if (t > 2) _shot('01_quieta_de_lado');
        WindWispsRenderer.debugHidden = t > 2.4 && t < 3.2;
        if (t > 2.9) _shot('01b_quieta_sin_hilos');
        if (t < 3.3) return true;
        WindWispsRenderer.debugHidden = false;
        _eye = null;
        _measure('galope y despegue');
        _next(3);
      case 3:
        // Galope 3 s y despega a aletazos.
        if (!_takeOff(game, r, t, flap)) return _fail('No despegó.');
        if (r.mode == MotionMode.airborne) {
          _top = alt;
          _measure('aletea');
          _next(4);
        }
      case 4:
        // Aletea subiendo 10 s: el jinete no se hunde ni cabecea.
        game
          ..debugJump = false
          ..debugWalk = null
          ..debugBoost = false
          ..debugAir = FlightInput(action: flap, pitch: 0.35);
        WindWispsRenderer.debugHidden = t > 2.6 && t < 3.4;
        if (t > 1.2 && t < 3.5) {
          _side(r, 5, 0.5);
          if (t > 2.2) _shot('02_aletea_de_lado');
          if (t > 3.1) _shot('02b_aletea_sin_hilos');
        } else if (t >= 3.5 && t < 6) {
          _behind(r, 6, 2);
          if (t > 4.5) _shot('03_aletea_desde_atras');
        } else {
          _eye = null;
        }
        if (t < 10) return true;
        _log(
          'Aletea 10 s: sube ${(alt - _top).toStringAsFixed(1)} u (a '
          '${alt.toStringAsFixed(1)} u), a ${r.speed.toStringAsFixed(1)} '
          'u/s.',
        );
        _sum = _n = 0;
        _measure('planea');
        _next(5);
      case 5:
        // Sin teclas: planea entre aletazos.
        game.debugAir = const FlightInput();
        if (t > 2) {
          _sum += r.climb;
          _n++;
        }
        if (t > 2.5 && t < 5) {
          _side(r, 5, 0.5);
          if (t > 3.5) _shot('04_planea_de_lado');
        } else {
          _eye = null;
        }
        if (t < 8) return true;
        _log(
          'Planea 8 s sin teclas: ${(_sum / math.max(1, _n)).toStringAsFixed(2)} '
          'u/s de subida, a ${r.speed.toStringAsFixed(1)} u/s.',
        );
        _v0 = _minSpeed = r.speed;
        _measure('frena (W)');
        _next(6);
      case 6:
        game.debugAir = const FlightInput(pitch: 1);
        _minSpeed = math.min(_minSpeed, r.speed);
        if (t > 1.5 && t < 3.5) {
          _side(r, 5, 0.5);
          if (t > 2.5) _shot('05_frena_W_de_lado');
        } else {
          _eye = null;
        }
        if (t < 4) return true;
        _log(
          'Frena 4 s con W: de ${_v0.toStringAsFixed(1)} a '
          '${_minSpeed.toStringAsFixed(1)} u/s.',
        );
        _maxSpeed = r.speed;
        _measure('pica (S)');
        _next(7);
      case 7:
        game.debugAir = const FlightInput(pitch: -1);
        _maxSpeed = math.max(_maxSpeed, r.speed);
        if (t > 1 && t < 3) {
          _behind(r, 7, 2.5);
          if (t > 1.8) _shot('06_pica_S_desde_atras');
        } else {
          _eye = null;
        }
        if (t < 4 && alt > 10) return true;
        _log(
          'Pica ${t.toStringAsFixed(1)} s con S: tope '
          '${_maxSpeed.toStringAsFixed(1)} u/s (spec '
          '${MountTuning.forGenome(_g!)!.maxSpeed.toStringAsFixed(1)}).',
        );
        _eye = null;
        _measure('aterriza');
        _next(8);
      case 8:
        game.debugAir = const FlightInput(pitch: -0.6);
        if (r.isGrounded) {
          _log(
            'Aterrizó en ${t.toStringAsFixed(1)} s, corriendo a '
            '${r.speed.toStringAsFixed(1)} u/s.',
          );
          _side(r, 6, 1);
          _measure('montada en el suelo');
          _next(9);
        } else if (t > 60) {
          return _fail('No aterrizó en 60 s.');
        }
      case 9:
        game.debugAir = null;
        _drive(game, r, boost: false, stop: true);
        if (t > 1.5) _shot('07_aterrizo');
        if (t < 2.5) return true;
        _eye = null;
        _measure('despega otra vez');
        _next(10);
      case 10:
        if (r.mode != MotionMode.airborne) {
          if (!_takeOff(game, r, t, flap)) return _fail('No redespegó.');
          return true;
        }
        game
          ..debugJump = false
          ..debugWalk = null
          ..debugBoost = false
          ..debugAir = FlightInput(action: flap, pitch: 0.35);
        if (alt < 14 && t < 30) return true;
        // Te bajas a ~14 u: la cámara queda fija de costado.
        _fixedSide(r, 9, 2);
        cc.debugDismount();
        game.debugAir = null;
        _log(
          'Te bajas en el aire a ${alt.toStringAsFixed(1)} u, a '
          '${r.speed.toStringAsFixed(1)} u/s.',
        );
        _measure('desmontada');
        _next(11);
      case 11:
        if (t > 0.7) _shot('08_desmonta_en_el_aire');
        final b = cc.debugCompanion;
        final landed = b != null && !b.airborne;
        if (!landed && t < 40) return true;
        if (b != null) {
          final p = b.saddleSpine;
          final u = p.normalized();
          final f = (b.forward - u * b.forward.dot(u))..normalize();
          final side = u.cross(f)..normalize();
          _eye = p + side * 6 + u * 1.5;
          _look = p;
        }
        _log(
          landed
              ? 'Ella bajó sola y se posó a los ${t.toStringAsFixed(1)} s.'
              : 'Ella no se posó en 40 s.',
        );
        _measure(null);
        _next(12);
      case 12:
        if (t > 0.6) _shot('09_baja_sola');
        if (t < 1.2) return true;
        return _finish();
    }
    return true;
  }

  vm.Vector3? _axis;
  double _a0 = 0, _maxSink = 0;

  bool _tickGlide(double dt) {
    _wait += dt;
    final cc = CreatureController.live;
    if (cc == null) return _waiting('sin controladores');
    final game = cc.game;
    if (!game.loadTimes.containsKey('shaders')) {
      return _waiting('sombreadores sin cargar');
    }
    _clock += dt;
    _hookFrames(game, cc);
    final w = game.flightWorld;
    final r = game.localState.rider;
    final t = _clock - _at;
    if (_clock > 14) _fps.add(game.fps.value);
    final up = r.position.normalized();
    final alt =
        r.position.length -
        w.surfaceRadius(up) -
        MountTuning.saddleHeight(_g ?? CreatureGenome(_glider(), 1));
    switch (_phase) {
      case 0:
        if (_clock > 8) _measure('sin montura');
        if (_clock < 12) return true;
        if (game.localState.mounted) return _waiting('montado en el ave');
        if (game.firstPersonAmount > 0.01) {
          game.zoom(40);
          return true;
        }
        _sp = _glider();
        _g = CreatureGenome(_sp!, 3);
        // La térmica más cercana sobre tierra.
        final me = r.position.normalized();
        final th = w.thermals.thermals.toList()
          ..sort((a, b) => me.dot(b.direction).compareTo(me.dot(a.direction)));
        if (th.isEmpty) return _fail('Sin térmicas.');
        // La primera con llano alrededor (sin agua, la tierra a ±3 u hasta
        // 30 u): junto a un barranco se posaba en la pared.
        final c = th.firstWhere(
          (c) => _flatAround(w, c.direction),
          orElse: () => th.first,
        );
        _axis = c.direction.clone();
        final tan = _tangent(_axis!);
        final ground = _axis! * w.surfaceRadius(_axis!) + tan * 16;
        _dir = (-tan).clone();
        _stand(w, r, ground, _dir!);
        _summon(cc);
        _log(
          'Monta ${_sp!.name} (#${_sp!.number}), tamaño '
          '${_g!.size.toStringAsFixed(2)}, ${_sp!.glidePart.name}, '
          '${_sp!.ways.label}. Térmica: radio ${c.radius.toStringAsFixed(1)}, '
          'empuje ${c.strength.toStringAsFixed(1)}, alto '
          '${c.height.toStringAsFixed(0)} u, a '
          '${(me.angleTo(c.direction) * w.seaRadius).toStringAsFixed(0)} u.',
        );
        _measure(null);
        _next(1);
      case 1:
        if (t < 3) return true;
        cc.debugMount();
        if (!cc.riding) {
          if (t > 8) return _fail('No se pudo montar.');
          return true;
        }
        _measure('montada quieta');
        _next(2);
      case 2:
        _side(r, 5, 1.2);
        if (t > 2) _shot('p01_quieta_de_lado');
        if (t < 3) return true;
        // A 25 u, 16 u afuera de la columna, mirando hacia ella.
        _launch(r, up, 25);
        _a0 = 25;
        _measure('planea');
        _next(3);
      case 3:
        game.debugAir = const FlightInput();
        if (t > 1.5) _maxSink = math.max(_maxSink, -r.climb);
        if (t > 1.2 && t < 2.4) {
          _side(r, 5, -0.8);
          _shot('p02_planea_de_lado');
        } else {
          _eye = null;
        }
        if (t > 3) _shot('p03_planea');
        final d = _flatDist(r.position, _axis!);
        if (d > 2.5 && t < 8) return true;
        _log(
          'Planeando hacia la columna: baja a lo más '
          '${_maxSink.toStringAsFixed(2)} u/s a '
          '${r.speed.toStringAsFixed(1)} u/s.',
        );
        _a0 = alt;
        _measure('térmica');
        _next(4);
      case 4:
        // Gira en la columna (A apretada, como el jugador).
        game.debugAir = const FlightInput(turn: 1);
        if (t > 8) _shot('p04_gira_en_la_termica');
        if (t > 9 && t < 10) {
          _behind(r, 9, 6);
          _shot('p05_termica_desde_atras');
        } else if (t >= 10) {
          _eye = null;
        }
        if (t < 18) return true;
        _log(
          '18 s girando en la térmica: de ${_a0.toStringAsFixed(1)} a '
          '${alt.toStringAsFixed(1)} u sobre el suelo.',
        );
        _v0 = _minSpeed = r.speed;
        _maxSink = 0;
        _measure('frena (W)');
        _next(5);
      case 5:
        game.debugAir = const FlightInput(pitch: 1);
        _minSpeed = math.min(_minSpeed, r.speed);
        if (t > 1) _maxSink = math.max(_maxSink, -r.climb);
        if (t > 1 && t < 2.5) {
          _side(r, 5, -0.8);
          if (t > 1.8) _shot('p06_frena_W_de_lado');
        } else {
          _eye = null;
        }
        if (t < 3) return true;
        _log(
          'Frena 3 s con W: de ${_v0.toStringAsFixed(1)} a '
          '${_minSpeed.toStringAsFixed(1)} u/s, baja a lo más '
          '${_maxSink.toStringAsFixed(2)} u/s.',
        );
        _maxSpeed = r.speed;
        _maxSink = 0;
        _measure('pica (S)');
        _next(6);
      case 6:
        game.debugAir = const FlightInput(pitch: -1);
        _maxSpeed = math.max(_maxSpeed, r.speed);
        _maxSink = math.max(_maxSink, -r.climb);
        if (t > 0.8 && t < 2.2) {
          _behind(r, 7, 2.5);
          if (t > 1.4) _shot('p07_pica_S_desde_atras');
        } else {
          _eye = null;
        }
        if (t < 3 && alt > 6) return true;
        _log(
          'Pica ${t.toStringAsFixed(1)} s con S: tope '
          '${_maxSpeed.toStringAsFixed(1)} u/s, baja a '
          '${_maxSink.toStringAsFixed(1)} u/s.',
        );
        _maxSink = 0;
        _measure('alas cerradas');
        _next(7);
      case 7:
        // Espacio cierra las alas; 1,5 s después, otra vez las abre.
        game.debugAir = FlightInput(action: t < 0.1 || (t > 1.5 && t < 1.6));
        if (t > 0.8 && t < 1.4) {
          _maxSink = math.max(_maxSink, -r.climb);
          _shot('p08_alas_cerradas');
        }
        if (t < 3 && alt > 2) return true;
        _log(
          'Con Espacio cierra las alas (cae a ${_maxSink.toStringAsFixed(1)} '
          'u/s) y las vuelve a abrir: ahora ${(-r.climb).toStringAsFixed(2)} '
          'u/s, cerradas ${r.wingsShut}.',
        );
        _a0 = alt;
        _measure('remonta');
        _next(8);
      case 8:
        game.debugAir = const FlightInput(boost: true);
        if (t > 2) _shot('p09_remonta');
        if (t < 3 && !r.isGrounded) return true;
        _log(
          'Remonta ${t.toStringAsFixed(1)} s con Shift: '
          '${(alt - _a0).toStringAsFixed(1)} u (estamina '
          '${game.mountStamina.value.toStringAsFixed(0)}).',
        );
        _measure('aterriza');
        _next(9);
      case 9:
        game.debugAir = const FlightInput(pitch: -1);
        if (r.isGrounded) {
          _log(
            'Aterrizó en ${t.toStringAsFixed(1)} s, a '
            '${r.speed.toStringAsFixed(1)} u/s, golpe ${r.impact.toStringAsFixed(1)}, '
            'pendiente ${_slope(w, r.position).toStringAsFixed(0)}°.',
          );
          _side(r, 6, 1);
          _measure('montada en el suelo');
          _landAt = r.position.clone();
          _landFwd = r.forward.clone();
          _next(10);
        } else if (t > 60) {
          return _fail('No aterrizó en 60 s.');
        }
      case 10:
        game.debugAir = null;
        if (t > 1.5) _shot('p10_aterrizo');
        if (t < 2.5) return true;
        final up0 = r.position.normalized();
        double yawOf(vm.Vector3 f) => math.atan2(
          f.dot(up0.cross(_tangent(up0))),
          f.dot(_tangent(up0)),
        );
        var turn = (yawOf(r.forward) - yawOf(_landFwd!)) * 180 / math.pi;
        turn = (turn + 540) % 360 - 180;
        _log(
          'En el suelo 2,5 s: se corrió ${(r.position - _landAt!).length.toStringAsFixed(1)} u, '
          'giró ${turn.toStringAsFixed(0)}°, pendiente ${_slope(w, r.position).toStringAsFixed(0)}°.',
        );
        _eye = null;
        _launch(r, r.position.normalized(), 16);
        _measure('planea otra vez');
        _next(11);
      case 11:
        game.debugAir = const FlightInput();
        if (t < 2) return true;
        _fixedSide(r, 9, 2);
        cc.debugDismount();
        game.debugAir = null;
        _log(
          'Te bajas en el aire a ${alt.toStringAsFixed(1)} u, a '
          '${r.speed.toStringAsFixed(1)} u/s.',
        );
        _measure('desmontada');
        _next(12);
      case 12:
        if (t > 0.7) _shot('p11_desmonta_en_el_aire');
        final b = cc.debugCompanion;
        final landed = b != null && !b.airborne;
        if (!landed && t < 40) return true;
        if (b != null) {
          final p = b.saddleSpine;
          final u = p.normalized();
          final f = (b.forward - u * b.forward.dot(u))..normalize();
          final side = u.cross(f)..normalize();
          _eye = p + side * 6 + u * 1.5;
          _look = p;
        }
        _log(
          landed
              ? 'Ella bajó sola y se posó a los ${t.toStringAsFixed(1)} s.'
              : 'Ella no se posó en 40 s.',
        );
        _measure(null);
        _next(13);
      case 13:
        if (t > 0.6) _shot('p12_baja_sola');
        if (t < 1.2) return true;
        return _finish();
    }
    return true;
  }

  bool _tickStand(double dt) {
    _wait += dt;
    final cc = CreatureController.live;
    if (cc == null) return _waiting('sin controladores');
    final game = cc.game;
    if (!game.loadTimes.containsKey('shaders')) {
      return _waiting('sombreadores sin cargar');
    }
    _clock += dt;
    _hookFrames(game, cc);
    final w = game.flightWorld;
    final r = game.localState.rider;
    final t = _clock - _at;
    // La cámara de costado de la compañera, a la altura de las rodillas.
    void sideOf(double out) {
      final b = cc.debugCompanion;
      if (b == null) return;
      final p = b.saddleSpine;
      final u = p.normalized();
      final along = b.spine.point(0) - b.spine.point(b.spine.count - 1);
      final f = (along - u * along.dot(u))..normalize();
      final side = u.cross(f)..normalize();
      final low = MountTuning.saddleHeight(_g!) * 0.5;
      _eye = p + side * out - u * (low * 0.3);
      _look = p - u * low;
    }

    switch (_phase) {
      case 0:
        if (_clock < 12) return true;
        if (game.localState.mounted) return _waiting('montado en el ave');
        _sp = _named((_) => true, seeds: const [7, 42, 1234]);
        if (_sp == null) return _fail('Falta --especie.');
        _g = CreatureGenome(_sp!, 1);
        final flat = _flatSpot(w, r.position);
        if (flat == null) return _fail('Sin llano a < 600 u.');
        _spot = flat.$1;
        _dir = flat.$2;
        _stand(w, r, _spot!, _dir!);
        _summon(cc);
        _log(
          'Compañera ${_sp!.name} (#${_sp!.number}), pata '
          '${_g!.legLength.toStringAsFixed(2)} u, lomo '
          '${_g!.spineLength.toStringAsFixed(2)} u.',
        );
        _next(1);
      case 1:
        if (t < 4) return true;
        sideOf(6.5 * _g!.size);
        if (t > 5) _shot('r01_parada_de_lado');
        if (t < 6) return true;
        _next(2);
      case 2:
        // El jinete anda (sin Shift) y ella lo sigue.
        _drive(game, r, boost: false);
        sideOf(6.5 * _g!.size);
        if (t > 5) _shot('r02_andando_de_lado');
        if (t > 5.6) _shot('r03_andando_de_lado_2');
        if (t < 6.2) return true;
        _drive(game, r, boost: false, stop: true);
        _next(3);
      case 3:
        sideOf(6.5 * _g!.size);
        if (t > 3) _shot('r04_parada_otra_vez');
        if (t < 3.6) return true;
        return _finish();
    }
    return true;
  }

  /// Galope 3 s y aletazos hasta despegar. False si no despegó en 9 s.
  bool _takeOff(WorldGame game, FlightState r, double t, bool flap) {
    _drive(game, r, boost: true);
    game.debugJump = t > 3 && flap;
    if (!r.isGrounded && r.mode == MotionMode.airborne) {
      _log(
        'Despegó a los ${(t - 3).toStringAsFixed(2)} s de aletear, a '
        '${r.speed.toStringAsFixed(1)} u/s.',
      );
      return true;
    }
    return t <= 12;
  }

  /// La planeadora, montada, a [height] u sobre donde está, planeando.
  void _launch(FlightState r, vm.Vector3 up, double height) {
    r
      ..position = up * (r.position.length + height)
      ..mode = MotionMode.falling
      ..hop = false
      ..climb = 0
      ..speed = MountTuning.glideSpeed(_g!);
  }

  void _summon(CreatureController cc) {
    final party = cc.party.party;
    if (party.length >= CompanionParty.size) party.removeLast();
    cc.party.add(Companion(genome: _g!, name: _sp!.name));
    cc.debugSummon(party.length - 1);
  }

  /// La de `--especie` que cumpla [ok], por nombre o número (null: no
  /// se pidió o no hay).
  SpeciesDef? _named(
    bool Function(SpeciesDef) ok, {
    List<int> seeds = const [],
  }) {
    final q = species;
    if (q == null) return null;
    final want = q.replaceAll('_', ' ').toLowerCase();
    final all = [
      ...PlanetCodex.active.species,
      ...PlanetCodex.active.legends.map((l) => l.species),
      ...classicSpecies,
      for (final seed in seeds) ...PlanetCodex.generate(seed).species,
    ];
    for (final s in all) {
      if (ok(s) && s.name.toLowerCase() == want) return s;
    }
    for (final s in all) {
      if (ok(s) && '${s.number}' == want) return s;
    }
    _log('No hay «$q» que sirva: va la de siempre.');
    return null;
  }

  /// La tabla de tramos y los FPS; cierra la corrida.
  bool _finish() {
    final s = [..._fps]..sort();
    final avg = _fps.isEmpty ? 0 : _fps.reduce((a, b) => a + b) / _fps.length;
    _log(
      'FPS: promedio ${avg.toStringAsFixed(1)}, el 5 % más bajo '
      '${s.isEmpty ? 0 : s[s.length ~/ 20].toStringAsFixed(1)}.',
    );
    _log('');
    _log(_Stat.header);
    for (final e in _stats.entries) {
      _log(e.value.line(e.key));
    }
    _write('estado.txt', 'fin');
    return false;
  }

  vm.Vector3? _landAt, _landFwd;

  /// Pendiente del suelo (°) en [p], con muestras a ±1 u.
  static double _slope(FlightWorld w, vm.Vector3 p) {
    final axis = p.normalized();
    final t = _tangent(axis), b = axis.cross(t)..normalize();
    double h(vm.Vector3 d) => w.surfaceRadius((axis * p.length + d).normalized());
    final gx = (h(t) - h(-t)) / 2, gy = (h(b) - h(-b)) / 2;
    return math.atan(math.sqrt(gx * gx + gy * gy)) * 180 / math.pi;
  }

  static bool _flatAround(FlightWorld w, vm.Vector3 axis) {
    final h0 = w.surfaceRadius(axis);
    if (w.isWater(axis)) return false;
    final t = _tangent(axis), b = axis.cross(t)..normalize();
    for (final rad in const [10.0, 20.0, 30.0]) {
      for (var k = 0; k < 12; k++) {
        final a = 2 * math.pi * k / 12;
        final q =
            (axis * h0 + t * (rad * math.cos(a)) + b * (rad * math.sin(a)))
                .normalized();
        if (w.isWater(q) || (w.surfaceRadius(q) - h0).abs() > 3) return false;
      }
    }
    return true;
  }

  static double _flatDist(vm.Vector3 p, vm.Vector3 axis) =>
      p.normalized().angleTo(axis) * p.length;

  void _behind(FlightState r, double back, double high) {
    final up = r.position.normalized();
    final f = (r.forward - up * r.forward.dot(up))..normalize();
    _eye = r.position - f * back + up * high;
    _look = r.position;
  }

  void _side(FlightState r, double out, double high) {
    final up = r.position.normalized();
    final f = (r.forward - up * r.forward.dot(up))..normalize();
    final side = up.cross(f)..normalize();
    _eye = r.position + side * out - f * 1.5 + up * high;
    _look = r.position - up * 0.3;
  }

  /// Cámara quieta de costado, un poco adelante, mirando hacia abajo:
  /// para ver al jinete caer y a la montura bajar sola.
  void _fixedSide(FlightState r, double out, double high) {
    final up = r.position.normalized();
    final f = (r.forward - up * r.forward.dot(up))..normalize();
    final side = up.cross(f)..normalize();
    _eye = r.position + side * out + f * 4 + up * high;
    _look = r.position + f * 4 - up * 4;
  }

  void _drive(
    WorldGame game,
    FlightState r, {
    required bool boost,
    bool stop = false,
  }) {
    final up = r.position.normalized();
    final f = _dir! - up * _dir!.dot(up);
    game
      ..debugBoost = boost && !stop
      ..debugWalk = stop ? null : f.normalized();
  }

  void _next(int phase) {
    _phase = phase;
    _at = _clock;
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

  /// La planeadora con la parte de [part] (alas cortas: la de la pradera,
  /// que siempre hay), o la de `--especie`.
  SpeciesDef _glider() {
    final named = _named((s) => s.airStyle == AirStyle.glide);
    if (named != null) return named;
    final all = PlanetCodex.active.species;
    return all.firstWhere(
      (s) =>
          s.airStyle == AirStyle.glide &&
          s.glidePart == part &&
          (part != GlidePart.shortWings || s.habitats.contains(Habitat.meadow)),
      orElse: () => all.firstWhere(
        (s) => s.airStyle == AirStyle.glide && s.glidePart == part,
        orElse: () => all.firstWhere((s) => s.airStyle == AirStyle.glide),
      ),
    );
  }

  /// Un llano cerca de [from]: 120 u por delante sin agua y la tierra a
  /// ±1,2 u (para galopar y despegar).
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

/// Lo medido en un tramo: el cuadro (ms), las criaturas y la montura
/// (`SubLaps`, ms por cuadro) y la silla: cuánto sube y baja el asiento
/// del jinete respecto de su base, su cabeceo y cuántos cuadros se
/// recortó (el jinete no alcanzó la silla: se hunde o flota).
class _Stat {
  final _ms = <double>[];
  double creatures = 0, mount = 0;
  double _vLo = double.infinity, _vHi = -double.infinity;
  double _pLo = double.infinity, _pHi = -double.infinity, _pRate = 0;
  double? _lastP;
  int _seatN = 0, _clamped = 0;

  void frame(double dt) => _ms.add(dt * 1000);

  /// Cuántas veces el cuerpo montado pasó del aire al suelo o al revés:
  /// en el suelo, prenderse y apagarse cada cuadro es un vaivén.
  void air(bool airborne) {
    if (_wasAir != null && _wasAir != airborne) _flips++;
    _wasAir = airborne;
  }

  bool? _wasAir;
  int _flips = 0;

  void seat(double v, double pitch, double dt, bool clamped) {
    _seatN++;
    if (clamped) _clamped++;
    _vLo = math.min(_vLo, v);
    _vHi = math.max(_vHi, v);
    _pLo = math.min(_pLo, pitch);
    _pHi = math.max(_pHi, pitch);
    final last = _lastP;
    if (last != null && dt > 0) {
      _pRate = math.max(_pRate, (pitch - last).abs() / dt);
    }
    _lastP = pitch;
  }

  static const header =
      'tramo | cuadros | ms prom | ms p95 | criaturas ms | montura ms | '
      'silla sube/baja (u) | cabeceo (°) | cabeceo máx (°/s) | recortes | '
      'aire↔suelo';

  String line(String name) {
    final n = _ms.length;
    if (n == 0) return '$name | 0';
    final flips = ' | $_flips';
    final s = [..._ms]..sort();
    final avg = _ms.reduce((a, b) => a + b) / n;
    String f(double x, [int d = 2]) => x.toStringAsFixed(d);
    const deg = 180 / math.pi;
    final seat = _seatN == 0
        ? '- | - | - | -'
        : '${f(_vLo)}..${f(_vHi)} (${f(_vHi - _vLo)}) | '
              '${f(_pLo * deg, 1)}..${f(_pHi * deg, 1)} | '
              '${f(_pRate * deg, 0)} | $_clamped de $_seatN';
    return '$name | $n | ${f(avg)} | ${f(s[(n * 0.95).floor().clamp(0, n - 1)])} | '
        '${f(creatures / n, 3)} | ${f(mount / n, 3)} | $seat$flips';
  }
}
