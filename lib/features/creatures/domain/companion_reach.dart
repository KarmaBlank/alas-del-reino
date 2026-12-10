import 'creature_family.dart';
import 'creature_flight.dart';

/// Por dónde puede seguirte una compañera (`criaturas.md` §7.3.6).
enum CompanionMedium {
  /// Solo agua: peces, mantas, serpientes de bahía.
  water,

  /// Solo tierra: no cruza agua honda.
  land,

  /// Te sigue por donde vayas: anfibias y las que vuelan.
  any,
}

/// Si te vas por un medio que la compañera no puede seguir, vuelve a
/// descansar sola (`criaturas.md` §7.3.9). Dart puro.
abstract final class CompanionReach {
  /// Su radio de seguimiento (u): mientras estés más cerca, te espera en
  /// la orilla; más lejos, se guarda.
  static const restAfter = 40.0;

  static CompanionMedium mediumOf(SpeciesDef s) {
    if (s.aquatic || s.mount == MountKind.water) return CompanionMedium.water;
    if (s.mount == MountKind.amphibious ||
        s.mount == MountKind.air ||
        CreatureFlight.canFly(s)) {
      return CompanionMedium.any;
    }
    return CompanionMedium.land;
  }

  /// Si la compañera de [s] a [dist] u de ti se guarda sola: tú estás
  /// sobre agua ([overWater], nadando, buceando o volando encima) o sobre
  /// tierra, y ella no puede ir ahí.
  static bool rests(
    SpeciesDef s, {
    required bool overWater,
    required double dist,
  }) {
    if (dist <= restAfter) return false;
    return switch (mediumOf(s)) {
      CompanionMedium.water => !overWater,
      CompanionMedium.land => overWater,
      CompanionMedium.any => false,
    };
  }
}
