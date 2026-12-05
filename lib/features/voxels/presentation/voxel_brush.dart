import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

/// Esfera translúcida que muestra el pincel de la parcela: dónde pega la
/// mira y de qué radio (roja al excavar, blanca al poner).
class VoxelBrush {
  VoxelBrush._(this._material) {
    node = Node(
      name: 'voxel-brush',
      mesh: Mesh(MeshGeometry.fromMeshData(_sphere()), _material),
    )..shadowCastingMode = ShadowCastingMode.off;
  }

  static Future<VoxelBrush> create() async =>
      VoxelBrush._(await loadFmatMaterial('assets/materials/voxel_brush.fmat'));

  final PreprocessedMaterial _material;
  late final Node node;

  /// [center] null: la mira no pega en nada (se esconde).
  void show(vm.Vector3? center, double radius, bool dig) {
    node.visible = center != null;
    if (center == null) return;
    node.localTransform = vm.Matrix4.compose(
      center,
      vm.Quaternion.identity(),
      vm.Vector3.all(radius),
    );
    _material.parameters.setVec4(
      'tint',
      dig ? vm.Vector4(1, 0.35, 0.3, 0.3) : vm.Vector4(1, 1, 1, 0.25),
    );
  }

  /// Esfera de radio 1 (16 × 24).
  static MeshData _sphere() {
    const rings = 16, segs = 24;
    final pos = <double>[], nor = <double>[], idx = <int>[];
    for (var r = 0; r <= rings; r++) {
      final phi = math.pi * r / rings;
      for (var s = 0; s <= segs; s++) {
        final th = 2 * math.pi * s / segs;
        final x = math.sin(phi) * math.cos(th), y = math.cos(phi);
        final z = math.sin(phi) * math.sin(th);
        pos.addAll([x, y, z]);
        nor.addAll([x, y, z]);
      }
    }
    for (var r = 0; r < rings; r++) {
      for (var s = 0; s < segs; s++) {
        final a = r * (segs + 1) + s, b = a + segs + 1;
        idx.addAll([a, b, a + 1, a + 1, b, b + 1]);
      }
    }
    return MeshData.build(
      positions: Float32List.fromList(pos),
      normals: Float32List.fromList(nor),
      indices: Uint32List.fromList(idx),
    );
  }
}
