import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../building/domain/pieces.dart';
import '../../building/domain/build_materials.dart';
import '../../building/presentation/building_controller.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../flight/domain/flight_input.dart';
import '../domain/raft_rules.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../world/data/planet_flight_world.dart';
import '../../world/presentation/world_game.dart';
import 'raft_controller.dart';

/// `--foto-balsa <carpeta>` (`balsa_y_viento.md` §9) con `--prueba`: arma
/// una balsa desde la orilla con el martillo, se sube, toma la espadilla,
/// rema, iza la vela, sopla y la pasa por una tormenta. Lo medido (cuánto
/// te mueves sobre la cubierta, rapidez, costo, FPS) va a `medidas.txt`.
class BalsaPhoto {
  BalsaPhoto._();

  static String? dir;
  static BalsaPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = BalsaPhoto._();
    unawaited(run._go());
  }

  late WorldGame game;
  late BuildingController build;
  double _clock = 0;
  int _frames = 0;
  vm.Vector3 Function()? _aim;
  FlightInput _input = const FlightInput();
  void Function()? _probe;

  FlightState get _me => game.localState.rider;
  PlanetFlightWorld get _w => game.flightWorld;

  Future<void> _go() async {
    while (CampController.live?.game.loadTimes.containsKey('shaders') != true) {
      await _wait(200);
    }
    game = CampController.live!.game;
    build = BuildingController.live!;
    CampController.live!.hideHands = () => false;
    final previous = game.onBuildFrame;
    game.onBuildFrame = (dt) {
      previous?.call(dt);
      _clock += dt;
      _frames++;
      final a = _aim;
      if (a != null) _aimAt(a());
      _probe?.call();
    };
    await _wait(9000);
    game.scriptInput = (_) => _input;
    try {
      await _all();
    } catch (e, s) {
      _log('FALLÓ: $e\n$s');
    }
    _write('estado.txt', 'fin');
  }

  Future<void> _all() async {
    final shore = _shore(_me.position);
    if (shore == null) return _log('Sin orilla cerca.');
    final (stand, out) = shore;
    game
      ..setHour(10)
      ..firstPersonView = true;
    game.weather?.windBaseOverride = 0.3;
    if (game.birdOut) game.storeBird();
    _place(stand, out);
    await _game(6);
    _place(stand, out);
    final camp = CampController.live!;
    camp.receive({
      BuildMaterials.martillo: 1,
      'madera': 90,
      'fibra': 90,
      'cuerda': 20,
      'palo': 20,
    });
    await _game(0.5);
    final slot = camp.inventory.slots
        .indexWhere((s) => s?.id == BuildMaterials.martillo);
    _log('Martillo en la casilla $slot.');
    if (slot >= 0) camp.selected.value = slot;

    // El primer tronco, desde la orilla: lo más cerca que haya hondura.
    vm.Vector3? found;
    build.debugPick(Pieces.balsaTroncos);
    for (var far = 1.0; far < 3.6 && build.raftBase == null; far += 0.2) {
      final at = stand + out * far;
      _aim = () => _onWater(at);
      await _game(0.25);
      final why = build.debugAim;
      build.debugClick();
      await _game(0.1);
      if (build.raftBase != null) {
        found = at;
        _log('Primer tronco a ${far.toStringAsFixed(1)} u de los pies.');
      } else if (far > 3.3) {
        _log('No se pudo: $why');
      }
    }
    if (found == null) return;
    await _game(1);
    await _shot('1_primer_tronco');
    // Diez más mirando el agua al lado, como lo haría alguien.
    final f = build.raftBase!.frame;
    final l = f.toLocal(stand);
    final alongX = l.x.abs() > l.z.abs();
    final sign = alongX ? -l.x.sign : -l.z.sign;
    // Dos vueltas: lo que quedó lejos se pone desde los troncos.
    for (var n = 0; n < 24; n++) {
      final i = n % 12 ~/ 3, j = n % 3 - 1;
      {
        final a = (i * sign + 0.5) * 0.7, b = (j + 0.5) * 0.7;
        final (x, z) = alongX ? (a, b) : (b, a);
        if (RaftRules.logsOf(build.state.piecesOf(build.raftBase!.id))
            .contains(RaftRules.cellOf(x, z))) {
          continue;
        }
        final near = f.toLocal(_me.position);
        final d = math.sqrt(math.pow(near.x - x, 2) + math.pow(near.z - z, 2));
        if (d > 2.6 || n >= 12) {
          // Más cerca: sobre los troncos ya puestos.
          final (sx, sz) = alongX
              ? (math.max(0, i - 1) * sign * 0.7 + 0.35, 0.35)
              : (0.35, math.max(0, i - 1) * sign * 0.7 + 0.35);
          _stand(f.toWorld(sx, sz, 0.2));
          await _game(0.6);
        }
        _aim = () => f.toWorld(x, z, -0.1);
        await _game(0.25);
        final why = '${build.debugAim} (${_me.mode.name}, nada ${_me.afloat}, '
            'a ${d.toStringAsFixed(1)} u)';
        final before = build.raftPieces;
        build.debugClick();
        await _game(0.12);
        if (build.raftPieces == before) _log('Tronco ($i, $j): $why');
      }
    }
    _log('Piezas: ${build.raftPieces}.');
    const near = 0.35;
    final mid = (1.5 * sign + 0.5) * 0.7;
    vm.Vector3 on(double a, double b, [double h = 0.05]) =>
        alongX ? f.toWorld(a, b, h) : f.toWorld(b, a, h);
    _stand(on(mid + 0.6 * sign, near, 0.2));
    await _game(0.6);
    build.debugPick(Pieces.mastilVela);
    _aim = () => on(mid - 0.35 * sign, near);
    await _game(0.3);
    _log('Mástil: ${build.debugAim ?? 'bien'}');
    build.debugClick();
    await _game(0.3);
    build.debugPick(Pieces.espadilla);
    _stand(on(near + 0.6 * sign, near, 0.2));
    _aim = () => on(near - 0.2 * sign, near);
    await _game(0.5);
    _log('Espadilla: ${build.debugAim ?? 'bien'}');
    build.debugClick();
    await _game(0.5);
    _log('Piezas: ${build.raftPieces}.');
    await _shot('2_armada');
    build.toggleCatalog();
    await _game(0.5);
    await _shot('2_menu');
    build.toggleCatalog();
    await _game(0.3);

    // Quieto sobre la cubierta: cuánto te mueves respecto a ella.
    camp.selected.value = (camp.selected.value + 1) % 8;
    _aim = null;
    await _game(1);
    await _steady('Quieto', 4);
    // Del agua a la cubierta: nadando contra el borde.
    final r = RaftController.live!;
    final edge = on(near + 0.7 * sign, near + 2.2), deck = on(near, near, 0.4);
    _me
      ..position.setFrom(edge)
      ..mode = MotionMode.grounded;
    _aim = () => deck;
    await _game(0.8);
    _log('En el agua: arriba ${r.aboard}, nada ${_me.afloat}.');
    _input = const FlightInput(pitch: 1);
    for (var t = 0.0; t < 6 && !(r.aboard && !_me.afloat); t += 0.1) {
      await _game(0.1);
      if ((t * 10).round() % 5 == 0) {
        final l = f.toLocal(_me.position);
        _log('  ${t.toStringAsFixed(1)} s: ${l.x.toStringAsFixed(2)}, '
            '${l.z.toStringAsFixed(2)}, alto ${l.h.toStringAsFixed(2)}, '
            'nada ${_me.afloat}');
      }
    }
    _input = const FlightInput();
    await _game(0.6);
    _log('Trepó: arriba ${r.aboard}, nada ${_me.afloat}.');
    _aim = null;
    double ahead() => game.cameraHeading.dot(vm.Vector3(r.bodies.first.bow.x,
        r.bodies.first.bow.y, r.bodies.first.bow.z));
    final oar = build.raftOar;
    if (oar == null) return _log('Sin espadilla.');
    if (!r.take(oar)) return _log('No se tomó la espadilla.');
    await _game(1);
    _log('Miro a la proa: ${ahead().toStringAsFixed(2)}.');
    await _shot('3_espadilla_1p');
    _depths();
    _input = const FlightInput(pitch: 1);
    await _game(4);
    _log('Remando: ${_v()}');
    await _shot('4_remando_1p');
    await _game(8);
    _input = const FlightInput(pitch: 1, turn: 1);
    await _game(2);
    game.firstPersonView = false;
    await _game(1);
    _log('Doblando miro a la proa: ${ahead().toStringAsFixed(2)}.');
    await _shot('5_doblando_3p');
    _input = const FlightInput(action: true);
    await _game(0.2);
    _input = const FlightInput();
    final open = _openSea(_me.position);
    if (open == null) return _log('Sin mar abierto cerca.');
    _log('A mar abierto, a ${(open - _me.position).length.round()} u.');
    r.debugMoveTo(open);
    await _game(3);
    _log('Sigo a bordo: ${r.aboard}, con la espadilla: ${r.steering}.');
    // La vela, con el viento a favor: dobla hasta tenerlo de popa.
    for (var t = 0.0; t < 14; t += 0.1) {
      final b = r.bodies.first;
      final w = game.weather!.wind.direction;
      final side = b.side.x * w.x + b.side.y * w.y + b.side.z * w.z;
      final ahead = b.bow.x * w.x + b.bow.y * w.y + b.bow.z * w.z;
      if (ahead > 0.9) break;
      _input = FlightInput(turn: side >= 0 ? 1 : -1, pitch: 0.4);
      await _game(0.1);
    }
    _input = const FlightInput();
    await _game(6);
    _log('A vela con brisa: ${_v()}');
    await _shot('6_vela_3p');
    game.firstPersonView = true;
    await _game(1);
    await _shot('7_vela_1p');
    await _steady('Navegando', 5);
    final eye = game.cameraPosition;
    r.blow(eye, game.cameraHeading);
    await _game(1);
    _log('Con el Soplo: ${_v()}');
    r.blow(game.cameraPosition, game.cameraHeading);
    await _game(0.1);
    await _shot('8_soplo');
    game.weather?.windBaseOverride = 1;
    await _game(8);
    _log('En tormenta: ${_v()}');
    await _steady('Tormenta', 5);
    await _shot('9_tormenta_1p');
    game.firstPersonView = false;
    await _game(1);
    await _shot('10_tormenta_3p');
  }

  String _v() {
    final m = RaftController.live!.debugMine!;
    final b = RaftController.live!.bodies.first;
    double deep(double a) {
      final p = b.radial * b.radius + b.bow * a;
      final d = vm.Vector3(p.x, p.y, p.z).normalized();
      return _w.waterRadius(d, _w.time) - _w.floorRadius(d);
    }

    return 'encallada ${b.aground}, hondo popa ${deep(-1.4).toStringAsFixed(2)} '
        'medio ${deep(0).toStringAsFixed(2)} proa ${deep(1.4).toStringAsFixed(2)}, '
        '${m.speed.toStringAsFixed(2)} u/s, vela ${m.open.toStringAsFixed(2)}, '
        'llena ${m.fill.toStringAsFixed(2)}, balsas '
        '${RaftController.live!.lastMs.toStringAsFixed(2)} ms';
  }

  /// Mira [s] segundos cuánto cambia tu lugar en el marco de la balsa de un
  /// cuadro a otro, y los FPS.
  Future<void> _steady(String name, double s) async {
    vm.Vector3? last;
    var worst = 0.0, sum = 0.0, n = 0, ms = 0.0;
    final f0 = _frames, sw = Stopwatch()..start();
    _probe = () {
      final f = build.raftBase!.frame;
      final l = f.toLocal(game.viewState.rider.position);
      final p = vm.Vector3(l.x, l.h, l.z);
      if (last case final q?) {
        final d = p.distanceTo(q);
        worst = math.max(worst, d);
        sum += d;
        n++;
      }
      ms = math.max(ms, RaftController.live!.lastMs);
      last = p;
    };
    await _game(s);
    _probe = null;
    final secs = sw.elapsedMicroseconds / 1e6;
    _log('$name: tiembla ${(sum / math.max(1, n) * 1000).toStringAsFixed(2)} mm '
        'por cuadro (peor ${(worst * 1000).toStringAsFixed(1)} mm); '
        '${((_frames - f0) / secs).toStringAsFixed(1)} FPS; balsas hasta '
        '${ms.toStringAsFixed(2)} ms.');
  }

  /// Un lugar donde pararse con agua honda a menos de 3,2 u y mar abierto
  /// más allá: (pies, hacia el agua).
  /// Un punto con más de 2 u de hondura en 150 u a la redonda.
  vm.Vector3? _openSea(vm.Vector3 from) {
    double depth(vm.Vector3 d) => _w.seaRadius - _w.floorRadius(d);
    final up = from.normalized();
    final t = _tangentTo(up, vm.Vector3(0.3, 0.8, 0.5)), b = up.cross(t);
    for (var r = 0.0; r < 4000; r += 50) {
      for (var k = 0; k < 24; k++) {
        final a = 2 * math.pi * k / 24;
        final at = from + t * (r * math.cos(a)) + b * (r * math.sin(a));
        var ok = depth(at.normalized()) > 2;
        for (var q = 10.0; ok && q <= 150; q += 10) {
          for (var j = 0; ok && j < 16; j++) {
            final c = 2 * math.pi * j / 16;
            ok = depth((at + t * (q * math.cos(c)) + b * (q * math.sin(c)))
                    .normalized()) >
                2;
          }
        }
        if (ok) return at.normalized() * _w.seaRadius;
      }
    }
    return null;
  }

  (vm.Vector3, vm.Vector3)? _shore(vm.Vector3 from) =>
      _shoreWith(from, 0.3) ?? _shoreWith(from, -2);

  (vm.Vector3, vm.Vector3)? _shoreWith(vm.Vector3 from, double leeward) {
    double depth(vm.Vector3 d) => _w.seaRadius - _w.floorRadius(d);
    final up = from.normalized();
    final t = _tangentTo(up, vm.Vector3(0.3, 0.8, 0.5)), b = up.cross(t);
    for (var r = 20.0; r < 3000; r += 12) {
      for (var k = 0; k < 24; k++) {
        final a = 2 * math.pi * k / 24;
        final way = t * math.cos(a) + b * math.sin(a);
        // Que el viento lleve mar adentro.
        if (way.dot(game.weather!.wind.direction) < leeward) continue;
        if (depth((from + way * r).normalized()) < 1) continue;
        // Hacia atrás hasta tocar tierra.
        for (var q = r; q > r - 40; q -= 0.2) {
          final d = (from + way * q).normalized();
          if (depth(d) > -0.12) continue;
          var ok = depth((from + way * (q + 2.8)).normalized()) > 0.7;
          // Limpio de bancos: 24 u seguidas, con el ancho de la balsa.
          final across = up.cross(way);
          for (var m = 3.0; ok && m < 24; m += 0.5) {
            for (final s in const [-3.0, -1.5, 0.0, 1.5, 3.0]) {
              ok &= depth(
                      (from + way * (q + m) + across * s).normalized()) >
                  0.7;
            }
          }
          for (var m = 24.0; ok && m < 120; m += 6) {
            ok = depth((from + way * (q + m)).normalized()) > 0.8;
          }
          if (ok) {
            final d0 = d * _w.surfaceRadius(d);
            return (d0, _tangentTo(d, way));
          }
          break;
        }
      }
    }
    return null;
  }

  vm.Vector3 _onWater(vm.Vector3 near) {
    final d = near.normalized();
    return d * _w.waterRadius(d, _w.time);
  }

  /// El fondo alrededor de la balsa (sobre el mar), dos veces: el que usa
  /// la física y el natural.
  void _depths() {
    final b = RaftController.live!.bodies.first;
    vm.Vector3 v(dynamic p) => vm.Vector3(
        p.x as double, p.y as double, p.z as double);
    final c = v(b.radial * b.radius), bow = v(b.bow), side = v(b.side);
    final me = _me.position - c;
    _log('Yo: proa ${me.dot(bow).toStringAsFixed(2)}, '
        'lado ${me.dot(side).toStringAsFixed(2)}, '
        'alto ${(_me.position.length - _w.seaRadius).toStringAsFixed(2)}');
    for (var a = 2.8; a > -3; a -= 0.7) {
      final row = StringBuffer(a.toStringAsFixed(1).padLeft(5));
      for (var s = -2.1; s < 2.2; s += 0.7) {
        final d = (c + bow * a + side * s).normalized();
        final x = _w.voxelGround?.call(d);
        final n = _w.sampler.elevation(d.x, d.y, d.z) *
            _w.sampler.config.maxElevation;
        row.write('  ${n.toStringAsFixed(2)}'
            '/${x == null ? '-' : (x - _w.seaRadius).toStringAsFixed(2)}');
      }
      _log('$row');
    }
  }

  void _stand(vm.Vector3 at) => _me
    ..position.setFrom(at)
    ..speed = 0
    ..climb = 0
    ..inWater = false
    ..afloat = false
    ..mode = MotionMode.grounded;

  void _place(vm.Vector3 near, vm.Vector3 heading) {
    final d = near.normalized();
    _me
      ..position.setFrom(d * (_w.surfaceRadius(d) + 0.12))
      ..forward = _tangentTo(d, heading)
      ..speed = 0
      ..climb = 0
      ..mode = MotionMode.grounded;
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
    game.look(yaw / FollowCamera.sensitivity,
        (pitch - game.lookPitch) / FollowCamera.sensitivity);
  }

  static vm.Vector3 _tangentTo(vm.Vector3 up, vm.Vector3 v) =>
      (v - up * v.dot(up))..normalize();

  Future<void> _wait(int ms) => Future.delayed(Duration(milliseconds: ms));

  Future<void> _game(double s) async {
    final to = _clock + s;
    while (_clock < to) {
      await _wait(4);
    }
  }

  Future<void> _shot(String name) async {
    _write('estado.txt', name);
    await _wait(1100);
  }

  void _write(String file, String text) =>
      File('$dir/$file').writeAsStringSync(text);
  void _log(String s) =>
      File('$dir/medidas.txt').writeAsStringSync('$s\n', mode: FileMode.append);
}
