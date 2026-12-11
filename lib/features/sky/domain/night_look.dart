/// Lo oscura que es la noche (`lighting.md`, «Noche más oscura»).
///
/// La luz de la luna casi no movía el prado: lo aclaraban la exposición
/// de noche y el relleno del cielo. Con la luna alta, la exposición queda
/// en [exposureKeep] de la de siempre; la luz de la luna, en
/// [moonIntensity]. Lo oscuro sigue azul, nunca negro, y el charco de la
/// antorcha destaca.
abstract final class NightLook {
  /// Intensidad de la luz de la luna (antes 1,7 y 0,85).
  static const moonIntensity = 0.4;

  /// Cuánto queda de la exposición con la luna alta.
  static const exposureKeep = 0.5;

  /// Factor de la exposición para [moonlight] (0 de día y en el
  /// crepúsculo, 1 con la luna alta): baja de a poco, sin salto.
  static double exposureScale(double moonlight, {double keep = exposureKeep}) =>
      1 - (1 - keep) * moonlight.clamp(0.0, 1.0);
}
