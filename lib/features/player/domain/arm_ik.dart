import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Un brazo resuelto: el giro del hombro (en el espacio del tronco) y el
/// del codo (en el del hombro). Con ellos, la mano llega al blanco.
class ArmSolve {
  ArmSolve(this.shoulder, this.elbow, this.hand, this.forearm);

  final Quaternion shoulder, elbow;

  /// Dónde queda la mano (espacio del tronco) y el giro del antebrazo en
  /// el tronco (hombro × codo).
  final Vector3 hand;
  final Quaternion forearm;
}

/// IK de dos huesos para los brazos del viajero (`combate.md` §17.9),
/// Dart puro. Convención del modelo (`TravelerModel`): +Z adelante, +Y
/// arriba, +X a la izquierda; el brazo cuelga a lo largo de −Y y el codo
/// dobla el antebrazo hacia +Z al girar −θ en X.
abstract final class ArmIk {
  /// Largo del brazo y del antebrazo hasta la mano (unidades del modelo).
  static const upper = 0.044, lower = 0.044;

  /// Lleva la mano del hombro en [shoulder] a [target]. El codo sale
  /// hacia [pole] (abajo y afuera, para que no cruce el pecho). Si no
  /// llega, el brazo queda estirado hacia el blanco.
  static ArmSolve solve(Vector3 shoulder, Vector3 target, Vector3 pole) {
    final to = target - shoulder;
    var d = to.length;
    final t = d > 1e-6 ? to / d : Vector3(0, -1, 0);
    d = d.clamp(0.012, upper + lower - 1e-4);
    // El codo hacia el polo, perpendicular al blanco.
    var n = pole - t * pole.dot(t);
    if (n.length2 < 1e-10) {
      n = Vector3(0, -1, 0) - t * (-t.y);
      if (n.length2 < 1e-10) n = Vector3(0, 0, -1) - t * (-t.z);
    }
    n.normalize();
    final cosA =
        ((upper * upper + d * d - lower * lower) / (2 * upper * d)).clamp(-1.0, 1.0);
    final a = math.acos(cosA);
    final u = t * math.cos(a) + n * math.sin(a);
    final elbowAt = shoulder + u * upper;
    final hand = shoulder + t * d;
    final f = (hand - elbowAt)..normalize();
    final cosE = u.dot(f).clamp(-1.0, 1.0);
    final bend = math.acos(cosE);
    // Ejes del hombro en el tronco: −Y por el brazo, +Z hacia donde dobla.
    final y = -u;
    var z = f - u * f.dot(u);
    if (z.length2 < 1e-10) z = -n;
    z.normalize();
    final x = y.cross(z)..normalize();
    final sq = fromAxes(x, y, z);
    final eq = Quaternion.axisAngle(Vector3(1, 0, 0), -bend);
    return ArmSolve(sq, eq, hand, sq * eq);
  }

  /// El giro cuyos ejes locales X, Y, Z quedan en [x], [y], [z]
  /// (ortonormales).
  static Quaternion fromAxes(Vector3 x, Vector3 y, Vector3 z) =>
      Quaternion.fromRotation(Matrix3.columns(x, y, z));

  /// El giro de un objeto en la mano (en el espacio del antebrazo) para
  /// que su −Y vaya por [along] y su +X hacia [wide] (espacio del
  /// tronco). Así se apunta la hoja, el arco o el escudo.
  static Quaternion item(Quaternion forearm, Vector3 along, Vector3 wide) {
    final y = -along.normalized();
    var x = wide - y * wide.dot(y);
    if (x.length2 < 1e-10) {
      x = Vector3(1, 0, 0) - y * y.x;
      if (x.length2 < 1e-10) x = Vector3(0, 0, 1) - y * y.z;
    }
    x.normalize();
    final z = x.cross(y)..normalize();
    return forearm.conjugated() * fromAxes(x, y, z);
  }
}
