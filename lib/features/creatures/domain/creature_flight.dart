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

/// Por qué vuela una criatura alada que te acompaña.
enum CompanionLift { none, catchUp, water, drop, withYou, stretch }

/// Las alas se usan (`criaturas.md` §17.13.1, dueño 0.5.4: «el Cachorro
/// alado tiene alas y nunca vuela»). Una alada que te acompaña y no se
/// monta despega si te alejas mucho, si entre ella y su puesto hay agua o
/// un desnivel, y de vez en cuando para estirar las alas; si sales
/// volando, vuela a tu lado y aterriza contigo. Dart puro.
abstract final class CompanionFlight {
  /// Vuelan así las que tienen alas que sirven y no se montan (las
  /// grandes que se montan, después).
  static bool flies(SpeciesDef s) => CreatureFlight.canFly(s) && !s.rideable;

  /// Más lejos que esto de su puesto (u), alcanza volando; ya en el
  /// aire, sigue hasta [catchDone] (si no, daba un saltito y aterrizaba
  /// lejos).
  static const catchUp = 14.0, catchDone = 4.0;

  /// Desnivel entre ella y su puesto (u) que salva volando.
  static const drop = 2.5;

  /// Tú en el aire (u sobre el suelo): vuela contigo.
  static const youFlying = 3.0;

  /// Vuelos cortos: cada [stretchEvery]..+[stretchSpread] s, de
  /// [stretchTime] s, a [stretchHeight] u del suelo; solo si está cerca y
  /// tranquila.
  static const stretchEvery = 25.0, stretchSpread = 35.0;
  static const stretchTime = 4.0, stretchHeight = 2.5;

  /// A qué altura sobre el suelo vuela al alcanzarte o cruzar (u).
  static const cruiseHeight = 3.0;

  /// Por qué vuela ahora (o [CompanionLift.none]). [dist]: a su puesto;
  /// [playerAlt]: tú sobre el suelo; [goalOverWater]: su puesto cae en
  /// agua; [heightGap]: desnivel del suelo entre ella y su puesto;
  /// [stretching]: en un vuelo corto.
  static CompanionLift why({
    required double dist,
    required double playerAlt,
    required bool goalOverWater,
    required double heightGap,
    required bool stretching,
    bool flying = false,
  }) {
    if (playerAlt > youFlying) return CompanionLift.withYou;
    if (goalOverWater) return CompanionLift.water;
    if (heightGap.abs() > drop) return CompanionLift.drop;
    if (dist > (flying ? catchDone : catchUp)) return CompanionLift.catchUp;
    if (stretching) return CompanionLift.stretch;
    return CompanionLift.none;
  }

  /// A qué altura sobre el suelo va su meta (u). Contigo en el aire, a tu
  /// altura (un poco más abajo, al costado); si no, la de crucero o la del
  /// vuelo corto. Sin motivo, 0: baja y aterriza.
  static double goalHeight(CompanionLift why, double playerAlt) =>
      switch (why) {
        CompanionLift.none => 0,
        CompanionLift.withYou => math.max(cruiseHeight, playerAlt - 0.5),
        CompanionLift.stretch => stretchHeight,
        _ => cruiseHeight,
      };

  /// Rapidez en el aire (u/s): la suya, o algo más que la tuya si te
  /// alcanza ([playerSpeed]).
  static double speed(double size, double playerSpeed, double dist) {
    final own = CreatureFlight.speed(size);
    final chase = dist > 4 ? playerSpeed * 1.15 : playerSpeed;
    return math.max(own * math.min(1.0, dist / 3), math.min(chase, 30.0));
  }

  /// Segundos hasta el próximo vuelo corto, de 0..1 ([roll]).
  static double nextStretch(double roll) =>
      stretchEvery + stretchSpread * roll.clamp(0.0, 1.0);
}
