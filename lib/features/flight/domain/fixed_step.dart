/// Reloj de paso fijo (`flight.md`, «Física a paso fijo»): la simulación
/// avanza siempre en pasos de [step] segundos, sin importar los FPS. El
/// cuadro le pasa el tiempo real y este dice cuántos pasos tocan; lo que
/// sobra queda para el cuadro siguiente y sirve para interpolar el dibujo.
class FixedStep {
  FixedStep({this.hz = 120, this.maxFrame = 0.25});

  /// Pasos por segundo.
  final int hz;

  /// El tiempo real máximo que se recupera de un cuadro. Más que eso es una
  /// pausa (ventana arrastrada, depurador): se descarta en vez de simular
  /// segundos de golpe. A 4 FPS el juego todavía va a tiempo real.
  final double maxFrame;

  double get step => 1 / hz;

  double _left = 0;

  /// Suma [dt] segundos reales y devuelve cuántos pasos corren ahora.
  int advance(double dt) {
    _left += dt.clamp(0.0, maxFrame);
    final n = (_left * hz + 1e-9).floor();
    _left -= n / hz;
    if (_left < 0) _left = 0;
    return n;
  }

  /// Qué tan entre el paso anterior y el último está el cuadro (0..1):
  /// para dibujar entre los dos estados.
  double get alpha => (_left * hz).clamp(0.0, 1.0);

  void reset() => _left = 0;
}
