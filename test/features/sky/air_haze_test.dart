import 'dart:math' as math;

import 'package:alas_del_reino/features/sky/domain/air_haze.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  const fov = 60 * math.pi / 180;
  const deg = math.pi / 180;

  test('a ras de suelo mirando el horizonte no cambia', () {
    for (final e in [-30.0, -10.0, 0.0, 10.0, 15.0]) {
      expect(AirHaze.factor(2, e * deg, fov), 1.0, reason: 'elevación $e°');
      expect(AirHaze.factor(19, e * deg, fov), 1.0, reason: 'elevación $e°');
    }
  });

  test('mirando arriba desde el suelo se aclara', () {
    final f = AirHaze.factor(2, 45 * deg, fov);
    expect(f, closeTo(0.45, 0.03));
    expect(AirHaze.factor(2, 80 * deg, fov), lessThan(f));
  });

  test('en lo alto se aclara y mirando abajo vuelve, sin pasar de 1', () {
    final front = AirHaze.factor(400, 0, fov);
    expect(front, closeTo(0.16, 0.03));
    final down = AirHaze.factor(400, -60 * deg, fov);
    expect(down, greaterThan(front));
    expect(down, lessThanOrEqualTo(1.0));
    expect(AirHaze.factor(3000, 80 * deg, fov), AirHaze.floor);
  });
}
