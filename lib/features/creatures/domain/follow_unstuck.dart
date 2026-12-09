import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Qué hace la compañera que te sigue si queda trabada contra algo
/// sólido (`criaturas.md` §7.2). Dart puro.
enum UnstuckAction {
  /// Sigue derecho hacia su puesto.
  none,

  /// Rodea: va de costado ([FollowUnstuck.steer]) un rato.
  detour,

  /// Salta hacia su puesto, sin chocar mientras está en el aire.
  hop,

  /// Aparece al lado del jugador con el fundido de luz.
  reappear,
}

/// Si quiere moverse y en [stuckTime] s no se acerca [progress] u a su
/// puesto, prueba en orden: rodear por un costado, saltar y, al final,
/// aparecer al lado del jugador. Al avanzar o llegar, vuelve a empezar.
class FollowUnstuck {
  /// Segundos sin avanzar para darla por trabada.
  static const stuckTime = 3.0;

  /// Cuánto tiene que acercarse (u) para que cuente como avance.
  static const progress = 0.25;

  /// Cuánto dura el rodeo (s) y cuánto se abre del camino (rad, 75°).
  static const detourTime = 1.5, detourAngle = 75 * math.pi / 180;

  /// Cuánto dura el salto (s): el saltito de siempre.
  static const hopTime = 0.9;

  /// Más cerca que esto (u) de su puesto, llegó.
  static const arrived = 1.0;

  double _stuck = 0, _best = double.infinity, _detour = 0, _hop = 0;
  int _tries = 0, _side = 1;

  /// Cuántas veces se trabó seguidas (0: ninguna).
  int get tries => _tries;

  /// Saltando: el cuerpo no choca.
  bool get hopping => _hop > 0;

  /// Rodeando: hacia qué lado (+1 izquierda, −1 derecha), o 0.
  int get detourSide => _detour > 0 ? _side : 0;

  void reset() {
    _stuck = 0;
    _best = double.infinity;
    _detour = 0;
    _hop = 0;
    _tries = 0;
  }

  /// Un paso de [dt] s. [distance]: lo que le falta a su puesto (en
  /// planta); [moving]: si quiere moverse. Devuelve lo que empieza ahora
  /// (o [UnstuckAction.none]).
  UnstuckAction step(double dt, double distance, {required bool moving}) {
    if (_detour > 0) _detour = math.max(0, _detour - dt);
    if (_hop > 0) _hop = math.max(0, _hop - dt);
    if (distance < arrived) {
      reset();
      return UnstuckAction.none;
    }
    if (distance < _best - progress) {
      _best = distance;
      _stuck = 0;
      // Avanzó de verdad (no solo el rodeo): todo vuelve a empezar.
      if (_detour <= 0 && _hop <= 0) _tries = 0;
      return UnstuckAction.none;
    }
    if (!moving || _hop > 0) return UnstuckAction.none;
    _stuck += dt;
    if (_stuck < stuckTime) return UnstuckAction.none;
    _stuck = 0;
    _best = distance;
    _tries++;
    switch (_tries) {
      case 1:
        _side = -_side;
        _detour = detourTime;
        return UnstuckAction.detour;
      case 2:
        _hop = hopTime;
        return UnstuckAction.hop;
      default:
        reset();
        return UnstuckAction.reappear;
    }
  }

  /// La dirección (tangente, unitaria) en que tiene que ir: hacia [to]
  /// o, rodeando, abierta [detourAngle] hacia el costado.
  Vector3 steer(Vector3 to, Vector3 up) {
    final t = to - up * to.dot(up);
    if (t.length2 < 1e-12) return Vector3.zero();
    t.normalize();
    if (_detour <= 0) return t;
    final side = up.cross(t)..scale(_side.toDouble());
    return (t * math.cos(detourAngle) + side * math.sin(detourAngle))
      ..normalize();
  }
}
