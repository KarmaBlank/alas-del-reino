import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../combat/presentation/combat_controller.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../fire/presentation/fire_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../world/presentation/world_game.dart';
import '../data/temple_site.dart';
import '../domain/temple_maze.dart';
import '../domain/temple_plan.dart';
import 'dungeon_controller.dart';

/// `--foto-templo <carpeta>` (`mazmorras.md`) con `--prueba`: va al templo
/// más cercano, lo recorre sala por sala caminando, pelea con la guardia,
/// prende los braseros y abre el cofre. Mide en `medidas.txt`.
class TemploPhoto {
  TemploPhoto._();

  static String? dir;
  static TemploPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    unawaited((_run = TemploPhoto._())._go());
  }

  late WorldGame game;
  late TempleSite site;
  double _clock = 0;
  vm.Vector3 Function()? _aim;
  final Stopwatch _real = Stopwatch()..start();
  int _frames = 0, _worstUs = 0, _lastUs = 0;

  FlightState get _me => game.localState.rider;

  Future<void> _go() async {
    while (CampController.live?.game.loadTimes.containsKey('shaders') != true) {
      await _wait(200);
    }
    game = CampController.live!.game;
    final previous = game.onBuildFrame;
    game.onBuildFrame = (dt) {
      previous?.call(dt);
      _clock += dt * game.debugTimeScale;
      final now = _real.elapsedMicroseconds;
      _frames++;
      _worstUs = math.max(_worstUs, now - _lastUs);
      _lastUs = now;
      // La foto no es la pelea: que no me canse a mitad del recorrido.
      if (game.health.fraction < 0.5) {
        game.health.value = game.health.tuning.max;
      }
      final a = _aim;
      if (a != null) _aimAt(a());
    };
    await _wait(12000);
    try {
      await _all();
    } catch (e, s) {
      _log('FALLÓ: $e\n$s');
    }
    game
      ..debugWalk = null
      ..debugJump = false
      ..debugTimeScale = 1;
    _write('estado.txt', 'fin');
  }

  static const _mid = TemplePlan.width / 2 * TemplePlan.c;
  TempleSpot _at(double x, double cells, [double h = 0]) =>
      (x: x, z: cells * TemplePlan.c, h: h);

  Future<void> _all() async {
    final c = DungeonController.live!;
    await _clear();
    final from = _me.position.clone();
    final s = c.nearest(from, 9000);
    if (s == null) return _log('Sin templo a 9 000 u.');
    final at = s.center * s.floor;
    _log(
      'Templo a ${at.distanceTo(from).round()} u, ${s.steps} escalones, '
      'zócalo de ${s.skirt} niveles.',
    );
    site = TempleSite(s, game.config!.radius);
    game.firstPersonView = true;
    if (Platform.environment['TEMPLO_SOLO'] == 'foso') {
      _ground(at - site.frame.north * 32);
      await _game(6);
      _put(_at(6.5 * TemplePlan.c, TempleRoom.foso.start + 0.4));
      await _game(1);
      return _pit(TempleRoom.foso.start.toDouble());
    }
    // Afuera: a lo lejos, de frente y de costado.
    final up = site.frame.up;
    final front = -site.frame.north;
    _aim = () => at + up * 5;
    _ground(at + front * 330);
    await _game(22);
    await _shot('templo_01_lejos');
    _ground(at + front * 90 + site.frame.east * 40);
    await _game(5);
    await _shot('templo_02_medio');
    _ground(at + front * 32);
    await _game(4);
    await _shot('templo_03_frente');
    c.worstFrameUs = 0;
    // Subir la escalinata a pie y entrar.
    _put(_at(_mid, -s.steps - 3.0), ground: true);
    _aim = () => site.world(_at(_mid, 6, 0.6));
    await _game(1);
    final sw = _clock;
    await _walk(_at(_mid, 2.5), 9);
    _log('Escalinata: ${_where()} en ${(_clock - sw).toStringAsFixed(1)} s.');
    await _shot('templo_04_atrio');
    // Las galerías, por la luz; y el rincón oscuro.
    final g0 = TempleRoom.galerias.start;
    final maze = TempleMaze(s.id);
    TempleSpot mid((int, int) c) => _at(
      (2 * c.$1 + 1) * TemplePlan.c,
      g0 + 2 * c.$2 + 1.0,
    );
    final t1 = _clock;
    _reset();
    for (final (i, c) in maze.path.indexed) {
      final next = i + 1 < maze.path.length
          ? mid(maze.path[i + 1])
          : _at(_mid, g0 + 16.0);
      _aim = () => site.world(next, 0.35);
      await _walk(mid(c), 5);
      if (i == 2 || i == maze.path.length ~/ 2) {
        await _shot('templo_04b_galerias_$i');
      }
    }
    _fps('Galerías (${maze.path.length} tramos, '
        '${(_clock - t1).toStringAsFixed(0)} s)');
    _aim = () => site.world(TemplePlan.nook(s.id), 0.2);
    final from1 = TemplePlan.nook(s.id);
    _put((x: from1.x + 0.35, z: from1.z + 0.35, h: 0));
    await _game(1);
    _log('Rincón: E del cofre chico ${c.wantsE}.');
    await _shot('templo_04c_rincon');
    _aim = () => site.world(_at(_mid, TempleRoom.foso.start + 3.0, 0));
    _put(_at(_mid, TempleRoom.foso.start - 0.6));
    // El foso: mirarlo, cruzarlo a saltos, y caerse y volver a subir.
    final z = TempleRoom.foso.start.toDouble();
    _aim = () => site.world(_at(_mid, z + 9, 0));
    await _walk(_at(6.5 * TemplePlan.c, z + 0.4), 6);
    await _shot('templo_05_foso');
    await _pit(z);
    // La guardia.
    final g = TempleRoom.guardia.start.toDouble();
    _put(_at(_mid, g - 0.5));
    _aim = () => site.world(_at(_mid, g + 10, 0.4));
    _reset();
    await _walk(_at(_mid, g + 2.5), 4);
    await _game(1.6);
    _reset();
    _log('Pelea abierta: ${CombatController.live?.busy}.');
    await _shot('templo_06_guardia');
    await _game(4);
    await _shot('templo_07_guardia');
    _fps('Guardia');
    final cc = CreatureController.live!;
    for (var i = 0; i < 3; i++) {
      final p = cc.centerOf('duelo:templo:${s.id}:$i');
      if (p != null) {
        final l = site.local(p);
        _log('  guardia $i en ${_f(l.x)}, ${_f(l.z / TemplePlan.c)} celdas, '
            'alto ${_f(l.h)}.');
      }
    }
    CombatController.live?.debugWin();
    await _game(1.2);
    _aim = () => site.world(_at(_mid, TempleRoom.guardia.end.toDouble(), 0.5));
    await _shot('templo_08_losa_baja');
    await _game(2.5);
    _log('Guardia vencida: ${c.debugOpen(s.id)?.$2.guardsDown}.');
    // El fuego: cada brasero con la llama de verdad.
    final f = TempleRoom.fuego.start.toDouble();
    await _walk(_at(_mid, f + 2.0), 14);
    _log('Pasó la losa: ${_where()}.');
    _aim = () => site.world(_at(_mid, f + 9, 0.6));
    await _game(0.6);
    await _shot('templo_09_fuego_apagado');
    for (final (i, b) in TemplePlan.braziers.indexed) {
      final lit = FireController.live!.ignite(site.world(b, TemplePlan.flame));
      await _game(0.5);
      if (i == 1) await _shot('templo_10_fuego_dos');
      if (!lit) _log('El brasero $i no prendió.');
    }
    await _game(3);
    await _shot('templo_11_fuego');
    _reset();
    await _game(2);
    _fps('Fuego');
    // El tesoro.
    _aim = () => site.world(TemplePlan.chest, 0.2);
    await _walk((
      x: TemplePlan.chest.x,
      z: TemplePlan.chest.z - 0.8,
      h: 0,
    ), 12);
    _log('Tesoro: ${_where()}; E del cofre: ${c.wantsE}.');
    await _shot('templo_12_tesoro');
    if (c.wantsE) c.interact();
    await _game(3.2);
    _aim = () => site.world(_at(_mid, TempleRoom.tesoro.end + 6.0, 0.4));
    await _game(0.6);
    await _shot('templo_13_salida');
    _log('Cuadro más caro del templo: ${c.worstFrameUs} µs.');
  }

  /// Los saltos entre pilares y la escalera de mano.
  Future<void> _pit(double z) async {
    var ok = 0;
    for (final (i, j) in TemplePlan.pillars) {
      final to = _at((i + 0.5) * TemplePlan.c, z + j + 0.5);
      if (await _hop(to)) {
        ok++;
      } else {
        final was = _where();
        await _game(0.8);
        _log('  salto ${ok + 1} (a $i,$j): cayó, $was; suelto, ${_where()}.'
            '\n    ${_trail.join(' ')}');
        _put(to);
        await _game(0.3);
      }
    }
    _log('Foso: $ok de ${TemplePlan.pillars.length} saltos a la primera.');
    _put(_at(2.5 * TemplePlan.c, z + 3, -TemplePlan.podium * TemplePlan.l));
    _aim = () => site.world(_at(2.5 * TemplePlan.c, z + 1, 0.6));
    await _game(1);
    await _shot('templo_05b_escalera');
    await _walk(_at(2.5 * TemplePlan.c, z + 0.4), 12);
    _log('Escalera del foso: ${_where()}.');
  }

  final List<String> _trail = [];

  Future<bool> _hop(TempleSpot to) async {
    final t0 = _clock;
    _trail.clear();
    var mark = 0.0;
    final from = site.local(_me.position);
    while (_clock - t0 < 2.2) {
      final me = site.local(_me.position);
      final dx = to.x - me.x, dz = to.z - me.z;
      final d = math.sqrt(dx * dx + dz * dz);
      if (_clock >= mark) {
        mark = _clock + 0.12;
        _trail.add('${_f(me.x / TemplePlan.c)}/${_f(me.z / TemplePlan.c - TempleRoom.foso.start)}/${_f(me.h)}'
            '${_me.isGrounded ? '' : 'a'}');
      }
      if (d < 0.18) {
        game
          ..debugJump = false
          ..debugWalk = null;
        await _game(0.35);
        return site.local(_me.position).h > -0.3;
      }
      game
        ..debugWalk = (site.frame.east * dx + site.frame.north * dz)
            .normalized()
        // Como una persona: camina y salta al llegar al borde.
        ..debugJump = d > 0.75 &&
            math.max((me.x - from.x).abs(), (me.z - from.z).abs()) > 0.2;
      await _wait(4);
    }
    game
      ..debugWalk = null
      ..debugJump = false;
    return site.local(_me.position).h > -0.3;
  }

  Future<void> _walk(TempleSpot to, double most) async {
    final t0 = _clock;
    while (_clock - t0 < most) {
      final me = site.local(_me.position);
      final dx = to.x - me.x, dz = to.z - me.z;
      if (dx * dx + dz * dz < 0.06) break;
      game.debugWalk = (site.frame.east * dx + site.frame.north * dz)
          .normalized();
      await _wait(4);
    }
    game.debugWalk = null;
    await _game(0.3);
  }

  String _where() {
    final l = site.local(_me.position);
    return '(${_f(l.x)}, celda ${_f(l.z / TemplePlan.c)}, alto ${_f(l.h)})';
  }

  static String _f(double v) => v.toStringAsFixed(2);

  void _reset() {
    _frames = 0;
    _worstUs = 0;
    _lastUs = _real.elapsedMicroseconds;
    _since = _lastUs;
  }

  int _since = 0;
  void _fps(String name) {
    final s = (_real.elapsedMicroseconds - _since) / 1e6;
    _log('$name: ${(_frames / s).toStringAsFixed(1)} FPS, '
        'peor cuadro ${(_worstUs / 1000).toStringAsFixed(1)} ms.');
  }

  void _put(TempleSpot p, {bool ground = false}) {
    final w = site.world(p, 0.3);
    if (ground) return _ground(w);
    _set(w, site.frame.north);
  }

  void _ground(vm.Vector3 p) {
    final d = p.normalized();
    _set(
      d * (game.flightWorld.surfaceRadius(d) + 0.12),
      site.frame.center - p,
    );
  }

  void _set(vm.Vector3 p, vm.Vector3 heading) {
    final up = p.normalized();
    _me
      ..position.setFrom(p)
      ..forward = (heading - up * heading.dot(up)).normalized()
      ..speed = 0
      ..climb = 0
      ..mode = MotionMode.falling;
    _me.drift.setZero();
  }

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
    game.look(
      yaw / FollowCamera.sensitivity,
      (pitch - game.lookPitch) / FollowCamera.sensitivity,
    );
  }

  Future<void> _wait(int ms) => Future.delayed(Duration(milliseconds: ms));

  Future<void> _game(double s) async {
    final to = _clock + s;
    while (_clock < to) {
      await _wait(4);
    }
  }

  Future<void> _shot(String name) async {
    game.debugTimeScale = 0;
    await _wait(60);
    _write('estado.txt', name);
    await _wait(1000);
    game.debugTimeScale = 1;
  }

  void _write(String file, String text) =>
      File('$dir/$file').writeAsStringSync(text);
  void _log(String s) =>
      File('$dir/medidas.txt').writeAsStringSync('$s\n', mode: FileMode.append);
}
