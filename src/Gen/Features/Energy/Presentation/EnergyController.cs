// Traducido de features/energy/presentation/energy_controller.dart.
#nullable disable
namespace Worldloom.Features.Energy.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>Una pieza de la red, con lo que ya se sabe de su lugar.</summary>
public partial class Spot
{
    public readonly PieceRecord Piece;
    public readonly BuildBase Base;
    public readonly EnergyRole Role;
    /// <summary>El pie y el carrete donde se ata, en el mundo.</summary>
    public readonly Vector3 Foot = new Vector3(default(Vector3.CtorZero));
    /// <summary>El pie y el carrete donde se ata, en el mundo.</summary>
    public readonly Vector3 Tie = new Vector3(default(Vector3.CtorZero));
    /// <summary>Lo del lugar, medido una vez.</summary>
    public double? Above;
    /// <summary>Lo del lugar, medido una vez.</summary>
    public double? Current;
    public bool Coast = false;
    public bool Buried = false;
    public double FlowSign = 1.0;
    public bool VeinKnown = false;
    public LivingVein Vein;
    /// <summary>Lo que da (fuentes), su giro y a qué velocidad va.</summary>
    public double Output = 0.0;
    /// <summary>Lo que da (fuentes), su giro y a qué velocidad va.</summary>
    public double Spin = 0.0;
    /// <summary>Lo que da (fuentes), su giro y a qué velocidad va.</summary>
    public double Rate = 0.0;
    /// <summary>Una estación apagada con algo para empezar, y cuándo se preguntó.</summary>
    public bool Wants = false;
    public double WantsAt = -1.0;
    /// <summary>El cristal de forzar (§5.1): cuánto se ve y cuánto late (0–1).</summary>
    public double Gem = 0.0;
    /// <summary>El cristal de forzar (§5.1): cuánto se ve y cuánto late (0–1).</summary>
    public double Glow = 0.0;
    /// <summary>La barrena: cuánto avanzó en su golpe (s) y cuándo suena.</summary>
    public double Stroke = 0.0;

    public Spot(PieceRecord piece, BuildBase @base, EnergyRole role)
    {
        this.Piece = piece;
        this.Base = @base;
        this.Role = role;
    }

    public long Id
    {
        get => Piece.Id;
    }

    public bool Moves
    {
        get => Base.Carrier is not null;
    }

    public bool Iron
    {
        get => Piece.Type == Pieces.PosteHierro;
    }

    public void Place()
    {
        Foot.SetFrom(Base.Frame.ToWorld(Piece.X, Piece.Z, Piece.H));
        var o1_ = Tie;
        o1_.SetFrom(Foot);
        o1_.AddScaled(Base.Up, EnergyMounts.Tie(Piece.Type) * Piece.Def.Scale);
        o1_.AddScaled(Base.Frame.Direction(Piece.Yaw), EnergyMounts.TieSide(Piece.Type) * Piece.Def.Scale);
    }
}

/// <summary>
/// La energía en el juego (`energia_y_maquinas.md`): mide el viento y el
/// agua, mueve las máquinas, ata el hilo con la mano y pone las vetas.
/// </summary>
public partial class EnergyController
{
    public static EnergyController Live;
    // ── Lo que se ve ───────────────────────────────────────────────────
    public const double ThreadRange = 140.0;
    /// <summary>Segundos de un golpe de barrena a toda fuerza.</summary>
    public const double StrokeTime = 1.5;
    // ── Lo que dice de cerca ───────────────────────────────────────────
    public const double ReadReach = 3.0;
    // ── Las vetas (§6) ─────────────────────────────────────────────────
    public const double VeinSee = 600.0;
    // ── Las vetas (§6) ─────────────────────────────────────────────────
    public const double VeinScan = 1300.0;
    // ── Las vetas (§6) ─────────────────────────────────────────────────
    public const double _fadeTime = 1.0;
    /// <summary>Lo que dicen las obras grandes de sus corazones (`obras_grandes.md`).</summary>
    public (System.Func<long, double> Gives, System.Func<long, string> Says, System.Func<long, bool> Wants)? Tower;
    /// <summary>Las cintas de los taladros (`cintas.md` §6); las pone su controlador.</summary>
    public (System.Func<long, string, bool> Free, System.Func<long, bool> Has, System.Action<long, string> Put)? Belts;
    public readonly WorldGame Game;
    public readonly CoopController Coop;
    public readonly CampController Camp;
    public readonly BuildingController Building;
    public readonly StationController Stations;
    public readonly VillageController Villages;
    public readonly System.Func<Vector3> HandAt;
    public readonly EnergyStore _store;
    public WorldOwner _owner;
    public EnergyState _state = new EnergyState();
    public EnergyAuthority _authority;
    public BuildState _buildSeen;
    public EnergyView _view;
    public long? _seed;
    public object _sessionSeen;
    public bool _gotWorld = false;
    public bool _dirty = false;
    public double _clock = 0.0;
    public double _saveAt = 0.0;
    public double _checkAt = 0.0;
    public double _scanAt = 0.0;
    /// <summary>Lo más caro de un cuadro desde que se puso en 0, y la suma (µs).</summary>
    public long WorstUs = 0;
    /// <summary>Lo más caro de un cuadro desde que se puso en 0, y la suma (µs).</summary>
    public long TotalUs = 0;
    /// <summary>Lo más caro de un cuadro desde que se puso en 0, y la suma (µs).</summary>
    public long Frames = 0;
    /// <summary>Lo más caro de un cuadro desde que se puso en 0, y la suma (µs).</summary>
    public long Slow = 0;
    /// <summary>Lo peor de cada parte (µs), para las pruebas.</summary>
    public readonly DartMap<string, long> WorstOf = new DartMap<string, long>();
    // ── Las piezas de la red ───────────────────────────────────────────
    public long _layout = -1;
    public readonly DartMap<long, Spot> _spots = new DartMap<long, Spot>();
    // Lo último que se midió para el martillo (se pregunta cada cuadro).
    public (long, long, long, string)? _siteKey;
    public string _siteWhy;
    public double _siteOut = 0.0;
    public RiverCurrent _river;
    /// <summary>A cuántos hilos está cada pieza de su fuente más cercana.</summary>
    public readonly DartMap<long, long> _steps = new DartMap<long, long>();
    public long _orderedRev = -1;
    public long _orderedLayout = -1;
    /// <summary>La pieza donde está atada la punta que llevas.</summary>
    public long? _from;
    /// <summary>
    /// La fuerza suavizada de cada red (por hilo) y lo que corrieron sus
    /// cuentas.
    /// </summary>
    public readonly DartMap<(long, long), double> _flow = new DartMap<(long, long), double>();
    public double _phase = 0.0;
    public readonly DartStopwatch _dw = new DartStopwatch();
    public readonly DartRandom _rng = new DartRandom(11L);
    public double _ghostSpin = 0.0;
    public VeinField _veins;
    public readonly DartMap<long, (LivingVein, Node, double)> _shownVeins = new DartMap<long, (LivingVein, Node, double)>();

    public EnergyController(WorldGame game, CoopController coop, CampController camp, BuildingController building, StationController stations, VillageController villages, System.Func<Vector3> handAt, EnergyStore store = null)
    {
        this.Game = game;
        this.Coop = coop;
        this.Camp = camp;
        this.Building = building;
        this.Stations = stations;
        this.Villages = villages;
        this.HandAt = handAt;
        this._store = store ?? new EnergyStore();
        Live = this;
        Building.AfterFrame.Add(_frame);
        Building.SiteGuard = SiteProblem;
        Building.SiteHint = SiteHint;
        Camp.LightHooks.Add(_lights);
        Building.OfferBlocked = (PieceRecord p) => (EnergyRules.RoleOf(p.Type) == EnergyRole.Station) && (_holding || (_forcing && _state.TiesOf(p.Id) > 0));
        Camp.OfferSources.Add(_offers);
        System.Func<DartList<(Vector3 At, double Far, string Name)>> tags = Game.VillageTags;
        Game.VillageTags = () => D.Build(new DartList<(Vector3 At, double Far, string Name)>(), l2_ =>
        {
            if ((tags is { } t3_ ? t3_() : default(DartList<(Vector3 At, double Far, string Name)>)) is { } s4_) l2_.AddAll(s4_);
            l2_.AddAll(_tags());
        });
        System.Action<long, DartMap<string, object>> previous = Coop.OnGame;
        Coop.OnGame = (long from, DartMap<string, object> d) =>
        {
            if (!_onGame(from, d))
            {
                if (previous is { } t5_) t5_(from, d);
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

    public bool HoldingThread
    {
        get => _holding;
    }

    public EnergyState State
    {
        get => _state;
    }

    public EnergyAuthority Authority
    {
        get => _authority;
    }

    public BuildState Build
    {
        get => Building.State;
    }

    public string Me
    {
        get => $"{((Coop.Session is { } t6_ ? ((long?)t6_.LocalId) : default(long?)) ?? 0)}";
    }

    public bool _decides
    {
        get => (Coop.Session is null) || Coop.Session.IsHost;
    }

    public void _lap(string part, DartStopwatch sw, long from)
    {
        long us = sw.ElapsedMicroseconds - from;
        if (us > (WorstOf.Get(part) ?? 0))
        {
            WorstOf[part] = us;
        }
    }

    // ── El cuadro ──────────────────────────────────────────────────────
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
            _authority = new EnergyAuthority(_state, Build, host: Me);
            _layout = -1L;
            _authority.Belts = Belts;
        }
        _clock += dt;
        _watchSession();
        long at = sw.ElapsedMicroseconds;
        _scanVeins(dt);
        _lap("vetas", sw, at);
        at = sw.ElapsedMicroseconds;
        _collect();
        if (_clock >= _checkAt)
        {
            _checkAt = _clock + EnergyRules.CheckEvery;
            _measure();
            if (_decides)
            {
                _run(_authority.Stoke());
            }
        }
        _state.Burn(dt);
        _lap("red", sw, at);
        at = sw.ElapsedMicroseconds;
        if (_decides)
        {
            var a = _authority;
            a.Belts = Belts;
            _run(D.Build(new DartList<DartMap<string, object>>(), l7_ =>
            {
                l7_.AddAll(a.Prune(_here));
                l7_.AddAll(a.Drill(dt, _oreOf));
            }));
        }
        _lap("taladros", sw, at);
        at = sw.ElapsedMicroseconds;
        _draw(dt);
        _lap("dibujo", sw, at);
        if (_state.Nets.Any((EnergyNet n) => n.Burn > 0L && n.Supply > n.Free))
        {
            _dirty = true;
        }
        if (_dirty && _clock - _saveAt > 20L)
        {
            _saveAt = _clock;
            long t0 = sw.ElapsedMicroseconds;
            _save(later: true);
            _lap("guardar", sw, t0);
        }
        long us = sw.ElapsedMicroseconds;
        WorstUs = System.Math.Max(WorstUs, us);
        TotalUs += us;
        Frames++;
        if (us > 1000)
        {
            Slow++;
        }
    }

    public bool _here(string who)
    {
        return (who == Me) || Coop.Friends.Any(((long, RemoteAvatar) f) => $"{f.Item1}" == who);
    }

    /// <summary>La lista de piezas de la red se rehace solo si cambió lo construido.</summary>
    public void _collect()
    {
        if (_layout != Build.LayoutRev)
        {
            _layout = Build.LayoutRev;
            var seen = new DartSet<long>();
            foreach (var b in Build.Bases.Values)
            {
                foreach (var p in Build.PiecesOf(b.Id))
                {
                    var role = EnergyRules.RoleOf(p.Type);
                    if (role is null)
                    {
                        continue;
                    }
                    seen.Add(p.Id);
                    var was = _spots[p.Id];
                    if ((was is not null) && D.Identical(was.Piece, p) && D.Identical(was.Base, b))
                    {
                        continue;
                    }
                    var o8_ = new Spot(p, b, role);
                    o8_.Place();
                    _spots[p.Id] = o8_;
                }
            }
            _spots.RemoveWhere((long id, Spot _1) => !seen.Contains(id));
            foreach (var s in _spots.Values)
            {
                if (s.Role == EnergyRole.Mill)
                {
                    s.Above = null;
                }
            }
        }
        foreach (var s in _spots.Values)
        {
            if (s.Moves)
            {
                s.Place();
            }
        }
    }

    public void _measure()
    {
        foreach (var s in _spots.Values)
        {
            if (EnergyRules.IsSource(s.Role))
            {
                s.Output = _outputOf(s);
            }
        }
        _state.Measure(Build, supplyOf: (long id, EnergyRole role) => (role == EnergyRole.Tower) ? (Tower is { } t9_ ? t9_.Gives(id) : default(double?)) ?? 0.0 : (_spots[id] is { } t10_ ? ((double?)t10_.Output) : default(double?)) ?? 0.0, working: _working);
        _order();
        foreach (var q in Stations.State.Queues.Values)
        {
            q.Power = _state.SpeedOf(q.Id);
        }
    }

    public bool _working(long id, EnergyRole role)
    {
        if (role == EnergyRole.Tower)
        {
            return (Tower is { } t11_ ? t11_.Wants(id) : default(bool?)) ?? false;
        }
        if (role == EnergyRole.Drill)
        {
            var ore = _oreOf(id);
            return (ore is not null) && _authority.CanDrop(id, ore);
        }
        var q = Stations.State.Queues[id];
        if (q is null)
        {
            return false;
        }
        if (q.Unit is not null)
        {
            return true;
        }
        var s = _spots[id];
        if ((s is null) || q.Orders.IsEmpty)
        {
            return false;
        }
        // Parada pero con todo para empezar: también pide, o una caldera
        // apagada no se encendería nunca.
        if (_clock >= s.WantsAt)
        {
            s.WantsAt = _clock + 1L;
            s.Wants = q.Orders.Any((StationOrder o) => StationState.PlanUnit(Build, q, o) is not null);
        }
        return s.Wants;
    }

    public string _oreOf(long id)
    {
        var s = _spots[id];
        return (s is null) ? (string)(null) : (string)((_veinOf(s) is { } t12_ ? t12_.Kind.Item : default(string)));
    }

    public LivingVein _veinOf(Spot s)
    {
        if ((!s.VeinKnown) && (_veins is not null))
        {
            var o13_ = s;
            o13_.VeinKnown = true;
            o13_.Vein = s.Moves ? (LivingVein)(null) : (LivingVein)(_veins.Touching(s.Foot, EnergyRules.DrillReach + 0.3));
        }
        return s.Vein;
    }

    public double _outputOf(Spot s)
    {
        if (s.Role == EnergyRole.Wheel)
        {
            if (s.Moves)
            {
                return 0.0;
            }
            s.Current ??= _currentNear(s);
            return EnergyRules.WheelOutput(s.Current.Value);
        }
        if (s.Role == EnergyRole.Boiler)
        {
            return EnergyRules.BoilerOutput;
        }
        long close = _millsNear(s.Foot, s.Id);
        if (s.Moves)
        {
            return EnergyRules.MovingMill(raft: RaftRules.IsRaft(s.Base.Carrier), neighbours: close);
        }
        if (s.Above is null)
        {
            var (above, coast, buried) = _reliefAt(s.Foot);
            var o14_ = s;
            o14_.Above = above;
            o14_.Coast = coast;
            o14_.Buried = buried;
        }
        return s.Buried ? 0.0 : EnergyRules.MillOutput(s.Above.Value, coast: s.Coast, neighbours: close);
    }

    public long _millsNear(Vector3 p, long not)
    {
        long n = 0;
        foreach (var o in _spots.Values)
        {
            if ((o.Role == EnergyRole.Mill) && (o.Id != not) && o.Foot.DistanceToSquared(p) < EnergyRules.MillGap * EnergyRules.MillGap)
            {
                n++;
            }
        }
        return n;
    }

    /// <summary>
    /// Cuánto sobresale [p] de su alrededor (u), si da a la costa y si está
    /// bajo tierra.
    /// </summary>
    public (double, bool, bool) _reliefAt(Vector3 p)
    {
        var d = p.Normalized();
        var w = Game.FlightWorld.Sampler;
        double sea = w.Config.Radius;
        var e1 = d.Cross((System.Math.Abs(d.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        e1.Normalize();
        var e2 = d.Cross(e1);
        double sum = 0.0;
        long wet = 0;
        for (long k = 0; k < 8; k++)
        {
            double a = (k * System.Math.PI) / 4L;
            var q = (p + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * 60.0)).Normalized();
            double h = w.SurfaceRadius(q.X, q.Y, q.Z);
            if (h <= sea + 0.05)
            {
                wet++;
            }
            sum += System.Math.Max(sea, h);
        }
        double top = System.Math.Max(sea, w.SurfaceRadius(d.X, d.Y, d.Z));
        return (p.Length - (sum / 8L), wet >= 3, top - p.Length > 1.5);
    }

    /// <summary>Mide el sitio [at] para [def] si cambió desde la última vez.</summary>
    public void _measureSite(PieceDef def, Vector3 at)
    {
        (long, long, long, string) key = (D.Round((at.X * 2L)), D.Round((at.Y * 2L)), D.Round((at.Z * 2L)), $"{def.Id}:{_layout}");
        if (D.Eq(key, _siteKey))
        {
            return;
        }
        _siteKey = key;
        _siteWhy = null;
        _siteOut = 0.0;
        switch (EnergyRules.RoleOf(def.Id))
        {
            case var c15_ when c15_ == EnergyRole.Boiler:
                _siteOut = EnergyRules.BoilerOutput;
                break;
            case var c16_ when c16_ == EnergyRole.Wheel:
                _siteOut = EnergyRules.WheelOutput(_flowAt(at).Length);
                if (_siteOut <= 0L)
                {
                    _siteWhy = "Aquí no corre el agua: va en un río";
                }
                break;
            case var c17_ when c17_ == EnergyRole.Mill:
                var carrier = (Build.BaseAt(at) is { } t18_ ? t18_.Carrier : default(string));
                long close = _millsNear(at, -1L);
                if (carrier is not null)
                {
                    _siteOut = EnergyRules.MovingMill(raft: RaftRules.IsRaft(carrier), neighbours: close);
                    return;
                }
                var (above, coast, buried) = _reliefAt(at);
                if (buried)
                {
                    _siteWhy = "Bajo tierra no hay viento: usa una caldera";
                    return;
                }
                _siteOut = EnergyRules.MillOutput(above, coast: coast, neighbours: close);
                break;
            default:
                break;
        }
    }

    /// <summary>Lo que daría o usaría [def] en [at], para el aviso del martillo.</summary>
    public string SiteHint(PieceDef def, Vector3 at)
    {
        var role = EnergyRules.RoleOf(def.Id);
        if (role is null)
        {
            return null;
        }
        if (role == EnergyRole.Post)
        {
            long far = D.Round(EnergyRules.SpanOf(def.Id, def.Id));
            return $"Hasta {EnergyRules.MaxTies(def.Id)} hilos de {far} u";
        }
        if (!EnergyRules.IsSource(role))
        {
            return $"Usa {_pulses(EnergyRules.DemandOf(role))}";
        }
        _measureSite(def, at);
        return (_siteWhy is not null) ? (string)(null) : (string)($"Aquí genera {_pulses(_siteOut)}");
    }

    /// <summary>La mejor corriente a 2,5 u de la rueda; 0 si no toca el agua.</summary>
    public double _currentNear(Spot s)
    {
        var v = _flowAt(s.Foot);
        var side = s.Base.Frame.Direction(s.Piece.Yaw);
        s.FlowSign = (v.Dot(side) >= 0L) ? -1.0 : 1.0;
        return v.Length;
    }

    public Vector3 _flowAt(Vector3 p)
    {
        var sampler = Game.FlightWorld.Sampler;
        double off = p.Length - sampler.Config.Radius;
        if (System.Math.Abs(off) > 1.2)
        {
            return new Vector3(default(Vector3.CtorZero));
        }
        var river = (_river ??= new RiverCurrent(sampler));
        var d = p.Normalized();
        var e1 = d.Cross((System.Math.Abs(d.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        e1.Normalize();
        var e2 = d.Cross(e1);
        var best = river.At(p);
        for (long k = 0; k < 8; k++)
        {
            double a = (k * System.Math.PI) / 4L;
            var v = river.At(p + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * 2.5));
            if (v.Length2 > best.Length2)
            {
                best = v;
            }
        }
        return best;
    }

    /// <summary>Por qué [def] no puede ir en [at], o null (lo pregunta el martillo).</summary>
    public string SiteProblem(PieceDef def, Vector3 at)
    {
        if (EnergyRules.IsSource(EnergyRules.RoleOf(def.Id)))
        {
            _measureSite(def, at);
            return _siteWhy;
        }
        if (def.Id != Pieces.Taladro)
        {
            return null;
        }
        var v = (_veins is { } t19_ ? t19_.Touching(at, EnergyRules.DrillReach) : default(LivingVein));
        if (v is null)
        {
            return "Aquí no hay veta viva";
        }
        long here = 0;
        long inBase = 0;
        long? @base = (Build.BaseAt(at) is { } t20_ ? ((long?)t20_.Id) : default(long?));
        foreach (var s in _spots.Values)
        {
            if (s.Role != EnergyRole.Drill)
            {
                continue;
            }
            if (s.Piece.Base == @base)
            {
                inBase++;
            }
            if ((_veinOf(s) is { } t21_ ? ((long?)t21_.Id) : default(long?)) == v.Id)
            {
                here++;
            }
        }
        if (here >= EnergyRules.DrillsPerVein)
        {
            return "A esta veta no le caben más";
        }
        if (inBase >= EnergyRules.DrillsPerBase)
        {
            return "Esta obra ya tiene muchos";
        }
        return null;
    }

    public void _order()
    {
        if ((_orderedRev == _state.Revision) && (_orderedLayout == _layout))
        {
            return;
        }
        _orderedRev = _state.Revision;
        _orderedLayout = _layout;
        _steps.Clear();
        var next = new DartMap<long, DartList<long>>();
        foreach (var l in _state.Links.Values)
        {
            (next[l.A] ??= new DartList<long>()).Add(l.B);
            (next[l.B] ??= new DartList<long>()).Add(l.A);
        }
        var queue = D.Build(new DartList<long>(), l22_ =>
        {
            foreach (long id in next.Keys)
            {
                if (EnergyRules.IsSource((_spots[id] is { } t23_ ? t23_.Role : default(EnergyRole))) || (((_spots[id] is { } t24_ ? t24_.Role : default(EnergyRole)) == EnergyRole.Tower) && ((Tower is { } t25_ ? t25_.Gives(id) : default(double?)) ?? 0.0) > 0L))
                {
                    l22_.Add(id);
                }
            }
        });
        foreach (long id in queue)
        {
            _steps[id] = 0L;
        }
        for (long i = 0; i < queue.Length; i++)
        {
            foreach (long o in next[queue[i]])
            {
                if (_steps.ContainsKey(o))
                {
                    continue;
                }
                _steps[o] = _steps.Get(queue[i]).Value + 1;
                queue.Add(o);
            }
        }
    }

    /// <summary>La punta que llevas (para las pruebas).</summary>
    public long? Carrying
    {
        get => _from;
    }

    public bool _holding
    {
        get => (Camp.HeldStack is { } t26_ ? t26_.Id : default(string)) == EnergyItems.Hilo;
    }

    public bool _forcing
    {
        get => (Camp.HeldStack is { } t27_ ? t27_.Id : default(string)) == EnergyRules.ForceItem;
    }

    public IEnumerable<InteractOffer> _offers()
    {
        if (!Camp.FreeOnFoot)
        {
            yield break;
        }
        if (!_holding)
        {
            foreach (var y_ in _forcing ? _forceOffers() : _fuelOffers()) yield return y_;
            yield break;
        }
        var pos = Game.LocalState.Rider.Position;
        foreach (var s in _spots.Values)
        {
            if (s.Foot.DistanceToSquared(pos) > 36L)
            {
                continue;
            }
            yield return new InteractOffer(key: ("hilo", s.Id), point: _nearestOn(s), radius: System.Math.Max(0.18, s.Piece.Def.Radius), reach: EnergyRules.TieReach, label: _tieLabel(s.Id), name: s.Piece.Def.Name, act: () => TieAt(s.Id));
        }
    }

    /// <summary>Con un cristal en la mano: forzar una máquina (§5.1).</summary>
    public IEnumerable<InteractOffer> _forceOffers()
    {
        var pos = Game.LocalState.Rider.Position;
        foreach (var s in _spots.Values)
        {
            if ((!EnergyRules.CanForce(s.Role)) || s.Foot.DistanceToSquared(pos) > 36L)
            {
                continue;
            }
            bool tied = _state.TiesOf(s.Id) > 0;
            bool on = _state.Forced.ContainsKey(s.Id);
            // Una estación sin hilo se abre como siempre.
            if ((!tied) && (!on) && (s.Role == EnergyRole.Station))
            {
                continue;
            }
            double use = EnergyRules.DemandOf(s.Role) * EnergyRules.ForcedDemand;
            yield return new InteractOffer(key: ("forzar", s.Id), point: _nearestOn(s), radius: System.Math.Max(0.18, s.Piece.Def.Radius), reach: EnergyRules.TieReach, label: on ? "E  Sacar el cristal" : tied ? $"E  {_forceLabel(s, use)}" : "Para forzarla, átale un hilo", name: s.Piece.Def.Name, act: () => Force(s.Id));
        }
    }

    /// <summary>Sin energía de sobra forzar frena a toda la red: se avisa antes.</summary>
    public string _forceLabel(Spot s, double use)
    {
        double gap = _state.MissingIfForced(s.Id, s.Role, working: _working(s.Id, s.Role));
        return (gap > 0L) ? $"Forzar: usa {_pulses(use)} y a tu red le faltarían {_n(gap)}" : $"Forzar: doble de rápido, usa {_pulses(use)}";
    }

    /// <summary>Ata [a] con [b] sin hilo ni mano (solo las tomas de prueba).</summary>
    public void DebugLink(long a, long b)
    {
        _request(new DartMap<string, object> { { "k", "ene_hilo" }, { "a", a }, { "b", b }, { "n", 99L } });
    }

    /// <summary>Engasta o saca el cristal de la máquina [id].</summary>
    public bool Force(long id)
    {
        bool on = _state.Forced.ContainsKey(id);
        if ((!on) && (_state.TiesOf(id) == 0))
        {
            return true;
        }
        _request(new DartMap<string, object>
        {
            { "k", "ene_forzar" },
            { "i", id },
            { "n", Camp.Inventory.Count(EnergyRules.ForceItem) },
        });
        GameSounds.Combat(SfxKind.Clang, gain: 0.45, pitch: on ? 0.8 : 1.6);
        if (!on)
        {
            GameSounds.Combat(SfxKind.SpellZap, gain: 0.35, pitch: 1.3);
        }
        return true;
    }

    /// <summary>Con algo que arde en la mano: echarlo a la caldera.</summary>
    public IEnumerable<InteractOffer> _fuelOffers()
    {
        var item = (Camp.HeldStack is { } t28_ ? t28_.Id : default(string));
        if ((item is null) || (!EnergyRules.Fuel.ContainsKey(item)))
        {
            yield break;
        }
        var pos = Game.LocalState.Rider.Position;
        foreach (var s in _spots.Values)
        {
            if ((s.Role != EnergyRole.Boiler) || s.Foot.DistanceToSquared(pos) > 36L)
            {
                continue;
            }
            long n = EnergyAuthority.Loadable(_state.Fires.Get(s.Id) ?? 0.0, item, Camp.Inventory.Count(item));
            var name = DartString.ToLowerCase(Items.Of(item).Name);
            yield return new InteractOffer(key: ("caldera", s.Id), point: _nearestOn(s), radius: System.Math.Max(0.18, s.Piece.Def.Radius), reach: EnergyRules.TieReach, label: (n > 0) ? $"E  Echar {n} de {name}" : $"Está llena de {name}", name: s.Piece.Def.Name, act: () => Feed(s.Id));
        }
    }

    /// <summary>Echa a la caldera [id] lo que llevas en la mano.</summary>
    public bool Feed(long id)
    {
        var item = (Camp.HeldStack is { } t29_ ? t29_.Id : default(string));
        if (item is null)
        {
            return false;
        }
        long have = Camp.Inventory.Count(item);
        if (EnergyAuthority.Loadable(_state.Fires.Get(id) ?? 0.0, item, have) <= 0)
        {
            return true;
        }
        _request(new DartMap<string, object> { { "k", "ene_echa" }, { "i", id }, { "o", item }, { "n", have } });
        GameSounds.Combat(SfxKind.Thump, gain: 0.5, pitch: 0.9);
        return true;
    }

    public Vector3 _nearestOn(Spot s)
    {
        var eye = Game.CameraPosition;
        var m = Game.CameraNode.GlobalTransform;
        var dir = Vector3.Create(m[8L], m[9L], m[10L]);
        dir.Normalize();
        var axis = s.Tie - s.Foot;
        double len = axis.Length;
        if (len < 1e-6)
        {
            return s.Tie;
        }
        axis.Scale(1L / len);
        // El punto del eje más cercano al rayo de la vista.
        var w = s.Foot - eye;
        double b = axis.Dot(dir);
        double d = axis.Dot(w);
        double e = dir.Dot(w);
        double den = 1L - b * b;
        double t = (den < 1e-6) ? len : D.Clamp((double)((b * e - d) / den), 0.0, len);
        return s.Foot + (axis * t);
    }

    public string _tieLabel(long id)
    {
        long? from = _from;
        if (from is null)
        {
            return $"E  Atar el hilo aquí  ·  {_tiesText(id)}";
        }
        if (from.Value == id)
        {
            return "E  Soltar la punta";
        }
        if (_state.Linked(from.Value, id))
        {
            return "E  Desatar";
        }
        var why = _state.TieProblem(Build, from.Value, id);
        if (why is not null)
        {
            return why;
        }
        long n = _costTo(from.Value, id);
        var left = _tiesText(id);
        return (Camp.Inventory.Count(EnergyItems.Hilo) < n) ? $"Te faltan hilos: pide {n}" : $"E  Atar ({n} {((n == 1) ? "hilo" : "hilos")})  ·  {left}";
    }

    public long _costTo(long a, long b)
    {
        return EnergyRules.CostOf(EnergyState.SpanOf(Build, a, b) ?? 0.0);
    }

    /// <summary>La E sobre la pieza [id] con el hilo en la mano.</summary>
    public bool TieAt(long id)
    {
        long? from = _from;
        if (from is null)
        {
            _from = id;
            GameSounds.Combat(SfxKind.BowString, gain: 0.45, pitch: 0.9);
            return true;
        }
        if (from.Value == id)
        {
            _from = null;
            return true;
        }
        bool cut = _state.Linked(from.Value, id);
        if (!cut)
        {
            var why = _state.TieProblem(Build, from.Value, id);
            if (why is not null)
            {
                Camp.Say(why);
                return true;
            }
            if (Camp.Inventory.Count(EnergyItems.Hilo) < _costTo(from.Value, id))
            {
                Camp.Say("Te faltan hilos");
                return true;
            }
        }
        _request(new DartMap<string, object>
        {
            { "k", "ene_hilo" },
            { "a", from.Value },
            { "b", id },
            { "n", Camp.Inventory.Count(EnergyItems.Hilo) },
        });
        GameSounds.Combat(SfxKind.BowString, gain: 0.7, pitch: cut ? 0.7 : 1.3);
        // Sigue de aquí: así se cuelga una línea entera de poste en poste. En
        // una máquina o al desatar, la punta queda libre.
        _from = ((!cut) && ((_spots[id] is { } t30_ ? t30_.Role : default(EnergyRole)) == EnergyRole.Post)) ? (long?)(id) : (long?)(null);
        return true;
    }

    // ── Pedidos y cambios (§9) ─────────────────────────────────────────
    public void _request(DartMap<string, object> req)
    {
        var r = D.Build(new DartMap<string, object>(), l31_ =>
        {
            l31_.AddAll(req);
            l31_["j"] = Me;
        });
        var s = Coop.Session;
        if ((s is null) || s.IsHost)
        {
            _run((_authority is { } t32_ ? t32_.Handle(r) : default(DartList<DartMap<string, object>>)) ?? new DartList<DartMap<string, object>>());
        }
        else
        {
            s.SendGame(new DartMap<string, object> { { "k", "enepedido" }, { "r", r } });
        }
    }

    public void _run(DartList<DartMap<string, object>> changes)
    {
        if (changes.IsEmpty)
        {
            return;
        }
        _apply(changes);
        var s = Coop.Session;
        if ((s is not null) && s.IsHost)
        {
            s.SendGame(new DartMap<string, object> { { "k", "enecambios" }, { "c", changes } });
        }
    }

    public void _apply(DartList<DartMap<string, object>> changes)
    {
        foreach (var c in changes)
        {
            (long Crystals, long Gained, long Spent) fx = _state.Apply(c, Build, me: Me);
            if (fx.Spent > 0)
            {
                Camp.Spend(new DartMap<string, long> { { EnergyItems.Hilo, fx.Spent } });
            }
            if (fx.Gained > 0)
            {
                Camp.Receive(new DartMap<string, long> { { EnergyItems.Hilo, fx.Gained } });
            }
            if (fx.Crystals < 0)
            {
                Camp.Spend(new DartMap<string, long> { { EnergyRules.ForceItem, 1L } });
            }
            if (fx.Crystals > 0)
            {
                Camp.Receive(new DartMap<string, long> { { EnergyRules.ForceItem, 1L } });
            }
            if (D.Eq(c["k"], "ene_quema"))
            {
                if (c["c"] is not null)
                {
                    Building.ChestsChanged();
                }
                else if (D.Eq(c["j"], Me))
                {
                    Camp.Spend(new DartMap<string, long> { { (string)c["o"], D.ToInt((D.Num(c["n"]))) } });
                }
            }
            if (D.Eq(c["k"], "ene_saca"))
            {
                Building.ChestsChanged();
            }
            else
            {
                _dirty = true;
                _checkAt = 0.0;
            }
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
            s.SendGame(new DartMap<string, object> { { "k", "enehola" } });
        }
    }

    public bool _onGame(long from, DartMap<string, object> d)
    {
        var k = d["k"];
        if ((!(k is string)) || (!DartString.StartsWith(((string)k), "ene")))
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
            case "enepedido":
                var r = ((D.AsMap<object, object>(d["r"])) is { } t33_ ? t33_.Cast<string, object>() : default(DartMap<string, object>));
                if (s.IsHost && (r is not null))
                {
                    _run((_authority is { } t34_ ? t34_.Handle(D.Build(new DartMap<string, object>(), l35_ =>
                    {
                        l35_.AddAll(r);
                        l35_["j"] = $"{from}";
                    })) : default(DartList<DartMap<string, object>>)) ?? new DartList<DartMap<string, object>>());
                }
                break;
            case "enecambios":
                if (s.IsHost)
                {
                    return true;
                }
                _apply(D.Build(new DartList<DartMap<string, object>>(), l36_ =>
                {
                    foreach (var c in (D.AsList<object>(d["c"])) ?? new DartList<object>())
                    {
                        if (D.IsMap(c))
                        {
                            l36_.Add(D.AsMap<object, object>(c).Cast<string, object>());
                        }
                    }
                }));
                break;
            case "enehola":
                if (s.IsHost)
                {
                    s.SendGame(new DartMap<string, object> { { "k", "enemundo" }, { "para", $"{from}" }, { "w", _state.ToJson() } });
                }
                break;
            case "enemundo":
                if (s.IsHost || (!D.Eq(d["para"], $"{s.LocalId}")) || _gotWorld)
                {
                    return true;
                }
                _gotWorld = true;
                var w = ((D.AsMap<object, object>(d["w"])) is { } t37_ ? t37_.Cast<string, object>() : default(DartMap<string, object>));
                _state = new EnergyState();
                if (w is not null)
                {
                    _state.LoadJson(w);
                }
                _authority = new EnergyAuthority(_state, Build, host: Me);
                _orderedRev = -1L;
                break;
        }
        return true;
    }

    public void _draw(double dt)
    {
        if (_spots.IsEmpty && (_view is null) && (Building.Ghost is null))
        {
            return;
        }
        var view = (_view ??= new EnergyView(Game.Scene));
        var cam = Game.CameraPosition;
        view.Begin();
        var o38_ = _dw;
        o38_.Reset();
        o38_.Start();
        _phase += dt * 3.2;
        if (_phase > 1e4)
        {
            _phase = 0.0;
        }
        foreach (var s in _spots.Values)
        {
            _drawSpot(view, s, cam, dt);
        }
        _drawGhost(view, dt);
        _lap("d.piezas", D.Also(_dw, o39_ => { o39_.Stop(); }), 0L);
        var o40_ = _dw;
        o40_.Reset();
        o40_.Start();
        foreach (var l in _state.Links.Values)
        {
            var a = _spots[l.A];
            var b = _spots[l.B];
            if ((a is null) || (b is null))
            {
                continue;
            }
            var n = _state.NetOf(l.A);
            // Corre algo solo si hay quien lo use.
            double use = ((n is null) || n.Supply <= 0L) ? 0.0 : (n.Missing > 0L) ? 0.35 * n.Force : D.Clamp((double)(n.Demand / n.Supply), 0.4, 1.0);
            double was = _flow.Get(l.Key) ?? 0.0;
            double flow = _flow[l.Key] = was + (use - was) * (1L - System.Math.Exp((-dt) * 3L));
            double far = System.Math.Min(a.Tie.DistanceToSquared(cam), b.Tie.DistanceToSquared(cam));
            if (far > ThreadRange * ThreadRange)
            {
                continue;
            }
            bool back = (_steps.Get(l.B) ?? 0) < (_steps.Get(l.A) ?? 0);
            Spot p = back ? b : a;
            Spot q = back ? a : b;
            double wind = (Game.Weather is { } t41_ ? t41_.WindGustAt(p.Tie, Game.WorldTime) : default(double?)) ?? 0.0;
            view.Thread(p.Tie, q.Tie, p.Base.Up, cam, flow, _phase, sway: (0.02 + 0.12 * wind) * System.Math.Sin(_clock * 1.7 + (D.Mod(l.A, 17))), tight: a.Iron || b.Iron);
        }
        _flow.RemoveWhere(((long, long) k, double _1) => !_state.Links.ContainsKey(k));
        _drawHeld(view, cam);
        _lap("d.hilos", _dw, 0L);
        _dw.Reset();
        view.End(dt, cam);
        _lap("d.fin", _dw, 0L);
    }

    /// <summary>La punta que llevas: del último nudo a tu mano.</summary>
    public void _drawHeld(EnergyView view, Vector3 cam)
    {
        long? id = _from;
        if (id is null)
        {
            return;
        }
        var s = _spots[id.Value];
        var hand = HandAt();
        if ((s is null) || (!_holding) || s.Tie.DistanceTo(hand) > EnergyRules.DropSpan)
        {
            _from = null;
            if ((s is not null) && _holding)
            {
                Camp.Say("El hilo no da más: se soltó");
            }
            return;
        }
        view.Thread(s.Tie, hand, s.Base.Up, cam, 0.0001, 0.0, tight: s.Iron);
    }

    /// <summary>El cristal que late sobre una máquina forzada.</summary>
    public void _drawGem(EnergyView view, Spot s, Vector3 cam, double dt)
    {
        bool on = _state.Forced.ContainsKey(s.Id);
        s.Gem = D.Clamp((double)(s.Gem + (on ? dt : -dt) * 3L), 0.0, 1.0);
        double far = s.Foot.DistanceTo(cam);
        if (s.Gem <= 0L || far > 90L)
        {
            return;
        }
        double works = _working(s.Id, s.Role) ? _state.ForceOf(s.Id) : 0.0;
        s.Glow += (works - s.Glow) * (1L - System.Math.Exp((-dt) * 3L));
        var up = s.Base.Up;
        var at = s.Tie + (up * 0.3);
        view.Gem(at, s.Base.Frame.Direction(s.Piece.Yaw), up, _clock, s.Glow, s.Gem * s.Gem * (3L - 2L * s.Gem) * D.Clamp((double)((90L - far) / 15L), 0.0, 1.0));
        if (far < 25L && _rng.NextDouble() < dt * 5L * s.Glow)
        {
            view.Particles.Chips(at - (up * 0.12), up, up, color: Vector3.Create(0.6, 0.95, 1.0), count: 2L, speed: 0.6, size: 0.7);
        }
    }

    public void _drawSpot(EnergyView view, Spot s, Vector3 cam, double dt)
    {
        if (EnergyRules.CanForce(s.Role))
        {
            _drawGem(view, s, cam, dt);
        }
        if ((s.Role == EnergyRole.Post) || (s.Role == EnergyRole.Station) || (s.Role == EnergyRole.Tower))
        {
            return;
        }
        if (s.Role == EnergyRole.Boiler)
        {
            _drawBoiler(view, s, cam, dt);
            return;
        }
        double far = s.Foot.DistanceTo(cam);
        if (far > PieceRecords.FadeOutEnd)
        {
            return;
        }
        // Se achica en el mismo tramo en que la pieza se desvanece.
        double show = D.Clamp((double)((PieceRecords.FadeOutEnd - far) / (PieceRecords.FadeOutEnd - PieceRecords.FadeOutStart)), 0.0, 1.0);
        double k = s.Piece.Def.Scale * show * show * (3L - 2L * show);
        var up = s.Base.Up;
        Vector3 above(double model)
        {
            return s.Foot + (up * (model * s.Piece.Def.Scale));
        }
        switch (s.Role)
        {
            case var c42_ when c42_ == EnergyRole.Mill:
                // De cara al viento, que sopla siempre del mismo lado.
                var f = _windward(up, s.Base.Frame.North);
                var r = up.Cross(f);
                double gust = (Game.Weather is { } t43_ ? t43_.WindGustAt(s.Foot, Game.WorldTime) : default(double?)) ?? 0.0;
                double want = 0.35 + 2.4 * (s.Output / EnergyRules.MillMax) + 0.5 * gust;
                s.Rate += (want - s.Rate) * (1L - System.Math.Exp((-dt) * 0.8));
                s.Spin = D.Mod((s.Spin + s.Rate * dt), (2L * System.Math.PI));
                var hub = above(EnergyMounts.MillAxle);
                view.Part(EnergyPart.Cap, hub, r, up, f, 0.0, k);
                view.Part(EnergyPart.Sails, hub + (f * (EnergyMounts.MillNose * s.Piece.Def.Scale)), r, up, f, s.Spin, k);
                break;
            case var c44_ when c44_ == EnergyRole.Wheel:
                var x = s.Base.Frame.Direction(s.Piece.Yaw);
                var z = x.Cross(up);
                z.Normalize();
                double want2 = ((1.5 * (s.Current ?? 0L)) / 0.9) * s.FlowSign;
                s.Rate += (want2 - s.Rate) * (1L - System.Math.Exp((-dt) * 1.2));
                s.Spin = D.Mod((s.Spin + s.Rate * dt), (2L * System.Math.PI));
                view.Part(EnergyPart.Wheel, above(EnergyMounts.WheelAxle), x, up, z, s.Spin, k);
                if (far < 40L && (s.Current ?? 0.0) > 0.1)
                {
                    _splash(view, s, x, up, dt);
                }
                break;
            case var c45_ when c45_ == EnergyRole.Drill:
                _drawDrill(view, s, above(EnergyMounts.DrillHead), up, k, far, dt);
                break;
            default:
                break;
        }
    }

    /// <summary>Qué tan viva está la llama de la caldera (0–1): brasa si nadie pide.</summary>
    public double _flameOf(long id)
    {
        if ((_state.Fires.Get(id) ?? 0.0) <= 0L)
        {
            return 0.0;
        }
        var n = _state.NetOf(id);
        return (n is null) ? 0.3 : 0.3 + 0.7 * n.Burn;
    }

    public Vector3 _fireAt(Spot s, double y, double z, double x = 0.0)
    {
        var ax = s.Base.Frame.Direction(s.Piece.Yaw);
        var up = s.Base.Up;
        double k = s.Piece.Def.Scale;
        return s.Foot + (ax * (x * k)) + (up * (y * k)) + (ax.Cross(up) * (z * k));
    }

    public void _drawBoiler(EnergyView view, Spot s, Vector3 cam, double dt)
    {
        double far = s.Foot.DistanceTo(cam);
        s.Rate += (_flameOf(s.Id) - s.Rate) * (1L - System.Math.Exp((-dt) * 3L));
        if (far > 90L || s.Rate < 0.02)
        {
            return;
        }
        var up = s.Base.Up;
        double k = s.Piece.Def.Scale;
        view.Fire(_fireAt(s, EnergyMounts.FireY - 0.04, 0.08), s.Base.Frame.Direction(s.Piece.Yaw), up, _clock, s.Rate, k);
        if (far < 60L && _rng.NextDouble() < dt * (0.6 + 2.6 * s.Rate))
        {
            view.Particles.Smoke(_fireAt(s, EnergyMounts.SmokeY, -0.24, EnergyMounts.SmokeX), up);
        }
    }

    public void _lights(LocalLightPicker lights)
    {
        var cam = Game.CameraPosition;
        foreach (var s in _spots.Values)
        {
            if ((s.Role != EnergyRole.Boiler) || s.Rate < 0.05)
            {
                continue;
            }
            if (s.Foot.DistanceToSquared(cam) > 3600L)
            {
                continue;
            }
            var o46_ = lights.Ask(("caldera", s.Id));
            o46_.Position.SetFrom(_fireAt(s, EnergyMounts.FireY, 0.5));
            o46_.Range = 5.0;
            o46_.Color.SetValues(1.0, 0.55, 0.22);
            o46_.Intensity = 5L * s.Rate * (0.93 + 0.07 * System.Math.Sin(_clock * 9L));
        }
    }

    /// <summary>Las aspas y la rueda del fantasma, girando a lo que darían ahí.</summary>
    public void _drawGhost(EnergyView view, double dt)
    {
        (Vector3 At, PieceDef Def, BaseFrame Frame, double Yaw)? g = Building.Ghost;
        if (g is null)
        {
            return;
        }
        var role = EnergyRules.RoleOf(g.Value.Def.Id);
        if ((role != EnergyRole.Mill) && (role != EnergyRole.Wheel))
        {
            return;
        }
        _measureSite(g.Value.Def, g.Value.At);
        var up = g.Value.Frame.Up;
        double k = g.Value.Def.Scale;
        double rate = (_siteOut <= 0L) ? 0.0 : (role == EnergyRole.Mill) ? 0.35 + ((2.4 * _siteOut) / EnergyRules.MillMax) : (1.5 * _siteOut) / EnergyRules.WheelMax;
        _ghostSpin = D.Mod((_ghostSpin + rate * dt), (2L * System.Math.PI));
        if (role == EnergyRole.Mill)
        {
            var f = _windward(up, g.Value.Frame.North);
            var r = up.Cross(f);
            var hub = g.Value.At + (up * (EnergyMounts.MillAxle * k));
            view.Part(EnergyPart.Cap, hub, r, up, f, 0.0, k);
            view.Part(EnergyPart.Sails, hub + (f * (EnergyMounts.MillNose * k)), r, up, f, _ghostSpin, k);
        }
        else
        {
            var x = g.Value.Frame.Direction(g.Value.Yaw);
            view.Part(EnergyPart.Wheel, g.Value.At + (up * (EnergyMounts.WheelAxle * k)), x, up, D.Also(x.Cross(up), o47_ => { o47_.Normalize(); }), _ghostSpin, k);
        }
    }

    public static Vector3 _windward(Vector3 up, Vector3 north)
    {
        var f = -(WindField.Direction - (up * WindField.Direction.Dot(up)));
        if (f.Length2 < 1e-6)
        {
            return north.Clone();
        }
        f.Normalize();
        return f;
    }

    public void _splash(EnergyView view, Spot s, Vector3 x, Vector3 up, double dt)
    {
        if (_rng.NextDouble() > dt * 5L * s.Current.Value)
        {
            return;
        }
        view.Particles.Chips(s.Foot + (x * (0.75 * s.FlowSign)) + (up * 0.1), x * s.FlowSign, up, color: Vector3.Create(0.8, 0.9, 0.95), count: 3L, speed: 0.5, size: 1.1);
    }

    public void _drawDrill(EnergyView view, Spot s, Vector3 head, Vector3 up, double k, double far, double dt)
    {
        var v = _veinOf(s);
        bool works = _state.ForceOf(s.Id) > 0L && (v is not null) && _working(s.Id, s.Role);
        double want = works ? _state.SpeedOf(s.Id) : 0.0;
        s.Rate += (want - s.Rate) * (1L - System.Math.Exp((-dt) * 2.5));
        s.Spin = D.Mod((s.Spin + 14L * s.Rate * dt), (2L * System.Math.PI));
        // Hacia la roca; sin veta, hacia su frente.
        Vector3 aim = (v is null) ? s.Base.Frame.Direction(s.Piece.Yaw + (System.Math.PI / 2L)) : (v.Position + (v.Position.Normalized() * (v.Size * 0.16))) - head;
        double reach = (v is null) ? 0.7 : System.Math.Max(0.5, aim.Length - v.Radius * 0.72);
        var f = aim.Normalized();
        var r = up.Cross(f);
        r.Normalize();
        var u = f.Cross(r);
        view.Part(EnergyPart.Head, head, r, u, f, 0.0, k);
        // Entra girando y sale: avanza 0,14 u y vuelve, más lento al morder.
        double was = s.Stroke;
        s.Stroke = D.Mod((s.Stroke + ((dt * s.Rate) / StrokeTime)), 1L);
        double bite = 0.5 - 0.5 * System.Math.Cos(2L * System.Math.PI * s.Stroke);
        var tip = head + (f * (System.Math.Min(reach, 1.4) - 0.16 + 0.16 * bite));
        view.Part(EnergyPart.Bit, tip, r, u, f, s.Spin, k);
        if (s.Rate < 0.05 || far > 30L)
        {
            return;
        }
        if (_rng.NextDouble() < dt * 16L * s.Rate * bite)
        {
            var c = _dustOf(v.Kind);
            view.Particles.Chips(tip, -f, up, color: c, count: 2L, speed: 0.7);
        }
        if (was < 0.5 && s.Stroke >= 0.5)
        {
            view.Particles.Dust(tip, up);
            if (far < 14L)
            {
                long t0 = _dw.ElapsedMicroseconds;
                GameSounds.Play(new SfxEvent(SfxKind.HitHard, gain: 0.22 * (1L - (far / 14L)), pitch: _state.Forced.ContainsKey(s.Id) ? 0.8 : 0.62));
                _lap("d.sonido", _dw, t0);
            }
        }
    }

    public static Vector3 _dustOf(VeinKind k)
    {
        return ((Vector3)(k switch
        {
            var c48_ when c48_ == VeinKind.Cobre => Vector3.Create(0.85, 0.45, 0.22),
            var c49_ when c49_ == VeinKind.Hierro => Vector3.Create(0.6, 0.45, 0.4),
            var c50_ when c50_ == VeinKind.Carbon => Vector3.Create(0.12, 0.12, 0.14),
            var c51_ when c51_ == VeinKind.Piedra => Vector3.Create(0.66, 0.63, 0.56),
        }));
    }

    public DartList<(Vector3 At, double Far, string Name)> _tags()
    {
        if (_spots.IsEmpty || ((bool)(object)Building.Active.Value))
        {
            return new DartList<(Vector3 At, double Far, string Name)>();
        }
        var pos = Game.LocalState.Rider.Position;
        var m = Game.CameraNode.GlobalTransform;
        var look = Vector3.Create(m[8L], m[9L], m[10L]);
        look.Normalize();
        var eye = Game.CameraPosition;
        Spot best = default;
        double bd = DartDouble.Infinity;
        foreach (var s in _spots.Values)
        {
            if ((s.Role == EnergyRole.Station) && (_state.TiesOf(s.Id) == 0))
            {
                continue;
            }
            double d = s.Foot.DistanceTo(pos) - s.Piece.Def.Radius;
            if (d > ReadReach)
            {
                continue;
            }
            // La que miras gana a la más cercana.
            var to = ((s.Foot + s.Tie) * 0.5) - eye;
            double off = (to.Length < 0.3) ? 0.0 : 1L - to.Normalized().Dot(look);
            double score = d + 12L * off;
            if (score < bd)
            {
                bd = score;
                best = s;
            }
        }
        if (best is null)
        {
            return new DartList<(Vector3 At, double Far, string Name)>();
        }
        return DartList<(Vector3 At, double Far, string Name)>.Of(new (Vector3 At, double Far, string Name)[]
        {
            (At: best.Foot + (best.Base.Up * (System.Math.Min(best.Piece.Def.Height, 1.5) + 0.12)), Far: 0.0, Name: StatusOf(best.Id)),
        });
    }

    public static string _n(double v)
    {
        return (v == D.RoundToDouble(v)) ? $"{D.Round(v)}" : DartString.ReplaceAll(D.ToStringAsFixed(v, 1L), ".", ",");
    }

    public static string _pulses(double v)
    {
        return $"{_n(v)} {((v == 1) ? "pulso" : "pulsos")}";
    }

    public string _tiesText(long id)
    {
        return $"{_state.TiesOf(id)} de {EnergyRules.MaxTies(_spots[id].Piece.Type)} hilos";
    }

    /// <summary>«genera 10 · usa 8 · sobran 2».</summary>
    public static string NetText(EnergyNet n)
    {
        double gap = n.Missing;
        string end = (gap > 0L) ? ((gap == 1) ? "falta 1" : $"faltan {_n(gap)}") : (gap == 0) ? "justo" : ((gap == (-1)) ? "sobra 1" : $"sobran {_n(-gap)}");
        return $"genera {_n(n.Supply)} · usa {_n(n.Demand)} · {end}";
    }

    /// <summary>Una línea con lo que hace la pieza [id] o lo que le falta.</summary>
    public string StatusOf(long id)
    {
        var s = _spots[id];
        if (s is null)
        {
            return "";
        }
        return $"{s.Piece.Def.Name} · {_whatOf(s)}";
    }

    public string _whatOf(Spot s)
    {
        long id = s.Id;
        var net = _state.NetOf(id);
        bool hard = _state.Forced.ContainsKey(id);
        var use = $"{_pulses(_state.DemandOf(id, s.Role))}{(hard ? " con el cristal" : "")}";
        // Lo mismo para toda máquina: primero el hilo, después los pulsos.
        string @short()
        {
            return (net is null) ? $"sin hilo (usa {use})" : (net.Supply <= 0L) ? "sin energía: su red no genera nada" : (net.Missing > 0L) ? (string)($"va lento: faltan {_pulses(net.Missing)}") : (string)(null);
        }
        switch (s.Role)
        {
            case var c52_ when c52_ == EnergyRole.Boiler:
                double left = _state.Fires.Get(id) ?? 0.0;
                if (left <= 0L)
                {
                    return "sin fuego: échale leña o carbón";
                }
                double burn = (net is { } t53_ ? ((double?)t53_.Burn) : default(double?)) ?? 0.0;
                var @out = $"genera {_pulses(EnergyRules.BoilerOutput)}";
                if (burn <= 0L)
                {
                    return $"{@out} · en espera, no gasta";
                }
                double secs = left / burn;
                return (secs >= 90L) ? $"{@out} · fuego para {D.Round((secs / 60L))} min" : $"{@out} · fuego para {D.Round(secs)} s";
            case var c54_ when c54_ == EnergyRole.Tower:
                return (Tower is { } t55_ ? t55_.Says(id) : default(string)) ?? "";
            case var c56_ when c56_ == EnergyRole.Mill:
                return s.Buried ? "aquí no hay viento" : $"genera {_pulses(s.Output)}";
            case var c57_ when c57_ == EnergyRole.Wheel:
                return (s.Output <= 0L) ? "aquí no corre el agua" : $"genera {_pulses(s.Output)}";
            case var c58_ when c58_ == EnergyRole.Post:
                return (net is null) ? _tiesText(id) : $"{_tiesText(id)} · {NetText(net)}";
            case var c59_ when c59_ == EnergyRole.Station:
                var q = Stations.State.Queues[id];
                if (net is not null)
                {
                    if ((q is null) || ((q.Unit is null) && q.Orders.IsEmpty))
                    {
                        return $"espera un pedido (usa {use})";
                    }
                    if ((q.Unit is null) && (!_working(id, s.Role)))
                    {
                        return "espera material o lugar";
                    }
                }
                return @short() ?? $"usa {use}";
            case var c60_ when c60_ == EnergyRole.Drill:
                var v = _veinOf(s);
                if (v is null)
                {
                    return "sin veta";
                }
                if ((net is not null) && (!((_authority is { } t61_ ? t61_.CanDrop(id, v.Kind.Item) : default(bool?)) ?? true)))
                {
                    if ((_authority is { } t63_ && t63_.Belts is { } t62_ ? t62_.Has(id) : default(bool?)) ?? false)
                    {
                        return "su cinta está llena";
                    }
                    return Build.Chests.Keys.Any((long c) => ((StationState.PositionOf(Build, c) is { } t64_ ? t64_.DistanceTo(s.Foot) : default(double?)) ?? 1e9) <= PostRules.Reach) ? "cofre lleno" : "falta un cofre al lado o una cinta";
                }
                double rate = (60L / EnergyRules.DrillSeconds) * _state.SpeedOf(id);
                var slow = @short();
                var out2 = $"{_n(rate)} de {v.Kind.Label} por minuto";
                return (slow is null) ? $"usa {use} · {out2}" : (rate > 0L) ? $"{slow} · {out2}" : slow;
            default: throw new DartStateError("switch");
        }
    }

    public VeinField Veins
    {
        get => _veins;
    }

    public void _loadVeins()
    {
        var w = Game.FlightWorld.Sampler;
        var towns = Villages.World;
        double r = w.Config.Radius;
        if (towns is null)
        {
            return;
        }
        var shrines = HomeShrineLib.ShrineFieldOf(w);
        var start = PracticeSite.StartOf(w);
        var dir = start.Normalized();
        double gap(Vector3 a, Vector3 b)
        {
            return a.DistanceTo(b) * r;
        }
        _veins = new VeinField(seed: w.Config.Seed, seaRadius: r, ground: TempleSiteLib.DungeonGround(w), start: start, avoid: (Vector3 d) => gap(d, dir) < 120L || towns.Villages.Any((Village v) => gap(d, v.Direction) < v.ClearRadius + 25L) || shrines.Near(d * r, 45.0).IsNotEmpty);
    }

    /// <summary>De a una celda por vuelta, como los templos.</summary>
    public void _scanVeins(double dt)
    {
        if (_veins is null)
        {
            _loadVeins();
            if (_veins is null)
            {
                return;
            }
        }
        var @field = _veins;
        var me = Game.LocalState.Active.Position;
        if (_clock >= _scanAt)
        {
            _scanAt = _clock + 0.5;
            bool fresh = false;
            foreach (var it65_ in @field.CellsNear(me, VeinScan))
            {
                long x = it65_.Item1;
                long y = it65_.Item2;
                long z = it65_.Item3;
                if (!@field.Known(x, y, z))
                {
                    var v2 = @field.At(x, y, z);
                    _scanAt = _clock + 0.05;
                    if (v2 is null)
                    {
                        break;
                    }
                    fresh = true;
                    break;
                }
                var v = @field.At(x, y, z);
                if ((v is not null) && (!_shownVeins.ContainsKey(v.Id)))
                {
                    fresh = true;
                }
            }
            if (fresh)
            {
                _putVeins(@field, me);
            }
            foreach (long id in _shownVeins.Keys.ToList())
            {
                var (v, node, _) = _shownVeins.Get(id).Value;
                if (v.Position.DistanceTo(me) < VeinScan + 300L)
                {
                    continue;
                }
                if (node is not null)
                {
                    Game.Scene.Remove(node);
                }
                Game.FlightWorld.Obstacles.Remove(("veta", id));
                _shownVeins.RemoveOrNull(id);
            }
        }
        foreach (long id in _shownVeins.Keys.ToList())
        {
            var (v, node, was) = _shownVeins.Get(id).Value;
            bool near = v.Position.DistanceTo(me) < VeinSee;
            if (was == (near ? 1.0 : 0.0))
            {
                continue;
            }
            double k = D.Clamp((double)(was + ((near ? dt : -dt) / _fadeTime)), 0.0, 1.0);
            var n = node ?? EnergyView.Vein(v);
            if (node is null)
            {
                Game.Scene.Add(n);
            }
            n.Visible = k > 0L;
            n.Scale = Vector3.All(System.Math.Max(0.001, v.Size * k * k * (3L - 2L * k)));
            _shownVeins[id] = (v, n, k);
        }
    }

    public void _putVeins(VeinField @field, Vector3 me)
    {
        foreach (var it66_ in @field.CellsNear(me, VeinScan))
        {
            long x = it66_.Item1;
            long y = it66_.Item2;
            long z = it66_.Item3;
            if (!@field.Known(x, y, z))
            {
                continue;
            }
            var v = @field.At(x, y, z);
            if ((v is null) || _shownVeins.ContainsKey(v.Id))
            {
                continue;
            }
            _shownVeins[v.Id] = (v, (Node)(null), 0.0);
            var up = v.Position.Normalized();
            DartList<double> @out = new DartList<double>();
            new Obstacle(v.Position + (up * (v.Size * 0.36)), up, v.Size * 0.52, squash: 1.15).WriteTo(@out);
            Game.FlightWorld.Obstacles.Put(("veta", v.Id), DartTyped.Float32ListFromList(@out));
        }
        SceneryClearings.Put("vetas", D.Build(new DartList<SceneryKeepout>(), l67_ =>
        {
            foreach (var it68_ in _shownVeins.Values)
            {
                var v = it68_.Item1;
                l67_.Add(new SceneryKeepout(v.Position, v.Position, v.Radius + 1.5));
            }
        }));
    }

    // ── Guardado ───────────────────────────────────────────────────────
    public void _load(long seed)
    {
        if ((_seed is not null) && _dirty)
        {
            _save();
        }
        foreach (long id in _shownVeins.Keys)
        {
            if (_shownVeins.Get(id).Value.Item2 is var s69_ && s69_ is { } t70_ && t70_ is var n)
            {
                Game.Scene.Remove(n);
            }
            Game.FlightWorld.Obstacles.Remove(("veta", id));
        }
        _shownVeins.Clear();
        _spots.Clear();
        _layout = -1L;
        _veins = null;
        _river = null;
        _from = null;
        _seed = seed;
        _owner.Loaded(seed);
        _state = new EnergyState();
        var d = _store.Load(seed);
        if ((d is not null) && _owner.Mine && (Coop.Session is null))
        {
            _state.LoadJson(d);
        }
        _authority = new EnergyAuthority(_state, Build, host: Me);
        _buildSeen = Build;
        _orderedRev = -1L;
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
        if (_dirty)
        {
            _save();
        }
        _owner.Dispose();
        Building.AfterFrame.Remove(_frame);
        var o71_ = Building;
        o71_.SiteGuard = null;
        o71_.SiteHint = null;
        o71_.OfferBlocked = null;
        Camp.OfferSources.Remove(_offers);
        Camp.LightHooks.Remove(_lights);
        SceneryClearings.Put("vetas", new DartList<SceneryKeepout>());
        foreach (var it72_ in _shownVeins.Values)
        {
            var n = it72_.Item2;
            if (n is not null)
            {
                Game.Scene.Remove(n);
            }
        }
        if (_view is { } t73_) t73_.Dispose();
        if (D.Identical(Live, this))
        {
            Live = null;
        }
    }
}
