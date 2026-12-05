import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../data/voxel_mesher.dart';
import '../domain/voxel_world.dart';

/// Dibuja la parcela de voxels (`micro_voxels.md` §3): un nodo por trozo
/// (sólidos y agua aparte). Los trozos que cambian se vuelven a mallar en
/// isolates, de a tandas, los más cercanos a la cámara primero.
class VoxelRenderer {
  VoxelRenderer._(this.world, this._solid, this._water);

  static Future<VoxelRenderer> create(VoxelWorld world) async {
    final solid = await loadFmatMaterial('assets/materials/voxel.fmat');
    final water = await loadFmatMaterial('assets/materials/voxel_water.fmat');
    return VoxelRenderer._(world, solid, water);
  }

  final VoxelWorld world;
  final PreprocessedMaterial _solid, _water;
  final Node root = Node(name: 'voxels');
  final Map<int, Node> _nodes = {};
  bool _building = false;

  /// Rectángulos dibujados (para el HUD).
  int quads = 0;
  final Map<int, int> _quadsPer = {};

  /// Malla todos los trozos visibles (al cargar).
  Future<void> buildAll() async {
    final all = <int>[];
    for (var cx = 0; cx < world.chunksX; cx++) {
      for (var cy = 0; cy < world.chunksY; cy++) {
        for (var cz = 0; cz < world.chunksZ; cz++) {
          final i = world.chunkIndex(cx, cy, cz);
          if (world.emptyChunk(i) || world.buriedChunk(cx, cy, cz)) continue;
          all.add(i);
        }
      }
    }
    // Cuatro isolates a la vez.
    const lanes = 4;
    final parts = List.generate(lanes, (l) => [
      for (var k = l; k < all.length; k += lanes) all[k],
    ]);
    await Future.wait([for (final p in parts) _build(p)]);
    world.dirty.clear();
  }

  /// Llamar cada cuadro: vuelve a mallar lo que cambió.
  void update(vm.Vector3 camera, double time) {
    _water.parameters.setFloat('time', time);
    if (_building || world.dirty.isEmpty) return;
    final list = world.dirty.toList();
    double dist(int i) {
      final cz = i % world.chunksZ;
      final cy = (i ~/ world.chunksZ) % world.chunksY;
      final cx = i ~/ (world.chunksZ * world.chunksY);
      const half = chunkSize * voxelSize / 2;
      return (vm.Vector3(cx * chunkSize * voxelSize + half,
                  cy * chunkSize * voxelSize + half, cz * chunkSize * voxelSize + half) -
              camera)
          .length;
    }

    list.sort((a, b) => dist(a).compareTo(dist(b)));
    final batch = list.take(12).toList();
    world.dirty.removeAll(batch);
    _building = true;
    _build(batch).whenComplete(() => _building = false);
  }

  Future<void> _build(List<int> indices) async {
    if (indices.isEmpty) return;
    // Copia con borde de cada trozo (en este hilo; es una copia rápida).
    final jobs = <_Job>[];
    for (final i in indices) {
      final cz = i % world.chunksZ;
      final cy = (i ~/ world.chunksZ) % world.chunksY;
      final cx = i ~/ (world.chunksZ * world.chunksY);
      if (world.emptyChunk(i)) {
        jobs.add((index: i, materials: null, water: null, origin: (0, 0, 0)));
        continue;
      }
      final p = world.padded(cx, cy, cz);
      jobs.add((
        index: i,
        materials: p.materials,
        water: p.water,
        origin: (cx * chunkSize, cy * chunkSize, cz * chunkSize),
      ));
    }
    final built = await compute(_meshJobs, jobs);
    for (final r in built) {
      final old = _nodes.remove(r.index);
      if (old != null) root.remove(old);
      quads -= _quadsPer.remove(r.index) ?? 0;
      if (r.solid == null && r.water == null) continue;
      final node = Node(name: 'voxel-chunk');
      if (r.solid != null) {
        node.add(Node(
          name: 'voxel-solid',
          mesh: Mesh(MeshGeometry.fromMeshData(r.solid!), _solid),
        ));
      }
      if (r.water != null) {
        node.add(Node(
          name: 'voxel-water',
          mesh: Mesh(MeshGeometry.fromMeshData(r.water!), _water),
        )..shadowCastingMode = ShadowCastingMode.off);
      }
      root.add(node);
      _nodes[r.index] = node;
      _quadsPer[r.index] = r.quads;
      quads += r.quads;
    }
  }
}

typedef _Job = ({
  int index,
  Uint8List? materials,
  Uint8List? water,
  (int, int, int) origin,
});

typedef _Result = ({int index, MeshData? solid, MeshData? water, int quads});

// Corre en un isolate.
List<_Result> _meshJobs(List<_Job> jobs) => [
  for (final j in jobs)
    if (j.materials == null)
      (index: j.index, solid: null, water: null, quads: 0)
    else
      _mesh(j),
];

_Result _mesh(_Job j) {
  final m = meshChunk(j.materials!, j.water!, j.origin);
  MeshData? pack(VoxelMesh? v) => v == null
      ? null
      : MeshData.build(
          positions: v.positions,
          normals: v.normals,
          texCoords: v.uvs,
          colors: v.colors,
          indices: v.indices,
        );
  return (
    index: j.index,
    solid: pack(m.solid),
    water: pack(m.water),
    quads: (m.solid?.quadCount ?? 0) + (m.water?.quadCount ?? 0),
  );
}
