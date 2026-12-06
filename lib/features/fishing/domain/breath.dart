/// Aliento bajo el agua (`pesca_y_cocina.md` §5.3). Sin daño: al
/// acabarse, el jugador sube solo.
class Breath {
  static const baseSec = 30.0;
  static const refillSec = 3.0;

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
  }
}
