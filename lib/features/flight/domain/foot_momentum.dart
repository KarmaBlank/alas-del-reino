import 'dart:math' as math;

/// El viajero a pie con inercia (`flight.md` «Momentum a pie», pedido
/// del dueño 2026-12-09: «que mantengas inercia… que se sienta divertido
/// moverse por el mapa»). Solo números y curvas: la física los usa en el
/// paso fijo con [FlightTuning.footMomentum]. Las monturas no lo llevan.
abstract final class FootMomentum {
  /// Arranque: resorte (1/s) y aceleración máxima (u/s²). De quieto a
  /// correr (4,2) llega al 90 % en ~0,5 s; a caminar en ~0,4 s.
  static const accelRate = 6.0, accelMax = 9.0;

  /// Frenada sin teclas o pidiendo menos: resorte y desaceleración
  /// máxima. Corriendo se detiene en ~0,55 u; caminando en ~0,25 u.
  static const brakeRate = 9.0, brakeMax = 20.0;

  /// Más rápido que lo pedido sin soltar (bajaste una loma): se pierde
  /// despacio, así la rapidez ganada se lleva al llano.
  static const carryRate = 1.5;

  /// Bajo esto, sin pedir nada, se queda quieto (sin arrastrarse).
  static const stopBelow = 0.05;

  /// Una vuelta de la rapidez hacia [target] en [dt] con la curva de
  /// arriba (nunca instantánea, nunca se pasa).
  /// Lo que pasa de [carryAbove] (lo ganado bajando, más que correr) se
  /// pierde despacio si se sigue andando; lo demás frena firme (soltar
  /// Shift, el combate que frena: responden enseguida).
  static double approach(double speed, double target, double dt,
      {double carryAbove = double.infinity}) {
    if (dt <= 0) return speed;
    final gap = target - speed;
    final same = target * speed >= 0;
    double rate, cap;
    if (same && target.abs() > speed.abs()) {
      rate = accelRate;
      cap = accelMax;
    } else if (same &&
        target.abs() > stopBelow &&
        speed.abs() > math.max(target.abs(), carryAbove)) {
      // Pide menos de lo que lleva pero sigue andando.
      rate = carryRate;
      cap = double.infinity;
    } else {
      rate = brakeRate;
      cap = brakeMax;
    }
    var dv = gap * (1 - math.exp(-rate * dt));
    final most = cap * dt;
    if (dv.abs() > most) dv = dv.isNegative ? -most : most;
    final next = speed + dv;
    if (target == 0 && next.abs() < stopBelow) return 0;
    return next;
  }

  /// Cuánto puede girar el cuerpo (rad/s) según la rapidez: al paso,
  /// como siempre (10); corriendo a 4,2, ~5,5 (media vuelta en ~0,6 s).
  static double turnRate(double speed) =>
      10 / (1 + 0.4 * math.max(0.0, speed.abs() - 2.2));

  /// Agarre del suelo (1/s): lo que queda de la rapidez vieja al girar se
  /// apaga así (el derrape). En el agua resbala menos (frena el agua).
  static const grip = 8.0, waterGrip = 14.0;

  /// Tope del derrape (u/s).
  static const driftMax = 5.0;

  /// Lo que se pide según la pendiente hacia adelante ([grade]: subida
  /// por unidad avanzada; − baja): bajando gana hasta +55 % (pendiente
  /// 1:1), subiendo pierde hasta −30 %.
  static double slopeScale(double grade) {
    if (grade < 0) return 1 + 0.55 * math.min(-grade, 1.0);
    return 1 - 0.3 * math.min(grade, 1.0);
  }

  /// Distancia (u) hacia adelante donde se mide la pendiente.
  static const slopeProbe = 0.4;

  /// En el aire tras saltar o bajar un escalón: se conserva casi toda la
  /// rapidez (1/s de arrastre; ~5 % en un salto). La caída de verdad usa el suyo.
  static const hopDrag = 0.05;

  /// Al tocar el suelo, el tope de la rapidez (× correr): lo ganado
  /// bajando se lleva un poco más allá de correr.
  static const landCarry = 1.6;

  /// Al aterrizar las piernas absorben: lo que se conserva de la rapidez
  /// según la bajada ([impact], u/s). Saltar en el llano (~3) no pierde
  /// nada; una caída de 8 u/s deja ~80 %.
  static double landKeep(double impact) =>
      1 - 0.04 * math.max(0.0, impact - 3).clamp(0.0, 10.0);
}

/// Deslizarse agachado (`flight.md` «Deslizarse con C», dueño
/// 2026-12-09: «si vas corriendo y te agachas con la C, que te empieces a
/// deslizar… si estoy en una pendiente, me voy a ir deslizando»).
abstract final class FootSlide {
  /// Rapidez mínima para entrar (corriendo) y bajo la cual se levanta.
  static const start = 3.2, stop = 1.0;

  /// Roce en llano (u/s²): de correr (4,2) se para en ~2,5 s y ~4 u.
  static const friction = 1.3;

  /// Cuánto de la gravedad (7 u/s²) empuja por la pendiente: bajando
  /// 0,3 ya gana rapidez.
  static const slopePull = 0.8 * 7;

  /// Tope de la rapidez deslizando (u/s).
  static const maxSpeed = 10.0;

  /// Lo que se puede corregir la dirección (rad/s).
  static const steer = 1.2;

  /// La rapidez tras [dt] deslizando con pendiente [grade] hacia
  /// adelante (+ sube, − baja).
  static double next(double speed, double grade, double dt) {
    final accel = -friction - slopePull * grade;
    return (speed + accel * dt).clamp(0.0, maxSpeed);
  }
}
