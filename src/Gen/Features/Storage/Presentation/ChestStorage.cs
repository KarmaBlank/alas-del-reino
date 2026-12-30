// Traducido de features/storage/presentation/chest_storage.dart.
#nullable disable
namespace Worldloom.Features.Storage.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Lo que el panel de cofres necesita de la construcción (lo implementa
/// `BuildingController`). Así la UI de cofres no depende de su interior.
/// </summary>
public interface ChestHost
{

    BuildState State { get; }

    global::Worldloom.Features.Inventory.Domain.Inventory Inventory { get; }

    /// <summary>Dónde está el jugador (mundo).</summary>
    Vector3 PlayerPos { get; }

    /// <summary>El cofre abierto (null: ninguno o las alforjas).</summary>
    long? OpenChestId { get; set; }

    /// <summary>Manda un pedido al anfitrión (`construccion.md` §12).</summary>
    void SendRequest(DartMap<string, object> req);

    /// <summary>Pasa la casilla [i] del cofre a la mochila, o de la mochila al cofre.</summary>
    void TakeFromChest(long i);

    void PutInChest(long i);

    /// <summary>Aviso corto (zona B).</summary>
    void Say(string text);

    /// <summary>Ordena la mochila (sin la barra) con [key] y la guarda.</summary>
    void SortBag(StorageSort key);
}

/// <summary>
/// El estado del panel de cofres (`inventario.md` §4): lado con foco,
/// casilla con foco, filtros y las acciones (depositar, mejorar, tipo,
/// ordenar). Vive con la construcción; la vista solo dibuja.
/// </summary>
public partial class ChestStorage
{
    /// <summary>Radio del depósito rápido (§5): un almacén.</summary>
    public const double DepositRange = 6.0;
    public readonly ChestHost Host;
    /// <summary>0: el cofre; 1: la mochila.</summary>
    public long Side = 0;
    public long Focus = 0;
    public long? Hover;
    public readonly StorageFilter ChestFilter = new StorageFilter();
    public readonly StorageFilter BagFilter = new StorageFilter();
    /// <summary>Sube con cada cambio de foco o lado (la vista se rearma).</summary>
    public readonly ValueNotifier<long> Tick = new ValueNotifier<long>(0L);

    public ChestStorage(ChestHost host)
    {
        this.Host = host;
    }

    public void _bump()
    {
        Tick.Value++;
    }

    public long? ChestId
    {
        get => Host.OpenChestId;
    }

    public Inventory Chest
    {
        get => (ChestId is null) ? (Inventory)(null) : (Inventory)(Host.State.Chests.GetN(ChestId));
    }

    public ChestMeta Meta
    {
        get => Host.State.MetaOf(ChestId ?? (-1));
    }

    public StorageFilter Filter
    {
        get => (Side == 0) ? ChestFilter : BagFilter;
    }

    /// <summary>La pila del cofre abierto, de abajo arriba (§7).</summary>
    public DartList<long> Stack
    {
        get
        {
            long? id = ChestId;
            PieceRecord p = (id is null) ? (PieceRecord)(null) : (PieceRecord)(Host.State.Pieces[id.Value]);
            if (p is null)
            {
                return new DartList<long>();
            }
            return D.Build(new DartList<long>(), l1_ =>
            {
                foreach ((double H, long Id, double X, double Yaw, double Z) c in ChestStacks.ColumnOf(id.Value, Host.State.PlacedChestsOf(p.Base), radius: p.Def.Radius))
                {
                    l1_.Add(c.Id);
                }
            });
        }
    }

    /// <summary>Nombre de la pestaña [i] de una pila de [n].</summary>
    public static string StackLabel(long i, long n)
    {
        if (n <= 1)
        {
            return "Cofre";
        }
        if (i == 0)
        {
            return "Abajo";
        }
        if (i == (n - 1))
        {
            return "Arriba";
        }
        return (n == 3) ? "Medio" : $"Medio {i}";
    }

    /// <summary>Abre el cofre [i] de la pila (1–4 en el teclado).</summary>
    public void OpenStack(long i)
    {
        var s = Stack;
        if (i < 0 || i >= s.Length)
        {
            return;
        }
        Host.OpenChestId = s[i];
        Focus = 0L;
        _bump();
    }

    /// <summary>Al abrir un cofre: foco arriba a la izquierda del cofre.</summary>
    public void Opened()
    {
        Side = 0L;
        Focus = 0L;
        Hover = null;
        _bump();
    }

    // ── Teclado (§4) ──
    public long _from
    {
        get => (Side == 0) ? 0L : Inventory.HotbarSize;
    }

    public long _cols
    {
        get => 8;
    }

    /// <summary>
    /// Las casillas del lado con foco en el orden en que se ven (con
    /// filtro, solo las que coinciden).
    /// </summary>
    public DartList<long> _visible
    {
        get
        {
            Inventory inv = (Side == 0) ? Chest : Host.Inventory;
            return (inv is null) ? new DartList<long>() : Filter.Order(inv, from: _from);
        }
    }

    /// <summary>Flechas: se mueve por lo que se ve; por el borde pasa al otro lado.</summary>
    public void Move(long dx, long dy)
    {
        var order = _visible;
        long p = order.IndexOf(Focus);
        if (p < 0)
        {
            p = 0L;
        }
        long col = D.Mod(p, _cols);
        if (dx != 0)
        {
            long c = col + dx;
            if ((c < 0 && (Side == 1)) || (c >= _cols && (Side == 0)))
            {
                SwitchSide();
                return;
            }
            p += dx;
        }
        p += dy * _cols;
        if (order.IsEmpty)
        {
            return;
        }
        Focus = order[D.Clamp(p, 0L, order.Length - 1)];
        _bump();
    }

    public void SwitchSide()
    {
        Side = 1 - Side;
        var order = _visible;
        Focus = order.IsEmpty ? _from : D.L(order.First);
        _bump();
    }

    /// <summary>Enter: pasa la pila con foco al otro lado.</summary>
    public void Transfer()
    {
        if (Side == 0)
        {
            Host.TakeFromChest(Focus);
        }
        else
        {
            Host.PutInChest(Focus);
        }
        _bump();
    }

    /// <summary>Clic en la grilla del cofre.</summary>
    public void TapChest(long i)
    {
        Side = 0L;
        Focus = i;
        Host.TakeFromChest(i);
        _bump();
    }

    /// <summary>Clic en la grilla de la mochila.</summary>
    public void TapBag(long i)
    {
        Side = 1L;
        Focus = i;
        Host.PutInChest(i);
        _bump();
    }

    /// <summary>T: toma del cofre todo lo que pasa el filtro.</summary>
    public void TakeFiltered()
    {
        var c = Chest;
        if (c is null)
        {
            return;
        }
        for (long i = 0; i < c.Size; i++)
        {
            var s = c.Slots[i];
            if ((s is not null) && ChestFilter.Shows(s.Id))
            {
                Host.TakeFromChest(i);
            }
        }
        _bump();
    }

    /// <summary>R: ordena el lado con foco con el orden elegido.</summary>
    public void Sort(StorageSort key = null)
    {
        var k = key ?? Filter.Sort;
        Filter.Sort = k;
        if (Side == 0)
        {
            long? id = ChestId;
            if (id is not null)
            {
                Host.SendRequest(new DartMap<string, object> { { "k", "cofre_orden" }, { "c", id.Value }, { "o", k.EnumName } });
            }
        }
        else
        {
            Host.SortBag(k);
        }
        _bump();
    }

    /// <summary>R repetida: la siguiente clave de orden.</summary>
    public void CycleSort()
    {
        Sort(StorageSort.Values[D.Mod((Filter.Sort.Index + 1), StorageSort.Values.Length)]);
    }

    /// <summary>El tipo del cofre abierto (§6.2; null: Auto).</summary>
    public void SetTag(StorageCategory tag)
    {
        long? id = ChestId;
        if (id is null)
        {
            return;
        }
        Host.SendRequest(new DartMap<string, object>
        {
            { "k", "cofre_tipo" },
            { "c", id.Value },
            { "tipo", (tag is { } t2_ ? t2_.EnumName : default(string)) },
        });
        _bump();
    }

    /// <summary>El tipo siguiente (Auto → Materiales → … → Auto).</summary>
    public void CycleTag()
    {
        var all = StorageCategory.Values;
        var t = Meta.Tag;
        long n = (t is null) ? 0L : all.IndexOf(t) + 1;
        SetTag((n >= all.Length) ? (StorageCategory)(null) : (StorageCategory)(all[n]));
    }

    /// <summary>
    /// Lo que falta para subir el cofre abierto (vacío: alcanza), o null si
    /// ya está al máximo.
    /// </summary>
    public DartMap<string, long> UpgradeMissing
    {
        get
        {
            long next = Meta.Level + 1;
            if (next > ChestRules.MaxLevel)
            {
                return null;
            }
            long? id = ChestId;
            PieceRecord p = (id is null) ? (PieceRecord)(null) : (PieceRecord)(Host.State.Pieces[id.Value]);
            if (p is null)
            {
                return null;
            }
            (DartMap<long, DartMap<string, long>> Chests, DartMap<string, long> Inv)? plan = BuildState.PlanPayment(ChestRules.CostTo(next), Host.Inventory, Host.State.ChestsOf(p.Base));
            if (plan is not null)
            {
                return new DartMap<string, long>();
            }
            var @out = new DartMap<string, long>();
            foreach (var e in ChestRules.CostTo(next).Entries)
            {
                long have = Host.State.Available(((string)(object)e.Key), Host.Inventory, p.Base);
                if (have < D.L(e.Value))
                {
                    @out[((string)(object)e.Key)] = D.L(e.Value) - have;
                }
            }
            return @out;
        }
    }

    /// <summary>Si falta la mesa para el nivel siguiente.</summary>
    public bool NeedsWorkbench
    {
        get
        {
            long? id = ChestId;
            PieceRecord p = (id is null) ? (PieceRecord)(null) : (PieceRecord)(Host.State.Pieces[id.Value]);
            if (p is null)
            {
                return false;
            }
            return ChestRules.NeedsWorkbench(Meta.Level + 1) && (!Host.State.HasUse(p.Base, PieceUse.Workbench));
        }
    }

    /// <summary>U: sube el cofre abierto un nivel.</summary>
    public void Upgrade()
    {
        long? id = ChestId;
        PieceRecord p = (id is null) ? (PieceRecord)(null) : (PieceRecord)(Host.State.Pieces[id.Value]);
        if (p is null)
        {
            return;
        }
        long next = Meta.Level + 1;
        if (next > ChestRules.MaxLevel)
        {
            Host.Say("El cofre ya está al máximo");
            return;
        }
        if (NeedsWorkbench)
        {
            Host.Say("Para el nivel 3: una mesa de trabajo en la base");
            return;
        }
        (DartMap<long, DartMap<string, long>> Chests, DartMap<string, long> Inv)? plan = BuildState.PlanPayment(ChestRules.CostTo(next), Host.Inventory, Host.State.ChestsOf(p.Base));
        if (plan is null)
        {
            Host.Say("Faltan materiales para mejorar el cofre");
            return;
        }
        Host.SendRequest(new DartMap<string, object>
        {
            { "k", "cofre_nivel" },
            { "c", id },
            { "n", next },
            { "inv", plan.Value.Inv },
            { "cofres", D.Build(new DartMap<string, DartMap<string, long>>(), l3_ =>
            {
                foreach (var e in plan.Value.Chests.Entries)
                {
                    l3_[$"{D.L(e.Key)}"] = ((DartMap<string, long>)(object)e.Value);
                }
            }) },
        });
        _bump();
    }

    /// <summary>
    /// Los cofres de la base a ≤ [depositRange] del jugador, del más
    /// cercano al más lejano; en una pila, de abajo arriba.
    /// </summary>
    public DartList<(long Id, Inventory Inv, ChestMeta Meta)> NearbyChests()
    {
        var pos = Host.PlayerPos;
        var @base = Host.State.BaseAt(pos, extra: 2.0);
        if (@base is null)
        {
            return new DartList<(long Id, Inventory Inv, ChestMeta Meta)>();
        }
        var placed = Host.State.PlacedChestsOf(@base.Id);
        var def = Pieces.Of(Pieces.Cofre);
        var cols = ChestStacks.Columns(placed, radius: def.Radius);
        DartList<(double, DartList<(double H, long Id, double X, double Yaw, double Z)>)> near = new DartList<(double, DartList<(double H, long Id, double X, double Yaw, double Z)>)>();
        foreach (var col in cols)
        {
            (double H, long Id, double X, double Yaw, double Z) b = (((double H, long Id, double X, double Yaw, double Z))(object)col.First);
            double d = @base.Frame.ToWorld(b.X, b.Z, b.H).DistanceTo(pos);
            if (d <= DepositRange)
            {
                near.Add((d, col));
            }
        }
        near.Sort(((double, DartList<(double H, long Id, double X, double Yaw, double Z)>) a, (double, DartList<(double H, long Id, double X, double Yaw, double Z)>) b) => D.Compare(a.Item1, b.Item1));
        return D.Build(new DartList<(long Id, Inventory Inv, ChestMeta Meta)>(), l4_ =>
        {
            foreach (var it5_ in near)
            {
                var col = it5_.Item2;
                foreach ((double H, long Id, double X, double Yaw, double Z) c in col)
                {
                    if (Host.State.Chests[c.Id] is var s6_ && s6_ is { } t7_ && t7_ is var inv)
                    {
                        l4_.Add((Id: c.Id, Inv: inv, Meta: Host.State.MetaOf(c.Id)));
                    }
                }
            }
        });
    }

    /// <summary>K: deja la mochila en los cofres cercanos. Devuelve el plan.</summary>
    public DepositPlan Deposit()
    {
        var plan = QuickDeposit.Plan(Host.Inventory, NearbyChests());
        if (!plan.IsEmpty)
        {
            Host.SendRequest(new DartMap<string, object> { { "k", "deposito" }, { "d", plan.ToJson() } });
        }
        Host.Say(QuickDeposit.Notice(plan));
        _bump();
        return plan;
    }

    /// <summary>Ocupación «18 / 36».</summary>
    public string Usage
    {
        get
        {
            var c = Chest;
            if (c is null)
            {
                return "";
            }
            long used = c.Slots.Where((ItemStack s) => s is not null).Length;
            return $"{used} / {c.Size}";
        }
    }

    public void Dispose()
    {
        ChestFilter.Dispose();
        BagFilter.Dispose();
        Tick.Dispose();
    }
}
