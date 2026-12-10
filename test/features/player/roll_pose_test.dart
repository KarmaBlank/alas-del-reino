import 'dart:math' as math;

import 'package:alas_del_reino/features/player/domain/roll_pose.dart';
import 'package:alas_del_reino/features/player/domain/traveler_body.dart';
import 'package:flutter_test/flutter_test.dart';

/// La voltereta hecha bolita (`flight.md` «Momentum a pie»).
void main() {
  test('empieza de pie y termina de pie, en vueltas enteras', () {
    for (final turns in [RollPose.tumbleTurns, RollPose.dodgeTurns]) {
      expect(RollPose.spin(0, turns), closeTo(0, 1e-12));
      expect(RollPose.spin(1, turns), closeTo(2 * math.pi * turns, 1e-9));
    }
  });

  test('gira continuo hacia adelante: despacio al empezar, rápido en medio',
      () {
    var last = -1.0;
    for (var i = 0; i <= 100; i++) {
      final a = RollPose.spin(i / 100, 2);
      expect(a, greaterThan(last));
      last = a;
    }
    double rate(double u) =>
        (RollPose.spin(u + 0.01, 2) - RollPose.spin(u, 2)) / 0.01;
    expect(rate(0.5), greaterThan(rate(0.0) * 3));
  });

  test('la bolita rueda casi sin patinar en la esquiva de ~2 u', () {
    final rolled = 2 * math.pi * RollPose.radius * RollPose.dodgeTurns;
    expect(rolled, inInclusiveRange(1.6, 2.6));
  });

  test('la coronilla no se hunde: cabe en la bolita', () {
    // Del centro de la bolita al cuello (0,098 del modelo) y de ahí a la
    // coronilla (0,054), ya con el mentón al pecho que la acerca.
    const toNeck = 0.098 - RollPose.centerUp, head = 0.054;
    final reach = math.sqrt(toNeck * toNeck +
            RollPose.centerFwd * RollPose.centerFwd) +
        head * math.cos(RollPose.chin * 0.5);
    expect(reach * TravelerBody.scale, lessThanOrEqualTo(RollPose.radius + 0.01));
  });
}
