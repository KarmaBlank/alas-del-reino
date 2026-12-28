import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// La tela de luz del planeo (`santuarios_y_mazmorras.md` §3.1): un arco
/// de hilos cruzados sobre el viajero. Todo por fórmula: el arco es una
/// parábola, el aire la infla y una onda la recorre de adelante atrás.
/// Vive en el mundo, igual en 1.ª que en 3.ª persona.
class WindCloth {
  /// Medio ancho, largo de adelante atrás, alto del arco (u) y a qué
  /// altura va sobre el centro del cuerpo.
  static const half = 0.42, chord = 0.32, arch = 0.12, above = 0.32;

  /// Cuánto se adelanta el borde del frente (u): así asoma arriba de la
  /// vista en 1.ª persona.
  static const lead = 0.26;

  static const warps = 19, wefts = 8, _chordSteps = 5, _spanSteps = 16;

  /// Los hilos de adelante atrás y los de lado a lado.
  final List<List<Vector3>> warp = [
    for (var i = 0; i < warps; i++)
      [for (var j = 0; j <= _chordSteps; j++) Vector3.zero()],
  ];
  final List<List<Vector3>> weft = [
    for (var i = 0; i < wefts; i++)
      [for (var j = 0; j <= _spanSteps; j++) Vector3.zero()],
  ];

  /// Tramos de la urdimbre ya tejidos (los de atrás salen al final).
  int warpDrawn = _chordSteps;

  Vector3 _at = Vector3.zero(),
      _r = Vector3.zero(),
      _u = Vector3.zero(),
      _f = Vector3.zero();
  double _open = 0, _time = 0, _speed = 0, _lift = 0;

  static double _ease(double t) => t * t * (3 - 2 * t);

  void update({
    required Vector3 at,
    required Vector3 right,
    required Vector3 up,
    required Vector3 forward,
    required double open,
    required double time,
    required double speed,
    required double climb,
  }) {
    _at = at;
    _r = right;
    _u = up;
    _f = forward;
    _open = _ease(open.clamp(0.0, 1.0));
    _time = time;
    _speed = speed;
    _lift = (-climb * 0.012).clamp(-0.02, 0.05);
    warpDrawn = math.max(1, (_chordSteps * open).ceil());
    for (var i = 0; i < warps; i++) {
      final x = i / (warps - 1) * 2 - 1;
      for (var j = 0; j <= _chordSteps; j++) {
        point(x, j / _chordSteps, warp[i][j]);
      }
    }
    for (var i = 0; i < wefts; i++) {
      for (var j = 0; j <= _spanSteps; j++) {
        point(j / _spanSteps * 2 - 1, i / (wefts - 1), weft[i][j]);
      }
    }
  }

  /// El punto de la tela en [x] (−1 izquierda, 1 derecha) y [z] (0 el
  /// frente, 1 atrás).
  Vector3 point(double x, double z, [Vector3? out]) {
    final k = _open;
    final bow = 1 - x * x;
    // Las puntas del frente se curvan hacia atrás.
    final ahead = lead - 0.07 * x * x - chord * z * k * (1 - 0.25 * x * x);
    final flap =
        (0.004 + 0.0011 * _speed) * z * math.sin(_time * 7 - z * 4.5 + x * 2.2);
    final high =
        above +
        (arch + _lift) * bow * k -
        0.045 * z * z -
        0.03 * (1 - k) +
        flap;
    final wide = half * x * (0.25 + 0.75 * k);
    return (out ?? Vector3.zero())
      ..setFrom(_at)
      ..addScaled(_r, wide)
      ..addScaled(_u, high)
      ..addScaled(_f, ahead);
  }

  /// Dónde se amarran los hilos de la mano del lado [side] (1 derecha).
  List<Vector3> ties(double side) => [
    point(side, 0),
    point(side, 0.5),
    point(side, 1),
    point(side * 0.6, 0),
  ];
}
