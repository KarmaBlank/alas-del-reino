import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Tensar y soltar el arco (`combate.md` §5). Dart puro, a paso fijo.
class BowDraw {
  static const fullTime = 0.8, minShot = 0.2;

  /// Tensión 0–1.
  double draw = 0;
  bool drawing = false;
  bool _was = false;

  /// Avanza [dt]. [attack]: clic izquierdo mantenido; [cancel]: clic
  /// derecho. [quick]: Ojo de halcón (tensa 30 % más rápido). Devuelve la
  /// tensión del tiro si en este paso se soltó con ≥ [minShot] (gasta una
  /// flecha); null si no.
  double? step(
    double dt, {
    required bool attack,
    bool cancel = false,
    bool hasArrows = true,
    bool quick = false,
  }) {
    final pressed = attack && !_was;
    final released = !attack && _was;
    _was = attack;
    if (cancel && drawing) {
      drawing = false;
      draw = 0;
      return null;
    }
    if (pressed && hasArrows) {
      drawing = true;
      draw = 0;
    }
    if (drawing && attack) {
      final full = quick ? fullTime * 0.7 : fullTime;
      draw = math.min(1, draw + dt / full);
    }
    if (released && drawing) {
      drawing = false;
      final d = draw;
      draw = 0;
      if (d >= minShot) return d;
    }
    return null;
  }

  /// Cuánto camina tensando (55 %).
  double get moveFactor => drawing ? 0.55 : 1;
}

/// Una flecha en vuelo.
class Arrow {
  Arrow(this.id, this.owner, this.position, this.velocity, this.draw, this.gravity);

  final int id;

  /// Quién la disparó ('' para la PC local).
  final String owner;
  final Vector3 position, velocity;
  final double draw, gravity;
  double age = 0;

  /// Clavada en el suelo: se desvanece en 1 s.
  bool stuck = false;
  double stuckAge = 0;
  bool done = false;

  Map<String, Object> toJson() => {
    'o': owner,
    'p': [position.x, position.y, position.z],
    'v': [velocity.x, velocity.y, velocity.z],
    'd': draw,
    'g': gravity,
  };
}

/// Algo que una flecha puede tocar: una criatura (centro y radio).
typedef ArrowTarget = ({String key, Vector3 center, double radius});

/// Una flecha tocó algo ([key] null: el suelo).
typedef ArrowHit = ({Arrow arrow, String? key, Vector3 at});

/// Las flechas en vuelo con su física (§5): salida 10 + 26 × tensión
/// (tope 36), gravedad 7 u/s² hacia el centro del planeta, 4 s de vida;
/// tocan una criatura si su recorrido del paso pasa a menos de su radio.
class ArrowFlight {
  static const gravity = 7.0, life = 4.0, stuckLife = 1.0, maxArrows = 24;

  static double speedFor(double draw) => math.min(36, 10 + 26 * draw);

  /// Daño de una flecha (§5): 3 + 11 × tensión, tope 14.
  static double damageFor(double draw) => math.min(14, 3 + 11 * draw);

  /// Radio con el que una flecha toca a una criatura de [size].
  static double targetRadius(double size) => 0.4 + 0.5 * size;

  final List<Arrow> arrows = [];
  int _next = 0;

  /// Dispara desde [from] hacia [dir] (normalizado). [gravityScale]: 0,5
  /// con el Ojo de halcón. Con [maxArrows] en vuelo, se va la más vieja.
  Arrow shoot(
    Vector3 from,
    Vector3 dir,
    double draw, {
    String owner = '',
    double gravityScale = 1,
  }) {
    if (arrows.length >= maxArrows) arrows.removeAt(0);
    final a = Arrow(
      _next++,
      owner,
      from.clone(),
      dir.normalized() * speedFor(draw),
      draw,
      gravity * gravityScale,
    );
    arrows.add(a);
    return a;
  }

  final Vector3 _prev = Vector3.zero(), _seg = Vector3.zero();

  /// Avanza [dt]. [ground]: radio del suelo bajo una dirección (desde el
  /// centro del planeta). Devuelve lo que tocaron en este paso. Una
  /// flecha que toca a una criatura termina; la que toca el suelo se
  /// clava.
  List<ArrowHit> step(
    double dt, {
    required double Function(Vector3 dir) ground,
    List<ArrowTarget> targets = const [],
  }) {
    final hits = <ArrowHit>[];
    for (final a in arrows) {
      if (a.stuck) {
        a.stuckAge += dt;
        if (a.stuckAge >= stuckLife) a.done = true;
        continue;
      }
      a.age += dt;
      if (a.age >= life) {
        a.done = true;
        continue;
      }
      _prev.setFrom(a.position);
      final up = a.position.normalized();
      a.velocity.addScaled(up, -a.gravity * dt);
      a.position.addScaled(a.velocity, dt);
      // Criaturas: el segmento del paso contra su esfera.
      _seg
        ..setFrom(a.position)
        ..sub(_prev);
      final len2 = _seg.length2;
      String? hitKey;
      var best = double.infinity;
      for (final t in targets) {
        var k = len2 < 1e-12 ? 0.0 : (t.center - _prev).dot(_seg) / len2;
        k = k.clamp(0.0, 1.0);
        final closest = _prev + _seg * k;
        if (closest.distanceTo(t.center) <= t.radius && k < best) {
          best = k;
          hitKey = t.key;
        }
      }
      if (hitKey != null) {
        a.done = true;
        hits.add((arrow: a, key: hitKey, at: _prev + _seg * best));
        continue;
      }
      // Suelo: se clava.
      final dir = a.position.normalized();
      final g = ground(dir);
      if (a.position.length <= g) {
        a.position.setFrom(dir * g);
        a.stuck = true;
        hits.add((arrow: a, key: null, at: a.position.clone()));
      }
    }
    arrows.removeWhere((a) => a.done);
    return hits;
  }
}
