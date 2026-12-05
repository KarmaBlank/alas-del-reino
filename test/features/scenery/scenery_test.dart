import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_builder.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  const config = PlanetConfig(seed: 42);
  final sampler = TerrainSampler(config);
  final level = config.maxLevel - 2;

  PatchKey find(bool Function(Biome) wanted) {
    final rng = math.Random(9);
    final n = 1 << level;
    while (true) {
      final k = PatchKey(rng.nextInt(6), level, rng.nextInt(n), rng.nextInt(n));
      final d = k.centerDirection;
      if (wanted(sampler.sample(d.x, d.y, d.z).biome)) return k;
    }
  }

  test('un bosque tiene árboles; el mar abierto, nada', () {
    final forest = buildScenery(sampler, find((b) => b == Biome.forest));
    expect(forest.indices.length ~/ 3, greaterThan(2000));
    final sea = buildScenery(sampler, find((b) => b == Biome.deepSea));
    expect(sea.isEmpty, isTrue);
  });

  test('la versión lejana es mucho más liviana', () {
    final k = find((b) => b == Biome.forest);
    final near = buildScenery(sampler, k);
    final far = buildScenery(sampler, k, far: true);
    expect(far.indices.length, lessThan(near.indices.length ~/ 3));
  });

  test('la misma semilla da el mismo paisaje', () {
    final k = find((b) => b == Biome.hills || b == Biome.meadow);
    expect(buildScenery(sampler, k).positions,
        buildScenery(sampler, k).positions);
  });

  test('todas las caras miran hacia afuera (no se ve el interior)', () {
    for (final far in [false, true]) {
      for (final m in [
        buildScenery(sampler, find((b) => b == Biome.forest), far: far),
        buildScenery(sampler, find((b) => b == Biome.hills), far: far),
      ]) {
        Vector3 at(Float32List l, int i) =>
            Vector3(l[i * 3], l[i * 3 + 1], l[i * 3 + 2]);
        var wrong = 0;
        final tris = m.indices.length ~/ 3;
        for (var t = 0; t < tris; t++) {
          final a = m.indices[t * 3], b = m.indices[t * 3 + 1],
              c = m.indices[t * 3 + 2];
          final pa = at(m.positions, a);
          final face = (at(m.positions, b) - pa).cross(at(m.positions, c) - pa);
          final n = at(m.normals, a) + at(m.normals, b) + at(m.normals, c);
          // Mismo sentido que el terreno: antihorario visto desde afuera.
          if (face.dot(n) <= 0) wrong++;
        }
        expect(wrong, lessThan(tris * 0.02), reason: 'far=$far');
      }
    }
  });

  test('lo cercano trae formas sólidas y frenan al viajero', () {
    final k = find((b) => b == Biome.forest);
    final near = buildScenery(sampler, k);
    expect(near.obstacles.length ~/ Obstacle.stride, greaterThan(50));
    expect(buildScenery(sampler, k, far: true).obstacles, isEmpty);

    final field = SceneryObstacles()..put(k, near.obstacles);
    // Justo en el centro de la primera forma: hay que salir.
    final c = Vector3(near.obstacles[0], near.obstacles[1], near.obstacles[2]);
    final push = field.push(c, 0.15);
    expect(push, isNotNull);
    expect(field.push(c + push!, 0.15)?.length ?? 0, lessThan(0.05));
    // Lejos de todo, nada.
    expect(field.push(c * 1.1, 0.15), isNull);
  });

  test('una roca achatada: se choca de lado, no por encima de su altura', () {
    final rock = Obstacle(Vector3(0, 0, 0), Vector3(0, 1, 0), 2, squash: 0.5);
    expect(rock.push(Vector3(1.9, 0, 0), 0.15), isNotNull);
    expect(rock.push(Vector3(0, 1.3, 0), 0.15), isNull); // arriba: 1 de alto
    expect(rock.push(Vector3(0, 0.9, 0), 0.15)!.y, greaterThan(0));
  });

  test('de cerca los árboles tienen hojas y ramas (tarjetas); lejos no', () {
    final k = find((b) => b == Biome.forest);
    final near = buildScenery(sampler, k);
    expect(near.leaves.cardCount, greaterThan(500));
    expect(buildScenery(sampler, k, far: true).leaves.isEmpty, isTrue);
    // Cada tarjeta trae uv de 0 a 1 y su tipo (0 pino, 1 hojas).
    expect(near.leaves.uvs.every((v) => v >= 0 && v <= 1), isTrue);
    final kinds = {
      for (var i = 3; i < near.leaves.colors.length; i += 4)
        near.leaves.colors[i],
    };
    expect(kinds.difference({0.0, 1.0}), isEmpty);
  });

  test('piedra y corteza van marcadas para el material', () {
    final m = buildScenery(sampler, find((b) => b == Biome.forest));
    final alphas = {for (var i = 3; i < m.colors.length; i += 4) m.colors[i]};
    expect(alphas.any((a) => (a - 0.3).abs() < 0.01), isTrue); // corteza
  });
}
