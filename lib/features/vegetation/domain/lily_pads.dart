import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Nenúfares (`water.md` §13): hojas redondas que flotan en el agua
/// quieta y baja, cerca de la orilla. Puro Dart.
abstract final class LilyRules {
  /// Hasta esta hondura (u) bajo la superficie.
  static const maxDepth = 1.4;

  /// Solo donde casi no llega el oleaje del mar (lagos, ríos, caletas).
  static const maxSwell = 0.08;

  /// Probabilidad de un grupo en una celda de agua que sirve.
  static const cellOdds = 0.35;

  /// Hojas por grupo, y cuánto se abren alrededor de su centro (u).
  static const minPads = 4, maxPads = 9;
  static const spread = 0.7;

  /// Radio de una hoja (u; el viajero mide ~0,36).
  static const minRadius = 0.08, maxRadius = 0.15;

  /// Hojas con flor.
  static const flowerOdds = 0.2;

  /// ¿Sirve el agua de esta hondura y este oleaje?
  static bool fits(double depth, double swell) =>
      depth > 0.05 && depth <= maxDepth && swell <= maxSwell;
}

/// Una hoja ya colocada: dirección de su sitio (unitaria), radio de la
/// superficie del agua quieta ahí, tamaño, giro y si tiene flor.
class LilyPad {
  LilyPad(this.id, this.dir, this.level, this.radius, this.yaw, this.flower);
  final int id;
  final Vector3 dir;
  final double level, radius, yaw;
  final bool flower;
}

/// El empuje de una hoja cuando pasa alguien nadando (`water.md` §13.2):
/// se corre hacia afuera y vuelve despacio a su sitio. Paso fijo.
class LilyPush {
  /// Corrimiento y velocidad (en el plano del agua, u y u/s).
  final Vector3 offset = Vector3.zero(), velocity = Vector3.zero();

  /// A menos de esto (u) del centro de quien pasa, se aparta.
  static const reach = 0.55;

  /// Lo más que se corre.
  static const maxOffset = 0.7;

  static const step = 1 / 60;
  double _acc = 0;

  bool get resting => offset.length2 < 1e-6 && velocity.length2 < 1e-6;

  /// Avanza [dt] s. [away]: de quien pasa hacia la hoja, ya en el plano
  /// del agua (null si no hay nadie cerca del agua).
  void advance(double dt, Vector3? away) {
    _acc = math.min(_acc + dt, 0.25);
    while (_acc >= step) {
      _acc -= step;
      if (away != null) {
        final d = (away + offset).length;
        if (d < reach) {
          final push = (reach - d) / reach;
          final dir = d > 1e-6 ? (away + offset) / d : Vector3(1, 0, 0);
          velocity.addScaled(dir, push * 9 * step);
        }
      }
      // Vuelve a su sitio como un resorte blando, con freno.
      velocity
        ..addScaled(offset, -1.2 * step)
        ..scale(1 - 2.2 * step);
      offset.addScaled(velocity, step);
      final o = offset.length;
      if (o > maxOffset) {
        offset.scale(maxOffset / o);
        velocity.scale(0.5);
      }
      if (offset.length2 < 1e-8 && velocity.length2 < 1e-8) {
        offset.setZero();
        velocity.setZero();
      }
    }
  }
}
