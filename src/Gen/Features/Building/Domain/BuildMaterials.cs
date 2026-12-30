// Traducido de features/building/domain/build_materials.dart.
#nullable disable
namespace Worldloom.Features.Building.Domain;


/// <summary>
/// Materiales de obra y el martillo (`construccion.md` §2, §5.1). Los
/// catálogos de la fase 3 los suman (`Items.all`, `Recipes.all`).
/// </summary>
public static partial class BuildMaterials
{
    public const string Martillo = "martillo";
    /// <summary>Se pica (orillas, playa, pantano): `picar.md`, `DigMaterial.clay`.</summary>
    public const string Arcilla = "arcilla";
    public const string Sillar = "sillar";
    public const string Ladrillo = "ladrillo";
    public const string Teja = "teja";
    public const string Adobe = "adobe";
    public const string Vidrio = "vidrio";
    public const string Grava = "grava";
    public const string Cemento = "cemento";
    public static readonly DartList<ItemDef> All = DartList<ItemDef>.Of(new ItemDef[]
    {
        new ItemDef(Martillo, "Martillo de obra", ItemKind.Tool),
        new ItemDef(Arcilla, "Arcilla", ItemKind.Material),
        new ItemDef(Sillar, "Sillar", ItemKind.Material),
        new ItemDef(Ladrillo, "Ladrillo", ItemKind.Material),
        new ItemDef(Teja, "Teja", ItemKind.Material),
        new ItemDef(Adobe, "Adobe", ItemKind.Material),
        new ItemDef(Vidrio, "Vidrio", ItemKind.Material),
        new ItemDef(Grava, "Grava", ItemKind.Material),
        new ItemDef(Cemento, "Cemento", ItemKind.Material),
    });
    public static readonly DartList<Recipe> Recipes = DartList<Recipe>.Unmodifiable(new Recipe[]
    {
        new Recipe(result: Martillo, ingredients: new DartMap<string, long> { { "palo", 2L }, { "piedra", 2L }, { "fibra", 1L } }, learnedBy: DartSet<string>.Of(new string[] { "piedra" }), group: RecipeGroup.Tools),
        new Recipe(result: Grava, count: 3L, ingredients: new DartMap<string, long> { { "piedra", 1L } }, learnedBy: DartSet<string>.Of(new string[] { "piedra" }), group: RecipeGroup.Materials),
        new Recipe(result: Adobe, count: 2L, ingredients: new DartMap<string, long> { { "barro", 2L }, { "fibra", 1L } }, learnedBy: DartSet<string>.Of(new string[] { "barro" }), group: RecipeGroup.Materials),
        new Recipe(result: Sillar, ingredients: new DartMap<string, long> { { "piedra", 2L } }, learnedBy: DartSet<string>.Of(new string[] { "piedra" }), group: RecipeGroup.Materials, station: StationOfRecipes.Mason),
        new Recipe(result: Ladrillo, count: 2L, ingredients: new DartMap<string, long> { { Arcilla, 2L } }, learnedBy: DartSet<string>.Of(new string[] { Arcilla }), group: RecipeGroup.Materials, station: StationOfRecipes.Kiln),
        new Recipe(result: Teja, count: 3L, ingredients: new DartMap<string, long> { { Arcilla, 2L } }, learnedBy: DartSet<string>.Of(new string[] { Arcilla }), group: RecipeGroup.Materials, station: StationOfRecipes.Kiln),
        new Recipe(result: Vidrio, ingredients: new DartMap<string, long> { { "arena", 2L } }, learnedBy: DartSet<string>.Of(new string[] { "arena" }), group: RecipeGroup.Materials, station: StationOfRecipes.Kiln),
        new Recipe(result: Cemento, count: 2L, ingredients: new DartMap<string, long> { { "piedra", 2L }, { "arena", 2L } }, learnedBy: DartSet<string>.Of(new string[] { "arena" }), group: RecipeGroup.Materials, station: StationOfRecipes.Kiln),
    });
}
