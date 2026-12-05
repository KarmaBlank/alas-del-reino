import 'package:alas_del_reino/features/mount/data/bird_mesh.dart';
import 'package:alas_del_reino/features/mount/domain/bird_genome.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('la misma semilla da la misma ave', () {
    final a = BirdGenome.fromSeed(42), b = BirdGenome.fromSeed(42);
    expect(a.size, b.size);
    expect(a.palette.name, b.palette.name);
    expect(a.tail, b.tail);
    expect(a.lineage, b.lineage);
    expect(a.ribbonCount, b.ribbonCount);
    expect(a.wingLength, b.wingLength);
  });

  test('toda ave alcanza para montarla y hay variedad', () {
    final palettes = <String>{};
    final lineages = <BirdLineage>{};
    final sizes = <double>[];
    for (var seed = 0; seed < 300; seed++) {
      final g = BirdGenome.fromSeed(seed);
      // Cuerpo de al menos 2,5 veces el viajero (~0,28 u): cabe agachado.
      expect(BirdGenome.bodyLength * g.size, greaterThanOrEqualTo(0.68));
      expect(g.wingspan, greaterThan(2.0));
      expect(g.saddleHeight, greaterThan(0.22));
      palettes.add(g.palette.name);
      lineages.add(g.lineage);
      // Cada linaje con su forma (§14.1).
      switch (g.lineage) {
        case BirdLineage.phoenix:
          expect(g.tail, TailStyle.ribbons);
          expect(g.ribbonCount, inInclusiveRange(3, 4));
        case BirdLineage.garuda:
          expect(g.crest, CrestStyle.crown);
        case BirdLineage.hamsa:
          expect(g.tail, TailStyle.curls);
        case BirdLineage.adarna:
          expect(g.tail, TailStyle.flames);
      }
      sizes.add(g.size);
    }
    expect(palettes.length, birdPalettes.length);
    expect(lineages.length, BirdLineage.values.length);
    sizes.sort();
    expect(sizes.last - sizes.first, greaterThan(0.35));
  });

  test('la malla del ave se arma igual y con un presupuesto de triángulos', () {
    for (final lineage in BirdLineage.values) {
      final seed = firstSeedOf(lineage);
      final g = BirdGenome.fromSeed(seed);
      final a = BirdMesh(g), b = BirdMesh(g);
      var triangles = 0;
      for (final p in a.allParts) {
        triangles += p.main.triangleCount + p.glow.triangleCount;
      }
      // Presupuesto de §14.4.
      expect(triangles, inInclusiveRange(1500, 9000), reason: lineage.name);
      expect(a.ribbons.length, g.ribbonCount);
      for (final chain in a.ribbons) {
        expect(chain.length, BirdMesh.ribbonSegments);
        // Cada tramo tiene malla (nada invisible).
        for (final part in chain) {
          expect(part.main.triangleCount + part.glow.triangleCount,
              greaterThan(0));
        }
      }
      expect(a.arms[1].main.positions, b.arms[1].main.positions);
      // Ala derecha hacia +x, izquierda hacia −x.
      expect(a.arms[1].main.bounds.max.x, greaterThan(0.5));
      expect(a.arms[0].main.bounds.min.x, lessThan(-0.5));
    }
  });
}
