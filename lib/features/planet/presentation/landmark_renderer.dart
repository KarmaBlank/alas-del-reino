
import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../sky/domain/cloud_field.dart';
import '../../sky/presentation/cel_style.dart';
import '../../sky/presentation/cloud_shadow_params.dart';
import '../data/landmark_mesh_builder.dart';
import '../domain/planet_config.dart';
import '../domain/terrain_sampler.dart';
import '../domain/world_atlas.dart';
import 'terrain_look.dart';

/// Arcos, cascadas y lagos de montaña (`worldgen.md` §13.2–§13.3).
///
/// Una sola versión de cada malla (son de pocos triángulos). Se cargan a
/// ≤ [_reach] u y se sueltan pasado [_forget]: a esa distancia ya están
/// bajo el horizonte, así que aparecen y se van sin verse (la regla de
/// «nada aparece de golpe»).
class LandmarkRenderer {
  LandmarkRenderer._(this.config, this.atlas, this._rock, this._fall,
      this._lake, this.onSolids);

  /// [onSolids]: recibe las cápsulas de un arco cercano (o null para
  /// quitarlas), para que el viajero choque con él.
  static Future<LandmarkRenderer?> create(
    PlanetConfig config, {
    required void Function(Object key, Float32List? solids) onSolids,
  }) async {
    final atlas = config.atlas;
    if (atlas == null) return null;
    final rock = await loadFmatMaterial('assets/materials/terrain.fmat');
    rock.parameters.setFloat('facet', 1);
    final fall = await loadFmatMaterial('assets/materials/waterfall.fmat');
    final lake = await loadFmatMaterial('assets/materials/lake.fmat');
    return LandmarkRenderer._(config, atlas, rock, fall, lake, onSolids);
  }

  final PlanetConfig config;
  final WorldAtlas atlas;
  final PreprocessedMaterial _rock, _fall, _lake;
  final void Function(Object key, Float32List? solids) onSolids;
  final Node root = Node(name: 'landmarks');

  static const _reach = 4500.0;
  static const _forget = 5200.0;
  static const _solidReach = 600.0;
  static const _batch = 8;
  static const _kinds = {
    LandmarkKind.arch,
    LandmarkKind.waterfall,
    LandmarkKind.mountainLake,
  };

  final Map<int, Node?> _nodes = {};
  final Map<int, Float32List> _solids = {};
  final Set<int> _solidShown = {};
  bool _building = false;
  double _sinceCheck = 10;

  int get loaded => _nodes.length;

  void applyCel() => CelStyle.applyTo(_rock);
  void setClouds(CloudField field) => setCloudShadowParams(_rock, field);

  /// Arma lo que está a la vista antes de mostrar el mundo.
  Future<void> load(vm.Vector3 camera) async {
    for (var i = 0; i < 40; i++) {
      final missing = _missing(camera);
      if (missing.isEmpty) break;
      await _build(missing.take(_batch * 2).toList());
    }
    _updateSolids(camera);
  }

  void update({
    required vm.Vector3 camera,
    required double dt,
    required double time,
    vm.Vector3? sunDirection,
    double daylight = 1,
    vm.Vector3? skyZenith,
    vm.Vector3? skyHorizon,
    vm.Vector3? fillColor,
    vm.Vector3? rimColor,
    vm.Vector3? bounceColor,
    vm.Vector3? sunColor,
  }) {
    setTerrainLook(
      _rock,
      camera: camera,
      sunDirection: sunDirection,
      fillColor: fillColor,
      rimColor: rimColor,
      bounceColor: bounceColor,
      time: time,
    );
    final f = _fall.parameters
      ..setFloat('time', time)
      ..setFloat('daylight', daylight);
    final l = _lake.parameters
      ..setFloat('time', time)
      ..setFloat('daylight', daylight)
      ..setVec3('camera_pos', camera);
    if (sunDirection != null) {
      f.setVec3('sun_dir', sunDirection);
      l.setVec3('sun_dir', sunDirection);
    }
    if (sunColor != null) f.setVec3('sun_color', sunColor);
    if (skyZenith != null) l.setVec3('sky_zenith', skyZenith);
    if (skyHorizon != null) l.setVec3('sky_horizon', skyHorizon);

    _sinceCheck += dt;
    if (_building || _sinceCheck < 0.5) return;
    _sinceCheck = 0;
    _updateSolids(camera);
    _forgetFar(camera);
    final missing = _missing(camera);
    if (missing.isNotEmpty) _build(missing.take(_batch).toList());
  }

  List<Landmark> _missing(vm.Vector3 camera) => [
    for (final l in atlas.landmarksNear(camera, _reach, kinds: _kinds))
      if (!_nodes.containsKey(l.id)) l,
  ];

  void _forgetFar(vm.Vector3 camera) {
    final dir = camera.normalized();
    final gone = <int>[];
    for (final id in _nodes.keys) {
      final l = atlas.landmark(id);
      if (atlas.distance(dir, l.direction) > _forget) gone.add(id);
    }
    for (final id in gone) {
      final n = _nodes.remove(id);
      if (n != null) root.remove(n);
      _solids.remove(id);
      if (_solidShown.remove(id)) onSolids(('landmark', id), null);
    }
  }

  void _updateSolids(vm.Vector3 camera) {
    final dir = camera.normalized();
    for (final e in _solids.entries) {
      final near =
          atlas.distance(dir, atlas.landmark(e.key).direction) < _solidReach;
      if (near && _solidShown.add(e.key)) {
        onSolids(('landmark', e.key), e.value);
      } else if (!near && _solidShown.remove(e.key)) {
        onSolids(('landmark', e.key), null);
      }
    }
  }

  Future<void> _build(List<Landmark> list) async {
    _building = true;
    try {
      final ids = [for (final l in list) l.id];
      final built = await compute(_buildMeshes, (config: config, ids: ids));
      for (var i = 0; i < ids.length; i++) {
        final meshes = built[i];
        if (meshes.isEmpty) {
          _nodes[ids[i]] = null;
          continue;
        }
        final node = Node(name: 'landmark');
        for (final m in meshes) {
          final material = switch (m.kind) {
            LandmarkMesh.arch => _rock,
            LandmarkMesh.waterfall => _fall,
            _ => _lake,
          };
          final data = MeshData.build(
            positions: m.positions,
            normals: m.normals,
            colors: m.colors,
            texCoords: m.uvs,
            indices: m.indices,
          );
          node.add(Node(
            name: 'landmark-mesh',
            mesh: Mesh(MeshGeometry.fromMeshData(data), material),
          )..shadowCastingMode = m.kind == LandmarkMesh.arch
              ? ShadowCastingMode.on
              : ShadowCastingMode.off);
          if (m.obstacles.isNotEmpty) _solids[ids[i]] = m.obstacles;
        }
        _nodes[ids[i]] = node;
        root.add(node);
      }
    } finally {
      _building = false;
    }
  }
}

typedef _Job = ({PlanetConfig config, List<int> ids});

// Corre en un isolate.
List<List<LandmarkMesh>> _buildMeshes(_Job job) {
  final sampler = TerrainSampler(job.config);
  final builder = LandmarkMeshBuilder(sampler);
  final atlas = job.config.atlas!;
  return [for (final id in job.ids) builder.build(atlas.landmark(id))];
}
