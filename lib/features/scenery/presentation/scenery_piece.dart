import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../data/mesh_arrays.dart';
import 'instance_layer.dart';

/// Lo que la tala hace con cada pieza (para probarla sin GPU).
abstract interface class CutPiece {
  void place(vm.Matrix4 m);
  void setValue(int i, double v);
  void dispose(Node parent);
}

/// Una pieza de la tala o del pico (`recursos.md` §5.11–5.12): una capa de `scenery.fmat` con una sola instancia.
class SceneryPiece implements CutPiece {
  SceneryPiece(PreprocessedMaterial material, MeshArrays mesh,
      Float32List record, Node parent, String name,
      {Set<int> shadowLods = const {1}})
      : _record = Float32List.fromList(record),
        // La sombra la da un sustituto con la madera metida hacia adentro
        // (`shadowInset`), como el árbol de pie: con la misma malla el
        // tronco se tapaba a sí mismo (rayas negras al hachar).
        _layer = InstanceLayer(
          material,
          [
            (
              lod0: _data(mesh),
              lod1: _data(shadowLods.isEmpty ? mesh : shadowInset(mesh)),
            ),
          ],
          name: 'pieza-$name',
          singleLod: true,
          shadowProxy: shadowLods.isNotEmpty,
        ) {
    parent.add(_layer.root);
    _put();
  }

  final Float32List _record;
  final InstanceLayer _layer;
  static final _ids = Int64List.fromList([0]);

  @override
  void place(vm.Matrix4 m) {
    for (var i = 0; i < 16; i++) {
      _record[i] = m.storage[i];
    }
    _put();
  }

  /// Cambia el valor [i] del registro (el vaivén al caer).
  @override
  void setValue(int i, double v) {
    if (_record[i] == v) return;
    _record[i] = v;
    _put();
  }

  void _put() => _layer.put(0, _record, _ids,
      born: -1e6, tier: PatchTier.detail);

  @override
  void dispose(Node parent) {
    _layer.remove(0);
    parent.remove(_layer.root);
  }

  static MeshData _data(MeshArrays m) => MeshData.build(
        positions: m.positions,
        normals: m.normals,
        colors: m.colors,
        texCoords: m.uvs,
        indices: m.indices,
      );
}
