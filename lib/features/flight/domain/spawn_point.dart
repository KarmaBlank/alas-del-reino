import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Busca dónde aparecer: tierra firme baja (prados, no montaña ni agua),
/// cerca de [preferred] para empezar de día. Determinista por [seed], así
/// todos los amigos aparecen en el mismo lugar. [accept] puede pedir más
/// (p. ej., que sea el continente de inicio, `worldgen.md` §11).
Vector3 findSpawnDirection({
  required double Function(Vector3 unitDirection) elevationAt,
  required Vector3 preferred,
  required int seed,
  double coneRadians = 0.9,
  bool Function(Vector3 unitDirection)? accept,
}) {
  final rng = math.Random(seed);
  final base = preferred.normalized();
  // Dos ejes perpendiculares a la dirección preferida.
  final helper = base.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
  final a = base.cross(helper)..normalize();
  final b = base.cross(a)..normalize();

  for (var i = 0; i < 2000; i++) {
    // Cono que se abre a medida que se intenta (primero lo más cercano).
    final spread = coneRadians * math.min(1.0, i / 300 + 0.05);
    final angle = rng.nextDouble() * 2 * math.pi;
    final dist = rng.nextDouble() * spread;
    final d =
        (base * math.cos(dist) +
                (a * math.cos(angle) + b * math.sin(angle)) * math.sin(dist))
            .normalized();
    final e = elevationAt(d);
    if (e > 0.04 && e < 0.3 && (accept == null || accept(d))) return d;
  }
  return base;
}
