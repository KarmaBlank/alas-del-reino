import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Fase de una nocturna que ataca al jugador sin compañera.
enum StalkPhase { approach, windup, recover, scared, lost }

/// Una nocturna territorial que ataca al jugador en tiempo real
/// (`combate.md` §9): se acerca, carga 1 s con una marca, tajo, descansa
/// y repite. La luz la aleja, la espada la ahuyenta y lejos te pierde.
/// Dart puro: el controlador le pasa posiciones y aplica lo que devuelve.
class NightStalker {
  NightStalker(this.key);

  /// La criatura (clave del controlador de criaturas).
  final String key;

  static const reach = 2.5, windup = 1.0, recover = 2.0, scaredTime = 12.0;
  static const loseDistance = 30.0, markRadius = 1.6, damage = 12.0;
  static const campfireLight = 8.0, torchLight = 5.0;

  /// Como mucho tantas a la vez.
  static const maxAtOnce = 2;

  StalkPhase phase = StalkPhase.approach;
  double timer = 0;

  /// Dónde cae el tajo (fijo al empezar a cargar).
  final Vector3 mark = Vector3.zero();

  /// Hacia dónde quiere ir la criatura (velocidad deseada, u/s).
  final Vector3 desired = Vector3.zero();

  /// Avanza [dt]. [lights]: centros y radios de luz que la alejan.
  /// Devuelve true si el tajo cae en este paso (el controlador decide si
  /// pegó: el jugador en la marca y sin esquivar ni saltar).
  bool step(
    double dt,
    Vector3 me,
    Vector3 player,
    double runSpeed,
    List<(Vector3, double)> lights,
  ) {
    desired.setZero();
    final to = player - me;
    final d = to.length;
    if (phase == StalkPhase.lost) return false;
    if (phase == StalkPhase.scared) {
      timer -= dt;
      if (d > 1e-6) desired.setFrom(to / -d * runSpeed);
      if (timer <= 0) {
        phase = d > loseDistance ? StalkPhase.lost : StalkPhase.approach;
      }
      return false;
    }
    if (d > loseDistance) {
      phase = StalkPhase.lost;
      return false;
    }
    // La luz: no entra al radio y, si estaba dentro, se aparta.
    for (final (c, r) in lights) {
      final away = me - c;
      final dl = away.length;
      if (dl < r + 1) {
        if (phase == StalkPhase.windup) phase = StalkPhase.recover;
        if (dl > 1e-6) desired.setFrom(away / dl * runSpeed * 0.6);
        timer = math.max(timer, 0.5);
        return false;
      }
    }
    switch (phase) {
      case StalkPhase.approach:
        if (d > reach) {
          desired.setFrom(to / d * runSpeed);
        } else {
          phase = StalkPhase.windup;
          timer = windup;
          mark.setFrom(player);
        }
      case StalkPhase.windup:
        timer -= dt;
        if (timer <= 0) {
          phase = StalkPhase.recover;
          timer = recover;
          return true;
        }
      case StalkPhase.recover:
        timer -= dt;
        if (timer <= 0) phase = StalkPhase.approach;
      case StalkPhase.scared:
      case StalkPhase.lost:
        break;
    }
    return false;
  }

  /// Si el tajo pega: el jugador sigue en la marca y no esquivó ni saltó.
  bool hits(Vector3 player, {required bool dodging, required bool airborne}) =>
      !dodging && !airborne && player.distanceTo(mark) <= markRadius;

  /// Un tajo de espada: la ahuyenta si está al alcance y en el cono de
  /// 90° delante del jugador.
  bool slash(Vector3 me, Vector3 player, Vector3 facing) {
    final to = me - player;
    final d = to.length;
    if (d > 2.5 + 1.0 || d < 1e-6) return false;
    if ((to / d).dot(facing) < math.cos(math.pi / 4)) return false;
    phase = StalkPhase.scared;
    timer = scaredTime;
    return true;
  }
}
