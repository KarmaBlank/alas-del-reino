import 'dart:math' as math;

import 'fishing_line.dart';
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

  // ── La tensión que se ve (§4.2.10, dueño 2026-12-09: «cuando mueves la
  // caña hacia un lado… se vea que hay tensión… cambias de lado tú
  // también… tu cámara») ──

  /// Peleando, el lado sigue un resorte con rebote: al cruzar de un lado
  /// al otro la caña pasa de largo un poco y vuelve (tiene peso).
  /// Frecuencia (rad/s) y amortiguación (< 1 rebota; 0,45 ≈ 20 %).
  static const swingFreq = 9.0, swingDamping = 0.45;

  /// Rapidez con que la tensión y lo tenso del sedal siguen al minijuego
  /// (1/s).
  static const strainFollow = 6.0, tautFollow = 5.0;

  /// Giro del tronco hacia el lado al que jalas (rad, a tope de tensión)
  /// e inclinación hacia ese lado (rad).
  static const torsoYawMax = 0.35, torsoRollMax = 0.12;

  /// Lo que gira (≈ 4°) e inclina (≈ 3°) la cámara hacia el lado al que
  /// jalas, a tope de tensión. Sin jalar vuelve al centro.
  static const camYawMax = 0.07, camRollMax = 0.05;

  /// Desde qué tensión tiembla la punta; temblor de la punta en el tope
  /// (rad, al doblez).
  static const trembleFrom = 0.7, trembleAmp = 0.12;

  double _sideVel = 0;

  /// Tensión suavizada 0..1.
  double strain = 0;

  /// Lo tenso del sedal 0 (cuelga) .. 1 (recto): tenso cuando el pez
  /// tira (corre) o cuando recoges; flojo si descansa y no recoges.
  double taut = 0;

  /// Cuánto va la caña hacia un lado, −1 izquierda .. +1 derecha (con el
  /// rebote puede pasar un poco de 1).
  double get lean => (side - centerBias) / sideBend;

  /// Peso que da la tensión al giro del cuerpo y de la cámara.
  double get _load => 0.4 + 0.6 * strain;

  /// Giro del tronco (rad, en Y del modelo, + izquierda: el modelo
  /// tiene +X a la izquierda).
  double get torsoYaw => -torsoYawMax * lean.clamp(-1.3, 1.3) * _load;

  /// Inclinación del tronco (rad, en Z del modelo, + baja la derecha).
  double get torsoRoll => torsoRollMax * lean.clamp(-1.3, 1.3) * _load;

  /// Giro de la cámara (rad, + derecha) y su inclinación (rad, + baja la
  /// derecha).
  double get camYaw => camYawMax * lean.clamp(-1.3, 1.3) * _load;
  double get camRoll => camRollMax * lean.clamp(-1.3, 1.3) * _load;

  /// Lo que se dobla la punta hacia el sedal (mezcla 0..1 en 3 tramos):
  /// en arco con la tensión, temblando cerca del tope.
  double bend(double clock) {
    final shake = strain > trembleFrom
        ? trembleAmp *
            (strain - trembleFrom) /
            (1 - trembleFrom) *
            math.sin(clock * shakeRate * 0.8)
        : 0.0;
    return (0.1 + tipBend * strain + shake).clamp(0.0, 1.0);
  }

  /// Lo que pide el sedal ahora (sin suavizar).
  static double tautTarget(FishingMinigame g) {
    if (!g.fighting) return 0;
    final pulling = g.mood == FishMood.run;
    // El pez corriendo tira: recto de la punta al corcho, siempre en el
    // tramo que endereza (> 0,9; §4.2.15). Antes 0,45 + 0,55·tensión: con
    // poca tensión colgaba ~0,4 u y no se veía tenso.
    var t = pulling
        ? (FishingLine.legacy ? 0.45 + 0.55 * g.tension : 0.92 + 0.08 * g.tension)
        : 0.5 * g.tension;
    // Recoger: tenso; recoger al pez cansado lo trae recto del todo
    // (§4.2.14).
    if (g.reeling) t = math.max(t, g.mood == FishMood.tired ? 1.0 : 0.6);
    return t.clamp(0.0, 1.0);
  }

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
    if (g.fighting) {
      // Resorte de segundo orden: cruza con peso.
      const w = swingFreq;
      _sideVel += (w * w * (s - side) - 2 * swingDamping * w * _sideVel) * dt;
      side += _sideVel * dt;
    } else {
      side += (s - side) * k;
      _sideVel = 0;
    }
    final ks = 1 - math.exp(-strainFollow * dt);
    strain += ((g.fighting ? g.tension : 0.0) - strain) * ks;
    final kt = 1 - math.exp(-tautFollow * dt);
    taut += (tautTarget(g) - taut) * kt;
  }
}
