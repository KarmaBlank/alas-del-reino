// Traducido de features/storage/domain/quick_deposit.dart.
#nullable disable
namespace Worldloom.Features.Storage.Domain;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// Lo que hará el depósito rápido: cuánto de cada objeto va a cada cofre
/// y qué se queda en la mochila (y por qué categoría).
/// </summary>
public partial class DepositPlan
{
    public readonly DartMap<long, DartMap<string, long>> Moves = new DartMap<long, DartMap<string, long>>();
    public readonly DartMap<string, long> Left = new DartMap<string, long>();

    public bool IsEmpty
    {
        get => Moves.IsEmpty;
    }

    /// <summary>Cuántos objetos se mueven en total.</summary>
    public long Total
    {
        get => Moves.Values.Fold(0L, (long a, DartMap<string, long> m) => a + m.Values.Fold(0L, (long b, long n) => b + n));
    }

    /// <summary>Las categorías que quedaron sin cofre.</summary>
    public DartSet<StorageCategory> Homeless
    {
        get => D.Build(new DartSet<StorageCategory>(), l1_ =>
        {
            foreach (var id in Left.Keys)
            {
                l1_.Add(StorageCategory.Of(id));
            }
        });
    }

    /// <summary>`{"cofre": {objeto: n}}` para el pedido `deposito` (§8).</summary>
    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l2_ =>
        {
            foreach (var e in Moves.Entries)
            {
                l2_[$"{D.L(e.Key)}"] = DartMap<string, long>.Of(((DartMap<string, long>)(object)e.Value));
            }
        });
    }
}

/// <summary>
/// El depósito rápido (`inventario.md` §5). Dart puro: no cambia nada,
/// solo dice adónde va cada cosa; el anfitrión lo aplica.
/// </summary>
public static partial class QuickDeposit
{

    /// <summary>
    /// Qué deja la mochila: casillas 8 en adelante, sin herramientas, luz
    /// ni equipo. `{id: total}` en el orden en que aparecen.
    /// </summary>
    public static DartMap<string, long> Offered(Inventory bag)
    {
        var @out = new DartMap<string, long>();
        for (long i = Inventory.HotbarSize; i < bag.Size; i++)
        {
            var s = bag.Slots[i];
            if ((s is null) || (!StorageCategory.Deposits(s.Id)))
            {
                continue;
            }
            @out[s.Id] = (@out.Get(s.Id) ?? 0) + s.Count;
        }
        return @out;
    }

    /// <summary>Arma el plan para dejar lo de [bag] en [chests] (ya ordenados).</summary>
    public static DepositPlan Plan(Inventory bag, DartList<(long Id, Inventory Inv, ChestMeta Meta)> chests)
    {
        var plan = new DepositPlan();
        // Copias: se simula cuánto cabe a medida que se llenan.
        var sim = D.Build(new DartList<(long Id, Inventory Inv, ChestMeta Meta)>(), l3_ =>
        {
            foreach ((long Id, Inventory Inv, ChestMeta Meta) c in chests)
            {
                l3_.Add((Id: c.Id, Inv: ChestRules.Resize(c.Inv, c.Inv.Size), Meta: c.Meta));
            }
        });
        // La categoría de cada cofre en Auto (la dominante, o la que gana al
        // recibir algo estando vacío).
        var auto = D.Build(new DartMap<long, StorageCategory>(), l4_ =>
        {
            foreach ((long Id, Inventory Inv, ChestMeta Meta) c in sim)
            {
                if (c.Meta.Tag is null)
                {
                    l4_[c.Id] = ChestRules.Dominant(c.Inv);
                }
            }
        });
        long put((long Id, Inventory Inv, ChestMeta Meta) c, string id, long n)
        {
            long room = c.Inv.RoomFor(id);
            long give = (n < room) ? n : room;
            if (give <= 0)
            {
                return 0;
            }
            c.Inv.Add(id, give);
            var m = (plan.Moves[c.Id] ??= new DartMap<string, long>());
            m[id] = (m.Get(id) ?? 0) + give;
            return give;
        }
        foreach (var it5_ in Offered(bag).Entries)
        {
            var id = it5_.Key;
            long total = it5_.Value;
            long left = total;
            var cat = StorageCategory.Of(id);
            // 1. Los que ya lo tienen, el que tiene más primero (empate: el
            // orden de la lista).
            var having = D.Build(new DartList<(long Id, Inventory Inv, ChestMeta Meta)>(), l6_ =>
            {
                foreach ((long Id, Inventory Inv, ChestMeta Meta) c in sim)
                {
                    if (c.Inv.Count(id) > 0)
                    {
                        l6_.Add(c);
                    }
                }
            });
            var order = D.Build(new DartList<long>(), l7_ =>
            {
                for (long i = 0; i < having.Length; i++)
                {
                    l7_.Add(i);
                }
            });
            order.Sort((long a, long b) =>
            {
                long d = D.Compare(having[b].Inv.Count(id), having[a].Inv.Count(id));
                return (d != 0) ? d : D.Compare(a, b);
            });
            foreach (long i in order)
            {
                if (left == 0)
                {
                    break;
                }
                left -= put(having[i], id, left);
            }
            // 2. Los de su tipo.
            foreach ((long Id, Inventory Inv, ChestMeta Meta) c in sim)
            {
                if (left == 0)
                {
                    break;
                }
                if (c.Meta.Tag == cat)
                {
                    left -= put(c, id, left);
                }
            }
            // 3. Los Auto de su categoría.
            foreach ((long Id, Inventory Inv, ChestMeta Meta) c in sim)
            {
                if (left == 0)
                {
                    break;
                }
                if ((c.Meta.Tag is null) && (auto[c.Id] == cat))
                {
                    left -= put(c, id, left);
                }
            }
            // 4. Un Auto vacío: queda de esa categoría.
            foreach ((long Id, Inventory Inv, ChestMeta Meta) c in sim)
            {
                if (left == 0)
                {
                    break;
                }
                if ((c.Meta.Tag is null) && (auto[c.Id] is null) && c.Inv.IsEmpty)
                {
                    auto[c.Id] = cat;
                    left -= put(c, id, left);
                }
            }
            // 5. Lo que sobra se queda en la mochila.
            if (left > 0)
            {
                plan.Left[id] = left;
            }
        }
        return plan;
    }

    /// <summary>El aviso al terminar (zona B, §5).</summary>
    public static string Notice(DepositPlan plan)
    {
        if (plan.IsEmpty && plan.Left.IsEmpty)
        {
            return "No hay nada para depositar";
        }
        DartList<string> parts = new DartList<string>();
        if (!plan.IsEmpty)
        {
            long n = plan.Moves.Length;
            parts.Add($"Depositaste {plan.Total} en {n} {((n == 1) ? "cofre" : "cofres")}");
        }
        if (plan.Left.IsNotEmpty)
        {
            var cats = plan.Homeless.Map((System.Func<StorageCategory, string>)((StorageCategory c) => c.Label)).Join(", ");
            parts.Add($"Quedó en la mochila: {cats} (sin cofre)");
        }
        return parts.Join(" · ");
    }

    /// <summary>Nombre corto de [id] (para la ficha).</summary>
    public static string Name(string id)
    {
        return Items.Of(id).Name;
    }
}
