import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../audio/domain/sfx_rules.dart';
import '../../audio/presentation/game_sounds.dart';
import '../../coop/presentation/remote_avatar.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/domain/grapple.dart';
import '../../flight/presentation/traveler_model.dart';
import '../../mount/domain/ride.dart';
import '../../player/presentation/hand_view.dart';
import '../../wildlife/data/part_mesh.dart';
import '../../wildlife/presentation/wild_view.dart';
import '../../world/presentation/world_game.dart';
import '../domain/hook_prey.dart';
import '../domain/thread_powers.dart';
import '../domain/wind_cloth.dart';

enum _Hook { idle, flying, held, back }

/// El gancho y la tela de luz del viajero (`santuarios_y_mazmorras.md`
/// §3.1–3.2): a dónde se tira, cuándo prende y cómo se ve el hilo. Las
/// reglas del movimiento viven en la física.
class ThreadController {
  ThreadController(
    this.game, {
    required this.powers,
    required this.groundHit,
    required this.prey,
    required this.hands,
    this.friends,
  }) {
    final m = PartMesh.tube();
    _batch = PartBatch(
      MeshGeometry.fromArrays(
        positions: m.positions,
        normals: m.normals,
        colors: m.colors,
        indices: m.indices,
        bounds: m.bounds,
        retainCpuData: false,
      ),
      UnlitMaterial()..vertexColorWeight = 1,
      shadow: false,
    );
    game.scene.add(_batch.node);
    live = this;
  }

  final WorldGame game;
  final ThreadPowers Function() powers;

  /// La distancia al suelo o la roca por el rayo (el picado y las cuevas
  /// también), o null.
  final double? Function(
    vm.Vector3 from,
    vm.Vector3 dir,
    double start,
    double reach,
  )
  groundHit;

  /// Tu criatura, si el gancho la puede montar.
  final HookPrey? Function() prey;
  final HandView? Function() hands;

  /// Los amigos de la sala: su tela se ve igual que la tuya. De su gancho
  /// no viaja a dónde va prendido, así que su hilo no se dibuja.
  final Iterable<(int, RemoteAvatar)> Function()? friends;
  final Map<int, double> _friendCloth = {};

  late final PartBatch _batch;

  /// La de ahora y su tecla, para los guiones de fotos.
  static ThreadController? live;
  static bool debugHeld = false;

  /// Otra cosa que la mano agarra (la espadilla de una balsa): su
  /// dirección, o null.
  vm.Vector3? Function()? holding;

  /// La tecla del gancho, mantenida (la pone la página cada cuadro).
  bool held = false;
  bool _was = false;

  _Hook _state = _Hook.idle;
  double _t = 0, _clock = 0;
  final vm.Vector3 _tip = vm.Vector3.zero(), _dir = vm.Vector3.zero();
  double _reach = 0;

  /// El blanco: un punto fijo o una criatura.
  vm.Vector3 Function()? _at;
  double _arrive = GrappleTuning.arrive;
  void Function()? _mount;
  bool Function()? _valid;

  /// Cuánto está tejida la tela (0–1).
  double _cloth = 0;
  bool _wasGliding = false;
  double _windAt = 0;

  /// Para las pruebas: cuánto tardó en buscar el blanco (µs) y si prendió.
  int aimMicros = 0;
  String debugLast = '';
  bool get hooked => _state == _Hook.held;
  bool get flying => _state != _Hook.idle;

  void frame(double real) {
    if (game.config == null) return;
    final dt = real * game.debugTimeScale;
    final held = this.held || debugHeld;
    _clock += dt;
    final p = powers();
    game.footGlide = p.glideLevel;
    final rider = game.viewState.rider;
    final free = game.onOwnFeet && !game.localState.rider.isDiving;
    final press = held && !_was;
    _was = held;
    if (press && free && (_state == _Hook.idle || _state == _Hook.back)) {
      final level = p.hookLevel;
      if (level != null) _throw(level);
    }
    _t += dt;
    switch (_state) {
      case _Hook.idle:
        break;
      case _Hook.flying:
        _fly(dt, held && free, p.hookLevel);
      case _Hook.held:
        _pull(held && free);
      case _Hook.back:
        if (_t >= backTime) _state = _Hook.idle;
    }
    _draw(dt, rider);
  }

  /// Lo que tarda el hilo en volver a la mano (s).
  static const backTime = 0.22;

  vm.Vector3 get _look {
    final m = game.cameraNode.globalTransform;
    return vm.Vector3(m[8], m[9], m[10])..normalize();
  }

  void _throw(HookLevel level) {
    final watch = Stopwatch()..start();
    final eye = game.cameraPosition.clone(), dir = _look;
    final me = game.localState.rider.position;
    // En 3.ª la cámara va detrás: lo que hay entre ella y tú no cuenta.
    final start = math.max(0.4, (me - eye).dot(dir) + 0.3);
    final reach = start + level.range;
    var d = groundHit(eye, dir, start, reach) ?? double.infinity;
    // Al agua no se prende.
    final sea = _seaHit(eye, dir, reach);
    final water = sea != null && sea < d;
    if (water) d = sea;
    final solid = _solidHit(eye, dir, start, math.min(d, reach));
    if (solid != null) d = solid;
    _at = null;
    _mount = null;
    _valid = null;
    _arrive = GrappleTuning.arrive;
    final mine = prey();
    final toMine = _toPrey(mine, eye, dir, start, reach);
    final bird = _birdPrey();
    final toBird = _toPrey(bird, eye, dir, start, reach);
    final pick = toMine != null && (toBird == null || toMine <= toBird)
        ? mine
        : (toBird != null ? bird : null);
    if (pick != null) {
      _at = pick.at;
      _arrive = pick.arrive;
      _mount = pick.mount;
      _valid = pick.valid;
    } else if (d <= reach && (!water || solid != null)) {
      final point = eye + dir * d;
      if (point.distanceTo(me) > 1.6) _at = () => point;
    }
    _reach = d.isFinite ? math.min(d, reach) - start : level.range;
    _dir.setFrom(
      _at != null
          ? (_at!() - me).normalized()
          : ((eye + dir * reach) - me).normalized(),
    );
    _tip.setFrom(handAt());
    _state = _Hook.flying;
    _t = 0;
    aimMicros = watch.elapsedMicroseconds;
    debugLast =
        'Último tiro: suelo o roca a $d, tu criatura a $toMine, alcance $reach.';
    GameSounds.play(const SfxEvent(SfxKind.lineCast, gain: 0.7, pitch: 1.25));
  }

  /// La distancia a la criatura [p] si está en la mira y se le ve alguna
  /// parte. Se mira la línea hasta ella y no el rayo: apuntando un poco
  /// bajo, el rayo toca el pasto justo antes y el gancho se iba al suelo.
  double? _toPrey(
    HookPrey? p,
    vm.Vector3 eye,
    vm.Vector3 dir,
    double start,
    double reach,
  ) => p?.along(
    eye,
    dir,
    reach,
    seen: (c, r) {
      final to = c - eye;
      final far = to.length, end = far - r - 0.1;
      if (end <= start) return true;
      final line = to / far;
      return groundHit(eye, line, start, end) == null &&
          _solidHit(eye, line, start, end) == null;
    },
  );

  /// El ave domada es una montura más.
  HookPrey? _birdPrey() {
    final s = game.localState;
    if (s.status != BirdStatus.tame || s.mounted || s.mounting) return null;
    final k = s.bird.genome.size;
    return HookPrey(
      spheres: [(s.bird.body.position, 0.5 * k), (s.bird.saddle, 0.4 * k)],
      at: () => game.localState.bird.saddle,
      arrive: 0.9 + 0.4 * k,
      valid: () => game.onOwnFeet,
      mount: game.hookMountBird,
    );
  }

  double? _seaHit(vm.Vector3 eye, vm.Vector3 dir, double reach) {
    final sea = game.flightWorld.seaRadius;
    final b = eye.dot(dir), c = eye.length2 - sea * sea;
    if (c <= 0) return null;
    final disc = b * b - c;
    if (disc < 0 || b >= 0) return null;
    final t = -b - math.sqrt(disc);
    return t > 0 && t < reach ? t : null;
  }

  /// Árboles, piedras y obras: una esfera que crece un poco con la
  /// distancia (ayuda a acertarle a un tronco lejano).
  double? _solidHit(vm.Vector3 eye, vm.Vector3 dir, double from, double to) {
    final p = vm.Vector3.zero();
    var t = from;
    while (t < to) {
      final r = 0.06 + 0.005 * t;
      p
        ..setFrom(eye)
        ..addScaled(dir, t);
      if (game.flightWorld.obstaclePush(p, r) != null) return t;
      t += r * 1.3;
    }
    return null;
  }

  void _fly(double dt, bool on, HookLevel? level) {
    final from = handAt();
    final gone = _t * GrappleTuning.throwSpeed;
    final at = _at;
    if (at != null && (_valid?.call() ?? true)) {
      final to = at();
      final d = to.distanceTo(from);
      if (gone >= d) {
        _tip.setFrom(to);
        if (!on || level == null) return _comeBack();
        final me = game.localState.rider.position;
        game.hookOn(
          GrappleLine(at, to.distanceTo(me), reel: level.reel, arrive: _arrive),
        );
        _state = _Hook.held;
        _t = 0;
        GameSounds.combat(SfxKind.bowString, gain: 0.7, pitch: 1.2);
      } else {
        _tip
          ..setFrom(from)
          ..addScaled((to - from).normalized(), gone);
      }
      return;
    }
    _tip
      ..setFrom(from)
      ..addScaled(_dir, math.min(gone, _reach));
    if (gone >= _reach) _comeBack();
  }

  void _pull(bool on) {
    final at = _at;
    if (game.takeHookArrival()) {
      final mount = _mount, ok = _valid?.call() ?? true;
      _comeBack();
      if (mount != null && ok) {
        mount();
        GameSounds.combat(SfxKind.cloth, gain: 0.8);
      }
      return;
    }
    if (game.hookLine == null) return _comeBack(); // Espacio lo soltó
    if (!on || at == null || !(_valid?.call() ?? true)) {
      game.hookOff();
      GameSounds.combat(SfxKind.swish, gain: 0.5, pitch: 1.3);
      return _comeBack();
    }
    _tip.setFrom(at());
  }

  void _comeBack() {
    _state = _Hook.back;
    _t = 0;
  }

  // ── Cómo se ve ─────────────────────────────────────────────────────

  /// La mano [i] (0 derecha, 1 izquierda) de la vista que se está usando.
  vm.Vector3 handAt([int i = 1]) {
    final h = hands();
    if (h != null && h.showing) return h.fistAt(i);
    // En el cuerpo, 0 es la izquierda de la pantalla.
    return _bodyHand(game.traveler, i);
  }

  static const _gold = 0xffc861, _pale = 0xffe2a0, _sky = 0x8fd2ff;

  void _draw(double dt, FlightState rider) {
    final eye = game.cameraPosition;
    final pulling = _state == _Hook.flying || _state == _Hook.held;
    game.traveler.threadPull = pulling
        ? ((_tip - rider.position)..normalize())
        : holding?.call();

    final gliding = rider.gliding && game.onOwnFeet;
    if (gliding != _wasGliding) {
      _wasGliding = gliding;
      GameSounds.combat(
        SfxKind.cloth,
        gain: gliding ? 1 : 0.6,
        pitch: gliding ? 0.8 : 1.2,
      );
      _windAt = _clock + 0.3;
    }
    if (gliding && _clock >= _windAt) {
      _windAt = _clock + 1.7;
      GameSounds.play(const SfxEvent(SfxKind.glide, length: 2, gain: 0.6));
    }
    final want = gliding ? 1.0 : 0.0;
    // Se teje en ~0,35 s y se deshace un poco más rápido.
    final rate = gliding ? 2.9 : 4.5;
    _cloth += (want - _cloth).clamp(-rate * dt, rate * dt);

    _batch.begin();
    if (_state != _Hook.idle) _drawLine(eye);
    if (_cloth > 0.001) _drawCloth(eye, rider, _cloth, handAt);
    for (final (id, who) in friends?.call() ?? const <(int, RemoteAvatar)>[]) {
      final figure = who.figure;
      final on = figure != null && figure.$1.gliding;
      final was = _friendCloth[id] ?? 0;
      final open = (was + (on ? 2.9 : -4.5) * dt).clamp(0.0, 1.0);
      if (open <= 0 || figure == null) {
        _friendCloth.remove(id);
        continue;
      }
      _friendCloth[id] = open;
      final (state, body) = figure;
      _drawCloth(eye, state, open, (i) => _bodyHand(body, i));
    }
    _batch.end();
  }

  static vm.Vector3 _bodyHand(TravelerModel body, int i) =>
      body.elbows[1 - i].globalTransform.transformed3(vm.Vector3(0, -0.044, 0));

  final List<vm.Vector3> _pts = [
    for (var i = 0; i <= 22; i++) vm.Vector3.zero(),
  ];

  /// El hilo: onda que viaja mientras vuela y se tensa al prender.
  void _drawLine(vm.Vector3 eye) {
    final from = handAt();
    final to = _tip.clone();
    if (_state == _Hook.back) {
      final k = (_t / backTime).clamp(0.0, 1.0);
      to.setFrom(to + (from - to) * (k * k * (3 - 2 * k)));
    }
    final line = to - from;
    final d = line.length;
    if (d < 0.02) return;
    final dir = line / d;
    final up = from.normalized();
    final side = dir.cross(up);
    if (side.length2 < 1e-6) side.setValues(1, 0, 0);
    side.normalize();
    final lift = side.cross(dir);
    final wave = switch (_state) {
      _Hook.flying => 0.035 * math.min(d, 14),
      _Hook.held => 0.3 * math.exp(-9 * _t),
      _ => 0.12 * (1 - _t / backTime),
    };
    final n = _pts.length - 1;
    for (var i = 0; i <= n; i++) {
      final u = i / n;
      final a = wave * math.sin(math.pi * u) * u.clamp(0.15, 1.0);
      final phase = u * 13 - _clock * 34;
      _pts[i]
        ..setFrom(from)
        ..addScaled(dir, d * u)
        ..addScaled(side, a * math.sin(phase))
        ..addScaled(lift, a * 0.6 * math.cos(phase));
    }
    _strand(_pts, n, eye, 0.0042, 0.0012, _gold);
    // La punta, un nudo de luz.
    final knot = math.max(0.022, 0.0035 * _pts[n].distanceTo(eye));
    for (final axis in [dir, side, lift]) {
      final arm = axis * knot;
      _batch.stretch(_pts[n] - arm, _pts[n] + arm, knot * 0.45, _pale);
    }
  }

  /// Une [n] tramos; cada uno se monta un poco sobre el siguiente para que
  /// no se vean cuentas.
  void _strand(
    List<vm.Vector3> p,
    int n,
    vm.Vector3 eye,
    double thin,
    double perDistance,
    int rgb,
  ) {
    for (var i = 0; i < n; i++) {
      final a = p[i], b = p[i + 1];
      final over = (b - a) * 0.02;
      final w = math.max(thin, perDistance * a.distanceTo(eye));
      _batch.stretch(a - over, b + over, w, rgb);
    }
  }

  final WindCloth _weave = WindCloth();

  void _drawCloth(
    vm.Vector3 eye,
    FlightState rider,
    double open,
    vm.Vector3 Function(int i) handOf,
  ) {
    final up = rider.up;
    final fwd = rider.forward - up * rider.forward.dot(up);
    if (fwd.length2 < 1e-8) return;
    fwd.normalize();
    final c = math.cos(rider.bank), s = math.sin(rider.bank);
    final flat = up.cross(fwd);
    final right = flat * c - up * s;
    final top = up * c + flat * s;
    _weave.update(
      at: rider.position,
      right: right,
      up: top,
      forward: fwd,
      open: open,
      time: _clock,
      speed: rider.speed,
      climb: rider.climb,
    );
    const thin = 0.0008, per = 0.0014;
    for (final w in _weave.warp) {
      _strand(w, _weave.warpDrawn, eye, thin, per, _sky);
    }
    for (final w in _weave.weft) {
      _strand(w, w.length - 1, eye, thin, per, _pale);
    }
    // De cada mano a su orilla.
    for (var i = 0; i < 2; i++) {
      final hand = handOf(i);
      for (final edge in _weave.ties(i == 0 ? 1 : -1)) {
        _batch.stretch(hand, hand + (edge - hand) * open, thin, _gold);
      }
    }
  }

  void dispose() {
    if (identical(live, this)) live = null;
    game.scene.remove(_batch.node);
    game.traveler.threadPull = null;
    game.footGlide = null;
  }
}
