import 'package:vector_math/vector_math.dart';

import '../../flight/domain/flight_world.dart';
import '../../world/data/planet_flight_world.dart';
import '../domain/summon_spot.dart';

/// [SummonProbe] sobre el mundo del vuelo (`criaturas.md` §7.1.1): el
/// piso cuenta el lomo de un titán y los pedestales; el agua, el mar, los
/// lagos y la que pone el jugador.
class FlightSummonProbe implements SummonProbe {
  FlightSummonProbe(this.world);

  final FlightWorld world;

  @override
  double floor(Vector3 dir) {
    final f = world.floorRadius(dir);
    final w = world;
    if (w is PlanetFlightWorld) {
      final top = w.raised(dir);
      if (top != null && top > f) return top;
    }
    return f;
  }

  @override
  double? water(Vector3 dir) =>
      world.isWater(dir) ? world.surfaceRadius(dir) : null;

  @override
  bool blocked(Vector3 p, double r) => world.obstaclePush(p, r) != null;
}
