import 'package:alas_del_reino/features/scenery/data/bush_geometry.dart';
import 'package:alas_del_reino/features/scenery/data/leaf_atlas.dart';
import 'package:alas_del_reino/features/scenery/data/mesh_arrays.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  // vegetacion_matematica.md §3.14: el arbusto de rosetas, barato.
  test('arbusto de rosetas: presupuesto y matas que miran a la cámara', () {
    final b = buildRosetteBush(1, height: 0.8);
    expect(b.lod0.triangleCount, lessThanOrEqualTo(300));
    expect(b.lod1.triangleCount, lessThanOrEqualTo(120));
    var cards = 0;
    for (var i = 0; i < b.lod0.vertexCount; i++) {
      final a = b.lod0.colors[i * 4 + 3];
      if ((a - SurfaceMark.cardLeaves).abs() < 1e-3) cards++;
    }
    expect(cards, greaterThan(100));
  });

  test('arbusto de rosetas: redondo visto de frente (como la referencia)', () {
    // La silueta: las matas abiertas hacia quien mira desde +z.
    final m = expandBillboards(buildRosetteBush(3, height: 1.0).lod0,
        Vector3(0, 0, 1), rosetteClumpAtlas.tiles);
    final b = (lod0: m,);
    var minY = 1e9, maxY = -1e9, maxR = 0.0;
    for (var i = 0; i < b.lod0.vertexCount; i++) {
      final p = b.lod0.position(i);
      minY = p.y < minY ? p.y : minY;
      maxY = p.y > maxY ? p.y : maxY;
      final r = p.x.abs();
      maxR = r > maxR ? r : maxR;
    }
    expect(2 * maxR / (maxY - minY), inInclusiveRange(1.0, 1.45));
  });
}
