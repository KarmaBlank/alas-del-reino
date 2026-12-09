import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../liquid/domain/liquid_items.dart';

/// Lo que cuelga del puño por el asa (el balde, `combate.md` §18.28):
/// siempre con la boca arriba y nivelado con el mundo, mire uno adonde
/// mire; al echar el agua se inclina hacia adelante. Dart puro.
abstract final class HangPose {
  /// Lo que cuelga del asa.
  static const ids = {LiquidItems.balde, LiquidItems.baldeAgua};

  static bool hangs(String? id) => ids.contains(id);

  /// Cuánto dura la inclinación al echar el agua (s).
  static const pourTime = 0.9;

  /// La inclinación más grande (rad): la boca pasa un poco del frente,
  /// hacia abajo, y el agua sale.
  static const pourAngle = 1.75;

  /// La inclinación a [t] s de empezar a echar (t < 0: nada): sube en
  /// 0,25 s, se queda y vuelve en los últimos 0,3 s.
  static double tilt(double t) {
    if (t < 0 || t >= pourTime) return 0;
    const up = 0.25, down = 0.3;
    final k = t < up
        ? t / up
        : t > pourTime - down
            ? (pourTime - t) / down
            : 1.0;
    final s = k.clamp(0.0, 1.0);
    return pourAngle * s * s * (3 - 2 * s);
  }

  /// El giro de lo que cuelga (en los mismos ejes que [up], [grip] y
  /// [forward]): su +Y (de la boca al asa) hacia [up], su +X (el asa) lo
  /// más parecido a [grip] sin dejar de estar nivelado, y la boca
  /// inclinada [tiltAngle] hacia [forward].
  static Quaternion level(
    Vector3 up,
    Vector3 grip,
    Vector3 forward, {
    double tiltAngle = 0,
  }) {
    final y = up.normalized();
    var x = grip - y * grip.dot(y);
    if (x.length2 < 1e-8) x = forward.cross(y);
    if (x.length2 < 1e-8) x = Vector3(1, 0, 0) - y * y.x;
    x.normalize();
    final z = x.cross(y)..normalize();
    final base =
        Quaternion.fromRotation(Matrix3.columns(x, y, z))..normalize();
    if (tiltAngle == 0) return base;
    // Hacia adelante, sobre el suelo: de arriba al frente.
    var f = forward - y * forward.dot(y);
    if (f.length2 < 1e-8) f = z.clone();
    f.normalize();
    final axis = y.cross(f)..normalize();
    return (Quaternion.axisAngle(axis, tiltAngle) * base)..normalize();
  }

  /// Hacia dónde mira la boca (el +Y de la malla) con el giro [q].
  static Vector3 mouth(Quaternion q) =>
      q.asRotationMatrix().transformed(Vector3(0, 1, 0));

  /// El ángulo (rad) entre la boca y [up]: 0 nivelado.
  static double lean(Quaternion q, Vector3 up) =>
      math.acos(mouth(q).dot(up.normalized()).clamp(-1.0, 1.0));
}
