import 'dart:math' as math;

/// Sigue un valor que tiembla (la altura de una montura que corre sobre
/// el terreno facetado, `camera.md` §8) con un resorte crítico que además
/// copia la tendencia lenta del valor.
///
/// - Una pendiente se sigue sin atraso: la tendencia (velocidad del
///   valor, suavizada en [trendTime] s) empuja al resorte.
/// - El rebote de cada paso y las facetas casi no pasan: queda un
///   balanceo leve, bajo y amortiguado (con ω = 4 y pasos a 3 Hz, ~17 %).
/// - Nunca se aparta más de [maxLag] del valor real.
/// - Sub-pasos de 1/120 s: da lo mismo a 30 o a 144 cuadros por segundo.
///
/// Dart puro.
class SmoothFollow {
  SmoothFollow({this.omega = 4, this.trendTime = 0.25, this.maxLag = 0.3});

  /// Resorte crítico (rad/s): más bajo, más suave.
  double omega;

  /// Cuánto se suaviza la tendencia (s).
  double trendTime;

  /// Lo más que se aparta del valor real.
  double maxLag;

  /// Si se aparta más que esto de golpe (un teletransporte), salta.
  static const snapDistance = 3.0;

  static const maxStep = 1 / 120;

  double value = 0, velocity = 0, trend = 0;
  double? _last;

  bool get ready => _last != null;

  /// Arranca quieto en [v].
  void reset(double v) {
    value = v;
    velocity = 0;
    trend = 0;
    _last = v;
  }

  /// Olvida todo: el próximo [step] arranca en su objetivo.
  void clear() => _last = null;

  /// Avanza [dt] s hacia [target]. Devuelve el valor suavizado.
  double step(double dt, double target) {
    final last = _last;
    if (last == null || (target - value).abs() > snapDistance) {
      reset(target);
      return value;
    }
    if (dt <= 0) return value;
    final raw = (target - last) / dt;
    _last = target;
    // El objetivo se mueve en línea recta dentro del cuadro.
    var left = dt;
    var t = last;
    while (left > 1e-9) {
      final h = math.min(left, maxStep);
      left -= h;
      trend += (raw - trend) * (1 - math.exp(-h / trendTime));
      final w = omega;
      // Semi-implícito con ω·h ≤ 0,05: estable de sobra. El valor y el
      // objetivo avanzan juntos (si no, queda un sub-paso atrás).
      velocity += (w * w * (t - value) + 2 * w * (trend - velocity)) * h;
      value += velocity * h;
      t += raw * h;
    }
    final lag = value - target;
    if (lag.abs() > maxLag) {
      value = target + lag.sign * maxLag;
      // Lo que empuja más allá del tope se pierde.
      if (velocity * lag > 0) velocity = trend;
    }
    return value;
  }
}
