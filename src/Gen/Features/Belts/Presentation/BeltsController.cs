// Traducido de features/belts/presentation/belts_controller.dart.
#nullable disable
namespace Worldloom.Features.Belts.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// Las cintas en el juego (`cintas.md`): tenderlas con la mano, moverlas y
/// dibujarlas con su carga.
/// </summary>
public partial class BeltsController
{
    public static BeltsController Live;
    public const double _hopTime = 0.28;
    public readonly WorldGame Game;
    public readonly CoopController Coop;
    public readonly CampController Camp;
    public readonly BuildingController Building;
    public readonly EnergyController Energy;
    public readonly System.Func<Vector3> HandAt;
    /// <summary>¿Hay tierra o roca en ese punto?</summary>
    public readonly System.Func<Vector3, bool> RockAt;
    public readonly EnergyStore _store;
    public WorldOwner _owner;
    public System.Func<PieceRecord, bool> _blockedBefore;
    public BeltState _state = new BeltState();
    public BeltAuthority _authority;
    public BuildState _buildSeen;
    public BeltsView _view;
    public long? _seed;
    public object _sessionSeen;
    public bool _gotWorld = false;
    public bool _dirty = false;
    public double _clock = 0.0;
    public double _saveAt = 0.0;
    /// <summary>Lo más caro de un cuadro desde que se puso en 0 y la suma (µs).</summary>
    public long WorstUs = 0;
    /// <summary>Lo más caro de un cuadro desde que se puso en 0 y la suma (µs).</summary>
    public long TotalUs = 0;
    /// <summary>Lo más caro de un cuadro desde que se puso en 0 y la suma (µs).</summary>
    public long Frames = 0;
    /// <summary>En qué se fue el cuadro más caro: cuenta, lugares, dibujo, guardar.</summary>
    public DartList<long> WorstOf = new DartList<long>();
    public long Slow = 0;
    // ── Dónde está cada tramo ──────────────────────────────────────────
    public (long, long)? _seen;
    public readonly DartMap<(long, long), BeltRun> _runs = new DartMap<(long, long), BeltRun>();
    // ── La mano (§3) ───────────────────────────────────────────────────
    public long? _from;
    /// <summary>Lo que salta de la banda al cofre: (tramo, cosa, cuándo).</summary>
    public readonly DartList<((long, long), string, double)> _hops = new DartList<((long, long), string, double)>();
    public double _tickAt = 0.0;
    /// <summary>Qué tan rápido va la banda de cada tramo (0–1) y cuánto corrió.</summary>
    public readonly DartMap<(long, long), (double, double)> _flow = new DartMap<(long, long), (double, double)>();
    public bool _changed = true;
    public readonly Vector3 _drawnFrom = new Vector3(default(Vector3.CtorZero));
    // ── Lo que dice de cerca ───────────────────────────────────────────
    public readonly DartMap<(long, long), DartList<double>> _rate = new DartMap<(long, long), DartList<double>>();

    public BeltsController(WorldGame game, CoopController coop, CampController camp, BuildingController building, EnergyController energy, System.Func<Vector3> handAt, System.Func<Vector3, bool> rockAt, EnergyStore store = null)
    {
        this.Game = game;
        this.Coop = coop;
        this.Camp = camp;
        this.Building = building;
        this.Energy = energy;
        this.HandAt = handAt;
        this.RockAt = rockAt;
        this._store = store ?? new EnergyStore(name: "cintas.json");
        Live = this;
        Building.AfterFrame.Add(_frame);
        Camp.OfferSources.Add(_offers);
        _blockedBefore = Building.OfferBlocked;
        Building.OfferBlocked = (PieceRecord p) => (_holding && (BeltRules.EndOf(p.Type) == BeltEnd.Chest)) || (_holding && (EnergyRules.RoleOf(p.Type) is not null)) || ((_blockedBefore is { } t1_ ? t1_(p) : default(bool?)) ?? false);
        Energy.Belts = (Free: (System.Func<long, string, bool>)((long id, string item) => (_authority is { } t3_ ? t3_.Outlet(id, item) : default(Belt)) is not null), Has: (System.Func<long, bool>)((long id) => (_authority is { } t2_ ? t2_.HasOutlet(id) : default(bool?)) ?? false), Put: (System.Action<long, string>)((long id, string item) =>
        {
            var b = (_authority is { } t4_ ? t4_.Outlet(id, item) : default(Belt));
            if (b is not null)
            {
                _run(DartList<DartMap<string, object>>.Of(new DartMap<string, object>[] { _authority.LoadFrom(b, item) }));
            }
        }));
        System.Func<DartList<(Vector3 At, double Far, string Name)>> tags = Game.VillageTags;
        Game.VillageTags = () => D.Build(new DartList<(Vector3 At, double Far, string Name)>(), l5_ =>
        {
            if ((tags is { } t6_ ? t6_() : default(DartList<(Vector3 At, double Far, string Name)>)) is { } s7_) l5_.AddAll(s7_);
            l5_.AddAll(_tags());
        });
        System.Action<long, DartMap<string, object>> previous = Coop.OnGame;
        Coop.OnGame = (long from, DartMap<string, object> d) =>
        {
            if (!_onGame(from, d))
            {
                if (previous is { } t8_) t8_(from, d);
            }
        };
        _owner = new WorldOwner(Coop.Gate, () =>
        {
            if (_dirty)
            {
                _save();
            }
        });
    }

    public BeltState State
    {
        get => _state;
    }

    public BeltAuthority Authority
    {
        get => _authority;
    }

    public BeltsView View
    {
        get => _view;
    }

    public BuildState Build
    {
        get => Building.State;
    }

    public string Me
    {
        get => $"{((Coop.Session is { } t9_ ? ((long?)t9_.LocalId) : default(long?)) ?? 0)}";
    }

    public bool _decides
    {
        get => (Coop.Session is null) || Coop.Session.IsHost;
    }

    public bool _holding
    {
        get => (Camp.HeldStack is { } t10_ ? t10_.Id : default(string)) == BeltItems.Cinta;
    }

    public void _frame(double dt)
    {
        dt = Game.Held(dt);
        long? seed = Game.PlanetSeed;
        if (seed is null)
        {
            return;
        }
        if (seed.Value != _seed)
        {
            _load(seed.Value);
        }
        var sw = new DartStopwatch();
        sw.Start();
        if (!D.Identical(Build, _buildSeen))
        {
            _buildSeen = Build;
            _authority = new BeltAuthority(_state, Build, host: Me);
            _seen = null;
        }
        _clock += dt;
        _watchSession();
        if (_decides)
        {
            _run(_authority.Prune(_here));
            DartList<DartMap<string, object>> changes = new DartList<DartMap<string, object>>();
            _state.Advance(dt, () =>
            {
                _authority.Step((DartMap<string, object> c2) =>
                {
                    changes.Add(c2);
                    _applyOne(c2);
                });
            });
            _send(changes);
        }
        else
        {
            _state.Advance(dt);
        }
        if (_state.Belts.IsNotEmpty && _clock - _saveAt > 20L)
        {
            _dirty = true;
        }
        long a = sw.ElapsedMicroseconds;
        _place();
        long b = sw.ElapsedMicroseconds;
        _draw(dt);
        long c = sw.ElapsedMicroseconds;
        if (_dirty && _clock - _saveAt > 20L)
        {
            _saveAt = _clock;
            _save(later: true);
        }
        long us = sw.ElapsedMicroseconds;
        if (us > WorstUs)
        {
            WorstUs = us;
            WorstOf = DartList<long>.Of(new long[] { a, b - a, c - b, us - c });
        }
        if (us > 2000)
        {
            Slow++;
        }
        TotalUs += us;
        Frames++;
    }

    public bool _here(string who)
    {
        return (who == Me) || Coop.Friends.Any(((long, RemoteAvatar) f) => $"{f.Item1}" == who);
    }

    /// <summary>
    /// Se rearman solo si cambió lo construido o las cintas; lo que viaja,
    /// cada cuadro.
    /// </summary>
    public void _place()
    {
        (long, long) now = (Build.LayoutRev, _state.Revision);
        bool fresh = !D.Eq(now, _seen);
        if ((!fresh) && (!_state.Belts.Values.Any(_moves)))
        {
            return;
        }
        _seen = now;
        _changed = true;
        if (fresh)
        {
            foreach ((long, long) k in _runs.Keys.ToList())
            {
                if (_state.Belts.ContainsKey(k))
                {
                    continue;
                }
                _runs.Remove(k);
                _flow.RemoveOrNull(k);
                Game.FlightWorld.Obstacles.Remove(("cinta", k));
            }
        }
        foreach (var b in _state.Belts.Values)
        {
            bool moves = _moves(b);
            if ((!fresh) && (!moves))
            {
                continue;
            }
            (Vector3, Vector3)? ends = BeltState.EndsOf(Build, b.From, b.To);
            if (ends is null)
            {
                continue;
            }
            var (p, q) = ends.Value;
            var was = _runs[b.Key];
            if ((was is not null) && was.P.DistanceToSquared(p) < 1e-8 && was.Q.DistanceToSquared(q) < 1e-8)
            {
                continue;
            }
            var up = Build.Bases[Build.Pieces[b.From].Base].Frame.Up;
            var run = _runs[b.Key] = D.Also(new BeltRun(p, q, up), o11_ => { o11_.Legs = ((was is not null) && moves) ? was.Legs : _legsOf(p, q, up); });
            if (moves)
            {
                continue;
            }
            // Un caño acostado a lo largo: hay que saltarla o rodearla.
            DartList<double> @out = new DartList<double>();
            // Otro debajo: si no, se pasaba caminando entre las patas.
            foreach (double low in DartList<double>.Unmodifiable(new double[] { 0.0, 0.22 }))
            {
                new Obstacle(((p + q) * 0.5) - (up * low), run.F, 0.13, halfLength: run.Length / 2L).WriteTo(@out);
            }
            Game.FlightWorld.Obstacles.Put(("cinta", b.Key), DartTyped.Float32ListFromList(@out));
        }
    }

    public bool _moves(Belt b)
    {
        return (Build.Bases.GetN((Build.Pieces[b.From] is { } t13_ ? ((long?)t13_.Base) : default(long?))) is { } t12_ ? t12_.Carrier : default(string)) is not null;
    }

    public DartList<(double, double)> _legsOf(Vector3 p, Vector3 q, Vector3 up)
    {
        double len = p.DistanceTo(q);
        long n = System.Math.Max(1L, D.Round((len / 2.6)));
        DartList<(double, double)> @out = new DartList<(double, double)>();
        for (long i = 0; i < n; i++)
        {
            double s = (len * (i + 0.5)) / n;
            var at = p + ((q - p) * (s / len));
            for (double drop = 0.1; drop < 4L; drop += 0.1)
            {
                if (!RockAt(at - (up * drop)))
                {
                    continue;
                }
                @out.Add((s, drop + 0.12));
                break;
            }
        }
        return @out;
    }

    /// <summary>El suelo que taparía un tramo entre [a] y [b].</summary>
    public bool _buried(long a, long b)
    {
        (Vector3, Vector3)? ends = BeltState.EndsOf(Build, a, b);
        if (ends is null)
        {
            return false;
        }
        var (p, q) = ends.Value;
        long n = D.Ceil((p.DistanceTo(q) / 0.35));
        for (long i = 1; i < n; i++)
        {
            if (RockAt(p + ((q - p) * ((double)i / n))))
            {
                return true;
            }
        }
        return false;
    }

    public long? Carrying
    {
        get => _from;
    }

    public IEnumerable<InteractOffer> _offers()
    {
        if ((!Camp.FreeOnFoot) || ((bool)(object)Building.Active.Value))
        {
            yield break;
        }
        var pos = Game.LocalState.Rider.Position;
        if (_holding)
        {
            var @base = Build.BaseAt(pos, extra: 6.0);
            if (@base is not null)
            {
                foreach (var p in Build.PiecesOf(@base.Id))
                {
                    if ((BeltRules.EndOf(p.Type) is null) && (EnergyRules.RoleOf(p.Type) is null))
                    {
                        continue;
                    }
                    var at = StationState.PositionOf(Build, p.Id);
                    if ((at is null) || at.DistanceToSquared(pos) > 25L)
                    {
                        continue;
                    }
                    var up = @base.Frame.Up;
                    yield return new InteractOffer(key: ("punta", p.Id), point: at + (up * System.Math.Min(0.3, p.Def.Height * 0.6)), radius: System.Math.Max(0.18, p.Def.Radius), reach: BeltRules.TieReach, label: _tieLabel(p.Id), name: p.Def.Name, act: () => TieAt(p.Id));
                }
            }
        }
        var held = (Camp.HeldStack is { } t14_ ? t14_.Id : default(string));
        if ((held is null) || (_from is not null))
        {
            yield break;
        }
        var kind = Items.Of(held).Kind;
        if ((!_holding) && ((kind == ItemKind.Tool) || (kind == ItemKind.Light)))
        {
            yield break;
        }
        foreach (var b in _state.Belts.Values)
        {
            var run = _runs[b.Key];
            if (run is null)
            {
                continue;
            }
            var at = _aimedOn(run);
            if (at.DistanceToSquared(pos) > 9L)
            {
                continue;
            }
            bool only = b.Only == held;
            yield return new InteractOffer(key: ("cinta", b.From, b.To), point: at, radius: 0.1, reach: BeltRules.TieReach, label: _holding ? "E  Recoger la cinta" : only ? "E  Que lleve de todo" : $"E  Que lleve solo {DartString.ToLowerCase(Items.Of(held).Name)}", name: "Cinta", act: () =>
            {
                if (_holding)
                {
                    Pick(b);
                }
                else
                {
                    Choose(b, held);
                }
                return true;
            });
        }
    }

    /// <summary>El punto de la banda más cercano a la vista, lejos de las puntas.</summary>
    public Vector3 _aimedOn(BeltRun run)
    {
        var eye = Game.CameraPosition;
        var m = Game.CameraNode.GlobalTransform;
        var dir = Vector3.Create(m[8L], m[9L], m[10L]);
        dir.Normalize();
        var w = run.P - eye;
        double b = run.F.Dot(dir);
        double d = run.F.Dot(w);
        double e = dir.Dot(w);
        double den = 1L - b * b;
        double pad = System.Math.Min(0.4, run.Length / 3L);
        double s = (den < 1e-6) ? run.Length / 2L : (b * e - d) / den;
        return run.At(D.Clamp((double)s, pad, run.Length - pad));
    }

    public string _problem(long a, long b)
    {
        return _state.TieProblem(Build, a, b) ?? (_buried(a, b) ? (string)("El suelo la tapa: pon un rodillo") : (string)(null));
    }

    public long _costTo(long a, long b)
    {
        (Vector3, Vector3)? ends = BeltState.EndsOf(Build, a, b);
        return (ends is null) ? 0L : BeltRules.CostOf(ends.Value.Item1.DistanceTo(ends.Value.Item2));
    }

    public string _tieLabel(long id)
    {
        long? from = _from;
        var type = Build.Pieces[id].Type;
        var end = BeltRules.EndOf(type);
        if (end is null)
        {
            return BeltState.WhyNot(type);
        }
        if (from is null)
        {
            return (_state.TiesOf(id) >= BeltRules.MaxTies(end)) ? "No le caben más cintas" : "E  Empezar la cinta aquí";
        }
        if (from.Value == id)
        {
            return "E  Soltar la punta";
        }
        if (_state.Belts.ContainsKey((from.Value, id)))
        {
            return "Ya hay una cinta";
        }
        var why = _problem(from.Value, id);
        if (why is not null)
        {
            return why;
        }
        long n = _costTo(from.Value, id);
        return (Camp.Inventory.Count(BeltItems.Cinta) < n) ? $"Te faltan cintas: pide {n}" : $"E  Tender hasta aquí ({n} {((n == 1) ? "cinta" : "cintas")})";
    }

    /// <summary>La E sobre la pieza [id] con la cinta en la mano.</summary>
    public bool TieAt(long id)
    {
        var piece = Build.Pieces[id];
        BeltEnd end = (piece is null) ? (BeltEnd)(null) : (BeltEnd)(BeltRules.EndOf(piece.Type));
        if (end is null)
        {
            return true;
        }
        long? from = _from;
        if (from is null)
        {
            if (_state.TiesOf(id) >= BeltRules.MaxTies(end))
            {
                return true;
            }
            _from = id;
            GameSounds.Combat(SfxKind.Cloth, gain: 0.5);
            return true;
        }
        if (from.Value == id)
        {
            _from = null;
            return true;
        }
        if (_state.Belts.ContainsKey((from.Value, id)))
        {
            return true;
        }
        var why = _problem(from.Value, id);
        if (why is not null)
        {
            Camp.Say(why);
            return true;
        }
        long have = Camp.Inventory.Count(BeltItems.Cinta);
        if (have < _costTo(from.Value, id))
        {
            Camp.Say("Te faltan cintas");
            return true;
        }
        _request(new DartMap<string, object> { { "k", "cin_tender" }, { "a", from.Value }, { "b", id }, { "n", have } });
        GameSounds.Combat(SfxKind.Cloth, gain: 0.8, pitch: 1.2);
        GameSounds.Combat(SfxKind.Thump, gain: 0.3, pitch: 1.3);
        // Del rodillo se sigue: así se tiende una línea entera.
        _from = (end == BeltEnd.Roller) ? (long?)(id) : (long?)(null);
        return true;
    }

    public void Pick(Belt b)
    {
        _request(new DartMap<string, object> { { "k", "cin_recoger" }, { "a", b.From }, { "b", b.To } });
        GameSounds.Combat(SfxKind.Cloth, gain: 0.7, pitch: 0.8);
    }

    public void Choose(Belt b, string item)
    {
        _request(new DartMap<string, object> { { "k", "cin_elegir" }, { "a", b.From }, { "b", b.To }, { "o", item } });
        GameSounds.Combat(SfxKind.Pickup, gain: 0.6);
    }

    // ── Pedidos y cambios (§8) ─────────────────────────────────────────
    public void _request(DartMap<string, object> req)
    {
        var r = D.Build(new DartMap<string, object>(), l15_ =>
        {
            l15_.AddAll(req);
            l15_["j"] = Me;
        });
        var s = Coop.Session;
        if ((s is null) || s.IsHost)
        {
            _run((_authority is { } t16_ ? t16_.Handle(r) : default(DartList<DartMap<string, object>>)) ?? new DartList<DartMap<string, object>>());
        }
        else
        {
            s.SendGame(new DartMap<string, object> { { "k", "cinpedido" }, { "r", r } });
        }
    }

    public void _run(DartList<DartMap<string, object>> changes)
    {
        changes.ForEach(_applyOne);
        _send(changes);
    }

    public void _send(DartList<DartMap<string, object>> changes)
    {
        var s = Coop.Session;
        if (changes.IsEmpty || (s is null) || (!s.IsHost))
        {
            return;
        }
        s.SendGame(new DartMap<string, object> { { "k", "cincambios" }, { "c", changes } });
    }

    public void _applyOne(DartMap<string, object> c)
    {
        var a = c["a"];
        var z = c["b"];
        (long, long)? key = ((D.IsNum(a)) && (D.IsNum(z))) ? ((long, long)?)((D.ToInt(D.Num(a)), D.ToInt(D.Num(z)))) : ((long, long)?)(null);
        if ((D.Eq(c["k"], "cin_llega")) && (key is not null))
        {
            var item = (_state.Belts[key.Value] is { } t17_ ? ((string)(object)t17_.Items.FirstOrNull) : default(string));
            if (item is not null)
            {
                _landed(key.Value, item);
            }
        }
        if ((key is not null) && ((D.Eq(c["k"], "cin_llega")) || (D.Eq(c["k"], "cin_pasa"))))
        {
            var r = (_rate[key.Value] ??= new DartList<double>());
            r.Add(_clock);
            if (r.Length > 16)
            {
                r.RemoveAt(0L);
            }
        }
        (DartMap<string, long> Gained, long Spent) fx = _state.Apply(c, Build, me: Me);
        if (fx.Spent > 0)
        {
            Camp.Spend(new DartMap<string, long> { { BeltItems.Cinta, fx.Spent } });
        }
        if (fx.Gained.IsNotEmpty)
        {
            Camp.Receive(fx.Gained);
        }
        switch (c["k"])
        {
            case "cin_llega":
                Building.ChestsChanged();
                break;
            case "cin_sube":
                if (c["c"] is not null)
                {
                    Building.ChestsChanged();
                }
                break;
            case "cin_pasa":
                break;
            default:
                _dirty = true;
                break;
        }
    }

    public void _landed((long, long) key, string item)
    {
        var run = _runs[key];
        if (run is null)
        {
            return;
        }
        double far = run.Q.DistanceTo(Game.CameraPosition);
        if (far < BeltsView.CargoRange)
        {
            _hops.Add((key, item, _clock));
        }
        if (far < 9L && _clock > _tickAt)
        {
            _tickAt = _clock + 0.35;
            GameSounds.Combat(SfxKind.Thump, gain: 0.16 * (1L - (far / 9L)), pitch: 1.7);
        }
    }

    public void _watchSession()
    {
        var s = Coop.Session;
        if (D.Identical(s, _sessionSeen))
        {
            return;
        }
        _sessionSeen = s;
        _from = null;
        _gotWorld = false;
        if ((s is not null) && (!s.IsHost))
        {
            s.SendGame(new DartMap<string, object> { { "k", "cinhola" } });
        }
    }

    public bool _onGame(long from, DartMap<string, object> d)
    {
        var k = d["k"];
        if ((!(k is string)) || (!DartString.StartsWith(((string)k), "cin")))
        {
            return false;
        }
        var s = Coop.Session;
        if (s is null)
        {
            return true;
        }
        switch (((string)k))
        {
            case "cinpedido":
                var r = ((D.AsMap<object, object>(d["r"])) is { } t18_ ? t18_.Cast<string, object>() : default(DartMap<string, object>));
                if (s.IsHost && (r is not null))
                {
                    _run((_authority is { } t19_ ? t19_.Handle(D.Build(new DartMap<string, object>(), l20_ =>
                    {
                        l20_.AddAll(r);
                        l20_["j"] = $"{from}";
                    })) : default(DartList<DartMap<string, object>>)) ?? new DartList<DartMap<string, object>>());
                }
                break;
            case "cincambios":
                if (s.IsHost)
                {
                    return true;
                }
                foreach (var c in (D.AsList<object>(d["c"])) ?? new DartList<object>())
                {
                    if (D.IsMap(c))
                    {
                        _applyOne(D.AsMap<object, object>(c).Cast<string, object>());
                    }
                }
                break;
            case "cinhola":
                if (s.IsHost)
                {
                    s.SendGame(new DartMap<string, object> { { "k", "cinmundo" }, { "para", $"{from}" }, { "w", _state.ToJson() } });
                }
                break;
            case "cinmundo":
                if (s.IsHost || (!D.Eq(d["para"], $"{s.LocalId}")) || _gotWorld)
                {
                    return true;
                }
                _gotWorld = true;
                _reset();
                _state.LoadJson(((D.AsMap<object, object>(d["w"])) is { } t21_ ? t21_.Cast<string, object>() : default(DartMap<string, object>)) ?? new DartMap<string, object>());
                break;
        }
        return true;
    }

    public static bool _behind(BeltRun run, Vector3 cam, Vector3 look)
    {
        double c = cam.Dot(look) - 1.5;
        return run.P.Dot(look) < c && run.Q.Dot(look) < c;
    }

    public void _draw(double dt)
    {
        if (_state.Belts.IsEmpty && (_from is null) && (_view is null))
        {
            return;
        }
        var view = (_view ??= new BeltsView(Game.Scene));
        var cam = Game.CameraPosition;
        var m = Game.CameraNode.GlobalTransform;
        var look = Vector3.Create(m[8L], m[9L], m[10L]);
        look.Normalize();
        // Lo quieto se rearma si cambió algo o si caminaste (el fundido).
        bool fresh = _changed || _drawnFrom.DistanceToSquared(cam) > 1L || _state.Belts.Values.Any(_moves);
        if (fresh)
        {
            _changed = false;
            _drawnFrom.SetFrom(cam);
        }
        view.Begin(fresh: fresh);
        foreach (var b in _state.Belts.Values)
        {
            var run = _runs[b.Key];
            if (run is null)
            {
                continue;
            }
            var (was, ran) = _flow.Get(b.Key) ?? (0.0, 0.0);
            double want = b.Moving ? 1.0 : 0.0;
            double v = was + (want - was) * (1L - System.Math.Exp((-dt) * 8L));
            double phase = D.Mod((ran + v * BeltRules.Speed * dt), BeltsView.SlatGap);
            _flow[b.Key] = (v, phase);
            if (fresh)
            {
                view.Frame(run, cam);
            }
            // Lo que queda entero detrás de la vista no se arma.
            if (_behind(run, cam, look))
            {
                continue;
            }
            view.Slats(run, cam, phase);
            if (b.Items.IsEmpty || run.P.DistanceTo(cam) > BeltsView.CargoRange + 14L)
            {
                continue;
            }
            var at = b.Places(_state.Rest * BeltRules.Speed);
            // El largo guardado y el dibujado son el mismo salvo redondeo.
            double k = run.Length / b.Length;
            for (long i = 0; i < at.Length; i++)
            {
                view.Ride(run, b.Items[i], at[i] * k, cam);
            }
        }
        for (long i = _hops.Length - 1; i >= 0; i--)
        {
            var (key, item, from) = _hops[i];
            var run = _runs[key];
            double t = (_clock - from) / _hopTime;
            if ((run is null) || t >= 1L)
            {
                _hops.RemoveAt(i);
                continue;
            }
            // Un salto corto hacia el centro del cofre, donde se pierde.
            view.Thing(item, run.Q + (run.F * (0.22 * t)) + (run.Up * (0.5 * t * (1.1 - t) + 0.012)), run.Up, run.F, 1L - t * t, cam);
        }
        _drawHeld(view, cam);
        view.End();
    }

    /// <summary>La punta que llevas: la banda te sigue hasta la mano.</summary>
    public void _drawHeld(BeltsView view, Vector3 cam)
    {
        long? id = _from;
        if (id is null)
        {
            return;
        }
        var hand = HandAt();
        var foot = StationState.PositionOf(Build, id.Value);
        if ((foot is null) || (!_holding) || foot.DistanceTo(hand) > BeltRules.DropSpan)
        {
            _from = null;
            if ((foot is not null) && _holding)
            {
                Camp.Say("La cinta no da más: se soltó");
            }
            return;
        }
        var p = BeltState.Anchor(Build, id.Value, hand);
        if (p.DistanceTo(hand) < 0.1)
        {
            return;
        }
        view.Frame(new BeltRun(p, hand, Build.Bases[Build.Pieces[id.Value].Base].Frame.Up), cam, held: true);
    }

    /// <summary>Cuántas deja por minuto el tramo [key], por las últimas que dejó.</summary>
    public long _perMinute((long, long) key)
    {
        var r = _rate[key];
        if ((r is null) || r.Length < 3 || D.R(r.Last) < _clock - 30L)
        {
            return 0;
        }
        return D.Round((((r.Length - 1) * 60) / System.Math.Max(0.5, D.R(r.Last) - D.R(r.First))));
    }

    public string StatusOf(Belt b)
    {
        string what = (b.Only is null) ? "" : $" · solo {DartString.ToLowerCase(Items.Of(b.Only).Name)}";
        if (b.Ready && (!b.Moving))
        {
            bool chest = Build.Chests.ContainsKey(b.To);
            return $"Cinta{what} · parada: {(chest ? "el cofre está lleno" : "nadie más adelante lo recibe")}";
        }
        if (b.Items.IsEmpty)
        {
            return $"Cinta{what} · vacía: no hay qué llevar";
        }
        long n = _perMinute(b.Key);
        return (n == 0) ? $"Cinta{what} · en marcha" : $"Cinta{what} · deja {n} por minuto";
    }

    public string _rollerText(long id)
    {
        long i = _state.Into(id).Length;
        long o = _state.OutOf(id).Length;
        if ((i + o) == 0)
        {
            return "Rodillo · tiende una cinta hasta él";
        }
        if (o == 0)
        {
            return "Rodillo · le falta una salida";
        }
        if (i == 0)
        {
            return "Rodillo · le falta una entrada";
        }
        return (i > 1 && o > 1) ? $"Rodillo · junta {i} y reparte en {o}" : (i > 1) ? $"Rodillo · junta {i}" : (o > 1) ? $"Rodillo · reparte en {o}" : "Rodillo · sigue de largo";
    }

    public DartList<(Vector3 At, double Far, string Name)> _tags()
    {
        if (((bool)(object)Building.Active.Value))
        {
            return new DartList<(Vector3 At, double Far, string Name)>();
        }
        var pos = Game.LocalState.Rider.Position;
        var eye = Game.CameraPosition;
        var m = Game.CameraNode.GlobalTransform;
        var look = Vector3.Create(m[8L], m[9L], m[10L]);
        look.Normalize();
        double best = 0.94;
        (Vector3 At, double Far, string Name)? tag = default;
        void consider(Vector3 at, System.Func<string> text)
        {
            if (at.DistanceToSquared(pos) > 6.25)
            {
                return;
            }
            var to = at - eye;
            double k = (to.Length < 0.1) ? 1.0 : to.Normalized().Dot(look);
            if (k <= best)
            {
                return;
            }
            best = k;
            tag = (At: at + (at.Normalized() * 0.3), Far: 0.0, Name: text());
        }
        foreach (var b in _state.Belts.Values)
        {
            var run = _runs[b.Key];
            if (run is not null)
            {
                consider(_aimedOn(run), () => StatusOf(b));
            }
        }
        var @base = Build.BaseAt(pos, extra: 3.0);
        if (@base is not null)
        {
            foreach (var p in Build.PiecesOf(@base.Id))
            {
                if (BeltRules.EndOf(p.Type) != BeltEnd.Roller)
                {
                    continue;
                }
                var at = StationState.PositionOf(Build, p.Id);
                if (at is not null)
                {
                    consider(at + (@base.Frame.Up * 0.25), () => _rollerText(p.Id));
                }
            }
        }
        return D.Build(new DartList<(Vector3 At, double Far, string Name)>(), l22_ =>
        {
            if (tag is { } t23_) l22_.Add(t23_);
        });
    }

    /// <summary>Suelta lo del mundo anterior.</summary>
    public void _reset()
    {
        foreach ((long, long) k in _runs.Keys)
        {
            Game.FlightWorld.Obstacles.Remove(("cinta", k));
        }
        _runs.Clear();
        _flow.Clear();
        _rate.Clear();
        _hops.Clear();
        _from = null;
        _seen = null;
        _changed = true;
        _state = new BeltState();
        _authority = new BeltAuthority(_state, Build, host: Me);
    }

    public void _load(long seed)
    {
        if ((_seed is not null) && _dirty)
        {
            _save();
        }
        _reset();
        _seed = seed;
        _owner.Loaded(seed);
        var d = _store.Load(seed);
        if ((d is not null) && _owner.Mine && (Coop.Session is null))
        {
            _state.LoadJson(d);
        }
        _buildSeen = Build;
        _dirty = false;
    }

    public void _save(bool later = false)
    {
        _dirty = false;
        long? seed = _seed;
        if ((seed is null) || (!_decides) || (!_owner.Mine))
        {
            return;
        }
        if (later)
        {
            D.Unawaited(_store.SaveLater(seed.Value, _state.ToJson()));
        }
        else
        {
            _store.Save(seed.Value, _state.ToJson());
        }
    }

    public void Dispose()
    {
        if (_state.Belts.IsNotEmpty || _dirty)
        {
            _save();
        }
        _owner.Dispose();
        Building.AfterFrame.Remove(_frame);
        Building.OfferBlocked = _blockedBefore;
        Camp.OfferSources.Remove(_offers);
        Energy.Belts = null;
        foreach ((long, long) k in _runs.Keys)
        {
            Game.FlightWorld.Obstacles.Remove(("cinta", k));
        }
        if (_view is { } t24_) t24_.Dispose();
        if (D.Identical(Live, this))
        {
            Live = null;
        }
    }
}
