// Traducido de test/features/farm/ganado_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Farm;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class GanadoTestLib
{

    /// <summary>Ganado completo (`fauna_por_planeta.md` §3, fase F1).</summary>
    public static BuildState _build()
    {
        var b = new BuildState();
        b.Bases[1L] = new BuildBase(1L, Vector3.Create(0.0, 100.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), "Prueba");
        b.Apply(new DartMap<string, object>
        {
            { "k", "construida" },
            { "i", 20L },
            { "b", 1L },
            { "o", Pieces.Corral },
            { "x", 0.8 },
            { "z", 0.8 },
            { "h", 0L },
            { "g", System.Math.PI / 2L },
            { "e", 21L },
        });
        b.Apply(new DartMap<string, object>
        {
            { "k", "construida" },
            { "i", 22L },
            { "b", 1L },
            { "o", Pieces.Cofre },
            { "x", -2.0 },
            { "z", -2.0 },
            { "h", 0L },
            { "g", 0L },
            { "e", 23L },
        });
        return b;
    }

    public static void MainOf()
    {
        BuildState build = default;
        FarmState state = default;
        FarmAuthority host = default;
        Comprobar.SetUp(() =>
        {
            build = GanadoTestLib._build();
            state = new FarmState();
            host = new FarmAuthority(state, () => build);
        });
        DartMap<string, object> decide(DartMap<string, object> r, double now)
        {
            return host.Decide(r, now: now, who: "yo");
        }
        Comprobar.Group("especies nuevas", () =>
        {
            Comprobar.Test("el uro se captura y da leche viva", () =>
            {
                var uro = FarmAnimals.Of("uro");
                Comprobar.Expect(uro.Def, Comprobar.Same(Animals.Aurochs));
                Comprobar.Expect(uro.Product, FarmItems.Leche);
                Comprobar.Expect(Items.IsKnown(FarmItems.Animal("uro")), Comprobar.IsTrue);
                state.Apply(decide(new DartMap<string, object> { { "k", "soltar" }, { "pen", 20L }, { "sp", "uro" } }, 0.0));
                var a = ((PenAnimal)(object)state.PenAnimals(20L).Values.Single);
                Comprobar.Expect(ProductRules.LootOf(a, uro.Every + 1L), new DartMap<string, long> { { FarmItems.Leche, 1L } });
            });
            Comprobar.Test("el ciervo se cría pero no da nada vivo", () =>
            {
                var deer = FarmAnimals.Of("ciervo");
                Comprobar.Expect(deer.Def, Comprobar.Same(Animals.Deer));
                state.Apply(decide(new DartMap<string, object> { { "k", "soltar" }, { "pen", 20L }, { "sp", "ciervo" } }, 0.0));
                var a = ((PenAnimal)(object)state.PenAnimals(20L).Values.Single);
                Comprobar.Expect(ProductRules.LootOf(a, 100000.0), Comprobar.IsEmpty);
                Comprobar.Expect(host.Decide(new DartMap<string, object> { { "k", "recoger" }, { "pen", 20L } }, now: 100000.0, who: "yo"), Comprobar.IsNull);
            });
            Comprobar.Test("la gallina da plumas viva, además del huevo", () =>
            {
                state.Apply(decide(new DartMap<string, object> { { "k", "soltar" }, { "pen", 20L }, { "sp", "gallina" } }, 0.0));
                var a = ((PenAnimal)(object)state.PenAnimals(20L).Values.Single);
                Comprobar.Expect(ProductRules.LootOf(a, 460.0), new DartMap<string, long> { { "huevo", 1L }, { "pluma", 1L } });
                var fx = state.Apply(decide(new DartMap<string, object> { { "k", "recoger" }, { "pen", 20L } }, 460.0), me: "yo");
                Comprobar.Expect(fx.Gained, new DartMap<string, long> { { "huevo", 1L }, { "pluma", 1L } });
            });
            Comprobar.Test("cada rol come lo de la tabla (§3)", () =>
            {
                Comprobar.Expect(FarmAnimals.Of("uro").Eats("trigo_dorado"), Comprobar.IsTrue);
                Comprobar.Expect(FarmAnimals.Of("uro").Eats("fibra"), Comprobar.IsTrue);
                Comprobar.Expect(FarmAnimals.Sheep.Eats("fibra"), Comprobar.IsTrue);
                Comprobar.Expect(FarmAnimals.Pig.Eats("nabo_claro"), Comprobar.IsTrue);
                Comprobar.Expect(FarmAnimals.Pig.Eats("papa_piedra"), Comprobar.IsTrue);
                Comprobar.Expect(FarmAnimals.Of("ciervo").Eats("baya"), Comprobar.IsTrue);
                Comprobar.Expect(FarmAnimals.Of("ciervo").Eats("trigo_dorado"), Comprobar.IsFalse);
                Comprobar.Expect(FarmAnimals.Hen.Eats("semilla_trigo_dorado"), Comprobar.IsTrue);
            });
            Comprobar.Test("los capturables viven en su hábitat (salen en el campo)", () =>
            {
                Comprobar.Expect(FarmAnimals.LivingIn(AnimalHabitat.Meadow), Comprobar.Contains(FarmAnimals.Of("uro")));
                foreach (var h in Animals.Deer.Habitats)
                {
                    Comprobar.Expect(FarmAnimals.LivingIn(h), Comprobar.Contains(FarmAnimals.Of("ciervo")));
                }
            });
        });
        Comprobar.Group("lazo", () =>
        {
            Comprobar.Test("se hace con cuerda y fibra, a mano, y no pisa el lazo de vínculo", () =>
            {
                var r = Recipes.ById(FarmItems.Lazo);
                Comprobar.Expect(r.Ingredients, new DartMap<string, long> { { "cuerda", 1L }, { "fibra", 2L } });
                Comprobar.Expect(r.Station, StationOfRecipes.Hand);
                Comprobar.Expect(Items.Of(FarmItems.Lazo).Name, "Lazo");
                Comprobar.Expect(Items.Of("lazo").Name, Comprobar.IsNot("Lazo"));
            });
            Comprobar.Test("atado entra al corral sin gastar comida, aunque no la coma", () =>
            {
                var c = decide(new DartMap<string, object>
                {
                    { "k", "encerrar" },
                    { "pen", 20L },
                    { "i", 77L },
                    { "sp", "ciervo" },
                    { "f", FarmItems.Lazo },
                }, 3.0);
                var fx = state.Apply(c, me: "yo");
                Comprobar.Expect(fx.Spent, Comprobar.IsEmpty);
                Comprobar.Expect(state.Alive(77L, 100.0), Comprobar.IsFalse);
                Comprobar.Expect(((PenAnimal)(object)state.PenAnimals(20L).Values.Single).Species.Id, "ciervo");
                // Sin lazo ni comida que coma, no entra.
                Comprobar.Expect(host.Decide(new DartMap<string, object>
                {
                    { "k", "encerrar" },
                    { "pen", 20L },
                    { "i", 78L },
                    { "sp", "ciervo" },
                    { "f", "trigo_dorado" },
                }, now: 4.0, who: "yo"), Comprobar.IsNull);
            });
            Comprobar.Test("se suelta solo lejos de más", () =>
            {
                Comprobar.Expect(Lasso.Reach, Comprobar.LessThan(Lasso.SnapReach));
                Comprobar.Expect(Lasso.SnapReach, Comprobar.GreaterThan(10L));
            });
        });
        Comprobar.Group("faenar", () =>
        {
            Comprobar.Test("el adulto se va del corral y suelta su botín", () =>
            {
                state.Apply(decide(new DartMap<string, object> { { "k", "soltar" }, { "pen", 20L }, { "sp", "oveja" } }, 0.0));
                state.Apply(decide(new DartMap<string, object> { { "k", "soltar" }, { "pen", 20L }, { "sp", "uro" } }, 0.0));
                var uro = state.PenAnimals(20L).Values.FirstWhere((PenAnimal a) => a.Species.Id == "uro");
                var c = decide(new DartMap<string, object> { { "k", "faenar" }, { "pen", 20L }, { "a", uro.Id } }, 10.0);
                Comprobar.Expect(c["k"], "faenado");
                var fx = state.Apply(c, me: "yo");
                Comprobar.Expect(fx.Gained, Animals.Aurochs.Loot);
                Comprobar.Expect(state.PenAnimals(20L).Length, 1L);
                // Otro jugador no recibe el botín.
                Comprobar.Expect(new FarmState().Apply(c, me: "otro").Gained, Comprobar.IsEmpty);
                // Ya no está: no se faena dos veces.
                Comprobar.Expect(host.Decide(new DartMap<string, object> { { "k", "faenar" }, { "pen", 20L }, { "a", uro.Id } }, now: 11.0, who: "yo"), Comprobar.IsNull);
            });
            Comprobar.Test("la cría no se faena", () =>
            {
                var baby = new PenAnimal(id: 50L, species: FarmAnimals.Pig, seed: 1L, born: 0.0, since: 0.0);
                state.Apply(decide(new DartMap<string, object> { { "k", "soltar" }, { "pen", 20L }, { "sp", "cerdo" } }, 0.0));
                state.Pens[20L].Animals[baby.Id] = baby;
                Comprobar.Expect(host.Decide(new DartMap<string, object> { { "k", "faenar" }, { "pen", 20L }, { "a", 50L } }, now: 10.0, who: "yo"), Comprobar.IsNull);
                Comprobar.Expect(host.Decide(new DartMap<string, object> { { "k", "faenar" }, { "pen", 20L }, { "a", 50L } }, now: BreedRules.GrowSec + 1L, who: "yo"), Comprobar.IsNotNull);
            });
            Comprobar.Test("se mantiene F un rato", () => { Comprobar.Expect(PenRules.ButcherSec, Comprobar.InInclusiveRange(0.8, 2.0)); });
        });
    }
}
