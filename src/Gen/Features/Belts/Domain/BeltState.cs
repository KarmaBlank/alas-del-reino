// Traducido de features/belts/domain/belt_state.dart.
#nullable disable
namespace Worldloom.Features.Belts.Domain;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>Un tramo de cinta que lleva de la pieza [from] a la [to] (`cintas.md`).</summary>
public partial class Belt
{
    public readonly long From;
    public readonly long To;
    /// <summary>Cintas que costó y quién la tendió.</summary>
    public readonly long Cost;
    public readonly string Who;
    public readonly double Length;
    /// <summary>Lo único que lleva, o null si lleva de todo.</summary>
    public string Only;
    /// <summary>La carga, de la primera en llegar a la última en subir.</summary>
    public readonly DartList<string> Items = new DartList<string>();
    /// <summary>
    /// `gaps[0]` es lo que le falta a la primera para llegar; `gaps[i]`, lo
    /// que hay entre la `i − 1` y la `i`.
    /// </summary>
    public readonly DartList<double> Gaps = new DartList<double>();
    public double _sum = 0.0;
    /// <summary>La última que subió: para alternar.</summary>
    public string Last;

    public Belt(long from, long to, long cost, string who, double length)
    {
        this.From = from;
        this.To = to;
        this.Cost = cost;
        this.Who = who;
        this.Length = length;
    }

    public (long, long) Key
    {
        get => (From, To);
    }

    /// <summary>Lo libre desde el comienzo hasta la última cosa (u).</summary>
    public double Tail
    {
        get => Items.IsEmpty ? DartDouble.Infinity : Length - _sum;
    }

    public bool Open
    {
        get => Tail >= BeltRules.Spacing - 1e-6;
    }

    public bool Ready
    {
        get => Items.IsNotEmpty && D.R(Gaps.First) <= 1e-6;
    }

    /// <summary>¿Algo avanza?</summary>
    public bool Moving
    {
        get => _firstLoose >= 0;
    }

    public long _firstLoose
    {
        get
        {
            for (long i = 0; i < Gaps.Length; i++)
            {
                if (Gaps[i] > ((i == 0) ? (double)(0L) : (double)(BeltRules.Spacing)) + 1e-6)
                {
                    return i;
                }
            }
            return -1;
        }
    }

    /// <summary>
    /// Todo avanza [d] u. Se toca una sola distancia: la primera con lugar
    /// por delante arrastra a las que vienen detrás.
    /// </summary>
    public void Advance(double d)
    {
        while (d > 1e-9)
        {
            long i = _firstLoose;
            if (i < 0)
            {
                return;
            }
            double room = Gaps[i] - ((i == 0) ? (double)(0L) : (double)(BeltRules.Spacing));
            double m = System.Math.Min(room, d);
            Gaps[i] -= m;
            _sum -= m;
            d -= m;
        }
    }

    public void Push(string item)
    {
        double gap = Items.IsEmpty ? Length : System.Math.Max(0.0, Length - _sum);
        Items.Add(item);
        Gaps.Add(gap);
        _sum += gap;
        Last = item;
    }

    public string Pop()
    {
        if (Items.IsEmpty)
        {
            return null;
        }
        var it = Items.RemoveAt(0L);
        double g = Gaps.RemoveAt(0L);
        if (Gaps.IsNotEmpty)
        {
            Gaps[0] += g;
        }
        else
        {
            _sum = 0.0;
        }
        return it;
    }

    /// <summary>
    /// Dónde va cada cosa desde el comienzo (u), [ahead] u más adelante de lo
    /// que dice la cuenta (para dibujar entre pasos).
    /// </summary>
    public DartList<double> Places(double ahead)
    {
        DartList<double> @out = new DartList<double>();
        double at = Length;
        double slack = 0.0;
        for (long i = 0; i < Gaps.Length; i++)
        {
            at -= Gaps[i];
            slack += System.Math.Max(0.0, Gaps[i] - ((i == 0) ? (double)(0L) : (double)(BeltRules.Spacing)));
            @out.Add(D.Clamp((double)(at + System.Math.Min(ahead, slack)), 0.0, Length));
        }
        return @out;
    }

    public DartMap<string, long> Load
    {
        get
        {
            var @out = new DartMap<string, long>();
            foreach (var i in Items)
            {
                @out[i] = (@out.Get(i) ?? 0) + 1;
            }
            return @out;
        }
    }

    public DartList<object> ToJson()
    {
        return DartList<object>.Of(new object[]
        {
            From,
            To,
            Cost,
            Who,
            Length,
            Only,
            Items,
            D.Build(new DartList<double>(), l1_ =>
            {
                foreach (double g in Gaps)
                {
                    l1_.Add(DartDouble.Parse(D.ToStringAsFixed(g, 3L)));
                }
            }),
        });
    }

    public static Belt FromJson(object v)
    {
        if ((!(D.IsList(v))) || D.AsList<object>(v).Length < 8)
        {
            return null;
        }
        var a = D.AsList<object>(v)[0];
        var b = D.AsList<object>(v)[1];
        var c = D.AsList<object>(v)[2];
        var len = D.AsList<object>(v)[4];
        var items = D.AsList<object>(v)[6];
        var gaps = D.AsList<object>(v)[7];
        if ((!(D.IsNum(a))) || (!(D.IsNum(b))) || (!(D.IsNum(c))) || (!(D.IsNum(len))) || (D.Num(a) == D.Num(b)))
        {
            return null;
        }
        if (D.Num(len) <= 0L || (!(D.IsList(items))) || (!(D.IsList(gaps))))
        {
            return null;
        }
        if (D.AsList<object>(items).Length != D.AsList<object>(gaps).Length)
        {
            return null;
        }
        var @out = new Belt(D.ToInt(D.Num(a)), D.ToInt(D.Num(b)), D.ToInt(D.Num(c)), $"{D.S(D.AsList<object>(v)[3])}", D.Num(len));
        @out.Only = (string)D.AsList<object>(v)[5];
        for (long i = 0; i < D.AsList<object>(items).Length; i++)
        {
            var g = D.AsList<object>(gaps)[i];
            if ((!(D.AsList<object>(items)[i] is string)) || (!(D.IsNum(g))))
            {
                return null;
            }
            @out.Items.Add((string)D.AsList<object>(items)[i]);
            @out.Gaps.Add(System.Math.Max(0.0, D.Num(g)));
            @out._sum += D.R(@out.Gaps.Last);
        }
        if (@out.Items.IsNotEmpty)
        {
            @out.Last = ((string)(object)@out.Items.Last);
        }
        return @out;
    }
}

/// <summary>
/// Las cintas de un mundo (`cintas.md` §8). Cada PC tiene su copia, decide
/// el anfitrión ([BeltAuthority]) y todos aplican los cambios con [apply].
/// </summary>
public partial class BeltState
{
    public readonly DartMap<(long, long), Belt> Belts = new DartMap<(long, long), Belt>();
    public long Seq = 0;
    /// <summary>Sube al tender, recoger o cambiar qué lleva una cinta.</summary>
    public long Revision = 0;
    public readonly DartMap<long, DartList<Belt>> _out = new DartMap<long, DartList<Belt>>();
    public readonly DartMap<long, DartList<Belt>> _in = new DartMap<long, DartList<Belt>>();
    public long _indexed = -1;
    /// <summary>Lo que iba de sobra del último paso (s).</summary>
    public double Rest = 0.0;

    public void _index()
    {
        if (_indexed == Revision)
        {
            return;
        }
        _indexed = Revision;
        _out.Clear();
        _in.Clear();
        foreach (var b in Belts.Values)
        {
            (_out[b.From] ??= new DartList<Belt>()).Add(b);
            (_in[b.To] ??= new DartList<Belt>()).Add(b);
        }
    }

    public DartList<Belt> OutOf(long id)
    {
        _index();
        return _out[id] ?? new DartList<Belt>();
    }

    public DartList<Belt> Into(long id)
    {
        _index();
        return _in[id] ?? new DartList<Belt>();
    }

    public long TiesOf(long id)
    {
        return OutOf(id).Length + Into(id).Length;
    }

    /// <summary>Pasan [dt] s. [each] corre después de cada paso fijo.</summary>
    public void Advance(double dt, System.Action each = null)
    {
        Rest += System.Math.Min(dt, 0.5);
        while (Rest >= BeltRules.Step - 1e-9)
        {
            Rest -= BeltRules.Step;
            foreach (var b in Belts.Values)
            {
                b.Advance(BeltRules.Speed * BeltRules.Step);
            }
            if (each is { } t2_) t2_();
        }
        if (Rest < 0L)
        {
            Rest = 0.0;
        }
    }

    /// <summary>Dónde se apoya la banda en la pieza [id], mirando hacia [other].</summary>
    public static Vector3 Anchor(BuildState build, long id, Vector3 other)
    {
        var p = build.Pieces[id];
        var at = StationState.PositionOf(build, id);
        var up = (build.Bases.GetN((p is { } t4_ ? ((long?)t4_.Base) : default(long?))) is { } t3_ ? t3_.Frame.Up : default(Vector3));
        if ((p is null) || (at is null) || (up is null))
        {
            return null;
        }
        var to = other - at;
        var flat = to - (up * to.Dot(up));
        double r = (p.Type == Pieces.Rodillo) ? 0.0 : p.Def.Radius * 0.85;
        if (flat.Length2 > 1e-9)
        {
            flat.Normalize();
        }
        return at + (flat * r) + (up * BeltRules.Height);
    }

    /// <summary>Las dos puntas de un tramo entre [a] y [b].</summary>
    public static (Vector3, Vector3)? EndsOf(BuildState build, long a, long b)
    {
        var pa = StationState.PositionOf(build, a);
        var pb = StationState.PositionOf(build, b);
        if ((pa is null) || (pb is null))
        {
            return null;
        }
        return (Anchor(build, a, pb), Anchor(build, b, pa));
    }

    /// <summary>Por qué no se puede tender de [a] a [b], o null.</summary>
    public string TieProblem(BuildState build, long a, long b)
    {
        if (a == b)
        {
            return "Es la misma pieza";
        }
        var pa = build.Pieces[a];
        var pb = build.Pieces[b];
        if ((pa is null) || (pb is null))
        {
            return "Ahí no va una cinta";
        }
        var ea = BeltRules.EndOf(pa.Type);
        var eb = BeltRules.EndOf(pb.Type);
        if ((ea is null) || (eb is null))
        {
            return WhyNot((ea is null) ? pa.Type : pb.Type);
        }
        if (eb == BeltEnd.Drill)
        {
            return "El taladro solo saca: empieza en él";
        }
        if (Belts.ContainsKey((b, a)))
        {
            return "Ya hay una cinta al revés";
        }
        if ((pa.Base != pb.Base) && (((build.Bases[pa.Base] is { } t5_ ? t5_.Carrier : default(string)) is not null) || ((build.Bases[pb.Base] is { } t6_ ? t6_.Carrier : default(string)) is not null)))
        {
            return "Eso se mueve: la cinta se cortaría";
        }
        var (p, q) = EndsOf(build, a, b).Value;
        double len = p.DistanceTo(q);
        if (len > BeltRules.MaxSpan)
        {
            return "Muy lejos: pon un rodillo en el camino";
        }
        if (len < BeltRules.MinSpan)
        {
            return "Muy cerca";
        }
        var up = build.Bases[pa.Base].Frame.Up;
        if (System.Math.Abs(((q - p).Dot(up) / len)) > BeltRules.MaxRise)
        {
            return "Muy empinado: dale más vuelta";
        }
        foreach (var it7_ in DartList<(long, BeltEnd, PieceRecord)>.Of(new (long, BeltEnd, PieceRecord)[] { (a, ea, pa), (b, eb, pb) }))
        {
            long id = it7_.Item1;
            var e = it7_.Item2;
            var piece = it7_.Item3;
            if (TiesOf(id) >= BeltRules.MaxTies(e))
            {
                return $"{piece.Def.Name}: no le caben más cintas";
            }
        }
        if (Belts.Length >= BeltRules.MaxBelts)
        {
            return "Este mundo ya tiene muchas";
        }
        return null;
    }

    /// <summary>Lo que se dice al llevar la cinta a algo que no la recibe.</summary>
    public static string WhyNot(string type)
    {
        return (EnergyRules.RoleOf(type) is null) ? "Ahí no va una cinta" : "Toma sola de los cofres de al lado: lleva la cinta a un cofre";
    }

    public (DartMap<string, long> Gained, long Spent) Apply(DartMap<string, object> c, BuildState build, string me)
    {
        (DartMap<string, long> Gained, long Spent) nothing = (Gained: new DartMap<string, long>(), Spent: 0L);
        long? s = ((D.NumOrNull(c["s"])) is { } t8_ ? D.ToInt(t8_) : default(long?));
        if (s is not null)
        {
            if (s.Value <= Seq)
            {
                return nothing;
            }
            Seq = s.Value;
        }
        if (D.Eq(c["k"], "cin_tiende"))
        {
            var b2 = Belt.FromJson(c["l"]);
            if (b2 is null)
            {
                return nothing;
            }
            Belts[b2.Key] = b2;
            Revision++;
            return (Gained: new DartMap<string, long>(), Spent: (b2.Who == me) ? b2.Cost : 0L);
        }
        var a = c["a"];
        var z = c["b"];
        if ((!(D.IsNum(a))) || (!(D.IsNum(z))))
        {
            return nothing;
        }
        var b = Belts[(D.ToInt(D.Num(a)), D.ToInt(D.Num(z)))];
        if (b is null)
        {
            return nothing;
        }
        switch (c["k"])
        {
            case "cin_quita":
                Belts.Remove(b.Key);
                Revision++;
                if (!D.Eq(c["j"], me))
                {
                    return nothing;
                }
                return (Gained: D.Build(new DartMap<string, long>(), l9_ =>
                {
                    l9_.AddAll(b.Load);
                    l9_[BeltItems.Cinta] = b.Cost;
                }), Spent: 0L);
            case "cin_solo":
                b.Only = (string)c["o"];
                Revision++;
                break;
            case "cin_sube":
                var item = c["o"];
                if (!(item is string))
                {
                    return nothing;
                }
                var chest = build.Chests[((D.NumOrNull(c["c"])) is { } t10_ ? D.ToInt(t10_) : default(long?)) ?? (-1)];
                if (chest is not null)
                {
                    chest.Remove(((string)item), 1L);
                    build.Revision++;
                }
                b.Push(((string)item));
                break;
            case "cin_llega":
                var item2 = b.Pop();
                var chest2 = build.Chests[b.To];
                if ((item2 is not null) && (chest2 is not null))
                {
                    chest2.Add(item2, 1L);
                    build.Revision++;
                }
                break;
            case "cin_pasa":
                var next = Belts[(b.To, ((D.NumOrNull(c["d"])) is { } t11_ ? D.ToInt(t11_) : default(long?)) ?? (-1))];
                if (next is null)
                {
                    return nothing;
                }
                if (b.Pop() is var s12_ && s12_ is { } t13_ && t13_ is var item3)
                {
                    next.Push(item3);
                }
                break;
        }
        return nothing;
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "v", 1L },
            { "seq", Seq },
            { "cintas", D.Build(new DartList<DartList<object>>(), l14_ =>
            {
                foreach (var b in Belts.Values)
                {
                    l14_.Add(b.ToJson());
                }
            }) },
        };
    }

    public void LoadJson(DartMap<string, object> m)
    {
        Belts.Clear();
        Seq = ((D.NumOrNull(m["seq"])) is { } t15_ ? D.ToInt(t15_) : default(long?)) ?? 0;
        foreach (var e in (D.AsList<object>(m["cintas"])) ?? new DartList<object>())
        {
            if (Belt.FromJson(e) is var s16_ && s16_ is { } t17_ && t17_ is var b)
            {
                Belts[b.Key] = b;
            }
        }
        Revision++;
    }
}

/// <summary>Quien decide (`cintas.md` §8): el anfitrión, o uno mismo jugando solo.</summary>
public partial class BeltAuthority
{
    public readonly BeltState State;
    public readonly BuildState Build;
    public readonly string Host;
    public long _seq = 0;
    public long _seenLayout = -1;
    public long _seenBelts = -1;
    public readonly DartMap<(long, long), double> _sleep = new DartMap<(long, long), double>();
    public readonly DartMap<long, long> _turn = new DartMap<long, long>();
    public double _clock = 0.0;
    public readonly DartMap<(long, long), double> _served = new DartMap<(long, long), double>();

    public BeltAuthority(BeltState state, BuildState build, string host = "0")
    {
        this.State = state;
        this.Build = build;
        this.Host = host;
    }

    public DartMap<string, object> _stamp(DartMap<string, object> c)
    {
        _seq = System.Math.Max(_seq, State.Seq) + 1;
        return D.Build(new DartMap<string, object>(), l18_ =>
        {
            l18_.AddAll(c);
            l18_["s"] = _seq;
        });
    }

    public DartMap<string, object> _on(Belt b, DartMap<string, object> c)
    {
        return _stamp(D.Build(new DartMap<string, object>(), l19_ =>
        {
            l19_.AddAll(c);
            l19_["a"] = b.From;
            l19_["b"] = b.To;
        }));
    }

    /// <summary>Tender, recoger o elegir qué lleva.</summary>
    public DartList<DartMap<string, object>> Handle(DartMap<string, object> req)
    {
        long? a = ((D.NumOrNull(req["a"])) is { } t20_ ? D.ToInt(t20_) : default(long?));
        long? b = ((D.NumOrNull(req["b"])) is { } t21_ ? D.ToInt(t21_) : default(long?));
        var who = $"{D.S(req["j"] ?? "")}";
        if ((a is null) || (b is null))
        {
            return new DartList<DartMap<string, object>>();
        }
        var was = State.Belts[(a.Value, b.Value)];
        switch (req["k"])
        {
            case "cin_tender":
                if ((was is not null) || (State.TieProblem(Build, a.Value, b.Value) is not null))
                {
                    return new DartList<DartMap<string, object>>();
                }
                var (p, q) = BeltState.EndsOf(Build, a.Value, b.Value).Value;
                double len = p.DistanceTo(q);
                long cost = BeltRules.CostOf(len);
                if ((((D.NumOrNull(req["n"])) is { } t22_ ? D.ToInt(t22_) : default(long?)) ?? 0) < cost)
                {
                    return new DartList<DartMap<string, object>>();
                }
                return DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
                {
                    _stamp(new DartMap<string, object>
                    {
                        { "k", "cin_tiende" },
                        { "l", new Belt(a.Value, b.Value, cost, who, len).ToJson() },
                    }),
                });
            case "cin_recoger":
                return (was is null) ? new DartList<DartMap<string, object>>() : DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
                {
                    _on(was, new DartMap<string, object> { { "k", "cin_quita" }, { "j", who } }),
                });
            case "cin_elegir":
                var o = req["o"];
                if ((was is null) || (!(o is string)))
                {
                    return new DartList<DartMap<string, object>>();
                }
                return DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
                {
                    _on(was, new DartMap<string, object>
                    {
                        { "k", "cin_solo" },
                        { "o", (was.Only == ((string)o)) ? (string)(null) : (string)(((string)o)) },
                    }),
                });
        }
        return new DartList<DartMap<string, object>>();
    }

    /// <summary>
    /// Las cintas de lo que se desarmó vuelven con su carga a quien las puso
    /// si está en la sala ([here]), o al anfitrión.
    /// </summary>
    public DartList<DartMap<string, object>> Prune(System.Func<string, bool> here)
    {
        if ((_seenLayout == Build.LayoutRev) && (_seenBelts == State.Revision))
        {
            return new DartList<DartMap<string, object>>();
        }
        _seenLayout = Build.LayoutRev;
        _seenBelts = State.Revision;
        return D.Build(new DartList<DartMap<string, object>>(), l23_ =>
        {
            foreach (var b in State.Belts.Values)
            {
                if ((!Build.Pieces.ContainsKey(b.From)) || (!Build.Pieces.ContainsKey(b.To)))
                {
                    l23_.Add(_on(b, new DartMap<string, object> { { "k", "cin_quita" }, { "j", here(b.Who) ? b.Who : Host } }));
                }
            }
        });
    }

    /// <summary>¿El cofre [id] recibe [item] ahora?</summary>
    public bool _takes(long id, string item)
    {
        var c = Build.Chests[id];
        return (c is not null) && PostRules.Accepts(Build, id, item) && c.RoomFor(item) > 0;
    }

    /// <summary>¿[b] lleva [item] a alguien que lo quiera y tenga lugar?</summary>
    public bool Wanted(Belt b, string item, DartSet<(long, long)> seen = null)
    {
        if ((b.Only is not null) && (b.Only != item))
        {
            return false;
        }
        if ((Build.Pieces[b.To] is { } t25_ ? t25_.Type : default(string)) != Pieces.Rodillo)
        {
            return _takes(b.To, item);
        }
        var been = seen ?? new DartSet<(long, long)>();
        if (!been.Add(b.Key))
        {
            return false;
        }
        return State.OutOf(b.To).Any((Belt n) => Wanted(n, item, been));
    }

    /// <summary>
    /// Un paso fijo, después de avanzar: lo que llegó baja o pasa, y lo que
    /// espera sube. Cada cambio se aplica al momento con [emit].
    /// </summary>
    public void Step(System.Action<DartMap<string, object>> emit)
    {
        _clock += BeltRules.Step;
        // Primero la que hace más que no pasa: así juntar es por turnos.
        var ready = D.Build(new DartList<Belt>(), l26_ =>
        {
            foreach (var b in State.Belts.Values)
            {
                if (b.Ready)
                {
                    l26_.Add(b);
                }
            }
        });
        ready.Sort((Belt x, Belt y) => D.Compare((_served.Get(x.Key) ?? 0.0), _served.Get(y.Key) ?? 0L));
        foreach (var b in ready)
        {
            var item = ((string)(object)b.Items.First);
            if ((Build.Pieces[b.To] is { } t28_ ? t28_.Type : default(string)) != Pieces.Rodillo)
            {
                // Lo que ya va en camino llega aunque después cambien el tipo.
                if (((Build.Chests[b.To] is { } t29_ ? t29_.RoomFor(item) : default(long?)) ?? 0) > 0)
                {
                    emit(_on(b, new DartMap<string, object> { { "k", "cin_llega" } }));
                }
                continue;
            }
            var outs = State.OutOf(b.To);
            long first = _turn.Get(b.To) ?? 0;
            for (long i = 0; i < outs.Length; i++)
            {
                var n = outs[D.Mod((first + i), outs.Length)];
                if ((!n.Open) || (!Wanted(n, item)))
                {
                    continue;
                }
                _turn[b.To] = D.Mod((first + i + 1), outs.Length);
                emit(_on(b, new DartMap<string, object> { { "k", "cin_pasa" }, { "d", n.To } }));
                _served[b.Key] = _clock;
                break;
            }
        }
        foreach (var b in State.Belts.Values.ToList())
        {
            var chest = Build.Chests[b.From];
            if ((chest is null) || (!b.Open))
            {
                continue;
            }
            if ((_sleep.Get(b.Key) ?? 0.0) > _clock)
            {
                continue;
            }
            var item = _pick(b, chest);
            if (item is null)
            {
                _sleep[b.Key] = _clock + BeltRules.Retry;
                continue;
            }
            emit(_on(b, new DartMap<string, object> { { "k", "cin_sube" }, { "o", item }, { "c", b.From } }));
        }
    }

    /// <summary>Lo que sigue a lo último que subió, si alguien lo quiere.</summary>
    public string _pick(Belt b, Inventory chest)
    {
        var kinds = D.Build(new DartSet<string>(), l30_ =>
        {
            foreach (var s in chest.Slots)
            {
                if ((s is { } t32_ ? t32_.Id : default(string)) is { } t31_) l30_.Add(t31_);
            }
        }).ToList();
        kinds.Sort();
        if (kinds.IsEmpty)
        {
            return null;
        }
        long at = (b.Last is null) ? 0L : System.Math.Max(0L, kinds.IndexWhere((string k) => string.CompareOrdinal(k, b.Last) > 0));
        for (long i = 0; i < kinds.Length; i++)
        {
            var k = kinds[D.Mod((at + i), kinds.Length)];
            if (Wanted(b, k))
            {
                return k;
            }
        }
        return null;
    }

    // ── El taladro (§6) ────────────────────────────────────────────────
    public bool HasOutlet(long drill)
    {
        return State.OutOf(drill).IsNotEmpty;
    }

    /// <summary>La cinta del taladro [drill] si puede llevarse una de [item].</summary>
    public Belt Outlet(long drill, string item)
    {
        foreach (var b in State.OutOf(drill))
        {
            if (b.Open && Wanted(b, item))
            {
                return b;
            }
        }
        return null;
    }

    public DartMap<string, object> LoadFrom(Belt b, string item)
    {
        return _on(b, new DartMap<string, object> { { "k", "cin_sube" }, { "o", item } });
    }
}
