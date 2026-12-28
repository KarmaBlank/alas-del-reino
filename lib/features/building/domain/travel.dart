import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Un lugar al que se puede viajar (`construccion.md` §7).
class TravelSpot {
  const TravelSpot(this.key, this.name, this.position, {this.shrine = false});

  /// `f:id` para fogatas, `s:id` para santuarios.
  final String key;
  final String name;
  final Vector3 position;
  final bool shrine;
}

/// El costo y las reglas del viaje rápido (§9.8 del paraguas).
abstract final class TravelRules {
  /// Distancia sobre la superficie que paga un cristal (u).
  static const perCrystal = 10000.0;

  /// A esto de un santuario despierto se puede salir de viaje.
  static const shrineReach = 6.0;

  static const crystal = 'cristal_viaje';

  /// Distancia sobre la superficie entre [a] y [b] (arco al radio medio).
  static double surfaceDistance(Vector3 a, Vector3 b) {
    final ra = a.length, rb = b.length;
    if (ra < 1e-9 || rb < 1e-9) return a.distanceTo(b);
    final cos = (a.dot(b) / (ra * rb)).clamp(-1.0, 1.0);
    return math.acos(cos) * (ra + rb) / 2;
  }

  /// Cristales para ir de [from] a [spot]: a un santuario, gratis; a una
  /// fogata, lo que cueste el camino.
  static int costTo(Vector3 from, TravelSpot spot) =>
      spot.shrine ? 0 : cost(from, spot.position);

  /// Cristales para ir de [from] a [to]: uno por cada 10 000 u, mínimo 1.
  static int cost(Vector3 from, Vector3 to) =>
      math.max(1, (surfaceDistance(from, to) / perCrystal).ceil());

  /// Los destinos, sin el lugar de donde se sale (a menos de 3 u), del más
  /// cercano al más lejano.
  static List<TravelSpot> destinations(Vector3 from, Iterable<TravelSpot> all) {
    final out = [
      for (final s in all)
        if (s.position.distanceTo(from) > 3) s,
    ]..sort((a, b) => a.position
        .distanceTo(from)
        .compareTo(b.position.distanceTo(from)));
    return out;
  }
}
