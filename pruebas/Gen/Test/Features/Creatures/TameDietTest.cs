// Traducido de test/features/creatures/tame_diet_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class TameDietTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("Domar con su comida (criaturas.md §17.12)", () =>
        {
            Comprobar.Test("13 raras, cada una pide un cultivo o un pez raro que existe", () =>
            {
                Comprobar.Expect(TameDiet.Cravings, Comprobar.HasLength(13L));
                foreach (var e in TameDiet.Cravings.Entries)
                {
                    var s = CreatureFamilyLib.SpeciesByNumber(D.L(e.Key));
                    Comprobar.Expect(s.Implemented, Comprobar.IsTrue, reason: s.Name);
                    var item = ((Craving)(object)e.Value).Item;
                    Comprobar.Expect(Items.IsKnown(item), Comprobar.IsTrue, reason: $"{item} existe");
                    var fish = FishCatalog.ByItem(item);
                    var crop = Plants.Of(item);
                    Comprobar.Expect((fish is not null) || (crop is not null), Comprobar.IsTrue, reason: item);
                    if (fish is not null)
                    {
                        Comprobar.Expect(fish.Rarity, Comprobar.IsNot(FishRarity.Common), reason: item);
                    }
                    Comprobar.Expect(TameDiet.FoodOf(item), Comprobar.IsNotNull, reason: item);
                }
            });
            Comprobar.Test("la rara pide la suya: la otra comida la huele y no suma", () =>
            {
                var carpaDragon = CreatureFamilyLib.SpeciesByNumber(124L);
                var carpa = TameDiet.CravingOf(carpaDragon).Item;
                Comprobar.Expect(TameDiet.Taste(carpaDragon, carpa), Taste.Loved);
                // Un pez común, aunque sea pez como su tipo favorito: no.
                Comprobar.Expect(TameDiet.Taste(carpaDragon, "pez_trucha"), Taste.Refused);
                Comprobar.Expect(TameDiet.Taste(carpaDragon, Items.Baya), Taste.Refused);
                // Con la confianza: la suya suma un corazón; la otra no se ofrece
                // (el controlador no llama a feed) y no gasta los 10 s.
                var t = new TrustState();
                double gain = TrustRules.Feed(t, Food.Fish, carpaDragon.Favorite, loved: TameDiet.Taste(carpaDragon, carpa) == Taste.Loved);
                Comprobar.Expect(gain, TrustRules.FavoriteGain);
            });
            Comprobar.Test("las comunes aceptan cualquier comida; la de su tipo, +20", () =>
            {
                var common = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Implemented && (!TameDiet.IsRare(s)) && (s.Favorite == Food.Berries));
                Comprobar.Expect(TameDiet.Taste(common, Items.Baya), Taste.Loved);
                Comprobar.Expect(TameDiet.Taste(common, "arandano_sombra"), Taste.Loved);
                Comprobar.Expect(TameDiet.Taste(common, "pez_trucha"), Taste.Liked);
                Comprobar.Expect(TameDiet.Taste(common, "trigo_dorado"), Taste.Liked);
                var t = new TrustState();
                Comprobar.Expect(TrustRules.Feed(t, Food.Fish, common.Favorite, loved: TameDiet.Taste(common, "pez_trucha") == Taste.Loved), TrustRules.OtherFoodGain);
            });
            Comprobar.Test("las semillas de sembrar no son comida (en la mano siembran)", () =>
            {
                foreach (var p in Plants.All)
                {
                    Comprobar.Expect(FoodClick.Of(p.Seed), Comprobar.IsNull, reason: p.Seed);
                }
                foreach (var id in TreeSeeds.Items)
                {
                    Comprobar.Expect(FoodClick.Of(id), Comprobar.IsNull, reason: id);
                }
                Comprobar.Expect(FoodClick.Of("trigo_dorado"), Food.Seeds);
                Comprobar.Expect(FoodClick.Of(Items.Baya), Food.Berries);
                Comprobar.Expect(FoodClick.Of("pez_atun"), Food.Fish);
            });
            Comprobar.Test("cada rara tiene pista, y la ficha la dice antes de conocerla", () =>
            {
                foreach (long n in TameDiet.Cravings.Keys)
                {
                    var s = CreatureFamilyLib.SpeciesByNumber(n);
                    var hint = TameDiet.Hint(s);
                    Comprobar.Expect(hint, Comprobar.StartsWith("Le gustan "), reason: s.Name);
                    // La pista no dice el nombre exacto: eso es al conocerla.
                    Comprobar.Expect(DartString.ToLowerCase(hint), Comprobar.IsNot(Comprobar.Contains(DartString.ToLowerCase(TameDiet.FavoriteLabel(s)))), reason: s.Name);
                }
                var codex = new Codex();
                var garuda = CreatureFamilyLib.SpeciesByNumber(4L);
                codex.MarkSeen(4L, at: DartList<double>.Unmodifiable(new double[] { 0.0, 0.0, 0.0 }), day: 1L);
                Comprobar.Expect(codex.LevelOf(4L), CodexLevel.Seen);
                Comprobar.Expect(TameDiet.Hint(garuda), "Le gustan los peces grandes de mar abierto");
                codex.MarkKnown(4L);
                Comprobar.Expect(TameDiet.FavoriteLabel(garuda), "Atún real");
            });
        });
    }
}
