/// El paso fijo del combate (`combate.md` §4): todo lo del combate avanza
/// en pasos iguales de [dt], aunque el cuadro dure otra cosa. Así un combo
/// se siente igual a 30 y a 144 FPS.
class CombatStep {
  static const dt = 1 / 60;

  /// Como mucho tantos pasos por cuadro (un tirón largo no se «pone al
  /// día» de golpe).
  static const maxSteps = 8;

  double _acc = 0;

  /// Cuántos pasos de [dt] tocan en un cuadro de [frameDt] segundos.
  int take(double frameDt) {
    if (frameDt <= 0) return 0;
    _acc += frameDt;
    var n = (_acc / dt).floor();
    _acc -= n * dt;
    if (n > maxSteps) {
      n = maxSteps;
      _acc = 0;
    }
    return n;
  }

  /// Fracción del próximo paso ya transcurrida (para interpolar poses).
  double get alpha => (_acc / dt).clamp(0.0, 1.0);
}
