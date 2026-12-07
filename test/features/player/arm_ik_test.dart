import 'package:alas_del_reino/features/player/domain/arm_ik.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// La mano según los giros, como la arma el modelo: hombro → codo a
/// (0, −upper, 0) → mano a (0, −lower, 0).
Vector3 handOf(Vector3 shoulder, Quaternion s, Quaternion e) {
  final elbow = Vector3(0, -ArmIk.upper, 0)..applyQuaternion(s);
  final fore = Vector3(0, -ArmIk.lower, 0)..applyQuaternion(s * e);
  return shoulder + elbow + fore;
}

void main() {
  final shoulder = Vector3(-0.04, 0.072, 0);

  test('la mano llega al blanco que alcanza (§17.9)', () {
    for (final t in [
      Vector3(-0.03, 0.06, 0.06),
      Vector3(0.0, 0.1, 0.05),
      Vector3(-0.07, 0.02, 0.03),
      Vector3(-0.02, 0.01, 0.05),
    ]) {
      final s = ArmIk.solve(shoulder, t, Vector3(-1, -1, -0.5));
      final h = handOf(shoulder, s.shoulder, s.elbow);
      expect(h.distanceTo(t), lessThan(1e-4), reason: '$t');
      expect(s.hand.distanceTo(t), lessThan(1e-4));
    }
  });

  test('lejos: estirado hacia el blanco', () {
    final t = shoulder + Vector3(0, 0, 1);
    final s = ArmIk.solve(shoulder, t, Vector3(-1, -1, -0.5));
    final h = handOf(shoulder, s.shoulder, s.elbow);
    expect(h.z, greaterThan(0.085));
    expect((h - shoulder).normalized().dot(Vector3(0, 0, 1)), greaterThan(0.999));
  });

  test('el codo sale hacia el polo', () {
    final t = Vector3(-0.03, 0.07, 0.05);
    final s = ArmIk.solve(shoulder, t, Vector3(-1, -1, -0.5));
    final elbow = shoulder + (Vector3(0, -ArmIk.upper, 0)..applyQuaternion(s.shoulder));
    final mid = (shoulder + t) * 0.5;
    expect((elbow - mid).dot(Vector3(-1, -1, -0.5)), greaterThan(0));
  });

  test('el objeto apunta por donde se pide', () {
    final s = ArmIk.solve(shoulder, Vector3(-0.03, 0.06, 0.06), Vector3(-1, -1, -0.5));
    final along = Vector3(0.3, 0.8, 0.5)..normalize();
    final wide = Vector3(1, 0, 0);
    final q = ArmIk.item(s.forearm, along, wide);
    final down = Vector3(0, -1, 0)..applyQuaternion(s.forearm * q);
    expect(down.dot(along), closeTo(1, 1e-6));
    final x = Vector3(1, 0, 0)..applyQuaternion(s.forearm * q);
    expect(x.dot(along).abs(), lessThan(1e-6));
    expect(x.x, greaterThan(0));
  });
}
