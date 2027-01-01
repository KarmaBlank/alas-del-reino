// Traducido de features/inventory/domain/item_catalog.dart.
#nullable disable
namespace Worldloom.Features.Inventory.Domain;


/// <summary>Qué tipo de objeto es (`recursos.md` §4.1).</summary>
public sealed partial class ItemKind : DartEnum
{
    public static readonly ItemKind Material = new("material", 0);
    public static readonly ItemKind Food = new("food", 1);
    public static readonly ItemKind Tool = new("tool", 2);
    public static readonly ItemKind Light = new("light", 3);
    public static readonly ItemKind Placeable = new("placeable", 4);

    public static readonly DartList<ItemKind> Values = DartList<ItemKind>.Unmodifiable(new ItemKind[] { Material, Food, Tool, Light, Placeable });

    private ItemKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Un objeto del juego. El [id] es texto estable: lo usa el guardado y
/// nunca cambia.
/// </summary>
public partial class ItemDef
{
    public readonly string Id;
    public readonly string Name;
    public readonly ItemKind Kind;
    /// <summary>Cuántos caben en una casilla.</summary>
    public readonly long Stack;

    public ItemDef(string id, string name, ItemKind kind, long? stack = default)
    {
        this.Id = id;
        this.Name = name;
        this.Kind = kind;
        this.Stack = stack ?? (((kind == ItemKind.Tool) || (kind == ItemKind.Light)) ? 1L : (kind == ItemKind.Placeable) ? 5L : 50L);
    }

    /// <summary>Lo que se lleva en la mano derecha y se usa con clic.</summary>
    public bool IsTool
    {
        get => Kind == ItemKind.Tool;
    }
}

/// <summary>
/// Todos los objetos (`recursos.md` §4.1). Los ids de fases futuras están
/// reservados en [reserved] para que los guardados no cambien de forma.
/// </summary>
public static partial class Items
{
    public const string Madera = "madera";
    public const string Palo = "palo";
    public const string Hoja = "hoja";
    public const string Fibra = "fibra";
    public const string Piedra = "piedra";
    public const string Pedernal = "pedernal";
    public const string Resina = "resina";
    /// <summary>Lo que deja un árbol quemado (`fuego.md` §7.1).</summary>
    public const string Carbon = "carbon";
    /// <summary>Lo que deja una planta que brilla (`scenery_v2.md` §21.2).</summary>
    public const string BroteLuz = "brote_luz";
    public const string Cuerda = "cuerda";
    public const string Baya = "baya";
    public const string Hacha = "hacha_piedra";
    public const string Antorcha = "antorcha";
    public const string Fogata = "fogata";
    public const string Lecho = "lecho";
    // Fase 8 (`pesca_y_cocina.md` §7).
    public const string Cana = "cana";
    public const string Trampa = "trampa";
    public const string Carne = "carne";
    public const string Cuero = "cuero";
    public const string Hueso = "hueso";
    public const string Pluma = "pluma";
    public const string Concha = "concha";
    public const string Huevo = "huevo";
    /// <summary>La olla de piedra para la fogata (`pesca_y_cocina.md` §6.4).</summary>
    public const string Olla = "olla";
    public static readonly DartList<ItemDef> All = D.Build(new DartList<ItemDef>(), l1_ =>
    {
        l1_.Add(new ItemDef(Madera, "Madera", ItemKind.Material));
        l1_.Add(new ItemDef(Palo, "Palo", ItemKind.Material));
        l1_.Add(new ItemDef(Hoja, "Hoja", ItemKind.Material));
        l1_.Add(new ItemDef(Fibra, "Fibra", ItemKind.Material));
        l1_.Add(new ItemDef(Piedra, "Piedra", ItemKind.Material));
        l1_.Add(new ItemDef(Pedernal, "Pedernal", ItemKind.Material));
        l1_.Add(new ItemDef(Resina, "Resina", ItemKind.Material));
        l1_.Add(new ItemDef(Carbon, "Carbón vegetal", ItemKind.Material));
        l1_.Add(new ItemDef(BroteLuz, "Brote de luz", ItemKind.Material));
        l1_.Add(new ItemDef(Cuerda, "Cuerda", ItemKind.Material));
        l1_.Add(new ItemDef(Baya, "Bayas", ItemKind.Food));
        l1_.Add(new ItemDef(Hacha, "Hacha de pedernal", ItemKind.Tool));
        l1_.Add(new ItemDef(Antorcha, "Antorcha", ItemKind.Light));
        l1_.Add(new ItemDef(Fogata, "Fogata", ItemKind.Placeable));
        l1_.Add(new ItemDef(Lecho, "Lecho", ItemKind.Placeable));
        l1_.Add(new ItemDef(Cana, "Caña de pesca", ItemKind.Tool));
        l1_.Add(new ItemDef(Trampa, "Trampa", ItemKind.Placeable));
        l1_.Add(new ItemDef(Carne, "Carne cruda", ItemKind.Food));
        l1_.Add(new ItemDef(Cuero, "Cuero", ItemKind.Material));
        l1_.Add(new ItemDef(Hueso, "Hueso", ItemKind.Material));
        l1_.Add(new ItemDef(Pluma, "Pluma", ItemKind.Material));
        l1_.Add(new ItemDef(Concha, "Concha", ItemKind.Material));
        l1_.Add(new ItemDef(Huevo, "Huevo silvestre", ItemKind.Food, stack: 20L));
        l1_.Add(new ItemDef(Olla, "Olla de piedra", ItemKind.Tool, stack: 1L));
        foreach (var it2_ in TreeSeeds.BySpecies)
        {
            var id = it2_.Item1;
            var name = it2_.Item2;
            l1_.Add(new ItemDef(id, name, ItemKind.Material));
        }
        foreach (var f in FishCatalog.All)
        {
            l1_.Add(new ItemDef(f.ItemId, f.Name, ItemKind.Food, stack: 20L));
        }
        l1_.AddAll(BuildingItems.All);
        l1_.AddAll(BuildMaterials.All);
        l1_.AddAll(CombatItems.All);
        l1_.AddAll(FarmItems.All);
        l1_.AddAll(DigItems.All);
        l1_.AddAll(LiquidItems.All);
        l1_.AddAll(MapItems.All);
        l1_.AddAll(MetalItems.All);
        l1_.AddAll(EnergyItems.All);
        l1_.AddAll(BeltItems.All);
        l1_.AddAll(Reins.Items);
        l1_.Add(new ItemDef(Dishes.Harina, "Harina", ItemKind.Material, stack: 30L));
        foreach (var d in Dishes.All)
        {
            l1_.AddAll(DartList<ItemDef>.Of(new ItemDef[]
            {
                new ItemDef(d.Id, d.Name, ItemKind.Food, stack: 10L),
                new ItemDef(d.FineId, $"{d.Name} (fino)", ItemKind.Food, stack: 10L),
                new ItemDef(d.BurntId, $"{d.Name} (quemado)", ItemKind.Food, stack: 10L),
            }));
        }
    });
    /// <summary>Ids reservados (sin fuente aún).</summary>
    public static readonly DartList<string> Reserved = new DartList<string>();
    public static readonly DartMap<string, ItemDef> _byId = D.Build(new DartMap<string, ItemDef>(), l3_ =>
    {
        foreach (var d in All)
        {
            l3_[d.Id] = d;
        }
    });
    [System.ThreadStatic] static DartMap<(long, string), ItemDef> _planetItemsOwn; [System.ThreadStatic] static bool _planetItemsHas;
    public static DartMap<(long, string), ItemDef> _planetItems
    {
        get { if (!_planetItemsHas) { _planetItemsOwn = new DartMap<(long, string), ItemDef>(); _planetItemsHas = true; } return _planetItemsOwn; }
        set { _planetItemsOwn = value; _planetItemsHas = true; }
    }

    /// <summary>
    /// El objeto [id]. Uno desconocido (de una versión más nueva) se trata
    /// como material de a 50, con su id como nombre: no se pierde.
    /// </summary>
    public static ItemDef Of(string id)
    {
        var d = _byId[id] ?? Combat.Domain.ForgedBlade.ItemOf(id) ?? new ItemDef(id, id, ItemKind.Material);
        // El ganado cargado lleva el nombre del planeta (`fauna_por_planeta.md`
        // §6.2): «Tavua (gallina) dormida».
        var codex = PlanetCodex.Active;
        if (codex.IsClassic || (FarmItems.SpeciesOf(id) is null))
        {
            return d;
        }
        var s = FarmAnimals.OfItem(id);
        if (s is null)
        {
            return d;
        }
        return (_planetItems[(codex.Seed, id)] ??= new ItemDef(id, s.SleepingName, d.Kind, stack: d.Stack));
    }

    public static bool IsKnown(string id)
    {
        return _byId.ContainsKey(id) || Combat.Domain.ForgedBlade.Of(id) is not null;
    }
}
