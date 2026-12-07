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
    this.hidden = false,
  });
  final Vector3 position;
  final PlayerMotion motion;
  final int id;

  /// Algo tapa la vista (una loma, un árbol, una roca; §5.2.1): no te ve
  /// y te oye menos.
  final bool hidden;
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

  /// A quién sigue tras darle de comer (`criaturas.md` §17.2); null: a
  /// nadie. Lo pone quien la maneja antes de [decide].
  Vector3? trail;

  /// Lugares que evita al pasear (`criaturas.md` §18.2): el agua para las
  /// de tierra, la tierra para las acuáticas. null: ninguno.
  bool Function(Vector3 p)? avoid;

  /// Intentos para encontrar una meta que no evite.
  static const avoidTries = 4;

  /// Distancia a la que sigue a [trail] (u).
  double get trailGap => 2.5 + size;

  /// Lo que pide al cuerpo.
  final Vector3 desiredVelocity = Vector3.zero();
  Vector3? lookAt;
  bool eating = false;

  /// Vista: cono de 200° y 20 u (10 de noche). §5.2.1 (2026-12-07: antes
  /// 220° y 35/18 u, te veían desde demasiado lejos).
  static const viewAngle = 200 * math.pi / 180;
  static double viewRange({required bool night}) => night ? 10 : 20;

  /// Oído según cómo se mueve el jugador (§5.2.1; antes el doble).
  static double hearing(PlayerMotion m) => switch (m) {
    PlayerMotion.still => 0,
    PlayerMotion.crouched => 2,
    PlayerMotion.walking => 6,
    PlayerMotion.running => 12,
    PlayerMotion.flyingLow => 20,
  };

  /// Escondido detrás de algo se oye a esta fracción.
  static const muffled = 0.5;

  /// Solo te advierte o huye si irrumpes a menos de esto (antes 10).
  static const provokeRange = 6.0;

  /// Su territorio: [homeRadius] × esto alrededor del hogar. Fuera no
  /// advierte ni te sigue, y si se salió, vuelve.
  static const territoryScale = 1.5;

  double get territory => homeRadius * territoryScale;

  /// Si [p] está dentro de su territorio.
  bool inTerritory(Vector3 p) => p.distanceTo(home) <= territory;

  /// Si [player] lo percibe desde [position] mirando a [forward].
  static bool perceives(
    PlayerSighting player,
    Vector3 position,
    Vector3 forward, {
    double nightness = 0,
  }) {
    final d = player.position.distanceTo(position);
    final hear = hearing(player.motion) * (player.hidden ? muffled : 1);
    if (d < hear) return true;
    if (player.hidden || d >= viewRange(night: nightness > 0.5)) return false;
    if (d < 1e-6) return true;
    final to = (player.position - position)..scale(1 / d);
    return math.acos(to.dot(forward).clamp(-1, 1)) < viewAngle / 2;
  }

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
      if (perceives(p, position, forward, nightness: nightness)) {
        near = p;
        nearD = d;
      }
    }
    // Fuera de su territorio no le importas (§5.2.1).
    final mine = near != null && inTerritory(near.position);
    final abrupt = near != null &&
        (near.motion == PlayerMotion.running ||
            near.motion == PlayerMotion.flyingLow) &&
        nearD < provokeRange;
    // Se salió de su territorio (siguiéndote o huyendo): vuelve a casa.
    // Si te sigue porque le diste de comer, no: va contigo (§17.2).
    final trail = this.trail;
    final strayed = !inTerritory(position) && trail == null;

    if (calmWindow) {
      state = BrainState.calm;
    } else if (state == BrainState.sleep) {
      // Duerme hasta su hora o un ruido fuerte cerca (no si es dormilona).
      final loud = abrupt && temperament != Temperament.sleepy;
      if (!sleepyNow(nightness) || loud) state = BrainState.graze;
    } else if (abrupt &&
        (mine || temperament != Temperament.territorial)) {
      state = switch (temperament) {
        Temperament.shy || Temperament.curious => BrainState.flee,
        Temperament.territorial => peaceful ? state : BrainState.warn,
        Temperament.sleepy => state,
      };
      if (!peaceful || temperament != Temperament.territorial) _timer = 3;
    } else if (trail != null &&
        state != BrainState.flee &&
        state != BrainState.sleep) {
      // Le diste de comer: te sigue y no te advierte (§17.2).
      state = BrainState.curious;
    } else if (state == BrainState.warn && (near == null || !mine)) {
      // Te escondiste o saliste de su terreno: se calma.
      state = BrainState.graze;
      _timer = 0;
    } else if (strayed && state != BrainState.flee) {
      // Vuelve a casa caminando.
      state = BrainState.wander;
      _goal.setFrom(home);
      _timer = 8;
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
        mine &&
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
        final target = trail ?? near!.position;
        lookAt = target;
        final to = target - position;
        final stop = trail != null ? trailGap : 6.0;
        if (to.length > stop) {
          // Si se queda atrás, trota para alcanzarte.
          final pace = trail != null && to.length > stop + 4
              ? runSpeed * 0.7
              : walkSpeed;
          desiredVelocity.setFrom(to.normalized() * pace);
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
    final no = avoid;
    for (var i = 0; i < avoidTries; i++) {
      _pickGoalOnce();
      if (no == null || !no(_goal)) return;
    }
    // Nada mejor alrededor: se queda en casa.
    _goal.setFrom(home);
  }

  void _pickGoalOnce() {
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
