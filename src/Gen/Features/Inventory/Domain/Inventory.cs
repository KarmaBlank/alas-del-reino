// Traducido de features/inventory/domain/inventory.dart.
#nullable disable
namespace Worldloom.Features.Inventory.Domain;


/// <summary>Una pila de objetos en una casilla.</summary>
public partial class ItemStack
{
    public readonly string Id;
    public readonly long Count;

    public ItemStack(string id, long count)
    {
        this.Id = id;
        this.Count = count;
    }

    public ItemDef Def
    {
        get => Items.Of(Id);
    }

    public ItemStack WithCount(long n)
    {
        return new ItemStack(Id, n);
    }

    public override bool Equals(object other)
    {
        return (other is ItemStack) && (((ItemStack)other).Id == Id) && (((ItemStack)other).Count == Count);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(Id, Count));
    }

    public override string ToString()
    {
        return $"{Id}×{Count}";
    }

    public static bool operator ==(ItemStack a, ItemStack b) => D.Eq(a, b);
    public static bool operator !=(ItemStack a, ItemStack b) => !D.Eq(a, b);
}

/// <summary>
/// El inventario del jugador (`recursos.md` §4.2): [size] casillas y la
/// fila de arriba ([hotbarSize]) es la barra. Sin peso; las herramientas
/// no se gastan. Dart puro: se prueba solo y se guarda como JSON.
/// </summary>
public partial class Inventory
{
    public const long HotbarSize = 8;
    public readonly long Size;
    public readonly DartList<ItemStack> Slots;
    /// <summary>Sube cada vez que algo cambia (la UI se rearma solo entonces).</summary>
    public long Revision = 0;
    /// <summary>
    /// Entró [n] de [id] por [add] (para los avisos de botín,
    /// `recursos.md` §8.2). Mover dentro de la mochila no avisa.
    /// </summary>
    public System.Action<string, long> OnGained;

    public Inventory(long size = 40)
    {
        this.Size = size;
        this.Slots = DartList<ItemStack>.Filled(size, null);
    }

    public bool IsEmpty
    {
        get => Slots.Every((ItemStack s) => s is null);
    }

    /// <summary>Cuántos [id] hay en total.</summary>
    public long Count(string id)
    {
        long n = 0;
        foreach (var s in Slots)
        {
            if ((s is not null) && (s.Id == id))
            {
                n += s.Count;
            }
        }
        return n;
    }

    /// <summary>Cuántos [id] caben todavía.</summary>
    public long RoomFor(string id)
    {
        long cap = Items.Of(id).Stack;
        long n = 0;
        foreach (var s in Slots)
        {
            if (s is null)
            {
                n += cap;
            }
            else if (s.Id == id)
            {
                n += cap - s.Count;
            }
        }
        return n;
    }

    /// <summary>
    /// Suma [n] de [id] con la regla de §4.2: primero a pilas que ya
    /// existen (la barra primero), después las herramientas y la luz a la
    /// barra, después a la mochila. Devuelve lo que **no** cupo (queda en
    /// el suelo).
    /// </summary>
    public long Add(string id, long n)
    {
        if (n <= 0)
        {
            return 0;
        }
        var def = Items.Of(id);
        long left = n;
        for (long i = 0; i < Size && left > 0; i++)
        {
            var s = Slots[i];
            if ((s is null) || (s.Id != id) || s.Count >= def.Stack)
            {
                continue;
            }
            long put = D.Clamp((def.Stack - s.Count), 0L, left);
            Slots[i] = s.WithCount(s.Count + put);
            left -= put;
        }
        bool toBar = (def.Kind == ItemKind.Tool) || (def.Kind == ItemKind.Light);
        DartList<long> order = toBar ? D.Build(new DartList<long>(), l1_ =>
        {
            for (long i = 0; i < Size; i++)
            {
                l1_.Add(i);
            }
        }) : D.Build(new DartList<long>(), l2_ =>
        {
            for (long i = HotbarSize; i < Size; i++)
            {
                l2_.Add(i);
            }
            for (long i = 0; i < HotbarSize; i++)
            {
                l2_.Add(i);
            }
        });
        foreach (long i in order)
        {
            if (left <= 0)
            {
                break;
            }
            if (Slots[i] is not null)
            {
                continue;
            }
            long put = (left < def.Stack) ? left : def.Stack;
            Slots[i] = new ItemStack(id, put);
            left -= put;
        }
        if (left != n)
        {
            Revision++;
            if (OnGained is { } t3_) t3_(id, n - left);
        }
        return left;
    }

    /// <summary>
    /// Quita [n] de [id] (de la mochila primero, para no vaciar la barra).
    /// Devuelve si había suficientes; si no, no quita nada.
    /// </summary>
    public bool Remove(string id, long n)
    {
        if (n <= 0)
        {
            return true;
        }
        if (Count(id) < n)
        {
            return false;
        }
        long left = n;
        var order = D.Build(new DartList<long>(), l4_ =>
        {
            for (long i = Size - 1; i >= HotbarSize; i--)
            {
                l4_.Add(i);
            }
            for (long i = HotbarSize - 1; i >= 0; i--)
            {
                l4_.Add(i);
            }
        });
        foreach (long i in order)
        {
            var s = Slots[i];
            if ((s is null) || (s.Id != id))
            {
                continue;
            }
            long take = (s.Count < left) ? s.Count : left;
            Slots[i] = ((s.Count - take) == 0) ? (ItemStack)(null) : (ItemStack)(s.WithCount(s.Count - take));
            left -= take;
            if (left == 0)
            {
                break;
            }
        }
        Revision++;
        return true;
    }

    /// <summary>
    /// Mueve la casilla [from] a [to]: junta si es lo mismo, si no cambia
    /// de lugar.
    /// </summary>
    public void Move(long from, long to)
    {
        if (from == to)
        {
            return;
        }
        var a = Slots[from];
        if (a is null)
        {
            return;
        }
        var b = Slots[to];
        if ((b is not null) && (b.Id == a.Id))
        {
            long cap = a.Def.Stack;
            long put = D.Clamp((cap - b.Count), 0L, a.Count);
            Slots[to] = b.WithCount(b.Count + put);
            Slots[from] = ((a.Count - put) == 0) ? (ItemStack)(null) : (ItemStack)(a.WithCount(a.Count - put));
        }
        else
        {
            Slots[to] = a;
            Slots[from] = b;
        }
        Revision++;
    }

    /// <summary>
    /// Lleva [id] a la barra (`tutorial_combate.md` §5: el armero te lo
    /// deja a mano). Si ya está en la barra, esa casilla. Si no, a la
    /// primera casilla vacía de la barra; con la barra llena, cambia de
    /// lugar con la casilla de la barra que diga [swapWith] (lo que había
    /// ahí va a la mochila, a donde estaba [id]). Devuelve la casilla de la
    /// barra, o null si no hay [id].
    /// </summary>
    public long? BringToBar(string id, System.Func<long> swapWith)
    {
        for (long i = 0; i < HotbarSize; i++)
        {
            if ((Slots[i] is { } t5_ ? t5_.Id : default(string)) == id)
            {
                return i;
            }
        }
        long from = Slots.IndexWhere((ItemStack s) => (s is { } t6_ ? t6_.Id : default(string)) == id);
        if (from < 0)
        {
            return null;
        }
        long to = -1;
        for (long i = 0; i < HotbarSize; i++)
        {
            if (Slots[i] is null)
            {
                to = i;
                break;
            }
        }
        if (to < 0)
        {
            to = D.Clamp(swapWith(), 0L, HotbarSize - 1);
        }
        var a = Slots[from];
        var b = Slots[to];
        Slots[to] = a;
        Slots[from] = b;
        Revision++;
        return to;
    }

    /// <summary>
    /// Parte la pila [i] a la mitad hacia la primera casilla libre de la
    /// mochila (o de la barra). Devuelve dónde quedó la mitad, o null.
    /// </summary>
    public long? Split(long i)
    {
        var s = Slots[i];
        if ((s is null) || s.Count < 2)
        {
            return null;
        }
        long? free = _firstFree(preferBag: true);
        if (free is null)
        {
            return null;
        }
        long half = D.DivInt(s.Count, 2);
        Slots[i] = s.WithCount(s.Count - half);
        Slots[free.Value] = s.WithCount(half);
        Revision++;
        return free.Value;
    }

    /// <summary>Mayús + clic: de la barra a la mochila o al revés.</summary>
    public void QuickMove(long i)
    {
        var s = Slots[i];
        if (s is null)
        {
            return;
        }
        bool inBar = i < HotbarSize;
        DartList<long> range = inBar ? D.Build(new DartList<long>(), l7_ =>
        {
            for (long k = HotbarSize; k < Size; k++)
            {
                l7_.Add(k);
            }
        }) : D.Build(new DartList<long>(), l8_ =>
        {
            for (long k = 0; k < HotbarSize; k++)
            {
                l8_.Add(k);
            }
        });
        long left = s.Count;
        foreach (long k in range)
        {
            var t = Slots[k];
            if ((t is not null) && (t.Id == s.Id) && t.Count < s.Def.Stack)
            {
                long put = D.Clamp((s.Def.Stack - t.Count), 0L, left);
                Slots[k] = t.WithCount(t.Count + put);
                left -= put;
                if (left == 0)
                {
                    break;
                }
            }
        }
        if (left > 0)
        {
            foreach (long k in range)
            {
                if (Slots[k] is null)
                {
                    Slots[k] = s.WithCount(left);
                    left = 0L;
                    break;
                }
            }
        }
        Slots[i] = (left == 0) ? (ItemStack)(null) : (ItemStack)(s.WithCount(left));
        Revision++;
    }

    /// <summary>Quita la casilla [i] entera (para tirarla al suelo).</summary>
    public ItemStack TakeSlot(long i)
    {
        var s = Slots[i];
        if (s is null)
        {
            return null;
        }
        Slots[i] = null;
        Revision++;
        return s;
    }

    /// <summary>Ordena la mochila (no la barra): por tipo y por id, juntando pilas.</summary>
    public void Sort()
    {
        var totals = new DartMap<string, long>();
        for (long i = HotbarSize; i < Size; i++)
        {
            var s = Slots[i];
            if (s is not null)
            {
                totals[s.Id] = (totals.Get(s.Id) ?? 0) + s.Count;
            }
            Slots[i] = null;
        }
        var ids = totals.Keys.ToList();
        ids.Sort((string a, string b) =>
        {
            long ka = Items.Of(a).Kind.Index;
            long kb = Items.Of(b).Kind.Index;
            return (ka != kb) ? D.Compare(ka, kb) : string.CompareOrdinal(a, b);
        });
        long k = HotbarSize;
        foreach (var id in ids)
        {
            long left = totals.Get(id).Value;
            long cap = Items.Of(id).Stack;
            while (left > 0 && k < Size)
            {
                long put = (left < cap) ? left : cap;
                Slots[k++] = new ItemStack(id, put);
                left -= put;
            }
        }
        Revision++;
    }

    public long? _firstFree(bool preferBag = false)
    {
        DartList<long> order = preferBag ? D.Build(new DartList<long>(), l9_ =>
        {
            for (long i = HotbarSize; i < Size; i++)
            {
                l9_.Add(i);
            }
            for (long i = 0; i < HotbarSize; i++)
            {
                l9_.Add(i);
            }
        }) : D.Build(new DartList<long>(), l10_ =>
        {
            for (long i = 0; i < Size; i++)
            {
                l10_.Add(i);
            }
        });
        foreach (long i in order)
        {
            if (Slots[i] is null)
            {
                return i;
            }
        }
        return null;
    }

    /// <summary>`[[casilla, id, cantidad], …]`. Un id desconocido se conserva.</summary>
    public DartList<object> ToJson()
    {
        return D.Build(new DartList<object>(), l11_ =>
        {
            for (long i = 0; i < Size; i++)
            {
                if (Slots[i] is var s12_ && s12_ is { } t13_ && t13_ is var s)
                {
                    l11_.Add(DartList<object>.Of(new object[] { i, s.Id, s.Count }));
                }
            }
        });
    }

    public void LoadJson(object data)
    {
        for (long i = 0; i < Size; i++)
        {
            Slots[i] = null;
        }
        if (!(D.IsList(data)))
        {
            return;
        }
        foreach (var e in D.AsList<object>(data))
        {
            if ((!(D.IsList(e))) || D.AsList<object>(e).Length < 3)
            {
                continue;
            }
            var i = D.AsList<object>(e)[0];
            var id = D.AsList<object>(e)[1];
            var n = D.AsList<object>(e)[2];
            if ((!(D.IsNum(i))) || (!(id is string)) || (!(D.IsNum(n))))
            {
                continue;
            }
            long k = D.ToInt(D.Num(i));
            if (k < 0 || k >= Size || D.Num(n) <= 0L)
            {
                continue;
            }
            Slots[k] = new ItemStack(((string)id), D.ToInt(D.Num(n)));
        }
        Revision++;
    }
}
