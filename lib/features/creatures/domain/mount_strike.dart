import 'dart:math' as math;

/// Cómo se mueve la montura al pegar con ella (`combate.md` §9.1).
enum MountStrikeKind {
  /// Clic: la técnica básica, un mordisco o zarpazo al frente.
  bite,

  /// Clic derecho de golpe: se encabrita y lanza al frente.
  shot,

  /// Clic derecho de área: se alza y pisa fuerte.
  stomp,

  /// Q: la embestida, cabeza baja y adelante.
  ram,
}

/// La animación procedural de un golpe montado: a cada instante dice
/// cuánto se adelanta el cuerpo, cuánto baja la cabeza, el cabeceo del
/// lomo y el rebote de la silla. Tres tiempos: preparar (hacia atrás o
/// arriba), golpe (rápido) y volver (suave). Dart puro, sin memoria por
/// cuadro.
class MountStrike {
  MountStrike(this.kind);

  final MountStrikeKind kind;
  double t = 0;

  /// Lo que dura cada una (s).
  static double duration(MountStrikeKind k) => switch (k) {
    MountStrikeKind.bite => 0.35,
    MountStrikeKind.shot => 0.45,
    MountStrikeKind.stomp => 0.55,
    MountStrikeKind.ram => 0.6,
  };

  /// Dónde termina el preparar y el golpe (fracción de [duration]).
  static const windupEnd = 0.3, strikeEnd = 0.55;

  bool get done => t >= duration(kind);

  void step(double dt) => t = math.min(duration(kind), t + dt);

  /// La curva del golpe: −[back] al preparar, 1 en el golpe y vuelve a 0.
  static double swing(double u, {double back = 0.3}) {
    double ease(double k) {
      final c = k.clamp(0.0, 1.0);
      return c * c * (3 - 2 * c);
    }

    if (u <= 0 || u >= 1) return 0;
    if (u < windupEnd) return -back * ease(u / windupEnd);
    if (u < strikeEnd) {
      return -back + (1 + back) * ease((u - windupEnd) / (strikeEnd - windupEnd));
    }
    return 1 - ease((u - strikeEnd) / (1 - strikeEnd));
  }

  /// La pose ahora, para una montura de tamaño [size]:
  /// - surge: cuánto se adelanta el cuerpo (u, + adelante);
  /// - dip: cuánto baja la cabeza (u);
  /// - pitch: cabeceo del lomo (rad, + nariz abajo);
  /// - bob: rebote de la silla (u, + arriba).
  ({double surge, double dip, double pitch, double bob}) pose(double size) {
    final u = t / duration(kind);
    switch (kind) {
      case MountStrikeKind.bite:
        final s = swing(u);
        return (
          surge: 0.35 * size * s,
          dip: 0.5 * size * math.max(0.0, s),
          pitch: 0.12 * s,
          bob: 0,
        );
      case MountStrikeKind.shot:
        // Se encabrita (nariz arriba) y suelta al frente.
        final s = swing(u, back: 0.8);
        return (
          surge: 0.2 * size * math.max(0.0, s),
          dip: 0.2 * size * math.max(0.0, s),
          pitch: 0.1 * s,
          bob: 0.1 * size * math.max(0.0, -s),
        );
      case MountStrikeKind.stomp:
        // Se alza (rebote arriba) y pisa (abajo, cabeza baja).
        final s = swing(u, back: 1);
        return (
          surge: 0,
          dip: 0.3 * size * math.max(0.0, s),
          pitch: 0.14 * s,
          bob: 0.25 * size * -s,
        );
      case MountStrikeKind.ram:
        final s = swing(u, back: 0.2);
        return (
          surge: 1.0 * size * s,
          dip: 0.4 * size * math.max(0.0, s),
          pitch: 0.1 * s,
          bob: 0,
        );
    }
  }
}
