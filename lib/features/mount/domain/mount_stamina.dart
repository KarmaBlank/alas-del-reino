// Estamina de la montura (`loop_criaturas.md` §4.2, v2 del 2026-12-13):
// solo mueve el boost de Shift. Sin estamina la montura va a su velocidad
// normal. Dominio puro, a paso fijo.

import 'dart:math' as math;

/// Lo que el equipo cambia de la estamina (1 = nada).
class StaminaGear {
  const StaminaGear({this.max = 1, this.cost = 1, this.regen = 1});

  /// × de la máxima.
  final double max;

  /// × de lo que gasta el boost.
  final double cost;

  /// × de la recarga.
  final double regen;

  static const none = StaminaGear();
}

class MountStamina {
  /// Máxima sin equipo ni comida.
  static const base = 100.0;

  /// Lo que gasta el boost por segundo.
  static const drainPerSec = 25.0;

  /// Lo que recarga por segundo sin boost.
  static const regenPerSec = 14.0;

  /// Segundos sin boost antes de recargar.
  static const regenDelay = 0.6;

  /// Al vaciarse, el boost vuelve recién con esto.
  static const resumeAt = 20.0;

  /// Un bocado recarga esto de golpe.
  static const bite = 30.0;

  /// Lo que baja por segundo si sobra al terminar la comida (fundido 1 s).
  static const overflowFadePerSec = 60.0;

  /// Tope del alargue del arco con comida (+50 %).
  static const maxArcScale = 1.5;

  double value = base;

  /// La máxima de ahora (la pone [step]).
  double max = base;

  /// Si está vacía y esperando llegar a [resumeAt].
  bool exhausted = false;

  double _sinceBoost = regenDelay;

  /// Si boosteó en el último paso.
  bool boosting = false;

  /// 0..1 de la máxima de ahora.
  double get fraction => max <= 0 ? 0 : (value / max).clamp(0.0, 1.0);

  /// La máxima en relación a la base (para alargar el arco).
  double get arcScale => (max / base).clamp(1.0, maxArcScale);

  bool get canBoost => !exhausted && value > 0;

  /// Un paso de [dt] s. [wantsBoost]: Shift montado y avanzando de verdad.
  /// [mealBonus]: fracción de la comida (0,25 = +25 %). Devuelve si el
  /// boost vale en este paso.
  bool step(
    double dt, {
    required bool wantsBoost,
    double mealBonus = 0,
    StaminaGear gear = StaminaGear.none,
  }) {
    final meal = 1 + math.max(0.0, mealBonus);
    final newMax = base * gear.max * meal;
    max = newMax;
    final ok = wantsBoost && canBoost;
    boosting = ok;
    if (ok) {
      value -= drainPerSec * gear.cost * dt;
      _sinceBoost = 0;
      if (value <= 0) {
        value = 0;
        exhausted = true;
      }
    } else {
      _sinceBoost += dt;
      if (value > max) {
        value = math.max(max, value - overflowFadePerSec * dt);
      } else if (_sinceBoost >= regenDelay) {
        value = math.min(max, value + regenPerSec * gear.regen * meal * dt);
      }
    }
    if (exhausted && value >= resumeAt) exhausted = false;
    return ok;
  }

  /// La montura comió algo: recarga [bite] de golpe.
  void eat([double amount = bite]) {
    value = math.min(max, value + amount);
    if (exhausted && value >= resumeAt) exhausted = false;
  }

  /// Llena (al montar otra montura o reaparecer).
  void fill() {
    value = max;
    exhausted = false;
  }
}

/// Lo que muestra el arco de la estamina (igualdad por valor: el HUD se
/// redibuja solo si cambia).
class MountStaminaHud {
  const MountStaminaHud({
    required this.fraction,
    required this.arcScale,
    required this.buffed,
    required this.exhausted,
  });

  /// 0..1 de la máxima de ahora.
  final double fraction;

  /// Largo del arco respecto del de la base (1..1,5).
  final double arcScale;

  /// Con el efecto de comida (dorado).
  final bool buffed;

  /// Vacía y recargando hasta 20 (parpadea).
  final bool exhausted;

  @override
  bool operator ==(Object other) =>
      other is MountStaminaHud &&
      other.fraction == fraction &&
      other.arcScale == arcScale &&
      other.buffed == buffed &&
      other.exhausted == exhausted;

  @override
  int get hashCode => Object.hash(fraction, arcScale, buffed, exhausted);
}
