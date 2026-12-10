import 'dart:math' as math;

/// La estamina del jugador (`combate.md` §4.1, cambio del 2026-12-07:
/// antes era postura, como Sekiro). La gastan atacar, esquivar y
/// bloquear; el parry la devuelve. Agotado (en 0) no ataca ni esquiva
/// hasta volver a [recoverAt]; un golpe bloqueado sin nada rompe la
/// guardia.
class PlayerStamina {
  static const max = 100.0;
  static const lightCost = 10.0, thrustCost = 12.0;
  static const heavyBase = 16.0, heavyPerCharge = 8.0;
  static const dodgeCost = 20.0;
  static const blockCost = 14.0, parryRefund = 10.0;
  static const regenDelay = 0.7, regen = 35.0;

  /// Lo que se gasta por segundo (§4.1): cargar el fuerte, mantener el
  /// bloqueo y tensar el arco. Soltar la flecha cuesta [bowRelease].
  /// Correr a pie no gasta (dueño, 2026-12-09).
  static const heavyHold = 12.0,
      blockHold = 3.0,
      bowHold = 5.0,
      bowRelease = 3.0;

  /// Agotado: se camina al 70 % (§4.1).
  static const exhaustedWalk = 0.7;
  static const recoverAt = 30.0;
  static const brokenStagger = 1.0;

  double value = max;

  /// Llegó a 0 y todavía no volvió a [recoverAt].
  bool exhausted = false;
  double _quiet = regenDelay;

  double get fraction => (value / max).clamp(0.0, 1.0);

  /// Puede atacar o esquivar (con lo que quede, §4.1).
  bool get canAct => !exhausted && value > 0;

  /// Gasta [cost] (hasta 0; en 0 queda agotado).
  void spend(double cost) {
    if (cost <= 0) return;
    value = math.max(0, value - cost);
    _quiet = 0;
    if (value <= 0) exhausted = true;
  }

  /// Gasta [perSecond] durante [dt] (lo que se mantiene: tensar,
  /// cargar, correr, bloquear). Mientras, no se recupera.
  void drain(double perSecond, double dt) {
    if (perSecond <= 0 || dt <= 0) return;
    value = math.max(0, value - perSecond * dt);
    _quiet = 0;
    if (value <= 0) exhausted = true;
  }

  /// No se recupera en este paso (cargar un hechizo, §4.1).
  void hold() => _quiet = 0;

  /// El costo del fuerte con [charge] (0–1).
  static double heavyCost(double charge) =>
      heavyBase + heavyPerCharge * charge.clamp(0.0, 1.0);

  /// Un golpe bloqueado de [weight]. [relief]: 0,3 con la Pluma ligera.
  /// Devuelve true si rompió la guardia (no quedaba estamina).
  bool block(double weight, {double relief = 0}) {
    final empty = value <= 0;
    spend(blockCost * weight * (1 - relief));
    return empty;
  }

  void parry() {
    value = math.min(max, value + parryRefund);
  }

  /// Avanza [dt]; [blocking]: mantener el bloqueo gasta [blockHold].
  void step(double dt, {bool blocking = false}) {
    if (blocking) drain(blockHold, dt);
    _quiet += dt;
    if (_quiet >= regenDelay) {
      value = math.min(max, value + regen * dt);
    }
    if (exhausted && value >= recoverAt) exhausted = false;
  }

  Map<String, Object> toJson() => {'v': value, 'q': _quiet, 'x': exhausted};

  void readJson(Map<String, Object?> j) {
    value = (j['v'] as num?)?.toDouble() ?? max;
    _quiet = (j['q'] as num?)?.toDouble() ?? regenDelay;
    exhausted = j['x'] == true;
  }
}

/// La postura de una salvaje (su barra de quiebre, §4.1): los golpes la
/// llenan; llena, queda quebrada 2 s y su tope sube 25 % (máx. ×2).
class WildPosture {
  WildPosture(this.level);

  final int level;
  double value = 0;
  int breaks = 0;
  double _quiet = 0;

  static const parryPoise = 25.0;
  static const decayDelay = 1.5, decay = 6.0;
  static const brokenTime = 2.0;

  double get max => (30 + 4 * level) * math.min(2.0, 1 + 0.25 * breaks);
  double get fraction => (value / max).clamp(0.0, 1.0);

  /// Suma [poise]. Devuelve true si la quebró (vuelve a 0 y el tope sube).
  bool add(double poise) {
    if (poise <= 0) return false;
    value += poise;
    _quiet = 0;
    if (value >= max) {
      value = 0;
      breaks++;
      return true;
    }
    return false;
  }

  void step(double dt) {
    _quiet += dt;
    if (_quiet >= decayDelay) value = math.max(0, value - decay * dt);
  }

  Map<String, Object> toJson() => {'v': value, 'b': breaks, 'q': _quiet};

  void readJson(Map<String, Object?> j) {
    value = (j['v'] as num?)?.toDouble() ?? 0;
    breaks = (j['b'] as num?)?.toInt() ?? 0;
    _quiet = (j['q'] as num?)?.toDouble() ?? 0;
  }
}
