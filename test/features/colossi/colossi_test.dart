import 'dart:math' as math;

import 'package:alas_del_reino/features/colossi/domain/colossus_pathfinder.dart';
import 'package:alas_del_reino/features/colossi/domain/protected_zones.dart';
import 'package:alas_del_reino/features/colossi/domain/terrain_cost_map.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/atlas_builder.dart';
import 'package:alas_del_reino/features/villages/domain/village_planner.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `colosales.md` §6.
void main() {
  final maps = <int, TerrainCostMap>{};
  TerrainCostMap mapFor(int seed) => maps.putIfAbsent(seed, () {
    var config = PlanetConfig(seed: seed);
    final atlas = AtlasBuilder.build(config);
    config = config.withAtlas(atlas);
    final sw = Stopwatch()..start();
    final villages = VillagePlanner.build(config);
    final zones = [
      ...ProtectedZones.fromAtlas(atlas),
      ...ProtectedZones.fromVillages(villages),
    ];
    final map = TerrainCostMap.build(config, zones: zones);
    // ignore: avoid_print
    print(
      'semilla $seed: mapa ${sw.elapsedMilliseconds} ms '
      '(con aldeas), ${zones.length} zonas, '
      '${map.corridors.length} corredores',
    );
    return map;
  });

  final gait = ColossusGait.land(40);

  /// Revisa cada tramo cada media celda.
  void expectWalkable(
    TerrainCostMap map,
    ColossusRoute r,
    ColossusGait g, {
    Set<int> blocked = const {},
  }) {
    int? prev;
    for (var d = 0.0; d <= r.length; d += map.cellSize * 0.5) {
      final p = r.at(d);
      final c = map.cellOf(p.x, p.y, p.z);
      expect(
        map.standable(c, g, blocked),
        isTrue,
        reason: 'celda $c (${map.kindOf(c)}) a $d u',
      );
      if (prev != null && prev != c && !g.sea) {
        final slope =
            (map.heights[c] - map.heights[prev]).abs() / map.distance(prev, c);
        expect(slope, lessThanOrEqualTo(g.maxSlope + 1e-6));
      }
      prev = c;
    }
  }

  test('misma semilla, mismo mapa', () {
    final a = mapFor(42);
    final b = TerrainCostMap.build(
      const PlanetConfig(seed: 42)
          .withAtlas(AtlasBuilder.build(const PlanetConfig(seed: 42))),
    );
    expect(b.heights, a.heights);
    expect(b.kinds, a.kinds);
    expect(b.continents, a.continents);
  });

  test('corredor ancho por continente: ≥ 1500 u (grandes), ≥ 1000 u '
      '(medianos)', () {
    for (final seed in [1, 2, 42, 99, 1234]) {
      final map = mapFor(seed);
      final land = <int, int>{};
      for (var c = 0; c < map.cellCount; c++) {
        if (map.kinds[c] == CellKind.land.index) {
          land[map.continents[c]] = (land[map.continents[c]] ?? 0) + 1;
        }
      }
      for (final e in land.entries) {
        if (e.value < 800) continue;
        final corridor = map.corridors[e.key];
        final need = e.value >= 2000 ? 1500.0 : 1000.0;
        expect(corridor, isNotNull, reason: 'semilla $seed cont. ${e.key}');
        expect(
          corridor!.length,
          greaterThanOrEqualTo(need),
          reason: 'semilla $seed cont. ${e.key} (${e.value} celdas)',
        );
      }
    }
  });

  test(
    'rutas: sin agua, sin zonas, sin pendientes de más; una base desvía',
    () {
      final map = mapFor(42);
      final finder = ColossusPathfinder(map, seed: 42);
      final corridor = map.corridors.values.reduce(
        (a, b) => a.length > b.length ? a : b,
      );
      final from = map.direction(corridor.a), to = map.direction(corridor.b);
      final sw = Stopwatch()..start();
      final route = finder.findPath(from, to, gait);
      final ms = sw.elapsedMicroseconds / 1000;
      expect(route, isNotNull);
      expectWalkable(map, route!, gait);
      // ignore: avoid_print
      print(
        'ruta ${route.length.round()} u, ${route.points.length} puntos, '
        '$ms ms',
      );
      expect(ms, lessThan(30));

      // Una base en medio del camino: la ruta la rodea.
      final mid = route.at(route.length / 2);
      final base = ProtectedZone.at(mid, 300);
      final around = finder.findPath(from, to, gait, extraZones: [base]);
      expect(around, isNotNull);
      final blocked = finder.blockedBy([base]);
      expectWalkable(map, around!, gait, blocked: blocked);
      expect(around.length, greaterThan(route.length));
    },
  );

  test('colosal de mar: solo agua honda', () {
    final map = mapFor(42);
    final finder = ColossusPathfinder(map, seed: 42);
    final deep = [
      for (var c = 0; c < map.cellCount; c += 97)
        if (map.kinds[c] == CellKind.deep.index) c,
    ];
    // Del primer mar hondo a otro a 4–8 km por el mismo océano.
    ColossusRoute? route;
    for (final a in deep.take(20)) {
      for (final b in deep) {
        final d = map.distance(a, b);
        if (d < 4000 || d > 8000) continue;
        route = finder.findPath(
          map.direction(a),
          map.direction(b),
          ColossusGait.ocean,
        );
        if (route != null) break;
      }
      if (route != null) break;
    }
    expect(route, isNotNull);
    expectWalkable(map, route!, ColossusGait.ocean);
  });

  test('se ve pronto: W a 1–3 km, aparece a ≥ 4 km, llega en 10–20 min', () {
    final start = TerrainSampler.startDirection;
    for (final seed in [1, 2, 42, 99, 1234]) {
      final map = mapFor(seed);
      final finder = ColossusPathfinder(map, seed: seed);
      final sw = Stopwatch()..start();
      final route = finder.firstSighting(start, gait);
      final ms = sw.elapsedMilliseconds;
      expect(route, isNotNull, reason: 'semilla $seed');
      expectWalkable(map, route!, gait);
      double distTo(Vector3 p) =>
          math.acos(p.dot(start.normalized()).clamp(-1.0, 1.0)) *
          map.planetRadius;
      final w = route.at(route.sightingDistance);
      final minutes = route.sightingDistance / 3 / 60;
      // ignore: avoid_print
      print(
        'semilla $seed: aparece a ${distTo(route.points.first).round()} u, '
        'pasa a ${distTo(w).round()} u a los ${minutes.toStringAsFixed(1)} '
        'min, ruta ${route.length.round()} u ($ms ms)',
      );
      expect(distTo(route.points.first), greaterThanOrEqualTo(4000));
      expect(distTo(w), inInclusiveRange(1000, 3000 + map.cellSize));
      expect(minutes, inInclusiveRange(10, 20));
      // Y si el jugador se va: se acerca a donde está.
      final there = finder.approach(route.at(route.length), start, gait);
      if (there != null) expectWalkable(map, there, gait);
    }
  });
}
