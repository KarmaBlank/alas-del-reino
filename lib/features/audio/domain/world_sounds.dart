/// Cuándo suenan el ave, el agua y la pesca (`audio.md` §10.9). Dart
/// puro: lo prueba `flutter test`; el juego solo le pasa el estado de
/// cada cuadro y manda lo que devuelve al isolate.
library;

import 'dart:math' as math;

import 'sfx_rules.dart';

/// Cuánto se oye algo a [distance] u de la cámara (1 encima, ½ a
/// [half] u).
double hearAt(double distance, {double half = 12}) {
  final k = distance.abs() / half;
  return 1 / (1 + k * k);
}

/// Las alas de un ave (§10.9.1): un golpe de aire en cada bajada del ala
/// cuando aletea fuerte (al despegar, al subir) y, planeando rápido, el
/// viento en las plumas cada pocos segundos.
class WingSounds {
  /// Fuerza del aleteo (0..1) desde la que suena cada golpe.
  static const minFlap = 0.3;

  /// Rapidez (u/s) desde la que se oye el viento al planear.
  static const glideSpeed = 6.0;

  /// Cada cuánto (s) el viento en las plumas, con algo de azar.
  static const glideEvery = 3.2;

  double? _lastPhase;
  double _glideWait = 1.0;

  // Aleteo seguido: los primeros golpes (el despegue) suenan plenos y
  // luego bajan hasta la mitad, para que subir largo no canse.
  int _streak = 0;
  double _sinceFlap = 9;
  int _n = 0;

  /// Avanza [dt] s. [wingPhase]: la fase del aleteo (rad, la del dibujo:
  /// el ala arriba en π/2 de cada vuelta); [strength] 0..1 cuánto empuja
  /// (`lift / 3,5`); [airborne] si vuela; [speed] u/s; [distance] a la
  /// cámara; [pan] 0..1; [size] 1 el ave de montar (más grande, más
  /// grave). Devuelve los efectos que tocan este cuadro.
  List<SfxEvent> step(
    double dt, {
    required double wingPhase,
    required double strength,
    required bool airborne,
    required double speed,
    required double distance,
    double pan = 0.5,
    double size = 1,
  }) {
    final out = <SfxEvent>[];
    _sinceFlap += dt;
    if (_sinceFlap > 1.2) _streak = 0;
    final last = _lastPhase;
    _lastPhase = wingPhase;
    if (!airborne || last == null) {
      _glideWait = 1.0;
      return out;
    }
    final hear = hearAt(distance);
    final pitch = 1 / math.pow(size.clamp(0.4, 3.0), 0.35).toDouble();
    // Una bajada del ala: la fase pasa por π/2 (arriba) de alguna vuelta.
    if (strength >= minFlap && wingPhase > last) {
      final top = (last - math.pi / 2) / (2 * math.pi);
      final now = (wingPhase - math.pi / 2) / (2 * math.pi);
      if (now.floor() > top.floor()) {
        final tire = 0.5 + 0.5 * math.exp(-_streak / 4);
        _streak++;
        _sinceFlap = 0;
        final g = (0.45 + 0.55 * strength) * tire * hear;
        if (g > 0.02) {
          out.add(SfxEvent(SfxKind.flap, gain: g, pan: pan, pitch: pitch));
        }
      }
    }
    // Planeando rápido: el viento en las plumas.
    if (strength < minFlap && speed > glideSpeed) {
      _glideWait -= dt;
      if (_glideWait <= 0) {
        _n++;
        _glideWait = glideEvery * (0.8 + 0.4 * ((_n * 0.618) % 1));
        final g = math.min(1.0, speed / 25) * hear;
        if (g > 0.02) {
          out.add(SfxEvent(SfxKind.glide,
              gain: g, pan: pan, pitch: pitch, length: 1.8));
        }
      }
    } else {
      _glideWait = math.min(_glideWait, 0.6);
    }
    return out;
  }
}

/// El grito del ave cuando la llamas (§10.9.1): contesta a los 0,3 s;
/// de lejos se oye apagado, pero se oye (viene de la niebla).
SfxEvent birdCall({required double distance, double pan = 0.5}) => SfxEvent(
      SfxKind.birdCall,
      gain: math.max(0.35, hearAt(distance, half: 40)),
      pan: pan,
      bright: (1 - distance / 400).clamp(0.3, 1.0),
      delay: 0.3 + math.min(1.2, distance / 340),
    );

/// Un chapuzón (§10.9.2). [entering]: entra al agua (si no, sale a la
/// orilla); [down] la rapidez hacia abajo al entrar (u/s); [size] 1 el
/// viajero, ~2 el ave. null si no suena.
SfxEvent? splash({
  required bool entering,
  required double down,
  required double distance,
  double size = 1,
  double pan = 0.5,
}) {
  final s = size.clamp(0.3, 3.0);
  // Tamaño: caer de alto es 1; entrar nadando ~0,4; salir ~0,2.
  final big = entering
      ? (0.3 + down.abs() / 12).clamp(0.3, 1.0)
      : 0.18;
  final gain = (entering ? 0.55 + 0.5 * big : 0.4) *
      math.min(1.4, math.sqrt(s)) *
      hearAt(distance, half: 15);
  if (gain < 0.02) return null;
  return SfxEvent(
    SfxKind.splash,
    gain: gain,
    pan: pan,
    pitch: 1 / math.pow(s, 0.25).toDouble(),
    bright: big,
  );
}

/// De qué lado suena algo en [toSource] (dirección desde la cámara)
/// con la cámara mirando a [look] y [up] arriba: 0 izquierda, 1 derecha.
/// Todos son (x, y, z).
double panFor(
  ({double x, double y, double z}) toSource,
  ({double x, double y, double z}) look,
  ({double x, double y, double z}) up,
) {
  // Derecha = mirada × arriba.
  final rx = look.y * up.z - look.z * up.y;
  final ry = look.z * up.x - look.x * up.z;
  final rz = look.x * up.y - look.y * up.x;
  final rl = math.sqrt(rx * rx + ry * ry + rz * rz);
  final sl = math.sqrt(toSource.x * toSource.x +
      toSource.y * toSource.y +
      toSource.z * toSource.z);
  if (rl < 1e-9 || sl < 1e-9) return 0.5;
  final side = (rx * toSource.x + ry * toSource.y + rz * toSource.z) / (rl * sl);
  return (0.5 + 0.4 * side).clamp(0.0, 1.0);
}
