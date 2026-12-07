import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../building/data/piece_records.dart';
import '../../building/domain/base_grid.dart';
import '../../building/domain/build_state.dart';
import '../../building/domain/plants.dart';
import '../../camp/data/camp_store.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../interaction/domain/interact_target.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../world/presentation/world_game.dart';
import '../domain/farm_authority.dart';
import '../domain/farm_items.dart';
import '../domain/farm_state.dart';
import '../domain/plots.dart';
import 'farm_view.dart';

/// Una celda vista en el mundo: su centro en el suelo, sus ejes (x,
/// arriba, z; z = x × arriba) y si el terreno deja ararla.
typedef CellFrame = ({
  vm.Vector3 at,
  vm.Vector3 x,
  vm.Vector3 up,
  vm.Vector3 z,
  bool ground,
});

/// La granja (`granja.md`): huerta con azada, semillas y regadera. Se
/// engancha a la fogata (`CampController`) como la fauna y la
/// construcción: un gancho por cuadro, la mano y la E.
class FarmController {
  FarmController(this.game, this.coop, this.camp, this.build,
      {CampStore? store})
      : _store = store ?? CampStore() {
    camp.frameHooks.add(_frame);
    final use = camp.onUse, up = camp.onUseUp, cancel = camp.onCancel;
    camp
      ..onUse = ((hand) => _onUse(hand) || (use?.call(hand) ?? false))
      ..onUseUp = (() {
        _onUseUp();
        up?.call();
      })
      ..onCancel = (() => _onCancel() || (cancel?.call() ?? false))
      ..offerSources.add(_offers);
    final previous = coop.onGame;
    coop.onGame = (from, data) {
      if (!_onGame(from, data)) previous?.call(from, data);
    };
    _loadPlayer();
  }

  final WorldGame game;
  final CoopController coop;
  final CampController camp;

  /// Lo construido (las bases y sus piezas): lo da la construcción.
  final BuildState Function() build;
  final CampStore _store;

  /// La lluvia del clima (0..1) en un punto; la engancha la página.
  double Function(vm.Vector3 at)? rainAt;

  /// El aviso de lo que hace el clic con lo de la mano.
  final ValueNotifier<String?> hint = ValueNotifier(null);

  FarmState _state = FarmState();
  late FarmAuthority _authority = FarmAuthority(_state, build);
  FarmView? _view;
  bool _viewLoading = false, _disposed = false;
  int? _seed;
  double _clock = 0, _saveAt = 0;
  bool _dirty = false;
  Object? _sessionSeen;
  bool _gotWorld = false;

  /// Cargas de la regadera (del jugador).
  int _can = PlotRules.canCharges;

  FarmState get state => _state;
  String get _me => '${coop.session?.localId ?? 0}';
  bool get _authorityHere => coop.session == null || coop.session!.isHost;
  double get _age => camp.worldAge;

  // ── Guardado ───────────────────────────────────────────────────────

  void _loadPlayer() {
    final d = _store.readJson(['jugador_granja.json']);
    _can = ((d?['regadera'] as num?)?.toInt() ?? PlotRules.canCharges)
        .clamp(0, PlotRules.canCharges);
  }

  void _savePlayer() =>
      _store.writeJson(['jugador_granja.json'], {'v': 1, 'regadera': _can});

  void _saveWorld() {
    _dirty = false;
    final seed = _seed;
    if (seed == null || !_authorityHere) return;
    _store.writeJson(['mundos', '$seed', 'granja.json'], _state.toJson());
  }

  void _load(int seed) {
    if (_seed != null && _dirty) _saveWorld();
    _seed = seed;
    _resetState();
    final d = _store.readJson(['mundos', '$seed', 'granja.json']);
    if (d != null && coop.session == null) _state.loadJson(d);
    _cells.clear();
  }

  void _resetState() {
    for (final k in _shown.keys.toList()) {
      _view?.remove(k);
    }
    _shown.clear();
    _state = FarmState();
    _authority = FarmAuthority(_state, build);
    _shownRev = -1;
  }

  void dispose() {
    _disposed = true;
    if (_dirty) _saveWorld();
    camp.frameHooks.remove(_frame);
    camp.offerSources.remove(_offers);
    _view?.dispose();
    hint.dispose();
  }

  // ── Cuadro ─────────────────────────────────────────────────────────

  final vm.Vector3 _pos = vm.Vector3.zero();

  void _frame(double dt) {
    final seed = game.planetSeed;
    if (seed == null) return;
    if (_view == null && !_viewLoading) {
      _viewLoading = true;
      FarmView.create(game.scene).then((v) {
        if (_disposed) {
          v.dispose();
        } else {
          _view = v;
          _shownRev = -1;
        }
      });
    }
    if (seed != _seed) _load(seed);
    _clock += dt;
    _watchSession();
    _pos.setFrom(game.localState.rider.position);

    _aimT -= dt;
    if (_aimT <= 0) {
      _aimT = 1 / 30;
      _aim();
    }
    _updateCanDrag();
    _updateRain(dt);
    _view?.update(dt);
    _sync(dt);

    if (_dirty && _authorityHere && _clock - _saveAt > 20) {
      _saveAt = _clock;
      _saveWorld();
    }
  }

  // ── Apuntar (§4.2) ─────────────────────────────────────────────────

  double _aimT = 0;

  /// La celda apuntada: base y (i, j), o null.
  ({int base, int i, int j})? _aimed;

  /// Esquina donde empezó el arrastre de la azada o la semilla.
  ({int base, int i, int j})? _anchor;
  _Tool? _dragTool;

  vm.Vector3 _cameraForward() {
    final m = game.cameraNode.globalTransform;
    return vm.Vector3(m[8], m[9], m[10])..normalize();
  }

  /// El punto del suelo en el centro de la pantalla (≤ 8 u), y si es agua.
  ({vm.Vector3 at, bool water})? _rayGround() {
    final eye = game.cameraPosition;
    final dir = _cameraForward();
    final w = game.flightWorld;
    var t = 0.0;
    for (var k = 0; k < 120 && t < 8; k++) {
      final p = eye + dir * t;
      final d = p.normalized();
      final alt = p.length - w.surfaceRadius(d);
      if (alt < 0.01) return (at: d * w.surfaceRadius(d), water: w.isWater(d));
      t += (alt * 0.6).clamp(0.02, 0.6);
    }
    return null;
  }

  _Tool? get _tool {
    final id = camp.inHand?.id;
    if (id == null) return null;
    if (id == FarmItems.azada) return _Tool.hoe;
    if (id == FarmItems.regadera) return _Tool.can;
    if (Plants.ofSeed(id) != null) return _Tool.seed;
    return null;
  }

  void _aim() {
    _aimed = null;
    _aimWater = false;
    if (!camp.freeOnFoot || game.localState.mounted) {
      _setHint(null);
      _view?.showCells(const [], 0);
      _anchor = null;
      return;
    }
    final hit = _rayGround();
    final tool = _tool;
    if (hit == null || hit.at.distanceTo(_pos) > PlotRules.reach) {
      _setHint(null);
      _view?.showCells(const [], 0);
      return;
    }
    if (hit.water) {
      _aimWater = hit.at.distanceTo(_pos) < PlotRules.refillReach;
      _setHint(tool == _Tool.can && _aimWater
          ? (_can < PlotRules.canCharges
              ? 'Clic  Llenar la regadera'
              : 'Regadera llena')
          : null);
      _view?.showCells(const [], 0);
      return;
    }
    final b = build();
    final base = b.baseAt(hit.at);
    if (base == null) {
      _setHint(tool == _Tool.hoe ? 'Ara dentro de una base' : null);
      _view?.showCells(const [], 0);
      return;
    }
    final l = base.frame.toLocal(hit.at);
    final (i, j) = PlotRules.cellOf(l.x, l.z);
    _aimed = (base: base.id, i: i, j: j);
    final plot = _state.plot(base.id, i, j);
    final def = plot?.def;

    // Madura: se cosecha con lo que sea en la mano (§4.6).
    if (plot != null && def != null && plot.ripe(_age) && _anchor == null) {
      _setHint('Clic o E  Cosechar ${def.name.toLowerCase()}');
      _showCells([(i, j)], base, (k) => true);
      return;
    }
    switch (tool) {
      case _Tool.hoe:
        final cells = _anchor != null && _anchor!.base == base.id
            ? PlotRules.rect((_anchor!.i, _anchor!.j), (i, j))
            : [(i, j)];
        final ok = _tillable(base, cells);
        final n = ok.values.where((v) => v).length;
        final room = PlotRules.maxPerBase - _state.tilledIn(base.id);
        final single = _anchor == null;
        if (single && plot != null) {
          _setHint(plot.plant == null
              ? 'Arado  ·  Clic derecho  Volver a pasto'
              : '${def!.name}  ${(plot.growth(_age) * 100).round()} %');
        } else if (room <= 0) {
          _setHint('La huerta está llena');
        } else if (single) {
          _setHint(n > 0
              ? 'Clic  Arar  ·  arrastra para marcar un área'
              : _tillProblem(base, i, j));
        } else {
          _setHint('Suelta  Arar ${math.min(n, room)} '
              '${n == 1 ? 'celda' : 'celdas'}');
        }
        _showCells(cells, base, (k) => ok[k] ?? false);
      case _Tool.seed:
        final seedId = camp.inHand!.id;
        final p = Plants.ofSeed(seedId)!;
        final cells = _anchor != null && _anchor!.base == base.id
            ? PlotRules.rect((_anchor!.i, _anchor!.j), (i, j))
            : [(i, j)];
        bool empty((int, int) c) {
          final q = _state.plot(base.id, c.$1, c.$2);
          return q != null && q.plant == null;
        }
        final n = math.min(cells.where(empty).length, camp.inventory.count(seedId));
        if (plot == null && _anchor == null) {
          _setHint('Primero ara con la azada');
        } else if (plot != null && plot.plant != null && _anchor == null) {
          _setHint('${def!.name}  ${(plot.growth(_age) * 100).round()} %'
              '${plot.wetAt(_age) ? '  (regada)' : ''}');
        } else {
          _setHint(n > 0
              ? '${_anchor == null ? 'Clic' : 'Suelta'}  Sembrar '
                  '${p.name.toLowerCase()}${n > 1 ? ' ×$n' : ''}'
              : 'Sin lugar arado y vacío');
        }
        _showCells(cells, base, (k) {
          final (ci, cj) = PlotRules.unkey(k);
          return empty((ci, cj));
        });
      case _Tool.can:
        final sq = PlotRules.waterSquare((i, j));
        final any = sq.any((c) => _state.plot(base.id, c.$1, c.$2) != null);
        _setHint(_can <= 0
            ? 'Regadera vacía: llénala en el agua'
            : any
                ? 'Clic  Regar  ·  $_can/${PlotRules.canCharges}'
                : 'Aquí no hay huerta');
        _showCells(sq, base,
            (k) => _state.plotsOf(base.id).containsKey(k) && _can > 0);
      case null:
        _setHint(null);
        _view?.showCells(const [], 0);
    }
  }

  bool _aimWater = false;

  void _setHint(String? t) {
    if (hint.value != t) hint.value = t;
  }

  /// Qué celdas de [cells] se pueden arar (por clave).
  Map<int, bool> _tillable(BuildBase base, List<(int, int)> cells) {
    final b = build();
    return {
      for (final (i, j) in cells)
        PlotRules.key(i, j): !_state.plotsOf(base.id)
                .containsKey(PlotRules.key(i, j)) &&
            PlotRules.blocked(b, base.id, i, j) == null &&
            _cell(base, i, j).ground,
    };
  }

  String _tillProblem(BuildBase base, int i, int j) {
    final p = PlotRules.blocked(build(), base.id, i, j);
    if (p != null) return p;
    final c = _cell(base, i, j);
    if (!c.ground) {
      return game.flightWorld.isWater(c.at.normalized())
          ? 'No se ara en el agua'
          : 'Muy empinado';
    }
    return 'No se puede arar aquí';
  }

  void _showCells(List<(int, int)> cells, BuildBase base, bool Function(int) ok) {
    final v = _view;
    if (v == null) return;
    var sig = base.id * 7919 + _can;
    final out = <({vm.Vector3 at, vm.Vector3 x, vm.Vector3 up, vm.Vector3 z, bool ok})>[];
    for (final (i, j) in cells) {
      final k = PlotRules.key(i, j);
      final good = ok(k);
      sig = sig * 31 + k * 2 + (good ? 1 : 0) & 0x3fffffff;
      final c = _cell(base, i, j);
      out.add((at: c.at, x: c.x, up: c.up, z: c.z, ok: good));
    }
    v.showCells(out, sig == 0 ? 1 : sig);
  }

  // ── Celdas en el mundo ─────────────────────────────────────────────

  /// Marco de cada celda (base, clave), calculado una vez: se pregunta
  /// el suelo en el centro y a los cuatro lados.
  final Map<(int, int), CellFrame> _cells = {};

  CellFrame _cell(BuildBase base, int i, int j) =>
      _cells.putIfAbsent((base.id, PlotRules.key(i, j)), () {
        final f = base.frame;
        final w = game.flightWorld;
        final (cx, cz) = PlotRules.center(i, j);
        vm.Vector3 g(double x, double z) {
          final d = f.toWorld(x, z).normalized();
          return d * w.floorRadius(d);
        }

        const h = 0.2;
        final at = g(cx, cz);
        final e = g(cx + h, cz), wst = g(cx - h, cz);
        final n = g(cx, cz + h), s = g(cx, cz - h);
        final x = (e - wst)..normalize();
        final up = (n - s).cross(e - wst)..normalize();
        final z = x.cross(up)..normalize();
        final water = w.isWater(at.normalized());
        final flat = up.dot(f.up) >= math.cos(BaseRules.maxSlope);
        return (at: at, x: x, up: up, z: z, ground: flat && !water);
      });

  // ── La mano: clic, soltar y clic derecho ───────────────────────────

  bool _onUse(ItemStack? hand) {
    final a = _aimed;
    if (a == null) {
      if (_tool == _Tool.can && _aimWater) {
        _refill();
        return true;
      }
      return false;
    }
    final plot = _state.plot(a.base, a.i, a.j);
    if (plot != null && plot.ripe(_age)) {
      _request({'k': 'cosechar', 'b': a.base, 'c': [PlotRules.key(a.i, a.j)]});
      return true;
    }
    switch (_tool) {
      case _Tool.hoe:
      case _Tool.seed:
        _anchor = a;
        _dragTool = _tool;
        _aim();
        return true;
      case _Tool.can:
        _waterAt(a);
        return true;
      case null:
        return false;
    }
  }

  void _onUseUp() {
    final a = _anchor, tool = _dragTool;
    _anchor = null;
    _dragTool = null;
    _lastWatered = null;
    if (a == null || tool == null) return;
    final end = _aimed;
    final b = build().bases[a.base];
    if (b == null) return;
    final cells = end != null && end.base == a.base
        ? PlotRules.rect((a.i, a.j), (end.i, end.j))
        : [(a.i, a.j)];
    if (tool == _Tool.hoe && _tool == _Tool.hoe) {
      final ok = _tillable(b, cells);
      final keys = [for (final e in ok.entries) if (e.value) e.key];
      if (keys.isEmpty) {
        camp.say(_tillProblem(b, a.i, a.j));
        return;
      }
      _request({'k': 'arar', 'b': a.base, 'c': keys});
      _dust(b, cells);
    } else if (tool == _Tool.seed && _tool == _Tool.seed) {
      final seed = camp.inHand!.id;
      final p = Plants.ofSeed(seed)!;
      final keys = [
        for (final (i, j) in cells)
          if (_state.plot(a.base, i, j) case final q? when q.plant == null)
            PlotRules.key(i, j),
      ];
      final n = camp.inventory.count(seed);
      if (keys.isEmpty || n <= 0) return;
      _request({'k': 'sembrar', 'b': a.base, 'c': keys, 'p': p.id, 'n': n});
    }
  }

  bool _onCancel() {
    final a = _aimed;
    if (a == null || _tool != _Tool.hoe) return false;
    final plot = _state.plot(a.base, a.i, a.j);
    if (plot == null) return false;
    if (plot.plant != null) {
      camp.say('Cosecha primero');
      return true;
    }
    _request({'k': 'desarar', 'b': a.base, 'c': [PlotRules.key(a.i, a.j)]});
    return true;
  }

  /// Arrastrar la regadera moja cada cuadro nuevo que pisa (§4.4).
  ({int base, int i, int j})? _lastWatered;
  bool _canHeld = false;

  void _waterAt(({int base, int i, int j}) a) {
    _canHeld = true;
    if (_can <= 0) {
      camp.say('Regadera vacía: llénala en el agua');
      return;
    }
    final keys = [
      for (final (i, j) in PlotRules.waterSquare((a.i, a.j)))
        if (_state.plot(a.base, i, j) != null) PlotRules.key(i, j),
    ];
    _lastWatered = a;
    if (keys.isEmpty) return;
    _can--;
    _savePlayer();
    _request({'k': 'regar', 'b': a.base, 'c': keys});
    final b = build().bases[a.base];
    if (b != null) {
      final c = _cell(b, a.i, a.j);
      camp.campView?.particles.chips(c.at + c.up * 0.15, c.x, c.up,
          color: vm.Vector3(0.6, 0.8, 1.0));
    }
  }

  void _updateCanDrag() {
    if (!_canHeld) return;
    if (_tool != _Tool.can) {
      _canHeld = false;
      return;
    }
    final a = _aimed, last = _lastWatered;
    if (a == null || last == null) return;
    if (a.base != last.base ||
        (a.i - last.i).abs() > 1 ||
        (a.j - last.j).abs() > 1) {
      _waterAt(a);
    }
  }

  void _refill() {
    if (_can >= PlotRules.canCharges) {
      camp.say('Regadera llena');
      return;
    }
    _can = PlotRules.canCharges;
    _savePlayer();
    camp.say('Regadera llena');
  }

  void _dust(BuildBase b, List<(int, int)> cells) {
    final ps = camp.campView?.particles;
    if (ps == null) return;
    var n = 0;
    for (final (i, j) in cells) {
      if (n++ > 8) break;
      final c = _cell(b, i, j);
      ps.chips(c.at + c.up * 0.03, c.x, c.up, color: vm.Vector3(0.42, 0.3, 0.2));
    }
  }

  // ── E: cosechar (§4.6) ─────────────────────────────────────────────

  Iterable<InteractOffer> _offers() sync* {
    final b = build();
    final base = b.baseAt(_pos);
    if (base == null) return;
    final now = _age;
    var n = 0;
    for (final e in _state.plotsOf(base.id).entries) {
      final p = e.value;
      final def = p.def;
      if (def == null || !p.ripe(now)) continue;
      final (i, j) = PlotRules.unkey(e.key);
      final c = _cell(base, i, j);
      if (c.at.distanceTo(_pos) > 2.5) continue;
      if (n++ >= 8) break;
      final key = e.key, bid = base.id;
      yield InteractOffer(
        key: 'granja:$bid:$key',
        point: c.at + c.up * 0.08,
        radius: 0.12,
        reach: 1.2,
        label: 'E  Cosechar ${def.name.toLowerCase()}',
        name: def.name,
        act: () {
          _request({'k': 'cosechar', 'b': bid, 'c': [key]});
          return true;
        },
      );
    }
  }

  // ── Lluvia (§4.4) ──────────────────────────────────────────────────

  double _rainT = 0;

  void _updateRain(double dt) {
    final rain = rainAt;
    if (rain == null) return;
    _rainT -= dt;
    if (_rainT > 0) return;
    _rainT = PlotRules.rainEvery;
    // La regadera se llena sola bajo la lluvia.
    if (rain(_pos) >= PlotRules.rainMin && _can < PlotRules.canCharges) {
      _can = PlotRules.canCharges;
      _savePlayer();
    }
    if (!_authorityHere) return;
    final b = build();
    for (final id in _state.plots.keys.toList()) {
      final base = b.bases[id];
      if (base == null || rain(base.center) < PlotRules.rainMin) continue;
      final c = _authority.rain(id, _age);
      if (c != null) _broadcast([c]);
    }
  }

  // ── Dibujo (§11) ───────────────────────────────────────────────────

  int _shownRev = -1;
  double _syncT = 0;

  /// Lo que se muestra: clave → nacimiento (reloj de la vista).
  final Map<Object, double> _shown = {};

  static const _drawRange = 90.0, _shadowRange = 40.0;

  void _sync(double dt) {
    final v = _view;
    if (v == null) return;
    _syncT -= dt;
    if (_shownRev == _state.revision && _syncT > 0) return;
    _shownRev = _state.revision;
    _syncT = 1;
    final cam = game.cameraPosition;
    final now = _age;
    final b = build();
    final keep = <Object>{};
    for (final entry in _state.plots.entries) {
      final base = b.bases[entry.key];
      if (base == null || base.center.distanceTo(cam) > _drawRange) continue;
      final shadow = base.center.distanceTo(cam) < _shadowRange;
      for (final e in entry.value.entries) {
        final key = ('huerta', base.id, e.key);
        keep.add(key);
        final (i, j) = PlotRules.unkey(e.key);
        final recs = _plotRecords(base, i, j, e.value, now);
        final born = _shown.putIfAbsent(key, () => v.clock);
        v.put(key, recs, recs.length ~/ _stride, shadow: shadow, born: born);
      }
    }
    for (final k in _shown.keys.toList()) {
      if (!keep.contains(k)) {
        v.remove(k);
        _shown.remove(k);
      }
    }
  }

  static const _stride = 32;

  Float32List _plotRecords(BuildBase b, int i, int j, PlotState p, double now) {
    final c = _cell(b, i, j);
    final out = <Float32List>[];
    final wet = p.wetAt(now);
    out.add(_record(c, 1, FarmView.soil,
        tint: wet ? vm.Vector3(0.62, 0.6, 0.64) : vm.Vector3(1, 1, 1)));
    final def = p.def;
    if (def != null) {
      final g = p.growth(now);
      // Cada celda gira la planta distinto (por su clave): no se ven
      // todas iguales.
      final yaw = (PlotRules.key(i, j) * 2.399963) % (2 * math.pi);
      final leaves = (0.25 + 0.75 * g) * 1.5;
      out.add(_record(c, leaves, FarmView.leaves, yaw: yaw, lift: 0.012));
      if (g > 0.5) {
        final k = ((g - 0.5) / 0.5).clamp(0.05, 1.0);
        final col = def.color;
        out.add(_record(c, leaves * k, FarmView.fruit,
            yaw: yaw,
            lift: 0.012 + 0.12 * leaves * (1 - k),
            tint: vm.Vector3(((col >> 16) & 255) / 255,
                ((col >> 8) & 255) / 255, (col & 255) / 255)));
      }
    }
    final all = Float32List(out.length * _stride);
    for (var k = 0; k < out.length; k++) {
      all.setAll(k * _stride, out[k]);
    }
    return all;
  }

  Float32List _record(CellFrame c, double scale, int proto,
      {double yaw = 0, double lift = 0, vm.Vector3? tint}) {
    final cy = math.cos(yaw), sy = math.sin(yaw);
    final x = c.x * cy + c.z * sy, z = c.z * cy - c.x * sy;
    final at = c.at + c.up * lift;
    final m = vm.Matrix4.columns(
      vm.Vector4(x.x * scale, x.y * scale, x.z * scale, 0),
      vm.Vector4(c.up.x * scale, c.up.y * scale, c.up.z * scale, 0),
      vm.Vector4(z.x * scale, z.y * scale, z.z * scale, 0),
      vm.Vector4(at.x, at.y, at.z, 1),
    );
    final r = PieceRecords.record(m, proto, tint: tint, height: 0.2);
    // Lejos se desvanece entre 60 y 80 u (§11).
    r[17] = 60;
    r[18] = 80;
    return r;
  }

  // ── Pedidos y cambios (§10) ────────────────────────────────────────

  void _request(Map<String, Object?> req) {
    final s = coop.session;
    if (s == null || s.isHost) {
      final c = _authority.decide(req, now: _age, who: _me);
      if (c == null) {
        _refused(req);
        return;
      }
      _broadcast([c]);
    } else {
      s.sendGame({'k': 'grpedido', 'r': req});
    }
  }

  /// El anfitrión aplica y reparte.
  void _broadcast(List<Map<String, Object?>> changes) {
    _applyAll(changes);
    final s = coop.session;
    if (s != null && changes.isNotEmpty) {
      s.sendGame({'k': 'grcambios', 'c': changes});
    }
  }

  void _refused(Map<String, Object?> r) {
    switch (r['k']) {
      case 'arar':
        camp.say('No se pudo arar');
      case 'sembrar':
        camp.say('No se pudo sembrar');
    }
  }

  void _applyAll(List<Map<String, Object?>> changes) {
    for (final c in changes) {
      final s = (c['s'] as num?)?.toInt();
      if (s != null && s <= _state.seq) continue;
      _apply(c);
    }
  }

  void _apply(Map<String, Object?> c) {
    final fx = _state.apply(c, me: _me);
    _dirty = true;
    if (fx.spent.isNotEmpty) camp.spend(fx.spent);
    if (fx.gained.isNotEmpty) {
      camp.receive(fx.gained);
      camp.say([
        for (final e in fx.gained.entries)
          '${Items.of(e.key).name} ×${e.value}',
      ].join(', '));
    }
  }

  void _watchSession() {
    final s = coop.session;
    if (identical(s, _sessionSeen)) return;
    _sessionSeen = s;
    if (s == null) {
      _gotWorld = false;
      return;
    }
    if (!s.isHost) {
      _gotWorld = false;
      s.sendGame({'k': 'grhola'});
    }
  }

  bool _onGame(int from, Map<String, Object?> d) {
    final k = d['k'];
    if (k is! String || !k.startsWith('gr')) return false;
    final s = coop.session;
    if (s == null) return true;
    switch (k) {
      case 'grpedido':
        if (!s.isHost) return true;
        final r = (d['r'] as Map?)?.cast<String, Object?>();
        if (r == null) return true;
        final c = _authority.decide(r, now: _age, who: '$from');
        if (c != null) _broadcast([c]);
      case 'grcambios':
        if (s.isHost) return true;
        _applyAll([
          for (final c in (d['c'] as List?) ?? const [])
            (c as Map).cast<String, Object?>(),
        ]);
      case 'grhola':
        if (!s.isHost) return true;
        s.sendGame({'k': 'grmundo', 'para': '$from', 'w': _state.toJson()});
      case 'grmundo':
        if (s.isHost || d['para'] != '${s.localId}' || _gotWorld) return true;
        _gotWorld = true;
        _resetState();
        final w = (d['w'] as Map?)?.cast<String, Object?>();
        if (w != null) _state.loadJson(w);
    }
    return true;
  }
}

enum _Tool { hoe, seed, can }
