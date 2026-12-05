import 'dart:math' as math;

/// Un resorte amortiguado para lo que el aire mueve (alas, brazos): sigue a
/// su objetivo con inercia y un pequeño rebote al soltarse.
///
/// Avanza en pasos fijos de 1/120 s (nunca atado a los FPS): el tiempo que
/// sobra queda para el cuadro siguiente.
class WingSpring {
  WingSpring({required this.stiffness, required this.damping});

  /// Rigidez (1/s²) y amortiguación (1 = sin rebote).
  final double stiffness, damping;

  double value = 0;
  double _velocity = 0;
  double _left = 0;

  static const _step = 1 / 120;

  void step(double target, double dt) {
    _left += math.min(dt, 0.25);
    final c = 2 * damping * math.sqrt(stiffness);
    while (_left >= _step) {
      _left -= _step;
      final a = stiffness * (target - value) - c * _velocity;
      _velocity += a * _step;
      value += _velocity * _step;
    }
  }
}
