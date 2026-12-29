import 'dart:math' as math;

/// Números de la vida del jugador (`loop_criaturas.md` §14.1).
class HealthTuning {
  const HealthTuning({
    this.max = 100,
    this.regenDelay = 5,
    this.regenRate = 10,
    this.fallFree = 3.5,
    this.fallLethal = 100,
  });

  /// Vida llena.
  final double max;

  /// Segundos sin daño antes de empezar a recuperarse.
  final double regenDelay;

  /// Vida por segundo que se recupera.
  final double regenRate;

  /// Caer a pie hasta [fallFree] m no duele (saltos y lomas); más alto,
  /// cada metro quita 1 % de [max] y [fallLethal] m quitan la vida entera
  /// (2026-12-16, pedido del dueño: «tiene que ser unos 100 metros… un
  /// metro, un porcentaje de vida»).
  final double fallFree, fallLethal;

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

  HealthTuning tuning;

  /// Vida de más por los santuarios (`santuarios_y_mazmorras.md` §3.3): al
  /// ganarla se llena esa parte.
  set bonus(double extra) {
    final most = const HealthTuning().max + extra;
    if (most == tuning.max) return;
    final gain = most - tuning.max;
    tuning = HealthTuning(max: most);
    value = (value + math.max(0, gain)).clamp(0.0, most);
  }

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

  /// Daño de caer [drop] u a pie (§14.1): nada hasta
  /// [HealthTuning.fallFree] m; más alto, la proporción de la vida entera
  /// que es la altura de [HealthTuning.fallLethal] (1 % por metro: 40 m
  /// quitan 40; 100 m o más, todo). Desde la vida llena solo mata 100 m;
  /// de menos, solo si ya estabas herido.
  static double fallDamage(double drop, [HealthTuning t = const HealthTuning()]) {
    final m = drop * HealthTuning.metersPerUnit;
    if (m <= t.fallFree) return 0;
    return t.max * math.min(1.0, m / t.fallLethal);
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

  /// Lo que subió por su propio salto (u): esa parte no cuenta. Se mide
  /// desde donde despegó, hasta [jumpMost].
  double _from = 0;
  bool _jumped = false;

  /// Lo más que sube un salto a pie (u): 0,73 en el llano; corriendo
  /// cuesta arriba, más (`flight.md`).
  static const jumpMost = 2.0;

  /// Un paso, ya movido. [radius]: distancia al centro del planeta;
  /// [falling]: en caída libre a pie (o saltando); [landed]: tocó tierra
  /// en este paso (la física deja `impact` > 0, nunca al caer al agua);
  /// [safe]: montado, planeando, buceando o en el agua; [jumped]: esta
  /// caída la empezó un salto (solo se mira al despegar). Devuelve lo que
  /// cayó (u) si aterrizó en este paso; si no, 0.
  double step({
    required double radius,
    required bool falling,
    required bool landed,
    bool safe = false,
    bool jumped = false,
  }) {
    if (safe) {
      top = null;
      return 0;
    }
    if (landed) {
      final from = top;
      top = null;
      if (from == null) return 0;
      final rise = _jumped ? math.min(jumpMost, from - _from) : 0.0;
      return math.max(0.0, from - rise - radius);
    }
    if (falling) {
      final t = top;
      if (t == null) {
        _from = radius;
        _jumped = jumped;
      }
      top = t == null ? radius : math.max(t, radius);
      return 0;
    }
    top = null;
    return 0;
  }
}
