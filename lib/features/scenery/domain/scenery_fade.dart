/// Fundidos de la escenografía v2 (`scenery_v2.md` §4): cuánto se ve de
/// cada nivel de detalle según la distancia a la cámara y la edad del
/// parche. `scenery.fmat` hace la misma cuenta en el vertex shader; esto
/// es la versión en Dart para probarla.
///
/// La cobertura sigue la regla de `lod_fade.glsl` del motor: 1 = entero,
/// (0, 1) = esa fracción de píxeles en un patrón fijo de pantalla, y un
/// valor negativo = el patrón **complementario** de |c|. Dos niveles con
/// coberturas w y −(1 − w) se reparten la pantalla sin huecos ni dobles.
library;

/// Distancias de los fundidos (en u, desde la cámara), calidad Media.
abstract final class SceneryFade {
  /// Piedras: LOD0 → LOD1 entre estas dos distancias.
  static const rockLodStart = 24.0;
  static const rockLodEnd = 30.0;

  /// Piedras chicas (< [bigRockWidth] de ancho): se van entre estas dos.
  static const smallRockOutStart = 100.0;
  static const smallRockOutEnd = 120.0;

  /// Peñones: se van antes del borde de los parches (620 u desde su
  /// centro; un parche mide ~77 u), así nunca se ven desaparecer de golpe.
  static const bigRockOutStart = 480.0;
  static const bigRockOutEnd = 560.0;

  /// Ancho desde el que una piedra cuenta como peñón.
  static const bigRockWidth = 1.8;

  /// Segundos que tarda en aparecer lo de un parche nuevo.
  static const entrySeconds = 0.5;

  /// 0 antes de [start], 1 después de [end], lineal entre medio.
  static double ramp(double x, double start, double end) =>
      ((x - start) / (end - start)).clamp(0.0, 1.0);

  /// Cobertura del nivel [lod] (0 o 1) de una piedra a [distance] u, que
  /// se va entre [outStart] y [outEnd], nacida hace [age] segundos.
  static double rockCoverage({
    required int lod,
    required double distance,
    required double outStart,
    required double outEnd,
    double age = 1e9,
  }) {
    final entry = ramp(age, 0, entrySeconds);
    final w = 1 - ramp(distance, rockLodStart, rockLodEnd);
    double c;
    if (lod == 0) {
      c = w;
    } else if (w > 0) {
      c = -(1 - w);
    } else {
      c = 1 - ramp(distance, outStart, outEnd);
    }
    return c * entry;
  }

  /// Fracción de píxeles que se ven con la cobertura [c].
  static double visible(double c) => c.abs().clamp(0.0, 1.0);
}
