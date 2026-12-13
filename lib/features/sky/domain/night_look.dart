import 'package:vector_math/vector_math.dart';

/// Cómo se ve la noche (`lighting.md`, «Noche más oscura» y «Noche como
/// BotW»).
///
/// - 2026-12-09/11: la luz de la luna casi no movía el prado; lo aclaraban
///   la exposición de noche y el relleno del cielo. Con la luna alta, la
///   exposición baja a [exposureKeep] de la de siempre y la luz de la
///   luna queda en [moonIntensity].
/// - 2026-12-13 (el dueño: «la noche está un poco rara», con capturas de
///   referencia): salía azul marino arriba y negra abajo. Ahora es una
///   paleta fría y legible:
///   - cielo verde azulado (teal), más claro que el suelo, así lomas y
///     árboles se recortan contra él;
///   - luz de luna blanca fría, algo cian;
///   - relleno y rebote verde azulados, no azul marino;
///   - neblina azulada en lo lejano y lo bajo.
///   Lo oscuro sigue legible; el charco de la antorcha sigue destacando.
abstract final class NightLook {
  /// Intensidad de la luz de la luna (1,7 → 0,85 → 0,4 → 0,65).
  static const moonIntensity = 0.65;

  /// Cuánto queda de la exposición con la luna alta (0,5 → 0,62).
  static const exposureKeep = 0.62;

  /// Factor de la exposición para [moonlight] (0 de día y en el
  /// crepúsculo, 1 con la luna alta): baja de a poco, sin salto.
  static double exposureScale(double moonlight, {double keep = exposureKeep}) =>
      1 - (1 - keep) * moonlight.clamp(0.0, 1.0);

  /// El cielo de noche (lineal): arriba verde azulado oscuro, el horizonte
  /// teal más claro y lo de abajo entre los dos. Antes (0,012; 0,03;
  /// 0,085), (0,05; 0,09; 0,17) y (0,03; 0,05; 0,09): azul marino.
  static final skyZenith = Vector3(0.010, 0.040, 0.055);
  static final skyHorizon = Vector3(0.060, 0.150, 0.160);
  static final skyGround = Vector3(0.035, 0.080, 0.085);

  /// Color de la luz de la luna: blanco frío con algo de cian (antes
  /// (0,62; 0,74; 1): azul).
  static final moonColor = Vector3(0.66, 0.86, 0.94);

  /// Lo que no alumbra la luna: relleno del cielo y rebote del suelo,
  /// verde azulados (antes (0,042; 0,062; 0,13) y (0,015; 0,02; 0,03)).
  static final fill = Vector3(0.065, 0.14, 0.13);
  static final bounce = Vector3(0.03, 0.055, 0.045);

  /// Neblina de noche: color teal que se suma al del aire y densidad de
  /// más con la luna alta (los valles y lo lejano se pierden en azul
  /// verdoso, como en la referencia). La de día es 0,0007.
  static final hazeColor = Vector3(0.05, 0.12, 0.13);
  static const hazeDensity = 0.0009;

  /// Luminancia (para las pruebas: qué tan claro es un color).
  static double luma(Vector3 c) => 0.2126 * c.x + 0.7152 * c.y + 0.0722 * c.z;
}
