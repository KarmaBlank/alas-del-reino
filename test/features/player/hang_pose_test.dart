import 'dart:math' as math;

import 'package:alas_del_reino/features/player/domain/hang_pose.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  // Ejes de la cámara mirando 60° abajo: el arriba del mundo queda hacia
  // arriba y atrás; el frente de la cámara es +Z.
  final upLookingDown = Vector3(0, math.cos(1.05), -math.sin(1.05));
  final forward = Vector3(0, 0, 1);
  // El mango del puño en guardia (`HandView._headUp`).
  final grip = Vector3(-0.38, 0.8, 0.45);

  test('la boca queda arriba mire adonde mire (sin echar)', () {
    for (final up in [
      Vector3(0, 1, 0),
      upLookingDown,
      Vector3(0, math.cos(-0.8), -math.sin(-0.8)),
    ]) {
      final q = HangPose.level(up, grip, forward);
      expect(HangPose.lean(q, up), lessThan(1e-3));
    }
  });

  test('el asa sigue el mango del puño, nivelada', () {
    final up = Vector3(0, 1, 0);
    final q = HangPose.level(up, grip, forward);
    final handle = q.asRotationMatrix().transformed(Vector3(1, 0, 0));
    expect(handle.dot(up).abs(), lessThan(1e-6));
    final flat = (grip - up * grip.dot(up))..normalize();
    expect(handle.dot(flat), greaterThan(0.999));
  });

  test('al echar, la boca va hacia adelante y un poco abajo', () {
    final up = Vector3(0, 1, 0);
    final q = HangPose.level(up, grip, forward, tiltAngle: HangPose.pourAngle);
    final m = HangPose.mouth(q);
    expect(m.dot(forward), greaterThan(0.95));
    expect(m.dot(up), lessThan(0));
  });

  test('la inclinación sube, se queda y vuelve a cero', () {
    expect(HangPose.tilt(-1), 0);
    expect(HangPose.tilt(0), 0);
    expect(HangPose.tilt(0.4), closeTo(HangPose.pourAngle, 1e-9));
    expect(HangPose.tilt(HangPose.pourTime), 0);
    expect(HangPose.tilt(0.1), inExclusiveRange(0, HangPose.pourAngle));
  });

  test('solo cuelga el balde', () {
    expect(HangPose.hangs('balde'), isTrue);
    expect(HangPose.hangs('balde_agua'), isTrue);
    expect(HangPose.hangs('espada'), isFalse);
    expect(HangPose.hangs(null), isFalse);
  });
}
