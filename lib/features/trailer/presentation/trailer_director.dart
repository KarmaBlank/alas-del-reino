import 'dart:async';
import 'dart:io';
import 'dart:math' as math;
import 'dart:ui' as ui;

import 'package:flutter/scheduler.dart';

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
import '../../planet/domain/biome.dart';
import '../../planet/domain/world_atlas.dart';
import '../../sky/domain/day_cycle.dart';
import '../../world/domain/render_quality.dart';
import '../../world/presentation/world_game.dart';
import '../domain/climb_path.dart';
import '../domain/lake_view.dart';
import '../domain/trailer_plan.dart';
import 'flight_clip.dart';
import 'titan_clip.dart';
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
  mirror,
  cruise,
  clip,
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

  /// `--espejo`: en vez del tráiler, la prueba del espejo de los lagos
  /// (`water.md` §14) en un lago de montaña con monte al fondo.
  static bool mirrorTest = false;

  /// `--espejo-mar`: la misma prueba en el agua quieta al nivel del mar
  /// (la orilla del tráiler v2, `water.fmat`), comparando con el agua de
  /// antes de `water.md` §14.5 en vez de sin espejo.
  static bool seaTest = false;

  /// `--vuelo-sonido` (`audio.md` §10.9.4): en vez del tráiler, llama al
  /// ave, monta y vuela 60 s de verdad sobre el lago y el mar, bajo,
  /// aleteando a toques para sostenerse; anota la altura cada ½ s para
  /// medir el sonido del crucero en el `audio.wav`.
  static bool soundFlight = false;

  /// `--clip-vuelo` (§6.1): en vez del tráiler, el vuelo de [FlightClip].
  static bool flightClip = false;
  FlightClip? _clip;

  /// `--toma` / `--tomas-fotos` (§6.2).
  TitanClip? _titanClip;

  void _mirrorOff(bool off) => seaTest
      ? _game.seaMirrorOld = off
      : _game.lakeMirrorOff = off;

  String get _p => seaTest ? 'mar_' : '';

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
  LakeView? _view;
  vm.Vector3? _peak;
  double _startH = TrailerPlan.startHour, _endH = TrailerPlan.endHour;
  ClimbPath? _path;
  vm.Vector3? _titan;
  bool _titanSky = false;

  // La subida y la bajada.
  vm.Vector3 _from = vm.Vector3.zero();
  vm.Vector3 _flat = vm.Vector3.zero();
  double _fromAlt = 0;
  vm.Vector3 _via = vm.Vector3.zero();
  double _viaAlt = 0;

  bool _walked = false;

  // Dónde se posa el ave (pegado a la orilla, tierra adentro).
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
      _Beat.mirror => _mirrorTest(),
      _Beat.cruise => _cruise(dt),
      _Beat.clip => _flyClip(dt),
      _Beat.end => null,
    };
    if (_clip == null && _titanClip == null) _blendCamera(dt);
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
    _game.setQualityMode(WorldGame.measureQuality ?? QualityMode.high);
    final w = _game.flightWorld;
    final s = w.sampler;
    final r = _game.localState.rider;
    final watch = Stopwatch()..start();
    // v2 (`trailer.md` §2): agua quieta que refleja (lagos y ríos al nivel
    // del mar, `water.fmat`; los lagos de montaña no reflejan la escena)
    // con una montaña alta al fondo y bosque enfrente.
    final finder = LakeViewFinder(
      calmWater: (d) =>
          w.isWater(d) &&
          s.lakeLevel(d.x, d.y, d.z) == null &&
          s.swell(d.x, d.y, d.z) < 0.05,
      elevation: (d) => w.surfaceRadius(d) - w.seaRadius,
      forest: (d) {
        final b = s.sample(d.x, d.y, d.z).biome;
        return b == Biome.forest || b == Biome.coldForest;
      },
      radius: w.seaRadius,
    );
    final view = mirrorTest && !seaTest
        ? _mountainLakeView(r.position.normalized())
        : finder.find(r.position.normalized());
    _note('Búsqueda del lago con montaña: ${watch.elapsedMilliseconds} ms.');
    ShoreSpot? spot;
    if (view != null) {
      _view = view;
      _peak = view.peak;
      final up = view.stand.normalized();
      final lakeDir = (view.stand + view.look * 15).normalized();
      spot = (
        stand: view.stand,
        lake: lakeDir * w.surfaceRadius(lakeDir),
        score: view.score,
        lakeShare: 1,
        slope: 0,
      );
      _pickHours(up, view.look);
      _note('Lago a ${view.distance.toStringAsFixed(0)} u del inicio: '
          'montaña de ${view.peakHeight.toStringAsFixed(0)} u a '
          '${view.peakDistance.toStringAsFixed(0)} u '
          '(${(view.peakAngle * 180 / math.pi).toStringAsFixed(1)}° sobre '
          'los ojos), ${view.open.toStringAsFixed(0)} u de agua delante, '
          'bosque enfrente ${(view.trees * 100).round()} %. Hora '
          '${_startH.toStringAsFixed(2)} → ${_endH.toStringAsFixed(2)}.');
    } else {
      spot = _shoreV1(r.position.normalized());
      _note('Sin lago con montaña: la orilla de la v1.');
    }
    if (spot != null) {
      _spot = spot;
      _placeAt(spot);
    }
    // El titán más cercano (solo para las medidas: puede verse de paso).
    final titans = ColossusController.live?.titanCenters ?? const [];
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

  /// La hora de la toma: el sol bajo (dorado) y detrás o de costado de la
  /// cámara, que la montaña quede iluminada. Mejor de mañana (el final
  /// también es de mañana, con la misma luz).
  void _pickHours(vm.Vector3 up, vm.Vector3 look) {
    const cycle = DayCycle();
    var best = -1e9;
    for (var h = 6.25; h <= 18.5; h += 0.25) {
      if (h > 10.5 && h < 15) continue;
      final sec = cycle.secondsForLocalHour(up, _game.worldTime, h);
      final sun = cycle.sunDirection(sec);
      final el = math.asin(sun.dot(up).clamp(-1.0, 1.0));
      if (el < 0.06) continue;
      final flat = _flatTo(up, sun);
      final behind = -flat.dot(look);
      final score = 1 -
          (el - 0.22).abs() / 0.2 +
          0.8 * math.max(0, behind) +
          0.3 * (1 - behind.abs()) -
          (h > 12 ? 0.25 : 0);
      if (score > best) {
        best = score;
        _startH = h;
      }
    }
    _endH = _startH < 12 ? _startH + 1.25 : 8.75;
  }

  /// Para `--espejo`: la mejor vista entre los 12 lagos de montaña más
  /// cercanos (agua del lago, monte detrás).
  LakeView? _mountainLakeView(vm.Vector3 here) {
    final w = _game.flightWorld;
    final s = w.sampler;
    final lakes = [
      for (final l in s.atlas?.landmarks ?? const <Landmark>[])
        if (l.kind == LandmarkKind.mountainLake) l,
    ]..sort((a, b) => vm.Vector3(b.x, b.y, b.z)
        .normalized()
        .dot(here)
        .compareTo(vm.Vector3(a.x, a.y, a.z).normalized().dot(here)));
    LakeView? best;
    for (final l in lakes.take(12)) {
      // Las alturas, sobre el nivel de este lago (la orilla queda 0,4–0,8
      // u arriba del agua).
      final level = w.seaRadius + l.a;
      final finder = LakeViewFinder(
        calmWater: (d) => w.isWater(d) && s.lakeLevel(d.x, d.y, d.z) != null,
        elevation: (d) => w.surfaceRadius(d) - level,
        forest: (d) {
          final b = s.sample(d.x, d.y, d.z).biome;
          return b == Biome.forest || b == Biome.coldForest;
        },
        radius: level,
      );
      final c = vm.Vector3(l.x, l.y, l.z)..normalize();
      final v = finder.find(c, reach: l.radius + 300);
      if (v != null && (best == null || v.score > best.score)) best = v;
    }
    return best;
  }

  // ── El vuelo del sonido (`--vuelo-sonido`) ─────────────────────────

  /// Hacia dónde hay más agua delante (u, cada ½ s).
  double _cruiseTurn = 0, _cruiseLog = 0, _cruiseFrom = -1;

  /// 60 s de vuelo de verdad: despega, se queda bajo sobre el agua
  /// (5 u), sube a 15 u a mitad y vuelve a bajar; aletea a toques cuando
  /// queda bajo la altura pedida, como un jugador. Gira hacia donde hay
  /// más agua.
  FlightInput? _cruise(double dt) {
    final w = _game.flightWorld;
    final b = _game.localState.bird.body;
    final up = b.position.normalized();
    if (_cruiseFrom < 0) {
      _cruiseFrom = _rec;
      _note('Despega a los ${_rec.toStringAsFixed(2)} s del audio.');
    }
    final want = _t < 25 ? 5.0 : (_t < 45 ? 15.0 : 4.0);
    final h = b.position.length - w.surfaceRadius(up);
    // Cada ½ s: anota y elige el rumbo con más agua a 30–120 u.
    if (_t - _cruiseLog >= 0.5 || _cruiseLog == 0) {
      _cruiseLog = _t;
      final fwd = _flatTo(up, b.forward);
      final side = up.cross(fwd)..normalize();
      var best = -1.0, bestA = 0.0;
      for (var a = -1.0; a <= 1.0; a += 0.25) {
        final d = (fwd * math.cos(a) + side * math.sin(a))..normalize();
        var water = 0.0;
        for (final r in const [30.0, 60.0, 90.0, 120.0]) {
          if (w.isWater((b.position + d * r).normalized())) water += 1;
        }
        final score = water - 0.3 * a.abs();
        if (score > best) {
          best = score;
          bestA = a;
        }
      }
      _cruiseTurn = (bestA * 2).clamp(-1.0, 1.0);
      _note('crucero ${_rec.toStringAsFixed(2)} s: alto '
          '${h.toStringAsFixed(1)} u (pide ${want.toStringAsFixed(0)}), '
          '${w.isWater(up) ? 'agua' : 'tierra'}, '
          '${b.speed.toStringAsFixed(1)} u/s, empuje '
          '${b.lift.toStringAsFixed(2)}, cargas '
          '${b.charges.toStringAsFixed(1)}');
    }
    // Toques de aleteo: 0,3 s apretado cada 0,7 s mientras está bajo.
    final tap = (h < want || b.isGrounded) && (_t % 0.7) < 0.3;
    if (_t >= 60) {
      _note('Fin del vuelo a los ${_rec.toStringAsFixed(2)} s del audio.');
      _next(_Beat.end);
      _finish();
      return const FlightInput();
    }
    return FlightInput(turn: _cruiseTurn, action: tap);
  }

  // ── La prueba del espejo (`--espejo`) ──────────────────────────────

  /// Ms de raster por cuadro en la parte que se mide ahora.
  List<double>? _raster;
  final Map<String, List<double>> _rasterBy = {};
  bool _timing = false;

  void _onTimings(List<ui.FrameTiming> list) {
    final into = _raster;
    if (into == null) return;
    for (final f in list) {
      into.add(f.rasterDuration.inMicroseconds / 1000);
    }
  }

  void _measure(String? name) {
    if (!_timing) {
      _timing = true;
      SchedulerBinding.instance.addTimingsCallback(_onTimings);
    }
    final now = DateTime.now().toIso8601String();
    if (_window != null) _note('ventana $_window: $_windowFrom → $now');
    _window = name;
    _windowFrom = now;
    _raster = name == null ? null : (_rasterBy[name] = <double>[]);
  }

  /// La parte medida ahora y desde cuándo (hora local: se cruza con el
  /// muestreo de `nvidia-smi`, `rendimiento.md` §5).
  String? _window;
  String _windowFrom = '';

  /// Calma con espejo, sin espejo y con viento: 4 s medidos cada una.
  FlightInput? _mirrorTest() {
    _aimAt(_target(), pitch: 0.1, rate: 6);
    if (!_did1) {
      _did1 = true;
      _note('Espejo de ${seaTest ? 'el agua al nivel del mar' : 'los lagos'}: '
          '${_game.qualityMode.value.name}.');
    }
    if (_t > 1.5 && _t < 5.5) {
      if (_raster == null) _measure('con espejo (calma)');
      if (_t > 5.0) _shot('${_p}espejo_calma');
    } else if (_t >= 5.5 && _t < 6.5) {
      _measure(null);
      _mirrorOff(true);
    } else if (_t >= 6.5 && _t < 10.5) {
      if (_raster == null) _measure(seaTest ? 'agua de antes' : 'sin espejo');
      if (_t > 10.0) _shot(seaTest ? 'mar_antes' : 'sin_espejo');
    } else if (_t >= 10.5 && _t < 13.0) {
      _measure(null);
      _mirrorOff(false);
      if (!_did2) {
        _did2 = true;
        _forceWeather(TrailerPlan.windyIntensity);
      }
    } else if (_t >= 13.0 && _t < 17.0) {
      if (_raster == null) {
        _measure('con espejo (viento)');
        _note('Viento sobre el lago: '
            '${(_game.weather?.now.wind ?? 0).toStringAsFixed(2)}.');
      }
      if (_t > 16.5) _shot('${_p}espejo_viento');
    } else if (_t >= 17.0) {
      _measure(null);
      for (final e in _rasterBy.entries) {
        final ms = [...e.value]..sort();
        if (ms.isEmpty) continue;
        final avg = ms.reduce((a, b) => a + b) / ms.length;
        final p95 = ms[(ms.length * 0.95).floor().clamp(0, ms.length - 1)];
        _note('${e.key} · raster ${avg.toStringAsFixed(2)} ms (p95 '
            '${p95.toStringAsFixed(2)} ms, ${ms.length} cuadros).');
      }
      SchedulerBinding.instance.removeTimingsCallback(_onTimings);
      _next(_Beat.end);
      _finish();
    }
    return const FlightInput();
  }

  /// La v1: la orilla de un lago de montaña del atlas.
  ShoreSpot? _shoreV1(vm.Vector3 here) {
    final w = _game.flightWorld;
    final s = w.sampler;
    final finder = ShoreFinder(
      isLake: (d) => s.lakeLevel(d.x, d.y, d.z) != null && w.isWater(d),
      isWater: w.isWater,
      ground: w.surfaceRadius,
      radius: w.seaRadius,
    );
    final lakes = [
      for (final l in s.atlas?.landmarks ?? const <Landmark>[])
        if (l.kind == LandmarkKind.mountainLake)
          vm.Vector3(l.x, l.y, l.z)..normalize(),
    ]..sort((a, b) => b.dot(here).compareTo(a.dot(here)));
    ShoreSpot? spot;
    for (final c in lakes.take(12)) {
      final found = finder.find(c, reach: 400);
      if (found != null && (spot == null || found.score > spot.score)) {
        spot = found;
      }
    }
    return spot ?? finder.find(here);
  }

  /// El viajero a la orilla, 1.ª persona; el ave espera detrás, fuera de
  /// cuadro.
  void _placeAt(ShoreSpot spot) {
    final w = _game.flightWorld;
    final ride = _game.localState;
    final r = ride.rider;
    final up = spot.stand.normalized();
    final toLake = _view?.look ?? _flatTo(up, spot.lake - spot.stand);
    r.position.setFrom(
        up * (w.surfaceRadius(up) + FlightTuning.traveler.groundOffset));
    r
      ..forward = toLake.clone()
      ..speed = 0
      ..climb = 0
      ..mode = MotionMode.grounded;
    r.drift.setZero();
    final birdDir = (spot.stand - toLake * 22).normalized();
    if (ride.status == BirdStatus.wild) ride.status = BirdStatus.tame;
    final ok = _game.summonBird(
        birdDir * w.surfaceRadius(birdDir), toLake.clone());
    if (!ok) _note('No se pudo invocar el ave.');
  }

  /// Hacia dónde mira la toma: la montaña, girada [yaw] rad a la
  /// izquierda.
  vm.Vector3 _target({double yaw = 0}) {
    final spot = _spot;
    if (spot == null) return _game.localState.rider.position;
    final up = spot.stand.normalized();
    final look = _view?.look ?? _flatTo(up, spot.lake - spot.stand);
    final left = up.cross(look)..normalize();
    return spot.stand + (look * math.cos(yaw) + left * math.sin(yaw)) * 100;
  }

  FlightInput? _settle() {
    if (!_did1) {
      _did1 = true;
      // La noche una vez antes de grabar: lo que se prepara al oscurecer
      // (estrellas, luces) daba un tirón de 250 ms en pleno timelapse.
      _game.setHour(22);
      _forceWeather(0);
      // Sin manos hasta la pesca: en el paisaje solo estorban.
      _handsBefore = _camp.hideHands;
      _camp.hideHands = () => true;
    }
    if (_t > 1.5 && !_did2) {
      _did2 = true;
      _game.setHour(_startH);
    }
    // A la izquierda de la montaña, a la altura de los ojos: el giro del
    // día la centra.
    _aimAt(_target(yaw: TrailerPlan.dayYaw), pitch: 0.0, rate: 6);
    if (_t < TrailerPlan.settleSec) return const FlightInput();
    if (flightClip) {
      final view = _view;
      if (view == null) throw StateError('Sin lago con montaña.');
      final clip = _clip ??= FlightClip(_game, view, _note);
      if (!clip.prepare(1 / 60)) return const FlightInput();
    }
    if (TitanClip.on) {
      final view = _view;
      if (view == null) throw StateError('Sin lago con montaña.');
      final clip = _titanClip ??= TitanClip(_game, _camp, view, _noteNow);
      if (TitanClip.stills) {
        _state('fotos');
        _next(_Beat.clip);
        return const FlightInput();
      }
      if (!clip.prepare(1 / 60)) return clip.input();
    }
    // Por cuadros, el audio tiene que estar listo antes del primero.
    if (TrailerCapture.on && !MusicController.ready && _t < 40) {
      return const FlightInput();
    }
    if (!TitanClip.on) {
      _game.setHour(_startH);
      _forceWeather(0);
    }
    _rec = 0;
    if (TrailerCapture.on) {
      if (MusicController.ready) {
        MusicController.startRecording();
      } else {
        _note('El audio no arrancó: el video va sin sonido.');
      }
    }
    _state('grabar');
    _next(mirrorTest
        ? _Beat.mirror
        : soundFlight
            ? _Beat.mount
            : flightClip || TitanClip.on
                ? _Beat.clip
                : _Beat.still);
    return const FlightInput();
  }

  FlightInput? _flyClip(double dt) {
    final titan = _titanClip;
    if (titan != null) {
      if (TitanClip.stills ? titan.photos(1 / 60) : titan.frame(dt, _t)) {
        _next(_Beat.end);
        _finish();
      }
      return titan.input();
    }
    if (_clip!.frame(dt, _t)) {
      _next(_Beat.end);
      _finish();
    }
    return const FlightInput();
  }

  bool Function()? _handsBefore;

  /// El clima forzado, sin fundido (forzado desde hace un minuto del
  /// mundo).
  void _forceWeather(double intensity) =>
      _game.weather?.force(intensity, _game.worldTime - 60);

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
    if (k1 > 0.95) _shot('1_montana');
    if (k1 >= 1) _next(_Beat.night);
    return const FlightInput();
  }

  FlightInput? _night(double dt) {
    final k = (_t / TrailerPlan.nightSec).clamp(0.0, 1.0);
    _game.setHour(TrailerPlan.timelapseHour(k, _startH, _endH));
    // Casi quieta: un giro mínimo, para que no sea una foto.
    final k0 = ((_t - dt) / TrailerPlan.nightSec).clamp(0.0, 1.0);
    _look(-0.04 * (TrailerPlan.smooth(k) - TrailerPlan.smooth(k0)), 0);
    if (k > TrailerPlan.duskAt - 0.04) _shot('2_atardecer');
    if (k > (TrailerPlan.duskAt + TrailerPlan.dawnAt) / 2) _shot('3_noche');
    if (k > 0.93) _shot('4_amanecer');
    // En plena noche se carga un poco el cielo: más nubes para cruzar,
    // sin lluvia (`clima`: 0,32 → cobertura ~0,52, sin gotas).
    if (k > 0.5 && !_did2) {
      _did2 = true;
      _forceWeather(TrailerPlan.cloudyIntensity);
    }
    if (_t >= TrailerPlan.callAt && !_did1) {
      _did1 = true;
      _game.callBird();
    }
    if (k >= 1) _next(_Beat.mount);
    return const FlightInput();
  }

  FlightInput? _mount(double dt) {
    if (soundFlight && !_did3) {
      _did3 = true;
      _game.callBird();
      _note('Llama al ave a los ${_rec.toStringAsFixed(2)} s del audio.');
    }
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
    if (ride.mounted && soundFlight) {
      _note('Montó a los ${_rec.toStringAsFixed(2)} s del audio.');
      _next(_Beat.cruise);
      return const FlightInput();
    }
    if (ride.mounted) {
      _planClimb();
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

  /// La subida por donde hay nubes (con el reloj de ahora: se mueven con
  /// el viento y con la hora).
  void _planClimb() {
    final w = _game.flightWorld;
    final b = _game.localState.bird.body;
    final up = b.position.normalized();
    final look = _view?.look ?? _flatTo(up, b.forward);
    const cycle = DayCycle();
    final t0 = _game.worldTime;
    final sunFlat = _flatTo(up, cycle.sunDirection(t0));
    final f = _game.cloudField;
    final watch = Stopwatch()..start();
    final plan = ClimbPath.plan(
      start: b.position.clone(),
      away: -look,
      sunFlat: sunFlat,
      radius: w.seaRadius,
      seconds: TrailerPlan.climbSec,
      low: (p, t) => f?.density(p, t0 + t) ?? 0,
      high: (p, t) => f?.high.density(p, t0 + t) ?? 0,
    );
    _path = plan.path;
    _note('Subida: ${watch.elapsedMilliseconds} ms; nube cruzada '
        '${plan.clouds.toStringAsFixed(1)}, nube alta debajo de donde se '
        'suelta ${plan.below.toStringAsFixed(1)}.');
  }

  FlightInput? _climb(double dt) {
    final b = _game.localState.bird.body;
    final path = _path!;
    final k = (_t / TrailerPlan.climbSec).clamp(0.0, 1.0);
    b.position.setFrom(path.at(k));
    final heading = path.heading(k);
    b.forward = heading.clone();
    _flat = heading;
    final alt = path.altitude(k);
    if (alt > 70) _shot('7_entra_nubes');
    if (alt > 250) _shot('8_sobre_nubes');
    if (alt > 500) _shot('9_capa_alta');
    if (k > 0.9) _shot('10_cima');
    if (k >= 1) {
      // Soltarse en la cima: la vista a pie queda en 3.ª.
      _game.footFirstPerson = false;
      _back = -heading;
      _game.interact();
      _note('Se soltó a ${alt.toStringAsFixed(0)} u sobre el mar.');
      _next(_Beat.fall);
      return const FlightInput();
    }
    return FlightInput(
      pitch: 0.75,
      action: (_t * 3.2).floor().isEven,
    );
  }

  double _fallTop = 0;

  FlightInput? _fall(double dt) {
    final ride = _game.localState;
    final sea = _game.flightWorld.seaRadius;
    if (_t <= TrailerPlan.plungeSec && !ride.mounted) {
      // La picada del guion: la altura con easing; lo horizontal, la
      // física. Al terminar sigue la caída de verdad, ya abierto.
      final r = ride.rider;
      if (_t <= dt + 1e-9) _fallTop = r.position.length - sea;
      final alt = _fallTop - TrailerPlan.plunge(_t);
      final v = (TrailerPlan.plunge(_t) - TrailerPlan.plunge(_t - dt)) / dt;
      r.position.setFrom(r.position.normalized() * (sea + alt));
      r.climb = -math.max(v, 8.0);
      // El ave baja con la picada (sin eso quedaba 280 u arriba y no
      // llegaba): la atrapada sigue siendo la del juego.
      final b = ride.bird.body;
      final drop = TrailerPlan.plunge(_t) - TrailerPlan.plunge(_t - dt);
      b.position.setFrom(b.position.normalized() * (b.position.length - drop));
    }
    if (_t > 0.8) _shot('11_cayendo');
    if (_t > 2.2) _shot('12_mundo_abajo');
    if (_t >= TrailerPlan.fallCallAt && !_did1) {
      _did1 = true;
      _game.callBird();
    }
    if (_did1 && _t > TrailerPlan.fallCallAt + 0.8) _shot('13_ave_viene');
    if (ride.mounted) {
      _shot('14_atrapado');
      // El cielo vuelve a despejarse de a poco (las nubes tapaban la
      // montaña al final): fundido del clima ya empezado.
      _game.weather?.force(0, _game.worldTime - 8);
      _note('El ave lo atrapó a los ${_t.toStringAsFixed(1)} s de soltarse, '
          'a ${(ride.rider.position.length - _game.flightWorld.seaRadius).toStringAsFixed(0)} u.');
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
    // En picada (W) cruza la nube de abajo; después se abre (S) para que
    // el ave lo alcance.
    if (_t < TrailerPlan.fallDiveSec) return const FlightInput(pitch: 1);
    if (_t >= TrailerPlan.fallBrakeAt) return const FlightInput(pitch: -1);
    return const FlightInput();
  }

  void _startDescent() {
    final b = _game.localState.bird.body;
    final w = _game.flightWorld;
    _from = b.position.clone();
    _fromAlt = _from.length - w.seaRadius;
    final spot = _spot;
    final up0 = (spot?.stand ?? _from).normalized();
    final toLake = _view?.look ??
        (spot == null ? _flatTo(up0, b.forward) : _flatTo(up0, spot.lake - spot.stand));
    // Se posa pegado a la orilla, 3,5 u tierra adentro y un poco a la
    // derecha (a un costado se iba al agua donde la orilla se curva): el
    // viajero baja a la derecha y camina hasta el borde; el ave queda
    // detrás, fuera de cuadro.
    final right = toLake.cross(up0)..normalize();
    var endDir = (spot?.stand ?? _from).normalized();
    if (spot != null) {
      // Detrás de la orilla (a un costado, donde la orilla se curva, el
      // viajero bajaba al agua): la cámara fija del final mira el lago y
      // el ave se posa a su espalda.
      for (final (back, side) in const [(3.5, 1.5), (3.5, -1.5), (5.0, 0.0)]) {
        final p = spot.stand - toLake * back + right * side;
        final d = p.normalized();
        if (!w.isWater(d) && !w.isWater((p + right * 2.6).normalized())) {
          endDir = d;
          break;
        }
      }
    }
    _landAt = endDir * w.surfaceRadius(endDir);
    // Llega desde tierra hacia el lago: la montaña queda delante.
    final viaDir = (_landAt - toLake * 150).normalized();
    _via = viaDir * w.seaRadius;
    _viaAlt = math.max(w.surfaceRadius(viaDir) - w.seaRadius + 60, 60);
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
    if (heading.length2 > 0.5 && (b.position - before).length > 1e-3) {
      // El ave mira hacia donde va (suave).
      final f = b.forward + (heading - b.forward) * (1 - math.exp(-6 * dt));
      b.forward = _flatTo(pos, f);
      _descHeading = heading;
    }
    if (k > 0.25) _shot('15_picada');
    if (k > 0.6) _shot('16_montana_delante');
    if (k > 0.72) _shot('16_1_bajando');
    if (k > 0.78) _shot('16_2_bajando');
    if (k > 0.84) _shot('16_3_bajando');
    if (k > 0.9) _shot('17_llegando');
    if (k >= 1) {
      b.speed = 0;
      _next(_Beat.land);
      return const FlightInput();
    }
    return FlightInput(pitch: k < 0.7 ? -0.35 : 0);
  }

  vm.Vector3 _descHeading = vm.Vector3.zero();
  vm.Vector3? _camHeading;

  FlightInput? _land(double dt) {
    final ride = _game.localState;
    final b = ride.bird.body;
    final w = _game.flightWorld;
    // Baja los últimos 2 u despacio, quieta sobre el lugar (sin la
    // rapidez de la física, que la llevaba al lago); se posa sola.
    if (!b.isGrounded && _t < 1.6) {
      final dir = b.position.normalized();
      final to = _landAt.normalized();
      final up = (dir + (to - dir) * (1 - math.exp(-8 * dt))).normalized();
      b.speed = 0;
      b.climb = 0;
      final ground = w.surfaceRadius(up) + ride.bird.genome.groundOffset;
      final target = ground + (b.position.length - ground) *
          math.exp(-4 * dt);
      b.position.setFrom(up * target);
      b.speed *= math.exp(-3 * dt);
    }
    if ((b.isGrounded || _t > 1.8) && !_did1) {
      _did1 = true;
      _shot('18_posada');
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
    // Camina a la orilla (el ave queda al costado) con la caña en la mano.
    if (spot != null && !_walked) {
      _aimAt(_target(), pitch: 0.12, rate: 5);
      final me = _game.localState.rider.position;
      final up = me.normalized();
      final gap = spot.stand - me;
      final flat = gap - up * gap.dot(up);
      // Con margen: caminando no frena en seco (con 0,8 u entraba al agua).
      final ahead = (me + _flatTo(up, flat) * 2.5).normalized();
      if (flat.length > 0.9 &&
          _t < 3.0 &&
          !_game.flightWorld.isWater(ahead)) {
        return const FlightInput(pitch: 1);
      }
      _walked = true;
      _t = 0;
    }
    // Apunta al agua cerca (el corcho cae a unos 6–9 u) y, lanzado, sube
    // la vista a la montaña y su reflejo.
    _aimAt(_target(), pitch: _did3 ? 0.04 : 0.24, rate: _did3 ? 1.6 : 4);
    if (_t > 0.8 && !_did2) {
      _did2 = true;
      _shot('19_cana');
      _camp.use();
      _mark = _clock;
    }
    if (_did2 && !_did3 && _clock - _mark >= TrailerPlan.chargeSec) {
      _did3 = true;
      _camp.useUp();
      _mark = _clock;
    }
    if (_did3 && _clock - _mark > 0.9) _shot('20_lanzado');
    if (_did3 && _clock - _mark > TrailerPlan.endShotSec - 0.4) {
      _shot('21_reflejo');
    }
    if (_did3 && _clock - _mark > TrailerPlan.endShotSec) {
      _next(_Beat.end);
      _finish();
    }
    return const FlightInput();
  }

  // ── La cámara ──────────────────────────────────────────────────────

  /// En la subida, la caída y la picada la cámara del guion se mezcla con
  /// la de siempre. Subiendo va detrás del ave mirando adelante y un poco
  /// arriba (las nubes pasan, el sol); cayendo sube detrás del viajero y
  /// se inclina a mirar abajo (el mundo bajo las nubes); en la picada va
  /// detrás del ave con la montaña en cuadro. Se suaviza relativa al
  /// viajero: al cambiar de parte no salta.
  void _blendCamera(double dt) {
    final active = _beat == _Beat.climb ||
        _beat == _Beat.fall ||
        _beat == _Beat.descend ||
        (_beat == _Beat.land && !_did1);
    final want = active ? 1.0 : 0.0;
    _override = want > _override
        ? math.min(want, _override + dt / 0.9)
        : math.max(want, _override - dt / 0.9);
    if (_override <= 0) {
      _camOff = null;
      _camView = null;
      _game.followOverride(null, null, 0);
      return;
    }
    final r = _game.localState.rider.position;
    final up = r.normalized();
    vm.Vector3 off, view;
    var rate = 4.0;
    if (_beat == _Beat.climb) {
      final k = (_t / TrailerPlan.climbSec).clamp(0.0, 1.0);
      off = _flat * -_climbBack + up * 2.2;
      // Arriba al subir; al llegar a la cima, un poco abajo del horizonte
      // (el mar de nubes bajo el sol).
      final top = TrailerPlan.smooth((k - 0.7) / 0.3);
      final lift = 0.2 * (1 - top) - 0.22 * top;
      view = (_flat + up * lift)..normalize();
      // En la cima, hacia el sol si está adelante (el sol fuerte sobre las
      // nubes).
      const cycle = DayCycle();
      final sun = cycle.sunDirection(_game.worldTime);
      if (_flatTo(up, sun).dot(_flat) > 0.1 && sun.dot(up) > 0) {
        final w = 0.2 * TrailerPlan.smooth((k - 0.65) / 0.3);
        view = (view * (1 - w) + sun * w)..normalize();
      }
    } else if (_beat == _Beat.fall) {
      // Sube detrás y arriba, y mira abajo.
      final d = TrailerPlan.fallCamDistance(_t);
      off = _back * (d * 0.7) + up * (d * 1.2);
      view = (up * -0.9 - _back * 0.45)..normalize();
      rate = 1.8;
    } else {
      // El rumbo, suave; al final, el del lago (cerca del suelo el de la
      // posición se volvía inestable y la cámara quedaba mirando al cielo).
      final kd = _beat == _Beat.land
          ? 1.0
          : (_t / TrailerPlan.descendSec).clamp(0.0, 1.0);
      final want = _descHeading.length2 > 0.5 ? _descHeading : _flat;
      final end = TrailerPlan.smooth((kd - 0.75) / 0.2);
      final target = _flatTo(up, want * (1 - end) + _flat * end);
      final h = _camHeading ??= target.clone();
      h
        ..add((target - h)..scale(1 - math.exp(-3 * dt)))
        ..setFrom(_flatTo(up, h));
      final heading = h;
      off = heading * -10 + up * 3.2;
      final eye = r + off;
      final toBird = (r + up * 0.8 - eye)..normalize();
      final peak = _peak;
      view = peak == null
          ? toBird
          : ((peak - eye).normalized() * 0.45 + toBird * 0.55)
        ..normalize();
      // El final: la cámara baja a la orilla, a la altura de la cabeza,
      // mirando el lago y la montaña, y ahí espera al viajero (detrás del
      // ave, entre los árboles de la orilla, solo se veían hojas).
      final spot = _spot;
      final fix = TrailerPlan.smooth((kd - 0.68) / 0.22);
      if (spot != null && fix > 0) {
        final sup = spot.stand.normalized();
        final look = _view?.look ?? _flatTo(sup, spot.lake - spot.stand);
        final eyeAt = sup *
                (_game.flightWorld.surfaceRadius(sup) + TrailerPlan.shoreEye) -
            look * 1.2;
        // En arco por encima de las copas (en línea recta cruzaba un
        // árbol: un cuadro entero verde).
        off = off * (1 - fix) +
            (eyeAt - r) * fix +
            up * (14 * math.sin(math.pi * fix));
        final toIt = (r + up * 0.6 - eyeAt)..normalize();
        final calm = (look + sup * 0.05)..normalize();
        final see = (toIt * 0.4 + calm * 0.6)..normalize();
        view = (view * (1 - fix) + see * fix)..normalize();
      }
      // Nunca más de ~8° hacia arriba: la montaña y el lago en cuadro.
      final rise = view.dot(up);
      if (rise > 0.14) view = (view - up * (rise - 0.14))..normalize();
      rate = 2.5;
    }
    final k = 1 - math.exp(-rate * dt);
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

  /// Además queda en `notas.txt` en el momento (si se cierra a medias).
  void _noteNow(String s) {
    _note(s);
    try {
      File('$dir${Platform.pathSeparator}notas.txt')
          .writeAsStringSync('$s\n', mode: FileMode.append);
    } on FileSystemException {
      // Nada.
    }
  }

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
