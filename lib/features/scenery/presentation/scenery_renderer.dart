import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_lod.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../planet/presentation/terrain_look.dart';
import '../../sky/domain/cloud_field.dart';
import '../../sky/presentation/cloud_shadow_params.dart';
import '../data/scenery_builder.dart';
import '../domain/scenery_obstacles.dart';
import 'rock_layer.dart';
import '../../sky/presentation/cel_style.dart';

/// Rocas y árboles alrededor de la cámara (`scenery.md`), por parches de
/// ~77 u (dos niveles más gruesos que los finos del terreno), armados en
/// un isolate en dos versiones: **cerca** (< [_nearReach], con sombras) y
/// **lejos** (< [_farReach], pocos triángulos, sin sombras).
///
/// Usa el material del terreno (misma luz, sombras de nubes y colores):
/// todo se ve del mismo mundo.
class SceneryRenderer {
  SceneryRenderer._(
    this.config,
    this._material,
    this._leaves,
    this.obstacles,
    this._rocks,
  ) : _level = config.maxLevel - 2,
      _lod = TerrainLod(
        radius: config.radius,
        maxLevel: config.maxLevel - 2,
        // Parches de este nivel hasta ~650 u.
        splitFactor: 8.5,
      ) {
    root.add(_rocks.root);
  }

  /// [obstacles]: donde se anotan las formas sólidas de lo cercano, para
  /// que el viajero choque con ellas.
  static Future<SceneryRenderer> create(
    PlanetConfig config,
    SceneryObstacles obstacles,
  ) async {
    final material = await loadFmatMaterial('assets/materials/terrain.fmat');
    // Redondeado, no facetado: rocas y copas suaves, como pintadas.
    material.parameters.setFloat('facet', 0.3);
    // Hojas y ramas de pino (tarjetas recortadas por el shader).
    final leaves = await loadFmatMaterial('assets/materials/foliage.fmat');
    leaves.parameters.setVec3('wind', CloudField.wind);
    // Piedras v2: instancias de unas pocas variantes (`scenery_v2.md`).
    final rocks = await RockLayer.create(config.seed);
    return SceneryRenderer._(config, material, leaves, obstacles, rocks);
  }

  final PlanetConfig config;
  final PreprocessedMaterial _material;
  final PreprocessedMaterial _leaves;
  final SceneryObstacles obstacles;
  final RockLayer _rocks;

  /// Reloj que solo avanza (s): nacimiento de lo que aparece (fundido de
  /// entrada, `scenery_v2.md` §4).
  double _clock = 0;
  final int _level;
  final TerrainLod _lod;
  final Node root = Node(name: 'scenery');

  final Map<_Piece, Node?> _cache = {};
  Set<_Piece> _shown = {};

  // TEMPORAL: registro del vuelo de prueba.
  String get debugStats =>
      'scen=${_cache.length}/${_shown.length} rocas=${_rocks.rockCount}';
  bool _building = false;
  double _sinceCheck = 0;

  static const _nearReach = 150.0;
  static const _farReach = 620.0;
  static const _maxNear = 40;
  static const _maxFar = 260;
  static const _batch = 4;

  /// Parches cuyo centro está a menos de esto cargan las piedras de
  /// detalle (y las sueltan pasado [_detailOut]). Cubre el fundido de
  /// 30 u, medio parche (~55 u) y lo que se vuela entre revisiones.
  static const _detailIn = 120.0;
  static const _detailOut = 150.0;

  /// Ajustes del cel shading (panel de ajustes).
  void applyCel() {
    CelStyle.applyTo(_material);
    CelStyle.applyTo(_leaves);
    CelStyle.applyTo(_rocks.material);
  }

  void setClouds(CloudField field) {
    setCloudShadowParams(_material, field);
    setCloudShadowParams(_leaves, field);
    setCloudShadowParams(_rocks.material, field);
  }

  /// Arma lo cercano antes de mostrar el mundo.
  Future<void> load(vm.Vector3 camera) async {
    for (var i = 0; i < 40; i++) {
      final wanted = _wanted(camera);
      if (wanted.every((p) => p.far || _cache.containsKey(p))) break;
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
    final leaves = _leaves.parameters..setVec3('camera', camera);
    if (time != null) leaves.setFloat('time', time);
    if (sunDirection != null) leaves.setVec3('sun_dir', sunDirection);
    if (fillColor != null) leaves.setVec3('fill_color', fillColor);
    if (bounceColor != null) leaves.setVec3('bounce_color', bounceColor);
    if (sunColor != null) leaves.setVec3('sun_color', sunColor);
    for (final m in [_material, _rocks.material]) {
      setTerrainLook(
        m,
        camera: camera,
        sunDirection: sunDirection,
        fillColor: fillColor,
        rimColor: rimColor,
        bounceColor: bounceColor,
        time: time,
      );
    }
    _clock += dt;
    _rocks.material.parameters.setFloat('clock', _clock);
    _sinceCheck += dt;
    if (_building || _sinceCheck < 0.3) return;
    _sinceCheck = 0;
    _refresh(_wanted(camera), camera);
  }

  double _distance(PatchKey k, vm.Vector3 camera) =>
      (k.centerDirection * config.radius).distanceTo(camera);

  Set<_Piece> _wanted(vm.Vector3 camera) {
    final ground = camera.normalized() * config.radius;
    final out = <_Piece>{};
    for (final k in _lod.leaves(ground)) {
      if (k.level != _level) continue;
      final d = (k.centerDirection * config.radius).distanceTo(camera);
      if (d < _nearReach) {
        out.add(_Piece(k, far: false));
      } else if (d < _farReach) {
        out.add(_Piece(k, far: true));
      }
    }
    return out;
  }

  Future<void> _refresh(Set<_Piece> wanted, vm.Vector3 camera) async {
    final missing = wanted.where((p) => !_cache.containsKey(p)).toList();
    double order(_Piece p) =>
        (p.key.centerDirection * config.radius).distanceTo(camera) +
        (p.far ? 150 : 0);
    missing.sort((a, b) => order(a).compareTo(order(b)));
    if (missing.isNotEmpty) {
      _building = true;
      try {
        final pieces = missing.take(_batch).toList();
        final job = (
          config: config,
          pieces: [for (final p in pieces) (key: p.key, far: p.far)],
        );
        final built = await compute(_buildScenery, job);
        for (var i = 0; i < pieces.length; i++) {
          final key = pieces[i].key;
          _rocks.put(key, built[i].rocks,
              born: _clock, detailed: _distance(key, camera) < _detailIn);
          final data = built[i].mesh;
          final leafData = built[i].leaves;
          if (!pieces[i].far) obstacles.put(pieces[i].key, built[i].solids);
          final shadows = pieces[i].far
              ? ShadowCastingMode.off
              : ShadowCastingMode.on;
          if (data == null && leafData == null) {
            _cache[pieces[i]] = null;
            continue;
          }
          final node = Node(name: 'scenery-patch');
          if (data != null) {
            node.add(Node(
              name: 'scenery-solid',
              mesh: Mesh(MeshGeometry.fromMeshData(data), _material),
            )..shadowCastingMode = shadows);
          }
          if (leafData != null) {
            node.add(Node(
              name: 'scenery-leaves',
              mesh: Mesh(MeshGeometry.fromMeshData(leafData), _leaves),
              // Sin sombra propia (cuesta mucho en las 4 cascadas): la
              // sombra la da el núcleo oscuro de cada copa.
            )..shadowCastingMode = ShadowCastingMode.off);
          }
          _cache[pieces[i]] = node;
        }
      } finally {
        _building = false;
        if (missing.length > _batch) _sinceCheck = 1;
      }
    }
    _show(wanted, camera);
  }

  void _show(Set<_Piece> wanted, vm.Vector3 camera) {
    // Mientras falta la versión que toca, se deja la otra: nunca un hueco.
    final shown = <_Piece>{};
    for (final p in wanted) {
      final other = _Piece(p.key, far: !p.far);
      if (_cache.containsKey(p)) {
        shown.add(p);
      } else if (_cache.containsKey(other)) {
        shown.add(other);
      }
    }
    for (final p in _shown.difference(shown)) {
      final n = _cache[p];
      if (n != null) root.remove(n);
    }
    for (final p in shown.difference(_shown)) {
      final n = _cache[p];
      if (n != null) root.add(n);
    }
    _shown = shown;
    // Piedras: las de los parches que se ven; detalle solo cerca.
    final keys = {for (final p in shown) p.key};
    for (final k in _rocks.keys.where((k) => !keys.contains(k)).toList()) {
      _rocks.remove(k);
    }
    for (final k in _rocks.keys) {
      final d = _distance(k, camera);
      if (d < _detailIn) {
        _rocks.setDetailed(k, true);
      } else if (d > _detailOut) {
        _rocks.setDetailed(k, false);
      }
    }
    _trim(far: false, max: _maxNear);
    _trim(far: true, max: _maxFar);
  }

  void _trim({required bool far, required int max}) {
    final mine = _cache.keys.where((p) => p.far == far).toList();
    if (mine.length <= max) return;
    final spare = mine.where((p) => !_shown.contains(p)).toList();
    for (final p in spare.take(mine.length - max)) {
      _cache.remove(p);
      if (!far) obstacles.remove(p.key);
    }
  }
}

@immutable
class _Piece {
  const _Piece(this.key, {required this.far});
  final PatchKey key;
  final bool far;

  @override
  bool operator ==(Object other) =>
      other is _Piece && other.key == key && other.far == far;

  @override
  int get hashCode => Object.hash(key, far);
}

typedef _Job = ({
  PlanetConfig config,
  List<({PatchKey key, bool far})> pieces,
});

// Corre en un isolate.
List<({MeshData? mesh, MeshData? leaves, Float32List solids, Float32List rocks})>
    _buildScenery(
  _Job job,
) {
  final sampler = TerrainSampler(job.config);
  return [
    for (final p in job.pieces)
      () {
        final m = buildScenery(sampler, p.key, far: p.far);
        final l = m.leaves;
        return (
          leaves: l.isEmpty
              ? null
              : MeshData.build(
                  positions: l.positions,
                  normals: l.normals,
                  texCoords: l.uvs,
                  colors: l.colors,
                  indices: l.indices,
                ),
          mesh: m.indices.isEmpty
              ? null
              : MeshData.build(
                  positions: m.positions,
                  normals: m.normals,
                  colors: m.colors,
                  indices: m.indices,
                ),
          solids: m.obstacles,
          rocks: m.rocks,
        );
      }(),
  ];
}
