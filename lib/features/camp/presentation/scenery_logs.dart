import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../scenery/data/mesh_arrays.dart';
import '../../scenery/data/scenery_records.dart';
import '../../scenery/data/tree_cut.dart';
import '../../scenery/presentation/instance_layer.dart';

/// Los troncos caídos y los tocones genéricos (`recursos.md` §5.11.5) con
/// el material de la escenografía (`scenery.fmat`): la misma luz, el
/// mismo relleno de noche y la misma corteza que los árboles de pie.
/// Antes iban con un material PBR propio y de noche se veían negros, sin
/// textura ni luz (dueño, 2026-12-18).
///
/// Cada uno es una instancia de un cilindro de 7 lados, de largo 1 y
/// radio 1 en el eje Y ([logMesh]), escalado por su matriz.
class SceneryLogs {
  SceneryLogs(PreprocessedMaterial material, this.parent)
      : _layer = InstanceLayer(
          material,
          [(lod0: _data, lod1: _data)],
          name: 'troncos',
          singleLod: true,
          shadowLods: const {1},
        ) {
    parent.add(_layer.root);
  }

  final Node parent;
  final InstanceLayer _layer;
  final Set<int> _ids = {};

  static final MeshData _data = () {
    final m = logMesh();
    return MeshData.build(
      positions: m.positions,
      normals: m.normals,
      colors: m.colors,
      texCoords: m.uvs,
      indices: m.indices,
    );
  }();

  bool has(int id) => _ids.contains(id);

  /// Pone (o mueve) el [id] con la matriz [m]; [tone] tiñe la corteza (el
  /// tocón quemado).
  void put(int id, vm.Matrix4 m, {vm.Vector3? tone}) {
    _ids.add(id);
    _layer.put(id, logRecord(m, tone: tone), Int64List.fromList([id]),
        born: -1e6, tier: PatchTier.detail);
  }

  void remove(int id) {
    if (_ids.remove(id)) _layer.remove(id);
  }

  void dispose() {
    for (final id in _ids) {
      _layer.remove(id);
    }
    _ids.clear();
    parent.remove(_layer.root);
  }
}

/// Corteza del tronco genérico (marca de corteza de `scenery.fmat`).
final vm.Vector3 logBark = vm.Vector3(0.36, 0.26, 0.17);

/// El registro de un tronco con la matriz [m] (ver `scenery_records.dart`):
/// sin fundido de entrada, se va de 260 a 320 u, sin musgo ni vaivén.
Float32List logRecord(vm.Matrix4 m, {vm.Vector3? tone}) {
  final r = Float32List(recordStride);
  for (var i = 0; i < 16; i++) {
    r[i] = m.storage[i];
  }
  r[16] = -1e6; // nacimiento
  r[17] = 260; // inicio del fundido de salida
  r[18] = 320; // fin
  final t = tone ?? vm.Vector3.all(1);
  r[20] = t.x;
  r[21] = t.y;
  r[22] = t.z;
  r[28] = 0; // prototipo 0 de su capa
  return r;
}

/// Cilindro de 7 lados, largo 1 y radio 1 en el eje Y: lados de corteza
/// (facetados) y tapas de madera clara con color liso.
MeshArrays logMesh() {
  const sides = 7;
  final pos = <double>[], nor = <double>[], col = <double>[], uv = <double>[];
  final idx = <int>[];
  int vertex(vm.Vector3 p, vm.Vector3 n, vm.Vector3 c, double mark,
      double u, double v) {
    pos.addAll([p.x, p.y, p.z]);
    nor.addAll([n.x, n.y, n.z]);
    col.addAll([c.x, c.y, c.z, mark]);
    uv.addAll([u, v]);
    return pos.length ~/ 3 - 1;
  }

  vm.Vector3 rim(int k, double y) {
    final a = k * 2 * math.pi / sides;
    return vm.Vector3(math.cos(a), y, math.sin(a));
  }

  for (var k = 0; k < sides; k++) {
    final a0 = rim(k, -0.5), a1 = rim(k + 1, -0.5);
    final b0 = rim(k, 0.5), b1 = rim(k + 1, 0.5);
    final mid = (k + 0.5) * 2 * math.pi / sides;
    final n = vm.Vector3(math.cos(mid), 0, math.sin(mid));
    final u0 = k / sides, u1 = (k + 1) / sides;
    final i0 = vertex(a0, n, logBark, SurfaceMark.bark, u0, 0);
    final i1 = vertex(a1, n, logBark, SurfaceMark.bark, u1, 0);
    final i2 = vertex(b1, n, logBark, SurfaceMark.bark, u1, 1);
    final i3 = vertex(b0, n, logBark, SurfaceMark.bark, u0, 1);
    idx.addAll([i0, i2, i1, i0, i3, i2]);
  }
  // Tapas: madera clara con un anillo más oscuro en el borde.
  for (final y in [-0.5, 0.5]) {
    final n = vm.Vector3(0, y > 0 ? 1 : -1, 0);
    final c = vertex(vm.Vector3(0, y, 0), n, TreeCutter.woodColor,
        SurfaceMark.cutWood, 0.5, 0.5);
    for (var k = 0; k < sides; k++) {
      final a = vertex(rim(k, y), n, TreeCutter.woodRing, SurfaceMark.cutWood, 0, 0);
      final b =
          vertex(rim(k + 1, y), n, TreeCutter.woodRing, SurfaceMark.cutWood, 0, 0);
      idx.addAll(y > 0 ? [c, b, a] : [c, a, b]);
    }
  }
  return MeshArrays(
    Float32List.fromList(pos),
    Float32List.fromList(nor),
    Float32List.fromList(col),
    Float32List.fromList(uv),
    Uint32List.fromList(idx),
  );
}
