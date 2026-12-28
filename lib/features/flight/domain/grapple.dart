import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Los números del gancho y del planeo a pie (`santuarios_y_mazmorras.md`
/// §3.1 y §3.2). Dart puro: la física los usa en su paso fijo.
abstract final class GrappleTuning {
  /// Los niveles (§3.3): hasta dónde llega el hilo (u) y a qué rapidez
  /// recoge (u/s).
  static const levels = [
    HookLevel(range: 45, reel: 15),
    HookLevel(range: 60, reel: 17),
    HookLevel(range: 80, reel: 19),
    HookLevel(range: 100, reel: 21),
  ];

  /// El nivel [n] (desde 1), o null si todavía no lo tiene.
  static HookLevel? level(int n) =>
      n <= 0 ? null : levels[math.min(n, levels.length) - 1];

  /// A qué rapidez vuela la punta (u/s).
  static const throwSpeed = 90.0;

  /// Aceleración al recoger (u/s²). Quien ya va más rápido hacia el ancla
  /// no se frena: el impulso se respeta.
  static const reelAccel = 34.0;

  /// El tirón entra en este tiempo (s), así no da un golpe seco.
  static const easeIn = 0.16;

  /// Parte de la gravedad que se siente colgado: lo bastante para que se
  /// columpie, sin que el arco se caiga.
  static const gravityShare = 0.55;

  /// Lo que empujan WASD de lado mientras cuelga (u/s²).
  static const steer = 11.0;

  /// Tope de la rapidez con el hilo (u/s).
  static const maxSpeed = 26.0;

  /// Cuánto de lo que va de lado se pierde al acortarse el hilo: lejos
  /// casi nada; a menos de [settle] u, lo bastante para llegar derecho.
  static const settle = 12.0, settleFar = 0.6, settleNear = 2.4;

  /// A esta distancia del ancla llegó: suelta y da un saltito de [mantle]
  /// u/s, para quedar encima del borde.
  static const arrive = 0.9, mantle = 3.6;

  /// Con Espacio se suelta sumando esto hacia arriba (u/s).
  static const jumpOff = 3.0;

  /// Lo que perdona de una caída tras soltarlo (u): el impulso te sube.
  static const fallForgive = 4.0;

  /// Tras soltar: arrastre del aire (1/s), control con WASD (u/s²) y lo
  /// más que se conserva al tocar el suelo (u/s).
  static const flingDrag = 0.06, airControl = 7.0, flingLand = 10.0;
}

/// Los números del planeo a pie: solo baja; ni sube ni acelera solo.
abstract final class FootGlide {
  /// Los niveles (§3.3): lo que baja (u/s) y la rapidez con W (u/s).
  static const levels = [
    GlideLevel(sink: 1.3, fast: 7.5),
    GlideLevel(sink: 1.0, fast: 9),
    GlideLevel(sink: 0.75, fast: 10.5),
  ];

  /// El nivel [n] (desde 1), o null si todavía no lo tiene.
  static GlideLevel? level(int n) =>
      n <= 0 ? null : levels[math.min(n, levels.length) - 1];

  /// Rapidez con S (u/s).
  static const slow = 3.0;

  /// Lo que gira hacia donde miras (rad/s).
  static const turnRate = 2.2;

  /// Rapidez de sobra (del gancho o de la montura): se pierde despacio.
  static const carryRate = 0.35, speedRate = 1.6;

  /// Con qué firmeza frena la caída al abrirse (1/s).
  static const catchRate = 5.0;

  /// Qué parte de una térmica lo sube.
  static const thermal = 0.8;

  /// Altura mínima para abrirlo (u).
  static const openHeight = 0.6;
}

/// Un nivel del gancho.
class HookLevel {
  const HookLevel({required this.range, required this.reel});
  final double range, reel;
}

/// Un nivel del planeo a pie.
class GlideLevel {
  const GlideLevel({required this.sink, required this.fast});
  final double sink, fast;

  /// Rapidez sin tocar nada.
  double get cruise => fast * 0.73;
}

/// El hilo prendido: su ancla (que se puede mover: tu criatura) y el
/// largo, que solo se acorta.
class GrappleLine {
  GrappleLine(this.anchor, this.length,
      {this.reel = 15, this.arrive = GrappleTuning.arrive});

  /// Rapidez a la que recoge (u/s) y a qué distancia del ancla llegó (u).
  final double reel, arrive;

  /// Dónde está prendido ahora.
  Vector3 Function() anchor;
  double length;
  double age = 0;

  /// La velocidad tras [dt] colgando en [at] con velocidad [v]. [push]:
  /// lo que piden WASD (tangente, largo 0..1).
  Vector3 swing(Vector3 at, Vector3 v, Vector3 up, Vector3? push,
      double gravity, double dt) {
    age += dt;
    final to = anchor() - at;
    final d = to.length;
    final out = v.clone()
      ..addScaled(up, -gravity * GrappleTuning.gravityShare * dt);
    if (d < 1e-4) return out;
    final dir = to / d;
    if (push != null) {
      out.addScaled(
          push - dir * push.dot(dir), GrappleTuning.steer * dt);
    }
    // El hilo no se estira: lo que se aleja se convierte en columpio, sin
    // perder rapidez (en pasos discretos, cortarlo sin más la come).
    if (d < length) length = d;
    final speed = out.length;
    var along = out.dot(dir);
    if (along < 0) {
      out.addScaled(dir, -along);
      final side = out.length;
      if (side > 0.5 && speed > side) out.scale(speed / side);
      along = 0;
    }
    if (along < reel) {
      final k = math.min(1.0, age / GrappleTuning.easeIn);
      final ease = k * k * (3 - 2 * k);
      out.addScaled(
          dir,
          math.min(GrappleTuning.reelAccel * ease * dt,
              reel - along));
    }
    // Al recoger, lo que va de lado crece (como quien patina y junta los
    // brazos) y cerca del ancla daba vueltas sin llegar: se le quita a
    // medida que el hilo se acorta. Columpiándose sin recoger no toca nada.
    final closing = out.dot(dir);
    if (closing > 0) {
      final near = (1 - (d - arrive) / GrappleTuning.settle).clamp(0.0, 1.0);
      final loss = GrappleTuning.settleFar +
          (GrappleTuning.settleNear - GrappleTuning.settleFar) * near;
      final side = out - dir * closing;
      out
        ..setFrom(side * math.exp(-loss * closing / math.max(d, 0.5) * dt))
        ..addScaled(dir, closing);
    }
    final now = out.length;
    if (now > GrappleTuning.maxSpeed && now > v.length) {
      out.scale(math.max(GrappleTuning.maxSpeed, v.length) / now);
    }
    return out;
  }
}
