import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/planet_config.dart';
import 'colossus_pathfinder.dart';
import 'colossus_walker.dart';
import 'terrain_cost_map.dart';

/// Las rutas de la tortuga colosal (`colosales.md` §7.1): la primera pasa
/// a la vista del jugador; después camina de un punto de corredor a otro
/// de su continente. Dart puro y determinista (semilla); las cuentas
/// largas van en un isolate.
abstract final class ColossusPlan {
  /// Cómo camina: de tierra, de [ColossusShape.height] de alto.
  static final gait = ColossusGait.land(ColossusShape.height);

  /// Rapidez de crucero (u/s), la de `firstSighting`.
  static const speed = 3.0;

  /// Arma el mapa de costo y la primera ruta, a la vista de [viewer]
  /// (dirección). ~1 s: en un isolate.
  static (TerrainCostMap, ColossusRoute?) first(
    PlanetConfig config,
    List<ProtectedZone> zones,
    Vector3 viewer,
  ) {
    final map = TerrainCostMap.build(config, zones: zones);
    final finder = ColossusPathfinder(map, seed: config.seed);
    return (map, finder.firstSighting(viewer, gait, speed: speed));
  }

  /// La ruta siguiente, desde [from] (dirección) hasta una celda al azar
  /// de un corredor de su continente a 2–8 km (o, si no hay, cualquier
  /// celda caminable a esa distancia). [leg]: cuántas rutas lleva (para
  /// que cada una sea distinta y la misma en cualquier máquina).
  static ColossusRoute? next(
    TerrainCostMap map,
    Vector3 from,
    int seed,
    int leg,
  ) {
    final rng = math.Random(seed * 7919 + leg * 104729);
    final finder = ColossusPathfinder(map, seed: seed);
    final here = map.cellOf(from.x, from.y, from.z);
    final continent = map.continents[here];
    final candidates = <int>[];
    final corridor = map.corridors[continent];
    if (corridor != null) {
      for (final c in corridor.cells) {
        final d = map.distance(here, c);
        if (d > 2000 && d < 8000) candidates.add(c);
      }
    }
    if (candidates.isEmpty) {
      for (var c = 0; c < map.cellCount; c++) {
        if (map.continents[c] != continent) continue;
        if (!map.standable(c, gait)) continue;
        final d = map.distance(here, c);
        if (d > 2000 && d < 8000) candidates.add(c);
      }
    }
    // Unos intentos: un destino puede quedar encerrado.
    for (var t = 0; t < 6 && candidates.isNotEmpty; t++) {
      final c = candidates[rng.nextInt(candidates.length)];
      final route = finder.findPath(from, map.direction(c), gait);
      if (route != null && route.length > 500) return route;
    }
    return null;
  }
}
