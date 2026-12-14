import 'dart:math' as math;

import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/farm/domain/farm_animals.dart';
import 'package:alas_del_reino/features/farm/domain/farm_authority.dart';
import 'package:alas_del_reino/features/farm/domain/farm_items.dart';
import 'package:alas_del_reino/features/farm/domain/farm_state.dart';
import 'package:alas_del_reino/features/farm/domain/pens.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:alas_del_reino/features/wildlife/domain/game_animals.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Ganado completo (`fauna_por_planeta.md` §3, fase F1).
BuildState _build() {
  final b = BuildState();
  b.bases[1] = BuildBase(1, Vector3(0, 100, 0), Vector3(0, 1, 0), 'Prueba');
  b.apply({
    'k': 'construida',
    'i': 20,
    'b': 1,
    'o': Pieces.corral,
    'x': 0.8,
    'z': 0.8,
    'h': 0,
    'g': math.pi / 2,
    'e': 21,
  });
  b.apply({
    'k': 'construida',
    'i': 22,
    'b': 1,
    'o': Pieces.cofre,
    'x': -2.0,
    'z': -2.0,
    'h': 0,
    'g': 0,
    'e': 23,
  });
  return b;
}

void main() {
  late BuildState build;
  late FarmState state;
  late FarmAuthority host;
  setUp(() {
    build = _build();
    state = FarmState();
    host = FarmAuthority(state, () => build);
  });

  Map<String, Object?> decide(Map<String, Object?> r, double now) =>
      host.decide(r, now: now, who: 'yo')!;

  group('especies nuevas', () {
    test('el uro se captura y da leche viva', () {
      final uro = FarmAnimals.of('uro')!;
      expect(uro.def, same(Animals.aurochs));
      expect(uro.product, FarmItems.leche);
      expect(Items.isKnown(FarmItems.animal('uro')), isTrue);
      state.apply(decide({'k': 'soltar', 'pen': 20, 'sp': 'uro'}, 0));
      final a = state.penAnimals(20).values.single;
      expect(ProductRules.lootOf(a, uro.every + 1), {FarmItems.leche: 1});
    });

    test('el ciervo se cría pero no da nada vivo', () {
      final deer = FarmAnimals.of('ciervo')!;
      expect(deer.def, same(Animals.deer));
      state.apply(decide({'k': 'soltar', 'pen': 20, 'sp': 'ciervo'}, 0));
      final a = state.penAnimals(20).values.single;
      expect(ProductRules.lootOf(a, 100000), isEmpty);
      expect(
        host.decide({'k': 'recoger', 'pen': 20}, now: 100000, who: 'yo'),
        isNull,
      );
    });

    test('la gallina da plumas viva, además del huevo', () {
      state.apply(decide({'k': 'soltar', 'pen': 20, 'sp': 'gallina'}, 0));
      final a = state.penAnimals(20).values.single;
      expect(ProductRules.lootOf(a, 460), {'huevo': 1, 'pluma': 1});
      final fx = state.apply(
        decide({'k': 'recoger', 'pen': 20}, 460),
        me: 'yo',
      );
      expect(fx.gained, {'huevo': 1, 'pluma': 1});
    });

    test('cada rol come lo de la tabla (§3)', () {
      expect(FarmAnimals.of('uro')!.eats('trigo_dorado'), isTrue);
      expect(FarmAnimals.of('uro')!.eats('fibra'), isTrue);
      expect(FarmAnimals.sheep.eats('fibra'), isTrue);
      expect(FarmAnimals.pig.eats('nabo_claro'), isTrue);
      expect(FarmAnimals.pig.eats('papa_piedra'), isTrue);
      expect(FarmAnimals.of('ciervo')!.eats('baya'), isTrue);
      expect(FarmAnimals.of('ciervo')!.eats('trigo_dorado'), isFalse);
      expect(FarmAnimals.hen.eats('semilla_trigo_dorado'), isTrue);
    });

    test('los capturables viven en su hábitat (salen en el campo)', () {
      expect(
        FarmAnimals.livingIn(AnimalHabitat.meadow),
        contains(FarmAnimals.of('uro')),
      );
      for (final h in Animals.deer.habitats) {
        expect(FarmAnimals.livingIn(h), contains(FarmAnimals.of('ciervo')));
      }
    });
  });

  group('lazo', () {
    test(
      'se hace con cuerda y fibra, a mano, y no pisa el lazo de vínculo',
      () {
        final r = Recipes.byId(FarmItems.lazo)!;
        expect(r.ingredients, {'cuerda': 1, 'fibra': 2});
        expect(r.station, Station.hand);
        expect(Items.of(FarmItems.lazo).name, 'Lazo');
        expect(Items.of('lazo').name, isNot('Lazo'));
      },
    );

    test('atado entra al corral sin gastar comida, aunque no la coma', () {
      final c = decide({
        'k': 'encerrar',
        'pen': 20,
        'i': 77,
        'sp': 'ciervo',
        'f': FarmItems.lazo,
      }, 3);
      final fx = state.apply(c, me: 'yo');
      expect(fx.spent, isEmpty);
      expect(state.alive(77, 100), isFalse);
      expect(state.penAnimals(20).values.single.species.id, 'ciervo');
      // Sin lazo ni comida que coma, no entra.
      expect(
        host.decide(
          {
            'k': 'encerrar',
            'pen': 20,
            'i': 78,
            'sp': 'ciervo',
            'f': 'trigo_dorado',
          },
          now: 4,
          who: 'yo',
        ),
        isNull,
      );
    });

    test('se suelta solo lejos de más', () {
      expect(Lasso.reach, lessThan(Lasso.snapReach));
      expect(Lasso.snapReach, greaterThan(10));
    });
  });

  group('faenar', () {
    test('el adulto se va del corral y suelta su botín', () {
      state.apply(decide({'k': 'soltar', 'pen': 20, 'sp': 'oveja'}, 0));
      state.apply(decide({'k': 'soltar', 'pen': 20, 'sp': 'uro'}, 0));
      final uro = state
          .penAnimals(20)
          .values
          .firstWhere((a) => a.species.id == 'uro');
      final c = decide({'k': 'faenar', 'pen': 20, 'a': uro.id}, 10);
      expect(c['k'], 'faenado');
      final fx = state.apply(c, me: 'yo');
      expect(fx.gained, Animals.aurochs.loot);
      expect(state.penAnimals(20).length, 1);
      // Otro jugador no recibe el botín.
      expect(FarmState().apply(c, me: 'otro').gained, isEmpty);
      // Ya no está: no se faena dos veces.
      expect(
        host.decide(
          {'k': 'faenar', 'pen': 20, 'a': uro.id},
          now: 11,
          who: 'yo',
        ),
        isNull,
      );
    });

    test('la cría no se faena', () {
      final baby = PenAnimal(
        id: 50,
        species: FarmAnimals.pig,
        seed: 1,
        born: 0,
        since: 0,
      );
      state.apply(decide({'k': 'soltar', 'pen': 20, 'sp': 'cerdo'}, 0));
      state.pens[20]!.animals[baby.id] = baby;
      expect(
        host.decide({'k': 'faenar', 'pen': 20, 'a': 50}, now: 10, who: 'yo'),
        isNull,
      );
      expect(
        host.decide(
          {'k': 'faenar', 'pen': 20, 'a': 50},
          now: BreedRules.growSec + 1,
          who: 'yo',
        ),
        isNotNull,
      );
    });

    test('se mantiene F un rato', () {
      expect(PenRules.butcherSec, inInclusiveRange(0.8, 2.0));
    });
  });
}
