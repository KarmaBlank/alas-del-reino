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

  /// El mar, un río o un lago.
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

  /// El aviso para el balde [full] mirando [aim].
  static String hint({required bool full, required BucketAim aim}) {
    if (!full) {
      return switch (aim) {
        BucketAim.cellWater ||
        BucketAim.naturalWater =>
          'Clic  Llenar el balde',
        BucketAim.fewWater => 'Hay muy poca agua para llenarlo',
        BucketAim.farWater => 'Acércate al agua para llenar el balde',
        _ => 'Balde vacío: mira el agua de cerca para llenarlo',
      };
    }
    return switch (aim) {
      BucketAim.crops => 'Clic  Regar la huerta con el balde',
      BucketAim.naturalWater => 'Clic  Vaciar el balde en el agua',
      BucketAim.cellWater ||
      BucketAim.fewWater ||
      BucketAim.ground =>
        'Clic  Vaciar el balde aquí',
      _ => 'Balde lleno: mira el suelo para vaciarlo o la huerta para regar',
    };
  }
}
