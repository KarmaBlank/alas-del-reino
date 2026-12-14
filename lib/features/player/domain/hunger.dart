/// Lo que hace el viajero mientras pasa el tiempo (para cuánto baja la
/// saciedad).
enum HungerPace { rest, run, swim, fight }

/// El hambre suave del viajero (`progresion_y_automatizacion.md` §3 y
/// §3.1): una barra de saciedad que baja despacio. En 0 no hay estamina
/// (impulso a pie ni esquiva) y la vida no se regenera; **nunca mata**.
/// Dart puro.
class PlayerHunger {
  static const max = 100.0;

  /// Un día de juego (s), como `DayCycle.dayLength`.
  static const day = 24 * 60.0;

  /// Llena dura 2 días caminando.
  static const restDrain = max / (2 * day);

  /// Multiplicadores por lo que se hace.
  static double paceOf(HungerPace p) => switch (p) {
    HungerPace.rest => 1,
    HungerPace.run => 2,
    HungerPace.swim => 2,
    HungerPace.fight => 2.5,
  };

  /// Lo que llena lo crudo y un plato cocinado (por el factor de su
  /// calidad).
  static const raw = 8.0, dish = 35.0;

  /// La barra late por debajo de esto.
  static const warnAt = 0.15;

  double value = max;

  double get fraction => (value / max).clamp(0.0, 1.0);

  /// Con hambre: sin estamina ni regeneración.
  bool get starving => value <= 0;

  /// Avanza [dt] s de juego real (dormir salta la hora del mundo y no
  /// pasa por aquí).
  void step(double dt, HungerPace pace) {
    if (dt <= 0) return;
    value = (value - restDrain * paceOf(pace) * dt).clamp(0.0, max);
  }

  void eat(double amount) {
    if (amount <= 0) return;
    value = (value + amount).clamp(0.0, max);
  }

  /// Un plato de calidad con factor [factor] (`Dishes.factor`).
  void eatDish(double factor) => eat(dish * factor);

  void eatRaw() => eat(raw);

  Object toJson() => double.parse(value.toStringAsFixed(2));

  void load(Object? v) {
    value = ((v as num?)?.toDouble() ?? max).clamp(0.0, max);
  }
}
