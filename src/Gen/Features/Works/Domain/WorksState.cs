// Traducido de features/works/domain/works_state.dart.
#nullable disable
namespace Worldloom.Features.Works.Domain;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>Una ofrenda de un tramo: cualquier objeto que acepte (§4).</summary>
public partial class WorkGift
{
    public static readonly DartSet<string> _dishes = D.Build(new DartSet<string>(), l1_ =>
    {
        foreach (var d in Dishes.All)
        {
            l1_.AddAll(DartList<string>.Of(new string[] { d.Id, d.FineId }));
        }
    });
    public readonly string Id;
    public readonly string Label;
    public readonly long Amount;
    /// <summary>Los objetos que valen, o null si es una clase ([id]).</summary>
    public readonly DartSet<string> Items;

    public WorkGift(string id, string label, long amount, DartSet<string> items)
    {
        this.Id = id;
        this.Label = label;
        this.Amount = amount;
        this.Items = items;
    }

    public bool Accepts(string item)
    {
        return ((bool)(Id switch
        {
            "plato" => _dishes.Contains(item),
            "pescado" => FishCatalog.IsFish(item),
            _ => Items.Contains(item),
        }));
    }
}

/// <summary>Los números de las obras grandes (`obras_grandes.md`).</summary>
public static partial class WorksRules
{
    /// <summary>Segundos por pieza sin hilo y con los pulsos que pide.</summary>
    public const double SlowPiece = 3.0;
    /// <summary>Segundos por pieza sin hilo y con los pulsos que pide.</summary>
    public const double FastPiece = 0.6;
    public const double Demand = 6.0;
    public const double Output = 12.0;
    /// <summary>Quien firma las piezas que suben solas: nadie las paga ni las deshace.</summary>
    public const string Author = "obra";
    public static readonly DartList<DartList<WorkGift>> Gifts = DartList<DartList<WorkGift>>.Unmodifiable(new DartList<WorkGift>[]
    {
        DartList<WorkGift>.Unmodifiable(new WorkGift[]
        {
            new WorkGift("lena", "leña o carbón", 20L, DartSet<string>.Of(new string[] { "madera", "carbon", "carbon_mineral" })),
        }),
        DartList<WorkGift>.Unmodifiable(new WorkGift[]
        {
            new WorkGift("hierro", "lingotes de hierro", 12L, DartSet<string>.Of(new string[] { "lingote_hierro" })),
            new WorkGift("cobre", "lingotes de cobre", 12L, DartSet<string>.Of(new string[] { "lingote_cobre" })),
        }),
        DartList<WorkGift>.Unmodifiable(new WorkGift[]
        {
            new WorkGift("plato", "platos cocinados", 8L, null),
            new WorkGift("pescado", "pescados", 8L, null),
        }),
        DartList<WorkGift>.Unmodifiable(new WorkGift[]
        {
            new WorkGift("hilo", "hilo de urdimbre", 24L, DartSet<string>.Of(new string[] { "hilo_urdimbre" })),
            new WorkGift("brote", "brotes de luz", 6L, DartSet<string>.Of(new string[] { "brote_luz" })),
        }),
    });

    /// <summary>
    /// Lo que cuesta una pieza: la mitad que con el martillo (el corazón pone
    /// el resto), y a cambio desarmarla no devuelve nada.
    /// </summary>
    public static DartMap<string, long> CostOf(string type)
    {
        return D.Build(new DartMap<string, long>(), l3_ =>
        {
            foreach (var e in Pieces.Of(type).Cost.Entries)
            {
                l3_[((string)(object)e.Key)] = D.DivInt((D.L(e.Value) + 1), 2);
            }
        });
    }

    /// <summary>Piezas por segundo con la fuerza [force] (0–1) de su red.</summary>
    public static double Speed(double force)
    {
        return (1L / SlowPiece) + ((1L / FastPiece) - (1L / SlowPiece)) * D.Clamp((double)force, 0.0, 1.0);
    }
}

/// <summary>
/// Busca el sitio (u, v) de la torre en una ruina: el más llano de 40, lejos
/// de muros y calles. De a un candidato, para repartirlo entre cuadros.
/// </summary>
public partial class SpotSearch
{
    public const long Candidates = 40;
    public readonly global::Worldloom.Features.Villages.Domain.Village Village;
    /// <summary>El alto del suelo en (u, v), o null si es agua.</summary>
    public readonly System.Func<double, double, double?> GroundAt;
    public (double, double)? Best;
    public double _cost = DartDouble.Infinity;
    public long _k = 0;

    public SpotSearch(global::Worldloom.Features.Villages.Domain.Village village, System.Func<double, double, double?> groundAt)
    {
        this.Village = village;
        this.GroundAt = groundAt;
    }

    public bool Done
    {
        get => _k >= Candidates;
    }

    public void Step()
    {
        if (Done)
        {
            return;
        }
        const double half = 2.8;
        long k = _k++;
        // Espiral de Vogel: cubre el disco sin azar.
        double r = 5L + 26L * System.Math.Sqrt((k + 0.5) / Candidates);
        double a = k * 2.399963 + Village.Id;
        double u = r * System.Math.Cos(a);
        double w = r * System.Math.Sin(a);
        if (!Village.ClearOf(u, w, 4.5))
        {
            return;
        }
        double lo = DartDouble.Infinity;
        double hi = -DartDouble.Infinity;
        for (long i = -1; i <= 1; i++)
        {
            for (long j = -1; j <= 1; j++)
            {
                double? g = GroundAt(u + i * half, w + j * half);
                if (g is null)
                {
                    return;
                }
                lo = System.Math.Min(lo, g.Value);
                hi = System.Math.Max(hi, g.Value);
            }
        }
        double cost = (hi - lo) + r * 0.01;
        if (cost < _cost)
        {
            _cost = cost;
            Best = (u, w);
        }
    }
}

/// <summary>Una torre del mundo. Lo que falta sale de las piezas que hay.</summary>
public partial class Tower
{
    /// <summary>La ruina, su obra y la pieza del corazón.</summary>
    public readonly long Village;
    /// <summary>La ruina, su obra y la pieza del corazón.</summary>
    public readonly long Base;
    /// <summary>La ruina, su obra y la pieza del corazón.</summary>
    public readonly long Heart;
    /// <summary>Nivel de la grilla donde queda el piso.</summary>
    public readonly long Level;
    /// <summary>0 dormida, 1–4 el tramo en curso, 5 terminada.</summary>
    public long Stage = 0;
    /// <summary>Lo que pone el asiento bajo el pie (cimiento, escalones).</summary>
    public DartList<DartList<object>> Feet = new DartList<DartList<object>>();
    public readonly DartMap<string, long> Store = new DartMap<string, long>();
    public readonly DartMap<string, long> Given = new DartMap<string, long>();
    public readonly DartSet<string> Helpers = new DartSet<string>();

    public Tower(long village, long @base, long heart, long level)
    {
        this.Village = village;
        this.Base = @base;
        this.Heart = heart;
        this.Level = level;
    }

    public bool Done
    {
        get => Stage > TowerPlan.Stages;
    }

    public bool Rising
    {
        get => Stage > 0 && (!Done);
    }

    /// <summary>Las filas del tramo en curso, en el marco de la obra.</summary>
    public DartList<DartList<object>> Rows()
    {
        if (!Rising)
        {
            return new DartList<DartList<object>>();
        }
        const double o = -2.8;
        return D.Build(new DartList<DartList<object>>(), l4_ =>
        {
            if (Stage == 1)
            {
                l4_.AddAll(Feet);
            }
            foreach ((double H, string Type, double X, double Yaw, double Z) p in TowerPlan.All[Stage - 1].Placed(o, o, Level * BaseRules.WallHeight, 0L))
            {
                l4_.Add(ScaffoldOfBlueprints.Row(p));
            }
        });
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l5_ =>
        {
            l5_["v"] = Village;
            l5_["b"] = Base;
            l5_["c"] = Heart;
            l5_["n"] = Level;
            l5_["t"] = Stage;
            if (Feet.IsNotEmpty)
            {
                l5_["pie"] = Feet;
            }
            l5_["tiene"] = Store;
            l5_["dado"] = Given;
            l5_["gente"] = D.Also(Helpers.ToList(), o6_ => { o6_.Sort(); });
        });
    }

    public static Tower FromJson(object m)
    {
        if (!(D.IsMap(m)))
        {
            return null;
        }
        long? i(string k)
        {
            return ((D.NumOrNull(D.AsMap<object, object>(m)[k])) is { } t7_ ? D.ToInt(t7_) : default(long?));
        }
        long? v = i("v");
        long? b = i("b");
        long? c = i("c");
        long? n = i("n");
        if ((v is null) || (b is null) || (c is null) || (n is null))
        {
            return null;
        }
        DartMap<string, long> counts(object x)
        {
            return D.Build(new DartMap<string, long>(), l8_ =>
            {
                if (D.IsMap(x))
                {
                    foreach (var e in D.AsMap<object, object>(x).Entries)
                    {
                        if (D.IsNum(e.Value))
                        {
                            l8_[$"{D.S(e.Key)}"] = D.ToInt((D.Num(e.Value)));
                        }
                    }
                }
            });
        }
        var o9_ = new Tower(v.Value, b.Value, c.Value, n.Value);
        o9_.Stage = D.Clamp((i("t") ?? 0), 0L, TowerPlan.Stages + 1);
        o9_.Feet = _rows(D.AsMap<object, object>(m)["pie"]);
        o9_.Store.AddAll(counts(D.AsMap<object, object>(m)["tiene"]));
        o9_.Given.AddAll(counts(D.AsMap<object, object>(m)["dado"]));
        o9_.Helpers.AddAll(D.Build(new DartList<string>(), l10_ =>
        {
            foreach (var g in (D.AsList<object>(D.AsMap<object, object>(m)["gente"])) ?? new DartList<object>())
            {
                l10_.Add($"{D.S(g)}");
            }
        }));
        return o9_;
    }

    public static DartList<DartList<object>> _rows(object x)
    {
        return D.Build(new DartList<DartList<object>>(), l11_ =>
        {
            if (D.IsList(x))
            {
                foreach (var r in D.AsList<object>(x))
                {
                    if (D.IsList(r))
                    {
                        l11_.Add(D.AsList<object>(r).Cast<object>());
                    }
                }
            }
        });
    }
}

/// <summary>
/// Las torres de un mundo (`obras.json`). Decide el anfitrión
/// ([WorksAuthority]); todos aplican los cambios.
/// </summary>
public partial class WorksState
{
    public readonly DartMap<long, Tower> Towers = new DartMap<long, Tower>();
    public long Seq = 0;

    public bool AllDone
    {
        get => Towers.IsNotEmpty && Towers.Values.Every((Tower t) => t.Done);
    }

    public Tower OfHeart(long piece)
    {
        foreach (var t in Towers.Values)
        {
            if (t.Heart == piece)
            {
                return t;
            }
        }
        return null;
    }

    /// <summary>Aplica un cambio; devuelve lo que gasta [me] de su mochila.</summary>
    public DartMap<string, long> Apply(DartMap<string, object> c, BuildState build, string me)
    {
        long? s = ((D.NumOrNull(c["s"])) is { } t12_ ? D.ToInt(t12_) : default(long?));
        if (s is not null)
        {
            if (s.Value <= Seq)
            {
                return new DartMap<string, long>();
            }
            Seq = s.Value;
        }
        if (D.Eq(c["k"], "ob_nace"))
        {
            var t2 = Tower.FromJson(c["o"]);
            if (t2 is not null)
            {
                Towers[t2.Village] = t2;
            }
            return new DartMap<string, long>();
        }
        var t = Towers.GetN(((D.NumOrNull(c["v"])) is { } t13_ ? D.ToInt(t13_) : default(long?)));
        if (t is null)
        {
            return new DartMap<string, long>();
        }
        switch (c["k"])
        {
            case "ob_despierta":
                t.Stage = System.Math.Max(1L, t.Stage);
                t.Feet = Tower._rows(c["pie"]);
                t.Helpers.Add($"{D.S(c["nombre"] ?? "")}");
                break;
            case "ob_entrega":
                var items = c["o"];
                if (!(D.IsMap(items)))
                {
                    return new DartMap<string, long>();
                }
                var chest = build.Chests[((D.NumOrNull(c["c"])) is { } t14_ ? D.ToInt(t14_) : default(long?)) ?? (-1)];
                var @out = new DartMap<string, long>();
                foreach (var e in D.AsMap<object, object>(items).Entries)
                {
                    var item = $"{D.S(e.Key)}";
                    long n = D.ToInt((D.Num(e.Value)));
                    _receive(t, item, n);
                    if (chest is { } t15_) t15_.Remove(item, n);
                    @out[item] = n;
                }
                if (chest is not null)
                {
                    build.Revision++;
                }
                var who = c["nombre"];
                if ((who is string) && DartString.IsNotEmpty(((string)who)))
                {
                    t.Helpers.Add(((string)who));
                }
                if ((chest is null) && (D.Eq(c["j"], me)))
                {
                    return @out;
                }
                break;
            case "ob_gasta":
                var items2 = c["o"];
                if (!(D.IsMap(items2)))
                {
                    return new DartMap<string, long>();
                }
                foreach (var e in D.AsMap<object, object>(items2).Entries)
                {
                    long left = (t.Store.Get(D.As<string>(e.Key)) ?? 0) - D.ToInt((D.Num(e.Value)));
                    if (left > 0)
                    {
                        t.Store[$"{D.S(e.Key)}"] = left;
                    }
                    else
                    {
                        t.Store.RemoveOrNull(e.Key);
                    }
                }
                break;
            case "ob_tramo":
                t.Stage = D.ToInt((D.Num(c["t"])));
                t.Given.Clear();
                break;
        }
        return new DartMap<string, long>();
    }

    /// <summary>Primero la ofrenda, después las piezas.</summary>
    public static void _receive(Tower t, string item, long n)
    {
        long left = n;
        if (t.Rising)
        {
            foreach (var g in WorksRules.Gifts[t.Stage - 1])
            {
                if (!g.Accepts(item))
                {
                    continue;
                }
                long take = System.Math.Min(left, g.Amount - (t.Given.Get(g.Id) ?? 0));
                if (take <= 0)
                {
                    continue;
                }
                t.Given[g.Id] = (t.Given.Get(g.Id) ?? 0) + take;
                left -= take;
            }
        }
        if (left > 0)
        {
            t.Store[item] = (t.Store.Get(item) ?? 0) + left;
        }
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "v", 1L },
            { "s", Seq },
            { "torres", D.Build(new DartList<DartMap<string, object>>(), l16_ =>
            {
                foreach (var t in Towers.Values)
                {
                    l16_.Add(t.ToJson());
                }
            }) },
        };
    }

    public void LoadJson(DartMap<string, object> m)
    {
        Seq = D.ToInt(((D.NumOrNull(m["s"])) ?? 0L));
        Towers.Clear();
        foreach (var e in (D.AsList<object>(m["torres"])) ?? new DartList<object>())
        {
            var t = Tower.FromJson(e);
            if (t is not null)
            {
                Towers[t.Village] = t;
            }
        }
    }
}

/// <summary>Lo que le falta a un tramo: piezas (por material) y ofrendas.</summary>
public partial class WorkNeeds
{
    public readonly DartMap<string, long> Items;
    public readonly DartList<(WorkGift, long)> Gifts;
    /// <summary>Piezas que faltan subir.</summary>
    public readonly long Pieces;

    public WorkNeeds(DartMap<string, long> items, DartList<(WorkGift, long)> gifts, long pieces)
    {
        this.Items = items;
        this.Gifts = gifts;
        this.Pieces = pieces;
    }

    public bool IsEmpty
    {
        get => Items.IsEmpty && Gifts.IsEmpty;
    }

    /// <summary>Cuántos [item] sirven todavía.</summary>
    public long RoomFor(string item)
    {
        long n = Items.Get(item) ?? 0;
        foreach (var it17_ in Gifts)
        {
            var g = it17_.Item1;
            long left = it17_.Item2;
            if (g.Accepts(item))
            {
                n += left;
            }
        }
        return n;
    }
}

/// <summary>Decide sobre las obras (el anfitrión o quien juega solo).</summary>
public partial class WorksAuthority
{
    public readonly WorksState State;
    public readonly BuildState Build;
    public long _s = 0;

    public WorksAuthority(WorksState state, BuildState build)
    {
        this.State = state;
        this.Build = build;
    }

    public DartMap<string, object> _stamp(DartMap<string, object> c)
    {
        _s = System.Math.Max(_s, State.Seq) + 1;
        return D.Build(new DartMap<string, object>(), l18_ =>
        {
            l18_.AddAll(c);
            l18_["s"] = _s;
        });
    }

    /// <summary>El andamio del tramo en curso, o null si no hay.</summary>
    public ScaffoldOfBlueprints ScaffoldOf(Tower t)
    {
        foreach (var sc in Build.Scaffolds.Values)
        {
            if ((sc.Base == t.Base) && (sc.Name == NameOf(t.Stage)))
            {
                return sc;
            }
        }
        return null;
    }

    public static string NameOf(long stage)
    {
        return $"Torre del hilo, tramo {stage}";
    }

    public static string _key(string type, double x, double z, double h)
    {
        return $"{type}:{D.Round((x * 50L))}:{D.Round((z * 50L))}:{D.Round((h * 50L))}";
    }

    /// <summary>Las filas del tramo que todavía no están puestas.</summary>
    public DartList<DartList<object>> Missing(Tower t)
    {
        var have = D.Build(new DartSet<string>(), l19_ =>
        {
            foreach (var p in Build.PiecesOf(t.Base))
            {
                l19_.Add(_key(p.Type, p.X, p.Z, p.H));
            }
        });
        double d(object o)
        {
            return (D.Num(o));
        }
        return D.Build(new DartList<DartList<object>>(), l20_ =>
        {
            foreach (var r in t.Rows())
            {
                if (!have.Contains(_key($"{D.S(r[0])}", d(r[1]), d(r[2]), d(r[3]))))
                {
                    l20_.Add(r);
                }
            }
        });
    }

    public WorkNeeds NeedsOf(Tower t)
    {
        if (!t.Rising)
        {
            return new WorkNeeds(new DartMap<string, long>(), new DartList<(WorkGift, long)>(), 0L);
        }
        var sc = ScaffoldOf(t);
        var cost = new DartMap<string, long>();
        foreach ((double H, string Type, double X, double Yaw, double Z) p in (sc is { } t21_ ? t21_.Pending.Values : default(IEnumerable<(double H, string Type, double X, double Yaw, double Z)>)) ?? new DartList<(double H, string Type, double X, double Yaw, double Z)>())
        {
            foreach (var e in WorksRules.CostOf(p.Type).Entries)
            {
                cost[((string)(object)e.Key)] = (cost.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
            }
        }
        return new WorkNeeds(D.Build(new DartMap<string, long>(), l22_ =>
        {
            foreach (var e in cost.Entries)
            {
                if (D.L(e.Value) > (t.Store.Get(((string)(object)e.Key)) ?? 0))
                {
                    l22_[((string)(object)e.Key)] = D.L(e.Value) - (t.Store.Get(((string)(object)e.Key)) ?? 0);
                }
            }
        }), D.Build(new DartList<(WorkGift, long)>(), l23_ =>
        {
            foreach (var g in WorksRules.Gifts[t.Stage - 1])
            {
                if ((t.Given.Get(g.Id) ?? 0) < g.Amount)
                {
                    l23_.Add((g, g.Amount - (t.Given.Get(g.Id) ?? 0)));
                }
            }
        }), (sc is { } t24_ ? ((long?)t24_.Pending.Length) : default(long?)) ?? 0);
    }

    /// <summary>Lo que se entrega de [have] (la mochila), lo que sirva.</summary>
    public static DartMap<string, long> OfferOf(WorkNeeds needs, DartMap<string, long> have)
    {
        var items = D.Build(new DartMap<string, long>(), l25_ =>
        {
            l25_.AddAll(needs.Items);
        });
        var gifts = D.Build(new DartMap<WorkGift, long>(), l26_ =>
        {
            foreach (var it27_ in needs.Gifts)
            {
                var g = it27_.Item1;
                long n = it27_.Item2;
                l26_[g] = n;
            }
        });
        var @out = new DartMap<string, long>();
        foreach (var e in have.Entries)
        {
            long left = D.L(e.Value);
            foreach (var g in gifts.Keys)
            {
                if (!g.Accepts(((string)(object)e.Key)))
                {
                    continue;
                }
                long n2 = System.Math.Min(left, gifts.Get(g).Value);
                gifts[g] = gifts.Get(g).Value - n2;
                left -= n2;
            }
            long n = System.Math.Min(left, items.Get(((string)(object)e.Key)) ?? 0);
            left -= n;
            if (left < D.L(e.Value))
            {
                @out[((string)(object)e.Key)] = D.L(e.Value) - left;
            }
        }
        return @out;
    }

    /// <summary>Un pedido de un jugador: despertar o entregar.</summary>
    public DartList<DartMap<string, object>> Handle(DartMap<string, object> req)
    {
        var t = State.Towers.GetN(((D.NumOrNull(req["v"])) is { } t28_ ? D.ToInt(t28_) : default(long?)));
        if (t is null)
        {
            return new DartList<DartMap<string, object>>();
        }
        if ((D.Eq(req["k"], "ob_despertar")) && (t.Stage == 0))
        {
            return DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
            {
                _stamp(new DartMap<string, object>
                {
                    { "k", "ob_despierta" },
                    { "v", t.Village },
                    { "pie", req["pie"] },
                    { "nombre", req["nombre"] },
                }),
            });
        }
        var items = req["o"];
        if ((!D.Eq(req["k"], "ob_dar")) || (!(D.IsMap(items))) || (!t.Rising))
        {
            return new DartList<DartMap<string, object>>();
        }
        var give = OfferOf(NeedsOf(t), D.Build(new DartMap<string, long>(), l29_ =>
        {
            foreach (var e in D.AsMap<object, object>(items).Entries)
            {
                l29_[$"{D.S(e.Key)}"] = D.ToInt((D.Num(e.Value)));
            }
        }));
        if (give.IsEmpty)
        {
            return new DartList<DartMap<string, object>>();
        }
        return DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
        {
            _stamp(new DartMap<string, object>
            {
                { "k", "ob_entrega" },
                { "v", t.Village },
                { "o", give },
                { "j", req["j"] },
                { "nombre", req["nombre"] },
            }),
        });
    }

    /// <summary>Toma de los cofres [near] lo que falta, de a [handful] por objeto.</summary>
    public DartList<DartMap<string, object>> Pull(Tower t, IEnumerable<long> near, long handful = 10)
    {
        DartList<DartMap<string, object>> @out = new DartList<DartMap<string, object>>();
        var needs = NeedsOf(t);
        if (needs.IsEmpty)
        {
            return @out;
        }
        foreach (long cid in near)
        {
            var chest = Build.Chests[cid];
            if ((chest is null) || chest.IsEmpty)
            {
                continue;
            }
            var has = new DartMap<string, long>();
            foreach (var s in chest.Slots)
            {
                if ((s is null) || needs.RoomFor(s.Id) <= 0)
                {
                    continue;
                }
                has[s.Id] = System.Math.Min((has.Get(s.Id) ?? 0) + s.Count, handful);
            }
            var give = OfferOf(needs, has);
            if (give.IsEmpty)
            {
                continue;
            }
            @out.Add(_stamp(new DartMap<string, object> { { "k", "ob_entrega" }, { "v", t.Village }, { "c", cid }, { "o", give } }));
            break;
            // el que sigue, en la próxima vuelta: ya cambió lo que falta
        }
        return @out;
    }

    /// <summary>La próxima pieza que se puede pagar, de abajo hacia arriba.</summary>
    public (long, DartMap<string, long>)? Next(Tower t, DartSet<long> skip = null)
    {
        skip ??= new DartSet<long>();
        var sc = ScaffoldOf(t);
        if (sc is null)
        {
            return null;
        }
        (long, DartMap<string, long>)? best = default;
        double bh = DartDouble.Infinity;
        long bi = D.Shl(1L, 30);
        foreach (var e in sc.Pending.Entries)
        {
            double h = (((double H, string Type, double X, double Yaw, double Z))(object)e.Value).H;
            if (h > bh + 1e-6 || (h > bh - 1e-6 && D.L(e.Key) > bi))
            {
                continue;
            }
            if (skip.Contains(D.L(e.Key)))
            {
                continue;
            }
            var cost = WorksRules.CostOf((((double H, string Type, double X, double Yaw, double Z))(object)e.Value).Type);
            if (cost.Entries.Any((DartMapEntry<string, long> c) => (t.Store.Get(((string)(object)c.Key)) ?? 0) < D.L(c.Value)))
            {
                continue;
            }
            best = (D.L(e.Key), cost);
            bh = h;
            bi = D.L(e.Key);
        }
        return best;
    }

    public DartMap<string, object> Spend(Tower t, DartMap<string, long> cost)
    {
        return _stamp(new DartMap<string, object> { { "k", "ob_gasta" }, { "v", t.Village }, { "o", cost } });
    }

    public DartMap<string, object> Born(Tower t)
    {
        return _stamp(new DartMap<string, object> { { "k", "ob_nace" }, { "o", t.ToJson() } });
    }

    /// <summary>El tramo que sigue, si este ya está.</summary>
    public DartMap<string, object> Advance(Tower t)
    {
        if ((!t.Rising) || (ScaffoldOf(t) is not null) || (!NeedsOf(t).IsEmpty))
        {
            return null;
        }
        return _stamp(new DartMap<string, object> { { "k", "ob_tramo" }, { "v", t.Village }, { "t", t.Stage + 1 } });
    }
}

/// <summary>
/// Lo que se guardó en dos archivos y pudo quedar a medias
/// (`obras_grandes.md` §7).
/// </summary>
public static partial class WorksRepair
{

    /// <summary>Torres cuyo corazón ya no está en la obra: se vuelven a poner.</summary>
    public static DartList<long> Lost(WorksState s, BuildState b)
    {
        return D.Build(new DartList<long>(), l30_ =>
        {
            foreach (var t in s.Towers.Values)
            {
                if (((b.Pieces[t.Heart] is { } t32_ ? t32_.Type : default(string)) != Pieces.CorazonTorre) || ((b.Pieces[t.Heart] is { } t34_ ? ((long?)t34_.Base) : default(long?)) != t.Base))
                {
                    l30_.Add(t.Village);
                }
            }
        });
    }

    /// <summary>Un corazón de la obra sin torre, a menos de [reach] de [at].</summary>
    public static PieceRecord Orphan(WorksState s, BuildState b, Vector3 at, double reach = 60.0)
    {
        foreach (var @base in b.Bases.Values)
        {
            if (@base.Center.DistanceTo(at) > reach)
            {
                continue;
            }
            foreach (var p in b.PiecesOf(@base.Id))
            {
                if ((p.Type == Pieces.CorazonTorre) && (s.OfHeart(p.Id) is null))
                {
                    return p;
                }
            }
        }
        return null;
    }
}

/// <summary>Los arcos entre torres terminadas (§6): el árbol más corto.</summary>
public static partial class WorksWeave
{

    public static DartList<(long, long)> Pairs(long n, System.Func<long, long, double> far)
    {
        if (n < 2)
        {
            return new DartList<(long, long)>();
        }
        var inTree = DartSet<long>.Of(new long[] { 0L });
        DartList<(long, long)> @out = new DartList<(long, long)>();
        while (inTree.Length < n)
        {
            long a = -1;
            long b = -1;
            double d = DartDouble.Infinity;
            foreach (long i in inTree)
            {
                for (long j = 0; j < n; j++)
                {
                    if (inTree.Contains(j))
                    {
                        continue;
                    }
                    double x = far(i, j);
                    if (x < d)
                    {
                        d = x;
                        a = i;
                        b = j;
                    }
                }
            }
            inTree.Add(b);
            @out.Add((a, b));
        }
        return @out;
    }
}
