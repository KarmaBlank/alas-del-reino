import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../camp/data/camp_store.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../combat/presentation/bow_photo.dart';
import '../../coop/presentation/coop_controller.dart';
import '../../digging/domain/dig_materials.dart';
import '../../digging/domain/voxel_grid.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../inventory/domain/item_catalog.dart';
import '../../digging/presentation/dig_controller.dart';
import '../../inventory/domain/inventory.dart';
import '../../planet/domain/river_current.dart';
import '../../player/domain/traveler_body.dart';
import '../../sky/domain/cloud_wake.dart';
import '../../world/presentation/world_game.dart';
import '../data/liquid_mesher.dart';
import '../data/planet_liquid_terrain.dart';
import '../domain/bucket_rules.dart';
import '../domain/float_sim.dart';
import '../domain/liquid_items.dart';
import '../domain/liquid_sim.dart';
import 'pour_stream.dart';
import 'wet_patches.dart';

/// Lo que mira el balde: agua (de celdas o natural) o suelo con la celda
/// de aire antes.
typedef _Aim = ({
  int cell,
  bool water,
  bool natural,
  int before,
  vm.Vector3 at,
  bool far,
});

/// El agua líquida por celdas (`water.md` §12): canales desde un lago o
/// un río, laguitos, cascadas, el balde y la corriente que arrastra.
///
/// - [sim] (dominio) mueve el agua a 10 Hz con ≤ 300 celdas y ≤ 0,6 ms
///   por cuadro.
/// - Picar o poner (de cualquiera, por coop también) despierta el agua de
///   al lado ([DigController.cellListeners]).
/// - Los trozos con agua se piden como voxels y se dibujan con
///   `liquid.fmat` a menos de [_drawRange] u.
/// - La física nada en el agua honda (`PlanetFlightWorld.liquidSurface`)
///   y la corriente arrastra al viajero y a los objetos tirados.
/// - Guarda el anfitrión; en coop manda los trozos que cambiaron.
///
/// API (`water.md` §12.9): [levelAt], [pour], [take], [currentAt],
/// [isWet], [cellAt].
class LiquidController {
  LiquidController(this.game, this.coop, this.camp, this.dig,
      {CampStore? store})
      : _store = store ?? CampStore() {
    root.add(_warm);
    game.scene.add(root);
    loadFmatMaterial('assets/materials/liquid.fmat').then((m) {
      _material = m;
      _warm.mesh = Mesh(
          MeshGeometry.fromArrays(
            positions: Float32List.fromList([-1, 0, 0, 1, 0, 0, 0, 0, 0]),
            normals: Float32List.fromList([0, 1, 0, 0, 1, 0, 0, 1, 0]),
            colors: Float32List.fromList(List.filled(12, 0.5)),
            indices: Uint32List.fromList([0, 1, 2]),
            retainCpuData: false,
          ),
          m);
    });
    dig.cellListeners.add(_onCell);
    game.shelters[_shelterKey] = _sheltered;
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
  final DigController dig;
  final CampStore _store;

  final Node root = Node(name: 'agua-celdas');

  /// Los chorros del balde (`water.md` §12.12).
  late final PourStreams _streams = PourStreams(root);

  /// La tierra mojada donde cayó el agua (`water.md` §12.12).
  late final WetPatches _wet = WetPatches(root);
  double _dripAt = 0;

  /// Un triángulo sin área frente a la cámara: compila el material al
  /// cargar (no al primer balde).
  final Node _warm = Node(name: 'agua-celdas-calentar')
    ..shadowCastingMode = ShadowCastingMode.off
    ..layers = RenderLayers.clouds;
  PreprocessedMaterial? _material;

  PlanetLiquidTerrain? _terrain;
  LiquidSim? _sim;

  /// La simulación (null hasta que hay planeta).
  LiquidSim? get sim => _sim;

  int? _seed;
  double _clock = 0, _saveAt = 0, _netAt = 0, _wantAt = -10, _nearAt = 0;
  double _sleepAt = 0, _splashAt = 0;
  bool _dirty = false, _askedWorld = false;
  final Set<int> _netDirty = {}, _meshDirty = {};

  double get _radius => game.flightWorld.sampler.config.radius;

  // ── API (`water.md` §12.9) ─────────────────────────────────────────

  /// La celda del punto [p] del mundo.
  int cellAt(vm.Vector3 p) {
    final r = p.length;
    return VoxelGrid.cellKey(
        VoxelGrid.columnAt(p / r), VoxelGrid.layerAt(_radius, r));
  }

  /// Nivel de la celda 0..64 (64 en el mar, un río o un lago).
  int levelAt(int cell) => _sim?.levelAt(cell) ?? 0;

  /// Echa [amount] en la celda de aire [cell]; devuelve lo que cupo.
  int pour(int cell, int amount) {
    final s = _sim;
    if (s == null) return 0;
    final n = s.pour(cell, amount);
    if (n > 0) _dirty = true;
    return n;
  }

  /// Saca hasta [amount] de [cell] y sus vecinas; devuelve lo que sacó.
  int take(int cell, int amount) {
    final s = _sim;
    if (s == null) return 0;
    final n = s.take(cell, amount);
    if (n > 0) _dirty = true;
    return n;
  }

  /// Velocidad del agua de celdas en [p] (u/s, mundo); cero fuera.
  vm.Vector3 currentAt(vm.Vector3 p) {
    final s = _sim;
    if (s == null || s.length == 0) return vm.Vector3.zero();
    final c = cellAt(p);
    var v = s.currentOf(c, _radius);
    if (v.length2 == 0) {
      final b = LiquidSim.below(c);
      if (b != null) v = s.currentOf(b, _radius);
    }
    return v;
  }

  /// Si hay agua (de celdas o natural) en [p].
  bool isWet(vm.Vector3 p) {
    if (levelAt(cellAt(p)) > 0) return true;
    final d = p.normalized();
    final w = game.flightWorld;
    return w.isWater(d) && p.length < w.surfaceRadius(d);
  }

  // ── El balde para los demás (`water.md` §12.4) ─────────────────────

  /// Lo que dice el aviso con el balde en la mano según lo que miras
  /// (null: no lleva balde). Lo muestra la granja en su aviso, que sabe
  /// si miras huerta (`granja.md` §4.4).
  String? bucketHint() {
    final id = camp.inHand?.id;
    if (id != LiquidItems.balde && id != LiquidItems.baldeAgua) return null;
    final full = id == LiquidItems.baldeAgua;
    return BucketRules.hint(full: full, aim: _aimKind(_aim(), full: full));
  }

  /// El balde lleno se volcó en la huerta (lo llama la granja): se
  /// inclina al echar (`combate.md` §18.28) y queda vacío en la mano.
  void emptied() {
    camp.pourHeld();
    final hit = _aim();
    if (hit != null) _pourStream(hit.at, () {});
    _swapHand(LiquidItems.balde);
  }

  BucketAim _aimKind(_Aim? hit, {bool full = false}) {
    if (hit == null) return BucketAim.none;
    if (hit.water) {
      // Lleno, al mar o al lago se tira desde la orilla.
      if (full && hit.natural) return BucketAim.naturalWater;
      if (hit.far) return BucketAim.farWater;
      if (hit.natural) return BucketAim.naturalWater;
      final s = _sim;
      final n = s == null ? 0 : s.reachable(hit.cell, LiquidItems.minTake);
      return n < LiquidItems.minTake ? BucketAim.fewWater : BucketAim.cellWater;
    }
    if (hit.far || hit.before < 0) return BucketAim.none;
    return BucketAim.ground;
  }

  // ── Cuadro ─────────────────────────────────────────────────────────

  void _frame(double dt) {
    _clock += dt;
    final seed = game.planetSeed;
    if (seed == null) return;
    if (seed != _seed) _loadPlanet(seed);
    final s = _sim, t = _terrain;
    if (s == null || t == null) return;
    _hookWorld();
    _askWorld();
    t.beginFrame();
    s.update(dt);
    final changed = s.takeChanged();
    if (changed.isNotEmpty) {
      _dirty = true;
      _meshDirty.addAll(changed);
      _netDirty.addAll(changed);
    }
    final me = game.localState.rider.position;
    if (_clock - _nearAt > 1) {
      _nearAt = _clock;
      _nearChunks.clear();
    }
    if (_clock - _sleepAt > 2) {
      _sleepAt = _clock;
      s.wakeSleeping();
    }
    if (_clock - _wantAt > 1 && s.length > 0) {
      _wantAt = _clock;
      dig.wantChunks([
        for (final k in s.chunks)
          if (_chunkCenter(k).distanceTo(me) < 90) k,
      ]);
    }
    _syncMeshes();
    _stepStreams(dt);
    _drag(dt);
    _floatDrops(dt);
    _splashes();
    _placeWarm();
    _material?.parameters.setFloat('time', _clock % 1000);
    // Los anillos de lo que toca el agua (`water.md` §11) también aquí.
    final m = _material;
    if (m != null) game.rippleUniforms.applyTo(m);
    _sendChunks();
    if (_dirty && _clock - _saveAt > 10) {
      _saveAt = _clock;
      _save();
    }
  }

  void _loadPlanet(int seed) {
    if (_seed != null && _dirty) _save();
    _seed = seed;
    for (final n in _nodes.values) {
      root.remove(n.node);
    }
    _nodes.clear();
    _meshDirty.clear();
    _netDirty.clear();
    final terrain =
        PlanetLiquidTerrain(game.flightWorld.sampler, dig.edits.at);
    final sim = LiquidSim(terrain)..isNear = _isNear;
    _terrain = terrain;
    _sim = sim;
    // Los ríos de la semilla corren (`water.md` §12.13): lo que flota
    // sigue su cauce. Si otra sesión puso su corriente, manda la suya.
    if (naturalCurrent == null || _riverCurrent != null) {
      final river = RiverCurrent(game.flightWorld.sampler);
      _riverCurrent = river;
      naturalCurrent = river.at;
    }
    final d = _store.readJson(['mundos', '$seed', 'agua.json']);
    final s = coop.session;
    if (d != null && (s == null || s.isHost)) sim.loadJson(d);
    _askedWorld = false;
    _worldOf = null;
    _dirty = false;
  }

  void _save() {
    final seed = _seed, sim = _sim;
    if (seed == null || sim == null) return;
    final s = coop.session;
    if (s != null && !s.isHost) return; // guarda quien manda
    _dirty = false;
    _store.writeJson(['mundos', '$seed', 'agua.json'], sim.toJson());
  }

  void dispose() {
    _streams.dispose();
    _wet.dispose();
    if (_dirty) _save();
    camp.frameHooks.remove(_frame);
    dig.cellListeners.remove(_onCell);
    game.shelters.remove(_shelterKey);
    final w = game.flightWorld;
    if (identical(w.liquidSurface, _surfaceFn)) w.liquidSurface = null;
    game.scene.remove(root);
  }

  void _onCell(int cell) => _sim?.wake(cell);

  // ── Cuevas: bajo tierra no llueve (`clima.md` §10.10) ──────────────

  static const _shelterKey = 'cuevas';

  /// Capas que se miran hacia arriba (6 u).
  static const _shelterLayers = 40;

  /// Si [p] tiene cubitos sólidos encima (terreno sin picar o puestos).
  bool _sheltered(vm.Vector3 p) {
    final t = _terrain;
    if (t == null) return false;
    final r = p.length;
    final col = VoxelGrid.columnAt(p / r);
    final l = VoxelGrid.layerAt(t.radius, r);
    for (var k = 1; k <= _shelterLayers; k++) {
      if (t.solid(VoxelGrid.cellKey(col, l + k))) return true;
    }
    return false;
  }

  // ── Cerca de algún jugador (lo lejano duerme) ──────────────────────

  final Map<int, bool> _nearChunks = {};

  bool _isNear(int cell) {
    final k = LiquidSim.chunkOf(cell);
    return _nearChunks[k] ??= () {
      final c = _chunkCenter(k);
      if (c.distanceTo(game.localState.rider.position) < 250) return true;
      // En coop, el anfitrión también simula cerca de los demás.
      for (final m in game.cloudMovers?.call() ?? const <CloudMover>[]) {
        if (c.distanceTo(m.position) < 250) return true;
      }
      return false;
    }();
  }

  vm.Vector3 _chunkCenter(int k) {
    final face = VoxelGrid.faceOfChunk(k);
    const w = 2 / VoxelGrid.chunks;
    final d = VoxelGrid.direction(face, -1 + (VoxelGrid.ciOf(k) + 0.5) * w,
        -1 + (VoxelGrid.cjOf(k) + 0.5) * w);
    return d * _radius;
  }

  // ── Física: nadar en el agua honda (`water.md` §12.5) ─────────────

  Object? _worldOf;
  late final double? Function(vm.Vector3) _surfaceFn = _surface;
  final Map<int, double?> _surfaceCache = {};
  int _surfaceTick = -1;

  void _hookWorld() {
    final w = game.flightWorld;
    if (!identical(w, _worldOf)) {
      _worldOf = w;
      w.liquidSurface = _surfaceFn;
    }
  }

  /// Hondura mínima para nadar (u).
  static const _swimDepth = 0.25;

  double? _surface(vm.Vector3 d) {
    final s = _sim, t = _terrain;
    if (s == null || t == null || s.length == 0) return null;
    // Rápido: ¿hay algún trozo con agua cerca de esta dirección?
    final r = _radius;
    var near = false;
    for (final k in s.chunks) {
      final c = _chunkCenter(k);
      final dx = d.x * r - c.x, dy = d.y * r - c.y, dz = d.z * r - c.z;
      if (dx * dx + dy * dy + dz * dz < 2.5 * 2.5) {
        near = true;
        break;
      }
    }
    if (!near) return null;
    if (s.ticks != _surfaceTick) {
      _surfaceTick = s.ticks;
      _surfaceCache.clear();
    }
    final col = VoxelGrid.columnAt(d);
    if (_surfaceCache.containsKey(col)) return _surfaceCache[col];
    if (_surfaceCache.length > 512) _surfaceCache.clear();
    return _surfaceCache[col] = _columnSurface(s, t, col);
  }

  /// La superficie del agua apoyada en el suelo de la columna, si es
  /// honda para nadar.
  double? _columnSurface(LiquidSim s, PlanetLiquidTerrain t, int col) {
    final top = t.naturalTop(col);
    // La celda con agua más alta (de lo puesto hacia abajo).
    for (var l = top + 64; l >= top - VoxelGrid.maxDepth - 2; l--) {
      final cell = VoxelGrid.cellKey(col, l);
      final lv = s.storedAt(cell);
      if (lv == 0) continue;
      // Baja por el agua hasta el fondo.
      var b = l;
      while (s.storedAt(VoxelGrid.cellKey(col, b - 1)) > 0) {
        b--;
      }
      if (!t.solid(VoxelGrid.cellKey(col, b - 1))) return null; // cae
      final depth = (l - b) * VoxelGrid.layer +
          lv / LiquidSim.full * VoxelGrid.layer;
      if (depth < _swimDepth) return null;
      return VoxelGrid.layerBottom(_radius, l) +
          lv / LiquidSim.full * VoxelGrid.layer;
    }
    return null;
  }

  // ── La corriente arrastra (`water.md` §12.3) ──────────────────────

  void _drag(double dt) {
    final s = _sim;
    if (s == null || s.length == 0 || dt <= 0) return;
    final rider = game.localState.rider;
    if (rider.inWater) {
      final d = rider.position.normalized();
      if (game.flightWorld.liquidSurface?.call(d) != null) {
        final v = currentAt(rider.position);
        if (v.length2 > 0) game.carry(v * (dt * 0.8));
      }
    }
  }

  // ── Lo que flota (`water.md` §12.11) ──────────────────────────────

  /// La corriente del agua natural (ríos) en un punto, si alguien la
  /// pone (el planeta o el clima); sin ella el mar, los lagos y los ríos
  /// están quietos y lo que flota solo se mece.
  vm.Vector3 Function(vm.Vector3 position)? naturalCurrent;
  RiverCurrent? _riverCurrent;

  /// Los sueltos que están en el agua (por id), a paso fijo.
  final Map<int, FloatBody> _floats = {};
  late final FloatWater _floatWater = _LiquidFloatWater(this);

  /// El agua para lo que flota (celdas y luego la natural), para que otras
  /// sesiones (hojas, troncos, flechas) usen `FloatRules.step` igual.
  FloatWater get floatWater => _floatWater;
  double _floatAcc = 0, _floatSentAt = 0;

  /// Lo que pasó desde el último paso de lo que flota (para dibujarlo
  /// suave entre pasos).
  double get _floatLerp => _floatAcc;

  /// Dónde se dibuja el suelto [id] si está en el agua (flotando y
  /// meciéndose, o hundido); null si no está en el agua. Lo pregunta la
  /// vista de los sueltos en cada cuadro.
  vm.Vector3? dropAfloat(int id) {
    final b = _floats[id];
    if (b == null) return null;
    final at = b.position + b.velocity * _floatLerp;
    if (b.floats) {
      at.addScaled(at.normalized(), FloatRules.bob(id, _clock));
    }
    return at;
  }

  /// Cuántos sueltos hay en el agua (pruebas y `--medir`).
  int get floating => _floats.length;

  void _floatDrops(double dt) {
    camp.campView?.dropAfloat ??= dropAfloat;
    _floatAcc += dt;
    const step = 1 / FloatRules.hz;
    if (_floatAcc < step) return;
    _floatAcc = (_floatAcc - step).clamp(0.0, step);
    final drops = camp.drops;
    _floats.removeWhere((id, _) => !drops.containsKey(id));
    final me = game.localState.rider.position;
    final view = camp.campView;
    for (final d in drops.values) {
      final b = _floats[d.id];
      if (b != null) {
        if (FloatRules.step(b, _floatWater)) {
          d.position.setFrom(b.position);
        } else {
          _floats.remove(d.id);
        }
        continue;
      }
      if (d.position.distanceToSquared(me) > 60 * 60) continue;
      // Cayó al agua: lo que se ve tocó la superficie.
      final at = view?.dropShownAt(d.id) ?? d.position;
      final dir = at.normalized();
      final top = _floatWater.surface(dir);
      if (top == null || at.length > top + 0.06) continue;
      final nb = FloatBody(d.id, dir * (top - FloatRules.draft),
          floats: FloatRules.floats(d.item));
      _floats[d.id] = nb;
      d.position.setFrom(nb.position);
      game.waterRipples.touch(nb.position, 0.25);
    }
    _sendFloats();
  }

  /// El anfitrión manda cada 1 s dónde va lo que se mueve en el agua
  /// (`{"k":"flota","d":[id, x, y, z, …]}`): todos simulan igual, esto
  /// corrige lo que se aparte.
  void _sendFloats() {
    final s = coop.session;
    if (s == null || !s.isHost || _clock - _floatSentAt < 1) return;
    _floatSentAt = _clock;
    final out = <num>[];
    for (final b in _floats.values) {
      if (b.velocity.length2 < 1e-6) continue;
      out.addAll([b.id, b.position.x, b.position.y, b.position.z]);
    }
    if (out.isNotEmpty) s.sendGame({'k': 'flota', 'd': out});
  }

  void _readFloats(Object? d) {
    if (d is! List) return;
    for (var k = 0; k + 3 < d.length; k += 4) {
      final id = d[k], x = d[k + 1], y = d[k + 2], z = d[k + 3];
      if (id is! num || x is! num || y is! num || z is! num) continue;
      final b = _floats[id.toInt()];
      final at = vm.Vector3(x.toDouble(), y.toDouble(), z.toDouble());
      if (b != null) b.position.setFrom(at);
      camp.drops[id.toInt()]?.position.setFrom(at);
    }
  }

  /// La superficie del agua de celdas de la columna (cualquier hondura).
  double? _cellTop(int col) {
    final s = _sim, t = _terrain;
    if (s == null || t == null || s.length == 0) return null;
    final top = t.naturalTop(col);
    for (var l = top + 64; l >= top - VoxelGrid.maxDepth - 2; l--) {
      final lv = s.storedAt(VoxelGrid.cellKey(col, l));
      if (lv == 0) continue;
      return VoxelGrid.layerBottom(_radius, l) +
          lv / LiquidSim.full * VoxelGrid.layer;
    }
    return null;
  }

  /// El fondo del agua de celdas de la columna: lo sólido bajo el agua.
  double _cellFloor(int col) {
    final s = _sim!, t = _terrain!;
    final top = t.naturalTop(col);
    for (var l = top + 64; l >= top - VoxelGrid.maxDepth - 2; l--) {
      if (s.storedAt(VoxelGrid.cellKey(col, l)) == 0) continue;
      var b = l;
      while (b > l - 64 && !t.solid(VoxelGrid.cellKey(col, b - 1))) {
        b--;
      }
      return VoxelGrid.layerBottom(_radius, b);
    }
    return game.flightWorld.floorRadius(VoxelGrid.columnDirection(col));
  }

  // ── Cascadas que salpican ─────────────────────────────────────────

  void _splashes() {
    if (_clock - _splashAt < 0.4) return;
    _splashAt = _clock;
    final cam = game.cameraPosition;
    for (final n in _nodes.values) {
      for (final f in n.feet) {
        if (f.distanceTo(cam) > 40) continue;
        game.waterRipples.touch(f, 0.35, splash: true);
      }
    }
  }

  void _placeWarm() {
    final m = game.cameraNode.globalTransform;
    final look = vm.Vector3(m[8], m[9], m[10]);
    if (look.length2 < 1e-12) return;
    look.normalize();
    _warm.position = game.cameraPosition + look * 3;
  }

  // ── Mallas (`water.md` §12.6) ─────────────────────────────────────

  static const _drawRange = 120.0;

  final Map<int, _LiquidNode> _nodes = {};

  void _syncMeshes() {
    final s = _sim, mat = _material;
    if (s == null || mat == null) return;
    final cam = game.cameraPosition;
    // Los trozos con agua que entran a la vista también se arman.
    if (_clock - _wantAt < 1e-9) {
      for (final k in s.chunks) {
        if (!_nodes.containsKey(k)) _meshDirty.add(k);
      }
    }
    var built = 0;
    for (final k in _meshDirty.toList()) {
      if (built >= 2) break;
      final old = _nodes[k];
      if (old != null && _clock - old.at < 0.25) continue;
      if (_chunkCenter(k).distanceTo(cam) > _drawRange) {
        _meshDirty.remove(k);
        if (old != null) {
          root.remove(old.node);
          _nodes.remove(k);
        }
        continue;
      }
      _meshDirty.remove(k);
      built++;
      final mesh = buildLiquidMesh(k, s, _radius);
      if (old != null) root.remove(old.node);
      if (mesh.isEmpty) {
        _nodes.remove(k);
        continue;
      }
      final node = Node(
        name: 'agua-trozo',
        mesh: Mesh(
            MeshGeometry.fromArrays(
              positions: mesh.positions,
              normals: mesh.normals,
              colors: mesh.colors,
              indices: mesh.indices,
              retainCpuData: false,
            ),
            mat),
      )
        ..shadowCastingMode = ShadowCastingMode.off
        ..position = mesh.origin;
      root.add(node);
      _nodes[k] = _LiquidNode(node, _clock, mesh.feet);
    }
    // Lejos se sueltan.
    if (built == 0 && _nodes.isNotEmpty && (_clock * 2).floor().isEven) {
      for (final k in _nodes.keys.toList()) {
        if (_chunkCenter(k).distanceTo(cam) > _drawRange + 10) {
          root.remove(_nodes.remove(k)!.node);
        }
      }
    }
  }

  // ── El balde (`water.md` §12.4) ───────────────────────────────────

  bool _use(ItemStack? hand) {
    final id = hand?.id;
    if (id != LiquidItems.balde && id != LiquidItems.baldeAgua) return false;
    final s = _sim;
    if (s == null) return true;
    final hit = _aim();
    if (id == LiquidItems.balde) {
      // Vacío: solo hace algo mirando agua a tu alcance; si no, nada (ni
      // mensaje: el aviso de abajo ya lo dice, `water.md` §12.4).
      if (hit == null || !hit.water || hit.far) return true;
      if (!hit.natural) {
        final n = s.reachable(hit.cell, LiquidItems.minTake);
        if (n < LiquidItems.minTake) return true;
        final got = take(hit.cell, LiquidItems.bucket);
        coop.session?.sendGame(LiquidSim.bucketMessage(hit.cell, -got));
      }
      game.waterRipples.touch(hit.at, 0.4);
      _swapHand(LiquidItems.baldeAgua);
      return true;
    }
    _spill(s, hit);
    // Se inclina al echarla (`combate.md` §18.28).
    camp.pourHeld();
    _swapHand(LiquidItems.balde);
    return true;
  }

  /// Vacía el balde lleno: nunca falla (`water.md` §12.4). En el agua
  /// natural que miras (aunque esté lejos: se tira desde la orilla) vuelve
  /// al agua; en el suelo o el agua de celdas a tu alcance cae ahí; si no,
  /// a tus pies. Lo que no cabe se derrama y se pierde.
  void _spill(LiquidSim s, _Aim? hit) {
    if (hit != null && hit.natural) {
      final at = hit.at;
      _pourStream(
          at, () => game.waterRipples.touch(at, 0.5, splash: true));
      return;
    }
    int cell;
    vm.Vector3 at;
    if (hit != null && !hit.far) {
      cell = hit.water || hit.before < 0 ? hit.cell : hit.before;
      at = hit.at;
    } else {
      at = game.localState.rider.position.clone();
      cell = cellAt(at);
      final d = at.normalized();
      final w = game.flightWorld;
      if (s.isSource(cell) ||
          (levelAt(cell) == 0 &&
              w.isWater(d) &&
              at.length < w.surfaceRadius(d))) {
        // Parado en el agua natural: vuelve a ella.
        _pourStream(
            at, () => game.waterRipples.touch(at, 0.5, splash: true));
        return;
      }
    }
    // Moja recién cuando el chorro llega (`water.md` §12.12): el charco
    // nace donde cae el agua.
    _pourStream(at, () {
      if (!identical(_sim, s)) return;
      final n = pour(cell, LiquidItems.bucket);
      if (n > 0) coop.session?.sendGame(LiquidSim.bucketMessage(cell, n));
      game.waterRipples.touch(at, 0.6, splash: true);
      _wet.add(at, _clock);
    });
  }

  /// El chorro de la boca del balde a [at]; [land] moja al llegar. Sin
  /// boca a la vista (montado, nadando) moja enseguida.
  void _pourStream(vm.Vector3 at, void Function() land) {
    final m = camp.bucketMouth();
    if (m == null || m.at.distanceTo(at) > 12) {
      land();
      return;
    }
    _streams.start(m.at, m.r, at, at.normalized(), onLand: land);
  }

  void _stepStreams(double dt) {
    _photoPour();
    if (_wet.count > 0) {
      _wet.step(_clock,
          surface: dig.surfaceAt,
          wet: (p) {
            final d = p.normalized();
            final g = dig.surfaceAt(d);
            return levelAt(cellAt(d * (g + 0.05))) > 0 ||
                levelAt(cellAt(d * (g + 0.2))) > 0;
          });
    }
    final mat = _material;
    if (mat == null || _streams.count == 0) return;
    _streams.step(dt, mat,
        mouth: () => camp.bucketMouth()?.at,
        hold: BowPhoto.pourTilt != null,
        splash: (at) {
          if (_clock - _dripAt < 0.08) return;
          _dripAt = _clock;
          game.waterRipples.touch(at, 0.35, splash: true);
          camp.campView?.particles.chips(at, at.normalized(), at.normalized(),
              color: vm.Vector3(0.75, 0.88, 1.0),
              count: 4,
              speed: 0.5,
              size: 0.9);
        });
  }

  /// `--foto-balde` (`water.md` §12.12): en los pasos «…echa» se echa de
  /// verdad (el chorro queda a media caída para la foto); en «canal…» y
  /// «rio…», la escena del canal y la del río (§12.13).
  String? _photoStep;
  late final _PhotoScene _scene = _PhotoScene(this);
  void _photoPour() {
    if (!BowPhoto.bucket) return;
    _scene.frame();
    final n = BowPhoto.step;
    if (n == _photoStep || BowPhoto.stepAge < 0.3) return;
    _photoStep = n;
    if (n == null) return;
    _scene.enter(n);
    if (!n.contains('echa')) return;
    if (camp.inHand?.id != LiquidItems.baldeAgua) return;
    final s = _sim;
    if (s != null) _spill(s, _aim());
  }

  void _swapHand(String id) {
    final i = camp.selected.value;
    camp.inventory.slots[i] = ItemStack(id, 1);
    camp.inventory.revision++;
    camp.spend({id: 0}); // avisa que cambió la mochila
  }

  /// El rayo del balde: desde la cámara hacia donde mira. Pasado tu
  /// alcance sigue hasta [BucketRules.sightRange] solo para decir
  /// «Acércate al agua» (`far`).
  _Aim? _aim() {
    final m = game.cameraNode.globalTransform;
    final look = vm.Vector3(m[8], m[9], m[10]);
    if (look.length2 < 1e-12) return null;
    look.normalize();
    final eye = game.cameraPosition;
    final me = game.localState.rider.position;
    final toMe = eye.distanceTo(me);
    final reach = toMe + TravelerBody.reach + 0.6;
    final sight = toMe + BucketRules.sightRange;
    final w = game.flightWorld;
    final p = vm.Vector3.zero();
    var before = -1;
    for (var t = 0.0; t <= sight; t += t < reach ? 0.04 : 0.12) {
      p
        ..setFrom(eye)
        ..addScaled(look, t);
      final far = t > reach;
      final r = p.length;
      final d = p / r;
      final cell = cellAt(p);
      final lv = _sim?.storedAt(cell) ?? 0;
      if (lv > 0) {
        final bottom =
            VoxelGrid.layerBottom(_radius, VoxelGrid.layerOf(cell));
        if (r <= bottom + lv / LiquidSim.full * VoxelGrid.layer + 0.02) {
          return (
            cell: cell,
            water: true,
            natural: false,
            before: before,
            at: p.clone(),
            far: far,
          );
        }
      }
      if (dig.materialAt(cell) != DigMaterial.air) {
        return (
          cell: cell,
          water: false,
          natural: false,
          before: before,
          at: p.clone(),
          far: far,
        );
      }
      if ((_sim?.isSource(cell) ?? false) ||
          (w.isWater(d) && r < w.surfaceRadius(d))) {
        return (
          cell: cell,
          water: true,
          natural: true,
          before: before,
          at: p.clone(),
          far: far,
        );
      }
      before = cell;
    }
    return null;
  }

  // ── Coop (`water.md` §12.7) ───────────────────────────────────────

  void _sendChunks() {
    final s = coop.session, sim = _sim;
    if (s == null || sim == null || !s.isHost) {
      _netDirty.clear();
      return;
    }
    if (_clock - _netAt < 0.5 || _netDirty.isEmpty) return;
    _netAt = _clock;
    for (final k in _netDirty.take(8).toList()) {
      _netDirty.remove(k);
      s.sendGame(sim.chunkMessage(k));
    }
  }

  bool _onGame(int from, Map<String, Object?> d) {
    final k = d['k'];
    if (k is! String) return false;
    final s = coop.session, sim = _sim;
    switch (k) {
      case 'balde':
        final c = d['c'], n = d['n'];
        if (sim == null || c is! num || n is! num) return true;
        if (n > 0) {
          sim.pour(c.toInt(), n.toInt());
        } else {
          sim.take(c.toInt(), -n.toInt());
        }
        _dirty = true;
        return true;
      case 'flota':
        if (s != null && !s.isHost) _readFloats(d['d']);
        return true;
      case 'aguatrozo':
        if (s == null || s.isHost || sim == null) return true;
        final t = d['t'], w = d['w'];
        if (t is num && w is List) sim.applyChunk(t.toInt(), w);
        return true;
      case 'aguahola':
        if (s == null || !s.isHost || sim == null) return true;
        s.sendGame({'k': 'aguamundo', 'para': '$from', 'w': sim.toJson()});
        return true;
      case 'aguamundo':
        if (s == null || s.isHost || sim == null) return true;
        if (d['para'] != '${s.localId}') return true;
        final w = (d['w'] as Map?)?.cast<String, Object?>();
        if (w != null) sim.loadJson(w);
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
    s.sendGame({'k': 'aguahola'});
  }
}

/// El agua para lo que flota: celdas primero y luego el agua natural.
class _LiquidFloatWater implements FloatWater {
  _LiquidFloatWater(this.c);
  final LiquidController c;

  @override
  double? surface(vm.Vector3 d) {
    final top = c._cellTop(VoxelGrid.columnAt(d));
    if (top != null) return top;
    final w = c.game.flightWorld;
    return w.isWater(d) ? w.surfaceRadius(d) : null;
  }

  @override
  double floor(vm.Vector3 d) {
    final col = VoxelGrid.columnAt(d);
    if (c._cellTop(col) != null) return c._cellFloor(col);
    return c.game.flightWorld.floorRadius(d);
  }

  @override
  vm.Vector3 current(vm.Vector3 p) {
    final v = c.currentAt(p);
    if (v.length2 > 0) return v;
    return c.naturalCurrent?.call(p) ?? vm.Vector3.zero();
  }
}

class _LiquidNode {
  _LiquidNode(this.node, this.at, this.feet);
  final Node node;
  final double at;
  final List<vm.Vector3> feet;
}

/// Las escenas de `--foto-balde` que arman el agua (`water.md` §12.12,
/// §12.13): un canal cavado delante con un manantial en la punta y un río
/// de la semilla visto desde la orilla, con cosas que flotan y se van con
/// la corriente. Solo para las fotos (con `--prueba`).
class _PhotoScene {
  _PhotoScene(this.c);
  final LiquidController c;

  vm.Vector3? _hold, _look;
  int? _spring;
  vm.Vector3? _springAt, _river, _riverFlow;
  double _springClock = 0;

  void frame() {
    final game = c.game;
    final rider = game.localState.rider;
    final hold = _hold;
    if (hold != null) {
      rider.position.setFrom(hold);
      rider.speed = 0;
      rider.climb = 0;
      rider.drift.setZero();
    }
    final look = _look;
    if (look != null) {
      // Girar hacia [look] (como `LakePhoto`); lo de arriba abajo lo pone
      // `BowPhoto.pitch`.
      final eye = game.cameraPosition;
      final up = eye.normalized();
      final f = look - eye;
      final flat = f - up * f.dot(up);
      if (flat.length2 > 1e-8) {
        flat.normalize();
        final h = game.cameraHeading;
        final yaw = math.atan2(h.cross(flat).dot(up), h.dot(flat));
        game.look(yaw * 0.3 / FollowCamera.sensitivity, 0);
      }
    }
    // El manantial del canal: llena la zanja desde la punta.
    final spring = _spring;
    if (spring != null && c._clock - _springClock > 0.3) {
      _springClock = c._clock;
      c.pour(spring, LiquidItems.bucket);
    }
  }

  void enter(String step) {
    final game = c.game;
    switch (step) {
      case 'canal_cava':
        _canal(game);
      case 'canal':
        final at = _springAt;
        if (at != null) {
          final up = at.normalized();
          c.camp.dropAt(Items.palo, 1, at + up * 0.3);
          c.camp.dropAt(Items.madera, 1, at + up * 0.5);
        }
      case 'rio_llega':
        _spring = null;
        _goToRiver(game);
      case 'rio':
        final r = _river, v = _riverFlow;
        if (r != null && v != null) {
          final up = r.normalized();
          for (var k = 0; k < 3; k++) {
            c.camp.dropAt(k.isEven ? Items.palo : Items.madera, 1,
                r - v.normalized() * (2.5 + 1.2 * k) + up * 0.6);
          }
        }
    }
  }

  /// Una zanja de 6 u delante (picada como con el pico) con un pozo en la
  /// punta, donde mana el agua.
  void _canal(WorldGame game) {
    final p = game.localState.rider.position.clone();
    final up = p.normalized();
    final f = game.cameraHeading.clone();
    f.sub(up * f.dot(up));
    if (f.length2 < 1e-8) return;
    f.normalize();
    vm.Vector3? head;
    for (var i = 0; i <= 20; i++) {
      final q = p + f * (1.4 + 0.3 * i);
      final d = q.normalized();
      final ground = c.dig.surfaceAt(d);
      final at = d * (ground - 0.08);
      c.dig.carveAt(at, radius: i == 0 ? 0.4 : 0.28);
      if (i == 0) head = d * (ground - 0.15);
    }
    if (head == null) return;
    _springAt = head;
    _spring = c.cellAt(head);
    _look = p + f * 4;
  }

  /// Busca el río más cerca del inicio y se para en su orilla, mirando
  /// el agua.
  void _goToRiver(WorldGame game) {
    final river = c._riverCurrent;
    if (river == null) return;
    final sampler = game.flightWorld.sampler;
    final r = sampler.config.radius;
    final start = game.localState.rider.position.normalized();
    final helper = start.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0);
    final e1 = start.cross(helper)..normalize();
    final e2 = start.cross(e1)..normalize();
    for (var dist = 20.0; dist < 1500; dist += 15) {
      final n = (dist / 6).ceil().clamp(8, 400);
      for (var k = 0; k < n; k++) {
        final a = 2 * math.pi * k / n;
        final d = (start * r + (e1 * math.cos(a) + e2 * math.sin(a)) * dist)
          ..normalize();
        if (sampler.groundHeight(d.x, d.y, d.z) > -1.2) continue;
        final v = river.at(d * r);
        if (v.length2 < 0.25) continue;
        // La orilla: de lado hasta que hay tierra seca.
        final side = d.cross(v)..normalize();
        vm.Vector3? bank;
        for (var s = 0.5; s < 12; s += 0.5) {
          final b = (d * r + side * s)..normalize();
          if (sampler.groundHeight(b.x, b.y, b.z) > 0.25) {
            bank = (d * r + side * (s + 1.0))..normalize();
            break;
          }
        }
        if (bank == null) continue;
        final w = game.flightWorld;
        final ground = math.max(w.floorRadius(bank), w.surfaceRadius(bank));
        _hold = bank * ground;
        final center = d * w.surfaceRadius(d);
        _river = center;
        _riverFlow = v;
        _look = center + v.normalized() * 3;
        final rider = game.localState.rider;
        rider.mode = MotionMode.grounded;
        final f = center - _hold!;
        rider.forward = (f - bank * f.dot(bank))..normalize();
        return;
      }
    }
  }
}
