import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../data/terrain_patch_builder.dart';
import '../domain/planet_config.dart';
import '../domain/terrain_lod.dart';
import '../domain/terrain_sampler.dart';

/// El terreno del planeta como un árbol de parches con nivel de detalle:
/// finos alrededor de la cámara, toscos lejos.
///
/// Cuando la cámara se mueve, pide a un isolate los parches que faltan y,
/// solo cuando están todos, cambia los que se ven de una vez (así nunca
/// aparecen huecos).
///
/// Se dibuja con `assets/materials/terrain.fmat` (facetado), que necesita
/// saber dónde está la cámara: [update] se lo pasa cada cuadro.
class TerrainRenderer {
  TerrainRenderer._(this.config, this._material)
    : _lod = TerrainLod(
        radius: config.radius,
        maxLevel: config.maxLevel,
        maxElevation: config.maxElevation,
      );

  static Future<TerrainRenderer> create(PlanetConfig config) async {
    final material = await loadFmatMaterial('assets/materials/terrain.fmat');
    return TerrainRenderer._(config, material);
  }

  final PlanetConfig config;
  final TerrainLod _lod;
  final Node root = Node(name: 'planet-terrain');
  final PreprocessedMaterial _material;

  /// Parches ya construidos (visibles o guardados por si vuelven a hacer
  /// falta pronto).
  final Map<PatchKey, Node> _cache = {};
  Set<PatchKey> _shown = {};
  bool _building = false;

  /// Más de 1 para ver más detalle a lo lejos (la vista de órbita).
  double detail = 1;
  double _sinceCheck = 0;

  static const _maxCached = 500;
  static const _batch = 24;

  /// Prepara el terreno visto desde [camera] y espera a tenerlo completo.
  Future<void> load(vm.Vector3 camera) async {
    while (!await _refresh(camera)) {}
  }

  /// Llamar cada cuadro: revisa unas 5 veces por segundo si hace falta
  /// más (o menos) detalle.
  void update(
    vm.Vector3 camera,
    double dt, {
    vm.Vector3? sunDirection,
    vm.Vector3? fillColor,
    vm.Vector3? rimColor,
  }) {
    _material.parameters.setVec3('camera', camera);
    if (sunDirection != null) {
      _material.parameters.setVec3('sun_dir', sunDirection);
    }
    if (fillColor != null) _material.parameters.setVec3('fill_color', fillColor);
    if (rimColor != null) _material.parameters.setVec3('rim_color', rimColor);
    _sinceCheck += dt;
    if (_building || _sinceCheck < 0.2) return;
    _sinceCheck = 0;
    _refresh(camera);
  }

  /// Devuelve true si lo que se ve ya corresponde a [camera].
  Future<bool> _refresh(vm.Vector3 camera) async {
    final wanted = _lod.leaves(camera, detail: detail);
    final missing = wanted.where((k) => !_cache.containsKey(k)).toList();
    if (missing.isEmpty) {
      _show(wanted);
      return true;
    }
    // Los más cercanos primero.
    missing.sort(
      (a, b) => (a.centerDirection * config.radius)
          .distanceTo(camera)
          .compareTo((b.centerDirection * config.radius).distanceTo(camera)),
    );
    _building = true;
    try {
      final job = (config: config, keys: missing.take(_batch).toList());
      final built = await compute(_buildPatches, job);
      for (var i = 0; i < job.keys.length; i++) {
        _cache[job.keys[i]] = Node(
          name: 'patch',
          mesh: Mesh(MeshGeometry.fromMeshData(built[i]), _material),
        );
      }
    } finally {
      _building = false;
    }
    return false;
  }

  void _show(Set<PatchKey> wanted) {
    if (setEquals(wanted, _shown)) return;
    for (final k in _shown.difference(wanted)) {
      root.remove(_cache[k]!);
    }
    for (final k in wanted.difference(_shown)) {
      root.add(_cache[k]!);
    }
    _shown = wanted;
    _evict();
  }

  /// Olvida parches que no se ven si hay demasiados guardados.
  void _evict() {
    if (_cache.length <= _maxCached) return;
    final spare = _cache.keys.where((k) => !_shown.contains(k)).toList()
      ..sort((a, b) => a.level.compareTo(b.level));
    // Se tiran primero los más finos (son los más numerosos y baratos).
    for (final k in spare.reversed.take(_cache.length - _maxCached)) {
      _cache.remove(k);
    }
  }
}

typedef _Job = ({PlanetConfig config, List<PatchKey> keys});

// Corre en un isolate: genera los parches y los empaqueta para la GPU.
List<MeshData> _buildPatches(_Job job) {
  final sampler = TerrainSampler(job.config);
  return [
    for (final k in job.keys)
      _pack(buildTerrainPatch(sampler, k, job.config.patchResolution)),
  ];
}

MeshData _pack(MeshArrays m) => MeshData.build(
  positions: m.positions,
  normals: m.normals,
  colors: m.colors,
  indices: m.indices,
);
