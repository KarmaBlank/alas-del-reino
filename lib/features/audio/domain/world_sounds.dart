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

/// Las alas de un ave (§10.9.1). Un golpe de aire solo en el despegue
/// (los primeros [takeoffBeats] golpes) y al empezar a subir tras un rato
/// sin aletear ([climbBeats]); aleteando seguido (sostenerse sobre el
/// agua, crucero) no se repite cada golpe: queda un viento suave, como al
/// planear rápido. Cada golpe varía un poco de tono y volumen.
class WingSounds {
  WingSounds({int seed = 1}) : _seed = seed == 0 ? 1 : seed;

  /// Fuerza del aleteo (0..1) desde la que cuenta como golpe.
  static const minFlap = 0.3;

  /// Golpes que suenan al despegar (del suelo o del agua).
  static const takeoffBeats = 3;

  /// Golpes que suenan al volver a subir en el aire, tras [restSec] s sin
  /// aletear fuerte.
  static const climbBeats = 2;
  static const restSec = 2.5;

  /// Rapidez (u/s) desde la que se oye el viento en las plumas.
  static const glideSpeed = 6.0;

  /// Cada cuánto (s) el viento en las plumas, con algo de azar.
  static const glideEvery = 3.2;

  /// Volumen del viento aleteando seguido (sobre el de planear).
  static const sustainGain = 0.6;

  int _seed;
  double? _lastPhase;
  bool _wasAir = false;
  double _glideWait = 1.0;
  int _beatsLeft = 0;
  double _rest = 99;

  /// 0..1, determinista por semilla (las pruebas y el video se repiten).
  double _rand() {
    _seed ^= _seed << 13;
    _seed &= 0xffffffff;
    _seed ^= _seed >> 17;
    _seed ^= _seed << 5;
    _seed &= 0xffffffff;
    return _seed / 0x100000000;
  }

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
    final last = _lastPhase;
    _lastPhase = wingPhase;
    final wasAir = _wasAir;
    _wasAir = airborne;
    if (!airborne || last == null) {
      _glideWait = 1.0;
      _beatsLeft = 0;
      _rest = 99;
      return out;
    }
    // Recién despegado: el despegue suena.
    if (!wasAir) _beatsLeft = takeoffBeats;
    final flapping = strength >= minFlap;
    if (flapping) {
      // Empieza a subir tras un rato sin aletear: unos golpes.
      if (_rest >= restSec) _beatsLeft = math.max(_beatsLeft, climbBeats);
      _rest = 0;
    } else {
      _rest += dt;
    }
    final hear = hearAt(distance);
    final pitch = 1 / math.pow(size.clamp(0.4, 3.0), 0.35).toDouble();
    // Una bajada del ala: la fase pasa por π/2 (arriba) de alguna vuelta.
    if (flapping && _beatsLeft > 0 && wingPhase > last) {
      final top = (last - math.pi / 2) / (2 * math.pi);
      final now = (wingPhase - math.pi / 2) / (2 * math.pi);
      if (now.floor() > top.floor()) {
        _beatsLeft--;
        // Al azar: tono ±7 % y volumen 0 a −3 dB.
        final g = (0.45 + 0.55 * strength) *
            (0.7 + 0.3 * _rand()) *
            hear;
        if (g > 0.02) {
          out.add(SfxEvent(SfxKind.flap,
              gain: g, pan: pan, pitch: pitch * (0.93 + 0.14 * _rand())));
        }
      }
    }
    // Viento en las plumas: planeando rápido o aleteando seguido.
    final sustained = flapping && _beatsLeft == 0;
    if (speed > glideSpeed && (!flapping || sustained)) {
      _glideWait -= dt;
      if (_glideWait <= 0) {
        _glideWait = glideEvery * (0.8 + 0.4 * _rand());
        final g = math.min(1.0, speed / 25) *
            (sustained ? sustainGain : 1) *
            (0.8 + 0.2 * _rand()) *
            hear;
        if (g > 0.02) {
          out.add(SfxEvent(SfxKind.glide,
              gain: g,
              pan: pan,
              pitch: pitch * (0.9 + 0.2 * _rand()),
              length: 1.8));
        }
      }
    } else {
      _glideWait = math.min(_glideWait, 0.6);
    }
    return out;
  }
}

/// Que dos chapuzones del mismo cuerpo no se pisen (§10.9.2): uno cada
/// [gap] s como mucho (un ave que roza o se mece en la orilla).
class SplashGate {
  static const gap = 0.6;
  double _since = gap;

  /// Avanza [dt]; true si este chapuzón [want] puede sonar.
  bool step(double dt, bool want) {
    _since += dt;
    if (!want || _since < gap) return false;
    _since = 0;
    return true;
  }
}

/// Las brazadas al nadar (§10.11): el viajero, el ave o la montura en el
/// agua y moviéndose. Una cada [interval] s (± 15 % al azar), más
/// seguido cuanto más rápido y más espaciado si el cuerpo es grande.
class SwimStrokes {
  SwimStrokes({int seed = 3}) : _rng = math.Random(seed);

  /// Rapidez mínima para bracear (u/s): quieto en el agua no suena.
  static const minSpeed = 0.25;

  /// La primera brazada al empezar a nadar llega a los [firstAt] s.
  static const firstAt = 0.35;

  final math.Random _rng;
  double _wait = firstAt;

  /// Segundos entre brazadas a [speed] u/s; [size] 0 el viajero, si no
  /// el tamaño del ave o la montura.
  static double interval(double speed, double size) {
    final base = (1.7 - 0.3 * speed).clamp(0.95, 1.7);
    return base * (size > 0 ? math.sqrt(size).clamp(1.0, 1.6) : 1.0);
  }

  /// El tono de la brazada: 1 el viajero; más grave cuanto más grande.
  static double pitchFor(double size) =>
      size > 0 ? (1 / math.pow(size, 0.35)).clamp(0.6, 1.0).toDouble() : 1.0;

  /// Avanza [dt]; la brazada si toca, si no null. [swimming]: en el agua
  /// (no buceando); [speed] en u/s.
  SfxEvent? step(double dt,
      {required bool swimming,
      required double speed,
      double size = 0,
      double pan = 0.5}) {
    if (!swimming || speed < minSpeed) {
      _wait = firstAt;
      return null;
    }
    _wait -= dt;
    if (_wait > 0) return null;
    _wait = interval(speed, size) * (0.85 + 0.3 * _rng.nextDouble());
    // La fuerza depende de la rapidez, nunca del tamaño.
    return SfxEvent(SfxKind.swim,
        gain: 0.7 + 0.3 * (speed / 3).clamp(0.0, 1.0),
        pitch: pitchFor(size),
        pan: pan);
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
  // Un cuerpo grande suena más grave, no más fuerte (§10.11).
  final gain = (entering ? 0.55 + 0.5 * big : 0.4) *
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

/// El «plop» de un pez (§10.9.5): [size] 0,3 la sombra que sube, ~0,8
/// el pez que sale, 1 el que cae. Se oye a la mitad a 12 u (los saltos
/// que se ven van de 6 a 25 u) y nada a más de ~60 u; [pitch] lo varía cada vez. null si no suena.
SfxEvent? fishPlop({
  required double size,
  required double distance,
  double pan = 0.5,
  double pitch = 1,
}) {
  final s = size.clamp(0.1, 1.0);
  final gain = (0.35 + 0.65 * s) * hearAt(distance, half: 12);
  // Las sombras que suben (chicas) solo cerca: lejos eran un goteo
  // constante (41 plops en 33 s), poco chill.
  if (gain < 0.04 || (s < 0.5 && gain < 0.2)) return null;
  return SfxEvent(SfxKind.fishPlop,
      gain: gain, pan: pan, pitch: pitch, bright: s);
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
