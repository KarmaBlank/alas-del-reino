import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Un toque en el agua: anillos que nacen en [center] y se abren.
class WaterRipple {
  WaterRipple(this.center, this.born, this.strength, this.splash);

  final Vector3 center;

  /// Cuándo nació (reloj del mundo).
  final double born;

  /// 0..1: un dedo en el agua … un ave que cae en picada.
  final double strength;

  /// Si levanta gotas (entrar o salir del agua, rozarla volando rápido).
  final bool splash;
}

/// El agua que reacciona (`water.md` §11, `clima.md` §10.7): un puñado de
/// anillos de ondas analíticos, sin simular el fluido. Cualquiera llama a
/// [touch] donde toca el agua; el shader del mar dibuja los anillos (y sus
/// gotas) y [height] los suma a la superficie para que lo que flota se
/// meza. Una estela es una fila de toques: los anillos de un punto que
/// avanza más rápido que ellos arman solos la V.
///
/// Es local de cada PC (como los pasos o el polvo): no viaja por red; cada
/// uno toca el agua con lo que ve moverse (los demás jugadores incluidos).
class WaterRipples {
  /// Cuántos anillos vivos a la vez (el shader espera exactamente estos).
  static const capacity = 24;

  /// Cuánto vive un anillo (s).
  static const life = 2.6;

  /// Rapidez con la que se abre el anillo (u/s).
  static const speed = 1.1;

  /// Largo de onda de los anillos (u).
  static const wavelength = 0.3;

  /// Altura de la onda con fuerza 1 al nacer (u): se nota al flotar, sin
  /// despegarse del dibujo (el shader solo tuerce la normal).
  static const amplitude = 0.05;

  final List<WaterRipple> _ripples = [];

  /// El reloj del mundo ahora (lo avanza el mar con [advance]).
  double now = 0;

  /// Los anillos vivos.
  List<WaterRipple> get active => _ripples;

  /// Avanza el reloj a [t] y olvida los anillos que ya se apagaron.
  void advance(double t) {
    now = t;
    _ripples.removeWhere((r) => t - r.born > life || t < r.born - 1);
  }

  /// Toca el agua en [position] (un punto del mundo en la superficie) con
  /// fuerza [strength] (0..1). [splash] levanta gotas. Si ya se tocó casi
  /// en el mismo lugar hace un instante, no suma otro (se puede llamar en
  /// cada cuadro). Si no cabe, reemplaza al más apagado.
  void touch(Vector3 position, double strength, {bool splash = false}) {
    final s = strength.clamp(0.0, 1.0);
    if (s < 0.02) return;
    for (final r in _ripples) {
      if (now - r.born < 0.08 &&
          (r.center - position).length2 < 0.3 * 0.3 &&
          r.strength >= s) {
        return;
      }
    }
    final ripple = WaterRipple(position.clone(), now, s, splash);
    if (_ripples.length < capacity) {
      _ripples.add(ripple);
      return;
    }
    var weakest = 0;
    var low = double.infinity;
    for (var i = 0; i < _ripples.length; i++) {
      final e = energy(_ripples[i], now);
      if (e < low) {
        low = e;
        weakest = i;
      }
    }
    if (low <= s) _ripples[weakest] = ripple;
  }

  /// Lo que le queda a un anillo (0..1) a su edad.
  static double energy(WaterRipple r, double t) {
    final k = ((t - r.born) / life).clamp(0.0, 1.0);
    return r.strength * (1 - k) * (1 - k);
  }

  /// Cuánto suben las ondas el agua en [p] al tiempo [t] (u). Es la misma
  /// forma que dibuja `water.fmat`.
  double height(Vector3 p, double t) {
    var h = 0.0;
    for (final r in _ripples) {
      final age = t - r.born;
      if (age < 0 || age > life) continue;
      final d = (p - r.center).length;
      final x = d - speed * age;
      if (x.abs() > 0.6) continue;
      h += amplitude *
          energy(r, t) *
          math.exp(-x * x / (0.35 * 0.35)) *
          math.cos(x * 2 * math.pi / wavelength);
    }
    return h;
  }

  /// Lo que se pasa al shader: por anillo (x, y, z, edad) y su fuerza (+2
  /// si levanta gotas). Edad −1: vacío.
  void pack(double t, List<Vector4> rings, List<double> strengths) {
    for (var i = 0; i < capacity; i++) {
      if (i < _ripples.length) {
        final r = _ripples[i];
        rings[i].setValues(r.center.x, r.center.y, r.center.z, t - r.born);
        strengths[i] = r.strength + (r.splash ? 2 : 0);
      } else {
        rings[i].setValues(0, 0, 0, -1);
        strengths[i] = 0;
      }
    }
  }
}

/// Quién toca el agua al moverse (`water.md` §11.2): un ave que pasa
/// rozando, el viajero que nada, una montura que cruza un río. Decide
/// cuándo y con qué fuerza tocar [WaterRipples] para que salga una estela.
class WakeEmitter {
  /// Hasta este alto sobre el agua el vuelo levanta rocío (u).
  static const sprayHeight = 2.5;

  /// Cada cuánto se toca el agua al avanzar (u recorridas).
  static const spacing = 0.45;

  final Vector3 _last = Vector3.zero();
  bool _has = false;
  bool _wasIn = false;
  double _travel = 0;
  double _since = 0;

  /// El chapuzón del último [step] (para su sonido, `audio.md` §10.9.2):
  /// si entró o salió del agua y su rapidez hacia abajo (u/s); null si no
  /// hubo.
  ({bool entering, double down})? splash;

  /// Olvida el estado (lejos del agua, teletransporte).
  void reset() {
    _has = false;
    _wasIn = false;
    _travel = 0;
  }

  /// Avanza [dt] s con el cuerpo en [position], a [height] u sobre la
  /// superficie del agua (negativo: debajo) y [inWater] si nada o flota.
  /// [size] escala la fuerza (1 el viajero, ~2 un ave grande o una
  /// montura). [surface] lleva un punto a la superficie del agua.
  void step(
    double dt,
    Vector3 position,
    double height,
    bool inWater,
    WaterRipples ripples, {
    double size = 1,
    required Vector3 Function(Vector3 p) surface,
  }) {
    splash = null;
    if (!_has) {
      _last.setFrom(position);
      _has = true;
      _wasIn = inWater;
      return;
    }
    final moved = (position - _last).length;
    final speed = dt > 0 ? moved / dt : 0.0;
    // Hacia abajo (para el chapuzón): lo que se acercó al centro.
    final down = dt > 0 ? (_last.length - position.length) / dt : 0.0;
    _last.setFrom(position);
    if (moved > 20) {
      // Un salto (teletransporte): sin estela.
      reset();
      return;
    }
    _since += dt;
    final s = size.clamp(0.3, 3.0);
    // Entrar y salir: chapuzón con gotas.
    if (inWater != _wasIn) {
      final hit = inWater
          ? 0.35 + math.min(0.65, down.abs() / 6)
          : 0.3 + math.min(0.4, speed / 8);
      ripples.touch(surface(position), hit * s / 1.5, splash: true);
      splash = (entering: inWater, down: down);
      _travel = 0;
      _since = 0;
    }
    _wasIn = inWater;
    final low = !inWater && height >= 0 && height < sprayHeight;
    if (!inWater && !low) {
      _travel = 0;
      return;
    }
    _travel += moved;
    // Quieto en el agua: una onda suave de vez en cuando (se mece).
    if (inWater && speed < 0.2) {
      if (_since > 1.4) {
        ripples.touch(surface(position), 0.12 * s);
        _since = 0;
      }
      return;
    }
    // Más rápido, toques más separados (si no, los anillos no alcanzan).
    if (_travel < math.max(spacing, speed * 0.18)) return;
    _travel = 0;
    _since = 0;
    if (inWater) {
      // Nadar: la V de estela, más fuerte cuanto más rápido.
      ripples.touch(surface(position), (0.15 + math.min(0.45, speed / 6)) * s);
    } else {
      // Volando bajo: rocío bajo el cuerpo, más cerca y rápido = más.
      final near = 1 - height / sprayHeight;
      final f = near * math.min(1.0, speed / 14) * s;
      ripples.touch(surface(position), 0.08 + 0.7 * f, splash: f > 0.35);
    }
  }
}
