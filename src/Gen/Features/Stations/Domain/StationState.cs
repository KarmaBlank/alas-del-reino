// Traducido de features/stations/domain/station_state.dart.
#nullable disable
namespace Worldloom.Features.Stations.Domain;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>Números y tablas de las estaciones (`estaciones.md`).</summary>
public static partial class StationRules
{
    /// <summary>E abre el panel a menos de esto (u).</summary>
    public const double Reach = 1.6;
    /// <summary>La barra de progreso sobre la estación se ve a menos de esto (u).</summary>
    public const double BarReach = 6.0;
    /// <summary>Pedidos por estación y unidades por pedido.</summary>
    public const long MaxOrders = 8;
    /// <summary>Pedidos por estación y unidades por pedido.</summary>
    public const long MaxPerOrder = 20;
    /// <summary>Lo que vale quien atiende: un viajero y una ayudante (§4).</summary>
    public const double PlayerSpeed = 1.0;
    /// <summary>Lo que vale quien atiende: un viajero y una ayudante (§4).</summary>
    public const double HelperSpeed = 0.75;
    /// <summary>Lo que vale quien atiende: un viajero y una ayudante (§4).</summary>
    public const double MaxSpeed = 2.0;
    /// <summary>La pieza de cada estación (`construccion.md` §7, `estaciones.md` §1).</summary>
    public static readonly DartMap<StationOfRecipes, string> PieceOf = new DartMap<StationOfRecipes, string>
    {
        { StationOfRecipes.Workbench, "mesa_trabajo" },
        { StationOfRecipes.Kiln, "horno" },
        { StationOfRecipes.Mason, "mesa_cantero" },
        { StationOfRecipes.Loom, "telar" },
        { StationOfRecipes.Anvil, "yunque" },
        { StationOfRecipes.Woodpile, "lenera" },
    };
    public static readonly DartMap<string, StationOfRecipes> _byPiece = D.Build(new DartMap<string, StationOfRecipes>(), l1_ =>
    {
        foreach (var e in PieceOf.Entries)
        {
            l1_[((string)(object)e.Value)] = ((StationOfRecipes)(object)e.Key);
        }
    });
    /// <summary>Lo que se mantiene en un pedido permanente, por omisión (§4).</summary>
    public const long DefaultKeep = 20;

    /// <summary>La estación que es la pieza [type], o null.</summary>
    public static StationOfRecipes OfPiece(string type)
    {
        return _byPiece[type];
    }

    /// <summary>Segundos por unidad de cada estación cuando la receta no dice.</summary>
    public static double DefaultSeconds(StationOfRecipes s)
    {
        return ((double)(s switch
        {
            var c2_ when c2_ == StationOfRecipes.Workbench => 6.0,
            var c3_ when c3_ == StationOfRecipes.Kiln => 8.0,
            var c4_ when c4_ == StationOfRecipes.Loom => 6.0,
            var c5_ when c5_ == StationOfRecipes.Anvil => 10.0,
            var c6_ when c6_ == StationOfRecipes.Mason => 4.0,
            var c7_ when c7_ == StationOfRecipes.Woodpile => 15.0,
            var c8_ when (c8_ == StationOfRecipes.Hand || c8_ == StationOfRecipes.Campfire) => 0.0,
        }));
    }

    public static double SecondsOf(Recipe r)
    {
        return r.Seconds ?? DefaultSeconds(r.Station);
    }

    /// <summary>Las recetas de [s], en el orden del catálogo.</summary>
    public static DartList<Recipe> RecipesOf(StationOfRecipes s)
    {
        return D.Build(new DartList<Recipe>(), l9_ =>
        {
            foreach (var r in Recipes.All)
            {
                if (r.Station == s)
                {
                    l9_.Add(r);
                }
            }
        });
    }

    public static string NameOf(StationOfRecipes s)
    {
        return ((string)(s switch
        {
            var c10_ when c10_ == StationOfRecipes.Workbench => "Mesa de trabajo",
            var c11_ when c11_ == StationOfRecipes.Kiln => "Horno",
            var c12_ when c12_ == StationOfRecipes.Mason => "Mesa de cantero",
            var c13_ when c13_ == StationOfRecipes.Loom => "Telar",
            var c14_ when c14_ == StationOfRecipes.Anvil => "Yunque",
            var c15_ when c15_ == StationOfRecipes.Woodpile => "Leñera",
            var c16_ when c16_ == StationOfRecipes.Campfire => "Fogata",
            var c17_ when c17_ == StationOfRecipes.Hand => "A mano",
        }));
    }

    /// <summary>
    /// Una ayudante se anota como `c:&lt;semilla&gt;` (criatura) o `h:&lt;id&gt;`
    /// (gente, `granja.md` §9.7); lo demás es un viajero.
    /// </summary>
    public static bool IsHelper(string worker)
    {
        return DartString.StartsWith(worker, "c:") || DartString.StartsWith(worker, "h:");
    }

    public static double SpeedOf(string worker)
    {
        return IsHelper(worker) ? HelperSpeed : PlayerSpeed;
    }

    /// <summary>Gente contratada (`h:&lt;id&gt;`, `granja.md` §9.4).</summary>
    public static bool IsPerson(string worker)
    {
        return DartString.StartsWith(worker, "h:");
    }
}

/// <summary>
/// El puesto y su logística agnóstica (`progresion_y_automatizacion.md`
/// §4.2): quien trabaja una estación solo conoce lo que tiene al lado.
/// </summary>
public static partial class PostRules
{
    /// <summary>Los cofres a ≤ esto de la estación son «los de al lado» (u).</summary>
    public const double Reach = 8.0;
    /// <summary>
    /// Unidades que leña la gente con un hacha antes de gastarla (§4.1: se
    /// gasta despacio).
    /// </summary>
    public const long AxeUses = 40;
    /// <summary>
    /// Calor por segundo que da la llama de una criatura de fuego que
    /// atiende un horno (§4.1: combustible lento, una madera cada 30 s).
    /// </summary>
    public const double FlameHeat = 0.03333333333333333;

    /// <summary>
    /// Los cofres de la estación [id]: los de al lado (≤ [reach]), del más
    /// cercano al más lejano; si no tiene ninguno al lado, los de la base
    /// del más viejo al más nuevo (lo de antes).
    /// </summary>
    public static DartList<(long, Inventory)> ChestsFor(BuildState build, long id)
    {
        var p = build.Pieces[id];
        if (p is null)
        {
            build.NearChests.RemoveOrNull(id);
            return new DartList<(long, Inventory)>();
        }
        // Cuáles son solo cambia si cambian las piezas de la obra.
        long rev = build.Pieces.RevOf(p.Base);
        if (build.NearChests.Get(id) is var s18_ && s18_ is { } t19_ && t19_.Item1 is var r && t19_.Item2 is var ids && (r == rev))
        {
            return D.Build(new DartList<(long, Inventory)>(), l20_ =>
            {
                foreach (long cid in ids)
                {
                    if (build.Chests[cid] is var s21_ && s21_ is { } t22_ && t22_ is var c)
                    {
                        l20_.Add((cid, c));
                    }
                }
            });
        }
        var @out = _chestsFor(build, p, id);
        build.NearChests[id] = (rev, D.Build(new DartList<long>(), l23_ =>
        {
            foreach (var it24_ in @out)
            {
                long cid = it24_.Item1;
                l23_.Add(cid);
            }
        }));
        return @out;
    }

    public static DartList<(long, Inventory)> _chestsFor(BuildState build, PieceRecord p, long id)
    {
        var all = build.ChestsOf(p.Base);
        var at = StationState.PositionOf(build, id);
        if (at is null)
        {
            return all;
        }
        DartList<(long, Inventory, double)> near = new DartList<(long, Inventory, double)>();
        foreach (var it25_ in all)
        {
            long cid = it25_.Item1;
            var c = it25_.Item2;
            double? d = (StationState.PositionOf(build, cid) is { } t26_ ? t26_.DistanceTo(at) : default(double?));
            if ((d is not null) && d.Value <= Reach)
            {
                near.Add((cid, c, d.Value));
            }
        }
        if (near.IsEmpty)
        {
            return all;
        }
        near.Sort(((long, Inventory, double) a, (long, Inventory, double) b) =>
        {
            long c = D.Compare(a.Item3, b.Item3);
            return (c != 0) ? c : D.Compare(a.Item1, b.Item1);
        });
        return D.Build(new DartList<(long, Inventory)>(), l27_ =>
        {
            foreach (var it28_ in near)
            {
                long cid = it28_.Item1;
                var c = it28_.Item2;
                l27_.Add((cid, c));
            }
        });
    }

    /// <summary>
    /// Si el cofre [id] acepta [item] (su tipo, `inventario.md` §7; sin
    /// tipo, todo).
    /// </summary>
    public static bool Accepts(BuildState build, long id, string item)
    {
        var tag = (build.ChestMeta[id] is { } t29_ ? t29_.Tag : default(StorageCategory));
        return (tag is null) || (StorageCategory.Of(item) == tag);
    }

    /// <summary>El mejor hacha de los cofres de al lado de [id]: (cofre, hacha).</summary>
    public static (long, string)? BestAxe(BuildState build, long id)
    {
        (long, string)? best = default;
        long tier = -1;
        foreach (var it30_ in ChestsFor(build, id))
        {
            long cid = it30_.Item1;
            var c = it30_.Item2;
            foreach ((string Id, ToolKind Kind, long Tier) t in ToolTiers.All)
            {
                if ((t.Kind != ToolKind.Axe) || t.Tier <= tier)
                {
                    continue;
                }
                if (c.Count(t.Id) > 0)
                {
                    tier = t.Tier;
                    best = (cid, t.Id);
                }
            }
        }
        return best;
    }
}

/// <summary>
/// Un pedido de la cola: [left] unidades de [recipe] que encargó [who],
/// con lo que adelantó de su mochila ([paid]). Uno **permanente** ([keep])
/// no se acaba: hace mientras en los cofres de la base haya menos de
/// [keep] del resultado (`granja.md` §9.7).
/// </summary>
public partial class StationOrder
{
    public readonly long Id;
    public readonly string Recipe;
    public long Left;
    public readonly string Who;
    public readonly DartMap<string, long> Paid;
    public readonly long? Keep;

    public StationOrder(long id, string recipe, long left, string who, DartMap<string, long> paid = null, long? keep = default)
    {
        this.Id = id;
        this.Recipe = recipe;
        this.Left = left;
        this.Who = who;
        this.Keep = keep;
        this.Paid = paid ?? new DartMap<string, long>();
    }

    public global::Worldloom.Features.Inventory.Domain.Recipe Def
    {
        get => Recipes.ById(Recipe);
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l31_ =>
        {
            l31_["o"] = Id;
            l31_["r"] = Recipe;
            l31_["n"] = Left;
            l31_["j"] = Who;
            if (Paid.IsNotEmpty)
            {
                l31_["p"] = Paid;
            }
            if (Keep is { } t32_) l31_["m"] = t32_;
        });
    }

    public static StationOrder FromJson(object m)
    {
        if ((!(D.IsMap(m))) || (!(D.AsMap<object, object>(m)["r"] is string)))
        {
            return null;
        }
        return new StationOrder(StationStateLib._int(D.AsMap<object, object>(m)["o"]), (string)D.AsMap<object, object>(m)["r"], StationStateLib._int(D.AsMap<object, object>(m)["n"]), ((string)D.AsMap<object, object>(m)["j"]) ?? "", StationStateLib._items(D.AsMap<object, object>(m)["p"]), ((D.NumOrNull(D.AsMap<object, object>(m)["m"])) is { } t33_ ? D.ToInt(t33_) : default(long?)));
    }
}

/// <summary>
/// La unidad a medias: de qué pedido, cuánto le falta (s), cuánto dura y
/// lo que ya se gastó en ella (vuelve si se cancela).
/// </summary>
public partial class StationUnit
{
    public readonly long Order;
    public double Left;
    public readonly double Total;
    public readonly DartMap<string, long> Used;

    public StationUnit(long order, double left, double total, DartMap<string, long> used)
    {
        this.Order = order;
        this.Left = left;
        this.Total = total;
        this.Used = used;
    }

    public double Progress
    {
        get => (Total <= 0L) ? 1.0 : D.Clamp((double)(1L - (Left / Total)), 0.0, 1.0);
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object> { { "o", Order }, { "l", Left }, { "t", Total }, { "g", Used } };
    }

    public static StationUnit FromJson(object m)
    {
        if (!(D.IsMap(m)))
        {
            return null;
        }
        return new StationUnit(StationStateLib._int(D.AsMap<object, object>(m)["o"]), StationStateLib._d(D.AsMap<object, object>(m)["l"]), StationStateLib._d(D.AsMap<object, object>(m)["t"]), StationStateLib._items(D.AsMap<object, object>(m)["g"]));
    }
}

/// <summary>
/// Lo que una estación dormida miró: su cola, su calor, las piezas de la
/// obra y cada cofre de al lado con su número.
/// </summary>
public partial class Asleep
{
    public readonly long Queue;
    public readonly long Pieces;
    public readonly double Heat;
    public readonly DartList<(long, Inventory, long)> Chests;

    public Asleep(long queue, double heat, long pieces, DartList<(long, Inventory, long)> chests)
    {
        this.Queue = queue;
        this.Heat = heat;
        this.Pieces = pieces;
        this.Chests = chests;
    }
}

/// <summary>La cola de una estación (la pieza [id] de la obra).</summary>
public partial class StationQueue
{
    public readonly long Id;
    public readonly DartList<StationOrder> Orders = new DartList<StationOrder>();
    public StationUnit Unit;
    /// <summary>Lo hecho que no cupo en un cofre, y lo devuelto al cancelar.</summary>
    public readonly DartMap<string, long> Tray = new DartMap<string, long>();
    /// <summary>Quién atiende ahora (no se guarda).</summary>
    public readonly DartSet<string> Workers = new DartSet<string>();
    /// <summary>
    /// El calor que sobró del último combustible (`Fuel`): lo usa la unidad
    /// siguiente.
    /// </summary>
    public double Heat = 0.0;
    /// <summary>
    /// La leñera: el hacha que tomó de un cofre de al lado y las unidades
    /// que le quedan (la gente solo leña con hacha, §4.1). Se guarda.
    /// </summary>
    public string Axe;
    public long AxeLeft = 0;
    /// <summary>Si es una leñera (lo anota quien arma la cola).</summary>
    public bool Woodpile = false;
    /// <summary>
    /// Las criaturas de fuego que atienden un horno: su llama calienta
    /// (§4.1). No se guarda: lo manda quien atiende, como [workers].
    /// </summary>
    public readonly DartSet<string> Flames = new DartSet<string>();
    /// <summary>
    /// La fuerza que le llega por el hilo (0–1, `energia_y_maquinas.md`
    /// §5; hasta 2 si está forzada, §5.1): atiende como un viajero. No se guarda: la pone la red.
    /// </summary>
    public double Power = 0.0;
    /// <summary>Sube con cada cambio de esta cola.</summary>
    public long Revision = 0;
    /// <summary>Lo que miró la última vez que no pudo empezar nada; null: despierta.</summary>
    public global::Worldloom.Features.Stations.Domain.Asleep _asleep;

    public StationQueue(long id)
    {
        this.Id = id;
    }

    /// <summary>
    /// Nada de lo que miró al dormirse cambió: preguntar otra vez daría lo
    /// mismo (`rendimiento.md` §10.12).
    /// </summary>
    public bool Asleep(BuildState build)
    {
        var a = _asleep;
        if (a is null)
        {
            return false;
        }
        if ((a.Queue != Revision) || (a.Heat != Heat))
        {
            return _wake();
        }
        var p = build.Pieces[Id];
        if ((p is null) || (build.Pieces.RevOf(p.Base) != a.Pieces))
        {
            return _wake();
        }
        foreach (var it34_ in a.Chests)
        {
            long cid = it34_.Item1;
            var chest = it34_.Item2;
            long rev = it34_.Item3;
            if ((chest.Revision != rev) || (!D.Identical(build.Chests[cid], chest)))
            {
                return _wake();
            }
        }
        return true;
    }

    public bool _wake()
    {
        _asleep = null;
        return false;
    }

    /// <summary>
    /// No hay nada que empezar: a dormir hasta que cambie la cola, el calor,
    /// las piezas de la obra o lo que hay en los cofres de al lado.
    /// </summary>
    public void Sleep(BuildState build)
    {
        var p = build.Pieces[Id];
        if (p is null)
        {
            return;
        }
        _asleep = new global::Worldloom.Features.Stations.Domain.Asleep(Revision, Heat, build.Pieces.RevOf(p.Base), D.Build(new DartList<(long, Inventory, long)>(), l35_ =>
        {
            foreach (var it36_ in PostRules.ChestsFor(build, Id))
            {
                long cid = it36_.Item1;
                var c = it36_.Item2;
                l35_.Add((cid, c, c.Revision));
            }
        }));
    }

    /// <summary>Con un hacha que todavía sirve.</summary>
    public bool HasAxe
    {
        get => (Axe is not null) && AxeLeft > 0;
    }

    public bool Idle
    {
        get => Orders.IsEmpty && (Unit is null);
    }

    /// <summary>Qué tan rápido avanza (0: nadie atiende).</summary>
    public double Speed
    {
        get
        {
            double s = Woodpile ? 0.0 : Power * StationRules.PlayerSpeed;
            foreach (var w in Workers)
            {
                // En la leñera la gente necesita hacha y rinde según su tier.
                if (Woodpile && StationRules.IsPerson(w))
                {
                    if (HasAxe)
                    {
                        s += StationRules.SpeedOf(w) * ToolTiers.Power(Axe);
                    }
                    continue;
                }
                s += StationRules.SpeedOf(w);
            }
            // Forzada ([power] > 1) el tope sube lo mismo (§5.1).
            return System.Math.Min(s, StationRules.MaxSpeed + System.Math.Max((double)0L, Power - 1L));
        }
    }

    public StationOrder OrderById(long id)
    {
        foreach (var o in Orders)
        {
            if (o.Id == id)
            {
                return o;
            }
        }
        return null;
    }

    public DartMap<string, object> ToJson(bool live = false)
    {
        return D.Build(new DartMap<string, object>(), l37_ =>
        {
            l37_["i"] = Id;
            l37_["p"] = D.Build(new DartList<DartMap<string, object>>(), l38_ =>
            {
                foreach (var o in Orders)
                {
                    l38_.Add(o.ToJson());
                }
            });
            if (Unit is not null)
            {
                l37_["u"] = Unit.ToJson();
            }
            if (Tray.IsNotEmpty)
            {
                l37_["b"] = Tray;
            }
            if (Heat > 0L)
            {
                l37_["h"] = Heat;
            }
            if (Axe is not null)
            {
                l37_["ha"] = Axe;
            }
            if (Axe is not null)
            {
                l37_["hu"] = AxeLeft;
            }
            if (live && Workers.IsNotEmpty)
            {
                l37_["w"] = Workers.ToList();
            }
        });
    }
}

/// <summary>Lo que un cambio hace en mi mochila.</summary>
public partial class StationEffect
{
    public readonly DartMap<string, long> Gained = new DartMap<string, long>();
    public readonly DartMap<string, long> Spent = new DartMap<string, long>();
}

/// <summary>
/// Las colas de todas las estaciones de un mundo (`estaciones.md` §4,
/// §5). Como `BuildState`: todas las PCs tienen una copia, **solo el
/// anfitrión** decide (`StationAuthority`) y todos aplican los cambios
/// en orden con [apply]. Los cofres son los de [BuildState]. Dart puro.
/// </summary>
public partial class StationState
{
    // ── Guardado ───────────────────────────────────────────────────────
    public const long FormatVersion = 1;
    public readonly DartMap<long, StationQueue> Queues = new DartMap<long, StationQueue>();
    public long Seq = 0;
    public long NextId = 1;
    /// <summary>Sube con cada cambio (la UI se rearma solo entonces).</summary>
    public long Revision = 0;

    public StationQueue QueueOf(long id)
    {
        return (Queues[id] ??= new StationQueue(id));
    }

    /// <summary>La estación que es la pieza [id] de [build], o null.</summary>
    public static StationOfRecipes StationOf(BuildState build, long id)
    {
        var p = build.Pieces[id];
        return (p is null) ? (StationOfRecipes)(null) : (StationOfRecipes)(StationRules.OfPiece(p.Type));
    }

    /// <summary>Dónde está la pieza [id] en el mundo.</summary>
    public static Vector3 PositionOf(BuildState build, long id)
    {
        var p = build.Pieces[id];
        BuildBase b = (p is null) ? (BuildBase)(null) : (BuildBase)(build.Bases[p.Base]);
        if ((p is null) || (b is null))
        {
            return null;
        }
        return b.Frame.ToWorld(p.X, p.Z, p.H);
    }

    /// <summary>
    /// Avanza las unidades [dt] s con quien las atiende. El anfitrión lo
    /// hace en [StationAuthority.tick]; un invitado, solo para la barra.
    /// </summary>
    public void Advance(double dt)
    {
        foreach (var q in Queues.Values)
        {
            // La llama de las criaturas de fuego: combustible lento, hasta el
            // calor de una unidad.
            if (q.Flames.IsNotEmpty && q.Heat < 1L)
            {
                q.Heat = System.Math.Min(1.0, q.Heat + dt * PostRules.FlameHeat * q.Flames.Length);
            }
            var u = q.Unit;
            if (u is null)
            {
                continue;
            }
            u.Left = System.Math.Max(0.0, u.Left - dt * q.Speed);
        }
    }

    /// <summary>
    /// Los trabajos de la base [base] (§4.1): estaciones con un pedido por
    /// hacer. El de ahora es el de la unidad a medias, o el primero que se
    /// puede empezar; si ninguno, el primero sin cumplir, con [missing].
    /// Los permanentes ya cumplidos no cuentan.
    /// </summary>
    public DartList<(Vector3 At, long? Have, long? Keep, StationOfRecipes Kind, bool Missing, string Recipe, long Station, DartSet<string> Workers)> OpenJobs(BuildState build, long @base)
    {
        DartList<(Vector3 At, long? Have, long? Keep, StationOfRecipes Kind, bool Missing, string Recipe, long Station, DartSet<string> Workers)> @out = new DartList<(Vector3 At, long? Have, long? Keep, StationOfRecipes Kind, bool Missing, string Recipe, long Station, DartSet<string> Workers)>();
        foreach (var q in Queues.Values)
        {
            var p = build.Pieces[q.Id];
            if ((p is null) || (p.Base != @base))
            {
                continue;
            }
            var kind = StationRules.OfPiece(p.Type);
            var at = PositionOf(build, q.Id);
            if ((kind is null) || (at is null))
            {
                continue;
            }
            StationOrder order = default;
            bool missing = false;
            if (q.Unit is var s39_ && s39_ is { } t40_ && t40_ is var u)
            {
                order = q.OrderById(u.Order);
            }
            else
            {
                foreach (var o in q.Orders)
                {
                    if (PlanUnit(build, q, o) is not null)
                    {
                        order = o;
                        break;
                    }
                }
                if (order is null)
                {
                    foreach (var o in q.Orders)
                    {
                        if (!Satisfied(build, q, o))
                        {
                            order = o;
                            missing = true;
                            break;
                        }
                    }
                }
            }
            if (order is null)
            {
                continue;
            }
            @out.Add((At: at, Have: (order.Keep is null) ? (long?)(null) : (long?)(HaveOf(build, q, order)), Keep: order.Keep, Kind: kind, Missing: missing, Recipe: order.Recipe, Station: q.Id, Workers: D.Build(new DartSet<string>(), l41_ =>
            {
                l41_.AddAll(q.Workers);
            })));
        }
        return @out;
    }

    /// <summary>Cuántos del resultado de [o] hay en los cofres de la base.</summary>
    public static long HaveOf(BuildState build, StationQueue q, StationOrder o)
    {
        var p = build.Pieces[q.Id];
        var item = (o.Def is { } t42_ ? t42_.Result : default(string));
        if ((p is null) || (item is null))
        {
            return 0;
        }
        long n = 0;
        foreach (var it43_ in PostRules.ChestsFor(build, q.Id))
        {
            var c = it43_.Item2;
            n += c.Count(item);
        }
        return n;
    }

    /// <summary>
    /// Un permanente con lo que pide ya en los cofres: espera sin faltar
    /// nada.
    /// </summary>
    public static bool Satisfied(BuildState build, StationQueue q, StationOrder o)
    {
        return (o.Keep is not null) && HaveOf(build, q, o) >= o.Keep.Value;
    }

    /// <summary>
    /// Cómo pagar una unidad de [o]: primero su adelanto, lo que falte de
    /// los cofres de la base (del más viejo al más nuevo), y el combustible
    /// que pida (`Fuel`) con el mismo orden. null si no alcanza. [heat]: el
    /// calor que queda en la estación después.
    /// </summary>
    public static (DartMap<long, DartMap<string, long>> Chests, double Heat, DartMap<string, long> Paid)? PlanUnit(BuildState build, StationQueue q, StationOrder o)
    {
        var r = o.Def;
        var p = build.Pieces[q.Id];
        if ((r is null) || (p is null) || Satisfied(build, q, o))
        {
            return null;
        }
        var paid = new DartMap<string, long>();
        var fromChests = new DartMap<long, DartMap<string, long>>();
        var chests = PostRules.ChestsFor(build, q.Id);
        foreach (var e in r.Ingredients.Entries)
        {
            long need = D.L(e.Value);
            long mine = System.Math.Min(need, o.Paid.Get(((string)(object)e.Key)) ?? 0);
            if (mine > 0)
            {
                paid[((string)(object)e.Key)] = mine;
            }
            need -= mine;
            foreach (var it44_ in chests)
            {
                long id = it44_.Item1;
                var c = it44_.Item2;
                if (need <= 0)
                {
                    break;
                }
                long take = System.Math.Min(need, c.Count(((string)(object)e.Key)));
                if (take <= 0)
                {
                    continue;
                }
                (fromChests[id] ??= new DartMap<string, long>())[((string)(object)e.Key)] = take;
                need -= take;
            }
            if (need > 0)
            {
                return null;
            }
        }
        // El combustible (`progresion_y_automatizacion.md` §2): primero el
        // calor que sobró, después lo adelantado y los cofres.
        double want = Fuel.NeedOf(r);
        double heat = q.Heat;
        if (want > 0L && heat < want - 1e-9)
        {
            var have = D.Build(new DartMap<string, long>(), l45_ =>
            {
                foreach (var f in Fuel.Values.Keys)
                {
                    l45_[f] = System.Math.Max(0L, (o.Paid.Get(f) ?? 0) - (paid.Get(f) ?? 0));
                }
            });
            (double Heat, DartMap<string, long> Take)? fromPaid = Fuel.Cover(want - heat, have);
            if (fromPaid is not null)
            {
                foreach (var e in fromPaid.Value.Take.Entries)
                {
                    paid[((string)(object)e.Key)] = (paid.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
                }
                heat += fromPaid.Value.Heat;
            }
            else
            {
                // Lo adelantado entero y el resto de los cofres.
                foreach (var e in have.Entries)
                {
                    if (D.L(e.Value) <= 0)
                    {
                        continue;
                    }
                    paid[((string)(object)e.Key)] = (paid.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
                    heat += Fuel.ValueOf(((string)(object)e.Key)) * D.L(e.Value);
                }
                foreach (var it46_ in chests)
                {
                    long id = it46_.Item1;
                    var c = it46_.Item2;
                    if (heat >= want - 1e-9)
                    {
                        break;
                    }
                    var left = D.Build(new DartMap<string, long>(), l47_ =>
                    {
                        foreach (var f in Fuel.Values.Keys)
                        {
                            l47_[f] = c.Count(f) - ((fromChests[id] is { } t48_ ? t48_.Get(f) : default(long?)) ?? 0);
                        }
                    });
                    (double Heat, DartMap<string, long> Take)? got = Fuel.Cover(want - heat, left);
                    var take = (got is { } t50_ ? t50_.Take : default(DartMap<string, long>)) ?? D.Build(new DartMap<string, long>(), l49_ =>
                    {
                        foreach (var e in left.Entries)
                        {
                            if (D.L(e.Value) > 0)
                            {
                                l49_[((string)(object)e.Key)] = D.L(e.Value);
                            }
                        }
                    });
                    foreach (var e in take.Entries)
                    {
                        var m = (fromChests[id] ??= new DartMap<string, long>());
                        m[((string)(object)e.Key)] = (m.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
                        heat += Fuel.ValueOf(((string)(object)e.Key)) * D.L(e.Value);
                    }
                }
                if (heat < want - 1e-9)
                {
                    return null;
                }
            }
        }
        return (Chests: fromChests, Heat: heat - want, Paid: paid);
    }

    /// <summary>Si el pedido [o] se puede empezar ya (para «Faltan materiales»).</summary>
    public bool CanStart(BuildState build, StationQueue q, StationOrder o)
    {
        return PlanUnit(build, q, o) is not null;
    }

    /// <summary>Le faltan materiales (un permanente cumplido no: espera).</summary>
    public bool Lacks(BuildState build, StationQueue q, StationOrder o)
    {
        return (!Satisfied(build, q, o)) && (PlanUnit(build, q, o) is null);
    }

    /// <summary>
    /// Aplica un cambio del anfitrión. [me] es mi id; lo que me toca va en
    /// el efecto (lo suma o lo quita la fase 3).
    /// </summary>
    public StationEffect Apply(DartMap<string, object> c, BuildState build, string me)
    {
        var fx = new StationEffect();
        long? s = ((D.NumOrNull(c["s"])) is { } t52_ ? D.ToInt(t52_) : default(long?));
        if (s is not null)
        {
            if (s.Value <= Seq)
            {
                return fx;
            }
            Seq = s.Value;
        }
        void add(DartMap<string, long> to, DartMap<string, long> m)
        {
            foreach (var e in m.Entries)
            {
                if (D.L(e.Value) > 0)
                {
                    to[((string)(object)e.Key)] = (to.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
                }
            }
        }
        long id = StationStateLib._int(c["i"]);
        switch (c["k"])
        {
            case "est_orden":
                var o2 = new StationOrder(StationStateLib._int(c["o"]), ((string)c["r"]) ?? "", StationStateLib._int(c["n"]), ((string)c["j"]) ?? "", StationStateLib._items(c["inv"]), ((D.NumOrNull(c["m"])) is { } t53_ ? D.ToInt(t53_) : default(long?)));
                QueueOf(id).Orders.Add(o2);
                _bump(o2.Id);
                if (o2.Who == me)
                {
                    add(fx.Spent, o2.Paid);
                }
                break;
            case "est_cancelada":
                var q = Queues[id];
                if (q is null)
                {
                    break;
                }
                var o = q.OrderById(StationStateLib._int(c["o"]));
                if (o is null)
                {
                    break;
                }
                q.Orders.Remove(o);
                add(q.Tray, o.Paid);
                if ((q.Unit is { } t54_ ? ((long?)t54_.Order) : default(long?)) == o.Id)
                {
                    add(q.Tray, q.Unit.Used);
                    q.Unit = null;
                }
                break;
            case "est_atiende":
                var q2 = QueueOf(id);
                var w = ((string)c["w"]) ?? "";
                if (D.Eq(c["on"], true))
                {
                    q2.Workers.Add(w);
                }
                else
                {
                    q2.Workers.Remove(w);
                }
                if ((D.Eq(c["on"], true)) && (D.Eq(c["fuego"], true)))
                {
                    q2.Flames.Add(w);
                }
                else
                {
                    q2.Flames.Remove(w);
                }
                q2.Woodpile = StationOf(build, id) == StationOfRecipes.Woodpile;
                // El anfitrión dice cuánto le falta a la unidad: así se empareja.
                if (c["l"] is var s55_ && D.NumIf(s55_) is { } l)
                {
                    if (q2.Unit is { } t56_) t56_.Left = l;
                }
                break;
            case "est_empieza":
                var q3 = QueueOf(id);
                var o3 = q3.OrderById(StationStateLib._int(c["o"]));
                if (o3 is null)
                {
                    break;
                }
                var paid = StationStateLib._items(c["pago"]);
                foreach (var e in paid.Entries)
                {
                    long left = (o3.Paid.Get(((string)(object)e.Key)) ?? 0) - D.L(e.Value);
                    if (left > 0)
                    {
                        o3.Paid[((string)(object)e.Key)] = left;
                    }
                    else
                    {
                        o3.Paid.RemoveOrNull(((string)(object)e.Key));
                    }
                }
                var used = D.Build(new DartMap<string, long>(), l57_ =>
                {
                    l57_.AddAll(paid);
                });
                var m2 = c["cofres"];
                if (D.IsMap(m2))
                {
                    foreach (var e in D.AsMap<object, object>(m2).Entries)
                    {
                        var chest2 = build.Chests[DartInt.TryParse($"{D.S(e.Key)}") ?? (-1)];
                        var items2 = StationStateLib._items(e.Value);
                        if (chest2 is null)
                        {
                            continue;
                        }
                        foreach (var i in items2.Entries)
                        {
                            chest2.Remove(((string)(object)i.Key), D.L(i.Value));
                        }
                        add(used, items2);
                    }
                    build.Revision++;
                }
                double sec = StationStateLib._d(c["sec"]);
                q3.Unit = new StationUnit(o3.Id, sec, sec, used);
                if (c["h"] is var s58_ && D.NumIf(s58_) is { } h)
                {
                    q3.Heat = h;
                }
                break;
            case "est_hecho":
                var q6 = Queues[id];
                if (q6 is null)
                {
                    break;
                }
                var o4 = q6.OrderById(StationStateLib._int(c["o"]));
                q6.Unit = null;
                // La gente de la leñera gasta el hacha (§4.1).
                if (c["hu"] is var s59_ && D.NumIf(s59_) is { } hu)
                {
                    q6.AxeLeft = D.ToInt(hu);
                    if (q6.AxeLeft <= 0)
                    {
                        q6.Axe = null;
                    }
                }
                // Un permanente no se acaba (§4).
                if ((o4 is not null) && (o4.Keep is null) && (--o4.Left) <= 0)
                {
                    q6.Orders.Remove(o4);
                }
                var item = ((string)c["item"]) ?? "";
                long n = StationStateLib._int(c["n"]);
                if (c["para"] is var s60_ && s60_ is string to)
                {
                    if (to == me)
                    {
                        fx.Gained[item] = (fx.Gained.Get(item) ?? 0) + n;
                    }
                    break;
                }
                var chest = build.Chests[StationStateLib._int(c["c"])];
                if (chest is not null)
                {
                    n = chest.Add(item, n);
                    build.Revision++;
                }
                if (n > 0)
                {
                    q6.Tray[item] = (q6.Tray.Get(item) ?? 0) + n;
                }
                break;
            case "est_hacha":
                // La leñera toma un hacha del cofre de al lado (la gente leña con
                // hacha, §4.1).
                var q5 = QueueOf(id);
                var axe = ((string)c["ha"]) ?? "";
                if (build.Chests[StationStateLib._int(c["c"])] is { } t61_) t61_.Remove(axe, 1L);
                build.Revision++;
                q5.Axe = axe;
                q5.AxeLeft = PostRules.AxeUses;
                break;
            case "est_recogida":
                var q4 = Queues[id];
                if (q4 is null)
                {
                    break;
                }
                var items = StationStateLib._items(c["o"]);
                foreach (var e in items.Entries)
                {
                    long left = (q4.Tray.Get(((string)(object)e.Key)) ?? 0) - D.L(e.Value);
                    if (left > 0)
                    {
                        q4.Tray[((string)(object)e.Key)] = left;
                    }
                    else
                    {
                        q4.Tray.RemoveOrNull(((string)(object)e.Key));
                    }
                }
                if (D.Eq(c["j"], me))
                {
                    add(fx.Gained, items);
                }
                break;
            case "est_borrada":
                Queues.Remove(id);
                var m = c["cofres"];
                if (D.IsMap(m))
                {
                    foreach (var e in D.AsMap<object, object>(m).Entries)
                    {
                        var chest2 = build.Chests[DartInt.TryParse($"{D.S(e.Key)}") ?? (-1)];
                        if (chest2 is null)
                        {
                            continue;
                        }
                        foreach (var i in StationStateLib._items(e.Value).Entries)
                        {
                            chest2.Add(((string)(object)i.Key), D.L(i.Value));
                        }
                    }
                    build.Revision++;
                }
                if (D.Eq(c["j"], me))
                {
                    add(fx.Gained, StationStateLib._items(c["o"]));
                }
                break;
        }
        if (Queues[id] is { } t62_) t62_.Revision++;
        Revision++;
        return fx;
    }

    public void _bump(long id)
    {
        if (id >= NextId)
        {
            NextId = id + 1;
        }
    }

    /// <summary>[live]: con quién atiende (para pasarle el mundo a un invitado).</summary>
    public DartMap<string, object> ToJson(bool live = false)
    {
        return new DartMap<string, object>
        {
            { "v", FormatVersion },
            { "seq", Seq },
            { "next", NextId },
            { "colas", D.Build(new DartList<DartMap<string, object>>(), l63_ =>
            {
                foreach (var q in Queues.Values)
                {
                    if ((!q.Idle) || q.Tray.IsNotEmpty || (live && q.Workers.IsNotEmpty))
                    {
                        l63_.Add(q.ToJson(live: live));
                    }
                }
            }) },
        };
    }

    public void LoadJson(DartMap<string, object> m)
    {
        Queues.Clear();
        Seq = StationStateLib._int(m["seq"]);
        NextId = System.Math.Max(1L, StationStateLib._int(m["next"]));
        foreach (var e in (D.AsList<object>(m["colas"])) ?? new DartList<object>())
        {
            if (!(D.IsMap(e)))
            {
                continue;
            }
            var q = QueueOf(StationStateLib._int(D.AsMap<object, object>(e)["i"]));
            foreach (var o in (D.AsList<object>(D.AsMap<object, object>(e)["p"])) ?? new DartList<object>())
            {
                var r = StationOrder.FromJson(o);
                if (r is null)
                {
                    continue;
                }
                q.Orders.Add(r);
                _bump(r.Id);
            }
            q.Unit = StationUnit.FromJson(D.AsMap<object, object>(e)["u"]);
            q.Tray.AddAll(StationStateLib._items(D.AsMap<object, object>(e)["b"]));
            q.Heat = StationStateLib._d(D.AsMap<object, object>(e)["h"]);
            q.Axe = (string)D.AsMap<object, object>(e)["ha"];
            q.AxeLeft = StationStateLib._int(D.AsMap<object, object>(e)["hu"]);
            foreach (var w in (D.AsList<object>(D.AsMap<object, object>(e)["w"])) ?? new DartList<object>())
            {
                if (w is string)
                {
                    q.Workers.Add(((string)w));
                }
            }
        }
        Revision++;
    }
}
public static partial class StationStateLib
{

    // ── Ayudas de JSON ───────────────────────────────────────────────────
    public static long _int(object v)
    {
        return ((D.NumOrNull(v)) is { } t64_ ? D.ToInt(t64_) : default(long?)) ?? 0;
    }

    public static double _d(object v)
    {
        return ((D.NumOrNull(v)) is { } t65_ ? t65_ : default(double?)) ?? 0.0;
    }

    public static DartMap<string, long> _items(object m)
    {
        return D.Build(new DartMap<string, long>(), l66_ =>
        {
            if (D.IsMap(m))
            {
                foreach (var e in D.AsMap<object, object>(m).Entries)
                {
                    if (StationStateLib._int(e.Value) > 0)
                    {
                        l66_[$"{D.S(e.Key)}"] = StationStateLib._int(e.Value);
                    }
                }
            }
        });
    }
}
