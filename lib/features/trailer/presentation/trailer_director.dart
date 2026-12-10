import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../audio/presentation/music_controller.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../colossi/presentation/colossus_controller.dart';
import '../../flight/domain/flight_input.dart';
import '../../flight/domain/flight_physics.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../mount/domain/bird.dart';
import '../../mount/domain/ride.dart';
import '../../planet/domain/world_atlas.dart';
import '../../world/domain/render_quality.dart';
import '../../world/presentation/world_game.dart';
import '../domain/trailer_plan.dart';
import 'trailer_capture.dart';

/// Las partes del tráiler (`trailer.md` §3), en orden.
enum _Beat {
  load,
  settle,
  still,
  day,
  night,
  mount,
  climb,
  fall,
  descend,
  land,
  fish,
  end,
}

/// `--video-trailer [carpeta] [--fotos]` (`trailer.md`): el recorrido de
/// ~30 s que corre solo, sin HUD, para que el dueño lo grabe con la barra
/// de juegos. Usa las mecánicas de verdad (montar, soltarse, llamar al
/// ave que te atrapa, la caña); el guion solo da los controles, la
/// cámara y, en la subida y la bajada, la altura (el ave sola no sube
/// 550 u en 8 s).
class TrailerDirector {
  TrailerDirector._();

  /// Encendido por `main.dart` (sin HUD ni pantalla de inicio).
  static bool on = false;

  /// Dónde van `estado.txt` y `medidas.txt`.
  static String? dir;

  /// `--fotos`: anuncia cada momento clave en `estado.txt`.
  static bool shots = false;

  static TrailerDirector? _run;

  static void start() {
    if (_run != null) return;
    on = true;
    dir ??= '${Directory.systemTemp.path}${Platform.pathSeparator}'
        'worldloom_trailer';
    final run = _run = TrailerDirector._();
    Directory(dir!).createSync(recursive: true);
    final frames = TrailerCapture.dir;
    if (frames != null) Directory(frames).createSync(recursive: true);
    run._state('preparando');
    // Hasta que el juego cargue, un reloj propio; luego, cada cuadro del
    // juego (antes de la física, por `scriptInput`).
    Timer.periodic(const Duration(milliseconds: 100), (t) {
      if (run._hooked) {
        t.cancel();
        return;
      }
      run._tryHook();
    });
  }

  bool _hooked = false;
  _Beat _beat = _Beat.load;
  double _t = 0, _clock = 0, _rec = -1;
  final Map<String, double> _beatTimes = {};
  final List<String> _notes = [];

  late WorldGame _game;
  late CampController _camp;

  ShoreSpot? _spot;
  vm.Vector3? _titan;
  bool _titanSky = false;

  // La subida y la bajada.
  vm.Vector3 _from = vm.Vector3.zero();
  vm.Vector3 _flat = vm.Vector3.zero();
  double _fromAlt = 0;
  vm.Vector3 _via = vm.Vector3.zero();
  double _viaAlt = 0;

  bool _walked = false;

  // Dónde se posa el ave (a un costado de la orilla).
  static const _landBack = 4.5;
  vm.Vector3 _landAt = vm.Vector3.zero();

  // La caída: hacia dónde quedaba atrás al soltarse.
  vm.Vector3 _back = vm.Vector3.zero();

  // La cámara mezclada (0..1) hacia la del guion.
  double _override = 0;

  // Medidas.
  int _frames = 0, _slow = 0;
  double _worst = 0, _recTime = 0;
  String _worstAt = '';

  bool _did1 = false, _did2 = false, _did3 = false;
  double _mark = 0;

  void _tryHook() {
    final camp = CampController.live;
    if (camp == null) return;
    final game = camp.game;
    if (!game.loadTimes.containsKey('shaders')) return;
    _camp = camp;
    _game = game;
    _hooked = true;
    game.scriptInput = _safeFrame;
    _state(shots ? 'enganchado' : 'preparando');
  }

  /// Un error del guion no debe colgar la toma: se anota y se termina.
  FlightInput? _safeFrame(double dt) {
    try {
      return _frame(dt);
    } catch (e, st) {
      _note('Error en ${_beat.name}: $e\n$st');
      _beat = _Beat.end;
      _finish();
      return null;
    }
  }

  // ── Cada cuadro ────────────────────────────────────────────────────

  FlightInput? _frame(double dt) {
    _clock += dt;
    _t += dt;
    if (_rec >= 0) {
      _rec += dt;
      _frames++;
      _recTime += dt;
      if (dt > _worst) {
        _worst = dt;
        _worstAt = '${_beat.name} ${_t.toStringAsFixed(2)} s';
      }
      if (dt > 1 / 50) _slow++;
    }
    final input = switch (_beat) {
      _Beat.load => _load(),
      _Beat.settle => _settle(),
      _Beat.still => _still(),
      _Beat.day => _day(dt),
      _Beat.night => _night(dt),
      _Beat.mount => _mount(dt),
      _Beat.climb => _climb(dt),
      _Beat.fall => _fall(dt),
      _Beat.descend => _descend(dt),
      _Beat.land => _land(dt),
      _Beat.fish => _fish(dt),
      _Beat.end => null,
    };
    _blendCamera(dt);
    // El video por cuadros (§6): este cuadro, ya dibujado, a PNG.
    if (_rec >= 0 && _beat != _Beat.end) TrailerCapture.grab();
    return input;
  }

  void _next(_Beat b) {
    _beatTimes[_beat.name] = _t;
    _beat = b;
    _t = 0;
    _did1 = _did2 = _did3 = false;
  }

  // ── Antes de grabar ────────────────────────────────────────────────

  FlightInput? _load() {
    // Un momento para que todo arranque (la guía, el ave, el kit).
    if (_t < 2) return const FlightInput();
    _game.setQualityMode(QualityMode.high);
    final w = _game.flightWorld;
    final s = w.sampler;
    final titans = ColossusController.live?.titanCenters ?? const [];
    final r = _game.localState.rider;
    final finder = ShoreFinder(
      isLake: (d) => s.lakeLevel(d.x, d.y, d.z) != null && w.isWater(d),
      isWater: w.isWater,
      ground: w.surfaceRadius,
      radius: w.seaRadius,
      titans: [for (final t in titans) t.at],
    );
    final watch = Stopwatch()..start();
    // Los lagos del atlas (`mountainLake`), los más cercanos primero: se
    // busca la orilla alrededor de cada uno.
    final here = r.position.normalized();
    final lakes = [
      for (final l in s.atlas?.landmarks ?? const <Landmark>[])
        if (l.kind == LandmarkKind.mountainLake)
          vm.Vector3(l.x, l.y, l.z)..normalize(),
    ]..sort((a, b) => b.dot(here).compareTo(a.dot(here)));
    ShoreSpot? spot;
    var tried = 0;
    for (final c in lakes.take(12)) {
      final away = math.acos(c.dot(here).clamp(-1.0, 1.0)) * w.seaRadius;
      if (away > 12000) break;
      tried++;
      final found = finder.find(c, reach: 400);
      if (found == null) continue;
      // Más cerca del inicio, un poco mejor (carga y titanes conocidos).
      final scored = (
        stand: found.stand,
        lake: found.lake,
        score: found.score - away / 12000,
        lakeShare: found.lakeShare,
        slope: found.slope,
      );
      if (spot == null || scored.score > spot.score) spot = scored;
    }
    spot ??= finder.find(here);
    _note('Búsqueda de la orilla: ${watch.elapsedMilliseconds} ms, '
        '${lakes.length} lagos en el atlas, $tried revisados.');
    if (spot == null) {
      _note('No hay orilla buena: se graba donde aparece.');
    } else {
      _spot = spot;
      _note('Orilla a ${spot.stand.distanceTo(r.position).toStringAsFixed(0)} u '
          'del inicio: lago ${(spot.lakeShare * 100).round()} %, pendiente '
          '${spot.slope.toStringAsFixed(2)}, puntaje '
          '${spot.score.toStringAsFixed(2)}.');
      _placeAt(spot);
    }
    // El titán más cercano (el guion lo pone en cuadro en la subida).
    var best = double.infinity;
    final at = _spot?.stand ?? r.position;
    for (final t in titans) {
      final d = t.at.distanceTo(at);
      if (d < best) {
        best = d;
        _titan = t.at;
        _titanSky = t.sky;
      }
    }
    _note(_titan == null
        ? 'Sin titanes vivos.'
        : 'Titán ${_titanSky ? 'del cielo' : 'de tierra o mar'} a '
            '${best.toStringAsFixed(0)} u.');
    _next(_Beat.settle);
    return const FlightInput();
  }

  /// El viajero a la orilla mirando al lago, 1.ª persona, la tarde
  /// dorada y despejado; el ave espera detrás, fuera de cuadro.
  void _placeAt(ShoreSpot spot) {
    final w = _game.flightWorld;
    final ride = _game.localState;
    final r = ride.rider;
    final up = spot.stand.normalized();
    final toLake = _flatTo(up, spot.lake - spot.stand);
    r.position.setFrom(
        up * (w.surfaceRadius(up) + FlightTuning.traveler.groundOffset));
    r
      ..forward = toLake.clone()
      ..speed = 0
      ..climb = 0
      ..mode = MotionMode.grounded;
    r.drift.setZero();
    // El ave: 22 u detrás, mirando al viajero (esperando).
    final birdDir = (spot.stand - toLake * 22).normalized();
    if (ride.status == BirdStatus.wild) ride.status = BirdStatus.tame;
    final ok = _game.summonBird(
        birdDir * w.surfaceRadius(birdDir), toLake.clone());
    if (!ok) _note('No se pudo invocar el ave.');
  }

  FlightInput? _settle() {
    final spot = _spot;
    if (!_did1) {
      _did1 = true;
      // La noche una vez antes de grabar: lo que se prepara al oscurecer
      // (estrellas, luces) daba un tirón de 250 ms en pleno timelapse.
      _game.setHour(22);
      _forceClear();
      // Sin manos hasta la pesca: en el paisaje solo estorban.
      _handsBefore = _camp.hideHands;
      _camp.hideHands = () => true;
    }
    if (_t > 1.5 && !_did2) {
      _did2 = true;
      _game.setHour(TrailerPlan.startHour);
    }
    // Mirando al lago, apenas abajo (para que se vea el agua).
    if (spot != null) _aimAt(spot.lake, pitch: 0.06, rate: 6);
    if (_t < TrailerPlan.settleSec) return const FlightInput();
    // Por cuadros, el audio tiene que estar listo antes del primero.
    if (TrailerCapture.on && !MusicController.ready && _t < 40) {
      return const FlightInput();
    }
    _game.setHour(TrailerPlan.startHour);
    _forceClear();
    _rec = 0;
    if (TrailerCapture.on) {
      if (MusicController.ready) {
        MusicController.startRecording();
      } else {
        _note('El audio no arrancó: el video va sin sonido.');
      }
    }
    _state('grabar');
    _next(_Beat.still);
    return const FlightInput();
  }

  bool Function()? _handsBefore;

  /// Despejado y sin fundido: forzado desde hace un minuto del mundo.
  void _forceClear() =>
      _game.weather?.force(0, _game.worldTime - 60);

  // ── La toma ────────────────────────────────────────────────────────

  FlightInput? _still() {
    if (_t > 0.5) _shot('0_quieto');
    if (_t >= TrailerPlan.stillSec) _next(_Beat.day);
    return const FlightInput();
  }

  FlightInput? _day(double dt) {
    final k0 = ((_t - dt) / TrailerPlan.daySec).clamp(0.0, 1.0);
    final k1 = (_t / TrailerPlan.daySec).clamp(0.0, 1.0);
    final d = TrailerPlan.ease(k1) - TrailerPlan.ease(k0);
    _look(TrailerPlan.dayYaw * d, TrailerPlan.dayPitch * d);
    if (k1 > 0.5) _shot('1_dia');
    if (k1 >= 1) _next(_Beat.night);
    return const FlightInput();
  }

  FlightInput? _night(double dt) {
    final k = (_t / TrailerPlan.nightSec).clamp(0.0, 1.0);
    _game.setHour(TrailerPlan.nightHour(k));
    // Casi quieta: un giro mínimo de vuelta, para que no sea una foto.
    final k0 = ((_t - dt) / TrailerPlan.nightSec).clamp(0.0, 1.0);
    _look(-0.04 * (TrailerPlan.smooth(k) - TrailerPlan.smooth(k0)), 0);
    if (k > 0.12) _shot('2_atardecer');
    if (k > 0.45) _shot('3_noche');
    if (k > 0.88) _shot('4_amanecer');
    if (_t >= TrailerPlan.callAt && !_did1) {
      _did1 = true;
      _game.callBird();
    }
    if (k >= 1) _next(_Beat.mount);
    return const FlightInput();
  }

  FlightInput? _mount(double dt) {
    final ride = _game.localState;
    final bird = ride.bird;
    final me = ride.rider.position;
    // La vista sigue al ave mientras llega y se posa.
    if (!ride.mounted && !ride.mounting) {
      _aimAt(bird.body.position + me.normalized() * 0.25,
          pitch: null, rate: 3.2);
    }
    if (_t > 0.6) _shot('5_ave_llega');
    final close = bird.body.position.distanceTo(me) < 2.2;
    if (!ride.mounted &&
        !ride.mounting &&
        bird.mode == BirdMode.waiting &&
        close &&
        _clock - _mark > 0.8) {
      _mark = _clock;
      _game.interact(aimed: true);
    }
    if (ride.mounting) _shot('6_montando');
    if (ride.mounted) {
      _from = bird.body.position.clone();
      _fromAlt = _from.length - _game.flightWorld.seaRadius;
      final up = _from.normalized();
      final t = _titan;
      _flat = t != null
          ? _flatTo(up, t - _from)
          : _flatTo(up, bird.body.forward);
      _note('Montó a los ${_t.toStringAsFixed(1)} s del final de la noche.');
      _next(_Beat.climb);
      return const FlightInput();
    }
    if (_t > TrailerPlan.mountWait && !ride.mounting) {
      _note('El ave no llegó a tiempo: se monta a la fuerza.');
      _game.interact(aimed: true);
      if (_t > TrailerPlan.mountWait + 2) {
        _next(_Beat.end);
        _finish();
      }
    }
    return const FlightInput();
  }

  FlightInput? _climb(double dt) {
    final ride = _game.localState;
    final b = ride.bird.body;
    final k = (_t / TrailerPlan.climbSec).clamp(0.0, 1.0);
    final sea = _game.flightWorld.seaRadius;
    final alt = TrailerPlan.climbAltitude(_fromAlt, k);
    final up = _from.normalized();
    final along = (up * sea + _flat * (TrailerPlan.climbReach *
            TrailerPlan.smooth(k)))
        .normalized();
    b.position.setFrom(along * (sea + alt));
    if (alt > 50) _shot('7_nubes_bajas');
    if (k > 0.55) _shot('8_titan');
    if (alt > 470) _shot('9_capa_alta');
    if (k >= 1) {
      // Soltarse: la vista a pie queda en 3.ª (`trailer.md` §3).
      _game.footFirstPerson = false;
      _back = -_flat;
      _game.interact();
      _note('Se soltó a ${alt.toStringAsFixed(0)} u sobre el mar.');
      _next(_Beat.fall);
      return const FlightInput();
    }
    return FlightInput(
      pitch: 0.75,
      turn: _turnToward(b, _flat),
      action: (_t * 3.2).floor().isEven,
    );
  }

  FlightInput? _fall(double dt) {
    final ride = _game.localState;
    if (_t > 0.4) _shot('10_cayendo');
    // Abrirse (S) para frenar: el ave lo alcanza y se ve flotar.
    final brake = _t >= TrailerPlan.fallBrakeAt && !ride.mounted
        ? const FlightInput(pitch: -1)
        : const FlightInput();
    if (_t >= TrailerPlan.fallCallAt && !_did1) {
      _did1 = true;
      _game.callBird();
    }
    if (_did1 && _t > TrailerPlan.fallCallAt + 0.5) _shot('11_ave_viene');
    if (ride.mounted) {
      _shot('12_atrapado');
      _note('El ave lo atrapó a los ${_t.toStringAsFixed(1)} s de soltarse.');
      _startDescent();
      _next(_Beat.descend);
      return const FlightInput();
    }
    if (_t > TrailerPlan.catchWait) {
      if (!_did2) {
        _did2 = true;
        _note('El ave no lo atrapó: se invoca debajo (la mecánica de V).');
        final r = ride.rider;
        _game.summonBird(r.position, r.forward, air: true);
      }
      if (_t > TrailerPlan.catchWait + 2) {
        _next(_Beat.end);
        _finish();
      }
    }
    return brake;
  }

  void _startDescent() {
    final b = _game.localState.bird.body;
    final w = _game.flightWorld;
    _from = b.position.clone();
    _fromAlt = _from.length - w.seaRadius;
    final spot = _spot;
    final up0 = (spot?.stand ?? _from).normalized();
    // Se posa a un costado de la orilla: el viajero da unos pasos hasta
    // ella y el ave queda fuera de cuadro (de frente tapaba el lago; 6 u
    // atrás quedaba loma arriba).
    final back = spot == null
        ? vm.Vector3.zero()
        : (up0.cross(_flatTo(up0, spot.lake - spot.stand))..normalize()) *
            _landBack;
    final endDir = ((spot?.stand ?? _from) + back).normalized();
    final end = endDir * w.surfaceRadius(endDir);
    _landAt = end;
    final up = end.normalized();
    // Llega desde tierra hacia el lago: el lago queda delante al posarse.
    final toLake = spot == null
        ? _flatTo(up, b.forward)
        : _flatTo(up, spot.lake - spot.stand);
    final viaDir = (end - toLake * 70).normalized();
    _via = viaDir * w.seaRadius;
    _viaAlt = w.surfaceRadius(viaDir) - w.seaRadius + 28;
    _flat = toLake;
  }

  FlightInput? _descend(double dt) {
    final b = _game.localState.bird.body;
    final w = _game.flightWorld;
    final sea = w.seaRadius;
    final k = (_t / TrailerPlan.descendSec).clamp(0.0, 1.0);
    final s = TrailerPlan.descendAltitude(0, 1, k);
    final endDir = _landAt.normalized();
    final endAlt = w.surfaceRadius(endDir) - sea + TrailerPlan.handOffAbove;
    final p0 = _from.normalized() * sea, p2 = endDir * sea;
    final pos = (p0 * ((1 - s) * (1 - s)) +
            _via * (2 * (1 - s) * s) +
            p2 * (s * s))
        .normalized();
    final alt = _fromAlt * (1 - s) * (1 - s) +
        _viaAlt * 2 * (1 - s) * s +
        endAlt * s * s;
    final before = b.position.clone();
    b.position.setFrom(pos * (sea + alt));
    final heading = _flatTo(pos, b.position - before);
    if (k > 0.3) _shot('13_bajada');
    if (k > 0.8) _shot('14_llegando');
    if (k >= 1) {
      _next(_Beat.land);
      return const FlightInput();
    }
    return FlightInput(
      pitch: k < 0.7 ? -0.35 : 0,
      turn: _turnToward(b, heading.length2 > 0.5 ? heading : _flat),
    );
  }

  FlightInput? _land(double dt) {
    final ride = _game.localState;
    final b = ride.bird.body;
    final w = _game.flightWorld;
    // Baja los últimos 2 u despacio y frena; el ave se posa sola.
    if (!b.isGrounded && _t < 1.6) {
      final up = b.position.normalized();
      final ground = w.surfaceRadius(up) + ride.bird.genome.groundOffset;
      final target = ground + (b.position.length - ground) *
          math.exp(-4 * dt);
      b.position.setFrom(up * target);
      b.speed *= math.exp(-3 * dt);
    }
    if ((b.isGrounded || _t > 1.8) && !_did1) {
      _did1 = true;
      _shot('15_posada');
      _game.footFirstPerson = true;
      _game.interact();
      _mark = _clock;
    }
    if (_did1 && !ride.mounted && !ride.mounting && _clock - _mark > 0.6) {
      _next(_Beat.fish);
    }
    if (_t > 5) {
      _note('No se bajó del ave a tiempo.');
      _next(_Beat.fish);
    }
    return const FlightInput();
  }

  FlightInput? _fish(double dt) {
    final spot = _spot;
    if (!_did1) {
      _did1 = true;
      final hands = _handsBefore;
      if (hands != null) _camp.hideHands = hands;
      final inv = _camp.inventory;
      if (inv.count(Items.cana) == 0) inv.add(Items.cana, 1);
      final slot =
          inv.bringToBar(Items.cana, swapWith: () => _camp.selected.value);
      if (slot != null) _camp.select(slot);
    }
    // Camina a la orilla (el ave queda atrás) con la caña en la mano.
    if (spot != null && !_walked) {
      _aimAt(spot.lake, pitch: 0.1, rate: 5);
      final me = _game.localState.rider.position;
      final up = me.normalized();
      final gap = spot.stand - me;
      final flat = gap - up * gap.dot(up);
      if (flat.length > 0.8 && _t < 3.0) return const FlightInput(pitch: 1);
      _walked = true;
      _t = 0;
    }
    if (spot != null) _aimAt(spot.lake, pitch: 0.1, rate: 3);
    if (_t > 0.7 && !_did2) {
      _did2 = true;
      _shot('16_cana');
      _camp.use();
      _mark = _clock;
    }
    if (_did2 && !_did3 && _clock - _mark >= TrailerPlan.chargeSec) {
      _did3 = true;
      _camp.useUp();
      _mark = _clock;
    }
    if (_did3 && _clock - _mark > 0.9) _shot('17_lanzado');
    if (_did3 && _clock - _mark > TrailerPlan.endShotSec - 0.4) {
      _shot('18_lago');
    }
    if (_did3 && _clock - _mark > TrailerPlan.endShotSec) {
      _next(_Beat.end);
      _finish();
    }
    return const FlightInput();
  }

  // ── La cámara ──────────────────────────────────────────────────────

  /// En la subida y la caída la cámara del guion se mezcla con la de
  /// siempre. Subiendo va detrás del ave mirando hacia el titán; cayendo
  /// se aleja detrás y un poco abajo del viajero (el ave y el cielo
  /// detrás). Se suaviza relativa al viajero: al soltarse no salta.
  void _blendCamera(double dt) {
    final active = _beat == _Beat.climb || _beat == _Beat.fall;
    final want = active ? 1.0 : 0.0;
    final rate = want > _override ? 1 / 0.9 : 1 / 0.9;
    _override = want > _override
        ? math.min(want, _override + dt * rate)
        : math.max(want, _override - dt * rate);
    if (_override <= 0) {
      _camOff = null;
      _camView = null;
      _game.followOverride(null, null, 0);
      return;
    }
    final r = _game.localState.rider.position;
    final up = r.normalized();
    vm.Vector3 off, view;
    if (_beat == _Beat.climb) {
      off = _flat * -_climbBack + up * 2.2;
      view = (_flat + up * 0.12)..normalize();
      final t = _titan;
      if (t != null) {
        final toT = (t - r)..normalize();
        view = (view * 0.55 + toT * 0.45)..normalize();
      }
    } else {
      final d = TrailerPlan.fallCamDistance(_beat == _Beat.fall ? _t : 99);
      off = _back * d + up * (-0.25 * d);
      view = (up * 0.1 - off)..normalize();
    }
    final k = 1 - math.exp(-4 * dt);
    final o = _camOff ??= off.clone();
    final v = _camView ??= view.clone();
    o.add((off - o)..scale(k));
    v
      ..add((view - v)..scale(k))
      ..normalize();
    _game.followOverride(r + o, v.clone(), TrailerPlan.smooth(_override));
  }

  static const _climbBack = 9.0;
  vm.Vector3? _camOff, _camView;

  /// Gira la vista (1.ª persona) [yaw] rad a la derecha y [pitch] rad
  /// abajo, como el ratón.
  void _look(double yaw, double pitch) {
    final s = FollowCamera.sensitivity;
    _game.look(yaw / s, (FollowCamera.invertY ? -pitch : pitch) / s);
  }

  /// Lleva la vista hacia [target] con un resorte ([rate] 1/s); con
  /// [pitch], también la inclinación (rad, + abajo).
  void _aimAt(vm.Vector3 target, {double? pitch, required double rate}) {
    final eye = _game.cameraPosition;
    final up = eye.normalized();
    final h = _game.cameraHeading;
    if (h.length2 < 0.5) return;
    final to = _flatTo(up, target - eye);
    final angle = math.atan2(h.cross(to).dot(up), h.dot(to));
    final k = 1 - math.exp(-rate / 60);
    var dp = 0.0;
    if (pitch != null) dp = (pitch - _game.lookPitch) * k;
    _look(angle * k, dp);
  }

  // ── Ayudas ─────────────────────────────────────────────────────────

  /// Girar el ave hacia [dir] (en el plano del suelo): −1..1.
  double _turnToward(FlightState b, vm.Vector3 dir) {
    final up = b.position.normalized();
    final f = _flatTo(up, b.forward);
    final angle = math.atan2(f.cross(dir).dot(up), f.dot(dir));
    // + a la derecha en los controles: el ángulo crece a la izquierda.
    return (-angle * 2).clamp(-1.0, 1.0);
  }

  static vm.Vector3 _flatTo(vm.Vector3 up, vm.Vector3 v) {
    final f = v - up * v.dot(up);
    if (f.length2 < 1e-10) {
      final a = up.x.abs() < 0.9 ? vm.Vector3(1, 0, 0) : vm.Vector3(0, 1, 0);
      return (a - up * a.dot(up))..normalize();
    }
    return f..normalize();
  }

  final Set<String> _shotsDone = {};

  void _shot(String name) {
    if (!shots || !_shotsDone.add(name)) return;
    _state(name);
  }

  void _state(String s) {
    try {
      File('$dir${Platform.pathSeparator}estado.txt').writeAsStringSync(s);
    } on FileSystemException {
      // Sin carpeta: el tráiler sigue igual.
    }
  }

  void _note(String s) => _notes.add(s);

  void _finish() {
    _beatTimes[_beat.name] = _t;
    final fps = _recTime > 0 ? _frames / _recTime : 0;
    _notes
      ..add('Toma: ${_rec.toStringAsFixed(1)} s, ${fps.toStringAsFixed(1)} '
          'FPS de media, peor cuadro ${(_worst * 1000).toStringAsFixed(1)} '
          'ms (en $_worstAt), $_slow cuadros de más de 20 ms.')
      ..add('Partes (s): ${[
        for (final e in _beatTimes.entries)
          '${e.key} ${e.value.toStringAsFixed(1)}',
      ].join(', ')}.');
    _game.scriptInput = null;
    _game.followOverride(null, null, 0);
    // El audio termina con el último cuadro guardado (si no, seguía
    // grabando mientras se escribían los PNG: 0,7 s de más).
    if (TrailerCapture.on) MusicController.stopRecording();
    unawaited(_close());
  }

  /// Por cuadros, espera a que se guarden los últimos y el audio; luego
  /// las medidas, «fin» y se cierra 1 s después.
  Future<void> _close() async {
    final frames = TrailerCapture.dir;
    if (frames != null) {
      final wait = Stopwatch()..start();
      while (!TrailerCapture.idle && wait.elapsed.inSeconds < 60) {
        await Future<void>.delayed(const Duration(milliseconds: 50));
      }
      final ok = MusicController.ready &&
          await MusicController.saveRecording(
              '$frames${Platform.pathSeparator}audio.wav');
      _notes
        ..add('Cuadros: ${TrailerCapture.written} PNG de '
            '${TrailerCapture.width}×${TrailerCapture.height} a 60 por '
            'segundo (${(TrailerCapture.written / 60).toStringAsFixed(1)} s) '
            'en ${_wall.elapsed.inSeconds} s reales.')
        ..add(ok ? 'Audio: audio.wav, 48 kHz estéreo.' : 'Audio: no se pudo '
            'guardar audio.wav.');
      final err = TrailerCapture.error;
      if (err != null) _notes.add('Error al guardar: $err');
    }
    try {
      File('$dir${Platform.pathSeparator}medidas.txt')
          .writeAsStringSync('${_notes.join('\n')}\n');
    } on FileSystemException {
      // Nada.
    }
    _state('fin');
    Timer(const Duration(seconds: 1), () => exit(0));
  }

  final Stopwatch _wall = Stopwatch()..start();
}
