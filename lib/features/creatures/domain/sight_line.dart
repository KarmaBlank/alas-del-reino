import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// ¿Te ve? Línea de vista entre los ojos de un animal y el jugador
/// (`criaturas.md` §5.2.1): la tapan el terreno (una loma) y los
/// obstáculos (árboles, rocas). Dart puro: el mundo llega como dos
/// funciones, así sirve para el Códice y para la fauna.
abstract final class SightLine {
  /// Separación entre muestras (u). Con menos, un tronco delgado se cuela.
  static const spacing = 0.6;

  /// Tope de muestras por consulta (lejos se espacian más).
  static const maxSamples = 24;

  /// Radio de la sonda contra obstáculos (u).
  static const probe = 0.12;

  /// true si algo tapa la vista de [eye] a [target]. [surfaceRadius]:
  /// radio del suelo en la dirección unitaria dada (planeta con centro en
  /// el origen); [blocked]: si un punto cae dentro de un obstáculo.
  /// Los extremos no cuentan (el animal y el jugador están ahí).
  static bool hidden(
    Vector3 eye,
    Vector3 target, {
    required double Function(Vector3 unitDirection) surfaceRadius,
    required bool Function(Vector3 point) blocked,
  }) {
    final d = eye.distanceTo(target);
    if (d < 1e-6) return false;
    final n = math.min(maxSamples, math.max(2, (d / spacing).ceil()));
    final p = Vector3.zero(), dir = Vector3.zero();
    for (var i = 1; i < n; i++) {
      final t = i / n;
      p
        ..setFrom(eye)
        ..scale(1 - t)
        ..addScaled(target, t);
      final len = p.length;
      if (len < 1e-9) continue;
      dir
        ..setFrom(p)
        ..scale(1 / len);
      // Bajo tierra (con un pelito de margen: el pasto no tapa).
      if (len < surfaceRadius(dir) - 0.05) return true;
      if (blocked(p)) return true;
    }
    return false;
  }
}
