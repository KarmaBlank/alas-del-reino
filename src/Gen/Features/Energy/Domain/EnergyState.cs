// Traducido de features/energy/domain/energy_state.dart.
#nullable disable
namespace Worldloom.Features.Energy.Domain;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>Un tramo de hilo entre dos piezas ([a] &lt; [b]).</summary>
public partial class EnergyLink
{
    public readonly long A;
    public readonly long B;
    /// <summary>Hilos que costó y quién lo ató.</summary>
    public readonly long Cost;
    public readonly string Who;

    public EnergyLink(long a, long b, long cost, string who)
    {
        this.A = a;
        this.B = b;
        this.Cost = cost;
        this.Who = who;
    }

    public (long, long) Key
    {
        get => (A, B);
    }

    public DartList<object> ToJson()
    {
        return DartList<object>.Of(new object[] { A, B, Cost, Who });
    }

    public static EnergyLink FromJson(object v)
    {
        if ((!(D.IsList(v))) || D.AsList<object>(v).Length < 4)
        {
            return null;
        }
        var a = D.AsList<object>(v)[0];
        var b = D.AsList<object>(v)[1];
        var c = D.AsList<object>(v)[2];
        if ((!(D.IsNum(a))) || (!(D.IsNum(b))) || (!(D.IsNum(c))) || (D.Num(a) == D.Num(b)))
        {
            return null;
        }
        return new EnergyLink(System.Math.Min(D.ToInt(D.Num(a)), D.ToInt(D.Num(b))), System.Math.Max(D.ToInt(D.Num(a)), D.ToInt(D.Num(b))), D.ToInt(D.Num(c)), $"{D.S(D.AsList<object>(v)[3])}");
    }
}

/// <summary>
/// Una red: lo que está unido, lo que da y lo que pide
/// (`energia_y_maquinas.md` §5).
/// </summary>
public partial class EnergyNet
{
    public readonly DartList<long> Pieces;
    public double Supply = 0.0;
    public double Demand = 0.0;
    /// <summary>De [supply], lo que dan las fuentes gratis; el resto son calderas.</summary>
    public double Free = 0.0;

    public EnergyNet(DartList<long> pieces)
    {
        this.Pieces = pieces;
    }

    /// <summary>Qué tan fuerte queman las calderas (0–1): solo lo que falta.</summary>
    public double Burn
    {
        get => (Supply <= Free) ? 0.0 : D.Clamp((double)((Demand - Free) / (Supply - Free)), 0.0, 1.0);
    }

    /// <summary>Lo que falta (negativo: lo que sobra).</summary>
    public double Missing
    {
        get => Demand - Supply;
    }

    /// <summary>A qué velocidad trabaja lo suyo (0–1).</summary>
    public double Force
    {
        get => (Supply <= 0L) ? 0.0 : ((Demand <= Supply) ? 1.0 : Supply / Demand);
    }
}

/// <summary>
/// Los hilos de un mundo (`energia_y_maquinas.md` §4, §5, §9). Como
/// `StationState`: cada PC tiene su copia, decide el anfitrión
/// ([EnergyAuthority]) y todos aplican los cambios con [apply].
/// </summary>
public partial class EnergyState
{
    public readonly DartMap<(long, long), EnergyLink> Links = new DartMap<(long, long), EnergyLink>();
    public long Seq = 0;
    /// <summary>Los segundos de fuego que le quedan a cada caldera.</summary>
    public readonly DartMap<long, double> Fires = new DartMap<long, double>();
    /// <summary>Las máquinas forzadas y quién puso el cristal (§5.1).</summary>
    public readonly DartMap<long, string> Forced = new DartMap<long, string>();
    /// <summary>Sube al atar y desatar.</summary>
    public long Revision = 0;
    /// <summary>Las redes, numeradas solo cuando cambian los hilos.</summary>
    public readonly DartList<EnergyNet> Nets = new DartList<EnergyNet>();
    public readonly DartMap<long, EnergyNet> _netOf = new DartMap<long, EnergyNet>();
    public readonly DartMap<long, long> _ties = new DartMap<long, long>();
    public long _numbered = -1;
    /// <summary>Cuántas veces se numeraron (para las pruebas).</summary>
    public long Numberings = 0;

    public static (long, long) KeyOf(long a, long b)
    {
        return (a < b) ? (a, b) : (b, a);
    }

    public bool Linked(long a, long b)
    {
        return Links.ContainsKey(KeyOf(a, b));
    }

    public long TiesOf(long id)
    {
        _number();
        return _ties.Get(id) ?? 0;
    }

    /// <summary>La red de la pieza [id], o null si no tiene hilo.</summary>
    public EnergyNet NetOf(long id)
    {
        _number();
        return _netOf[id];
    }

    public void _number()
    {
        if (_numbered == Revision)
        {
            return;
        }
        _numbered = Revision;
        Numberings++;
        Nets.Clear();
        _netOf.Clear();
        _ties.Clear();
        var next = new DartMap<long, DartList<long>>();
        foreach (var l in Links.Values)
        {
            (next[l.A] ??= new DartList<long>()).Add(l.B);
            (next[l.B] ??= new DartList<long>()).Add(l.A);
        }
        foreach (var e in next.Entries)
        {
            _ties[D.L(e.Key)] = ((DartList<long>)(object)e.Value).Length;
            if (_netOf.ContainsKey(D.L(e.Key)))
            {
                continue;
            }
            var net = new EnergyNet(DartList<long>.Of(new long[] { D.L(e.Key) }));
            _netOf[D.L(e.Key)] = net;
            for (long i = 0; i < net.Pieces.Length; i++)
            {
                foreach (long o in next[net.Pieces[i]])
                {
                    if (_netOf.ContainsKey(o))
                    {
                        continue;
                    }
                    _netOf[o] = net;
                    net.Pieces.Add(o);
                }
            }
            Nets.Add(net);
        }
    }

    /// <summary>
    /// Revisa lo que da y lo que pide cada red. [supplyOf] y [working] solo
    /// se preguntan por lo que está unido.
    /// </summary>
    public void Measure(BuildState build, System.Func<long, EnergyRole, double> supplyOf, System.Func<long, EnergyRole, bool> working)
    {
        _number();
        foreach (var n in Nets)
        {
            double supply = 0.0;
            double demand = 0.0;
            double free = 0.0;
            foreach (long id in n.Pieces)
            {
                var p = build.Pieces[id];
                EnergyRole role = (p is null) ? (EnergyRole)(null) : (EnergyRole)(EnergyRules.RoleOf(p.Type));
                if ((role is null) || (role == EnergyRole.Post))
                {
                    continue;
                }
                if (role == EnergyRole.Boiler)
                {
                    if ((Fires.Get(id) ?? 0.0) > 0L)
                    {
                        supply += EnergyRules.BoilerOutput;
                    }
                }
                else if (EnergyRules.IsSource(role))
                {
                    double s = supplyOf(id, role);
                    supply += s;
                    free += s;
                }
                else if ((role == EnergyRole.Tower) && supplyOf(id, role) > 0L)
                {
                    // La torre terminada es una fuente más (`obras_grandes.md` §5).
                    supply += supplyOf(id, role);
                    free += supplyOf(id, role);
                }
                else if (working(id, role))
                {
                    demand += DemandOf(id, role);
                }
            }
            n.Supply = supply;
            n.Free = free;
            n.Demand = demand;
        }
    }

    /// <summary>La fuerza que le llega a la pieza [id] (0 sin hilo).</summary>
    public double ForceOf(long id)
    {
        return (NetOf(id) is { } t1_ ? ((double?)t1_.Force) : default(double?)) ?? 0.0;
    }

    /// <summary>Lo que pide la pieza [id] trabajando.</summary>
    public double DemandOf(long id, EnergyRole role)
    {
        return EnergyRules.DemandOf(role) * (Forced.ContainsKey(id) ? (double)(EnergyRules.ForcedDemand) : (double)(1L));
    }

    /// <summary>Lo que le faltaría a su red si se fuerza la pieza [id] (≤ 0: alcanza).</summary>
    public double MissingIfForced(long id, EnergyRole role, bool working)
    {
        var n = NetOf(id);
        if (n is null)
        {
            return 0.0;
        }
        double @base = EnergyRules.DemandOf(role);
        return n.Missing + @base * EnergyRules.ForcedDemand - (working ? (double)(DemandOf(id, role)) : (double)(0L));
    }

    /// <summary>A qué velocidad trabaja: su fuerza, el doble si está forzada.</summary>
    public double SpeedOf(long id)
    {
        return ForceOf(id) * (Forced.ContainsKey(id) ? (double)(EnergyRules.ForcedSpeed) : (double)(1L));
    }

    /// <summary>
    /// Pasan [dt] s de fuego. Cada PC lo cuenta igual; el anfitrión manda
    /// cuánto queda con cada combustible que entra.
    /// </summary>
    public void Burn(double dt)
    {
        foreach (var n in Nets)
        {
            double k = n.Burn;
            if (k <= 0L)
            {
                continue;
            }
            foreach (long id in n.Pieces)
            {
                double? f = Fires.Get(id);
                if ((f is not null) && f.Value > 0L)
                {
                    Fires[id] = System.Math.Max(0.0, f.Value - dt * k);
                }
            }
        }
    }

    /// <summary>Por qué no se puede atar [a] con [b], o null.</summary>
    public string TieProblem(BuildState build, long a, long b)
    {
        if (a == b)
        {
            return "Es la misma pieza";
        }
        var pa = build.Pieces[a];
        var pb = build.Pieces[b];
        EnergyRole ra = (pa is null) ? (EnergyRole)(null) : (EnergyRole)(EnergyRules.RoleOf(pa.Type));
        EnergyRole rb = (pb is null) ? (EnergyRole)(null) : (EnergyRole)(EnergyRules.RoleOf(pb.Type));
        if ((pa is null) || (pb is null) || (ra is null) || (rb is null))
        {
            return "Ahí no se ata el hilo";
        }
        if ((pa.Base != pb.Base) && (((build.Bases[pa.Base] is { } t2_ ? t2_.Carrier : default(string)) is not null) || ((build.Bases[pb.Base] is { } t3_ ? t3_.Carrier : default(string)) is not null)))
        {
            return "Eso se mueve: el hilo se cortaría";
        }
        if (SpanOf(build, a, b).Value > EnergyRules.SpanOf(pa.Type, pb.Type))
        {
            return "Muy lejos: pon un poste en el camino";
        }
        foreach (var it4_ in DartList<(long, PieceRecord)>.Of(new (long, PieceRecord)[] { (a, pa), (b, pb) }))
        {
            long id = it4_.Item1;
            var p = it4_.Item2;
            if (TiesOf(id) >= EnergyRules.MaxTies(p.Type))
            {
                return $"{p.Def.Name}: no le caben más hilos";
            }
        }
        return null;
    }

    /// <summary>Lo que mide el tramo de [a] a [b] (u, de pie a pie).</summary>
    public static double? SpanOf(BuildState build, long a, long b)
    {
        var pa = StationState.PositionOf(build, a);
        var pb = StationState.PositionOf(build, b);
        return ((pa is null) || (pb is null)) ? (double?)(null) : (double?)(pa.DistanceTo(pb));
    }

    public (long Crystals, long Gained, long Spent) Apply(DartMap<string, object> c, BuildState build, string me)
    {
        (long Crystals, long Gained, long Spent) nothing = (Crystals: 0L, Gained: 0L, Spent: 0L);
        long? s = ((D.NumOrNull(c["s"])) is { } t5_ ? D.ToInt(t5_) : default(long?));
        if (s is not null)
        {
            if (s.Value <= Seq)
            {
                return nothing;
            }
            Seq = s.Value;
        }
        switch (c["k"])
        {
            case "ene_ata":
                var l = EnergyLink.FromJson(c["l"]);
                if (l is null)
                {
                    return nothing;
                }
                Links[l.Key] = l;
                Revision++;
                return (Crystals: 0L, Gained: 0L, Spent: (l.Who == me) ? l.Cost : 0L);
            case "ene_suelta":
                var l2 = EnergyLink.FromJson(c["l"]);
                if ((l2 is null) || (Links.Remove(l2.Key) is null))
                {
                    return nothing;
                }
                Revision++;
                return (Crystals: 0L, Gained: (D.Eq(c["j"], me)) ? l2.Cost : 0L, Spent: 0L);
            case "ene_quema":
                long? id = ((D.NumOrNull(c["i"])) is { } t6_ ? D.ToInt(t6_) : default(long?));
                double? t = ((D.NumOrNull(c["t"])) is { } t7_ ? t7_ : default(double?));
                if ((id is null) || (t is null))
                {
                    return nothing;
                }
                Fires[id.Value] = t.Value;
                // Si salió de un cofre, se descuenta en todas las PCs.
                var from = build.Chests[((D.NumOrNull(c["c"])) is { } t8_ ? D.ToInt(t8_) : default(long?)) ?? (-1)];
                if ((from is not null) && (c["o"] is string))
                {
                    from.Remove((string)c["o"], ((D.NumOrNull(c["n"])) is { } t9_ ? D.ToInt(t9_) : default(long?)) ?? 1);
                    build.Revision++;
                }
                break;
            case "ene_fuerza":
                long? id2 = ((D.NumOrNull(c["i"])) is { } t10_ ? D.ToInt(t10_) : default(long?));
                if ((id2 is null) || Forced.ContainsKey(id2.Value))
                {
                    return nothing;
                }
                Forced[id2.Value] = $"{D.S(c["j"])}";
                return (Crystals: (D.Eq(c["j"], me)) ? -1L : 0L, Gained: 0L, Spent: 0L);
            case "ene_afloja":
                if (Forced.Remove(((D.NumOrNull(c["i"])) is { } t11_ ? D.ToInt(t11_) : default(long?))) is null)
                {
                    return nothing;
                }
                return (Crystals: (D.Eq(c["j"], me)) ? 1L : 0L, Gained: 0L, Spent: 0L);
            case "ene_apaga":
                Fires.RemoveOrNull(((D.NumOrNull(c["i"])) is { } t12_ ? D.ToInt(t12_) : default(long?)));
                break;
            case "ene_saca":
                var chest = build.Chests[((D.NumOrNull(c["c"])) is { } t13_ ? D.ToInt(t13_) : default(long?)) ?? (-1)];
                var item = c["o"];
                if ((chest is not null) && (item is string))
                {
                    chest.Add(((string)item), ((D.NumOrNull(c["n"])) is { } t14_ ? D.ToInt(t14_) : default(long?)) ?? 1);
                    build.Revision++;
                }
                break;
        }
        return nothing;
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l15_ =>
        {
            l15_["v"] = 1L;
            l15_["seq"] = Seq;
            l15_["hilos"] = D.Build(new DartList<DartList<object>>(), l16_ =>
            {
                foreach (var l in Links.Values)
                {
                    l16_.Add(l.ToJson());
                }
            });
            if (Forced.IsNotEmpty)
            {
                l15_["forzadas"] = D.Build(new DartList<DartList<object>>(), l17_ =>
                {
                    foreach (var e in Forced.Entries)
                    {
                        l17_.Add(DartList<object>.Of(new object[] { D.L(e.Key), ((string)(object)e.Value) }));
                    }
                });
            }
            l15_["fuegos"] = D.Build(new DartList<DartList<double>>(), l18_ =>
            {
                foreach (var e in Fires.Entries)
                {
                    l18_.Add(DartList<double>.Of(new double[] { D.L(e.Key), D.RoundToDouble(D.R(e.Value)) }));
                }
            });
        });
    }

    public void LoadJson(DartMap<string, object> m)
    {
        Links.Clear();
        Fires.Clear();
        Forced.Clear();
        foreach (var e in (D.AsList<object>(m["forzadas"])) ?? new DartList<object>())
        {
            if (e is var s19_ && D.ListIf(s19_) is { } t20_ && t20_.Length == 2 && D.NumIf(t20_[0]) is { } id && t20_[1] is string who)
            {
                Forced[D.ToInt(id)] = who;
            }
        }
        foreach (var e in (D.AsList<object>(m["fuegos"])) ?? new DartList<object>())
        {
            if (e is var s21_ && D.ListIf(s21_) is { } t22_ && t22_.Length == 2 && D.NumIf(t22_[0]) is { } id && D.NumIf(t22_[1]) is { } t)
            {
                Fires[D.ToInt(id)] = t;
            }
        }
        Seq = ((D.NumOrNull(m["seq"])) is { } t23_ ? D.ToInt(t23_) : default(long?)) ?? 0;
        foreach (var e in (D.AsList<object>(m["hilos"])) ?? new DartList<object>())
        {
            if (EnergyLink.FromJson(e) is var s24_ && s24_ is { } t25_ && t25_ is var l)
            {
                Links[l.Key] = l;
            }
        }
        Revision++;
    }
}

/// <summary>
/// Quien decide (`energia_y_maquinas.md` §9): el anfitrión, o uno mismo
/// jugando solo. Devuelve cambios numerados; no los aplica.
/// </summary>
public partial class EnergyAuthority
{
    public readonly EnergyState State;
    public readonly BuildState Build;
    public readonly string Host;
    public long _seq = 0;
    /// <summary>Lo que lleva cada taladro de su mena (0–1; no se guarda).</summary>
    public readonly DartMap<long, double> Progress = new DartMap<long, double>();
    public long _seenLayout = -1;
    public long _seenLinks = -1;
    /// <summary>
    /// Las cintas que salen de un taladro (`cintas.md` §6): si tiene una,
    /// todo va por ahí.
    /// </summary>
    public (System.Func<long, string, bool> Free, System.Func<long, bool> Has, System.Action<long, string> Put)? Belts;

    public EnergyAuthority(EnergyState state, BuildState build, string host = "0")
    {
        this.State = state;
        this.Build = build;
        this.Host = host;
    }

    public DartMap<string, object> _stamp(DartMap<string, object> c)
    {
        _seq = System.Math.Max(_seq, State.Seq) + 1;
        return D.Build(new DartMap<string, object>(), l26_ =>
        {
            l26_.AddAll(c);
            l26_["s"] = _seq;
        });
    }

    /// <summary>Atar o, si ya están unidas, desatar.</summary>
    public DartList<DartMap<string, object>> Handle(DartMap<string, object> req)
    {
        if (D.Eq(req["k"], "ene_echa"))
        {
            return _load(req);
        }
        if (D.Eq(req["k"], "ene_forzar"))
        {
            return _force(req);
        }
        if (!D.Eq(req["k"], "ene_hilo"))
        {
            return new DartList<DartMap<string, object>>();
        }
        long? a = ((D.NumOrNull(req["a"])) is { } t27_ ? D.ToInt(t27_) : default(long?));
        long? b = ((D.NumOrNull(req["b"])) is { } t28_ ? D.ToInt(t28_) : default(long?));
        var who = $"{D.S(req["j"] ?? "")}";
        if ((a is null) || (b is null))
        {
            return new DartList<DartMap<string, object>>();
        }
        var was = State.Links[EnergyState.KeyOf(a.Value, b.Value)];
        if (was is not null)
        {
            return DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
            {
                _stamp(new DartMap<string, object> { { "k", "ene_suelta" }, { "l", was.ToJson() }, { "j", who } }),
            });
        }
        if (State.TieProblem(Build, a.Value, b.Value) is not null)
        {
            return new DartList<DartMap<string, object>>();
        }
        long cost = EnergyRules.CostOf(EnergyState.SpanOf(Build, a.Value, b.Value).Value);
        if ((((D.NumOrNull(req["n"])) is { } t29_ ? D.ToInt(t29_) : default(long?)) ?? 0) < cost)
        {
            return new DartList<DartMap<string, object>>();
        }
        var (x, y) = EnergyState.KeyOf(a.Value, b.Value);
        return DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
        {
            _stamp(new DartMap<string, object>
            {
                { "k", "ene_ata" },
                { "l", DartList<object>.Of(new object[] { x, y, cost, who }) },
            }),
        });
    }

    /// <summary>Engastar el cristal o, si ya tiene, sacarlo (§5.1).</summary>
    public DartList<DartMap<string, object>> _force(DartMap<string, object> req)
    {
        long? id = ((D.NumOrNull(req["i"])) is { } t30_ ? D.ToInt(t30_) : default(long?));
        var who = $"{D.S(req["j"] ?? "")}";
        if (id is null)
        {
            return new DartList<DartMap<string, object>>();
        }
        if (State.Forced.ContainsKey(id.Value))
        {
            return DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
            {
                _stamp(new DartMap<string, object> { { "k", "ene_afloja" }, { "i", id.Value }, { "j", who } }),
            });
        }
        var p = Build.Pieces[id.Value];
        if ((p is null) || (!EnergyRules.CanForce(EnergyRules.RoleOf(p.Type))))
        {
            return new DartList<DartMap<string, object>>();
        }
        if ((State.TiesOf(id.Value) == 0) || ((D.NumOrNull(req["n"])) ?? 0L) < 1L)
        {
            return new DartList<DartMap<string, object>>();
        }
        return DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
        {
            _stamp(new DartMap<string, object> { { "k", "ene_fuerza" }, { "i", id.Value }, { "j", who } }),
        });
    }

    /// <summary>Echar a mano hasta [EnergyRules.handful] de un combustible.</summary>
    public DartList<DartMap<string, object>> _load(DartMap<string, object> req)
    {
        long? id = ((D.NumOrNull(req["i"])) is { } t31_ ? D.ToInt(t31_) : default(long?));
        var item = req["o"];
        if ((id is null) || (!(item is string)))
        {
            return new DartList<DartMap<string, object>>();
        }
        if ((Build.Pieces[id.Value] is { } t33_ ? t33_.Type : default(string)) != Pieces.Caldera)
        {
            return new DartList<DartMap<string, object>>();
        }
        long n = Loadable(State.Fires.Get(id.Value) ?? 0.0, ((string)item), (D.NumOrNull(req["n"])) ?? 0L);
        if (n <= 0)
        {
            return new DartList<DartMap<string, object>>();
        }
        return DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
        {
            _stamp(new DartMap<string, object>
            {
                { "k", "ene_quema" },
                { "i", id.Value },
                { "o", ((string)item) },
                { "n", n },
                { "j", $"{D.S(req["j"] ?? "")}" },
                { "t", (State.Fires.Get(id.Value) ?? 0.0) + EnergyRules.Fuel.Get(((string)item)).Value * n },
            }),
        });
    }

    /// <summary>Cuántos [item] caben en un fuego de [now] s, teniendo [have].</summary>
    public static long Loadable(double now, string item, double have)
    {
        double? each = EnergyRules.Fuel.Get(item);
        if (each is null)
        {
            return 0;
        }
        long room = D.Floor((((EnergyRules.FireMax - now) / each.Value) + 1e-9));
        return System.Math.Min(System.Math.Min(D.ToInt(have), EnergyRules.Handful), room);
    }

    /// <summary>
    /// Las calderas a punto de apagarse toman carbón de los cofres de al
    /// lado; las que se desarmaron se olvidan.
    /// </summary>
    public DartList<DartMap<string, object>> Stoke()
    {
        DartList<DartMap<string, object>> @out = new DartList<DartMap<string, object>>();
        foreach (long id in State.Fires.Keys)
        {
            if (!Build.Pieces.ContainsKey(id))
            {
                @out.Add(_stamp(new DartMap<string, object> { { "k", "ene_apaga" }, { "i", id } }));
            }
        }
        // Lo que ya se prometió en esta vuelta de cada cofre.
        var used = new DartMap<(long, string), long>();
        foreach (var n in State.Nets)
        {
            // Sin quien pida, o si alcanza con lo gratis, no se enciende nada.
            if (n.Demand <= n.Free)
            {
                continue;
            }
            foreach (long id in n.Pieces)
            {
                if ((Build.Pieces[id] is { } t35_ ? t35_.Type : default(string)) != Pieces.Caldera)
                {
                    continue;
                }
                double now = State.Fires.Get(id) ?? 0.0;
                if (now > 1L)
                {
                    continue;
                }
                (long, string)? got = _coalFor(id, used);
                if (got is null)
                {
                    continue;
                }
                used[got.Value] = (used.Get(got.Value) ?? 0) + 1;
                @out.Add(_stamp(new DartMap<string, object>
                {
                    { "k", "ene_quema" },
                    { "i", id },
                    { "c", got.Value.Item1 },
                    { "o", got.Value.Item2 },
                    { "n", 1L },
                    { "t", now + EnergyRules.Fuel.Get(got.Value.Item2).Value },
                }));
            }
        }
        return @out;
    }

    public (long, string)? _coalFor(long id, DartMap<(long, string), long> used)
    {
        var at = StationState.PositionOf(Build, id);
        if (at is null)
        {
            return null;
        }
        foreach (var item in EnergyRules.AutoFuel)
        {
            foreach (var it36_ in PostRules.ChestsFor(Build, id))
            {
                long cid = it36_.Item1;
                var c = it36_.Item2;
                double? d = (StationState.PositionOf(Build, cid) is { } t37_ ? t37_.DistanceTo(at) : default(double?));
                if ((d is null) || d.Value > PostRules.Reach)
                {
                    continue;
                }
                if (c.Count(item) > (used.Get((cid, item)) ?? 0))
                {
                    return (cid, item);
                }
            }
        }
        return null;
    }

    /// <summary>
    /// Los hilos de lo que se desarmó vuelven a quien los ató si está en la
    /// sala ([here]), o al anfitrión.
    /// </summary>
    public DartList<DartMap<string, object>> Prune(System.Func<string, bool> here)
    {
        if ((_seenLayout == Build.LayoutRev) && (_seenLinks == State.Revision))
        {
            return new DartList<DartMap<string, object>>();
        }
        _seenLayout = Build.LayoutRev;
        _seenLinks = State.Revision;
        return D.Build(new DartList<DartMap<string, object>>(), l38_ =>
        {
            foreach (var l in State.Links.Values)
            {
                if ((!Build.Pieces.ContainsKey(l.A)) || (!Build.Pieces.ContainsKey(l.B)))
                {
                    l38_.Add(_stamp(new DartMap<string, object>
                    {
                        { "k", "ene_suelta" },
                        { "l", l.ToJson() },
                        { "j", here(l.Who) ? l.Who : Host },
                    }));
                }
            }
            foreach (var e in State.Forced.Entries)
            {
                if (!Build.Pieces.ContainsKey(D.L(e.Key)))
                {
                    l38_.Add(_stamp(new DartMap<string, object>
                    {
                        { "k", "ene_afloja" },
                        { "i", D.L(e.Key) },
                        { "j", here(((string)(object)e.Value)) ? ((string)(object)e.Value) : Host },
                    }));
                }
            }
        });
    }

    /// <summary>¿Tiene dónde dejar una de [item]?</summary>
    public bool CanDrop(long id, string item)
    {
        return ((Belts is { } t39_ ? t39_.Has(id) : default(bool?)) ?? false) ? Belts.Value.Free(id, item) : ChestFor(id, item) is not null;
    }

    /// <summary>El cofre donde el taladro [id] deja una unidad de [item], o null.</summary>
    public long? ChestFor(long id, string item)
    {
        var p = Build.Pieces[id];
        var at = StationState.PositionOf(Build, id);
        if ((p is null) || (at is null))
        {
            return null;
        }
        foreach (var it40_ in PostRules.ChestsFor(Build, id))
        {
            long cid = it40_.Item1;
            var c = it40_.Item2;
            double? d = (StationState.PositionOf(Build, cid) is { } t41_ ? t41_.DistanceTo(at) : default(double?));
            if ((d is null) || d.Value > PostRules.Reach)
            {
                continue;
            }
            if (PostRules.Accepts(Build, cid, item) && c.RoomFor(item) > 0)
            {
                return cid;
            }
        }
        return null;
    }

    /// <summary>Avanza los taladros [dt] s. [oreOf]: la mena de su veta, o null.</summary>
    public DartList<DartMap<string, object>> Drill(double dt, System.Func<long, string> oreOf)
    {
        DartList<DartMap<string, object>> @out = new DartList<DartMap<string, object>>();
        foreach (var n in State.Nets)
        {
            double f = n.Force;
            if (f <= 0L)
            {
                continue;
            }
            foreach (long id in n.Pieces)
            {
                if ((Build.Pieces[id] is { } t43_ ? t43_.Type : default(string)) != Pieces.Taladro)
                {
                    continue;
                }
                var ore = oreOf(id);
                if (ore is null)
                {
                    continue;
                }
                double k = (Progress.Get(id) ?? 0.0) + ((dt * State.SpeedOf(id)) / EnergyRules.DrillSeconds);
                if (k >= 1L)
                {
                    bool onBelt = (Belts is { } t44_ ? t44_.Has(id) : default(bool?)) ?? false;
                    long? chest = onBelt ? (long?)(null) : (long?)(ChestFor(id, ore));
                    if (onBelt && Belts.Value.Free(id, ore))
                    {
                        k -= 1L;
                        Belts.Value.Put(id, ore);
                    }
                    else if (chest is null)
                    {
                        k = 1.0;
                        // lista, esperando lugar
                    }
                    else
                    {
                        k -= 1L;
                        @out.Add(_stamp(new DartMap<string, object>
                        {
                            { "k", "ene_saca" },
                            { "i", id },
                            { "c", chest.Value },
                            { "o", ore },
                            { "n", 1L },
                        }));
                    }
                }
                Progress[id] = System.Math.Min(k, 1.0);
            }
        }
        return @out;
    }
}
