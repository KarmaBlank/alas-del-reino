import 'dart:math' as math;

import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/resources/data/scenery_tree_source.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_objects.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_placement.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Nunca dos árboles en el mismo lugar ni encimados (`scenery_v2.md`
/// §2.3; dueño, 2026-12-18): se recorren bloques de parches con varias
/// semillas, también en las aristas y esquinas de las caras del cubo,
/// donde los parches vecinos son de otra cara y la celda es más chica.
void main() {
  // Lo mínimo entre dos troncos: 1,5 u, o el doble de la suma de sus
  // radios si son más gruesos.
  double minGap(SceneryObject a, SceneryObject b) =>
      math.max(1.5, 2 * (a.trunkRadius + b.trunkRadius));

  for (final seed in [42, 7, 99]) {
    test('semilla $seed: troncos separados, ids únicos, cada árbol es talable',
        () {
      final config = PlanetConfig(seed: seed);
      final sampler = TerrainSampler(config);
      final source = SceneryTreeSource(sampler);
      final r = config.radius;
      final rng = math.Random(seed);
      // Esquinas y aristas del cubo, y puntos al azar.
      final points = <Vector3>[
        Vector3(1, 1, 1),
        Vector3(-1, 1, -1),
        Vector3(1, 0, 1),
        Vector3(0, -1, 1),
        for (var i = 0; i < 10; i++)
          Vector3(rng.nextDouble() * 2 - 1, rng.nextDouble() * 2 - 1,
              rng.nextDouble() * 2 - 1),
      ];
      var trees = 0, pairs = 0;
      var closest = double.infinity;
      for (final dir in points) {
        final p = dir.normalized() * r;
        final keys = source.keysAround(p, 40).toList();
        final all = <SceneryObject>[];
        final ids = <int>{};
        for (final k in keys) {
          for (final o in sceneryObjects(sampler, k)) {
            if (o.kind != SceneryObjectKind.tree) continue;
            expect(ids.add(o.id), isTrue, reason: 'id ${o.id} repetido');
            // Lo que se dibuja se puede talar (el mismo id es su nodo).
            expect(nodeFromScenery(o)?.id, o.id);
            all.add(o);
          }
        }
        trees += all.length;
        for (var i = 0; i < all.length; i++) {
          for (var j = i + 1; j < all.length; j++) {
            final a = all[i], b = all[j];
            final d = a.base.distanceTo(b.base);
            if (d > 8) continue;
            pairs++;
            closest = math.min(closest, d);
            expect(d, greaterThanOrEqualTo(minGap(a, b)),
                reason: '${a.species!.name} ${a.id} y ${b.species!.name} '
                    '${b.id} a ${d.toStringAsFixed(3)} u');
          }
        }
      }
      expect(trees, greaterThan(300));
      expect(pairs, greaterThan(100));
      // ignore: avoid_print
      print('semilla $seed: $trees árboles, $pairs pares a < 8 u, '
          'el más cerca a ${closest.toStringAsFixed(2)} u');
    }, timeout: const Timeout(Duration(minutes: 5)));
  }

  test('de lejos y de cerca, los mismos árboles en el mismo lugar', () {
    const config = PlanetConfig(seed: 42);
    final sampler = TerrainSampler(config);
    final level = sceneryPatchLevel(config);
    final measures = measureAllPlants(config.seed);
    var checked = 0;
    for (final k in [
      PatchKey(0, level, 10, 12),
      PatchKey(2, level, 100, 100),
      PatchKey(4, level, 40, 70),
    ]) {
      final near = placeScenery(sampler, k, near: true, measures: measures);
      final far = placeScenery(sampler, k, near: false, measures: measures);
      // Las capas de detalle, medio, lejos y los impostores salen del
      // mismo reparto: ni un árbol de más ni corrido.
      expect(far.plantIds, near.plantIds);
      expect(far.plants, near.plants);
      checked += near.plantIds.length;
    }
    expect(checked, greaterThan(0));
  });
}
