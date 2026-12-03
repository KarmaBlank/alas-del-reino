import 'dart:math' as math;

import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/terrain_spline.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  group('TerrainSpline', () {
    final flat = CubicSpline(0, [SplinePoint.v(0, 1), SplinePoint.v(1, 3)]);

    test('pasa por sus puntos y se queda entre ellos', () {
      expect(flat.at([0]), 1);
      expect(flat.at([1]), 3);
      expect(flat.at([0.5]), closeTo(2, 1e-9));
      for (var x = 0.0; x <= 1; x += 0.05) {
        expect(flat.at([x]), inInclusiveRange(1, 3));
      }
    });

    test('fuera del rango sigue la pendiente del extremo', () {
      final s = CubicSpline(0, [SplinePoint.v(0, 0, 2), SplinePoint.v(1, 1)]);
      expect(s.at([-1]), closeTo(-2, 1e-9));
      expect(s.at([2]), 1);
    });

    test('un punto puede ser otra curva sobre otro eje', () {
      final nested = CubicSpline(0, [
        SplinePoint.v(0, 0),
        SplinePoint(
          1,
          CubicSpline(1, [SplinePoint.v(0, 10), SplinePoint.v(1, 20)]),
        ),
      ]);
      expect(nested.at([1, 0]), 10);
      expect(nested.at([1, 1]), 20);
    });
  });

  group('Generador v2', () {
    const config = PlanetConfig(seed: 42);
    final sampler = TerrainSampler(config);

    // Puntos repartidos por toda la esfera (espiral de Fibonacci).
    final points = <Vector3>[];
    const n = 6000;
    final golden = math.pi * (3 - math.sqrt(5));
    for (var i = 0; i < n; i++) {
      final y = 1 - (i + 0.5) / n * 2;
      final r = math.sqrt(1 - y * y);
      points.add(
        Vector3(math.cos(golden * i) * r, y, math.sin(golden * i) * r),
      );
    }

    test('mitad tierra, mitad mar, y muchos biomas', () {
      var land = 0;
      final biomes = <Biome>{};
      for (final d in points) {
        final s = sampler.sample(d.x, d.y, d.z);
        expect(s.elevation, inInclusiveRange(-1, 1));
        if (s.elevation > 0) land++;
        biomes.add(s.biome);
      }
      expect(land / n, inExclusiveRange(0.35, 0.65));
      expect(
        biomes,
        containsAll([
          Biome.deepSea,
          Biome.shallowSea,
          Biome.meadow,
          Biome.forest,
          Biome.snow,
          Biome.coldForest,
          Biome.dryGrass,
        ]),
      );
    });

    test('hay cordilleras altas y llanuras', () {
      final heights = [
        for (final d in points) sampler.elevation(d.x, d.y, d.z),
      ].where((e) => e > 0).toList()..sort();
      // En unidades del mundo: cordilleras de más de 70, llanuras de < 6.
      final top = config.maxElevation;
      final high = heights.where((e) => e * top > 70).length / heights.length;
      final low = heights.where((e) => e * top < 6).length / heights.length;
      expect(high, inExclusiveRange(0.02, 0.3), reason: 'montañas');
      expect(low, greaterThan(0.3), reason: 'llanuras');
    });

    test('hay ríos: agua quieta tierra adentro', () {
      // Un río es agua (bajo el mar) cuya forma grande es tierra firme, en
      // el fondo de un valle (rareza cerca de cero).
      var rivers = 0;
      for (final d in points) {
        final c = sampler.climate(d.x, d.y, d.z);
        if (c.weirdness.abs() > 0.05) continue;
        final e = sampler.elevation(d.x, d.y, d.z);
        if (e < 0 && sampler.swell(d.x, d.y, d.z) == 0) rivers++;
      }
      expect(rivers, greaterThan(5));
    });

    test('determinista por semilla', () {
      final other = TerrainSampler(config);
      final different = TerrainSampler(config.copyWith(seed: 7));
      var differs = 0;
      for (final d in points.take(200)) {
        expect(
          other.elevation(d.x, d.y, d.z),
          sampler.elevation(d.x, d.y, d.z),
        );
        if (different.elevation(d.x, d.y, d.z) !=
            sampler.elevation(d.x, d.y, d.z)) {
          differs++;
        }
      }
      expect(differs, greaterThan(150));
    });

    test('una muestra completa tarda menos de 15 µs', () {
      // Calentar el JIT antes de medir.
      for (final d in points.take(1000)) {
        sampler.sample(d.x, d.y, d.z);
      }
      // Lo mejor de tres vueltas: con los demás tests corriendo en
      // paralelo, una sola medida sale ruidosa.
      var best = double.infinity;
      for (var run = 0; run < 3; run++) {
        final watch = Stopwatch()..start();
        for (final d in points) {
          sampler.sample(d.x, d.y, d.z);
        }
        watch.stop();
        best = best < watch.elapsedMicroseconds
            ? best
            : watch.elapsedMicroseconds.toDouble();
      }
      final perSample = best / n;
      // ignore: avoid_print
      print('muestra del generador: ${perSample.toStringAsFixed(2)} µs');
      expect(perSample, lessThan(15));
    });
  });
}
