import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/mount/data/mesh_arrays.dart';
import 'package:alas_del_reino/features/resources/data/resource_meshes.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Fracción de caras que miran hacia afuera de [center] (piezas convexas).
double _outward(MeshArrays m, Vector3 center) {
  final p = m.positions, idx = m.indices, n = m.normals;
  var good = 0;
  for (var k = 0; k < idx.length; k += 3) {
    final i = idx[k];
    final c = Vector3.zero();
    for (var j = 0; j < 3; j++) {
      final v = idx[k + j];
      c.add(Vector3(p[v * 3], p[v * 3 + 1], p[v * 3 + 2]));
    }
    c.scale(1 / 3);
    final nn = Vector3(n[i * 3], n[i * 3 + 1], n[i * 3 + 2]);
    if (nn.dot(c - center) > 0) good++;
  }
  return good / (idx.length / 3);
}

void main() {
  test('tronco y guijarro con las caras hacia afuera (recursos.md §5)', () {
    expect(_outward(ResourceMeshes.log(), Vector3.zero()), 1);
    final peb = ResourceMeshes.pebble();
    expect(_outward(peb, Vector3(0, 0.015, 0)), 1);
    expect(_outward(ResourceMeshes.flame(), Vector3(0, 0.1, 0)), 1);
  });

  test('cada objeto tiene malla', () {
    for (final d in Items.all) {
      expect(ResourceMeshes.item(d.id).triangleCount, greaterThan(0),
          reason: d.id);
    }
    expect(ResourceMeshes.campfire().triangleCount, greaterThan(50));
    expect(ResourceMeshes.bed().triangleCount, greaterThan(20));
  });
}
