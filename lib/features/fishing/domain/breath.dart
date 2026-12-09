import 'dart:math' as math;

/// Oxígeno bajo el agua (`pesca_y_cocina.md` §5.3): baja buceando, se
/// llena arriba y, vacío, duele poco a poco ([drownPerSec]).
class Breath {
  static const baseSec = 30.0;
  static const refillSec = 3.0;

  /// Vida por segundo que se pierde sin oxígeno (de 100: 25 s).
  static const drownPerSec = 4.0;

  /// Barra (§5.3): fundido de entrada y salida (1/s) y cuánto sigue a la
  /// vista después de llenarse (s).
  static const fadeRate = 6.0, lingerSec = 1.0;

  /// Visibilidad de la barra (0–1).
  double shown = 0;
  double _fullFor = lingerSec;

  /// Daño de este paso de [dt]: [drownPerSec]·dt si está vacío bajo el
  /// agua (y no [free]), si no 0.
  static double drownDamage(double dt,
          {required bool underwater, required bool empty, bool free = false}) =>
      underwater && empty && !free ? drownPerSec * dt : 0;

  /// Segundos que quedan.
  double left = baseSec;

  /// Máximo actual (con la sopa del pescador, el doble).
  double max = baseSec;

  /// Sin aliento: hay que subir.
  bool get empty => left <= 0;

  /// 0..1 para el arco de burbujas.
  double get fraction => max <= 0 ? 0 : (left / max).clamp(0.0, 1.0);

  bool get full => left >= max;

  /// Avanza [dt]: bajo el agua gasta (salvo [free], montado); arriba se
  /// llena en [refillSec]. [multiplier] es el del plato (1 o 2).
  void step(double dt,
      {required bool underwater, bool free = false, double multiplier = 1}) {
    final newMax = baseSec * multiplier;
    if (newMax != max) {
      // Comer la sopa bajo el agua también da el aliento extra.
      left = left / max * newMax;
      max = newMax;
    }
    if (underwater && !free) {
      left = (left - dt).clamp(0.0, max);
    } else {
      left = (left + max / refillSec * dt).clamp(0.0, max);
    }
    _fullFor = full ? _fullFor + dt : 0;
    final want = _fullFor < lingerSec ? 1.0 : 0.0;
    shown += (want - shown) * (1 - math.exp(-fadeRate * dt));
  }
}
