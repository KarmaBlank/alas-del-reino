import 'package:alas_del_reino/features/combat/domain/aerial_combo.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  const dt = 1 / 60;

  AerialCombo falling() =>
      AerialCombo()..step(dt, airborne: true, mounted: false);

  test('soltarse cuenta la caída y aterrizar la termina', () {
    final a = falling();
    expect(a.falling, isTrue);
    for (var i = 0; i < 30; i++) {
      a.step(dt, airborne: true, mounted: false);
    }
    expect(a.fallT, closeTo(31 * dt, 1e-9));
    expect(a.step(dt, airborne: false, mounted: false), isNull);
    expect(a.falling, isFalse);
  });

  test('tiempo bala: una vez por caída, con estamina y tiempo', () {
    final a = falling();
    expect(a.tryBulletTime(stamina: 10, timeLeft: 5), isFalse);
    expect(a.tryBulletTime(stamina: 50, timeLeft: 0.5), isFalse);
    expect(a.tryBulletTime(stamina: 50, timeLeft: 5), isTrue);
    expect(a.tryBulletTime(stamina: 50, timeLeft: 5), isFalse);
    // Otra caída: vuelve a haber.
    a.step(dt, airborne: false, mounted: false);
    a.step(dt, airborne: true, mounted: false);
    expect(a.tryBulletTime(stamina: 50, timeLeft: 5), isTrue);
    // En el suelo no hay.
    expect(AerialCombo().tryBulletTime(stamina: 100, timeLeft: 9), isFalse);
  });

  test('silbar: con tiempo, justo o tarde', () {
    expect(falling().whistled(4), Rescue.normal);
    expect(falling().whistled(1.4), Rescue.just);
    expect(falling().whistled(3, overEnemy: true), Rescue.just);
    expect(falling().whistled(0.8), Rescue.late);
    expect(AerialCombo().whistled(4), isNull);
    // El primer silbido decide.
    final a = falling()..whistled(4);
    expect(a.whistled(1.4), Rescue.normal);
  });

  test('el rescate justo da el +25 % al siguiente golpe, una vez', () {
    final a = falling()..whistled(1.4);
    expect(a.step(dt, airborne: false, mounted: true), Rescue.just);
    expect(a.takeBonus(), AerialCombo.bonus);
    expect(a.takeBonus(), 1);
    final b = falling()..whistled(4);
    expect(b.step(dt, airborne: false, mounted: true), Rescue.normal);
    expect(b.takeBonus(), 1);
  });

  test('golpe en caída: solo bajando rápido; la recompensa no pasa de 25 %',
      () {
    final a = falling();
    expect(a.plunging(1), isFalse);
    expect(a.plunging(6), isTrue);
    expect(AerialCombo().plunging(6), isFalse);
    a
      ..reward()
      ..reward();
    expect(a.takeBonus(), lessThanOrEqualTo(1.25));
  });

  test('embestir: nada despacio; más peso y rapidez, más daño', () {
    expect(AerialCombo.ramDamage(2, 7.9), 0);
    expect(AerialCombo.ramDamage(2, 10), greaterThan(0));
    expect(AerialCombo.ramDamage(3, 10),
        greaterThan(AerialCombo.ramDamage(2, 10)));
  });

  test('tiempo de caída: más alto, más tiempo; llega a la velocidad final',
      () {
    final low = AerialCombo.fallTime(5, 0), high = AerialCombo.fallTime(40, 0);
    expect(low, greaterThan(0.5));
    expect(high, greaterThan(low));
    // A la velocidad final (12 u/s), 60 u más tardan ~5 s.
    expect(AerialCombo.fallTime(60, 12), closeTo(5, 0.1));
    expect(AerialCombo.fallTime(0, 3), 0);
  });

  test('JSON de ida y vuelta (coop)', () {
    final a = falling()
      ..tryBulletTime(stamina: 50, timeLeft: 5)
      ..whistled(1.4)
      ..reward();
    final b = AerialCombo.fromJson(a.toJson());
    expect(b.falling, isTrue);
    expect(b.bulletUsed, isTrue);
    expect(b.whistle, Rescue.just);
    expect(b.bonusReady, isTrue);
    expect(AerialCombo.fromJson(const {}).falling, isFalse);
  });
}
