import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:flutter/services.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../camp/presentation/camp_controller.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../world/presentation/world_game.dart';
import '../domain/build_materials.dart';
import '../domain/build_state.dart';
import '../domain/pieces.dart';
import '../domain/pillar_depth.dart';
import 'building_controller.dart';

/// `--foto-postes <carpeta>` (`construccion_v3.md` §13) con `--prueba`: en
/// el borde de una ladera brava, con el martillo en la mano, arrastra un
/// piso sobre el vacío, arrastra un poste desde su borde hasta el fondo,
/// quita un tramo del medio, y copia y pega la obra en un llano. Lo que
/// pasó va a `medidas.txt`.
class PostesPhoto {
  PostesPhoto._();

  static String? dir;
  static PostesPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = PostesPhoto._();
    unawaited(run._go());
  }

  late WorldGame game;
  double _clock = 0;
  vm.Vector3? _eye, _look, _hold;

  FlightState get _me => game.localState.rider;
  BuildingController get _build => BuildingController.live!;

  Future<void> _go() async {
    while (CampController.live?.game.loadTimes.containsKey('shaders') != true) {
      await _wait(200);
    }
    game = CampController.live!.game;
    final previous = game.onBuildFrame;
    game.onBuildFrame = (dt) {
      previous?.call(dt);
      _clock += dt;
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

  double _floor(vm.Vector3 p) => game.flightWorld.surfaceRadius(p.normalized());

  vm.Vector3 _onFloor(vm.Vector3 p) => p.normalized() * _floor(p);

  /// El borde más bravo cerca: (el borde, hacia abajo, cuánto cae a 3 u).
  (vm.Vector3, vm.Vector3, double)? _cliff(vm.Vector3 from) {
    final up = from.normalized();
    final e1 = up.cross(vm.Vector3(0.3, 0.9, 0.2))..normalize();
    final e2 = up.cross(e1);
    (vm.Vector3, vm.Vector3, double)? best;
    for (var r = 20.0; r < 900; r += 6) {
      final n = (r / 5).round();
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final p = _onFloor(from + e1 * (math.cos(a) * r) + e2 * (math.sin(a) * r));
        final h = p.length;
        if (game.flightWorld.isWater(p.normalized()) || h > 12560) continue;
        for (var q = 0; q < 8; q++) {
          final b = q * math.pi / 4;
          final out = e1 * math.cos(b) + e2 * math.sin(b);
          final far = p + out * 2.6;
          final drop = h - _floor(far);
          if (drop < 2.5 || drop > 9 || h - _floor(p + out * 0.9) < 1.3) {
            continue;
          }
          // Parejo donde se para el viajero: que no resbale.
          final side = e1 * -math.sin(b) + e2 * math.cos(b);
          final rough = [
            for (final (x, z) in const [
              (0.8, 0.0), (1.6, 0.0), (2.4, 0.0), (3.4, 0.0),
              (1.6, 0.9), (1.6, -0.9),
            ])
              (h - _floor(p - out * x + side * z)).abs(),
          ].reduce(math.max);
          if (rough > 0.55) continue;
          if (game.flightWorld.isWater(far.normalized())) continue;
          if (best == null || drop > best.$3) best = (p, out, drop);
        }
      }
      if (best != null && best.$3 > 4) break;
    }
    return best;
  }

  Future<void> _all() async {
    final camp = CampController.live!;
    game
      ..setHour(10)
      ..firstPersonView = true;
    if (game.birdOut) game.storeBird();
    if (CreatureController.live?.debugCompanion != null) {
      CreatureController.live!.toggleCompanion();
    }
    final inv = camp.inventory;
    for (final id in [for (final s in inv.slots) ?s?.id]) {
      inv.remove(id, inv.count(id));
    }
    camp.receive({BuildMaterials.martillo: 1, 'madera': 200, 'piedra': 90});
    camp.selected.value =
        inv.slots.indexWhere((s) => s?.id == BuildMaterials.martillo);
    final found = _cliff(_me.position.clone());
    if (found == null) return _log('Sin ladera.');
    final (edge, out, drop) = found;
    _log('Ladera a ${edge.distanceTo(_me.position).round()} u: cae '
        '${drop.toStringAsFixed(1)} u en 2,6 u.');
    final up = edge.normalized();
    _stand(edge - out * 1.6, out);
    await _game(6);

    // El piso, arrastrado hacia el vacío.
    _build.debugPick(Pieces.suelo);
    _log('Parado a ${_me.position.distanceTo(edge).toStringAsFixed(1)} u del '
        'borde.');
    _hold = _onFloor(edge - out * 0.6) + up * 0.05;
    await _game(0.7);
    _log('Piso: ${_build.debugAim ?? 'bien'} · ${_build.hint.value}');
    var had = _ids();
    _build.primary();
    await _game(0.4);
    final from = _hold!.clone();
    for (var k = 1; k <= 30; k++) {
      _hold = from + out * (2.4 * k / 30);
      await _game(0.05);
    }
    await _game(0.6);
    final hint = _build.hint.value;
    await _shot('1_piso_arrastrado');
    _build.release();
    _log('Piso arrastrado: ${_ids().length - had.length} piezas · $hint');
    final base = _build.state.pieces.values.last.base;
    final f = _build.state.bases[base]!.frame;

    // El poste, debajo del borde de afuera (R), y hasta el fondo.
    // El piso con más vacío debajo.
    double gap(PieceRecord p) {
      final at = f.toWorld(p.x, p.z, p.h);
      return at.length - _floor(at);
    }

    final floors = _build.state.piecesOf(base).toList()
      ..sort((a, b) => gap(a).compareTo(gap(b)));
    _log('Vacío bajo cada piso: '
        '${[for (final p in floors) gap(p).toStringAsFixed(1)].join(' · ')}');
    final last = floors.last;
    final rim = f.toWorld(last.x, last.z, last.h) + out * 0.2;
    _build.debugPick(Pieces.piloteTronco);
    _build.hammerKey(LogicalKeyboardKey.keyR, shift: false, ctrl: false);
    _stand(edge - out * 1.0, out);
    await _game(1);
    _hold = rim + f.up * 0.04;
    await _game(0.7);
    _log('Poste: ${_build.debugAim ?? 'bien'} · ${_build.hint.value}');
    await _shot('2_poste_debajo');
    had = _ids();
    _build.primary();
    await _game(0.4);
    for (var k = 1; k <= 60; k++) {
      _hold = rim - f.up * (9.0 * k / 60);
      await _game(0.05);
    }
    await _game(1);
    final hint2 = _build.hint.value;
    _build.release();
    _hold = null;
    final posts = [
      for (final p in _build.state.piecesOf(base))
        if (p.type == Pieces.piloteTronco) p,
    ]..sort((a, b) => b.h.compareTo(a.h));
    _log('Poste arrastrado: ${posts.length} tramos · $hint2');
    for (final p in posts) {
      final foot = f.toWorld(p.x, p.z, p.h);
      _log('  pie a ${(foot.length - _floor(foot)).toStringAsFixed(2)} u del '
          'suelo, baja ${PillarDepth.depthOf(p.mask).toStringAsFixed(2)}');
    }
    final side = up.cross(out)..normalize();
    final far = rim + out * 4.5 + side * 3.5;
    _cam(far.normalized() * math.max(_floor(far) + 0.5, rim.length - 1.2),
        rim - up * 1.4);
    await _game(1.5);
    await _shot('3_poste_hasta_abajo');
    if (posts.length > 3) {
      final mid = posts[posts.length ~/ 2];
      final why = _build.state.removalProblem(mid.id);
      _log('Quitar un tramo del medio: ${why ?? 'se puede'}');
    }

    // Copiar y pegar la obra en un llano, con una fogata cerca (§7.1).
    camp.placeForProbe(Items.fogata, _onFloor(edge - out * 4));
    await _game(1);
    _build.debugCopy(base);
    final level = _flat(edge);
    _eye = _look = null;
    _stand(level, out);
    await _game(6);
    had = _ids();
    _log('Copia: ${_build.debugAim ?? 'bien'} · ${_build.hint.value}');
    _build.debugClick();
    await _game(0.6);
    _log('Andamios: ${[
      for (final s in _build.state.scaffolds.values)
        '${s.pending.length} piezas a '
            '${_build.state.bases[s.base]?.center.distanceTo(_me.position).toStringAsFixed(1)} u',
    ]}; ${_build.hint.value}');
    await _shot('4_copia_andamio');
    _log('Construir todo: ${_build.debugBuildAll()}');
    await _game(1);
    final now = [
      for (final p in _build.state.pieces.values)
        if (!had.contains(p.id)) p,
    ];
    final kinds = <String, int>{};
    for (final p in now) {
      kinds[p.type] = (kinds[p.type] ?? 0) + 1;
    }
    _log('Pegadas ${now.length} de ${had.length}: $kinds');
    if (now.isNotEmpty) {
      final g = _build.state.bases[now.first.base]!.frame;
      final c = g.toWorld(now.first.x, now.first.z, now.first.h);
      _cam(c + side * 5 - out * 4 + up * 2.2, c);
      await _game(1.5);
      await _shot('5_copia_pegada');
    }
  }

  Set<int> _ids() => _build.state.pieces.keys.toSet();

  vm.Vector3 _flat(vm.Vector3 from) {
    final up = from.normalized();
    final e1 = up.cross(vm.Vector3(0.3, 0.9, 0.2))..normalize();
    final e2 = up.cross(e1);
    var best = from;
    var bad = double.infinity;
    for (var r = 12.0; r < 34; r += 4) {
      for (var k = 0; k < 16; k++) {
        final a = k * math.pi / 8;
        final p = _onFloor(from + e1 * (math.cos(a) * r) + e2 * (math.sin(a) * r));
        if (game.flightWorld.isWater(p.normalized())) continue;
        var lo = p.length, hi = p.length;
        for (var q = 0; q < 8; q++) {
          final b = q * math.pi / 4;
          final h = _floor(p + (e1 * math.cos(b) + e2 * math.sin(b)) * 4);
          lo = math.min(lo, h);
          hi = math.max(hi, h);
        }
        if (hi - lo < bad) {
          bad = hi - lo;
          best = p;
        }
      }
    }
    return best;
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
