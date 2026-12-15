import 'package:alas_del_reino/features/combat/domain/arm_dummy.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  const dt = 1 / 60;
  const strike = ArmDummy.swingTime / 2;

  test('pega cada 3 s exactos mientras estás cerca (a mitad del barrido)',
      () {
    final a = ArmDummy();
    final hits = <double>[];
    for (var i = 1; i <= 60 * 10; i++) {
      if (a.step(dt, awake: true)) hits.add(i * dt);
    }
    expect(hits.length, 3);
    for (var k = 0; k < hits.length; k++) {
      expect(hits[k], closeTo(3.0 * (k + 1) + strike, dt));
    }
  });

  test('avisa 0,6 s antes: se alza rápido y se queda arriba; después barre',
      () {
    final a = ArmDummy();
    var warnedAt = -1.0, upAt = -1.0;
    for (var i = 1; i <= 179; i++) {
      a.step(dt, awake: true);
      if (warnedAt < 0 && a.warning > 0) warnedAt = i * dt;
      if (upAt < 0 && a.raise >= 1) upAt = i * dt;
    }
    expect(warnedAt, closeTo(3.0 - ArmDummy.windup, 2 * dt));
    expect(upAt - warnedAt, lessThan(0.2));
    expect(a.raise, 1);
    a.step(2 * dt, awake: true);
    expect(a.swing, greaterThan(0));
    expect(a.raise, 0);
    // Sin aviso, el brazo cuelga quieto.
    for (var i = 0; i < 60; i++) {
      a.step(dt, awake: true);
    }
    expect(a.raise, 0);
    expect(a.swing, 0);
  });

  test('una esquiva en el aviso cuenta; una a deshora, no', () {
    final a = ArmDummy();
    // A deshora (quieto, lejos del golpe): no cuenta.
    a.step(1.0, awake: true);
    a.noteDodge();
    expect(a.dodgeSeen, isFalse);
    // Durante el aviso: cuenta para este golpe.
    a.step(1.7, awake: true);
    expect(a.warning, greaterThan(0));
    a.noteDodge();
    expect(a.dodgeSeen, isTrue);
  });

  test('un golpe que ya avisó sigue aunque te alejes (la esquiva cuenta)',
      () {
    final a = ArmDummy();
    a.step(2.7, awake: true);
    expect(a.warning, greaterThan(0));
    a.noteDodge();
    var struck = false;
    for (var i = 0; i < 40; i++) {
      // Esquivó hacia atrás: ya no está cerca.
      if (a.step(dt, awake: false)) struck = true;
    }
    expect(struck, isTrue);
    expect(a.dodgeSeen, isTrue);
    // Después del barrido, lejos, se queda quieto.
    for (var i = 0; i < 30; i++) {
      a.step(dt, awake: false);
    }
    expect(a.t, 0);
  });

  test('si te alejas se queda quieto y empieza de nuevo', () {
    final a = ArmDummy();
    // Antes del aviso.
    for (var i = 0; i < 100; i++) {
      a.step(dt, awake: true);
    }
    expect(a.step(dt, awake: false), isFalse);
    expect(a.raise, 0);
    var first = -1.0;
    for (var i = 1; i <= 240; i++) {
      if (a.step(dt, awake: true) && first < 0) first = i * dt;
    }
    expect(first, closeTo(3.0 + strike, dt));
  });
}
