import 'dart:async';
import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart' show Node;
import 'package:vector_math/vector_math.dart' as vm;

import '../../audio/domain/sfx_rules.dart';
import '../../audio/presentation/game_sounds.dart';
import '../../building/data/piece_meshes.dart';
import '../../building/data/piece_records.dart';
import '../../building/domain/build_state.dart';
import '../../building/domain/pieces.dart';
import '../../building/presentation/building_controller.dart';
import '../../camp/domain/local_lights.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../coop/domain/world_owner.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../dungeons/data/temple_site.dart';
import '../../guide/data/practice_site.dart';
import '../../interaction/domain/interact_target.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../loop/data/home_shrine.dart';
import '../../planet/domain/river_current.dart';
import '../../raft/domain/raft_rules.dart';
import '../../scenery/domain/scenery_keepout.dart';
import '../../scenery/domain/scenery_obstacles.dart';
import '../../stations/domain/station_state.dart';
import '../../stations/presentation/station_controller.dart';
import '../../villages/presentation/village_controller.dart';
import '../../weather/domain/wind_field.dart';
import '../../world/presentation/world_game.dart';
import '../data/energy_store.dart';
import '../domain/energy_items.dart';
import '../domain/energy_rules.dart';
import '../domain/energy_state.dart';
import '../domain/vein_field.dart';
import 'energy_view.dart';

/// Una pieza de la red, con lo que ya se sabe de su lugar.
class _Spot {
  _Spot(this.piece, this.base, this.role);

  final PieceRecord piece;
  final BuildBase base;
  final EnergyRole role;

  int get id => piece.id;
  bool get moves => base.carrier != null;

  /// El pie y el carrete donde se ata, en el mundo.
  final vm.Vector3 foot = vm.Vector3.zero(), tie = vm.Vector3.zero();

  /// Lo del lugar, medido una vez.
  double? above, current;
  bool coast = false, buried = false;
  double flowSign = 1;
  bool veinKnown = false;
  LivingVein? vein;

  /// Lo que da (fuentes), su giro y a qué velocidad va.
  double output = 0, spin = 0, rate = 0;

  /// Una estación apagada con algo para empezar, y cuándo se preguntó.
  bool wants = false;
  double wantsAt = -1;

  /// El cristal de forzar (§5.1): cuánto se ve y cuánto late (0–1).
  double gem = 0, glow = 0;
  bool get iron => piece.type == Pieces.posteHierro;

  /// La barrena: cuánto avanzó en su golpe (s) y cuándo suena.
  double stroke = 0;

  void place() {
    foot.setFrom(base.frame.toWorld(piece.x, piece.z, piece.h));
    tie
      ..setFrom(foot)
      ..addScaled(
          base.up, EnergyMounts.tie(piece.type) * piece.def.scale)
      ..addScaled(base.frame.direction(piece.yaw),
          EnergyMounts.tieSide(piece.type) * piece.def.scale);
  }
}

/// La energía en el juego (`energia_y_maquinas.md`): mide el viento y el
/// agua, mueve las máquinas, ata el hilo con la mano y pone las vetas.
class EnergyController {
  EnergyController({
    required this.game,
    required this.coop,
    required this.camp,
    required this.building,
    required this.stations,
    required this.villages,
    required this.handAt,
    EnergyStore? store,
  }) : _store = store ?? EnergyStore() {
    live = this;
    building.afterFrame.add(_frame);
    building.siteGuard = siteProblem;
    building.siteHint = siteHint;
    camp.lightHooks.add(_lights);
    building.offerBlocked = (p) =>
        EnergyRules.roleOf(p.type) == EnergyRole.station &&
        (_holding || (_forcing && _state.tiesOf(p.id) > 0));
    camp.offerSources.add(_offers);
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

  static EnergyController? live;

  /// Lo que dicen las obras grandes de sus corazones (`obras_grandes.md`).
  ({
    double Function(int id) gives,
    bool Function(int id) wants,
    String Function(int id) says,
  })? tower;

  bool get holdingThread => _holding;

  /// Las cintas de los taladros (`cintas.md` §6); las pone su controlador.
  ({
    bool Function(int id) has,
    bool Function(int id, String item) free,
    void Function(int id, String item) put,
  })? belts;

  final WorldGame game;
  final CoopController coop;
  final CampController camp;
  final BuildingController building;
  final StationController stations;
  final VillageController villages;
  final vm.Vector3 Function() handAt;
  final EnergyStore _store;
  late final WorldOwner _owner;

  EnergyState _state = EnergyState();
  EnergyAuthority? _authority;
  BuildState? _buildSeen;
  EnergyView? _view;
  int? _seed;
  Object? _sessionSeen;
  bool _gotWorld = false, _dirty = false;
  double _clock = 0, _saveAt = 0, _checkAt = 0, _scanAt = 0;

  EnergyState get state => _state;
  EnergyAuthority? get authority => _authority;
  BuildState get build => building.state;
  String get me => '${coop.session?.localId ?? 0}';
  bool get _decides => coop.session == null || coop.session!.isHost;

  /// Lo más caro de un cuadro desde que se puso en 0, y la suma (µs).
  int worstUs = 0, totalUs = 0, frames = 0, slow = 0;

  /// Lo peor de cada parte (µs), para las pruebas.
  final Map<String, int> worstOf = {};

  void _lap(String part, Stopwatch sw, int from) {
    final us = sw.elapsedMicroseconds - from;
    if (us > (worstOf[part] ?? 0)) worstOf[part] = us;
  }

  // ── El cuadro ──────────────────────────────────────────────────────

  void _frame(double dt) {
    final seed = game.planetSeed;
    if (seed == null) return;
    if (seed != _seed) _load(seed);
    final sw = Stopwatch()..start();
    if (!identical(build, _buildSeen)) {
      _buildSeen = build;
      _authority = EnergyAuthority(_state, build, host: me);
      _layout = -1;
      _authority!.belts = belts;
    }
    _clock += dt;
    _watchSession();
    var at = sw.elapsedMicroseconds;
    _scanVeins(dt);
    _lap('vetas', sw, at);
    at = sw.elapsedMicroseconds;
    _collect();
    if (_clock >= _checkAt) {
      _checkAt = _clock + EnergyRules.checkEvery;
      _measure();
      if (_decides) _run(_authority!.stoke());
    }
    _state.burn(dt);
    _lap('red', sw, at);
    at = sw.elapsedMicroseconds;
    if (_decides) {
      final a = _authority!..belts = belts;
      _run([
        ...a.prune(_here),
        ...a.drill(dt, _oreOf),
      ]);
    }
    _lap('taladros', sw, at);
    at = sw.elapsedMicroseconds;
    _draw(dt);
    _lap('dibujo', sw, at);
    if (_state.nets.any((n) => n.burn > 0 && n.supply > n.free)) _dirty = true;
    if (_dirty && _clock - _saveAt > 20) {
      _saveAt = _clock;
      final t0 = sw.elapsedMicroseconds;
      _save(later: true);
      _lap('guardar', sw, t0);
    }
    final us = sw.elapsedMicroseconds;
    worstUs = math.max(worstUs, us);
    totalUs += us;
    frames++;
    if (us > 1000) slow++;
  }

  bool _here(String who) =>
      who == me || coop.friends.any((f) => '${f.$1}' == who);

  // ── Las piezas de la red ───────────────────────────────────────────

  int _layout = -1;
  final Map<int, _Spot> _spots = {};

  /// La lista de piezas de la red se rehace solo si cambió lo construido.
  void _collect() {
    if (_layout != build.layoutRev) {
      _layout = build.layoutRev;
      final seen = <int>{};
      for (final b in build.bases.values) {
        for (final p in build.piecesOf(b.id)) {
          final role = EnergyRules.roleOf(p.type);
          if (role == null) continue;
          seen.add(p.id);
          final was = _spots[p.id];
          if (was != null && identical(was.piece, p) &&
              identical(was.base, b)) {
            continue;
          }
          _spots[p.id] = _Spot(p, b, role)..place();
        }
      }
      _spots.removeWhere((id, _) => !seen.contains(id));
      for (final s in _spots.values) {
        if (s.role == EnergyRole.mill) s.above = null;
      }
    }
    for (final s in _spots.values) {
      if (s.moves) s.place();
    }
  }

  void _measure() {
    for (final s in _spots.values) {
      if (EnergyRules.isSource(s.role)) s.output = _outputOf(s);
    }
    _state.measure(build,
        supplyOf: (id, role) => role == EnergyRole.tower
            ? tower?.gives(id) ?? 0
            : _spots[id]?.output ?? 0, working: _working);
    _order();
    for (final q in stations.state.queues.values) {
      q.power = _state.speedOf(q.id);
    }
  }

  bool _working(int id, EnergyRole role) {
    if (role == EnergyRole.tower) return tower?.wants(id) ?? false;
    if (role == EnergyRole.drill) {
      final ore = _oreOf(id);
      return ore != null && _authority!.canDrop(id, ore);
    }
    final q = stations.state.queues[id];
    if (q == null) return false;
    if (q.unit != null) return true;
    final s = _spots[id];
    if (s == null || q.orders.isEmpty) return false;
    // Parada pero con todo para empezar: también pide, o una caldera
    // apagada no se encendería nunca.
    if (_clock >= s.wantsAt) {
      s
        ..wantsAt = _clock + 1
        ..wants = q.orders
            .any((o) => StationState.planUnit(build, q, o) != null);
    }
    return s.wants;
  }

  String? _oreOf(int id) {
    final s = _spots[id];
    return s == null ? null : _veinOf(s)?.kind.item;
  }

  LivingVein? _veinOf(_Spot s) {
    if (!s.veinKnown && _veins != null) {
      s
        ..veinKnown = true
        ..vein = s.moves
            ? null
            : _veins!.touching(s.foot, EnergyRules.drillReach + 0.3);
    }
    return s.vein;
  }

  double _outputOf(_Spot s) {
    if (s.role == EnergyRole.wheel) {
      if (s.moves) return 0;
      s.current ??= _currentNear(s);
      return EnergyRules.wheelOutput(s.current!);
    }
    if (s.role == EnergyRole.boiler) return EnergyRules.boilerOutput;
    final close = _millsNear(s.foot, s.id);
    if (s.moves) {
      return EnergyRules.movingMill(
          raft: RaftRules.isRaft(s.base.carrier), neighbours: close);
    }
    if (s.above == null) {
      final (above, coast, buried) = _reliefAt(s.foot);
      s
        ..above = above
        ..coast = coast
        ..buried = buried;
    }
    return s.buried
        ? 0
        : EnergyRules.millOutput(s.above!, coast: s.coast, neighbours: close);
  }

  int _millsNear(vm.Vector3 p, int not) {
    var n = 0;
    for (final o in _spots.values) {
      if (o.role == EnergyRole.mill &&
          o.id != not &&
          o.foot.distanceToSquared(p) <
              EnergyRules.millGap * EnergyRules.millGap) {
        n++;
      }
    }
    return n;
  }

  /// Cuánto sobresale [p] de su alrededor (u), si da a la costa y si está
  /// bajo tierra.
  (double, bool, bool) _reliefAt(vm.Vector3 p) {
    final d = p.normalized();
    final w = game.flightWorld.sampler;
    final sea = w.config.radius;
    final e1 = d.cross(d.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0))
      ..normalize();
    final e2 = d.cross(e1);
    var sum = 0.0, wet = 0;
    for (var k = 0; k < 8; k++) {
      final a = k * math.pi / 4;
      final q = (p + (e1 * math.cos(a) + e2 * math.sin(a)) * 60).normalized();
      final h = w.surfaceRadius(q.x, q.y, q.z);
      if (h <= sea + 0.05) wet++;
      sum += math.max(sea, h);
    }
    final top = math.max(sea, w.surfaceRadius(d.x, d.y, d.z));
    return (p.length - sum / 8, wet >= 3, top - p.length > 1.5);
  }

  // Lo último que se midió para el martillo (se pregunta cada cuadro).
  (int, int, int, String)? _siteKey;
  String? _siteWhy;
  double _siteOut = 0;

  /// Mide el sitio [at] para [def] si cambió desde la última vez.
  void _measureSite(PieceDef def, vm.Vector3 at) {
    final key = ((at.x * 2).round(), (at.y * 2).round(), (at.z * 2).round(),
        '${def.id}:$_layout');
    if (key == _siteKey) return;
    _siteKey = key;
    _siteWhy = null;
    _siteOut = 0;
    switch (EnergyRules.roleOf(def.id)) {
      case EnergyRole.boiler:
        _siteOut = EnergyRules.boilerOutput;
      case EnergyRole.wheel:
        _siteOut = EnergyRules.wheelOutput(_flowAt(at).length);
        if (_siteOut <= 0) _siteWhy = 'Aquí no corre el agua: va en un río';
      case EnergyRole.mill:
        final carrier = build.baseAt(at)?.carrier;
        final close = _millsNear(at, -1);
        if (carrier != null) {
          _siteOut = EnergyRules.movingMill(
              raft: RaftRules.isRaft(carrier), neighbours: close);
          return;
        }
        final (above, coast, buried) = _reliefAt(at);
        if (buried) {
          _siteWhy = 'Bajo tierra no hay viento: usa una caldera';
          return;
        }
        _siteOut =
            EnergyRules.millOutput(above, coast: coast, neighbours: close);
      default:
        break;
    }
  }

  /// Lo que daría o usaría [def] en [at], para el aviso del martillo.
  String? siteHint(PieceDef def, vm.Vector3 at) {
    final role = EnergyRules.roleOf(def.id);
    if (role == null) return null;
    if (role == EnergyRole.post) {
      final far = EnergyRules.spanOf(def.id, def.id).round();
      return 'Hasta ${EnergyRules.maxTies(def.id)} hilos de $far u';
    }
    if (!EnergyRules.isSource(role)) {
      return 'Usa ${_pulses(EnergyRules.demandOf(role))}';
    }
    _measureSite(def, at);
    return _siteWhy != null ? null : 'Aquí genera ${_pulses(_siteOut)}';
  }

  RiverCurrent? _river;

  /// La mejor corriente a 2,5 u de la rueda; 0 si no toca el agua.
  double _currentNear(_Spot s) {
    final v = _flowAt(s.foot);
    final side = s.base.frame.direction(s.piece.yaw);
    s.flowSign = v.dot(side) >= 0 ? -1 : 1;
    return v.length;
  }

  vm.Vector3 _flowAt(vm.Vector3 p) {
    final sampler = game.flightWorld.sampler;
    final off = p.length - sampler.config.radius;
    if (off.abs() > 1.2) return vm.Vector3.zero();
    final river = _river ??= RiverCurrent(sampler);
    final d = p.normalized();
    final e1 = d.cross(d.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0))
      ..normalize();
    final e2 = d.cross(e1);
    var best = river.at(p);
    for (var k = 0; k < 8; k++) {
      final a = k * math.pi / 4;
      final v = river.at(p + (e1 * math.cos(a) + e2 * math.sin(a)) * 2.5);
      if (v.length2 > best.length2) best = v;
    }
    return best;
  }

  /// Por qué [def] no puede ir en [at], o null (lo pregunta el martillo).
  String? siteProblem(PieceDef def, vm.Vector3 at) {
    if (EnergyRules.isSource(EnergyRules.roleOf(def.id))) {
      _measureSite(def, at);
      return _siteWhy;
    }
    if (def.id != Pieces.taladro) return null;
    final v = _veins?.touching(at, EnergyRules.drillReach);
    if (v == null) return 'Aquí no hay veta viva';
    var here = 0, inBase = 0;
    final base = build.baseAt(at)?.id;
    for (final s in _spots.values) {
      if (s.role != EnergyRole.drill) continue;
      if (s.piece.base == base) inBase++;
      if (_veinOf(s)?.id == v.id) here++;
    }
    if (here >= EnergyRules.drillsPerVein) return 'A esta veta no le caben más';
    if (inBase >= EnergyRules.drillsPerBase) return 'Esta obra ya tiene muchos';
    return null;
  }

  // ── Hacia dónde corre cada hilo ────────────────────────────────────

  /// A cuántos hilos está cada pieza de su fuente más cercana.
  final Map<int, int> _steps = {};
  int _orderedRev = -1;
  int _orderedLayout = -1;

  void _order() {
    if (_orderedRev == _state.revision && _orderedLayout == _layout) return;
    _orderedRev = _state.revision;
    _orderedLayout = _layout;
    _steps.clear();
    final next = <int, List<int>>{};
    for (final l in _state.links.values) {
      (next[l.a] ??= []).add(l.b);
      (next[l.b] ??= []).add(l.a);
    }
    final queue = [
      for (final id in next.keys)
        if (EnergyRules.isSource(_spots[id]?.role) ||
            (_spots[id]?.role == EnergyRole.tower &&
                (tower?.gives(id) ?? 0) > 0))
          id,
    ];
    for (final id in queue) {
      _steps[id] = 0;
    }
    for (var i = 0; i < queue.length; i++) {
      for (final o in next[queue[i]]!) {
        if (_steps.containsKey(o)) continue;
        _steps[o] = _steps[queue[i]]! + 1;
        queue.add(o);
      }
    }
  }

  // ── Atar con la mano ───────────────────────────────────────────────

  /// La pieza donde está atada la punta que llevas.
  int? _from;

  /// La punta que llevas (para las pruebas).
  int? get carrying => _from;

  bool get _holding => camp.heldStack?.id == EnergyItems.hilo;
  bool get _forcing => camp.heldStack?.id == EnergyRules.forceItem;

  Iterable<InteractOffer> _offers() sync* {
    if (!camp.freeOnFoot) return;
    if (!_holding) {
      yield* _forcing ? _forceOffers() : _fuelOffers();
      return;
    }
    final pos = game.localState.rider.position;
    for (final s in _spots.values) {
      if (s.foot.distanceToSquared(pos) > 36) continue;
      yield InteractOffer(
        key: ('hilo', s.id),
        // El punto de la pieza más cercano a la vista: no hay que mirar
        // justo el carrete.
        point: _nearestOn(s),
        radius: math.max(0.18, s.piece.def.radius),
        reach: EnergyRules.tieReach,
        label: _tieLabel(s.id),
        name: s.piece.def.name,
        act: () => tieAt(s.id),
      );
    }
  }

  /// Con un cristal en la mano: forzar una máquina (§5.1).
  Iterable<InteractOffer> _forceOffers() sync* {
    final pos = game.localState.rider.position;
    for (final s in _spots.values) {
      if (!EnergyRules.canForce(s.role) ||
          s.foot.distanceToSquared(pos) > 36) {
        continue;
      }
      final tied = _state.tiesOf(s.id) > 0, on = _state.forced.containsKey(s.id);
      // Una estación sin hilo se abre como siempre.
      if (!tied && !on && s.role == EnergyRole.station) continue;
      final use = EnergyRules.demandOf(s.role) * EnergyRules.forcedDemand;
      yield InteractOffer(
        key: ('forzar', s.id),
        point: _nearestOn(s),
        radius: math.max(0.18, s.piece.def.radius),
        reach: EnergyRules.tieReach,
        label: on
            ? 'E  Sacar el cristal'
            : tied
                ? 'E  ${_forceLabel(s, use)}'
                : 'Para forzarla, átale un hilo',
        name: s.piece.def.name,
        act: () => force(s.id),
      );
    }
  }

  /// Sin energía de sobra forzar frena a toda la red: se avisa antes.
  String _forceLabel(_Spot s, double use) {
    final gap = _state.missingIfForced(s.id, s.role,
        working: _working(s.id, s.role));
    return gap > 0
        ? 'Forzar: usa ${_pulses(use)} y a tu red le faltarían ${_n(gap)}'
        : 'Forzar: doble de rápido, usa ${_pulses(use)}';
  }

  /// Ata [a] con [b] sin hilo ni mano (solo las tomas de prueba).
  void debugLink(int a, int b) =>
      _request({'k': 'ene_hilo', 'a': a, 'b': b, 'n': 99});

  /// Engasta o saca el cristal de la máquina [id].
  bool force(int id) {
    final on = _state.forced.containsKey(id);
    if (!on && _state.tiesOf(id) == 0) return true;
    _request({
      'k': 'ene_forzar',
      'i': id,
      'n': camp.inventory.count(EnergyRules.forceItem),
    });
    GameSounds.combat(SfxKind.clang, gain: 0.45, pitch: on ? 0.8 : 1.6);
    if (!on) GameSounds.combat(SfxKind.spellZap, gain: 0.35, pitch: 1.3);
    return true;
  }

  /// Con algo que arde en la mano: echarlo a la caldera.
  Iterable<InteractOffer> _fuelOffers() sync* {
    final item = camp.heldStack?.id;
    if (item == null || !EnergyRules.fuel.containsKey(item)) return;
    final pos = game.localState.rider.position;
    for (final s in _spots.values) {
      if (s.role != EnergyRole.boiler ||
          s.foot.distanceToSquared(pos) > 36) {
        continue;
      }
      final n = EnergyAuthority.loadable(
          _state.fires[s.id] ?? 0, item, camp.inventory.count(item));
      final name = Items.of(item).name.toLowerCase();
      yield InteractOffer(
        key: ('caldera', s.id),
        point: _nearestOn(s),
        radius: math.max(0.18, s.piece.def.radius),
        reach: EnergyRules.tieReach,
        label: n > 0 ? 'E  Echar $n de $name' : 'Está llena de $name',
        name: s.piece.def.name,
        act: () => feed(s.id),
      );
    }
  }

  /// Echa a la caldera [id] lo que llevas en la mano.
  bool feed(int id) {
    final item = camp.heldStack?.id;
    if (item == null) return false;
    final have = camp.inventory.count(item);
    if (EnergyAuthority.loadable(_state.fires[id] ?? 0, item, have) <= 0) {
      return true;
    }
    _request({'k': 'ene_echa', 'i': id, 'o': item, 'n': have});
    GameSounds.combat(SfxKind.thump, gain: 0.5, pitch: 0.9);
    return true;
  }

  vm.Vector3 _nearestOn(_Spot s) {
    final eye = game.cameraPosition;
    final m = game.cameraNode.globalTransform;
    final dir = vm.Vector3(m[8], m[9], m[10])..normalize();
    final axis = s.tie - s.foot;
    final len = axis.length;
    if (len < 1e-6) return s.tie;
    axis.scale(1 / len);
    // El punto del eje más cercano al rayo de la vista.
    final w = s.foot - eye;
    final b = axis.dot(dir), d = axis.dot(w), e = dir.dot(w);
    final den = 1 - b * b;
    final t = den < 1e-6 ? len : ((b * e - d) / den).clamp(0.0, len);
    return s.foot + axis * t.toDouble();
  }

  String _tieLabel(int id) {
    final from = _from;
    if (from == null) return 'E  Atar el hilo aquí  ·  ${_tiesText(id)}';
    if (from == id) return 'E  Soltar la punta';
    if (_state.linked(from, id)) return 'E  Desatar';
    final why = _state.tieProblem(build, from, id);
    if (why != null) return why;
    final n = _costTo(from, id);
    final left = _tiesText(id);
    return camp.inventory.count(EnergyItems.hilo) < n
        ? 'Te faltan hilos: pide $n'
        : 'E  Atar ($n ${n == 1 ? 'hilo' : 'hilos'})  ·  $left';
  }

  int _costTo(int a, int b) =>
      EnergyRules.costOf(EnergyState.spanOf(build, a, b) ?? 0);

  /// La E sobre la pieza [id] con el hilo en la mano.
  bool tieAt(int id) {
    final from = _from;
    if (from == null) {
      _from = id;
      GameSounds.combat(SfxKind.bowString, gain: 0.45, pitch: 0.9);
      return true;
    }
    if (from == id) {
      _from = null;
      return true;
    }
    final cut = _state.linked(from, id);
    if (!cut) {
      final why = _state.tieProblem(build, from, id);
      if (why != null) {
        camp.say(why);
        return true;
      }
      if (camp.inventory.count(EnergyItems.hilo) < _costTo(from, id)) {
        camp.say('Te faltan hilos');
        return true;
      }
    }
    _request({
      'k': 'ene_hilo',
      'a': from,
      'b': id,
      'n': camp.inventory.count(EnergyItems.hilo),
    });
    GameSounds.combat(SfxKind.bowString, gain: 0.7, pitch: cut ? 0.7 : 1.3);
    // Sigue de aquí: así se cuelga una línea entera de poste en poste. En
    // una máquina o al desatar, la punta queda libre.
    _from = !cut && _spots[id]?.role == EnergyRole.post ? id : null;
    return true;
  }

  // ── Pedidos y cambios (§9) ─────────────────────────────────────────

  void _request(Map<String, Object?> req) {
    final r = {...req, 'j': me};
    final s = coop.session;
    if (s == null || s.isHost) {
      _run(_authority?.handle(r) ?? const []);
    } else {
      s.sendGame({'k': 'enepedido', 'r': r});
    }
  }

  void _run(List<Map<String, Object?>> changes) {
    if (changes.isEmpty) return;
    _apply(changes);
    final s = coop.session;
    if (s != null && s.isHost) s.sendGame({'k': 'enecambios', 'c': changes});
  }

  void _apply(List<Map<String, Object?>> changes) {
    for (final c in changes) {
      final fx = _state.apply(c, build, me: me);
      if (fx.spent > 0) camp.spend({EnergyItems.hilo: fx.spent});
      if (fx.gained > 0) camp.receive({EnergyItems.hilo: fx.gained});
      if (fx.crystals < 0) camp.spend({EnergyRules.forceItem: 1});
      if (fx.crystals > 0) camp.receive({EnergyRules.forceItem: 1});
      if (c['k'] == 'ene_quema') {
        if (c['c'] != null) {
          building.chestsChanged();
        } else if (c['j'] == me) {
          camp.spend({c['o'] as String: (c['n'] as num).toInt()});
        }
      }
      if (c['k'] == 'ene_saca') {
        building.chestsChanged();
      } else {
        _dirty = true;
        _checkAt = 0;
      }
    }
  }

  void _watchSession() {
    final s = coop.session;
    if (identical(s, _sessionSeen)) return;
    _sessionSeen = s;
    _from = null;
    _gotWorld = false;
    if (s != null && !s.isHost) s.sendGame({'k': 'enehola'});
  }

  bool _onGame(int from, Map<String, Object?> d) {
    final k = d['k'];
    if (k is! String || !k.startsWith('ene')) return false;
    final s = coop.session;
    if (s == null) return true;
    switch (k) {
      case 'enepedido':
        final r = (d['r'] as Map?)?.cast<String, Object?>();
        if (s.isHost && r != null) {
          _run(_authority?.handle({...r, 'j': '$from'}) ?? const []);
        }
      case 'enecambios':
        if (s.isHost) return true;
        _apply([
          for (final c in (d['c'] as List?) ?? const [])
            if (c is Map) c.cast<String, Object?>(),
        ]);
      case 'enehola':
        if (s.isHost) {
          s.sendGame(
              {'k': 'enemundo', 'para': '$from', 'w': _state.toJson()});
        }
      case 'enemundo':
        if (s.isHost || d['para'] != '${s.localId}' || _gotWorld) return true;
        _gotWorld = true;
        final w = (d['w'] as Map?)?.cast<String, Object?>();
        _state = EnergyState();
        if (w != null) _state.loadJson(w);
        _authority = EnergyAuthority(_state, build, host: me);
        _orderedRev = -1;
    }
    return true;
  }

  // ── Lo que se ve ───────────────────────────────────────────────────

  static const threadRange = 140.0;

  /// La fuerza suavizada de cada red (por hilo) y lo que corrieron sus
  /// cuentas.
  final Map<(int, int), double> _flow = {};
  double _phase = 0;
  final Stopwatch _dw = Stopwatch();

  void _draw(double dt) {
    if (_spots.isEmpty && _view == null && building.ghost == null) return;
    final view = _view ??= EnergyView(game.scene);
    final cam = game.cameraPosition;
    view.begin();
    _dw
      ..reset()
      ..start();
    _phase += dt * 3.2;
    if (_phase > 1e4) _phase = 0;
    for (final s in _spots.values) {
      _drawSpot(view, s, cam, dt);
    }
    _drawGhost(view, dt);
    _lap('d.piezas', _dw..stop(), 0);
    _dw
      ..reset()
      ..start();
    for (final l in _state.links.values) {
      final a = _spots[l.a], b = _spots[l.b];
      if (a == null || b == null) continue;
      final n = _state.netOf(l.a);
      // Corre algo solo si hay quien lo use.
      final use = n == null || n.supply <= 0
          ? 0.0
          : n.missing > 0
              ? 0.35 * n.force // falta: el hilo se apaga un poco
              : (n.demand / n.supply).clamp(0.4, 1.0);
      final was = _flow[l.key] ?? 0;
      final flow = _flow[l.key] =
          was + (use - was) * (1 - math.exp(-dt * 3));
      final far = math.min(
          a.tie.distanceToSquared(cam), b.tie.distanceToSquared(cam));
      if (far > threadRange * threadRange) continue;
      final back = (_steps[l.b] ?? 0) < (_steps[l.a] ?? 0);
      final p = back ? b : a, q = back ? a : b;
      final wind = game.weather?.windGustAt(p.tie, game.worldTime) ?? 0;
      view.thread(p.tie, q.tie, p.base.up, cam, flow, _phase,
          sway: (0.02 + 0.12 * wind) *
              math.sin(_clock * 1.7 + (l.a % 17)),
          tight: a.iron || b.iron);
    }
    _flow.removeWhere((k, _) => !_state.links.containsKey(k));
    _drawHeld(view, cam);
    _lap('d.hilos', _dw, 0);
    _dw.reset();
    view.end(dt, cam);
    _lap('d.fin', _dw, 0);
  }

  /// La punta que llevas: del último nudo a tu mano.
  void _drawHeld(EnergyView view, vm.Vector3 cam) {
    final id = _from;
    if (id == null) return;
    final s = _spots[id];
    final hand = handAt();
    if (s == null ||
        !_holding ||
        s.tie.distanceTo(hand) > EnergyRules.dropSpan) {
      _from = null;
      if (s != null && _holding) camp.say('El hilo no da más: se soltó');
      return;
    }
    view.thread(s.tie, hand, s.base.up, cam, 0.0001, 0, tight: s.iron);
  }

  /// El cristal que late sobre una máquina forzada.
  void _drawGem(EnergyView view, _Spot s, vm.Vector3 cam, double dt) {
    final on = _state.forced.containsKey(s.id);
    s.gem = (s.gem + (on ? dt : -dt) * 3).clamp(0.0, 1.0);
    final far = s.foot.distanceTo(cam);
    if (s.gem <= 0 || far > 90) return;
    final works = _working(s.id, s.role) ? _state.forceOf(s.id) : 0.0;
    s.glow += (works - s.glow) * (1 - math.exp(-dt * 3));
    final up = s.base.up;
    final at = s.tie + up * 0.3;
    view.gem(at, s.base.frame.direction(s.piece.yaw), up, _clock, s.glow,
        s.gem * s.gem * (3 - 2 * s.gem) * ((90 - far) / 15).clamp(0.0, 1.0));
    if (far < 25 && _rng.nextDouble() < dt * 5 * s.glow) {
      view.particles.chips(at - up * 0.12, up, up,
          color: vm.Vector3(0.6, 0.95, 1), count: 2, speed: 0.6, size: 0.7);
    }
  }

  void _drawSpot(EnergyView view, _Spot s, vm.Vector3 cam, double dt) {
    if (EnergyRules.canForce(s.role)) _drawGem(view, s, cam, dt);
    if (s.role == EnergyRole.post ||
        s.role == EnergyRole.station ||
        s.role == EnergyRole.tower) {
      return;
    }
    if (s.role == EnergyRole.boiler) return _drawBoiler(view, s, cam, dt);
    final far = s.foot.distanceTo(cam);
    if (far > PieceRecords.fadeOutEnd) return;
    // Se achica en el mismo tramo en que la pieza se desvanece.
    final show = ((PieceRecords.fadeOutEnd - far) /
            (PieceRecords.fadeOutEnd - PieceRecords.fadeOutStart))
        .clamp(0.0, 1.0);
    final k = s.piece.def.scale * show * show * (3 - 2 * show);
    final up = s.base.up;
    vm.Vector3 above(double model) =>
        s.foot + up * (model * s.piece.def.scale);
    switch (s.role) {
      case EnergyRole.mill:
        // De cara al viento, que sopla siempre del mismo lado.
        final f = _windward(up, s.base.frame.north);
        final r = up.cross(f);
        final gust =
            game.weather?.windGustAt(s.foot, game.worldTime) ?? 0;
        final want = 0.35 +
            2.4 * (s.output / EnergyRules.millMax) +
            0.5 * gust;
        s.rate += (want - s.rate) * (1 - math.exp(-dt * 0.8));
        s.spin = (s.spin + s.rate * dt) % (2 * math.pi);
        final hub = above(EnergyMounts.millAxle);
        view.part(EnergyPart.cap, hub, r, up, f, 0, k);
        view.part(
            EnergyPart.sails,
            hub + f * (EnergyMounts.millNose * s.piece.def.scale),
            r, up, f, s.spin, k);
      case EnergyRole.wheel:
        final x = s.base.frame.direction(s.piece.yaw);
        final z = x.cross(up)..normalize();
        final want = 1.5 * (s.current ?? 0) / 0.9 * s.flowSign;
        s.rate += (want - s.rate) * (1 - math.exp(-dt * 1.2));
        s.spin = (s.spin + s.rate * dt) % (2 * math.pi);
        view.part(EnergyPart.wheel, above(EnergyMounts.wheelAxle), x, up, z,
            s.spin, k);
        if (far < 40 && (s.current ?? 0) > 0.1) _splash(view, s, x, up, dt);
      case EnergyRole.drill:
        _drawDrill(view, s, above(EnergyMounts.drillHead), up, k, far, dt);
      default:
        break;
    }
  }

  final math.Random _rng = math.Random(11);

  /// Qué tan viva está la llama de la caldera (0–1): brasa si nadie pide.
  double _flameOf(int id) {
    if ((_state.fires[id] ?? 0) <= 0) return 0;
    final n = _state.netOf(id);
    return n == null ? 0.3 : 0.3 + 0.7 * n.burn;
  }

  vm.Vector3 _fireAt(_Spot s, double y, double z, [double x = 0]) {
    final ax = s.base.frame.direction(s.piece.yaw), up = s.base.up;
    final k = s.piece.def.scale;
    return s.foot + ax * (x * k) + up * (y * k) + ax.cross(up) * (z * k);
  }

  void _drawBoiler(EnergyView view, _Spot s, vm.Vector3 cam, double dt) {
    final far = s.foot.distanceTo(cam);
    s.rate += (_flameOf(s.id) - s.rate) * (1 - math.exp(-dt * 3));
    if (far > 90 || s.rate < 0.02) return;
    final up = s.base.up, k = s.piece.def.scale;
    view.fire(_fireAt(s, EnergyMounts.fireY - 0.04, 0.08),
        s.base.frame.direction(s.piece.yaw), up, _clock, s.rate, k);
    if (far < 60 && _rng.nextDouble() < dt * (0.6 + 2.6 * s.rate)) {
      view.particles.smoke(
          _fireAt(s, EnergyMounts.smokeY, -0.24, EnergyMounts.smokeX), up);
    }
  }

  void _lights(LocalLightPicker lights) {
    final cam = game.cameraPosition;
    for (final s in _spots.values) {
      if (s.role != EnergyRole.boiler || s.rate < 0.05) continue;
      if (s.foot.distanceToSquared(cam) > 3600) continue;
      lights.ask(('caldera', s.id))
        ..position.setFrom(_fireAt(s, EnergyMounts.fireY, 0.5))
        ..range = 5
        ..color.setValues(1, 0.55, 0.22)
        ..intensity = 5 * s.rate * (0.93 + 0.07 * math.sin(_clock * 9));
    }
  }

  double _ghostSpin = 0;

  /// Las aspas y la rueda del fantasma, girando a lo que darían ahí.
  void _drawGhost(EnergyView view, double dt) {
    final g = building.ghost;
    if (g == null) return;
    final role = EnergyRules.roleOf(g.def.id);
    if (role != EnergyRole.mill && role != EnergyRole.wheel) return;
    _measureSite(g.def, g.at);
    final up = g.frame.up, k = g.def.scale;
    final rate = _siteOut <= 0
        ? 0.0
        : role == EnergyRole.mill
            ? 0.35 + 2.4 * _siteOut / EnergyRules.millMax
            : 1.5 * _siteOut / EnergyRules.wheelMax;
    _ghostSpin = (_ghostSpin + rate * dt) % (2 * math.pi);
    if (role == EnergyRole.mill) {
      final f = _windward(up, g.frame.north);
      final r = up.cross(f), hub = g.at + up * (EnergyMounts.millAxle * k);
      view.part(EnergyPart.cap, hub, r, up, f, 0, k);
      view.part(EnergyPart.sails, hub + f * (EnergyMounts.millNose * k), r, up,
          f, _ghostSpin, k);
    } else {
      final x = g.frame.direction(g.yaw);
      view.part(EnergyPart.wheel, g.at + up * (EnergyMounts.wheelAxle * k), x,
          up, x.cross(up)..normalize(), _ghostSpin, k);
    }
  }

  static vm.Vector3 _windward(vm.Vector3 up, vm.Vector3 north) {
    final f = -(WindField.direction - up * WindField.direction.dot(up));
    if (f.length2 < 1e-6) return north.clone();
    return f..normalize();
  }

  void _splash(
      EnergyView view, _Spot s, vm.Vector3 x, vm.Vector3 up, double dt) {
    if (_rng.nextDouble() > dt * 5 * s.current!) return;
    view.particles.chips(
        s.foot + x * (0.75 * s.flowSign) + up * 0.1, x * s.flowSign, up,
        color: vm.Vector3(0.8, 0.9, 0.95), count: 3, speed: 0.5, size: 1.1);
  }

  /// Segundos de un golpe de barrena a toda fuerza.
  static const strokeTime = 1.5;

  void _drawDrill(EnergyView view, _Spot s, vm.Vector3 head, vm.Vector3 up,
      double k, double far, double dt) {
    final v = _veinOf(s);
    final works =
        _state.forceOf(s.id) > 0 && v != null && _working(s.id, s.role);
    final want = works ? _state.speedOf(s.id) : 0.0;
    s.rate += (want - s.rate) * (1 - math.exp(-dt * 2.5));
    s.spin = (s.spin + 14 * s.rate * dt) % (2 * math.pi);
    // Hacia la roca; sin veta, hacia su frente.
    final aim = v == null
        ? s.base.frame.direction(s.piece.yaw + math.pi / 2)
        : (v.position + v.position.normalized() * (v.size * 0.16)) - head;
    final reach = v == null ? 0.7 : math.max(0.5, aim.length - v.radius * 0.72);
    final f = aim.normalized();
    final r = up.cross(f)..normalize();
    final u = f.cross(r);
    view.part(EnergyPart.head, head, r, u, f, 0, k);
    // Entra girando y sale: avanza 0,14 u y vuelve, más lento al morder.
    final was = s.stroke;
    s.stroke = (s.stroke + dt * s.rate / strokeTime) % 1;
    final bite = 0.5 - 0.5 * math.cos(2 * math.pi * s.stroke);
    final tip = head + f * (math.min(reach, 1.4) - 0.16 + 0.16 * bite);
    view.part(EnergyPart.bit, tip, r, u, f, s.spin, k);
    if (s.rate < 0.05 || far > 30) return;
    if (_rng.nextDouble() < dt * 16 * s.rate * bite) {
      final c = _dustOf(v!.kind);
      view.particles.chips(tip, -f, up, color: c, count: 2, speed: 0.7);
    }
    if (was < 0.5 && s.stroke >= 0.5) {
      view.particles.dust(tip, up);
      if (far < 14) {
        final t0 = _dw.elapsedMicroseconds;
        GameSounds.play(SfxEvent(SfxKind.hitHard,
            gain: 0.22 * (1 - far / 14),
            pitch: _state.forced.containsKey(s.id) ? 0.8 : 0.62));
        _lap('d.sonido', _dw, t0);
      }
    }
  }

  static vm.Vector3 _dustOf(VeinKind k) => switch (k) {
        VeinKind.cobre => vm.Vector3(0.85, 0.45, 0.22),
        VeinKind.hierro => vm.Vector3(0.6, 0.45, 0.4),
        VeinKind.carbon => vm.Vector3(0.12, 0.12, 0.14),
        VeinKind.piedra => vm.Vector3(0.66, 0.63, 0.56),
      };

  // ── Lo que dice de cerca ───────────────────────────────────────────

  static const readReach = 3.0;

  List<NameTag> _tags() {
    if (_spots.isEmpty || building.active.value) return const [];
    final pos = game.localState.rider.position;
    final m = game.cameraNode.globalTransform;
    final look = vm.Vector3(m[8], m[9], m[10])..normalize();
    final eye = game.cameraPosition;
    _Spot? best;
    var bd = double.infinity;
    for (final s in _spots.values) {
      if (s.role == EnergyRole.station && _state.tiesOf(s.id) == 0) continue;
      final d = s.foot.distanceTo(pos) - s.piece.def.radius;
      if (d > readReach) continue;
      // La que miras gana a la más cercana.
      final to = (s.foot + s.tie) * 0.5 - eye;
      final off = to.length < 0.3 ? 0.0 : 1 - to.normalized().dot(look);
      final score = d + 12 * off;
      if (score < bd) {
        bd = score;
        best = s;
      }
    }
    if (best == null) return const [];
    return [
      (
        at: best.foot +
            best.base.up * (math.min(best.piece.def.height, 1.5) + 0.12),
        name: statusOf(best.id),
        far: 0,
      ),
    ];
  }

  static String _n(double v) => v == v.roundToDouble()
      ? '${v.round()}'
      : v.toStringAsFixed(1).replaceAll('.', ',');

  static String _pulses(double v) => '${_n(v)} ${v == 1 ? 'pulso' : 'pulsos'}';

  String _tiesText(int id) =>
      '${_state.tiesOf(id)} de ${EnergyRules.maxTies(_spots[id]!.piece.type)} hilos';

  /// «genera 10 · usa 8 · sobran 2».
  static String netText(EnergyNet n) {
    final gap = n.missing;
    final end = gap > 0
        ? (gap == 1 ? 'falta 1' : 'faltan ${_n(gap)}')
        : gap == 0
            ? 'justo'
            : (gap == -1 ? 'sobra 1' : 'sobran ${_n(-gap)}');
    return 'genera ${_n(n.supply)} · usa ${_n(n.demand)} · $end';
  }

  /// Una línea con lo que hace la pieza [id] o lo que le falta.
  String statusOf(int id) {
    final s = _spots[id];
    if (s == null) return '';
    return '${s.piece.def.name} · ${_whatOf(s)}';
  }

  String _whatOf(_Spot s) {
    final id = s.id, net = _state.netOf(id);
    final hard = _state.forced.containsKey(id);
    final use =
        '${_pulses(_state.demandOf(id, s.role))}${hard ? ' con el cristal' : ''}';
    // Lo mismo para toda máquina: primero el hilo, después los pulsos.
    String? short() => net == null
        ? 'sin hilo (usa $use)'
        : net.supply <= 0
            ? 'sin energía: su red no genera nada'
            : net.missing > 0
                ? 'va lento: faltan ${_pulses(net.missing)}'
                : null;
    switch (s.role) {
      case EnergyRole.boiler:
        final left = _state.fires[id] ?? 0;
        if (left <= 0) return 'sin fuego: échale leña o carbón';
        final burn = net?.burn ?? 0;
        final out = 'genera ${_pulses(EnergyRules.boilerOutput)}';
        if (burn <= 0) return '$out · en espera, no gasta';
        final secs = left / burn;
        return secs >= 90
            ? '$out · fuego para ${(secs / 60).round()} min'
            : '$out · fuego para ${secs.round()} s';
      case EnergyRole.tower:
        return tower?.says(id) ?? '';
      case EnergyRole.mill:
        return s.buried
            ? 'aquí no hay viento'
            : 'genera ${_pulses(s.output)}';
      case EnergyRole.wheel:
        return s.output <= 0
            ? 'aquí no corre el agua'
            : 'genera ${_pulses(s.output)}';
      case EnergyRole.post:
        return net == null
            ? _tiesText(id)
            : '${_tiesText(id)} · ${netText(net)}';
      case EnergyRole.station:
        final q = stations.state.queues[id];
        if (net != null) {
          if (q == null || (q.unit == null && q.orders.isEmpty)) {
            return 'espera un pedido (usa $use)';
          }
          if (q.unit == null && !_working(id, s.role)) {
            return 'espera material o lugar';
          }
        }
        return short() ?? 'usa $use';
      case EnergyRole.drill:
        final v = _veinOf(s);
        if (v == null) return 'sin veta';
        if (net != null && !(_authority?.canDrop(id, v.kind.item) ?? true)) {
          if (_authority?.belts?.has(id) ?? false) return 'su cinta está llena';
          return build.chests.keys.any((c) =>
                  (StationState.positionOf(build, c)?.distanceTo(s.foot) ??
                      1e9) <=
                  PostRules.reach)
              ? 'cofre lleno'
              : 'falta un cofre al lado o una cinta';
        }
        final rate = 60 / EnergyRules.drillSeconds * _state.speedOf(id);
        final slow = short(), out = '${_n(rate)} de ${v.kind.label} por minuto';
        return slow == null
            ? 'usa $use · $out'
            : rate > 0
                ? '$slow · $out'
                : slow;
    }
  }

  // ── Las vetas (§6) ─────────────────────────────────────────────────

  static const veinSee = 600.0, veinScan = 1300.0, _fadeTime = 1.0;

  VeinField? _veins;
  VeinField? get veins => _veins;
  final Map<int, (LivingVein, Node?, double)> _shownVeins = {};

  void _loadVeins() {
    final w = game.flightWorld.sampler;
    final towns = villages.world, r = w.config.radius;
    if (towns == null) return;
    final shrines = shrineFieldOf(w);
    final start = PracticeSite.startOf(w);
    final dir = start.normalized();
    double gap(vm.Vector3 a, vm.Vector3 b) => a.distanceTo(b) * r;
    _veins = VeinField(
      seed: w.config.seed,
      seaRadius: r,
      ground: dungeonGround(w),
      start: start,
      avoid: (d) =>
          gap(d, dir) < 120 ||
          towns.villages
              .any((v) => gap(d, v.direction) < v.clearRadius + 25) ||
          shrines.near(d * r, 45).isNotEmpty,
    );
  }

  /// De a una celda por vuelta, como los templos.
  void _scanVeins(double dt) {
    if (_veins == null) {
      _loadVeins();
      if (_veins == null) return;
    }
    final field = _veins!, me = game.localState.active.position;
    if (_clock >= _scanAt) {
      _scanAt = _clock + 0.5;
      var fresh = false;
      for (final (x, y, z) in field.cellsNear(me, veinScan)) {
        if (!field.known(x, y, z)) {
          final v = field.at(x, y, z);
          _scanAt = _clock + 0.05;
          if (v == null) break;
          fresh = true;
          break;
        }
        final v = field.at(x, y, z);
        if (v != null && !_shownVeins.containsKey(v.id)) fresh = true;
      }
      if (fresh) _putVeins(field, me);
      for (final id in _shownVeins.keys.toList()) {
        final (v, node, _) = _shownVeins[id]!;
        if (v.position.distanceTo(me) < veinScan + 300) continue;
        if (node != null) game.scene.remove(node);
        game.flightWorld.obstacles.remove(('veta', id));
        _shownVeins.remove(id);
      }
    }
    for (final id in _shownVeins.keys.toList()) {
      final (v, node, was) = _shownVeins[id]!;
      final near = v.position.distanceTo(me) < veinSee;
      if (was == (near ? 1.0 : 0.0)) continue;
      final k = (was + (near ? dt : -dt) / _fadeTime).clamp(0.0, 1.0);
      final n = node ?? EnergyView.vein(v);
      if (node == null) game.scene.add(n);
      n
        ..visible = k > 0
        ..scale = vm.Vector3.all(math.max(0.001, v.size * k * k * (3 - 2 * k)));
      _shownVeins[id] = (v, n, k);
    }
  }

  void _putVeins(VeinField field, vm.Vector3 me) {
    for (final (x, y, z) in field.cellsNear(me, veinScan)) {
      if (!field.known(x, y, z)) continue;
      final v = field.at(x, y, z);
      if (v == null || _shownVeins.containsKey(v.id)) continue;
      _shownVeins[v.id] = (v, null, 0);
      final up = v.position.normalized(), out = <double>[];
      Obstacle(v.position + up * (v.size * 0.36), up, v.size * 0.52,
              squash: 1.15)
          .writeTo(out);
      game.flightWorld.obstacles
          .put(('veta', v.id), Float32List.fromList(out));
    }
    SceneryClearings.put('vetas', [
      for (final (v, _, _) in _shownVeins.values)
        SceneryKeepout(v.position, v.position, v.radius + 1.5),
    ]);
  }

  // ── Guardado ───────────────────────────────────────────────────────

  void _load(int seed) {
    if (_seed != null && _dirty) _save();
    for (final id in _shownVeins.keys) {
      if (_shownVeins[id]!.$2 case final n?) game.scene.remove(n);
      game.flightWorld.obstacles.remove(('veta', id));
    }
    _shownVeins.clear();
    _spots.clear();
    _layout = -1;
    _veins = null;
    _river = null;
    _from = null;
    _seed = seed;
    _owner.loaded(seed);
    _state = EnergyState();
    final d = _store.load(seed);
    if (d != null && _owner.mine && coop.session == null) _state.loadJson(d);
    _authority = EnergyAuthority(_state, build, host: me);
    _buildSeen = build;
    _orderedRev = -1;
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
    if (_dirty) _save();
    _owner.dispose();
    building.afterFrame.remove(_frame);
    building
      ..siteGuard = null
      ..siteHint = null
      ..offerBlocked = null;
    camp.offerSources.remove(_offers);
    camp.lightHooks.remove(_lights);
    SceneryClearings.put('vetas', const []);
    for (final (_, n, _) in _shownVeins.values) {
      if (n != null) game.scene.remove(n);
    }
    _view?.dispose();
    if (identical(live, this)) live = null;
  }
}
