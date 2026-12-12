import 'dart:typed_data';

import 'package:alas_del_reino/features/combat/domain/weapons.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/food_click.dart';
import 'package:alas_del_reino/features/creatures/domain/trust.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Distancia del viajero en [me] al borde de una criatura de un solo
/// hueso en [at] con radio [r] (como `CreatureController._gapTo`).
double _gap(Vector3 at, double r, Vector3 me) => TrustRules.bodyGap(
  Float64List.fromList([at.x, at.y, at.z]),
  Float64List.fromList([r]),
  me,
);

/// Bayas o pez en la mano + salvaje cerca → se le da la comida, nunca se
/// le pega (`criaturas.md` §17.10.4, queja del dueño 2026-12-12).
void main() {
  const pez = 'pez_trucha';

  group('Qué se le da', () {
    test('bayas y peces son comida; lo demás no', () {
      expect(FoodClick.of(Items.baya), Food.berries);
      expect(FoodClick.of(pez), Food.fish);
      expect(FoodClick.of(null), isNull);
      expect(FoodClick.of(Items.palo), isNull);
    });
  });

  group('El clic no es de la pelea con comida en la mano', () {
    for (final held in [Items.baya, pez]) {
      test('$held fuera de pelea: da de comer', () {
        expect(FoodClick.feeds(held, inFight: false), isTrue);
        // No es arma: aunque el combate mirara, no tiene tajo propio.
        expect(Weapons.of(held).isBow || Weapons.of(held).isCaster, isFalse);
      });
      test('$held en plena pelea: el clic sigue siendo de la pelea', () {
        expect(FoodClick.feeds(held, inFight: true), isFalse);
      });
    }
    test('mano vacía o con otra cosa: la pelea decide como siempre', () {
      expect(FoodClick.feeds(null, inFight: false), isFalse);
      expect(FoodClick.feeds(Items.palo, inFight: false), isFalse);
    });
  });

  group('A quién va la comida', () {
    test('a pie: la salvaje de al lado, aunque la compañera ande cerca', () {
      final me = Vector3(0, 0.1, 0);
      final wild = _gap(Vector3(1.2, 0.3, 0), 0.3, me);
      expect(
        FoodClick.target([wild, 6.5], companionDistance: 2.6),
        0,
        reason: 'la salvaje está más cerca que la compañera',
      );
      // La compañera más cerca que la salvaje se lleva la comida (§17.4).
      expect(FoodClick.target([2.8], companionDistance: 1.0), -1);
      // Nadie a tiro.
      expect(FoodClick.target([9.0]), isNull);
    });

    test('nadando junto a una acuática: se la da a ella', () {
      // El viajero flota con la cabeza fuera; la acuática nada debajo.
      final me = Vector3(4, -0.05, 4);
      final fish = _gap(Vector3(5.1, -0.6, 4.2), 0.35, me);
      expect(fish, lessThan(TrustRules.feedReach));
      expect(FoodClick.target([fish]), 0);
      expect(FoodClick.feeds(pez, inFight: false), isTrue);
    });

    test('montado en la compañera: va a la salvaje, no a la montura', () {
      // La montura está debajo (a 0,4 u del jinete); la salvaje a 1,8 u.
      expect(FoodClick.target([1.8], companionDistance: 0.4, riding: true), 0);
      // Sin salvaje a tiro, la montura sí la come.
      expect(FoodClick.target([], companionDistance: 0.4, riding: true), -1);
      expect(FoodClick.target([12], companionDistance: 0.4, riding: true), -1);
      // Montado en el ave (sin compañera afuera): la salvaje.
      expect(FoodClick.target([2.5], riding: true), 0);
    });
  });

  group('Y sube la confianza', () {
    test('bayas a una de tierra que las adora: más de medio corazón', () {
      final s = TrustState();
      final gain = TrustRules.feed(
        s,
        FoodClick.of(Items.baya)!,
        Food.berries,
        calmWindow: true,
      );
      expect(gain, greaterThan(0));
      expect(s.value, gain);
      expect(s.hearts, greaterThanOrEqualTo(1));
    });

    test('un pez a una acuática nadando: también sube', () {
      final s = TrustState();
      final gain = TrustRules.feed(s, FoodClick.of(pez)!, Food.fish);
      expect(gain, greaterThan(0));
    });
  });
}
