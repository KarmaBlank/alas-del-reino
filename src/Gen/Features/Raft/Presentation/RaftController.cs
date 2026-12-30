// Traducido de features/raft/presentation/raft_controller.dart.
#nullable disable
namespace Worldloom.Features.Raft.Presentation;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


public partial class Raft
{
    public readonly BuildBase Base;
    public RaftLayout Layout;
    public long Rev = -1;
    public readonly RaftBody Body;
    public DartSet<(long, long)> Logs = new DartSet<(long, long)>();
    public DartList<PieceRecord> Masts = new DartList<PieceRecord>();
    public PieceRecord Oar;
    public bool Hoisted = false;
    public double Open = 0.0;
    public double Fill = 0.0;
    public double Swing = 0.0;
    public double Stroke = 0.0;
    public double WakeAt = 0.0;
    /// <summary>El marco dibujado antes de este cuadro.</summary>
    public BaseFrame Before;
    /// <summary>Lo último que mandó quien la mueve y quién fue.</summary>
    public DartMap<string, object> Net;
    public long? Pilot;
    public double PilotAt = -99.0;

    public Raft(BuildBase @base, RaftLayout layout, RaftBody body)
    {
        this.Base = @base;
        this.Layout = layout;
        this.Body = body;
    }
}

/// <summary>
/// Las balsas del mundo (`balsa_y_viento.md`): las mueve, lleva a quien va
/// encima, y atiende la espadilla y las velas.
/// </summary>
public partial class RaftController
{
    public static RaftController Live;
    /// <summary>Más lejos que esto quedan quietas (§8, u).</summary>
    public const double Reach = 400.0;
    public const double BlowTime = 1.2;
    public const double BlowReach = 14.0;
    public const double BlowCos = 0.8;
    public const double _deckTop = 0.0525;
    public const double ClimbTime = 0.35;
    public static readonly (string, string) _climbKey = ("balsa", "subir");
    /// <summary>De pie detrás de la espadilla, del lado de la proa.</summary>
    public const double _standAhead = 0.27;
    /// <summary>De pie detrás de la espadilla, del lado de la proa.</summary>
    public const double _standSide = 0.21;
    public readonly WorldGame Game;
    public readonly BuildingController Building;
    public readonly CoopController Coop;
    public readonly RaftView _view;
    public readonly DartMap<long, Raft> _rafts = new DartMap<long, Raft>();
    public double _clock = 0.0;
    public double _sentAt = 0.0;
    public long? _seed;
    public Raft _mine;
    public double _row = 0.0;
    public double _turn = 0.0;
    public bool _hoistWas = false;
    public double _faceLeft = 0.0;
    /// <summary>El soplo de ahora: de dónde, hacia dónde y hasta cuándo (§5).</summary>
    public Vector3 _blowFrom;
    /// <summary>El soplo de ahora: de dónde, hacia dónde y hasta cuándo (§5).</summary>
    public Vector3 _blowTo;
    public double _blowLeft = 0.0;
    /// <summary>Para las fotos y las medidas.</summary>
    public double LastMs = 0.0;
    // ── Subir desde el agua ────────────────────────────────────────────
    public double _climbT = -1.0;
    public Raft _climbing;
    public double _climbX = 0.0;
    public double _climbZ = 0.0;
    public double _climbFrom = 0.0;

    public RaftController(WorldGame game, BuildingController building, CoopController coop)
    {
        this.Game = game;
        this.Building = building;
        this.Coop = coop;
        this._view = new RaftView(game.Scene);
        var o1_ = Game;
        o1_.OnRaftFrame = _frame;
        o1_.Helm = _helm;
        Building.OnOar = Take;
        System.Action<long, DartMap<string, object>> previous = Coop.OnGame;
        Coop.OnGame = (long from, DartMap<string, object> d) =>
        {
            if (!_onGame(from, d))
            {
                if (previous is { } t2_) t2_(from, d);
            }
        };
        Live = this;
    }

    public bool Steering
    {
        get => _mine is not null;
    }

    public IEnumerable<RaftBody> Bodies
    {
        get => _rafts.Values.Map((System.Func<Raft, RaftBody>)((Raft r) => r.Body));
    }

    public (double Fill, double Open, double Speed)? DebugMine
    {
        get
        {
            var r = _under() ?? ((Raft)(object)_rafts.Values.FirstOrNull);
            return (r is null) ? ((double Fill, double Open, double Speed)?)(null) : ((double Fill, double Open, double Speed)?)((Fill: r.Fill, Open: r.Open, Speed: r.Body.Speed));
        }
    }

    // ── Cada cuadro, antes de la física del viajero (§6) ───────────────
    public void _frame(double dt)
    {
        long? seed = Game.PlanetSeed;
        if (seed is null)
        {
            return;
        }
        if (seed.Value != _seed)
        {
            _seed = seed.Value;
            _rafts.Clear();
            _mine = null;
        }
        // Cada planeta trae su mundo.
        Game.FlightWorld.DryDeck = _onLogs;
        var w = new DartStopwatch();
        w.Start();
        _clock += dt;
        _sync();
        if (_blowLeft > 0L)
        {
            _blowLeft = System.Math.Max(0.0, _blowLeft - dt);
        }
        var me = Game.LocalState.Active.Position;
        _view.Begin();
        foreach (var r in _rafts.Values)
        {
            if (r.Base.Center.DistanceTo(me) > Reach)
            {
                Game.FlightWorld.Decks.Remove(("balsa", r.Base.Id));
                continue;
            }
            _move(r, dt);
            _draw(r, dt);
        }
        if (_blowLeft > 0L)
        {
            _view.Wind(_blowFrom, _blowTo, _blowFrom.Normalized(), 1L - (_blowLeft / BlowTime));
        }
        _view.End();
        if (_rafts.IsNotEmpty)
        {
            _carryAll();
            if (Game.OnDecksMoved is { } t3_) t3_(_deckMotion);
            _boardFromWater(dt);
        }
        _keepAtHelm(dt);
        Building.HelmHint = _hint();
        LastMs = (double)w.ElapsedMicroseconds / 1000;
    }

    /// <summary>Las balsas de ahora, con su forma al día.</summary>
    public void _sync()
    {
        var state = Building.State;
        foreach (var b in state.Bases.Values)
        {
            if (!RaftRules.IsRaft(b.Carrier))
            {
                continue;
            }
            long rev = state.Pieces.RevOf(b.Id);
            var had = _rafts[b.Id];
            if ((had is not null) && (had.Rev == rev) && D.Identical(had.Base, b))
            {
                continue;
            }
            var pieces = state.PiecesOf(b.Id).ToList();
            var l = RaftRules.Layout(pieces);
            if (l is null)
            {
                continue;
            }
            Raft r = default;
            if ((had is null) || (!D.Identical(had.Base, b)))
            {
                r = new Raft(b, l, _newBody(b.Frame));
                _rafts[b.Id] = r;
            }
            else
            {
                had.Layout = l;
                r = had;
            }
            // Cambió de forma: sigue donde está, girando sobre su nuevo centro.
            r.Body.SetFrame(l, _d(b.Center), _d(b.Up), _d(b.Frame.East));
            r.Rev = rev;
            r.Logs = RaftRules.LogsOf(pieces);
            r.Masts = D.Build(new DartList<PieceRecord>(), l4_ =>
            {
                foreach (var p in pieces)
                {
                    if (p.Type == Pieces.MastilVela)
                    {
                        l4_.Add(p);
                    }
                }
            });
            r.Oar = ((PieceRecord)(object)pieces.Where((PieceRecord p) => p.Id == l.Oar).FirstOrNull);
        }
        _rafts.RemoveWhere((long id, Raft r) =>
        {
            bool gone = !D.Identical(state.Bases[id], r.Base);
            if (gone)
            {
                Game.FlightWorld.Decks.Remove(("balsa", id));
                if (D.Identical(_mine, r))
                {
                    _mine = null;
                }
            }
            return gone;
        });
        if (_mine is var s5_ && s5_ is { } t6_ && t6_ is var m && (m.Oar is null))
        {
            Release();
        }
    }

    public RaftBody _newBody(BaseFrame f)
    {
        var world = Game.FlightWorld;
        RaftBody b = default;
        b = new RaftBody(pivot: _d(f.Center), bow: _d(f.North), water: (Vector3OfVector3 d) => world.WaterRadius(_s(d), b.Time), floor: (Vector3OfVector3 d) => world.FloorRadius(_s(d)));
        return b;
    }

    public static Vector3OfVector3 _d(Vector3 v)
    {
        return Vector3OfVector3.Create(v.X, v.Y, v.Z);
    }

    public static Vector3 _s(Vector3OfVector3 v)
    {
        return Vector3.Create(v.X, v.Y, v.Z);
    }

    /// <summary>
    /// Si esta máquina la mueve: quien lleva la espadilla; si nadie, el
    /// anfitrión (§7).
    /// </summary>
    public bool _drives(Raft r)
    {
        var s = Coop.Session;
        if ((s is null) || D.Identical(r, _mine))
        {
            return true;
        }
        if ((r.Pilot is not null) && _clock - r.PilotAt < 1.5)
        {
            return false;
        }
        return s.IsHost;
    }

    public void _move(Raft r, double dt)
    {
        var f = r.Base.Frame;
        r.Before = new BaseFrame(default(BaseFrame.CtorAxes), f.Center.Clone(), f.Up.Clone(), f.East.Clone());
        var wind = _windAt(f.Center);
        bool mine = D.Identical(r, _mine);
        double blow = _blowOn(r);
        bool drives = _drives(r);
        r.Body.Advance(dt, r.Layout, new RaftDrive(row: mine ? _row : 0.0, turn: mine ? _turn : 0.0, hoisted: r.Hoisted, wind: System.Math.Max(RaftWind.SeaBreeze, wind.Strength), windTo: _d(wind.Direction), blow: blow, blowTo: (blow > 0L) ? (Vector3OfVector3)(_d(_blowTo)) : (Vector3OfVector3)(null)), now: Game.FlightWorld.Time);
        if ((!drives) && (r.Net is not null))
        {
            r.Body.Follow(r.Net, 1L - System.Math.Exp((-dt) * 6L));
        }
        (Vector3OfVector3 Center, Vector3OfVector3 East, Vector3OfVector3 Up) p = r.Body.Frame(r.Layout);
        Building.MoveCarrier(r.Base.Carrier, _s(p.Center), _s(p.Up), _s(p.East));
        if (System.Math.Abs(r.Body.Speed) > 0.05)
        {
            Building.MovedCarried();
        }
        Game.FlightWorld.Decks[("balsa", r.Base.Id)] = (Vector3 d) => _deckRadius(r, d);
        // La vela se abre y se llena de a poco.
        r.Open += D.Clamp((double)((r.Hoisted ? 1L : 0L) - r.Open), (-dt) / 0.9, dt / 0.9);
        double full = System.Math.Max(System.Math.Max(RaftWind.SeaBreeze, wind.Strength), blow);
        r.Fill += (full * r.Open - r.Fill) * (1L - System.Math.Exp((-dt) * 3L));
        double k = 1L - System.Math.Exp((-dt) * 8L);
        if (mine)
        {
            r.Stroke += dt * ((_row == 0) ? (double)(0L) : (double)(5.0 * D.Sign(_row)));
        }
        double sway = mine ? (-0.45) * _turn + ((_row == 0) ? (double)(0L) : (double)(0.35 * System.Math.Sin(r.Stroke))) : 0.0;
        r.Swing += (sway - r.Swing) * k;
        _wake(r);
        _send(r, drives);
    }

    /// <summary>
    /// La estela sale de la popa, más fuerte cuanto más rápido (`water.md`
    /// §11.2).
    /// </summary>
    public void _wake(Raft r)
    {
        double v = System.Math.Abs(r.Body.Speed);
        if (v < 0.3 || _clock < r.WakeAt)
        {
            return;
        }
        r.WakeAt = _clock + (0.5 / System.Math.Max((double)1L, v));
        var b = r.Body;
        var end = b.Bow * ((b.Speed > 0L) ? -r.Layout.HalfLength : r.Layout.HalfLength);
        var d = _s(D.Also(((b.Radial * b.Radius) + end), o7_ => { o7_.Normalize(); }));
        Game.FlightWorld.Waves.Ripples.Touch(d * Game.FlightWorld.WaterRadius(d, b.Time), 0.2 + System.Math.Min(0.6, v / 7L), splash: v > 4L);
    }

    public WindSample _windAt(Vector3 p)
    {
        var w = Game.Weather;
        if (w is null)
        {
            return WindSample.Calm;
        }
        double? @fixed = w.WindBaseOverride;
        return (@fixed is not null) ? w.Wind : WindField.Sample(w.Field.Sample(p, Game.WorldTime), p, Game.WorldTime, seed: w.Seed);
    }

    // ── La cubierta ────────────────────────────────────────────────────
    public bool _over(Raft r, double x, double z)
    {
        return r.Logs.Contains(RaftRules.CellOf(x, z));
    }

    public double? _deckRadius(Raft r, Vector3 d)
    {
        var f = r.Base.Frame;
        double c = d.Dot(f.Up);
        if (c < 0.5)
        {
            return null;
        }
        // Donde el rayo desde el centro cruza la cubierta.
        double t = (f.Center.Dot(f.Up) + _deckTop) / c;
        (double H, double X, double Z) l = f.ToLocal(d * t);
        return _over(r, l.X, l.Z) ? (double?)(t) : (double?)(null);
    }

    /// <summary>Sobre los troncos manda la cubierta, aunque asome una cresta.</summary>
    public bool _onLogs(Vector3 d)
    {
        foreach (var r in _rafts.Values)
        {
            if (r.Base.Center.Normalized().DistanceToSquared(d) > 1e-6)
            {
                continue;
            }
            if (_deckRadius(r, d) is not null)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>La balsa bajo tus pies (hasta 3 u: también en su techo), o null.</summary>
    public Raft _under(Vector3 at = null, double above = 3.0)
    {
        var p = at ?? Game.LocalState.Active.Position;
        foreach (var r in _rafts.Values)
        {
            (double H, double X, double Z) l = (r.Before ?? r.Base.Frame).ToLocal(p);
            if (l.H > (-0.3) && l.H < above && _over(r, l.X, l.Z))
            {
                return r;
            }
        }
        return null;
    }

    /// <summary>Solo para medir: la primera balsa y quien va encima, a [to].</summary>
    public void DebugMoveTo(Vector3 to)
    {
        var r = ((Raft)(object)_rafts.Values.First);
        var f = r.Base.Frame;
        var up = to.Normalized();
        var east = (f.East - (up * f.East.Dot(up)));
        east.Normalize();
        var center = up * f.Center.Length;
        Game.Carry(center - f.Center);
        r.Body.SetFrame(r.Layout, _d(center), _d(up), _d(east));
    }

    public bool Aboard
    {
        get => _under() is not null;
    }

    public static Vector3 _motion(Raft r, Vector3 p)
    {
        (double H, double X, double Z) l = r.Before.ToLocal(p);
        return r.Base.Frame.ToWorld(l.X, l.Z, l.H) - p;
    }

    public Vector3 _deckMotion(Vector3 p, double above)
    {
        var r = _under(p, System.Math.Min(above, 6.0));
        if ((r is null) || (r.Before is null))
        {
            return null;
        }
        var m = _motion(r, p);
        return (m.Length < 5L) ? (Vector3)(m) : (Vector3)(null);
    }

    public void _carryAll()
    {
        var s = Game.LocalState;
        var r = _under();
        if ((r is not null) && (r.Before is not null))
        {
            var m3 = _motion(r, s.Active.Position);
            if (m3.Length2 > 1e-12 && m3.Length < 5L)
            {
                Game.Carry(m3);
            }
            // La vista gira con la balsa.
            var f = r.Before;
            var g = r.Base.Frame;
            var up = g.Up;
            double a = System.Math.Atan2(f.East.Cross(g.East).Dot(up), f.East.Dot(g.East));
            if (System.Math.Abs(a) > 1e-7 && System.Math.Abs(a) < 0.5)
            {
                Game.TurnWithDeck(a);
            }
        }
        if (s.Mounted)
        {
            return;
        }
        var bird = s.Bird.Body.Position;
        if (_deckMotion(bird, 3.0) is var s8_ && s8_ is { } t9_ && t9_ is var m)
        {
            Game.CarryBird(m);
        }
        if (_deckMotion(s.Bird.Anchor, 6.0) is var s10_ && s10_ is { } t11_ && t11_ is var m2)
        {
            Game.CarryBirdAnchor(m2);
        }
    }

    /// <summary>Nadando contra el borde, te trepas (0,35 s).</summary>
    public void _boardFromWater(double dt)
    {
        var s = Game.LocalState;
        var rider = s.Rider;
        var floors = Game.FlightWorld.Floors;
        if (_climbing is var s12_ && s12_ is { } t13_ && t13_ is var r)
        {
            _climbT += dt;
            var f = r.Base.Frame;
            (double H, double X, double Z) l = f.ToLocal(rider.Position);
            if (_climbT < ClimbTime)
            {
                double k = System.Math.Min(1.0, dt / (ClimbTime - _climbT + dt));
                Game.Carry((f.East * ((_climbX - l.X) * k)) + (f.North * ((_climbZ - l.Z) * k)));
            }
            // El suelo sube contigo: del agua a la cubierta, sin saltos.
            double up = System.Math.Min(1.0, _climbT / ClimbTime);
            double ease = up * up * (3L - 2L * up);
            floors[_climbKey] = (Vector3 d) =>
            {
                double? deck = _deckRadius(r, d);
                return (deck is null) ? (double?)(null) : (double?)(_climbFrom + (deck.Value - _climbFrom) * ease);
            };
            if (_climbT >= ClimbTime + 0.2)
            {
                _climbing = null;
                floors.Remove(_climbKey);
            }
            return;
        }
        if (s.Mounted || (!rider.InWater) || (!Game.OnOwnFeet))
        {
            return;
        }
        double walk = Game.LastInput.Pitch;
        if (walk < 0.3)
        {
            return;
        }
        var look = Game.CameraHeading;
        foreach (var r2 in _rafts.Values)
        {
            var f = r2.Base.Frame;
            (double H, double X, double Z) l = f.ToLocal(rider.Position);
            if (System.Math.Abs(l.H) > 0.9)
            {
                continue;
            }
            // Medio cuerpo adelante, ¿hay troncos?
            double x = l.X + look.Dot(f.East) * 0.4;
            double z = l.Z + look.Dot(f.North) * 0.4;
            if (!_over(r2, x, z))
            {
                continue;
            }
            _climbing = r2;
            _climbT = 0.0;
            _climbFrom = rider.Position.Length - TravelerBody.FeetBelowCenter;
            _climbX = x;
            _climbZ = z;
            GameSounds.Combat(SfxKind.Cloth, gain: 0.5);
            return;
        }
    }

    /// <summary>E en la espadilla [p].</summary>
    public bool Take(PieceRecord p)
    {
        var r = _rafts[p.Base];
        if ((r is null) || (!D.Identical(_under(), r)))
        {
            return false;
        }
        if ((r.Pilot is not null) && _clock - r.PilotAt < 1.5)
        {
            Building.Say("Otro la lleva");
            return true;
        }
        _mine = r;
        _faceLeft = 0.45;
        return true;
    }

    public void Release()
    {
        var r = _mine;
        _mine = null;
        _row = _turn = 0.0;
        if (r is not null)
        {
            if (Coop.Session is { } t14_) t14_.SendGame(new DartMap<string, object> { { "k", "balsa_suelta" }, { "b", r.Base.Id } });
        }
    }

    /// <summary>Con la espadilla en la mano, WASD y Espacio son de la balsa.</summary>
    public FlightInput _helm(FlightInput input)
    {
        var r = _mine;
        if (r is null)
        {
            return input;
        }
        _row = D.Clamp((double)input.Pitch, -1.0, 1.0);
        _turn = D.Clamp((double)input.Turn, -1.0, 1.0);
        if (input.Action && (!_hoistWas) && r.Masts.IsNotEmpty)
        {
            Hoist(r);
        }
        _hoistWas = input.Action;
        return new FlightInput(interact: input.Interact);
    }

    public void Hoist(object raft = null)
    {
        Raft r = (raft is Raft) ? ((Raft)raft) : (_mine ?? _under());
        if (r is null)
        {
            return;
        }
        r.Hoisted = !r.Hoisted;
        GameSounds.Combat(SfxKind.Cloth, gain: 1.0);
        if (Coop.Session is { } t15_) t15_.SendGame(new DartMap<string, object> { { "k", "balsa_vela" }, { "b", r.Base.Id }, { "v", r.Hoisted } });
    }

    /// <summary>Dónde se agarra la espadilla (mundo); null: no la llevas.</summary>
    public Vector3 Grip()
    {
        var r = _mine;
        var o = (r is { } t16_ ? t16_.Oar : default(PieceRecord));
        if ((r is null) || (o is null))
        {
            return null;
        }
        var f = r.Base.Frame;
        var l = r.Layout;
        var bow = (f.East * l.BowX) + (f.North * l.BowZ);
        var side = bow.Cross(f.Up);
        var along = (bow * System.Math.Cos(r.Swing)) - (side * System.Math.Sin(r.Swing)) + (f.Up * RaftView.OarDip);
        return f.ToWorld(o.X, o.Z, o.H + RaftView.OarPivot) + (along.Normalized() * (RaftView.OarGrip * 0.9)) + (f.Up * 0.02) + (f.Up.Cross(bow) * 0.01);
    }

    /// <summary>Hacia ese puño desde tu hombro, para el brazo del cuerpo.</summary>
    public Vector3 Holding()
    {
        var g = Grip();
        if (g is null)
        {
            return null;
        }
        var me = Game.LocalState.Rider.Position;
        var o17_ = (g - me - (me.Normalized() * 0.16));
        o17_.Normalize();
        return o17_;
    }

    public void _keepAtHelm(double dt)
    {
        var r = _mine;
        var oar = (r is { } t18_ ? t18_.Oar : default(PieceRecord));
        if ((r is null) || (oar is null))
        {
            return;
        }
        var s = Game.LocalState;
        if (s.Mounted || (s.Rider.Mode == MotionMode.Diving) || (!Game.OnOwnFeet))
        {
            Release();
            return;
        }
        var l = r.Layout;
        var f = r.Base.Frame;
        // A la derecha del puño (o a la izquierda, si ahí no hay troncos).
        double x = oar.X + l.BowX * _standAhead;
        double z = oar.Z + l.BowZ * _standAhead;
        double k = _over(r, x + l.BowZ * _standSide, z - l.BowX * _standSide) ? _standSide : -_standSide;
        x += l.BowZ * k;
        z -= l.BowX * k;
        // Al tomarla, la vista gira hacia la proa; después miras libre.
        if (_faceLeft > 0L)
        {
            _faceLeft -= dt;
            var bow = (f.East * l.BowX) + (f.North * l.BowZ);
            var h = Game.CameraHeading;
            double a = System.Math.Atan2(h.Cross(bow).Dot(f.Up), h.Dot(bow));
            Game.TurnWithDeck(a * System.Math.Min((double)1L, dt / System.Math.Max(dt, _faceLeft)));
        }
        (double H, double X, double Z) at = f.ToLocal(s.Rider.Position);
        double dx = x - at.X;
        double dz = z - at.Z;
        double far = System.Math.Sqrt(dx * dx + dz * dz);
        if (far > 3L || at.H < (-0.1))
        {
            Release();
            return;
        }
        // Solo de costado: el alto es de la cubierta. Llega en ~0,2 s y queda.
        double step = System.Math.Min(1.0, System.Math.Max(dt * 14L, (dt * 0.6) / System.Math.Max(far, 1e-4)));
        Game.Carry(((f.East * dx) + (f.North * dz)) * step);
    }

    public string _hint()
    {
        var r = _mine;
        if (r is null)
        {
            return null;
        }
        string sail = r.Masts.IsEmpty ? "" : $"  ·  Espacio  {(r.Hoisted ? "Recoger" : "Izar")} la vela";
        return $"W S  Remar  ·  A D  Doblar{sail}  ·  E  Soltar";
    }

    // ── El soplo (§5) ──────────────────────────────────────────────────
    public void Blow(Vector3 from, Vector3 dir, bool share = true)
    {
        _blowFrom = from.Clone();
        _blowTo = dir.Normalized();
        _blowLeft = BlowTime;
        if (share)
        {
            if (Coop.Session is { } t19_) t19_.SendGame(new DartMap<string, object>
            {
                { "k", "balsa_soplo" },
                { "a", DartList<double>.Of(new double[] { from.X, from.Y, from.Z }) },
                { "d", DartList<double>.Of(new double[] { dir.X, dir.Y, dir.Z }) },
            });
        }
    }

    /// <summary>Lo que corre el agua en [p] por el soplo: lo que flota se va con él.</summary>
    public Vector3 CurrentAt(Vector3 p)
    {
        double k = _blowAt(p);
        if (k <= 0L)
        {
            return null;
        }
        var up = p.Normalized();
        var to = _blowTo;
        return (to - (up * to.Dot(up))) * (1.6 * k);
    }

    public double _blowAt(Vector3 p)
    {
        var from = _blowFrom;
        if (_blowLeft <= 0L || (from is null))
        {
            return 0.0;
        }
        var d = p - from;
        double far = d.Length;
        if (far > BlowReach)
        {
            return 0.0;
        }
        if (far > 1.2 && (d.Dot(_blowTo) / far) < BlowCos)
        {
            return 0.0;
        }
        return System.Math.Min((double)1L, _blowLeft / 0.4) * (1L - ((0.5 * far) / BlowReach));
    }

    public double _blowOn(Raft r)
    {
        if (_blowLeft <= 0L)
        {
            return 0.0;
        }
        var f = r.Base.Frame;
        double most = _blowAt(f.ToWorld(r.Layout.Cx, r.Layout.Cz, 0.3));
        foreach (var m in r.Masts)
        {
            most = System.Math.Max(most, _blowAt(f.ToWorld(m.X, m.Z, m.H + 1.2)));
        }
        return most;
    }

    // ── Dibujo ─────────────────────────────────────────────────────────
    public void _draw(Raft r, double dt)
    {
        var f = r.Base.Frame;
        var l = r.Layout;
        var bow = (f.East * l.BowX) + (f.North * l.BowZ);
        if (r.Masts.IsNotEmpty)
        {
            // La verga se orienta sola: a medio camino entre la proa y el viento.
            Vector3 w = (_blowOn(r) > 0.2) ? _blowTo : _windAt(f.Center).Direction;
            var to = (w - (f.Up * w.Dot(f.Up)));
            to = (to.Length2 < 1e-9) ? bow.Clone() : to.Normalized();
            to = (to.Dot(bow) < (-0.75)) ? bow : (to + (bow * 1.1)).Normalized();
            var across = f.Up.Cross(to);
            across.Normalize();
            foreach (var m in r.Masts)
            {
                _view.Sail(f.ToWorld(m.X, m.Z, m.H), across, f.Up, to, r.Open, r.Fill, _clock + m.Id);
            }
        }
        var o = r.Oar;
        if (o is not null)
        {
            _view.Oar(f.ToWorld(o.X, o.Z, o.H + RaftView.OarPivot), -bow, bow.Cross(f.Up), f.Up, r.Swing);
        }
    }

    // ── Coop (§7) ──────────────────────────────────────────────────────
    public void _send(Raft r, bool drives)
    {
        var s = Coop.Session;
        if ((s is null) || (!drives) || _clock < _sentAt + 0.125)
        {
            return;
        }
        if (System.Math.Abs(r.Body.Speed) < 0.02 && System.Math.Abs(r.Body.Spin) < 0.005 && (!D.Identical(r, _mine)))
        {
            return;
        }
        // Con varias a la vez, cada una en su turno del mismo cuadro.
        if (D.Identical(r, ((Raft)(object)_rafts.Values.Last)))
        {
            _sentAt = _clock;
        }
        s.SendGame(new DartMap<string, object>
        {
            { "k", "balsa_va" },
            { "b", r.Base.Id },
            { "m", D.Identical(r, _mine) },
            { "e", r.Body.ToJson() },
            { "v", r.Hoisted },
            { "t", r.Swing },
        });
    }

    public bool _onGame(long from, DartMap<string, object> d)
    {
        var k = d["k"];
        if ((!(k is string)) || (!DartString.StartsWith(((string)k), "balsa_")))
        {
            return false;
        }
        if (((string)k) == "balsa_soplo")
        {
            var a = d["a"];
            var to = d["d"];
            if ((D.IsList(a)) && (D.IsList(to)) && (D.AsList<object>(a).Length == 3) && (D.AsList<object>(to).Length == 3))
            {
                Vector3 v(DartList<object> l)
                {
                    return Vector3.Create((D.Num(l[0])), (D.Num(l[1])), (D.Num(l[2])));
                }
                Blow(v(D.AsList<object>(a)), v(D.AsList<object>(to)), share: false);
            }
            return true;
        }
        var r = _rafts[D.As<long>(d["b"])];
        if (r is null)
        {
            return true;
        }
        switch (((string)k))
        {
            case "balsa_va":
                var e = d["e"];
                if ((!(D.IsMap(e))) || D.Identical(r, _mine))
                {
                    return true;
                }
                r.Net = D.AsMap<object, object>(e).Cast<string, object>();
                if (D.Eq(d["m"], true))
                {
                    r.Pilot = from;
                    r.PilotAt = _clock;
                }
                r.Hoisted = D.Eq(d["v"], true);
                r.Swing = ((D.NumOrNull(d["t"])) is { } t20_ ? t20_ : default(double?)) ?? 0.0;
                break;
            case "balsa_vela":
                r.Hoisted = D.Eq(d["v"], true);
                break;
            case "balsa_suelta":
                if (r.Pilot == from)
                {
                    r.Pilot = null;
                }
                break;
        }
        return true;
    }

    public void Dispose()
    {
        if (D.Identical(Live, this))
        {
            Live = null;
        }
        var o21_ = Game;
        o21_.OnRaftFrame = null;
        o21_.Helm = null;
        _view.Dispose();
    }
}
