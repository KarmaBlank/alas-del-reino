import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Una columna de aire caliente que sube. Te eleva gratis y recarga tus
/// aleteos: es la forma "natural" de ganar altura sin habilidades.
class Thermal {
  const Thermal({
    required this.direction,
    required this.radius,
    required this.strength,
    required this.baseRadius,
    required this.height,
  });

  /// Dónde está en el planeta (dirección unitaria desde el centro).
  final Vector3 direction;

  /// Radio horizontal de la columna.
  final double radius;

  /// Velocidad de subida en el centro de la columna.
  final double strength;

  /// Distancia del centro del planeta al pie de la columna (el suelo).
  final double baseRadius;

  /// Altura de la columna sobre su pie; arriba se desvanece.
  final double height;
}

/// Todas las corrientes ascendentes del planeta. Deterministas por semilla:
/// todos los jugadores las ven en el mismo lugar.
class ThermalField {
  ThermalField(this.thermals);

  /// Reparte [count] corrientes sobre tierra firme, preferentemente en
  /// colinas y laderas (donde el sol calienta la roca).
  factory ThermalField.generate({
    required int seed,
    required double Function(Vector3 unitDirection) elevationAt,
    required double Function(Vector3 unitDirection) surfaceRadius,
    int count = 420,
  }) {
    final rng = math.Random(seed ^ 0x7e3a);
    final list = <Thermal>[];
    var attempts = 0;
    while (list.length < count && attempts < count * 60) {
      attempts++;
      final d = Vector3(
        rng.nextDouble() * 2 - 1,
        rng.nextDouble() * 2 - 1,
        rng.nextDouble() * 2 - 1,
      );
      if (d.length2 < 0.01 || d.length2 > 1) continue;
      d.normalize();
      final e = elevationAt(d);
      // Tierra firme, más probable cuanto más alta (colinas y montes).
      if (e < 0.05) continue;
      if (rng.nextDouble() > 0.35 + e) continue;
      list.add(
        Thermal(
          direction: d,
          radius: 3 + rng.nextDouble() * 3,
          strength: 3 + rng.nextDouble() * 1.5,
          baseRadius: surfaceRadius(d),
          height: 30 + rng.nextDouble() * 35,
        ),
      );
    }
    return ThermalField(list);
  }

  final List<Thermal> thermals;

  /// Subida en [position]: máxima en el eje de la columna, suave en el
  /// borde, y se apaga al acercarse a la cima.
  double lift(Vector3 position) {
    final r = position.length;
    if (r == 0) return 0;
    final dir = position / r;
    var best = 0.0;
    for (final t in thermals) {
      final cos = dir.dot(t.direction);
      if (cos < 0.995) continue; // descarte rápido: lejos (>5,7° de arco)
      final horizontal = r * math.acos(cos.clamp(-1.0, 1.0));
      if (horizontal >= t.radius) continue;
      final altitude = r - t.baseRadius;
      if (altitude < -1 || altitude > t.height) continue;
      final across = 1 - horizontal / t.radius;
      final top = 1 - _smooth(t.height * 0.7, t.height, altitude);
      final v = t.strength * across * across * (3 - 2 * across) * top;
      if (v > best) best = v;
    }
    return best;
  }

  static double _smooth(double e0, double e1, double x) {
    final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }
}
