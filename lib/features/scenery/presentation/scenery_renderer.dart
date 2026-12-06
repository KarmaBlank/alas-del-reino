
import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_lod.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../planet/presentation/terrain_look.dart';
import '../../sky/domain/cloud_field.dart';
import '../../sky/presentation/cel_style.dart';
import '../../sky/presentation/cloud_shadow_params.dart';
import '../data/impostor_baker.dart';
import '../data/mesh_arrays.dart';
import '../data/plant_generator.dart';
import '../data/rock_variants.dart';
import '../data/scenery_objects.dart';
import '../data/scenery_placement.dart';
import '../domain/scenery_obstacles.dart';
import '../domain/scenery_presence.dart';
import 'impostor_layer.dart';
import 'instance_layer.dart';

/// Escenografía v2 alrededor de la cámara (`scenery_v2.md`): árboles,
/// matas y piedras instanciados por parches de ~77 u (dos niveles más
/// gruesos que los finos del terreno), repartidos en un isolate por
/// `placeScenery`.
///
/// - Cerca (< [_nearIn]): también el sotobosque y las formas sólidas.
/// - Cada parche carga sus niveles según su distancia ([PatchTier]).
/// - Los árboles lejanos son impostores hasta ~900 u.
///
/// Todo usa la luz del terreno (cel shading, acuarela, sombras de nubes).
class SceneryRenderer {
  SceneryRenderer._(
    this.config,
    this.obstacles,
    this._rocks,
    this._trees,
    this._bushes,
    this._impostors,
    this._measures,
  ) : _level = sceneryPatchLevel(config),
      _lod = TerrainLod(
        radius: config.radius,
        maxLevel: sceneryPatchLevel(config),
        // Parches de este nivel hasta ~960 u (los impostores, a 900).
        splitFactor: 12.6,
      ) {
    root
      ..add(_rocks.root)
      ..add(_trees.root)
      ..add(_bushes.root)
      ..add(_impostors.root);
  }

  /// Qué queda en pie (la tala de la fase 3). Se vuelve a preguntar cuando
  /// cambia su `revision`.
  static SceneryPresence? presence;

  /// [obstacles]: donde se anotan las formas sólidas de lo cercano, para
  /// que el viajero choque con ellas.
  static Future<SceneryRenderer> create(
    PlanetConfig config,
    SceneryObstacles obstacles,
  ) async {
    Future<PreprocessedMaterial> material(double lodStart, double lodEnd) async {
      final m = await loadFmatMaterial('assets/materials/scenery.fmat');
      // Redondeado pero tallado.
      m.parameters
        ..setFloat('facet', 0.3)
        ..setVec2('lod_band', vm.Vector2(lodStart, lodEnd));
      return m;
    }

    final assets = await compute(_buildAssets, config.seed);
    final rocks = InstanceLayer(
      await material(24, 30),
      assets.rocks,
      name: 'rocks',
      shadows: true,
    );
    final trees = InstanceLayer(
      await material(37, 45),
      assets.plants.sublist(0, _treePrototypes),
      name: 'trees',
      shadows: true,
    );
    // Las matas no dan sombra (cuesta en las 4 cascadas y casi no se nota).
    final bushes = InstanceLayer(
      await material(20, 25),
      assets.plants.sublist(_treePrototypes),
      name: 'bushes',
      shadows: false,
      firstPrototype: _treePrototypes,
    );
    final impostors = await ImpostorLayer.create(assets.atlas);
    return SceneryRenderer._(config, obstacles, rocks, trees, bushes,
        impostors, assets.measures);
  }

  final PlanetConfig config;
  final SceneryObstacles obstacles;
  final InstanceLayer _rocks, _trees, _bushes;
  final ImpostorLayer _impostors;
  final PlantMeasures _measures;

  Iterable<InstanceLayer> get _layers => [_rocks, _trees, _bushes];

  Iterable<PreprocessedMaterial> get _materials => [
    for (final l in _layers) l.material,
    _impostors.material,
  ];

  /// Reloj que solo avanza (s): nacimiento de lo que aparece (fundido de
  /// entrada, `scenery_v2.md` §4).
  double _clock = 0;
  final int _level;
  final TerrainLod _lod;
  final Node root = Node(name: 'scenery');

  /// Lo repartido de cada parche (y si trae lo cercano).
  final Map<PatchKey, ({SceneryPatch data, bool near})> _built = {};

  /// Cuándo apareció cada parche que se muestra.
  final Map<PatchKey, double> _born = {};

  /// Cuánto carga cada parche que se muestra.
  final Map<PatchKey, PatchTier> _tiers = {};

  /// Parches con sus formas sólidas cargadas.
  final Set<PatchKey> _solid = {};

  int _presenceRevision = -1;
  bool _building = false;
  double _sinceCheck = 0;

  String get debugStats =>
      'scen=${_built.length}/${_born.length} arb=${_trees.count} '
      'imp=${_impostors.count} mat=${_bushes.count} rocas=${_rocks.count}';

  static const _treePrototypes = 5 * plantVariantsPerKind;

  /// Parches que traen lo cercano (sotobosque y formas sólidas); sus
  /// formas se sueltan pasado [_solidOut].
  static const _nearIn = 150.0;
  static const _solidOut = 200.0;
  static const _farReach = 960.0;

  /// Distancias de [PatchTier] (centro del parche), con histéresis.
  static const _detailIn = 120.0, _detailOut = 150.0;
  static const _midIn = 240.0, _midOut = 270.0;

  /// Hasta dónde se vuelve a preguntar por lo talado.
  static const _presenceReach = 300.0;

  static const _maxCache = 620;
  static const _batch = 6;

  /// Ajustes del cel shading (panel de ajustes).
  void applyCel() {
    for (final m in _materials) {
      CelStyle.applyTo(m);
    }
  }

  void setClouds(CloudField field) {
    for (final m in _materials) {
      setCloudShadowParams(m, field);
    }
  }

  /// Arma lo cercano antes de mostrar el mundo.
  Future<void> load(vm.Vector3 camera) async {
    for (var i = 0; i < 60; i++) {
      final wanted = _wanted(camera);
      final ready = wanted.entries.every(
        (e) => e.value > _nearIn
            ? _built.containsKey(e.key)
            : _built[e.key]?.near ?? false,
      );
      if (ready) break;
      await _refresh(wanted, camera);
    }
  }

  void update({
    required vm.Vector3 camera,
    required double dt,
    vm.Vector3? sunDirection,
    vm.Vector3? fillColor,
    vm.Vector3? rimColor,
    vm.Vector3? bounceColor,
    double? time,
    vm.Vector3? sunColor,
  }) {
    _clock += dt;
    for (final m in _materials) {
      setTerrainLook(
        m,
        camera: camera,
        sunDirection: sunDirection,
        fillColor: fillColor,
        rimColor: rimColor,
        bounceColor: bounceColor,
        time: time,
      );
      m.parameters.setFloat('clock', _clock);
    }
    final p = presence;
    if (p != null && p.revision != _presenceRevision) {
      _presenceRevision = p.revision;
      _applyPresence(camera);
    }
    _sinceCheck += dt;
    if (_building || _sinceCheck < 0.3) return;
    _sinceCheck = 0;
    _refresh(_wanted(camera), camera);
  }

  double _distance(PatchKey k, vm.Vector3 camera) =>
      (k.centerDirection * config.radius).distanceTo(camera);

  /// Parches que tocan y su distancia.
  Map<PatchKey, double> _wanted(vm.Vector3 camera) {
    final ground = camera.normalized() * config.radius;
    final out = <PatchKey, double>{};
    for (final k in _lod.leaves(ground)) {
      if (k.level != _level) continue;
      final d = _distance(k, camera);
      if (d < _farReach) out[k] = d;
    }
    return out;
  }

  Future<void> _refresh(Map<PatchKey, double> wanted, vm.Vector3 camera) async {
    // Lo que falta: primero lo cercano sin su versión cercana.
    final missing = [
      for (final e in wanted.entries)
        if (e.value < _nearIn
            ? !(_built[e.key]?.near ?? false)
            : !_built.containsKey(e.key))
          (key: e.key, near: e.value < _nearIn, d: e.value),
    ]..sort((a, b) => (a.d + (a.near ? 0 : 200)).compareTo(b.d + (b.near ? 0 : 200)));
    if (missing.isNotEmpty) {
      _building = true;
      try {
        final pieces = missing.take(_batch).toList();
        final built = await compute(_place, (
          config: config,
          measures: _measures,
          pieces: [for (final p in pieces) (key: p.key, near: p.near)],
        ));
        for (var i = 0; i < pieces.length; i++) {
          final key = pieces[i].key;
          _built[key] = (data: built[i], near: pieces[i].near);
          // Si ya se mostraba (versión lejana), se reemplaza sin volver a
          // nacer: no hay fundido de entrada otra vez.
          if (_born.containsKey(key)) _put(key, camera);
        }
      } finally {
        _building = false;
        if (missing.length > _batch) _sinceCheck = 1;
      }
    }
    _show(wanted, camera);
  }

  void _show(Map<PatchKey, double> wanted, vm.Vector3 camera) {
    for (final k in _born.keys.where((k) => !wanted.containsKey(k)).toList()) {
      _born.remove(k);
      _tiers.remove(k);
      for (final l in _layers) {
        l.remove(k);
      }
      _impostors.remove(k);
      if (_solid.remove(k)) obstacles.remove(k);
    }
    for (final MapEntry(key: k, value: d) in wanted.entries) {
      if (!_built.containsKey(k)) continue;
      if (!_born.containsKey(k)) {
        _born[k] = _clock;
        _put(k, camera);
        continue;
      }
      final tier = _tiers[k] = _tier(_tiers[k], d);
      for (final l in _layers) {
        l.setTier(k, tier, presence);
      }
      if (d > _solidOut && _solid.remove(k)) obstacles.remove(k);
    }
    _impostors.flush(presence);
    _trim();
  }

  /// Pone (o vuelve a poner) el parche [k] en todas las capas.
  void _put(PatchKey k, vm.Vector3 camera) {
    final b = _built[k]!;
    final born = _born[k]!;
    final d = _distance(k, camera);
    final tier = _tiers[k] = _tier(_tiers[k], d);
    final p = presence;
    final data = b.data;
    _rocks.put(k, data.rocks, data.rockIds, born: born, tier: tier, presence: p);
    _trees.put(k, data.plants, data.plantIds,
        born: born, tier: tier, presence: p);
    _bushes.put(k, data.understory, data.understoryIds,
        born: born, tier: tier, presence: p);
    _impostors.put(k, data.plants, data.plantIds, born: born);
    if (b.near && d <= _solidOut) {
      obstacles.put(k, _solids(data));
      _solid.add(k);
    }
  }

  static PatchTier _tier(PatchTier? current, double d) {
    if (d < _detailIn) return PatchTier.detail;
    if (current == PatchTier.detail && d < _detailOut) return PatchTier.detail;
    if (d < _midIn) return PatchTier.mid;
    if (current != PatchTier.far && d < _midOut) return PatchTier.mid;
    return PatchTier.far;
  }

  /// Las formas sólidas de lo que sigue en pie.
  Float32List _solids(SceneryPatch data) {
    final p = presence;
    if (p == null) return data.obstacles;
    final out = <double>[];
    const st = Obstacle.stride;
    for (var i = 0; i < data.obstacleIds.length; i++) {
      if (p.scaleOf(data.obstacleIds[i]) <= 0) continue;
      out.addAll(data.obstacles.sublist(i * st, (i + 1) * st));
    }
    return Float32List.fromList(out);
  }

  void _applyPresence(vm.Vector3 camera) {
    for (final k in _born.keys) {
      if (_distance(k, camera) > _presenceReach) continue;
      for (final l in _layers) {
        l.refresh(k, presence);
      }
      _impostors.refresh(k);
      if (_solid.contains(k)) obstacles.put(k, _solids(_built[k]!.data));
    }
    _impostors.flush(presence);
  }

  /// Olvida lo repartido que no se muestra, si hay demasiado.
  void _trim() {
    final extra = _built.length - _maxCache;
    if (extra <= 0) return;
    final spare = _built.keys.where((k) => !_born.containsKey(k)).take(extra);
    for (final k in spare.toList()) {
      _built.remove(k);
    }
  }
}

// --- Isolates ---------------------------------------------------------------

typedef _Assets = ({
  List<({MeshData lod0, MeshData lod1})> rocks,
  List<({MeshData lod0, MeshData lod1})> plants,
  ImpostorAtlas atlas,
  PlantMeasures measures,
});

MeshData _meshData(MeshArrays m) => MeshData.build(
  positions: m.positions,
  normals: m.normals,
  colors: m.colors,
  indices: m.indices,
);

/// Las mallas de todas las variantes y el atlas de los impostores.
_Assets _buildAssets(int seed) {
  final plants = buildPlantVariants(seed);
  return (
    rocks: [
      for (final v in buildRockVariants(seed))
        (lod0: _meshData(v.lod0), lod1: _meshData(v.lod1)),
    ],
    plants: [
      for (final p in plants) (lod0: _meshData(p.lod0), lod1: _meshData(p.lod1)),
    ],
    atlas: bakeImpostors([
      for (final p in plants)
        if (p.kind.isTree) p,
    ]),
    measures: [
      for (final p in plants)
        (
          height: p.height,
          trunkRadius: p.trunkRadius,
          crownCenter: p.crownCenter,
          crownRadii: p.crownRadii,
        ),
    ],
  );
}

typedef _Job = ({
  PlanetConfig config,
  PlantMeasures measures,
  List<({PatchKey key, bool near})> pieces,
});

List<SceneryPatch> _place(_Job job) {
  final sampler = TerrainSampler(job.config);
  return [
    for (final p in job.pieces)
      placeScenery(sampler, p.key, near: p.near, measures: job.measures),
  ];
}

