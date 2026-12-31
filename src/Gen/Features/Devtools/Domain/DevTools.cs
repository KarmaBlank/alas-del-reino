// Traducido de features/devtools/domain/dev_tools.dart.
#nullable disable
namespace Worldloom.Features.Devtools.Domain;


/// <summary>Las categorías del panel de objetos (`herramientas_dev.md` §2).</summary>
public sealed partial class DevCategory : DartEnum
{
    public static readonly DevCategory All = new("all", 0, "Todo");
    public static readonly DevCategory Tools = new("tools", 1, "Herramientas");
    public static readonly DevCategory Weapons = new("weapons", 2, "Armas");
    public static readonly DevCategory Materials = new("materials", 3, "Materiales");
    public static readonly DevCategory Seeds = new("seeds", 4, "Semillas");
    public static readonly DevCategory Food = new("food", 5, "Comida");
    public static readonly DevCategory Gear = new("gear", 6, "Equipo de criatura");
    public static readonly DevCategory Pieces = new("pieces", 7, "Piezas");

    public static readonly DartList<DevCategory> Values = DartList<DevCategory>.Unmodifiable(new DevCategory[] { All, Tools, Weapons, Materials, Seeds, Food, Gear, Pieces });
    public readonly string Label;

    public DevCategory(string enumName, long enumIndex, string label) : base(enumName, enumIndex)
    {
        this.Label = label;
    }
}

/// <summary>
/// Los filtros de la lista de criaturas (`herramientas_dev.md` §3): se
/// pueden juntar varios y sale la que cumple todos.
/// </summary>
public sealed partial class DevCreatureFilter : DartEnum
{
    public static readonly DevCreatureFilter Rides = new("rides", 0, "Se montan", s => s.Rideable);
    public static readonly DevCreatureFilter Flies = new("flies", 1, "Vuelan", s => s.Plan == BodyPlan.Bird || s.Ways.Flies || s.AirStyle == AirStyle.Fly);
    public static readonly DevCreatureFilter Glides = new("glides", 2, "Alas chicas", s => MountTuning.WeakFlyer(s));
    public static readonly DevCreatureFilter Swims = new("swims", 3, "Nadan", s => s.Aquatic || s.Ways.Water);
    public static readonly DevCreatureFilter Land = new("land", 4, "Terrestres", s => !s.Aquatic && s.LegCount > 0L && s.Plan != BodyPlan.Bird);
    public static readonly DartList<DevCreatureFilter> Values = DartList<DevCreatureFilter>.Unmodifiable(new DevCreatureFilter[] { Rides, Flies, Glides, Swims, Land });
    public readonly string Label;
    public readonly System.Func<SpeciesDef, bool> Has;

    public DevCreatureFilter(string enumName, long enumIndex, string label, System.Func<SpeciesDef, bool> has) : base(enumName, enumIndex)
    {
        this.Label = label;
        this.Has = has;
    }
}

/// <summary>
/// Las herramientas de desarrollo (`herramientas_dev.md`, dueño
/// 2026-12-15, tipo Too Many Items): se prenden en Ajustes y F9 abre el
/// panel. Nada de esto se guarda como trampa: los interruptores viven en
/// memoria y se apagan al cerrar el juego. Lo único que queda son los
/// objetos que te diste.
/// </summary>
public static partial class DevTools
{
    /// <summary>
    /// El ajuste «Herramientas de desarrollo» (`ajustes.json`, apagado por
    /// defecto). Lo pone la vista al arrancar y desde Ajustes.
    /// </summary>
    public static bool Enabled = false;

    /// <summary>Si se puede usar: prendido y no como invitado de una sala.</summary>
    public static bool Available(bool guest)
    {
        return Enabled && (!guest);
    }

    /// <summary>«Sin daño».</summary>
    public static bool NoDamage
    {
        get => Health.Invulnerable;
        set
        {
            Health.Invulnerable = @value;
        }
    }

    /// <summary>«Volar libre».</summary>
    public static bool FreeFly
    {
        get => FlightPhysics.DevFly;
        set
        {
            FlightPhysics.DevFly = @value;
            if (!@value)
            {
                FlightPhysics.DevFlyDown = false;
            }
        }
    }

    /// <summary>«Recetas: todas».</summary>
    public static bool AllRecipes
    {
        get => Crafting.AllUnlocked;
        set
        {
            Crafting.AllUnlocked = @value;
        }
    }

    /// <summary>
    /// Algo de lo de arriba está prendido (o el panel está a mano): el sello
    /// «DEV» del HUD.
    /// </summary>
    public static bool AnyCheat
    {
        get => NoDamage || FreeFly || AllRecipes;
    }

    /// <summary>Apaga todo (al apagar el ajuste o como invitado).</summary>
    public static void Reset()
    {
        NoDamage = false;
        FreeFly = false;
        AllRecipes = false;
    }

    /// <summary>La categoría de [d] en el panel.</summary>
    public static DevCategory CategoryOf(ItemDef d)
    {
        if (GearItems.ById(d.Id) is not null)
        {
            return DevCategory.Gear;
        }
        if (DartString.Contains(d.Id, "semilla"))
        {
            return DevCategory.Seeds;
        }
        if (d.Kind == ItemKind.Food)
        {
            return DevCategory.Food;
        }
        if (!D.Identical(Weapons.Of(d.Id), Weapons.Fists))
        {
            return DevCategory.Weapons;
        }
        if ((d.Kind == ItemKind.Tool) || (d.Kind == ItemKind.Light))
        {
            return DevCategory.Tools;
        }
        if (d.Kind == ItemKind.Placeable)
        {
            return DevCategory.Pieces;
        }
        return DevCategory.Materials;
    }

    /// <summary>
    /// Los objetos que muestra el panel con [query] (nombre o id, sin
    /// importar mayúsculas ni tildes) y [cat].
    /// </summary>
    public static DartList<ItemDef> Items(string query, DevCategory cat)
    {
        var q = Fold(DartString.Trim(query));
        return D.Build(new DartList<ItemDef>(), l1_ =>
        {
            foreach (var d in global::Worldloom.Features.Inventory.Domain.Items.All)
            {
                if (((cat == DevCategory.All) || (CategoryOf(d) == cat)) && (DartString.IsEmpty(q) || DartString.Contains(Fold(d.Name), q) || DartString.Contains(d.Id, q)))
                {
                    l1_.Add(d);
                }
            }
        });
    }

    /// <summary>Las especies que cumplen [query] (nombre o número) y todos los [filters].</summary>
    public static DartList<SpeciesDef> CreatureSearch(IEnumerable<SpeciesDef> all, string query, ICollection<DevCreatureFilter> filters)
    {
        var q = Fold(DartString.Trim(query));
        var found = new DartList<SpeciesDef>();
        foreach (var s in all)
        {
            if (!DartString.IsEmpty(q) && !DartString.Contains(Fold(s.Name), q) && ($"{s.Number}" != q))
            {
                continue;
            }
            if (System.Linq.Enumerable.All(filters, f => f.Has(s)))
            {
                found.Add(s);
            }
        }
        return found;
    }

    /// <summary>Cuánto da un clic: 1, o con Mayús el montón entero.</summary>
    public static long AmountFor(ItemDef d, bool shift)
    {
        return shift ? d.Stack : 1L;
    }

    /// <summary>Minúsculas y sin tildes (para buscar).</summary>
    public static string Fold(string s)
    {
        const string from = "áéíóúüñ";
        const string to = "aeiouun";
        var b = new DartStringBuffer();
        foreach (var c in DartString.Split(DartString.ToLowerCase(s), ""))
        {
            long i = DartString.IndexOf(from, c);
            b.Write((i < 0) ? c : DartString.At(to, i));
        }
        return D.S(b);
    }
}
