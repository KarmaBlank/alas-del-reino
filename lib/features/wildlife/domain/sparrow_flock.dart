import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'animal_agent.dart';

/// Un resorte amortiguado a paso fijo (1/120 s), para las alas de las aves
/// chicas: aletean con inercia y rebotan al plegarse (como el ave,
/// `pesca_y_cocina.md` §13.5). Dart puro.
class SmallSpring {
  SmallSpring(this.stiffness, this.damping);
  final double stiffness, damping;
  double value = 0, _velocity = 0, _left = 0;

  void step(double target, double dt) {
    const h = 1 / 120;
    _left += math.min(dt, 0.1);
    final c = 2 * damping * math.sqrt(stiffness);
    while (_left >= h) {
      _left -= h;
      _velocity += (stiffness * (target - value) - c * _velocity) * h;
      value += _velocity * h;
    }
  }
}

/// Un gorrión de la bandada (§13.2).
class FlockBird {
  FlockBird(this.offset, this.seed);

  /// Lugar propio en la bandada (u, relativo al guía) y número propio.
  final Vector3 offset;
  final double seed;

  final Vector3 position = Vector3.zero(), velocity = Vector3.zero();

  /// Hacia dónde mira en el suelo (tangente).
  final Vector3 heading = Vector3(1, 0, 0);

  bool onGround = true;

  /// Ala abierta (0 plegada – 1 abierta, con resorte) y fase del aleteo.
  final SmallSpring wing = SmallSpring(900, 0.35);
  double flap = 0;

  /// Batiendo (1) o planeando (0), suavizado.
  double beat = 0;

  /// Saltito: tiempo hasta el próximo, progreso (0–1, −1 quieto) y
  /// picoteo (0–1).
  double hopIn = 0, hop = -1, peck = 0;
  final Vector3 _hopFrom = Vector3.zero(), _hopTo = Vector3.zero();

  /// Espera para despegar (cadena, s) y giro (rad/s) para inclinarse.
  double takeoffIn = -1, turnRate = 0;

  /// Radio del suelo bajo el ave.
  double groundR = 0;
}

/// Qué hace la bandada.
enum FlockState { feeding, flying, away }

/// Una bandada de gorriones (§13.2): picotean dando saltitos, despegan
/// juntos en cadena si pasas cerca, vuelan en arco, dan la vuelta y se
/// vuelven a posar cerca de su casa. De noche se van.
class SparrowFlock {
  SparrowFlock({
    required this.id,
    required this.home,
    required int count,
    required int seed,
    this.length = 0.04,
  }) : _rand = math.Random(seed) {
    spot.setFrom(home);
    for (var i = 0; i < count; i++) {
      final b = FlockBird(
          Vector3(_rand.nextDouble() * 2 - 1, _rand.nextDouble() * 2 - 1,
                  _rand.nextDouble() * 2 - 1)
            ..scale(0.6),
          _rand.nextDouble() * 100);
      _place(b, spot, 1.0);
      b.hopIn = _rand.nextDouble() * 1.5;
      birds.add(b);
    }
  }

  final int id;
  final Vector3 home;
  final double length;
  final math.Random _rand;
  final List<FlockBird> birds = [];

  /// Dónde come ahora (cerca de la casa).
  final Vector3 spot = Vector3.zero();

  FlockState state = FlockState.feeding;

  /// Fundido de la bandada (0–1): aparecer, irse de rango, la noche.
  double fade = 0;

  /// Alerta al jugador a pie (u) y al ave (u).
  static const alertPlayer = 3.0, alertBird = 6.0;

  // Camino del guía: Bézier cúbica de [_p0] a [_p3] en [_flightTime] s.
  final Vector3 _p0 = Vector3.zero(),
      _p1 = Vector3.zero(),
      _p2 = Vector3.zero(),
      _p3 = Vector3.zero(),
      _up = Vector3.zero(),
      _tmp = Vector3.zero(),
      _want = Vector3.zero(),
      _side = Vector3.zero();
  double _flightT = 0, _flightTime = 8;
  bool _needGround = true;
  static final Vector3 _xAxis = Vector3(1, 0, 0), _zAxis = Vector3(0, 0, 1);

  /// Avanza [dt]. [player], [bird]: amenazas; [night] 0–1; [visible]:
  /// la bandada está en rango (si no, se desvanece).
  void step(double dt, Vector3 player, double playerSpeed, Vector3? bird,
      double night, AnimalGround g,
      {bool visible = true, double nightThreshold = 0.55}) {
    final wantAway = night > nightThreshold;
    if (_needGround) {
      // Recién puestos: cada uno sobre el suelo real.
      _needGround = false;
      for (final b in birds) {
        _projectToGround(b.position, g);
        b.groundR = b.position.length;
      }
    }
    // Al irse de noche, se desvanecen pasados 3 s de vuelo.
    final fadeTarget =
        visible && !(state == FlockState.away && _flightT > 3) ? 1.0 : 0.0;
    fade = (fade + (fadeTarget > fade ? dt / 1.0 : -dt / 1.5))
        .clamp(0.0, 1.0);

    if (state == FlockState.away) {
      if (!wantAway) {
        // Amanece: vuelven a la casa, ya posados (con fundido).
        state = FlockState.feeding;
        spot.setFrom(home);
        for (final b in birds) {
          _place(b, spot, 1.0);
        }
        _needGround = true;
      }
      if (fade <= 0) return;
    }

    if (state == FlockState.feeding) {
      final pr = playerSpeed < 1 ? alertPlayer * 0.5 : alertPlayer;
      var scaredBy = -1.0;
      for (final b in birds) {
        final dp = b.position.distanceTo(player);
        final db = bird == null ? double.infinity : b.position.distanceTo(bird);
        if (dp < pr) scaredBy = math.max(scaredBy, 0);
        if (db < alertBird) scaredBy = math.max(scaredBy, 1);
      }
      if (scaredBy >= 0 || wantAway) {
        _takeOff(scaredBy == 1 ? bird! : player, leave: wantAway);
      }
    }

    if (state == FlockState.flying || state == FlockState.away) {
      _flightT += dt;
      final u = (_flightT / _flightTime).clamp(0.0, 1.0);
      if (u >= 1 && state == FlockState.flying && _allLanded()) {
        state = FlockState.feeding;
      }
    }

    for (final b in birds) {
      _stepBird(b, dt, g);
    }
  }

  bool _allLanded() => birds.every((b) => b.onGround);

  void _takeOff(Vector3 from, {required bool leave}) {
    state = leave ? FlockState.away : FlockState.flying;
    _up
      ..setFrom(spot)
      ..normalize();
    // Lejos de la amenaza, en el plano del suelo.
    _want
      ..setFrom(spot)
      ..sub(from);
    _want.addScaled(_up, -_want.dot(_up));
    if (_want.length2 < 1e-6) _anyTangent(_up, _want);
    _want.normalize();
    _up.crossInto(_want, _side);
    final turn = _rand.nextBool() ? 1.0 : -1.0;
    final far = 8 + 6 * _rand.nextDouble();
    final high = 2 + 2 * _rand.nextDouble();
    _p0
      ..setFrom(spot)
      ..addScaled(_up, 0.3);
    _p1
      ..setFrom(spot)
      ..addScaled(_want, far * 0.6)
      ..addScaled(_up, high);
    if (leave) {
      // Se van a los árboles: lejos y arriba, sin volver.
      _p2
        ..setFrom(spot)
        ..addScaled(_want, far * 1.6)
        ..addScaled(_side, turn * far * 0.4)
        ..addScaled(_up, high * 1.5);
      _p3
        ..setFrom(spot)
        ..addScaled(_want, far * 2.4)
        ..addScaled(_up, high * 2);
      _flightTime = 8;
    } else {
      // Arco, vuelta y de nuevo cerca de la casa.
      _p2
        ..setFrom(spot)
        ..addScaled(_want, far * 0.5)
        ..addScaled(_side, turn * far * 0.9)
        ..addScaled(_up, high * 0.8);
      final a = _rand.nextDouble() * 2 * math.pi;
      _anyTangent(_up, _tmp);
      _up.crossInto(_tmp, _side);
      _p3
        ..setFrom(home)
        ..addScaled(_tmp, math.cos(a) * 2.5)
        ..addScaled(_side, math.sin(a) * 2.5);
      _flightTime = 6 + 6 * _rand.nextDouble();
    }
    _flightT = 0;
    // Despegan en cadena: el más cercano a la amenaza primero.
    final order = [...birds]..sort((a, b) =>
        a.position.distanceTo(from).compareTo(b.position.distanceTo(from)));
    for (var i = 0; i < order.length; i++) {
      order[i].takeoffIn = 0.25 * i / math.max(1, order.length - 1);
    }
  }

  void _stepBird(FlockBird b, double dt, AnimalGround g) {
    _up
      ..setFrom(b.position)
      ..normalize();
    if (b.onGround) {
      b.wing.step(0, dt);
      b.beat = 0;
      if (b.takeoffIn >= 0 && state != FlockState.feeding) {
        b.takeoffIn -= dt;
        if (b.takeoffIn < 0) {
          b.onGround = false;
          b.hop = -1;
          b.velocity
            ..setFrom(_up)
            ..scale(2.5);
        }
        return;
      }
      _groundLife(b, dt, g);
      return;
    }

    // En el aire: sigue al guía (con retraso propio) más su lugar.
    final u = (_flightT / _flightTime).clamp(0.0, 1.0);
    final landing = state == FlockState.flying && u >= 1;
    if (landing) {
      // Se posa en su lugar alrededor del sitio nuevo.
      _want
        ..setFrom(_p3)
        ..addScaled(b.offset, 1.2);
      _projectToGround(_want, g);
      _want.sub(b.position);
    } else {
      _bezier(math.max(0, u - 0.03 * (b.seed % 3)), _want);
      _want
        ..addScaled(b.offset, 1 - 0.6 * u)
        ..sub(b.position);
    }
    final dist = _want.length;
    final maxSpeed = landing ? math.min(5.0, 0.5 + dist * 3) : 5.5;
    if (dist > 1e-6) _want.scale(maxSpeed / dist);
    _tmp.setFrom(b.velocity);
    final k = 1 - math.exp(-(landing ? 6 : 3.5) * dt);
    b.velocity.addScaled(_want..sub(b.velocity), k);
    // Giro (para inclinarse).
    _tmp.crossInto(b.velocity, _side);
    final vv = _tmp.length * b.velocity.length;
    if (vv > 1e-6 && dt > 0) {
      final rate = math.asin((_side.dot(_up) / vv).clamp(-1.0, 1.0)) / dt;
      b.turnRate += (rate.clamp(-5.0, 5.0) - b.turnRate) * k;
    }
    b.position.addScaled(b.velocity, dt);

    // Aleteo: bate al subir o acelerar, planea al bajar.
    final climbing = b.velocity.dot(_up);
    final wantBeat = landing ? 0.6 : (climbing > -0.3 ? 1.0 : 0.15);
    b.beat += (wantBeat - b.beat) * (1 - math.exp(-4 * dt));
    b.flap += dt * (13 + 3 * (b.seed % 1)) * b.beat;
    final open = landing && dist < 0.4
        ? 1.0 // frena con las alas abiertas
        : 0.55 + 0.45 * math.sin(b.flap * 2 * math.pi) * b.beat +
            (1 - b.beat) * 0.4;
    b.wing.step(open, dt);
    // Rumbo en el suelo = dirección de vuelo.
    _tmp.setFrom(b.velocity);
    _tmp.addScaled(_up, -_tmp.dot(_up));
    if (_tmp.length2 > 1e-8) b.heading.setFrom(_tmp.normalized());

    if (landing && dist < 0.03) {
      b.onGround = true;
      b.velocity.setZero();
      b.turnRate = 0;
      b.hopIn = 0.5 + _rand.nextDouble();
      b.groundR = b.position.length;
      if (_allLanded()) spot.setFrom(_p3);
    }
  }

  /// En el suelo: saltitos cortos y picoteo.
  void _groundLife(FlockBird b, double dt, AnimalGround g) {
    b.peck = math.max(0, b.peck - dt * 4);
    if (b.hop >= 0) {
      b.hop += dt / 0.16;
      final t = math.min(1.0, b.hop);
      b.position
        ..setFrom(b._hopFrom)
        ..scale(1 - t)
        ..addScaled(b._hopTo, t);
      final r = b.groundR + math.sin(t * math.pi) * length * 0.8;
      b.position.scale(r / b.position.length);
      if (b.hop >= 1) b.hop = -1;
      return;
    }
    b.hopIn -= dt;
    if (b.hopIn > 0) return;
    b.hopIn = 0.4 + _rand.nextDouble() * 1.1;
    if (_rand.nextDouble() < 0.45) {
      b.peck = 1; // picotea en vez de saltar
      return;
    }
    // Un saltito de 0,05–0,15 u, sin alejarse del sitio.
    _up
      ..setFrom(b.position)
      ..normalize();
    _anyTangent(_up, _tmp);
    _up.crossInto(_tmp, _side);
    final a = _rand.nextDouble() * 2 * math.pi;
    _want
      ..setFrom(_tmp)
      ..scale(math.cos(a))
      ..addScaled(_side, math.sin(a));
    _tmp
      ..setFrom(spot)
      ..sub(b.position);
    if (_tmp.length > 1.2) {
      _want
        ..setFrom(_tmp)
        ..addScaled(_up, -_tmp.dot(_up))
        ..normalize();
    }
    b.heading.setFrom(_want);
    b._hopFrom.setFrom(b.position);
    b._hopTo
      ..setFrom(b.position)
      ..addScaled(_want, 0.05 + 0.1 * _rand.nextDouble());
    _projectToGround(b._hopTo, g);
    b.groundR = b._hopTo.length;
    b.hop = 0;
  }

  void _place(FlockBird b, Vector3 around, double radius) {
    _up
      ..setFrom(around)
      ..normalize();
    _anyTangent(_up, _tmp);
    _up.crossInto(_tmp, _side);
    b.position
      ..setFrom(around)
      ..addScaled(_tmp, b.offset.x * radius)
      ..addScaled(_side, b.offset.z * radius);
    b.groundR = b.position.length; // se corrige al primer saltito
    b.onGround = true;
    b.velocity.setZero();
    b.takeoffIn = -1;
    b.hop = -1;
    b.heading.setFrom(_tmp);
  }

  static void _projectToGround(Vector3 p, AnimalGround g) {
    final len = p.length;
    if (len <= 0) return;
    p.scale(1 / len);
    final r = g.floorRadius(p);
    p.scale(r.isFinite && r > 0 ? r : len);
  }

  void _bezier(double u, Vector3 out) {
    final v = 1 - u;
    out
      ..setFrom(_p0)
      ..scale(v * v * v)
      ..addScaled(_p1, 3 * v * v * u)
      ..addScaled(_p2, 3 * v * u * u)
      ..addScaled(_p3, u * u * u);
  }

  static void _anyTangent(Vector3 up, Vector3 out) {
    up.crossInto(up.x.abs() < 0.9 ? _xAxis : _zAxis, out);
    out.normalize();
  }
}
