import 'dart:math' as math;

/// El paso del viajero a pie (`flight.md` «Correr no es caminar rápido»,
/// dueño 2026-12-09). Correr no es caminar con pasos más rápidos: la
/// rapidez sale de una **zancada más larga** con fase en el aire, y la
/// cadencia sube poco (con el doble de rapidez, +20–30 %). Lo usan el
/// dibujo (`traveler_model.dart`) y las pisadas (`audio.md` §10.2): una
/// pisada por apoyo, siempre con la misma fase. Dart puro.
abstract final class Gait {
  /// Rapidez de caminar (u/s), donde termina la parte lineal.
  static const walkSpeed = 2.2;

  /// Ciclos de zancada por segundo (dos pasos por ciclo). Hasta caminar,
  /// como antes (0,6 + 0,5·rapidez: 1,7 a 2,2 u/s); más rápido, crece
  /// con la potencia 0,32 de la rapidez: al doble, × 1,25.
  static double cycles(double speed) {
    final v = speed.abs();
    if (v <= walkSpeed) return 0.6 + 0.5 * v;
    return (0.6 + 0.5 * walkSpeed) * math.pow(v / walkSpeed, 0.32);
  }

  /// Largo de un paso (u): lo que avanza entre dos apoyos.
  static double stepLength(double speed) {
    final c = cycles(speed);
    return c <= 0 ? 0 : speed.abs() / (2 * c);
  }

  /// Amplitud de la zancada (rad, muslo adelante y atrás) según el largo
  /// del paso: 0,45 caminando (0,65 u), hasta 0,95 corriendo.
  static double swing(double speed) =>
      (0.45 * stepLength(speed) / stepLength(walkSpeed)).clamp(0.0, 0.95);

  /// Parte del ciclo con los dos pies en el aire (0 caminando, ~0,3
  /// corriendo a 4,2): sube y baja el cuerpo en el vuelo.
  static double flight(double speed) =>
      (0.3 * (speed.abs() - walkSpeed) / 2).clamp(0.0, 0.3);
}
