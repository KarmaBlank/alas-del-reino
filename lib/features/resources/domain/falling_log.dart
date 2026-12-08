import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// El suelo para la física de los troncos: radio de la superficie en una
/// dirección (terreno o agua: los troncos flotan) y lo que empuja (rocas).
abstract interface class LogGround {
  double surfaceRadius(Vector3 unitDirection);
  Vector3? obstaclePush(Vector3 position, double radius);
}

enum LogPhase { hinge, rigid, asleep }

/// Un tronco que cae y rueda (`recursos.md` §5.4). Paso fijo, Dart puro.
///
/// 1. **Bisagra**: gira sobre el borde del tocón como una barra que cae,
///    `θ¨ = (3g / 2L)·sin θ`, hasta que la punta toca el suelo.
/// 2. **Cuerpo rígido**: cápsula con masa y giro que choca con el suelo
///    en sus dos puntas y el centro (rebote 0,2, fricción 0,6).
/// 3. **Dormido**: casi quieto durante 1 s.
class FallingLog {
  FallingLog.standing({
    required Vector3 pivot,
    required Vector3 up,
    required Vector3 fall,
    required this.length,
    required this.radius,
  })  : _pivot = pivot.clone(),
        _up = up.normalized(),
        _fall = fall.normalized(),
        phase = LogPhase.hinge,
        center = pivot + up.normalized() * (length / 2),
        axis = up.normalized();

  /// Un tronco que ya cayó (partido o cargado): cuerpo rígido desde
  /// [center] con [axis].
  FallingLog.lying({
    required this.center,
    required this.axis,
    required this.length,
    required this.radius,
    bool asleep = false,
  })  : _pivot = center.clone(),
        _up = center.normalized(),
        _fall = axis.clone(),
        phase = asleep ? LogPhase.asleep : LogPhase.rigid;

  static const gravity = 7.0;

  /// Solo chocan con obstáculos (troncos de pie, rocas) los puntos a esto
  /// o menos sobre el suelo (§5.10): las copas no sostienen troncos.
  static const obstacleHeight = 0.6;

  /// Más empinado que esto (seno del ángulo con el suelo: 30°) no se
  /// duerme: se le da un empujón para que termine de caer (§5.10).
  static const maxRestSlope = 0.5;

  /// Si el eje [axis] del tronco en [center] está demasiado empinado
  /// para quedar quieto.
  static bool tooSteep(Vector3 center, Vector3 axis) {
    final a = axis.length, c = center.length;
    if (a < 1e-9 || c < 1e-9) return false;
    return (axis.dot(center) / (a * c)).abs() > maxRestSlope;
  }
  static const restitution = 0.2, friction = 0.6;

  final double length, radius;
  Vector3 center, axis;
  LogPhase phase;

  Vector3 velocity = Vector3.zero();
  Vector3 spin = Vector3.zero();

  final Vector3 _pivot, _up, _fall;
  double _theta = 0, _omega = 0.15;
  double _still = 0;

  /// La punta tocó el suelo en este paso (para el golpe y las hojas).
  bool landedNow = false;
  bool landed = false;

  bool get asleep => phase == LogPhase.asleep;

  double get _inertia => length * length / 12 + radius * radius / 4;

  void wake() {
    if (phase == LogPhase.asleep) phase = LogPhase.rigid;
    _still = 0;
  }

  void step(double dt, LogGround ground) {
    landedNow = false;
    switch (phase) {
      case LogPhase.asleep:
        return;
      case LogPhase.hinge:
        _stepHinge(dt, ground);
      case LogPhase.rigid:
        _stepRigid(dt, ground);
    }
  }

  Vector3 _dir(double theta) =>
      (_up * math.cos(theta) + _fall * math.sin(theta))..normalize();

  void _stepHinge(double dt, LogGround ground) {
    final alpha = 3 * gravity / (2 * length) * math.sin(_theta);
    _omega += alpha * dt;
    _theta += _omega * dt;
    final d = _dir(_theta);
    axis = d;
    center = _pivot + d * (length / 2);
    final tip = _pivot + d * length;
    final h = tip.length - ground.surfaceRadius(tip.normalized());
    if (h <= radius || _theta > math.pi * 0.75) {
      // Pasa a cuerpo rígido con la velocidad que llevaba.
      final k = _up.cross(_fall)..normalize();
      spin = k * _omega;
      velocity = spin.cross(center - _pivot);
      phase = LogPhase.rigid;
      landedNow = true;
      landed = true;
    }
  }

  void _stepRigid(double dt, LogGround ground) {
    final down = -center.normalized();
    velocity += down * (gravity * dt);
    center += velocity * dt;
    final w = spin.length;
    if (w > 1e-6) axis = _rotate(axis, spin / w, w * dt)..normalize();
    // Contactos: las dos puntas y el centro.
    final a = axis.normalized();
    var touched = false;
    for (final off in [-length / 2, 0.0, length / 2]) {
      final p = center + a * off;
      final n = p.normalized();
      final pen = radius - (p.length - ground.surfaceRadius(n));
      if (pen <= 0) continue;
      touched = true;
      center += n * (pen * 0.8);
      final r = a * off;
      final vp = velocity + spin.cross(r);
      final vn = vp.dot(n);
      if (vn >= 0) continue;
      final rn = r.cross(n);
      final j = -(1 + restitution) * vn / (1 + rn.length2 / _inertia);
      velocity += n * j;
      spin += rn * (j / _inertia);
      // Fricción: frena lo que resbala, hasta μ·j.
      final vt = vp - n * vn;
      final vtl = vt.length;
      if (vtl > 1e-6) {
        final jt = math.min(vtl * 0.5, friction * j);
        final t = vt / vtl;
        velocity -= t * jt;
        spin -= r.cross(t) * (jt / _inertia);
      }
    }
    // Rocas y otros obstáculos.
    for (final off in [-length / 2, length / 2]) {
      final push = ground.obstaclePush(center + a * off, radius);
      if (push != null) {
        center += push;
        final n = push.normalized();
        final vn = velocity.dot(n);
        if (vn < 0) velocity -= n * (vn * (1 + restitution));
      }
    }
    if (touched) spin.scale(math.pow(0.35, dt).toDouble());
    if (!landed && touched) {
      landed = true;
      landedNow = true;
    }
    if (velocity.length < 0.05 && spin.length < 0.05) {
      _still += dt;
      if (_still >= 0.5 && tooSteep(center, a)) {
        // Apoyado de punta: un empujón hacia donde ya se inclina.
        final up = center.normalized();
        final lean = a - up * a.dot(up);
        final k = lean.length2 > 1e-10
            ? up.cross(lean.normalized()) * (a.dot(up) >= 0 ? 1.0 : -1.0)
            : up.cross(Vector3(up.y, -up.x, 0.3)).normalized();
        spin += k * 0.8;
        _still = 0;
      } else if (_still >= 1) {
        phase = LogPhase.asleep;
        velocity.setZero();
        spin.setZero();
      }
    } else {
      _still = 0;
    }
  }
}

/// Gira [v] [angle] rad alrededor de [k] (unitario), regla de la mano
/// derecha (fórmula de Rodrigues).
Vector3 _rotate(Vector3 v, Vector3 k, double angle) {
  final c = math.cos(angle), s = math.sin(angle);
  return v * c + k.cross(v) * s + k * (k.dot(v) * (1 - c));
}
