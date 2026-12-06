import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/gpu.dart' as gpu;
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../planet/domain/terrain_lod.dart';
import '../data/impostor_baker.dart';
import '../data/scenery_records.dart';
import '../domain/scenery_presence.dart';

/// Impostores de los árboles (`scenery_v2.md` §5): un cuadro por árbol
/// con su imagen del atlas (`impostor.fmat`), de los 140–160 u (donde
/// sale el árbol simple) hasta los 820–900 u.
///
/// Se agrupan en bloques de 4 × 4 parches, un [InstancedMesh] por bloque
/// y sin recorte por instancia (son decenas de miles y cada una cuesta
/// dos triángulos): el motor recorta el bloque entero.
class ImpostorLayer {
  ImpostorLayer._(this.material, this._geometry, this._tiles);

  /// [atlas]: los impostores de los prototipos de árbol, en orden (el
  /// prototipo es el índice de su cuadro).
  static Future<ImpostorLayer> create(ImpostorAtlas atlas) async {
    final material = await loadFmatMaterial('assets/materials/impostor.fmat');
    const sampling = TextureSampling(
      // Que las vistas no se mezclen con las vecinas al achicarse.
      maxMipmapLevels: 4,
      addressMode: gpu.SamplerAddressMode.clampToEdge,
    );
    final color = Texture2D.fromPixels(atlas.color, atlas.width, atlas.height,
        content: TextureContent.data, sampling: sampling);
    final normal = Texture2D.fromPixels(
        atlas.normal, atlas.width, atlas.height,
        content: TextureContent.data, sampling: sampling);
    material.parameters
      ..setTexture('impostor_color', color.gpuTexture,
          sampler: color.sampledSampler)
      ..setTexture('impostor_normal', normal.gpuTexture,
          sampler: normal.sampledSampler)
      ..setVec2('frame_uv',
          vm.Vector2(atlas.frame / atlas.width, atlas.frame / atlas.height))
      ..setFloat('facet', 0.3);
    var reach = 1.0;
    final tiles = <Float32List>[];
    for (final t in atlas.tiles) {
      reach = math.max(reach, t.center.length + t.radius);
      tiles.add(Float32List.fromList([
        t.radius,
        t.x / atlas.width,
        t.y / atlas.height,
        t.center.x,
        t.center.y,
        t.center.z,
      ]));
    }
    // La posición solo da el volumen para recortar; la esquina va en uv.
    final r = reach;
    final geometry = MeshGeometry.fromMeshData(MeshData.build(
      positions: Float32List.fromList(
          [-r, -0.2 * r, -r, r, 2 * r, r, r, 0, -r, -r, 0, r]),
      normals: Float32List.fromList([0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1]),
      texCoords: Float32List.fromList([-1, -1, 1, -1, 1, 1, -1, 1]),
      indices: const [0, 1, 2, 0, 2, 3],
    ));
    return ImpostorLayer._(material, geometry, tiles);
  }

  final PreprocessedMaterial material;
  final MeshGeometry _geometry;

  /// Por prototipo: radio, esquina (uv) y centro de la esfera.
  final List<Float32List> _tiles;
  final Node root = Node(name: 'impostors');

  final Map<PatchKey, ({Float32List records, Int64List ids, double born})>
      _patches = {};
  final Map<_Block, _BlockMesh> _blocks = {};
  final Set<_Block> _dirty = {};
  final Float32List _attrs = Float32List(12);

  int get count => _blocks.values.fold(0, (n, b) => n + b.mesh.instanceCount);

  bool contains(PatchKey key) => _patches.containsKey(key);

  Iterable<PatchKey> get keys => _patches.keys;

  void put(PatchKey key, Float32List records, Int64List ids,
      {required double born}) {
    _patches[key] = (records: records, ids: ids, born: born);
    _dirty.add(_Block.of(key));
  }

  void remove(PatchKey key) {
    if (_patches.remove(key) != null) _dirty.add(_Block.of(key));
  }

  /// Hay que volver a preguntar qué queda en pie en [key].
  void refresh(PatchKey key) {
    if (_patches.containsKey(key)) _dirty.add(_Block.of(key));
  }

  /// Rearma los bloques que cambiaron.
  void flush(SceneryPresence? presence) {
    if (_dirty.isEmpty) return;
    final members = <_Block, List<PatchKey>>{};
    for (final k in _patches.keys) {
      final b = _Block.of(k);
      if (_dirty.contains(b)) (members[b] ??= []).add(k);
    }
    for (final b in _dirty) {
      final keys = members[b];
      var block = _blocks[b];
      if (keys == null) {
        if (block != null) {
          root.remove(block.node);
          _blocks.remove(b);
        }
        continue;
      }
      if (block == null) {
        final mesh = InstancedMesh(geometry: _geometry, material: material);
        block = _BlockMesh(
          mesh,
          Node(name: 'impostor-block')
            ..addComponent(InstancedMeshComponent(mesh))
            // De canto al sol, la sombra de un cuadro sería una raya; la
            // sombra lejana ya la da la copa oscura de la imagen.
            ..shadowCastingMode = ShadowCastingMode.off,
        );
        _blocks[b] = block;
        root.add(block.node);
      }
      block.mesh.clearInstances();
      for (final k in keys) {
        _addPatch(block.mesh, _patches[k]!, presence);
      }
    }
    _dirty.clear();
  }

  void _addPatch(InstancedMesh mesh,
      ({Float32List records, Int64List ids, double born}) p,
      SceneryPresence? presence) {
    final r = p.records;
    for (var i = 0; i < p.ids.length; i++) {
      final off = i * recordStride;
      final proto = prototypeOf(r, off);
      if (proto >= _tiles.length) continue;
      final k = presence?.scaleOf(p.ids[i]) ?? 1.0;
      if (k <= 0) continue;
      final m = vm.Matrix4.fromFloat32List(
          Float32List.fromList(Float32List.sublistView(r, off, off + 16)));
      if (k != 1) {
        for (var j = 0; j < 12; j++) {
          m.storage[j] *= k;
        }
      }
      final t = _tiles[proto];
      _attrs
        ..[0] = p.born
        ..[1] = t[0]
        ..[2] = t[1]
        ..[3] = t[2]
        ..[4] = r[off + 20]
        ..[5] = r[off + 21]
        ..[6] = r[off + 22]
        ..[7] = 0
        ..[8] = t[3]
        ..[9] = t[4]
        ..[10] = t[5]
        ..[11] = 0;
      final slot = mesh.addInstance(m);
      mesh.setInstanceAttributes(slot, _attrs);
    }
  }
}

class _BlockMesh {
  _BlockMesh(this.mesh, this.node);
  final InstancedMesh mesh;
  final Node node;
}

/// Bloque de 4 × 4 parches.
class _Block {
  const _Block(this.face, this.x, this.y);

  factory _Block.of(PatchKey k) => _Block(k.face, k.x >> 2, k.y >> 2);

  final int face, x, y;

  @override
  bool operator ==(Object other) =>
      other is _Block && other.face == face && other.x == x && other.y == y;

  @override
  int get hashCode => Object.hash(face, x, y);
}
