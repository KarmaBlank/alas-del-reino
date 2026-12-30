// Traducido de features/cooking/domain/fase8_recipes.dart.
#nullable disable
namespace Worldloom.Features.Cooking.Domain;


/// <summary>
/// Recetas de la fase 8 (`pesca_y_cocina.md` §4.1, §3.5 y §6.4): caña,
/// trampa y la olla. Viven aquí para no chocar con otras fases en
/// `recipes.dart`, que solo las suma.
/// </summary>
public static partial class Fase8Recipes
{
    public static readonly DartList<Recipe> All = DartList<Recipe>.Of(new Recipe[]
    {
        new Recipe(result: Items.Cana, ingredients: new DartMap<string, long> { { Items.Palo, 3L }, { Items.Cuerda, 2L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Cuerda }), group: RecipeGroup.Tools),
        new Recipe(result: Items.Trampa, ingredients: new DartMap<string, long> { { Items.Palo, 4L }, { Items.Cuerda, 2L }, { Items.Piedra, 2L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Cuerda }), group: RecipeGroup.Tools),
        new Recipe(result: Items.Olla, ingredients: new DartMap<string, long> { { Items.Piedra, 5L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Carne, Items.Hueso, Items.Huevo, Dishes.FishTag }), group: RecipeGroup.Cooking),
        new Recipe(result: Dishes.Harina, ingredients: new DartMap<string, long> { { "trigo_dorado", 2L } }, learnedBy: DartSet<string>.Of(new string[] { "trigo_dorado" }), group: RecipeGroup.Cooking, station: StationOfRecipes.Workbench),
    });
}
