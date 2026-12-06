import 'dart:math' as math;

import 'fish_catalog.dart';

/// Fases del minijuego (`pesca_y_cocina.md` §4.2), portado de Ecos del
/// Tiempo (`game_engine/rules/fishing_minigame.dart`).
enum FishPhase {
  /// Listo para lanzar.
  idle,

  /// Manteniendo: carga la distancia del lance.
  charging,

  /// La boya vuela.
  flying,

  /// Boya en el agua: señuelos hasta la picada real.
  waiting,

  /// Picada real: hay que reaccionar dentro de la ventana.
  bite,

  /// Barra: mantener el pez dentro de la zona.
  reel,

  /// Sacado.
  won,

  /// Se escapó (reaccionó antes, tarde, se vació la barra o cayó en
  /// tierra).
  lost,
}

/// Números del minijuego, los mismos de Ecos (§4.2).
abstract final class FishingTuning {
  static const chargeSec = 1.2;
  static const flySec = 0.5;
  static const biteMinSec = 2.5, biteMaxSec = 7.0;
  static const biteWindowSec = 1.1;
  static const nibblesMax = 3;
  static const zoneBase = 0.24;
  static const progressStart = 0.25;
  static const progressGain = 0.10, progressDrain = 0.12;

  static double difficulty(FishRarity r) => switch (r) {
        FishRarity.common => 0.6,
        FishRarity.rare => 0.9,
        FishRarity.epic => 1.25,
        FishRarity.legendary => 1.6,
      };
}

/// Minijuego de pesca, **puro** y local de cada jugador. La vista llama
/// [press] / [release] y [tick], y lee las posiciones para dibujar. El
/// pez lo elige quien llama, al clavar ([hook]).
class FishingMinigame {
  FishingMinigame(this._rand);

  final double Function() _rand;

  FishPhase phase = FishPhase.idle;

  /// Por qué se perdió (para el aviso).
  String? lostReason;

  /// Carga del lance 0..1 (distancia).
  double power = 0;

  /// Tiempo en la fase actual.
  double phaseTime = 0;

  /// Picada real y los señuelos antes (s desde que cayó la boya).
  double biteAt = 0;
  final List<double> nibbles = [];

  /// Hay un señuelo sonando ahora (la boya tiembla, pero no es la picada).
  bool get nibbling =>
      phase == FishPhase.waiting &&
      nibbles.any((n) => phaseTime >= n && phaseTime < n + 0.25);

  /// Pez clavado.
  FishCatch? fish;

  // Barra (0 = abajo, 1 = arriba).
  double zonePos = 0;
  double zoneVel = 0;
  double fishPos = 0.5;
  double _fishTarget = 0.5;
  double _retarget = 0;
  double progress = 0;
  bool _holding = false;

  double get zoneSize => FishingTuning.zoneBase;

  bool get fishInside => fishPos >= zonePos && fishPos <= zonePos + zoneSize;

  /// Hay una línea afuera (boya volando o en el agua, o pez en la barra).
  bool get active =>
      phase != FishPhase.idle &&
      phase != FishPhase.won &&
      phase != FishPhase.lost;

  /// Mantener: cargar el lance, clavar la picada o subir la zona.
  void press() {
    _holding = true;
    switch (phase) {
      case FishPhase.idle || FishPhase.won || FishPhase.lost:
        _go(FishPhase.charging);
        power = 0;
        fish = null;
        lostReason = null;
      case FishPhase.waiting:
        // Reaccionar antes de la picada real: se pierde.
        _lose('Tiraste antes de tiempo');
      default:
        break;
    }
  }

  void release() {
    _holding = false;
    if (phase == FishPhase.charging) _go(FishPhase.flying);
  }

  /// La picada se clavó: arranca la barra con [c].
  void hook(FishCatch c) {
    if (phase != FishPhase.bite) return;
    fish = c;
    zonePos = 0;
    zoneVel = 0;
    fishPos = 0.5;
    _fishTarget = 0.5;
    _retarget = 0;
    progress = FishingTuning.progressStart;
    _go(FishPhase.reel);
  }

  /// Recoger la línea (clic derecho): vuelve a esperar sin aviso.
  void reelIn() {
    _holding = false;
    _go(FishPhase.idle);
  }

  /// Se pierde el lance por [why] (p. ej. la boya cayó en tierra).
  void fail(String why) => _lose(why);

  void tick(double dt) {
    phaseTime += dt;
    switch (phase) {
      case FishPhase.charging:
        power = math.min(1, power + dt / FishingTuning.chargeSec);
      case FishPhase.flying:
        if (phaseTime >= FishingTuning.flySec) _land();
      case FishPhase.waiting:
        if (phaseTime >= biteAt) _go(FishPhase.bite);
      case FishPhase.bite:
        if (phaseTime >= FishingTuning.biteWindowSec) {
          _lose('Se fue sin picar');
        }
      case FishPhase.reel:
        _reel(dt);
      default:
        break;
    }
  }

  void _land() {
    _go(FishPhase.waiting);
    biteAt = FishingTuning.biteMinSec +
        (FishingTuning.biteMaxSec - FishingTuning.biteMinSec) * _rand();
    nibbles.clear();
    final n = (_rand() * (FishingTuning.nibblesMax + 1)).floor();
    for (var i = 0; i < n; i++) {
      nibbles.add(biteAt * (0.15 + 0.7 * _rand()));
    }
    nibbles.sort();
  }

  void _reel(double dt) {
    // Zona: mantener sube, soltar cae (con inercia).
    const lift = 3.2, gravity = 2.6, maxV = 1.2;
    zoneVel = (zoneVel + (_holding ? lift : -gravity) * dt).clamp(-maxV, maxV);
    zonePos += zoneVel * dt;
    final top = 1 - zoneSize;
    if (zonePos <= 0) {
      zonePos = 0;
      zoneVel = math.max(0, zoneVel);
    } else if (zonePos >= top) {
      zonePos = top;
      zoneVel = math.min(0, zoneVel);
    }
    // Pez: cambia de objetivo más seguido y salta más cuanto más raro.
    final d = FishingTuning.difficulty(fish?.def.rarity ?? FishRarity.common);
    _retarget -= dt;
    if (_retarget <= 0) {
      _fishTarget = _rand();
      _retarget = (1.6 - 0.6 * d).clamp(0.25, 2.0) * (0.5 + _rand());
    }
    final speed = 0.35 * d;
    final step = (_fishTarget - fishPos).clamp(-speed * dt, speed * dt);
    fishPos = (fishPos + step).clamp(0.0, 1.0);
    progress += (fishInside
            ? FishingTuning.progressGain
            : -FishingTuning.progressDrain) *
        dt;
    if (progress >= 1) {
      progress = 1;
      _go(FishPhase.won);
    } else if (progress <= 0) {
      progress = 0;
      _lose('Se soltó el pez');
    }
  }

  void _lose(String why) {
    lostReason = why;
    _go(FishPhase.lost);
  }

  void _go(FishPhase p) {
    phase = p;
    phaseTime = 0;
  }
}
