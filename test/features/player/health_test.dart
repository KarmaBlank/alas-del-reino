import 'package:alas_del_reino/features/player/domain/health.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  group('Daño por caída (loop_criaturas.md §14.1)', () {
    // En u caídas; × 8,5 m por u (`fall_meter_test.dart` tiene el resto).
    test('una caída normal no duele', () {
      expect(Health.fallDamage(0.3), 0); // un salto
      expect(Health.fallDamage(1.5), 0); // una loma
      expect(Health.fallDamage(20 / HealthTuning.metersPerUnit), 0);
    });

    test('crece en línea recta y llega a la vida entera', () {
      expect(Health.fallDamage(25 / HealthTuning.metersPerUnit),
          closeTo(50, 1e-9));
      expect(Health.fallDamage(30 / HealthTuning.metersPerUnit),
          closeTo(100, 1e-9));
      expect(Health.fallDamage(10), 100);
    });
  });

  group('Vida', () {
    test('baja con un golpe y avisa si llegó a 0', () {
      final h = Health();
      expect(h.hurt(40), isFalse);
      expect(h.value, 60);
      expect(h.hurt(80), isTrue);
      expect(h.value, 0);
      expect(h.isDead, isTrue);
    });

    test('se recupera sola tras 5 s sin daño, a 10 por segundo', () {
      final h = Health()..hurt(50);
      for (var i = 0; i < 4 * 60; i++) {
        h.step(1 / 60);
      }
      expect(h.value, 50); // todavía no
      for (var i = 0; i < 3 * 60; i++) {
        h.step(1 / 60);
      }
      // ~2 s recuperando.
      expect(h.value, closeTo(70, 0.5));
      for (var i = 0; i < 10 * 60; i++) {
        h.step(1 / 60);
      }
      expect(h.isFull, isTrue);
      expect(h.value, 100);
    });

    test('sin vida no se recupera sola; restore la llena', () {
      final h = Health()..hurt(100);
      for (var i = 0; i < 20 * 60; i++) {
        h.step(1 / 60);
      }
      expect(h.isDead, isTrue);
      h.restore();
      expect(h.value, 100);
      expect(h.isDead, isFalse);
    });
  });

  group('caída que mataría (2026-12-16)', () {
    test('sano, no mata: deja 1 de vida y no reaparece', () {
      final h = Health();
      expect(h.hurtFall(Health.fallDamage(200)), isFalse);
      expect(h.value, Health.fallFloor);
      expect(h.isDead, isFalse);
    });

    test('duele según la altura: una caída menor quita menos', () {
      final h = Health();
      expect(h.hurtFall(Health.fallDamage(25 / HealthTuning.metersPerUnit)),
          isFalse);
      expect(h.value, closeTo(50, 1e-9));
    });

    test('herido, una caída alta sí mata', () {
      final h = Health()..hurt(10);
      expect(h.hurtFall(Health.fallDamage(200)), isTrue);
      expect(h.isDead, isTrue);
    });

    test('dos caídas seguidas: la segunda mata', () {
      final h = Health();
      h.hurtFall(100);
      expect(h.hurtFall(100), isTrue);
    });
  });
}
