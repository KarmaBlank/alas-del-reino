// Traducido de features/building/domain/build_authority.dart.
#nullable disable
namespace Worldloom.Features.Building.Domain;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// Quien decide las bases (`construccion.md` §12): el anfitrión, o uno
/// mismo jugando solo. Recibe **pedidos** y devuelve los **cambios** que
/// todos aplican; el primero que llega gana. Como `WorldAuthority` de la
/// fase 3.
/// </summary>
public partial class BuildAuthority
{
    public readonly BuildState State;
    public long _ids = 0;

    public BuildAuthority(BuildState state)
    {
        this.State = state;
    }

    public long _newId()
    {
        long id = System.Math.Max(State.NextId, _ids);
        _ids = id + 1;
        return id;
    }

    /// <summary>
    /// Arma los cambios de [req] hecho a la hora [now] (reloj del mundo).
    /// No los aplica: los aplica quien los recibe (incluido el anfitrión).
    /// </summary>
    public DartList<DartMap<string, object>> Handle(DartMap<string, object> req, double now)
    {
        DartList<DartMap<string, object>> @out = new DartList<DartMap<string, object>>();
        long seq = State.Seq;
        void emit(DartMap<string, object> c)
        {
            @out.Add(D.Build(new DartMap<string, object>(), l1_ =>
            {
                l1_.AddAll(c);
                l1_["s"] = (++seq);
                l1_["t"] = now;
            }));
        }
        var who = ((string)req["j"]) ?? "";
        switch (req["k"])
        {
            case "fundar_lomo":
                _foundCarried(req, who, emit);
                break;
            case "construir":
                // Una pendiente de andamio: tiene que seguir ahí, la misma.
                var a = req["a"];
                if ((D.IsList(a)) && (D.AsList<object>(a).Length == 2) && (_pendingOf(D.AsList<object>(a), req) is null))
                {
                    return @out;
                }
                _build(req, who, emit, undo: null);
                break;
            case "proyectar":
                _project(req, who, emit);
                break;
            case "quitar_andamio":
                if (!State.Scaffolds.ContainsKey(BuildAuthorityLib._int(req["i"])))
                {
                    return @out;
                }
                emit(new DartMap<string, object> { { "k", "andamio" }, { "i", BuildAuthorityLib._int(req["i"]) }, { "j", who } });
                _dropEmpty(State.Scaffolds[BuildAuthorityLib._int(req["i"])], emit);
                break;
            case "quitar_pendiente":
                var sc = State.Scaffolds[BuildAuthorityLib._int(req["i"])];
                if ((sc is null) || (!sc.Pending.ContainsKey(BuildAuthorityLib._int(req["x"]))))
                {
                    return @out;
                }
                emit(new DartMap<string, object>
                {
                    { "k", "pendiente_quitada" },
                    { "i", sc.Id },
                    { "x", BuildAuthorityLib._int(req["x"]) },
                    { "j", who },
                });
                if (sc.Pending.Length <= 1)
                {
                    _dropEmpty(sc, emit);
                }
                break;
            case "construir_todo":
                _buildAll(req, who, emit);
                break;
            case "desarmar":
                _dismantle(BuildAuthorityLib._int(req["i"]), who, emit, undo: null);
                break;
            case "deshacer":
                (UndoEntry Entry, long Pop)? t = State.UndoTarget();
                if ((t is null) || (t.Value.Entry.Id != BuildAuthorityLib._int(req["e"])))
                {
                    return @out;
                }
                if (t.Value.Entry.Placed)
                {
                    _dismantle(t.Value.Entry.Piece.Id, who, emit, undo: t.Value.Pop);
                }
                else
                {
                    var p2 = t.Value.Entry.Piece;
                    _build(D.Build(new DartMap<string, object>(), l2_ =>
                    {
                        l2_.AddAll(req);
                        l2_["b"] = p2.Base;
                        l2_["o"] = p2.Type;
                        l2_["x"] = p2.X;
                        l2_["z"] = p2.Z;
                        l2_["h"] = p2.H;
                        l2_["g"] = p2.Yaw;
                        if (p2.Free)
                        {
                            l2_["l"] = true;
                        }
                        if (p2.Tilt is var s3_ && s3_ is { } t4_ && t4_ is var t2)
                        {
                            l2_["n"] = DartList<double>.Of(new double[] { t2.Item1, t2.Item2 });
                        }
                    }), who, emit, undo: t.Value.Pop);
                }
                break;
            case "cofre":
                var chest = State.Chests[BuildAuthorityLib._int(req["c"])];
                var item = (string)req["o"];
                long n = BuildAuthorityLib._int(req["n"]);
                if ((chest is null) || (item is null) || (n == 0))
                {
                    return @out;
                }
                if (n > 0 && chest.RoomFor(item) < n)
                {
                    return @out;
                }
                if (n < 0 && chest.Count(item) < (-n))
                {
                    return @out;
                }
                emit(new DartMap<string, object> { { "k", "cofre" }, { "c", req["c"] }, { "o", item }, { "n", n }, { "j", who } });
                break;
            case "cofre_nivel":
                _upgradeChest(req, who, emit);
                break;
            case "cofre_tipo":
                long id = BuildAuthorityLib._int(req["c"]);
                if (!State.Chests.ContainsKey(id))
                {
                    return @out;
                }
                var tag = StorageCategory.ByName((string)req["tipo"]);
                emit(new DartMap<string, object>
                {
                    { "k", "cofre_tipo" },
                    { "c", id },
                    { "tipo", (tag is { } t5_ ? t5_.EnumName : default(string)) },
                    { "j", who },
                });
                break;
            case "cofre_orden":
                long id2 = BuildAuthorityLib._int(req["c"]);
                if (!State.Chests.ContainsKey(id2))
                {
                    return @out;
                }
                emit(new DartMap<string, object> { { "k", "cofre_orden" }, { "c", id2 }, { "o", req["o"] }, { "j", who } });
                break;
            case "deposito":
                var moves = req["d"];
                if ((!(D.IsMap(moves))) || D.AsMap<object, object>(moves).IsEmpty)
                {
                    return @out;
                }
                // Todo o nada: cada cofre existe y le cabe lo suyo (lo de la
                // mochila lo mira quien pide: es suya).
                foreach (var e in D.AsMap<object, object>(moves).Entries)
                {
                    var chest2 = State.Chests[DartInt.TryParse($"{D.S(e.Key)}") ?? (-1)];
                    var items = e.Value;
                    if ((chest2 is null) || (!(D.IsMap(items))))
                    {
                        return @out;
                    }
                    var sim = ChestRules.Resize(chest2, chest2.Size);
                    foreach (var i in D.AsMap<object, object>(items).Entries)
                    {
                        long n2 = BuildAuthorityLib._int(i.Value);
                        if (n2 <= 0 || sim.Add((string)i.Key, n2) > 0)
                        {
                            return @out;
                        }
                    }
                }
                emit(new DartMap<string, object> { { "k", "deposito" }, { "d", D.AsMap<object, object>(moves) }, { "j", who } });
                break;
            case "plantar":
                var pot2 = State.Pots[BuildAuthorityLib._int(req["m"])];
                var plant = Plants.OfSeed(((string)req["o"]) ?? "");
                if ((pot2 is null) || (pot2.Plant is not null) || (plant is null))
                {
                    return @out;
                }
                emit(new DartMap<string, object> { { "k", "plantada" }, { "m", req["m"] }, { "p", plant.Id }, { "j", who } });
                break;
            case "regar":
                var pot3 = State.Pots[BuildAuthorityLib._int(req["m"])];
                if ((pot3 is null) || (pot3.Plant is null) || pot3.Ripe(now))
                {
                    return @out;
                }
                emit(new DartMap<string, object> { { "k", "regada" }, { "m", DartList<object>.Of(new object[] { req["m"] }) } });
                break;
            case "cosechar":
                long id4 = BuildAuthorityLib._int(req["m"]);
                var pot = State.Pots[id4];
                var def = (pot is { } t6_ ? t6_.Def : default(PlantDef));
                if ((pot is null) || (def is null) || (!pot.Ripe(now)))
                {
                    return @out;
                }
                emit(new DartMap<string, object>
                {
                    { "k", "cosechada" },
                    { "m", id4 },
                    { "j", who },
                    { "o", PotState.Harvest(def, PlantsLib.MixRoll(id4, D.Floor(now))) },
                });
                break;
            case "hueco":
                // Abrir o cerrar cuadros de una pared (`construccion_v3.md` §5).
                long id3 = BuildAuthorityLib._int(req["p"]);
                var p = State.Pieces[id3];
                long m = BuildAuthorityLib._int(req["m"]);
                if ((p is null) || (WallHoles.Why(p.Type, m) is not null))
                {
                    return @out;
                }
                var inv = req["inv"];
                var pay = req["cofres"];
                emit(new DartMap<string, object>
                {
                    { "k", "huecos" },
                    { "p", id3 },
                    { "m", m },
                    { "j", who },
                    { "inv", (D.IsMap(inv)) ? (DartMap<object, object>)(D.AsMap<object, object>(inv)) : (DartMap<object, object>)(new DartMap<string, long>().Cast<object, object>()) },
                    { "cofres", (D.IsMap(pay)) ? (DartMap<object, object>)(D.AsMap<object, object>(pay)) : (DartMap<object, object>)(new DartMap<string, object>().Cast<object, object>()) },
                });
                break;
            case "puerta":
                // Abrir o cerrar una puerta (§7.3): cualquiera, en cualquier base.
                long id5 = BuildAuthorityLib._int(req["p"]);
                if ((State.Pieces[id5] is { } t8_ ? t8_.Def.Use : default(PieceUse)) != PieceUse.Door)
                {
                    return @out;
                }
                emit(new DartMap<string, object> { { "k", "puerta" }, { "p", id5 }, { "a", D.Eq(req["a"], true) } });
                break;
            case "ayuda":
                _help(req, now, emit);
                break;
        }
        return @out;
    }

    /// <summary>
    /// La obra del lomo de un titán recién domado (`colosales.md` §11.3):
    /// una por titán; su marco (centro, arriba y x) lo da quien conoce la
    /// pose y después lo mueve cada cuadro.
    /// </summary>
    public void _foundCarried(DartMap<string, object> req, string who, System.Action<DartMap<string, object>> emit)
    {
        var carrier = req["lomo"];
        if ((!(carrier is string)) || DartString.IsEmpty(((string)carrier)))
        {
            return;
        }
        foreach (var b in State.Bases.Values)
        {
            if (b.Carrier == ((string)carrier))
            {
                return;
            }
        }
        if (State.Bases.Length >= BaseRules.MaxBases)
        {
            return;
        }
        var c = req["c"];
        var u = req["u"];
        var e = req["e"];
        if ((c is null) || (u is null) || (e is null))
        {
            return;
        }
        long id = _newId();
        emit(new DartMap<string, object>
        {
            { "k", "fundada" },
            { "b", id },
            { "c", c },
            { "u", u },
            { "e", e },
            { "lomo", ((string)carrier) },
            { "nombre", ((string)req["nombre"]) ?? "Lomo" },
            { "j", who },
        });
    }

    /// <summary>
    /// Funda una obra en [at]. Devuelve su id, o null si no se puede (§4;
    /// sin fogata desde `construccion_v3.md` §6).
    /// </summary>
    public long? _foundAt(Vector3 at, object up, string who, System.Action<DartMap<string, object>> emit, bool raft = false)
    {
        if (State.FoundProblem(at) is not null)
        {
            return null;
        }
        long id = _newId();
        var seeds = new DartMap<string, long>();
        for (long k = 0; k < 3; k++)
        {
            var p = Plants.Pick(PlantsLib.MixRoll(id, k, 0L));
            seeds[p.Seed] = (seeds.Get(p.Seed) ?? 0) + 1;
        }
        var used = D.Build(new DartSet<string>(), l9_ =>
        {
            foreach (var b in State.Bases.Values)
            {
                l9_.Add(b.Name);
            }
        });
        var name = BuildState.Names.FirstWhere((string n) => !used.Contains(n), orElse: () => BuildState.Names[D.Mod(id, BuildState.Names.Length)]);
        emit(D.Build(new DartMap<string, object>(), l10_ =>
        {
            l10_["k"] = "fundada";
            l10_["b"] = id;
            l10_["c"] = BuildStateLib.BuildVecJson(at);
            l10_["u"] = up ?? BuildStateLib.BuildVecJson(at.Normalized());
            if (raft)
            {
                l10_["lomo"] = $"{RaftRules.CarrierPrefix}{id}";
            }
            if (raft)
            {
                l10_["e"] = BuildStateLib.BuildVecJson(new BaseFrame(at, at.Normalized()).East);
            }
            l10_["nombre"] = raft ? "Balsa" : name;
            l10_["j"] = who;
            l10_["o"] = seeds;
        }));
        return id;
    }

    /// <summary>[undo]: entradas que salen de la lista si esto es un deshacer.</summary>
    public void _build(DartMap<string, object> req, string who, System.Action<DartMap<string, object>> emit, long? undo)
    {
        var type = ((string)req["o"]) ?? "";
        var def = Pieces.Of(type);
        if (def is null)
        {
            return;
        }
        double x = BuildAuthorityLib._d(req["x"]);
        double z = BuildAuthorityLib._d(req["z"]);
        double yaw = BuildAuthorityLib._d(req["g"]);
        double h = BuildAuthorityLib._d(req["h"]);
        bool free = D.Eq(req["l"], true);
        // El camino que se cambia de material (§6) vuelve a quien construye.
        var old = State.Pieces[BuildAuthorityLib._int(req["reemplaza"])];
        PieceRecord replace = ((old is not null) && old.Def.IsPath && def.IsPath) ? (PieceRecord)(old) : (PieceRecord)(null);
        // La primera pieza fuera de toda base funda una (§4): su centro es
        // el pie de la pieza, que queda en (0, 0, 0).
        var fb = req["fb"];
        if ((!req.ContainsKey("b")) && (D.IsMap(fb)))
        {
            var at = BuildStateLib.BuildVecFromJson(D.AsMap<object, object>(fb)["c"]);
            if (State.FoundProblem(at) is not null)
            {
                return;
            }
            if ((D.IsMap(req["cofres"])) && (D.AsMap<object, object>(req["cofres"])).IsNotEmpty)
            {
                return;
            }
            DartList<DartMap<string, object>> pending = new DartList<DartMap<string, object>>();
            bool raft = type == Pieces.BalsaTroncos;
            if (raft != (D.Eq(D.AsMap<object, object>(fb)["balsa"], true)))
            {
                return;
            }
            long? id = _foundAt(at, D.AsMap<object, object>(fb)["u"], who, ((a0) => pending.Add(a0)), raft: raft);
            if (id is null)
            {
                return;
            }
            // Se valida contra la base que nacería.
            var probe = new BuildState();
            probe.Bases[id.Value] = new BuildBase(id.Value, at, BuildStateLib.BuildVecFromJson(D.AsMap<object, object>(fb)["u"]), "", carrier: raft ? (string)($"{RaftRules.CarrierPrefix}{id.Value}") : (string)(null));
            if (probe.PlacementProblem(id.Value, type, x, z, yaw, h: h, free: free) is not null)
            {
                return;
            }
            if (!_paid(def, req, id.Value))
            {
                return;
            }
            pending.ForEach(emit);
            _emitBuilt(req, who, emit, undo: undo, @base: id.Value, x: x, z: z, h: h, yaw: yaw);
            return;
        }
        long @base = BuildAuthorityLib._int(req["b"]);
        if (State.PlacementProblem(@base, type, x, z, yaw, h: h, free: free, replacing: (replace is { } t11_ ? ((long?)t11_.Id) : default(long?))) is not null)
        {
            return;
        }
        if (!_paid(def, req, @base))
        {
            return;
        }
        if (replace is not null)
        {
            emit(new DartMap<string, object>
            {
                { "k", "desarmada" },
                { "i", replace.Id },
                { "j", who },
                { "o", replace.Def.Cost },
                { "e", _newId() },
            });
        }
        _emitBuilt(req, who, emit, undo: undo, @base: @base, x: x, z: z, h: h, yaw: yaw);
    }

    /// <summary>
    /// Lo que se paga alcanza: lo de los cofres de [base] tiene que estar
    /// (el inventario lo mira quien pide: es suyo).
    /// </summary>
    public bool _paid(PieceDef def, DartMap<string, object> req, long @base)
    {
        return _paidCost(def.Cost, req, @base);
    }

    public bool _paidCost(DartMap<string, long> cost, DartMap<string, object> req, long @base)
    {
        // Lo que se paga de los cofres tiene que estar (el inventario lo
        // mira quien pide: es suyo).
        var pay = req["cofres"];
        var paid = new DartMap<string, long>();
        if (D.IsMap(pay))
        {
            foreach (var e in D.AsMap<object, object>(pay).Entries)
            {
                var chest = State.Chests[DartInt.TryParse($"{D.S(e.Key)}") ?? (-1)];
                var items = e.Value;
                if ((chest is null) || (!(D.IsMap(items))))
                {
                    return false;
                }
                var owner = State.Pieces[DartInt.TryParse($"{D.S(e.Key)}") ?? (-1)];
                if ((owner is null) || (owner.Base != @base))
                {
                    return false;
                }
                foreach (var i in D.AsMap<object, object>(items).Entries)
                {
                    long n = BuildAuthorityLib._int(i.Value);
                    if (chest.Count((string)i.Key) < n)
                    {
                        return false;
                    }
                    paid[(string)i.Key] = (paid.Get(D.As<string>(i.Key)) ?? 0) + n;
                }
            }
        }
        var inv = req["inv"];
        if (D.IsMap(inv))
        {
            foreach (var e in D.AsMap<object, object>(inv).Entries)
            {
                paid[(string)e.Key] = (paid.Get(D.As<string>(e.Key)) ?? 0) + BuildAuthorityLib._int(e.Value);
            }
        }
        foreach (var e in cost.Entries)
        {
            if ((paid.Get(((string)(object)e.Key)) ?? 0) < D.L(e.Value))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>La pendiente [a] = [andamio, índice] si sigue y es la que se pide.</summary>
    public (double H, string Type, double X, double Yaw, double Z)? _pendingOf(DartList<object> a, DartMap<string, object> req)
    {
        var sc = State.Scaffolds[BuildAuthorityLib._int(a[0])];
        (double H, string Type, double X, double Yaw, double Z)? p = (sc is { } t12_ ? t12_.Pending.Get(BuildAuthorityLib._int(a[1])) : default((double H, string Type, double X, double Yaw, double Z)?));
        if ((sc is null) || (p is null))
        {
            return null;
        }
        if ((!D.Eq(req["o"], p.Value.Type)) || (BuildAuthorityLib._int(req["b"]) != sc.Base))
        {
            return null;
        }
        if (System.Math.Abs((BuildAuthorityLib._d(req["x"]) - p.Value.X)) > 1e-3 || System.Math.Abs((BuildAuthorityLib._d(req["z"]) - p.Value.Z)) > 1e-3 || System.Math.Abs((BuildAuthorityLib._d(req["h"]) - p.Value.H)) > 1e-3)
        {
            return null;
        }
        return p.Value;
    }

    /// <summary>
    /// Proyecta un plano como andamio (sin costo). Fuera de toda obra la
    /// funda, como la primera pieza.
    /// </summary>
    public void _project(DartMap<string, object> req, string who, System.Action<DartMap<string, object>> emit)
    {
        var pieces = ScaffoldOfBlueprints.Parse(req["p"]);
        var rows = req["p"];
        if (pieces.IsEmpty || (!(D.IsList(rows))) || (pieces.Length != D.AsList<object>(rows).Length))
        {
            return;
        }
        long @base = BuildAuthorityLib._int(req["b"]);
        DartList<DartMap<string, object>> pending = new DartList<DartMap<string, object>>();
        var fb = req["fb"];
        if ((!req.ContainsKey("b")) && (D.IsMap(fb)))
        {
            var at = BuildStateLib.BuildVecFromJson(D.AsMap<object, object>(fb)["c"]);
            long? id = _foundAt(at, D.AsMap<object, object>(fb)["u"], who, ((a0) => pending.Add(a0)));
            if (id is null)
            {
                return;
            }
            @base = id.Value;
        }
        else if (!State.Bases.ContainsKey(@base))
        {
            return;
        }
        foreach ((double H, string Type, double X, double Yaw, double Z) p in pieces.Values)
        {
            if (System.Math.Sqrt(p.X * p.X + p.Z * p.Z) > BaseRules.MaxSpan)
            {
                return;
            }
        }
        // Nada que choque con lo construido ni con otro andamio (§9.2).
        if (pending.IsEmpty && State.PlanClashes(@base, pieces.Values.ToList()).IsNotEmpty)
        {
            return;
        }
        pending.ForEach(emit);
        emit(new DartMap<string, object>
        {
            { "k", "proyectado" },
            { "i", _newId() },
            { "b", @base },
            { "nombre", $"{D.S(req["nombre"] ?? "Plano")}" },
            { "p", D.AsList<object>(rows) },
            { "j", who },
        });
    }

    /// <summary>
    /// Construye de una las pendientes [x] del andamio [i] (Enter, §9.2):
    /// todas o ninguna, con un solo pago.
    /// </summary>
    public void _buildAll(DartMap<string, object> req, string who, System.Action<DartMap<string, object>> emit)
    {
        var sc = State.Scaffolds[BuildAuthorityLib._int(req["i"])];
        var list = req["x"];
        if ((sc is null) || (!(D.IsList(list))) || D.AsList<object>(list).IsEmpty)
        {
            return;
        }
        var cost = new DartMap<string, long>();
        DartList<(long, (double H, string Type, double X, double Yaw, double Z))> todo = new DartList<(long, (double H, string Type, double X, double Yaw, double Z))>();
        foreach (var k in D.AsList<object>(list))
        {
            long i = BuildAuthorityLib._int(k);
            (double H, string Type, double X, double Yaw, double Z)? p = sc.Pending.Get(i);
            if ((p is null) || todo.Any(((long, (double H, string Type, double X, double Yaw, double Z)) t) => t.Item1 == i))
            {
                return;
            }
            if (State.PlacementProblem(sc.Base, p.Value.Type, p.Value.X, p.Value.Z, p.Value.Yaw, h: p.Value.H) is not null)
            {
                return;
            }
            foreach (var e in Pieces.Of(p.Value.Type).Cost.Entries)
            {
                cost[((string)(object)e.Key)] = (cost.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
            }
            todo.Add((i, p.Value));
        }
        if (!_paidCost(cost, req, sc.Base))
        {
            return;
        }
        bool first = true;
        foreach (var it13_ in todo)
        {
            long i = it13_.Item1;
            (double H, string Type, double X, double Yaw, double Z) p = it13_.Item2;
            _emitBuilt(new DartMap<string, object>
            {
                { "o", p.Type },
                { "a", DartList<long>.Of(new long[] { sc.Id, i }) },
                { "inv", first ? (object)(req["inv"]) : (object)(new DartMap<string, long>()) },
                { "cofres", first ? (object)(req["cofres"]) : (object)(new DartMap<string, object>()) },
            }, who, emit, undo: null, @base: sc.Base, x: p.X, z: p.Z, h: p.H, yaw: p.Yaw);
            first = false;
        }
    }

    /// <summary>
    /// La máscara de lo que se pide construir: la pendiente de un andamio
    /// lleva la suya (§5 v3).
    /// </summary>
    public long _maskOf(DartMap<string, object> req)
    {
        var @ref = req["a"];
        long m = ((D.IsList(@ref)) && (D.AsList<object>(@ref).Length == 2)) ? (State.Scaffolds[BuildAuthorityLib._int(D.AsList<object>(@ref)[0])] is { } t14_ ? t14_.Masks.Get(BuildAuthorityLib._int(D.AsList<object>(@ref)[1])) : default(long?)) ?? 0 : BuildAuthorityLib._int(req["m"] ?? 0L);
        return PieceMasks.Valid(((string)req["o"]) ?? "", m) ? m : 0L;
    }

    public void _emitBuilt(DartMap<string, object> req, string who, System.Action<DartMap<string, object>> emit, long? undo, long @base, double x, double z, double h, double yaw)
    {
        var pay = req["cofres"];
        var inv = req["inv"];
        var tilt = req["n"];
        // Un cofre sobre otro se apila (`inventario.md` §7).
        (long Below, double H, double X, double Yaw, double Z)? stack = ((Pieces.Of(((string)req["o"]) ?? "") is { } t15_ ? t15_.Use : default(PieceUse)) == PieceUse.Chest) ? ((long Below, double H, double X, double Yaw, double Z)?)(State.ChestStackAt(@base, x, z)) : ((long Below, double H, double X, double Yaw, double Z)?)(null);
        long mask = _maskOf(req);
        emit(D.Build(new DartMap<string, object>(), l16_ =>
        {
            l16_["k"] = "construida";
            l16_["i"] = _newId();
            if ((mask != 0) && PieceMasks.Valid(((string)req["o"]) ?? "", mask))
            {
                l16_["m"] = mask;
            }
            l16_["b"] = @base;
            l16_["o"] = req["o"];
            l16_["x"] = (stack is { } t17_ ? t17_.X : default(double?)) ?? x;
            l16_["z"] = (stack is { } t18_ ? t18_.Z : default(double?)) ?? z;
            l16_["h"] = (stack is { } t19_ ? t19_.H : default(double?)) ?? h;
            l16_["g"] = (stack is { } t20_ ? t20_.Yaw : default(double?)) ?? yaw;
            if (D.Eq(req["l"], true))
            {
                l16_["l"] = true;
            }
            if ((D.IsList(tilt)) && (D.AsList<object>(tilt).Length == 2))
            {
                l16_["n"] = D.AsList<object>(tilt);
            }
            if (req["a"] is var s21_ && D.ListIf(s21_) is { } a && (a.Length == 2))
            {
                l16_["a"] = a;
            }
            l16_["j"] = who;
            l16_["inv"] = (D.IsMap(inv)) ? (DartMap<object, object>)(D.AsMap<object, object>(inv)) : (DartMap<object, object>)(new DartMap<string, long>().Cast<object, object>());
            l16_["cofres"] = (D.IsMap(pay)) ? (DartMap<object, object>)(D.AsMap<object, object>(pay)) : (DartMap<object, object>)(new DartMap<string, object>().Cast<object, object>());
            l16_["e"] = (undo is null) ? _newId() : 0L;
            if (undo is not null)
            {
                l16_["u"] = true;
            }
            if (undo is { } t22_) l16_["pop"] = t22_;
        }));
    }

    /// <summary>
    /// Se va el andamio [sc]: si su obra no tiene nada más, se va con él. Vacía,
    /// seguiría imponiendo su grilla a lo que se ponga cerca (`construccion_v3.md` §9).
    /// </summary>
    public void _dropEmpty(ScaffoldOfBlueprints sc, System.Action<DartMap<string, object>> emit)
    {
        if (State.IsEmptyBase(sc.Base, except: sc.Id))
        {
            emit(new DartMap<string, object> { { "k", "borrada" }, { "b", sc.Base } });
        }
    }

    public void _dismantle(long id, string who, System.Action<DartMap<string, object>> emit, long? undo)
    {
        var p = State.Pieces[id];
        if (p is null)
        {
            return;
        }
        if (!((State.Chests[id] is { } t23_ ? ((bool?)t23_.IsEmpty) : default(bool?)) ?? true))
        {
            return;
        }
        if (State.ChestHasAbove(id))
        {
            return;
        }
        if ((State.DismantleGuard is { } t24_ ? t24_(p) : default(string)) is not null)
        {
            return;
        }
        if ((undo is null) && (State.RemovalProblem(id) is not null))
        {
            return;
        }
        emit(D.Build(new DartMap<string, object>(), l25_ =>
        {
            l25_["k"] = "desarmada";
            l25_["i"] = id;
            l25_["j"] = who;
            l25_["o"] = (p.Author == BuildState.WorksAuthor) ? new DartMap<string, long>() : p.Def.Cost;
            l25_["e"] = (undo is null) ? _newId() : 0L;
            if (undo is not null)
            {
                l25_["u"] = true;
            }
            if (undo is { } t26_) l25_["pop"] = t26_;
        }));
        // Sin piezas, la obra se va (la fogata ya no la sostiene, §6).
        var b = State.Bases[p.Base];
        // La obra del lomo es la plaza del titán: no se borra vacía.
        if ((b is not null) && ((b.Carrier is null) || RaftRules.IsRaft(b.Carrier)) && State.CountOf(b.Id) <= 1)
        {
            emit(new DartMap<string, object> { { "k", "borrada" }, { "b", b.Id } });
        }
    }

    public void _help(DartMap<string, object> req, double now, System.Action<DartMap<string, object>> emit)
    {
        long @base = BuildAuthorityLib._int(req["b"]);
        if (!State.Bases.ContainsKey(@base))
        {
            return;
        }
        var chests = State.ChestsOf(@base);
        var items = new DartMap<string, long>();
        var want = req["o"];
        if (chests.IsNotEmpty && (D.IsMap(want)))
        {
            var chest = (((long, Inventory))(object)chests.First).Item2;
            foreach (var e in D.AsMap<object, object>(want).Entries)
            {
                long n = System.Math.Min(BuildAuthorityLib._int(e.Value), chest.RoomFor((string)e.Key));
                if (n > 0)
                {
                    items[(string)e.Key] = n;
                }
            }
        }
        DartList<long> pots = (D.Eq(req["regar"], true)) ? D.Build(new DartList<long>(), l27_ =>
        {
            foreach (var p in State.PiecesOf(@base))
            {
                if (State.Pots[p.Id] is var s28_ && s28_ is { } t29_ && t29_ is var pot && ((pot.Plant is not null) && (!pot.Ripe(now))))
                {
                    l27_.Add(p.Id);
                }
            }
        }) : new DartList<long>();
        // Lo que las ayudantes sacan (comida para los corrales, `granja.md` §7.1): todo o nada.
        var take = new DartMap<string, DartMap<string, long>>();
        if (D.IsMap(req["q"]))
        {
            foreach (var e in D.AsMap<object, object>(req["q"]).Entries)
            {
                long left = BuildAuthorityLib._int(e.Value);
                foreach (var (id, chest) in chests)
                {
                    long n = System.Math.Min(left, chest.Count((string)e.Key));
                    if (n <= 0) continue;
                    if (!take.ContainsKey($"{id}")) take[$"{id}"] = new DartMap<string, long>();
                    take[$"{id}"][(string)e.Key] = n;
                    left -= n;
                }
                if (left > 0) return;
            }
        }
        if (items.IsEmpty && pots.IsEmpty && take.IsEmpty)
        {
            return;
        }
        emit(new DartMap<string, object>
        {
            { "k", "ayuda" },
            { "q", take },
            { "b", @base },
            { "c", chests.IsEmpty ? (long?)(null) : (long?)((((long, Inventory))(object)chests.First).Item1) },
            { "o", items },
            { "m", pots },
        });
    }

    /// <summary>
    /// Subir un cofre de nivel (`inventario.md` §6.1): el nivel siguiente,
    /// mesa si es el 3 y el pago completo (de la mochila y de los cofres
    /// de la base, como construir).
    /// </summary>
    public void _upgradeChest(DartMap<string, object> req, string who, System.Action<DartMap<string, object>> emit)
    {
        long id = BuildAuthorityLib._int(req["c"]);
        var piece = State.Pieces[id];
        if ((piece is null) || (!State.Chests.ContainsKey(id)))
        {
            return;
        }
        long n = BuildAuthorityLib._int(req["n"]);
        if ((n != (State.MetaOf(id).Level + 1)) || n > ChestRules.MaxLevel)
        {
            return;
        }
        if (ChestRules.NeedsWorkbench(n) && (!State.HasUse(piece.Base, PieceUse.Workbench)))
        {
            return;
        }
        var paid = new DartMap<string, long>();
        var pay = req["cofres"];
        if (D.IsMap(pay))
        {
            foreach (var e in D.AsMap<object, object>(pay).Entries)
            {
                long cid = DartInt.TryParse($"{D.S(e.Key)}") ?? (-1);
                var chest = State.Chests[cid];
                var items = e.Value;
                if ((chest is null) || (!(D.IsMap(items))))
                {
                    return;
                }
                if ((State.Pieces[cid] is { } t31_ ? ((long?)t31_.Base) : default(long?)) != piece.Base)
                {
                    return;
                }
                foreach (var i in D.AsMap<object, object>(items).Entries)
                {
                    long k = BuildAuthorityLib._int(i.Value);
                    if (chest.Count((string)i.Key) < k)
                    {
                        return;
                    }
                    paid[(string)i.Key] = (paid.Get(D.As<string>(i.Key)) ?? 0) + k;
                }
            }
        }
        var inv = req["inv"];
        if (D.IsMap(inv))
        {
            foreach (var e in D.AsMap<object, object>(inv).Entries)
            {
                paid[(string)e.Key] = (paid.Get(D.As<string>(e.Key)) ?? 0) + BuildAuthorityLib._int(e.Value);
            }
        }
        foreach (var e in ChestRules.CostTo(n).Entries)
        {
            if ((paid.Get(((string)(object)e.Key)) ?? 0) < D.L(e.Value))
            {
                return;
            }
        }
        emit(new DartMap<string, object>
        {
            { "k", "cofre_nivel" },
            { "c", id },
            { "n", n },
            { "j", who },
            { "inv", (D.IsMap(inv)) ? (DartMap<object, object>)(D.AsMap<object, object>(inv)) : (DartMap<object, object>)(new DartMap<string, long>().Cast<object, object>()) },
            { "cofres", (D.IsMap(pay)) ? (DartMap<object, object>)(D.AsMap<object, object>(pay)) : (DartMap<object, object>)(new DartMap<string, object>().Cast<object, object>()) },
        });
    }
}
public static partial class BuildAuthorityLib
{

    public static long _int(object v)
    {
        return D.WholeOrNull(v) ?? 0;
    }

    public static double _d(object v)
    {
        return ((D.NumOrNull(v)) is { } t33_ ? t33_ : default(double?)) ?? 0.0;
    }
}
