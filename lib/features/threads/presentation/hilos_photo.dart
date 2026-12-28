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
import '../../flight/presentation/follow_camera.dart';
import '../../guide/data/practice_site.dart';
import '../../loop/data/home_shrine.dart';
import '../../loop/domain/shrine_field.dart';
import '../../world/presentation/world_game.dart';
import 'thread_controller.dart';

/// `--foto-hilos <carpeta>` (`santuarios_y_mazmorras.md` §3) con
/// `--prueba`: planea y tira el gancho a un árbol y a la criatura, desde el
/// suelo y el aire, en 1.ª y 3.ª persona. En cada foto el tiempo del juego
/// se detiene para que salga el instante; lo medido va a `medidas.txt`.
class HilosPhoto {
  HilosPhoto._();

  static String? dir;
  static HilosPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = HilosPhoto._();
    unawaited(run._go());
  }

  late WorldGame game;
  double _clock = 0;
  void Function(double)? _hook;
  vm.Vector3 Function()? _aim;
  final Map<String, List<double>> _speeds = {};

  FlightState get _me => game.localState.rider;
  FlightWorld get _w => game.flightWorld;

  Future<void> _go() async {
    while (CampController.live?.game.loadTimes.containsKey('shaders') != true) {
      await _wait(200);
    }
    game = CampController.live!.game;
    // Sin interfaz se esconden también las manos, y aquí son lo que se mira.
    CampController.live!.hideHands = () => false;
    final previous = game.onBuildFrame;
    _hook = (dt) {
      previous?.call(dt);
      _clock += dt * game.debugTimeScale;
      final a = _aim;
      if (a != null) _aimAt(a());
    };
    game.onBuildFrame = _hook;
    await _wait(12000);
    try {
      await _all();
    } catch (e, s) {
      _log('FALLÓ: $e\n$s');
    }
    ThreadController.debugHeld = false;
    game
      ..debugWalk = null
      ..debugJump = false
      ..debugTimeScale = 1;
    _write('estado.txt', 'fin');
  }

  Future<void> _all() async {
    final start = _me.position.clone();
    final hookOnly = Platform.environment['WORLDLOOM_HILOS'] == 'gancho';
    if (!hookOnly) await _shrine();
    _place(start, 0, _me.forward);
    await _game(4);
    final tree = _solidNear(start);
    if (tree == null) return _log('Sin árbol ni roca cerca.');
    final up = tree.normalized();
    final away = _clearSide(tree, 20) ?? _tangentTo(up, start - tree);
    for (final first in [true, false]) {
      final v = first ? '1p' : '3p';
      game.firstPersonView = first;
      if (hookOnly) {
        await _hookTree(tree, away, v);
        if (first) continue;
      } else {
        // Planeo: desde 26 u de alto hacia el árbol.
        _aim = () => _me.position + _me.forward * 10 - _me.up * 1.5;
        _place(tree + away * 40, 26, -away);
        await _clear();
        _place(tree + away * 40, 26, -away);
        await _game(0.35);
        game
          ..debugWalk = _me.forward.clone()
          ..debugJump = true;
        await _game(0.17);
        await _shot('planeo_${v}_1_tejiendo');
        await _game(1.2);
        await _shot('planeo_${v}_2');
        final from = _me.position.clone();
        final at = _clock;
        await _game(1.5);
        final s = _clock - at;
        _log(
          'Planeo $v: baja ${((from.length - _me.position.length) / s).toStringAsFixed(2)} u/s, '
          'avanza ${_me.speed.toStringAsFixed(2)} u/s, planeando ${_me.gliding}.',
        );
        final right = _me.forward.cross(_me.up);
        game.debugWalk = _tangentTo(_me.up, right);
        await _game(0.5);
        await _shot('planeo_${v}_3_girando');
        game
          ..debugWalk = null
          ..debugJump = false;
        await _game(3);

        await _hookTree(tree, away, v);

        // Soltarlo a medio camino, salir volando y abrir la tela.
        _place(tree + away * 26, 3, -away);
        _aim = () => tree + up * 1.0;
        ThreadController.debugHeld = true;
        await _game(0.9);
        ThreadController.debugHeld = false;
        _log(
          'Suelto $v: ${_me.velocity.length.toStringAsFixed(1)} u/s, impulso ${_me.fling}.',
        );
        await _game(0.15);
        game
          ..debugWalk = _me.forward.clone()
          ..debugJump = true;
        await _game(0.5);
        await _shot('gancho_${v}_4_y_planea');
        game
          ..debugWalk = null
          ..debugJump = false;
        await _game(2);
      }
      // A la criatura, desde el suelo y desde el aire.
      final cc = CreatureController.live;
      if (cc == null) continue;
      if (cc.party.party.isEmpty || first || hookOnly) {
        final sp = codexSpecies.firstWhere(
          (s) =>
              s.mount == MountKind.land &&
              s.plan == BodyPlan.quadruped &&
              s.maxSize > 0.8,
        );
        cc.party.add(Companion(genome: CreatureGenome(sp, 1), name: sp.name));
      }
      for (final high in [0.0, 14.0]) {
        final tag = high == 0 ? 'suelo' : 'aire';
        for (var k = 0; k < 6 && cc.debugCompanion == null; k++) {
          cc.debugSummon(cc.party.party.length - 1);
          await _game(2.5);
        }
        final c = cc.debugCompanion;
        if (c == null) {
          _log('No salió la criatura.');
          break;
        }
        await _game(1.5);
        final cu = c.center.normalized();
        final side = _tangentTo(cu, away);
        _aim = () => cc.debugCompanion?.center ?? _me.position + _me.forward;
        _place(c.center + side * 16, high, -side);
        await _game(high == 0 ? 0.7 : 0.3);
        ThreadController.debugHeld = true;
        await _game(0.3);
        await _shot('criatura_${v}_${tag}_1');
        final t0 = _clock;
        while (!cc.riding && _clock - t0 < 5) {
          await _wait(8);
        }
        _log(
          'Criatura $v desde el $tag: ${cc.riding ? 'montado a los ${(_clock - t0 + 0.3).toStringAsFixed(2)} s' : 'NO MONTÓ (a ${c.center.distanceTo(_me.position).toStringAsFixed(1)} u)'}.',
        );
        if (!cc.riding) _log(ThreadController.live!.debugLast);
        ThreadController.debugHeld = false;
        await _game(0.6);
        await _shot('criatura_${v}_${tag}_2');
        if (cc.riding) cc.debugDismount();
        await _game(2);
      }
    }
    _aim = null;
  }

  /// El gancho a algo sólido, desde el suelo, a 20 u.
  Future<void> _hookTree(vm.Vector3 tree, vm.Vector3 away, String v) async {
    _aim = () => tree;
    await _clear();
    _place(tree + away * 20, 0, -away);
    await _game(1.2);
    ThreadController.debugHeld = true;
    await _game(0.1);
    await _shot('gancho_${v}_1_vuela');
    await _hooked('Árbol $v', shot: 'gancho_${v}_2_jala');
    await _game(0.15);
    await _shot('gancho_${v}_3_llega');
    ThreadController.debugHeld = false;
    await _game(1.5);
    await _shot('gancho_${v}_5_arriba');
  }

  /// Desde qué lado de [target] se le ve a [far] u, sin lomas ni otros
  /// obstáculos entre medio.
  vm.Vector3? _clearSide(vm.Vector3 target, double far) {
    final up = target.normalized();
    final t = _tangentTo(up, vm.Vector3(0.3, 0.8, 0.5)), b = up.cross(t);
    for (var k = 0; k < 24; k++) {
      final a = 2 * math.pi * k / 24;
      final side = t * math.cos(a) + b * math.sin(a);
      final d = (target + side * far).normalized();
      if (_w.isWater(d)) continue;
      final eye = d * (_w.surfaceRadius(d) + 0.34);
      var ok = true;
      for (var s = 0.02; s < 0.8 && ok; s += 0.02) {
        final q = eye + (target - eye) * s;
        ok =
            q.length > _w.surfaceRadius(q.normalized()) + 0.12 &&
            _w.obstaclePush(q, 0.15) == null;
      }
      if (ok) return side;
    }
    return null;
  }

  /// El santuario del inicio (§1.1): desde donde apareces, a 800 u, de
  /// cerca, y al despertarlo.
  Future<void> _shrine() async {
    final s = game.flightWorld.sampler;
    final at = HomeShrine.of(s);
    if (at == null) return _log('Sin santuario del inicio.');
    final up = at.normalized();
    final start = PracticeSite.startOf(s);
    final to = _tangentTo(up, start - at);
    await _clear();
    game.firstPersonView = true;
    _aim = () => at + up * 26;
    for (final (name, from, wait) in [
      ('santuario_1_inicio', start, 4.0),
      ('santuario_2_800u', at + to * 800, 7.0),
      ('santuario_3_cerca', at + to * 55, 4.0),
    ]) {
      _place(from, 0, -to);
      await _game(wait);
      await _shot(name);
    }
    final c = ShrineField.homeCell;
    final field = shrineFieldOf(s);
    // Llegar lo despierta: camina los últimos 9 u.
    for (var k = 9.0; k > 4; k -= 0.5) {
      _place(field.at(c, c, c)!.position + to * k, 0, -to);
      await _wait(60);
    }
    await _shot('santuario_4_despierta');
    _place(at + to * 55, 0, -to);
    await _game(4);
    await _shot('santuario_5_despierto');
    // Uno de cada clase de lugar, los más cercanos (§2.1).
    final near = field.near(start, 9000)
      ..sort((a, b) => a.position
          .distanceToSquared(start)
          .compareTo(b.position.distanceToSquared(start)));
    for (final kind in [
      ShrineKind.cima,
      ShrineKind.orilla,
      ShrineKind.borde,
    ]) {
      final one = near.where((x) => x.kind == kind).firstOrNull;
      if (one == null) {
        _log('Sin santuario de ${kind.name} a 9 000 u.');
        continue;
      }
      final u = one.position.normalized();
      final away = _tangentTo(u, start - one.position);
      _aim = () => one.position + u * 16;
      for (final far in [260.0, 60.0]) {
        _place(one.position + away * far, 0, -away);
        await _game(far > 100 ? 8 : 4);
        await _shot('lugar_${kind.name}_${far.round()}');
      }
    }
    _aim = null;
  }

  /// A pie y sin criatura afuera: que no se cruce en el tiro.
  Future<void> _clear() async {
    if (game.localState.mounted) {
      game.restBird();
      await _game(1);
    }
    if (game.birdOut) game.storeBird();
    final cc = CreatureController.live;
    if (cc == null) return;
    if (cc.riding) {
      cc.debugDismount();
      await _game(1);
    }
    if (cc.debugCompanion != null) {
      cc.toggleCompanion();
      await _game(1);
    }
  }

  /// Espera a que prenda y llegue; anota rapidez y tiempo.
  Future<void> _hooked(String name, {required String shot}) async {
    final t0 = _clock;
    var top = 0.0, done = false, was = false;
    while (_clock - t0 < 6) {
      await _wait(8);
      final r = _me;
      was = was || r.hooked;
      top = math.max(top, r.velocity.length);
      if (was && !done && _clock - t0 > 0.55) {
        done = true;
        await _shot(shot);
      }
      if (was && !r.hooked) break;
    }
    _log(
      '$name: ${was ? 'prendió' : 'NO PRENDIÓ'}, '
      '${(_clock - t0).toStringAsFixed(2)} s, tope ${top.toStringAsFixed(1)} u/s'
      ', apuntar ${ThreadController.live?.aimMicros} µs.',
    );
    _speeds[name] = [top];
  }

  void _place(vm.Vector3 near, double high, vm.Vector3 heading) {
    final d = near.normalized();
    _me
      ..position.setFrom(d * (_w.surfaceRadius(d) + 0.12 + high))
      ..forward = _tangentTo(d, heading)
      ..speed = 0
      ..climb = 0
      ..mode = high > 0 ? MotionMode.falling : MotionMode.grounded;
    _me.drift.setZero();
  }

  /// Un árbol o una roca de más de 1,6 u de alto, con el terreno libre
  /// alrededor.
  vm.Vector3? _solidNear(vm.Vector3 from) {
    final up = from.normalized();
    final t = _tangentTo(up, vm.Vector3(0.3, 0.8, 0.5)), b = up.cross(t);
    for (var r = 6.0; r < 90; r += 0.7) {
      final n = (2 * math.pi * r / 0.7).ceil();
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final d = (from + t * (r * math.cos(a)) + b * (r * math.sin(a)))
            .normalized();
        if (_w.isWater(d)) continue;
        final p = d * (_w.surfaceRadius(d) + 1.6);
        if (_w.obstaclePush(p, 0.05) != null) return p;
      }
    }
    return null;
  }

  void _aimAt(vm.Vector3 target) {
    final eye = game.cameraPosition;
    final up = eye.normalized();
    final to = target - eye;
    final flat = to - up * to.dot(up);
    final h = game.cameraHeading;
    if (flat.length2 < 1e-8 || h.length2 < 1e-8) return;
    final want = flat.normalized();
    final yaw = math.atan2(h.cross(want).dot(up), h.dot(want));
    final pitch = -math.atan2(to.dot(up), flat.length);
    // En 3.ª la vista se inclina para encuadrar al viajero: se corrige con
    // lo que mira la cámara de verdad, de a poco.
    final m = game.cameraNode.globalTransform;
    final seen = -math.asin(
      (vm.Vector3(m[8], m[9], m[10])..normalize()).dot(up).clamp(-1.0, 1.0),
    );
    final turn = game.firstPersonAmount > 0.5
        ? pitch - game.lookPitch
        : (pitch - seen) * 0.2;
    game.look(yaw / FollowCamera.sensitivity, turn / FollowCamera.sensitivity);
  }

  static vm.Vector3 _tangentTo(vm.Vector3 up, vm.Vector3 v) =>
      (v - up * v.dot(up))..normalize();

  Future<void> _wait(int ms) => Future.delayed(Duration(milliseconds: ms));

  /// Segundos del juego.
  Future<void> _game(double s) async {
    final to = _clock + s;
    while (_clock < to) {
      await _wait(4);
    }
  }

  /// Detiene el tiempo del juego mientras se saca la foto.
  Future<void> _shot(String name) async {
    game.debugTimeScale = 0;
    await _wait(60);
    _write('estado.txt', name);
    await _wait(1100);
    game.debugTimeScale = 1;
  }

  void _write(String file, String text) =>
      File('$dir/$file').writeAsStringSync(text);
  void _log(String s) =>
      File('$dir/medidas.txt').writeAsStringSync('$s\n', mode: FileMode.append);
}
