import 'dart:math' as math;

import 'creature_family.dart';

/// Las salvajes con alas que pelean en el aire (`combate.md` §17.10,
/// §18.19): quién vuela, cuándo despega y aterriza y qué tan rápido va.
/// Dart puro.
abstract final class CreatureFlight {
  /// Vuelan las de alas con patas (grifo, león y toro alados, caballo
  /// alado, esfinge, peri…) y la serpiente emplumada (`criaturas.md`
  /// §17.13: toda ala sirve; antes quedaba en el suelo con alas). La manta
  /// tiene su propio nado.
  static bool canFly(SpeciesDef s) =>
      s.wings &&
      (s.plan == BodyPlan.quadruped ||
          s.plan == BodyPlan.biped ||
          s.plan == BodyPlan.serpent);

  /// Despega si su meta queda a más de esto sobre el suelo (u).
  static const takeOff = 1.5;

  /// Aterriza si la meta queda a menos de esto y ella a menos de
  /// [landBody] del suelo (u): baja volando y recién ahí pisa.
  static const landGoal = 0.6, landBody = 1.0;

  /// Si vuela este cuadro: [goalAlt] y [bodyAlt], alturas de la meta y
  /// del cuerpo sobre el suelo; [was], si ya volaba (con margen, sin
  /// parpadear en el borde).
  static bool airborne({
    required double goalAlt,
    required double bodyAlt,
    required bool was,
  }) {
    if (!was) return goalAlt > takeOff;
    return !(goalAlt < landGoal && bodyAlt < landBody);
  }

  /// Rapidez en el aire (u/s): alcanza al ave del jugador planeando
  /// (~12–14 u/s), no a la picada; las grandes, más rápidas.
  static double speed(double size) => 9 + 3 * math.min(size, 2.0);

  /// Cuánto se aleja del jugador antes de volver (u): en el aire la
  /// pelea se estira más que en tierra (la zona es una esfera).
  static const keepAway = 4.0;

  /// Una territorial con alas que te ve volando bajo a menos de esto
  /// (u) te persigue y pelea en el aire (en vez de avisar y huir).
  static const chaseRange = 14.0;

  /// Altura del jugador sobre el suelo que cuenta como «volando bajo» y
  /// la provoca (más arriba no te alcanza a ver, §5.2).
  static const chaseCeiling = 20.0;
}
