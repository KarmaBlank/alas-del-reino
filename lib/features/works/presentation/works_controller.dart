import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../audio/domain/sfx_rules.dart';
import '../../audio/presentation/game_sounds.dart';
import '../../building/domain/base_grid.dart';
import '../../building/domain/blueprints.dart';
import '../../building/domain/build_state.dart';
import '../../building/domain/pieces.dart';
import '../../building/presentation/building_controller.dart';
import '../../camp/domain/local_lights.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../energy/data/energy_store.dart';
import '../../energy/presentation/energy_controller.dart';
import '../../interaction/domain/interact_target.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../stations/domain/station_state.dart';
import '../../villages/domain/village.dart';
import '../../villages/presentation/village_controller.dart';
import '../../world/presentation/world_game.dart';
import '../../coop/domain/world_owner.dart';
import '../domain/tower_plan.dart';
import '../domain/works_state.dart';
import 'works_view.dart';

/// Las obras grandes en el juego (`obras_grandes.md`): pone los corazones en
/// las ruinas, junta materiales, sube las piezas y teje los hilos del cielo.
class WorksController {
  WorksController({
    required this.game,
    required this.coop,
    required this.camp,
    required this.building,
    required this.villages,
    required this.energy,
    EnergyStore? store,
  }) : _store = store ?? EnergyStore(name: 'obras.json') {
    live = this;
    building.afterFrame.add(_frame);
    camp.offerSources.add(_offers);
    camp.lightHooks.add(_lights);
    energy.tower = (
      gives: (id) => _state.ofHeart(id)?.done ?? false
          ? WorksRules.output
          : 0,
      wants: (id) {
        final t = _state.ofHeart(id);
        return t != null && _busy.contains(t.village);
      },
      says: statusOf,
    );
    final previous = coop.onGame;
    coop.onGame = (from, d) {
      if (!_onGame(from, d)) previous?.call(from, d);
    };
    _owner = WorldOwner(coop.gate, () {
      if (_dirty) _save();
    });
  }

  static WorksController? live;

  final WorldGame game;
  final CoopController coop;
  final CampController camp;
  final BuildingController building;
  final VillageController villages;
  final EnergyController energy;
  final EnergyStore _store;
  late final WorldOwner _owner;

  WorksState _state = WorksState();
  WorksAuthority? _authority;
  BuildState? _buildSeen;
  WorksView? _view;
  int? _seed;
  Object? _sessionSeen;
  bool _gotWorld = false, _dirty = false;
  double _clock = 0, _checkAt = 0, _saveAt = 0;

  /// Torres con piezas que ya se pueden pagar: las que piden pulsos.
  final Set<int> _busy = {};
  final Map<int, double> _lift = {};

  /// Piezas que no se dejaron poner, por torre: (índice → veces).
  final Map<int, Map<int, int>> _stuck = {};

  WorksState get state => _state;
  WorksAuthority? get authority => _authority;
  BuildState get build => building.state;
  String get me => '${coop.session?.localId ?? 0}';
  bool get _decides => coop.session == null || coop.session!.isHost;
  String get _myName => coop.session?.localName ?? 'Tú';

  /// Lo más caro de un cuadro desde que se puso en 0 (µs), para las pruebas.
  int worstUs = 0, totalUs = 0, frames = 0;
  final Map<String, int> laps = {};

  T _lap<T>(String name, T Function() run) {
    final sw = Stopwatch()..start();
    final out = run();
    laps[name] = math.max(laps[name] ?? 0, sw.elapsedMicroseconds);
    return out;
  }

  void _frame(double dt) {
    final seed = game.planetSeed;
    if (seed == null) return;
    if (seed != _seed) _load(seed);
    final sw = Stopwatch()..start();
    if (!identical(build, _buildSeen)) {
      _buildSeen = build;
      _authority = WorksAuthority(_state, build);
    }
    _clock += dt;
    _watchSession();
    if (_decides) {
      _lap('buscar', _found);
      if (_clock >= _checkAt) {
        _checkAt = _clock + 0.5;
        _lap('revisar', _check);
      }
      _lap('subir', () => _raise(dt));
    }
    _lap('dibujar', () => _draw(dt));
    if (_dirty && _clock - _saveAt > 20) {
      _saveAt = _clock;
      _save(later: true);
    }
    final us = sw.elapsedMicroseconds;
    worstUs = math.max(worstUs, us);
    totalUs += us;
    frames++;
  }

  // ── Los corazones (§2) ─────────────────────────────────────────────

  SpotSearch? _search;

  /// Busca de a dos candidatos por cuadro, así no se nota.
  void _found() {
    final world = villages.world;
    if (world == null) return;
    final s = _search;
    if (s == null) {
      if (!_checked) {
        _checked = true;
        for (final v in WorksRepair.lost(_state, build)) {
          _state.towers.remove(v);
          _dirty = true;
        }
      }
      for (final v in world.villages) {
        if (v.kind != VillageKind.ruin || _state.towers.containsKey(v.id)) {
          continue;
        }
        if (_noSpot.contains(v.id)) continue;
        // El corazón ya está y la torre no se guardó: se retoma.
        final d = v.at(0, 0, game.flightWorld.sampler.config.radius);
        final old = WorksRepair.orphan(
            _state, build, d * game.flightWorld.floorRadius(d));
        if (old != null) {
          final level = _seat(build.bases[old.base]!.frame).level;
          _run([_authority!.born(Tower(v.id, old.base, old.id, level))]);
          return;
        }
        _search = SpotSearch(v, (u, w) {
          final d = v.at(u, w, game.flightWorld.sampler.config.radius);
          return game.flightWorld.isWater(d)
              ? null
              : game.flightWorld.floorRadius(d);
        });
        return;
      }
      return;
    }
    for (var i = 0; i < 2 && !s.done; i++) {
      s.step();
    }
    if (!s.done) return;
    _search = null;
    final at = s.best;
    if (at == null) {
      _noSpot.add(s.village.id);
      return;
    }
    final d = s.village.at(
        at.$1, at.$2, game.flightWorld.sampler.config.radius);
    final center = d * game.flightWorld.floorRadius(d);
    final frame = BuildBase(-1, center, d, '').frame;
    final seat = _seat(frame);
    final got = building.foundWork(center, Pieces.corazonTorre,
        seat.level * BaseRules.wallHeight);
    if (got == null) {
      _noSpot.add(s.village.id);
      return;
    }
    _run([
      _authority!.born(
          Tower(s.village.id, got.base, got.piece, seat.level)),
    ]);
  }

  final Set<int> _noSpot = {};
  bool _checked = false;

  PlanSeat _seat(BaseFrame frame) {
    const o = -TowerPlan.size * BaseRules.cell / 2;
    return PlanSeat.seat(TowerPlan.all.first, 0, o, o, (x, z) {
      final p = frame.toWorld(x, z), d = p.normalized();
      return (d * game.flightWorld.floorRadius(d) - frame.center)
          .dot(frame.up);
    });
  }

  // ── La obra (§3) ───────────────────────────────────────────────────

  void _check() {
    final a = _authority!;
    for (final t in _state.towers.values) {
      if (!t.rising) {
        _busy.remove(t.village);
        continue;
      }
      if (a.scaffoldOf(t) == null) {
        final rows = a.missing(t);
        final stuck = _stuck[t.village];
        final plan = Scaffold.parse(rows);
        if (stuck == null && plan.isNotEmpty) {
          final clash = _lap('choques', () => {
                for (final k
                    in build.planClashes(t.base, plan.values.toList()))
                  k.index,
              });
          final free = [
            for (final (i, r) in rows.indexed)
              if (!clash.contains(i)) r,
          ];
          if (free.isNotEmpty) {
            _lap(
                'andamio',
                () => building.projectWork(
                    t.base, WorksAuthority.nameOf(t.stage), free));
          }
        }
      }
      _run(a.pull(t, _chestsBy(t)));
      final next = a.next(t);
      next == null ? _busy.remove(t.village) : _busy.add(t.village);
      final on = a.advance(t);
      if (on != null) {
        _stuck.remove(t.village);
        _run([on]);
      }
    }
  }

  List<int> _chestsBy(Tower t) {
    final heart = StationState.positionOf(build, t.heart);
    if (heart == null) return const [];
    return [
      for (final id in build.chests.keys)
        if (StationState.positionOf(build, id) case final p?
            when p.distanceTo(heart) <= PostRules.reach)
          id,
    ];
  }

  /// Cuántas veces más rápido sube, solo para `--foto-obra-grande`.
  static double photoHurry = 1;

  void _raise(double dt) {
    final a = _authority!;
    for (final v in _busy.toList()) {
      final t = _state.towers[v]!;
      final acc = (_lift[v] ?? 0) +
          math.min(dt, 0.25) *
              photoHurry *
              WorksRules.speed(energy.state.forceOf(t.heart));
      if (acc < 1) {
        _lift[v] = acc;
        continue;
      }
      _lift[v] = acc - 1;
      final next = a.next(t);
      final sc = a.scaffoldOf(t);
      if (next == null || sc == null) {
        _busy.remove(v);
        continue;
      }
      final (i, cost) = next;
      if (building.raiseWork(sc.id, i)) {
        _run([a.spend(t, cost)]);
        continue;
      }
      // No entra (algo la tapa): después de unos intentos se deja.
      final tries = _stuck[v] ??= {};
      tries[i] = (tries[i] ?? 0) + 1;
      if (tries[i]! >= 3) building.dropWork(sc.id, i);
    }
  }

  // ── Lo que se lee y la E ───────────────────────────────────────────

  static const reach = 2.6;

  /// Una línea sobre el corazón [id].
  String statusOf(int id) {
    final t = _state.ofHeart(id);
    final a = _authority;
    if (t == null || a == null) return '';
    if (t.stage == 0) return 'dormida';
    if (t.done) return 'genera ${WorksRules.output.round()} pulsos';
    final n = a.needsOf(t);
    final head = 'tramo ${t.stage} de ${TowerPlan.stages}';
    final list = [
      for (final e in n.items.entries.toList()
        ..sort((x, y) => y.value.compareTo(x.value)))
        '${e.value} de ${Items.of(e.key).name.toLowerCase()}',
      for (final (g, left) in n.gifts) '$left de ${g.label}',
    ];
    if (list.isEmpty) return '$head · subiendo: quedan ${n.pieces} piezas';
    final more = list.length > 3 ? ' y ${list.length - 3} cosas más' : '';
    return '$head · faltan ${list.take(3).join(', ')}$more';
  }

  Map<String, int> _bag() {
    final out = <String, int>{};
    for (final s in camp.inventory.slots) {
      if (s != null) out[s.id] = (out[s.id] ?? 0) + s.count;
    }
    return out;
  }

  Iterable<InteractOffer> _offers() sync* {
    final a = _authority;
    if (a == null || !camp.freeOnFoot || energy.holdingThread) return;
    final pos = game.localState.rider.position;
    for (final t in _state.towers.values) {
      if (t.done) continue;
      final p = StationState.positionOf(build, t.heart);
      if (p == null || p.distanceToSquared(pos) > 36) continue;
      final give = t.rising
          ? WorksAuthority.offerOf(a.needsOf(t), _bag())
          : const <String, int>{};
      final n = give.values.fold(0, (x, y) => x + y);
      final up = p.normalized();
      yield InteractOffer(
        key: ('torre', t.village),
        point: p + up * 0.8,
        radius: 0.4,
        reach: reach,
        label: t.stage == 0
            ? 'E  Despertar la torre'
            : n > 0
                ? 'E  Entregar $n ${n == 1 ? 'cosa' : 'cosas'}'
                : 'No llevas nada que sirva',
        name: 'Corazón de la torre',
        act: () => use(t.village),
      );
    }
  }

  /// La E en el corazón de la ruina [v]: despertar o entregar.
  bool use(int v) {
    final t = _state.towers[v];
    if (t == null || t.done) return false;
    if (t.stage == 0) {
      final b = build.bases[t.base];
      if (b == null) return false;
      final seat = _seat(b.frame);
      // Lo que agrega el asiento: el cimiento y los escalones.
      final from = seat.pieces.length - seat.foundations;
      _request({
        'k': 'ob_despertar',
        'v': v,
        'nombre': _myName,
        'pie': [
          for (final (i, p) in seat.pieces.indexed)
            if (i >= from) Scaffold.row(p, seat.masks[i] ?? 0),
        ],
      });
      return true;
    }
    final give = WorksAuthority.offerOf(_authority!.needsOf(t), _bag());
    if (give.isEmpty) return true;
    _request({'k': 'ob_dar', 'v': v, 'o': give, 'nombre': _myName});
    GameSounds.combat(SfxKind.thump, gain: 0.55, pitch: 0.8);
    return true;
  }

  // ── Coop y guardado (§7) ───────────────────────────────────────────

  void _request(Map<String, Object?> req) {
    final r = {...req, 'j': me};
    final s = coop.session;
    if (s == null || s.isHost) {
      _run(_authority?.handle(r) ?? const []);
    } else {
      s.sendGame({'k': 'obgpedido', 'r': r});
    }
  }

  void _run(List<Map<String, Object?>> changes) {
    if (changes.isEmpty) return;
    _apply(changes);
    final s = coop.session;
    if (s != null && s.isHost) s.sendGame({'k': 'obgcambios', 'c': changes});
  }

  void _apply(List<Map<String, Object?>> changes) {
    for (final c in changes) {
      final spent = _state.apply(c, build, me: me);
      if (spent.isNotEmpty) camp.spend(spent);
      if (c['k'] == 'ob_entrega' && c['c'] != null) building.chestsChanged();
      final t = _state.towers[(c['v'] as num?)?.toInt()];
      if (t != null && c['k'] == 'ob_despierta') {
        camp.say('La torre despierta');
        GameSounds.combat(SfxKind.bowString, gain: 0.7, pitch: 0.5);
      }
      if (t != null && c['k'] == 'ob_tramo') {
        GameSounds.combat(SfxKind.bowString, gain: 0.8, pitch: 0.6);
        final who = (t.helpers.toList()..remove(''))..sort();
        camp.say(!t.done
            ? 'Tramo ${t.stage - 1} terminado'
            : _state.allDone
                ? 'El mundo vuelve a estar tejido. Lo hicieron: ${who.join(', ')}'
                : 'La torre está en pie: genera '
                    '${WorksRules.output.round()} pulsos');
      }
    }
    _dirty = true;
  }

  void _watchSession() {
    final s = coop.session;
    if (identical(s, _sessionSeen)) return;
    _sessionSeen = s;
    _gotWorld = false;
    if (s != null && !s.isHost) s.sendGame({'k': 'obghola'});
  }

  bool _onGame(int from, Map<String, Object?> d) {
    final k = d['k'];
    if (k is! String || !k.startsWith('obg')) return false;
    final s = coop.session;
    if (s == null) return true;
    switch (k) {
      case 'obgpedido':
        final r = (d['r'] as Map?)?.cast<String, Object?>();
        if (s.isHost && r != null) {
          _run(_authority?.handle({...r, 'j': '$from'}) ?? const []);
        }
      case 'obgcambios':
        if (s.isHost) return true;
        _apply([
          for (final c in (d['c'] as List?) ?? const [])
            if (c is Map) c.cast<String, Object?>(),
        ]);
      case 'obghola':
        if (s.isHost) {
          s.sendGame({'k': 'obgmundo', 'para': '$from', 'w': _state.toJson()});
        }
      case 'obgmundo':
        if (s.isHost || d['para'] != '${s.localId}' || _gotWorld) return true;
        _gotWorld = true;
        _state = WorksState()
          ..loadJson((d['w'] as Map?)?.cast<String, Object?>() ?? const {});
        _authority = WorksAuthority(_state, build);
    }
    return true;
  }

  void _load(int seed) {
    if (_dirty) _save();
    _seed = seed;
    _state = WorksState();
    _owner.loaded(seed);
    final saved =
        _owner.mine && coop.session == null ? _store.load(seed) : null;
    if (saved != null) _state.loadJson(saved);
    _authority = WorksAuthority(_state, build);
    _search = null;
    _checked = false;
    _noSpot.clear();
    _busy.clear();
    _lift.clear();
    _stuck.clear();
    _grown.clear();
    // Las que ya estaban en pie no vuelven a crecer.
    for (final t in _state.towers.values) {
      if (t.done) _grown[t.village] = 1;
    }
    _dirty = false;
  }

  void _save({bool later = false}) {
    final seed = _seed;
    if (seed == null || !_decides || !_owner.mine) return;
    _dirty = false;
    final data = _state.toJson();
    later ? _store.saveLater(seed, data) : _store.save(seed, data);
  }

  // ── Lo que se ve (§6) ──────────────────────────────────────────────

  /// Cuánto creció el hilo de cada torre terminada (0–1).
  final Map<int, double> _grown = {};
  double _woven = 0;

  void _draw(double dt) {
    final cam = game.cameraPosition;
    final done = [
      for (final t in _state.towers.values)
        if (t.done && build.bases.containsKey(t.base)) t,
    ];
    if (_view == null && _state.towers.isEmpty) return;
    final view = _view ??= WorksView(game.scene);
    view.begin();
    for (final t in _state.towers.values) {
      final p = StationState.positionOf(build, t.heart);
      if (p == null || p.distanceToSquared(cam) > 160 * 160) continue;
      view.heart(p, p.normalized(), _clock,
          t.stage == 0 ? 0.45 : (_busy.contains(t.village) ? 1 : 0.7));
    }
    final tips = <vm.Vector3>[];
    for (final t in done) {
      final g = _grown[t.village] =
          math.min(1.0, (_grown[t.village] ?? 0) + dt / 6);
      final b = build.bases[t.base]!;
      final up = b.frame.up;
      final tip = b.frame.center +
          up * (t.level * BaseRules.wallHeight + TowerPlan.tip);
      tips.add(tip);
      view.beam(tip, up, cam, g * g * (3 - 2 * g), _clock);
    }
    if (_state.allDone) {
      _woven = math.min(1, _woven + dt / 6);
      for (final (a, b) in WorksWeave.pairs(
          tips.length, (a, b) => tips[a].distanceToSquared(tips[b]))) {
        view.arc(tips[a], tips[b], cam, _woven);
      }
    }
    view.end();
  }

  void _lights(LocalLightPicker lights) {
    final cam = game.cameraPosition;
    for (final t in _state.towers.values) {
      final p = StationState.positionOf(build, t.heart);
      if (p == null || p.distanceToSquared(cam) > 3600) continue;
      lights.ask(('torre', t.village))
        ..position.setFrom(p + p.normalized() * 1.2)
        ..range = 6
        ..color.setValues(1, 0.78, 0.42)
        ..intensity = (t.stage == 0 ? 2.5 : 4.5) *
            (0.85 + 0.15 * math.sin(_clock * 1.8));
    }
  }

  void dispose() {
    if (_dirty) _save();
    building.afterFrame.remove(_frame);
    camp.offerSources.remove(_offers);
    camp.lightHooks.remove(_lights);
    energy.tower = null;
    _owner.dispose();
    _view?.dispose();
    if (identical(live, this)) live = null;
  }
}
