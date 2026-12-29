import 'dart:async';
import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart' as vm;

import '../../audio/domain/sfx_rules.dart';
import '../../audio/presentation/game_sounds.dart';
import '../../building/domain/build_state.dart';
import '../../building/presentation/building_controller.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../coop/domain/world_owner.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../energy/data/energy_store.dart';
import '../../energy/domain/energy_rules.dart';
import '../../energy/presentation/energy_controller.dart';
import '../../interaction/domain/interact_target.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../scenery/domain/scenery_obstacles.dart';
import '../../stations/domain/station_state.dart';
import '../../world/presentation/world_game.dart';
import '../domain/belt_rules.dart';
import '../domain/belt_state.dart';
import 'belts_view.dart';

/// Las cintas en el juego (`cintas.md`): tenderlas con la mano, moverlas y
/// dibujarlas con su carga.
class BeltsController {
  BeltsController({
    required this.game,
    required this.coop,
    required this.camp,
    required this.building,
    required this.energy,
    required this.handAt,
    required this.rockAt,
    EnergyStore? store,
  }) : _store = store ?? EnergyStore(name: 'cintas.json') {
    live = this;
    building.afterFrame.add(_frame);
    camp.offerSources.add(_offers);
    _blockedBefore = building.offerBlocked;
    building.offerBlocked = (p) =>
        (_holding && BeltRules.endOf(p.type) == BeltEnd.chest) ||
        (_holding && EnergyRules.roleOf(p.type) != null) ||
        (_blockedBefore?.call(p) ?? false);
    energy.belts = (
      has: (id) => _authority?.hasOutlet(id) ?? false,
      free: (id, item) => _authority?.outlet(id, item) != null,
      put: (id, item) {
        final b = _authority?.outlet(id, item);
        if (b != null) _run([_authority!.loadFrom(b, item)]);
      },
    );
    final tags = game.villageTags;
    game.villageTags = () => [...?tags?.call(), ..._tags()];
    final previous = coop.onGame;
    coop.onGame = (from, d) {
      if (!_onGame(from, d)) previous?.call(from, d);
    };
    _owner = WorldOwner(coop.gate, () {
      if (_dirty) _save();
    });
  }

  static BeltsController? live;

  final WorldGame game;
  final CoopController coop;
  final CampController camp;
  final BuildingController building;
  final EnergyController energy;
  final vm.Vector3 Function() handAt;

  /// ¿Hay tierra o roca en ese punto?
  final bool Function(vm.Vector3 p) rockAt;
  final EnergyStore _store;
  late final WorldOwner _owner;
  bool Function(PieceRecord p)? _blockedBefore;

  BeltState _state = BeltState();
  BeltAuthority? _authority;
  BuildState? _buildSeen;
  BeltsView? _view;
  int? _seed;
  Object? _sessionSeen;
  bool _gotWorld = false, _dirty = false;
  double _clock = 0, _saveAt = 0;

  BeltState get state => _state;
  BeltAuthority? get authority => _authority;
  BeltsView? get view => _view;
  BuildState get build => building.state;
  String get me => '${coop.session?.localId ?? 0}';
  bool get _decides => coop.session == null || coop.session!.isHost;
  bool get _holding => camp.heldStack?.id == BeltItems.cinta;

  /// Lo más caro de un cuadro desde que se puso en 0 y la suma (µs).
  int worstUs = 0, totalUs = 0, frames = 0;

  /// En qué se fue el cuadro más caro: cuenta, lugares, dibujo, guardar.
  List<int> worstOf = const [];
  int slow = 0;

  void _frame(double dt) {
    final seed = game.planetSeed;
    if (seed == null) return;
    if (seed != _seed) _load(seed);
    final sw = Stopwatch()..start();
    if (!identical(build, _buildSeen)) {
      _buildSeen = build;
      _authority = BeltAuthority(_state, build, host: me);
      _seen = null;
    }
    _clock += dt;
    _watchSession();
    if (_decides) {
      _run(_authority!.prune(_here));
      final changes = <Map<String, Object?>>[];
      _state.advance(
          dt,
          () => _authority!.step((c) {
                changes.add(c);
                _applyOne(c);
              }));
      _send(changes);
    } else {
      _state.advance(dt);
    }
    if (_state.belts.isNotEmpty && _clock - _saveAt > 20) _dirty = true;
    final a = sw.elapsedMicroseconds;
    _place();
    final b = sw.elapsedMicroseconds;
    _draw(dt);
    final c = sw.elapsedMicroseconds;
    if (_dirty && _clock - _saveAt > 20) {
      _saveAt = _clock;
      _save(later: true);
    }
    final us = sw.elapsedMicroseconds;
    if (us > worstUs) {
      worstUs = us;
      worstOf = [a, b - a, c - b, us - c];
    }
    if (us > 2000) slow++;
    totalUs += us;
    frames++;
  }

  bool _here(String who) =>
      who == me || coop.friends.any((f) => '${f.$1}' == who);

  // ── Dónde está cada tramo ──────────────────────────────────────────

  (int, int)? _seen;
  final Map<(int, int), BeltRun> _runs = {};

  /// Se rearman solo si cambió lo construido o las cintas; lo que viaja,
  /// cada cuadro.
  void _place() {
    final now = (build.layoutRev, _state.revision);
    final fresh = now != _seen;
    if (!fresh && !_state.belts.values.any(_moves)) return;
    _seen = now;
    _changed = true;
    if (fresh) {
      for (final k in _runs.keys.toList()) {
        if (_state.belts.containsKey(k)) continue;
        _runs.remove(k);
        _flow.remove(k);
        game.flightWorld.obstacles.remove(('cinta', k));
      }
    }
    for (final b in _state.belts.values) {
      final moves = _moves(b);
      if (!fresh && !moves) continue;
      final ends = BeltState.endsOf(build, b.from, b.to);
      if (ends == null) continue;
      final (p, q) = ends;
      final was = _runs[b.key];
      if (was != null &&
          was.p.distanceToSquared(p) < 1e-8 &&
          was.q.distanceToSquared(q) < 1e-8) {
        continue;
      }
      final up = build.bases[build.pieces[b.from]!.base]!.frame.up;
      final run = _runs[b.key] = BeltRun(p, q, up)
        ..legs = was != null && moves ? was.legs : _legsOf(p, q, up);
      if (moves) continue;
      // Un caño acostado a lo largo: hay que saltarla o rodearla.
      final out = <double>[];
      // Otro debajo: si no, se pasaba caminando entre las patas.
      for (final low in const [0.0, 0.22]) {
        Obstacle((p + q) * 0.5 - up * low, run.f, 0.13,
                halfLength: run.length / 2)
            .writeTo(out);
      }
      game.flightWorld.obstacles
          .put(('cinta', b.key), Float32List.fromList(out));
    }
  }

  bool _moves(Belt b) =>
      build.bases[build.pieces[b.from]?.base]?.carrier != null;

  List<(double, double)> _legsOf(vm.Vector3 p, vm.Vector3 q, vm.Vector3 up) {
    final len = p.distanceTo(q), n = math.max(1, (len / 2.6).round());
    final out = <(double, double)>[];
    for (var i = 0; i < n; i++) {
      final s = len * (i + 0.5) / n, at = p + (q - p) * (s / len);
      for (var drop = 0.1; drop < 4; drop += 0.1) {
        if (!rockAt(at - up * drop)) continue;
        out.add((s, drop + 0.12));
        break;
      }
    }
    return out;
  }

  /// El suelo que taparía un tramo entre [a] y [b].
  bool _buried(int a, int b) {
    final ends = BeltState.endsOf(build, a, b);
    if (ends == null) return false;
    final (p, q) = ends;
    final n = (p.distanceTo(q) / 0.35).ceil();
    for (var i = 1; i < n; i++) {
      if (rockAt(p + (q - p) * (i / n))) return true;
    }
    return false;
  }

  // ── La mano (§3) ───────────────────────────────────────────────────

  int? _from;
  int? get carrying => _from;

  Iterable<InteractOffer> _offers() sync* {
    if (!camp.freeOnFoot || building.active.value) return;
    final pos = game.localState.rider.position;
    if (_holding) {
      final base = build.baseAt(pos, extra: 6);
      if (base != null) {
        for (final p in build.piecesOf(base.id)) {
          if (BeltRules.endOf(p.type) == null &&
              EnergyRules.roleOf(p.type) == null) {
            continue;
          }
          final at = StationState.positionOf(build, p.id);
          if (at == null || at.distanceToSquared(pos) > 25) continue;
          final up = base.frame.up;
          yield InteractOffer(
            key: ('punta', p.id),
            point: at + up * math.min(0.3, p.def.height * 0.6),
            radius: math.max(0.18, p.def.radius),
            reach: BeltRules.tieReach,
            label: _tieLabel(p.id),
            name: p.def.name,
            act: () => tieAt(p.id),
          );
        }
      }
    }
    final held = camp.heldStack?.id;
    if (held == null || _from != null) return;
    final kind = Items.of(held).kind;
    if (!_holding && (kind == ItemKind.tool || kind == ItemKind.light)) return;
    for (final b in _state.belts.values) {
      final run = _runs[b.key];
      if (run == null) continue;
      final at = _aimedOn(run);
      if (at.distanceToSquared(pos) > 9) continue;
      final only = b.only == held;
      yield InteractOffer(
        key: ('cinta', b.from, b.to),
        point: at,
        radius: 0.1,
        reach: BeltRules.tieReach,
        label: _holding
            ? 'E  Recoger la cinta'
            : only
                ? 'E  Que lleve de todo'
                : 'E  Que lleve solo ${Items.of(held).name.toLowerCase()}',
        name: 'Cinta',
        act: () {
          _holding ? pick(b) : choose(b, held);
          return true;
        },
      );
    }
  }

  /// El punto de la banda más cercano a la vista, lejos de las puntas.
  vm.Vector3 _aimedOn(BeltRun run) {
    final eye = game.cameraPosition;
    final m = game.cameraNode.globalTransform;
    final dir = vm.Vector3(m[8], m[9], m[10])..normalize();
    final w = run.p - eye;
    final b = run.f.dot(dir), d = run.f.dot(w), e = dir.dot(w);
    final den = 1 - b * b;
    final pad = math.min(0.4, run.length / 3);
    final s = den < 1e-6 ? run.length / 2 : (b * e - d) / den;
    return run.at(s.clamp(pad, run.length - pad).toDouble());
  }

  String? _problem(int a, int b) =>
      _state.tieProblem(build, a, b) ??
      (_buried(a, b) ? 'El suelo la tapa: pon un rodillo' : null);

  int _costTo(int a, int b) {
    final ends = BeltState.endsOf(build, a, b);
    return ends == null
        ? 0
        : BeltRules.costOf(ends.$1.distanceTo(ends.$2));
  }

  String _tieLabel(int id) {
    final from = _from, type = build.pieces[id]!.type;
    final end = BeltRules.endOf(type);
    if (end == null) return BeltState.whyNot(type);
    if (from == null) {
      return _state.tiesOf(id) >= BeltRules.maxTies(end)
          ? 'No le caben más cintas'
          : 'E  Empezar la cinta aquí';
    }
    if (from == id) return 'E  Soltar la punta';
    if (_state.belts.containsKey((from, id))) return 'Ya hay una cinta';
    final why = _problem(from, id);
    if (why != null) return why;
    final n = _costTo(from, id);
    return camp.inventory.count(BeltItems.cinta) < n
        ? 'Te faltan cintas: pide $n'
        : 'E  Tender hasta aquí ($n ${n == 1 ? 'cinta' : 'cintas'})';
  }

  /// La E sobre la pieza [id] con la cinta en la mano.
  bool tieAt(int id) {
    final piece = build.pieces[id];
    final end = piece == null ? null : BeltRules.endOf(piece.type);
    if (end == null) return true;
    final from = _from;
    if (from == null) {
      if (_state.tiesOf(id) >= BeltRules.maxTies(end)) return true;
      _from = id;
      GameSounds.combat(SfxKind.cloth, gain: 0.5);
      return true;
    }
    if (from == id) {
      _from = null;
      return true;
    }
    if (_state.belts.containsKey((from, id))) return true;
    final why = _problem(from, id);
    if (why != null) {
      camp.say(why);
      return true;
    }
    final have = camp.inventory.count(BeltItems.cinta);
    if (have < _costTo(from, id)) {
      camp.say('Te faltan cintas');
      return true;
    }
    _request({'k': 'cin_tender', 'a': from, 'b': id, 'n': have});
    GameSounds.combat(SfxKind.cloth, gain: 0.8, pitch: 1.2);
    GameSounds.combat(SfxKind.thump, gain: 0.3, pitch: 1.3);
    // Del rodillo se sigue: así se tiende una línea entera.
    _from = end == BeltEnd.roller ? id : null;
    return true;
  }

  void pick(Belt b) {
    _request({'k': 'cin_recoger', 'a': b.from, 'b': b.to});
    GameSounds.combat(SfxKind.cloth, gain: 0.7, pitch: 0.8);
  }

  void choose(Belt b, String item) {
    _request({'k': 'cin_elegir', 'a': b.from, 'b': b.to, 'o': item});
    GameSounds.combat(SfxKind.pickup, gain: 0.6);
  }

  // ── Pedidos y cambios (§8) ─────────────────────────────────────────

  void _request(Map<String, Object?> req) {
    final r = {...req, 'j': me};
    final s = coop.session;
    if (s == null || s.isHost) {
      _run(_authority?.handle(r) ?? const []);
    } else {
      s.sendGame({'k': 'cinpedido', 'r': r});
    }
  }

  void _run(List<Map<String, Object?>> changes) {
    changes.forEach(_applyOne);
    _send(changes);
  }

  void _send(List<Map<String, Object?>> changes) {
    final s = coop.session;
    if (changes.isEmpty || s == null || !s.isHost) return;
    s.sendGame({'k': 'cincambios', 'c': changes});
  }

  /// Lo que salta de la banda al cofre: (tramo, cosa, cuándo).
  final List<((int, int), String, double)> _hops = [];
  static const _hopTime = 0.28;
  double _tickAt = 0;

  void _applyOne(Map<String, Object?> c) {
    final a = c['a'], z = c['b'];
    final key = a is num && z is num ? (a.toInt(), z.toInt()) : null;
    if (c['k'] == 'cin_llega' && key != null) {
      final item = _state.belts[key]?.items.firstOrNull;
      if (item != null) _landed(key, item);
    }
    if (key != null && (c['k'] == 'cin_llega' || c['k'] == 'cin_pasa')) {
      final r = (_rate[key] ??= [])..add(_clock);
      if (r.length > 16) r.removeAt(0);
    }
    final fx = _state.apply(c, build, me: me);
    if (fx.spent > 0) camp.spend({BeltItems.cinta: fx.spent});
    if (fx.gained.isNotEmpty) camp.receive(fx.gained);
    switch (c['k']) {
      case 'cin_llega':
        building.chestsChanged();
      case 'cin_sube':
        if (c['c'] != null) building.chestsChanged();
      case 'cin_pasa':
        break;
      default:
        _dirty = true;
    }
  }

  void _landed((int, int) key, String item) {
    final run = _runs[key];
    if (run == null) return;
    final far = run.q.distanceTo(game.cameraPosition);
    if (far < BeltsView.cargoRange) _hops.add((key, item, _clock));
    if (far < 9 && _clock > _tickAt) {
      _tickAt = _clock + 0.35;
      GameSounds.combat(SfxKind.thump, gain: 0.16 * (1 - far / 9), pitch: 1.7);
    }
  }

  void _watchSession() {
    final s = coop.session;
    if (identical(s, _sessionSeen)) return;
    _sessionSeen = s;
    _from = null;
    _gotWorld = false;
    if (s != null && !s.isHost) s.sendGame({'k': 'cinhola'});
  }

  bool _onGame(int from, Map<String, Object?> d) {
    final k = d['k'];
    if (k is! String || !k.startsWith('cin')) return false;
    final s = coop.session;
    if (s == null) return true;
    switch (k) {
      case 'cinpedido':
        final r = (d['r'] as Map?)?.cast<String, Object?>();
        if (s.isHost && r != null) {
          _run(_authority?.handle({...r, 'j': '$from'}) ?? const []);
        }
      case 'cincambios':
        if (s.isHost) return true;
        for (final c in (d['c'] as List?) ?? const []) {
          if (c is Map) _applyOne(c.cast<String, Object?>());
        }
      case 'cinhola':
        if (s.isHost) {
          s.sendGame({'k': 'cinmundo', 'para': '$from', 'w': _state.toJson()});
        }
      case 'cinmundo':
        if (s.isHost || d['para'] != '${s.localId}' || _gotWorld) return true;
        _gotWorld = true;
        _reset();
        _state.loadJson(
            (d['w'] as Map?)?.cast<String, Object?>() ?? const {});
    }
    return true;
  }

  // ── Lo que se ve (§7) ──────────────────────────────────────────────

  /// Qué tan rápido va la banda de cada tramo (0–1) y cuánto corrió.
  final Map<(int, int), (double, double)> _flow = {};

  static bool _behind(BeltRun run, vm.Vector3 cam, vm.Vector3 look) {
    final c = cam.dot(look) - 1.5;
    return run.p.dot(look) < c && run.q.dot(look) < c;
  }

  bool _changed = true;
  final vm.Vector3 _drawnFrom = vm.Vector3.zero();

  void _draw(double dt) {
    if (_state.belts.isEmpty && _from == null && _view == null) return;
    final view = _view ??= BeltsView(game.scene);
    final cam = game.cameraPosition;
    final m = game.cameraNode.globalTransform;
    final look = vm.Vector3(m[8], m[9], m[10])..normalize();
    // Lo quieto se rearma si cambió algo o si caminaste (el fundido).
    final fresh = _changed ||
        _drawnFrom.distanceToSquared(cam) > 1 ||
        _state.belts.values.any(_moves);
    if (fresh) {
      _changed = false;
      _drawnFrom.setFrom(cam);
    }
    view.begin(fresh: fresh);
    for (final b in _state.belts.values) {
      final run = _runs[b.key];
      if (run == null) continue;
      final (was, ran) = _flow[b.key] ?? (0.0, 0.0);
      final want = b.moving ? 1.0 : 0.0;
      final v = was + (want - was) * (1 - math.exp(-dt * 8));
      final phase = (ran + v * BeltRules.speed * dt) % BeltsView.slatGap;
      _flow[b.key] = (v, phase);
      if (fresh) view.frame(run, cam);
      // Lo que queda entero detrás de la vista no se arma.
      if (_behind(run, cam, look)) continue;
      view.slats(run, cam, phase);
      if (b.items.isEmpty || run.p.distanceTo(cam) > BeltsView.cargoRange + 14) {
        continue;
      }
      final at = b.places(_state.rest * BeltRules.speed);
      // El largo guardado y el dibujado son el mismo salvo redondeo.
      final k = run.length / b.length;
      for (var i = 0; i < at.length; i++) {
        view.ride(run, b.items[i], at[i] * k, cam);
      }
    }
    for (var i = _hops.length - 1; i >= 0; i--) {
      final (key, item, from) = _hops[i];
      final run = _runs[key], t = (_clock - from) / _hopTime;
      if (run == null || t >= 1) {
        _hops.removeAt(i);
        continue;
      }
      // Un salto corto hacia el centro del cofre, donde se pierde.
      view.thing(
          item,
          run.q + run.f * (0.22 * t) + run.up * (0.5 * t * (1.1 - t) + 0.012),
          run.up, run.f, 1 - t * t, cam);
    }
    _drawHeld(view, cam);
    view.end();
  }

  /// La punta que llevas: la banda te sigue hasta la mano.
  void _drawHeld(BeltsView view, vm.Vector3 cam) {
    final id = _from;
    if (id == null) return;
    final hand = handAt(), foot = StationState.positionOf(build, id);
    if (foot == null ||
        !_holding ||
        foot.distanceTo(hand) > BeltRules.dropSpan) {
      _from = null;
      if (foot != null && _holding) camp.say('La cinta no da más: se soltó');
      return;
    }
    final p = BeltState.anchor(build, id, hand)!;
    if (p.distanceTo(hand) < 0.1) return;
    view.frame(
        BeltRun(p, hand, build.bases[build.pieces[id]!.base]!.frame.up), cam,
        held: true);
  }

  // ── Lo que dice de cerca ───────────────────────────────────────────

  final Map<(int, int), List<double>> _rate = {};

  /// Cuántas deja por minuto el tramo [key], por las últimas que dejó.
  int _perMinute((int, int) key) {
    final r = _rate[key];
    if (r == null || r.length < 3 || r.last < _clock - 30) return 0;
    return ((r.length - 1) * 60 / math.max(0.5, r.last - r.first)).round();
  }

  String statusOf(Belt b) {
    final what = b.only == null
        ? ''
        : ' · solo ${Items.of(b.only!).name.toLowerCase()}';
    if (b.ready && !b.moving) {
      final chest = build.chests.containsKey(b.to);
      return 'Cinta$what · parada: ${chest ? 'el cofre está lleno' : 'nadie más adelante lo recibe'}';
    }
    if (b.items.isEmpty) {
      return 'Cinta$what · vacía: no hay qué llevar';
    }
    final n = _perMinute(b.key);
    return n == 0 ? 'Cinta$what · en marcha' : 'Cinta$what · deja $n por minuto';
  }

  String _rollerText(int id) {
    final i = _state.into(id).length, o = _state.outOf(id).length;
    if (i + o == 0) return 'Rodillo · tiende una cinta hasta él';
    if (o == 0) return 'Rodillo · le falta una salida';
    if (i == 0) return 'Rodillo · le falta una entrada';
    return i > 1 && o > 1
        ? 'Rodillo · junta $i y reparte en $o'
        : i > 1
            ? 'Rodillo · junta $i'
            : o > 1
                ? 'Rodillo · reparte en $o'
                : 'Rodillo · sigue de largo';
  }

  List<NameTag> _tags() {
    if (building.active.value) return const [];
    final pos = game.localState.rider.position;
    final eye = game.cameraPosition;
    final m = game.cameraNode.globalTransform;
    final look = vm.Vector3(m[8], m[9], m[10])..normalize();
    var best = 0.94;
    NameTag? tag;
    void consider(vm.Vector3 at, String Function() text) {
      if (at.distanceToSquared(pos) > 6.25) return;
      final to = at - eye;
      final k = to.length < 0.1 ? 1.0 : to.normalized().dot(look);
      if (k <= best) return;
      best = k;
      tag = (at: at + at.normalized() * 0.3, name: text(), far: 0);
    }

    for (final b in _state.belts.values) {
      final run = _runs[b.key];
      if (run != null) consider(_aimedOn(run), () => statusOf(b));
    }
    final base = build.baseAt(pos, extra: 3);
    if (base != null) {
      for (final p in build.piecesOf(base.id)) {
        if (BeltRules.endOf(p.type) != BeltEnd.roller) continue;
        final at = StationState.positionOf(build, p.id);
        if (at != null) {
          consider(at + base.frame.up * 0.25, () => _rollerText(p.id));
        }
      }
    }
    return [?tag];
  }

  // ── Guardado ───────────────────────────────────────────────────────

  /// Suelta lo del mundo anterior.
  void _reset() {
    for (final k in _runs.keys) {
      game.flightWorld.obstacles.remove(('cinta', k));
    }
    _runs.clear();
    _flow.clear();
    _rate.clear();
    _hops.clear();
    _from = null;
    _seen = null;
    _changed = true;
    _state = BeltState();
    _authority = BeltAuthority(_state, build, host: me);
  }

  void _load(int seed) {
    if (_seed != null && _dirty) _save();
    _reset();
    _seed = seed;
    _owner.loaded(seed);
    final d = _store.load(seed);
    if (d != null && _owner.mine && coop.session == null) _state.loadJson(d);
    _buildSeen = build;
    _dirty = false;
  }

  void _save({bool later = false}) {
    _dirty = false;
    final seed = _seed;
    if (seed == null || !_decides || !_owner.mine) return;
    if (later) {
      unawaited(_store.saveLater(seed, _state.toJson()));
    } else {
      _store.save(seed, _state.toJson());
    }
  }

  void dispose() {
    if (_state.belts.isNotEmpty || _dirty) _save();
    _owner.dispose();
    building.afterFrame.remove(_frame);
    building.offerBlocked = _blockedBefore;
    camp.offerSources.remove(_offers);
    energy.belts = null;
    for (final k in _runs.keys) {
      game.flightWorld.obstacles.remove(('cinta', k));
    }
    _view?.dispose();
    if (identical(live, this)) live = null;
  }
}
