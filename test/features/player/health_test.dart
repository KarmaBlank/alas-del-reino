import 'package:alas_del_reino/features/player/domain/health.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  group('Daño por caída (loop_criaturas.md §14.1)', () {
    test('una caída normal no duele', () {
      expect(Health.fallDamage(3.2), 0); // un salto
      expect(Health.fallDamage(12), 0); // la caída libre abierta
      expect(Health.fallDamage(14), 0);
    });

    test('crece en línea recta y llega a la vida entera', () {
      expect(Health.fallDamage(22), closeTo(50, 1e-9));
      expect(Health.fallDamage(30), 100);
      expect(Health.fallDamage(45), 100);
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
}
