import 'package:vector_math/vector_math.dart';

/// El rayo dorado de un santuario despierto es la puerta de su carrera
/// (`coop_loop.md` §3.1, desde 2026-12-07): cruzarlo volando la larga,
/// en vez de la C (que ahora agacha). Dart puro.
abstract final class BeamGate {
  /// Radio para cruzarlo (u): el rayo mide 2; se perdona un poco.
  static const radius = 4.0;

  /// Alto del rayo sobre el pedestal (u).
  static const top = 140.0;

  /// Por debajo de esto no cuenta (caminando junto al pedestal no larga).
  static const bottom = 3.0;

  /// Lejos del eje para volver a armarse tras usarlo (u).
  static const rearm = 30.0;

  /// Si el tramo de [from] a [to] cruza el rayo que sube desde [base].
  static bool crossed(Vector3 base, Vector3 from, Vector3 to) {
    final up = base.normalized();
    // Muestras sobre el tramo (cuadro a cuadro es corto: 6 bastan).
    for (var i = 0; i <= 6; i++) {
      final p = from + (to - from) * (i / 6);
      final rel = p - base;
      final h = rel.dot(up);
      if (h < bottom || h > top) continue;
      final side = rel - up * h;
      if (side.length2 <= radius * radius) return true;
    }
    return false;
  }

  /// Distancia horizontal de [p] al eje del rayo de [base].
  static double offAxis(Vector3 base, Vector3 p) {
    final up = base.normalized();
    final rel = p - base;
    return (rel - up * rel.dot(up)).length;
  }
}
