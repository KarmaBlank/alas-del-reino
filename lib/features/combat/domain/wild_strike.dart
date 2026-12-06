import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Fase del tajo de una salvaje (`combate.md` §2.1).
enum StrikePhase { warn, charge, windup, lunge, recover, done }

/// Cómo terminó (para el aviso y los tests).
enum StrikeEnd { none, calmed, gaveUp, tooHigh, missed, hit }

/// «Si ella me pega, empieza ella, con un tajo» (`combate.md` §2.1): la
/// territorial asustada advierte 3 s, carga si sigues cerca y a su
/// altura, anticipa 0,7 s con una marca y lanza el tajo. La zona se abre
/// solo si conecta. La nocturna que te busca ([hunting]) carga sin
/// advertir y repite tras fallar.
///
/// Dart puro: el controlador le pasa posiciones y mueve el cuerpo hacia
/// [goal] a [speed] mirando a [look]. Sin `new Vector3` por paso.
class WildStrike {
  WildStrike(this.key, {required this.size, this.hunting = false})
    : phase = hunting ? StrikePhase.charge : StrikePhase.warn,
      timer = hunting ? 0 : warnTime;

  /// La criatura (clave del controlador de criaturas).
  final String key;

  /// Su tamaño (alcance y altura del tajo).
  final double size;

  /// Nocturna que te busca (§9): sin advertencia, sin tope de carga y
  /// repite mientras estés a < [huntLose].
  final bool hunting;

  static const warnTime = 3.0, feint = 1.5;
  static const calmDistance = 12.0, chargeDistance = 8.0;
  static const chargeTime = 4.0, giveUpDistance = 16.0, huntLose = 30.0;
  static const windupTime = 0.7, lungeTime = 0.3, recoverTime = 1.5;
  static const markRadius = 1.6, lungeSpeed = 8.0, stepBack = 0.3;

  /// Paso máximo de la lógica (física a paso fijo).
  static const maxStep = 1 / 30;

  /// Como mucho tantas a la vez (sumando nocturnas).
  static const maxAtOnce = 2;

  /// Alcance horizontal desde su centro para empezar el tajo (u).
  static double reachFor(double size) => 1.6 + 0.6 * size;

  /// Hasta qué altura sobre el suelo llega el tajo (u).
  static double heightFor(double size) => 1.2 + 0.8 * size;

  double get reach => reachFor(size);
  double get height => heightFor(size);

  StrikePhase phase;
  double timer;
  StrikeEnd end = StrikeEnd.none;

  /// Dónde cae el tajo (fijo al empezar a anticipar).
  final Vector3 mark = Vector3.zero();

  /// Lo que pide al cuerpo: meta, rapidez (u/s) y a dónde mirar.
  final Vector3 goal = Vector3.zero();
  final Vector3 look = Vector3.zero();
  double speed = 0;

  /// Se agacha (anticipación): el cuerpo baja el anca.
  bool get crouched => phase == StrikePhase.windup;

  /// 0–1 de la anticipación (para la marca que se llena).
  double get windupProgress =>
      phase == StrikePhase.windup ? 1 - timer / windupTime : 0;

  bool get finished => phase == StrikePhase.done;

  // Sin basura por paso.
  final Vector3 _anchor = Vector3.zero();
  final Vector3 _dir = Vector3.zero();
  final Vector3 _flat = Vector3.zero();
  bool _anchored = false;

  /// Avanza [dt] (en pasos de ≤ [maxStep]). [me]: centro de la criatura;
  /// [player] y [playerAlt]: el jugador y su altura sobre el suelo; [up]:
  /// arriba local. Devuelve true en el paso en que el tajo cae (el
  /// controlador decide con [hits] si conectó y llama a [resolve]).
  bool step(
    double dt,
    Vector3 me,
    Vector3 player,
    double playerAlt,
    Vector3 up,
    double runSpeed,
  ) {
    var struck = false;
    var left = dt;
    while (left > 1e-9 && !finished) {
      final h = math.min(left, maxStep);
      left -= h;
      if (_tick(h, me, player, playerAlt, up, runSpeed)) struck = true;
      if (struck) break; // el controlador resuelve antes de seguir
    }
    return struck;
  }

  bool _tick(
    double dt,
    Vector3 me,
    Vector3 player,
    double alt,
    Vector3 up,
    double runSpeed,
  ) {
    // Hacia el jugador, en el plano del suelo.
    _flat
      ..setFrom(player)
      ..sub(me);
    _flat.addScaled(up, -_flat.dot(up));
    final d = _flat.length;
    if (d > 1e-6) {
      _dir
        ..setFrom(_flat)
        ..scale(1 / d);
    }
    look.setFrom(player);
    final high = alt > height;
    switch (phase) {
      case StrikePhase.warn:
        if (!_anchored) {
          _anchor.setFrom(me);
          _anchored = true;
        }
        // Amago: avanza 1,5 u hacia ti y se planta.
        goal
          ..setFrom(_anchor)
          ..addScaled(_dir, feint);
        speed = 2;
        timer -= dt;
        if (d > calmDistance) {
          _finish(StrikeEnd.calmed);
        } else if (timer <= 0) {
          if (high) {
            _finish(StrikeEnd.tooHigh);
          } else if (d <= chargeDistance) {
            phase = StrikePhase.charge;
            timer = chargeTime;
          } else {
            _finish(StrikeEnd.calmed);
          }
        }
      case StrikePhase.charge:
        goal.setFrom(player);
        speed = runSpeed;
        if (!hunting) timer -= dt;
        if (d > (hunting ? huntLose : giveUpDistance) ||
            (!hunting && timer <= 0)) {
          _finish(StrikeEnd.gaveUp);
        } else if (d <= reach && !high) {
          phase = StrikePhase.windup;
          timer = windupTime;
          mark.setFrom(player);
          mark.addScaled(up, -alt); // en el suelo
          // Se frena y retrocede un poco (anticipación).
          goal
            ..setFrom(me)
            ..addScaled(_dir, -stepBack);
          speed = 1;
        }
      case StrikePhase.windup:
        timer -= dt;
        if (timer <= 0) {
          phase = StrikePhase.lunge;
          timer = lungeTime;
          // Se lanza a la marca y un poco más allá.
          _flat
            ..setFrom(mark)
            ..sub(me);
          _flat.addScaled(up, -_flat.dot(up));
          final l = _flat.length;
          goal.setFrom(mark);
          if (l > 1e-6) goal.addScaled(_flat, 1 / l);
          speed = lungeSpeed;
        }
      case StrikePhase.lunge:
        timer -= dt;
        if (timer <= 0) {
          phase = StrikePhase.recover;
          timer = recoverTime;
          return true;
        }
      case StrikePhase.recover:
        goal
          ..setFrom(me)
          ..addScaled(_dir, -2);
        speed = 1;
        timer -= dt;
        if (timer <= 0) {
          if (hunting && end == StrikeEnd.missed) {
            phase = StrikePhase.charge;
            end = StrikeEnd.none;
          } else {
            phase = StrikePhase.done;
          }
        }
      case StrikePhase.done:
        break;
    }
    return false;
  }

  /// Si el tajo conecta: estás a ≤ [markRadius] + [targetRadius] de la
  /// marca (en el plano), a su altura y sin esquivar.
  bool hits(
    Vector3 player,
    double playerAlt,
    Vector3 up, {
    required bool dodging,
    double targetRadius = 0.3,
  }) {
    if (dodging || playerAlt > height) return false;
    _flat
      ..setFrom(player)
      ..sub(mark);
    _flat.addScaled(up, -_flat.dot(up));
    return _flat.length <= markRadius + targetRadius;
  }

  /// Anota cómo terminó el tajo (conectó o no).
  void resolve({required bool hit}) {
    end = hit ? StrikeEnd.hit : StrikeEnd.missed;
    if (hit) phase = StrikePhase.done;
  }

  /// Desiste (sin con qué pelear, empezó otra pelea, de día…).
  void cancel() => _finish(StrikeEnd.gaveUp);

  void _finish(StrikeEnd e) {
    end = e;
    phase = StrikePhase.done;
    speed = 0;
  }
}
