import 'dart:math' as math;

/// Números de la vida del jugador (`loop_criaturas.md` §14.1).
class HealthTuning {
  const HealthTuning({
    this.max = 100,
    this.regenDelay = 5,
    this.regenRate = 10,
    this.fallSafe = 14,
    this.fallLethal = 30,
  });

  /// Vida llena.
  final double max;

  /// Segundos sin daño antes de empezar a recuperarse.
  final double regenDelay;

  /// Vida por segundo que se recupera.
  final double regenRate;

  /// Aterrizar bajando a menos de esto (u/s) no duele (≈ una caída de
  /// 10 u). A [fallLethal] o más, el golpe quita la vida entera.
  final double fallSafe, fallLethal;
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

  bool get isDead => value <= 0;
  bool get isFull => value >= tuning.max;

  /// 0..1 para dibujar el arco junto a la mira.
  double get fraction => (value / tuning.max).clamp(0.0, 1.0);

  /// Daño de un aterrizaje bajando a [impact] u/s: nada hasta
  /// [HealthTuning.fallSafe], y crece en línea recta hasta la vida
  /// entera en [HealthTuning.fallLethal].
  static double fallDamage(double impact, [HealthTuning t = const HealthTuning()]) {
    if (impact <= t.fallSafe) return 0;
    final k = (impact - t.fallSafe) / (t.fallLethal - t.fallSafe);
    return t.max * math.min(1.0, k);
  }

  /// Quita [amount] de vida (nunca baja de 0). Devuelve si lo dejó sin
  /// vida con este golpe.
  bool hurt(double amount) {
    if (amount <= 0 || isDead) return false;
    value = math.max(0, value - amount);
    sinceHurt = 0;
    return isDead;
  }

  /// Avanza [dt] segundos: tras [HealthTuning.regenDelay] sin daño,
  /// recupera [HealthTuning.regenRate] por segundo. Sin vida no se
  /// recupera sola: espera a [restore] (al reaparecer).
  void step(double dt) {
    if (isDead) return;
    sinceHurt += dt;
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
