import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../building/domain/base_grid.dart';
import '../../building/domain/pieces.dart';
import '../../building/presentation/building_controller.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../energy/domain/energy_items.dart';
import '../../energy/domain/vein_field.dart';
import '../../energy/presentation/energy_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../world/presentation/world_game.dart';
import '../domain/belt_rules.dart';
import 'belts_controller.dart';

/// `--foto-cintas <carpeta>` (`cintas.md` §10) con `--prueba`: tiende con la
/// E una línea de taladro a cofres con un rodillo que junta y reparte, le
/// pone un filtro, choca con ella y mide 40 cintas llenas. A `medidas.txt`.
class CintasPhoto {
  CintasPhoto._();

  static String? dir;
  static CintasPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = CintasPhoto._();
    unawaited(run._go());
  }

  late WorldGame game;
  double _clock = 0;
  int _frames = 0;
  vm.Vector3? _eye, _look, _hold;

  FlightState get _me => game.localState.rider;
  BeltsController get _belts => BeltsController.live!;
  BuildingController get _build => BuildingController.live!;
  EnergyController get _energy => _belts.energy;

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
    final camp = CampController.live!;
    game
      ..setHour(9.5)
      ..firstPersonView = true;
    if (game.birdOut) game.storeBird();
    if (CreatureController.live?.debugCompanion != null) {
      CreatureController.live!.toggleCompanion();
    }
    while (_energy.veins == null) {
      await _wait(100);
    }
    final field = _energy.veins!, from = _me.position.clone();
    LivingVein? v;
    for (final (x, y, z) in field.cellsNear(from, 2400)) {
      final c = field.at(x, y, z);
      await _wait(1);
      if (c == null || c.kind != VeinKind.cobre) continue;
      if (v == null ||
          c.position.distanceTo(from) < v.position.distanceTo(from)) {
        v = c;
      }
    }
    if (v == null) return _log('Sin veta de cobre.');
    final up = v.position.normalized();
    var out = from - v.position;
    out = (out - up * out.dot(up))..normalize();
    _stand(v.position + out * (v.radius + 5), -out);
    await _game(9);
    final frame = BaseFrame(_me.position.clone(), _me.position.normalized());
    final o = frame.toLocal(v.position);
    final len = math.sqrt(o.x * o.x + o.z * o.z);
    final ux = o.x / len, uz = o.z / len;
    (double, double) at(double ahead, double side) =>
        (ux * ahead - uz * side, uz * ahead + ux * side);
    final edge = len - v.radius;
    final base = _build.placeForPhoto([
      for (final (type, a, s) in [
        (Pieces.molino, -3.0, -8.0),
        (Pieces.taladro, edge - 0.7, 0.0),
        (Pieces.rodillo, -2.0, 0.0),
        (Pieces.cofre, -1.0, 5.0),
        (Pieces.cofre, -8.0, 3.0),
        (Pieces.cofre, -8.0, -3.0),
        (Pieces.horno, -9.6, -4.2),
      ])
        () {
          final (x, z) = at(a, s);
          return (type, x, z, math.atan2(-uz, -ux));
        }(),
    ])!;
    final build = _build.state;
    final [mill, drill, roller, src, a, b, kiln] = [
      for (final p in build.piecesOf(base)) p.id,
    ];
    final inv = camp.inventory;
    for (final id in [for (final s in inv.slots) ?s?.id]) {
      inv.remove(id, inv.count(id));
    }
    camp.receive({EnergyItems.hilo: 12, BeltItems.cinta: 40, 'piedra': 5});
    int slot(String id) => inv.slots.indexWhere((s) => s?.id == id);
    build.chests[src]!
      ..add('piedra', 60)
      ..add('madera', 60)
      ..add('lingote_cobre', 30);
    camp.selected.value = slot(EnergyItems.hilo);
    await _game(1);
    _energy
      ..tieAt(mill)
      ..tieAt(drill);
    await _game(1);
    _log('Taladro sin cinta: ${_energy.statusOf(drill)}.');

    // Con la E de verdad.
    camp.selected.value = slot(BeltItems.cinta);
    await _game(0.5);
    await _tie(kiln, frame);
    await _tie(drill, frame, away: out);
    final p = _foot(drill), q = _foot(roller);
    _stand(p + (q - p) * 0.7 + frame.up.cross(out) * 0.3, p - q);
    await _game(0.8);
    _aim(p + (q - p) * 0.35 + frame.up * 0.3);
    await _game(0.3);
    await _shot('1_en_mano');
    await _tie(roller, frame);
    await _tie(a, frame);
    await _tie(roller, frame);
    await _tie(b, frame);
    await _tie(src, frame);
    await _tie(roller, frame);
    _log('Cintas: ${_belts.state.belts.length}; quedan '
        '${inv.count(BeltItems.cinta)} de 40. Punta: ${_belts.carrying}.');
    camp.selected.value = 7;
    final m = _foot(roller), side = frame.up.cross(out);
    _cam(m + side * 8 + out * 4 + up * 3.5, m + up * 0.2);
    await _game(26);
    await _shot('2_linea');
    await _fps('La línea');
    _cam(m + side * 0.9 + out * 0.8 + up * 1.0, m + up * 0.2);
    await _game(1);
    await _shot('3_rodillo');
    final d = _foot(drill);
    _cam(d + out * 3.2 + side * 1.5 + up * 0.9, d + out * 1.2 + up * 0.3);
    await _game(1);
    await _shot('4_taladro');
    final c = _foot(a);
    _cam(c + (m - c).normalized() * 1.7 + side * 0.9 + up * 1.1, c + up * 0.3);
    await _game(1);
    await _shot('5_llega');
    _report('Al minuto', [src, a, b], drill);

    // El filtro, con lo que se tiene en la mano.
    camp.selected.value = slot('piedra');
    await _press(m, _foot(b), frame, 'solo');
    // Choca, y con un salto se pasa.
    await _cross(m, _foot(src), frame, jump: false);
    await _cross(m, _foot(src), frame, jump: true);
    await _game(8);
    _report('Con el filtro', [src, a, b], drill);
    _eye = null;
    camp.selected.value = slot(BeltItems.cinta);
    await _game(0.3);
    final had = inv.count(BeltItems.cinta);
    await _press(m, _foot(a), frame, 'Recoger');
    _log('Recogida: volvieron ${inv.count(BeltItems.cinta) - had} cintas; '
        'mochila: ${[for (final s in inv.slots) if (s != null) '${s.id} ${s.count}']}.');

    // 40 cintas llenas.
    _stand(m + out * 30, -out);
    await _game(4);
    await _fps('Antes de las 40');
    final many = _build.placeForPhoto([
      for (var i = 0; i < 40; i++) ...[
        (Pieces.cofre, -5.0 + (i ~/ 20) * 12, -10.0 + (i % 20) * 1.1, 0.0),
        (Pieces.cofre, 5.0 + (i ~/ 20) * 12, -10.0 + (i % 20) * 1.1, 0.0),
      ],
    ])!;
    final ids = [for (final p in build.piecesOf(many)) p.id];
    const things = ['piedra', 'madera', 'mena_cobre', 'lingote_cobre', 'fibra'];
    for (var i = 0; i < ids.length; i += 2) {
      build.chests[ids[i]]!.add(things[(i ~/ 2) % 5], 200);
      _belts.authority!.handle({
        'k': 'cin_tender', 'a': ids[i], 'b': ids[i + 1], 'n': 99, 'j': 'x', //
      }).forEach((c) => _belts.state.apply(c, build, me: _belts.me));
    }
    final s = _me.position.clone();
    _cam(s + side * 3 + out * 15 + up * 7, s);
    await _game(12);
    _belts
      ..worstUs = 0
      ..slow = 0
      ..totalUs = 0
      ..frames = 0;
    await _shot('6_cuarenta');
    await _fps('40 cintas llenas');
    // Con dos guardados adentro.
    await _game(40);
    _log('${_belts.state.belts.length} cintas, ${_belts.view!.things} cosas y '
        '${_belts.view!.boxes} cajas: medio '
        '${_belts.totalUs ~/ math.max(1, _belts.frames)} µs, peor '
        '${_belts.worstUs} µs ${_belts.worstOf}; ${_belts.slow} de '
        '${_belts.frames} cuadros pasan de 2 ms.');
    _cam(s + side * 2 + up * 1.2 + out * 2, s + up * 0.3 - side * 3);
    await _game(1);
    await _shot('7_cerca');
    game.setHour(22.5);
    await _game(2);
    await _shot('8_noche');
  }

  void _report(String when, List<int> chests, int drill) {
    final build = _build.state;
    _log('$when: ${[
      for (final id in chests)
        {
          for (final i in const ['piedra', 'madera', 'lingote_cobre', 'mena_cobre'])
            i: build.chests[id]!.count(i),
        },
    ]}; taladro: ${_energy.statusOf(drill)}.');
    for (final b in _belts.state.belts.values) {
      _log('  ${_name(b.from)}→${_name(b.to)}: ${_belts.statusOf(b)}');
    }
  }

  /// Mira la cinta entre [a] y [b] y aprieta la E.
  Future<void> _press(
      vm.Vector3 a, vm.Vector3 b, BaseFrame f, String want) async {
    final mid = (a + b) * 0.5, along = (b - a).normalized();
    final side = f.up.cross(along);
    _stand(mid + side * 1.2, -side);
    _hold = mid + f.up * BeltRules.height;
    await _game(1);
    final camp = CampController.live!, label = camp.debugFocusLabel;
    if (label != null && label.contains(want)) {
      camp
        ..interactDown()
        ..interactUp();
    }
    await _game(0.4);
    _hold = null;
    _log('E en la cinta: «$label» (quería «$want»).');
  }

  /// Camina contra la cinta de [a] a [b]: ¿la cruza?
  Future<void> _cross(vm.Vector3 a, vm.Vector3 b, BaseFrame f,
      {required bool jump}) async {
    final mid = (a + b) * 0.5, along = (b - a).normalized();
    final side = f.up.cross(along);
    _stand(mid + side * 1.5, -side);
    await _game(0.8);
    var top = 0.0;
    final to = _clock + 2.5;
    game.debugWalk = -side;
    while (_clock < to) {
      final off = (_me.position - mid).dot(side);
      game.debugJump = jump && off < 0.75 && off > 0.4;
      top = math.max(top, (_me.position - mid).dot(f.up));
      await _wait(4);
    }
    game
      ..debugWalk = null
      ..debugJump = false;
    _log('${jump ? 'Saltando' : 'Caminando'} contra la cinta: de 1.5 a '
        '${(_me.position - mid).dot(side).toStringAsFixed(2)} u; subió '
        '${top.toStringAsFixed(2)}.');
  }

  Future<void> _tie(int id, BaseFrame f, {vm.Vector3? away}) async {
    final p = _foot(id), off = away ?? f.direction(1.1 + id * 0.7);
    _stand(p + off * 1.5, -off);
    await _game(0.7);
    _hold = p + f.up * 0.3;
    await _game(0.4);
    final camp = CampController.live!, label = camp.debugFocusLabel;
    camp
      ..interactDown()
      ..interactUp();
    await _game(0.3);
    _hold = null;
    final c = _belts.carrying;
    _log('E en ${_name(id)}: «$label» → ${_belts.state.belts.length} cintas, '
        'punta en ${c == null ? 'nada' : _name(c)}.');
  }

  String _name(int id) => _build.state.pieces[id]?.def.name ?? '$id';

  vm.Vector3 _foot(int id) {
    final s = _build.state, p = s.pieces[id]!;
    return s.bases[p.base]!.frame.toWorld(p.x, p.z, p.h);
  }

  void _cam(vm.Vector3 eye, vm.Vector3 look) {
    final d = eye.normalized();
    final low = game.flightWorld.surfaceRadius(d) + 0.4;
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
