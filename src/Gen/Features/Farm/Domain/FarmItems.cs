// Traducido de features/farm/domain/farm_items.dart.
#nullable disable
namespace Worldloom.Features.Farm.Domain;


/// <summary>
/// Objetos y recetas de la granja (`granja.md` §4.1, §5.4, §8). Los
/// catálogos de la fase 3 los suman (`Items.all`, `Recipes.all`).
/// </summary>
public static partial class FarmItems
{
    public const string Azada = "azada";
    public const string Regadera = "regadera";
    public const string Jaula = "jaula";
    public const string Dardo = "dardo_sueno";
    public const string Lana = "lana";
    public const string Leche = "leche";
    public const string Trufa = "trufa";
    /// <summary>El lazo (`fauna_por_planeta.md` §3): atas a un animal y lo llevas.</summary>
    public const string Lazo = "lazo_ganado";
    /// <summary>
    /// Nombres de los animales cargados (los pone `FarmAnimals`, sin
    /// depender de él: «Gallina (dormida)»).
    /// </summary>
    public static readonly DartMap<string, string> _animalNames = new DartMap<string, string>
    {
        { "gallina", "Gallina de monte (dormida)" },
        { "oveja", "Oveja de pradera (dormida)" },
        { "cabra", "Cabra de risco (dormida)" },
        { "cerdo", "Cerdo trufero (dormido)" },
        { "uro", "Uro (dormido)" },
        { "ciervo", "Ciervo (dormido)" },
    };
    public static readonly DartList<ItemDef> All = D.Build(new DartList<ItemDef>(), l1_ =>
    {
        l1_.Add(new ItemDef(Azada, "Azada", ItemKind.Tool));
        l1_.Add(new ItemDef(Regadera, "Regadera", ItemKind.Tool));
        l1_.Add(new ItemDef(Jaula, "Jaula", ItemKind.Material, stack: 5L));
        l1_.Add(new ItemDef(Dardo, "Dardo de sueño", ItemKind.Material, stack: 30L));
        l1_.Add(new ItemDef(Lana, "Lana", ItemKind.Material));
        l1_.Add(new ItemDef(Leche, "Leche", ItemKind.Food, stack: 20L));
        l1_.Add(new ItemDef(Trufa, "Trufa", ItemKind.Food, stack: 20L));
        l1_.Add(new ItemDef(Lazo, "Lazo", ItemKind.Tool));
        foreach (var e in _animalNames.Entries)
        {
            l1_.Add(new ItemDef(Animal(((string)(object)e.Key)), ((string)(object)e.Value), ItemKind.Material, stack: 1L));
        }
    });
    public static readonly DartList<Recipe> Recipes = DartList<Recipe>.Unmodifiable(new Recipe[]
    {
        new Recipe(result: Azada, ingredients: new DartMap<string, long> { { "palo", 2L }, { "piedra", 2L }, { "cuerda", 1L } }, learnedBy: DartSet<string>.Of(new string[] { "cuerda" }), group: RecipeGroup.Tools),
        new Recipe(result: Regadera, ingredients: new DartMap<string, long> { { "madera", 3L }, { "resina", 1L }, { "cuerda", 1L } }, learnedBy: DartSet<string>.Of(new string[] { "resina" }), group: RecipeGroup.Tools),
        new Recipe(result: Lazo, ingredients: new DartMap<string, long> { { "cuerda", 1L }, { "fibra", 2L } }, learnedBy: DartSet<string>.Of(new string[] { "cuerda" }), group: RecipeGroup.Tools),
        new Recipe(result: Jaula, ingredients: new DartMap<string, long> { { "palo", 8L }, { "cuerda", 3L } }, learnedBy: DartSet<string>.Of(new string[] { "cuerda" }), group: RecipeGroup.Tools),
        new Recipe(result: Dardo, count: 3L, ingredients: new DartMap<string, long> { { "palo", 1L }, { "pluma", 1L }, { "baya", 2L } }, learnedBy: DartSet<string>.Of(new string[] { "pluma" }), group: RecipeGroup.Tools),
        new Recipe(key: "cuerda_lana", result: "cuerda", count: 2L, ingredients: new DartMap<string, long> { { Lana, 1L } }, learnedBy: DartSet<string>.Of(new string[] { Lana }), group: RecipeGroup.Materials, station: StationOfRecipes.Loom),
        new Recipe(key: "alforjas_lana", result: "alforjas", ingredients: new DartMap<string, long> { { Lana, 4L }, { "cuerda", 2L }, { "cuero", 1L } }, learnedBy: DartSet<string>.Of(new string[] { Lana }), group: RecipeGroup.Mounts, station: StationOfRecipes.Loom),
    });

    /// <summary>Un animal de granja cargado (`animal_&lt;especie&gt;`), de a 1.</summary>
    public static string Animal(string species)
    {
        return $"animal_{species}";
    }

    /// <summary>La especie de un objeto animal (null si no lo es).</summary>
    public static string SpeciesOf(string item)
    {
        return DartString.StartsWith(item, "animal_") ? (string)(DartString.Substring(item, 7L)) : (string)(null);
    }
}
