// Traducido de features/farm/domain/farm_state.dart.
#nullable disable
namespace Worldloom.Features.Farm.Domain;


/// <summary>Lo que un cambio hace en mi inventario.</summary>
public partial class FarmEffect
{
    public readonly DartMap<string, long> Gained = new DartMap<string, long>();
    public readonly DartMap<string, long> Spent = new DartMap<string, long>();

    public bool IsEmpty
    {
        get => Gained.IsEmpty && Spent.IsEmpty;
    }
}

/// <summary>
/// Todo lo de la granja de un mundo (`granja.md` §10). Como `BuildState`:
/// todas las PCs tienen una copia, **solo el anfitrión** decide
/// (`FarmAuthority`) y todos aplican los cambios con [apply] en el orden
/// en que llegan. Dart puro.
/// </summary>
public partial class FarmState
{
    /// <summary>Huerta: base → clave de celda (`PlotRules.key`) → celda arada.</summary>
    public readonly DartMap<long, DartMap<long, PlotState>> Plots = new DartMap<long, DartMap<long, PlotState>>();
    /// <summary>
    /// Animales de granja salvajes cazados o capturados: id → hora del
    /// mundo en que vuelven a nacer (`granja.md` §5.2).
    /// </summary>
    public readonly DartMap<long, double> Gone = new DartMap<long, double>();
    /// <summary>Jaulas armadas (§5.4 c), por id.</summary>
    public readonly DartMap<long, CageState> Cages = new DartMap<long, CageState>();
    /// <summary>Corrales con animales (§6), por id de la pieza.</summary>
    public readonly DartMap<long, PenState> Pens = new DartMap<long, PenState>();
    /// <summary>Estacas para arar (§9.2): base → claves de celda.</summary>
    public readonly DartMap<long, DartSet<long>> Marks = new DartMap<long, DartSet<long>>();
    /// <summary>Saco de semillas de cada base (§9.2): base → semilla → cantidad.</summary>
    public readonly DartMap<long, DartMap<string, long>> Sacks = new DartMap<long, DartMap<string, long>>();
    /// <summary>Gente contratada (§9.4), por id.</summary>
    public readonly DartMap<long, FarmHand> Hands = new DartMap<long, FarmHand>();
    public long Seq = 0;
    /// <summary>Crías nacidas (la vista lo usa para el aviso; no se guarda).</summary>
    public long Births = 0;
    public long NextId = 1;
    /// <summary>Sube con cada cambio (la vista se rearma solo entonces).</summary>
    public long Revision = 0;

    // ── Preguntas ──────────────────────────────────────────────────────
    public DartMap<long, PlotState> PlotsOf(long @base)
    {
        return Plots[@base] ?? new DartMap<long, PlotState>();
    }

    public PlotState Plot(long @base, long i, long j)
    {
        return (Plots[@base] is { } t1_ ? t1_[PlotRules.Key(i, j)] : default(PlotState));
    }

    public long TilledIn(long @base)
    {
        return (Plots[@base] is { } t2_ ? ((long?)t2_.Length) : default(long?)) ?? 0;
    }

    public DartSet<long> MarksOf(long @base)
    {
        return Marks[@base] ?? new DartSet<long>();
    }

    public DartMap<string, long> SackOf(long @base)
    {
        return Sacks[@base] ?? new DartMap<string, long>();
    }

    /// <summary>La gente que trabaja en [base].</summary>
    public IEnumerable<FarmHand> HandsAt(long @base)
    {
        return Hands.Values.Where((FarmHand h) => h.Base == @base);
    }

    /// <summary>Si el vecino [from] ya recomendó a alguien.</summary>
    public bool Recommended(string from)
    {
        return Hands.Values.Any((FarmHand h) => h.From == from);
    }

    /// <summary>
    /// Si la aldeana [id] se mudó ella misma a una base (`aldeas_y_liga.md`
    /// §15). Un vecino que solo recomendó a un pariente sigue en su casa.
    /// </summary>
    public bool Moved(string id)
    {
        return Hands.Values.Any((FarmHand h) => (h.From == id) && h.Recruit);
    }

    public void _toSack(long @base, string seed, long n)
    {
        if (n <= 0)
        {
            return;
        }
        var m = Sacks.PutIfAbsent(@base, () => new DartMap<string, long>());
        m[seed] = System.Math.Min(HelperJobs.SackMax, (m.Get(seed) ?? 0) + n);
    }

    public void _fromSack(long @base, string seed, long n)
    {
        var m = Sacks[@base];
        if (m is null)
        {
            return;
        }
        long left = (m.Get(seed) ?? 0) - n;
        if (left > 0)
        {
            m[seed] = left;
        }
        else
        {
            m.RemoveOrNull(seed);
        }
        if (m.IsEmpty)
        {
            Sacks.Remove(@base);
        }
    }

    /// <summary>Si el salvaje [id] anda por ahí a la hora [now].</summary>
    public bool Alive(long id, double now)
    {
        return (Gone.Get(id) ?? (-1.0)) <= now;
    }

    /// <summary>Los animales del corral [pen] (vacío si no hay).</summary>
    public DartMap<long, PenAnimal> PenAnimals(long pen)
    {
        return (Pens[pen] is { } t3_ ? t3_.Animals : default(DartMap<long, PenAnimal>)) ?? new DartMap<long, PenAnimal>();
    }

    /// <summary>Olvida lo ya vuelto a nacer (para el guardado).</summary>
    public void Prune(double now)
    {
        Gone.RemoveWhere((long _1, double until) => until <= now);
    }

    /// <summary>Aplica un cambio del anfitrión. Devuelve lo que gana o gasta [me].</summary>
    public FarmEffect Apply(DartMap<string, object> c, string me = null)
    {
        long? s = ((D.NumOrNull(c["s"])) is { } t4_ ? D.ToInt(t4_) : default(long?));
        if (s is not null)
        {
            Seq = System.Math.Max(Seq, s.Value);
        }
        var fx = new FarmEffect();
        bool mine = (me is not null) && (D.Eq(c["j"], me));
        void add(DartMap<string, long> into, object m)
        {
            if ((!mine) || (!(D.IsMap(m))))
            {
                return;
            }
            foreach (var e in D.AsMap<object, object>(m).Entries)
            {
                long n = FarmStateLib._int(e.Value);
                if (n > 0)
                {
                    into[(string)e.Key] = (into.Get(D.As<string>(e.Key)) ?? 0) + n;
                }
            }
        }
        double now = FarmStateLib._d(c["t"]);
        long @base = FarmStateLib._int(c["b"]);
        var keys = D.Build(new DartList<long>(), l5_ =>
        {
            foreach (var k in (D.AsList<object>(c["c"])) ?? new DartList<object>())
            {
                l5_.Add(FarmStateLib._int(k));
            }
        });
        switch (c["k"])
        {
            case "arada":
                var m2 = Plots.PutIfAbsent(@base, () => new DartMap<long, PlotState>());
                foreach (long k in keys)
                {
                    m2.PutIfAbsent(k, () => new PlotState(tilledAt: now));
                    if (Marks[@base] is { } t6_) t6_.Remove(k);
                }
                break;
            case "desarada":
                var m = Plots[@base];
                foreach (long k in keys)
                {
                    if ((m is { } t8_ && t8_[k] is { } t7_ ? t7_.Plant : default(string)) is null)
                    {
                        if (m is { } t9_) t9_.Remove(k);
                    }
                }
                if ((m is not null) && m.IsEmpty)
                {
                    Plots.Remove(@base);
                }
                break;
            case "sembrada":
                var plant = Plants.Of(((string)c["p"]) ?? "");
                if (plant is null)
                {
                    break;
                }
                long n = 0;
                foreach (long k in keys)
                {
                    var p = (Plots[@base] is { } t10_ ? t10_[k] : default(PlotState));
                    if ((p is null) || (p.Plant is not null))
                    {
                        continue;
                    }
                    p.Sow(plant.Id, now);
                    n++;
                }
                if (n > 0)
                {
                    add(fx.Spent, new DartMap<string, long> { { plant.Seed, n } });
                }
                break;
            case "regada":
                foreach (long k in keys)
                {
                    if (Plots[@base] is { } t12_ && t12_[k] is { } t11_) t11_.Water(now);
                }
                break;
            case "cosechada":
                foreach (long k in keys)
                {
                    if (Plots[@base] is { } t14_ && t14_[k] is { } t13_) t13_.Clear();
                }
                add(fx.Gained, c["o"]);
                break;
            case "borrada":
                Plots.Remove(@base);
                Pens.RemoveWhere((long _1, PenState p) => p.Base == @base);
                Marks.Remove(@base);
                Sacks.Remove(@base);
                Hands.RemoveWhere((long _1, FarmHand h2) => h2.Base == @base);
                break;
            case "limpia":
                // Bases y corrales que ya no están (§10).
                foreach (var b in (D.AsList<object>(c["bases"])) ?? new DartList<object>())
                {
                    Plots.Remove(FarmStateLib._int(b));
                    Pens.RemoveWhere((long _1, PenState p) => p.Base == FarmStateLib._int(b));
                    Marks.Remove(FarmStateLib._int(b));
                    Sacks.Remove(FarmStateLib._int(b));
                    Hands.RemoveWhere((long _1, FarmHand h2) => h2.Base == FarmStateLib._int(b));
                }
                foreach (var p in (D.AsList<object>(c["corrales"])) ?? new DartList<object>())
                {
                    Pens.Remove(FarmStateLib._int(p));
                }
                break;
            case "entra":
                var sp = FarmAnimals.Of(((string)c["sp"]) ?? "");
                long id = FarmStateLib._int(c["a"]);
                if (sp is null)
                {
                    break;
                }
                _bump(id);
                var pen4 = Pens.PutIfAbsent(FarmStateLib._int(c["pen"]), () => new PenState(@base));
                pen4.Animals[id] = new PenAnimal(id: id, species: sp, seed: FarmStateLib._int(c["sd"]), born: (c["n"] is null) ? -1e9 : FarmStateLib._d(c["n"]), since: now);
                if (c["g"] is not null)
                {
                    Gone[FarmStateLib._int(c["g"])] = FarmStateLib._d(c["h"]);
                }
                add(fx.Spent, c["o"]);
                break;
            case "comida":
                var pen5 = Pens[FarmStateLib._int(c["pen"])];
                var a2 = (pen5 is { } t15_ ? t15_.Animals[FarmStateLib._int(c["a"])] : default(PenAnimal));
                if ((pen5 is null) || (a2 is null))
                {
                    break;
                }
                add(fx.Spent, c["o"]);
                if (!a2.Adult(now))
                {
                    a2.Fed += BreedRules.FeedCut;
                    break;
                }
                a2.LoveUntil = now + BreedRules.LoveSec;
                var cr = c["cr"];
                PenAnimal mate = (D.IsMap(cr)) ? (PenAnimal)(pen5.Animals[FarmStateLib._int(D.AsMap<object, object>(cr)["p"])]) : (PenAnimal)(null);
                if ((!(D.IsMap(cr))) || (mate is null))
                {
                    break;
                }
                long id3 = FarmStateLib._int(D.AsMap<object, object>(cr)["a"]);
                _bump(id3);
                pen5.Animals[id3] = new PenAnimal(id: id3, species: a2.Species, seed: FarmStateLib._int(D.AsMap<object, object>(cr)["sd"]), born: now, since: now);
                foreach (var p in DartList<PenAnimal>.Of(new PenAnimal[] { a2, mate }))
                {
                    p.LoveUntil = 0.0;
                    p.CoolUntil = now + BreedRules.CoolSec;
                }
                Births++;
                break;
            case "recogido":
                var pen3 = Pens[FarmStateLib._int(c["pen"])];
                foreach (var id4 in (D.AsList<object>(c["as"])) ?? new DartList<object>())
                {
                    if (pen3 is { } t17_ && t17_.Animals[FarmStateLib._int(id4)] is { } t16_) t16_.Since = now;
                }
                add(fx.Gained, c["o"]);
                break;
            case "ayudado":
                // Aradas (de las estacas) y sembradas del saco (§9.3).
                foreach (var k in (D.AsList<object>(c["ar"])) ?? new DartList<object>())
                {
                    Plots.PutIfAbsent(@base, () => new DartMap<long, PlotState>()).PutIfAbsent(FarmStateLib._int(k), () => new PlotState(tilledAt: now));
                    if (Marks[@base] is { } t18_) t18_.Remove(FarmStateLib._int(k));
                }
                if ((Marks[@base] is { } t19_ ? ((bool?)t19_.IsEmpty) : default(bool?)) ?? false)
                {
                    Marks.Remove(@base);
                }
                var m3 = Plots[@base];
                foreach (var e in ((D.AsMap<object, object>(c["se"])) ?? new DartMap<object, object>()).Entries)
                {
                    var p = (m3 is { } t20_ ? t20_[DartInt.TryParse($"{D.S(e.Key)}") ?? (-1)] : default(PlotState));
                    var plant2 = Plants.Of($"{D.S(e.Value)}");
                    if ((p is null) || (p.Plant is not null) || (plant2 is null))
                    {
                        continue;
                    }
                    p.Sow(plant2.Id, now);
                    _fromSack(@base, plant2.Seed, 1L);
                }
                foreach (long k in keys)
                {
                    if (m3 is { } t22_ && t22_[k] is { } t21_) t21_.Water(now);
                }
                foreach (var e in ((D.AsMap<object, object>(c["sa"])) ?? new DartMap<object, object>()).Entries)
                {
                    _toSack(@base, $"{D.S(e.Key)}", FarmStateLib._int(e.Value));
                }
                var resow = (D.AsMap<object, object>(c["res"])) ?? new DartMap<object, object>();
                foreach (var k in (D.AsList<object>(c["cos"])) ?? new DartList<object>())
                {
                    var p = (m3 is { } t23_ ? t23_[FarmStateLib._int(k)] : default(PlotState));
                    if (p is null)
                    {
                        continue;
                    }
                    p.Clear();
                    var id4 = resow[$"{D.S(k)}"];
                    if (id4 is string)
                    {
                        p.Sow(((string)id4), now);
                    }
                }
                foreach (var e in ((D.AsMap<object, object>(c["pens"])) ?? new DartMap<object, object>()).Entries)
                {
                    var pen6 = Pens[DartInt.TryParse($"{D.S(e.Key)}") ?? (-1)];
                    foreach (var id4 in (D.AsList<object>(e.Value)) ?? new DartList<object>())
                    {
                        if (pen6 is { } t25_ && t25_.Animals[FarmStateLib._int(id4)] is { } t24_) t24_.Since = now;
                    }
                }
                add(fx.Gained, c["o"]);
                break;
            case "estacada":
                bool on = D.Eq(c["on"], true);
                var set = Marks.PutIfAbsent(@base, () => new DartSet<long>());
                foreach (long k in keys)
                {
                    if (on)
                    {
                        if (!((Plots[@base] is { } t26_ ? t26_.ContainsKey(k) : default(bool?)) ?? false))
                        {
                            set.Add(k);
                        }
                    }
                    else
                    {
                        set.Remove(k);
                    }
                }
                if (set.IsEmpty)
                {
                    Marks.Remove(@base);
                }
                break;
            case "ensacado":
                var seed = ((string)c["p"]) ?? "";
                long n2 = FarmStateLib._int(c["n"]);
                _toSack(@base, seed, n2);
                add(fx.Spent, new DartMap<string, long> { { seed, n2 } });
                break;
            case "contratada":
                var h = FarmHand.FromJson(c["h"]);
                if (h is null)
                {
                    break;
                }
                _bump(h.Id);
                Hands[h.Id] = h;
                add(fx.Spent, c["o"]);
                break;
            case "tareada":
                if (Hands[FarmStateLib._int(c["h"])] is { } t27_) t27_.Task_ = ((string)c["ta"]) ?? HelperTask.All;
                break;
            case "despedida":
                Hands.Remove(FarmStateLib._int(c["h"]));
                break;
            case "sale":
                var pen = Pens[FarmStateLib._int(c["pen"])];
                var a = (pen is { } t28_ ? t28_.Animals.Remove(FarmStateLib._int(c["a"])) : default(PenAnimal));
                if ((pen is not null) && pen.Animals.IsEmpty)
                {
                    Pens.Remove(FarmStateLib._int(c["pen"]));
                }
                if (a is not null)
                {
                    add(fx.Gained, new DartMap<string, long> { { a.Species.Item, 1L } });
                }
                break;
            case "faenado":
                var pen2 = Pens[FarmStateLib._int(c["pen"])];
                if (pen2 is { } t29_) t29_.Animals.Remove(FarmStateLib._int(c["a"]));
                if ((pen2 is not null) && pen2.Animals.IsEmpty)
                {
                    Pens.Remove(FarmStateLib._int(c["pen"]));
                }
                add(fx.Gained, c["o"]);
                break;
            case "ida":
                Gone[FarmStateLib._int(c["i"])] = FarmStateLib._d(c["h"]);
                add(fx.Gained, c["o"]);
                break;
            case "jaula":
                long id2 = FarmStateLib._int(c["i"]);
                _bump(id2);
                switch (c["op"])
                {
                    case "armada":
                        var p = c["p"];
                        if ((D.IsList(p)) && (D.AsList<object>(p).Length == 3))
                        {
                            Cages[id2] = new CageState(id2, Vector3.Create(FarmStateLib._d(D.AsList<object>(p)[0]), FarmStateLib._d(D.AsList<object>(p)[1]), FarmStateLib._d(D.AsList<object>(p)[2])), now);
                            add(fx.Spent, new DartMap<string, long> { { "jaula", 1L } });
                        }
                        break;
                    case "levantada":
                        if (Cages.Remove(id2) is not null)
                        {
                            add(fx.Gained, new DartMap<string, long> { { "jaula", 1L } });
                        }
                        break;
                    case "vaciada":
                        if (Cages[id2] is { } t30_) t30_.Since = now;
                        add(fx.Gained, c["o"]);
                        break;
                }
                break;
        }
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

    // ── Guardado ───────────────────────────────────────────────────────
    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l31_ =>
        {
            l31_["v"] = 1L;
            l31_["seq"] = Seq;
            l31_["next"] = NextId;
            l31_["idos"] = D.Build(new DartMap<string, double>(), l32_ =>
            {
                foreach (var e in Gone.Entries)
                {
                    l32_[$"{D.L(e.Key)}"] = D.R(e.Value);
                }
            });
            l31_["jaulas"] = D.Build(new DartList<DartMap<string, object>>(), l33_ =>
            {
                foreach (var c in Cages.Values)
                {
                    l33_.Add(c.ToJson());
                }
            });
            l31_["corrales"] = D.Build(new DartMap<string, DartMap<string, object>>(), l34_ =>
            {
                foreach (var e in Pens.Entries)
                {
                    l34_[$"{D.L(e.Key)}"] = ((PenState)(object)e.Value).ToJson();
                }
            });
            if (Marks.IsNotEmpty)
            {
                l31_["estacas"] = D.Build(new DartMap<string, DartList<long>>(), l35_ =>
                {
                    foreach (var e in Marks.Entries)
                    {
                        l35_[$"{D.L(e.Key)}"] = ((DartSet<long>)(object)e.Value).ToList();
                    }
                });
            }
            if (Sacks.IsNotEmpty)
            {
                l31_["sacos"] = D.Build(new DartMap<string, DartMap<string, long>>(), l36_ =>
                {
                    foreach (var e in Sacks.Entries)
                    {
                        l36_[$"{D.L(e.Key)}"] = ((DartMap<string, long>)(object)e.Value);
                    }
                });
            }
            if (Hands.IsNotEmpty)
            {
                l31_["gente"] = D.Build(new DartList<DartMap<string, object>>(), l37_ =>
                {
                    foreach (var h in Hands.Values)
                    {
                        l37_.Add(h.ToJson());
                    }
                });
            }
            l31_["huerta"] = D.Build(new DartMap<string, DartMap<string, DartMap<string, object>>>(), l38_ =>
            {
                foreach (var b in Plots.Entries)
                {
                    l38_[$"{D.L(b.Key)}"] = D.Build(new DartMap<string, DartMap<string, object>>(), l39_ =>
                    {
                        foreach (var p in ((DartMap<long, PlotState>)(object)b.Value).Entries)
                        {
                            l39_[$"{D.L(p.Key)}"] = ((PlotState)(object)p.Value).ToJson();
                        }
                    });
                }
            });
        });
    }

    public void LoadJson(DartMap<string, object> m)
    {
        Plots.Clear();
        Gone.Clear();
        Cages.Clear();
        Pens.Clear();
        Marks.Clear();
        Sacks.Clear();
        Hands.Clear();
        foreach (var e in ((D.AsMap<object, object>(m["estacas"])) ?? new DartMap<object, object>()).Entries)
        {
            long? id = DartInt.TryParse($"{D.S(e.Key)}");
            var l = e.Value;
            if ((id is null) || (!(D.IsList(l))))
            {
                continue;
            }
            Marks[id.Value] = D.Build(new DartSet<long>(), l40_ =>
            {
                foreach (var k in D.AsList<object>(l))
                {
                    l40_.Add(FarmStateLib._int(k));
                }
            });
        }
        foreach (var e in ((D.AsMap<object, object>(m["sacos"])) ?? new DartMap<object, object>()).Entries)
        {
            long? id = DartInt.TryParse($"{D.S(e.Key)}");
            var v = e.Value;
            if ((id is null) || (!(D.IsMap(v))))
            {
                continue;
            }
            Sacks[id.Value] = D.Build(new DartMap<string, long>(), l41_ =>
            {
                foreach (var s in D.AsMap<object, object>(v).Entries)
                {
                    if (FarmStateLib._int(s.Value) > 0)
                    {
                        l41_[$"{D.S(s.Key)}"] = FarmStateLib._int(s.Value);
                    }
                }
            });
        }
        foreach (var j in (D.AsList<object>(m["gente"])) ?? new DartList<object>())
        {
            var h = FarmHand.FromJson(j);
            if (h is null)
            {
                continue;
            }
            Hands[h.Id] = h;
            _bump(h.Id);
        }
        Seq = FarmStateLib._int(m["seq"]);
        NextId = System.Math.Max(1L, FarmStateLib._int(m["next"]));
        foreach (var e in ((D.AsMap<object, object>(m["idos"])) ?? new DartMap<object, object>()).Entries)
        {
            long? id = DartInt.TryParse($"{D.S(e.Key)}");
            if (id is not null)
            {
                Gone[id.Value] = FarmStateLib._d(e.Value);
            }
        }
        foreach (var j in (D.AsList<object>(m["jaulas"])) ?? new DartList<object>())
        {
            var c = CageState.FromJson(j);
            if (c is not null)
            {
                Cages[c.Id] = c;
                _bump(c.Id);
            }
        }
        foreach (var e in ((D.AsMap<object, object>(m["corrales"])) ?? new DartMap<object, object>()).Entries)
        {
            long? id = DartInt.TryParse($"{D.S(e.Key)}");
            var p = PenState.FromJson(e.Value);
            if ((id is null) || (p is null))
            {
                continue;
            }
            Pens[id.Value] = p;
            foreach (long a in p.Animals.Keys)
            {
                _bump(a);
            }
        }
        foreach (var b in ((D.AsMap<object, object>(m["huerta"])) ?? new DartMap<object, object>()).Entries)
        {
            long? id = DartInt.TryParse($"{D.S(b.Key)}");
            var cells = b.Value;
            if ((id is null) || (!(D.IsMap(cells))))
            {
                continue;
            }
            var @out = new DartMap<long, PlotState>();
            foreach (var p in D.AsMap<object, object>(cells).Entries)
            {
                long? k = DartInt.TryParse($"{D.S(p.Key)}");
                if (k is not null)
                {
                    @out[k.Value] = PlotState.FromJson(p.Value);
                }
            }
            if (@out.IsNotEmpty)
            {
                Plots[id.Value] = @out;
            }
        }
        Revision++;
    }
}
public static partial class FarmStateLib
{

    public static long _int(object v)
    {
        return ((D.NumOrNull(v)) is { } t42_ ? D.ToInt(t42_) : default(long?)) ?? 0;
    }

    public static double _d(object v)
    {
        return ((D.NumOrNull(v)) is { } t43_ ? t43_ : default(double?)) ?? 0.0;
    }
}
