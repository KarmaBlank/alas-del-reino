import 'dart:math' as math;

import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/vegetation/data/grass_patch_builder.dart';
import 'package:alas_del_reino/features/vegetation/domain/grass_trail.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  const config = PlanetConfig(seed: 42);
  final sampler = TerrainSampler(config);
  final res = config.patchResolution;
  final level = config.maxLevel;

  // Un parche fino en medio de un prado, y otro en el mar.
  PatchKey find(bool Function(Biome) wanted) {
    final rng = math.Random(5);
    final n = 1 << level;
    while (true) {
      final k = PatchKey(rng.nextInt(6), level, rng.nextInt(n), rng.nextInt(n));
      final d = k.centerDirection;
      if (wanted(sampler.sample(d.x, d.y, d.z).biome)) return k;
    }
  }

  final meadow = find((b) => b == Biome.meadow);
  final sea = find((b) => b == Biome.deepSea);
  final mesh = buildGrassPatch(sampler, meadow, res);

  test('un prado tiene hierba tupida; el mar, nada', () {
    expect(mesh.indices.length ~/ 3, greaterThan(500));
    expect(buildGrassPatch(sampler, sea, res).isEmpty, isTrue);
  });

  test('cada brizna sale del suelo y crece hacia arriba', () {
    final p = mesh.positions;
    for (var v = 0; v < mesh.vertexCount; v++) {
      if (mesh.uvs[v * 2] != 0) continue; // solo las bases
      final x = p[v * 3], y = p[v * 3 + 1], z = p[v * 3 + 2];
      final r = math.sqrt(x * x + y * y + z * z);
      final ground =
          config.radius +
          sampler.elevation(x / r, y / r, z / r) * config.maxElevation;
      // Sobre el triángulo dibujado, que se aparta poco del relieve real.
      expect((r - ground).abs(), lessThan(0.3));
    }
    // Las puntas, más arriba que las bases de su brizna.
    for (var t = 0; t < mesh.indices.length; t += 6) {
      final base = mesh.indices[t], tip = mesh.indices[t + 2];
      if (mesh.uvs[base * 2] != 0) continue; // flores
      double len(int v) => math.sqrt(
        p[v * 3] * p[v * 3] + p[v * 3 + 1] * p[v * 3 + 1] +
            p[v * 3 + 2] * p[v * 3 + 2],
      );
      expect(len(tip), greaterThan(len(base) + 0.015));
    }
  });

  test('la misma semilla da la misma hierba', () {
    final again = buildGrassPatch(sampler, meadow, res);
    expect(again.positions, mesh.positions);
  });

  test('el rastro: solo sobre la hierba y se levanta solo', () {
    final trail = GrassTrail(recover: 1.2);
    trail.record(Vector3(0, 2500, 0), 0, touching: false);
    expect(trail.active(0).every((t) => t.w == 0), isTrue);
    trail.record(Vector3(0, 2500, 0), 0, touching: true);
    trail.record(Vector3(0.05, 2500, 0), 0.1, touching: true); // muy cerca
    expect(trail.active(0).where((t) => t.w > 0).length, 1);
    expect(trail.active(0).last.w, 1);
    expect(trail.active(0.6).last.w, closeTo(0.25, 1e-9));
    expect(trail.active(1.3).last.w, 0);
    expect(trail.active(0).length, trail.capacity);
  });
}
