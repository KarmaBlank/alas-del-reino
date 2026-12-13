import 'dart:math' as math;

/// El vaivén de las manos de la vista en 1.ª persona
/// (`primera_persona.md` §4, §12.1): respiración, el ocho del paso (solo
/// pisando y sin deslizar: saltando o deslizándote la mano queda quieta),
/// la inercia al mirar, el golpe al aterrizar y el bajar y subir al
/// cambiar de casilla. Todo fórmula y resortes; Dart puro.
/// Distancias en u (espacio de la cámara: x derecha, y arriba, z
/// adelante) y ángulos en radianes.
class HandSway {
  double x = 0, y = 0, z = 0;

  /// Alabeo de la mano con el paso (rad, + a la izquierda).
  double roll = 0;

  /// Retraso de las manos al girar la vista (+ a la derecha / abajo).
  double lagYaw = 0, lagPitch = 0;

  /// 0 a la vista, 1 escondida abajo (cambio de casilla).
  double lower = 0;

  double _clock = 0, _air = 0, _land = 0;

  /// 0 pisando, 1 en el aire o deslizando: apaga el paso (§12.1).
  double _still = 0;
  double _lagYawV = 0, _lagPitchV = 0;
  double _swapT = -1;
  bool _swapped = false;

  static const _swapHalf = 0.15;

  /// Hasta dónde se atrasan las manos al mirar (rad).
  static const maxLag = 0.1;

  /// Cuánto tarda el paso en apagarse al saltar o deslizar (s).
  static const stillTime = 0.08;

  /// Cuánto baja la mano al aterrizar (u).
  static const landDip = 0.012;

  /// Empieza a bajar la mano para cambiar lo que lleva.
  void startSwap() {
    if (_swapT < 0 || _swapT > _swapHalf) {
      _swapT = 0;
      _swapped = false;
    }
  }

  /// Bajando para cambiar de casilla (todavía no subió).
  bool get swapping => _swapT >= 0;

  /// Avanza [dt]. [gait]: fase del paso (rad, la del cuerpo); [walk] y
  /// [run] 0–1; [grounded]; [sliding]: deslizándose con C; [yawRate],
  /// [pitchRate]: giro de la vista (rad/s). [climb] (cuánto sube o cae
  /// la cámara, u/s) ya no mueve la mano (§12.1).
  /// Devuelve true el cuadro en que la mano llegó abajo (ahí se
  /// cambia el objeto).
  bool step(
    double dt, {
    double gait = 0,
    double walk = 0,
    double run = 0,
    bool grounded = true,
    bool sliding = false,
    double yawRate = 0,
    double pitchRate = 0,
    double climb = 0,
  }) {
    if (dt <= 0) return false;
    _clock += dt;
    // Aire y aterrizaje.
    final wasAir = _air;
    _air += ((grounded ? 0.0 : 1.0) - _air) * (1 - math.exp(-6 * dt));
    if (grounded && wasAir > 0.5) _land = 1;
    _land *= math.exp(-dt / 0.2 * 3);

    // Saltando, cayendo o deslizando, el paso se apaga (§12.1).
    final still = grounded && !sliding ? 0.0 : 1.0;
    _still += (still - _still) * (1 - math.exp(-dt / stillTime));

    // Respiración: 3 mm a 0,25 Hz.
    final breath = 0.003 * math.sin(_clock * 2 * math.pi * 0.25);
    // Ocho del paso: de lado a la cadencia, de alto al doble (la mano
    // baja cuando pisa), un vaivén adelante y atrás y un alabeo chico.
    final amp =
        walk.clamp(0.0, 1.0) * (1 + 0.8 * run.clamp(0.0, 1.0)) * (1 - _still);
    final sx = 0.009 * amp * math.sin(gait);
    final sy = -0.007 * amp * 0.5 * (1 - math.cos(2 * gait));
    final sz = 0.003 * amp * math.cos(2 * gait);
    roll = 0.035 * amp * math.sin(gait);

    // Inercia: resorte crítico hacia el retraso que pide el giro.
    const w = 14.0;
    final ty = (-yawRate * 0.025).clamp(-maxLag, maxLag);
    _lagYawV += (w * w * (ty - lagYaw) - 2 * w * _lagYawV) * dt;
    lagYaw += _lagYawV * dt;
    final tp = (-pitchRate * 0.025).clamp(-maxLag, maxLag);
    _lagPitchV += (w * w * (tp - lagPitch) - 2 * w * _lagPitchV) * dt;
    lagPitch += _lagPitchV * dt;

    // Cambio de casilla: baja 0,15 s, cambia, sube 0,15 s.
    var swapNow = false;
    if (_swapT >= 0) {
      _swapT += dt;
      if (!_swapped && _swapT >= _swapHalf) {
        _swapped = true;
        swapNow = true;
      }
      final k = _swapT < _swapHalf
          ? _swapT / _swapHalf
          : 1 - (_swapT - _swapHalf) / _swapHalf;
      lower = _smooth(k);
      if (_swapT >= 2 * _swapHalf) {
        _swapT = -1;
        lower = 0;
      }
    }

    x = sx;
    // En el aire ya no sube ni se atrasa al subir o caer: quieta (§12.1).
    y = breath + sy - landDip * _land;
    z = sz;
    return swapNow;
  }

  static double _smooth(double u) {
    final x = u.clamp(0.0, 1.0);
    return x * x * (3 - 2 * x);
  }
}
