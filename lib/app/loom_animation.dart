import 'dart:math' as math;

/// La animación del telar de la pantalla de carga (`mundos.md` §8): siete
/// hilos que ondulan de borde a borde de la ventana y una lanzadera que
/// los cruza. La misma fórmula la usa el runner de Windows
/// (`windows/runner/loading_window.cpp`, `Paint`) y la carga de Flutter
/// del cambio de mundo ([LoadingScreen]); si se cambia aquí, se cambia
/// allá.
///
/// Dart puro: todo en fracciones del ancho y del alto de la ventana.
abstract final class LoomAnimation {
  /// Cuántos hilos.
  static const threads = 7;

  /// Altura del hilo del medio (fracción del alto).
  static const centerY = 0.56;

  /// Separación entre hilos y amplitud de la onda (fracción del alto).
  static const gap = 0.022, amplitude = 0.03;

  /// Ondas a lo ancho de la ventana (antes 1,6 en el 76 % del ancho: el
  /// mismo largo de onda, ahora en el ancho entero).
  static const waves = 2.1;

  /// Cuánto se mueve la onda en los bordes (0: quieta, 1: como en el
  /// medio). Los hilos llegan al borde y ahí todavía ondulan.
  static const edgeFloor = 0.35;

  /// Hasta dónde llega la lanzadera (fracción del ancho desde cada borde).
  static const shuttleMargin = 0.03;

  /// Fracción del ancho de la ventana que ocupan los hilos.
  static const span = (0.0, 1.0);

  static double _edge(double u) =>
      edgeFloor +
      (1 - edgeFloor) * math.pow(math.sin(math.pi * u), 0.7).toDouble();

  static double _phase(int i, double t) => i * 0.9 + t * (0.9 + 0.12 * i);

  /// La x del punto [u] (0..1) de un hilo, en fracción del ancho.
  static double x(double u) => span.$1 + (span.$2 - span.$1) * u;

  /// La y del hilo [i] en [u] (0..1) al tiempo [t] (s), en fracción del
  /// alto.
  static double y(int i, double u, double t) =>
      centerY +
      (i - (threads - 1) / 2) * gap +
      amplitude * _edge(u) * math.sin(u * 2 * math.pi * waves + _phase(i, t));

  /// Dónde está la lanzadera (u del hilo del medio) al tiempo [t].
  static double shuttleU(double t) =>
      0.5 + (0.5 - shuttleMargin) * math.sin(t * 1.3);

  /// Transparencia (0..255) del hilo [i].
  static int alpha(int i) => 90 + 20 * (i % 3);
}
