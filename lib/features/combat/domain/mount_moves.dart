import 'techniques.dart';

/// Lo que hace la montura cuando peleas montado (`combate.md` §9).
enum MountMove {
  /// Clic izquierdo: su técnica básica hacia delante.
  basic,

  /// Clic derecho: su segunda técnica (golpe a distancia o área).
  second,

  /// Q: la habilidad cargada (embestida si la sabe).
  charged,
}

/// Recargas y alcances de §9 (la carga de Q es la de §7.3).
abstract final class MountMoves {
  static const basicCooldown = 0.7, secondCooldown = 4.0;
  static const secondRange = 12.0, areaRadius = 3.0, chargeDistance = 6.0;
  static const chargedStagger = 1.5;

  /// Alcance del golpe básico montado (u desde el centro de la montura).
  static double basicReach(double size) => 1.6 + 0.8 * size;

  /// La técnica de [move] entre las que lleva ([loadout], en orden de
  /// aprendizaje). null si no sabe ninguna que sirva.
  static Technique? techniqueFor(MountMove move, List<Technique> loadout) {
    if (loadout.isEmpty) return null;
    Technique? kind(TechniqueKind k) {
      for (final t in loadout.reversed) {
        if (t.kind == k) return t;
      }
      return null;
    }

    return switch (move) {
      MountMove.basic => kind(TechniqueKind.basic) ?? loadout.first,
      MountMove.second =>
        kind(TechniqueKind.strike) ?? kind(TechniqueKind.area),
      MountMove.charged => strongest(loadout),
    };
  }

  /// La más fuerte que sepa (§7.3): embestida, área, golpe o la básica.
  static Technique? strongest(List<Technique> loadout) {
    for (final k in [
      TechniqueKind.charge,
      TechniqueKind.area,
      TechniqueKind.strike,
      TechniqueKind.basic,
    ]) {
      for (final t in loadout.reversed) {
        if (t.kind == k) return t;
      }
    }
    return loadout.isEmpty ? null : loadout.first;
  }

  /// Si el golpe es de área (todas las de alrededor).
  static bool isArea(Technique t) => t.kind == TechniqueKind.area;
}
