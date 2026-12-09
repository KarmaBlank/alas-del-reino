import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Un pedazo de piedra que salta al partirse (`recursos.md` §5.12): un
/// sólido rígido que choca con el suelo por sus vértices. Paso fijo
/// (1/120 s), Dart puro; cada PC lo simula para dibujarlo (no cambia el
/// mundo).
class RockShard {
  /// [center]: su centro en el mundo; [corners]: sus vértices relativos
  /// al centro (en el mundo, ya a escala). Sale con [velocity] y gira con
  /// [spin] (rad/s, en el mundo).
  RockShard(this.center, this.corners, this.velocity, this.spin)
      : orientation = Quaternion.identity();

  /// Uno de [count] pedazos de la piedra de "arriba" [up] (unitario) que
  /// estaba en [rockCenter]: hacia afuera de ella, un poco hacia arriba,
  /// más rápido cuanto más chico ([size], u). [seed] fija el giro.
  factory RockShard.burst(Vector3 center, List<Vector3> corners,
      Vector3 rockCenter, Vector3 up, double size, int seed) {
    final rng = math.Random(seed);
    var out = center - rockCenter;
    out = out - up * out.dot(up);
    if (out.length2 < 1e-10) out = _anyTangent(up);
    out.normalize();
    final speed = (0.5 / math.max(0.15, size)).clamp(0.4, 1.6);
    final v = out * speed + up * (0.6 + 0.6 * rng.nextDouble()) * speed;
    final axis = (out.cross(up) + _randUnit(rng) * 0.4)..normalize();
    final w = axis * ((2 + 3 * rng.nextDouble()) * speed);
    return RockShard(center.clone(), corners, v, w);
  }

  static const step = 1 / 120;
  static const gravity = 7.0;
  static const restitution = 0.3, friction = 0.5;

  /// Se queda quieto (despacio en un tiempo) o lo da por quieto a los
  /// [maxLife] s.
  static const _sleepSpeed = 0.05, _sleepSpin = 0.4, _sleepAfter = 0.3;
  static const maxLife = 4.0;

  Vector3 center, velocity, spin;
  Quaternion orientation;
  final List<Vector3> corners;
  bool asleep = false;
  double age = 0;
  double _still = 0;

  /// Tocó el suelo fuerte en este paso (para polvo y un golpecito).
  bool bouncedNow = false;

  /// Un paso de [dt] con el suelo a [floor] (radio en una dirección).
  void advance(double dt, double Function(Vector3 unitDirection) floor) {
    bouncedNow = false;
    age += dt;
    if (asleep) return;
    if (age >= maxLife) {
      asleep = true;
      return;
    }
    final up = center.normalized();
    velocity.addScaled(up, -gravity * dt);
    center.addScaled(velocity, dt);
    final w = spin.length;
    if (w > 1e-9) {
      final q = Quaternion.axisAngle(spin / w, w * dt);
      orientation = (q * orientation)..normalize();
    }
    // El vértice más hundido manda.
    var worst = 0.0;
    Vector3? contact, normal;
    for (final c in corners) {
      final r = orientation.rotated(c);
      final p = center + r;
      final dir = p.normalized();
      final pen = floor(dir) - p.length;
      if (pen > worst) {
        worst = pen;
        contact = r;
        normal = dir;
      }
    }
    var touching = false;
    if (contact != null && normal != null) {
      touching = true;
      center.addScaled(normal, worst);
      final vp = velocity + spin.cross(contact);
      final vn = vp.dot(normal);
      if (vn < 0) {
        if (-vn > 0.5) bouncedNow = true;
        final tangent = velocity - normal * velocity.dot(normal);
        velocity = tangent * (1 - friction) -
            normal * (vn * (-vn * restitution < 0.2 ? 0 : restitution));
        // El golpe en una esquina lo hace volcar hacia donde iba.
        final r2 = math.max(contact.length2, 1e-6);
        spin = spin * 0.6 + contact.cross(normal) * (-vn / r2) * 0.3;
      }
      final k = math.exp(-5 * dt);
      velocity.scale(k);
      spin.scale(k);
    }
    if (touching &&
        velocity.length < _sleepSpeed &&
        spin.length < _sleepSpin) {
      _still += dt;
      if (_still >= _sleepAfter) {
        asleep = true;
        velocity.setZero();
        spin.setZero();
      }
    } else {
      _still = 0;
    }
  }

  static Vector3 _anyTangent(Vector3 up) =>
      up.cross(up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0))
        ..normalize();

  static Vector3 _randUnit(math.Random rng) {
    final z = rng.nextDouble() * 2 - 1;
    final a = rng.nextDouble() * 2 * math.pi;
    final s = math.sqrt(1 - z * z);
    return Vector3(s * math.cos(a), s * math.sin(a), z);
  }
}
