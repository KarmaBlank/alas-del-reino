// Traducido de features/farm/domain/farm_authority.dart.
#nullable disable
namespace Worldloom.Features.Farm.Domain;


/// <summary>
/// Quien decide la granja (`granja.md` §10): el anfitrión, o quien juega
/// solo. Recibe pedidos y devuelve el cambio que todos aplican (o null si
/// no vale). Dart puro.
/// </summary>
public partial class FarmAuthority
{
    public readonly FarmState State;
    /// <summary>Lo construido (para no arar bajo una pieza).</summary>
    public readonly System.Func<BuildState> Build;
    /// <summary>
    /// Lechos puestos dentro de cada base (los da el campamento; sin
    /// gancho, ninguno). Una aldeana reclutada necesita uno libre.
    /// </summary>
    public System.Func<long, long> Beds;
    /// <summary>
    /// El número del próximo cambio. No toca `state.seq`: ese lo sube
    /// `FarmState.apply`, y quien aplica descarta lo que no sea nuevo
    /// (como `BuildAuthority`).
    /// </summary>
    public long _seq = 0;

    public FarmAuthority(FarmState state, System.Func<BuildState> build)
    {
        this.State = state;
        this.Build = build;
    }

    /// <summary>Lechos de [base] que no ocupa ninguna aldeana reclutada.</summary>
    public long FreeBeds(long @base)
    {
        return ((Beds is { } t1_ ? t1_(@base) : default(long?)) ?? 0) - State.HandsAt(@base).Where((FarmHand h) => h.Recruit).Length;
    }

    public long _nextSeq()
    {
        return _seq = ((_seq > State.Seq) ? _seq : State.Seq) + 1;
    }

    /// <summary>Decide el pedido [r] de [who] a la hora del mundo [now].</summary>
    public DartMap<string, object> Decide(DartMap<string, object> r, double now, string who)
    {
        long @base = FarmAuthorityLib._int(r["b"]);
        var keys = D.Build(new DartList<long>(), l2_ =>
        {
            foreach (var k in (D.AsList<object>(r["c"])) ?? new DartList<object>())
            {
                l2_.Add(FarmAuthorityLib._int(k));
            }
        });
        var have = State.PlotsOf(@base);
        DartMap<string, object> @out(string kind, DartMap<string, object> extra)
        {
            return D.Build(new DartMap<string, object>(), l3_ =>
            {
                l3_["k"] = kind;
                l3_["s"] = _nextSeq();
                l3_["t"] = now;
                l3_["b"] = @base;
                l3_["j"] = who;
                l3_.AddAll(extra);
            });
        }
        switch (r["k"])
        {
            case "arar":
                var b2 = Build();
                if (!b2.Bases.ContainsKey(@base))
                {
                    return null;
                }
                long room3 = PlotRules.MaxPerBase - have.Length;
                DartList<long> ok = new DartList<long>();
                foreach (long k in keys.ToSet())
                {
                    if (room3 <= 0)
                    {
                        break;
                    }
                    if (have.ContainsKey(k))
                    {
                        continue;
                    }
                    var (i, j) = PlotRules.Unkey(k);
                    if (PlotRules.Blocked(b2, @base, i, j) is not null)
                    {
                        continue;
                    }
                    ok.Add(k);
                    room3--;
                }
                return ok.IsEmpty ? (DartMap<string, object>)(null) : (DartMap<string, object>)(@out("arada", new DartMap<string, object> { { "c", ok } }));
            case "desarar":
                var ok3 = D.Build(new DartList<long>(), l4_ =>
                {
                    foreach (long k in keys.ToSet())
                    {
                        if (have[k] is var s5_ && s5_ is { } t6_ && t6_ is var p2 && (p2.Plant is null))
                        {
                            l4_.Add(k);
                        }
                    }
                });
                return ok3.IsEmpty ? (DartMap<string, object>)(null) : (DartMap<string, object>)(@out("desarada", new DartMap<string, object> { { "c", ok3 } }));
            case "sembrar":
                var plant = Plants.Of(((string)r["p"]) ?? "");
                if (plant is null)
                {
                    return null;
                }
                long left = FarmAuthorityLib._int(r["n"]);
                DartList<long> ok4 = new DartList<long>();
                foreach (long k in keys)
                {
                    if (left <= 0)
                    {
                        break;
                    }
                    var p2 = have[k];
                    if ((p2 is null) || (p2.Plant is not null) || ok4.Contains(k))
                    {
                        continue;
                    }
                    ok4.Add(k);
                    left--;
                }
                return ok4.IsEmpty ? (DartMap<string, object>)(null) : (DartMap<string, object>)(@out("sembrada", new DartMap<string, object> { { "c", ok4 }, { "p", plant.Id } }));
            case "regar":
                var ok5 = D.Build(new DartList<long>(), l7_ =>
                {
                    foreach (long k in keys.ToSet())
                    {
                        if (have.ContainsKey(k))
                        {
                            l7_.Add(k);
                        }
                    }
                });
                return ok5.IsEmpty ? (DartMap<string, object>)(null) : (DartMap<string, object>)(@out("regada", new DartMap<string, object> { { "c", ok5 } }));
            case "cosechar":
                var loot = new DartMap<string, long>();
                DartList<long> ok6 = new DartList<long>();
                foreach (long k in keys.ToSet())
                {
                    var p2 = have[k];
                    var def = (p2 is { } t8_ ? t8_.Def : default(PlantDef));
                    if ((p2 is null) || (def is null) || (!p2.Ripe(now)))
                    {
                        continue;
                    }
                    ok6.Add(k);
                    foreach (var e in PlotState.Harvest(def, PlantsLib.MixRoll(@base, k, D.Floor(now))).Entries)
                    {
                        loot[((string)(object)e.Key)] = (loot.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
                    }
                }
                return ok6.IsEmpty ? (DartMap<string, object>)(null) : (DartMap<string, object>)(@out("cosechada", new DartMap<string, object> { { "c", ok6 }, { "o", loot } }));
            case "cazar":
            case "cargar":
                long id2 = FarmAuthorityLib._int(r["i"]);
                var sp = FarmAnimals.Of(((string)r["sp"]) ?? "");
                if ((sp is null) || (!State.Alive(id2, now)))
                {
                    return null;
                }
                return @out("ida", D.Build(new DartMap<string, object>(), l9_ =>
                {
                    l9_["i"] = id2;
                    l9_["m"] = r["k"];
                    l9_["h"] = now + FarmSpawner.RespawnSec;
                    l9_["o"] = (D.Eq(r["k"], "cazar")) ? FarmAnimals.Loot(sp) : new DartMap<string, long> { { sp.Item, 1L } };
                    if (D.IsList(r["p"]))
                    {
                        l9_["p"] = r["p"];
                    }
                }));
            case "armar":
                var p = r["p"];
                if ((!(D.IsList(p))) || (D.AsList<object>(p).Length != 3))
                {
                    return null;
                }
                if (State.Cages.Length >= CageRules.MaxPerWorld)
                {
                    return null;
                }
                return @out("jaula", new DartMap<string, object> { { "op", "armada" }, { "i", State.NextId }, { "p", D.AsList<object>(p) } });
            case "levantar":
                long id3 = FarmAuthorityLib._int(r["i"]);
                if (!State.Cages.ContainsKey(id3))
                {
                    return null;
                }
                return @out("jaula", new DartMap<string, object> { { "op", "levantada" }, { "i", id3 } });
            case "vaciar":
                var cage = State.Cages[FarmAuthorityLib._int(r["i"])];
                if (cage is null)
                {
                    return null;
                }
                if (!CageRules.Ready(cage.Since, now, nearBase: D.Eq(r["base"], true)))
                {
                    return null;
                }
                AnimalHabitat hab = ((r["hab"] is long) && (D.Int(r["hab"])) >= 0 && (D.Int(r["hab"])) < AnimalHabitat.Values.Length) ? (AnimalHabitat)(AnimalHabitat.Values[D.Int(r["hab"])]) : (AnimalHabitat)(null);
                var sp2 = CageRules.CatchOf(cage.Id, cage.Since, hab);
                if (sp2 is null)
                {
                    return null;
                }
                return @out("jaula", new DartMap<string, object>
                {
                    { "op", "vaciada" },
                    { "i", cage.Id },
                    { "o", new DartMap<string, long> { { sp2.Item, 1L } } },
                });
            case "soltar":
            case "encerrar":
                long penId2 = FarmAuthorityLib._int(r["pen"]);
                var piece = Build().Pieces[penId2];
                if ((piece is null) || (piece.Def.Use != PieceUse.Pen))
                {
                    return null;
                }
                if ((State.Pens[penId2] is { } t10_ ? ((bool?)t10_.Full) : default(bool?)) ?? false)
                {
                    return null;
                }
                var sp3 = FarmAnimals.Of(((string)r["sp"]) ?? "");
                if (sp3 is null)
                {
                    return null;
                }
                long id4 = State.NextId;
                long seed = PlantsLib.MixRoll(penId2, id4, D.Floor(now));
                if (D.Eq(r["k"], "soltar"))
                {
                    return D.Build(new DartMap<string, object>(), l11_ =>
                    {
                        l11_.AddAll(@out("entra", new DartMap<string, object>
                        {
                            { "pen", penId2 },
                            { "a", id4 },
                            { "sp", sp3.Id },
                            { "sd", seed },
                            { "o", new DartMap<string, long> { { sp3.Item, 1L } } },
                        }));
                        l11_["b"] = piece.Base;
                    });
                }
                // Encerrar al que te seguía con su comida: se gasta 1 (§5.4 a).
                // Con el lazo (`fauna_por_planeta.md` §3) no se gasta nada.
                long wild = FarmAuthorityLib._int(r["i"]);
                var food = ((string)r["f"]) ?? "";
                bool lasso = food == FarmItems.Lazo;
                if ((!State.Alive(wild, now)) || (!(lasso || sp3.Eats(food))))
                {
                    return null;
                }
                return D.Build(new DartMap<string, object>(), l12_ =>
                {
                    l12_.AddAll(@out("entra", new DartMap<string, object>
                    {
                        { "pen", penId2 },
                        { "a", id4 },
                        { "sp", sp3.Id },
                        { "sd", seed },
                        { "g", wild },
                        { "h", now + FarmSpawner.RespawnSec },
                        { "o", lasso ? new DartMap<string, long>() : new DartMap<string, long> { { food, 1L } } },
                    }));
                    l12_["b"] = piece.Base;
                });
            case "alimentar":
                // Dar de comer (§7): al que pidió quien da (el más cercano en su
                // PC) o, si ya no quiere, al primero que quiera.
                long penId3 = FarmAuthorityLib._int(r["pen"]);
                var food2 = ((string)r["f"]) ?? "";
                var all = State.PenAnimals(penId3);
                PenAnimal pick = ((all[FarmAuthorityLib._int(r["a"])] is { } t15_ ? t15_.Wants(food2, now) : default(bool?)) ?? false) ? all[FarmAuthorityLib._int(r["a"])] : ((PenAnimal)(object)(D.Also(D.Build(new DartList<PenAnimal>(), l14_ =>
                {
                    l14_.AddAll(all.Values);
                }), o13_ => { o13_.Sort((PenAnimal x, PenAnimal y) => D.Compare(x.Id, y.Id)); })).Where((PenAnimal x) => x.Wants(food2, now)).FirstOrNull);
                if (pick is null)
                {
                    return null;
                }
                var change = @out("comida", new DartMap<string, object>
                {
                    { "pen", penId3 },
                    { "a", pick.Id },
                    { "o", D.Eq(r["ay"], true) ? new DartMap<string, long>() : new DartMap<string, long> { { food2, 1L } } },
                });
                // La da una ayudante, del cofre (§7.1): no gasta de tu mochila.
                if (D.Eq(r["ay"], true)) change["ay"] = true;
                if (!pick.Adult(now))
                {
                    return change;
                }
                // ¿Hay otro de su especie enamorado? Cría al instante, si cabe.
                var mate = ((PenAnimal)(object)(D.Also(D.Build(new DartList<PenAnimal>(), l17_ =>
                {
                    l17_.AddAll(all.Values);
                }), o16_ => { o16_.Sort((PenAnimal x, PenAnimal y) => D.Compare(x.Id, y.Id)); })).Where((PenAnimal x) => (x.Id != pick.Id) && (x.Species == pick.Species) && x.Adult(now) && x.InLove(now)).FirstOrNull);
                if ((mate is null) || all.Length >= PenRules.Capacity)
                {
                    return change;
                }
                long id = State.NextId;
                return D.Build(new DartMap<string, object>(), l18_ =>
                {
                    l18_.AddAll(change);
                    l18_["cr"] = new DartMap<string, long>
                    {
                        { "a", id },
                        { "p", mate.Id },
                        { "sd", PlantsLib.MixRoll(penId3, id, D.Floor(now)) },
                    };
                });
            case "recoger":
                long penId4 = FarmAuthorityLib._int(r["pen"]);
                DartList<long> ids = new DartList<long>();
                var loot2 = new DartMap<string, long>();
                foreach (var a3 in State.PenAnimals(penId4).Values)
                {
                    var got = ProductRules.LootOf(a3, now);
                    if (got.IsEmpty)
                    {
                        continue;
                    }
                    ids.Add(a3.Id);
                    foreach (var e in got.Entries)
                    {
                        loot2[((string)(object)e.Key)] = (loot2.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
                    }
                }
                if (ids.IsEmpty)
                {
                    return null;
                }
                return @out("recogido", new DartMap<string, object> { { "pen", penId4 }, { "as", ids }, { "o", loot2 } });
            case "ayudar":
                return _help(r, @base, now, @out);
            case "estacar":
                bool on = D.Eq(r["on"], true);
                var marks = State.MarksOf(@base);
                if (!on)
                {
                    var ok7 = D.Build(new DartList<long>(), l19_ =>
                    {
                        foreach (long k in keys.ToSet())
                        {
                            if (marks.Contains(k))
                            {
                                l19_.Add(k);
                            }
                        }
                    });
                    return ok7.IsEmpty ? (DartMap<string, object>)(null) : (DartMap<string, object>)(@out("estacada", new DartMap<string, object> { { "c", ok7 }, { "on", false } }));
                }
                var b = Build();
                if (!b.Bases.ContainsKey(@base))
                {
                    return null;
                }
                long room = PlotRules.MaxPerBase - have.Length - marks.Length;
                DartList<long> ok2 = new DartList<long>();
                foreach (long k in keys.ToSet())
                {
                    if (room <= 0)
                    {
                        break;
                    }
                    if (have.ContainsKey(k) || marks.Contains(k))
                    {
                        continue;
                    }
                    var (i, j) = PlotRules.Unkey(k);
                    if (PlotRules.Blocked(b, @base, i, j) is not null)
                    {
                        continue;
                    }
                    ok2.Add(k);
                    room--;
                }
                return ok2.IsEmpty ? (DartMap<string, object>)(null) : (DartMap<string, object>)(@out("estacada", new DartMap<string, object> { { "c", ok2 }, { "on", true } }));
            case "saco":
                var seed2 = ((string)r["p"]) ?? "";
                if (Plants.OfSeed(seed2) is null)
                {
                    return null;
                }
                long room2 = HelperJobs.SackMax - (State.SackOf(@base).Get(seed2) ?? 0);
                long n = D.Clamp(FarmAuthorityLib._int(r["n"]), 0L, room2);
                if (n <= 0)
                {
                    return null;
                }
                return @out("ensacado", new DartMap<string, object> { { "p", seed2 }, { "n", n } });
            case "contratar":
                if (!Build().Bases.ContainsKey(@base))
                {
                    return null;
                }
                var from = ((string)r["de"]) ?? "";
                var name = ((string)r["n"]) ?? "";
                var village = ((string)r["ald"]) ?? "";
                // La que se muda va una vez; cada vecino recomienda a un pariente.
                bool taken = DartString.IsNotEmpty(village) ? State.Moved(from) : State.Recommended(from);
                if (DartString.IsEmpty(from) || DartString.IsEmpty(name) || taken)
                {
                    return null;
                }
                if (State.HandsAt(@base).Length >= HelperJobs.PeoplePerBase)
                {
                    return null;
                }
                // La que se muda necesita cama libre (`aldeas_y_liga.md` §15.3).
                if (DartString.IsNotEmpty(village) && FreeBeds(@base) <= 0)
                {
                    return null;
                }
                var hand = new FarmHand(id: State.NextId, name: name, tint: FarmAuthorityLib._int(r["co"]), @base: @base, from: from, who: who, hiredAt: now, trade: HandTrade.Values.AsNameMap()[D.As<string>(r["of"])] ?? HandTrade.Campo, skin: D.WholeOrNull(r["pi"]), tall: ((D.NumOrNull(r["al"])) is { } t21_ ? t21_ : default(double?)) ?? 1.0, wide: ((D.NumOrNull(r["an"])) is { } t22_ ? t22_ : default(double?)) ?? 1.0, village: village);
                return @out("contratada", new DartMap<string, object> { { "h", hand.ToJson() }, { "o", r["o"] } });
            case "tarea":
                var h = State.Hands[FarmAuthorityLib._int(r["h"])];
                var task = ((string)r["ta"]) ?? "";
                if ((h is null) || (!HelperJobs.Cycle(h.Skills).Contains(task)) || (h.Task_ == task))
                {
                    return null;
                }
                return @out("tareada", new DartMap<string, object> { { "h", h.Id }, { "ta", task } });
            case "despedir":
                if (!State.Hands.ContainsKey(FarmAuthorityLib._int(r["h"])))
                {
                    return null;
                }
                return @out("despedida", new DartMap<string, object> { { "h", FarmAuthorityLib._int(r["h"]) } });
            case "sacar":
                long penId5 = FarmAuthorityLib._int(r["pen"]);
                long a = FarmAuthorityLib._int(r["a"]);
                if (!State.PenAnimals(penId5).ContainsKey(a))
                {
                    return null;
                }
                return @out("sale", new DartMap<string, object> { { "pen", penId5 }, { "a", a } });
            case "faenar":
                // Faenar en el corral (`fauna_por_planeta.md` §3): se desvanece y
                // suelta su botín; la cría no se faena.
                long penId = FarmAuthorityLib._int(r["pen"]);
                var a2 = State.PenAnimals(penId)[FarmAuthorityLib._int(r["a"])];
                if ((a2 is null) || (!a2.Adult(now)))
                {
                    return null;
                }
                return @out("faenado", new DartMap<string, object> { { "pen", penId }, { "a", a2.Id }, { "o", FarmAnimals.Loot(a2.Species) } });
        }
        return null;
    }

    /// <summary>
    /// Lo que hacen en la huerta y los corrales de [base] las ayudantes
    /// (`granja.md` §9.3): arar hasta [r]`arar` estacas, sembrar del saco
    /// ([r]`sembrar`), regar ([r]`regar`), cosechar con el nivel
    /// [r]`cultivar` (0: nadie) y cuidar los animales ([r]`cargar`). Con
    /// [r]`solo` (claves) solo esas celdas y estacas; con [r]`pen`, solo ese
    /// corral (los viajes que se ven). Lo cosechado y lo cuidado va a quien
    /// pide (que lo deja en el cofre); las semillas que sobran, al saco.
    /// </summary>
    public DartMap<string, object> _help(DartMap<string, object> r, long @base, double now, System.Func<string, DartMap<string, object>, DartMap<string, object>> @out)
    {
        var plots = State.PlotsOf(@base);
        DartSet<long> only = (D.IsList(r["solo"])) ? (DartSet<long>)(D.Build(new DartSet<long>(), l23_ =>
        {
            foreach (var k in D.AsList<object>(r["solo"]))
            {
                l23_.Add(FarmAuthorityLib._int(k));
            }
        })) : (DartSet<long>)(null);
        bool here(long k)
        {
            return (only is null) || only.Contains(k);
        }
        DartList<long> wet = new DartList<long>();
        DartList<long> cut = new DartList<long>();
        DartList<long> tilled = new DartList<long>();
        var resow = new DartMap<string, string>();
        var sown = new DartMap<string, string>();
        var loot = new DartMap<string, long>();
        var sack = new DartMap<string, long>();
        void add(DartMap<string, long> m)
        {
            foreach (var e in m.Entries)
            {
                if (D.L(e.Value) > 0)
                {
                    loot[((string)(object)e.Key)] = (loot.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
                }
            }
        }
        // Arar las estacas (en orden de clave: igual en todas las PCs).
        long till = FarmAuthorityLib._int(r["arar"]);
        if (till > 0)
        {
            var b = Build();
            long room = PlotRules.MaxPerBase - plots.Length;
            foreach (long k in D.Also(D.Build(new DartList<long>(), l25_ =>
            {
                l25_.AddAll(State.MarksOf(@base));
            }), o24_ => { o24_.Sort(); }))
            {
                if (tilled.Length >= till || room <= 0)
                {
                    break;
                }
                if ((!here(k)) || plots.ContainsKey(k))
                {
                    continue;
                }
                var (i, j) = PlotRules.Unkey(k);
                if (PlotRules.Blocked(b, @base, i, j) is not null)
                {
                    continue;
                }
                tilled.Add(k);
                room--;
            }
        }
        long level = FarmAuthorityLib._int(r["cultivar"]);
        var left = D.Build(new DartMap<string, long>(), l26_ =>
        {
            l26_.AddAll(State.SackOf(@base));
        });
        foreach (var e in plots.Entries)
        {
            if (!here(D.L(e.Key)))
            {
                continue;
            }
            var p = ((PlotState)(object)e.Value);
            var def = p.Def;
            if (def is null)
            {
                // Sembrar lo vacío con su plan, si hay semilla en el saco.
                var plan = Plants.Of(p.Plan ?? "");
                if ((D.Eq(r["sembrar"], true)) && (plan is not null) && (left.Get(plan.Seed) ?? 0) > 0)
                {
                    left[plan.Seed] = left.Get(plan.Seed).Value - 1;
                    sown[$"{D.L(e.Key)}"] = plan.Id;
                }
                continue;
            }
            if (p.Ripe(now))
            {
                if (level <= 0)
                {
                    continue;
                }
                long roll = PlantsLib.MixRoll(@base, D.L(e.Key), D.Floor(now));
                var got = HelperJobs.Harvest(PlotState.Harvest(def, roll), level, roll);
                cut.Add(D.L(e.Key));
                // Vuelve a sembrar con una semilla de lo que dio; las que sobran,
                // al saco.
                long seeds = got.RemoveOrNull(def.Seed) ?? 0;
                if (seeds > 0)
                {
                    resow[$"{D.L(e.Key)}"] = def.Id;
                }
                if (seeds > 1)
                {
                    sack[def.Seed] = (sack.Get(def.Seed) ?? 0) + seeds - 1;
                }
                add(got);
            }
            else if ((D.Eq(r["regar"], true)) && (!p.WetAt(now)))
            {
                wet.Add(D.L(e.Key));
            }
        }
        var pens = new DartMap<string, DartList<long>>();
        if (D.Eq(r["cargar"], true))
        {
            long? onlyPen = (r["pen"] is null) ? (long?)(null) : (long?)(FarmAuthorityLib._int(r["pen"]));
            foreach (var e in State.Pens.Entries)
            {
                if (((PenState)(object)e.Value).Base != @base)
                {
                    continue;
                }
                if ((onlyPen is not null) && (D.L(e.Key) != onlyPen.Value))
                {
                    continue;
                }
                DartList<long> ids = new DartList<long>();
                foreach (var a in ((PenState)(object)e.Value).Animals.Values)
                {
                    var got = ProductRules.LootOf(a, now);
                    if (got.IsEmpty)
                    {
                        continue;
                    }
                    ids.Add(a.Id);
                    add(got);
                }
                if (ids.IsNotEmpty)
                {
                    pens[$"{D.L(e.Key)}"] = ids;
                }
            }
        }
        if (wet.IsEmpty && cut.IsEmpty && pens.IsEmpty && tilled.IsEmpty && sown.IsEmpty)
        {
            return null;
        }
        return @out("ayudado", D.Build(new DartMap<string, object>(), l27_ =>
        {
            l27_["c"] = wet;
            l27_["cos"] = cut;
            l27_["res"] = resow;
            l27_["pens"] = pens;
            l27_["o"] = loot;
            if (tilled.IsNotEmpty)
            {
                l27_["ar"] = tilled;
            }
            if (sown.IsNotEmpty)
            {
                l27_["se"] = sown;
            }
            if (sack.IsNotEmpty)
            {
                l27_["sa"] = sack;
            }
        }));
    }

    /// <summary>
    /// Bases y corrales que ya no están (los borró la construcción): un
    /// cambio que los quita de la granja, o null si todo sigue.
    /// </summary>
    public DartMap<string, object> Cleanup(double now)
    {
        var b = Build();
        var bases = D.Build(new DartSet<long>(), l28_ =>
        {
            l28_.AddAll(State.Plots.Keys);
            foreach (var p in State.Pens.Values)
            {
                l28_.Add(p.Base);
            }
        }).Where((long id) => !b.Bases.ContainsKey(id)).ToList();
        var pens = D.Build(new DartList<long>(), l29_ =>
        {
            foreach (var e in State.Pens.Entries)
            {
                if (b.Bases.ContainsKey(((PenState)(object)e.Value).Base) && ((b.Pieces[D.L(e.Key)] is { } t31_ ? t31_.Def.Use : default(PieceUse)) != PieceUse.Pen))
                {
                    l29_.Add(D.L(e.Key));
                }
            }
        });
        if (bases.IsEmpty && pens.IsEmpty)
        {
            return null;
        }
        return new DartMap<string, object>
        {
            { "k", "limpia" },
            { "s", _nextSeq() },
            { "t", now },
            { "bases", bases },
            { "corrales", pens },
        };
    }

    /// <summary>Lluvia sobre [base] (`granja.md` §4.4): moja lo sembrado.</summary>
    public DartMap<string, object> Rain(long @base, double now)
    {
        var keys = D.Build(new DartList<long>(), l32_ =>
        {
            foreach (var e in State.PlotsOf(@base).Entries)
            {
                if ((((PlotState)(object)e.Value).Plant is not null) && (!((PlotState)(object)e.Value).Ripe(now)))
                {
                    l32_.Add(D.L(e.Key));
                }
            }
        });
        if (keys.IsEmpty)
        {
            return null;
        }
        return new DartMap<string, object>
        {
            { "k", "regada" },
            { "s", _nextSeq() },
            { "t", now },
            { "b", @base },
            { "c", keys },
        };
    }
}
public static partial class FarmAuthorityLib
{

    public static long _int(object v)
    {
        return D.WholeOrNull(v) ?? 0;
    }
}
