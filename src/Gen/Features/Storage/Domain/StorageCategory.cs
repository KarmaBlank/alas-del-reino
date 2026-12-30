// Traducido de features/storage/domain/storage_category.dart.
#nullable disable
namespace Worldloom.Features.Storage.Domain;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// Categoría de un objeto para filtrar, ordenar y repartir en cofres
/// (`inventario.md` §2). Cada objeto cae en una sola.
/// </summary>
public sealed partial class StorageCategory : DartEnum
{
    public static readonly StorageCategory Materials = new("materials", 0, "Materiales");
    public static readonly StorageCategory Food = new("food", 1, "Comida");
    public static readonly StorageCategory Tools = new("tools", 2, "Herramientas");
    public static readonly StorageCategory Gear = new("gear", 3, "Equipo");
    public static readonly StorageCategory Building = new("building", 4, "Construcción");

    public static readonly DartList<StorageCategory> Values = DartList<StorageCategory>.Unmodifiable(new StorageCategory[] { Materials, Food, Tools, Gear, Building });
    public static readonly DartSet<string> _gearIds = D.Build(new DartSet<string>(), l1_ =>
    {
        foreach (var d in CombatItems.All)
        {
            if (d.Id != CombatItems.Escama)
            {
                l1_.Add(d.Id);
            }
        }
    });
    public readonly string Label;

    public StorageCategory(string enumName, long enumIndex, string label) : base(enumName, enumIndex)
    {
        this.Label = label;
    }

    /// <summary>La categoría de [id].</summary>
    public static StorageCategory Of(string id)
    {
        if (_gearIds.Contains(id))
        {
            return Gear;
        }
        return ((StorageCategory)(Items.Of(id).Kind switch
        {
            var c2_ when c2_ == ItemKind.Material => Materials,
            var c3_ when c3_ == ItemKind.Food => Food,
            var c4_ when (c4_ == ItemKind.Tool || c4_ == ItemKind.Light) => Tools,
            var c5_ when c5_ == ItemKind.Placeable => Building,
        }));
    }

    /// <summary>
    /// Lo que el depósito rápido deja en los cofres (§5): no herramientas,
    /// luz ni equipo.
    /// </summary>
    public static bool Deposits(string id)
    {
        var c = Of(id);
        return (c != Tools) && (c != Gear);
    }

    public static StorageCategory ByName(string name)
    {
        foreach (var c in Values)
        {
            if (c.EnumName == name)
            {
                return c;
            }
        }
        return null;
    }
}

/// <summary>Las claves de «Ordenar ▼» (`inventario.md` §3).</summary>
public sealed partial class StorageSort : DartEnum
{
    public static readonly StorageSort Type = new("type", 0, "Tipo");
    public static readonly StorageSort Name = new("name", 1, "Nombre");
    public static readonly StorageSort Count = new("count", 2, "Cantidad");

    public static readonly DartList<StorageSort> Values = DartList<StorageSort>.Unmodifiable(new StorageSort[] { Type, Name, Count });
    public readonly string Label;

    public StorageSort(string enumName, long enumIndex, string label) : base(enumName, enumIndex)
    {
        this.Label = label;
    }

    public static StorageSort ByName(string name)
    {
        foreach (var s in Values)
        {
            if (s.EnumName == name)
            {
                return s;
            }
        }
        return Type;
    }
}

/// <summary>Buscador, filtro y orden (Dart puro; la grilla solo dibuja).</summary>
public static partial class StorageQuery
{

    /// <summary>Minúsculas sin tildes (como `foldSearch` de Ecos).</summary>
    public static string Fold(string s)
    {
        const string from = "áéíóúüñ";
        const string to = "aeiouun";
        var b = new DartStringBuffer();
        foreach (var ch in DartString.Split(DartString.ToLowerCase(s), ""))
        {
            long i = DartString.IndexOf(from, ch);
            b.Write((i < 0) ? ch : DartString.At(to, i));
        }
        return D.S(b);
    }

    /// <summary>
    /// Si [id] pasa el [filter] (null: todo) y la búsqueda [query]: todas
    /// las palabras tienen que aparecer en su nombre o su categoría.
    /// </summary>
    public static bool Matches(string id, StorageCategory filter = null, string query = "")
    {
        var cat = StorageCategory.Of(id);
        if ((filter is not null) && (cat != filter))
        {
            return false;
        }
        var words = DartString.Split(Fold(query), new DartRegExp("\\s+")).Where((string w) => DartString.IsNotEmpty(w)).ToList();
        if (words.IsEmpty)
        {
            return true;
        }
        var text = Fold($"{Items.Of(id).Name} {cat.Label} {id}");
        return words.Every(((a0) => DartString.Contains(text, a0)));
    }

    /// <summary>Cuántas casillas de [inv] (desde [from]) hay de cada categoría.</summary>
    public static DartMap<StorageCategory, long> Counts(Inventory inv, long from = 0)
    {
        var @out = new DartMap<StorageCategory, long>();
        for (long i = from; i < inv.Size; i++)
        {
            var s = inv.Slots[i];
            if (s is null)
            {
                continue;
            }
            var c = StorageCategory.Of(s.Id);
            @out[c] = (@out.Get(c) ?? 0) + 1;
        }
        return @out;
    }

    /// <summary>
    /// Compara dos ids para [key], con los totales en [totals] (para
    /// «Cantidad»). Siempre termina en el id: el orden es el mismo en
    /// todas las PCs (`inventario.md` §8).
    /// </summary>
    public static long Compare(string a, string b, StorageSort key, DartMap<string, long> totals)
    {
        long byName()
        {
            long c = string.CompareOrdinal(Fold(Items.Of(a).Name), Fold(Items.Of(b).Name));
            return (c != 0) ? c : string.CompareOrdinal(a, b);
        }
        switch (key)
        {
            case var c6_ when c6_ == StorageSort.Type:
                long c = D.Compare(StorageCategory.Of(a).Index, StorageCategory.Of(b).Index);
                return (c != 0) ? c : byName();
            case var c7_ when c7_ == StorageSort.Name:
                return byName();
            case var c8_ when c8_ == StorageSort.Count:
                long c2 = D.Compare((totals.Get(b) ?? 0), totals.Get(a) ?? 0);
                return (c2 != 0) ? c2 : byName();
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>
    /// Ordena [inv] desde la casilla [from] (0 en un cofre; la barra queda
    /// fuera en la mochila): junta las pilas y las pone en el orden de
    /// [key]. Nada se pierde.
    /// </summary>
    public static void Sort(Inventory inv, StorageSort key, long from = 0)
    {
        var totals = new DartMap<string, long>();
        for (long i = from; i < inv.Size; i++)
        {
            var s = inv.Slots[i];
            if (s is not null)
            {
                totals[s.Id] = (totals.Get(s.Id) ?? 0) + s.Count;
            }
            inv.Slots[i] = null;
        }
        var ids = totals.Keys.ToList();
        ids.Sort((string a, string b) => Compare(a, b, key, totals));
        long k = from;
        foreach (var id in ids)
        {
            long left = totals.Get(id).Value;
            long cap = Items.Of(id).Stack;
            while (left > 0 && k < inv.Size)
            {
                long put = (left < cap) ? left : cap;
                inv.Slots[k++] = new ItemStack(id, put);
                left -= put;
            }
        }
        inv.Revision++;
    }
}
