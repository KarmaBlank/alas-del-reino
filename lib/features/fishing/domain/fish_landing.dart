import 'dart:math' as math;

/// El pez sacado que vuela a la cámara (`pesca_y_cocina.md` §4.2.5):
/// sale del agua en parábola, se queda un momento coleteando delante de
/// la vista y se desvanece. Solo tiempos y curva; la vista pone los
/// puntos.
abstract final class FishLanding {
  /// Vuelo, quieto a la vista y desvanecerse (s).
  static const flySec = 0.7, holdSec = 1.3, fadeSec = 0.3;

  /// Alto del arco (u) y dónde queda: delante de la cámara y un poco
  /// abajo del centro.
  static const arcHeight = 0.5, ahead = 0.45, below = 0.08;

  static const totalSec = flySec + holdSec + fadeSec;

  /// Avance del vuelo 0–1 a los [t] s (suave al llegar).
  static double travel(double t) {
    final x = (t / flySec).clamp(0.0, 1.0);
    return 1 - (1 - x) * (1 - x);
  }

  /// Altura extra del arco (u) a los [t] s: 0 al salir y al llegar.
  static double lift(double t) {
    final x = (t / flySec).clamp(0.0, 1.0);
    return 4 * arcHeight * x * (1 - x);
  }

  /// Opacidad 0–1: entero hasta que empieza a desvanecerse.
  static double alpha(double t) {
    if (t <= flySec + holdSec) return 1;
    return (1 - (t - flySec - holdSec) / fadeSec).clamp(0.0, 1.0);
  }

  /// Giro del pez en el aire (rad) y su coleteo quieto.
  static double spin(double t) =>
      t < flySec ? 2 * math.pi * 1.5 * travel(t) : 0;

  static bool done(double t) => t >= totalSec;

  /// Brillo del cuerpo y la panza del pez a la vista (§4.2.8): más claro
  /// que bajo el agua, para que no se lea como piedra.
  static const shade = 1.3;
}
