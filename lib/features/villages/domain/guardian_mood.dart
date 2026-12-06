import 'dart:math' as math;

/// En qué está un guardián de santuario (`aldeas_y_liga.md` §9.4).
enum GuardianState {
  /// Nadie cerca: echado (o enroscado), respira y mira alrededor.
  rest,

  /// Te notó: se levanta y se sacude (o alza la cabeza) ~1,2 s.
  rise,

  /// Te mira, gira el cuerpo hacia ti y espera la E.
  watch,
}

/// Lo que el guardián quiere hacer en este paso: el controlador lo pasa
/// al cuerpo (gesto, adónde mira, si gira hacia el jugador).
class GuardianIntent {
  GuardianIntent();

  /// Acaba de notarte (un aviso y el gesto, una vez por acercamiento).
  bool noticed = false;

  /// Mirar al jugador (si no, mira hacia [idleYaw] / [idlePitch]).
  bool lookAtPlayer = false;

  /// Girar el cuerpo hacia el jugador (pasos cortos en el lugar).
  bool facePlayer = false;

  /// Echado (true) o de pie.
  bool resting = true;

  /// Sacudirse (el gesto de alzarse).
  bool shake = false;

  /// Mirada de reposo: giro a los lados y arriba-abajo respecto del
  /// cuerpo (rad).
  double idleYaw = 0, idlePitch = 0;
}

/// La conducta de un guardián de santuario (`aldeas_y_liga.md` §9.4):
/// aunque nadie se acerque respira y mira alrededor; al acercarte te nota,
/// se alza con un gesto, te mira y gira hacia ti. Al alejarte vuelve a
/// echarse. Dart puro y determinista (semilla).
class GuardianMood {
  GuardianMood(int seed) : _rng = math.Random(seed) {
    _pickLook();
  }

  /// A esta distancia te nota; más allá de [forgetRadius] vuelve a echarse
  /// (histéresis: no parpadea en el borde).
  static const noticeRadius = 28.0, forgetRadius = 42.0;

  /// Lo que dura el gesto de alzarse (s).
  static const riseTime = 1.2;

  final math.Random _rng;
  GuardianState state = GuardianState.rest;
  double _t = 0, _lookLeft = 0;
  double _yaw = 0, _pitch = 0;
  final GuardianIntent intent = GuardianIntent();

  void _pickLook() {
    _lookLeft = 2.5 + _rng.nextDouble() * 3;
    // Casi siempre hacia los lados; a veces al frente o al cielo.
    _yaw = (_rng.nextDouble() * 2 - 1) * 1.2;
    _pitch = _rng.nextDouble() < 0.2 ? 0.35 : (_rng.nextDouble() - 0.5) * 0.3;
  }

  /// Avanza [dt] con el jugador a [distance] u. [facingError]: ángulo (rad)
  /// entre adónde mira el cuerpo y el jugador.
  GuardianIntent step(double dt, double distance, double facingError) {
    _t += dt;
    final i = intent..noticed = false;
    switch (state) {
      case GuardianState.rest:
        if (distance < noticeRadius) {
          state = GuardianState.rise;
          _t = 0;
          i.noticed = true;
        }
      case GuardianState.rise:
        if (_t >= riseTime) {
          state = GuardianState.watch;
          _t = 0;
        }
      case GuardianState.watch:
        if (distance > forgetRadius) {
          state = GuardianState.rest;
          _t = 0;
          _pickLook();
        }
    }
    _lookLeft -= dt;
    if (_lookLeft <= 0) _pickLook();
    i
      ..resting = state == GuardianState.rest
      // Se sacude a mitad del gesto, ya de pie.
      ..shake = state == GuardianState.rise && _t >= 0.4 && _t < 0.4 + dt
      ..lookAtPlayer = state != GuardianState.rest
      ..facePlayer = state == GuardianState.watch && facingError > 0.5
      ..idleYaw = _yaw
      ..idlePitch = _pitch;
    return i;
  }
}
