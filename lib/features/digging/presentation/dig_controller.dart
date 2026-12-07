import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart' hide ParticleSystem;
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../camp/data/camp_store.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../inventory/domain/inventory.dart';
import '../../mount/data/mesh_arrays.dart';
import '../../planet/domain/biome.dart';
import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../player/domain/traveler_body.dart';
import '../../resources/presentation/particles.dart';
import '../../world/presentation/world_game.dart';
import '../data/dig_meshes.dart';
import '../data/voxel_chunk_mesher.dart';
import '../domain/dig_materials.dart';
import '../domain/terrain_edits.dart';
import '../domain/voxel_grid.dart';

/// Lo que devuelve [DigController.raycast]: el cubito sólido al que
/// apuntas y la celda de aire justo antes (donde se pondría uno).
typedef VoxelHit = ({int cell, int before, vm.Vector3 point});

/// Picar y rearmar el terreno con voxels (`picar.md`).
///
/// - El pico (una [SwingTool] del campamento) pega con el tajo de arriba
///   abajo: cada cubito aguanta [DigRules.hits] golpes; al romperse da su
///   material (el de su bioma y hondura) y salen lascas.
/// - Con tierra, arena, piedra, nieve o barro en la mano, el clic pone
///   un cubito donde miras.
/// - Donde hay cambios, el trozo de 2,4 u (y los vecinos si el cambio
///   queda cerca del borde) se dibuja con cubitos y el terreno de alturas
///   se hunde debajo (`TerrainRenderer.setSinks`); el pasto ahí no crece.
/// - Solo se guardan y comparten los cubitos cambiados ([TerrainEdits]).
///
/// API para otros sistemas (criaturas que pican, `picar.md` §8):
/// [raycast], [hitCell], [placeCell], [materialAt] y [onDig].
class DigController {
  DigController(this.game, this.coop, this.camp, {CampStore? store})
      : _store = store ?? CampStore() {
    _material = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
      ..roughnessFactor = 0.95;
    _markMat = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(0.2, 0.15, 0.1, 1)
      ..roughnessFactor = 1;
    _ghostMat = UnlitMaterial()
      ..alphaMode = AlphaMode.blend
      ..baseColorFactor = vm.Vector4(1, 1, 1, 0.3);
    final cube = _geo(DigMeshes.cube());
    _mark = Node(name: 'golpe-voxel', mesh: Mesh(cube, _markMat))
      ..shadowCastingMode = ShadowCastingMode.off
      ..visible = false;
    _ghost = Node(name: 'fantasma-voxel', mesh: Mesh(cube, _ghostMat))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds
      ..visible = false;
    root
      ..add(_mark)
      ..add(_ghost)
      ..add(particles.root);
    particles.root.layers = RenderLayers.clouds;
    game.scene.add(root);

    // El pico en la mano: 3.ª persona (del codo) y vista.
    final pick = _geo(DigMeshes.pick());
    _pickInHand = Node(name: 'pico', mesh: Mesh(pick, _material))
      ..shadowCastingMode = ShadowCastingMode.off
      ..position = vm.Vector3(0, -0.044, 0)
      ..visible = false;
    game.traveler.elbows[0].add(_pickInHand);
    final pickView = Node(name: 'pico-vista', mesh: Mesh(pick, _material))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds
      ..scale = vm.Vector3.all(TravelerBody.scale);
    camp.swingTools[DigItems.pico] = SwingTool(
      inHand: _pickInHand,
      firstPerson: pickView,
      impact: _impact,
    );
    // Clic con un material en la mano: poner (antes que la fase 8).
    final prevUse = camp.onUse;
    camp.onUse = (hand) => _use(hand) || (prevUse?.call(hand) ?? false);
    camp.frameHooks.add(_frame);
    final prevGame = coop.onGame;
    coop.onGame = (from, data) {
      if (!_onGame(from, data)) prevGame?.call(from, data);
    };
  }

  final WorldGame game;
  final CoopController coop;
  final CampController camp;
  final CampStore _store;

  /// Los cubitos cambiados de este mundo (lo que se guarda y comparte).
  final TerrainEdits edits = TerrainEdits();

  /// Cada cubito roto o puesto (el sonido y las criaturas que pican se
  /// enganchan aquí): material y si se rompió (false: se puso).
  void Function(DigMaterial m, bool broke)? onDig;

  /// Cada cubito que cambió (roto, puesto, o que llegó por coop): el agua
  /// de celdas despierta ahí (`water.md` §12.7).
  final List<void Function(int cell)> cellListeners = [];

  /// Pide que estos trozos se armen como voxels aunque no tengan cambios
  /// (el agua de celdas, `water.md` §12.5); se sueltan lejos como los
  /// demás.
  void wantChunks(Iterable<int> chunks) {
    for (final k in chunks) {
      if (_chunks.containsKey(k) || _pending.contains(k)) continue;
      _want.add(k);
    }
  }

  final Node root = Node(name: 'picar');
  final ParticleSystem particles = ParticleSystem();
  late final PhysicallyBasedMaterial _material, _markMat;
  late final UnlitMaterial _ghostMat;
  late final Node _mark, _ghost, _pickInHand;

  int? _seed;
  PlanetConfig? _config;
  double _clock = 0, _saveAt = 0;
  bool _dirty = false, _askedWorld = false;

  // ── Cuadro ─────────────────────────────────────────────────────────

  void _frame(double dt) {
    _clock += dt;
    final seed = game.planetSeed;
    if (seed == null) return;
    if (seed != _seed) _loadPlanet(seed);
    _hookWorld();
    _askWorld();
    _syncChunks();
    _fadeChunks(dt);
    _stepMark(dt);
    _stepGhost();
    particles.update(dt, game.cameraPosition);
    if (_dirty && _clock - _saveAt > 10) {
      _saveAt = _clock;
      _save();
    }
  }

  void _loadPlanet(int seed) {
    if (_seed != null && _dirty) _save();
    _seed = seed;
    _config = game.config;
    for (final c in _chunks.values) {
      if (c.node != null) root.remove(c.node!);
    }
    _chunks.clear();
    _natural.clear();
    _want.clear();
    _damage.clear();
    edits.clear();
    final d = _store.readJson(['mundos', '$seed', 'voxels.json']);
    // En coop, el invitado espera los cambios del anfitrión.
    final s = coop.session;
    if (d != null && (s == null || s.isHost)) edits.loadJson(d);
    _askedWorld = false;
    _worldOf = null;
    _terrainOf = null;
    _grassOf = null;
  }

  void _save() {
    final seed = _seed;
    if (seed == null) return;
    final s = coop.session;
    if (s != null && !s.isHost) return; // guarda quien manda
    _dirty = false;
    _store.writeJson(['mundos', '$seed', 'voxels.json'], edits.toJson());
  }

  void dispose() {
    if (_dirty) _save();
    camp.frameHooks.remove(_frame);
    camp.swingTools.remove(DigItems.pico);
    _pickInHand.parent?.remove(_pickInHand);
    if (identical(game.flightWorld.voxelGround, _groundFn)) {
      game.flightWorld.voxelGround = null;
    }
    game.scene.remove(root);
  }

  // ── Enganches al mundo (se rehacen al cambiar de planeta) ─────────

  Object? _worldOf, _terrainOf, _grassOf;
  late final double? Function(vm.Vector3) _groundFn = _ground;

  void _hookWorld() {
    final w = game.flightWorld;
    if (!identical(w, _worldOf)) {
      _worldOf = w;
      w.voxelGround = _groundFn;
    }
    final t = game.terrain;
    if (t != null && !identical(t, _terrainOf)) {
      _terrainOf = t;
      t.setSinks(_shownChunks());
    }
    final g = game.grassTiles;
    if (g != null && !identical(g, _grassOf)) {
      _grassOf = g;
      g.hiddenAt = _grassHidden;
      g.refreshHidden();
    }
  }

  // ── Lo natural (de la semilla) ─────────────────────────────────────

  TerrainSampler get _sampler => game.flightWorld.sampler;
  double get _radius => _sampler.config.radius;

  /// Columna → (capa de arriba, bioma, agua), para las que no están en un
  /// trozo armado (apuntar lejos de los trozos).
  final Map<int, (int, Biome, bool)> _natural = {};

  (int, Biome, bool) _nature(int col) {
    final chunk = _chunks[VoxelGrid.chunkOfColumn(col)]?.nature;
    if (chunk != null) {
      final di = VoxelGrid.iOf(col) - VoxelGrid.ciOf(chunk.chunk) * VoxelGrid.chunk;
      final dj = VoxelGrid.jOf(col) - VoxelGrid.cjOf(chunk.chunk) * VoxelGrid.chunk;
      return (chunk.topAt(di, dj), chunk.biomeAt(di, dj), chunk.wetAt(di, dj));
    }
    final hit = _natural[col];
    if (hit != null) return hit;
    if (_natural.length > 4096) _natural.clear();
    final d = VoxelGrid.columnDirection(col);
    final s = _sampler.sample(d.x, d.y, d.z);
    final top = _sampler.config.maxElevation;
    final ground = _radius + math.max(s.elevation, 0.0) * top;
    final lake = _sampler.lakeLevel(d.x, d.y, d.z);
    final wet =
        s.elevation <= 0.0005 || (lake != null && s.elevation * top < lake);
    return _natural[col] = (VoxelGrid.naturalTop(_radius, ground), s.biome, wet);
  }

  DigMaterial _naturalAt(int cell) {
    final (top, biome, _) = _nature(VoxelGrid.columnOf(cell));
    final l = VoxelGrid.layerOf(cell);
    if (l > top) return DigMaterial.air;
    return DigRules.natural(biome, top - l);
  }

  /// De qué es el cubito [cell] ahora (con los cambios).
  DigMaterial materialAt(int cell) => edits.at(cell) ?? _naturalAt(cell);

  // ── Apuntar ────────────────────────────────────────────────────────

  /// El primer cubito sólido en el rayo desde [from] hacia [dir]
  /// (unitario), a menos de [reach] u, y la celda de aire antes de él.
  VoxelHit? raycast(vm.Vector3 from, vm.Vector3 dir, double reach) {
    const step = 0.03;
    final p = vm.Vector3.zero();
    var before = -1;
    for (var t = 0.0; t <= reach; t += step) {
      p
        ..setFrom(from)
        ..addScaled(dir, t);
      final r = p.length;
      final col = VoxelGrid.columnAt(p / r);
      final cell = VoxelGrid.cellKey(col, VoxelGrid.layerAt(_radius, r));
      if (materialAt(cell) != DigMaterial.air) {
        return (cell: cell, before: before, point: p.clone());
      }
      before = cell;
    }
    return null;
  }

  // ── El pico ────────────────────────────────────────────────────────

  /// Al pegar con el pico: el cubito que miras, a tu alcance.
  bool _impact(vm.Vector3 eye, vm.Vector3 look) {
    final me = game.localState.rider.position;
    final reach = eye.distanceTo(me) + TravelerBody.reach + 0.35;
    final hit = raycast(eye, look, reach);
    if (hit == null) return false;
    hitCell(hit.cell, at: hit.point);
    return true;
  }

  /// Golpes que lleva cada cubito (se olvidan a los 6 s).
  final Map<int, ({int hits, double at})> _damage = {};
  int? _markCell;
  double _markT = 0;

  /// Un golpe de pico (o de una criatura) al cubito [cell], con [power]
  /// golpes. Devuelve el material si se rompió (y suma lo que da a la
  /// mochila si [toInventory]); null si aguantó o no se puede.
  DigMaterial? hitCell(int cell,
      {int power = 1, vm.Vector3? at, bool toInventory = true}) {
    final m = materialAt(cell);
    if (m == DigMaterial.air) return null;
    final col = VoxelGrid.columnOf(cell);
    final (top, _, wet) = _nature(col);
    final up = VoxelGrid.columnDirection(col);
    final center = _cellCenter(cell);
    final from = at ?? center;
    if (wet) {
      if (toInventory) camp.say('Aquí hay agua');
      return null;
    }
    if (VoxelGrid.layerOf(cell) < top - VoxelGrid.maxDepth) {
      if (toInventory) camp.say('Roca dura: no se puede picar más hondo');
      _shake(cell);
      return null;
    }
    final prev = _damage[cell];
    final hits = (prev != null && _clock - prev.at < 6 ? prev.hits : 0) + power;
    final need = DigRules.hits(m);
    final rgb = DigRules.color(m, const LinearColor(0.35, 0.45, 0.2));
    final tint = vm.Vector3(rgb.$1, rgb.$2, rgb.$3);
    // Lascas en cada golpe, hacia ti.
    final out = (game.cameraPosition - from)..normalize();
    particles.chips(from, out, up, color: tint, count: 6, speed: 0.7);
    if (hits < need) {
      _damage[cell] = (hits: hits, at: _clock);
      _markCell = cell;
      _markT = 0;
      _markMat.baseColorFactor = vm.Vector4(
          tint.x * 0.55, tint.y * 0.55, tint.z * 0.55, 1);
      _crack = hits / need;
      _shake(cell);
      onDig?.call(m, false);
      return null;
    }
    _damage.remove(cell);
    if (_markCell == cell) _markCell = null;
    _set(cell, DigMaterial.air, broadcast: true);
    // Se rompe: cubitos que saltan del tamaño de la capa.
    particles.chips(center, out, up,
        color: tint, count: 8, speed: 0.9, size: 3);
    particles.dust(center, up);
    final item = DigRules.yieldOf(m);
    if (toInventory && item != null) camp.receive({item: 1});
    onDig?.call(m, true);
    return m;
  }

  /// Pone [m] en la celda de aire [cell]. false si no se puede (ocupada,
  /// en el agua o encima del viajero).
  bool placeCell(int cell, DigMaterial m) {
    if (m == DigMaterial.air || materialAt(cell) != DigMaterial.air) {
      return false;
    }
    final col = VoxelGrid.columnOf(cell);
    final (top, _, wet) = _nature(col);
    if (wet) return false;
    final l = VoxelGrid.layerOf(cell);
    if (l > top + 60) return false;
    // No encima de ti.
    final me = game.localState.rider.position;
    final c = _cellCenter(cell);
    final up = me.normalized();
    final rel = c - me;
    final h = rel.dot(up);
    final side = (rel - up * h).length;
    final w = VoxelGrid.columnWidth(_radius);
    if (side < 0.12 + w * 0.6 &&
        h > -TravelerBody.feetBelowCenter - VoxelGrid.layer &&
        h < 0.4) {
      return false;
    }
    _set(cell, m, broadcast: true);
    particles.dust(c, VoxelGrid.columnDirection(col));
    onDig?.call(m, false);
    return true;
  }

  // ── Poner con clic ─────────────────────────────────────────────────

  bool _use(ItemStack? hand) {
    if (hand == null) return false;
    final m = DigItems.blocks[hand.id];
    if (m == null) return false;
    final hit = _aim();
    // Sin suelo a tu alcance, el clic queda para lo demás.
    if (hit == null || hit.before < 0) return false;
    if (placeCell(hit.before, m)) {
      camp.spend({hand.id: 1});
    } else {
      camp.say('Ahí no cabe');
    }
    return true;
  }

  VoxelHit? _aim() {
    final m = game.cameraNode.globalTransform;
    final look = vm.Vector3(m[8], m[9], m[10]);
    if (look.length2 < 1e-12) return null;
    look.normalize();
    final eye = game.cameraPosition;
    final me = game.localState.rider.position;
    return raycast(eye, look, eye.distanceTo(me) + TravelerBody.reach + 0.6);
  }

  // ── Cambiar un cubito ──────────────────────────────────────────────

  void _set(int cell, DigMaterial m, {required bool broadcast}) {
    edits.set(cell, m, _naturalAt(cell));
    _dirty = true;
    if (broadcast) coop.session?.sendGame(TerrainEdits.message(cell, m));
    _touched(cell);
    for (final f in cellListeners) {
      f(cell);
    }
  }

  /// Rehace los trozos que muestran [cell] (y vuelve voxels los de
  /// alrededor si hace falta).
  void _touched(int cell) {
    final col = VoxelGrid.columnOf(cell);
    for (final k in VoxelGrid.chunksAround(col, _margin)) {
      final c = _chunks[k];
      if (c == null) {
        _want.add(k);
      } else {
        c.stale = true;
      }
    }
    // Vecinos del mismo borde (la cara entre trozos).
    for (final k in VoxelGrid.chunksAround(col, 1)) {
      _chunks[k]?.stale = true;
    }
    _topCache.clear();
  }

  // ── Coop ───────────────────────────────────────────────────────────

  bool _onGame(int from, Map<String, Object?> d) {
    final k = d['k'];
    if (k is! String) return false;
    final s = coop.session;
    switch (k) {
      case 'voxel':
        final e = TerrainEdits.readMessage(d);
        if (e != null) _set(e.$1, e.$2, broadcast: false);
        return true;
      case 'vxhola':
        if (s == null || !s.isHost) return true;
        s.sendGame({'k': 'vxmundo', 'para': '$from', 'w': edits.toJson()});
        return true;
      case 'vxmundo':
        if (s == null || s.isHost || d['para'] != '${s.localId}') return true;
        final w = (d['w'] as Map?)?.cast<String, Object?>();
        if (w == null) return true;
        edits.loadJson(w);
        for (final c in _chunks.values) {
          c.stale = true;
        }
        for (final ch in edits.chunks) {
          for (final col in VoxelGrid.columnsOf(ch).take(1)) {
            _touched(VoxelGrid.cellKey(col, 0));
          }
        }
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

  // ── Trozos de voxels ───────────────────────────────────────────────

  /// Columnas de margen: un cambio a menos de esto del borde de su trozo
  /// vuelve voxels también al vecino (el terreno hundido nunca queda
  /// pegado a un hoyo: 2 vértices del parche = 8 columnas, más holgura).
  static const _margin = 12;

  /// A menos de [_drawRange] u se arman; entre [_fadeFrom] y [_dropRange]
  /// se hunden de a poco y en [_dropRange] se sueltan (y el terreno deja
  /// de estar hundido: nunca queda un pozo sin sus cubitos).
  static const _drawRange = 90.0, _fadeFrom = 100.0, _dropRange = 120.0;

  final Map<int, _Chunk> _chunks = {};
  final Set<int> _want = {}, _pending = {};
  bool _sampling = false;

  Set<int> _shownChunks() => {
        for (final e in _chunks.entries)
          if (e.value.node != null) e.key,
      };

  void _syncChunks() {
    // Los trozos con cambios cerca (y sus vecinos por margen) se quieren.
    if (_clock - _wantScanAt > 1) {
      _wantScanAt = _clock;
      final me = game.localState.rider.position;
      for (final ch in edits.chunks.toList()) {
        if (_chunks.containsKey(ch) || _pending.contains(ch)) continue;
        if (_chunkCenter(ch).distanceTo(me) > _drawRange) continue;
        _want.add(ch);
        // Los vecinos a los que llega el margen de algún cambio.
        for (final (cell, _) in edits.inChunk(ch)) {
          _want.addAll(
              VoxelGrid.chunksAround(VoxelGrid.columnOf(cell), _margin));
        }
      }
      _want.removeWhere((k) => _chunks.containsKey(k) || _pending.contains(k));
      for (final k in _chunks.keys.toList()) {
        if (_chunkCenter(k).distanceTo(me) > _dropRange) _drop(k);
      }
    }
    // Lo natural de los nuevos, en un isolate (de a 4).
    if (!_sampling && _want.isNotEmpty) {
      final keys = _want.take(4).toList();
      _want.removeAll(keys);
      final config = _config;
      if (config != null) {
        _sampling = true;
        _pending.addAll(keys);
        compute(_sampleChunks, (config: config, keys: keys)).then((list) {
          _sampling = false;
          _pending.removeAll(keys);
          if (!identical(config, _config)) return;
          for (final n in list) {
            _chunks[n.chunk] = _Chunk(n)..stale = true;
          }
        }, onError: (Object _) {
          _sampling = false;
          _pending.removeAll(keys);
        });
      }
    }
    // Rehacer las mallas viejas (de a 2 por cuadro: ~1–3 ms cada una).
    var built = 0;
    var newShown = false;
    for (final c in _chunks.values) {
      if (!c.stale || built >= 2) continue;
      c.stale = false;
      built++;
      final mesh = buildChunkMesh(c.nature, _radius, edits.at);
      final node = Node(
        name: 'trozo-voxel',
        mesh: Mesh(
            MeshGeometry.fromArrays(
              positions: mesh.positions,
              normals: mesh.normals,
              colors: mesh.colors,
              indices: mesh.indices,
              retainCpuData: false,
            ),
            _material),
      )..position = mesh.origin;
      if (c.node != null) {
        root.remove(c.node!);
      } else {
        c.born = _clock;
        newShown = true;
      }
      c.node = node;
      c.origin = mesh.origin;
      root.add(node);
    }
    if (built > 0) _topCache.clear();
    if (newShown) {
      game.terrain?.setSinks(_shownChunks());
      game.grassTiles?.refreshHidden();
    }
  }

  double _wantScanAt = -10;

  void _drop(int k) {
    final c = _chunks.remove(k);
    if (c?.node != null) root.remove(c!.node!);
    game.terrain?.setSinks(_shownChunks());
    game.grassTiles?.refreshHidden();
  }

  /// Entra subiendo 0,15 u en 0,3 s (nada aparece de golpe) y lejos se
  /// hunde antes de esconderse.
  void _fadeChunks(double dt) {
    final cam = game.cameraPosition;
    for (final c in _chunks.values) {
      final n = c.node;
      final o = c.origin;
      if (n == null || o == null) continue;
      final up = o.normalized();
      final born = ((_clock - c.born) / 0.3).clamp(0.0, 1.0);
      final d = o.distanceTo(cam);
      final far = ((d - _fadeFrom) / (_dropRange - _fadeFrom)).clamp(0.0, 1.0);
      n.visible = far < 1;
      final drop = VoxelGrid.layer * (1 - born * born * (3 - 2 * born)) +
          0.4 * far;
      n.position = o - up * drop;
    }
  }

  vm.Vector3 _chunkCenter(int k) {
    final face = VoxelGrid.faceOfChunk(k);
    const w = 2 / VoxelGrid.chunks;
    final d = VoxelGrid.direction(face, -1 + (VoxelGrid.ciOf(k) + 0.5) * w,
        -1 + (VoxelGrid.cjOf(k) + 0.5) * w);
    return d * _radius;
  }

  bool _grassHidden(vm.Vector3 center) {
    if (_chunks.isEmpty) return false;
    final r = center.length;
    if (r < 1) return false;
    for (final c in _chunks.values) {
      final o = c.origin;
      if (o == null) continue;
      // Rápido: lejos de este trozo.
      if (o.distanceToSquared(center) > 4 * 4) continue;
      final col = VoxelGrid.columnAt(center / r);
      return _chunks[VoxelGrid.chunkOfColumn(col)]?.node != null;
    }
    return false;
  }

  // ── Suelo para la física (`FlightWorld.surfaceRadius`) ────────────

  final Map<int, double?> _topCache = {};

  double? _ground(vm.Vector3 d) {
    if (_chunks.isEmpty) return null;
    final r = _radius;
    var near = false;
    for (final c in _chunks.values) {
      final o = c.origin;
      if (o == null) continue;
      // Un trozo mide ~2,4 u: a menos de 2,5 u de su centro (en la
      // dirección) puede estar adentro.
      final s = o.length;
      final dx = d.x * s - o.x, dy = d.y * s - o.y, dz = d.z * s - o.z;
      if (dx * dx + dy * dy + dz * dz < 2.5 * 2.5) {
        near = true;
        break;
      }
    }
    if (!near) return null;
    final col = VoxelGrid.columnAt(d);
    final cached = _topCache[col];
    if (cached != null || _topCache.containsKey(col)) return cached;
    final ch = _chunks[VoxelGrid.chunkOfColumn(col)];
    final n = ch?.nature;
    double? out;
    if (ch?.node != null && n != null) {
      final di = VoxelGrid.iOf(col) - VoxelGrid.ciOf(n.chunk) * VoxelGrid.chunk;
      final dj = VoxelGrid.jOf(col) - VoxelGrid.cjOf(n.chunk) * VoxelGrid.chunk;
      final top = topSolid(n, di, dj, edits.at);
      if (top != null) out = VoxelGrid.layerBottom(r, top + 1);
    }
    if (_topCache.length > 2048) _topCache.clear();
    _topCache[col] = out;
    return out;
  }

  // ── Marca del golpe y fantasma ─────────────────────────────────────

  double _crack = 0, _wobble = 0;

  void _shake(int cell) {
    _markCell = cell;
    _markT = 0;
    _wobble = 1;
  }

  void _stepMark(double dt) {
    final cell = _markCell;
    _markT += dt;
    _wobble *= math.exp(-dt * 14);
    if (cell == null || _markT > 6 || !_damage.containsKey(cell)) {
      _mark.visible = false;
      return;
    }
    // Un cubito un poco más grande y oscuro sobre el que se rompe, que
    // tiembla al pegar y se oscurece con cada golpe (la grieta).
    final k = 1.02 + 0.04 * _crack + 0.05 * _wobble * math.sin(_markT * 60);
    _placeCube(_mark, cell, k);
    _mark.visible = true;
  }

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
    final hit = _aim();
    if (hit == null || hit.before < 0) {
      _ghost.visible = false;
      return;
    }
    final rgb = DigRules.color(m, const LinearColor(0.35, 0.45, 0.2));
    _ghostMat.baseColorFactor = vm.Vector4(rgb.$1, rgb.$2, rgb.$3, 0.35);
    _placeCube(_ghost, hit.before, 1.0);
    _ghost.visible = true;
  }

  vm.Vector3 _cellCenter(int cell) {
    final col = VoxelGrid.columnOf(cell);
    final d = VoxelGrid.columnDirection(col);
    return d *
        (VoxelGrid.layerBottom(_radius, VoxelGrid.layerOf(cell)) +
            VoxelGrid.layer / 2);
  }

  void _placeCube(Node n, int cell, double k) {
    final col = VoxelGrid.columnOf(cell);
    final up = VoxelGrid.columnDirection(col);
    final face = VoxelGrid.faceOfColumn(col);
    final i = VoxelGrid.iOf(col), j = VoxelGrid.jOf(col);
    final a = VoxelGrid.direction(face, VoxelGrid.edge(i + 1),
            VoxelGrid.edge(j) + VoxelGrid.cellSize / 2) -
        VoxelGrid.direction(
            face, VoxelGrid.edge(i), VoxelGrid.edge(j) + VoxelGrid.cellSize / 2);
    final x = (a - up * a.dot(up))..normalize();
    final z = x.cross(up)..normalize();
    final w = VoxelGrid.columnWidth(_radius);
    n.localTransform = vm.Matrix4.compose(
        _cellCenter(cell),
        vm.Quaternion.fromRotation(vm.Matrix3.columns(x, up, z)),
        vm.Vector3(w * k, VoxelGrid.layer * k, w * k));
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

class _Chunk {
  _Chunk(this.nature);
  final ChunkNature nature;
  Node? node;
  vm.Vector3? origin;
  bool stale = false;
  double born = 0;
}

typedef _SampleJob = ({PlanetConfig config, List<int> keys});

// Corre en un isolate: lo natural de cada trozo (~324 muestras).
List<ChunkNature> _sampleChunks(_SampleJob job) {
  final sampler = TerrainSampler(job.config);
  return [for (final k in job.keys) ChunkNature.sample(sampler, k)];
}
