// Traducido de features/inventory/domain/recipes.dart.
#nullable disable
namespace Worldloom.Features.Inventory.Domain;


/// <summary>
/// Dónde se hace una receta (`recursos.md` §7.1; la mesa de trabajo es de
/// la fase 9; el horno y la mesa de cantero, de `construccion.md` §5.1;
/// el telar y el yunque, de `estaciones.md` §1).
/// </summary>
public sealed partial class StationOfRecipes : DartEnum
{
    public static readonly StationOfRecipes Hand = new("hand", 0);
    public static readonly StationOfRecipes Campfire = new("campfire", 1);
    public static readonly StationOfRecipes Workbench = new("workbench", 2);
    public static readonly StationOfRecipes Kiln = new("kiln", 3);
    public static readonly StationOfRecipes Mason = new("mason", 4);
    public static readonly StationOfRecipes Loom = new("loom", 5);
    public static readonly StationOfRecipes Anvil = new("anvil", 6);
    public static readonly StationOfRecipes Woodpile = new("woodpile", 7);

    public static readonly DartList<StationOfRecipes> Values = DartList<StationOfRecipes>.Unmodifiable(new StationOfRecipes[] { Hand, Campfire, Workbench, Kiln, Mason, Loom, Anvil, Woodpile });

    private StationOfRecipes(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Grupos del crafteo (pestañas, §8.2).</summary>
public sealed partial class RecipeGroup : DartEnum
{
    public static readonly RecipeGroup Tools = new("tools", 0);
    public static readonly RecipeGroup Fire = new("fire", 1);
    public static readonly RecipeGroup Materials = new("materials", 2);
    public static readonly RecipeGroup Rest = new("rest", 3);
    public static readonly RecipeGroup Mounts = new("mounts", 4);
    public static readonly RecipeGroup Travel = new("travel", 5);
    public static readonly RecipeGroup Cooking = new("cooking", 6);

    public static readonly DartList<RecipeGroup> Values = DartList<RecipeGroup>.Unmodifiable(new RecipeGroup[] { Tools, Fire, Materials, Rest, Mounts, Travel, Cooking });

    private RecipeGroup(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Una receta: datos puros, la UI solo la muestra.</summary>
public partial class Recipe
{
    public readonly string Result;
    public readonly long Count;
    public readonly DartMap<string, long> Ingredients;
    public readonly StationOfRecipes Station;
    public readonly RecipeGroup Group;
    /// <summary>Recoger por primera vez cualquiera de estos objetos la enseña.</summary>
    public readonly DartSet<string> LearnedBy;
    /// <summary>
    /// Id propio cuando hay otra receta del mismo resultado (la cuerda de
    /// lana, `granja.md` §8); si no, el id es el resultado.
    /// </summary>
    public readonly string Key;
    /// <summary>
    /// Segundos por unidad en su estación (`estaciones.md` §2); null: lo
    /// de la estación.
    /// </summary>
    public readonly double? Seconds;
    /// <summary>
    /// Calor por unidad (`progresion_y_automatizacion.md` §2); null: el de
    /// la estación (1 en el horno, `Fuel.needOf`).
    /// </summary>
    public readonly double? Fuel;

    public Recipe(string result, DartMap<string, long> ingredients, DartSet<string> learnedBy, RecipeGroup group, long count = 1, StationOfRecipes station = null, string key = null, double? seconds = default, double? fuel = default)
    {
        station ??= StationOfRecipes.Hand;
        this.Result = result;
        this.Ingredients = ingredients;
        this.LearnedBy = learnedBy;
        this.Group = group;
        this.Count = count;
        this.Station = station;
        this.Key = key;
        this.Seconds = seconds;
        this.Fuel = fuel;
    }

    public string Id
    {
        get => Key ?? Result;
    }
}

/// <summary>
/// Las recetas de la fase 3 (§7.1) y de la fase 8 (`pesca_y_cocina.md`
/// §4.1, §3.5 y §6.1).
/// </summary>
public static partial class Recipes
{
    public static readonly DartList<Recipe> All = D.Build(new DartList<Recipe>(), l1_ =>
    {
        l1_.Add(new Recipe(result: Items.Hacha, ingredients: new DartMap<string, long> { { Items.Palo, 3L }, { Items.Pedernal, 2L }, { Items.Fibra, 2L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Pedernal }), group: RecipeGroup.Tools));
        l1_.Add(new Recipe(result: Items.Cuerda, ingredients: new DartMap<string, long> { { Items.Fibra, 3L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Fibra }), group: RecipeGroup.Materials));
        l1_.Add(new Recipe(result: Items.Antorcha, ingredients: new DartMap<string, long> { { Items.Palo, 1L }, { Items.Fibra, 2L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Palo, Items.Fibra }), group: RecipeGroup.Fire));
        l1_.Add(new Recipe(result: Items.Fogata, ingredients: new DartMap<string, long> { { Items.Piedra, 5L }, { Items.Madera, 3L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Madera, Items.Piedra }), group: RecipeGroup.Fire));
        l1_.Add(new Recipe(result: Items.Lecho, ingredients: new DartMap<string, long> { { Items.Madera, 4L }, { Items.Hoja, 10L }, { Items.Cuerda, 2L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Hoja }), group: RecipeGroup.Rest));
        l1_.AddAll(BuildingItems.Recipes);
        l1_.AddAll(BuildMaterials.Recipes);
        l1_.AddAll(FarmItems.Recipes);
        l1_.AddAll(DigItems.Recipes);
        l1_.AddAll(LiquidItems.Recipes);
        l1_.AddAll(Fase8Recipes.All);
        l1_.AddAll(CombatItems.Recipes);
        l1_.AddAll(MapItems.Recipes);
        l1_.AddAll(MetalItems.Recipes);
        l1_.AddAll(EnergyItems.Recipes);
        l1_.AddAll(BeltItems.Recipes);
        l1_.AddAll(Reins.Recipes);
    });

    public static Recipe ById(string id)
    {
        foreach (var r in All)
        {
            if (r.Id == id)
            {
                return r;
            }
        }
        // Las armas a la medida: la receta sale del id (`forja_y_hechizos.md` §2.5).
        return Combat.Domain.ForgedBlade.RecipeOf(id);
    }
}

/// <summary>Qué recetas conoce el jugador y cómo se fabrican (§7.2).</summary>
public partial class Crafting
{
    /// <summary>
    /// Herramientas de desarrollo (`herramientas_dev.md` §4): todas las
    /// recetas a la vista mientras esté prendido. No se aprenden: al
    /// apagarlo vuelven las de siempre.
    /// </summary>
    public static bool AllUnlocked = false;
    /// <summary>
    /// Si hay un horno o una mesa de cantero cerca (lo engancha la
    /// construcción; sin gancho, no).
    /// </summary>
    public static System.Func<StationOfRecipes, bool> NearStation;
    /// <summary>Ids de las recetas conocidas.</summary>
    public readonly DartSet<string> Known;

    public Crafting(DartSet<string> known = null)
    {
        this.Known = known ?? new DartSet<string>();
    }

    /// <summary>Al recoger [item]: devuelve las recetas nuevas que enseña.</summary>
    public DartList<Recipe> LearnFrom(string item)
    {
        DartList<Recipe> fresh = new DartList<Recipe>();
        foreach (var r in Recipes.All)
        {
            bool tagged = FishCatalog.IsFish(item) && r.LearnedBy.Contains(Dishes.FishTag);
            if ((!Known.Contains(r.Id)) && (r.LearnedBy.Contains(item) || tagged))
            {
                Known.Add(r.Id);
                fresh.Add(r);
            }
        }
        return fresh;
    }

    /// <summary>
    /// Lo que ya hay en [inv] enseña sus recetas (al cargar una partida o
    /// el kit de prueba): así no hace falta recogerlo de nuevo. Devuelve las
    /// recetas nuevas.
    /// </summary>
    public DartList<Recipe> LearnFromInventory(Inventory inv)
    {
        return D.Build(new DartList<Recipe>(), l2_ =>
        {
            foreach (var id in D.Build(new DartSet<string>(), l3_ =>
            {
                foreach (var s in inv.Slots)
                {
                    if (s is not null)
                    {
                        l3_.Add(s.Id);
                    }
                }
            }))
            {
                l2_.AddAll(LearnFrom(id));
            }
        });
    }

    public DartList<Recipe> KnownRecipes
    {
        get => AllUnlocked ? Recipes.All : D.Build(new DartList<Recipe>(), l4_ =>
        {
            foreach (var r in Recipes.All)
            {
                if (Known.Contains(r.Id))
                {
                    l4_.Add(r);
                }
            }
        });
    }

    /// <summary>Le alcanzan los materiales.</summary>
    public static bool HasIngredients(Recipe r, Inventory inv)
    {
        return r.Ingredients.Entries.Every((DartMapEntry<string, long> e) => CountOf(((string)(object)e.Key), inv) >= D.L(e.Value));
    }

    /// <summary>
    /// Ids que cumplen [key]: él mismo, o todos los peces para `#pez`
    /// (primero los más comunes: se gastan antes).
    /// </summary>
    public static DartList<string> MembersOf(string key)
    {
        return (key == Dishes.FishTag) ? D.Build(new DartList<string>(), l5_ =>
        {
            foreach (var r in FishRarity.Values)
            {
                foreach (var f in FishCatalog.All)
                {
                    if (f.Rarity == r)
                    {
                        l5_.Add(f.ItemId);
                    }
                }
            }
        }) : DartList<string>.Of(new string[] { key });
    }

    /// <summary>Cuántos hay de [key] (sumando los peces para `#pez`).</summary>
    public static long CountOf(string key, Inventory inv)
    {
        long n = 0;
        foreach (var id in MembersOf(key))
        {
            n += inv.Count(id);
        }
        return n;
    }

    /// <summary>
    /// Se hace desde el Tab (`estaciones.md` §2): a mano o junto a la
    /// fogata. Lo demás se encarga en su estación.
    /// </summary>
    public static bool InTab(Recipe r)
    {
        return (r.Station == StationOfRecipes.Hand) || (r.Station == StationOfRecipes.Campfire);
    }

    /// <summary>Está en la estación que pide.</summary>
    public static bool AtStation(Recipe r, bool nearCampfire, bool nearWorkbench = false)
    {
        return ((bool)(r.Station switch
        {
            var c6_ when c6_ == StationOfRecipes.Hand => true,
            var c7_ when c7_ == StationOfRecipes.Campfire => nearCampfire,
            var c8_ when c8_ == StationOfRecipes.Workbench => nearWorkbench,
            var c9_ when ((((c9_ == StationOfRecipes.Kiln || c9_ == StationOfRecipes.Mason) || c9_ == StationOfRecipes.Loom) || c9_ == StationOfRecipes.Anvil) || c9_ == StationOfRecipes.Woodpile) => (NearStation is { } t10_ ? t10_(r.Station) : default(bool?)) ?? false,
        }));
    }

    public static bool CanCraft(Recipe r, Inventory inv, bool nearCampfire, bool nearWorkbench = false)
    {
        return HasIngredients(r, inv) && AtStation(r, nearCampfire: nearCampfire, nearWorkbench: nearWorkbench);
    }

    /// <summary>
    /// Fabrica una vez: quita los ingredientes y suma el resultado.
    /// Devuelve lo que no cupo (cae al suelo junto al jugador), o null si no
    /// se pudo fabricar.
    /// </summary>
    public static long? Craft(Recipe r, Inventory inv, bool nearCampfire, bool nearWorkbench = false)
    {
        if (!CanCraft(r, inv, nearCampfire: nearCampfire, nearWorkbench: nearWorkbench))
        {
            return null;
        }
        // `#pez` gasta primero los peces más comunes.
        foreach (var e in r.Ingredients.Entries)
        {
            long need = D.L(e.Value);
            foreach (var id in MembersOf(((string)(object)e.Key)))
            {
                if (need == 0)
                {
                    break;
                }
                long have = inv.Count(id);
                long take = (need < have) ? need : have;
                if (take == 0)
                {
                    continue;
                }
                inv.Remove(id, take);
                need -= take;
            }
        }
        return inv.Add(r.Result, r.Count);
    }
}
