import 'dart:isolate';

import 'package:vector_math/vector_math.dart' as vm;

import '../../loop/domain/shrine_field.dart';
import '../../planet/domain/biome.dart';
import '../../world/presentation/world_game.dart';
import '../data/music_engine.dart';
import '../data/music_settings_store.dart';
import '../domain/ambient_director.dart';
import '../domain/music_director.dart';

/// La música del mundo (`audio.md` §8, §8.8): cada 0,5 s mira dónde
/// estás y qué pasa, elige el tema (o el silencio de la pelea) y, si
/// cambia, se lo dice al isolate que la sintetiza. En el hilo del juego cuesta casi nada.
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

  void dispose() {
    _send({'stop': true});
    _port = null;
    if (identical(_live, this)) _live = null;
  }

  void _start() {
    if (_starting) return;
    _starting = true;
    spawnMusicEngine().then((port) {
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
      );
    }
    final shrines = _shrines;
    final forest = biome == Biome.forest ||
        biome == Biome.coldForest ||
        biome == Biome.swamp;
    final height = pos.length - ground;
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
      ),
    );
  }
}
