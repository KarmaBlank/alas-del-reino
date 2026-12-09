import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Un objeto suelto que **cae** (`recursos.md` §6.1, pedido del dueño
/// 2026-12-09: «el loot… queda flotando: siempre debe caer, con
/// físicas»). Sale con un impulso, cae con la gravedad del planeta, rebota
/// en el suelo (terreno, agua, el lomo de un titán o una obra: lo que diga
/// [step]), roza, rueda un poco y se apoya. Paso fijo, Dart puro; cada PC
/// lo simula para dibujarlo (la posición del objeto sigue siendo la que
/// manda el anfitrión, a la que este termina pegado).
class DropFall {
  DropFall(this.position, this.velocity, {this.spin = 0});

  /// Uno que se acaba de soltar en [at]: hacia afuera de un lado al azar
  /// (según [seed], el mismo en todas las PCs) y hacia arriba.
  factory DropFall.thrown(Vector3 at, int seed) {
    final up = at.normalized();
    final rng = math.Random(seed);
    final a = rng.nextDouble() * 2 * math.pi;
    final t1 = up.cross(up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0))
      ..normalize();
    final t2 = up.cross(t1);
    final side = (t1 * math.cos(a) + t2 * math.sin(a)) *
        (0.5 + 0.5 * rng.nextDouble());
    return DropFall(
      at + up * 0.05,
      side + up * (1.1 + 0.5 * rng.nextDouble()),
      spin: (rng.nextDouble() - 0.5) * 14,
    );
  }

  /// Uno que ya estaba (al cargar o al llegar de lejos): solo cae.
  factory DropFall.resting(Vector3 at) => DropFall(at.clone(), Vector3.zero());

  static const gravity = 7.0;

  /// Radio para tocar el suelo (los objetos sueltos miden ~0,05 u).
  static const radius = 0.03;
  static const restitution = 0.35, friction = 0.55;

  /// Quieto por debajo de esto (u/s) durante [_sleepAfter] s: se duerme.
  static const _sleepSpeed = 0.06, _sleepAfter = 0.25;

  Vector3 position, velocity;
  /// Giro en el aire (rad/s).
  double spin;

  /// Vueltas que dio (rad): el objeto gira en el aire y se queda quieto.
  double angle = 0;

  bool asleep = false;
  double _still = 0;

  /// Tocó el suelo en este paso con fuerza (para un poco de polvo).
  bool bouncedNow = false;

  /// Un paso de [dt] con el suelo a [floor] (radio en una dirección).
  void step(double dt, double Function(Vector3 unitDirection) floor) {
    bouncedNow = false;
    if (asleep) return;
    final up = position.normalized();
    velocity.addScaled(up, -gravity * dt);
    position.addScaled(velocity, dt);
    angle += spin * dt;
    final dir = position.normalized();
    final ground = floor(dir) + radius;
    final len = position.length;
    var touching = false;
    if (len <= ground) {
      touching = true;
      position.setFrom(dir * ground);
      final vn = velocity.dot(dir);
      if (vn < 0) {
        final tangent = velocity - dir * vn;
        // Rebota lo de abajo; lo de lado roza.
        velocity = tangent * (1 - friction) - dir * (vn * restitution);
        if (-vn > 0.6) bouncedNow = true;
        spin *= 0.5;
        // Un rebote chico ya no despega: se queda apoyado.
        if (-vn * restitution < 0.25) {
          velocity = tangent * (1 - friction);
        }
      }
      // Roce mientras se arrastra (en pendiente igual se va quedando).
      final k = math.exp(-6 * dt);
      velocity.scale(k);
      spin *= k;
    }
    if (touching && velocity.length < _sleepSpeed) {
      _still += dt;
      if (_still >= _sleepAfter) {
        asleep = true;
        velocity.setZero();
        spin = 0;
      }
    } else {
      _still = 0;
    }
  }
}
