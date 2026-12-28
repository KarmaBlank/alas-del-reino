import 'dart:async';
import 'dart:isolate';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../loop/data/home_shrine.dart';
import '../../loop/domain/shrine_field.dart';
import '../../world/data/planet_flight_world.dart';
import '../../planet/domain/biome.dart';
import '../../sky/domain/breeze.dart';
import '../../world/presentation/world_game.dart';
import '../data/music_engine.dart';
import '../data/music_settings_store.dart';
import '../domain/ambient_director.dart';
import '../domain/music_director.dart';
import '../domain/sfx_rules.dart';
import '../domain/world_sounds.dart' show SwimStrokes;
import 'game_sounds.dart';

/// La música del mundo (`audio.md` §8, §8.8): cada 0,5 s mira dónde
/// estás y qué pasa, elige el tema (o el silencio de la pelea) y, si
/// cambia, se lo dice al isolate que la sintetiza. Cada cuadro cuenta
/// los pasos y los hilos de viento (§10). En el hilo del juego cuesta
/// casi nada.
class MusicController {
  MusicController(this.game, {required this.fighting}) {
    _live = this;
  }

  final WorldGame game;

  /// Hay una pelea mía en curso.
  final bool Function() fighting;

  final MusicDirector _director = MusicDirector();
  SendPort? _port;
  bool _starting = false;
  Map<String, Object?>? _lastPlay;
  double _acc = 0;
  ShrineField? _shrines;

  static MusicController? _live;
  static double? _volume;
  static double? _ambientVolume;
  AmbientLevels? _lastAmbient;
  final StepClock _steps = StepClock();
  final SwimStrokes _swim = SwimStrokes();

  /// Roce al deslizarse (`flight.md` «Deslizarse con C»).
  double _slideRub = 0;
  final math.Random _rng = math.Random(5);

  /// El video por cuadros (`trailer.md` §6): la mezcla no suena, avanza
  /// con cada cuadro del juego y se graba en un `.wav`.
  static bool capture = false;

  /// El isolate ya está (en [capture], para no perder el principio).
  static bool get ready => _live?._port != null;

  /// Desde ahora se graba (en [capture]).
  static void startRecording() => _live?._send({'record': true});

  /// Hasta acá se graba (el último cuadro del video).
  static void stopRecording() => _live?._send({'record': false});

  /// Escribe el `.wav` grabado en [path]; true si quedó.
  static Future<bool> saveRecording(String path) async {
    final port = _live?._port;
    if (port == null) return false;
    final rx = ReceivePort();
    port.send({'save': path, 'reply': rx.sendPort});
    try {
      final ok = await rx.first.timeout(const Duration(seconds: 20));
      return ok == true;
    } on TimeoutException {
      return false;
    } finally {
      rx.close();
    }
  }

  /// Manda un efecto al isolate (`audio.md` §10); sin isolate, nada.
  static void playSfx(SfxEvent e) => _live?._send({'sfx': e.toList()});

  /// Volumen de la música (0..1; por defecto 0,6), guardado en ajustes.
  static double get volume =>
      _volume ??= (MusicSettingsStore.loadVolume() ?? 0.6).clamp(0.0, 1.0);

  static set volume(double v) {
    _volume = v.clamp(0.0, 1.0);
    _live?._send({'volume': _volume});
  }

  static void saveVolume() => MusicSettingsStore.saveVolume(volume);

  /// Volumen del ambiente (0..1; por defecto 0,6), guardado en ajustes
  /// (`audio.md` §9.2).
  static double get ambientVolume => _ambientVolume ??=
      (MusicSettingsStore.loadAmbientVolume() ?? 0.6).clamp(0.0, 1.0);

  static set ambientVolume(double v) {
    _ambientVolume = v.clamp(0.0, 1.0);
    _live?._send({'ambientVolume': _ambientVolume});
  }

  static void saveAmbientVolume() =>
      MusicSettingsStore.saveAmbientVolume(ambientVolume);

  /// Un cuadro del juego.
  void frame(double dt) {
    if (capture) _send({'render': dt});
    _effects(dt);
    _acc += dt;
    if (_acc < 0.5) return;
    final step = _acc;
    _acc = 0;
    _start();
    final MusicContext c;
    final AmbientContext a;
    try {
      (c, a) = _context();
    } catch (_) {
      return; // El mundo todavía no está.
    }
    // Ambiente (§9): se manda si algo cambió; el isolate funde.
    final levels = AmbientDirector.levels(a);
    final last = _lastAmbient;
    if (last == null || !last.near(levels)) {
      _lastAmbient = levels;
      _send({'ambient': levels.toList()});
    }
    final change = _director.update(c, step);
    if (change == null) return;
    _lastPlay = {
      'play': change.theme?.name,
      'in': change.fadeIn,
      'out': change.fadeOut,
    };
    _send(_lastPlay!);
  }

  /// Pasos, roce de hierbas y soplo de los hilos (§10.2–§10.4).
  void _effects(double dt) {
    if (_port == null) return;
    try {
      final s = game.localState;
      final body = s.active;
      final speed = body.speed.abs();
      final moving = body.isGrounded &&
          !body.inWater &&
          speed > SfxRules.minStepSpeed;
      final cycles =
          s.mounted ? SfxRules.birdCycles : SfxRules.travelerCycles(speed);
      final sliding = !s.mounted && body.sliding && body.isGrounded;
      if (game.onCreature) {
        // En una criatura suenan sus patas al pisar, no un reloj
        // (§10.2): así el galope suena «ta-ta-tam».
        final td = game.creatureTouchdowns;
        final n = td - _mountSteps;
        _mountSteps = td;
        if (n > 0 && n < 8 && body.isGrounded && !body.inWater) {
          // El roce de hierbas, una vez por ciclo, no por pata.
          _mountBrush += n;
          final brush = _mountBrush >= 4;
          if (brush) _mountBrush = 0;
          _footstep(body.position,
              mounted: true, size: game.creatureSize, brush: brush);
        }
      } else if (_steps.advance(dt, cycles, moving: moving && !sliding) > 0) {
        _footstep(body.position, mounted: s.mounted);
      }
      // Nadando (§10.11): una brazada grave y lenta cada tanto, del
      // viajero, del ave o de la montura (más grave si es grande, no más
      // fuerte). Buceando, nada: abajo todo va apagado.
      final stroke = _swim.step(dt,
          // A pie, solo nadando: vadeando no hay brazadas (§5.4.2 de
          // `pesca_y_cocina.md`).
          swimming: !body.isDiving && (s.mounted ? body.inWater : body.afloat),
          speed: speed,
          size: game.onCreature
              ? game.creatureSize
              : (s.mounted ? 1.6 : 0));
      if (stroke != null) playSfx(stroke);
      // Deslizando: un roce suave y seguido, más fuerte con la rapidez.
      _slideRub -= dt;
      if (sliding && _slideRub <= 0) {
        _slideRub = 0.11;
        playSfx(SfxEvent(SfxKind.brush,
            gain: (0.15 + 0.05 * speed).clamp(0.0, 0.5),
            pitch: 0.7 + 0.03 * speed,
            pan: 0.5));
      }
      final wisps = game.windWisps;
      if (wisps != null) {
        // En calma el soplo casi no se oye; con la brisa, sí (§9.5).
        final breeze = 0.3 + 0.7 * _wind(body.position).gust;
        for (final life in wisps.takeBirths()) {
          if (wisps.strength < 0.05) continue;
          final side = _rng.nextBool();
          playSfx(SfxEvent(
            SfxKind.whoosh,
            gain: wisps.strength * breeze * (0.6 + 0.4 * _rng.nextDouble()),
            pan: side ? 0.15 : 0.85,
            length: life,
          ));
        }
      }
    } catch (_) {
      // El mundo todavía no está.
    }
  }

  /// La ráfaga y el viento base donde está el jugador (§9.5): del clima
  /// si lo da, si no del reloj de brisas.
  ({double gust, double base}) _wind(vm.Vector3 pos) {
    final t = game.worldTime;
    return GameSounds.windAt?.call(pos, t) ?? (gust: Breeze.at(t), base: 0);
  }

  int _mountSteps = 0, _mountBrush = 0;

  /// [size]: el tamaño de la criatura montada (más grande, más grave);
  /// 0 en el ave.
  void _footstep(vm.Vector3 pos,
      {required bool mounted, double size = 0, bool brush = true}) {
    final dir = pos.normalized();
    final world = game.flightWorld;
    final ground = world.surfaceRadius(dir);
    final sample = world.sampler.sample(dir.x, dir.y, dir.z);
    final c = sample.color;
    final surface = SfxRules.surface(sample.biome,
        r: c.r, g: c.g, b: c.b, underSea: ground < world.seaRadius);
    // El viajero (1,8 ×) pisa grave; la montura, más grave y fuerte.
    // Corriendo, cada apoyo pesa: más grave, no más seguido (§10.2).
    final run = mounted
        ? 0.0
        : ((game.localState.active.speed.abs() - 2.2) / 2).clamp(0.0, 1.0);
    final pitch = size > 0
        ? (0.75 / math.sqrt(size)).clamp(0.45, 0.9)
        : mounted
            ? 0.65
            : 0.85 - 0.1 * run;
    final pan = 0.5 + (_steps.foot == 0 ? -0.06 : 0.06);
    playSfx(SfxEvent(SfxKind.step,
        surface: surface,
        // La criatura, cada pata, suave: son 3–4 por ciclo (§10.2).
        gain: size > 0 ? 0.45 : (mounted ? 1.2 : 0.9 - 0.15 * run),
        pitch: pitch,
        pan: pan));
    final tall = GameSounds.tallPlantsNear?.call(pos, SfxRules.brushRadius) ??
        false;
    final rub = brush ? SfxRules.brush(tallPlants: tall, surface: surface) : 0.0;
    if (rub > 0) {
      playSfx(SfxEvent(SfxKind.brush, gain: rub, pitch: pitch, pan: pan));
    }
  }

  void dispose() {
    _send({'stop': true});
    _port = null;
    if (identical(_live, this)) _live = null;
  }

  void _start() {
    if (_starting) return;
    _starting = true;
    spawnMusicEngine(capture: capture).then((port) {
      if (port == null || !identical(_live, this)) {
        port?.send({'stop': true});
        return;
      }
      _port = port;
      port.send({'volume': volume});
      port.send({'ambientVolume': ambientVolume});
      final amb = _lastAmbient;
      if (amb != null) port.send({'ambient': amb.toList()});
      final play = _lastPlay;
      if (play != null) port.send(play);
    });
  }

  void _send(Map<String, Object?> m) => _port?.send(m);

  (MusicContext, AmbientContext) _context() {
    final s = game.localState;
    final pos = s.active.position;
    final dir = pos.normalized();
    final world = game.flightWorld;
    final ground = world.surfaceRadius(dir);
    final biome = world.sampler.sample(dir.x, dir.y, dir.z).biome;
    final cfg = game.config;
    if (cfg != null) {
      _shrines ??= ShrineField(
        seed: cfg.seed,
        seaRadius: world.seaRadius,
        surfaceRadius: world.surfaceRadius,
        // Los de agua también (`coop_loop.md` §4.3).
        seabed: world.floorRadius,
        homeSpot: HomeShrine.of(world.sampler),
      );
    }
    final shrines = _shrines;
    final forest = biome == Biome.forest ||
        biome == Biome.coldForest ||
        biome == Biome.swamp;
    final height = pos.length - ground;
    final (water, sea) = _waterAround(world, pos);
    final wind = _wind(pos);
    final music = MusicContext(
      daylight: game.daylight,
      flying: s.mounted && !s.bird.body.isGrounded,
      heightAboveGround: height,
      forest: forest,
      nearShrine: shrines != null &&
          shrines.near(vm.Vector3.copy(pos), MusicDirector.shrineRadius).isNotEmpty,
      fighting: fighting(),
    );
    return (
      music,
      AmbientContext(
        heightAboveGround: height,
        speed: s.active.velocity.length,
        daylight: game.daylight,
        forest: forest,
        cloud: game.cloudInside,
        breeze: wind.gust,
        windBase: wind.base,
        underwater: game.underwaterAmount,
        water: water,
        sea: sea,
      ),
    );
  }

  /// Cuánta agua hay cerca (§9.6): 8 rumbos a 2, 5 y 10 u (los cercanos
  /// pesan más), más el punto mismo. Cada ½ s: 25 preguntas, barato.
  /// También cuánto es mar (la marejada más alta en los puntos con agua:
  /// parado en la arena, la del punto mismo es casi 0).
  static (double, double) _waterAround(PlanetFlightWorld w, vm.Vector3 pos) {
    final up = pos.normalized();
    final t = (up.x.abs() < 0.9 ? vm.Vector3(1, 0, 0) : vm.Vector3(0, 0, 1))
        .cross(up)
      ..normalize();
    final b = up.cross(t)..normalize();
    final r = pos.length;
    var got = 0.0, all = 1.0, sea = 0.0;
    void probe(vm.Vector3 d, double weight) {
      if (!w.isWater(d)) return;
      got += weight;
      sea = math.max(sea, w.sampler.swell(d.x, d.y, d.z));
    }

    probe(up, 1);
    const rings = [(2.0, 1.0), (5.0, 0.7), (10.0, 0.4)];
    for (final (dist, weight) in rings) {
      for (var k = 0; k < 8; k++) {
        final a = k * math.pi / 4;
        final p = (pos + t * (dist * math.cos(a)) + b * (dist * math.sin(a)))
          ..scale(1 / r);
        p.normalize();
        probe(p, weight);
        all += weight;
      }
    }
    return ((got / all * 1.4).clamp(0.0, 1.0), sea);
  }
}
