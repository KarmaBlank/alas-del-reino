import 'dart:math' as math;

import 'melee.dart';
import 'weapons.dart';

/// La vista con peso (`combate.md` §18.11): cuánto se inclina, cabecea y
/// avanza la cámara (y con ella los brazos) según el golpe. Dart puro.
class CombatLean {
  const CombatLean({this.roll = 0, this.pitch = 0, this.push = 0});

  /// Inclinación lateral (rad); + baja el lado derecho.
  final double roll;

  /// Cabeceo (rad); + mira hacia abajo.
  final double pitch;

  /// Avance de la cámara hacia donde mira (u); − hacia atrás.
  final double push;

  static const none = CombatLean();
}

abstract final class WeightyView {
  /// Inclinación máxima del tajo a dos manos y del fuerte (rad).
  static const twoHandRoll = 4 * math.pi / 180, heavyRoll = 6 * math.pi / 180;

  /// Las armas de una mano se inclinan esto respecto de las de dos.
  static const oneHandShare = 0.4;

  /// Lo que avanza el fuerte al soltarse (u, con carga 1) y lo que se
  /// recoge al cargarlo.
  static const heavyPush = 0.11, heavyGather = 0.03;

  /// La estocada avanza poco.
  static const thrustPush = 0.04;

  /// Cuánto cierra el campo de visión el arco tenso a tope (§17.3).
  static const bowFovClose = 0.2;

  /// Hacia dónde está alzada la hoja en la preparación: +1 a la derecha.
  static double _side(SwingKind k) => switch (k) {
        SwingKind.light1 || SwingKind.heavy => 1,
        SwingKind.light2 => -1,
        SwingKind.light3 => 0,
      };

  static double _ease(double p) => p * p * (3 - 2 * p);

  /// La vista para el cuerpo a cuerpo con [kind] en [phase] de [swing], a
  /// [progress] (0–1) de la fase, con [charge] (0–1) del fuerte.
  static CombatLean of({
    required WeaponKind kind,
    required MeleePhase phase,
    required SwingKind swing,
    required double progress,
    double charge = 0,
  }) {
    if (kind == WeaponKind.caster) return CombatLean.none;
    final p = progress.clamp(0.0, 1.0);
    final two = kind == WeaponKind.twoHand;
    final share = two ? 1.0 : oneHandShare;
    final heavy = swing == SwingKind.heavy;
    final maxRoll = (heavy ? heavyRoll : twoHandRoll) * share;
    final side = _side(swing);
    final pushK = two ? 1.3 : 1.0;
    switch (phase) {
      case MeleePhase.charging:
        // Se recoge: atrás, el lado del arma bajo, mirando un poco arriba.
        final c = charge.clamp(0.0, 1.0);
        return CombatLean(
          roll: maxRoll * 0.7 * c,
          pitch: -0.02 * c * share,
          push: -heavyGather * c * pushK,
        );
      case MeleePhase.windup:
        // Lleva el peso al lado donde alza la hoja.
        final e = _ease(p);
        return CombatLean(
          roll: side * maxRoll * 0.7 * e,
          pitch: -0.015 * e * share,
          push: heavy ? -heavyGather * pushK * e : 0,
        );
      case MeleePhase.active:
        // Cruza al otro lado con el tajo; el fuerte y la estocada avanzan.
        final e = _ease(p);
        final from = side * maxRoll * 0.7;
        final to = -side * maxRoll;
        final f = math.sin(math.pi * math.min(1.0, p * 1.2));
        final push = heavy
            ? heavyPush * (0.6 + 0.4 * charge.clamp(0.0, 1.0)) * pushK
            : swing == SwingKind.light3
                ? thrustPush * pushK
                : 0.0;
        // El fuerte sale de donde se recogió (sin saltos).
        final gather = heavy ? -heavyGather * pushK * (1 - e) : 0.0;
        return CombatLean(
          roll: from + (to - from) * e,
          pitch: (heavy ? 0.045 : 0.015) * share * f,
          push: gather + push * f,
        );
      case MeleePhase.recover:
        // Vuelve a su sitio en la primera mitad del reposo.
        final k = 1 - _ease(math.min(1.0, p * 2));
        return CombatLean(roll: -side * maxRoll * k);
      case MeleePhase.idle:
      case MeleePhase.blocking:
      case MeleePhase.staggered:
        return CombatLean.none;
    }
  }
}

/// Un sonido de una capa: fuerza y tono.
typedef SoundLayer = ({double gain, double pitch});

/// El sonido en capas de cada golpe (`combate.md` §18.11): el silbido al
/// aire, el choque según el material (lo elige el controlador) y la capa
/// grave del peso. Dart puro.
abstract final class ImpactLayers {
  /// El silbido: el arma pesada y el fuerte, más graves y fuertes.
  static SoundLayer swish(SwingKind k, WeaponKind w) {
    final two = w == WeaponKind.twoHand;
    final heavy = k == SwingKind.heavy;
    return (
      gain: (heavy ? 1.0 : 0.75) * (two ? 1.15 : 1),
      pitch: (heavy ? 0.7 : (k == SwingKind.light3 ? 1.2 : 1)) *
          (two ? 0.82 : 1),
    );
  }

  /// El choque del material: el fuerte, más fuerte y grave.
  static SoundLayer material(SwingKind k, WeaponKind w) {
    final two = w == WeaponKind.twoHand;
    final heavy = k == SwingKind.heavy;
    return (
      gain: heavy ? 1.3 : 1,
      pitch: (heavy ? 0.75 : (k == SwingKind.light3 ? 1.1 : 1)) *
          (two ? 0.9 : 1),
    );
  }

  /// La capa grave del golpe que conecta: crece con el peso.
  static SoundLayer thump(SwingKind k, WeaponKind w, {double charge = 0}) {
    final two = w == WeaponKind.twoHand;
    final base = switch (k) {
      SwingKind.light1 || SwingKind.light2 => 0.35,
      SwingKind.light3 => 0.5,
      SwingKind.heavy => 0.8 + 0.4 * charge.clamp(0.0, 1.0),
    };
    return (
      gain: math.min(1.4, base * (two ? 1.3 : 1)),
      pitch: (k == SwingKind.heavy ? 0.8 : 1) * (two ? 0.85 : 1),
    );
  }

  /// La capa grave de un golpe que te llega: bloqueado, suave; con la
  /// guardia rota o recibido, fuerte; con parry, nada (suena la
  /// campanada).
  static SoundLayer? received(GuardResult r, double weight) => switch (r) {
        GuardResult.parried => null,
        GuardResult.blocked => (gain: 0.45 * weight, pitch: 1.1),
        GuardResult.guardBroken => (gain: 0.9 * weight, pitch: 0.85),
        GuardResult.hit => (gain: 0.7 * weight, pitch: 0.9),
      };
}
