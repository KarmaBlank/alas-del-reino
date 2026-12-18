import 'package:vector_math/vector_math.dart';

import '../../creatures/domain/body/creature_body.dart';
import 'animal_agent.dart';
import 'game_animals.dart';

/// Lo que el cuerpo de un animal necesita saber de su cerebro en cada
/// cuadro (`fauna_por_planeta.md` §6, F3a), venga de un `AnimalAgent`
/// (caza, fauna de granja) o de un caminante de corral.
class FaunaInput {
  FaunaInput(this.id, this.kind);

  /// Único dentro de su fuente.
  final int id;
  final AnimalKind kind;

  /// Dónde está (sobre el suelo) y hacia dónde va (unitario, tangente).
  final Vector3 position = Vector3.zero();
  final Vector3 heading = Vector3(1, 0, 0);
  double speed = 0;
  BodyGesture gesture = BodyGesture.stand;

  /// La oveja esquilada (sin el volumen de lana).
  bool shorn = false;

  /// Aparecer o irse (0–1) y escondido (no se dibuja).
  double fade = 1;
  bool hidden = false;

  /// Muerto: segundos desde que cayó (−1 vivo).
  double dyingT = -1;
  bool get dead => dyingT >= 0;
}

/// Puente del cerebro de la fauna a su cuerpo (`fauna_por_planeta.md` §6,
/// F3a): el cerebro decide a dónde va y qué hace; el `CreatureBody` lo
/// sigue con peso. El cuerpo no decide nada: camina hacia donde está el
/// animal y hace el gesto de su estado.
abstract final class FaunaBridge {
  /// Cuánto corrige hacia el cerebro por cada u de distancia (1/s): si el
  /// cuerpo se atrasa en una curva, lo alcanza sin saltos.
  static const pull = 3.0;

  /// Más lejos que esto (u), el cuerpo se corre adonde está el animal.
  /// Corriendo, más: el cuerpo gira antes de arrancar y se atrasa un poco
  /// (`criaturas.md` §5.2.4).
  static const snap = 1.5;

  /// Lo que se suma a [snap] por cada u/s de rapidez (s).
  static const snapPerSpeed = 0.6;

  /// Desde esta rapidez (u/s) va huyendo: acelera más.
  static const fleeSpeed = 2.5;

  /// Cuánto más acelera huyendo (con el giro antes de arrancar, que vale
  /// hasta 1,5).
  static const fleeAccel = 1.5;

  /// Hasta dónde se corre (u) según la rapidez.
  static double snapAt(double speed) => snap + snapPerSpeed * speed;

  /// La cabeza gacha desde esta fracción ya es comer.
  static const eatFrom = 0.5;

  static final Vector3 _d = Vector3.zero();

  /// Llena [into] con lo que pide el agente [a].
  static FaunaInput fromAgent(AnimalAgent a, FaunaInput into) {
    into
      ..position.setFrom(a.position)
      ..heading.setFrom(a.heading)
      ..speed = a.speed
      ..gesture = gestureOf(
        dead: a.dead,
        sleep: a.sleepK,
        speed: a.speed,
        headDown: a.headDown,
      )
      ..fade = a.fade
      ..hidden = a.hidden
      ..dyingT = a.dyingT;
    return into;
  }

  /// Pone en [body] la velocidad y el gesto que pide [a].
  static void drive(FaunaInput a, CreatureBody body) {
    body.gesture = a.gesture;
    final v = body.desiredVelocity;
    if (a.gesture == BodyGesture.sleep || a.gesture == BodyGesture.die) {
      v.setZero();
      return;
    }
    v
      ..setFrom(a.heading)
      ..scale(a.speed);
    // Hacia el animal, sobre el suelo (sin la parte vertical).
    final up = body.ground.normal;
    _d
      ..setFrom(a.position)
      ..sub(body.center);
    _d.addScaled(up, -_d.dot(up));
    // Huyendo acelera más, así no queda atrás.
    body.accelScale = a.speed > fleeSpeed ? fleeAccel : 1;
    if (_d.length > snapAt(a.speed)) {
      // Muy atrás (un salto del cerebro): se corre sin cambiar de altura
      // y sigue con su rapidez. Antes la ponía en 0: huyendo, se atrasaba
      // de nuevo, volvía a saltar y nunca llegaba a correr («se
      // teletransporta paso a paso», 0.5.4).
      body.teleport(body.center + _d);
      body.velocity.setFrom(v);
      return;
    }
    v.addScaled(_d, pull);
  }

  /// El gesto del cuerpo: echado si duerme o murió; gacha si come quieto.
  static BodyGesture gestureOf({
    required bool dead,
    required double sleep,
    required double speed,
    required double headDown,
  }) {
    if (dead) return BodyGesture.die;
    if (sleep > 0.5) return BodyGesture.sleep;
    if (speed < 0.15 && headDown > eatFrom) return BodyGesture.eat;
    return BodyGesture.stand;
  }
}
