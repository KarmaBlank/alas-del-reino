/// Lo que mira el balde (`water.md` §12.4).
enum BucketAim {
  /// Nada a la vista (cielo, muy lejos).
  none,

  /// Agua, pero más lejos que el alcance.
  farWater,

  /// Agua de celdas con menos de `LiquidItems.minTake`.
  fewWater,

  /// Agua de celdas que alcanza para llenarlo.
  cellWater,

  /// El mar, un río o un lago (con el balde lleno, también más allá del
  /// alcance: se tira al agua desde la orilla).
  naturalWater,

  /// Suelo a tu alcance (con aire delante donde echarla).
  ground,

  /// Huerta arada a tu alcance (la riega el balde lleno, `granja.md`
  /// §4.4).
  crops,
}

/// Las pistas del balde (`water.md` §12.4): con el balde en la mano, el
/// aviso dice qué hace el clic según lo que miras. Así se descubre solo.
abstract final class BucketRules {
  /// Más allá del alcance, hasta aquí se mira el agua para decir
  /// «Acércate al agua» (u, desde el viajero).
  static const sightRange = 8.0;

  /// El cuadro que moja un balde volcado en la huerta (celdas por lado;
  /// la regadera moja 3 × 3 por carga).
  static const cropSide = 5;

  /// El aviso para el balde [full] mirando [aim]: solo la acción que hace
  /// el clic ahora, con su tecla; null si el clic no hace nada (`ui.md`
  /// R11, `water.md` §12.4).
  ///
  /// El lleno siempre se vacía: en el agua natural que miras (aunque esté
  /// lejos, desde la orilla), en el suelo a tu alcance o a tus pies.
  static String? hint({required bool full, required BucketAim aim}) {
    if (!full) {
      return switch (aim) {
        BucketAim.cellWater ||
        BucketAim.naturalWater =>
          'Clic  Llenar el balde',
        _ => null,
      };
    }
    return switch (aim) {
      BucketAim.crops => 'Clic  Regar la huerta con el balde',
      BucketAim.naturalWater => 'Clic  Vaciar el balde en el agua',
      _ => 'Clic  Vaciar el balde',
    };
  }
}
