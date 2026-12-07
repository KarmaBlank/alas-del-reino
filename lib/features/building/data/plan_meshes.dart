import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../scenery/data/mesh_arrays.dart';
import 'piece_meshes.dart';

/// Una malla unida para un plano entero o un andamio (`construccion.md`
/// §9.2, §13): las mallas de sus piezas, cada una con su matriz, en una
/// sola (un nodo, un dibujo). Sin motor gráfico.
abstract final class PlanMeshes {
  static final Map<String, MeshArrays> _pieces = {};

  /// Une las piezas (tipo, matriz al mundo).
  static MeshArrays merge(Iterable<(String, Matrix4)> parts) {
    final list = [
      for (final (type, m) in parts)
        (_pieces.putIfAbsent(type, () => PieceMeshes.build(type)), m),
    ];
    var verts = 0, idx = 0;
    for (final (a, _) in list) {
      verts += a.vertexCount;
      idx += a.indices.length;
    }
    final pos = Float32List(verts * 3), nor = Float32List(verts * 3);
    final col = Float32List(verts * 4), uv = Float32List(verts * 2);
    final ind = Uint32List(idx);
    var v0 = 0, i0 = 0;
    final p = Vector3.zero(), n = Vector3.zero();
    for (final (a, m) in list) {
      for (var k = 0; k < a.vertexCount; k++) {
        p.setValues(
            a.positions[k * 3], a.positions[k * 3 + 1], a.positions[k * 3 + 2]);
        m.transform3(p);
        n.setValues(a.normals[k * 3], a.normals[k * 3 + 1], a.normals[k * 3 + 2]);
        m.rotate3(n);
        n.normalize();
        final o = (v0 + k) * 3;
        pos[o] = p.x;
        pos[o + 1] = p.y;
        pos[o + 2] = p.z;
        nor[o] = n.x;
        nor[o + 1] = n.y;
        nor[o + 2] = n.z;
      }
      col.setRange(v0 * 4, (v0 + a.vertexCount) * 4, a.colors);
      if (a.uvs.length == a.vertexCount * 2) {
        uv.setRange(v0 * 2, (v0 + a.vertexCount) * 2, a.uvs);
      }
      for (var k = 0; k < a.indices.length; k++) {
        ind[i0 + k] = a.indices[k] + v0;
      }
      v0 += a.vertexCount;
      i0 += a.indices.length;
    }
    return MeshArrays(pos, nor, col, uv, ind);
  }
}
