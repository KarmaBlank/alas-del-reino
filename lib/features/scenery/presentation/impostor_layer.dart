import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/gpu.dart' as gpu;
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../planet/domain/terrain_lod.dart';
import '../data/impostor_baker.dart';
import '../data/scenery_placement.dart' show treeOutEnd, treeOutStart;
import '../data/scenery_records.dart';
import '../domain/scenery_presence.dart';
import 'instance_layer.dart' show sceneryMatrix, sceneryScratch;

/// Impostores de los árboles (`scenery_v2.md` §5): un cuadro por árbol
/// con su imagen del atlas (`impostor.fmat`), de los 110–125 u (donde
/// sale el árbol simple, [treeOutStart]–[treeOutEnd]) hasta los 820–900 u.
///
/// **Una sola** [InstancedMesh] para todos (§13: cada malla es un dibujo
/// por pase), sin recorte por instancia (son decenas de miles y cada una
/// cuesta dos triángulos) y sin sombra. Los parches se agregan y se
/// quitan de a uno (las últimas instancias pasan a los lugares libres),
/// sin rearmar la malla.
class ImpostorLayer {
  ImpostorLayer._(this.material, this._tiles, MeshGeometry geometry)
    : _mesh = _AlwaysVisibleMesh(geometry, material) {
    root.add(
      Node(name: 'impostors')
        ..addComponent(InstancedMeshComponent(_mesh))
        // De canto al sol, la sombra de un cuadro sería una raya; la
        // sombra lejana ya la da la copa oscura de la imagen.
        ..shadowCastingMode = ShadowCastingMode.off,
    );
  }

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
      ..setFloat('facet', 0.3)
      // Entra donde se va el árbol simple.
      ..setVec2('near_band', vm.Vector2(treeOutStart, treeOutEnd));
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
    // La esquina va en uv; la posición solo da un volumen (no se recorta).
    final r = reach;
    final geometry = MeshGeometry.fromMeshData(MeshData.build(
      positions: Float32List.fromList(
          [-r, -0.2 * r, -r, r, 2 * r, r, r, 0, -r, -r, 0, r]),
      normals: Float32List.fromList([0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1]),
      texCoords: Float32List.fromList([-1, -1, 1, -1, 1, 1, -1, 1]),
      indices: const [0, 1, 2, 0, 2, 3],
    ));
    return ImpostorLayer._(material, tiles, geometry);
  }

  final PreprocessedMaterial material;
  final _AlwaysVisibleMesh _mesh;

  /// Por prototipo: radio, esquina (uv) y centro de la esfera.
  final List<Float32List> _tiles;
  final Node root = Node(name: 'impostor-layer');

  final Map<PatchKey, ({Float32List records, Int64List ids, double born})>
      _patches = {};

  /// De qué parche es cada instancia (en el orden de la malla), y su
  /// registro y escala: al moverla se rearma de ahí (sin guardar una
  /// matriz ni una lista por instancia).
  final List<PatchKey> _owner = [];
  final List<int> _offOf = [];
  final List<double> _scaleOf = [];

  /// Dónde está cada instancia de cada parche.
  final Map<PatchKey, List<int>> _where = {};
  final Float32List _attrs = Float32List(12);

  int get count => _mesh.instanceCount;

  bool contains(PatchKey key) => _patches.containsKey(key);

  Iterable<PatchKey> get keys => _patches.keys;

  void put(PatchKey key, Float32List records, Int64List ids,
      {required double born, SceneryPresence? presence}) {
    _drop(key);
    _patches[key] = (records: records, ids: ids, born: born);
    _add(key, presence);
  }

  void remove(PatchKey key) {
    if (_patches.remove(key) != null) _drop(key);
  }

  /// Vuelve a preguntar qué queda en pie en [key].
  void refresh(PatchKey key, SceneryPresence? presence) {
    if (!_patches.containsKey(key)) return;
    _drop(key);
    _add(key, presence);
  }

  void _add(PatchKey key, SceneryPresence? presence) {
    final p = _patches[key]!;
    final r = p.records;
    for (var i = 0; i < p.ids.length; i++) {
      final off = i * recordStride;
      final proto = prototypeOf(r, off);
      if (proto >= _tiles.length) continue;
      final k = presence?.scaleOf(p.ids[i]) ?? 1.0;
      if (k <= 0) continue;
      final slot = _mesh.addInstance(sceneryMatrix(r, off, k, sceneryScratch));
      _owner.add(key);
      _offOf.add(off);
      _scaleOf.add(k);
      _setAttributes(slot, p.records, off, p.born);
      (_where[key] ??= []).add(slot);
    }
  }

  /// Quita las instancias de [key]: las últimas pasan a sus lugares.
  void _drop(PatchKey key) {
    final mine = _where.remove(key);
    if (mine == null) return;
    mine.sort();
    for (final slot in mine.reversed) {
      final last = _owner.length - 1;
      if (slot != last) {
        final moved = _where[_owner[last]]!;
        moved[moved.indexOf(last)] = slot;
        final owner = _owner[slot] = _owner[last];
        final off = _offOf[slot] = _offOf[last];
        final k = _scaleOf[slot] = _scaleOf[last];
        // La que se mueve nunca es de [key]: su dueño sigue cargado.
        final rec = _records(owner);
        _mesh.setInstanceTransform(
            slot, sceneryMatrix(rec.records, off, k, sceneryScratch));
        _setAttributes(slot, rec.records, off, rec.born);
      }
      _mesh.removeInstanceAt(last);
      _owner.removeLast();
      _offOf.removeLast();
      _scaleOf.removeLast();
    }
  }
}

extension on ImpostorLayer {
  ({Float32List records, double born}) _records(PatchKey key) {
    final p = _patches[key]!;
    return (records: p.records, born: p.born);
  }

  void _setAttributes(int slot, Float32List r, int off, double born) {
    final t = _tiles[prototypeOf(r, off)];
    _attrs
      ..[0] = born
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
    _mesh.setInstanceAttributes(slot, _attrs);
  }
}

/// Una malla que el motor nunca recorta: los impostores rodean a la
/// cámara, y así no recalcula la caja de decenas de miles de instancias
/// cada vez que cambia un parche.
class _AlwaysVisibleMesh extends InstancedMesh {
  _AlwaysVisibleMesh(MeshGeometry geometry, PreprocessedMaterial material)
    : super(geometry: geometry, material: material);

  static final _everything = vm.Aabb3.minMax(
      vm.Vector3.all(-1e6), vm.Vector3.all(1e6));

  @override
  vm.Aabb3? get aggregateBounds => _everything;
}
