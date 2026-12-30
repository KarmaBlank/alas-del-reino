// Traducido de test/features/cooking/cultivos_cocina_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Cooking;

public static partial class CultivosCocinaTestLib
{

    /// <summary>Cultivos que cocinan (`fauna_por_planeta.md` §4, fase F1).</summary>
    public static void MainOf()
    {
        var nuevos = DartList<string>.Unmodifiable(new string[]
        {
            "pan",
            "papa_asada",
            "calabaza_asada",
            "guiso_verduras",
            "estofado",
            "sopa_calabaza",
            "pastel_frutilla",
        });
        Comprobar.Test("los ocho están y solo usan lo que ya existe", () =>
        {
            foreach (var id in nuevos)
            {
                var d = Dishes.ById(id);
                Comprobar.Expect(d, Comprobar.IsNotNull, reason: id);
                Comprobar.Expect(Dishes.HasCrop(d), Comprobar.IsTrue, reason: id);
                foreach (var k in d.Ingredients.Keys)
                {
                    Comprobar.Expect(Items.IsKnown(k), Comprobar.IsTrue, reason: $"{id}: {k}");
                }
                foreach (var g in DishGrade.Values.Skip(1L))
                {
                    Comprobar.Expect(Items.IsKnown(d.IdFor(g)), Comprobar.IsTrue);
                }
            }
            // La harina: trigo en la mesa.
            var flour = Recipes.ById(Dishes.Harina);
            Comprobar.Expect(flour.Ingredients, new DartMap<string, long> { { "trigo_dorado", 2L } });
            Comprobar.Expect(flour.Station, StationOfRecipes.Workbench);
            Comprobar.Expect(Items.Of(Dishes.Harina).Name, "Harina");
        });
        Comprobar.Test("al palo: pan, papa y calabaza; la carne y el pez como antes", () =>
        {
            Comprobar.Expect(Dishes.ForSkewer("harina", isFish: false).Id, "pan");
            Comprobar.Expect(Dishes.ForSkewer("papa_piedra", isFish: false).Id, "papa_asada");
            Comprobar.Expect(Dishes.ForSkewer("calabaza_sendero", isFish: false).Id, "calabaza_asada");
            Comprobar.Expect(Dishes.ForSkewer("carne", isFish: false).Id, "brocheta");
            Comprobar.Expect(Dishes.ForSkewer("trucha", isFish: true).Id, "pescado_asado");
            Comprobar.Expect(Dishes.ForSkewer("baya", isFish: false), Comprobar.IsNull);
            foreach (var f in DartList<string>.Of(new string[] { "harina", "papa_piedra", "calabaza_sendero" }))
            {
                Comprobar.Expect(Dishes.RawColorOf(f), Comprobar.IsNotNull);
            }
        });
        Comprobar.Test("en la olla cada receta sale con lo suyo", () =>
        {
            DishDef cook(DartList<string> items)
            {
                var p = new StewPot();
                p.Added.AddAll(items);
                return p.Recipe;
            }
            Comprobar.Expect(cook(DartList<string>.Of(new string[] { "papa_piedra", "nabo_claro", "cebolla_cobre" })).Id, "guiso_verduras");
            Comprobar.Expect(cook(DartList<string>.Of(new string[] { "carne", "papa_piedra", "nabo_claro" })).Id, "estofado");
            Comprobar.Expect(cook(DartList<string>.Of(new string[] { "calabaza_sendero", "calabaza_sendero" })).Id, "sopa_calabaza");
            Comprobar.Expect(cook(DartList<string>.Of(new string[] { "harina", "huevo", "leche", "frutilla_rocio", "frutilla_rocio" })).Id, "pastel_frutilla");
            // Las de antes siguen igual.
            Comprobar.Expect(cook(DartList<string>.Of(new string[] { "carne", "carne", "baya", "baya", "baya" })).Id, "guiso_cazador");
            // Todo lo de las recetas de olla se puede echar.
            foreach (var k in DartList<string>.Of(new string[] { "nabo_claro", "cebolla_cobre", "leche", "harina" }))
            {
                Comprobar.Expect(Dishes.PotIngredient(k), Comprobar.IsTrue, reason: k);
            }
            Comprobar.Expect(Dishes.PotIngredient("piedra"), Comprobar.IsFalse);
        });
        Comprobar.Test("con cultivo llena más la saciedad", () =>
        {
            var pan = Dishes.ById("pan");
            var brocheta = Dishes.ById("brocheta");
            Comprobar.Expect(Dishes.HasCrop(brocheta), Comprobar.IsFalse);
            Comprobar.Expect(Dishes.Fill(pan, DishGrade.Normal), Comprobar.GreaterThan(Dishes.Fill(brocheta, DishGrade.Normal)));
            var a = new PlayerHunger();
            a.Value = 0.0;
            var b = new PlayerHunger();
            b.Value = 0.0;
            a.EatDish(Dishes.Fill(pan, DishGrade.Normal));
            b.EatDish(Dishes.Fill(brocheta, DishGrade.Normal));
            Comprobar.Expect(a.Value, Comprobar.GreaterThan(b.Value));
            // Los cultivos de la huerta, todos con su plato salvo los raros.
            foreach (var id in DartList<string>.Of(new string[] { "trigo_dorado", "nabo_claro", "papa_piedra" }))
            {
                Comprobar.Expect(Plants.Of(id), Comprobar.IsNotNull);
            }
        });
    }
}
