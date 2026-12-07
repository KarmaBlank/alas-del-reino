import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/planet_config.dart';
import 'colossus_kinds.dart';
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
    int leg, {
    ColossusGait? gait,
  }) {
    final g = gait ?? ColossusPlan.gait;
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
        if (!map.standable(c, g)) continue;
        final d = map.distance(here, c);
        if (d > 2000 && d < 8000) candidates.add(c);
      }
    }
    // Unos intentos: un destino puede quedar encerrado.
    for (var t = 0; t < 6 && candidates.isNotEmpty; t++) {
      final c = candidates[rng.nextInt(candidates.length)];
      final route = finder.findPath(from, map.direction(c), g);
      if (route != null && route.length > 500) return route;
    }
    return null;
  }

  /// Cuántos colosales hay además de la tortuga (§9.4).
  static const othersMax = 2;

  /// Las especies de los otros continentes, en orden.
  static const otherKinds = [ColossusKind.escarcha, ColossusKind.arboleda];

  /// Los colosales de los otros continentes (§9.4): en los corredores más
  /// largos de continentes que no son [startContinent], uno por
  /// continente, hasta [othersMax]. Cada uno camina de una punta de su
  /// corredor a la otra (después, [next]). Determinista.
  static List<(ColossusKind, ColossusRoute)> others(
    TerrainCostMap map,
    int seed,
    int startContinent,
  ) {
    final corridors =
        map.corridors.values
            .where((c) => c.continent != startContinent)
            .toList()
          ..sort((a, b) {
            final d = b.length.compareTo(a.length);
            return d != 0 ? d : a.continent.compareTo(b.continent);
          });
    final finder = ColossusPathfinder(map, seed: seed);
    final out = <(ColossusKind, ColossusRoute)>[];
    for (final c in corridors) {
      if (out.length >= othersMax) break;
      final kind = otherKinds[out.length];
      final route = finder.findPath(
        map.direction(c.a),
        map.direction(c.b),
        ColossusGait.land(kind.height),
      );
      if (route != null && route.length > 500) out.add((kind, route));
    }
    return out;
  }

  /// La tortuga y los demás en un solo isolate (~1 s).
  static (TerrainCostMap, ColossusRoute?, List<(ColossusKind, ColossusRoute)>)
  all(PlanetConfig config, List<ProtectedZone> zones, Vector3 viewer) {
    final (map, first) = ColossusPlan.first(config, zones, viewer);
    final start = map.continents[map.cellOf(viewer.x, viewer.y, viewer.z)];
    return (map, first, others(map, config.seed, start));
  }
}
