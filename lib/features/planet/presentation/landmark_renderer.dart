
import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';

import '../../sky/domain/cloud_field.dart';
import '../../sky/presentation/cel_style.dart';
import '../../sky/presentation/cloud_shadow_params.dart';
import '../data/landmark_mesh_builder.dart';
import '../domain/planet_config.dart';
import '../domain/terrain_sampler.dart';
import '../domain/world_atlas.dart';
import 'ripple_uniforms.dart';
import 'terrain_look.dart';
import '../../../core/workers/worker_pool.dart';

/// Arcos, cascadas y lagos de montaña (`worldgen.md` §13.2–§13.3).
///
/// Una sola versión de cada malla (son de pocos triángulos). Se cargan a
/// ≤ [_reach] u y se sueltan pasado [_forget]: a esa distancia ya están
/// bajo el horizonte, así que aparecen y se van sin verse (la regla de
/// «nada aparece de golpe»).
///
/// Todas se dibujan fusionadas por material: 4 draws por pase (arcos
/// cercanos con sombra, arcos lejanos sin sombra, cascadas y lagos), no
/// uno por pieza (`presupuesto_fps`: ≤ 15 draws, sombra ≤ 10).
///
/// Los lagos cuelgan de un nodo espejo con un reflector plano en el plano
/// del lago más cercano (`water.md` §14): una pasada más de la escena a
/// ½ resolución, solo cerca de un lago y fuera de Calidad Baja.
class LandmarkRenderer {
  LandmarkRenderer._(this.config, this.atlas, this._rock, this._fall,
      this._lake, this.onSolids) {
    root.add(_mirror);
  }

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

  /// Los anillos de lo que toca el agua (`water.md` §11) en los lagos.
  void setRipples(RippleUniforms r) => r.applyTo(_lake);
  final void Function(Object key, Float32List? solids) onSolids;
  final Node root = Node(name: 'landmarks');

  /// El espejo de los lagos (`water.md` §14). Sin el mar (se reflejaría
  /// encima) ni las nubes (van pegadas a la cámara real: el agua las
  /// calcula).
  final PlanarReflectorComponent _reflector = PlanarReflectorComponent(
    resolutionScale: mirrorScale,
    layerMask: kRenderLayerAll & ~RenderLayers.ocean & ~RenderLayers.clouds,
  )..enabled = false;
  late final Node _mirror = Node(name: 'lagos-espejo')
    ..addComponent(_reflector);

  /// Resolución de la captura del espejo de los lagos.
  static const mirrorScale = 0.5;

  /// El espejo se prende con un lago a menos de esto (u, desde su orilla).
  static const mirrorReach = 1500.0;

  /// Falso en Calidad Baja: los lagos reflejan solo cielo y nubes, como
  /// antes.
  bool mirrorAllowed = true;

  /// El lago del espejo (id) y su marco (origen a su nivel, +Y arriba).
  int? _mirrorLake;
  vm.Matrix4 _mirrorFrame = vm.Matrix4.identity();

  /// Para la medición y las pruebas.
  bool get mirroring => _reflector.enabled;

  static const _reach = 4500.0;
  static const _forget = 5200.0;
  static const _solidReach = 600.0;
  static const _batch = 8;
  static const _kinds = {
    LandmarkKind.arch,
    LandmarkKind.waterfall,
    LandmarkKind.mountainLake,
  };

  /// Arcos más cerca que esto proyectan sombra; el resto no.
  static const _shadowReach = 1500.0;

  /// Mallas armadas por id (vacío si el punto no tiene malla).
  final Map<int, List<LandmarkMesh>> _meshes = {};
  final Map<int, Float32List> _solids = {};
  final Set<int> _solidShown = {};
  final Set<int> _shadowed = {};
  /// Mallas fusionadas por tipo de malla (`LandmarkMesh.arch`…).
  final Map<int, List<Node>> _batches = {};
  bool _building = false;

  /// Tipos de malla cuyas fusionadas hay que rehacer.
  final Set<int> _dirty = {};
  double _sinceCheck = 10;

  int get loaded => _meshes.length;

  /// Draws por pase de escena (para tests y el presupuesto).
  int get drawCount => _batches.values.fold(0, (a, l) => a + l.length);

  void applyCel() => CelStyle.applyTo(_rock);
  void setClouds(CloudField field) {
    setCloudShadowParams(_rock, field);
    // Las sombras de nubes y del titán en los lagos (`water.md` §18).
    TitanGroundShadow.register(_lake);
    _lake.parameters
      ..setVec4(
        'cloud_shell',
        vm.Vector4(field.innerRadius, field.outerRadius, field.seaRadius,
            field.coverage),
      )
      ..setFloat('cloud_scale', field.coverageScale)
      ..setVec3('cloud_wind', CloudField.wind)
      ..setVec3('cloud_seed', field.seedOffset);
  }

  /// Arma lo que está a la vista antes de mostrar el mundo.
  Future<void> load(vm.Vector3 camera) async {
    for (var i = 0; i < 40; i++) {
      final missing = _missing(camera);
      if (missing.isEmpty) break;
      await _build(missing.take(_batch * 2).toList());
    }
    _updateSolids(camera);
    _updateShadows(camera);
    _pickMirror(camera);
    _rebuild();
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
    vm.Vector3? cloudLit,
    vm.Vector3? cloudShade,
    double wind = 0,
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
    if (cloudLit != null) l.setVec3('cloud_lit', cloudLit);
    if (cloudShade != null) l.setVec3('cloud_shade', cloudShade);
    l.setFloat('lake_wind', wind);
    _updateMirror(camera);

    _sinceCheck += dt;
    if (_building || _sinceCheck < 0.5) return;
    _sinceCheck = 0;
    _updateSolids(camera);
    _forgetFar(camera);
    _updateShadows(camera);
    _pickMirror(camera);
    _rebuild();
    final missing = _missing(camera);
    if (missing.isNotEmpty) _build(missing.take(_batch).toList());
  }

  /// El lago del espejo: el cargado más cercano (por su orilla) dentro de
  /// [mirrorReach]. Mover el espejo de plano no se nota: el otro lago
  /// queda lejos.
  void _pickMirror(vm.Vector3 camera) {
    final dir = camera.normalized();
    int? best;
    var bestGap = mirrorReach;
    for (final e in _meshes.entries) {
      if (!e.value.any((m) => m.kind == LandmarkMesh.lake)) continue;
      final l = atlas.landmark(e.key);
      final gap = atlas.distance(dir, l.direction) - l.radius;
      if (gap < bestGap) {
        bestGap = gap;
        best = e.key;
      }
    }
    if (best == _mirrorLake) return;
    _mirrorLake = best;
    if (best == null) return;
    final l = atlas.landmark(best);
    final up = l.direction.normalized();
    _mirrorFrame = _frameAt(up, up * (config.radius + l.a));
    _mirror.localTransform = _mirrorFrame;
    final inv = vm.Matrix4.inverted(_mirrorFrame);
    for (final n in _batches[LandmarkMesh.lake] ?? const <Node>[]) {
      n.localTransform = inv;
    }
    _lake.parameters
      ..setVec3('mirror_center', up * (config.radius + l.a))
      ..setVec3('mirror_up', up);
  }

  /// Prende el espejo solo cuando sirve: hay lago cerca, la cámara está
  /// sobre su agua (no buceando) y la calidad lo permite.
  void _updateMirror(vm.Vector3 camera) {
    final id = _mirrorLake;
    var on = false;
    if (mirrorAllowed && id != null) {
      final l = atlas.landmark(id);
      final above = camera.length - (config.radius + l.a);
      final gap =
          atlas.distance(camera.normalized(), l.direction) - l.radius;
      on = above > 0.05 && gap < mirrorReach;
    }
    if (on != _reflector.enabled) {
      _reflector.enabled = on;
      _lake.parameters.setFloat('mirror_on', on ? 1 : 0);
    }
  }

  /// Marco con +Y = [up] y origen en [origin].
  static vm.Matrix4 _frameAt(vm.Vector3 up, vm.Vector3 origin) {
    final helper =
        up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0);
    final x = helper.cross(up)..normalize();
    final z = x.cross(up)..normalize();
    return vm.Matrix4(x.x, x.y, x.z, 0, up.x, up.y, up.z, 0, z.x, z.y, z.z, 0,
        origin.x, origin.y, origin.z, 1);
  }

  List<Landmark> _missing(vm.Vector3 camera) => [
    for (final l in atlas.landmarksNear(camera, _reach, kinds: _kinds))
      if (!_meshes.containsKey(l.id)) l,
  ];

  void _updateShadows(vm.Vector3 camera) {
    final dir = camera.normalized();
    for (final e in _meshes.entries) {
      if (e.value.isEmpty || e.value.first.kind != LandmarkMesh.arch) continue;
      final near =
          atlas.distance(dir, atlas.landmark(e.key).direction) < _shadowReach;
      if (near ? _shadowed.add(e.key) : _shadowed.remove(e.key)) {
        _dirty.add(LandmarkMesh.arch);
      }
    }
  }

  /// Rehace las mallas fusionadas de los tipos que cambiaron (lo cargado o
  /// lo que da sombra).
  void _rebuild() {
    if (_dirty.isEmpty) return;
    for (final kind in _dirty) {
      for (final n in _batches.remove(kind) ?? const <Node>[]) {
        (kind == LandmarkMesh.lake ? _mirror : root).remove(n);
      }
      final near = <LandmarkMesh>[], far = <LandmarkMesh>[];
      for (final e in _meshes.entries) {
        for (final m in e.value) {
          if (m.kind != kind) continue;
          (kind == LandmarkMesh.arch && _shadowed.contains(e.key) ? near : far)
              .add(m);
        }
      }
      final material = switch (kind) {
        LandmarkMesh.arch => _rock,
        LandmarkMesh.waterfall => _fall,
        _ => _lake,
      };
      final nodes = <Node>[
        if (near.isNotEmpty) _node(kind, near, material, shadow: true),
        if (far.isNotEmpty) _node(kind, far, material, shadow: false),
      ];
      final parent = kind == LandmarkMesh.lake ? _mirror : root;
      for (final n in nodes) {
        // Bajo el espejo: la malla sigue en coordenadas del mundo.
        if (parent == _mirror) {
          n.localTransform = vm.Matrix4.inverted(_mirrorFrame);
        }
        parent.add(n);
      }
      _batches[kind] = nodes;
    }
    _dirty.clear();
  }

  Node _node(int kind, List<LandmarkMesh> parts, PreprocessedMaterial mat,
      {required bool shadow}) {
    final m = LandmarkMesh.merge(kind, parts);
    final data = MeshData.build(
      positions: m.positions,
      normals: m.normals,
      colors: m.colors,
      texCoords: m.uvs,
      indices: m.indices,
    );
    return Node(
      name: 'landmarks-$kind${shadow ? '-sombra' : ''}',
      mesh: Mesh(MeshGeometry.fromMeshData(data), mat),
    )..shadowCastingMode =
        shadow ? ShadowCastingMode.on : ShadowCastingMode.off;
  }

  void _forgetFar(vm.Vector3 camera) {
    final dir = camera.normalized();
    final gone = <int>[];
    for (final id in _meshes.keys) {
      final l = atlas.landmark(id);
      if (atlas.distance(dir, l.direction) > _forget) gone.add(id);
    }
    for (final id in gone) {
      for (final m in _meshes.remove(id) ?? const <LandmarkMesh>[]) {
        _dirty.add(m.kind);
      }
      _shadowed.remove(id);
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
      final built = await WorkerPool.heavy.run(_buildMeshes, (config: config, ids: ids));
      for (var i = 0; i < ids.length; i++) {
        final meshes = built[i];
        _meshes[ids[i]] = meshes;
        for (final m in meshes) {
          _dirty.add(m.kind);
          if (m.obstacles.isNotEmpty) _solids[ids[i]] = m.obstacles;
        }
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
