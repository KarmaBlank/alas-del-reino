import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'creature_family.dart';

/// Estados del cerebro (`criaturas.md` §5.2).
enum BrainState { graze, wander, sleep, curious, flee, warn, calm, follow }

/// Cómo se mueve un jugador, para el oído de la criatura (§5.2).
enum PlayerMotion { crouched, walking, running, flyingLow, still }

/// Lo que ve una criatura de un jugador.
class PlayerSighting {
  const PlayerSighting({
    required this.position,
    required this.motion,
    this.id = 0,
  });
  final Vector3 position;
  final PlayerMotion motion;
  final int id;
}

/// Un cerebro chico (§5.2): decide a 10 Hz y deja metas (velocidad y
/// punto de mirada) que el cuerpo sigue a paso fijo. No conoce el mundo.
class CreatureBrain {
  CreatureBrain({
    required this.temperament,
    required this.active,
    required this.home,
    required this.size,
    required int seed,
    this.homeRadius = 20,
    Vector3? up,
  }) : up = up ?? Vector3(0, 1, 0),
       _random = math.Random(seed);

  /// «Arriba» en el hogar (la normal del suelo; en el planeta, radial).
  final Vector3 up;

  final Temperament temperament;
  final ActiveTime active;
  final Vector3 home;
  final double size;
  final double homeRadius;
  final math.Random _random;

  BrainState state = BrainState.graze;
  double _timer = 0;
  final Vector3 _goal = Vector3.zero();

  /// Lo que pide al cuerpo.
  final Vector3 desiredVelocity = Vector3.zero();
  Vector3? lookAt;
  bool eating = false;

  /// Vista: cono de 220° y 35 u (menos de noche).
  static const viewAngle = 220 * math.pi / 180;
  static double viewRange({required bool night}) => night ? 18 : 35;

  /// Oído según cómo se mueve el jugador (§5.2).
  static double hearing(PlayerMotion m) => switch (m) {
    PlayerMotion.still => 0,
    PlayerMotion.crouched => 4,
    PlayerMotion.walking => 12,
    PlayerMotion.running => 25,
    PlayerMotion.flyingLow => 40,
  };

  double get walkSpeed => 0.6 * math.sqrt(size) + 0.2;
  double get runSpeed => 3.0 * math.sqrt(size) + 0.8;

  /// ¿Le toca dormir a esta hora? [nightness]: 0 de día, 1 de noche.
  bool sleepyNow(double nightness) => switch (active) {
    ActiveTime.day => nightness > 0.7,
    ActiveTime.night => nightness < 0.3,
    ActiveTime.dusk => nightness < 0.15 || nightness > 0.85,
    ActiveTime.always => false,
  };

  /// Un tick de decisión (10 Hz). [forward] es hacia dónde mira el
  /// cuerpo; [position] dónde está. [peaceful]: sin peleas (`--medir`,
  /// `combate.md` §2): la territorial no advierte.
  void decide(
    double dt,
    Vector3 position,
    Vector3 forward,
    List<PlayerSighting> players, {
    double nightness = 0,
    bool calmWindow = false,
    bool peaceful = false,
  }) {
    _timer -= dt;
    eating = false;
    // El jugador más cercano que percibe.
    PlayerSighting? near;
    var nearD = double.infinity;
    for (final p in players) {
      final d = p.position.distanceTo(position);
      if (d >= nearD) continue;
      final to = (p.position - position)..normalize();
      final seen =
          d < viewRange(night: nightness > 0.5) &&
          math.acos(to.dot(forward).clamp(-1, 1)) < viewAngle / 2;
      if (seen || d < hearing(p.motion)) {
        near = p;
        nearD = d;
      }
    }
    final abrupt = near != null &&
        (near.motion == PlayerMotion.running ||
            near.motion == PlayerMotion.flyingLow) &&
        nearD < 10;

    if (calmWindow) {
      state = BrainState.calm;
    } else if (state == BrainState.sleep) {
      // Duerme hasta su hora o un ruido fuerte cerca (no si es dormilona).
      final loud = abrupt && temperament != Temperament.sleepy;
      if (!sleepyNow(nightness) || loud) state = BrainState.graze;
    } else if (abrupt) {
      state = switch (temperament) {
        Temperament.shy || Temperament.curious => BrainState.flee,
        Temperament.territorial => peaceful ? state : BrainState.warn,
        Temperament.sleepy => state,
      };
      if (!peaceful || temperament != Temperament.territorial) _timer = 3;
    } else if (state == BrainState.flee) {
      if (near == null || nearD > 40) state = BrainState.graze;
    } else if (state == BrainState.warn) {
      // Amaga y, si el jugador no se va en 3 s, se aparta (§6.2).
      if (_timer <= 0) {
        state = BrainState.flee;
        _timer = 4;
      }
    } else if (sleepyNow(nightness)) {
      state = BrainState.sleep;
    } else if (near != null &&
        temperament != Temperament.shy &&
        near.motion != PlayerMotion.running) {
      state = BrainState.curious;
    } else if (state == BrainState.curious) {
      state = BrainState.graze;
    }

    desiredVelocity.setZero();
    lookAt = near?.position;
    switch (state) {
      case BrainState.graze:
      case BrainState.wander:
        if (_timer <= 0 || position.distanceTo(_goal) < 0.5 * size + 0.3) {
          _pickGoal();
          _timer = 4 + _random.nextDouble() * 8;
          state = _random.nextDouble() < 0.4
              ? BrainState.graze
              : BrainState.wander;
        }
        final to = _goal - position;
        if (state == BrainState.graze && to.length < 3) {
          eating = _random.nextDouble() < 0.5;
        } else if (to.length > 0.01) {
          desiredVelocity.setFrom(to.normalized() * walkSpeed);
        }
      case BrainState.curious:
        final to = near!.position - position;
        final stop = 6.0;
        if (to.length > stop) {
          desiredVelocity.setFrom(to.normalized() * walkSpeed);
        }
      case BrainState.flee:
        if (near != null) {
          final away = (position - near.position)..normalize();
          desiredVelocity.setFrom(away * runSpeed);
          lookAt = near.position; // mira atrás mientras huye
        }
      case BrainState.warn:
        lookAt = near?.position;
      case BrainState.sleep:
      case BrainState.calm:
      case BrainState.follow:
        break;
    }
  }

  void _pickGoal() {
    final a = _random.nextDouble() * 2 * math.pi;
    final r = homeRadius * math.sqrt(_random.nextDouble());
    // Sobre el plano tangente del hogar (sin conocer el mundo).
    var t = up.cross(Vector3(0, 0, 1));
    if (t.length2 < 1e-6) t = up.cross(Vector3(1, 0, 0));
    t.normalize();
    final b = up.cross(t)..normalize();
    _goal
      ..setFrom(home)
      ..addScaled(t, math.cos(a) * r)
      ..addScaled(b, math.sin(a) * r);
  }
}
