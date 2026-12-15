import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart' show HardwareKeyboard;
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../../core/session/paused_features.dart';
import '../../building/data/piece_records.dart';
import '../../building/domain/base_grid.dart';
import '../../building/domain/build_state.dart';
import '../../creatures/domain/gear.dart';
import '../../building/domain/pieces.dart';
import '../../building/domain/plants.dart';
import '../../building/domain/stable_help.dart';
import '../../camp/data/camp_store.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../combat/domain/bow.dart' show ArrowTarget;
import '../../coop/presentation/coop_controller.dart';
import '../../creatures/domain/body/creature_body.dart';
import '../../creatures/domain/companion.dart';
import '../../digging/domain/dig_materials.dart';
import '../../fishing/domain/fish_catalog.dart';
import '../../interaction/domain/interact_target.dart';
import '../../liquid/domain/liquid_items.dart';
import '../../resources/domain/planted_trees.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../mount/data/mesh_arrays.dart';
import '../../player/domain/traveler_body.dart';
import '../../world/presentation/world_game.dart';
import '../../resources/domain/world_changes.dart' show vecJson;
import '../../wildlife/domain/animal_hitbox.dart';
import '../../wildlife/domain/animal_rig.dart';
import '../../wildlife/domain/fauna_bridge.dart';
import '../../wildlife/domain/game_animals.dart';
import '../../wildlife/presentation/fauna_bodies.dart';
import '../data/farm_meshes.dart';
import '../data/tool_meshes.dart';
import '../../stations/domain/tool_tiers.dart';
import '../../stations/domain/post_sim.dart';
import '../domain/farm_animals.dart';
import '../domain/farm_authority.dart';
import '../domain/farm_hands.dart';
import '../domain/farm_items.dart';
import '../domain/farm_state.dart';
import '../domain/helper_jobs.dart';
import '../domain/pens.dart';
import '../domain/farm_solids.dart';
import '../domain/plots.dart';
import '../../villages/domain/culture.dart';
import '../../villages/domain/recruit.dart';
import '../../villages/domain/village.dart';
import '../domain/craft_trips.dart';
import 'farm_bodies.dart';
import 'farm_crafting.dart';
import 'farm_hands_view.dart';
import 'farm_pens.dart';
import 'farm_view.dart';
import 'farm_wild.dart';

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
    camp.frameHookNames[_frame] = 'granja';
    final use = camp.onUse, up = camp.onUseUp, cancel = camp.onCancel;
    final swing = camp.onSwingImpact;
    camp
      ..onSwingImpact = ((at) => hitAt(at) || (swing?.call(at) ?? false))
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
    _addTools();
  }

  // ── Herramientas en la mano (§4.1) ─────────────────────────────────

  final List<Node> _toolNodes = [];

  /// La azada y la regadera se ven en la mano, como el pico: en la del
  /// viajero (3.ª persona, del codo) y en la vista (1.ª persona). Se
  /// blanden solo si el clic no fue de la granja (fuera de una base).
  void _addTools() {
    final mat = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
      ..roughnessFactor = 0.9;
    for (final (id, mesh, overhead) in [
      (FarmItems.azada, FarmToolMeshes.hoe(), true),
      (FarmItems.regadera, FarmToolMeshes.wateringCan(), false),
      // Los tiers de cobre y hierro (`progresion_y_automatizacion.md`
      // §2.1): la misma forma.
      (ToolTiers.azadaCobre, FarmToolMeshes.hoe(), true),
      (ToolTiers.azadaHierro, FarmToolMeshes.hoe(), true),
      (ToolTiers.regaderaCobre, FarmToolMeshes.wateringCan(), false),
      (ToolTiers.regaderaHierro, FarmToolMeshes.wateringCan(), false),
    ]) {
      final geo = _geo(mesh);
      final inHand = Node(name: id, mesh: Mesh(geo, mat))
        ..shadowCastingMode = ShadowCastingMode.off
        ..position = vm.Vector3(0, -0.044, 0)
        ..visible = false;
      game.traveler.elbows[0].add(inHand);
      final view = Node(name: '$id-vista', mesh: Mesh(geo, mat))
        ..shadowCastingMode = ShadowCastingMode.off
        ..layers = RenderLayers.clouds
        ..scale = vm.Vector3.all(TravelerBody.scale);
      _toolNodes.add(inHand);
      camp.swingTools[id] = SwingTool(
        inHand: inHand,
        firstPerson: view,
        impact: (_, _) => false,
        overhead: overhead,
      );
    }
  }

  static MeshGeometry _geo(MeshArrays m) => MeshGeometry.fromArrays(
        positions: m.positions,
        normals: m.normals,
        colors: m.colors,
        indices: m.indices,
        bounds: m.bounds,
        retainCpuData: false,
      );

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

  /// El balde del agua por celdas (`water.md` §12.4), que también riega
  /// (§4.4). [bucketHint] dice qué hace el clic con el balde donde no hay
  /// huerta; [bucketEmptied] lo deja vacío en la mano tras regar. Los pone
  /// `world_page`.
  String? Function()? bucketHint;
  void Function()? bucketEmptied;

  FarmState _state = FarmState();
  late FarmAuthority _authority = FarmAuthority(_state, build)
    ..beds = _bedsIn;
  FarmView? _view;
  FarmBodies? _bodies;

  /// Cuerpos con esqueleto del ganado cercano (`fauna_por_planeta.md` §6).
  FaunaBodies? _skin;
  FarmWild? _wild;
  FarmPens? _pens;
  final List<SleepDart> _darts = [];
  bool _viewLoading = false, _disposed = false;
  int? _seed;
  double _clock = 0, _saveAt = 0;
  bool _dirty = false;
  Object? _sessionSeen;
  bool _gotWorld = false;

  /// Cargas de la regadera (del jugador).
  int _can = PlotRules.canCharges;

  /// Cargas y cuadro de la regadera en la mano (§2.1 de progresión).
  int get _canMax => ToolTiers.canCharges(camp.inHand?.id);
  List<(int, int)> _canSquare((int, int) c) =>
      ToolTiers.square(c, ToolTiers.canSide(camp.inHand?.id));

  /// El rectángulo de la azada en la mano (su tier pone el lado máximo).
  List<(int, int)> _hoeRect((int, int) a, (int, int) b) => a == b
      ? ToolTiers.hoeStamp(camp.inHand?.id, a)
      : PlotRules.rect(a, b, max: ToolTiers.hoeRectMax(camp.inHand?.id));

  FarmState get state => _state;
  String get _me => '${coop.session?.localId ?? 0}';
  bool get _authorityHere => coop.session == null || coop.session!.isHost;
  double get _age => camp.worldAge;

  // ── Guardado ───────────────────────────────────────────────────────

  void _loadPlayer() {
    final d = _store.readJson(['jugador_granja.json']);
    _trips.clear();
    for (final e in ((d?['vueltas'] as Map?) ?? const {}).entries) {
      final k = int.tryParse('${e.key}');
      if (k != null && e.value is num) _trips[k] = (e.value as num).toInt();
    }
    _tasks.clear();
    for (final e in ((d?['tareas'] as Map?) ?? const {}).entries) {
      final k = int.tryParse('${e.key}');
      if (k != null && e.value is String) _tasks[k] = e.value as String;
    }
    _can = ((d?['regadera'] as num?)?.toInt() ?? PlotRules.canCharges)
        .clamp(0, ToolTiers.canCharges(ToolTiers.regaderaHierro));
  }

  void _savePlayer() =>
      _store.writeJson(['jugador_granja.json'], {
        'v': 1,
        'regadera': _can,
        'vueltas': {for (final e in _trips.entries) '${e.key}': e.value},
        if (_tasks.isNotEmpty)
          'tareas': {for (final e in _tasks.entries) '${e.key}': e.value},
      });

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
    _pens = FarmPens(game.flightWorld);
    _wild = FarmWild(seed, game.flightWorld,
        alive: (id) => _state.alive(id, _age),
        nearBase: (at) => build().baseAt(at, extra: 8) != null);
  }

  void _resetState() {
    _crafting?.crew.clear();
    for (final k in _shown.keys.toList()) {
      _view?.remove(k);
    }
    _shown.clear();
    _state = FarmState();
    _authority = FarmAuthority(_state, build)..beds = _bedsIn;
    _shownRev = -1;
  }

  void dispose() {
    _disposed = true;
    if (_dirty) _saveWorld();
    camp.frameHooks.remove(_frame);
    game.flightWorld.obstacles.remove(_solidsKey);
    game.flightWorld.floors.remove(_floorKey);
    for (final id in _borderBases) {
      game.flightWorld.obstacles.remove(('granja', 'borde', id));
    }
    camp.offerSources.remove(_offers);
    _view?.dispose();
    _bodies?.dispose();
    _skin?.dispose();
    _handsView?.dispose();
    _crafting?.dispose();
    for (final t in ToolTiers.all) {
      if (t.kind == ToolKind.hoe || t.kind == ToolKind.can) {
        camp.swingTools.remove(t.id);
      }
    }
    for (final n in _toolNodes) {
      n.parent?.remove(n);
    }
    final g = game.grassTiles;
    if (g != null && identical(g.hiddenAt, _grassHook)) {
      g.hiddenAt = _grassPrev;
      g.refreshHidden();
    }
    hint.dispose();
  }

  // ── Cuadro ─────────────────────────────────────────────────────────

  final vm.Vector3 _pos = vm.Vector3.zero(), _prevPos = vm.Vector3.zero();
  double _speed = 0;

  void _frame(double dt) {
    final seed = game.planetSeed;
    if (seed == null) return;
    if (_view == null && !_viewLoading) {
      _viewLoading = true;
      FarmView.create(game.scene, shareLook: game.shareSceneryLook)
          .then((v) {
        if (_disposed) {
          v.dispose();
        } else {
          _view = v;
          _shownRev = -1;
        }
      });
    }
    _bodies ??= FarmBodies(game.scene);
    if (seed != _seed) _load(seed);
    _clock += dt;
    _watchSession();
    _prevPos.setFrom(_pos);
    _pos.setFrom(game.localState.rider.position);
    if (dt > 0) {
      final v = math.min(_prevPos.distanceTo(_pos) / dt, 50.0);
      _speed += (v - _speed) * (1 - math.exp(-8 * dt));
    }
    final mounted = game.localState.mounted;
    _wild?.update(dt, _pos, _speed, mounted ? null : camp.inHand?.id,
        camp.nightFactor);
    _updateDarts(dt);
    _hookBuild();
    _pens?.update(dt, _state, build(), _pos, camp.nightFactor);
    _stepButcher(dt);
    _updateSolids();
    _syncBorderSolids();
    _penT -= dt;
    if (_penT <= 0) {
      _penT = 0.25;
      _lureIntoPens();
      _updateCarrier();
      for (final id in _wild?.snapped ?? const <int>[]) {
        camp.say('Se soltó el lazo');
        _asked.remove(id);
      }
      if (_authorityHere) {
        final c = _authority.cleanup(_age);
        if (c != null) _broadcast([c]);
      }
    }

    _aimT -= dt;
    if (_aimT <= 0) {
      _aimT = 1 / 30;
      _aim();
    }
    _updateCanDrag();
    _updateRain(dt);
    _updateHelpers();
    _updateHands(dt);
    _updateCrafting(dt);
    _view?.update(dt);
    _sync(dt);
    _hookGrass();
    _drawBodies(dt);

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
    if (ToolTiers.isKind(id, ToolKind.hoe)) return _Tool.hoe;
    if (ToolTiers.isKind(id, ToolKind.can)) return _Tool.can;
    if (id == LiquidItems.baldeAgua) return _Tool.bucket;
    if (Plants.ofSeed(id) != null) return _Tool.seed;
    return null;
  }

  /// El brote o arbolito plantado que se riega con la regadera
  /// (`recursos.md` §5.16).
  int? _aimSapling;

  void _aim() {
    // Faenando, el aviso es el avance (no lo pisa la mira).
    if (_butcher != null) return;
    _aimed = null;
    _aimWater = false;
    _aimSapling = null;
    if (!camp.freeOnFoot || game.localState.mounted) {
      _setHint(_isBucket ? bucketHint?.call() : null);
      _view?.showCells(const [], 0);
      _anchor = null;
      return;
    }
    final hit = _rayGround();
    final tool = _tool;
    final handId = camp.inHand?.id;
    if (tool == null && handId != null && _aimHand(handId, hit)) return;
    // Un árbol plantado que aún crece, mirado con la regadera (§5.16).
    if (tool == _Tool.can && hit != null && !hit.water) {
      final t = camp.saplingAt(hit.at, _pos, PlotRules.reach);
      if (t != null) {
        _aimSapling = t.id;
        _setHint(_can > 0
            ? 'Clic  Regar ${t.stage(camp.worldAge) == TreeStage.sprout ? 'brote' : 'arbolito'}'
                '  ·  ${math.min(_can, _canMax)}/$_canMax'
            : null);
        _view?.showCells(const [], 0);
        return;
      }
    }
    if (hit == null || hit.at.distanceTo(_pos) > PlotRules.reach) {
      _setHint(_isBucket ? bucketHint?.call() : null);
      _view?.showCells(const [], 0);
      return;
    }
    if (hit.water && tool == _Tool.bucket) {
      _setHint(bucketHint?.call());
      _view?.showCells(const [], 0);
      return;
    }
    if (hit.water) {
      _aimWater = hit.at.distanceTo(_pos) < PlotRules.refillReach;
      _setHint(tool == _Tool.can && _aimWater && _can < _canMax
          ? 'Clic  Llenar la regadera'
          : null);
      _view?.showCells(const [], 0);
      return;
    }
    final b = build();
    final base = b.baseAt(hit.at);
    if (base == null) {
      _setHint(tool == _Tool.bucket ? bucketHint?.call() : null);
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
            ? _hoeRect((_anchor!.i, _anchor!.j), (i, j))
            : ToolTiers.hoeStamp(camp.inHand?.id, (i, j));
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
        } else if (single &&
            _state.marksOf(base.id).contains(PlotRules.key(i, j))) {
          _setHint('Estaca  ·  Clic  Arar  ·  Mayús + clic derecho  Quitar');
        } else if (single) {
          // Clic derecho aplana (`picar.md` §1.1); la estaca, con Mayús.
          _setHint(n > 0
              ? 'Clic  Arar  ·  Clic derecho  Aplanar  ·  Mayús + clic derecho  Estaca'
              : '${_tillProblem(base, i, j)}  ·  Clic derecho  Aplanar');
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
          final inSack = _state.sackOf(base.id)[seedId] ?? 0;
          _setHint('${def!.name}  ${(plot.growth(_age) * 100).round()} %'
              '${plot.wetAt(_age) ? '  (regada)' : ''}'
              '  ·  Clic  Al saco ×${HelperJobs.sackPut} (hay $inSack)');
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
      case _Tool.bucket:
        // Lleno sobre la huerta: la riega de una vez (§4.4); si no, el
        // balde dice qué hace (vaciarlo aquí).
        final plots = _state.plotsOf(base.id);
        final wet = [
          for (final c in PlotRules.bucketSquare((i, j)))
            if (plots.containsKey(PlotRules.key(c.$1, c.$2))) c
        ];
        _setHint(wet.isEmpty
            ? bucketHint?.call()
            : 'Clic  Regar la huerta con el balde');
        _showCells(wet, base, (k) => true);
      case _Tool.can:
        final sq = _canSquare((i, j));
        final any = sq.any((c) => _state.plot(base.id, c.$1, c.$2) != null);
        // Solo la acción posible, con su tecla (`ui.md` R11).
        _setHint(_can > 0 && any
            ? 'Clic  Regar  ·  ${math.min(_can, _canMax)}/$_canMax'
            : null);
        // Solo se marcan las celdas aradas del cuadro: sobre el pasto
        // salían placas naranjas que se leían como cuadros beige (§4.4).
        final plots = _state.plotsOf(base.id);
        _showCells(
            [
              for (final c in sq)
                if (plots.containsKey(PlotRules.key(c.$1, c.$2))) c
            ],
            base,
            (k) => _can > 0);
      case null:
        // Tierra en la mano sobre arena o nieve: se pone con clic (§4.2).
        final why = handId == DigItems.tierra && plot == null
            ? _groundProblem(base, i, j)
            : null;
        if (why != null) {
          // Parado encima: en rojo y avisado antes del clic.
          final onIt = _onCell(base, i, j);
          _setHint(onIt
              ? 'Hazte a un lado para poner la tierra'
              : 'Clic  Poner tierra para arar aquí');
          _showCells([(i, j)], base, (k) => !onIt);
        } else {
          _setHint(_followHint());
          _view?.showCells(const [], 0);
        }
    }
  }

  /// Avisos de lo que no es de la huerta: dardo, jaula, animal cargado o
  /// comida que atrae. true si ya puso el aviso.
  bool _aimHand(String id, ({vm.Vector3 at, bool water})? hit) {
    if (id == FarmItems.dardo) {
      _setHint('Clic  Lanzar dardo de sueño  ·  ${camp.inventory.count(id)}');
    } else if (id == FarmItems.jaula) {
      _setHint(_cageSpot(hit) != null ? 'Clic  Armar la jaula' : null);
    } else if (FarmAnimals.ofItem(id) != null) {
      _setHint(_releaseHint());
    } else if (id == LiquidItems.balde) {
      // El balde vacío: qué hace el clic lo sabe el agua (`water.md` §12.4).
      _setHint(bucketHint?.call());
    } else {
      return false;
    }
    _view?.showCells(const [], 0);
    return true;
  }

  String? _followHint() {
    final n = _wild?.followers.length ?? 0;
    if (n == 0) return null;
    return n == 1
        ? 'Te sigue: llévala a un corral'
        : 'Te siguen $n: llévalos a un corral';
  }

  /// Dónde armar la jaula (suelo firme cerca), o null.
  vm.Vector3? _cageSpot(({vm.Vector3 at, bool water})? hit) {
    if (hit == null || hit.water) return null;
    if (hit.at.distanceTo(_pos) > CageRules.placeReach) return null;
    return hit.at;
  }

  String _releaseHint() {
    final pen = _penHere();
    if (pen == null) return 'Suéltalo dentro de un corral';
    if (_state.pens[pen.id]?.full ?? false) return 'Este corral está lleno';
    return 'Clic  Soltar en el corral';
  }

  // ── Corral (§6) ────────────────────────────────────────────────────

  double _penT = 0;

  /// Los avisos de la construcción que tocan la granja (§16 de
  /// `construccion.md`). El estado de la construcción se rehace al
  /// cambiar de mundo: se enganchan cada cuadro.
  void _hookBuild() {
    build()
      ..placeGuard = _placeGuard
      ..dismantleGuard = _dismantleGuard;
  }

  String? _placeGuard(int base, PieceDef def, double x, double z) =>
      FarmGuards.place(_state, build(), base, def, x, z);

  String? _dismantleGuard(PieceRecord p) => FarmGuards.dismantle(_state, p);

  /// El corral en el que estás (o en su tranquera), o null.
  PieceRecord? _penHere([vm.Vector3? at]) {
    final p = at ?? _pos;
    final b = build();
    final base = b.baseAt(p, extra: 1);
    if (base == null) return null;
    final l = base.frame.toLocal(p);
    for (final pen in PenRules.of(b, base.id)) {
      final q = PenRules.toPen(pen, l.x, l.z);
      if (q.x.abs() < PenRules.enterReach && q.z.abs() < PenRules.enterReach) {
        return pen;
      }
    }
    return null;
  }

  void _release(String item) {
    final sp = FarmAnimals.ofItem(item);
    final pen = _penHere();
    if (sp == null) return;
    if (pen == null) {
      camp.say('Suéltalo dentro de un corral');
      return;
    }
    if (_state.pens[pen.id]?.full ?? false) {
      camp.say('Este corral está lleno (${PenRules.capacity})');
      return;
    }
    _request({'k': 'soltar', 'pen': pen.id, 'sp': sp.id});
  }

  String _fedText(Map<String, Object?> c) {
    final a = _state.penAnimals((c['pen'] as num).toInt())[
        (c['a'] as num).toInt()];
    if (a == null) return '';
    return a.adult(_age)
        ? '¡Corazones! Dale de comer a otro de su especie'
        : 'La cría crece más rápido';
  }

  /// El animal del corral [pen] más cercano que quiere [food], o null.
  PenBody? _feedTarget(int pen, String food) {
    PenBody? best;
    var bd = double.infinity;
    for (final b in _pens?.bodies[pen]?.values ?? const <PenBody>[]) {
      if (b.leaving || !b.animal.wants(food, _age)) continue;
      final d = b.at.distanceTo(_pos);
      if (d < bd) {
        bd = d;
        best = b;
      }
    }
    return best;
  }

  /// Los que te siguen y ya entraron a un corral quedan encerrados
  /// (§5.4 a): se gasta 1 de la comida.
  final Set<int> _asked = {};

  void _lureIntoPens() {
    final w = _wild;
    final hand = camp.inHand?.id;
    if (w == null) return;
    final b = build();
    for (final l in w.followers.toList()) {
      // Atado, entra con el lazo; si no, con la comida en la mano.
      final food = l.tied ? FarmItems.lazo : hand;
      if (food == null) continue;
      final id = l.agent.id;
      if (_asked.contains(id)) continue;
      final at = l.agent.position;
      final base = b.baseAt(at);
      if (base == null) continue;
      final loc = base.frame.toLocal(at);
      for (final pen in PenRules.of(b, base.id)) {
        final q = PenRules.toPen(pen, loc.x, loc.z);
        if (!PenRules.inside(q.x, q.z)) continue;
        if (_state.pens[pen.id]?.full ?? false) break;
        _asked.add(id);
        _request({
          'k': 'encerrar',
          'pen': pen.id,
          'i': id,
          'sp': l.species.id,
          'f': food,
        });
        break;
      }
    }
  }

  Iterable<InteractOffer> _penOffers() sync* {
    final pens = _pens;
    if (pens == null) return;
    final hand = camp.inHand?.id;
    final carrying = hand != null && FarmAnimals.ofItem(hand) != null;
    if (carrying) {
      final pen = _penHere();
      if (pen == null) return;
      final base = build().bases[pen.base];
      if (base == null) return;
      final at = base.frame.toWorld(pen.x, pen.z, pen.h);
      final sp = FarmAnimals.ofItem(hand)!;
      yield InteractOffer(
        key: 'granja-corral:${pen.id}',
        point: at + at.normalized() * 0.1,
        radius: PenRules.half,
        reach: 1.0,
        label: 'E  Soltar ${sp.name.toLowerCase()}',
        name: 'Corral',
        act: () {
          _release(hand);
          return true;
        },
      );
      return;
    }
    // Dar de comer (§7): con su comida en la mano, dentro del corral.
    final here = hand == null ? null : _penHere();
    if (here != null) {
      final feed = _feedTarget(here.id, hand!);
      if (feed != null) {
        final sp = feed.animal.species;
        final baby = !feed.animal.adult(_age);
        yield InteractOffer(
          key: 'granja-comida:${here.id}',
          point: feed.at + feed.at.normalized() * (sp.def.length * 0.3),
          radius: PenRules.half,
          reach: 1.0,
          label: 'E  Dar de comer a ${baby ? 'la cría de ' : ''}'
              '${sp.name.toLowerCase()}',
          name: sp.name,
          act: () {
            _request({
              'k': 'alimentar',
              'pen': here.id,
              'a': feed.animal.id,
              'f': hand,
            });
            return true;
          },
        );
        return;
      }
    }
    // Recoger lo listo (§8): huevos, lana, leche y trufas.
    final pen = here ?? _penHere();
    final base = pen == null ? null : build().bases[pen.base];
    if (pen != null && base != null) {
      final loot = ProductRules.of(_state.penAnimals(pen.id).values, _age);
      if (loot.isNotEmpty) {
        final n = loot.values.fold(0, (a, b) => a + b);
        final at = base.frame.toWorld(pen.x, pen.z, pen.h);
        final what = loot.keys.map((k) => Items.of(k).name.toLowerCase());
        yield InteractOffer(
          key: 'granja-recoger:${pen.id}',
          point: at + at.normalized() * 0.1,
          radius: PenRules.half,
          reach: 1.0,
          label: 'E  Recoger ($n): ${what.join(', ')}',
          name: 'Corral',
          act: () {
            _request({'k': 'recoger', 'pen': pen.id});
            return true;
          },
        );
      }
    }
    // Cargar uno del corral a la mano (para llevarlo a otro, §6).
    for (final m in pens.bodies.entries) {
      for (final b in m.value.values) {
        if (b.leaving || b.at.distanceTo(_pos) > 2) continue;
        final sp = b.animal.species;
        final pen = m.key, id = b.animal.id;
        yield InteractOffer(
          key: 'granja-encerrado:$id',
          point: b.at + b.at.normalized() * (sp.def.length * 0.3),
          radius: sp.def.length * 0.4,
          reach: 0.8,
          label: b.animal.adult(_age)
              ? 'E  Cargar ${sp.name.toLowerCase()}  ·  Mantén F  Faenar'
              : 'E  Cargar ${sp.name.toLowerCase()}',
          name: sp.name,
          act: () {
            _request({'k': 'sacar', 'pen': pen, 'a': id});
            return true;
          },
        );
      }
    }
  }

  // ── Faenar en el corral (`fauna_por_planeta.md` §3) ────────────────

  ({int pen, int a})? _butcher;
  double _butcherT = 0;

  /// F apretada: empieza a faenar al adulto del corral más cercano (a
  /// ≤ [PenRules.butcherReach] más su tamaño). false si no hay ninguno
  /// (F sigue con lo de siempre).
  bool butcherDown() {
    final pens = _pens;
    if (pens == null || !game.localState.mounted && !camp.groundedOnFoot) {
      return false;
    }
    PenBody? best;
    int? bestPen;
    var bd = double.infinity;
    for (final m in pens.bodies.entries) {
      for (final b in m.value.values) {
        if (b.leaving || !b.animal.adult(_age)) continue;
        final d = b.at.distanceTo(_pos) - b.animal.species.def.length * 0.5;
        if (d < PenRules.butcherReach && d < bd) {
          bd = d;
          best = b;
          bestPen = m.key;
        }
      }
    }
    if (best == null) return false;
    _butcher = (pen: bestPen!, a: best.animal.id);
    _butcherT = 0;
    return true;
  }

  /// F suelta: se corta.
  void butcherUp() {
    if (_butcher != null) _setHint(null);
    _butcher = null;
  }

  void _stepButcher(double dt) {
    final b = _butcher;
    if (b == null) return;
    final body = _pens?.bodies[b.pen]?[b.a];
    if (body == null || body.at.distanceTo(_pos) > PenRules.butcherReach + 1) {
      butcherUp();
      return;
    }
    _butcherT += dt;
    final k = (_butcherT / PenRules.butcherSec).clamp(0.0, 1.0);
    _setHint('Faenando ${body.animal.species.name.toLowerCase()}  '
        '${(k * 100).round()} %');
    if (k < 1) return;
    _request({'k': 'faenar', 'pen': b.pen, 'a': b.a});
    _butcher = null;
    _setHint(null);
  }

  bool _aimWater = false;

  void _setHint(String? t) {
    if (hint.value != t) hint.value = t;
  }

  /// Cambió el suelo (picar, aplanar o sumar, también por coop): las
  /// celdas se vuelven a medir (`picar.md` §1.1; una loma aplanada deja de
  /// ser «Muy empinado»).
  void groundChanged() {
    _cells.clear();
    _shownRev = -1;
  }

  /// `--prueba-aplanar` (`picar.md` §12): ara las celdas de la base en
  /// [at] cuyo centro cae a ≤ [half] u de [at] en cada eje y que se pueden
  /// arar. Devuelve (las que se pidieron, todas las del cuadro) y el
  /// primer problema.
  ({int ok, int total, String? why}) probeTill(vm.Vector3 at, double half) {
    final base = build().baseAt(at);
    if (base == null) return (ok: 0, total: 0, why: 'Sin base');
    final l = base.frame.toLocal(at);
    const c = BaseRules.cell;
    final cells = <(int, int)>[
      for (var i = ((l.x - half) / c).floor(); i <= ((l.x + half) / c).ceil(); i++)
        for (var j = ((l.z - half) / c).floor(); j <= ((l.z + half) / c).ceil(); j++)
          if ((PlotRules.center(i, j).$1 - l.x).abs() <= half - c / 2 &&
              (PlotRules.center(i, j).$2 - l.z).abs() <= half - c / 2)
            (i, j),
    ];
    final ok = _tillable(base, cells);
    final keys = [for (final e in ok.entries) if (e.value) e.key];
    String? why;
    for (final (i, j) in cells) {
      if (ok[PlotRules.key(i, j)] != true) {
        why = _tillProblem(base, i, j);
        break;
      }
    }
    if (keys.isNotEmpty) _request({'k': 'arar', 'b': base.id, 'c': keys});
    return (ok: keys.length, total: cells.length, why: why);
  }

  /// Qué celdas de [cells] se pueden arar (por clave).
  Map<int, bool> _tillable(BuildBase base, List<(int, int)> cells) {
    final b = build();
    return {
      for (final (i, j) in cells)
        PlotRules.key(i, j): !_state.plotsOf(base.id)
                .containsKey(PlotRules.key(i, j)) &&
            PlotRules.blocked(b, base.id, i, j) == null &&
            _cell(base, i, j).ground &&
            _groundProblem(base, i, j) == null,
    };
  }

  // ── Choques (§6.1) ─────────────────────────────────────────────────

  static const _solidsKey = ('granja', 'gente'), _floorKey = ('granja', 'huerta');

  /// La gente contratada y las criaturas que ayudan chocan como una roca
  /// (se rearman cada cuadro: caminan), y sobre la huerta se pisa el
  /// bancal, no se hunden los pies (solo cerca de una celda arada).
  void _updateSolids() {
    final w = game.flightWorld;
    final feet = <({vm.Vector3 at, double radius})>[
      for (final s in _handsView?.shown ?? const <({FarmHand h, vm.Vector3 at})>[])
        if (s.at.distanceTo(_pos) < 12)
          (at: s.at, radius: FarmSolids.personRadius),
      for (final s in helpersShown?.call() ??
          const <({Companion c, vm.Vector3 at})>[])
        if (s.at.distanceTo(_pos) < 12)
          (at: s.at, radius: FarmSolids.creatureRadius(s.c.genome.size)),
    ];
    if (feet.isEmpty) {
      w.obstacles.remove(_solidsKey);
    } else {
      w.obstacles.put(_solidsKey, FarmSolids.standing(feet));
    }
    if (plotNear(_pos, 1.5)) {
      w.floors[_floorKey] = _bedFloor;
    } else {
      w.floors.remove(_floorKey);
    }
  }

  /// El piso de la huerta en la dirección [d]: el suelo más el bancal
  /// donde hay una celda arada, o null.
  double? _bedFloor(vm.Vector3 d) {
    final w = game.flightWorld;
    final ground = w.floorRadius(d);
    final p = d * ground;
    final b = build();
    final base = b.baseAt(p);
    if (base == null) return null;
    final l = base.frame.toLocal(p);
    final (i, j) = PlotRules.cellOf(l.x, l.z);
    if (_state.plot(base.id, i, j) == null) return null;
    return ground + PlotRules.bedTop;
  }

  /// La capa de tierra sobre arena o nieve (`PlotRules.soilRadius`).
  static const soilRadius = PlotRules.soilRadius,
      soilAmount = PlotRules.soilAmount;

  /// Suma una capa de tierra en un punto del suelo (el pico, `picar.md`):
  /// la engancha `world_page`. true si se pudo.
  bool Function(vm.Vector3 at)? addSoil;

  /// Poniendo tierra: el guardia de la huerta no la frena.
  bool _addingSoil = false;

  /// Con tierra en la mano sobre una celda de arena o nieve: la cubre con
  /// una capa ancha y baja de tierra (una sola tierra) y queda arable
  /// (§4.2). false si esa celda no pide tierra.
  /// Estás parado sobre la celda (la capa de tierra te cubriría los pies).
  bool _onCell(BuildBase b, int i, int j) =>
      _cell(b, i, j).at.distanceTo(_pos) < PlotRules.soilRadius;

  bool _putSoil(({int base, int i, int j}) a) {
    final b = build().bases[a.base];
    final add = addSoil;
    if (b == null || add == null) return false;
    if (_groundProblem(b, a.i, a.j) == null) return false;
    final c = _cell(b, a.i, a.j);
    if (_onCell(b, a.i, a.j)) {
      camp.say('Hazte a un lado para poner la tierra');
      return true;
    }
    _addingSoil = true;
    final ok = add(c.at);
    _addingSoil = false;
    if (!ok) {
      camp.say('Ahí no cabe');
      return true;
    }
    camp.spend({DigItems.tierra: 1});
    // El suelo subió: se vuelven a medir las celdas.
    _cells.clear();
    _shownRev = -1;
    return true;
  }

  /// La capa de arriba del suelo en una dirección (el pico: arena, nieve
  /// o la tierra sumada encima). La engancha `world_page`.
  DigMaterial Function(vm.Vector3 dir)? groundTop;

  /// Arena o nieve sin tierra encima (§4.2). Se mira cada vez: sumar
  /// tierra con el pico la vuelve arable.
  String? _groundProblem(BuildBase base, int i, int j) {
    final top = groundTop;
    if (top == null) return null;
    return PlotRules.groundProblem(top(_cell(base, i, j).at));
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
    final g = _groundProblem(base, i, j);
    if (g != null) return g;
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
  /// el suelo en las **cuatro esquinas** (§4.2). El bancal y su borde se
  /// arman con ejes que van de esquina a esquina (x y z no unitarios, con
  /// la caída de la loma) y arriba siempre vertical: cada esquina queda a
  /// la altura del suelo (salvo la torcedura, que la faldilla tapa) y los
  /// postes y las plantas, derechos.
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

        const h = BaseRules.cell / 2;
        final sw = g(cx - h, cz - h), se = g(cx + h, cz - h);
        final nw = g(cx - h, cz + h), ne = g(cx + h, cz + h);
        final at = (sw + se + nw + ne)..scale(0.25);
        final x = ((se + ne) - (sw + nw))..scale(1 / (4 * h));
        final z = ((nw + ne) - (sw + se))..scale(1 / (4 * h));
        final up = at.normalized();
        final water = w.isWater(at.normalized()) ||
            w.isWater(g(cx, cz).normalized());
        double hOf(vm.Vector3 p) => f.toLocal(p).h;
        final steep =
            PlotRules.tooSteep(hOf(sw), hOf(se), hOf(nw), hOf(ne));
        return (at: at, x: x, up: up, z: z, ground: !steep && !water);
      });

  // ── La mano: clic, soltar y clic derecho ───────────────────────────

  bool _onUse(ItemStack? hand) {
    final id = hand?.id;
    if (id == FarmItems.dardo && !game.localState.mounted) {
      _throwDart();
      return true;
    }
    if (id == FarmItems.jaula) {
      // Sin suelo cerca el clic no hace nada, en silencio (`ui.md` R11).
      final at = _cageSpot(_rayGround());
      if (at != null) _request({'k': 'armar', 'p': [at.x, at.y, at.z]});
      return true;
    }
    if (id != null && FarmAnimals.ofItem(id) != null) {
      _release(id);
      return true;
    }
    final sapling = _aimSapling;
    if (_tool == _Tool.can && sapling != null) {
      // Vacía, el clic no hace nada (en silencio, `ui.md` R11).
      if (_can > 0 && camp.waterSapling(sapling)) {
        _can--;
        _savePlayer();
      }
      return true;
    }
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
    if (id == DigItems.tierra && plot == null && _putSoil(a)) {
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
      case _Tool.bucket:
        return _bucketWater(a);
      case null:
        return false;
    }
  }

  bool get _isBucket {
    final id = camp.inHand?.id;
    return id == LiquidItems.balde || id == LiquidItems.baldeAgua;
  }

  /// El balde lleno volcado en la huerta: moja el cuadro de 5 × 5 de una
  /// vez y queda vacío (§4.4). Sin huerta en el cuadro no hace nada (el
  /// clic sigue al balde, que lo vacía en el suelo).
  bool _bucketWater(({int base, int i, int j}) a) {
    final keys = [
      for (final (i, j) in PlotRules.bucketSquare((a.i, a.j)))
        if (_state.plot(a.base, i, j) != null) PlotRules.key(i, j),
    ];
    if (keys.isEmpty) return false;
    _request({'k': 'regar', 'b': a.base, 'c': keys});
    bucketEmptied?.call();
    final b = build().bases[a.base];
    if (b != null) {
      final c = _cell(b, a.i, a.j);
      final ps = camp.campView?.particles;
      for (var k = 0; k < 3; k++) {
        ps?.chips(c.at + c.up * 0.2, c.x.normalized(), c.up,
            color: vm.Vector3(0.6, 0.8, 1.0));
      }
    }
    return true;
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
        ? (tool == _Tool.hoe
            ? _hoeRect((a.i, a.j), (end.i, end.j))
            : PlotRules.rect((a.i, a.j), (end.i, end.j)))
        : (tool == _Tool.hoe
            ? ToolTiers.hoeStamp(camp.inHand?.id, (a.i, a.j))
            : [(a.i, a.j)]);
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
      if (n <= 0) return;
      if (keys.isEmpty) {
        // Clic sobre una celda sembrada: 5 semillas al saco (§9.2).
        if (cells.length == 1 &&
            _state.plot(a.base, a.i, a.j)?.plant != null) {
          _request({
            'k': 'saco',
            'b': a.base,
            'p': seed,
            'n': math.min(n, HelperJobs.sackPut),
          });
        }
        return;
      }
      _request({'k': 'sembrar', 'b': a.base, 'c': keys, 'p': p.id, 'n': n});
    }
  }

  bool _onCancel() {
    final a = _aimed;
    if (a == null || _tool != _Tool.hoe) return false;
    final plot = _state.plot(a.base, a.i, a.j);
    if (plot == null) {
      // Sin Mayús, el clic derecho de la azada aplana (`picar.md` §1.1).
      if (!HardwareKeyboard.instance.isShiftPressed) return false;
      // Estaca para que la aren las ayudantes (§9.2).
      final b = build().bases[a.base];
      if (b == null) return false;
      final k = PlotRules.key(a.i, a.j);
      if (_state.marksOf(a.base).contains(k)) {
        _request({'k': 'estacar', 'b': a.base, 'c': [k], 'on': false});
        return true;
      }
      if (!(_tillable(b, [(a.i, a.j)])[k] ?? false)) {
        camp.say(_tillProblem(b, a.i, a.j));
        return true;
      }
      _request({'k': 'estacar', 'b': a.base, 'c': [k], 'on': true});
      return true;
    }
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
    // Vacía, el clic no hace nada (en silencio, `ui.md` R11).
    if (_can <= 0) return;
    _can = math.min(_can, _canMax);
    final keys = [
      for (final (i, j) in _canSquare((a.i, a.j)))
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
      camp.campView?.particles.chips(c.at + c.up * 0.15, c.x.normalized(), c.up,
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
    // Ya llena: nada que decir (`ui.md` R11); solo avisa al llenarse.
    if (_can >= _canMax) return;
    _can = _canMax;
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
      ps.chips(c.at + c.up * 0.03, c.x.normalized(), c.up, color: vm.Vector3(0.42, 0.3, 0.2));
    }
  }

  // ── E: cosechar (§4.6) ─────────────────────────────────────────────

  Iterable<InteractOffer> _offers() sync* {
    yield* _animalOffers();
    yield* _penOffers();
    yield* _helperOffers();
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

  Iterable<InteractOffer> _animalOffers() sync* {
    final w = _wild;
    // El lazo (`fauna_por_planeta.md` §3): atar al más cercano, o soltar
    // al que llevas.
    if (w != null && camp.inHand?.id == FarmItems.lazo) {
      final l = w.nearest(_pos, Lasso.reach);
      if (l != null) {
        final a = l.agent, sp = l.species;
        yield InteractOffer(
          key: 'granja-lazo:${a.id}',
          point: a.position + a.position.normalized() * (a.def.length * 0.3),
          radius: a.def.length * 0.4,
          reach: Lasso.reach,
          label: l.tied
              ? 'E  Soltar el lazo'
              : 'E  Atar ${sp.name.toLowerCase()} con el lazo',
          name: sp.name,
          act: () {
            l.tied = !l.tied;
            l.lure.left = 0;
            camp.say(l.tied
                ? '${sp.name} atado: llévalo a un corral'
                : 'Soltaste a ${sp.name.toLowerCase()}');
            return true;
          },
        );
      }
    }
    if (w != null) {
      for (final l in w.live.values) {
        final a = l.agent;
        if (a.drowsy <= 0 || a.dead || l.leaving) continue;
        if (a.position.distanceTo(_pos) > 3) continue;
        final sp = l.species, id = a.id;
        yield InteractOffer(
          key: 'granja-animal:$id',
          point: a.position + a.position.normalized() * (a.def.length * 0.3),
          radius: a.def.length * 0.4,
          reach: 1.0,
          label: 'E  Cargar ${sp.name.toLowerCase()}',
          name: sp.name,
          act: () {
            _request({'k': 'cargar', 'i': id, 'sp': sp.id});
            return true;
          },
        );
      }
    }
    for (final c in _state.cages.values) {
      if (c.at.distanceTo(_pos) > 3) continue;
      final ready = _cageCatch(c);
      final id = c.id;
      yield InteractOffer(
        key: 'granja-jaula:$id',
        point: c.at + c.at.normalized() * 0.1,
        radius: 0.15,
        reach: 1.0,
        label: ready != null
            ? 'E  Sacar ${ready.name.toLowerCase()}'
            : 'E  Levantar la jaula',
        name: 'Jaula',
        act: () {
          if (ready != null) {
            final hab = _wild?.habitatAt(c.at);
            _request({
              'k': 'vaciar',
              'i': id,
              'hab': hab?.index ?? -1,
              'base': _cageNearBase(c),
            });
          } else {
            _request({'k': 'levantar', 'i': id});
          }
          return true;
        },
      );
    }
  }

  bool _cageNearBase(CageState c) => build().baseAt(c.at, extra: 8) != null;

  /// Lo que tiene la jaula [c] ahora (null: vacía todavía).
  FarmSpecies? _cageCatch(CageState c) {
    if (!CageRules.ready(c.since, _age, nearBase: _cageNearBase(c))) {
      return null;
    }
    return CageRules.catchOf(c.id, c.since, _wild?.habitatAt(c.at));
  }

  // ── Dardo de sueño (§5.4 b) ────────────────────────────────────────

  void _throwDart() {
    if (camp.inventory.count(FarmItems.dardo) < 1) return;
    camp.spend(const {FarmItems.dardo: 1});
    final eye = game.cameraPosition;
    final dir = _cameraForward();
    _darts.add(SleepDart(eye + dir * 0.15, dir));
  }

  void _updateDarts(double dt) {
    final w = _wild;
    if (w == null || _darts.isEmpty) return;
    for (final d in _darts) {
      final hit = d.advance(dt, (p) => w.nearest(p, 0.05)?.agent.id,
          ground: (p) => p.length < game.flightWorld.surfaceRadius(p.normalized()));
      if (hit != null) {
        final l = w.live[hit]!;
        l.agent.drowsy = SleepDart.sleepSec;
        camp.say('${l.species.name} dormida: E para cargarla');
      }
    }
    _darts.removeWhere((d) => d.done);
  }

  // ── Caza (§5.3) ────────────────────────────────────────────────────

  /// Un golpe (hacha, espada) en [at]: mata al instante a un animal de
  /// granja cerca. true si tocó uno.
  bool hitAt(vm.Vector3 at, [double radius = 0.5]) {
    final l = _wild?.nearest(at, radius);
    if (l == null) return false;
    _hunt(l);
    return true;
  }

  void _hunt(FarmWildLive l) {
    _wild?.remove(l.agent.id, dies: true);
    camp.campView?.particles.chips(l.agent.position, l.agent.heading,
        l.agent.position.normalized(),
        color: vm.Vector3(0.9, 0.86, 0.8));
    // Con dónde murió: el botín cae ahí (`HuntLoot`).
    _request({
      'k': 'cazar',
      'i': l.agent.id,
      'sp': l.species.id,
      'p': vecJson(l.agent.position),
    });
  }

  /// Blancos para las flechas del arco (`combate.md`): los animales de
  /// granja a ≤ 70 u de [near].
  List<ArrowTarget> arrowTargets(vm.Vector3 near) => [
        for (final l in _wild?.live.values ?? const <FarmWildLive>[])
          if (!l.agent.dead &&
              !l.leaving &&
              l.agent.position.distanceTo(near) < 70)
            // El volumen real (`AnimalHitbox`), a su tamaño: antes una
            // esfera de medio largo, baja y sin el tamaño del animal.
            // Con cuerpo de esqueleto, el torso y las patas reales
            // (`fauna_por_planeta.md` §6).
            for (final (c, r) in _skin?.hitSpheres(l.agent.id) ??
                AnimalHitbox.spheres(l.agent.def,
                    l.agent.def.length * l.agent.size, l.agent.position,
                    l.agent.heading))
              (key: 'granja:${l.agent.id}', center: c, radius: r),
      ];

  /// Una flecha tocó el blanco [key] (de [arrowTargets]): muere al
  /// instante. true si era de la granja.
  bool arrowHit(String key, vm.Vector3 at) {
    if (!key.startsWith('granja:')) return false;
    final id = int.tryParse(key.substring(7));
    final l = id == null ? null : _wild?.live[id];
    if (l != null && !l.agent.dead) _hunt(l);
    return true;
  }

  // ── Cuerpos (§11) ──────────────────────────────────────────────────

  void _drawBodies(double dt) {
    final b = _bodies;
    if (b == null) return;
    b.begin();
    final cam = game.cameraPosition;
    // Los cercanos, con cuerpo de esqueleto (`fauna_por_planeta.md` §6).
    final skin = _skin ??= FaunaBodies(game.scene, game.flightWorld);
    final inputs = <FaunaInput>[];
    _wild?.draw(b, cam, shownOf: skin.shownOf, inputs: inputs);
    _pens?.draw(b, build(), cam, _age, shownOf: skin.shownOf, inputs: inputs);
    _drawCaught(b, cam, shownOf: skin.shownOf, inputs: inputs);
    skin.update(dt, inputs, cam);
    for (final d in _darts) {
      b.stick(d.position - d.direction * 0.09, d.position, 0.004, 0x8a6a44);
      b.ball(d.position - d.direction * 0.09, 0.008, 0xe9e2d0);
    }
    b.end();
  }

  final Map<AnimalKind, List<PartPose>> _caughtPoses = {};

  /// Lo atrapado en cada jaula, para el cuerpo de esqueleto.
  final Map<int, FaunaInput> _caughtInputs = {};

  /// Id de lo atrapado en la jaula para `FaunaBodies` (fuera de los
  /// corrales y de la fauna de granja).
  static const _cageIdBase = 2 << 24;

  /// Lo que cabe entero en la jaula (la gallina) va echado con su cuerpo
  /// de esqueleto (`fauna_por_planeta.md` §6); lo grande, achicado con el
  /// dibujo simple.
  static const _cageFits = 0.2;

  void _drawCaught(
    FarmBodies b,
    vm.Vector3 cam, {
    double Function(int id)? shownOf,
    List<FaunaInput>? inputs,
  }) {
    for (final c in _state.cages.values) {
      if (c.at.distanceTo(cam) > 40) continue;
      final sp = _cageCatch(c);
      if (sp == null) continue;
      final def = sp.def;
      var k = 1.0;
      if (inputs != null && def.length <= _cageFits) {
        final input = _caughtInputs[c.id];
        final mine = input != null && input.kind == def.kind
            ? input
            : _caughtInputs[c.id] = FaunaInput(_cageIdBase + c.id, def.kind);
        inputs.add(
          mine
            ..position.setFrom(c.at)
            ..heading.setFrom(_cageAxis(c))
            ..speed = 0
            ..gesture = BodyGesture.sleep
            ..fade = 1,
        );
        k = 1 - (shownOf?.call(mine.id) ?? 0);
        if (k <= 0.001) continue;
      }
      final poses = _caughtPoses.putIfAbsent(def.kind,
          () => [for (var i = 0; i < AnimalRig.count(def.kind); i++) PartPose()]);
      final len = math.min(def.length, 0.2);
      AnimalRig.pose(def,
          len: len,
          speed: 0,
          gait: 0,
          headDown: 0.3,
          alertness: 0,
          t: _clock + c.id,
          out: poses,
          sleep: 0.6);
      final up = c.at.normalized();
      b.frame(up, _cageAxis(c));
      b.body(poses, c.at + up * 0.02, def, k, 1);
    }
  }

  vm.Vector3 _cageAxis(CageState c) {
    final up = c.at.normalized();
    final ref = up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0);
    final x = up.cross(ref)..normalize();
    final yaw = (c.id * 2.399963) % (2 * math.pi);
    final z = x.cross(up)..normalize();
    return x * math.cos(yaw) + z * math.sin(yaw);
  }

  // ── Ayudantes del establo (§9) ─────────────────────────────────────

  /// Tus compañeras (las engancha la página).
  CompanionParty Function()? party;

  /// La base de tu establo y cómo dejar cosas en su cofre (la
  /// construcción, `construccion.md` §9).
  BuildBase? Function()? stableBase;
  void Function(int base, Map<String, int> items)? toChest;

  double _helpedUntil = -1;

  /// Vueltas trabajadas por compañera (semilla del genoma), para el
  /// vínculo: +1 cada 10.
  final Map<int, int> _trips = {};

  /// Agua para pescar cerca de cada base (null: no hay).
  final Map<int, FishWater?> _baseWater = {};

  /// Lo que sabe hacer [c]; «Minar» no, mientras siga en pausa
  /// ([Paused.helperMining]).
  static Set<FarmJob> jobsOf(Companion c) => HelperJobs.of(
        elements: c.species.elements,
        mount: c.species.mount,
        aquatic: c.species.aquatic,
        size: c.genome.size,
      )..removeWhere((j) => j == FarmJob.mine && Paused.helperMining);

  /// El equipo del ave (la construcción): la compañera de carga afuera
  /// suma casillas a las alforjas (§9.2).
  Gear? gear;

  void _updateCarrier() {
    final g = gear;
    if (g == null) return;
    final c = party?.call().out;
    g.carrier = c != null && jobsOf(c).contains(FarmJob.carry);
  }

  /// Bloques rotos con el pico llevando afuera a una que mina.
  int _dug = 0;

  /// El pico rompió un bloque (`picar.md`): con una compañera que mina
  /// afuera, uno de cada [HelperJobs.mineEvery] da uno más (§9.2).
  void dug(DigMaterial m, bool broke) {
    if (!broke) return;
    final c = party?.call().out;
    if (c == null || !jobsOf(c).contains(FarmJob.mine)) return;
    final item = DigRules.yieldOf(m);
    if (item == null) return;
    if (HelperJobs.mineBonus(++_dug)) camp.receive({item: 1});
  }

  // ── Tareas y viajes de trabajo (§9.2, §9.3) ───────────────────────

  /// La tarea de cada compañera (semilla del genoma → `HelperTask`); la
  /// de la gente va en el estado compartido.
  final Map<int, String> _tasks = {};

  /// Lo que va a hacer cada ayudante al llegar: `c:<semilla>` o
  /// `h:<id>` → tarea, base y celda (o corral).
  final Map<String, ({FarmJob job, int base, int? cell, int? pen})>
      _targets = {};

  /// Las compañeras del establo que se ven (lo da la construcción).
  Iterable<({Companion c, vm.Vector3 at})> Function()? helpersShown;

  FarmHandsView? _handsView;

  /// «¿Despedir?» pendiente (id de la persona); se olvida al alejarse.
  int? _firing;

  /// Lo que hace [c] del establo con su tarea.
  Set<FarmJob> _activeOf(Companion c) =>
      HelperJobs.active(jobsOf(c), _tasks[c.genome.seed] ?? HelperTask.all);

  /// Adónde va a trabajar [c] del establo (§9.3), o null: pasea.
  vm.Vector3? workPoint(Companion c) {
    final base = stableBase?.call();
    if (base == null) return null;
    final who = 'c:${c.genome.seed}';
    // Primero las estaciones (§9.7); si no hay, la huerta.
    final st = stationJobs == null
        ? null
        : _craft.point(who, c.name, c.genome.seed, base.id, _activeOf(c),
            mine: true);
    if (st != null) return st;
    return _pickWork(who, c.genome.seed, base, _activeOf(c));
  }

  /// La compañera [c] llegó a su trabajo: ahí pasa (§9.3).
  void helperOnWork(Companion c, vm.Vector3 at) {
    final who = 'c:${c.genome.seed}';
    if (_crafting?.crew.arrive(who) ?? false) return;
    _doWork(who, c.level, at);
  }

  /// Elige qué hacer en [base] con [jobs]: una estaca, una celda vacía
  /// con plan y semilla en el saco, una sembrada seca, una madura o la
  /// tranquera de un corral con productos. Cambia cada 20 s por [seed].
  vm.Vector3? _pickWork(String who, int seed, BuildBase base,
      Set<FarmJob> jobs) {
    _targets.remove(who);
    if (jobs.isEmpty) return null;
    final now = _age;
    final plots = _state.plotsOf(base.id);
    final sack = _state.sackOf(base.id);
    final work = <({FarmJob job, int? cell, int? pen})>[];
    if (jobs.contains(FarmJob.till)) {
      for (final k in _state.marksOf(base.id)) {
        work.add((job: FarmJob.till, cell: k, pen: null));
      }
    }
    for (final e in plots.entries) {
      final p = e.value;
      if (p.plant == null) {
        final plan = Plants.of(p.plan ?? '');
        if (jobs.contains(FarmJob.sow) &&
            plan != null &&
            (sack[plan.seed] ?? 0) > 0) {
          work.add((job: FarmJob.sow, cell: e.key, pen: null));
        }
      } else if (p.ripe(now)) {
        if (jobs.contains(FarmJob.cultivate)) {
          work.add((job: FarmJob.cultivate, cell: e.key, pen: null));
        }
      } else if (jobs.contains(FarmJob.water) && !p.wetAt(now)) {
        work.add((job: FarmJob.water, cell: e.key, pen: null));
      }
    }
    if (jobs.contains(FarmJob.carry)) {
      for (final e in _state.pens.entries) {
        if (e.value.base != base.id) continue;
        if (ProductRules.of(e.value.animals.values, now).isEmpty) continue;
        work.add((job: FarmJob.carry, cell: null, pen: e.key));
      }
    }
    if (work.isEmpty) return null;
    final pick = work[mixRoll(seed, (now / 20).floor(), 0x77) % work.length];
    _targets[who] = (job: pick.job, base: base.id, cell: pick.cell, pen: pick.pen);
    final cell = pick.cell;
    if (cell != null) {
      final (i, j) = PlotRules.unkey(cell);
      return _cell(base, i, j).at;
    }
    final piece = build().pieces[pick.pen];
    if (piece == null) return null;
    final g = PenRules.toBase(piece, 0, PenRules.half + 0.35);
    return base.frame.toWorld(g.x, g.z, piece.h);
  }

  /// Hace el trabajo elegido para [who] (nivel [level]): un pedido
  /// `ayudar` con solo esa celda o ese corral, y lo que se ve.
  void _doWork(String who, int level, vm.Vector3 at) {
    final t = _targets.remove(who);
    if (t == null) return;
    final base = build().bases[t.base];
    if (base == null || base.center.distanceTo(_pos) > StableHelp.awakeReach) {
      return;
    }
    final needsChest = t.job == FarmJob.cultivate || t.job == FarmJob.carry;
    if (needsChest && !_chestRoom(t.base)) return;
    final req = <String, Object?>{'k': 'ayudar', 'b': t.base};
    switch (t.job) {
      case FarmJob.till:
        req['arar'] = 1;
      case FarmJob.sow:
        req['sembrar'] = true;
      case FarmJob.water:
        req['regar'] = true;
      case FarmJob.cultivate:
        req['cultivar'] = math.max(1, level);
      case FarmJob.carry:
        req['cargar'] = true;
        req['pen'] = t.pen;
      case FarmJob.mine ||
            FarmJob.fish ||
            FarmJob.bench ||
            FarmJob.smelt ||
            FarmJob.forge ||
            FarmJob.chop ||
            FarmJob.haul ||
            FarmJob.weave:
        return;
    }
    final cell = t.cell;
    if (cell != null) req['solo'] = [cell];
    _request(req);
    if (cell != null) {
      final (i, j) = PlotRules.unkey(cell);
      if (t.job == FarmJob.water) {
        _splash(base, [(i, j)]);
      } else {
        _dust(base, [(i, j)]);
      }
    }
  }

  bool _chestRoom(int base) =>
      build().chestsOf(base).any((c) => c.$2.roomFor('huevo') > 0);

  /// Gotas de la regadera (o de la ayudante que riega).
  void _splash(BuildBase b, List<(int, int)> cells) {
    final ps = camp.campView?.particles;
    if (ps == null) return;
    for (final (i, j) in cells.take(9)) {
      final c = _cell(b, i, j);
      ps.chips(c.at + c.up * 0.05, c.x.normalized(), c.up,
          color: vm.Vector3(0.55, 0.75, 0.95));
    }
  }

  // ── Fabricar en las estaciones (§9.7) ──────────────────────────────

  FarmCrafting? _crafting;
  FarmCrafting get _craft => _crafting ??= FarmCrafting(game.scene, build)
    ..crew.jobs = stationJobs
    ..crew.request = stationRequest;

  /// Las estaciones con trabajo de una base (`estaciones.md` §4.1) y cómo
  /// mandarles `est_atender`. Las engancha la página con Recursos.
  Iterable<StationJob> Function(int base)? stationJobs;
  void Function(Map<String, Object?> req)? stationRequest;

  /// La estación [station] terminó una unidad y la dejó en [chest]
  /// (`est_hecho`): la ayudante que la atendía lleva el bulto.
  void stationDone(int station, int? chest) =>
      _crafting?.crew.done(station, chest);

  double _remoteT = 0;

  /// Quién se ve y dónde (criaturas y gente), con su clave de viaje.
  Iterable<({String who, vm.Vector3 at})> _shownHelpers() sync* {
    for (final s in helpersShown?.call() ??
        const <({Companion c, vm.Vector3 at})>[]) {
      yield (who: 'c:${s.c.genome.seed}', at: s.at);
    }
    for (final s
        in _handsView?.shown ?? const <({FarmHand h, vm.Vector3 at})>[]) {
      // Desde los pies a la cintura, como el centro de una criatura.
      yield (who: 'h:${s.h.id}', at: s.at + s.at.normalized() * 0.28);
    }
  }

  void _updateCrafting(double dt) {
    if (stationJobs == null) return;
    final c = _craft
      ..crew.jobs = stationJobs
      ..crew.request = stationRequest;
    final shown = _shownHelpers().toList();
    c.update(dt, shown);
    _remoteT -= dt;
    if (_remoteT > 0) return;
    _remoteT = CraftTrips.rethink;
    // Las que no pasean atienden desde el establo (§9.7).
    final walking = {for (final s in shown) s.who};
    final helpers = <({String who, int seed, int base, Set<FarmJob> jobs})>[];
    final p = party?.call();
    final base = stableBase?.call();
    // Antes de soltar a las de una base que se durmió: quién atendía.
    _sleepWake({
      ?base?.id,
      for (final h in _state.hands.values)
        if (h.who == _me) h.base,
    });
    if (p != null &&
        base != null &&
        base.center.distanceTo(_pos) <= StableHelp.awakeReach) {
      for (final comp in p.stable.take(HelperJobs.maxPerBase)) {
        final who = 'c:${comp.genome.seed}';
        if (walking.contains(who)) continue;
        helpers.add((who: who, seed: comp.genome.seed, base: base.id,
            jobs: _activeOf(comp)));
      }
    }
    for (final h in _state.hands.values) {
      final who = 'h:${h.id}';
      if (h.who != _me || walking.contains(who)) continue;
      final b = build().bases[h.base];
      if (b == null || b.center.distanceTo(_pos) > StableHelp.awakeReach) {
        continue;
      }
      helpers.add((who: who, seed: h.id * 31 + 7, base: h.base, jobs: h.jobs));
    }
    c.crew.syncRemote(helpers);
  }

  // ── La base dormida (`progresion_y_automatizacion.md` §4.4) ─────────

  /// Las bases mías que se durmieron: desde cuándo (tiempo del mundo) y
  /// quién atendía cada puesto.
  final Map<int, ({double at, Map<int, PostCrew> crew})> _asleep = {};

  /// Quién atiende los puestos de una base y la cuenta al despertar. Los
  /// engancha la página con Recursos.
  Map<int, PostCrew> Function(int base)? stationCrew;
  void Function(int base, double seconds, Map<int, PostCrew> crew)?
      stationCatchUp;

  void _sleepWake(Set<int> bases) {
    for (final id in bases) {
      final b = build().bases[id];
      if (b == null) continue;
      final awake = b.center.distanceTo(_pos) <= StableHelp.awakeReach;
      final z = _asleep[id];
      if (!awake && z == null) {
        _asleep[id] = (at: _age, crew: stationCrew?.call(id) ?? const {});
      } else if (awake && z != null) {
        _asleep.remove(id);
        stationCatchUp?.call(id, _age - z.at, z.crew);
      }
    }
  }

  /// Los cartelitos de quién fabrica qué (§9.7).
  List<NameTag> craftTags() =>
      _crafting?.tags(_shownHelpers(), game.cameraPosition) ?? const [];

  // ── Gente contratada (§9.4) ────────────────────────────────────────

  /// El hacha de la leñera donde trabaja [h] (si la tomó) y si está
  /// leñando (`progresion_y_automatizacion.md` §4.1).
  ({String axe, bool chopping})? _handTool(FarmHand h) {
    final t = _crafting?.crew.tripOf('h:${h.id}');
    if (t == null || t.kind != CraftStation.woodpile) return null;
    final axe = stationAxe?.call(t.station);
    if (axe == null) return null;
    return (axe: axe, chopping: t.attending);
  }

  /// El hacha que tiene la leñera [station] (null: ninguna). La engancha
  /// la página con Recursos.
  String? Function(int station)? stationAxe;

  /// La casa de [h]: el centro de su base.
  vm.Vector3 _handHome(FarmHand h) =>
      build().bases[h.base]?.center ?? vm.Vector3.zero();

  void _updateHands(double dt) {
    if (_state.hands.isEmpty && _handsView == null) return;
    final v = _handsView ??=
        FarmHandsView(game.scene, (p) {
      final d = p.normalized();
      return d * game.flightWorld.floorRadius(d);
    });
    final b = build();
    v.tool = _handTool;
    v.update(
      dt,
      HelperJobs.animated(
        [
          for (final h in _state.hands.values)
            if (b.bases.containsKey(h.base)) h,
        ],
        (h) => _handHome(h).distanceTo(game.cameraPosition),
        helpersShown?.call().length ?? 0,
      ),
      game.cameraPosition,
      home: _handHome,
      work: (h) {
        final base = b.bases[h.base];
        if (base == null) return null;
        final st = stationJobs == null
            ? null
            : _craft.point('h:${h.id}', h.name, h.id * 31 + 7, base.id,
                h.jobs, mine: h.who == _me);
        if (st != null) return st;
        return _pickWork('h:${h.id}', h.id * 31 + 7, base, h.jobs);
      },
      onWork: (h, at) {
        if (_crafting?.crew.arrive('h:${h.id}') ?? false) return;
        // La hace trabajar la PC de quien la contrató (§9.6).
        if (h.who != _me) {
          _targets.remove('h:${h.id}');
          return;
        }
        _doWork('h:${h.id}', HelperJobs.peopleLevel, at);
      },
      night: camp.nightFactor > 0.5,
    );
    final f = _firing;
    if (f != null) {
      final h = _state.hands[f];
      if (h == null || _handHome(h).distanceTo(_pos) > 30) _firing = null;
    }
  }

  /// E mirando a una ayudante: pasa a la tarea siguiente (§9.2).
  Iterable<InteractOffer> _helperOffers() sync* {
    if (game.localState.mounted) return;
    final shown = helpersShown?.call() ?? const [];
    for (final s in shown) {
      if (s.at.distanceTo(_pos) > 2.5) continue;
      final c = s.c, seed = c.genome.seed;
      final task = _tasks[seed] ?? HelperTask.all;
      final name = c.name.isEmpty ? c.species.name : c.name;
      yield InteractOffer(
        key: 'granja-ayudante:$seed',
        point: s.at + s.at.normalized() * (0.1 + 0.2 * c.genome.size),
        radius: 0.15 + 0.2 * c.genome.size,
        reach: 1.5,
        label: 'E  $name: ${HelperJobs.label(task)} · cambiar tarea',
        name: name,
        act: () {
          final next = HelperJobs.next(jobsOf(c), task);
          if (next == HelperTask.all) {
            _tasks.remove(seed);
          } else {
            _tasks[seed] = next;
          }
          _targets.remove('c:$seed');
          _savePlayer();
          camp.say('$name ahora: ${HelperJobs.label(next)}');
          return true;
        },
      );
    }
    for (final s in _handsView?.shown ?? const <({FarmHand h, vm.Vector3 at})>[]) {
      if (s.at.distanceTo(_pos) > 2.5) continue;
      final h = s.h;
      final task = _firing == h.id ? HelperJobs.fire : h.task;
      yield InteractOffer(
        key: 'granja-peon:${h.id}',
        point: s.at + s.at.normalized() * 0.28,
        radius: 0.22,
        reach: 1.5,
        label: task == HelperJobs.fire
            ? 'E  Despedir a ${h.name}'
            : 'E  ${h.name}: ${HelperJobs.label(task)} · cambiar tarea',
        name: h.name,
        act: () {
          if (task == HelperJobs.fire) {
            _firing = null;
            _request({'k': 'despedir', 'h': h.id});
            camp.say('${h.name} vuelve a su aldea');
            return true;
          }
          final next = HelperJobs.next(h.skills, task, canFire: true);
          if (next == HelperJobs.fire) {
            _firing = h.id;
            camp.say('${h.name}: ¿despedir? (E otra vez)');
            return true;
          }
          _request({'k': 'tarea', 'h': h.id, 'ta': next});
          camp.say('${h.name} ahora: ${HelperJobs.label(next)}');
          return true;
        },
      );
    }
  }

  /// La opción de contratar al hablar con un vecino (§9.4). La engancha
  /// la página en `VillageController.extraOptions`.
  List<({String label, String? Function() run})> hireOptions(
      Village v, Villager p, int friendship) {
    if (p.role != VillagerRole.neighbor) return const [];
    if (_state.recommended(p.id)) return const [];
    const label = 'Contratar a un pariente para tu base (azada y regadera)';
    return [
      (
        label: label,
        run: () {
          if (friendship < 30) return 'Todavía no te conoce tanto (amistad 30)';
          final base = _nearestBase();
          if (base == null) return 'Primero funda una base';
          if (_state.handsAt(base.id).length >= HelperJobs.peoplePerBase) {
            return 'En ${base.name} ya trabajan ${HelperJobs.peoplePerBase}';
          }
          final inv = camp.inventory;
          if (inv.count(FarmItems.azada) < 1 ||
              inv.count(FarmItems.regadera) < 1) {
            return 'Necesita una azada y una regadera para trabajar';
          }
          final name =
              NameGen(Culture.of(v.culture), p.id.hashCode * 31 + 17).name();
          const kin = ['mi sobrina', 'mi sobrino', 'mi prima', 'mi hijo'];
          final who = kin[p.id.hashCode.abs() % kin.length];
          _request({
            'k': 'contratar',
            'b': base.id,
            'n': name,
            'co': p.tint,
            'de': p.id,
            'o': {FarmItems.azada: 1, FarmItems.regadera: 1},
          });
          return 'Mira, $who $name busca trabajo. Va a ${base.name}.';
        },
      ),
    ];
  }

  /// Lechos puestos dentro de [base] (`aldeas_y_liga.md` §15.3).
  int _bedsIn(int base) {
    final b = build();
    var n = 0;
    for (final p in camp.placed) {
      if (p.type == Items.lecho && b.baseAt(p.position)?.id == base) n++;
    }
    return n;
  }

  /// El oficio de la granja para el de la aldea (§9.7).
  static HandTrade tradeOf(RecruitCraft c) => switch (c) {
        RecruitCraft.farmer => HandTrade.campo,
        RecruitCraft.smith => HandTrade.herreria,
        RecruitCraft.weaver => HandTrade.tejido,
        RecruitCraft.carpenter => HandTrade.carpinteria,
      };

  /// Si [r] se puede mudar a tu base (`aldeas_y_liga.md` §15.3): null, o
  /// el motivo. Lo engancha la página en `VillageController.recruitCheck`.
  String? recruitCheck(Recruit r) {
    if (_state.moved(r.villagerId)) return '${r.name} ya vive en una base';
    final base = _recruitBase();
    if (base == null) {
      return 'Primero funda una base: pon la primera pieza con el martillo';
    }
    if (_state.handsAt(base.id).length >= HelperJobs.peoplePerBase) {
      return 'En ${base.name} ya viven ${HelperJobs.peoplePerBase}: '
          'despide a alguien o funda otra base';
    }
    if (_authority.freeBeds(base.id) <= 0) {
      return 'Necesita un lecho libre en ${base.name}: '
          'fabrica un lecho y ponlo dentro de la base';
    }
    return null;
  }

  /// Adónde se muda quien reclutas (§15.3): la base más cercana con
  /// lugar y lecho libre, por lejos que esté la aldea; si ninguna tiene,
  /// la más cercana (para decir qué le falta). Antes solo miraba las
  /// bases a ≤ 2 000 u y, desde una aldea lejana, decía «Primero funda
  /// una base» aunque tuvieras una.
  BuildBase? _recruitBase() {
    BuildBase? ready, any;
    var dr = double.infinity, da = double.infinity;
    for (final b in build().bases.values) {
      final x = b.center.distanceTo(_pos);
      if (x < da) {
        da = x;
        any = b;
      }
      final roomy =
          _state.handsAt(b.id).length < HelperJobs.peoplePerBase &&
              _authority.freeBeds(b.id) > 0;
      if (roomy && x < dr) {
        dr = x;
        ready = b;
      }
    }
    return ready ?? any;
  }

  /// La muda de [r] a tu base (§15.3): un pedido `contratar` con su
  /// oficio y su aspecto. Devuelve el texto del panel.
  String recruitMove(Recruit r) {
    final base = _recruitBase();
    if (base == null) return 'Primero funda una base';
    _request({
      'k': 'contratar',
      'b': base.id,
      'n': r.name,
      'co': r.tint,
      'de': r.villagerId,
      'of': tradeOf(r.craft).name,
      'pi': r.skin,
      'al': r.tall,
      'an': r.wide,
      'ald': r.villageName,
    });
    return 'Se muda a ${base.name}';
  }

  // ── Pruebas (`--prueba-puestos`, `progresion_y_automatizacion.md` §4) ─

  /// Contrata a [name] con [trade] en [base] y le da la tarea [task].
  FarmHand? probeHire(
      int base, String name, HandTrade trade, int tint, String task) {
    final from = 'prueba:$name';
    if (!_state.hands.values.any((h) => h.from == from)) {
      _request({
        'k': 'contratar',
        'b': base,
        'n': name,
        'co': tint,
        'de': from,
        'of': trade.name,
      });
    }
    final h = _state.hands.values.where((h) => h.from == from).firstOrNull;
    if (h != null && h.task != task) {
      _request({'k': 'tarea', 'h': h.id, 'ta': task});
    }
    return h;
  }

  /// La tarea de la criatura de semilla [seed] (como con E).
  void probeTask(int seed, String task) => _tasks[seed] = task;

  /// Quién se ve trabajando y dónde (criaturas y gente).
  Iterable<({String who, vm.Vector3 at})> get probeShown => _shownHelpers();

  /// El viaje de estación de [who]: la estación y si la atiende.
  ({int station, bool attending})? probeTrip(String who) {
    final t = _crafting?.crew.tripOf(who);
    if (t != null) return (station: t.station, attending: t.attending);
    final r = _crafting?.crew.remote[who];
    return r == null ? null : (station: r, attending: true);
  }

  /// La gente contratada que se ve ahora y dónde está (las pruebas).
  Iterable<({FarmHand h, vm.Vector3 at})> get handsShown =>
      _handsView?.shown ?? const [];

  /// Ya vive en una base (la aldea no la dibuja).
  bool isRecruited(String villagerId) => _state.moved(villagerId);

  /// La base más cercana a ti (≤ 2 000 u), o la del establo.
  BuildBase? _nearestBase() {
    BuildBase? best;
    var d = StableHelp.awakeReach;
    for (final b in build().bases.values) {
      final x = b.center.distanceTo(_pos);
      if (x < d) {
        d = x;
        best = b;
      }
    }
    return best ?? stableBase?.call();
  }

  /// Afuera contigo: la que pesca alarga la ventana de clavar (§9.2).
  double fishingScale() {
    final c = party?.call().out;
    if (c == null || !jobsOf(c).contains(FarmJob.fish)) return 1;
    return 1 + HelperJobs.fishingBonus;
  }

  void _updateHelpers() {
    final p = party?.call();
    final now = _age;
    if (_helpedUntil < 0) _helpedUntil = now;
    final trips = StableHelp.tripsBetween(_helpedUntil, now);
    if (trips <= 0) return;
    _helpedUntil = now;
    final n = math.min(trips, 5);
    // Las compañeras del establo, en la base del establo.
    final base = stableBase?.call();
    if (p != null && base != null && p.stable.isNotEmpty &&
        base.center.distanceTo(_pos) <= StableHelp.awakeReach) {
      final mine = p.stable
          .take(HelperJobs.maxPerBase - _state.handsAt(base.id).length)
          .toList();
      _work(base, n, [
        for (final c in mine)
          (seed: c.genome.seed, level: c.level, hearts: c.hearts,
              jobs: _activeOf(c), bond: c),
      ]);
    }
    // La gente que contraté, en su base (§9.6).
    final byBase = <int, List<FarmHand>>{};
    for (final h in _state.hands.values) {
      if (h.who == _me) byBase.putIfAbsent(h.base, () => []).add(h);
    }
    for (final e in byBase.entries) {
      final b = build().bases[e.key];
      if (b == null || b.center.distanceTo(_pos) > StableHelp.awakeReach) {
        continue;
      }
      _work(b, n, [
        for (final h in e.value)
          (seed: h.id * 7919, level: HelperJobs.peopleLevel, hearts: 0,
              jobs: h.jobs, bond: null),
      ]);
    }
  }

  /// [n] vueltas de 120 s de [who] en [base] (§9.3): Minar y Pescar al
  /// cofre; lo de la huerta y los corrales, un pedido `ayudar`.
  void _work(BuildBase base, int n,
      List<({int seed, int level, int hearts, Set<FarmJob> jobs, Companion? bond})>
          who) {
    final now = _age;
    final items = <String, int>{};
    var water = false, carry = false, sow = false;
    var grow = 0, till = 0;
    final night = camp.nightFactor > 0.5;
    final pond = _waterNear(base);
    final slot = (now / StableHelp.interval).floor();
    for (final w in who) {
      final jobs = w.jobs;
      for (var k = 0; k < n; k++) {
        final roll = mixRoll(w.seed, slot - k, 0x6a7a);
        void add(Map<String, int> m) {
          for (final e in m.entries) {
            items[e.key] = (items[e.key] ?? 0) + e.value;
          }
        }

        if (jobs.contains(FarmJob.mine)) {
          add(HelperJobs.mineTrip(w.level, w.hearts, roll));
        }
        if (jobs.contains(FarmJob.fish)) {
          add(HelperJobs.fishTrip(pond, w.level, roll, night: night));
        }
      }
      if (jobs.contains(FarmJob.water)) water = true;
      if (jobs.contains(FarmJob.carry)) carry = true;
      if (jobs.contains(FarmJob.sow)) sow = true;
      if (jobs.contains(FarmJob.till)) till += HelperJobs.tillPerTrip * n;
      if (jobs.contains(FarmJob.cultivate)) grow = math.max(grow, w.level);
      // Vínculo por trabajar (+1 cada 10 vueltas; nunca baja).
      final c = w.bond;
      if (c != null && jobs.isNotEmpty) {
        final before = _trips[w.seed] ?? 0;
        _trips[w.seed] = before + n;
        final bond = HelperJobs.bondFrom(before, before + n);
        if (bond > 0) c.bond = math.min(100.0, c.bond + bond);
      }
    }
    _savePlayer();
    if (items.isNotEmpty) toChest?.call(base.id, items);
    // Cosechar y cuidar solo si hay cofre con lugar adonde llevarlo.
    if (!_chestRoom(base.id)) {
      grow = 0;
      carry = false;
    }
    if (!water && grow == 0 && !carry && !sow && till == 0) return;
    _request({
      'k': 'ayudar',
      'b': base.id,
      'regar': water,
      'cultivar': grow,
      'cargar': carry,
      if (sow) 'sembrar': true,
      if (till > 0) 'arar': till,
    });
  }

  /// El agua más cercana a ≤ 30 u del centro de [b] (para pescar), una
  /// vez por base.
  FishWater? _waterNear(BuildBase b) {
    if (_baseWater.containsKey(b.id)) return _baseWater[b.id];
    final w = game.flightWorld;
    FishWater? got;
    final f = b.frame;
    for (final r in [8.0, 16.0, 24.0, HelperJobs.fishReach]) {
      for (var k = 0; k < 16 && got == null; k++) {
        final a = k * math.pi / 8;
        final d = f.toWorld(math.cos(a) * r, math.sin(a) * r).normalized();
        if (!w.isWater(d)) continue;
        got = FishCatalog.waterOf(
            surfaceAboveSea: 0, depth: w.seaRadius - w.floorRadius(d));
      }
      if (got != null) break;
    }
    return _baseWater[b.id] = got;
  }

  // ── La hierba sobre lo arado (§4.2) ────────────────────────────────

  bool Function(vm.Vector3)? _grassPrev;
  late final bool Function(vm.Vector3) _grassHook = _grassHidden;
  int _grassKey = -1;

  /// Encadena la granja al escondite de teselas de hierba (lo usa también
  /// el pico): sobre la tierra arada no crece pasto. Se mira de nuevo solo
  /// cuando cambia lo arado.
  void _hookGrass() {
    final g = game.grassTiles;
    if (g == null) return;
    var dirty = false;
    if (!identical(g.hiddenAt, _grassHook)) {
      _grassPrev = g.hiddenAt;
      g.hiddenAt = _grassHook;
      dirty = true;
    }
    final key = Object.hashAll([
      for (final e in _state.plots.entries) Object.hash(e.key, e.value.length),
    ]);
    if (key != _grassKey) {
      _grassKey = key;
      dirty = true;
    }
    if (dirty) g.refreshHidden();
  }

  /// Guardia del pico (`picar.md`, §4.2): hay una celda arada a ≤
  /// [reach] de [center] (en el plano de la base).
  bool plotNear(vm.Vector3 center, double reach) {
    if (_addingSoil || _state.plots.isEmpty) return false;
    final b = build();
    for (final e in _state.plots.entries) {
      final base = b.bases[e.key];
      if (base == null || e.value.isEmpty) continue;
      if (base.center.distanceTo(center) > 60) continue;
      final l = base.frame.toLocal(center);
      if (PlotRules.near(e.value.keys, l.x, l.z, reach)) return true;
    }
    return false;
  }

  bool _grassHidden(vm.Vector3 center) {
    if (_grassPrev?.call(center) ?? false) return true;
    if (_state.plots.isEmpty) return false;
    final b = build();
    for (final e in _state.plots.entries) {
      final base = b.bases[e.key];
      if (base == null) continue;
      if (base.center.distanceTo(center) > 40) continue;
      final l = base.frame.toLocal(center);
      if (PlotRules.coversTile(e.value.keys, l.x, l.z)) return true;
    }
    return false;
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
    if (rain(_pos) >= PlotRules.rainMin && _can < _canMax) {
      _can = _canMax;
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
    for (final entry in _state.plots.entries) {
      final base = b.bases[entry.key];
      if (base == null || entry.value.isEmpty) continue;
      if (base.center.distanceTo(cam) > _drawRange) continue;
      final key = ('borde', base.id, _state.revision);
      keep.add(key);
      if (_shown.containsKey(key)) continue;
      final recs = _borderRecords(base, entry.value.keys);
      final born = _shown.putIfAbsent(key, () => v.clock - 10);
      v.put(key, recs, recs.length ~/ _stride,
          shadow: base.center.distanceTo(cam) < _shadowRange, born: born);
    }
    for (final entry in _state.marks.entries) {
      final base = b.bases[entry.key];
      if (base == null || base.center.distanceTo(cam) > _drawRange) continue;
      final shadow = base.center.distanceTo(cam) < _shadowRange;
      for (final k in entry.value) {
        final key = ('estaca', base.id, k);
        keep.add(key);
        final (i, j) = PlotRules.unkey(k);
        final rec = _record(_cell(base, i, j), 1, FarmView.stake,
            yaw: (k * 1.7) % 6.28);
        final born = _shown.putIfAbsent(key, () => v.clock);
        v.put(key, rec, 1, shadow: shadow, born: born);
      }
    }
    for (final c in _state.cages.values) {
      if (c.at.distanceTo(cam) > _drawRange) continue;
      final key = ('jaula', c.id);
      keep.add(key);
      final up = c.at.normalized();
      final x = _cageAxis(c);
      final z = x.cross(up)..normalize();
      final rec = _record((at: c.at, x: x, up: up, z: z, ground: true), 1,
          FarmView.cage);
      final born = _shown.putIfAbsent(key, () => v.clock);
      v.put(key, rec, 1, shadow: c.at.distanceTo(cam) < _shadowRange,
          born: born);
    }
    for (final k in _shown.keys.toList()) {
      if (!keep.contains(k)) {
        v.remove(k);
        _shown.remove(k);
      }
    }
  }

  static const _stride = 32;

  /// El marco del lado [e] del borde (§4.7): en el suelo del medio del
  /// lado, con x a lo largo del lado.
  CellFrame _edgeFrame(BuildBase base, BedEdge e) {
    final c = _cell(base, e.i, e.j);
    const h = BaseRules.cell / 2;
    final at = c.at + c.x * (e.dx * h) + c.z * (e.dz * h);
    return e.dx != 0
        ? (at: at, x: c.z, up: c.up, z: -c.x, ground: c.ground)
        : (at: at, x: c.x, up: c.up, z: c.z, ground: c.ground);
  }

  Float32List _borderRecords(BuildBase base, Iterable<int> cells) {
    final edges = BedBorder.of(cells).fence;
    final all = Float32List(edges.length * _stride);
    for (var k = 0; k < edges.length; k++) {
      all.setAll(
          k * _stride, _record(_edgeFrame(base, edges[k]), 1, FarmView.border));
    }
    return all;
  }

  /// Las cápsulas del borde de la huerta de las bases a ≤ 60 u (§4.7),
  /// rearmadas cuando cambia la huerta.
  int _borderRev = -1;
  final Set<int> _borderBases = {};

  void _syncBorderSolids() {
    final b = build();
    final near = <int>{
      for (final e in _state.plots.entries)
        if (e.value.isNotEmpty &&
            (b.bases[e.key]?.center.distanceTo(_pos) ?? 1e9) < 60)
          e.key,
    };
    if (_borderRev == _state.revision && near.length == _borderBases.length &&
        near.containsAll(_borderBases)) {
      return;
    }
    _borderRev = _state.revision;
    final w = game.flightWorld;
    for (final id in _borderBases.difference(near)) {
      w.obstacles.remove(('granja', 'borde', id));
    }
    _borderBases
      ..clear()
      ..addAll(near);
    for (final id in near) {
      final base = b.bases[id]!;
      w.obstacles.put(
          ('granja', 'borde', id),
          BedBorder.solids(_state.plots[id]!.keys, (e) {
            final f = _edgeFrame(base, e);
            return (at: f.at, along: f.x, up: f.up);
          }));
    }
  }

  Float32List _plotRecords(BuildBase b, int i, int j, PlotState p, double now) {
    final c = _cell(b, i, j);
    final out = <Float32List>[];
    final wet = p.wetAt(now);
    out.add(_record(c, 1, FarmView.soil,
        tint: wet ? FarmMeshes.wetTint : vm.Vector3(1, 1, 1)));
    final def = p.def;
    if (def != null) {
      final g = p.growth(now);
      // Cada celda gira la planta distinto (por su clave): no se ven
      // todas iguales.
      final yaw = (PlotRules.key(i, j) * 2.399963) % (2 * math.pi);
      final leaves = (0.25 + 0.75 * g) * 1.5;
      const soil = FarmMeshes.soilTop;
      out.add(_record(c, leaves, FarmView.leaves, yaw: yaw, lift: soil));
      if (g > 0.5) {
        final k = ((g - 0.5) / 0.5).clamp(0.05, 1.0);
        final col = def.color;
        out.add(_record(c, leaves * k, FarmView.fruit,
            yaw: yaw,
            lift: soil + 0.12 * leaves * (1 - k),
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
      case 'estacar':
        camp.say('Aquí no va una estaca (huerta llena o algo construido)');
      case 'saco':
        camp.say('El saco de esa semilla está lleno');
      case 'contratar':
        camp.say('No se pudo contratar');
      case 'armar':
        camp.say('Ya hay ${CageRules.maxPerWorld} jaulas en este mundo');
      case 'soltar':
        camp.say('No se pudo soltar aquí');
      case 'alimentar':
        camp.say('Ahora no quiere comer');
      case 'encerrar':
        _asked.remove((r['i'] as num?)?.toInt());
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
    if (c['k'] == 'ida') {
      _wild?.remove((c['i'] as num).toInt(), dies: c['m'] == 'cazar');
    }
    if (c['k'] == 'comida' && c['j'] == _me) {
      camp.say(c['cr'] != null ? '¡Nació una cría!' : _fedText(c));
    }
    if (c['k'] == 'entra' && c['g'] != null) {
      final g = (c['g'] as num).toInt();
      _wild?.remove(g);
      _asked.remove(g);
      if (c['j'] == _me) camp.say('¡Al corral!');
    }
    if (fx.spent.isNotEmpty) camp.spend(fx.spent);
    // Faenado: se desvanece y el botín cae donde estaba.
    if (c['k'] == 'faenado' && fx.gained.isNotEmpty) {
      final body = _pens?.bodies[(c['pen'] as num).toInt()]
          ?[(c['a'] as num).toInt()];
      final at = body?.at ?? _pos;
      camp.dropLoot(fx.gained, at, seed: (c['a'] as num).toInt());
      camp.say([
        for (final e in fx.gained.entries)
          '${Items.of(e.key).name} ×${e.value}',
      ].join(', '));
      return;
    }
    final chest = toChest;
    if (c['k'] == 'ayudado' && fx.gained.isNotEmpty && chest != null) {
      chest((c['b'] as num).toInt(), fx.gained);
      return;
    }
    // Cazado: el botín cae donde murió (dueño, 2026-12-13), no a la
    // mochila.
    if (c['k'] == 'ida' &&
        c['m'] == 'cazar' &&
        fx.gained.isNotEmpty &&
        c['p'] is List &&
        (c['p'] as List).length == 3) {
      final p = c['p'] as List;
      final body = vm.Vector3((p[0] as num).toDouble(),
          (p[1] as num).toDouble(), (p[2] as num).toDouble());
      camp.dropLoot(fx.gained, body, seed: (c['i'] as num).toInt());
      camp.say([
        for (final e in fx.gained.entries)
          '${Items.of(e.key).name} ×${e.value}',
      ].join(', '));
      return;
    }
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

enum _Tool { hoe, seed, can, bucket }
