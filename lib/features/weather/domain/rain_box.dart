import 'dart:math' as math;

import 'package:vector_math/vector_math_64.dart' as v64;
import 'package:vector_math/vector_math.dart';

/// La caja de gotas que sigue a la cámara (`clima.md` §10.3). Las gotas
/// viven en una malla fija; aquí solo se lleva, en doble precisión, cuánto
/// se movió el aire, y se le dice al shader el corrimiento ya envuelto en
/// la caja. Así la gota queda quieta en el mundo (cae y la arrastra el
/// viento) aunque la cámara vuele a 40 u/s, sin perder precisión con
/// horas de juego.
class RainBox {
  RainBox({this.size = 7});

  /// Lado de la caja (u).
  final double size;

  /// Cuánto se movió el aire desde el inicio, envuelto en [size].
  final v64.Vector3 _motion = v64.Vector3.zero();

  /// Rapidez de caída de la lluvia y de la nieve (u/s). El viajero mide
  /// ~0,36 u: una gota real (~9 m/s) caería ~1,8 u/s; un poco más rápida
  /// se lee mejor como lluvia.
  static const rainFall = 3.2, snowFall = 0.35;

  /// Velocidad del aire con las gotas ahora (u/s, mundo).
  final Vector3 velocity = Vector3.zero();

  /// Avanza [dt] s: las gotas caen hacia el centro del planeta (abajo de
  /// [up]) a [fall] u/s y el viento [wind] las arrastra.
  void update(double dt, Vector3 up, Vector3 wind, double fall) {
    velocity
      ..setFrom(up)
      ..scale(-fall)
      ..add(wind);
    _motion
      ..x = _wrap(_motion.x + velocity.x * dt)
      ..y = _wrap(_motion.y + velocity.y * dt)
      ..z = _wrap(_motion.z + velocity.z * dt);
  }

  /// El corrimiento para el shader con la cámara en [camera]: la gota de
  /// la caja `base` (0..[size]) se dibuja en
  /// `camera + mod(base - shift, size) - size / 2`.
  Vector3 shift(Vector3 camera) => Vector3(
        _wrap(camera.x - _motion.x),
        _wrap(camera.y - _motion.y),
        _wrap(camera.z - _motion.z),
      );

  /// Dónde se dibuja la gota [base] con la cámara en [camera] (lo mismo
  /// que hace el shader; para las pruebas).
  Vector3 dropAt(Vector3 base, Vector3 camera) {
    final s = shift(camera);
    return Vector3(
      camera.x + _wrap(base.x - s.x) - size / 2,
      camera.y + _wrap(base.y - s.y) - size / 2,
      camera.z + _wrap(base.z - s.z) - size / 2,
    );
  }

  double _wrap(double x) => x - size * (x / size).floorToDouble();

  /// El largo del trazo para una rapidez relativa a la cámara [speed]:
  /// con la cámara quieta, una raya corta; volando, rayas largas.
  static double streak(double speed) =>
      math.min(0.5, math.max(0.1, 0.035 * speed));
}
