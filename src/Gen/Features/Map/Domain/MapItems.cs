// Traducido de features/map/domain/map_items.dart.
#nullable disable
namespace Worldloom.Features.Map.Domain;


/// <summary>
/// El catalejo (`mapa_y_marcas.md` §6.1). Los catálogos lo suman
/// (`Items.all`, `Recipes.all`).
/// </summary>
public static partial class MapItems
{
    public const string Catalejo = "catalejo";
    public static readonly DartList<ItemDef> All = DartList<ItemDef>.Of(new ItemDef[] { new ItemDef(Catalejo, "Catalejo", ItemKind.Tool) });
    public static readonly DartList<Recipe> Recipes = DartList<Recipe>.Unmodifiable(new Recipe[]
    {
        new Recipe(result: Catalejo, ingredients: new DartMap<string, long> { { Items.Resina, 2L }, { Items.Madera, 2L }, { Items.Cuerda, 1L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Resina }), group: RecipeGroup.Travel),
    });
}
