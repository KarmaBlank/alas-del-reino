import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../building/domain/pieces.dart';
import '../../building/presentation/building_controller.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../stations/domain/station_state.dart';
import '../../world/presentation/world_game.dart';
import '../domain/works_state.dart';
import 'works_controller.dart';

/// `--foto-obra-grande <carpeta>` (`obras_grandes.md` §8) con `--prueba`: va a la
/// ruina más cercana, despierta su torre con la E, la alimenta desde un
/// cofre y la ve subir hasta el hilo del cielo. Lo medido, a `medidas.txt`.
class ObraPhoto {
  ObraPhoto._();

  static String? dir;
  static ObraPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = ObraPhoto._();
    unawaited(run._go());
  }

  late WorldGame game;
  double _clock = 0;
  int _frames = 0;
  vm.Vector3? _eye, _look, _hold;

  FlightState get _me => game.localState.rider;
  WorksController get _works => WorksController.live!;

  Future<void> _go() async {
    while (CampController.live?.game.loadTimes.containsKey('shaders') != true) {
      await _wait(200);
    }
    game = CampController.live!.game;
    final previous = game.onBuildFrame;
    game.onBuildFrame = (dt) {
      previous?.call(dt);
      _clock += dt;
      _frames++;
      if (_hold case final h?) _aim(h);
      final e = _eye, l = _look;
      if (e != null && l != null) {
        game.followOverride(e, (l - e)..normalize(), 1);
      }
    };
    await _wait(9000);
    try {
      await _all();
    } catch (e, s) {
      _log('FALLÓ: $e\n$s');
    }
    _write('estado.txt', 'fin');
  }

  Future<void> _all() async {
    final camp = CampController.live!, building = BuildingController.live!;
    game
      ..setHour(10)
      ..firstPersonView = true;
    if (game.birdOut) game.storeBird();
    if (CreatureController.live?.debugCompanion != null) {
      CreatureController.live!.toggleCompanion();
    }
    final from = _me.position.clone();
    final world = _works.villages.world!;
    final ruins = world.villages.where((v) => v.kind.name == 'ruin').length;
    for (var i = 0; i < 200 && _works.state.towers.length < ruins; i++) {
      await _wait(100);
    }
    vm.Vector3 heart(Tower t) =>
        StationState.positionOf(building.state, t.heart)!;
    final all = _works.state.towers.values.toList()
      ..sort((a, b) => heart(a)
          .distanceTo(from)
          .compareTo(heart(b).distanceTo(from)));
    _log('Ruinas: $ruins, torres: ${all.length}, a '
        '${[for (final t in all) heart(t).distanceTo(from).round()]} u.');
    if (all.isEmpty) return;
    final t = all.first, h = heart(t), up = h.normalized();
    var out = from - h;
    out = (out - up * out.dot(up))..normalize();
    final side = up.cross(out);
    _stand(h + out * 60, -out);
    await _game(9);
    _cam(h + out * 26 + up * 3, h + up * 2);
    await _game(1);
    await _shot('0_ruina');
    _cam(h + out * 2.6 + side * 0.8 + up * 1.4, h + up * 0.8);
    await _game(0.5);
    await _shot('1_corazon');

    // Despertarla con la E de verdad.
    _eye = null;
    final inv = camp.inventory;
    for (final id in [for (final s in inv.slots) ?s?.id]) {
      inv.remove(id, inv.count(id));
    }
    await _press(h, up, out, 'Despertar');
    await _game(1.5);
    _cam(h + out * 13 + up * 3.5, h + up * 2);
    await _game(1);
    await _shot('2_andamio');

    // Entregar de la mochila.
    camp.receive({'madera': 30, 'piedra': 40});
    await _game(0.5);
    await _press(h, up, out, 'Entregar');
    _log('Mochila después: madera ${inv.count('madera')}, piedra '
        '${inv.count('piedra')}.');
    await _game(10);
    _log('Sin hilo, 10 s: ${_count(building, t)} piezas. '
        '${_works.statusOf(t.heart)}');
    await _shot('3_empieza');

    // Con un hilo: un molino al lado, atado como lo ata la mano.
    final build = building.state;
    _stand(h + side * 5, -side);
    await _game(1.2);
    final mb = building.placeForPhoto([(Pieces.molino, 0, 0, 0)])!;
    final mill = build.piecesOf(mb).lastWhere((p) => p.type == Pieces.molino);
    final energy = _works.energy;
    await _game(0.6);
    camp.receive({'hilo_urdimbre': 8});
    energy
      ..tieAt(mill.id)
      ..tieAt(t.heart);
    await _game(0.6);
    _log('Molino: ${energy.statusOf(mill.id)}. Fuerza en la torre: '
        '${energy.state.forceOf(t.heart).toStringAsFixed(2)}, pide '
        '${energy.state.netOf(t.heart)?.demand}.');

    await _shot('3b_hilo');
    // Lo demás, desde un cofre al lado (la obra lo toma sola).
    _stand(h + out * 7, -out);
    await _game(1.5);
    final base = building.placeForPhoto([(Pieces.cofre, 0, 0, 0)])!;
    final chest = building.state.piecesOf(base).first.id;
    var last = 1, spins = 0;
    _works
      ..laps.clear()
      ..worstUs = 0
      ..totalUs = 0
      ..frames = 0;
    // A mano se le sube la velocidad: es la prueba del camino, no la espera.
    WorksController.photoHurry = 70;
    while (!t.done && spins++ < 900) {
      _fill(building, t, chest);
      await _game(0.1);
      if (t.stage != last) {
        last = t.stage;
        final high = 3.0 + 3.6 * last;
        _cam(h + out * (8 + last * 1.6) + side * 3 + up * high * 0.5,
            h + up * high * 0.55);
        _log('Tramo $last a los ${spins ~/ 10} s; '
            '${_works.statusOf(t.heart)}');
        await _game(0.3);
        await _shot('4_tramo$last');
      }
    }
    WorksController.photoHurry = 1;
    _log('Terminada: ${t.done}; ${_count(building, t)} piezas; '
        '${_works.statusOf(t.heart)}. Obra: media '
        '${_works.totalUs ~/ math.max(1, _works.frames)} µs, peor '
        '${_works.worstUs} µs; ${_works.laps}.');
    await _game(7);
    _cam(h + out * 15 + side * 4 + up * 1.5, h + up * 6.5);
    await _game(1);
    await _shot('5_torre');
    await _fps('Torre de cerca');
    game.setHour(22.5);
    await _game(1.5);
    await _shot('6_noche');
    await _fps('Torre de noche');
    // De lejos: el hilo se ve desde donde se empezó.
    _eye = null;
    for (final (far, name) in const [(300.0, '7_a300'), (1500.0, '8_a1500')]) {
      _stand(h + out * far, -out);
      await _game(6);
      final e = _me.position + _me.position.normalized() * 2.5;
      _cam(e, e - out * 100 + _me.position.normalized() * 28);
      await _game(1);
      await _shot(name);
    }
    // Todas en pie: los arcos.
    for (final o in all.skip(1)) {
      o.stage = 5;
    }
    await _game(8);
    await _shot('9_tejido');
    game.setHour(10);
    _stand(h + out * 9, -out);
    await _game(5);
    // El interior: la escala.
    _cam(h + up * 0.9 + out * 1.0, h + up * 3.5 - out * 0.4);
    await _game(1);
    await _shot('a_adentro');
    final top = h + up * (12 * 0.735 + 0.9);
    _cam(top + out * 1.9, top + out * 40 - up * 4);
    await _game(1);
    await _shot('b_mirador');
  }

  int _count(BuildingController b, Tower t) =>
      b.state.piecesOf(t.base).length - 1;

  void _fill(BuildingController b, Tower t, int id) {
    final c = b.state.chests[id];
    if (c == null || !t.rising) return;
    final n = _works.authority!.needsOf(t);
    for (final e in n.items.entries) {
      if (c.count(e.key) < 30) c.add(e.key, 30);
    }
    for (final (g, left) in n.gifts) {
      final item = Items.all.firstWhere((d) => g.accepts(d.id)).id;
      if (c.count(item) == 0) c.add(item, left);
    }
  }

  /// Se para delante del corazón, lo mira y aprieta la E.
  Future<void> _press(
      vm.Vector3 h, vm.Vector3 up, vm.Vector3 out, String want) async {
    final camp = CampController.live!;
    for (final a in const [0.0, 0.8, -0.8, 1.6, -1.6, 3.1]) {
      final d = out * math.cos(a) + up.cross(out) * math.sin(a);
      _stand(h + d * 1.4, -d);
      _hold = h + up * 0.8;
      await _game(1);
      final label = camp.debugFocusLabel ?? '';
      if (!label.contains(want)) continue;
      camp
        ..interactDown()
        ..interactUp();
      _log('E: «$label».');
      await _game(0.4);
      _hold = null;
      return;
    }
    _log('E: no salió «$want» (${camp.debugFocusLabel}).');
    _hold = null;
  }

  void _cam(vm.Vector3 eye, vm.Vector3 look) {
    final d = eye.normalized();
    final low = game.flightWorld.surfaceRadius(d) + 0.6;
    _eye = eye.length < low ? d * low : eye;
    _look = look;
  }

  void _stand(vm.Vector3 near, vm.Vector3 heading) {
    game.followOverride(null, null, 0);
    _eye = _look = null;
    final d = near.normalized();
    final flat = heading - d * heading.dot(d);
    _me
      ..position.setFrom(d * (game.flightWorld.surfaceRadius(d) + 0.12))
      ..forward = flat.normalized()
      ..speed = 0
      ..climb = 0
      ..mode = MotionMode.grounded;
  }

  void _aim(vm.Vector3 target) {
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

  Future<void> _fps(String what) async {
    final sw = Stopwatch()..start();
    final f0 = _frames;
    await _wait(4000);
    _log('$what: ${((_frames - f0) / sw.elapsedMilliseconds * 1000).toStringAsFixed(1)} FPS.');
  }

  Future<void> _wait(int ms) => Future.delayed(Duration(milliseconds: ms));

  Future<void> _game(double s) async {
    final to = _clock + s;
    while (_clock < to) {
      await _wait(4);
    }
  }

  Future<void> _shot(String name) async {
    game.weather?.force(0, game.worldTime - 60);
    _write('estado.txt', name);
    await _wait(1100);
  }

  void _write(String file, String text) =>
      File('$dir/$file').writeAsStringSync(text);
  void _log(String s) =>
      File('$dir/medidas.txt').writeAsStringSync('$s\n', mode: FileMode.append);
}
