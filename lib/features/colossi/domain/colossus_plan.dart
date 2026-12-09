import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/planet_config.dart';
import 'colossus_kinds.dart';
import 'colossus_pathfinder.dart';
import 'colossus_walker.dart';
import 'terrain_cost_map.dart';
import 'titan_bond.dart';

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

  /// Los colosales de los otros continentes (§9.4, §11.1): en los
  /// corredores más largos de continentes que no son [startContinent], uno
  /// por continente, hasta [othersMax]. Si faltan, el que falta usa el
  /// siguiente corredor más largo de cualquier continente y, si ya se usó,
  /// lo camina al revés (de b hacia a). Cada uno camina de una punta de su
  /// corredor a la otra (después, [next]). Determinista.
  static List<(ColossusKind, ColossusRoute)> others(
    TerrainCostMap map,
    int seed,
    int startContinent,
  ) {
    int byLength(Corridor a, Corridor b) {
      final d = b.length.compareTo(a.length);
      return d != 0 ? d : a.continent.compareTo(b.continent);
    }

    final all = map.corridors.values.toList()..sort(byLength);
    final finder = ColossusPathfinder(map, seed: seed);
    final out = <(ColossusKind, ColossusRoute)>[];
    // Lo ya usado: (continente, al revés).
    final used = <(int, bool)>{};
    bool add(Corridor c, {required bool reverse}) {
      if (out.length >= othersMax || !used.add((c.continent, reverse))) {
        return false;
      }
      final kind = otherKinds[out.length];
      final route = finder.findPath(
        map.direction(reverse ? c.b : c.a),
        map.direction(reverse ? c.a : c.b),
        ColossusGait.land(kind.height),
      );
      if (route == null || route.length <= 500) {
        used.remove((c.continent, reverse));
        return false;
      }
      out.add((kind, route));
      return true;
    }

    // Primero, uno por cada otro continente.
    for (final c in all) {
      if (c.continent != startContinent) add(c, reverse: false);
    }
    // Faltan: cualquier corredor (también el de inicio), y después al revés.
    for (final c in all) {
      add(c, reverse: false);
    }
    for (final c in all) {
      add(c, reverse: true);
    }
    return out;
  }

  /// «Ir hacia donde miras» (§11.4): de [from] a la celda caminable más
  /// cercana a [target] (direcciones), a ≤ [TitanCourse.aimSlack] u de
  /// él. Null si no hay celda o camino.
  static ColossusRoute? toward(
    TerrainCostMap map,
    Vector3 from,
    Vector3 target,
    int seed,
    ColossusGait gait,
  ) {
    final t = target.normalized();
    final near = map.cellOf(t.x, t.y, t.z);
    // Desde la celda del punto, por vecinos, la primera que se puede pisar.
    final seen = {near};
    final queue = [near];
    int? best;
    for (var k = 0; k < queue.length && best == null; k++) {
      final c = queue[k];
      if (map.distanceTo(c, t.x, t.y, t.z) > TitanCourse.aimSlack) continue;
      if (map.standable(c, gait)) {
        best = c;
        break;
      }
      for (var m = 0; m < 8; m++) {
        final o = map.neighbors[c * 8 + m];
        if (o >= 0 && seen.add(o)) queue.add(o);
      }
    }
    if (best == null) return null;
    final finder = ColossusPathfinder(map, seed: seed);
    return finder.findPath(from, map.direction(best), gait);
  }

  /// Que lo vea pronto (§11.1): de [from] a 1–3 km de [viewer].
  static ColossusRoute? approach(
    TerrainCostMap map,
    Vector3 from,
    Vector3 viewer,
    int seed,
    ColossusGait gait,
  ) => ColossusPathfinder(map, seed: seed).approach(from, viewer, gait);

  /// La tortuga y los demás en un solo isolate (~1 s).
  static (TerrainCostMap, ColossusRoute?, List<(ColossusKind, ColossusRoute)>)
  all(PlanetConfig config, List<ProtectedZone> zones, Vector3 viewer) {
    final (map, first) = ColossusPlan.first(config, zones, viewer);
    final start = map.continents[map.cellOf(viewer.x, viewer.y, viewer.z)];
    return (map, first, others(map, config.seed, start));
  }
}
