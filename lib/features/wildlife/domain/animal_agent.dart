import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'game_animals.dart';

/// Qué hace un animal (`pesca_y_cocina.md` §3.3).
enum AnimalState { graze, walk, alert, flee, dying }

/// Lo que el animal pregunta del mundo (como `FlightWorld`, sin conocerlo).
abstract interface class AnimalGround {
  /// Radio del suelo en la dirección unitaria [d].
  double floorRadius(Vector3 d);

  /// Hay agua en [d].
  bool isWater(Vector3 d);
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
  })  : _rand = math.Random(seed),
        _groundT = groundPhase {
    position.setFrom(home);
    _goal.setFrom(home);
    _stateT = 1 + _rand.nextDouble() * 4;
    final up = home.normalized();
    var t = up.cross(Vector3(0, 1, 0));
    if (t.length2 < 1e-6) t = up.cross(Vector3(1, 0, 0));
    heading.setFrom(t..normalize());
  }

  final int id;
  final AnimalDef def;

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

  /// Golpes que lleva.
  int wounds = 0;

  /// Muerte: segundos desde que cayó (−1 vivo).
  double dyingT = -1;

  /// Aparecer (0 → 1 en 0,8 s).
  double fade = 0;

  final Vector3 _goal = Vector3.zero();
  double _groundT;
  double _radius = 0, _radiusTarget = 0;
  double _zig = 0;

  // Temporales (sin `Vector3` nuevos por cuadro).
  final Vector3 _up = Vector3.zero(),
      _want = Vector3.zero(),
      _tmp = Vector3.zero(),
      _ahead = Vector3.zero();

  bool get dead => dyingT >= 0;

  /// Distancia de alerta: la mitad si el jugador va despacio.
  double alertRange(double playerSpeed) =>
      playerSpeed < 1 ? def.alert * 0.5 : def.alert;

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
    return false;
  }

  /// Un paso de [dt] con el jugador en [player] yendo a [playerSpeed].
  void step(double dt, Vector3 player, double playerSpeed, AnimalGround g) {
    fade = math.min(1, fade + dt / 0.8);
    if (dead) {
      dyingT += dt;
      return;
    }
    _up
      ..setFrom(position)
      ..normalize();
    final dPlayer = position.distanceTo(player);
    final range = alertRange(playerSpeed);
    _stateT -= dt;

    switch (state) {
      case AnimalState.graze:
        speed = _ease(speed, 0, 8, dt);
        if (dPlayer < range) {
          _enter(AnimalState.alert, 0.6);
        } else if (_stateT <= 0) {
          _pickGoal();
          _enter(AnimalState.walk, 8);
        }
      case AnimalState.walk:
        speed = _ease(speed, def.walkSpeed * size, 4, dt);
        _want
          ..setFrom(_goal)
          ..sub(position);
        if (dPlayer < range) {
          _enter(AnimalState.alert, 0.6);
        } else if (_want.length < 0.05 || _stateT <= 0) {
          _enter(AnimalState.graze, 2 + _rand.nextDouble() * 4);
        } else {
          _turnToward(_want, 3, dt);
        }
      case AnimalState.alert:
        speed = _ease(speed, 0, 10, dt);
        _want
          ..setFrom(player)
          ..sub(position);
        _turnToward(_want, 4, dt);
        if (dPlayer > range * 1.3) {
          _enter(AnimalState.graze, 1 + _rand.nextDouble() * 2);
        } else if (_stateT <= 0) {
          _enter(AnimalState.flee, 3);
        }
      case AnimalState.flee:
        speed = _ease(speed, def.fleeSpeed, 6, dt);
        _want
          ..setFrom(position)
          ..sub(player);
        if (def.kind == AnimalKind.rabbit) {
          // Zigzag del conejo.
          _zig += dt * 5;
          _up.crossInto(_want, _tmp);
          _want.addScaled(_tmp, math.sin(_zig) * 0.8);
        }
        _turnToward(_want, 8, dt);
        if (dPlayer > def.alert * 3 && _stateT <= 0) {
          _enter(AnimalState.graze, 1 + _rand.nextDouble() * 3);
        }
      case AnimalState.dying:
        break;
    }

    final targetHead =
        state == AnimalState.graze && _stateT > 0.5 ? 1.0 : 0.0;
    headDown = _ease(headDown, targetHead, 3, dt);
    alertness = _ease(
        alertness, state == AnimalState.alert ? 1.0 : 0.0, 6, dt);

    // Avanzar sobre la esfera; no entrar al agua.
    if (speed > 1e-4) {
      final step = speed * dt;
      position.addScaled(heading, step);
      gait += step / (def.length * size * 1.4);
    }
    _groundT -= dt;
    if (_groundT <= 0) {
      _groundT = 0.2;
      _ahead
        ..setFrom(position)
        ..addScaled(heading, 0.4)
        ..normalize();
      if (g.isWater(_ahead) && state != AnimalState.dying) {
        // Agua adelante: media vuelta.
        heading.negate();
        if (state == AnimalState.walk) _pickGoal();
      }
      _tmp
        ..setFrom(position)
        ..normalize();
      _radiusTarget = g.floorRadius(_tmp);
      if (_radius == 0) _radius = _radiusTarget;
    }
    // Hasta la primera consulta del suelo (_groundT empieza desfasado)
    // _radius vale 0: escalar con eso llevaba al animal al centro del
    // planeta y de ahí a NaN, que congelaba el juego entero.
    if (_radius == 0) {
      _radiusTarget = g.floorRadius(_tmp
        ..setFrom(position)
        ..normalize());
      _radius = _radiusTarget;
    }
    _radius = _ease(_radius, _radiusTarget, 10, dt);
    final len = position.length;
    if (len > 0 && _radius > 0) position.scale(_radius / len);
    // Que la cabeza siga tangente al nuevo arriba.
    _up
      ..setFrom(position)
      ..normalize();
    heading.addScaled(_up, -heading.dot(_up));
    if (heading.length2 > 1e-12) heading.normalize();
    _recover();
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
