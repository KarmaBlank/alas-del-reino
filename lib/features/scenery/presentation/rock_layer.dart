import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../planet/domain/terrain_lod.dart';
import '../data/rock_instances.dart';
import '../data/rock_variants.dart';

/// Piedras instanciadas (`scenery_v2.md` §5): un [InstancedMesh] por
/// variante y nivel (8 × 2), con las piedras de todos los parches que se
/// muestran. Cada instancia decide en `scenery.fmat` cuánto se ve (fundido
/// por distancia y de entrada), así que aquí solo se agregan y se quitan
/// piedras cuando aparece o se olvida un parche.
///
/// Las del nivel 0 (detalle) solo se cargan en los parches cercanos: lejos
/// no se ven y el motor no tiene que recortarlas.
class RockLayer {
  RockLayer._(this.material, List<({MeshData lod0, MeshData lod1})> meshes) {
    for (var lod = 0; lod < 2; lod++) {
      for (final m in meshes) {
        final slots = _Slots(
          InstancedMesh(
            geometry: MeshGeometry.fromMeshData(lod == 0 ? m.lod0 : m.lod1),
            material: material,
            cullInstances: true,
          ),
          lod,
        );
        _slots.add(slots);
        root.add(
          Node(name: 'rocks-lod$lod')
            ..addComponent(InstancedMeshComponent(slots.mesh))
            ..shadowCastingMode = ShadowCastingMode.on,
        );
      }
    }
  }

  static Future<RockLayer> create(int seed) async {
    final material = await loadFmatMaterial('assets/materials/scenery.fmat');
    // Piedra redondeada pero tallada (como las de antes).
    material.parameters.setFloat('facet', 0.3);
    final meshes = await compute(_buildMeshes, seed);
    return RockLayer._(material, meshes);
  }

  final PreprocessedMaterial material;
  final Node root = Node(name: 'rocks');

  /// [rockVariantCount] del nivel 0 y luego las del nivel 1.
  final List<_Slots> _slots = [];

  /// Las piedras de cada parche y cuándo aparecieron.
  final Map<PatchKey, ({Float32List records, double born})> _patches = {};

  /// Parches con sus piedras de detalle cargadas.
  final Set<PatchKey> _detailed = {};

  int get rockCount =>
      _slots.skip(rockVariantCount).fold(0, (n, s) => n + s.mesh.instanceCount);

  bool contains(PatchKey key) => _patches.containsKey(key);

  /// Agrega las piedras [records] del parche [key], nacidas en [born]
  /// (reloj de `clock`); si [detailed], también su nivel 0.
  void put(PatchKey key, Float32List records,
      {required double born, required bool detailed}) {
    if (_patches.containsKey(key)) return;
    _patches[key] = (records: records, born: born);
    _add(key, 1);
    if (detailed) setDetailed(key, true);
  }

  /// Carga o quita el nivel 0 de las piedras de [key].
  void setDetailed(PatchKey key, bool detailed) {
    if (!_patches.containsKey(key)) return;
    if (detailed && _detailed.add(key)) {
      _add(key, 0);
    } else if (!detailed && _detailed.remove(key)) {
      _remove(key, 0);
    }
  }

  void remove(PatchKey key) {
    if (_patches.remove(key) == null) return;
    _remove(key, 1);
    if (_detailed.remove(key)) _remove(key, 0);
  }

  /// Los parches cargados.
  Iterable<PatchKey> get keys => _patches.keys;

  void _add(PatchKey key, int lod) {
    final p = _patches[key]!;
    final r = p.records;
    for (var off = 0; off < r.length; off += rockStride) {
      final s = _slots[lod * rockVariantCount + rockVariantOf(r, off)];
      s.add(key, r, off, p.born);
    }
  }

  void _remove(PatchKey key, int lod) {
    for (var v = 0; v < rockVariantCount; v++) {
      _slots[lod * rockVariantCount + v].removeKey(key);
    }
  }
}

/// Las instancias de una malla y de qué parche es cada una.
class _Slots {
  _Slots(this.mesh, this.lod);

  final InstancedMesh mesh;
  final int lod;
  final List<PatchKey> keys = [];
  final List<Float32List> records = [];
  final List<int> offsets = [];
  final List<double> borns = [];
  final Float32List _attrs = Float32List(rockAttributesLength);

  void add(PatchKey key, Float32List r, int off, double born) {
    mesh.addInstance(_matrix(r, off));
    keys.add(key);
    records.add(r);
    offsets.add(off);
    borns.add(born);
    _setAttributes(mesh.instanceCount - 1);
  }

  /// Quita las instancias de [key] pasando las últimas a sus lugares.
  void removeKey(PatchKey key) {
    for (var slot = keys.length - 1; slot >= 0; slot--) {
      if (keys[slot] != key) continue;
      final last = keys.length - 1;
      if (slot != last) {
        keys[slot] = keys[last];
        records[slot] = records[last];
        offsets[slot] = offsets[last];
        borns[slot] = borns[last];
        mesh.setInstanceTransform(slot, _matrix(records[slot], offsets[slot]));
        _setAttributes(slot);
      }
      mesh.removeInstanceAt(last);
      keys.removeLast();
      records.removeLast();
      offsets.removeLast();
      borns.removeLast();
    }
  }

  void _setAttributes(int slot) {
    final r = records[slot], off = offsets[slot] + rockAttributesOffset;
    for (var i = 0; i < rockAttributesLength; i++) {
      _attrs[i] = r[off + i];
    }
    _attrs[0] = borns[slot];
    _attrs[3] = lod.toDouble();
    mesh.setInstanceAttributes(slot, _attrs);
  }

  static vm.Matrix4 _matrix(Float32List r, int off) =>
      vm.Matrix4.fromFloat32List(Float32List.sublistView(r, off, off + 16));
}

// Corre en un isolate.
List<({MeshData lod0, MeshData lod1})> _buildMeshes(int seed) {
  MeshData data(RockMesh m) => MeshData.build(
    positions: m.positions,
    normals: m.normals,
    colors: m.colors,
    indices: m.indices,
  );
  return [
    for (final v in buildRockVariants(seed))
      (lod0: data(v.lod0), lod1: data(v.lod1)),
  ];
}
