import 'dart:io';
import 'dart:math' as math;
import 'dart:ui' show FrameTiming;

import 'package:flutter/foundation.dart';
import 'package:flutter/scheduler.dart' show SchedulerBinding;
import 'package:flutter_scene/scene.dart' hide ParticleSystem;
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../audio/domain/sfx_rules.dart' show SfxKind;
import '../../audio/presentation/game_sounds.dart';
import '../../camp/data/camp_store.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../combat/presentation/combat_controller.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../inventory/domain/inventory.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../mount/data/mesh_arrays.dart';
import '../../planet/domain/biome.dart';
import '../../player/domain/traveler_body.dart';
import '../../resources/data/cave_glow.dart';
import '../../resources/domain/night_glow.dart';
import '../../resources/presentation/particles.dart';
import '../../scenery/domain/scenery_presence.dart';
import '../../scenery/presentation/scenery_renderer.dart';
import '../../weather/presentation/shelter_uniforms.dart';
import '../../world/presentation/world_game.dart';
import '../data/cavern_meshes.dart';
import '../data/dig_base.dart';
import '../data/dig_cave_job.dart';
import '../data/dig_chunk_mesher.dart';
import '../data/dig_meshes.dart';
import '../domain/cavern_decor.dart';
import '../domain/dig_caves.dart';
import '../domain/dig_materials.dart';
import '../domain/dig_ops.dart';
import '../domain/dig_ores.dart';
import '../domain/voxel_grid.dart';
import 'cavern_view.dart';

part 'cave_network_photo_run.dart';
part 'cavern_photo_run.dart';
part 'dig_probe_run.dart';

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
    SceneryRenderer.groundCut = _cut;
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
    for (final k in chunks) {
      _wanted[k] = _clock;
    }
    _desiredAt = -10;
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
    _clock += dt;
    final seed = game.planetSeed;
    if (seed == null) return;
    if (seed != _seed) _loadPlanet(seed);
    _hookWorld();
    _askWorld();
    // Mantener el clic con el pico sigue picando (`picar.md` §1).
    if (_holding) {
      if (camp.inHand?.id == DigItems.pico && camp.groundedOnFoot) {
        camp.use();
      } else {
        _holding = false;
      }
    }
    if (probe) (_probeRun ??= _DigProbeRun(this)).tick(dt);
    if (cavePhotoDir != null) {
      // Con ALAS_FOTO_RED=1, las fotos de la red de cuevas (§16).
      if (_NetworkPhotoRun.wanted) {
        (_netPhoto ??= _NetworkPhotoRun(this)).tick(dt);
      } else {
        (_cavePhoto ??= _CavernPhotoRun(this)).tick(dt);
      }
    }
    // Con la foto de la cueva se mide cada parte del cuadro (§5): si uno
    // tarda, el log dice cuál.
    final laps = cavePhotoDir == null ? null : (lastLaps..clear());
    final sw = laps == null ? null : (Stopwatch()..start());
    void lap(String name) {
      if (sw == null) return;
      laps![name] = sw.elapsedMicroseconds;
      sw.reset();
    }

    _updateCaves();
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
    _updateHoles();
    lap('hoyos');
    if (_grassDirty) {
      _grassDirty = false;
      game.grassTiles?.refreshHidden();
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
  }

  /// Lo que tardó cada parte del último cuadro (µs; solo con la foto de
  /// la cueva).
  final Map<String, int> lastLaps = {};

  void _loadPlanet(int seed) {
    if (_seed != null && _dirty) _save();
    _seed = seed;
    _base = DigBase(game.flightWorld.sampler);
    _ops = DigOps(_radius);
    for (final c in _chunks.values) {
      if (c.node != null) root.remove(c.node!);
    }
    _chunks.clear();
    _wanted.clear();
    _damage.clear();
    _bank.clear();
    _fillDebt = 0;
    _level = null;
    _groundCache.clear();
    _opsCache.clear();
    _shownCache.clear();
    _caves.clear();
    _caveRegions = const {};
    _cavesAt = -10;
    _grassDirty = true;
    _desiredAt = -10;
    // En coop, el invitado espera las operaciones del anfitrión.
    final s = coop.session;
    if (s == null || s.isHost) {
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

  void _save() {
    final seed = _seed, o = _ops;
    if (seed == null || o == null) return;
    final s = coop.session;
    if (s != null && !s.isHost) return; // guarda quien manda
    _dirty = false;
    _store.writeJson(['mundos', '$seed', 'terreno.json'], o.toJson());
  }

  void dispose() {
    if (_dirty) _save();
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
    if (identical(game.flightWorld.voxelGround, _groundFn)) {
      game.flightWorld.voxelGround = null;
    }
    if (identical(game.flightWorld.voxelPush, _pushFn)) {
      game.flightWorld.voxelPush = null;
    }
    game.scene.remove(root);
  }

  // ── Enganches al mundo (se rehacen al cambiar de planeta) ─────────

  Object? _worldOf, _terrainOf, _grassOf;
  late final double? Function(vm.Vector3) _groundFn = _ground;
  late final vm.Vector3? Function(vm.Vector3, double) _pushFn = _push;

  void _hookWorld() {
    final w = game.flightWorld;
    if (!identical(w, _worldOf)) {
      _worldOf = w;
      w.voxelGround = _groundFn;
      w.voxelPush = _pushFn;
    }
    game.rainRoofs[_rainKey] = _rainRoofFn;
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
  final Map<int, List<DigOp>> _opsCache = {};
  int _opsCacheVersion = -1;

  List<DigOp> _opsOf(int chunk) {
    final o = ops;
    if (o.version != _opsCacheVersion) {
      _opsCacheVersion = o.version;
      _opsCache.clear();
    }
    return _opsCache[chunk] ??= o.opsFor(chunk);
  }

  /// La densidad en [p] (> 0 sólido), con la cara y (u, v) de su
  /// dirección si ya se saben.
  double _density(vm.Vector3 p) {
    final len = p.length;
    final f = VoxelGrid.faceUv(p / len);
    final br = _b.radiusAt(f.face, f.u, f.v);
    final list = _opsOf(VoxelGrid.chunkAtUv(f.face, f.u, f.v));
    if (list.isEmpty) return br - len;
    return DigOps.densityWith(br, p.x, p.y, p.z, list);
  }

  /// Qué hay en [p] (`picar.md` §3): lo cubierto o el perfil del lugar,
  /// con las vetas de la piedra (§14).
  DigMaterial _materialAtPoint(vm.Vector3 p) {
    final len = p.length;
    final f = VoxelGrid.faceUv(p / len);
    final g = _b.at(f.face, f.u, f.v);
    final chunk = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
    final list = _opsOf(chunk);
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
    final list = _opsOf(VoxelGrid.chunkAtUv(f.face, f.u, f.v));
    if (list.isEmpty) return base;
    double dens(double r) =>
        DigOps.densityWith(base, d.x * r, d.y * r, d.z * r, list);
    return DigOps.surfaceBelow(dens, base + 3.6, base - maxDepth - 0.6) ??
        base;
  }

  static const _rainKey = 'picado';
  late final double? Function(vm.Vector3) _rainRoofFn = _rainRoof;

  /// Lo sólido más alto sobre la columna [d] para la lluvia (`clima.md`
  /// §10.11): la superficie de arriba donde algo se picó o se puso (el
  /// suelo sobre un túnel o una cueva, un saliente); null en el suelo
  /// natural, que no tapa nada.
  double? _rainRoof(vm.Vector3 d) {
    final f = VoxelGrid.faceUv(d);
    if (_opsOf(VoxelGrid.chunkAtUv(f.face, f.u, f.v)).isEmpty) return null;
    return surfaceAt(d);
  }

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
        final f = VoxelGrid.faceUv(hit.normalized());
        return (point: hit, wet: _b.at(f.face, f.u, f.v).wet);
      }
      prevT = t;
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
    if (hit.wet) {
      camp.say('Aquí hay agua');
      return true;
    }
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
    if (g.wet) {
      if (toInventory) camp.say('Aquí hay agua');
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
    final rgb = DigRules.color(m, g.color);
    final tint = vm.Vector3(rgb.$1, rgb.$2, rgb.$3);
    final out = (game.cameraPosition - from)..normalize();
    particles.chips(from, out, up, color: tint, count: 6, speed: 0.7);
    final need = DigRules.hits(m);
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
    if (g.wet || len - g.radius > 3) return false;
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
    if (g.wet) {
      camp.say('Aquí hay agua');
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
    final pick = camp.inHand?.id == DigItems.pico && camp.freeOnFoot;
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
    if (hand.id == DigItems.pico) {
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
    if (hit.wet) {
      camp.say('Aquí hay agua');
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
    }
    _groundCache.clear();
    _desiredAt = -10;
    _grassDirty = true;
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
        _desiredAt = -10;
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
      _cellNature(int cell) {
    final col = VoxelGrid.columnOf(cell);
    final face = VoxelGrid.faceOfColumn(col);
    final u = VoxelGrid.edge(VoxelGrid.iOf(col)) + VoxelGrid.cellSize / 2;
    final v = VoxelGrid.edge(VoxelGrid.jOf(col)) + VoxelGrid.cellSize / 2;
    final g = _b.at(face, u, v);
    return (
      base: g.radius,
      biome: g.biome,
      color: g.color,
      ops: _opsOf(VoxelGrid.chunkOfColumn(col)),
    );
  }

  DigMaterial? _cellEdit(int cell) {
    if (ops.isEmpty) return null;
    final n = _cellNature(cell);
    if (n.ops.isEmpty) return null;
    final p = _cellCenter(cell);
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
    final n = _cellNature(cell);
    final p = _cellCenter(cell);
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

  /// Se arman las cuevas de las regiones a menos de esto (u).
  static const caveRange = 200.0;

  /// Las esferas enterradas de una cueva se mallan a menos de esto (u);
  /// las de la boca, a [_drawRange] (se ven desde afuera).
  static const caveDrawRange = 40.0;

  /// Región → su cueva (null: no tiene). Se arman en un isolate.
  final Map<(int, int, int), DigCave?> _caves = {};
  Set<(int, int, int)> _caveRegions = const {};
  double _cavesAt = -10;
  bool _cavesBuilding = false;

  /// Las cuevas cercanas: cada 1 s mira las regiones a [caveRange]; si
  /// cambiaron, arma las que faltan (en un isolate) y las pone en [ops].
  void _updateCaves() {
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
    compute(buildDigCaves, job).then((caves) {
      _cavesBuilding = false;
      if (seed != _seed) return;
      for (var i = 0; i < missing.length; i++) {
        _caves[missing[i]] = caves[i];
      }
      if (_caves.length > 64) {
        _caves.removeWhere((r, _) => !want.contains(r));
      }
      _setCaves(want);
    }, onError: (Object e) {
      _cavesBuilding = false;
    });
  }

  /// Cuánto tardó el último [_setCaves] (µs) y cuántas veces corrió: la
  /// foto de la cueva los anota al recorrer (`picar.md` §5).
  int lastSetCavesUs = 0, setCavesCount = 0;

  void _setCaves(Set<(int, int, int)> regions) {
    final sw = Stopwatch()..start();
    _setCavesNow(regions);
    lastSetCavesUs = sw.elapsedMicroseconds;
    setCavesCount++;
  }

  void _setCavesNow(Set<(int, int, int)> regions) {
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
    _grassDirty = true;
    _desiredAt = -10;
    for (final p in parts) {
      for (final k in p.chunks.keys) {
        _chunks[k]?.mark();
      }
    }
  }

  double _coverAt = -10;

  /// Bajo techo de roca (§13): la cámara bajo el suelo natural y con roca
  /// encima (no en un pozo abierto). De 0 a 1 en los primeros 2,5 u.
  /// 4 veces por segundo; `WorldGame` lo suaviza.
  void _updateCover() {
    if (_clock - _coverAt < 0.25) return;
    _coverAt = _clock;
    game.underground = coverAt(game.cameraPosition);
  }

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
  double _rangeOf(DigOp op) =>
      ops.isNatural(op) && !ops.isOpen(op) ? caveDrawRange : _drawRange;

  // ── Trozos re-mallados (§5) ────────────────────────────────────────

  /// Se arman a menos de [_drawRange] u y se sueltan a [_dropRange].
  static const _drawRange = 90.0, _dropRange = 120.0;

  final Map<int, _Chunk> _chunks = {};
  final Map<int, double> _wanted = {};
  final Map<DigOp, Set<int>> _shownCache = {};
  double _desiredAt = -10;
  int _building = 0;

  Set<int> _meshedChunks() => {
        for (final e in _chunks.entries)
          if (e.value.node != null) e.key,
      };

  void _syncChunks() {
    if (_clock - _desiredAt > 0.5) {
      _desiredAt = _clock;
      _updateDesired();
    }
    // Hasta 2 trabajos a la vez, de a 2 trozos.
    final terrain = game.terrain, config = game.config;
    if (terrain == null || config == null || _building >= 2) return;
    final me = _me;
    // Los 2 más cercanos, sin ordenar todos: con la red de cuevas (§16)
    // quedan cientos pendientes y ordenarlos (con el centro de cada uno
    // calculado en cada comparación) costaba 6–17 ms por cuadro.
    MapEntry<int, _Chunk>? first, second;
    var d1 = double.infinity, d2 = double.infinity;
    for (final e in _chunks.entries) {
      final c = e.value;
      if (!c.stale || c.building) continue;
      final d = (c.center ??= _chunkCenter(e.key)).distanceToSquared(me);
      if (d < d1) {
        second = first;
        d2 = d1;
        first = e;
        d1 = d;
      } else if (d < d2) {
        second = e;
        d2 = d;
      }
    }
    if (first == null) return;
    final batch = [first, ?second];
    final revs = <int, int>{};
    for (final e in batch) {
      e.value.building = true;
      e.value.stale = false;
      revs[e.key] = e.value.rev;
    }
    _building++;
    final seed = _seed;
    final DigChunkJob job = (
      config: config,
      chunks: [
        for (final e in batch)
          (
            chunk: e.key,
            sides: _sides(e.key),
            ops: [for (final o in _opsOf(e.key)) o.toList()],
            cave: _hasCave(e.key),
          ),
      ],
    );
    compute(buildDigChunks, job).then((meshes) {
      _building--;
      if (seed != _seed) return;
      for (final m in meshes) {
        final c = _chunks[m.chunk];
        if (c == null) continue;
        c.building = false;
        if (c.rev != revs[m.chunk]) c.stale = true;
        _show(c, m);
      }
    }, onError: (Object e) {
      _building--;
      for (final e in batch) {
        e.value
          ..building = false
          ..stale = true;
      }
    });
  }

  void _updateDesired() {
    final me = _me;
    final want = <int>{};
    for (final op in ops.all) {
      if (op.center.distanceTo(me) > _rangeOf(op)) continue;
      // Las cuevas no cambian: sin margen de vecinos (§13).
      want.addAll(_shownCache[op] ??=
          ops.isNatural(op) ? ops.touched(op) : ops.shownFor(op));
    }
    _wanted.removeWhere((k, t) => _clock - t > 5);
    for (final k in _wanted.keys) {
      if (_chunkCenter(k).distanceTo(me) < _drawRange) want.add(k);
    }
    // Una red de cuevas son ~700 esferas por región (§16): con 8192 el
    // caché se vaciaba a cada rato.
    if (_shownCache.length > 32768) _shownCache.clear();
    var changed = false;
    for (final k in want) {
      if (_chunks.containsKey(k)) continue;
      _chunks[k] = _Chunk();
      changed = true;
    }
    // Una vez: [DigOps.chunks] arma el conjunto entero en cada llamada
    // (con la red, ~6000 trozos por cada trozo mostrado: 50–80 ms).
    final withOps = ops.chunks;
    for (final k in _chunks.keys.toList()) {
      if (want.contains(k)) continue;
      final dist = (_chunks[k]!.center ??= _chunkCenter(k)).distanceTo(me);
      if (dist < _dropRange &&
          withOps.contains(k) &&
          (dist < caveDrawRange + 15 || !_onlyBuried(k))) {
        continue;
      }
      final c = _chunks.remove(k)!;
      if (c.node != null) root.remove(c.node!);
      changed = true;
    }
    if (changed) {
      // Cambian los vecinos: los bordes se rehacen.
      for (final e in _chunks.entries) {
        if (e.value.sides != _sides(e.key)) e.value.mark();
      }
      game.terrain?.setSinks(_meshedChunks());
      _groundCache.clear();
    }
  }

  /// Si en el trozo [k] solo hay cuevas enterradas (esos se sueltan a
  /// [caveDrawRange] + 15 u, sin esperar a [_dropRange]).
  bool _onlyBuried(int k) {
    final list = _opsOf(k);
    return list.isNotEmpty &&
        list.every((op) => ops.isNatural(op) && !ops.isOpen(op));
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

  void _show(_Chunk c, DigChunkMesh m) {
    final sw = Stopwatch()..start();
    _showNow(c, m);
    showUs += sw.elapsedMicroseconds;
    showCount++;
  }

  void _showNow(_Chunk c, DigChunkMesh m) {
    final material = game.terrain?.material;
    if (material == null) {
      c.stale = true;
      return;
    }
    c.sides = _sides(m.chunk);
    final node = Node(
      name: 'trozo-picado',
      mesh: Mesh(
          MeshGeometry.fromArrays(
            positions: m.positions,
            normals: m.normals,
            colors: m.colors,
            texCoords: m.uvs,
            indices: m.indices,
            retainCpuData: false,
          ),
          material),
    )..position = m.origin;
    final first = c.node == null;
    if (c.node != null) root.remove(c.node!);
    c.node = node;
    root.add(node);
    if (first) {
      game.terrain?.setSinks(_meshedChunks());
    }
    _groundCache.clear();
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
      _ops?.bareAt(center, except: _inShader) ?? false;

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
      _inShader = set;
      _grassDirty = true;
    }
  }

  // ── Suelo para la física (§6) ──────────────────────────────────────

  final Map<(int, int, int, int), double?> _groundCache = {};

  double? _ground(vm.Vector3 d) {
    final o = _ops;
    if (o == null || o.isEmpty || _chunks.isEmpty) return null;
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
    // Rápido: alguna operación cerca de esta dirección.
    var near = false;
    for (final op in _desiredOps()) {
      final (:along, :lat2) = DigOps.offAxis(op.x, op.y, op.z, d);
      if (along <= 0) continue;
      final reach = op.radius + 0.05;
      if (lat2 < reach * reach) {
        near = true;
        break;
      }
    }
    if (!near) return buriedHere ? feet : null;
    final f = VoxelGrid.faceUv(d);
    final chunk = VoxelGrid.chunkAtUv(f.face, f.u, f.v);
    if (_chunks[chunk]?.node == null) return buriedHere ? feet : null;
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
    final list = _opsOf(chunk);
    double dens(double r) =>
        DigOps.densityWith(base, d.x * r, d.y * r, d.z * r, list);
    final floor = base - maxDepth - 0.6;
    final out = buriedHere
        ? DigOps.tunnelGround(dens, feet, floor, inRock: _densityAt(me) > 0)
        : DigOps.surfaceBelow(dens, from, floor);
    _groundCache[key] = out;
    return out;
  }

  /// Si [p] está bajo tierra: más de 0,3 u bajo el suelo natural.
  bool _underground(vm.Vector3 p) {
    final len = p.length;
    return len - TravelerBody.feetBelowCenter < _baseAtDir(p / len) - 0.3;
  }

  /// La densidad picada en [p] (> 0 sólido).
  double _densityAt(vm.Vector3 p) {
    final len = p.length;
    final f = VoxelGrid.faceUv(p / len);
    final base = _b.radiusAt(f.face, f.u, f.v);
    final list = _opsOf(VoxelGrid.chunkAtUv(f.face, f.u, f.v));
    return DigOps.densityWith(base, p.x, p.y, p.z, list);
  }

  /// Las paredes de un túnel (`picar.md` §6, [DigOps.wallPush]); solo
  /// bajo tierra (en lo picado a cielo abierto manda el suelo, como
  /// antes).
  vm.Vector3? _push(vm.Vector3 center, double radius) {
    final o = _ops;
    if (o == null || o.isEmpty || _chunks.isEmpty) return null;
    if (!_underground(center)) return null;
    var near = false;
    for (final op in _desiredOps()) {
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

  static MeshGeometry _geo(MeshArrays m) => MeshGeometry.fromArrays(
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
  Node? node;
  bool stale = true, building = false;
  int rev = 0, sides = -1;

  /// Su centro sobre el suelo (no cambia; se calcula una vez).
  vm.Vector3? center;

  void mark() {
    stale = true;
    rev++;
  }
}
