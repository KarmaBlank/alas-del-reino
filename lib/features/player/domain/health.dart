import 'dart:math' as math;

/// Números de la vida del jugador (`loop_criaturas.md` §14.1).
class HealthTuning {
  const HealthTuning({
    this.max = 100,
    this.regenDelay = 5,
    this.regenRate = 10,
    this.fallSafe = 20,
    this.fallLethal = 30,
  });

  /// Vida llena.
  final double max;

  /// Segundos sin daño antes de empezar a recuperarse.
  final double regenDelay;

  /// Vida por segundo que se recupera.
  final double regenRate;

  /// Caer a pie hasta esto (m) no duele; a [fallLethal] m o más, el golpe
  /// quita la vida entera (2026-12-13, pedido del dueño: «~20–30 m»).
  final double fallSafe, fallLethal;

  /// Metros por unidad del mundo: el viajero mide 0,2 u ≈ 1,7 m
  /// (`coop.md`).
  static const metersPerUnit = 8.5;
}

/// La vida del jugador: baja con caídas altas y golpes, se recupera sola
/// y al llegar a 0 el jugador reaparece sin perder nada (§14.1).
///
/// Dart puro: la usa el juego en el bucle fijo y se prueba sola.
class Health {
  Health({this.tuning = const HealthTuning()}) : value = tuning.max;

  final HealthTuning tuning;

  /// Vida actual, de 0 a [HealthTuning.max].
  double value;

  /// Segundos desde el último daño.
  double sinceHurt = double.infinity;

  /// Con hambre no se regenera, por ningún lado
  /// (`progresion_y_automatizacion.md` §3.1). Nunca quita vida.
  bool noRegen = false;

  bool get isDead => value <= 0;
  bool get isFull => value >= tuning.max;

  /// 0..1 para dibujar el arco junto a la mira.
  double get fraction => (value / tuning.max).clamp(0.0, 1.0);

  /// Daño de caer [drop] u a pie: nada hasta [HealthTuning.fallSafe] m, y
  /// crece en línea recta hasta la vida entera en
  /// [HealthTuning.fallLethal] m (§14.1).
  static double fallDamage(double drop, [HealthTuning t = const HealthTuning()]) {
    final m = drop * HealthTuning.metersPerUnit;
    if (m <= t.fallSafe) return 0;
    final k = (m - t.fallSafe) / (t.fallLethal - t.fallSafe);
    return t.max * math.min(1.0, k);
  }

  /// Herramientas de desarrollo (`herramientas_dev.md` §4): «sin daño».
  /// No se guarda; vale para todos los [Health] del proceso.
  static bool invulnerable = false;

  /// Quita [amount] de vida (nunca baja de 0). Devuelve si lo dejó sin
  /// vida con este golpe.
  bool hurt(double amount) {
    if (amount <= 0 || isDead || invulnerable) return false;
    value = math.max(0, value - amount);
    sinceHurt = 0;
    return isDead;
  }

  /// Lo que deja una caída que mataría estando sano (§14.1).
  static const fallFloor = 1.0;

  /// El golpe de una caída de [amount]: como [hurt], pero estando sano
  /// (vida llena) nunca mata de un golpe: deja [fallFloor]. Solo mata si
  /// ya estabas herido (2026-12-16, pedido del dueño: «reaparece en el
  /// acto aunque no se haya muerto»: el golpe letal no dejaba ver el arco
  /// de vida). Devuelve si lo dejó sin vida.
  bool hurtFall(double amount) {
    if (isFull && amount >= value) amount = value - fallFloor;
    return hurt(amount);
  }

  /// Avanza [dt] segundos: tras [HealthTuning.regenDelay] sin daño,
  /// recupera [HealthTuning.regenRate] por segundo. Sin vida no se
  /// recupera sola: espera a [restore] (al reaparecer).
  void step(double dt) {
    if (isDead) return;
    sinceHurt += dt;
    if (noRegen) return;
    if (sinceHurt >= tuning.regenDelay && !isFull) {
      value = math.min(tuning.max, value + tuning.regenRate * dt);
    }
  }

  /// Vida llena otra vez (al reaparecer).
  void restore() {
    value = tuning.max;
    sinceHurt = double.infinity;
  }
}

/// Cuánto caíste a pie (`loop_criaturas.md` §14.1): guarda el punto más
/// alto de la caída y, al aterrizar, devuelve la altura (u) desde ahí.
/// Planear con las alas, montar, bucear o nadar vuelve a empezar la
/// cuenta; caer al agua no cuenta. Va un paso fijo de la física a la vez,
/// así que no depende de los FPS. Dart puro.
class FallMeter {
  /// Distancia al centro del planeta en lo más alto de la caída (null:
  /// no está cayendo).
  double? top;

  /// Un paso, ya movido. [radius]: distancia al centro del planeta;
  /// [falling]: en caída libre a pie (o saltando); [landed]: tocó tierra
  /// en este paso (la física deja `impact` > 0, nunca al caer al agua);
  /// [safe]: montado, planeando, buceando o en el agua. Devuelve lo que
  /// cayó (u) si aterrizó en este paso; si no, 0.
  double step({
    required double radius,
    required bool falling,
    required bool landed,
    bool safe = false,
  }) {
    if (safe) {
      top = null;
      return 0;
    }
    if (landed) {
      final from = top;
      top = null;
      return from == null ? 0 : math.max(0.0, from - radius);
    }
    if (falling) {
      final t = top;
      top = t == null ? radius : math.max(t, radius);
      return 0;
    }
    top = null;
    return 0;
  }
}
