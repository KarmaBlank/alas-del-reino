import 'package:alas_del_reino/features/building/domain/plants.dart';
import 'package:alas_del_reino/features/creatures/domain/codex.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/food_click.dart';
import 'package:alas_del_reino/features/creatures/domain/tame_diet.dart';
import 'package:alas_del_reino/features/creatures/domain/trust.dart';
import 'package:alas_del_reino/features/fishing/domain/fish_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/resources/domain/planted_trees.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  group('Domar con su comida (criaturas.md §17.12)', () {
    test('13 raras, cada una pide un cultivo o un pez raro que existe', () {
      expect(TameDiet.cravings, hasLength(13));
      for (final e in TameDiet.cravings.entries) {
        final s = speciesByNumber(e.key)!;
        expect(s.implemented, isTrue, reason: s.name);
        final item = e.value.item;
        expect(Items.isKnown(item), isTrue, reason: '$item existe');
        final fish = FishCatalog.byItem(item);
        final crop = Plants.of(item);
        expect(fish != null || crop != null, isTrue, reason: item);
        if (fish != null) {
          expect(fish.rarity, isNot(FishRarity.common), reason: item);
        }
        expect(TameDiet.foodOf(item), isNotNull, reason: item);
      }
    });

    test('la rara pide la suya: la otra comida la huele y no suma', () {
      final carpaDragon = speciesByNumber(124)!;
      final carpa = TameDiet.cravingOf(carpaDragon)!.item;
      expect(TameDiet.taste(carpaDragon, carpa), Taste.loved);
      // Un pez común, aunque sea pez como su tipo favorito: no.
      expect(TameDiet.taste(carpaDragon, 'pez_trucha'), Taste.refused);
      expect(TameDiet.taste(carpaDragon, Items.baya), Taste.refused);

      // Con la confianza: la suya suma un corazón; la otra no se ofrece
      // (el controlador no llama a feed) y no gasta los 10 s.
      final t = TrustState();
      final gain = TrustRules.feed(
        t,
        Food.fish,
        carpaDragon.favorite,
        loved: TameDiet.taste(carpaDragon, carpa) == Taste.loved,
      );
      expect(gain, TrustRules.favoriteGain);
    });

    test('las comunes aceptan cualquier comida; la de su tipo, +20', () {
      final common = codexSpecies.firstWhere(
        (s) =>
            s.implemented && !TameDiet.isRare(s) && s.favorite == Food.berries,
      );
      expect(TameDiet.taste(common, Items.baya), Taste.loved);
      expect(TameDiet.taste(common, 'arandano_sombra'), Taste.loved);
      expect(TameDiet.taste(common, 'pez_trucha'), Taste.liked);
      expect(TameDiet.taste(common, 'trigo_dorado'), Taste.liked);
      final t = TrustState();
      expect(
        TrustRules.feed(
          t,
          Food.fish,
          common.favorite,
          loved: TameDiet.taste(common, 'pez_trucha') == Taste.loved,
        ),
        TrustRules.otherFoodGain,
      );
    });

    test('las semillas de sembrar no son comida (en la mano siembran)', () {
      for (final p in Plants.all) {
        expect(FoodClick.of(p.seed), isNull, reason: p.seed);
      }
      for (final id in TreeSeeds.items) {
        expect(FoodClick.of(id), isNull, reason: id);
      }
      expect(FoodClick.of('trigo_dorado'), Food.seeds);
      expect(FoodClick.of(Items.baya), Food.berries);
      expect(FoodClick.of('pez_atun'), Food.fish);
    });

    test('cada rara tiene pista, y la ficha la dice antes de conocerla', () {
      for (final n in TameDiet.cravings.keys) {
        final s = speciesByNumber(n)!;
        final hint = TameDiet.hint(s);
        expect(hint, startsWith('Le gustan '), reason: s.name);
        // La pista no dice el nombre exacto: eso es al conocerla.
        expect(
          hint.toLowerCase(),
          isNot(contains(TameDiet.favoriteLabel(s).toLowerCase())),
          reason: s.name,
        );
      }
      final codex = Codex();
      final garuda = speciesByNumber(4)!;
      codex.markSeen(4, at: const [0, 0, 0], day: 1);
      expect(codex.levelOf(4), CodexLevel.seen);
      expect(
        TameDiet.hint(garuda),
        'Le gustan los peces grandes de mar abierto',
      );
      codex.markKnown(4);
      expect(TameDiet.favoriteLabel(garuda), 'Atún real');
    });
  });
}
