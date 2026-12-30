// Traducido de test/features/creatures/gear_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;

public static partial class GearTestLib
{

    public static SpeciesDef Sp(long n)
    {
        return CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Number == n);
    }

    public static object RoundTrip(object j)
    {
        return D.JsonDecode(D.JsonEncode(j));
    }

    public static void MainOf()
    {
        // Toro de bronce (tierra), Caballo alado (planea), Manta del velo (agua),
        // y una que no se monta.
        var toro = GearBody.Of(GearTestLib.Sp(72L));
        var caballo = GearBody.Of(GearTestLib.Sp(68L));
        var manta = GearBody.Of(GearTestLib.Sp(25L));
        var pequena = GearBody.Of(CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => !s.Rideable));
        Comprobar.Group("A quién le va (§5)", () =>
        {
            Comprobar.Test("genéricas a cualquiera; la silla solo a las que se montan", () =>
            {
                foreach (var b in DartList<GearBody>.Of(new GearBody[] { GearBody.Bird, toro, caballo, manta }))
                {
                    Comprobar.Expect(GearItems.ById(GearItems.Silla).Fits(b), Comprobar.IsTrue);
                    Comprobar.Expect(GearItems.ById(GearItems.Alforjas).Fits(b), Comprobar.IsTrue);
                }
                Comprobar.Expect(GearItems.ById(GearItems.Silla).Fits(pequena), Comprobar.IsFalse);
                Comprobar.Expect(GearItems.ById(GearItems.Cascabel).Fits(pequena), Comprobar.IsTrue);
            });
            Comprobar.Test("el arnés de vuelo, a cualquier voladora; las aletas, al agua", () =>
            {
                var arnes = GearItems.ById(GearItems.ArnesVuelo);
                Comprobar.Expect(arnes.Fits(GearBody.Bird), Comprobar.IsTrue);
                Comprobar.Expect(arnes.Fits(caballo), Comprobar.IsTrue, reason: "planea con alas");
                Comprobar.Expect(arnes.Fits(toro), Comprobar.IsFalse);
                var aletas = GearItems.ById(GearItems.Aletas);
                Comprobar.Expect(aletas.Fits(manta), Comprobar.IsTrue);
                Comprobar.Expect(aletas.Fits(toro), Comprobar.IsFalse);
                Comprobar.Expect(aletas.Fits(GearBody.Bird), Comprobar.IsFalse);
            });
            Comprobar.Test("las raras, solo su especie; salen al estudiarla", () =>
            {
                var yugo = GearItems.ForSpecies(72L);
                Comprobar.Expect(yugo.Id, GearItems.YugoBronce);
                Comprobar.Expect(yugo.Fits(toro), Comprobar.IsTrue);
                Comprobar.Expect(yugo.Fits(caballo), Comprobar.IsFalse);
                Comprobar.Expect(GearItems.ForSpecies(68L).Fits(caballo), Comprobar.IsTrue);
                Comprobar.Expect(GearItems.ForSpecies(25L).Fits(manta), Comprobar.IsTrue);
                Comprobar.Expect(GearItems.ForSpecies(21L), Comprobar.IsNull);
            });
        });
        Comprobar.Group("Gear", () =>
        {
            Comprobar.Test("no se pone lo que no le va ni dos amuletos iguales", () =>
            {
                var g = new Gear();
                Comprobar.Expect(g.Equip(GearItems.Aletas, toro).Why, GearRefusal.DoesNotFit);
                Comprobar.Expect(g.Equip(GearItems.CintaRoja, toro).Ok, Comprobar.IsTrue);
                Comprobar.Expect(g.Equip(GearItems.CintaRoja, toro).Why, GearRefusal.Duplicate);
                Comprobar.Expect(g.Equip(GearItems.Cascabel, toro).Ok, Comprobar.IsTrue);
                Comprobar.Expect(g.Amulets, DartList<string>.Of(new string[] { GearItems.CintaRoja, GearItems.Cascabel }));
            });
            Comprobar.Test("el efecto es el producto de todo lo puesto", () =>
            {
                var g = new Gear();
                g.Equip(GearItems.ArnesVuelo, caballo);
                g.Equip(GearItems.AmuletoPlaneo, caballo);
                Comprobar.Expect(g.Effects.GlideSink, Comprobar.CloseTo(0.85 * 0.8, 1e-9));
                Comprobar.Expect(g.Effects.SprintCost, Comprobar.CloseTo(0.9, 1e-9));
                Comprobar.Expect(new Gear().Effects.GlideSink, 1L);
            });
            Comprobar.Test("ida y vuelta por JSON, con alforjas y dos amuletos", () =>
            {
                var g = new Gear();
                g.Equip(GearItems.Silla, toro);
                g.Equip(GearItems.Alforjas, toro);
                g.Equip(GearItems.PetoEscamas, toro);
                g.Equip(GearItems.SemillaViva, toro);
                g.Bags.Add("piedra", 5L);
                var back = Gear.FromJson(GearTestLib.RoundTrip(g.ToJson()));
                Comprobar.Expect(back.Saddle, GearItems.Silla);
                Comprobar.Expect(back.HasBags, Comprobar.IsTrue);
                Comprobar.Expect(back.Amulets, DartList<string>.Of(new string[] { GearItems.PetoEscamas, GearItems.SemillaViva }));
                Comprobar.Expect(back.Bags.Count("piedra"), 5L);
            });
        });
        Comprobar.Group("Partidas viejas", () =>
        {
            Comprobar.Test("el equipo del ave (MountGear): un amuleto y alforjas", () =>
            {
                var old = new DartMap<string, object>
                {
                    { "puesto", new DartMap<string, string>
                    {
                        { "saddle", GearItems.Silla },
                        { "bags", GearItems.Alforjas },
                        { "amulet", GearItems.AmuletoAliento },
                    } },
                    { "alforjas", (D.Also(new Gear(), o1_ => { o1_.Bags.Add("madera", 3L); })).Bags.ToJson() },
                };
                var g = Gear.FromJson(GearTestLib.RoundTrip(old));
                Comprobar.Expect(g.Saddle, GearItems.Silla);
                Comprobar.Expect(g.HasBags, Comprobar.IsTrue);
                Comprobar.Expect(g.Amulets, DartList<string>.Of(new string[] { GearItems.AmuletoAliento, null }));
                Comprobar.Expect(g.Bags.Count("madera"), 3L);
            });
            Comprobar.Test("el de compañera (CreatureLoadout): protección y amuleto", () =>
            {
                var g = Gear.FromJson(new DartMap<string, string>
                {
                    { "saddle", GearItems.SillaJuncos },
                    { "armor", GearItems.TesteraCorteza },
                    { "charm", GearItems.Cascabel },
                });
                Comprobar.Expect(g.Saddle, GearItems.SillaJuncos);
                Comprobar.Expect(g.Amulets, DartList<string>.Of(new string[] { GearItems.TesteraCorteza, GearItems.Cascabel }));
                Comprobar.Expect(g.HasBags, Comprobar.IsFalse);
            });
            Comprobar.Test("ids desconocidos se ignoran", () =>
            {
                var g = Gear.FromJson(new DartMap<string, DartMap<string, object>>
                {
                    { "puesto", new DartMap<string, object>
                    {
                        { "saddle", "nada" },
                        { "amuletos", DartList<string>.Of(new string[] { "x", GearItems.Cascabel }) },
                    } },
                });
                Comprobar.Expect(g.Saddle, Comprobar.IsNull);
                Comprobar.Expect(g.Amulets, DartList<string>.Of(new string[] { null, GearItems.Cascabel }));
            });
        });
        Comprobar.Test("cada pieza es un objeto; las no raras tienen receta", () =>
        {
            foreach (var p in GearItems.All)
            {
                Comprobar.Expect(Items.Of(p.Id).Name, p.Name);
                var recipe = BuildingItems.Recipes.Where((Recipe r) => r.Result == p.Id);
                if (p.Fit == GearFit.Species)
                {
                    Comprobar.Expect(recipe, Comprobar.IsEmpty, reason: $"{p.Id}: premio del Códice");
                }
                else
                {
                    Comprobar.Expect(recipe, Comprobar.HasLength(1L), reason: p.Id);
                    Comprobar.Expect(((Recipe)(object)recipe.First).Station, Comprobar.IsNot(StationOfRecipes.Hand));
                }
            }
        });
    }
}
