/// El velo blanco con la cámara dentro de una nube (`clouds.md` §14). El
/// volumen de la nube lo dibuja el pase de nubes; el velo solo suaviza el
/// paisaje de atrás. Dart puro.
abstract final class CloudVeil {
  /// Ritmo del fundido (1/s): ~0,7 s para entrar o salir. Antes 5/s
  /// (0,2 s): cruzando bollos con huecos, la vista entera se tapaba y se
  /// destapaba.
  static const rate = 1.5;

  /// Densidad de la neblina con la nube suavizada [fog] (0..1+).
  /// Antes 0,002 + 0,01 × fog (≈ 0,012 dentro: a 100 u quedaba un 30 %
  /// del paisaje y a 300 u nada, un gris plano).
  static double density(double fog) => 0.0015 + 0.0035 * fog.clamp(0.0, 1.0);
}
