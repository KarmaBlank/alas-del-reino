// Traducido de features/energy/domain/energy_items.dart.
#nullable disable
namespace Worldloom.Features.Energy.Domain;


/// <summary>Los objetos de la energía.</summary>
public static partial class EnergyItems
{
    public const string Hilo = "hilo_urdimbre";
    public static readonly DartList<ItemDef> All = DartList<ItemDef>.Unmodifiable(new ItemDef[] { new ItemDef(Hilo, "Hilo de urdimbre", ItemKind.Material) });
    public static readonly DartList<Recipe> Recipes = DartList<Recipe>.Unmodifiable(new Recipe[]
    {
        new Recipe(result: Hilo, count: 6L, ingredients: new DartMap<string, long> { { "fibra", 2L }, { "cristal", 1L } }, learnedBy: DartSet<string>.Of(new string[] { "cristal" }), group: RecipeGroup.Materials, station: StationOfRecipes.Loom, seconds: 8.0),
    });
}
