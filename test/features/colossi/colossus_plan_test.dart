import 'dart:math' as math;

import 'package:alas_del_reino/features/colossi/domain/colossus_plan.dart';
import 'package:alas_del_reino/features/colossi/domain/protected_zones.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/atlas_builder.dart';
import 'package:alas_del_reino/features/villages/domain/village_planner.dart';
import 'package:flutter_test/flutter_test.dart';

/// `colosales.md` §7.5: la tortuga de 200 u pasa a la vista del inicio.
void main() {
  test(
    'la tortuga pasa a 1–3 km del inicio en 10–20 min y sigue caminando',
    () {
      final start = TerrainSampler.startDirection.normalized();
      for (final seed in [1, 42, 1234]) {
        var config = PlanetConfig(seed: seed);
        config = config.withAtlas(AtlasBuilder.build(config));
        final zones = [
          ...ProtectedZones.fromAtlas(config.atlas!),
          ...ProtectedZones.fromVillages(VillagePlanner.build(config)),
        ];
        final (map, route) = ColossusPlan.first(config, zones, start);
        expect(route, isNotNull, reason: 'semilla $seed');
        double dist(v) =>
            math.acos(v.dot(start).clamp(-1.0, 1.0)) * map.planetRadius;
        final w = route!.at(route.sightingDistance);
        final minutes = route.sightingDistance / ColossusPlan.speed / 60;
        // ignore: avoid_print
        print(
          'semilla $seed: aparece a ${dist(route.points.first).round()} u, '
          'pasa a ${dist(w).round()} u a los ${minutes.toStringAsFixed(1)} min',
        );
        expect(dist(route.points.first), greaterThanOrEqualTo(3900));
        expect(dist(w), inInclusiveRange(1000, 3000));
        expect(minutes, inInclusiveRange(10, 20));
        final next = ColossusPlan.next(map, route.points.last, seed, 1);
        expect(next, isNotNull, reason: 'semilla $seed: la ruta siguiente');
        expect(
          next!.points.first.distanceTo(route.points.last) * map.planetRadius,
          lessThan(300),
        );
      }
    },
  );
}
