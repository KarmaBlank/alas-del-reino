import 'package:alas_del_reino/features/player/domain/health.dart';
import 'package:alas_del_reino/features/player/domain/hunger.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  group('hambre suave (progresion_y_automatizacion.md §3.1)', () {
    test('llena dura ~2 días caminando; corriendo, la mitad', () {
      final h = PlayerHunger();
      h.step(PlayerHunger.day, HungerPace.rest);
      expect(h.fraction, closeTo(0.5, 1e-6));
      h.step(PlayerHunger.day * 0.999, HungerPace.rest);
      expect(h.starving, isFalse);
      final r = PlayerHunger()..step(PlayerHunger.day, HungerPace.run);
      expect(r.starving, isTrue);
      final f = PlayerHunger()..step(PlayerHunger.day * 0.5, HungerPace.fight);
      expect(f.fraction, closeTo(1 - 0.625, 1e-6));
    });

    test('nunca baja de 0 ni pasa de lleno', () {
      final h = PlayerHunger()..step(PlayerHunger.day * 10, HungerPace.swim);
      expect(h.value, 0);
      h.eat(500);
      expect(h.value, PlayerHunger.max);
    });

    test('lo cocinado llena más que lo crudo', () {
      final raw = PlayerHunger()
        ..value = 0
        ..eatRaw();
      final dish = PlayerHunger()
        ..value = 0
        ..eatDish(1);
      expect(dish.value, greaterThan(raw.value * 3));
    });

    test('con hambre la vida no se regenera, pero tampoco baja', () {
      final hp = Health()..hurt(30);
      final before = hp.value;
      hp.noRegen = true;
      hp.step(60);
      expect(hp.value, before);
      hp.noRegen = false;
      hp.step(60);
      expect(hp.value, greaterThan(before));
    });

    test('se guarda y vuelve; sin dato, llena', () {
      final h = PlayerHunger()..value = 42.123;
      final back = PlayerHunger()..load(h.toJson());
      expect(back.value, closeTo(42.12, 1e-9));
      expect((PlayerHunger()..load(null)).value, PlayerHunger.max);
    });
  });
}
