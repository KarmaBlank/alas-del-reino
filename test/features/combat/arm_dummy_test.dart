import 'package:alas_del_reino/features/combat/domain/arm_dummy.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  const dt = 1 / 60;

  test('pega cada 3 s exactos mientras estás cerca', () {
    final a = ArmDummy();
    final hits = <double>[];
    for (var i = 1; i <= 60 * 10; i++) {
      if (a.step(dt, awake: true)) hits.add(i * dt);
    }
    expect(hits.length, 3);
    for (var k = 0; k < hits.length; k++) {
      expect(hits[k], closeTo(3.0 * (k + 1), dt));
    }
  });

  test('se alza el último segundo y barre después', () {
    final a = ArmDummy();
    var raisedAt = -1.0;
    for (var i = 1; i <= 180; i++) {
      a.step(dt, awake: true);
      if (raisedAt < 0 && a.raise > 0) raisedAt = i * dt;
    }
    expect(raisedAt, closeTo(2.0, 2 * dt));
    a.step(dt, awake: true);
    expect(a.swing, greaterThan(0));
    expect(a.raise, lessThan(0.1));
  });

  test('si te alejas se queda quieto y empieza de nuevo', () {
    final a = ArmDummy();
    for (var i = 0; i < 150; i++) {
      a.step(dt, awake: true);
    }
    expect(a.step(dt, awake: false), isFalse);
    expect(a.raise, 0);
    var first = -1.0;
    for (var i = 1; i <= 240; i++) {
      if (a.step(dt, awake: true) && first < 0) first = i * dt;
    }
    expect(first, closeTo(3.0, dt));
  });
}
