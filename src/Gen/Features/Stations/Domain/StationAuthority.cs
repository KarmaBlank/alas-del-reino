// Traducido de features/stations/domain/station_authority.dart.
#nullable disable
namespace Worldloom.Features.Stations.Domain;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// Quien decide las colas (`estaciones.md` §5): el anfitrión, o uno mismo
/// jugando solo. Recibe **pedidos** y devuelve **cambios** numerados que
/// todos aplican con [StationState.apply]. No los aplica: los aplica quien
/// los recibe (incluido el anfitrión).
/// </summary>
public partial class StationAuthority
{
    public readonly StationState State;
    public readonly BuildState Build;
    /// <summary>Mi id (el del anfitrión): recibe lo que nadie más puede.</summary>
    public readonly string Host;
    public long _ids = 0;
    public long _seq = 0;
    /// <summary>Las leñeras que ya pidieron hacha (hasta que el cambio llegue).</summary>
    public readonly DartSet<long> _axeAsked = new DartSet<long>();
    public readonly DartMap<long, long> _bases = new DartMap<long, long>();

    public StationAuthority(StationState state, BuildState build, string host = "0")
    {
        this.State = state;
        this.Build = build;
        this.Host = host;
    }

    public long _newId()
    {
        long id = System.Math.Max(State.NextId, _ids);
        _ids = id + 1;
        return id;
    }

    public DartMap<string, object> _stamp(DartMap<string, object> c)
    {
        _seq = System.Math.Max(_seq, State.Seq) + 1;
        return D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_.AddAll(c);
            l1_["s"] = _seq;
        });
    }

    /// <summary>Los cambios de un pedido [req] de `j`.</summary>
    public DartList<DartMap<string, object>> Handle(DartMap<string, object> req)
    {
        DartList<DartMap<string, object>> @out = new DartList<DartMap<string, object>>();
        void emit(DartMap<string, object> c)
        {
            @out.Add(_stamp(c));
        }
        var who = ((string)req["j"]) ?? "";
        long id = StationAuthorityLib._int(req["i"]);
        var kind = StationState.StationOf(Build, id);
        if (kind is null)
        {
            return @out;
        }
        var q = State.Queues[id];
        switch (req["k"])
        {
            case "est_pedir":
                var r = Recipes.ById(((string)req["r"]) ?? "");
                if ((r is null) || (r.Station != kind))
                {
                    return @out;
                }
                if (((q is { } t2_ ? ((long?)t2_.Orders.Length) : default(long?)) ?? 0) >= StationRules.MaxOrders)
                {
                    return @out;
                }
                long n = D.Clamp(StationAuthorityLib._int(req["n"]), 1L, StationRules.MaxPerOrder);
                // Permanente: mantener tantos en los cofres (sin adelanto).
                long? keep = (req["m"] is null) ? (long?)(null) : (long?)(D.Clamp(StationAuthorityLib._int(req["m"]), 1L, 999L));
                // El adelanto: nunca más de lo que pide el pedido entero.
                var inv = new DartMap<string, long>();
                var m = req["inv"];
                if ((D.IsMap(m)) && (keep is null))
                {
                    foreach (var e in r.Ingredients.Entries)
                    {
                        long give = System.Math.Min(StationAuthorityLib._int(D.AsMap<object, object>(m)[((string)(object)e.Key)]), D.L(e.Value) * n);
                        if (give > 0)
                        {
                            inv[((string)(object)e.Key)] = give;
                        }
                    }
                    // Y el combustible que pide (`Fuel`), nunca más de lo justo.
                    var fuel = Fuel.Advance(r, n, D.Build(new DartMap<string, long>(), l3_ =>
                    {
                        foreach (var e in D.AsMap<object, object>(m).Entries)
                        {
                            l3_[$"{D.S(e.Key)}"] = StationAuthorityLib._int(e.Value);
                        }
                    }));
                    foreach (var e in fuel.Entries)
                    {
                        inv[((string)(object)e.Key)] = (inv.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
                    }
                }
                emit(D.Build(new DartMap<string, object>(), l4_ =>
                {
                    l4_["k"] = "est_orden";
                    l4_["i"] = id;
                    l4_["o"] = _newId();
                    l4_["r"] = r.Id;
                    l4_["n"] = n;
                    l4_["j"] = who;
                    if (inv.IsNotEmpty)
                    {
                        l4_["inv"] = inv;
                    }
                    if (keep is { } t5_) l4_["m"] = t5_;
                }));
                break;
            case "est_cancelar":
                if ((q is { } t6_ ? t6_.OrderById(StationAuthorityLib._int(req["o"])) : default(StationOrder)) is null)
                {
                    return @out;
                }
                emit(new DartMap<string, object>
                {
                    { "k", "est_cancelada" },
                    { "i", id },
                    { "o", StationAuthorityLib._int(req["o"]) },
                    { "j", who },
                });
                break;
            case "est_atender":
                var w = ((string)req["w"]) ?? who;
                bool on = D.Eq(req["on"], true);
                if (((q is { } t7_ ? t7_.Workers.Contains(w) : default(bool?)) ?? false) == on)
                {
                    return @out;
                }
                emit(D.Build(new DartMap<string, object>(), l8_ =>
                {
                    l8_["k"] = "est_atiende";
                    l8_["i"] = id;
                    l8_["w"] = w;
                    l8_["on"] = on;
                    if (on && (D.Eq(req["fuego"], true)) && (kind == StationOfRecipes.Kiln))
                    {
                        l8_["fuego"] = true;
                    }
                    if ((q is { } t9_ ? t9_.Unit : default(StationUnit)) is not null)
                    {
                        l8_["l"] = q.Unit.Left;
                    }
                }));
                break;
            case "est_recoger":
                if ((q is null) || q.Tray.IsEmpty)
                {
                    return @out;
                }
                emit(new DartMap<string, object>
                {
                    { "k", "est_recogida" },
                    { "i", id },
                    { "j", who },
                    { "o", D.Build(new DartMap<string, long>(), l10_ =>
                    {
                        l10_.AddAll(q.Tray);
                    }) },
                });
                break;
        }
        return @out;
    }

    /// <summary>
    /// El paso del anfitrión: avanza las unidades [dt] s y devuelve los
    /// cambios de lo que empieza, termina o se quedó sin estación. Avanzar
    /// toca el estado directo (cada invitado lo imita); lo demás, solo con
    /// los cambios.
    /// </summary>
    public DartList<DartMap<string, object>> Tick(double dt)
    {
        DartList<DartMap<string, object>> @out = new DartList<DartMap<string, object>>();
        RememberBases();
        State.Advance(dt);
        foreach (var q in State.Queues.Values.ToList())
        {
            if (StationState.StationOf(Build, q.Id) is null)
            {
                if ((!q.Idle) || q.Tray.IsNotEmpty)
                {
                    @out.Add(_stamp(_gone(q)));
                }
                continue;
            }
            q.Woodpile = StationState.StationOf(Build, q.Id) == StationOfRecipes.Woodpile;
            if ((q.Unit is null) && q.Asleep(Build))
            {
                continue;
            }
            long before = @out.Length;
            // La gente de la leñera necesita hacha: la toma del mejor cofre de
            // al lado (`progresion_y_automatizacion.md` §4.1).
            if (q.Woodpile && (!q.HasAxe) && q.Workers.Any(StationRules.IsPerson) && (!_axeAsked.Contains(q.Id)))
            {
                if (PostRules.BestAxe(Build, q.Id) is var s11_ && s11_ is { } t12_ && t12_.Item1 is var c && t12_.Item2 is var axe)
                {
                    _axeAsked.Add(q.Id);
                    @out.Add(_stamp(new DartMap<string, object> { { "k", "est_hacha" }, { "i", q.Id }, { "c", c }, { "ha", axe } }));
                }
            }
            if (q.HasAxe)
            {
                _axeAsked.Remove(q.Id);
            }
            var u = q.Unit;
            if (u is not null)
            {
                if (u.Left <= 0L)
                {
                    @out.Add(_stamp(_done(q, u)));
                }
                continue;
            }
            if (q.Workers.IsEmpty && (q.Power <= 0L || q.Woodpile))
            {
                continue;
            }
            foreach (var o in q.Orders)
            {
                (DartMap<long, DartMap<string, long>> Chests, double Heat, DartMap<string, long> Paid)? plan = StationState.PlanUnit(Build, q, o);
                if (plan is null)
                {
                    continue;
                }
                @out.Add(_stamp(D.Build(new DartMap<string, object>(), l13_ =>
                {
                    l13_["k"] = "est_empieza";
                    l13_["i"] = q.Id;
                    l13_["o"] = o.Id;
                    l13_["sec"] = StationRules.SecondsOf(o.Def);
                    if (plan.Value.Paid.IsNotEmpty)
                    {
                        l13_["pago"] = plan.Value.Paid;
                    }
                    l13_["h"] = plan.Value.Heat;
                    if (plan.Value.Chests.IsNotEmpty)
                    {
                        l13_["cofres"] = D.Build(new DartMap<string, DartMap<string, long>>(), l14_ =>
                        {
                            foreach (var e in plan.Value.Chests.Entries)
                            {
                                l14_[$"{D.L(e.Key)}"] = ((DartMap<string, long>)(object)e.Value);
                            }
                        });
                    }
                })));
                break;
            }
            if (@out.Length == before)
            {
                q.Sleep(Build);
            }
        }
        return @out;
    }

    /// <summary>
    /// La unidad terminó: a la mochila de quien la encargó si la atiende,
    /// si no al cofre de al lado más cercano que la acepte y tenga lugar
    /// (`progresion_y_automatizacion.md` §4.2); lo que no quepa, a la
    /// bandeja.
    /// </summary>
    public DartMap<string, object> _done(StationQueue q, StationUnit u)
    {
        var o = q.OrderById(u.Order);
        var r = (o is { } t15_ ? t15_.Def : default(Recipe));
        var item = (r is { } t16_ ? t16_.Result : default(string)) ?? "";
        long n = (r is { } t17_ ? ((long?)t17_.Count) : default(long?)) ?? 0;
        // La gente que leña gasta el hacha: una unidad menos.
        bool wear = q.Woodpile && q.HasAxe && q.Workers.Any(StationRules.IsPerson);
        DartMap<string, object> hu = wear ? (DartMap<string, object>)(new DartMap<string, long> { { "hu", q.AxeLeft - 1 } }.Cast<string, object>()) : (DartMap<string, object>)(new DartMap<string, object>());
        if ((o is not null) && q.Workers.Contains(o.Who))
        {
            return D.Build(new DartMap<string, object>(), l18_ =>
            {
                l18_["k"] = "est_hecho";
                l18_["i"] = q.Id;
                l18_["o"] = u.Order;
                l18_["item"] = item;
                l18_["n"] = n;
                l18_["para"] = o.Who;
                l18_.AddAll(hu);
            });
        }
        long? chest = default;
        var near = PostRules.ChestsFor(Build, q.Id);
        foreach (bool whole in DartList<bool>.Of(new bool[] { true, false }))
        {
            foreach (var it19_ in near)
            {
                long id = it19_.Item1;
                var c = it19_.Item2;
                if (!PostRules.Accepts(Build, id, item))
                {
                    continue;
                }
                if (whole ? c.RoomFor(item) >= n : c.RoomFor(item) > 0)
                {
                    chest = id;
                    break;
                }
            }
            if (chest is not null)
            {
                break;
            }
        }
        // Ningún cofre lo acepta por su tipo: el primero con lugar.
        if (chest is null)
        {
            foreach (var it20_ in near)
            {
                long id = it20_.Item1;
                var c = it20_.Item2;
                if (c.RoomFor(item) > 0)
                {
                    chest = id;
                    break;
                }
            }
        }
        return D.Build(new DartMap<string, object>(), l21_ =>
        {
            l21_["k"] = "est_hecho";
            l21_["i"] = q.Id;
            l21_["o"] = u.Order;
            l21_["item"] = item;
            l21_["n"] = n;
            if (chest is { } t22_) l21_["c"] = t22_;
            l21_.AddAll(hu);
        });
    }

    /// <summary>
    /// La estación se desarmó (§4): todo lo suyo a los cofres de la base;
    /// lo que no quepa, a quien hizo el último pedido.
    /// </summary>
    public DartMap<string, object> _gone(StationQueue q)
    {
        var all = D.Build(new DartMap<string, long>(), l23_ =>
        {
            l23_.AddAll(q.Tray);
        });
        void add(DartMap<string, long> m)
        {
            foreach (var e in m.Entries)
            {
                all[((string)(object)e.Key)] = (all.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
            }
        }
        foreach (var o in q.Orders)
        {
            add(o.Paid);
        }
        if (q.Unit is var s24_ && s24_ is { } t25_ && t25_ is var u)
        {
            add(u.Used);
        }
        // El hacha de la leñera vuelve.
        if (q.HasAxe)
        {
            add(new DartMap<string, long> { { q.Axe, 1L } });
        }
        // La base ya no conoce la pieza: la de los cofres es la del pedido.
        long? @base = _baseOfGone(q);
        var toChests = new DartMap<long, DartMap<string, long>>();
        if (@base is not null)
        {
            var room = D.Build(new DartMap<long, Inventory>(), l26_ =>
            {
                foreach (var it27_ in Build.ChestsOf(@base.Value))
                {
                    long id = it27_.Item1;
                    var c = it27_.Item2;
                    l26_[id] = c;
                }
            });
            foreach (var e in all.Entries.ToList())
            {
                long left = D.L(e.Value);
                foreach (var r in room.Entries)
                {
                    if (left <= 0)
                    {
                        break;
                    }
                    long put = System.Math.Min(left, ((Inventory)(object)r.Value).RoomFor(((string)(object)e.Key)));
                    if (put <= 0)
                    {
                        continue;
                    }
                    (toChests[D.L(r.Key)] ??= new DartMap<string, long>())[((string)(object)e.Key)] = put;
                    left -= put;
                }
                if (left > 0)
                {
                    all[((string)(object)e.Key)] = left;
                }
                else
                {
                    all.RemoveOrNull(((string)(object)e.Key));
                }
            }
        }
        string last = q.Orders.IsEmpty ? Host : ((StationOrder)(object)q.Orders.Last).Who;
        return D.Build(new DartMap<string, object>(), l28_ =>
        {
            l28_["k"] = "est_borrada";
            l28_["i"] = q.Id;
            if (toChests.IsNotEmpty)
            {
                l28_["cofres"] = D.Build(new DartMap<string, DartMap<string, long>>(), l29_ =>
                {
                    foreach (var e in toChests.Entries)
                    {
                        l29_[$"{D.L(e.Key)}"] = ((DartMap<string, long>)(object)e.Value);
                    }
                });
            }
            if (all.IsNotEmpty)
            {
                l28_["o"] = all;
            }
            l28_["j"] = last;
        });
    }

    /// <summary>La base de una estación desarmada: la recuerda [rememberBases].</summary>
    public long? _baseOfGone(StationQueue q)
    {
        return _bases.Get(q.Id);
    }

    /// <summary>
    /// Anota la base de cada estación con cola mientras existe (para
    /// devolver lo suyo si se desarma).
    /// </summary>
    public void RememberBases()
    {
        foreach (var q in State.Queues.Values)
        {
            if (Build.Pieces[q.Id] is var s30_ && s30_ is { } t31_ && t31_ is var p)
            {
                _bases[q.Id] = p.Base;
            }
        }
    }
}
public static partial class StationAuthorityLib
{

    public static long _int(object v)
    {
        return ((D.NumOrNull(v)) is { } t32_ ? D.ToInt(t32_) : default(long?)) ?? 0;
    }
}
