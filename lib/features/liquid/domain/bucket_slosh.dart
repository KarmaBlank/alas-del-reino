import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// El agua del balde lleno que chapotea un poco (`water.md` §12.4): la
/// superficie es un péndulo amortiguado que busca quedar nivelada con el
/// mundo y se ladea contra la aceleración de la mano (como el agua de
/// verdad: con aceleración horizontal a, la superficie se inclina
/// atan(a / g) hacia atrás). Dart puro, para cada balde que se ve.
class BucketSlosh {
  /// Frecuencia del vaivén (Hz) y amortiguación (0..1): poco, se calma en
  /// ~1 s («un ligero chapoteo»).
  static const hz = 1.7, damping = 0.16;

  /// Gravedad para el ladeo (u/s²) y lo más que se ladea (rad).
  static const gravity = 9.0, maxLean = 0.3;

  /// Lo más que la superficie se aparta del eje del balde (rad): con el
  /// balde inclinado el agua no atraviesa las paredes.
  static const maxFromAxis = 0.22;

  /// La inclinación de ahora (vector tangente, rad) y su velocidad.
  final Vector3 lean = Vector3.zero();
  final Vector3 _rate = Vector3.zero();
  Vector3? _p, _v;

  /// Avanza [dt] s con la boca en [at] (mundo) y el arriba [up].
  void step(double dt, Vector3 at, Vector3 up) {
    if (dt <= 0) return;
    final u = up.normalized();
    final p = _p, v0 = _v;
    var accel = Vector3.zero();
    if (p != null) {
      final v = (at - p) / dt;
      if (v0 != null) {
        // Suavizado: la mano tiembla de cuadro a cuadro.
        accel = (v - v0) / dt;
        v.setFrom(v0 + (v - v0) * 0.5);
      }
      _v = v;
    } else {
      _v = Vector3.zero();
    }
    _p = at.clone();
    accel -= u * accel.dot(u);
    if (accel.length > 20) accel = accel.normalized() * 20.0;
    final target = accel * (-1 / gravity);
    if (target.length > maxLean) target.scale(maxLean / target.length);
    final w = 2 * math.pi * hz;
    // Semi-implícito: estable con cualquier dt de cuadro.
    final h = math.min(dt, 0.05);
    _rate.add((target - lean) * (w * w * h) - _rate * (2 * damping * w * h));
    _rate.sub(u * _rate.dot(u));
    lean.add(_rate * h);
    lean.sub(u * lean.dot(u));
    if (lean.length > maxLean) lean.scale(maxLean / lean.length);
  }

  /// El arriba de la superficie del agua (mundo) para un balde con el eje
  /// [axis] (de la base a la boca) y el arriba del mundo [up].
  Vector3 surfaceNormal(Vector3 axis, Vector3 up) {
    final n = (up.normalized() + lean)..normalize();
    final a = axis.normalized();
    final off = math.acos(n.dot(a).clamp(-1.0, 1.0));
    if (off <= maxFromAxis) return n;
    // Más que eso, la superficie se queda pegada al eje: de a = 0 a n = 1.
    final k = maxFromAxis / off;
    return (a * (1 - k) + n * k)..normalize();
  }
}
