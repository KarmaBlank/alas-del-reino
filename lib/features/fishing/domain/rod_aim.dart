import 'dart:math' as math;

import 'fishing_minigame.dart';

/// Hacia dónde apunta la caña en la mano de la vista mientras pescas
/// (`pesca_y_cocina.md` §4.2.3), en los ejes de la cámara: [elevation]
/// es el ángulo sobre el adelante (0 = horizontal, π/2 = vertical) y
/// [side] el ángulo hacia la derecha de la pantalla (positivo = derecha).
/// Lo suaviza [RodAim.step]; la vista solo lo convierte en giro.
class RodAim {
  /// Elevación con la línea afuera y sin pelea.
  static const restElevation = 0.55;

  /// Cuánto sube al cargar el lance a tope (la caña atrás, sin salirse
  /// de la vista; §4.2.5).
  static const chargeLift = 0.5;

  /// Hacia el centro de la pantalla (rad, negativo = izquierda): la
  /// punta queda a la vista.
  static const centerBias = -0.12;

  /// Latigazo del lance (§4.2.5): cuánto baja y cuánto dura.
  static const whipDip = 0.35, whipSec = 0.45;

  /// Punta doblada hacia el sedal (rad por unidad de tensión).
  static const tipBend = 0.9;

  /// Peleando: sube un poco; más al recoger; la tensión la baja.
  static const fightLift = 0.1, reelLift = 0.25, tensionDrop = 0.3;

  /// Cuánto se dobla hacia el lado al que jalas (rad por unidad de jalar).
  static const sideBend = 0.35;

  /// Temblor con la tensión en rojo (rad) y su ritmo (rad/s).
  static const shakeAmp = 0.03, shakeRate = 55.0;

  /// Rapidez del resorte (1/s); más rápida al cargar y en el vuelo.
  static const follow = 10.0, followCast = 25.0;

  double elevation = restElevation, side = centerBias;

  /// Lo que pide el minijuego ahora (sin suavizar).
  static (double elevation, double side) target(FishingMinigame g, double clock) {
    var e = restElevation;
    var s = centerBias;
    if (g.phase == FishPhase.charging) {
      e += chargeLift * g.power;
    } else if (g.phase == FishPhase.flying) {
      final t = (g.phaseTime / whipSec).clamp(0.0, 1.0);
      e -= whipDip * math.sin(math.pi * t);
    } else if (g.fighting) {
      e += (g.reeling ? reelLift : fightLift) - tensionDrop * g.tension;
      s += sideBend * g.pull;
      if (g.tension > 0.85) s += math.sin(clock * shakeRate) * shakeAmp;
    }
    return (e, s);
  }

  /// Avanza el resorte [dt] segundos hacia [target].
  void step(FishingMinigame g, double dt, double clock) {
    final (e, s) = target(g, clock);
    final fast =
        g.phase == FishPhase.charging || g.phase == FishPhase.flying;
    final k = 1 - math.exp(-(fast ? followCast : follow) * dt);
    elevation += (e - elevation) * k;
    side += (s - side) * k;
  }
}
