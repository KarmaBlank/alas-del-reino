import 'package:alas_del_reino/features/mount/data/bird_mesh.dart';
import 'package:alas_del_reino/features/mount/domain/bird_genome.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('la misma semilla da la misma ave', () {
    final a = BirdGenome.fromSeed(42), b = BirdGenome.fromSeed(42);
    expect(a.size, b.size);
    expect(a.palette.name, b.palette.name);
    expect(a.tail, b.tail);
    expect(a.wingLength, b.wingLength);
  });

  test('toda ave alcanza para montarla y hay variedad', () {
    final palettes = <String>{};
    final sizes = <double>[];
    for (var seed = 0; seed < 300; seed++) {
      final g = BirdGenome.fromSeed(seed);
      // Cuerpo de al menos 2,5 veces el viajero (~0,28 u): cabe agachado.
      expect(BirdGenome.bodyLength * g.size, greaterThanOrEqualTo(0.68));
      expect(g.wingspan, greaterThan(2.0));
      expect(g.saddleHeight, greaterThan(0.22));
      palettes.add(g.palette.name);
      sizes.add(g.size);
    }
    expect(palettes.length, birdPalettes.length);
    sizes.sort();
    expect(sizes.last - sizes.first, greaterThan(0.35));
  });

  test('la malla del ave se arma igual y con un presupuesto de triángulos', () {
    for (final seed in [1, 7, 99]) {
      final g = BirdGenome.fromSeed(seed);
      final a = BirdMesh(g), b = BirdMesh(g);
      final parts = [
        a.body, a.neck, a.head, a.tail, ...a.arms, ...a.hands, ...a.legs,
      ];
      var triangles = 0;
      for (final p in parts) {
        triangles += p.main.triangleCount + p.glow.triangleCount;
      }
      expect(triangles, inInclusiveRange(800, 6000), reason: 'semilla $seed');
      expect(a.arms[1].main.positions, b.arms[1].main.positions);
      // Ala derecha hacia +x, izquierda hacia −x.
      expect(a.arms[1].main.bounds.max.x, greaterThan(0.5));
      expect(a.arms[0].main.bounds.min.x, lessThan(-0.5));
    }
  });
}
