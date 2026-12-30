// Traducido de features/stations/domain/metal_items.dart.
#nullable disable
namespace Worldloom.Features.Stations.Domain;


/// <summary>
/// El metal y la tela de las estaciones (`estaciones.md` §2). Los
/// catálogos de la fase 3 los suman (`Items.all`, `Recipes.all`).
/// </summary>
public static partial class MetalItems
{
    /// <summary>Las menas que da el pico (`picar.md` §14).</summary>
    public const string MenaCobre = "mena_cobre";
    public const string MenaHierro = "mena_hierro";
    public const string LingoteCobre = "lingote_cobre";
    public const string LingoteHierro = "lingote_hierro";
    public const string Tela = "tela";
    public const string HachaHierro = "hacha_hierro";
    public const string PicoHierro = "pico_hierro";
    // Tiers de la fase A (`progresion_y_automatizacion.md` §2.1).
    public static readonly string HachaRoca = ToolTiers.HachaRoca;
    public static readonly string HachaCobre = ToolTiers.HachaCobre;
    public static readonly string PicoCobre = ToolTiers.PicoCobre;
    public static readonly string AzadaCobre = ToolTiers.AzadaCobre;
    public static readonly string AzadaHierro = ToolTiers.AzadaHierro;
    public static readonly string RegaderaCobre = ToolTiers.RegaderaCobre;
    public static readonly string RegaderaHierro = ToolTiers.RegaderaHierro;
    /// <summary>Carbón de piedra, de su veta (§2).</summary>
    public const string CarbonMineral = "carbon_mineral";
    public static readonly DartList<ItemDef> All = DartList<ItemDef>.Unmodifiable(new ItemDef[]
    {
        new ItemDef(MenaCobre, "Mena de cobre", ItemKind.Material),
        new ItemDef(MenaHierro, "Mena de hierro", ItemKind.Material),
        new ItemDef(LingoteCobre, "Lingote de cobre", ItemKind.Material),
        new ItemDef(LingoteHierro, "Lingote de hierro", ItemKind.Material),
        new ItemDef(Tela, "Tela", ItemKind.Material),
        new ItemDef(HachaHierro, "Hacha de hierro", ItemKind.Tool),
        new ItemDef(PicoHierro, "Pico de hierro", ItemKind.Tool),
        new ItemDef(HachaRoca, "Hacha de piedra", ItemKind.Tool),
        new ItemDef(HachaCobre, "Hacha de cobre", ItemKind.Tool),
        new ItemDef(PicoCobre, "Pico de cobre", ItemKind.Tool),
        new ItemDef(AzadaCobre, "Azada de cobre", ItemKind.Tool),
        new ItemDef(AzadaHierro, "Azada de hierro", ItemKind.Tool),
        new ItemDef(RegaderaCobre, "Regadera de cobre", ItemKind.Tool),
        new ItemDef(RegaderaHierro, "Regadera de hierro", ItemKind.Tool),
        new ItemDef(CarbonMineral, "Carbón de piedra", ItemKind.Material),
    });
    public static readonly DartList<Recipe> Recipes = DartList<Recipe>.Unmodifiable(new Recipe[]
    {
        new Recipe(result: LingoteCobre, ingredients: new DartMap<string, long> { { MenaCobre, 2L } }, learnedBy: DartSet<string>.Of(new string[] { MenaCobre }), group: RecipeGroup.Materials, station: StationOfRecipes.Kiln, seconds: 10.0),
        new Recipe(result: LingoteHierro, ingredients: new DartMap<string, long> { { MenaHierro, 2L } }, learnedBy: DartSet<string>.Of(new string[] { MenaHierro }), group: RecipeGroup.Materials, station: StationOfRecipes.Kiln, seconds: 12.0),
        new Recipe(key: "lena", result: "madera", ingredients: new DartMap<string, long>(), learnedBy: DartSet<string>.Of(new string[] { "madera" }), group: RecipeGroup.Materials, station: StationOfRecipes.Woodpile, seconds: 15.0),
        new Recipe(result: Items.Carbon, count: 2L, ingredients: new DartMap<string, long> { { "madera", 3L } }, learnedBy: DartSet<string>.Of(new string[] { MenaCobre, MenaHierro, CarbonMineral }), group: RecipeGroup.Materials, station: StationOfRecipes.Kiln, seconds: 10.0, fuel: 0.0),
        new Recipe(result: HachaRoca, ingredients: new DartMap<string, long> { { "palo", 2L }, { "piedra", 3L }, { "cuerda", 1L } }, learnedBy: DartSet<string>.Of(new string[] { "piedra" }), group: RecipeGroup.Tools),
        new Recipe(result: HachaCobre, ingredients: new DartMap<string, long> { { LingoteCobre, 2L }, { "palo", 2L }, { "cuerda", 1L } }, learnedBy: DartSet<string>.Of(new string[] { LingoteCobre }), group: RecipeGroup.Tools, station: StationOfRecipes.Anvil, seconds: 12.0),
        new Recipe(result: PicoCobre, ingredients: new DartMap<string, long> { { LingoteCobre, 3L }, { "palo", 2L }, { "cuerda", 1L } }, learnedBy: DartSet<string>.Of(new string[] { LingoteCobre }), group: RecipeGroup.Tools, station: StationOfRecipes.Anvil, seconds: 14.0),
        new Recipe(result: AzadaCobre, ingredients: new DartMap<string, long> { { LingoteCobre, 2L }, { "palo", 2L } }, learnedBy: DartSet<string>.Of(new string[] { LingoteCobre }), group: RecipeGroup.Tools, station: StationOfRecipes.Anvil, seconds: 10.0),
        new Recipe(result: RegaderaCobre, ingredients: new DartMap<string, long> { { LingoteCobre, 3L }, { "resina", 1L } }, learnedBy: DartSet<string>.Of(new string[] { LingoteCobre }), group: RecipeGroup.Tools, station: StationOfRecipes.Anvil, seconds: 12.0),
        new Recipe(result: AzadaHierro, ingredients: new DartMap<string, long> { { LingoteHierro, 2L }, { "palo", 2L } }, learnedBy: DartSet<string>.Of(new string[] { LingoteHierro }), group: RecipeGroup.Tools, station: StationOfRecipes.Anvil, seconds: 12.0),
        new Recipe(result: RegaderaHierro, ingredients: new DartMap<string, long> { { LingoteHierro, 3L }, { "resina", 1L } }, learnedBy: DartSet<string>.Of(new string[] { LingoteHierro }), group: RecipeGroup.Tools, station: StationOfRecipes.Anvil, seconds: 14.0),
        new Recipe(result: Tela, ingredients: new DartMap<string, long> { { "lana", 2L } }, learnedBy: DartSet<string>.Of(new string[] { "lana" }), group: RecipeGroup.Materials, station: StationOfRecipes.Loom),
        new Recipe(result: HachaHierro, ingredients: new DartMap<string, long> { { LingoteHierro, 2L }, { "palo", 2L }, { "cuero", 1L } }, learnedBy: DartSet<string>.Of(new string[] { LingoteHierro }), group: RecipeGroup.Tools, station: StationOfRecipes.Anvil, seconds: 14.0),
        new Recipe(result: PicoHierro, ingredients: new DartMap<string, long> { { LingoteHierro, 3L }, { "palo", 2L }, { "cuero", 1L } }, learnedBy: DartSet<string>.Of(new string[] { LingoteHierro }), group: RecipeGroup.Tools, station: StationOfRecipes.Anvil, seconds: 16.0),
    });
}

/// <summary>
/// Cuánto rinde cada herramienta de golpe (`estaciones.md` §2.1). Desde
/// la fase A sale de los tiers (`progresion_y_automatizacion.md` §2.1).
/// </summary>
public static partial class ToolPower
{
    /// <summary>Un golpe del pico de hierro vale tanto como esto de piedra.</summary>
    public const double Iron = 1.6;
    /// <summary>Cuánto más ancho es el cráter del pico de hierro (`picar.md`).</summary>
    public const double IronCrater = 1.25;

    public static bool IsAxe(string id)
    {
        return ToolTiers.IsKind(id, ToolKind.Axe);
    }

    public static bool IsPick(string id)
    {
        return ToolTiers.IsKind(id, ToolKind.Pick);
    }

    /// <summary>Lo que vale un golpe con [id] en la mano.</summary>
    public static double Of(string id)
    {
        return ToolTiers.Power(id);
    }

    /// <summary>Golpes de [id] para lo que pide [need] golpes de piedra.</summary>
    public static long HitsWith(string id, long need)
    {
        return D.Ceil(((need / Of(id)) - 1e-9));
    }
}
