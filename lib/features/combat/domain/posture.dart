import 'dart:math' as math;

/// La postura del jugador (`combate.md` §4.1): en vez de estamina (como
/// Sekiro, `mundo_vivo.md` §12.3), lo que cuesta es defenderse mal.
/// Bloquear la sube; el parry la baja; llena rompe la guardia.
class PlayerPosture {
  static const max = 100.0;
  static const perBlock = 18.0;
  static const parryRelief = 10.0;
  static const decayDelay = 1.0;
  static const decay = 25.0, decayBlocking = 10.0;
  static const brokenStagger = 1.0;
  static const afterBreak = 40.0;

  double value = 0;
  double _quiet = 0;

  double get fraction => (value / max).clamp(0.0, 1.0);

  /// Un golpe bloqueado de [weight]. [relief]: 0,3 con la Pluma ligera.
  /// Devuelve true si rompió la guardia (queda en [afterBreak]).
  bool block(double weight, {double relief = 0}) {
    value += perBlock * weight * (1 - relief);
    _quiet = 0;
    if (value >= max) {
      value = afterBreak;
      return true;
    }
    return false;
  }

  void parry() {
    value = math.max(0, value - parryRelief);
  }

  void step(double dt, {bool blocking = false}) {
    _quiet += dt;
    if (_quiet < decayDelay) return;
    value = math.max(0, value - (blocking ? decayBlocking : decay) * dt);
  }

  Map<String, Object> toJson() => {'v': value, 'q': _quiet};

  void readJson(Map<String, Object?> j) {
    value = (j['v'] as num?)?.toDouble() ?? 0;
    _quiet = (j['q'] as num?)?.toDouble() ?? 0;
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
