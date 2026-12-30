// Traducido de test/features/stations/progression_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Stations;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class ProgressionTestLib
{

    /// <summary>
    /// El camino de los metales sin comprar nada (`estaciones.md` §1): lo que
    /// abre el hierro (el pico de cobre) no puede pedir hierro en ningún paso.
    /// </summary>
    public static void MainOf()
    {
        var iron = DartSet<string>.Of(new string[] { MetalItems.MenaHierro, MetalItems.LingoteHierro });
        Comprobar.Test("al pico de cobre se llega sin hierro", () =>
        {
            var pick = Recipes.ById(MetalItems.PicoCobre);
            Comprobar.Expect(pick.Station, StationOfRecipes.Anvil);
            Comprobar.Expect(pick.Ingredients.Keys.ToSet().Intersection(iron), Comprobar.IsEmpty);
            var bar = Recipes.ById(MetalItems.LingoteCobre);
            Comprobar.Expect(bar.Ingredients.Keys.ToSet().Intersection(iron), Comprobar.IsEmpty);
            foreach (var id in DartList<string>.Of(new string[] { Pieces.Yunque, "horno", "mesa" }))
            {
                var cost = Pieces.Of(id).Cost;
                Comprobar.Expect(cost.Keys.ToSet().Intersection(iron), Comprobar.IsEmpty, reason: id);
            }
        });
    }
}
