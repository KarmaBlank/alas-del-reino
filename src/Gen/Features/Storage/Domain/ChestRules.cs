// Traducido de features/storage/domain/chest_rules.dart.
#nullable disable
namespace Worldloom.Features.Storage.Domain;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// Nivel y tipo de un cofre (`inventario.md` §6). Dart puro y
/// serializable (`cofres_meta` de `bases.json`).
/// </summary>
public partial class ChestMeta
{
    /// <summary>1–[ChestRules.maxLevel].</summary>
    public long Level;
    /// <summary>El tipo del cofre (null: Auto).</summary>
    public StorageCategory Tag;

    public ChestMeta(long level = 1, StorageCategory tag = null)
    {
        this.Level = level;
        this.Tag = tag;
    }

    public static ChestMeta FromJson(object j)
    {
        if (!(D.IsMap(j)))
        {
            return new ChestMeta();
        }
        long n = ((D.NumOrNull(D.AsMap<object, object>(j)["n"])) is { } t1_ ? D.ToInt(t1_) : default(long?)) ?? 1;
        return new ChestMeta(level: D.Clamp(n, 1L, ChestRules.MaxLevel), tag: StorageCategory.ByName((string)D.AsMap<object, object>(j)["tipo"]));
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l2_ =>
        {
            l2_["n"] = Level;
            if ((Tag is { } t4_ ? t4_.EnumName : default(string)) is { } t3_) l2_["tipo"] = t3_;
        });
    }
}

/// <summary>Las reglas de los cofres (`inventario.md` §6–§7).</summary>
public static partial class ChestRules
{
    public const long MaxLevel = 3;

    /// <summary>Casillas de cada nivel.</summary>
    public static long SlotsAt(long level)
    {
        return ((long)(D.Clamp(level, 1L, MaxLevel) switch
        {
            1 => 24L,
            2 => 36L,
            _ => 48L,
        }));
    }

    /// <summary>Lo que cuesta subir AL nivel [level] (vacío si no se puede).</summary>
    public static DartMap<string, long> CostTo(long level)
    {
        return ((DartMap<string, long>)(level switch
        {
            2 => new DartMap<string, long> { { Items.Madera, 8L }, { Items.Cuerda, 3L }, { Items.Resina, 2L } },
            3 => new DartMap<string, long>
            {
                { Items.Madera, 10L },
                { Items.Piedra, 8L },
                { Items.Cuero, 4L },
                { Items.Cuerda, 4L },
            },
            _ => new DartMap<string, long>(),
        }));
    }

    /// <summary>Si subir al nivel [level] pide una mesa de trabajo en la base.</summary>
    public static bool NeedsWorkbench(long level)
    {
        return level >= 3;
    }

    /// <summary>
    /// Un cofre de [size] casillas con lo de [from] en las mismas casillas
    /// (las nuevas al final). Si se achica (no pasa en el juego), lo que no
    /// entra se junta en las libres; nada se pierde mientras quepa.
    /// </summary>
    public static Inventory Resize(Inventory from, long size)
    {
        var @out = new Inventory(size: size);
        DartList<ItemStack> extra = new DartList<ItemStack>();
        for (long i = 0; i < from.Size; i++)
        {
            var s = from.Slots[i];
            if (s is null)
            {
                continue;
            }
            if (i < size)
            {
                @out.Slots[i] = s;
            }
            else
            {
                extra.Add(s);
            }
        }
        foreach (var s in extra)
        {
            @out.Add(s.Id, s.Count);
        }
        @out.Revision = from.Revision + 1;
        return @out;
    }

    /// <summary>
    /// La categoría con más objetos en [chest] (null si está vacío). Empata
    /// la de menor índice, para que todas las PCs digan lo mismo.
    /// </summary>
    public static StorageCategory Dominant(Inventory chest)
    {
        var n = new DartMap<StorageCategory, long>();
        foreach (var s in chest.Slots)
        {
            if (s is null)
            {
                continue;
            }
            var c = StorageCategory.Of(s.Id);
            n[c] = (n.Get(c) ?? 0) + s.Count;
        }
        StorageCategory best = default;
        foreach (var c in StorageCategory.Values)
        {
            long v = n.Get(c) ?? 0;
            if (v > 0 && ((best is null) || v > n.Get(best).Value))
            {
                best = c;
            }
        }
        return best;
    }

    /// <summary>El nombre que se ve: «Cofre de comida», «Cofre».</summary>
    public static string Title(ChestMeta meta)
    {
        return (meta.Tag is null) ? "Cofre" : $"Cofre de {DartString.ToLowerCase(meta.Tag.Label)}";
    }
}
