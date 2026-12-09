import 'dart:math' as math;

import 'body/creature_body.dart';

/// La cámara en 3.ª persona montado en una criatura (`criaturas.md`
/// §7.3.3): tan lejos que quede detrás de la grupa y de la cola, nunca
/// dentro del cuerpo.
///
/// `FollowCamera` se pone a 1,3 × tamaño detrás del jinete y 0,5 × tamaño
/// encima (con la rueda en ×1). Dart puro.
class MountCamera {
  /// El tamaño de cámara a pie (`TravelerBody.cameraSize`): el piso.
  static const footSize = 1.8;

  /// Distancia de la cámara detrás del jinete por unidad de tamaño.
  static const behind = 1.3;

  /// Aire que queda entre la cámara y lo último del cuerpo (u).
  static const margin = 0.7;

  /// Cuánto del largo de la cola cuenta hacia atrás: se curva y se alza.
  static const tailShare = 0.6;

  /// Lo que se extiende el cuerpo detrás de la silla (u, en reposo): la
  /// columna desde la silla hasta la grupa más parte de la cola más larga.
  static double rearReach(CreatureBody b) {
    final spine = b.spine;
    final at = b.saddleAt;
    var rear = 0.0;
    for (var i = 0; i < spine.count - 1; i++) {
      // Tramo i → i+1; solo lo que queda detrás de la silla.
      final from = math.max(at, i.toDouble());
      final share = ((i + 1) - from).clamp(0.0, 1.0);
      rear += spine.lengths[i] * share;
    }
    var tail = 0.0;
    for (final t in b.tails) {
      tail = math.max(tail, t.restLength);
    }
    return rear + spine.radii.last + tail * tailShare;
  }

  /// Tope para las nadadoras sin patas (§7.3.6): la cola va en el agua,
  /// detrás y abajo, y con la silla en el cuello la cámara cerca no la
  /// toca; así queda centrada en el jinete y no a 7 u (antes, ~5 × 1,3).
  static const swimmerCap = 2.5;

  /// El tamaño que se le pasa a `FollowCamera.update` montado en [b].
  static double sizeFor(CreatureBody b) {
    final rule = math.max(footSize, (rearReach(b) + margin) / behind);
    final s = b.genome.species;
    final swimmer = s.aquatic && s.legCount == 0;
    return swimmer ? math.min(rule, swimmerCap) : rule;
  }
}
