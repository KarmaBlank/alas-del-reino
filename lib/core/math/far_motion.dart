import 'dart:io';

/// Cada cuánto hay que volver a dibujar algo lejano que se mueve despacio
/// (`rendimiento.md` §10.19): el tiempo en que avanza un quinto de píxel.
/// Más seguido no se nota y cuesta lo mismo que lo cercano.
abstract final class FarMotion {
  /// Píxeles por radián de una pantalla 4K (la más exigente).
  static const _pixels = 2000.0;

  /// `ALAS_LEJOS_SIEMPRE=1`: en cada cuadro, para comparar.
  static bool always = Platform.environment['ALAS_LEJOS_SIEMPRE'] == '1';

  /// Segundos entre un dibujo y el siguiente, a [distance] u y [speed] u/s.
  static double period(double distance, double speed) =>
      always || speed <= 0 ? 0 : 0.2 * distance / (_pixels * speed);
}
