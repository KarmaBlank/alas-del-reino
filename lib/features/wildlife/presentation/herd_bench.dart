import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../world/presentation/world_game.dart';
import '../domain/game_animals.dart';
import 'fauna_bodies.dart';
import 'fauna_photo.dart';
import 'wild_controller.dart';

/// `--rebano <carpeta>` (`fauna_por_planeta.md` §6, «Rendimiento»): el
/// viajero quieto en un llano y un rebaño de [count] animales sueltos
/// delante, todos a la vista. Mide [seconds] s de cuadros y escribe la
/// media y los percentiles en `rebano.txt`. Con `--sin-cuerpos`, el mismo
/// rebaño con el dibujo simple (la comparación A/B).
class HerdBench {
  HerdBench(this.dir);

  final String dir;

  static String? on;
  static const count = 20, seconds = 25.0, warmup = 6.0;

  static const _mix = [
    Animals.deer,
    Animals.aurochs,
    Animals.sheep,
    Animals.pig,
    Animals.goat,
    Animals.boar,
  ];

  static void start() {
    final d = on;
    if (d == null) return;
    final run = HerdBench(d);
    var last = DateTime.now();
    Timer.periodic(const Duration(milliseconds: 16), (t) {
      final now = DateTime.now();
      final dt = (now.difference(last).inMicroseconds / 1e6).clamp(0.0, 0.1);
      last = now;
      if (!run.tick(dt)) t.cancel();
    });
  }

  double _clock = 0, _at = 0;
  int _phase = 0;
  vm.Vector3? _spot, _dir, _eye, _look;
  void Function(double dt)? _hook;
  final List<double> _frames = [];
  int _bodiesSeen = 0;

  bool tick(double dt) {
    if (_phase == 9) return false;
    final wild = WildController.live;
    if (wild == null) return true;
    final game = wild.game;
    if (!game.loadTimes.containsKey('shaders')) return true;
    _clock += dt;
    _hookCamera(game, wild);
    final w = game.flightWorld;
    final r = game.localState.rider;
    switch (_phase) {
      case 0:
        if (_clock < 12) return true;
        if (game.localState.mounted) return true;
        if (game.firstPersonAmount > 0.01) {
          game.zoom(40);
          return true;
        }
        final flat = FaunaPhoto.flatSpot(w, r.position);
        if (flat == null) {
          _write('rebano.txt', 'sin llano');
          _phase = 9;
          return false;
        }
        _spot = flat.$1;
        _dir = flat.$2;
        final up = _spot!.normalized();
        final side = up.cross(_dir!)..normalize();
        final rand = math.Random(7);
        // En un abanico de 3–9 u delante, mirando a lados al azar.
        for (var i = 0; i < count; i++) {
          final def = _mix[i % _mix.length];
          final ahead = 3 + rand.nextDouble() * 6;
          final across = (rand.nextDouble() * 2 - 1) * 4;
          final at = _spot! + _dir! * ahead + side * across;
          final a = rand.nextDouble() * 2 * math.pi;
          final h = _dir! * math.cos(a) + side * math.sin(a);
          wild.debugPlace(def, at, h, id: 991000 + i, frozen: false);
        }
        _eye = _spot! + up * 1.2 - _dir! * 1.5;
        _look = _spot! + _dir! * 6;
        _phase = 1;
        _at = _clock;
      case 1:
        FaunaPhoto.stand(w, r, _spot!, _dir!);
        if (_clock - _at < warmup) return true;
        _phase = 2;
        _at = _clock;
        _write('estado.txt', 'midiendo');
      case 2:
        FaunaPhoto.stand(w, r, _spot!, _dir!);
        if (_clock - _at < seconds) return true;
        _report();
        _write('estado.txt', 'fin');
        _phase = 9;
    }
    return true;
  }

  void _hookCamera(WorldGame game, WildController wild) {
    if (_hook != null && identical(game.onBuildFrame, _hook)) return;
    final previous = game.onBuildFrame;
    _hook = (dt) {
      previous?.call(dt);
      if (_eye != null) {
        game.followOverride(_eye, (_look! - _eye!)..normalize(), 1);
      }
      if (_phase == 2 && dt > 0) {
        _frames.add(dt * 1000);
        _bodiesSeen = math.max(_bodiesSeen, wild.faunaBodies?.count ?? 0);
      }
    };
    game.onBuildFrame = _hook;
  }

  void _report() {
    final f = [..._frames]..sort();
    double p(double q) =>
        f.isEmpty ? 0 : f[((f.length - 1) * q).round().clamp(0, f.length - 1)];
    final mean = f.isEmpty ? 0 : f.reduce((a, b) => a + b) / f.length;
    _write(
      'rebano.txt',
      'cuadros ${f.length}\n'
          'cuerpos ${FaunaBodies.off ? 'no' : 'si'} '
          '(max a la vez $_bodiesSeen)\n'
          'media ${mean.toStringAsFixed(2)} ms\n'
          'p50 ${p(0.5).toStringAsFixed(2)} ms\n'
          'p95 ${p(0.95).toStringAsFixed(2)} ms\n'
          'p99 ${p(0.99).toStringAsFixed(2)} ms\n',
    );
  }

  void _write(String name, String text) {
    try {
      File('$dir/$name').writeAsStringSync(text);
    } catch (_) {}
  }
}
