import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/domain/flight_input.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/domain/flight_world.dart';
import '../../world/presentation/world_game.dart';
import '../domain/creature_family.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../mount/domain/bird_genome.dart';
import '../domain/hold_on.dart';
import '../domain/mount_class.dart';
import '../domain/mount_tuning.dart';
import '../domain/planet_codex.dart';
import '../domain/tame_diet.dart';
import '../domain/trust.dart';
import 'creature_controller.dart';

/// `--foto-doma-ganada <carpeta>` (`doma_ganada.md`) con `--prueba` y
/// `--codice planeta`: sube a
/// una gigante sin riendas y con las de hierro (`progreso_doma.md`), a
/// una de tierra y aguanta, a otra y se deja tirar, a una de agua, a una
/// que vuela y al ave del inicio en su cima. Se inclina 0,3 s después de
/// cada aviso, como alguien atento. Lo medido va a `medidas.txt`.
class DomaGanadaPhoto {
  DomaGanadaPhoto._();

  static String? dir;
  static bool _started = false;

  static void start() {
    if (dir == null || _started) return;
    _started = true;
    unawaited(DomaGanadaPhoto._()._go());
  }

  late WorldGame game;
  late CreatureController cc;
  double _clock = 0;
  int _frames = 0;
  bool _play = false;
  Buck? _seen;
  double _since = 0;

  // Lo medido en cada prueba.
  double _far = 0, _high = 0, _worstJump = 0, _under = 0;
  vm.Vector3? _home, _last;

  FlightState get _me => game.localState.rider;
  FlightWorld get _w => game.flightWorld;

  Future<void> _go() async {
    while (CreatureController.live?.game.loadTimes.containsKey('shaders') !=
        true) {
      await _wait(200);
    }
    cc = CreatureController.live!;
    game = cc.game;
    final previous = game.onBuildFrame;
    game.onBuildFrame = (dt) {
      previous?.call(dt);
      _clock += dt;
      _frames++;
      _probe(dt);
    };
    await _wait(8000);
    game.scriptInput = (_) => _keys();
    try {
      await _all();
    } catch (e, s) {
      _log('FALLÓ: $e\n$s');
    }
    _write('estado.txt', 'fin');
  }

  FlightInput _keys() {
    final b = cc.wildRide.hold?.buck;
    if (b != _seen) {
      _seen = b;
      _since = _clock;
    }
    if (!_play || b == null || _clock - _since < 0.3) {
      return const FlightInput();
    }
    return FlightInput(turn: b.x, pitch: b.y);
  }

  void _probe(double dt) {
    if (!cc.wildRide.on) return;
    final p = game.localState.active.position;
    final home = _home ??= p.clone();
    _far = math.max(_far, p.distanceTo(home));
    final alt = p.length - _w.surfaceRadius(p.normalized());
    _high = math.max(_high, alt);
    _under = math.min(_under, alt);
    final last = _last;
    if (last != null && dt > 0) {
      _worstJump = math.max(_worstJump, p.distanceTo(last) / dt);
    }
    _last = p.clone();
  }

  Future<void> _all() async {
    game.setHour(10);
    if (game.birdOut) game.storeBird();
    cc.codex.tameIntroSeen = true;
    final land = _spot((p) => _flat(p, 14));
    if (land == null) return _log('Sin llano cerca.');
    SpeciesDef pick(bool Function(SpeciesDef s) ok) => PlanetCodex
        .active
        .species
        .firstWhere((s) => MountClass.of(s) != null && ok(s));
    bool walks(SpeciesDef s) =>
        s.mount == MountKind.land &&
        !MountTuning.flies(s) &&
        !TameDiet.isRare(s);
    final giant = pick((s) => walks(s) && MountClass.of(s) == MountClass.giant);
    final small = pick((s) => walks(s) && MountClass.of(s) == MountClass.small);
    final winged = pick(MountTuning.flies);
    final swimmer = pick((s) => s.mount == MountKind.water);
    await _food(giant, land);
    await _ride('gigante_sin', giant.number, land, shots: true);
    CampController.live!.inventory.add(Reins.hierro, 1);
    await _ride('gigante_con', giant.number, land, shots: true, eyes: true);
    await _ride('tierra', small.number, land, shots: true, eyes: true);
    await _ride('tirado', small.number, land, play: false);
    await _ride('alada', winged.number, land, shots: true);
    final sea = _spot((p) => _deep(p, 40), step: 40, most: 6000);
    if (sea == null) {
      _log('Sin mar cerca.');
    } else {
      await _ride('agua', swimmer.number, sea, shots: true);
    }
    await _birdRide();
  }

  /// Cruda, plato y plato en su punto (§4).
  Future<void> _food(SpeciesDef s, vm.Vector3 at) async {
    _put(at);
    await _game(2);
    final up = _me.position.normalized();
    final side = up.cross(_me.forward)..normalize();
    final d = (_me.position + side * 2).normalized();
    final key = cc.debugSpawnWild(s, d * _w.surfaceRadius(d), seed: 5);
    await _game(1.5);
    for (final (food, item) in [
      (s.favorite, 'baya'),
      (s.favorite, 'brocheta'),
      (s.favorite, 'brocheta_fino'),
    ]) {
      cc.debugSetTrust(key, 40);
      final took = cc.offerFood(food, item);
      _log(
        'comida ${s.name} $item: ${took ? 'la come' : 'no la quiere'}, '
        'confianza 40 → ${cc.debugWild(key)?.trust.toStringAsFixed(0)}.',
      );
      await _game(11);
    }
    cc.debugRemoveWild(key);
  }

  Future<void> _ride(
    String name,
    int number,
    vm.Vector3 at, {
    bool play = true,
    bool shots = false,
    bool eyes = false,
  }) async {
    if (cc.riding) cc.debugDismount();
    if (cc.party.outIndex != null) cc.toggleCompanion();
    _put(at);
    await _game(2.5);
    final sp = speciesByNumber(number)!;
    final up = _me.position.normalized();
    final side = up.cross(_me.forward)..normalize();
    final d = (_me.position + side * (0.7 + sp.maxSize * 0.35)).normalized();
    final deep = _w.isWater(d) ? 0.5 : 0.0;
    final key = cc.debugSpawnWild(
      sp,
      d * (_w.surfaceRadius(d) - deep),
      seed: 77 + number,
    );
    cc.debugSetTrust(key, TrustRules.tameAt + 1);
    await _game(1.2);
    final before = cc.party.party.length + cc.party.stable.length;
    final offers = cc.interactOffers().where((o) => '${o.key}'.startsWith('súb'));
    if (offers.isEmpty) {
      cc.debugRemoveWild(key);
      return _log('$name: no ofrece «Súbete» (${cc.debugWild(key)?.gap}).');
    }
    offers.first.act();
    await _hold(name, play: play, shots: shots, eyes: eyes);
    final won = cc.party.party.length + cc.party.stable.length > before;
    final w = cc.debugWild(key);
    _log(
      '$name (${sp.name}): ${won ? 'ES TUYA' : 'te tiró'}; montado '
      '${cc.riding}, volteretas ${_me.tumble.toStringAsFixed(2)}, confianza '
      '${w?.trust.toStringAsFixed(0) ?? '-'}, vida '
      '${(game.health.fraction * 100).round()} %.',
    );
    await _game(1.2);
    _log('$name: vida al caer ${(game.health.fraction * 100).round()} %.');
    await _shot('${name}_fin');
    if (!won) cc.debugRemoveWild(key);
  }

  Future<void> _hold(
    String name, {
    required bool play,
    required bool shots,
    bool eyes = false,
  }) async {
    _play = play;
    _far = _high = _worstJump = _under = 0;
    _home = _last = null;
    final from = _clock, n0 = _frames;
    var next = 0;
    while (cc.wildRide.on && _clock - from < 45) {
      final h = cc.wildRide.hold;
      if (shots && next < 3 && h?.phase == BuckPhase.pull) {
        next++;
        if (next == 3 && !eyes) game.zoom(-60);
        if (next == 3 && eyes) game.firstPersonView = true;
        await _game(next == 3 ? 0.55 : 0.4);
        final b = h?.buck;
        await _shot('${name}_$next${b == null ? '' : '_${b.name}'}');
      }
      await _wait(4);
    }
    if (shots && !eyes) game.zoom(40);
    if (eyes) game.firstPersonView = false;
    final t = _clock - from;
    _log(
      '$name: ${t.toStringAsFixed(1)} s, se alejó ${_far.toStringAsFixed(0)} '
      'u, alto ${_high.toStringAsFixed(1)} u, bajo ${_under.toStringAsFixed(2)}'
      ', rapidez máx. ${_worstJump.toStringAsFixed(1)} u/s, '
      '${((_frames - n0) / t).toStringAsFixed(0)} FPS.',
    );
  }

  Future<void> _birdRide() async {
    if (cc.riding) cc.debugDismount();
    if (cc.party.outIndex != null) cc.toggleCompanion();
    final sw = Stopwatch()..start();
    final nest = game.debugWildBird();
    final start = game.startPoint!;
    final rs = _w.surfaceRadius(start.normalized());
    _log(
      'Nido: a ${nest.distanceTo(start).toStringAsFixed(0)} u del inicio, '
      '${(nest.length - rs).toStringAsFixed(0)} u más alto; elegirlo tardó '
      '${sw.elapsedMilliseconds} ms; en agua: '
      '${_w.isWater(nest.normalized())}.',
    );
    final up = nest.normalized();
    _put(nest + _tangent(up) * 2.2);
    await _game(3);
    await _shot('ave_nido');
    for (final (play, lineage) in [
      (false, null),
      for (final l in BirdLineage.values) (true, l),
    ]) {
      if (lineage != null) {
        game
          ..setBird(firstSeedOf(lineage))
          ..debugWildBird();
      }
      final tag = lineage?.name ?? 'tirado';
      // Espera a que vuelva y se pose (y a que el nido busque su claro).
      final from = _clock;
      while (_clock - from < 40) {
        final n = game.localState.nest ?? nest;
        _put(n + _tangent(up) * 2.2);
        await _game(0.5);
        final b = game.localState.bird.body;
        if (b.isGrounded && b.position.distanceTo(n) < 1.5) break;
      }
      _log('ave: en su nido a los ${(_clock - from).toStringAsFixed(1)} s.');
      cc.wildRide.startBird();
      if (!cc.wildRide.on) return _log('ave: no se pudo montar.');
      await _hold('ave_$tag', play: play, shots: play);
      _log(
        'ave $tag: ${game.birdStatus.name}, montado ${game.localState.mounted}, '
        'vida ${(game.health.fraction * 100).round()} %.',
      );
      await _game(1);
      await _shot('ave_${tag}_fin');
      if (game.localState.mounted) game.interact();
      await _game(4);
    }
  }

  bool _flat(vm.Vector3 p, double r) {
    final up = p.normalized();
    if (_w.isWater(up)) return false;
    final h = _w.surfaceRadius(up), a = _tangent(up), b = up.cross(a);
    for (var k = 0; k < 8; k++) {
      final c = k * math.pi / 4;
      final q = (up * h + (a * math.cos(c) + b * math.sin(c)) * r).normalized();
      if (_w.isWater(q) || (_w.surfaceRadius(q) - h).abs() > 3) return false;
    }
    return true;
  }

  bool _deep(vm.Vector3 p, double r) {
    final up = p.normalized();
    final h = _w.surfaceRadius(up), a = _tangent(up), b = up.cross(a);
    if (!_w.isWater(up) || h - _w.floorRadius(up) < 5) return false;
    for (var k = 0; k < 8; k++) {
      final c = k * math.pi / 4;
      final q = (up * h + (a * math.cos(c) + b * math.sin(c)) * r).normalized();
      if (!_w.isWater(q)) return false;
    }
    return true;
  }

  vm.Vector3? _spot(
    bool Function(vm.Vector3 p) ok, {
    double step = 10,
    double most = 600,
  }) {
    final from = _me.position.clone(), up = from.normalized();
    final a = _tangent(up), b = up.cross(a);
    for (var r = 0.0; r < most; r += step) {
      for (var k = 0; k < 16; k++) {
        final c = k * math.pi / 8;
        final p = from + (a * math.cos(c) + b * math.sin(c)) * r;
        if (ok(p)) return p;
      }
    }
    return null;
  }

  void _put(vm.Vector3 near) {
    final d = near.normalized();
    _me
      ..position.setFrom(d * (_w.surfaceRadius(d) + 0.12))
      ..forward = _tangent(d)
      ..speed = 0
      ..climb = 0
      ..mode = MotionMode.grounded;
  }

  static vm.Vector3 _tangent(vm.Vector3 up) {
    var t = up.cross(vm.Vector3(0, 1, 0));
    if (t.length2 < 1e-6) t = up.cross(vm.Vector3(1, 0, 0));
    return t..normalize();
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
    await _wait(900);
  }

  void _write(String file, String text) =>
      File('$dir/$file').writeAsStringSync(text);
  void _log(String s) => File(
    '$dir/medidas.txt',
  ).writeAsStringSync('$s\n', mode: FileMode.append);
}
