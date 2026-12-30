// Traducido de features/building/domain/building_items.dart.
#nullable disable
namespace Worldloom.Features.Building.Domain;


/// <summary>
/// Objetos y recetas de la fase 9 (`construccion.md` §7, §8, §10). Los
/// catálogos de la fase 3 los suman (`Items.all`, `Recipes.all`).
/// </summary>
public static partial class BuildingItems
{
    public const string Cristal = "cristal";
    public const string Pluma = "pluma";
    /// <summary>La pluma ya la define la fase 8 (caza); aquí solo lo que es nuevo.</summary>
    public static readonly DartList<ItemDef> All = D.Build(new DartList<ItemDef>(), l1_ =>
    {
        l1_.Add(new ItemDef(Cristal, "Cristal", ItemKind.Material));
        l1_.Add(new ItemDef(TravelRules.Crystal, "Cristal de viaje", ItemKind.Material, stack: 20L));
        foreach (var g in GearItems.All)
        {
            l1_.Add(new ItemDef(g.Id, g.Name, ItemKind.Material, stack: 1L));
        }
        foreach (var p in Plants.All)
        {
            l1_.AddAll(DartList<ItemDef>.Of(new ItemDef[]
            {
                new ItemDef(p.Seed, _seedName(p), ItemKind.Material),
                new ItemDef(p.Crop, p.Name, ItemKind.Food),
            }));
        }
    });
    /// <summary>Recetas de la mesa de trabajo.</summary>
    public static readonly DartList<Recipe> Recipes = DartList<Recipe>.Unmodifiable(new Recipe[]
    {
        new Recipe(result: TravelRules.Crystal, ingredients: new DartMap<string, long> { { Cristal, 1L }, { Pluma, 2L }, { "resina", 1L } }, learnedBy: DartSet<string>.Of(new string[] { Cristal, Pluma }), group: RecipeGroup.Travel, station: StationOfRecipes.Workbench),
        new Recipe(result: GearItems.Silla, ingredients: new DartMap<string, long> { { "madera", 3L }, { "cuerda", 3L }, { "fibra", 4L } }, learnedBy: DartSet<string>.Of(new string[] { "cuerda" }), group: RecipeGroup.Mounts, station: StationOfRecipes.Workbench),
        new Recipe(result: GearItems.Alforjas, ingredients: new DartMap<string, long> { { "fibra", 8L }, { "cuerda", 4L }, { "hoja", 6L } }, learnedBy: DartSet<string>.Of(new string[] { "cuerda" }), group: RecipeGroup.Mounts, station: StationOfRecipes.Loom),
        new Recipe(result: GearItems.AmuletoSaciedad, ingredients: new DartMap<string, long> { { "resina", 2L }, { Cristal, 1L }, { "baya", 5L } }, learnedBy: DartSet<string>.Of(new string[] { Cristal }), group: RecipeGroup.Mounts, station: StationOfRecipes.Workbench),
        new Recipe(result: GearItems.AmuletoAliento, ingredients: new DartMap<string, long> { { "resina", 2L }, { Cristal, 1L }, { Pluma, 2L } }, learnedBy: DartSet<string>.Of(new string[] { Cristal }), group: RecipeGroup.Mounts, station: StationOfRecipes.Workbench),
        new Recipe(result: GearItems.AmuletoPlaneo, ingredients: new DartMap<string, long> { { "resina", 2L }, { Cristal, 1L }, { "hoja", 6L } }, learnedBy: DartSet<string>.Of(new string[] { Cristal }), group: RecipeGroup.Mounts, station: StationOfRecipes.Workbench),
        new Recipe(result: GearItems.ArnesVuelo, ingredients: new DartMap<string, long> { { "cuero", 3L }, { "cuerda", 4L }, { Pluma, 4L } }, learnedBy: DartSet<string>.Of(new string[] { "cuero" }), group: RecipeGroup.Mounts, station: StationOfRecipes.Workbench),
        new Recipe(result: GearItems.Aletas, ingredients: new DartMap<string, long> { { "cuero", 2L }, { "concha", 4L }, { "resina", 2L } }, learnedBy: DartSet<string>.Of(new string[] { "concha" }), group: RecipeGroup.Mounts, station: StationOfRecipes.Workbench),
        new Recipe(result: GearItems.SillaCuero, ingredients: new DartMap<string, long> { { "cuero", 4L }, { "cuerda", 2L }, { "madera", 2L } }, learnedBy: DartSet<string>.Of(new string[] { "cuero" }), group: RecipeGroup.Mounts, station: StationOfRecipes.Workbench),
        new Recipe(result: GearItems.SillaViaje, ingredients: new DartMap<string, long> { { "cuero", 3L }, { "lana", 4L }, { "cuerda", 2L } }, learnedBy: DartSet<string>.Of(new string[] { "lana" }), group: RecipeGroup.Mounts, station: StationOfRecipes.Loom),
        new Recipe(result: GearItems.SillaJuncos, ingredients: new DartMap<string, long> { { "cana", 8L }, { "fibra", 6L }, { "cuerda", 2L } }, learnedBy: DartSet<string>.Of(new string[] { "cana" }), group: RecipeGroup.Mounts, station: StationOfRecipes.Loom),
        new Recipe(result: GearItems.TesteraCorteza, ingredients: new DartMap<string, long> { { "madera", 6L }, { "resina", 3L }, { "cuerda", 2L } }, learnedBy: DartSet<string>.Of(new string[] { "resina" }), group: RecipeGroup.Mounts, station: StationOfRecipes.Workbench),
        new Recipe(result: GearItems.PetoEscamas, ingredients: new DartMap<string, long> { { "escama", 6L }, { "cuero", 2L }, { "cuerda", 2L } }, learnedBy: DartSet<string>.Of(new string[] { "escama" }), group: RecipeGroup.Mounts, station: StationOfRecipes.Workbench),
        new Recipe(result: GearItems.Cascabel, ingredients: new DartMap<string, long> { { "concha", 2L }, { Cristal, 1L }, { "cuerda", 1L } }, learnedBy: DartSet<string>.Of(new string[] { Cristal }), group: RecipeGroup.Mounts, station: StationOfRecipes.Workbench),
        new Recipe(result: GearItems.CintaRoja, ingredients: new DartMap<string, long> { { "lana", 3L }, { "baya", 6L } }, learnedBy: DartSet<string>.Of(new string[] { "lana" }), group: RecipeGroup.Mounts, station: StationOfRecipes.Loom),
        new Recipe(result: GearItems.SemillaViva, ingredients: new DartMap<string, long> { { "brote", 2L }, { "resina", 2L }, { Cristal, 1L } }, learnedBy: DartSet<string>.Of(new string[] { "brote" }), group: RecipeGroup.Mounts, station: StationOfRecipes.Workbench),
    });

    public static string _seedName(PlantDef p)
    {
        var first = DartString.ToLowerCase(((string)(object)DartString.Split(p.Name, " ").First));
        return ((string)(p.Id switch
        {
            var c2_ when (c2_ == "helecho_dulce" || c2_ == "seta_reloj") => $"Espora de {first}",
            "cebolla_cobre" => "Bulbo de cebolla",
            _ => $"Semilla de {first}",
        }));
    }
}
