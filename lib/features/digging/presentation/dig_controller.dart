import 'dart:io';
import '../../../core/gpu/pooled_geometry.dart';
import '../../../core/perf/mem_log.dart';
import 'dart:math' as math;
import 'dart:typed_data';
import 'dart:ui' show FrameTiming;

import 'package:flutter/foundation.dart';
import 'package:flutter/scheduler.dart' show SchedulerBinding;
import 'package:flutter_scene/scene.dart' hide ParticleSystem;
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../../core/perf/sub_laps.dart';
import '../../audio/domain/sfx_rules.dart' show SfxKind;
import '../../audio/presentation/game_sounds.dart';
import '../../camp/data/camp_store.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../combat/presentation/combat_controller.dart';
import '../../coop/domain/world_owner.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../mount/data/mesh_arrays.dart';
import '../../mount/domain/ride.dart' show BirdStatus;
import '../../planet/domain/biome.dart';
import '../../planet/presentation/planet_renderer.dart';
import '../../player/domain/traveler_body.dart';
import '../../resources/data/cave_glow.dart';
import '../../resources/data/small_node_field.dart';
import '../../resources/domain/resource_nodes.dart';
import '../../resources/domain/night_glow.dart';
import '../../resources/presentation/particles.dart';
import '../../scenery/domain/scenery_presence.dart';
import '../../scenery/presentation/scenery_renderer.dart';
import '../../stations/domain/metal_items.dart' show ToolPower;
import '../../stations/domain/tool_tiers.dart';
import '../../weather/presentation/shelter_uniforms.dart';
import '../../world/presentation/world_game.dart';
import '../data/cave_v3_switch.dart';
import '../../../core/workers/worker_pool.dart';
import '../data/dig_workers.dart';
import '../data/cavern_meshes.dart';
import '../data/dig_base.dart';
import '../data/dig_cave_job.dart';
import '../data/dig_chunk_mesher.dart';
import '../data/dig_meshes.dart';
import '../domain/cave_field.dart';
import '../domain/cave_network.dart';
import '../domain/cave_ramp.dart';
import '../domain/cave_world_v3.dart';
import '../domain/cavern_decor.dart';
import '../domain/dig_caves.dart';
import '../domain/op_cells.dart';
import '../domain/dig_materials.dart';
import '../domain/dig_ops.dart';
import '../domain/dig_ores.dart';
import '../domain/voxel_grid.dart';
import 'cavern_view.dart';

part 'cave_mouths_photo_run.dart';
part 'cave_network_photo_run.dart';
part 'cave_v2_photo_run.dart';
part 'cavern_photo_run.dart';
part 'dig_probe_run.dart';
part 'hole_camera_photo_run.dart';
part 'hole_watch.dart';

/// Lo que devuelve [DigController.raycast]: el punto de la superficie que
/// miras y si es suelo de agua.
typedef DigHit = ({vm.Vector3 point, bool wet});

/// Las celdas de 0,15 u vistas desde la densidad (`picar.md` §6, §9):
/// para el agua de celdas (`water.md` §12).
class DigCells {
  DigCells(this._at);
  final DigMaterial? Function(int cell) _at;

  /// El material de la celda [cell] si difiere del natural (aire:
  /// cavado), o null.
  DigMaterial? at(int cell) => _at(cell);
}

/// Picar y rearmar al estilo Astroneer (`picar.md`): el pico resta
/// esferas de la densidad del suelo, el material en la mano las suma y
/// Mayús + clic aplana. Donde hay operaciones, el trozo de 2,4 u se
/// re-malla en un isolate con el material del terreno y el parche de
/// alturas se hunde debajo (`TerrainRenderer.setSinks`). Se guardan y se
/// comparten las operaciones, en el orden que pone el anfitrión.
///
/// API (`picar.md` §9): [raycast], [digAt], [addAt], [flattenAt],
/// [materialAt], [edits], [onDig], [cellListeners] y [wantChunks].
class DigController {
  DigController(this.game, this.coop, this.camp, {CampStore? store})
      : _store = store ?? CampStore() {
    MemLog.size('secciones', () => _secs.length);
    MemLog.size('lotesDeshechos', () => lotesDeshechos);
    MemLog.size('golpesAuto', () => autoStrikes);
    MemLog.size('poolVivoMB', () => PooledGeometry.pool.liveBytes >> 20);
    MemLog.size('poolLibreMB', () => PooledGeometry.pool.freeBytes >> 20);
    MemLog.size('poolCreados', () => PooledGeometry.pool.created);
    MemLog.size('poolReusados', () => PooledGeometry.pool.reused);
    MemLog.size('lotes', () => _batches.length);
    MemLog.size('mostradas', () => _shownCache.length);
    MemLog.size('ops', () => ops.all.length);
    MemLog.size('redesV3', () => _field?.v3?.networkCount ?? 0);
    _toolMat = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
      ..roughnessFactor = 0.95;
    _ghostMat = UnlitMaterial()
      ..alphaMode = AlphaMode.blend
      ..baseColorFactor = vm.Vector4(1, 1, 1, 0.3);
    _ghost = Node(
        name: 'fantasma-picar', mesh: Mesh(_geo(DigMeshes.sphere()), _ghostMat))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds
      ..visible = false;
    _levelMat = UnlitMaterial()
      ..alphaMode = AlphaMode.blend
      ..baseColorFactor = vm.Vector4(0.7, 1, 0.6, 0.28);
    _levelGhost = Node(
        name: 'nivel-aplanar',
        mesh: Mesh(_geo(DigMeshes.sphere()), _levelMat))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds
      ..visible = false;
    root
      ..add(_ghost)
      ..add(_levelGhost)
      ..add(particles.root)
      ..add(caverns.root);
    camp.lightHooks.add((l) => caverns.lights(l, game.cameraPosition));
    caverns.warmInto(game.warmUpExtras);
    particles.root.layers = RenderLayers.clouds;
    game.scene.add(root);

    // El pico en la mano: 3.ª persona (del codo) y vista.
    final pick = _geo(DigMeshes.pick());
    _pickInHand = Node(name: 'pico', mesh: Mesh(pick, _toolMat))
      ..shadowCastingMode = ShadowCastingMode.off
      ..position = vm.Vector3(0, -0.044, 0)
      ..visible = false;
    game.traveler.elbows[0].add(_pickInHand);
    final pickView = Node(name: 'pico-vista', mesh: Mesh(pick, _toolMat))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds
      ..scale = vm.Vector3.all(TravelerBody.scale);
    camp.swingTools[DigItems.pico] = SwingTool(
      inHand: _pickInHand,
      firstPerson: pickView,
      impact: _impact,
      speed: swingSpeed,
    );
    // Clic: con material, sumar; con el pico, mantener sigue picando.
    final prevUse = camp.onUse;
    camp.onUse = (hand) => _use(hand) || (prevUse?.call(hand) ?? false);
    final prevUp = camp.onUseUp;
    camp.onUseUp = () {
      _holding = false;
      prevUp?.call();
    };
    // Clic derecho con la azada: aplanar (§1.1). Lo de la huerta va
    // primero (volver a pasto una celda arada, estacas con Mayús).
    final prevCancel = camp.onCancel;
    camp.onCancel = () => (prevCancel?.call() ?? false) || _levelPress();
    camp.frameHooks.add(_frame);
    camp.frameHookNames[_frame] = 'picar';
    SceneryRenderer.groundCut = _cut;
    _owner = WorldOwner(coop.gate, () {
      if (_dirty) _save();
    });
    final prevGame = coop.onGame;
    coop.onGame = (from, data) {
      if (!_onGame(from, data)) prevGame?.call(from, data);
    };
  }

  /// `--prueba-aplanar [carpeta]` (`picar.md` §12).
  static bool probe = false;
  static String? probeDir;

  /// `--foto-cueva <carpeta>` (§15.3): la caverna y el pozo con mena.
  static String? cavePhotoDir;
  _CavernPhotoRun? _cavePhoto;
  _NetworkPhotoRun? _netPhoto;
  _CaveV2PhotoRun? _v2Photo;
  _MouthsPhotoRun? _mouthsPhoto;
  _HolePhotoRun? _holePhoto;
  _DigProbeRun? _probeRun;

  /// Para la prueba: fundar una base en un punto (su id) y arar la huerta
  /// en un cuadro (los engancha la página).
  int? Function(vm.Vector3 at)? probeFoundBase;
  ({int ok, int total, String? why}) Function(vm.Vector3 at, double half)?
      probeTill;

  /// El pico va ~1,8× más rápido que el hacha: un golpe cada ~0,36 s
  /// (`picar.md` §7).
  static const swingSpeed = 1.8;

  final WorldGame game;
  final CoopController coop;
  final CampController camp;
  final CampStore _store;
  late final _GroundCut _cut = _GroundCut(this);

  /// Las celdas de 0,15 u que difieren de lo natural (el agua de celdas).
  late final DigCells edits = DigCells(_cellEdit);

  /// Cada golpe que cava o suma (el sonido y las ayudantes que minan se
  /// enganchan aquí): material y si cavó (false: sumó).
  void Function(DigMaterial m, bool broke)? onDig;

  /// Cada celda de 0,15 u que cambió una operación (también las de coop):
  /// el agua de celdas despierta ahí (`water.md` §12.7).
  final List<void Function(int cell)> cellListeners = [];

  /// Cada operación (propia o de coop) que cambió el suelo: la granja
  /// vuelve a medir sus celdas (`picar.md` §1.1).
  final List<void Function(DigOp op)> groundListeners = [];

  /// La pista de la mano (`picar.md` §1): con el pico, cómo picar y
  /// aplanar. null si no hay.
  final ValueNotifier<String?> hint = ValueNotifier(null);

  /// Quien no deja tocar el suelo en una esfera (centro, radio) devuelve
  /// el aviso («Hay huerta aquí»); null si se puede. Valen para picar,
  /// aplanar y sumar (`picar.md` §1). La granja pone el suyo.
  final List<String? Function(vm.Vector3 center, double radius)> guards = [];

  /// El primer aviso de [guards] para una esfera, o null.
  String? _guarded(vm.Vector3 center, double radius) {
    for (final g in guards) {
      final why = g(center, radius);
      if (why != null) return why;
    }
    return null;
  }

  /// Re-malla estos trozos aunque no tengan operaciones (el agua de
  /// celdas, `water.md` §12.5); se sueltan si nadie los pide en 5 s.
  void wantChunks(Iterable<int> chunks) {
    Set<int>? fresh;
    for (final k in chunks) {
      // Solo los nuevos corren: el agua renueva los suyos a cada rato.
      if (!_wanted.containsKey(k) &&
          !_chunks.containsKey(k) &&
          _chunkCenter(k).distanceTo(_me) < _drawRange) {
        (fresh ??= {}).add(k);
      }
      _wanted[k] = _clock;
    }
    if (fresh != null) _addChunks(fresh);
  }

  final Node root = Node(name: 'picar');

  /// Poza, cascada y luz de las cavernas (§15.3).
  final CavernView caverns = CavernView();
  final ParticleSystem particles = ParticleSystem();
  late final PhysicallyBasedMaterial _toolMat;
  late final UnlitMaterial _ghostMat, _levelMat;
  late final Node _ghost, _levelGhost, _pickInHand;

  int? _seed;
  DigOps? _ops;
  DigBase? _base;
  double _clock = 0, _saveAt = 0;
  bool _dirty = false, _askedWorld = false, _holding = false;

  /// Cambiaron las operaciones: la hierba se vuelve a mirar (una vez por
  /// cuadro como mucho).
  bool _grassDirty = false;
  int _idCounter = 0;

  /// Las operaciones de este mundo (vacías antes de cargar un planeta).
  DigOps get ops => _ops ??= DigOps(game.flightWorld.sampler.config.radius);

  DigBase get _b =>
      _base ??= DigBase(game.flightWorld.sampler);

  double get _radius => game.flightWorld.sampler.config.radius;

  /// El radio del suelo natural en la dirección [d] (unitaria).
  double _baseAtDir(vm.Vector3 d) {
    final f = VoxelGrid.faceUv(d);
    return _b.radiusAt(f.face, f.u, f.v);
  }

  vm.Vector3 get _me => game.localState.rider.position;

  // ── Cuadro ─────────────────────────────────────────────────────────

  void _frame(double dt) {
    _inFrame = true;
    try {
      _frameIn(dt);
    } finally {
      _inFrame = false;
    }
  }

  void _frameIn(double dt) {
    _clock += dt;
    final seed = game.planetSeed;
    if (seed == null) return;
    if (seed != _seed) _loadPlanet(seed);
    _hookWorld();
    _askWorld();
    // Mantener el clic con el pico sigue picando (`picar.md` §1).
    if (_holding) {
      if (ToolPower.isPick(camp.inHand?.id) && camp.groundedOnFoot) {
        camp.use();
      } else {
        _holding = false;
      }
    }
    if (probe) (_probeRun ??= _DigProbeRun(this)).tick(dt);
    if (autoDig) _autoDigTick(dt);
    if (cavePhotoDir != null) {
      // Con ALAS_FOTO_RED=1, las fotos de la red de cuevas (§16).
      if (_HolePhotoRun.wanted) {
        // Con ALAS_FOTO_HOYO=1, la cámara dentro de un hoyo (§6).
        (_holePhoto ??= _HolePhotoRun(this)).tick(dt);
      } else if (_MouthsPhotoRun.wanted) {
        // Con ALAS_FOTO_BOCAS=1, bocas y barrancos de lejos (§13.10).
        (_mouthsPhoto ??= _MouthsPhotoRun(this)).tick(dt);
      } else if (_CaveV2PhotoRun.wanted) {
        // Con ALAS_FOTO_V2=1, las cuevas de ruido (`cuevas_v2.md` §12).
        (_v2Photo ??= _CaveV2PhotoRun(this)).tick(dt);
      } else if (_NetworkPhotoRun.wanted) {
        (_netPhoto ??= _NetworkPhotoRun(this)).tick(dt);
      } else {
        (_cavePhoto ??= _CavernPhotoRun(this)).tick(dt);
      }
    }
    // Con la foto de la cueva se mide cada parte del cuadro (§5): si uno
    // tarda, el log dice cuál.
    final laps = cavePhotoDir == null && SubLaps.sink == null
        ? null
        : (lastLaps..clear());
    final sw = laps == null ? null : (Stopwatch()..start());
    void lap(String name) {
      if (sw == null) return;
      laps![name] = sw.elapsedMicroseconds;
      sw.reset();
    }

    _updateCaves();
    _prefetchNetworks();
    lap('cuevas');
    final o = _ops;
    if (o != null) {
      caverns.update(dt, o, game.cameraPosition, day: game.daylight);
    }
    lap('cavernas');
    _updateCover();
    lap('techo');
    _syncChunks();
    lap('trozos');
    _stepFades(dt);
    _stepBatches();
    _stepSinks();
    _stepClosing();
    if (cavePhotoDir != null) (_holeWatch ??= _HoleWatch(this)).tick(dt);
    _stepWater();
    lap('fundidos');
    _updateHoles();
    lap('hoyos');
    if (_grassDirty) {
      _grassDirty = false;
      _grassCuts.clear();
      _grassNear.clear();
      // Se reparte en cuadros (`GrassTilesRenderer.hiddenBudgetUs`).
      game.grassTiles?.refreshHidden();
    } else if (_grassNear.isNotEmpty) {
      // Solo las teselas cerca de lo que cambió.
      for (final s in _grassNear) {
        for (final k in ops.touched(DigOp(DigOpKind.dig, s.x, s.y, s.z, s.w, 0))) {
          _grassCuts.remove(k);
        }
      }
      game.grassTiles?.refreshHidden(near: _grassNear.toList());
      _grassNear.clear();
    }
    lap('pasto');
    _stepGhost();
    _stepLevel();
    particles.update(dt, game.cameraPosition);
    lap('resto');
    if (_dirty && _clock - _saveAt > 10) {
      _saveAt = _clock;
      _save();
    }
    lap('guardar');
    // En `--medir`, cada parte como «picar:…» (dentro de «recursos»).
    final sink = SubLaps.sink;
    if (sink != null) {
      for (final e in lastLaps.entries) {
        if (e.value > 300) sink('picar:${e.key}', e.value / 1000);
      }
    }
  }

  /// Lo que tardó cada parte del último cuadro (µs; solo con la foto de
  /// la cueva).
  final Map<String, int> lastLaps = {};

  void _loadPlanet(int seed) {
    _ghosts.clear();
    _dugAt.clear();
    _dugNear.clear();
    _sinksDirty = false;
    _waitBatch.clear();
    _urgentBatches.clear();
    _batchQuietAt.clear();
    if (_seed != null && _dirty) _save();
    _seed = seed;
    _owner.loaded(seed);
    _base = DigBase(game.flightWorld.sampler);
    _ops = DigOps(_radius);
    for (final c in _secs.values) {
      if (c.node != null) _detach(c.node!);
      if (c.water != null) root.remove(c.water!);
    }
    for (final n in [..._fadingIn.keys, ..._fadingOut.keys]) {
      _detach(n);
    }
    _fadingIn.clear();
    _fadingOut.clear();
    _fadeStage.clear();
    _toShow.clear();
    for (final b in _batches.values) {
      if (b.node != null) _detach(b.node!);
    }
    _batches.clear();
    _dirtyBatches.clear();
    _reached = null;
    _fadeKey.clear();
    _glowDirty = true;
    _caveSecsFrom = null;
    _secs.clear();
    _occ.clear();
    _field = caveFieldOf(game.flightWorld.sampler.config, _b);
    // En este hilo nunca se arma una red v3: llegan de un isolate.
    _field!.v3?.waitForNetworks = true;
    _netPending.clear();
    _netPrefetchAt = -10;
    _placeCore();
    _chunks.clear();
    _closing.clear();
    _sunkNow = {};
    _wanted.clear();
    _damage.clear();
    _bank.clear();
    _fillDebt = 0;
    _level = null;
    _groundCache.clear();
    _opsCache.clear();
    _opsCacheVersion = -1;
    _onlyBuriedCache.clear();
    _allNaturalCache.clear();
    _grassCuts.clear();
    _shownCache.clear();
    _desiredRun = null;
    _desiredNow = true;
    _caves.clear();
    _cavesReady = null;
    _caveRegions = const {};
    _cavesAt = -10;
    _grassDirty = true;
    _desiredAt = -10;
    // En coop, el invitado espera las operaciones del anfitrión.
    final s = coop.session;
    if (_owner.mine && (s == null || s.isHost)) {
      final d = _store.readJson(['mundos', '$seed', 'terreno.json']);
      if (d != null) {
        ops.loadJson(d);
      } else {
        // Migración de la v1 de cubitos (§4).
        final old = _store.readJson(['mundos', '$seed', 'voxels.json']);
        if (old != null) {
          for (final op
              in DigOps.migrateV1(old, _radius, baseAt: _baseAtDir)) {
            ops.push(op);
          }
          _dirty = ops.length > 0;
        }
      }
    }
    _askedWorld = false;
    _worldOf = null;
    _terrainOf = null;
    _grassOf = null;
  }

  /// Si este mundo es del jugador (`coop.md` §9).
  late final WorldOwner _owner;

  void _save() {
    final seed = _seed, o = _ops;
    if (seed == null || o == null || !_owner.mine) return;
    final s = coop.session;
    if (s != null && !s.isHost) return; // guarda quien manda
    _dirty = false;
    _store.writeJson(['mundos', '$seed', 'terreno.json'], o.toJson());
  }

  void dispose() {
    if (_dirty) _save();
    _owner.dispose();
    camp.frameHooks.remove(_frame);
    game.warmUpExtras.removeWhere(caverns.warmNodes.contains);
    if (identical(SceneryRenderer.groundCut, _cut)) {
      SceneryRenderer.groundCut = null;
    }
    camp.swingTools.remove(DigItems.pico);
    _pickInHand.parent?.remove(_pickInHand);
    if (identical(game.rainRoofs[_rainKey], _rainRoofFn)) {
      game.rainRoofs.remove(_rainKey);
    }
    if (identical(game.flightWorld.cameraSolids[_rainKey], _camSolidFn)) {
      game.flightWorld.cameraSolids.remove(_rainKey);
    }
    if (identical(game.cameraBuried, _buriedFn)) game.cameraBuried = null;
    if (identical(game.flightWorld.voxelGround, _groundFn)) {
      game.flightWorld.voxelGround = null;
    }
    if (identical(game.flightWorld.voxelGroundFor, _groundForFn)) {
      game.flightWorld.voxelGroundFor = null;
    }
    if (identical(game.flightWorld.underBed, _underBedFn)) {
      game.flightWorld.underBed = null;
    }
    if (identical(game.flightWorld.voxelPush, _pushFn)) {
      game.flightWorld.voxelPush = null;
    }
    game.scene.remove(root);
  }

  // ── Enganches al mundo (se rehacen al cambiar de planeta) ─────────

  Object? _worldOf, _terrainOf, _grassOf;
  late final double? Function(vm.Vector3) _groundFn = _ground;
  late final double? Function(vm.Vector3, double) _groundForFn = _groundFor;
  late final vm.Vector3? Function(vm.Vector3, double) _pushFn = _push;
  late final bool Function(vm.Vector3) _underBedFn = _underBed;

  void _hookWorld() {
    final w = game.flightWorld;
    if (!identical(w, _worldOf)) {
      _worldOf = w;
      w.voxelGround = _groundFn;
      w.voxelGroundFor = _groundForFn;
      w.cameraSolids[_rainKey] = _camSolidFn;
      w.voxelPush = _pushFn;
      w.underBed = _underBedFn;
    }
    game.rainRoofs[_rainKey] = _rainRoofFn;
    game.cameraBuried = _buriedFn;
    final t = game.terrain;
    if (t != null && !identical(t, _terrainOf)) {
      _terrainOf = t;
      t.setSinks(_meshedChunks());
      // Los trozos se dibujan con el material del terreno: rehacerlos.
      for (final c in _chunks.values) {
        c.mark();
      }
    }
    final g = game.grassTiles;
    if (g != null && !identical(g, _grassOf)) {
      _grassOf = g;
      g.hiddenAt = _grassHidden;
      g.refreshHidden();
    }
  }

  // ── Densidad ───────────────────────────────────────────────────────

  /// Las operaciones del trozo [chunk] (caché por versión).
  final Map<int, OpCells> _opsCache = {};
  int _opsCacheVersion = -1;

  List<DigOp> _opsOf(int chunk) => _digCells(chunk).all;

  /// Lo mismo, repartido en celdas: para preguntar por un punto
  /// (`rendimiento.md` §10.8). Un golpe rehace solo los trozos que toca.
  OpCells _digCells(int chunk) {
    final o = ops;
    if (o.version != _opsCacheVersion) {
      final changed =
          _opsCacheVersion < 0 ? null : o.changedSince(_opsCacheVersion);
      _opsCacheVersion = o.version;
      // El pasto también depende de qué recorta el shader.
      _grassCuts.clear();
      if (changed == null) {
        _opsCache.clear();
        _onlyBuriedCache.clear();
        _allNaturalCache.clear();
      } else {
        for (final k in changed) {
          _opsCache.remove(k);
          _onlyBuriedCache.remove(k);
          _allNaturalCache.remove(k);
        }
      }
    }
    return _opsCache[chunk] ??= OpCells(o.opsFor(chunk));
  }

  /// Las cuevas de ruido de esta semilla (`cuevas_v2.md` §3), o las v3
  /// con `ALAS_CUEVAS_V3=1` (`cuevas_v3.md` §6.1).
  CaveField? _field;

  /// Si las cuevas son las v3: la física lee el campo siempre (nunca
  /// espera a la malla, §7) y no hacen falta operaciones para entrar.
  bool get _v3 => _field?.v3 != null;

  /// El techo de las cuevas (u bajo el suelo natural).
  double get _caveCeiling => _field?.ceiling ?? CaveField.top;

  /// Redes v3 pedidas a un isolate y cuándo se miró por última vez.
  final _netPending = <(int, int, int)>{};
  double _netPrefetchAt = -10;

  /// Cuántas redes v3 llegaron de un isolate (para medir).
  int netsAdopted = 0;

  /// Las redes v3 a menos de [netPrefetch] u del viajero (~1,5 radios de
  /// región), armadas en un isolate antes de llegar (`cuevas_v3.md`
  /// §6.1): en el hilo del juego costaban 20–60 ms. Cada 0,5 s.
  void _prefetchNetworks() {
    final w = _field?.v3;
    final config = game.config;
    if (w == null || config == null) return;
    if (_clock - _netPrefetchAt < 0.5) return;
    _netPrefetchAt = _clock;
    final seed = _seed;
    for (final r in DigCaves.regionsNear(_me, netPrefetch)) {
      if (w.hasNetwork(r) || !_netPending.add(r)) continue;
      DigWorkers.instance.run(buildCaveNetwork, (config: config, region: r)).then((net) {
        _netPending.remove(r);
        if (seed != _seed || _field?.v3 != w) return;
        w.adopt(r, net);
        netsAdopted++;
        // Lo que la física guardó con «roca lejos» en esa región.
        _groundCache.clear();
      });
    }
  }

  static const netPrefetch = 300.0;

  /// Herramientas de desarrollo (`herramientas_dev.md` §5): la boca de
  /// cueva abierta más cercana (hasta [cells] celdas de 90 u a cada lado),
  /// o null. Solo cuenta donde el suelo deja abrirla
  /// ([CaveField.entranceGround]).
  vm.Vector3? nearestCaveMouth({int cells = 8}) {
    final f = _field;
    if (f == null) return null;
    final w = game.flightWorld;
    final me = _me;
    final v3 = f.v3;
    if (v3 != null) return v3.nearestMouth(me.x, me.y, me.z);
    final p = me.normalized() * f.sea;
    const c = CaveField.entranceCell;
    final ci = (p.x / c).floor(), cj = (p.y / c).floor(), ck = (p.z / c).floor();
    vm.Vector3? best;
    var bd = double.infinity;
    for (var i = -cells; i <= cells; i++) {
      for (var j = -cells; j <= cells; j++) {
        for (var k = -cells; k <= cells; k++) {
          final s = f.entranceSite(ci + i, cj + j, ck + k);
          if (s == null) continue;
          final dir = s.normalized();
          if (w.surfaceRadius(dir) < f.sea + CaveField.entranceGround) {
            continue;
          }
          final d = s.distanceToSquared(p);
          if (d < bd) {
            bd = d;
            best = s;
          }
        }
      }
    }
    return best;
  }

  /// Lleva al jugador al borde de la boca más cercana, mirándola. false si
  /// no hay ninguna cerca.
  bool devGoCave() {
    final s = nearestCaveMouth();
    if (s == null) return false;
    final w = game.flightWorld;
    final up = s.normalized();
    var away = _me - s;
    away -= up * away.dot(up);
    if (away.length2 < 1e-6) {
      away = up.cross(vm.Vector3(0, 1, 0));
      if (away.length2 < 1e-6) away = up.cross(vm.Vector3(1, 0, 0));
    }
    away.normalize();
    final rim = (s + away * (_field!.mouthRadius * 1.15)).normalized();
    final at = rim * (w.surfaceRadius(rim) + 0.3);
    game.carry(at - _me);
    final rider = game.localState.rider;
    rider.forward = -away;
    rider.speed = 0;
    return true;
  }

  /// La densidad en [p] (> 0 sólido), con las cuevas de ruido.
  double _density(vm.Vector3 p) {
    final len = p.length;
    final f = VoxelGrid.faceUv(p / len);
    final br = _b.radiusAt(f.face, f.u, f.v);
    final list = _digCells(VoxelGrid.chunkAtUv(f.face, f.u, f.v))
        .at(p.x, p.y, p.z);
    if (list.isEmpty && br - len < _caveCeiling) return br - len;
    return DigOps.densityWith(br, p.x, p.y, p.z, list, caves: _field);
  }

  /// Si [p] está en la capa de las cuevas de ruido (más de
  /// [CaveField.top] − 2 u bajo el suelo natural).
  bool _inCaveLayer(vm.Vector3 p) {
    final len = p.length;
    final depth = _baseAtDir(p / len) - len;
    return _field?.inCaveLayer(depth) ?? CaveField.inLayer(depth);
  }

  /// Qué hay en [p] (`picar.md` §3): lo cubierto o el perfil del lugar,
  /// con las vetas de la piedra (§14).
  DigMaterial _materialAtPoint(vm.Vector3 p) {
    final len = p.length;
    final f = VoxelGrid.faceUv(p / len);
    final g = _b.at(f.face, f.u, f.v);
    final chunk = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
    final list = _digCells(chunk).at(p.x, p.y, p.z);
    final (:m, :added, dug: _) = DigOps.materialWith(
        p.x,
        p.y,
        p.z,
        g.radius,
        list,
        (d) => DigRules.layer(g.biome, g.color, d),
        DigRules.flatTop(g.biome, g.color));
    return DigOres.refine(_seed ?? 0, m, added, p.x, p.y, p.z, g.radius - len,
        cave: _hasCave(chunk) ? 1 : 0);
  }

  /// Si el trozo [chunk] tiene una cueva (§13): las menas, más ricas.
  bool _hasCave(int chunk) => _opsOf(chunk).any(ops.isNatural);

  /// El radio de la superficie de arriba en la dirección [d] (unitaria):
  /// la de la densidad (lo picado, aplanado o sumado).
  double surfaceAt(vm.Vector3 d) {
    final f = VoxelGrid.faceUv(d);
    final base = _b.radiusAt(f.face, f.u, f.v);
    final cells = _digCells(VoxelGrid.chunkAtUv(f.face, f.u, f.v));
    if (cells.all.isEmpty) return base;
    double dens(double r) => _densityIn(cells, base, d, r);
    return DigOps.surfaceBelow(dens, base + 3.6, base - maxDepth - 0.6) ??
        base;
  }

  /// La densidad en [d] a radio [r], con las operaciones de su celda.
  double _densityIn(OpCells cells, double base, vm.Vector3 d, double r) {
    final x = d.x * r, y = d.y * r, z = d.z * r;
    return DigOps.densityWith(base, x, y, z, cells.at(x, y, z), caves: _field);
  }

  static const _rainKey = 'picado';

  // ── La cámara (`cuevas_v2.md` §7) ──────────────────────────────────

  /// Cuánto aire deja la cámara entre ella y la roca (u): con el plano
  /// cercano a ~0,1 u, más cerca un techo fino se cortaba y se veía el
  /// cielo.
  static const cameraClearance = 0.35;

  late final bool Function(vm.Vector3) _camSolidFn = cameraSolidAt;
  late final bool Function() _buriedFn = _travelerBuried;

  bool _travelerBuried() => _underground(_me);

  /// Si la cámara en [p] queda dentro de la roca (o a menos de
  /// [cameraClearance]): la densidad completa (lo picado y las cuevas de
  /// ruido), la misma de la física. Arriba del suelo natural, nada (lo
  /// puesto encima lo frenan los obstáculos).
  bool cameraSolidAt(vm.Vector3 p) => solidAt(p, clearance: cameraClearance);

  /// Si [p] está dentro de la tierra o la roca, o a menos de [clearance].
  bool solidAt(vm.Vector3 p, {double clearance = 0}) {
    if (_seed == null) return false;
    final len = p.length;
    if (len < 1) return false;
    if (len > _baseAtDir(p / len) + 4) return false;
    return _density(p) > -clearance;
  }
  late final double? Function(vm.Vector3) _rainRoofFn = _rainRoof;

  /// Lo sólido más alto sobre la columna [d] para la lluvia (`clima.md`
  /// §10.11): la superficie de arriba donde algo se picó o se puso (el
  /// suelo sobre un túnel o una cueva, un saliente); null en el suelo
  /// natural, que no tapa nada.
  double? _rainRoof(vm.Vector3 d) {
    final f = VoxelGrid.faceUv(d);
    return rainRoofFor(
      hasOps: _opsOf(VoxelGrid.chunkAtUv(f.face, f.u, f.v)).isNotEmpty,
      ground: _b.radiusAt(f.face, f.u, f.v),
      camera: game.cameraPosition.length,
      surface: () => surfaceAt(d),
    );
  }

  /// El techo de lluvia de una columna (`clima.md` §10.11,
  /// `cuevas_v2.md` §6). Con lo picado, la superficie de arriba
  /// ([surface]). Sin nada picado, el suelo natural ([ground]) solo si
  /// la cámara está más de [rainUnder] u debajo de él: en una caverna de
  /// ruido (sin operaciones) llovía adentro. Al aire libre, null (si no,
  /// el suelo interpolado en las columnas de un valle tapaba las gotas).
  static double? rainRoofFor({
    required bool hasOps,
    required double ground,
    required double camera,
    required double Function() surface,
  }) {
    if (hasOps) return surface();
    return camera < ground - rainUnder ? ground : null;
  }

  /// Cuánto bajo el suelo natural tiene que estar la cámara para que una
  /// columna sin picar cuente como techo.
  static const rainUnder = 2.0;

  /// La capa de arriba del suelo en la dirección [dir], la que queda a la
  /// vista: lo sumado, lo aplanado (tierra en el pasto), la pared de un
  /// hoyo o la natural como se ve (`DigRules.top`; la granja no ara arena,
  /// nieve ni piedra sin tierra encima, `granja.md` §4.2).
  DigMaterial topAt(vm.Vector3 dir) {
    final d = dir.normalized();
    return _materialAtPoint(d * (surfaceAt(d) - 0.06));
  }

  // ── Apuntar ────────────────────────────────────────────────────────

  /// El primer punto de la superficie en el rayo desde [from] hacia
  /// [dir] (unitario), a menos de [reach] u (paso 0,03 u y bisección).
  DigHit? raycast(vm.Vector3 from, vm.Vector3 dir, double reach) {
    const step = 0.03;
    final p = vm.Vector3.zero();
    var prevT = 0.0;
    for (var t = 0.0; t <= reach; t += step) {
      p
        ..setFrom(from)
        ..addScaled(dir, t);
      if (_density(p) > 0) {
        // Bisección entre el último aire y este sólido.
        var a = prevT, b = t;
        for (var k = 0; k < 8; k++) {
          final m = (a + b) / 2;
          p
            ..setFrom(from)
            ..addScaled(dir, m);
          if (_density(p) > 0) {
            b = m;
          } else {
            a = m;
          }
        }
        final hit = from + dir * b;
        return (point: hit, wet: _wetWhy(hit) != null);
      }
      prevT = t;
    }
    return null;
  }

  /// Como [raycast] pero para lejos (el gancho): el paso crece con lo que
  /// falta para el suelo. Devuelve la distancia, o null si no toca nada.
  double? raycastFar(vm.Vector3 from, vm.Vector3 dir, double start,
      double reach) {
    if (_seed == null) return null;
    final p = vm.Vector3.zero();
    var t = start, prev = start;
    while (t <= reach) {
      p
        ..setFrom(from)
        ..addScaled(dir, t);
      final air = -_density(p);
      if (air < 0) {
        var a = prev, b = t;
        for (var k = 0; k < 8; k++) {
          final m = (a + b) / 2;
          p
            ..setFrom(from)
            ..addScaled(dir, m);
          _density(p) > 0 ? b = m : a = m;
        }
        return b;
      }
      prev = t;
      t += (air * 0.4).clamp(0.08, 1.5);
    }
    return null;
  }

  vm.Vector3? _look() {
    final m = game.cameraNode.globalTransform;
    final look = vm.Vector3(m[8], m[9], m[10]);
    if (look.length2 < 1e-12) return null;
    return look..normalize();
  }

  DigHit? _aim(vm.Vector3 look) {
    final eye = game.cameraPosition;
    return raycast(eye, look, eye.distanceTo(_me) + TravelerBody.reach + 0.35);
  }

  // ── El pico ────────────────────────────────────────────────────────

  bool _impact(vm.Vector3 eye, vm.Vector3 look) {
    final hit =
        raycast(eye, look, eye.distanceTo(_me) + TravelerBody.reach + 0.35);
    if (hit == null) return false;
    digAt(hit.point + look * 0.08, at: hit.point);
    return true;
  }

  /// Golpes acumulados en la piedra por lugar (celdas de 0,2 u; se
  /// olvidan a los 6 s).
  final Map<(int, int, int), ({int hits, double at})> _damage = {};

  /// Un golpe de pico (o de una criatura que mina) en [center]: cava una
  /// esfera si el material ya aguantó sus golpes ([power] cuenta como
  /// tantos). Devuelve el material si cavó (y lo suma a la mochila si
  /// [toInventory]); null si aguantó o no se puede.
  DigMaterial? digAt(vm.Vector3 center,
      {int power = 1, vm.Vector3? at, bool toInventory = true}) {
    final len = center.length;
    final f = VoxelGrid.faceUv(center / len);
    final g = _b.at(f.face, f.u, f.v);
    final from = at ?? center;
    final up = center / len;
    if (_wetWhy(center, DigOps.carveRadius) case final why?) {
      if (toInventory) camp.say(why);
      return null;
    }
    // Hondura máxima (§3.1): el fondo no pasa de 2,1 u bajo el suelo
    // natural; el último golpe sube su esfera para llegar justo (`DigOps.carveAt`).
    final carve = DigOps.carveAt(center, g.radius);
    if (carve == null) {
      if (toInventory) camp.say('Roca dura: no se puede cavar más hondo');
      _thud(DigMaterial.stone, false);
      return null;
    }
    final m = _materialAtPoint(center);
    if (m == DigMaterial.air) return null;
    final why = _guarded(center, DigOps.pickRadius);
    if (why != null) {
      if (toInventory) camp.say(why);
      return null;
    }
    // El pico de la mano: qué rompe y cuánto rinde
    // (`progresion_y_automatizacion.md` §2.2).
    final tool = toInventory && ToolPower.isPick(camp.inHand?.id)
        ? camp.inHand!.id
        : null;
    if (tool != null && !ToolTiers.canBreak(tool, m)) {
      camp.say(ToolTiers.tooHard(m));
      _thud(m, false);
      return null;
    }
    final rgb = DigRules.color(m, g.color);
    final tint = vm.Vector3(rgb.$1, rgb.$2, rgb.$3);
    final out = (game.cameraPosition - from)..normalize();
    particles.chips(from, out, up, color: tint, count: 6, speed: 0.7);
    final need = ToolPower.hitsWith(tool, DigRules.hits(m));
    final key = (
      (center.x / 0.2).floor(),
      (center.y / 0.2).floor(),
      (center.z / 0.2).floor()
    );
    final prev = _damage[key];
    final hits = (prev != null && _clock - prev.at < 6 ? prev.hits : 0) + power;
    if (hits < need) {
      _damage[key] = (hits: hits, at: _clock);
      _thud(m, false);
      onDig?.call(m, false);
      return null;
    }
    _damage.remove(key);
    _submit(carve);
    particles
      ..chips(from, out, up, color: tint, count: 8, speed: 0.9, size: 2)
      ..dust(from, up);
    _thud(m, true);
    final item = DigRules.yieldOf(m);
    if (toInventory && item != null) {
      // 1 de cada 8 piedras da además un pedernal (§3.1).
      final flint = m == DigMaterial.stone && _rng.nextInt(8) == 0;
      camp.receive({item: 1, if (flint) Items.pedernal: 1});
    }
    onDig?.call(m, true);
    return m;
  }

  /// Hondura máxima bajo la superficie natural (§3.1).
  static const maxDepth = DigOps.maxDepth;

  /// Suma una esfera de [m] en [center]. false si no se puede (agua, muy
  /// alto o encima del viajero).
  bool addAt(vm.Vector3 center, DigMaterial m,
      {double radius = DigOps.pickRadius,
      double amount = DigOps.pickAmount}) {
    if (m == DigMaterial.air) return false;
    final len = center.length;
    final f = VoxelGrid.faceUv(center / len);
    final g = _b.at(f.face, f.u, f.v);
    if (_wetWhy(center) != null || len - g.radius > 3) return false;
    // No encima de ti.
    if (center.distanceTo(_me) < DigOps.pickRadius + 0.15) return false;
    // Huerta u otro que no deja (el aviso lo da quien llama).
    if (_guarded(center, radius) != null) return false;
    _submit(DigOp.add(center, m, radius: radius, amount: amount));
    particles.dust(center, center / len);
    _thud(m, false);
    onDig?.call(m, false);
    return true;
  }

  final math.Random _rng = math.Random();

  /// Aplana alrededor de [center] hasta el radio [plane] (el nivel,
  /// `picar.md` §1.1): lo cortado va a la mochila (1 por
  /// [DigOps.flatUnit] u³ de cada material) y el relleno se paga con lo
  /// cortado y, lo que falta, con tierra; sin tierra solo corta. Devuelve
  /// lo cortado y rellenado (u³) y si solo cortó; null si no se pudo.
  ({double cut, double fill, bool cutOnly})? flattenAt(
      vm.Vector3 center, double plane) {
    final len = center.length;
    final f = VoxelGrid.faceUv(center / len);
    final g = _b.at(f.face, f.u, f.v);
    if (_wetWhy(center, DigOps.flatRadius) case final why?) {
      camp.say(why);
      return null;
    }
    final why = _guarded(center, DigOps.flatRadius);
    if (why != null) {
      camp.say(why);
      return null;
    }
    final p = plane.clamp(g.radius - maxDepth + 0.1, g.radius + 3.0);
    var op = DigOp.flat(center, p);
    var x = DigOps.exchange(op, _density, _materialAtPoint);
    // Lo que el corte no paga sale de la tierra de la mochila.
    final need = ((_fillDebt + x.fill - x.cut) / DigOps.flatUnit).floor();
    final have = camp.inventory.count(DigItems.tierra);
    final cutOnly = need > have;
    if (cutOnly) {
      op = DigOp.flat(center, p, fill: false);
      x = DigOps.exchange(op, _density, _materialAtPoint);
    }
    if (x.cut <= 0 && x.fill <= 0) {
      _level = p;
      _levelTouch(center);
      return (cut: 0, fill: 0, cutOnly: cutOnly);
    }
    _submit(op);
    _levelTouch(center);
    _settle(x.cut, x.fill, x.cutBy);
    particles.dust(center, center / len);
    _thud(x.cutBy.containsKey(DigMaterial.stone)
        ? DigMaterial.stone
        : DigMaterial.soil, x.cut > 0);
    return (cut: x.cut, fill: x.fill, cutOnly: cutOnly);
  }

  /// Lo cortado que no se acabó de pagar en objetos (u³ por objeto) y el
  /// relleno que todavía no se cobró (§1.1).
  final Map<String, double> _bank = {};
  double _fillDebt = 0;
  double _shortAt = -10;

  /// Paga el relleno con lo cortado y la tierra, y da lo que sobra.
  void _settle(double cut, double fill, Map<DigMaterial, double> cutBy) {
    // El relleno se come primero lo cortado (parejo entre materiales).
    final keep = cut <= 0 ? 0.0 : math.max(0.0, cut - fill) / cut;
    _fillDebt += math.max(0.0, fill - cut);
    final give = <String, int>{};
    for (final e in cutBy.entries) {
      final item = DigRules.yieldOf(e.key);
      if (item == null) continue;
      final v = (_bank[item] ?? 0) + e.value * keep;
      final n = (v / DigOps.flatUnit).floor();
      _bank[item] = v - n * DigOps.flatUnit;
      if (n > 0) give[item] = (give[item] ?? 0) + n;
    }
    // La tierra que sale del corte paga la deuda antes de ir a la mochila.
    final owe = (_fillDebt / DigOps.flatUnit).floor();
    if (owe > 0) {
      final fromCut = math.min(owe, give[DigItems.tierra] ?? 0);
      if (fromCut > 0) {
        give[DigItems.tierra] = give[DigItems.tierra]! - fromCut;
      }
      final rest = owe - fromCut;
      final have = camp.inventory.count(DigItems.tierra);
      final pay = math.min(rest, have);
      if (pay > 0) camp.spend({DigItems.tierra: pay});
      _fillDebt -= (fromCut + pay) * DigOps.flatUnit;
    }
    give.removeWhere((_, n) => n <= 0);
    if (give.isNotEmpty) camp.receive(give);
  }

  // ── El nivel de aplanar (§1.1) ─────────────────────────────────────

  /// El nivel fijado (un radio), dónde y cuándo se aplanó por última vez.
  double? _level;
  vm.Vector3? _levelPos;
  double _levelTime = -100;

  /// Se olvida a los [levelForget] s sin aplanar o a más de
  /// [levelReach] u del último tajo.
  static const levelForget = 30.0, levelReach = 12.0;

  /// El nivel vigente cerca de [at], o null si no hay.
  double? get level {
    final l = _level, at = _levelPos;
    if (l == null || at == null) return null;
    if (_clock - _levelTime > levelForget ||
        at.distanceTo(_me) > levelReach) {
      return null;
    }
    return l;
  }

  /// El nivel con que se aplana en [at]: el fijado o el de tus pies (y
  /// queda fijado).
  double levelAt(vm.Vector3 at) {
    final l = level ?? (_me.length - TravelerBody.feetBelowCenter);
    _level = l;
    _levelTouch(at);
    return l;
  }

  void _levelTouch(vm.Vector3 at) {
    _levelPos = at.clone();
    _levelTime = _clock;
  }

  /// Lo que aplana con clic derecho (la azada; la engancha la página).
  String? levelTool;

  /// El clic derecho sigue apretado (la página; mantener sigue aplanando).
  bool Function()? rightHeld;

  /// Hay otra pista en pantalla (la de la huerta): la del pico no va.
  bool Function()? otherHint;

  bool _flatHeld = false;
  double _flatNext = 0;

  /// Un tajo de aplanar cada tanto mientras se mantiene (como el pico).
  static const flatEvery = 0.36;

  bool get _levelInHand =>
      levelTool != null && camp.inHand?.id == levelTool && camp.freeOnFoot;

  /// Clic derecho con la azada: aplana ya y sigue mientras se mantenga.
  bool _levelPress() {
    if (!_levelInHand) return false;
    _flatHeld = true;
    _flatNext = _clock + flatEvery;
    _flatTap();
    return true;
  }

  /// Un tajo de aplanar donde miras, al nivel (§1.1).
  void _flatTap() {
    final look = _look();
    final hit = look == null ? null : _aim(look);
    if (hit == null) {
      camp.say('Apunta al suelo a tu alcance');
      _flatHeld = false;
      return;
    }
    final r = flattenAt(hit.point, levelAt(hit.point));
    if (r != null && r.cutOnly && _clock - _shortAt > 3) {
      _shortAt = _clock;
      camp.say('Te falta tierra para rellenar');
    }
    if (r == null) _flatHeld = false;
  }

  /// La pista de la mano, aplanar mantenido y el disco del nivel.
  double _levelAtClock = 0;

  void _stepLevel() {
    final pick = ToolPower.isPick(camp.inHand?.id) && camp.freeOnFoot;
    final hoe = _levelInHand;
    if (_flatHeld) {
      if (!hoe || !(rightHeld?.call() ?? false)) {
        _flatHeld = false;
      } else if (_clock >= _flatNext) {
        _flatNext = _clock + flatEvery;
        _flatTap();
      }
    }
    final other = otherHint?.call() ?? false;
    final text = other
        ? null
        : pick
            ? 'Clic  Picar  ·  Mantener  Zanja o túnel'
            : hoe
                ? 'Clic derecho  Aplanar a tus pies (mantener)'
                : null;
    if (hint.value != text) hint.value = text;
    if (!hoe || !_flatHeld) {
      _levelGhost.visible = false;
      return;
    }
    if (_clock - _levelAtClock < 1 / 15) return;
    _levelAtClock = _clock;
    final look = _look();
    final hit = look == null ? null : _aim(look);
    if (hit == null) {
      _levelGhost.visible = false;
      return;
    }
    final up = hit.point.normalized();
    final l = level ?? (_me.length - TravelerBody.feetBelowCenter);
    final bad = hit.wet || _guarded(hit.point, DigOps.flatRadius) != null;
    _levelMat.baseColorFactor =
        bad ? vm.Vector4(1, 0.35, 0.3, 0.3) : vm.Vector4(0.7, 1, 0.6, 0.28);
    _levelGhost
      ..position = up * (l + 0.01)
      ..rotation = vm.Quaternion.fromTwoVectors(vm.Vector3(0, 1, 0), up)
      ..scale = vm.Vector3(DigOps.flatRadius * 0.75, 0.015,
          DigOps.flatRadius * 0.75)
      ..visible = true;
  }

  /// El sonido del golpe: «tock» de piedra más grave en la piedra.
  void _thud(DigMaterial m, bool broke) {
    final stone = DigRules.isRock(m);
    GameSounds.combat(SfxKind.hitHard,
        gain: 0.6, pitch: stone ? (broke ? 0.75 : 0.9) : 0.6);
    GameSounds.combat(SfxKind.thump, gain: broke ? 0.8 : 0.45);
  }

  // ── Sumar con clic ─────────────────────────────────────────────────

  bool _use(ItemStack? hand) {
    if (hand == null) return false;
    if (ToolPower.isPick(hand.id)) {
      _holding = true;
      return false; // el tajo lo arma el campamento
    }
    final m = DigItems.blocks[hand.id];
    if (m == null) return false;
    final look = _look();
    if (look == null) return false;
    final hit = _aim(look);
    // Sin suelo a tu alcance, el clic queda para lo demás.
    if (hit == null) return false;
    if (_wetWhy(hit.point) case final why?) {
      camp.say(why);
      return true;
    }
    final why = _guarded(hit.point - look * 0.05, DigOps.pickRadius);
    if (why != null) {
      camp.say(why);
      return true;
    }
    if (addAt(hit.point - look * 0.05, m)) {
      camp.spend({hand.id: 1});
    } else {
      camp.say('Ahí no cabe');
    }
    return true;
  }

  // ── Picado automático (medir la memoria, `rendimiento.md` §7.2) ─────

  /// Con `ALAS_PRUEBA_PICAR=1` (y `--prueba-vuelo`): cada [autoDigEvery] s,
  /// una ráfaga de [autoDigStrikes] golpes de pico en el suelo bajo el
  /// viajero, cada uno 0,3 u más hondo (como el dueño cuando pica un hoyo).
  static final bool autoDig = Platform.environment['ALAS_PRUEBA_PICAR'] == '1';
  static const autoDigEvery = 20.0, autoDigStrikes = 12;
  double _autoDigAt = 0, _autoStrikeAt = 0;
  int _autoLeft = 0;
  vm.Vector3? _autoSpot;

  /// Golpes automáticos dados (para medir).
  int autoStrikes = 0;

  void _autoDigTick(double dt) {
    if (_clock - _autoDigAt >= autoDigEvery) {
      _autoDigAt = _clock;
      final me = _me;
      final len = me.length;
      if (len > 1) {
        final up = me / len;
        _autoSpot = up * _baseAtDir(up);
        _autoLeft = autoDigStrikes;
      }
    }
    final spot = _autoSpot;
    if (_autoLeft <= 0 || spot == null || _clock - _autoStrikeAt < 0.25) {
      return;
    }
    _autoStrikeAt = _clock;
    final k = autoDigStrikes - _autoLeft;
    _autoLeft--;
    autoStrikes++;
    _submit(DigOp.dig(spot - spot.normalized() * (0.3 * k)));
  }

  // ── Operaciones y coop ─────────────────────────────────────────────

  /// Pica una esfera de [radius] en [c] como un golpe del pico (viaja por
  /// coop igual). Lo usan las fotos del agua (`water.md` §12.12).
  void carveAt(vm.Vector3 c, {double radius = DigOps.carveRadius}) =>
      _submit(DigOp.carve(c, radius: radius));


  void _submit(DigOp op) {
    final s = coop.session;
    if (s == null) {
      ops.push(op);
    } else if (s.isHost) {
      final n = ops.push(op);
      s.sendGame(DigOps.message(n, op));
    } else {
      final id = '${s.localId}-${_idCounter++}';
      ops.pushPending(id, op);
      s.sendGame(DigOps.request(id, op));
    }
    _dirty = true;
    _changed(op);
  }

  /// Rehace lo que toca [op] y despierta sus celdas.
  void _changed(DigOp op) {
    for (final k in ops.touched(op)) {
      _chunks[k]?.mark();
      _dugAt[k] = _clock;
    }
    _groundCache.clear();
    // Si todo lo que muestra esta operación ya está armado, no hay trozo
    // nuevo que pedir: la cuenta entera (todas las cuevas y lo puesto)
    // espera a su turno de cada 0,5 s (`rendimiento.md` §10.8).
    final shown = ops.shownFor(op);
    for (final k in shown) {
      _dugNear[k] = _clock;
    }
    if (!shown.every(_chunks.containsKey)) {
      final near = vm.Vector3(op.x, op.y, op.z).distanceTo(_me) <= _drawRange;
      if (near) _addChunks(shown);
    }
    _grassAround(op);
    for (final f in groundListeners) {
      f(op);
    }
    if (cellListeners.isEmpty) return;
    for (final cell in _cellsOf(op)) {
      for (final f in cellListeners) {
        f(cell);
      }
    }
  }

  /// Las celdas de 0,15 u que toca la esfera de [op].
  Iterable<int> _cellsOf(DigOp op) sync* {
    final c = op.center;
    final len = c.length;
    final col = VoxelGrid.columnAt(c / len);
    final face = VoxelGrid.faceOfColumn(col);
    final i = VoxelGrid.iOf(col), j = VoxelGrid.jOf(col);
    final m =
        (op.radius / (VoxelGrid.localColumnWidth(col, _radius) * 0.9)).ceil() +
            1;
    final l0 = VoxelGrid.layerAt(_radius, len - op.radius);
    final l1 = VoxelGrid.layerAt(_radius, len + op.radius);
    for (var dj = -m; dj <= m; dj++) {
      for (var di = -m; di <= m; di++) {
        final ii = i + di, jj = j + dj;
        if (ii < 0 || jj < 0 || ii >= VoxelGrid.cells || jj >= VoxelGrid.cells) {
          continue;
        }
        final cc = VoxelGrid.columnKey(face, ii, jj);
        for (var l = l0; l <= l1; l++) {
          yield VoxelGrid.cellKey(cc, l);
        }
      }
    }
  }

  bool _onGame(int from, Map<String, Object?> d) {
    final k = d['k'];
    if (k is! String) return false;
    final s = coop.session;
    switch (k) {
      case 'cavar':
        if (s == null || s.isHost) return true;
        final op = DigOp.fromList(d['op']);
        final n = d['n'];
        if (op == null || n is! num) return true;
        final id = d['id'];
        final added = ops.confirm(n.toInt(), op, id: id is String ? id : null);
        for (final o in added) {
          _changed(o);
        }
        return true;
      case 'cavarPide':
        if (s == null || !s.isHost) return true;
        final op = DigOp.fromList(d['op']);
        final id = d['id'];
        if (op == null) return true;
        final n = ops.push(op);
        s.sendGame(DigOps.message(n, op, id: id is String ? id : null));
        _dirty = true;
        _changed(op);
        return true;
      case 'voxel':
        // Un cubito de la v1 (otra versión): como en la migración.
        if (s == null || !s.isHost) return true;
        final c = d['c'], m = d['m'];
        if (c is! num || m is! num) return true;
        final mi = m.toInt();
        if (mi < 0 || mi >= DigMaterial.values.length) return true;
        final op = DigOps.fromCell(
            c.toInt(), DigMaterial.values[mi], _radius,
            baseAt: _baseAtDir);
        final n = ops.push(op);
        s.sendGame(DigOps.message(n, op));
        _dirty = true;
        _changed(op);
        return true;
      case 'vxhola':
        if (s == null || !s.isHost) return true;
        s.sendGame({'k': 'vxmundo', 'para': '$from', 'w': ops.toJson()});
        return true;
      case 'vxmundo':
        if (s == null || s.isHost || d['para'] != '${s.localId}') return true;
        final w = (d['w'] as Map?)?.cast<String, Object?>();
        if (w == null) return true;
        ops.loadJson(w);
        _grassDirty = true;
        for (final f in groundListeners) {
          f(const DigOp(DigOpKind.add, 0, 0, 0, 1, 0));
        }
        for (final c in _chunks.values) {
          c.mark();
        }
        _groundCache.clear();
        _desiredNow = true;
        return true;
    }
    return false;
  }

  void _askWorld() {
    final s = coop.session;
    if (s == null) {
      _askedWorld = false;
      return;
    }
    if (_askedWorld || s.isHost) return;
    _askedWorld = true;
    s.sendGame({'k': 'vxhola'});
  }

  // ── Celdas para el agua (`water.md` §12) ───────────────────────────

  vm.Vector3 _cellCenter(int cell) {
    final col = VoxelGrid.columnOf(cell);
    return VoxelGrid.columnDirection(col) *
        (VoxelGrid.layerBottom(_radius, VoxelGrid.layerOf(cell)) +
            VoxelGrid.layer / 2);
  }

  ({double base, Biome biome, LinearColor color, List<DigOp> ops})
      _cellNature(int cell, vm.Vector3 p) {
    final col = VoxelGrid.columnOf(cell);
    final face = VoxelGrid.faceOfColumn(col);
    final u = VoxelGrid.edge(VoxelGrid.iOf(col)) + VoxelGrid.cellSize / 2;
    final v = VoxelGrid.edge(VoxelGrid.jOf(col)) + VoxelGrid.cellSize / 2;
    final g = _b.at(face, u, v);
    return (
      base: g.radius,
      biome: g.biome,
      color: g.color,
      ops: _digCells(VoxelGrid.chunkOfColumn(col)).at(p.x, p.y, p.z),
    );
  }

  DigMaterial? _cellEdit(int cell) {
    if (ops.isEmpty) return null;
    final p = _cellCenter(cell);
    final n = _cellNature(cell, p);
    if (n.ops.isEmpty) return null;
    if (!n.ops.any((o) => o.weight(p.x, p.y, p.z) > 0)) return null;
    final len = p.length;
    final natural = n.base - len > 0;
    final now = DigOps.densityWith(n.base, p.x, p.y, p.z, n.ops) > 0;
    if (now == natural) return null;
    if (!now) return DigMaterial.air;
    return DigOps.materialWith(
            p.x,
            p.y,
            p.z,
            n.base,
            n.ops,
            (d) => DigRules.layer(n.biome, n.color, d),
            DigRules.flatTop(n.biome, n.color))
        .m;
  }

  /// De qué es la celda de 0,15 u [cell] ahora (aire si está cavada).
  DigMaterial materialAt(int cell) {
    final p = _cellCenter(cell);
    final n = _cellNature(cell, p);
    final len = p.length;
    final f = n.ops.isEmpty
        ? n.base - len
        : DigOps.densityWith(n.base, p.x, p.y, p.z, n.ops);
    if (f <= 0) return DigMaterial.air;
    return DigOps.materialWith(
            p.x,
            p.y,
            p.z,
            n.base,
            n.ops,
            (d) => DigRules.layer(n.biome, n.color, d),
            DigRules.flatTop(n.biome, n.color))
        .m;
  }

  // ── Cuevas (§13) ──────────────────────────────────────────────────

  /// Se arman las cuevas de las regiones a menos de esto (u): más que
  /// [openDrawRange], así las bocas y barrancos ya están al acercarse.
  static const caveRange = 280.0;

  /// Las esferas enterradas de una cueva se mallan a menos de esto (u);
  /// las de la boca, a [openDrawRange] (se ven desde afuera).
  static const caveDrawRange = 40.0;

  /// Las bocas (`window`) y lo de las cuevas que llega al suelo (barrancos)
  /// se mallan a menos de esto y se sueltan a [openDropRange] (u): a 90 u
  /// no se veían ni desde el ave, y el dueño no encontraba ninguna
  /// (`cuevas_v2.md` §13.10). `ALAS_BOCAS_CERCA=1`: como antes (90 y
  /// 120 u), para comparar.
  static final openDrawRange = _bocasCerca ? 90.0 : 220.0;
  static final openDropRange = _bocasCerca ? 120.0 : 250.0;
  static final _bocasCerca = Platform.environment['ALAS_BOCAS_CERCA'] == '1';

  /// Región → su cueva (null: no tiene). Se arman en un isolate.
  final Map<(int, int, int), DigCave?> _caves = {};
  Set<(int, int, int)> _caveRegions = const {};
  double _cavesAt = -10;
  bool _cavesBuilding = false;

  /// Las cuevas cercanas: cada 1 s mira las regiones a [caveRange]; si
  /// cambiaron, arma las que faltan (en un isolate) y las pone en [ops].
  void _updateCaves() {
    // Lo que llegó del isolate se aplica aquí, dentro del cuadro (y de su
    // medida), no en la microtarea del `then`, que no se veía en ninguna
    // parte (rendimiento, 2026-12-14).
    final ready = _cavesReady;
    if (ready != null) {
      _cavesReady = null;
      _setCaves(ready);
      return;
    }
    if (_cavesBuilding || _clock - _cavesAt < 1) return;
    _cavesAt = _clock;
    final seed = _seed, config = game.config;
    if (seed == null || config == null) return;
    final want = DigCaves.regionsNear(_me, caveRange);
    if (setEquals(want, _caveRegions)) return;
    final missing = [
      for (final r in want)
        if (!_caves.containsKey(r)) r,
    ];
    if (missing.isEmpty) {
      _setCaves(want);
      return;
    }
    _cavesBuilding = true;
    final DigCaveJob job = (config: config, seed: seed, regions: missing);
    DigWorkers.instance.run(buildDigCaves, job).then((caves) {
      _cavesBuilding = false;
      if (seed != _seed) return;
      for (var i = 0; i < missing.length; i++) {
        _caves[missing[i]] = caves[i];
      }
      if (_caves.length > 64) {
        _caves.removeWhere((r, _) => !want.contains(r));
      }
      _cavesReady = want;
    }, onError: (Object e) {
      _cavesBuilding = false;
    });
  }

  /// Cuánto tardó el último [_setCaves] (µs) y cuántas veces corrió: la
  /// foto de la cueva los anota al recorrer (`picar.md` §5).
  int lastSetCavesUs = 0, setCavesCount = 0;
  Set<(int, int, int)>? _cavesReady;

  void _setCaves(Set<(int, int, int)> regions) {
    final sw = Stopwatch()..start();
    _setCavesNow(regions);
    lastSetCavesUs = sw.elapsedMicroseconds;
    setCavesCount++;
  }

  void _setCavesNow(Set<(int, int, int)> regions) {
    final before = _caveRegions;
    _caveRegions = regions;
    // En orden de región: igual en todas las máquinas.
    final sorted = regions.toList()
      ..sort((a, b) => a.$1 != b.$1
          ? a.$1 - b.$1
          : a.$2 != b.$2
              ? a.$2 - b.$2
              : a.$3 - b.$3);
    final list = <DigOp>[];
    final open = <DigOp>{};
    final parts = <({int start, Map<int, List<int>> chunks})>[];
    for (final r in sorted) {
      final c = _caves[r];
      if (c == null) continue;
      parts.add((
        start: list.length,
        chunks: c.byChunk ?? ops.indexByChunk(c.ops),
      ));
      list.addAll(c.ops);
      open.addAll(c.open);
    }
    caverns.shafts = [
      for (final r in sorted) ...?_caves[r]?.shafts,
    ];
    final o = ops;
    if (listEquals(list, o.natural)) return;
    // Cada red llega indexada por trozo del isolate (`picar.md` §16): una
    // son ~700 esferas y armar el índice aquí costaba ~15 ms.
    o.setNatural(list, open: open, parts: parts);
    _groundCache.clear();
    // Las bocas y barrancos nuevos cortan el pasto (v2.1): solo alrededor
    // de las de las regiones que entraron, y que llegan al suelo.
    for (final r in regions.difference(before)) {
      for (final op in _caves[r]?.open ?? const <DigOp>{}) {
        _grassAround(op);
      }
    }
    // Llegó o se fue una región: se empieza de nuevo, repartido en cuadros.
    _desiredRun = null;
    _desiredAt = -10;
    // Solo los trozos de las regiones que entraron o salieron.
    for (final r in regions.difference(before).union(before.difference(regions))) {
      final c = _caves[r];
      if (c == null) continue;
      for (final k in (c.byChunk ?? ops.indexByChunk(c.ops)).keys) {
        _chunks[k]?.mark();
      }
    }
  }

  double _coverAt = -10;

  /// Bajo techo de roca (§13): la cámara bajo el suelo natural y con roca
  /// encima (no en un pozo abierto). De 0 a 1 en los primeros 2,5 u.
  /// 4 veces por segundo; `WorldGame` lo suaviza.
  void _updateCover() {
    final sw = cavePhotoDir == null ? null : (Stopwatch()..start());
    _stepShell();
    if (sw != null) lastLaps['cascara'] = sw.elapsedMicroseconds;
    if (_clock - _coverAt < 0.25) return;
    _coverAt = _clock;
    final cam = game.cameraPosition;
    game.underground = coverAt(cam);
    // Hondo en las cuevas de ruido: la neblina oscura y la cáscara
    // (`cuevas_v2.md` §5).
    final len = cam.length;
    final depth = len < 1 ? 0.0 : _baseAtDir(cam / len) - len;
    game.caveDepth = depth;
    final t = ((depth - (_caveCeiling - 4)) / 4).clamp(0.0, 1.0);
    // Solo con roca encima: en el fondo de un barranco (v2.1) se ve el
    // cielo.
    game.deepCave = t * t * (3 - 2 * t) * game.underground;
  }

  /// Cuánto bajo el mar va el núcleo oscuro (u): más hondo que toda
  /// cueva (a lo sumo [CaveField.bottom] bajo un suelo de mar + 6) y que
  /// el fondo del mar (25 u).
  static const coreDepth = 90.0;

  Node? _core;

  /// El núcleo del planeta (`water.md` §16): una esfera oscura bajo todas
  /// las cuevas. El planeta es hueco por dentro: por una boca o un
  /// barranco, más allá de lo mallado se veía el cielo del otro lado.
  /// Ahora, oscuridad. Un draw, sin sombra ni reflejo.
  void _placeCore() {
    var core = _core;
    if (core == null) {
      final c = WorldGame.caveFogColor;
      final mat = UnlitMaterial()
        ..baseColorFactor = vm.Vector4(c.x * 0.6, c.y * 0.6, c.z * 0.6, 1);
      core = _core = Node(
        name: 'nucleo-planeta',
        mesh: Mesh(SphereGeometry(radius: 1, segments: 96, rings: 48), mat),
      )
        ..shadowCastingMode = ShadowCastingMode.off
        ..layers = RenderLayers.clouds;
      root.add(core);
    }
    // La cuerda de 96 lados queda hasta ~7 u adentro: más hondo, igual.
    core.scale = vm.Vector3.all(_radius - coreDepth);
  }

  /// Radio de la cáscara oscura alrededor de la cámara hondo en la cueva:
  /// tapa el cielo y la superficie (que desde abajo no se dibujan) más
  /// allá de las secciones cargadas ([caveSecRange]); la neblina de la
  /// cueva (`WorldGame.caveFogColor`) la funde con la roca.
  static const shellRadius = 26.0;

  Node? _shell;

  void _stepShell() {
    final on = game.deepCave > 0.02;
    var shell = _shell;
    if (shell == null) {
      if (!on) {
        _cullBehindShell(false);
        return;
      }
      final c = WorldGame.caveFogColor;
      final mat = UnlitMaterial()
        ..baseColorFactor = vm.Vector4(c.x, c.y, c.z, 1)
        ..doubleSided = true;
      shell = _shell = Node(
        name: 'cascara-cueva',
        mesh: Mesh(
            SphereGeometry(radius: shellRadius, segments: 24, rings: 12), mat),
      )..shadowCastingMode = ShadowCastingMode.off;
      root.add(shell);
    }
    shell.visible = on;
    if (on) shell.position = game.cameraPosition;
    _cullBehindShell(on);
    // Lo de la superficie entero tras la cáscara, sin mandar a dibujar
    // (`cuevas_v2.md` §13.9): cada cuadro con la cáscara puesta (los
    // parches cambian), una vez al sacarla.
    if (!keepSurfaceBehindShell && (on || _surfaceCulled)) {
      _surfaceCulled = on;
      game.terrain?.cullOutside(on ? game.cameraPosition : null, shellRadius);
    }
  }

  bool _surfaceCulled = false;

  /// Para comparar (`ALAS_SIN_CULL=1`): la superficie tras la cáscara se
  /// manda a dibujar como antes.
  static final keepSurfaceBehindShell =
      Platform.environment['ALAS_SIN_CULL'] == '1';

  /// Con la cáscara puesta, lo que queda entero más allá de ella no se ve:
  /// esas secciones no se dibujan (eran la mitad de los draws caminando
  /// por la caverna, `cuevas_v2.md` §5). Se rehace si la cámara se movió,
  /// giró o la cáscara cambió. Sin cáscara alcanza con 0,5 u o 0,07 rad:
  /// lo que entra por el borde en ese rato son 0,07 + 0,5/5,2 = 0,17 rad,
  /// dentro de [coneMargin] (más cerca de 5,2 u se dibuja siempre).
  void _cullBehindShell(bool on) {
    final cam = game.cameraPosition;
    final look = game.cameraLook;
    if (on == _culledOn &&
        _culledAt != null &&
        _culledAt!.distanceToSquared(cam) < (on ? 0.04 : 0.25) &&
        _culledLook.dot(look) > (on ? 0.9995 : 0.9976) &&
        ((_secs.length == _culledCount && showCount == _culledShows) ||
            // Lo que llega nace a la vista: arriba del suelo, esconder lo
            // que sobra puede esperar (corriendo llega algo casi en cada
            // cuadro, y se miraban todas; `rendimiento.md` §10.17).
            (!on && _clock - _culledClock < sweepEvery))) {
      return;
    }
    _culledClock = _clock;
    _culledShows = showCount;
    _culledOn = on;
    _culledAt = cam.clone();
    _culledLook.setFrom(look);
    _culledCount = _secs.length;
    // La sección más lejos de su centro: medio lado y media altura.
    const reach = 5.2;
    // El cono de la vista (v2.1, `cuevas_v2.md` §5): la diagonal de la
    // pantalla (16:9) más un margen; una sección entra si su esfera toca
    // el cono.
    final half = math.atan(math.tan(game.fovY / 2) * 2.05) + coneMargin;
    final cosHalf = math.cos(half), sinHalf = math.sin(half);
    bool visible(vm.Vector3 c, double r, bool cone) {
      final d2 = c.distanceToSquared(cam);
      final out = shellRadius + r;
      if (on && d2 >= out * out) return false;
      if (!cone || d2 <= r * r) return true;
      final dx = c.x - cam.x, dy = c.y - cam.y, dz = c.z - cam.z;
      final along = dx * look.x + dy * look.y + dz * look.z;
      // Distancia de la esfera al cono: dentro si toca.
      final across = math.sqrt(math.max(0.0, d2 - along * along));
      return along * sinHalf + r > across * cosHalf - 1e-9;
    }

    // Bajo tierra, además, solo lo que se alcanza por aire desde la cámara
    // (la oclusión por conectividad, `cuevas_v2.md` §5).
    final reached = on && occlusion
        ? _reachFrom(cam, (c) => visible(c, reach, true))
        : null;
    lastReached = reached?.length ?? -1;
    // Los hongos y sus halos, solo los de lo alcanzado (se rehacen a lo
    // sumo cada 0,5 s): sin dibujar ni girar cada cuadro los de detrás de
    // la roca.
    if (!_sameReach(reached)) {
      _reached = reached;
      _glowDirty = true;
    }
    for (final e in _secs.entries) {
      final sec = e.value;
      final node = sec.node;
      // Las de un lote que todavía no se armó (espera [batchSettle] s
      // quieto) siguen en la escena: también se recortan. Antes se
      // saltaban, y volando, sin ningún lote armado, se dibujaban todas
      // (89 draws de picado donde se veían 26).
      if (node == null || node.parent == null) continue;
      final c = sec.center ??= _sectionCenter(e.key);
      // Por el cono, todas (sin sombra, `cuevas_v2.md` §13.6).
      final show = visible(c, reach, true) &&
          (reached == null || reached.contains(e.key)) &&
          (on ||
              !_buriedOps(e.key, sec) ||
              c.distanceTo(cam) < buriedSeen + reach);
      if (node.visible != show) node.visible = show;
    }
    for (final e in _secs.entries) {
      final w = e.value.water;
      if (w == null) continue;
      final c = e.value.center ??= _sectionCenter(e.key);
      final show = visible(c, reach, true) &&
          (reached == null || reached.contains(e.key));
      if (w.visible != show) w.visible = show;
    }
    for (final b in _batches.values) {
      final node = b.node;
      if (node == null) continue;
      // Por el cono, sin margen: ya no dan sombra (`cuevas_v2.md` §13.6).
      final show = visible(b.center, b.reach, true) &&
          (reached == null || b.members.any(reached.contains)) &&
          (on ||
              !b.buried ||
              b.center.distanceTo(cam) < buriedSeen + b.reach);
      if (node.visible != show) node.visible = show;
    }
  }

  /// Lo alcanzado por la última búsqueda (null: sin oclusión).
  Set<int>? _reached;

  bool _sameReach(Set<int>? r) {
    final old = _reached;
    if (old == null || r == null) return old == r;
    return old.length == r.length && old.containsAll(r);
  }

  /// La oclusión por conectividad (se apaga para medir).
  static bool occlusion = true;

  /// Cuántas secciones alcanzó la última búsqueda (−1: no se hizo).
  int lastReached = -1;

  /// Las secciones que se ven por aire desde la cámara (`cuevas_v2.md`
  /// §5): una búsqueda a lo ancho desde la suya que cruza de una a otra
  /// solo si el lado por el que entró se une por aire con el de salida,
  /// nunca en contra de una dirección ya tomada (así no rodea la roca
  /// para volver) y solo hacia secciones dentro de [inView]. null si llega
  /// al borde de una cara del cubo (ahí no hay vecinas: se dibuja todo lo
  /// del cono).
  Set<int>? _reachFrom(vm.Vector3 cam, bool Function(vm.Vector3) inView) {
    final len = cam.length;
    if (len < 1) return null;
    final f = VoxelGrid.faceUv(cam / len);
    final start = VoxelGrid.sectionKey(
        VoxelGrid.chunkAtUv(f.face, f.u, f.v),
        VoxelGrid.sectionOfLayer(VoxelGrid.layerAt(_radius, len)));
    final reached = <int>{start};
    final keys = <int>[start], entered = <int>[-1], dirs = <int>[0];
    // A lo sumo [reachBudgetUs]: la primera vez en un lugar las secciones
    // sin cargar miran el suelo (cuadros de 30 ms). Si no alcanza, ese
    // cuadro va solo con el cono, y lo mirado queda en `_ghosts`.
    final sw = Stopwatch()..start();
    for (var i = 0; i < keys.length; i++) {
      if ((i & 31) == 31 && sw.elapsedMicroseconds > reachBudgetUs) {
        _culledAt = null;
        return null;
      }
      final key = keys[i], from = entered[i], went = dirs[i];
      final links = _linksOf(key);
      for (var side = 0; side < 6; side++) {
        if (went & (1 << (side ^ 1)) != 0) continue;
        if (from >= 0 && !DigLinks.joins(links, from, side)) continue;
        final near = _neighborKeys(key, touches: 1 << side);
        if (near.isEmpty) return null;
        final next = near.first;
        if (reached.contains(next)) continue;
        final c = _secs[next]?.center ?? _ghostOf(next).center;
        if (!inView(c)) continue;
        reached.add(next);
        keys.add(next);
        entered.add(side ^ 1);
        dirs.add(went | (1 << side));
      }
    }
    return reached;
  }

  /// Las uniones de [key]: las de su malla; sin sección, aire si toca el
  /// suelo o está por encima (ahí dibuja el terreno), roca si no.
  int _linksOf(int key) {
    final sec = _secs[key];
    if (sec != null) return sec.built ? sec.links : DigLinks.all;
    return _ghostOf(key).links;
  }

  static const reachBudgetUs = 3000;

  /// Centro y uniones de las secciones sin cargar (no cambian: salen del
  /// suelo natural). Al entrar a una cueva la búsqueda pasaba por cientos
  /// y cada una miraba el suelo: cuadros de 20–26 ms (2026-12-14).
  final Map<int, ({vm.Vector3 center, int links})> _ghosts = {};

  ({vm.Vector3 center, int links}) _ghostOf(int key) {
    final g = _ghosts[key];
    if (g != null) return g;
    if (_ghosts.length > 60000) _ghosts.clear();
    final c = _sectionCenter(key);
    final len = c.length;
    const half = VoxelGrid.sectionLayers * VoxelGrid.layer / 2;
    final links =
        len + half + 1 > _baseAtDir(c / len) ? DigLinks.all : DigLinks.none;
    return _ghosts[key] = (center: c, links: links);
  }

  /// Margen del cono de la vista (rad): girar la cámara rápido no deja ver
  /// un hueco antes del recálculo del cuadro siguiente.
  static const coneMargin = 0.2;

  final vm.Vector3 _culledLook = vm.Vector3(0, 0, 1);
  int _culledShows = -1;

  vm.Vector3? _culledAt;
  double _culledClock = -1;

  /// Cada cuánto (s) se vuelven a recortar todas porque llegó una.
  static const sweepEvery = 0.15;
  bool _culledOn = false;
  int _culledCount = -1;

  /// Cuánto techo de roca hay sobre [p] (0..1, §13).
  double coverAt(vm.Vector3 p) {
    final len = p.length;
    if (len < 1) return 0;
    final d = p / len;
    final natural = _baseAtDir(d);
    if (natural - len < DigOps.coverStart) return 0;
    return DigOps.roofCover(natural, surfaceAt(d), len);
  }

  /// Hasta dónde se malla [op]: las cuevas enterradas, de cerca.
  double _rangeOf(DigOp op) => !ops.isNatural(op)
      ? _drawRange
      : ops.isOpen(op) || op.kind == DigOpKind.window
          ? openDrawRange
          : caveDrawRange;

  // ── Trozos re-mallados (§5) ────────────────────────────────────────

  /// Se arman a menos de [_drawRange] u y se sueltan a [_dropRange].
  static const _drawRange = 90.0, _dropRange = 120.0;

  final Map<int, _Chunk> _chunks = {};
  final Map<int, double> _wanted = {};
  final Map<DigOp, Set<int>> _shownCache = {};
  double _desiredAt = -10;

  /// La cuenta de los trozos deseados a medio hacer ([_desiredSteps]).
  Iterator<String>? _desiredRun;

  /// Lo pidió el jugador (picó, puso agua): toda la cuenta en este cuadro.
  bool _desiredNow = true;

  /// Lo que gasta por cuadro la cuenta de los trozos deseados (µs): de una
  /// vez, cada 0,5 s, era un pico de ~8 ms volando (`rendimiento.md` §4.9).
  static const desiredBudgetUs = 700;
  int _building = 0;

  /// Las secciones (`cuevas_v2.md` §5): las de las columnas picadas y las
  /// de las cuevas de ruido alrededor del viajero bajo tierra.
  final Map<int, _Section> _secs = {};

  /// Los trozos con operaciones listos (todas sus secciones malladas): bajo
  /// ellos se hunde el terreno de alturas.
  ///
  /// Una malla nueva que todavía entra calada (fundido) no tapa: hasta que
  /// termina, el terreno sigue debajo. Lo ya hundido queda hundido
  /// (`cuevas_v2.md` §13.12).
  Set<int> _meshedChunks() => _sunkNow = {
        for (final e in _chunks.entries)
          if (_chunkReady(e.value) &&
              (_sunkNow.contains(e.key) || !_chunkFading(e.value)))
            e.key,
      };
  Set<int> _sunkNow = {};

  bool _chunkFading(_Chunk c) =>
      !_HoleWatch.old &&
      _fadingIn.isNotEmpty &&
      c.secs.any((k) => _fadingIn.containsKey(_secs[k]?.node));

  /// Los trozos soltados que se siguen dibujando hasta que el terreno
  /// vuelve a cerrar su suelo ([TerrainRenderer.sinkApplied]): si la malla
  /// se iba antes, por un momento se veía a través del suelo.
  final Map<int, _Chunk> _closing = {};
  _HoleWatch? _holeWatch;

  void _stepClosing() {
    if (_closing.isEmpty) return;
    final terrain = game.terrain;
    for (final k in _closing.keys.toList()) {
      if (terrain != null && !terrain.sinkApplied(k) && !_HoleWatch.old) {
        continue;
      }
      for (final key in _closing.remove(k)!.secs) {
        final sec = _secs[key];
        if (sec == null) continue;
        sec.byOps = false;
        _maybeDrop(key, sec);
      }
    }
  }

  bool _chunkReady(_Chunk c) =>
      c.secs.isNotEmpty && c.secs.every((k) => _secs[k]?.built ?? false);

  /// Si el trozo [k] ya tiene su malla (todas sus secciones).
  bool chunkMeshed(int k) {
    final c = _chunks[k];
    return c != null && _chunkReady(c);
  }

  /// Desde dónde las secciones de las cuevas generadas van a media
  /// resolución, y hasta dónde vuelven a entera (u, con margen para que no
  /// salten de una a otra).
  /// Con 26–34 u, ir y venir delante de una boca re-mallaba ~870
  /// secciones en 24 s. Con 18–28 u o 16–30 u el barranco bajaba de 1,3
  /// a ~0,85 millones de triángulos, pero volvían 530–630 re-malladas en
  /// 24 s y el p95 por la superficie no mejoró (2026-12-14): 24–40 u.
  static const lodFar = 40.0, lodNear = 24.0;
  static const lodHold = 2.0;

  /// Desde dónde van a cuarta resolución (puntos cada 0,6 u, 16 veces
  /// menos triángulos que la entera) y hasta dónde vuelven a media: las
  /// bocas y barrancos se mallan hasta [openDrawRange] y de lejos el
  /// detalle fino no se ve (`cuevas_v2.md` §13.10). `ALAS_LOD4=0` lo apaga
  /// (para comparar).
  static final lodFar4 =
      Platform.environment['ALAS_LOD4'] == '0' ? double.infinity : 90.0;
  static const lodNear4 = 80.0;

  /// Cambia la resolución de las secciones de picado de las cuevas
  /// generadas según la distancia (2 veces por segundo); las que cambian se
  /// re-mallan en el lugar, y sus vecinas de media, con faldón.
  int _lodFor(int key, _Section sec, vm.Vector3 me) {
    if (!_allNatural(VoxelGrid.chunkOfSection(key))) return 1;
    final d = (sec.center ??= _sectionCenter(key)).distanceTo(me);
    if (d < lodNear) return 1;
    if (d > lodFar4) return 4;
    if (d > lodFar && d < lodNear4) return 2;
    // En las franjas de margen sigue como estaba (entera o media de
    // 24 a 40 u, media o cuarta de 80 a 90 u).
    if (d <= lodFar) return sec.lod == 4 ? 2 : sec.lod;
    return sec.lod == 1 ? 2 : sec.lod;
  }

  void _updateLod() {
    final me = _me;
    for (final e in _secs.entries) {
      final sec = e.value;
      if (!sec.byOps) continue;
      final want = _lodFor(e.key, sec, me);
      if (want == sec.lod) {
        sec.lodSince = null;
        continue;
      }
      // Que lo pida [lodHold] s seguidos (yendo y viniendo delante de una
      // boca cambiaban ~210 por paseo).
      if (sec.built) {
        final since = sec.lodSince ??= _clock;
        if (_clock - since < lodHold) continue;
      }
      sec.lodSince = null;
      final finer = want < sec.lod;
      sec.lod = want;
      if (sec.built) applyLaps['#lod'] = (applyLaps['#lod'] ?? 0) + 1;
      if (!sec.built && !sec.building) continue;
      sec.mark();
      // Solo al volver a entera las vecinas de media necesitan faldón (al
      // pasar a media, el que tenían queda adentro y no se ve).
      if (finer) {
        for (final nk in _neighborKeys(e.key)) {
          final ns = _secs[nk];
          if (ns != null && ns.built && ns.stride > want) ns.mark();
        }
      }
    }
  }

  /// Lo que se gasta por cuadro en rehacer trozos cambiados (µs): al
  /// llegar las cuevas de una región se marcaban cientos y de una vez eran
  /// cuadros de 80 ms (rendimiento, 2026-12-14). El primero siempre.
  static const chunkBudgetUs = 1500;

  void _refreshDirtyChunks() {
    List<MapEntry<int, _Chunk>>? dirty;
    for (final e in _chunks.entries) {
      if (e.value.dirty) (dirty ??= []).add(e);
    }
    if (dirty == null) return;
    // Los más cercanos primero.
    // (Por la dirección: el centro con el suelo cuesta una muestra de
    // ruido por trozo, y llegan a ser cientos.)
    if (dirty.length > 1) {
      final me = _me.normalized();
      final key = <int, double>{
        for (final e in dirty) e.key: -_chunkDir(e.key).dot(me),
      };
      dirty.sort((a, b) => key[a.key]!.compareTo(key[b.key]!));
    }
    final sw = Stopwatch()..start();
    for (final e in dirty) {
      _refreshChunk(e.key, e.value);
      if (sw.elapsedMicroseconds > chunkBudgetUs) break;
    }
  }

  /// Rehace la lista de secciones del trozo picado [k] (su rango cambió).
  void _refreshChunk(int k, _Chunk c) {
    final list = _opsOf(k);
    // Si sus operaciones no cambiaron (llegó o se fue una región de
    // cuevas que no lo toca), sus secciones no se re-mallan (rendimiento,
    // 2026-12-14: ~700 re-malladas en 24 s por la superficie sin picar).
    final sig = Object.hashAll(list);
    final same = c.sig == sig && c.secs.isNotEmpty;
    c.sig = sig;
    final r = digRangeOf(_b, k, list);
    final want = {
      for (final s in sectionsBetween(_radius, r.lo, r.hi))
        VoxelGrid.sectionKey(k, s),
    };
    for (final key in c.secs) {
      if (want.contains(key)) continue;
      final sec = _secs[key];
      if (sec == null) continue;
      sec.byOps = false;
      _maybeDrop(key, sec);
    }
    for (final key in want) {
      final sec = _secs[key] ??= _Section();
      final was = sec.byOps;
      sec.byOps = true;
      // La resolución desde el principio (si no, se mallaba entera y a
      // los 0,5 s otra vez a media).
      if (!was && !sec.built) sec.lod = _lodFor(key, sec, _me);
      if (!(same && was)) sec.mark();
      // Las vecinas de media resolución pasan a entera, y las de media
      // que quedan al lado se re-mallan con faldón (`cuevas_v2.md` §5).
      // Solo las que de verdad cambian de resolución: antes se re-mallaban
      // las 6 vecinas siempre, también las enteras (rendimiento,
      // 2026-12-14: ~280 re-malladas por la superficie sin picar).
      if (!was) {
        for (final nk in _neighborKeys(key)) {
          final n = _secs[nk];
          if (n == null) continue;
          if (n.built && n.stride == _strideOf(nk, n)) continue;
          n.mark();
          if (!n.built) continue;
          for (final nk2 in _neighborKeys(nk)) {
            final ns = _secs[nk2];
            if (ns != null && ns.built && ns.stride > 1) ns.mark();
          }
        }
      }
    }
    c.secs = want;
    c.dirty = false;
  }

  void _maybeDrop(int key, _Section sec) {
    if (sec.byOps || sec.byCave) return;
    _secs.remove(key);
    if (sec.spots.isNotEmpty) _glowDirty = true;
    if (sec.water != null) {
      root.remove(sec.water!);
      sec.water = null;
    }
    // En su lote: sale de él (está al borde del alcance, tras la cáscara o
    // la neblina).
    if (sec.inBatch) {
      final bk = sec.batchKey;
      _leaveBatch(key, sec);
      // Lejos: el lote puede seguir dibujándola un rato ([batchSettle]).
      if (bk != null && !_urgentBatches.contains(bk)) _settleBatch(bk);
      // Su nodo suelto ya no estaba en la escena (lo dibujaba el lote).
      if (sec.node != null) _detach(sec.node!);
    } else if (sec.node != null) {
      _fadeOut(sec.node!);
    }
  }

  /// Desde dónde (u) los trabajos van de a uno.
  static const farJobs = 60.0;

  /// Trabajos de mallado a la vez. `ALAS_PICADO=0` los detiene, para medir
  /// cuánto frenan (`rendimiento.md` §10.13).
  static final jobLimit =
      int.tryParse(Platform.environment['ALAS_PICADO'] ?? '') ?? 2;

  /// Qué secciones se mandan a armar, para medir (`rendimiento.md` §10.13):
  /// tipo, distancia y si ya estaba armada.
  static final Map<String, int> tally = {};

  void _tally(int key, _Section c) {
    if (SubLaps.sink == null) return;
    final d = (c.center ??= _sectionCenter(key)).distanceTo(_me);
    final k = VoxelGrid.chunkOfSection(key);
    final kind = c.byOps
        ? (_onlyBuried(k) ? 'enterrada' : (_allNatural(k) ? 'boca' : 'picada'))
        : 'cueva';
    final far = d < 40 ? '<40' : (d < 90 ? '<90' : '>90');
    final name = '$kind$far${c.built ? ' otra vez' : ''} x${_strideOf(key, c)}';
    tally[name] = (tally[name] ?? 0) + 1;
  }

  void _syncChunks() {
    // Con la foto de la cueva, cada parte por separado (¿qué tarda?).
    final sw = cavePhotoDir == null && SubLaps.sink == null
        ? null
        : (Stopwatch()..start());
    void sub(String name) {
      if (sw == null) return;
      lastLaps[name] = sw.elapsedMicroseconds;
      sw.reset();
    }

    _stepDesired();
    sub('deseados');
    _refreshDirtyChunks();
    sub('rangos');
    _showQueued();
    sub('mostrar');
    _updateGlow();
    sub('brillos');
    _updateCaveSecs();
    sub('secciones');
    // Hasta 2 trabajos a la vez; cada uno con las secciones pendientes más
    // cercanas (sin ordenar todas: pueden ser cientos).
    final terrain = game.terrain, config = game.config;
    if (terrain == null || config == null || _building >= jobLimit) return;
    // Primero las de adelante: la distancia se mide desde donde estará el
    // viajero en [leadTime] s (volando a 25 u/s bajo tierra, las de atrás
    // se llevaban la mitad de los trabajos).
    final me = _ahead();
    const batch = 6;
    final pick = <MapEntry<int, _Section>>[];
    final dist = <double>[];
    final look = _Section.pending;
    _Section.pending = false;
    for (final e in look ? _secs.entries : const <MapEntry<int, _Section>>[]) {
      final c = e.value;
      if (!c.stale) continue;
      _Section.pending = true;
      if (c.building || _justDug(e.key, c)) continue;
      final d = (c.center ??= _sectionCenter(e.key)).distanceToSquared(me);
      if (pick.length < batch) {
        pick.add(e);
        dist.add(d);
        continue;
      }
      var worst = 0;
      for (var i = 1; i < dist.length; i++) {
        if (dist[i] > dist[worst]) worst = i;
      }
      if (d < dist[worst]) {
        pick[worst] = e;
        dist[worst] = d;
      }
    }
    // Lo recién picado va primero, y entero.
    final dug = _dugJob() ?? const [];
    if (dug.isNotEmpty) {
      pick
        ..clear()
        ..addAll(dug);
    }
    if (pick.isEmpty) return;
    // Lo lejano, de a un trabajo: con dos hilos a la vez corriendo por el
    // bosque el cuadro entero iba más lento (`rendimiento.md` §10.13).
    if (dug.isEmpty &&
        _building > 0 &&
        dist.reduce(math.min) > farJobs * farJobs) {
      return;
    }
    // Las de las columnas picadas, de a 2 (que se vea el picado enseguida);
    // las de las cuevas, de a [batch].
    if (dug.isEmpty && pick.any((e) => e.value.byOps)) {
      final ordered = [
        for (var i = 0; i < pick.length; i++) (pick[i], dist[i]),
      ]..sort((x, y) => x.$2.compareTo(y.$2));
      pick
        ..clear()
        ..addAll(ordered.take(2).map((x) => x.$1));
    }
    final revs = <int, int>{};
    for (final e in pick) {
      _tally(e.key, e.value);
      e.value.building = true;
      e.value.stale = false;
      revs[e.key] = e.value.rev;
      // Una de resolución entera que aparece al lado de una de media ya
      // hecha: esa se re-malla con faldón (`cuevas_v2.md` §5).
      if (!e.value.built && _strideOf(e.key, e.value) == 1) {
        for (final nk in _neighborKeys(e.key)) {
          final ns = _secs[nk];
          if (ns != null && ns.built && ns.stride > 1 && !ns.building) {
            ns.mark();
          }
        }
      }
    }
    _building++;
    final seed = _seed;
    final DigChunkJob job = (
      config: config,
      caves: true,
      chunks: [
        for (final e in pick)
          (
            section: e.key,
            sides: e.value.byOps
                ? _sides(VoxelGrid.chunkOfSection(e.key))
                : DigSides.lowI | DigSides.highI | DigSides.lowJ | DigSides.highJ,
            ops: [
              for (final o in _opsOf(VoxelGrid.chunkOfSection(e.key))) o.toList()
            ],
            cave: _hasCave(VoxelGrid.chunkOfSection(e.key)),
            stride: e.value.stride = _strideOf(e.key, e.value),
            skirt: e.value.stride > 1 ? _skirtOf(e.key, e.value.stride) : 0,
          ),
      ],
    );
    final asked = Stopwatch()..start();
    DigWorkers.instance.run(buildDigChunks, job).then((meshes) {
      _building--;
      if (seed != _seed) return;
      if (dug.isNotEmpty) {
        dugMs = asked.elapsedMicroseconds / 1000;
        dugWorstMs = math.max(dugWorstMs, dugMs);
      }
      for (final m in meshes) {
        final c = _secs[m.chunk];
        if (c == null) continue;
        c.building = false;
        if (c.rev != revs[m.chunk]) c.stale = true;
        lastSectionUs = m.buildUs;
        sectionBuilds++;
        if (c.built) sectionRebuilds++;
        if (m.isEmpty) sectionEmpty++;
        // Lo picado por el jugador y las vacías, enseguida; las de las
        // cuevas (también bocas y barrancos, que son de picado), en la
        // cola con presupuesto por cuadro ([_showQueued]): subir muchas
        // mallas juntas trababa el cuadro.
        if (m.isEmpty ||
            dug.isNotEmpty ||
            (c.byOps && !_allNatural(VoxelGrid.chunkOfSection(m.chunk)))) {
          _show(m.chunk, c, m);
        } else {
          _toShow.add((m.chunk, m));
        }
      }
    }, onError: (Object e) {
      _building--;
      for (final e in pick) {
        e.value
          ..building = false
          ..stale = true;
      }
    });
  }

  /// Lo que tardó la última sección en el isolate (µs) y cuántas van.
  int lastSectionUs = 0, sectionBuilds = 0;

  /// De esas, cuántas ya tenían malla (re-mallado) y cuántas salieron
  /// vacías (para medir, `cuevas_v2.md` §12).
  int sectionRebuilds = 0, sectionEmpty = 0;

  /// Agrega ya los trozos [need] (el jugador picó o puso algo ahí) sin
  /// rehacer la cuenta entera, que tardaba 7–8 ms en un cuadro: solo ellos,
  /// las esquinas en L que forman con los que ya están y los bordes de sus
  /// vecinos. La cuenta sigue después, en pasos (`rendimiento.md` §10.15).
  void _addChunks(Set<int> need) {
    // Lo mostrado a dos trozos a la redonda alcanza para las esquinas.
    final local = {...need};
    const last = VoxelGrid.chunks - 1;
    Iterable<int> around(int k, int reach) sync* {
      final face = VoxelGrid.faceOfChunk(k);
      final a = VoxelGrid.ciOf(k), b = VoxelGrid.cjOf(k);
      for (var x = math.max(0, a - reach); x <= math.min(last, a + reach); x++) {
        for (var y = math.max(0, b - reach);
            y <= math.min(last, b + reach);
            y++) {
          yield VoxelGrid.chunkKey(face, x, y);
        }
      }
    }

    for (final k in need) {
      local.addAll(around(k, 2).where(_chunks.containsKey));
    }
    for (final _ in _fillSteps(local)) {}
    final fresh = [
      for (final k in local)
        if (!_chunks.containsKey(k)) k,
    ];
    if (fresh.isEmpty) return;
    for (final k in fresh) {
      _chunks[k] = (_closing.remove(k) ?? _Chunk())..mark();
    }
    _refreshSides({for (final k in fresh) ...around(k, 1)});
    // La que iba a medias no los conoce: empieza de nuevo.
    _desiredRun = null;
    _desiredAt = -10;
  }

  /// Cambiaron los vecinos de [keys]: sus bordes se rehacen.
  void _refreshSides(Iterable<int> keys) {
    for (final k in keys) {
      final c = _chunks[k];
      if (c == null) continue;
      final sides = _sides(k);
      if (c.sides == sides) continue;
      c.sides = sides;
      for (final key in c.secs) {
        _secs[key]?.mark();
      }
    }
    if (_trial != 'sinhundir') game.terrain?.setSinks(_meshedChunks());
    _groundCache.clear();
  }

  void _stepDesired() {
    final now = _desiredNow;
    if (now) {
      _desiredNow = false;
      _desiredRun = null;
    } else if (_desiredRun == null && _clock - _desiredAt <= 0.5) {
      return;
    }
    final run = _desiredRun ??= () {
      _desiredAt = _clock;
      return _desiredSteps(alone: now).iterator;
    }();
    final sw = Stopwatch()..start();
    // En `--medir`, cuánto se lleva cada paso: el que no se puede cortar
    // hace el pico.
    var at = 0;
    void lap(String name) {
      if (SubLaps.sink == null) return;
      final us = sw.elapsedMicroseconds;
      lastLaps['des-$name'] = (lastLaps['des-$name'] ?? 0) + us - at;
      at = us;
    }

    while (run.moveNext()) {
      lap(run.current);
      if (run.current == _waiting) return;
      if (!now && sw.elapsedMicroseconds > desiredBudgetUs) return;
    }
    lap('aplicar');
    _desiredRun = null;
    _updateLod();
    lap('lod');
  }

  /// El paso en que la cuenta espera a otro hilo: sigue el cuadro que viene.
  static const _waiting = 'espera';

  /// Las últimas esquinas y de qué trozos eran.
  Set<int> _cornersOf = const {};
  Int64List _corners = Int64List(0);

  /// La cuenta de los trozos deseados, en pasos cortos. No cambia nada
  /// hasta el último: si llega o se va una región a medias, se tira y se
  /// empieza de nuevo.
  ///
  /// [alone]: todo aquí, sin esperar a otro hilo (lo pidió el jugador).
  Iterable<String> _desiredSteps({required bool alone}) sync* {
    final me = _me.clone();
    final want = <int>{};
    // Sin un Vector3 ni una búsqueda en el conjunto de las cuevas por
    // operación (eran ~20 000 cada 0,5 s: «deseados» 7 ms): las de las
    // cuevas, región por región; las del jugador, aparte.
    final mx = me.x, my = me.y, mz = me.z;
    bool within(DigOp op, double range) {
      final dx = op.x - mx, dy = op.y - my, dz = op.z - mz;
      return dx * dx + dy * dy + dz * dz <= range * range;
    }

    // Lo lejano entra y sale por bloques enteros ([farBlock]).
    bool blockWithin(double x, double y, double z, double range) =>
        _block2(x, mx) + _block2(y, my) + _block2(z, mz) <= range * range;

    var n = 0;
    for (final r in _caveRegions.toList()) {
      final c = _caves[r];
      if (c == null) continue;
      for (final op in c.ops) {
        if ((++n & 31) == 0) yield 'cuevas';
        // Primero lo barato: buscar la operación en un conjunto saca el
        // hash de sus 8 campos.
        if (!blockWithin(op.x, op.y, op.z, openDrawRange) &&
            !within(op, caveDrawRange)) {
          continue;
        }
        if (!within(op, caveDrawRange) &&
            op.kind != DigOpKind.window &&
            !c.open.contains(op)) {
          continue;
        }
        // Las cuevas no cambian: sin margen de vecinos (§13).
        want.addAll(_shownCache[op] ??= ops.touched(op));
      }
    }
    for (final op in ops.placed.toList()) {
      if ((++n & 31) == 0) yield 'puestas';
      if (!within(op, _drawRange)) continue;
      want.addAll(_shownCache[op] ??= ops.shownFor(op));
    }
    _wanted.removeWhere((k, t) => _clock - t > 5);
    for (final k in _wanted.keys) {
      if (_chunkCenter(k).distanceTo(me) < _drawRange) want.add(k);
    }
    // Una red de cuevas son ~700 esferas por región (§16): con 8192 el
    // caché se vaciaba a cada rato.
    if (_shownCache.length > 32768) _shownCache.clear();
    yield 'pedidas';
    // Lo que se queda: lo deseado y lo que todavía no se suelta por
    // distancia. Las esquinas en L se rellenan sobre ese conjunto y no al
    // revés: si un trozo se quedaba por ser la diagonal de otros, un
    // bloque de 2 × 2 se sostenía a sí mismo para siempre (los trozos se
    // juntaban al volar sobre las cuevas: 6,5 GB a los 30 min).
    final held = <int>{};
    for (final k in _chunks.keys.toList()) {
      if ((++n & 15) == 0) yield 'quedan';
      if (want.contains(k) || !ops.hasOps(k)) continue;
      final at = _chunks[k]!.center ??= _chunkCenter(k);
      final dist = at.distanceTo(me);
      if (dist < caveDrawRange + 15 ||
          (!_onlyBuried(k) &&
              (dist < _dropRange ||
                  (blockWithin(at.x, at.y, at.z, openDropRange) &&
                      _allNatural(k))))) {
        held.add(k);
      }
    }
    yield 'quedan';
    // Lo mismo que [keepChunks], en pasos.
    final keep = {...want, ...held};
    if (alone) {
      fillCorners(keep);
    } else if (_cornersOf.length == keep.length && _cornersOf.containsAll(keep)) {
      // Lo mismo que la vez pasada (quieto, o sin nada nuevo cerca).
      keep.addAll(_corners);
    } else {
      // Mirar las esquinas de cientos de trozos era casi toda la cuenta:
      // va a otro hilo (`rendimiento.md` §10.18). Si algo cambia mientras
      // tanto, esta cuenta se tira entera como siempre.
      Int64List? back;
      var failed = false;
      WorkerPool.shared
          .run(cornersFor, Int64List.fromList(keep.toList()), first: true)
          .then((r) => back = r, onError: (Object _) {
        failed = true;
      });
      while (back == null && !failed) {
        yield _waiting;
      }
      if (back case final corners?) {
        _cornersOf = {...keep};
        _corners = corners;
        keep.addAll(corners);
      } else {
        fillCorners(keep);
      }
    }
    yield 'esquinas';
    var changed = false;
    for (final k in keep) {
      if (_chunks.containsKey(k)) continue;
      // Si se estaba yendo, vuelve con lo que ya tenía.
      _chunks[k] = (_closing.remove(k) ?? _Chunk())..mark();
      changed = true;
    }
    for (final k in _chunks.keys.toList()) {
      if (keep.contains(k)) continue;
      _closing[k] = _chunks.remove(k)!;
      changed = true;
    }
    if (changed) {
      // Cambian los vecinos: los bordes se rehacen.
      _refreshSides(_chunks.keys);
    }
  }

  /// Lado del bloque (u) con que entran y salen las bocas y barrancos
  /// lejanos. De a un trozo (2,4 u), cada uno que llegaba o se iba en el
  /// borde cambiaba los lados de sus vecinos y los rehacía: corriendo,
  /// 1 200 re-malladas en 90 s a más de 90 u (`rendimiento.md` §10.13).
  static const farBlock = 24.0;

  /// La distancia² en un eje de [me] al centro del bloque de [x].
  static double _block2(double x, double me) {
    final d = ((x / farBlock).floorToDouble() + 0.5) * farBlock - me;
    return d * d;
  }

  // ── Cuevas de ruido: secciones alrededor del viajero (`cuevas_v2.md` §5)

  /// Alcance de las secciones de cueva: en el plano y hacia abajo y arriba
  /// del viajero (u). Se sueltan [caveSecKeep] u más lejos.
  static const caveSecRange = 24.0, caveSecDown = 18.0, caveSecUp = 20.0;
  static const caveSecKeep = 12.0;

  /// Hondura (u bajo el suelo natural) desde la que se cargan.
  static const caveSecDepth = 3.0;

  /// Sección → si puede tener cueva (lo dice un isolate con la rejilla
  /// gruesa; no cambia con la semilla).
  final Map<int, bool> _occ = {};
  bool _occBusy = false;
  double _caveSecsAt = -10;
  vm.Vector3? _caveSecsFrom;

  /// Dónde cargar cuevas: si el viajero está bajo tierra, adelante de él
  /// ([_ahead]; el disco de [caveSecRange] u igual lo cubre).
  vm.Vector3? _caveAnchor() {
    final me = _me;
    final len = me.length;
    if (len < 1) return null;
    final g = _baseAtDir(me / len);
    if (g - len < caveSecDepth) return null;
    return _ahead();
  }

  /// Velocidad del viajero (u/s), suavizada, para cargar adelante.
  final vm.Vector3 _vel = vm.Vector3.zero();
  vm.Vector3? _velFrom;
  double _velAt = 0;

  /// Cuánto se adelanta la carga (s) y hasta dónde (u).
  static const leadTime = 0.6, leadMax = 18.0;

  /// Donde estará el viajero en [leadTime] s (a lo sumo [leadMax] u).
  vm.Vector3 _ahead() {
    final me = _me;
    final from = _velFrom;
    final dt = _clock - _velAt;
    if (from == null || dt > 1) {
      _velFrom = me.clone();
      _velAt = _clock;
      _vel.setZero();
    } else if (dt >= 0.1) {
      final v = (me - from) / dt;
      // Un salto (reaparecer, teletransporte) no es velocidad.
      if (v.length > 200) v.setZero();
      _vel
        ..scale(0.5)
        ..add(v * 0.5);
      _velFrom = me.clone();
      _velAt = _clock;
    }
    final lead = _vel * leadTime;
    final l = lead.length;
    if (l > leadMax) lead.scale(leadMax / l);
    return me + lead;
  }

  void _updateCaveSecs() {
    if (_clock - _caveSecsAt < 0.5) return;
    final config = game.config;
    if (config == null) return;
    final anchor = _caveAnchor();
    // Solo si el viajero se movió (o llegó la ocupación): rehacer la lista
    // cuesta varios ms.
    final from = _caveSecsFrom;
    if (_caveSecsAt >= 0 &&
        ((anchor == null && from == null) ||
            (anchor != null && from != null && anchor.distanceTo(from) < 1.5))) {
      return;
    }
    _caveSecsAt = _clock;
    _caveSecsFrom = anchor?.clone();
    final want = <int>{};
    // Las de ocupación desconocida, con su distancia² aproximada al
    // ancla (del disco y la altura de la sección): calcular el centro de
    // cada una para ordenarlas costaba ms volando, con miles sin saber.
    final unknown = <int, double>{};
    if (anchor != null) {
      final len = anchor.length;
      final up = anchor / len;
      final (e1, e2) = CavernDecor.axes(up);
      final seen = <int>{};
      // El suelo del viajero para todas las columnas, con margen: pedir el
      // de cada una costaba decenas de ms tras un salto (el caché del
      // terreno, frío). Lo que sobre lo descarta la ocupación (la máscara).
      final g0 = _baseAtDir(up);
      const slack = 10.0;
      final lo = math.max(
          len - caveSecDown, g0 - (_field?.floorDepth ?? CaveField.bottom) - slack);
      final hi = math.min(len + caveSecUp, g0 - _caveCeiling + 1.5 + slack);
      final band =
          hi <= lo ? const <int>[] : sectionsBetween(_radius, lo, hi).toList();
      const step = 2.0;
      const secH = VoxelGrid.sectionLayers * VoxelGrid.layer;
      const n = caveSecRange ~/ step;
      for (var a = -n; a <= n; a++) {
        for (var b = -n; b <= n; b++) {
          if (a * a + b * b > n * n) continue;
          final d = (anchor + e1 * (a * step) + e2 * (b * step)).normalized();
          final f = VoxelGrid.faceUv(d);
          final k = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
          if (!seen.add(k)) continue;
          final flat = (a * a + b * b) * step * step;
          for (final s in band) {
            final key = VoxelGrid.sectionKey(k, s);
            final o = _occ[key];
            if (o == null) {
              final dh = _radius + (s + 0.5) * secH - len;
              unknown[key] = flat + dh * dh;
            } else if (o) {
              want.add(key);
            }
          }
        }
      }
    }
    for (final key in want) {
      final sec = _secs[key] ??= _Section();
      if (!sec.byCave) {
        sec.byCave = true;
        if (!sec.built) sec.stale = true;
      }
    }
    // Las que ya no hacen falta (con margen: no se sueltan y se piden al
    // ir y venir).
    final me = _me;
    final far = caveSecRange + caveSecKeep;
    for (final e in _secs.entries.toList()) {
      final sec = e.value;
      if (!sec.byCave || want.contains(e.key)) continue;
      final c = sec.center ??= _sectionCenter(e.key);
      if (anchor != null && c.distanceTo(me) < far) continue;
      sec.byCave = false;
      _maybeDrop(e.key, sec);
    }
    if (unknown.isNotEmpty && !_occBusy) {
      final ask = (unknown.keys.toList()
            ..sort((x, y) => unknown[x]!.compareTo(unknown[y]!)))
          .take(600)
          .toList();
      _occBusy = true;
      final seed = _seed;
      DigWorkers.instance.run(caveOccupancy, (config: config, keys: ask)).then((r) {
        _occBusy = false;
        if (seed != _seed) return;
        for (var i = 0; i < ask.length; i++) {
          _occ[ask[i]] = r[i];
        }
        if (_occ.length > 60000) _occ.clear();
        _caveSecsAt = -10;
      }, onError: (Object e) {
        _occBusy = false;
      });
    }
  }

  /// Si una sección de cueva llega a un costado, la vecina también hace
  /// falta (si no, la cueva quedaría abierta al vacío).
  void _flood(int key, int touches) {
    final me = _me;
    final near = _neighborKeys(key, touches: touches);
    for (final k in near) {
      if (_secs.containsKey(k)) continue;
      final c = _sectionCenter(k);
      if (c.distanceTo(me) > caveSecRange + caveSecKeep - 2) continue;
      _secs[k] = _Section()
        ..byCave = true
        ..center = c;
      _occ[k] = true;
    }
  }

  /// Las secciones vecinas de [key] (las 6, o solo las de los lados de
  /// [touches]).
  List<int> _neighborKeys(int key, {int touches = 0x3F}) {
    final chunk = VoxelGrid.chunkOfSection(key);
    final s = VoxelGrid.sectionIndex(key);
    final face = VoxelGrid.faceOfChunk(chunk);
    final ci = VoxelGrid.ciOf(chunk), cj = VoxelGrid.cjOf(chunk);
    const last = VoxelGrid.chunks - 1;
    return [
      if (touches & DigSides.lowI != 0 && ci > 0)
        VoxelGrid.sectionKey(VoxelGrid.chunkKey(face, ci - 1, cj), s),
      if (touches & DigSides.highI != 0 && ci < last)
        VoxelGrid.sectionKey(VoxelGrid.chunkKey(face, ci + 1, cj), s),
      if (touches & DigSides.lowJ != 0 && cj > 0)
        VoxelGrid.sectionKey(VoxelGrid.chunkKey(face, ci, cj - 1), s),
      if (touches & DigSides.highJ != 0 && cj < last)
        VoxelGrid.sectionKey(VoxelGrid.chunkKey(face, ci, cj + 1), s),
      if (touches & DigSides.low != 0) VoxelGrid.sectionKey(chunk, s - 1),
      if (touches & DigSides.high != 0) VoxelGrid.sectionKey(chunk, s + 1),
    ];
  }

  /// Los lados de [key] (de media o cuarta resolución, [stride]) donde la
  /// vecina es de resolución más fina: ahí va el faldón (`cuevas_v2.md` §5).
  int _skirtOf(int key, int stride) {
    const sides = [
      DigSides.lowI,
      DigSides.highI,
      DigSides.lowJ,
      DigSides.highJ,
      DigSides.low,
      DigSides.high,
    ];
    var skirt = 0;
    for (final side in sides) {
      final near = _neighborKeys(key, touches: side);
      if (near.isEmpty) continue;
      final ns = _secs[near.first];
      if (ns != null && _strideOf(near.first, ns) < stride) skirt |= side;
    }
    return skirt;
  }

  /// La resolución de la malla de [sec] (`cuevas_v2.md` §5): media (2)
  /// para las secciones solo de cueva; entera (1) con lo picado o junto a
  /// lo picado (así no se abre rendija entre resoluciones donde se pica).
  int _strideOf(int key, _Section sec) {
    // Las de las cuevas generadas (bocas, barrancos), de lejos a media
    // resolución (rendimiento, 2026-12-14: un barranco eran 1,3 millones
    // de triángulos a la vista); lo picado por el jugador, siempre entera.
    if (sec.byOps) return sec.lod;
    for (final nk in _neighborKeys(key)) {
      if (_secs[nk]?.byOps ?? false) return 1;
    }
    return 2;
  }

  vm.Vector3 _sectionCenter(int key) {
    final k = VoxelGrid.chunkOfSection(key);
    final s = VoxelGrid.sectionIndex(key);
    final face = VoxelGrid.faceOfChunk(k);
    const w = 2 / VoxelGrid.chunks;
    final d = VoxelGrid.direction(face, -1 + (VoxelGrid.ciOf(k) + 0.5) * w,
        -1 + (VoxelGrid.cjOf(k) + 0.5) * w);
    return d *
        (_radius + (s + 0.5) * VoxelGrid.sectionLayers * VoxelGrid.layer);
  }

  /// Si en el trozo [k] solo hay cuevas enterradas (esos se sueltan a
  /// [caveDrawRange] + 15 u, sin esperar a [_dropRange]).
  bool _onlyBuried(int k) {
    _opsOf(k);
    return _onlyBuriedCache[k] ??= () {
      final list = _opsOf(k);
      return list.isNotEmpty &&
          list.every((op) => ops.isNatural(op) && !ops.isOpen(op));
    }();
  }

  /// Por trozo, si todas sus operaciones son de cuevas (se vacían con
  /// [_opsCache]).
  final Map<int, bool> _onlyBuriedCache = {}, _allNaturalCache = {};

  bool _allNatural(int k) {
    _opsOf(k);
    return _allNaturalCache[k] ??= _opsOf(k).every(ops.isNatural);
  }

  /// Los trozos que se quedan: los de [want], los de [current] que
  /// todavía no se sueltan ([held]: por distancia) y las diagonales de las
  /// esquinas en L de ese conjunto ([fillCorners]). En una esquina en L
  /// (un trozo con sus dos vecinos de lado re-mallados y la diagonal no)
  /// ningún trozo lleva sus vértices a la línea del borde y quedaba una
  /// rendija hasta el parche hundido (`picar.md` §5). El relleno sale del
  /// conjunto y nunca lo sostiene: un trozo no se queda por ser diagonal
  /// de otros que solo se quedan por él.
  static Set<int> keepChunks(
      Set<int> want, Iterable<int> current, bool Function(int) held) {
    final keep = {...want};
    for (final k in current) {
      if (!keep.contains(k) && held(k)) keep.add(k);
    }
    fillCorners(keep);
    return keep;
  }

  /// Agrega a [chunks] las diagonales de sus esquinas en L ([needsFill])
  /// hasta que no quede ninguna. Devuelve si agregó alguna.
  static bool fillCorners(Set<int> chunks) {
    final before = chunks.length;
    for (final _ in _fillSteps(chunks)) {}
    return chunks.length > before;
  }

  /// Las que [fillCorners] agrega a [chunks], para otro hilo.
  static Int64List cornersFor(Int64List chunks) {
    final all = <int>{...chunks};
    fillCorners(all);
    // Un conjunto guarda el orden en que entraron: las nuevas van al final.
    return Int64List.fromList(all.skip(chunks.length).toList());
  }

  /// [fillCorners] en pasos cortos. Uno que entra solo puede cerrar esquinas
  /// nuevas consigo mismo o con sus cuatro vecinos de lado: se vuelven a
  /// mirar esos y no todos.
  static Iterable<void> _fillSteps(Set<int> chunks) sync* {
    const last = VoxelGrid.chunks - 1;
    final todo = chunks.toList();
    for (var n = 0; n < todo.length; n++) {
      if ((n & 31) == 31) yield null;
      final k = todo[n];
      if (!chunks.contains(k)) continue;
      final face = VoxelGrid.faceOfChunk(k);
      final a = VoxelGrid.ciOf(k), b = VoxelGrid.cjOf(k);
      for (final (da, db) in const [(1, 1), (1, -1), (-1, 1), (-1, -1)]) {
        final x = a + da, y = b + db;
        if (x < 0 || y < 0 || x > last || y > last) continue;
        final d = VoxelGrid.chunkKey(face, x, y);
        if (chunks.contains(d)) continue;
        if (!chunks.contains(VoxelGrid.chunkKey(face, x, b)) ||
            !chunks.contains(VoxelGrid.chunkKey(face, a, y))) {
          continue;
        }
        chunks.add(d);
        todo.add(d);
        for (final (ea, eb) in const [(1, 0), (-1, 0), (0, 1), (0, -1)]) {
          final p = x + ea, q = y + eb;
          if (p < 0 || q < 0 || p > last || q > last) continue;
          todo.add(VoxelGrid.chunkKey(face, p, q));
        }
      }
    }
  }

  /// Los vecinos re-mallados de [k] (misma cara), en bits de [DigSides].
  int _sides(int k) {
    final face = VoxelGrid.faceOfChunk(k);
    final a = VoxelGrid.ciOf(k), b = VoxelGrid.cjOf(k);
    const last = VoxelGrid.chunks - 1;
    bool has(int aa, int bb) =>
        aa >= 0 &&
        bb >= 0 &&
        aa <= last &&
        bb <= last &&
        _chunks.containsKey(VoxelGrid.chunkKey(face, aa, bb));
    return (has(a - 1, b) ? DigSides.lowI : 0) |
        (has(a + 1, b) ? DigSides.highI : 0) |
        (has(a, b - 1) ? DigSides.lowJ : 0) |
        (has(a, b + 1) ? DigSides.highJ : 0);
  }

  /// Trozos mostrados y su tiempo (µs) acumulados: la foto de la cueva
  /// mira cuánto suben en un cuadro lento (`picar.md` §5).
  int showCount = 0, showUs = 0;

  // ── Hongos de las cuevas de ruido (`cuevas_v2.md` §7) ──────────────

  bool _glowDirty = false;
  double _glowAt = -10;

  /// Hongos y flores de cueva en los puntos de piso de las secciones
  /// cargadas (con luz de verdad, como los de las redes): se rehacen a lo
  /// sumo cada 0,5 s.
  void _updateGlow() {
    if (!_glowDirty || _clock - _glowAt < 0.5) return;
    _glowDirty = false;
    _glowAt = _clock;
    final out = <ResourceNode>[];
    final reached = _reached;
    for (final e in _secs.entries) {
      if (reached != null && !reached.contains(e.key)) continue;
      final s = e.value.spots;
      for (var k = 0; k + 3 < s.length; k += 4) {
        if (s[k + 3] != spotFloor) continue;
        final at = vm.Vector3(s[k], s[k + 1], s[k + 2]);
        final up = at.normalized();
        final (face, u, v) = SmallNodeField.faceOf(up);
        const cells = 1 << 19;
        final i = ((u + 1) / 2 * cells).floor(),
            j = ((v + 1) / 2 * cells).floor();
        // De la posición: igual en todas las PCs.
        final h = (i * 73856093 ^ j * 19349663) & 0xFFFF;
        final flower = h % 5 == 0;
        out.add(ResourceNode(
          id: NodeIds.pack(face, CaveGlow.level, i, j, 0,
              NodeKind.glowPlant.index),
          kind: NodeKind.glowPlant,
          base: at,
          up: up,
          species: flower
              ? GlowSpecies.caveFlower.index
              : GlowSpecies.caveMushroom.index,
          height: 0.2,
          scale: 0.9 + 0.5 * (h >> 8) / 255,
        ));
      }
    }
    camp.noiseGlow = out;
    camp.noiseGlowVersion++;
  }

  /// Los puntos de techo de las secciones cargadas (`cuevas_v2.md` §7):
  /// el lugar de las estalactitas, cuando las haya.
  List<vm.Vector3> get ceilingSpots => [
        for (final sec in _secs.values)
          for (var k = 0; k + 3 < sec.spots.length; k += 4)
            if (sec.spots[k + 3] == spotCeiling)
              vm.Vector3(sec.spots[k], sec.spots[k + 1], sec.spots[k + 2]),
      ];

  /// Cuántas secciones de cueva nuevas se muestran por cuadro, a lo sumo,
  /// y cuántos triángulos (siempre al menos una).
  static const showPerFrame = 3;
  static const showTrisPerFrame = 30000;

  /// Y a lo sumo esto de tiempo (µs) por cuadro, después de la primera.
  static const showBudgetUs = 1500;

  final List<(int, DigChunkMesh)> _toShow = [];

  void _showQueued() {
    if (_toShow.isEmpty) return;
    // Las más cercanas primero.
    if (_toShow.length > 1) {
      final me = _me;
      double d2(int key) =>
          (_secs[key]?.center ??= _sectionCenter(key))?.distanceToSquared(me) ??
          double.infinity;
      _toShow.sort((a, b) => d2(a.$1).compareTo(d2(b.$1)));
    }
    var n = 0, tris = 0;
    final sw = Stopwatch()..start();
    while (_toShow.isNotEmpty &&
        n < showPerFrame &&
        (n == 0 ||
            (tris + _toShow.first.$2.triangleCount <= showTrisPerFrame &&
                sw.elapsedMicroseconds < showBudgetUs))) {
      final (key, m) = _toShow.removeAt(0);
      final c = _secs[key];
      if (c == null || c.stale || c.building) continue;
      _show(key, c, m);
      tris += m.triangleCount;
      n++;
    }
  }

  void _show(int key, _Section c, DigChunkMesh m) {
    final sw = Stopwatch()..start();
    _showNow(key, c, m);
    final us = sw.elapsedMicroseconds;
    showUs += us;
    showCount++;
    // Para medir: lo de dentro del cuadro y lo de fuera (al llegar del
    // isolate), con sus bytes (`cuevas_v2.md` §12).
    final where = _inFrame ? 'aplicar' : 'aplicar fuera';
    applyLaps[where] = (applyLaps[where] ?? 0) + us / 1000;
    applyLaps['#mallas'] = (applyLaps['#mallas'] ?? 0) + 1;
    if (m.isEmpty) applyLaps['#vacias'] = (applyLaps['#vacias'] ?? 0) + 1;
    applyLaps['#KB'] = (applyLaps['#KB'] ?? 0) +
        (m.positions.lengthInBytes +
                m.normals.lengthInBytes +
                m.colors.lengthInBytes +
                m.uvs.lengthInBytes +
                m.indices.lengthInBytes) /
            1024;
  }

  /// Lo que costó aplicar mallas desde la última lectura (ms; las claves
  /// con «#» son cuentas). La vacía quien la lee.
  final Map<String, double> applyLaps = {};
  bool _inFrame = false;

  /// `ALAS_CUEVAS=oculto`: arma las mallas y no las muestra; `sinhundir`:
  /// las muestra sin rehacer el suelo. Para medir qué frena.
  static final _trial = Platform.environment['ALAS_CUEVAS'];

  void _showNow(int key, _Section c, DigChunkMesh m) {
    if (_trial == 'oculto') {
      c.built = true;
      return;
    }
    final material = game.terrain?.material;
    if (material == null) {
      c.stale = true;
      return;
    }
    final wasReady = c.built;
    final hadNode = c.node != null;
    c.built = true;
    c.tris = m.triangleCount;
    c.links = m.links;
    _setWater(c, m.water);
    if (c.spots.isNotEmpty || m.spots.isNotEmpty) _glowDirty = true;
    c.spots = m.spots;
    if (c.byCave && m.touches != 0) _flood(key, m.touches);
    // Se rehízo: sale de su lote (vuelve con la malla nueva).
    if (c.inBatch) _leaveBatch(key, c);
    c.natural = c.byOps && _allNatural(VoxelGrid.chunkOfSection(key));
    // Todas guardan su malla para su lote: lo picado entra cuando su trozo
    // lleva [quietToBatch] s sin picarse (rendimiento, 2026-12-14: 104
    // mallas sueltas volando bajo, ~25–30 µs por draw y pase en GLES).
    c.mesh = !m.isEmpty ? m : null;
    if (m.isEmpty) {
      if (c.node != null) _fadeOut(c.node!);
      c.node = null;
    } else {
      final node = Node(
        name: 'trozo-picado',
        mesh: Mesh(
            _pooled(m.positions, m.normals, m.colors, m.uvs, m.indices,
                'picado'),
            material),
      )
        ..position = m.origin
        ..layers = RenderLayers.clouds;
      // Sin sombra (`cuevas_v2.md` §13.6): la luz de la roca va horneada.
      node.shadowCastingMode = ShadowCastingMode.off;
      // Lo que se rehace (se picó) cambia en el lugar; lo nuevo entra con
      // fundido (`cuevas_v2.md` §5).
      final old = c.node;
      c.node = node;
      root.add(node);
      // Que el recorte de la cáscara la vea el próximo cuadro.
      _culledCount = -1;
      final dug = _dugAt[VoxelGrid.chunkOfSection(key)];
      if (old != null) {
        _detach(old);
      } else if (c.byOps && dug != null && _clock - dug < quietToBatch) {
        // Recién picado: la malla repite el suelo que había y entra ya (el
        // terreno se hunde enseguida, y calada se vería a través).
      } else {
        _fadeIn(node, material);
      }
      // A su lote cuando termina de entrar (o ya, si no hay fundido).
      if (c.mesh != null) {
        if (_fadingIn.containsKey(node)) {
          _fadeKey[node] = key;
        } else {
          _joinBatch(key, c);
        }
      }
    }
    if (!wasReady && c.byOps) {
      // Lo del jugador, enseguida (el terreno no puede tapar el hoyo); lo
      // de las cuevas, juntado a lo sumo 2 veces por segundo: cada cambio
      // rehace parches del terreno (y su sombra guardada) fuera del tick
      // (rendimiento, 2026-12-14).
      if (c.natural) {
        _sinksDirty = true;
      } else {
        _sinksDirty = false;
        game.terrain?.setSinks(_meshedChunks());
      }
    }
    if (!m.isEmpty || hadNode) _groundCache.clear();
  }

  bool _sinksDirty = false;
  double _sinksAt = -10;

  void _stepSinks() {
    if (!_sinksDirty || _clock - _sinksAt < 0.5) return;
    if (_trial == 'sinhundir') return;
    _sinksDirty = false;
    _sinksAt = _clock;
    game.terrain?.setSinks(_meshedChunks());
  }

  // ── Lagos de los acuíferos (`cuevas_v2.md` §8) ──────────────────────

  /// Cuántas secciones tienen lago (para medir).
  int get waterCount => _secs.values.where((s) => s.water != null).length;

  void _setWater(_Section c, DigWater? w) {
    final old = c.water;
    c.water = null;
    if (old != null) _detach(old);
    if (w == null) return;
    final mat = caverns.water.material;
    if (mat == null) {
      // Vuelve a mallarse cuando esté el material.
      c.stale = true;
      return;
    }
    MemLog.upload('lago', w.positions.length ~/ 3, w.indices.length);
    final node = Node(
      name: 'lago-cueva',
      mesh: Mesh(
          MeshGeometry.fromArrays(
            positions: w.positions,
            normals: w.normals,
            colors: w.colors,
            texCoords: w.uvs,
            indices: w.indices,
            retainCpuData: false,
          ),
          mat),
    )
      ..position = w.origin
      ..shadowCastingMode = ShadowCastingMode.off;
    root.add(node);
    c.water = node;
    _culledCount = -1;
  }

  /// El agua de las cuevas (`water.md` §20): la misma de los lagos.
  void _stepWater() =>
      caverns.water.step(_clock, game.cameraPosition, game.rippleUniforms);

  // ── Lotes de secciones de cueva (`cuevas_v2.md` §5) ─────────────────

  final Map<(int, int, int, int), _Batch> _batches = {};
  final Set<(int, int, int, int)> _dirtyBatches = {};
  final Map<Node, int> _fadeKey = {};

  /// Lotes rehechos por cuadro (juntar ~30 mallas cuesta ~1 ms).
  static const batchesPerFrame = 2;

  /// Cuántos lotes hay y cuántos se ven (para medir).
  int get batchCount => _batches.length;
  int get batchesShown =>
      _batches.values.where((b) => b.node?.visible ?? false).length;

  /// El lote de la sección [key]: 4×4 trozos y 2 secciones de alto; las
  /// de picado enterradas van aparte (afuera no se dibujan de lejos).
  (int, int, int, int) _batchOf(int key, _Section c) {
    final k = VoxelGrid.chunkOfSection(key);
    // Las de picado al aire (bocas, barrancos), en lotes de 8 × 8 columnas
    // (4 veces menos draws; el render de la boca y el barranco era lo que
    // hacía los cuadros lentos, 2026-12-14); el resto, de 4 × 4. El último
    // número separa los tamaños: par/impar es enterrado o no, +2 grande.
    final big = c.byOps && !_buriedOps(key, c);
    final shift = big ? 3 : 2;
    return (
      VoxelGrid.faceOfChunk(k),
      VoxelGrid.ciOf(k) >> shift,
      VoxelGrid.cjOf(k) >> shift,
      (VoxelGrid.sectionIndex(key) >> 1) * 4 +
          (_buriedOps(key, c) ? 1 : 0) +
          (big ? 2 : 0),
    );
  }

  /// Bajo cuánta roca (u, desde su techo) una sección de picado deja de
  /// verse desde afuera más allá de [buriedSeen].
  static const buriedDepth = 3.0;

  /// Hasta dónde se ve desde afuera lo enterrado (por la boca).
  static const buriedSeen = 30.0;

  /// Si la sección de picado [key] está entera bajo el suelo natural (por
  /// más de [buriedDepth]): de afuera solo se ve por una boca, de cerca.
  bool _buriedOps(int key, _Section c) {
    if (!c.byOps) return false;
    return c.buried ??= () {
      final ctr = c.center ??= _sectionCenter(key);
      final top = ctr.length + VoxelGrid.sectionLayers * VoxelGrid.layer / 2;
      return top < _baseAtDir(ctr.normalized()) - buriedDepth;
    }();
  }

  /// Cuándo se picó cada trozo por última vez (reloj de [_clock]).
  final Map<int, double> _dugAt = {};

  /// Lo mismo, con los vecinos que se muestran por ese golpe: todos cambian
  /// en el mismo cuadro ([_dugJob]).
  final Map<int, double> _dugNear = {};

  /// Si la sección [key] es de un trozo recién picado o de su vecino.
  bool _justDug(int key, _Section c) {
    if (!c.byOps || _dugNear.isEmpty) return false;
    final at = _dugNear[VoxelGrid.chunkOfSection(key)];
    return at != null && _clock - at < quietToBatch;
  }

  /// Las secciones pendientes de lo recién picado, todas juntas en un solo
  /// trabajo (`picar.md` §5.2): de a 2, un trozo mostraba el hoyo antes que
  /// su vecino y por la costura se veía a través. Vacía si no hay; null si
  /// falta esperar (una se está mallando o un trozo no sabe su rango).
  List<MapEntry<int, _Section>>? _dugJob() {
    if (_dugNear.isEmpty) return const [];
    _dugNear.removeWhere((_, at) => _clock - at >= quietToBatch);
    final out = <MapEntry<int, _Section>>[];
    for (final k in _dugNear.keys) {
      final c = _chunks[k];
      if (c == null) continue;
      if (c.dirty) return null;
      for (final key in c.secs) {
        final sec = _secs[key];
        if (sec == null) continue;
        if (sec.building) return null;
        if (sec.stale) out.add(MapEntry(key, sec));
      }
    }
    return out;
  }

  /// Lo que tardó el último golpe en verse (ms, desde que se pidió su
  /// malla), y el peor.
  double dugMs = 0, dugWorstMs = 0;

  /// Lo picado que espera a que su trozo se aquiete para entrar a un lote.
  final Set<int> _waitBatch = {};
  double _waitBatchAt = 0;

  /// Segundos sin picar un trozo para que sus secciones vayan a un lote.
  static const quietToBatch = 4.0;

  void _joinBatch(int key, _Section c) {
    if (c.inBatch || c.mesh == null || c.node == null) return;
    if (c.byOps && !c.natural) {
      final at = _dugAt[VoxelGrid.chunkOfSection(key)];
      if (at != null && _clock - at < quietToBatch) {
        _waitBatch.add(key);
        return;
      }
    }
    _waitBatch.remove(key);
    final bk = c.batchKey = _batchOf(key, c);
    (_batches[bk] ??= _Batch()).members.add(key);
    c.inBatch = true;
    _dirtyBatches.add(bk);
    _settleBatch(bk);
  }

  /// Segundos sin cambios en un lote para rehacerlo: volando, las
  /// secciones entran de a una y cada una re-fundía el lote entero (~11
  /// lotes por segundo, 1,3 GB subidos en 4 min; `rendimiento.md` §7.2).
  /// Mientras tanto se ven los sueltos. Lo que sale por lejos también
  /// espera (el lote la sigue dibujando); lo re-mallado, no (el lote viejo
  /// taparía la malla nueva).
  static const batchSettle = 0.75;

  void _settleBatch((int, int, int, int) bk) {
    final at = _clock + batchSettle;
    final q = _batchQuietAt[bk];
    if (q == null || q < at) _batchQuietAt[bk] = at;
  }

  void _leaveBatch(int key, _Section c) {
    c.inBatch = false;
    // La de cuando entró (byOps puede haber cambiado desde entonces).
    final bk = c.batchKey ?? _batchOf(key, c);
    c.batchKey = null;
    final b = _batches[bk];
    if (b == null) return;
    b.members.remove(key);
    _dirtyBatches.add(bk);
    final at = _dugAt[VoxelGrid.chunkOfSection(key)];
    if (at != null && _clock - at < quietToBatch) _urgentBatches.add(bk);
  }

  final Set<(int, int, int, int)> _urgentBatches = {};

  /// Los lotes de las secciones de cueva que esperan malla (por mallar o
  /// mallándose).
  Set<(int, int, int, int)> _pendingBatches() {
    final out = <(int, int, int, int)>{};
    for (final e in _secs.entries) {
      final c = e.value;
      if (!(c.stale || c.building) || !(c.byCave || c.byOps)) continue;
      out.add(c.batchKey ?? _batchOf(e.key, c));
    }
    return out;
  }

  double _pendingAt = -1;

  /// Lotes deshechos por el picado (para medir).
  int lotesDeshechos = 0;

  /// Lotes deshechos por el picado y desde cuándo se pueden rehacer.
  final Map<(int, int, int, int), double> _batchQuietAt = {};

  /// Rehace hasta [batchesPerFrame] lotes cambiados: una malla con las de
  /// sus secciones; los nodos sueltos de ellas salen de la escena.
  void _stepBatches() {
    // Una vez por segundo, lo picado que ya se aquietó entra a su lote.
    if (_waitBatch.isNotEmpty && _clock - _waitBatchAt > 1) {
      _waitBatchAt = _clock;
      for (final key in _waitBatch.toList()) {
        final c = _secs[key];
        if (c == null || c.node == null || _fadingIn.containsKey(c.node)) {
          if (c == null || c.node == null) _waitBatch.remove(key);
          continue;
        }
        _joinBatch(key, c);
      }
    }
    if (_dirtyBatches.isEmpty) return;
    final material = game.terrain?.material;
    if (material == null) return;
    var n = 0;
    final sw = Stopwatch()..start();
    // Donde se acaba de picar, el lote viejo taparía el hoyo nuevo: se
    // deshace al momento (sale su nodo y vuelven los sueltos de sus
    // secciones, que ya están en la GPU) y se rehace cuando ahí se deja de
    // picar ([quietToBatch]). Antes se re-fundía en el hilo del juego, sin
    // presupuesto, a cada golpe (`rendimiento.md` §7.2).
    for (final bk in _urgentBatches) {
      _batchQuietAt[bk] = _clock + quietToBatch;
      final b = _batches[bk];
      final old = b?.node;
      if (b == null || old == null) continue;
      b.node = null;
      _detach(old);
      lotesDeshechos++;
      for (final key in b.members) {
        final sn = _secs[key]?.node;
        if (sn != null && sn.parent == null) root.add(sn);
      }
      _culledCount = -1;
    }
    _urgentBatches.clear();
    // Los lotes con secciones por mallar o mallándose (una vez por
    // llamada, solo si hace falta).
    Set<(int, int, int, int)>? pending;
    // Recorre todas las secciones: no en cada cuadro.
    final look = _clock - _pendingAt >= 0.15;
    if (look) _pendingAt = _clock;
    for (final bk in _dirtyBatches.toList()) {
      final quiet = _batchQuietAt[bk];
      if (quiet != null) {
        if (_clock < quiet) {
          // Volando, las secciones entran de a una y la espera de
          // [batchSettle] se renovaba sin fin: ningún lote se armaba y
          // se dibujaban 50–90 sueltas. Si ya no le falta ninguna, se
          // arma ahora (la de 4 s del picado del jugador, no).
          if (!look || quiet - _clock > batchSettle) continue;
          pending ??= _pendingBatches();
          if (pending.contains(bk)) continue;
        }
        _batchQuietAt.remove(bk);
      }
      // A lo sumo [batchesPerFrame], y el segundo solo si el primero costó
      // menos de 1,5 ms (los picos del cuadro venían de las mallas).
      if (n >= batchesPerFrame || (n > 0 && sw.elapsedMicroseconds > 1500)) {
        break;
      }
      _dirtyBatches.remove(bk);
      n++;
      final b = _batches[bk];
      if (b == null) continue;
      final parts = <DigChunkMesh>[];
      final keep = <int>[];
      for (final key in b.members) {
        final c = _secs[key];
        final m = c?.mesh;
        if (c == null || m == null || !c.inBatch) continue;
        parts.add(m);
        keep.add(key);
      }
      b.members
        ..clear()
        ..addAll(keep);
      final old = b.node;
      if (parts.isEmpty) {
        if (old != null) _detach(old);
        _batches.remove(bk);
        continue;
      }
      final m = mergeDigMeshes(0, parts);

      final withOps = keep.any((k) => _secs[k]!.byOps);
      b
        ..opsShadow = withOps
        ..buried = bk.$4.isOdd;
      final node = Node(
        name: 'lote-cueva',
        mesh: Mesh(
            _pooled(m.positions, m.normals, m.colors, m.uvs, m.indices,
                'lote'),
            material),
      )
        ..position = m.origin
        // Fuera del reflejo del agua (un pase menos por lote).
        ..layers = RenderLayers.clouds
        // El lote no se mueve ni cambia: su sombra va al caché del motor
        // (rehacerlo crea otro nodo). Dinámica, cada lote se dibujaba en
        // cada cascada cada cuadro: volando sobre lo picado el pase de
        // sombra iba de ~30 a 170–240 draws y la GPU saltaba 1 de cada 2
        // cuadros (Criaturas, 2026-12-14).
        ..shadowStatic = true;
      // Sin sombra (`cuevas_v2.md` §13.6): adentro la luz va horneada y
      // el sol no entra; afuera, la boca y el barranco llevan la luz de
      // cielo horneada (lo hondo, más oscuro).
      node.shadowCastingMode = ShadowCastingMode.off;
      root.add(node);
      if (old != null) _detach(old);
      b.node = node;
      // Centro y alcance para el cono.
      final center = vm.Vector3.zero();
      for (final key in keep) {
        center.add(_secs[key]!.center ??= _sectionCenter(key));
      }
      center.scale(1 / keep.length);
      var reach = 0.0;
      for (final key in keep) {
        reach = math.max(reach, _secs[key]!.center!.distanceTo(center));
      }
      b
        ..center = center
        ..reach = reach + 5.2;
      // Los sueltos, fuera (el lote ya los dibuja).
      for (final key in keep) {
        final sn = _secs[key]!.node;
        if (sn != null && sn.parent != null) root.remove(sn);
      }
      _culledCount = -1;
    }
  }

  // ── Fundido de las secciones (`cuevas_v2.md` §5) ───────────────────

  /// Lo que dura el fundido de entrada y de salida (s).
  static const fadeTime = 0.5;

  /// Los materiales de cobertura: `terrain.fmat` con `fade_cover` = k/8.
  final List<PreprocessedMaterial> _fadeMats = [];
  bool _fadeLoading = false;
  final Map<Node, double> _fadingIn = {}, _fadingOut = {};
  final Map<Node, int> _fadeStage = {};

  void _fadeIn(Node node, Material shared) {
    if (_fadeMats.isEmpty) {
      _loadFadeMats();
      return;
    }
    _fadingIn[node] = 0;
    node.mesh = Mesh(node.mesh!.primitives.first.geometry, _fadeMats.first);
  }

  void _fadeOut(Node node) {
    if (_fadeMats.isEmpty || node.mesh == null) {
      _detach(node);
      return;
    }
    _fadingIn.remove(node);
    _fadingOut[node] = 0;
  }

  Future<void> _loadFadeMats() async {
    if (_fadeLoading) return;
    _fadeLoading = true;
    final out = <PreprocessedMaterial>[];
    for (var k = 1; k < 8; k++) {
      final m = await loadFmatMaterial('assets/materials/terrain.fmat');
      out.add(m);
    }
    _fadeMats.addAll(out);
  }

  /// Avanza los fundidos y copia el estado del material del terreno a los
  /// de cobertura (cada cuadro, solo si alguno se usa).
  void _stepFades(double dt) {
    if (_fadingIn.isEmpty && _fadingOut.isEmpty) return;
    final shared = game.terrain?.material;
    if (shared == null || _fadeMats.isEmpty) return;
    for (var k = 0; k < _fadeMats.length; k++) {
      _fadeMats[k].parameters
        ..copyStateFrom(shared.parameters)
        ..setFloat('fade_cover', (k + 1) / 8);
    }
    PreprocessedMaterial? at(double t) {
      final k = (t * 8).floor() - 1;
      if (k >= _fadeMats.length) return null;
      return _fadeMats[k.clamp(0, _fadeMats.length - 1)];
    }

    for (final e in _fadingIn.entries.toList()) {
      final node = e.key;
      final t = e.value + dt / fadeTime;
      final geo = node.mesh?.primitives.first.geometry;
      if (geo == null || node.parent == null) {
        _fadingIn.remove(node);
        // La reemplazó otra malla, que entró entera: ya tapa.
        _sinksDirty = true;
        continue;
      }
      final m = t >= 1 ? null : at(t);
      if (m == null) {
        node.mesh = Mesh(geo, shared);
        _fadingIn.remove(node);
        _fadeStage.remove(node);
        final key = _fadeKey.remove(node);
        final sec = key == null ? null : _secs[key];
        if (sec != null && identical(sec.node, node)) {
          _joinBatch(key!, sec);
          // Ya tapa: el terreno puede hundirse.
          if (sec.byOps) _sinksDirty = true;
        }
      } else {
        // Cambiar la malla solo al pasar de escalón (8 en 0,5 s).
        if (_fadeStage[node] != m.hashCode) {
          _fadeStage[node] = m.hashCode;
          node.mesh = Mesh(geo, m);
        }
        _fadingIn[node] = t;
      }
    }
    for (final e in _fadingOut.entries.toList()) {
      final node = e.key;
      final t = e.value + dt / fadeTime;
      final geo = node.mesh?.primitives.first.geometry;
      if (geo == null || t >= 1) {
        _detach(node);
        _fadingOut.remove(node);
        _fadeStage.remove(node);
        continue;
      }
      final m = at(1 - t) ?? _fadeMats.first;
      if (_fadeStage[node] != m.hashCode) {
        _fadeStage[node] = m.hashCode;
        node.mesh = Mesh(geo, m);
      }
      _fadingOut[node] = t;
    }
  }

  /// Saca [n] de la escena si sigue colgado de [root] (un nodo que se
  /// iba desvaneciendo y además se reemplazó se sacaba dos veces: «Child
  /// is not attached to this node» en `_stepFades`).
  /// Saca [n] para siempre: su buffer vuelve al pool
  /// ([PooledGeometry.release]). Nunca se usa para sacarlo por un rato.
  void _detach(Node n) {
    if (identical(n.parent, root)) root.remove(n);
    PooledGeometry.releaseOf(n);
  }

  /// La malla de lo que se rehace seguido, en un buffer del pool
  /// (`rendimiento.md` §7.2); con `ALAS_SIN_POOL=1`, como antes.
  static Geometry _pooled(Float32List positions, Float32List normals,
      Float32List colors, Float32List uvs, Uint32List indices, String site) {
    if (PooledGeometry.enabled) {
      return PooledGeometry.build(
          positions: positions,
          normals: normals,
          colors: colors,
          uvs: uvs,
          indices: indices,
          site: site);
    }
    MemLog.upload(site, positions.length ~/ 3, indices.length);
    return MeshGeometry.fromArrays(
      positions: positions,
      normals: normals,
      colors: colors,
      texCoords: uvs,
      indices: indices,
      retainCpuData: false,
    );
  }

  /// La dirección del centro del trozo [k] (unitaria, sin el suelo).
  vm.Vector3 _chunkDir(int k) {
    final face = VoxelGrid.faceOfChunk(k);
    const w = 2 / VoxelGrid.chunks;
    return VoxelGrid.direction(face, -1 + (VoxelGrid.ciOf(k) + 0.5) * w,
        -1 + (VoxelGrid.cjOf(k) + 0.5) * w);
  }

  vm.Vector3 _chunkCenter(int k) {
    final face = VoxelGrid.faceOfChunk(k);
    const w = 2 / VoxelGrid.chunks;
    final d = VoxelGrid.direction(face, -1 + (VoxelGrid.ciOf(k) + 0.5) * w,
        -1 + (VoxelGrid.cjOf(k) + 0.5) * w);
    // Sobre el suelo (no al radio del planeta: hay lomas de decenas de u).
    final f = VoxelGrid.faceUv(d);
    return d * _b.radiusAt(f.face, f.u, f.v);
  }

  /// Sin hierba en lo picado, aplanado o sumado (`picar.md` §1).
  bool _grassHidden(vm.Vector3 center) =>
      (_ops?.bareAt(center, except: _inShader) ?? false) ||
      _caveCutsGrass(center);

  /// Una boca grande o un barranco (las operaciones de las cuevas, no las
  /// del pico que recorta el shader) abre el suelo en la tesela: sin
  /// pasto parado en el aire dentro del arco (v2.1). Mira el centro y
  /// cuatro puntos a 2,5 u.
  final Map<int, List<DigOp>> _grassCuts = {};

  /// Lo que cambió desde el último cuadro para el pasto (esferas: centro
  /// y radio con margen); [_grassDirty] es mirarlo todo.
  final List<vm.Vector4> _grassNear = [];

  void _grassAround(DigOp o) =>
      _grassNear.add(vm.Vector4(o.x, o.y, o.z, o.radius + DigOps.bareMargin + 2.5));

  bool _caveCutsGrass(vm.Vector3 center) {
    final len = center.length;
    if (len < 1) return false;
    final up = center / len;
    final f = VoxelGrid.faceUv(up);
    final k = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
    // Las de cada trozo, una vez (se vacía al cambiar lo picado o las del
    // shader): armarla por tesela era la mitad del costo.
    // De las cuevas, solo las que abren el suelo ([DigOps.isOpen]): las
    // enterradas no cortan pasto y eran cientos por trozo.
    // Las entradas ([DigOpKind.window]) van siempre, también las que
    // recorta el shader: no cambian la densidad, solo avisan que ahí el
    // hueco lo abre el ruido de [CaveField] (`cuevas_v2.md` §13.7). Antes
    // el pasto miraba solo las operaciones y quedaba tendido sobre el pozo
    // de una entrada (pasto flotando, 2026-12-16).
    final o = ops;
    final cut = _grassCuts[k] ??= [
      for (final op in _opsOf(k))
        if (op.kind == DigOpKind.window ||
            (!_inShader.contains(op) && (!o.isNatural(op) || o.isOpen(op))))
          op
    ];
    if (cut.isEmpty) return false;
    final caves =
        cut.any((op) => op.kind == DigOpKind.window) ? _field : null;
    final (e1, e2) = CavernDecor.axes(up);
    for (final (a, b) in const [(0.0, 0.0), (2.5, 0.0), (-2.5, 0.0), (0.0, 2.5), (0.0, -2.5)]) {
      final d = (up * len + e1 * a + e2 * b).normalized();
      final g = _baseAtDir(d);
      final p = d * (g - 0.4);
      if (DigOps.densityWith(g, p.x, p.y, p.z, cut, caves: caves) < 0) {
        return true;
      }
    }
    return false;
  }

  /// Las operaciones que recorta el shader de la hierba brizna a brizna:
  /// las [DigOps.shaderSlots] más cercanas (las demás esconden la tesela).
  Set<DigOp> _inShader = {};
  double _holesAt = -10;
  int _holesVersion = -1;

  void _updateHoles() {
    final g = game.grassTiles;
    if (g == null) return;
    final o = ops;
    if (_clock - _holesAt < 0.25 && _holesVersion == o.version) return;
    _holesAt = _clock;
    _holesVersion = o.version;
    final near = o.nearest(_me);
    final h = DigOps.shaderHoles(near);
    g
      ..bare = h.holes
      ..bareBound = h.bound;
    final set = near.toSet();
    if (set.length != _inShader.length || !set.containsAll(_inShader)) {
      for (final o in set.difference(_inShader)) {
        _grassAround(o);
      }
      for (final o in _inShader.difference(set)) {
        _grassAround(o);
      }
      _inShader = set;
    }
  }

  // ── Suelo para la física (§6) ──────────────────────────────────────

  final Map<(int, int, int, int), double?> _groundCache = {};

  double? _ground(vm.Vector3 d) {
    final o = _ops;
    if (o == null || (!_v3 && (o.isEmpty || _chunks.isEmpty))) return null;
    final r0 = _radius;
    final me = _me;
    final meLen = me.length;
    final (along: mAlong, lat2: mLat2) = DigOps.offAxis(me.x, me.y, me.z, d);
    final feet = meLen - TravelerBody.feetBelowCenter;
    final nearMe = mLat2 < 1.0 && mAlong > 0;
    // Bajo tierra (en un túnel), al lado del viajero nunca vale el suelo
    // de afuera: sería subirlo de golpe a la superficie (pedido del
    // dueño, 2026-12-13: «al pegarme al borde del túnel me teletransporta
    // arriba»). Donde no hay picado, o el trozo aún no tiene malla, es
    // roca: el suelo se queda a la altura de los pies y la pared
    // ([_push]) no deja pasar.
    final buriedHere = nearMe && _underground(me);
    // Rápido: alguna operación cerca de esta dirección (o el viajero en la
    // capa de las cuevas de ruido, `cuevas_v2.md` §3). Solo las del trozo
    // de [d] (en caché): recorrer todas las cercanas por cada consulta
    // era 4–5 % del hilo volando (rendimiento, 2026-12-14).
    var near = nearMe && _inCaveLayer(me);
    final f = VoxelGrid.faceUv(d);
    final chunk = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
    final cells = _digCells(chunk), list = cells.all;
    if (!near && list.isEmpty) return buriedHere ? feet : null;
    for (final op in near ? const <DigOp>[] : list) {
      final (:along, :lat2) = DigOps.offAxis(op.x, op.y, op.z, d);
      if (along <= 0) continue;
      final reach = op.radius + 0.05;
      if (lat2 < reach * reach) {
        near = true;
        break;
      }
    }
    if (!near) return buriedHere ? feet : null;
    final secFeet = VoxelGrid.sectionKey(
        chunk,
        VoxelGrid.sectionOfLayer(
            ((math.min(feet, _b.radiusAt(f.face, f.u, f.v)) - _radius) /
                    VoxelGrid.layer)
                .floor()));
    if (!_v3 && !(_secs[secFeet]?.built ?? false)) {
      return buriedHere ? feet : null;
    }
    // Cerca del viajero: el suelo bajo sus pies (túneles); lejos, el de
    // más arriba.
    final base = _b.radiusAt(f.face, f.u, f.v);
    final from = nearMe ? feet + 0.35 : base + 3.6;
    final key = (
      (d.x * r0 / 0.01).round(),
      (d.y * r0 / 0.01).round(),
      (d.z * r0 / 0.01).round(),
      (from / 0.05).round(),
    );
    if (_groundCache.containsKey(key)) return _groundCache[key];
    if (_groundCache.length > 4096) _groundCache.clear();
    double dens(double r) => _densityIn(cells, base, d, r);
    final floor = base - maxDepth - 0.6;
    final out = buriedHere
        ? DigOps.tunnelGround(dens, feet, floor, inRock: _densityAt(me) > 0)
        : DigOps.surfaceBelow(dens, from, floor);
    _groundCache[key] = out;
    return out;
  }

  // ── Suelo de cada animal (`fauna_por_planeta.md` §8.1) ─────────────

  /// Celdas de 0,5 u: si hay algo picado cerca (se rehace al cambiar las
  /// operaciones). Con muchos animales, lo común (nada picado) no recorre
  /// las operaciones en cada paso.
  final Map<(int, int, int), bool> _digNearCell = {};
  int _digNearVersion = -1;

  /// El suelo de un animal con los pies a [feet]: el de su propia sección,
  /// no el de la del viajero ([_ground] mira a `_me`). null: el natural;
  /// NaN: su sección no tiene malla aún (el animal da la vuelta).
  double? _groundFor(vm.Vector3 d, double feet) {
    final o = _ops;
    if (o == null || (!_v3 && (o.isEmpty || _chunks.isEmpty))) return null;
    final f = VoxelGrid.faceUv(d);
    final chunk = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
    final cells = _digCells(chunk), list = cells.all;
    final base = _b.radiusAt(f.face, f.u, f.v);
    // Con los pies en la capa de las cuevas de ruido, el suelo es el de la
    // cueva aunque el trozo no tenga operaciones (como [_ground] con el
    // viajero). Antes devolvía el natural: la criatura que caía a una
    // cueva se iba a la superficie, 14 u arriba (2026-12-16).
    final inCave =
        _field?.inCaveLayer(base - feet) ?? CaveField.inLayer(base - feet);
    if (list.isEmpty && !inCave) return null;
    final r0 = _radius;
    if (!inCave) {
      if (ops.version != _digNearVersion) {
        _digNearVersion = ops.version;
        _digNearCell.clear();
      }
      final cell = (
        (d.x * r0 / 0.5).floor(),
        (d.y * r0 / 0.5).floor(),
        (d.z * r0 / 0.5).floor(),
      );
      final near = _digNearCell[cell] ??= list.any((op) {
        final (:along, :lat2) = DigOps.offAxis(op.x, op.y, op.z, d);
        // Con margen: la celda mide hasta 0,87 u de punta a punta.
        final reach = op.radius + 0.05 + 0.9;
        return along > 0 && lat2 < reach * reach;
      });
      if (!near) return null;
    }
    final sec = VoxelGrid.sectionKey(
        chunk,
        VoxelGrid.sectionOfLayer(
            ((math.min(feet, base) - _radius) / VoxelGrid.layer).floor()));
    // En v3 la física lee el campo, que siempre tiene dato (§7).
    if (!_v3 && !(_secs[sec]?.built ?? false)) return double.nan;
    // Lo mismo que [_ground] al lado del viajero sin enterrar: la misma
    // clave de caché vale para los dos.
    final from = feet + 0.35;
    final key = (
      (d.x * r0 / 0.01).round(),
      (d.y * r0 / 0.01).round(),
      (d.z * r0 / 0.01).round(),
      (from / 0.05).round(),
    );
    if (_groundCache.containsKey(key)) return _groundCache[key];
    if (_groundCache.length > 4096) _groundCache.clear();
    double dens(double r) => _densityIn(cells, base, d, r);
    final out = DigOps.surfaceBelow(dens, from, base - maxDepth - 0.6);
    _groundCache[key] = out;
    return out;
  }

  /// Si [p] está bajo tierra: más de 0,3 u bajo el suelo natural.
  /// Si el viajero va por debajo del lecho del lago que hay en [d]
  /// (`water.md` §22). Solo cerca de él: lejos, el lago es un lago.
  bool _underBed(vm.Vector3 d) {
    final me = _me;
    final (:along, :lat2) = DigOps.offAxis(me.x, me.y, me.z, d);
    if (along <= 0 || lat2 > underBedReach * underBedReach) return false;
    return me.length < _baseAtDir(d) - lakeRoof / 2;
  }

  /// Hasta dónde a los lados del viajero vale [_underBed] (u): su paso, su
  /// criatura y la cámara.
  static const underBedReach = 6.0;

  /// El techo de roca que queda siempre entre una cueva y el lago de
  /// arriba (u, `water.md` §22): el pico no lo pasa.
  static const lakeRoof = 2.0;

  /// Por qué no se puede tocar [p], o null. Bajo un lago se pica como en
  /// cualquier cueva hasta [lakeRoof] del lecho; bajo el mar y los ríos,
  /// nada (su superficie se dibuja también bajo tierra, `water.md` §16).
  String? _wetWhy(vm.Vector3 p, [double radius = 0]) {
    final len = p.length, d = p / len;
    final f = VoxelGrid.faceUv(d);
    final g = _b.at(f.face, f.u, f.v);
    if (!g.wet) return null;
    final deep = g.radius - len;
    if (g.radius <= _radius + lakeRoof || deep < 1) return 'Aquí hay agua';
    return deep - radius < lakeRoof
        ? 'Arriba hay un lago: este techo no se pica'
        : null;
  }

  bool _underground(vm.Vector3 p) {
    final len = p.length;
    return len - TravelerBody.feetBelowCenter < _baseAtDir(p / len) - 0.3;
  }

  /// La densidad picada en [p] (> 0 sólido).
  double _densityAt(vm.Vector3 p) {
    final len = p.length;
    final f = VoxelGrid.faceUv(p / len);
    final base = _b.radiusAt(f.face, f.u, f.v);
    final list = _digCells(VoxelGrid.chunkAtUv(f.face, f.u, f.v))
        .at(p.x, p.y, p.z);
    return DigOps.densityWith(base, p.x, p.y, p.z, list, caves: _field);
  }

  /// Las paredes de un túnel (`picar.md` §6, [DigOps.wallPush]); solo
  /// bajo tierra (en lo picado a cielo abierto manda el suelo, como
  /// antes).
  vm.Vector3? _push(vm.Vector3 center, double radius) {
    final o = _ops;
    if (o == null || (!_v3 && (o.isEmpty || _chunks.isEmpty))) return null;
    if (!_underground(center)) return null;
    var near = _inCaveLayer(center);
    for (final op in near ? const <DigOp>[] : _desiredOps()) {
      final reach = op.radius + radius + 1;
      final dx = op.x - center.x, dy = op.y - center.y, dz = op.z - center.z;
      if (dx * dx + dy * dy + dz * dz < reach * reach) {
        near = true;
        break;
      }
    }
    if (!near) return null;
    return DigOps.wallPush(_densityAt, center, radius);
  }

  List<DigOp> _nearOps = const [];
  double _nearOpsAt = -10;
  int _nearOpsVersion = -1;

  /// Las operaciones a menos de 150 u del viajero (se rehace cada 0,5 s).
  List<DigOp> _desiredOps() {
    if (_clock - _nearOpsAt > 0.5 || _nearOpsVersion != ops.version) {
      _nearOpsAt = _clock;
      _nearOpsVersion = ops.version;
      final me = _me;
      _nearOps = [
        for (final op in ops.all)
          if (op.center.distanceTo(me) < _rangeOf(op) + 60) op,
      ];
    }
    return _nearOps;
  }

  // ── Fantasma ───────────────────────────────────────────────────────

  double _ghostAt = 0;

  void _stepGhost() {
    final hand = camp.inventory.slots[camp.selected.value];
    final m = hand == null ? null : DigItems.blocks[hand.id];
    if (m == null || !camp.freeOnFoot) {
      _ghost.visible = false;
      return;
    }
    if (_clock - _ghostAt < 1 / 15) return; // 15 Hz basta
    _ghostAt = _clock;
    final look = _look();
    final hit = look == null ? null : _aim(look);
    if (hit == null || hit.wet) {
      _ghost.visible = false;
      return;
    }
    final f = VoxelGrid.faceUv(hit.point.normalized());
    final rgb = DigRules.color(m, _b.at(f.face, f.u, f.v).color);
    _ghostMat.baseColorFactor = vm.Vector4(rgb.$1, rgb.$2, rgb.$3, 0.32);
    _ghost
      ..position = hit.point - look! * 0.05
      ..scale = vm.Vector3.all(DigOps.pickRadius * 0.85)
      ..visible = true;
  }

  static MeshGeometry _geo(MeshArrays m) {
    MemLog.upload('cueva-arrays', m.positions.length ~/ 3, m.indices.length);
    return _geoOf(m);
  }

  static MeshGeometry _geoOf(MeshArrays m) => MeshGeometry.fromArrays(
        positions: m.positions,
        normals: m.normals,
        colors: m.colors,
        indices: m.indices,
        bounds: m.bounds,
        retainCpuData: false,
      );
}

/// Matas y piedras chicas sobre lo picado no se dibujan (`picar.md` §1):
/// su base a menos de R + 0,1 u de una operación.
class _GroundCut implements SceneryGroundCut {
  _GroundCut(this.dig);
  final DigController dig;

  @override
  int get revision => dig._ops?.version ?? 0;

  @override
  bool hides(double x, double y, double z) =>
      dig._ops?.bareAt(vm.Vector3(x, y, z), margin: 0.1) ?? false;
}

class _Chunk {
  /// Sus secciones (`cuevas_v2.md` §5).
  Set<int> secs = const {};

  /// Su rango cambió (se picó): rehacer [secs] y marcarlas.
  bool dirty = true;
  int sides = -1;

  /// Huella de sus operaciones la última vez ([_refreshChunk]).
  int? sig;

  /// Su centro sobre el suelo (no cambia; se calcula una vez).
  vm.Vector3? center;

  void mark() => dirty = true;
}

/// Una sección re-mallada (`cuevas_v2.md` §5): la piden las operaciones
/// ([byOps]) o las cuevas cerca del viajero ([byCave]).
/// Un lote de secciones de cueva vecinas (4 × 4 columnas × 2 secciones,
/// `cuevas_v2.md` §5): una sola malla, un solo draw.
class _Batch {
  final Set<int> members = {};
  Node? node;
  bool dirty = false;

  /// Lleva secciones de picado (bocas, barrancos).
  bool opsShadow = false;

  /// Solo secciones de picado enterradas (afuera, solo de cerca).
  bool buried = false;

  /// Centro y alcance (u) de sus secciones, para el cono de la vista.
  vm.Vector3 center = vm.Vector3.zero();
  double reach = 0;
}

class _Section {
  Node? node;
  _Section() {
    pending = true;
  }

  /// Si alguna puede estar pendiente: sin ninguna no se recorren todas en
  /// cada cuadro (`rendimiento.md` §10.17).
  static bool pending = true;

  bool _stale = true;
  bool get stale => _stale;
  set stale(bool on) {
    _stale = on;
    if (on) pending = true;
  }

  bool building = false, built = false;
  bool byOps = false, byCave = false;

  /// De picado, pero solo de las cuevas generadas (bocas, barrancos,
  /// redes): no cambia golpe a golpe y va en lote como las de cueva. Las
  /// que tocó el pico del jugador quedan sueltas (se rehacen seguido).
  bool natural = false;

  /// Resolución que le toca (1 entera, 2 media): solo las de picado de
  /// las cuevas generadas pasan a media lejos (`_updateLod`).
  int lod = 1;
  double? lodSince;

  /// El lote en que está (`_batchOf` al entrar).
  (int, int, int, int)? batchKey;

  /// De picado y entera bajo tierra (se calcula una vez, `_buriedOps`).
  bool? buried;
  int rev = 0;

  /// Triángulos de su malla.
  int tris = 0;

  /// Con qué resolución se mandó a mallar (1 entera, 2 media).
  int stride = 1;

  /// Sus puntos de piso y de techo (`DigChunkMesh.spots`).
  Float32List spots = Float32List(0);

  /// Su centro (no cambia; se calcula una vez).
  vm.Vector3? center;

  /// La malla en la CPU de una sección solo de cueva (para juntarla en su
  /// lote, `cuevas_v2.md` §5) y si ya está en él (su nodo, fuera de la
  /// escena).
  DigChunkMesh? mesh;
  bool inBatch = false;

  /// Qué lados se unen por aire ([DigLinks]; todos hasta que se malla).
  int links = DigLinks.all;

  /// La superficie de sus lagos (`cuevas_v2.md` §8), o null.
  Node? water;

  void mark() {
    stale = true;
    rev++;
  }
}
