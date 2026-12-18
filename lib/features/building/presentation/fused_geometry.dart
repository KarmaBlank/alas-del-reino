import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../data/obra_fuse_worker.dart';

/// Sube un trozo de malla unida (`construccion_v3.md` §10) sin dejar copia
/// en la CPU (no se le hacen rayos) y con su caja ya hecha en el hilo del
/// horneado: lo único que hace este hilo es pasarle los búferes a la placa.
MeshGeometry fusedGeometry(PackedChunk c) {
  final a = c.open();
  final b = c.bounds;
  return MeshGeometry.fromArrays(
    positions: a.positions,
    normals: a.normals,
    colors: a.colors,
    texCoords: a.uvs,
    indices: a.indices,
    bounds: vm.Aabb3.minMax(
        vm.Vector3(b[0], b[1], b[2]), vm.Vector3(b[3], b[4], b[5])),
    retainCpuData: false,
  );
}
