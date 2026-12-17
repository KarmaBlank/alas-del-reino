import 'dart:math';
import 'package:alas_del_reino/features/scenery/data/mesh_arrays.dart';
import 'package:alas_del_reino/features/scenery/data/plant_generator.dart';
import 'package:alas_del_reino/features/scenery/data/ww_flora.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  // vegetacion_matematica.md §3.15: el pino del juego, estilo Wind Waker.
  test('pino WW: presupuesto de triángulos y LOD1 más liviano', () {
    final p = buildPlant(PlantKind.pine, 1, 0);
    expect(p.lod0.triangleCount, lessThanOrEqualTo(1200));
    expect(p.lod1.triangleCount, lessThan(p.lod0.triangleCount * 0.6));
  }, skip: !wwPineInGame);

  test('pino WW: todo es fronda de cuchillas o corteza', () {
    final m = buildPlant(PlantKind.pine, 2, 1).lod0;
    var fronds = 0;
    for (var i = 0; i < m.vertexCount; i++) {
      final a = m.colors[i * 4 + 3];
      if ((a - SurfaceMark.frondCard).abs() < 1e-3) {
        fronds++;
      } else {
        expect(a, closeTo(SurfaceMark.bark, 1e-3));
      }
    }
    expect(fronds, greaterThan(400));
    expect(oakClumpAtlas.frondVariants, 4);
  }, skip: !wwPineInGame);

  test('cuchilla: SDF negativo adentro, cero en la punta, positivo afuera', () {
    final k = (b: Vector2(0, 0), angle: 0.0, length: 100.0, width: 10.0, bend: 0.0);
    expect(wwBladeSdf(k, 22, 0).$1, lessThan(-9));
    expect(wwBladeSdf(k, 99.5, 0).$1, closeTo(0, 1));
    expect(wwBladeSdf(k, 50, 20).$1, greaterThan(0));
  });

  test('las cuchillas de la fronda barren hacia la punta', () {
    for (final k in wwFrondBlades(256, math0())) {
      expect(k.angle.abs(), lessThan(0.7));
    }
  });
}

// Azar fijo para el test.
Random math0() => _Rng();

class _Rng implements Random {
  @override
  double nextDouble() => 0.5;
  @override
  int nextInt(int max) => 0;
  @override
  bool nextBool() => false;
}
