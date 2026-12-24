import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../../core/math/head_aim.dart';
import 'game_animals.dart';

/// Qué hace un animal (`pesca_y_cocina.md` §3.3 y §13.3–13.4).
/// [back]: vuelve caminando a su casa pasado el susto. [sleep]: echado.
/// [waking]: se levanta (0,5 s) y después huye o pasea.
enum AnimalState { graze, walk, alert, flee, back, sleep, waking, dying }

/// Lo que el animal pregunta del mundo (como `FlightWorld`, sin conocerlo).
abstract interface class AnimalGround {
  /// Radio del suelo en la dirección unitaria [d].
  double floorRadius(Vector3 d);

  /// Hay agua en [d].
  bool isWater(Vector3 d);
}

/// Un suelo que sabe el de cada animal por la altura de sus pies
/// (`fauna_por_planeta.md` §8.1): lo picado de su propia sección, no la
/// del viajero. NaN: ahí no hay malla todavía (da la vuelta).
abstract interface class AnimalGroundAt {
  double floorRadiusAt(Vector3 d, double feet);
}

/// Un animal vivo: casa, posición sobre el suelo y su cerebro de fórmulas
/// (§3.3). Sin física: camina sobre la esfera y se apoya en el suelo, que
/// consulta a 5 Hz (escalonado entre animales).
class AnimalAgent {
  AnimalAgent({
    required this.id,
    required this.def,
    required this.home,
    required this.size,
    required int seed,
    double groundPhase = 0,
    this.group = -1,
  })  : _rand = math.Random(seed),
        _groundT = groundPhase {
    position.setFrom(home);
    _goal.setFrom(home);
    _stateT = 1 + _rand.nextDouble() * 4;
    sleepThreshold = 0.35 + 0.3 * _rand.nextDouble();
    _idlePhase = _rand.nextDouble() * 20;
    final up = home.normalized();
    var t = up.cross(Vector3(0, 1, 0));
    if (t.length2 < 1e-6) t = up.cross(Vector3(1, 0, 0));
    heading.setFrom(t..normalize());
  }

  final int id;
  final AnimalDef def;

  /// Grupo de la manada (−1: va solo). Al huir uno, huye el grupo (§13.3).
  final int group;

  /// Noche a la que cambia de despierto a dormido (0,35–0,65, §13.4).
  late final double sleepThreshold;

  /// Casa (sobre el suelo).
  final Vector3 home;
  final double size;
  final math.Random _rand;

  final Vector3 position = Vector3.zero();

  /// Hacia dónde mira (tangente al suelo, unitario).
  final Vector3 heading = Vector3(1, 0, 0);

  AnimalState state = AnimalState.graze;
  double _stateT = 0;
  double speed = 0;

  /// Paso: avanza con la distancia recorrida (para las patas).
  double gait = 0;

  /// Cabeza baja al comer (0–1) y alerta (0–1), suavizadas.
  double headDown = 0, alertness = 0;

  /// Giro de la cabeza respecto del cuerpo (rad, + a la derecha),
  /// echado (0 de pie, 1 dormido), agachado antes de huir (0–1) y giro
  /// del rumbo (rad/s, + a la derecha, para inclinarse en las curvas).
  /// Todo suavizado. La cabeza va con `HeadAim` (`criaturas.md` §4.5.5):
  /// topes, resorte exacto y meta estable, sin saltar de un lado al otro
  /// cuando la amenaza queda detrás.
  double sleepK = 0, crouch = 0, turnRate = 0;
  double get lookYaw => _aim.yaw;
  late final HeadAim _aim = HeadAim(
    const HeadLimits(yawMax: lookMax, omega: 9).scaled(def.length * size),
  );

  /// Tope del giro de la cabeza (rad, ~70°, `pesca_y_cocina.md` §13.3).
  static const lookMax = 1.2;

  /// Nocturno de día ya en su casa: se desvanece (§13.4).
  bool hidden = false;

  /// Huyó este paso (para contagiar a la manada).
  bool startedFleeing = false;

  /// De qué huye o a qué mira (la amenaza de este paso).
  Vector3 get threat => _threat;

  /// Golpes que lleva.
  int wounds = 0;

  /// Muerte: segundos desde que cayó (−1 vivo).
  double dyingT = -1;

  /// Aparecer (0 → 1 en 0,8 s).
  double fade = 0;

  final Vector3 _goal = Vector3.zero();

  /// Dónde estaba antes de avanzar este paso.
  final Vector3 _from = Vector3.zero();

  /// Se vuelve a preguntar el suelo al moverse más que esto (u).
  static const groundReuse = 0.01;

  /// La última consulta del suelo y dónde se hizo.
  double _floorAt = double.nan;
  final Vector3 _floorFrom = Vector3.zero();
  double _groundT;
  double _radius = 0, _radiusTarget = 0;
  double _zig = 0;
  double _idlePhase = 0, _clock = 0;
  double _threatDist = double.infinity, _closing = 0;
  double _panicIn = -1;
  bool _wakeToFlee = false, _glancing = false;
  bool _hideAtHome = false;
  final Vector3 _threat = Vector3.zero(), _panicFrom = Vector3.zero();

  // Temporales (sin `Vector3` nuevos por cuadro).
  final Vector3 _up = Vector3.zero(),
      _want = Vector3.zero(),
      _tmp = Vector3.zero(),
      _ahead = Vector3.zero(),
      _prevHeading = Vector3.zero();

  bool get dead => dyingT >= 0;

  /// Lo que avanza en un ciclo de patas (u). Hasta 3 ciclos/s, 1,4
  /// largos; más rápido, la zancada se alarga y el ritmo sube apenas
  /// (potencia 0,32, como `StepPlanner.cyclesFor`): a ritmo fijo un conejo
  /// huyendo daba 30 pasos por segundo y se veía como piezas sueltas.
  double strideAt(double v) {
    final base = def.length * size * 1.4;
    final f = v / base;
    return f <= 3 ? base : v / (3 * math.pow(f / 3, 0.32));
  }

  /// Granja (`granja.md` §5.4): a quien sigue (atraído con comida; no
  /// huye mientras tanto) y cuánto le queda dormido por un dardo.
  Vector3? lead;
  double drowsy = 0;

  /// Lo atraen o lo durmieron: no le teme a nada.
  bool get calm => lead != null || drowsy > 0;

  /// Distancia de alerta: la mitad si el jugador va despacio.
  double alertRange(double playerSpeed) =>
      playerSpeed < 1 ? def.alert * 0.5 : def.alert;

  /// Escondido detrás de algo (`pesca_y_cocina.md` §13.3.1): solo te oye,
  /// a esta fracción de la distancia de alerta.
  static const hiddenScale = 0.4;

  /// Recibe un golpe. Devuelve true si murió con este.
  bool hit(int damage) {
    if (dead) return false;
    wounds += damage;
    if (wounds >= def.hits) {
      state = AnimalState.dying;
      dyingT = 0;
      speed = 0;
      return true;
    }
    state = AnimalState.flee;
    _stateT = 4;
    sleepK = math.min(sleepK, 0.3);
    return false;
  }

  /// Un compañero de manada huyó de [from]: huye en [delay] s (§13.3).
  void panic(Vector3 from, double delay) {
    if (dead || state == AnimalState.flee || _panicIn >= 0) return;
    _panicIn = delay;
    _panicFrom.setFrom(from);
  }

  /// Un paso de [dt] con el jugador en [player] yendo a [playerSpeed].
  /// El ave ([bird] a [birdSpeed]) también asusta (§13.3); [mounted]:
  /// el jugador va en el ave y solo cuenta ella. [night]: 0 día, 1 noche.
  void step(double dt, Vector3 player, double playerSpeed, AnimalGround g,
      {Vector3? bird,
      double birdSpeed = 0,
      bool mounted = false,
      double night = 0,
      bool playerHidden = false}) {
    fade = math.min(1, fade + dt / 0.8);
    startedFleeing = false;
    if (dead) {
      dyingT += dt;
      return;
    }
    _clock += dt;
    _up
      ..setFrom(position)
      ..normalize();
    _prevHeading.setFrom(heading);

    // La amenaza que más asusta: la de menor distancia / alerta.
    if (drowsy > 0) {
      drowsy = math.max(0, drowsy - dt);
      if (state != AnimalState.sleep) _goToSleep();
    }
    var range = alertRange(playerSpeed) * (playerHidden ? hiddenScale : 1);
    var dist =
        mounted || calm ? double.infinity : position.distanceTo(player);
    var threatSpeed = playerSpeed;
    _threat.setFrom(player);
    if (bird != null && !calm) {
      final br = birdSpeed > 4 ? def.alert * 1.6 : alertRange(birdSpeed);
      final bd = position.distanceTo(bird);
      if (bd / br < dist / range) {
        range = br;
        dist = bd;
        threatSpeed = birdSpeed;
        _threat.setFrom(bird);
      }
    }
    if (dt > 0 && _threatDist.isFinite && dist.isFinite) {
      _closing = _ease(_closing, (_threatDist - dist) / dt, 4, dt);
    }
    _threatDist = dist;
    final awake = drowsy <= 0 && Animals.awake(def, night, sleepThreshold);
    _stateT -= dt;

    if (_panicIn >= 0) {
      _panicIn -= dt;
      if (_panicIn < 0) {
        _threat.setFrom(_panicFrom);
        _flee(3);
      }
    }

    if (!_followLead(dt)) {
      switch (state) {
        case AnimalState.graze:
          speed = _ease(speed, 0, 8, dt);
          if (dist < range) {
            _enter(AnimalState.alert, 4);
          } else if (!awake) {
            _goToSleep();
          } else if (_stateT <= 0) {
            _pickGoal();
            _enter(AnimalState.walk, 8);
          }
        case AnimalState.walk:
          speed = _ease(speed, def.walkSpeed * size, 4, dt);
          _want
            ..setFrom(_goal)
            ..sub(position);
          if (dist < range) {
            _enter(AnimalState.alert, 4);
          } else if (!awake) {
            _goToSleep();
          } else if (_want.length < 0.05 || _stateT <= 0) {
            _enter(AnimalState.graze, 2 + _rand.nextDouble() * 4);
          } else {
            _turnToward(_want, 3, dt);
          }
        case AnimalState.alert:
          speed = _ease(speed, 0, 10, dt);
          // Primero la cabeza; el cuerpo solo si queda muy de costado.
          _want
            ..setFrom(_threat)
            ..sub(position);
          if (_yawTo(_want).abs() > 1.0) _turnToward(_want, 1.5, dt);
          final held = 4 - _stateT;
          if (dist < range * 0.6 ||
              (held > 0.6 && (_closing > 0.3 || threatSpeed > 3))) {
            _flee(3);
          } else if (dist > range * 1.3 || _stateT <= 0) {
            // Se quedó quieto: vuelve a comer, con ojeadas.
            _enter(AnimalState.graze, 2 + _rand.nextDouble() * 2);
          }
        case AnimalState.flee:
          speed = _ease(speed, def.fleeSpeed, 6, dt);
          _want
            ..setFrom(position)
            ..sub(_threat);
          if (def.kind == AnimalKind.rabbit || def.kind == AnimalKind.fox) {
            // Zigzag del conejo (y un poco del zorro).
            _zig += dt * 5;
            _up.crossInto(_want, _tmp);
            _want.addScaled(
                _tmp, math.sin(_zig) * (def.kind == AnimalKind.fox ? 0.3 : 0.8));
          }
          _turnToward(_want, 8, dt);
          if (position.distanceTo(_threat) > def.alert * 3 && _stateT <= 0) {
            _enter(AnimalState.back, 30);
          }
        case AnimalState.back:
          // Vuelve a casa caminando, un poco más rápido que al pasear.
          speed = _ease(speed, def.walkSpeed * size * 1.4, 3, dt);
          _want
            ..setFrom(home)
            ..sub(position);
          if (dist < range) {
            _enter(AnimalState.alert, 4);
          } else if (_want.length < 0.6 || _stateT <= 0) {
            if (_hideAtHome) {
              hidden = true;
              _enter(AnimalState.graze, 99);
            } else {
              _enter(AnimalState.graze, 1 + _rand.nextDouble() * 3);
            }
          } else {
            _turnToward(_want, 3, dt);
          }
        case AnimalState.sleep:
          speed = _ease(speed, 0, 6, dt);
          if (dist < range * 0.35) {
            _enter(AnimalState.waking, 0.5);
            _wakeToFlee = true;
          } else if (awake) {
            _enter(AnimalState.waking, 1.0);
            _wakeToFlee = false;
          }
        case AnimalState.waking:
          speed = 0;
          if (_stateT <= 0) {
            if (_wakeToFlee) {
              _flee(3);
            } else {
              _enter(AnimalState.graze, 1 + _rand.nextDouble() * 2);
            }
          }
        case AnimalState.dying:
          break;
      }
    }

    _updateLook(dt, dist, range);
    final targetHead =
        (state == AnimalState.graze && _stateT > 0.5 && !_glancing) ||
                state == AnimalState.sleep
            ? 1.0
            : 0.0;
    headDown = _ease(headDown, targetHead, 3, dt);
    alertness = _ease(
        alertness, state == AnimalState.alert ? 1.0 : 0.0, 6, dt);
    final lying = state == AnimalState.sleep;
    sleepK = _ease(sleepK, lying ? 1.0 : 0.0,
        state == AnimalState.waking && _wakeToFlee ? 8 : 2, dt);
    // Se agacha si la amenaza se acerca (anticipa la huida).
    final wantCrouch = state == AnimalState.alert
        ? (_closing.clamp(0.0, 1.0) * 0.6 +
            (1 - (dist / range).clamp(0.0, 1.0)) * 0.4)
        : 0.0;
    crouch = _ease(crouch, wantCrouch, 6, dt);

    // Avanzar sobre la esfera; no entrar al agua.
    _from.setFrom(position);
    if (speed > 1e-4) {
      final step = speed * dt;
      position.addScaled(heading, step);
      gait += step / strideAt(speed);
    }
    _groundT -= dt;
    if (_groundT <= 0) {
      // El agua, a 5 Hz cerca o huyendo; lejos y tranquilo, 2,5 Hz.
      _groundT = dist > 12 && state != AnimalState.flee ? 0.4 : 0.2;
      _ahead
        ..setFrom(position)
        ..addScaled(heading, 0.4)
        ..normalize();
      if (g.isWater(_ahead) && state != AnimalState.dying) {
        // Agua adelante: media vuelta.
        heading.negate();
        if (state == AnimalState.walk) _pickGoal();
      }
    }
    // El suelo, en cada paso (`fauna_por_planeta.md` §8.1): antes se
    // tomaba cada 0,2–0,4 s y se suavizaba, y huyendo por una loma el
    // animal se enterraba y desaparecía. Caché: quieto (menos de
    // [groundReuse] desde la última consulta) no pregunta.
    var floor = _floorAt;
    if (_floorFrom.distanceToSquared(position) > groundReuse * groundReuse ||
        !_floorAt.isFinite) {
      _tmp
        ..setFrom(position)
        ..normalize();
      floor = g is AnimalGroundAt && _radius > 0
          ? (g as AnimalGroundAt).floorRadiusAt(_tmp, _radius)
          : g.floorRadius(_tmp);
      _floorAt = floor;
      _floorFrom.setFrom(position);
    }
    if (!floor.isFinite) {
      // Ahí no hay suelo mallado (lo picado aún sin malla): no entra, da
      // la vuelta.
      position.setFrom(_from);
      heading.negate();
      if (state == AnimalState.walk || state == AnimalState.back) _pickGoal();
      floor = _radius > 0 ? _radius : position.length;
    }
    _radiusTarget = floor;
    // Hasta la primera consulta _radius vale 0: escalar con eso llevaba al
    // animal al centro del planeta y de ahí a NaN.
    if (_radius == 0) _radius = _radiusTarget;
    // Sube al instante (nunca bajo el suelo); al bajar, se suaviza apenas
    // (queda un pelo por encima, nunca por debajo).
    _radius = _radiusTarget >= _radius
        ? _radiusTarget
        : _ease(_radius, _radiusTarget, 30, dt);
    final len = position.length;
    if (len > 0 && _radius > 0) position.scale(_radius / len);
    // Que la cabeza siga tangente al nuevo arriba.
    _up
      ..setFrom(position)
      ..normalize();
    heading.addScaled(_up, -heading.dot(_up));
    if (heading.length2 > 1e-12) heading.normalize();
    if (dt > 0) {
      _prevHeading.crossInto(heading, _tmp);
      final yawRate = math.asin(_tmp.dot(_up).clamp(-1.0, 1.0)) / dt;
      turnRate = _ease(turnRate, yawRate.clamp(-6.0, 6.0), 6, dt);
    }
    _recover();
  }

  void _flee(double t) {
    if (state != AnimalState.flee) startedFleeing = true;
    _panicIn = -1;
    _enter(AnimalState.flee, t);
  }

  /// Tope de lo rápido que sigue a [lead], en partes de su huida: 0,7
  /// con comida; atado con el lazo, 1 (sigue a la montura,
  /// `fauna_por_planeta.md` §3).
  double leadPace = 0.7;

  /// Sigue a [lead] (`granja.md` §5.4): camina detrás, a 0,5 u más su
  /// largo. false si no hay a quién seguir (o duerme).
  bool _followLead(double dt) {
    final l = lead;
    if (l == null || drowsy > 0) return false;
    _want
      ..setFrom(l)
      ..sub(position);
    _want.addScaled(_up, -_want.dot(_up));
    final gap = _want.length;
    final keep = 0.5 + def.length * size;
    if (gap > keep) {
      if (state != AnimalState.walk) _enter(AnimalState.walk, 1);
      final want = math.min(def.fleeSpeed * leadPace,
          def.walkSpeed * size * (1 + 2 * (gap - keep)));
      speed = _ease(speed, want, 5, dt);
      _turnToward(_want, 5, dt);
    } else {
      if (state != AnimalState.graze) _enter(AnimalState.graze, 1);
      speed = _ease(speed, 0, 8, dt);
    }
    return true;
  }

  void _goToSleep() {
    if (def.activity == AnimalActivity.night) {
      // Nocturno de día: a su madriguera y se desvanece.
      _hideAtHome = true;
      _enter(AnimalState.back, 30);
    } else {
      _enter(AnimalState.sleep, 0);
    }
  }

  /// Giro de la cabeza: a la amenaza en alerta, de reojo al comer cerca de
  /// ella, acurrucado al dormir y mirando alrededor al pasear.
  void _updateLook(double dt, double dist, double range) {
    var want = 0.0;
    _glancing = false;
    switch (state) {
      case AnimalState.alert:
        _want
          ..setFrom(_threat)
          ..sub(position);
        want = _yawTo(_want);
      case AnimalState.sleep:
        want = (id.isEven ? 1 : -1) * 0.9;
      case AnimalState.graze:
        if (dist < range * 2 && math.sin(_clock * 0.9 + _idlePhase) > 0.6) {
          // Ojeada: levanta la cabeza y mira.
          _want
            ..setFrom(_threat)
            ..sub(position);
          want = _yawTo(_want);
          _glancing = true;
        } else {
          want = 0.5 * math.sin(_clock * 0.35 + _idlePhase);
        }
      case AnimalState.walk:
      case AnimalState.back:
        want = 0.3 * math.sin(_clock * 0.5 + _idlePhase);
      default:
        want = 0;
    }
    _aim.step(dt, wantYaw: want);
  }

  /// Ángulo (rad, + a la derecha) de [v] respecto del rumbo, en el plano
  /// del suelo (derecha = arriba × adelante, como el marco del dibujo).
  double _yawTo(Vector3 v) {
    final f = v.dot(heading);
    _up.crossInto(heading, _tmp);
    final r = v.dot(_tmp);
    if (f == 0 && r == 0) return 0;
    return math.atan2(r, f);
  }

  /// Red de seguridad: si algo dejó la posición o el rumbo sin número
  /// (NaN o infinito), vuelve a su casa en vez de contagiar al mundo.
  void _recover() {
    if (_finite(position) && _finite(heading) && heading.length2 > 0.5) return;
    position.setFrom(home);
    _radius = 0;
    _radiusTarget = 0;
    speed = 0;
    final up = home.normalized();
    var t = up.cross(Vector3(0, 1, 0));
    if (t.length2 < 1e-6) t = up.cross(Vector3(1, 0, 0));
    heading.setFrom(t..normalize());
  }

  static bool _finite(Vector3 v) =>
      v.x.isFinite && v.y.isFinite && v.z.isFinite;

  void _enter(AnimalState s, double t) {
    state = s;
    _stateT = t;
  }

  void _pickGoal() {
    // Un punto a ≤ 3 u de la casa.
    final up = home.normalized();
    var t = up.cross(Vector3(0, 1, 0));
    if (t.length2 < 1e-6) t = up.cross(Vector3(1, 0, 0));
    t.normalize();
    final b = up.cross(t);
    final a = _rand.nextDouble() * 2 * math.pi;
    final r = 3 * math.sqrt(_rand.nextDouble());
    _goal
      ..setFrom(home)
      ..addScaled(t, math.cos(a) * r)
      ..addScaled(b, math.sin(a) * r);
  }

  void _turnToward(Vector3 want, double rate, double dt) {
    // Proyecta al plano tangente y gira la cabeza hacia ahí.
    want.addScaled(_up, -want.dot(_up));
    if (want.length2 < 1e-10) return;
    want.normalize();
    final k = 1 - math.exp(-rate * dt);
    heading
      ..scale(1 - k)
      ..addScaled(want, k);
    if (heading.length2 < 1e-10) heading.setFrom(want);
    heading.normalize();
  }

  static double _ease(double v, double to, double rate, double dt) =>
      v + (to - v) * (1 - math.exp(-rate * dt));
}
