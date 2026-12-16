import 'package:alas_del_reino/features/player/domain/health.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  group('Daño por caída (loop_criaturas.md §14.1)', () {
    // 1 % de la vida por metro; los primeros 3,5 m, nada.
    double at(double m) => Health.fallDamage(m / HealthTuning.metersPerUnit);

    test('saltar y bajar una loma no duele', () {
      expect(Health.fallDamage(0.3), 0); // un salto
      expect(at(3), 0);
      expect(at(3.5), 0);
    });

    test('pasada la franja libre, un metro es 1 % de la vida', () {
      expect(at(4), closeTo(4, 1e-9));
      expect(at(25), closeTo(25, 1e-9));
      expect(at(60), closeTo(60, 1e-9));
      expect(at(100), closeTo(100, 1e-9));
      expect(at(250), 100);
    });

    test('con otra vida máxima, el mismo porcentaje', () {
      const t = HealthTuning(max: 200);
      expect(Health.fallDamage(40 / HealthTuning.metersPerUnit, t),
          closeTo(80, 1e-9));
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
    double at(double m) => Health.fallDamage(m / HealthTuning.metersPerUnit);

    test('sano, menos de 100 m no mata', () {
      final h = Health();
      expect(h.hurt(at(99)), isFalse);
      expect(h.value, closeTo(1, 1e-9));
    });

    test('sano, 100 m o más mata', () {
      expect(Health().hurt(at(100)), isTrue);
      expect(Health().hurt(at(140)), isTrue);
    });

    test('herido, una caída menor sí mata', () {
      final h = Health()..hurt(50);
      expect(h.hurt(at(60)), isTrue);
    });

    test('dos caídas seguidas suman', () {
      final h = Health();
      expect(h.hurt(at(40)), isFalse);
      expect(h.hurt(at(70)), isTrue);
    });
  });
}
