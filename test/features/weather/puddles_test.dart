import 'dart:math' as math;

import 'package:alas_del_reino/features/planet/data/terrain_patch_builder.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/weather/domain/puddles.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  double m({double dip = 0.05, double flat = 1, double h = 5, double x = 0}) =>
      Puddles.mask(
          dip: dip,
          cell: 0.6,
          flatness: flat,
          height: h,
          x: x,
          y: 12500,
          z: 0,
          seed: 1);

  test('sin charcos en pendientes ni bajo el agua', () {
    expect(m(flat: 0.9), 0);
    expect(m(h: 0.1), 0);
  });

  test('los hoyos juntan más agua que las lomas', () {
    var hole = 0.0, hill = 0.0;
    for (var i = 0; i < 200; i++) {
      hole += m(dip: 0.03, x: i * 1.3);
      hill += m(dip: -0.03, x: i * 1.3);
    }
    expect(hole, greaterThan(hill * 2));
  });

  test('ida y vuelta por el alfa, y el alfa sigue siendo «terreno»', () {
    for (final v in [0.0, 0.3, 1.0]) {
      final a = Puddles.encode(v);
      expect(a, greaterThan(0.8));
      expect(Puddles.decode(a), closeTo(v, 1e-9));
    }
  });

  test('seco nunca hay charco; empapado, en los hoyos', () {
    expect(Puddles.wetAt(1, 0), isFalse);
    expect(Puddles.wetAt(0.5, 1), isTrue);
    expect(Puddles.wetAt(0.0, 1), isFalse);
  });

  test('los parches traen la máscara en el alfa (y algunos charcos)', () {
    final sampler = TerrainSampler(const PlanetConfig(seed: 42));
    var puddled = 0, land = 0;
    // Parches finos (nivel 10) repartidos por una cara.
    final rnd = math.Random(3);
    for (var k = 0; k < 40; k++) {
      final key = PatchKey(rnd.nextInt(6), 10, rnd.nextInt(1024),
          rnd.nextInt(1024));
      final mesh = buildTerrainPatch(sampler, key, 16);
      for (var v = 0; v < mesh.vertexCount; v++) {
        final a = mesh.colors[v * 4 + 3];
        expect(a, inInclusiveRange(1 - Puddles.alphaRange - 1e-6, 1.0));
        final x = mesh.positions[v * 3], y = mesh.positions[v * 3 + 1];
        final z = mesh.positions[v * 3 + 2];
        if (math.sqrt(x * x + y * y + z * z) > 12500.5) land++;
        if (Puddles.decode(a) > 0.3) puddled++;
      }
    }
    // Semilla 42: ~5 % de los vértices de tierra con máscara > 0,3.
    expect(land, greaterThan(0));
    // Charcos sí, pero no todo el suelo.
    expect(puddled, greaterThan(0));
    expect(puddled, lessThan(land * 0.5));
  });
}
