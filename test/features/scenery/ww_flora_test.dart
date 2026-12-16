import 'package:alas_del_reino/features/scenery/data/leaf_atlas.dart';
import 'package:alas_del_reino/features/scenery/data/mesh_arrays.dart';
import 'package:alas_del_reino/features/scenery/data/ww_flora.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  // vegetacion_matematica.md §3.15: prototipo WW, cientos de triángulos.
  test('WW: presupuesto de triángulos', () {
    final p = buildWwPine(1, height: 10);
    final o = buildWwOak(1, height: 7);
    final b = buildWwBush(1, height: 0.9);
    expect(p.lod0.triangleCount, lessThanOrEqualTo(1300));
    expect(p.lod1.triangleCount, lessThan(p.lod0.triangleCount));
    expect(o.lod0.triangleCount, lessThanOrEqualTo(1000));
    expect(o.lod1.triangleCount, lessThan(o.lod0.triangleCount));
    expect(b.lod0.triangleCount, lessThanOrEqualTo(300));
  });

  test('WW: la cuchilla es una punta (SDF negativo adentro, cero en la punta)', () {
    final k = (b: Vector2(0, 0), angle: 0.0, length: 100.0, width: 10.0, bend: 0.0);
    expect(wwBladeSdf(k, 22, 0).$1, lessThan(-9));
    expect(wwBladeSdf(k, 99.5, 0).$1, closeTo(0, 1));
    expect(wwBladeSdf(k, 50, 20).$1, greaterThan(0));
  });

  test('WW: el pino usa frondas del atlas WW y las copas, matas que miran a la cámara', () {
    final p = buildWwPine(2, height: 10).lod0;
    final o = buildWwOak(2, height: 7).lod0;
    var fronds = 0, clumps = 0;
    for (var i = 0; i < p.vertexCount; i++) {
      if ((p.colors[i * 4 + 3] - SurfaceMark.frondCard).abs() < 1e-3) fronds++;
    }
    for (var i = 0; i < o.vertexCount; i++) {
      if (isBillboardMark(o.colors[i * 4 + 3])) clumps++;
    }
    expect(fronds, greaterThan(500));
    expect(clumps, greaterThan(300));
    expect(wwAtlas.frondVariants, 4);
  });
}
