// Traducido de features/race/presentation/race_controller.dart.
#nullable disable
namespace Worldloom.Features.Race.Presentation;


/// <summary>
/// Carreras aéreas (`coop_loop.md` §3, §3.1): C arma la carrera del
/// santuario despierto donde estás (su circuito sale de su semilla). En una sala corren todos: el anfitrión da la largada con la
/// hora y cada uno mide su tiempo; al pasar un aro se avisa y al terminar
/// se manda el tiempo para el podio.
/// </summary>
public partial class RaceController
{
    /// <summary>TEMPORAL (`--prueba-carrera`): arma una carrera sola al cargar.</summary>
    public static bool AutoStart = false;
    // Fundidos (regla del juego: nada aparece ni desaparece de golpe). Cada
    // nodo crece o se encoge en [_fadeTime]; al encogerse del todo se
    // esconde (o se saca de la escena).
    public const double _fadeTime = 0.6;
    /// <summary>Cuánto se espera entre la orden y la largada (s).</summary>
    public const double Lead = 5.0;
    // ── Aros en el mundo ──────────────────────────────────────────────
    public static readonly PhysicallyBasedMaterial _bright = D.Also(new PhysicallyBasedMaterial(), o1_ =>
    {
        o1_.BaseColorFactor = Vector4.Create(1.0, 0.7, 0.15, 1.0);
        o1_.EmissiveFactor = Vector4.Create(0.9, 0.5, 0.05, 1.0);
        o1_.RoughnessFactor = 0.5;
    });
    public static readonly PhysicallyBasedMaterial _featherMat = D.Also(new PhysicallyBasedMaterial(), o2_ =>
    {
        o2_.BaseColorFactor = Vector4.Create(0.3, 0.9, 1.0, 1.0);
        o2_.EmissiveFactor = Vector4.Create(0.2, 0.75, 0.95, 1.0);
        o2_.RoughnessFactor = 0.5;
    });
    public static readonly PhysicallyBasedMaterial _windMat = D.Also(new PhysicallyBasedMaterial(), o3_ =>
    {
        o3_.BaseColorFactor = Vector4.Create(0.95, 0.98, 1.0, 1.0);
        o3_.EmissiveFactor = Vector4.Create(0.6, 0.65, 0.7, 1.0);
        o3_.RoughnessFactor = 1.0;
    });
    public static readonly PhysicallyBasedMaterial _whirlMat = D.Also(new PhysicallyBasedMaterial(), o4_ =>
    {
        o4_.BaseColorFactor = Vector4.Create(0.75, 0.6, 1.0, 1.0);
        o4_.EmissiveFactor = Vector4.Create(0.45, 0.3, 0.8, 1.0);
        o4_.RoughnessFactor = 1.0;
    });
    public static readonly PhysicallyBasedMaterial _fogMat = D.Also(new PhysicallyBasedMaterial(), o5_ =>
    {
        o5_.BaseColorFactor = Vector4.Create(0.92, 0.94, 0.98, 1.0);
        o5_.EmissiveFactor = Vector4.Create(0.45, 0.47, 0.5, 1.0);
        o5_.RoughnessFactor = 1.0;
    });
    public static readonly PhysicallyBasedMaterial _faint = D.Also(new PhysicallyBasedMaterial(), o6_ =>
    {
        o6_.BaseColorFactor = Vector4.Create(0.85, 0.95, 1.0, 1.0);
        o6_.EmissiveFactor = Vector4.Create(0.35, 0.45, 0.55, 1.0);
        o6_.RoughnessFactor = 0.7;
    });
    // ── Puertas de tierra y agua (§1) ──
    public static readonly PhysicallyBasedMaterial _gateMat = D.Also(new PhysicallyBasedMaterial(), o7_ =>
    {
        o7_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        o7_.VertexColorWeight = 1.0;
        o7_.EmissiveFactor = Vector4.Create(0.05, 0.045, 0.04, 1.0);
        o7_.RoughnessFactor = 0.9;
    });
    public static MeshGeometry _archGeo;
    public static MeshGeometry _buoyGeo;
    /// <summary>
    /// Dónde se puede largar una carrera (`coop_loop.md` §3.1): el
    /// santuario despierto en el que estás. null: aquí no hay carrera.
    /// Lo pone `LoopController`.
    /// </summary>
    public System.Func<(Vector3 At, Vector3 Forward)?> StartPoint;
    /// <summary>Se pidió una carrera lejos de un santuario despierto.</summary>
    public System.Action OnNoStart;
    /// <summary>El suelo para armar los circuitos de tierra y agua.</summary>
    public CourseGround Ground;
    /// <summary>El cristal de la montura con que se larga (§4).</summary>
    public System.Func<RaceEffects> Effects;
    /// <summary>Terminaste: tipo, pista (o null) y tiempo (s).</summary>
    public System.Action<RaceKind, string, double> OnFinish;
    public RaceKind _kind = RaceKind.Air;
    public string _track;
    public RaceEffects _fx = RaceEffects.None;
    /// <summary>Material de la burbuja del escudo (`shield.fmat`).</summary>
    public PreprocessedMaterial _shieldMat;
    public readonly WorldGame Game;
    public readonly CoopController Coop;
    public readonly ValueNotifier<(double? Arrow, string Best, long Climb, string Countdown, string Distance, bool Fogged, string Notice, long Place, DartList<(string Name, string Time)> Podium, string Power, long Racers, long Ring, long Rings, bool Shield, bool SlapReady, string Time)?> Hud = new ValueNotifier<(double? Arrow, string Best, long Climb, string Countdown, string Distance, bool Fogged, string Notice, long Place, DartList<(string Name, string Time)> Podium, string Power, long Racers, long Ring, long Rings, bool Shield, bool SlapReady, string Time)?>(null);
    public readonly DartStopwatch _clock = D.Also(new DartStopwatch(), o8_ => { o8_.Start(); });
    public RaceCourse _course;
    public RaceProgress _progress;
    public double _startAt = 0.0;
    public bool _racing = false;
    public double? _finishedAt;
    /// <summary>
    /// Cuándo llegó el primero (cualquiera), cuándo se cortó la carrera
    /// ([RaceRules.cutoff] después) y si nos cortó sin llegar.
    /// </summary>
    public double? _firstFinish;
    public double? _cutAt;
    public bool _dnf = false;
    public Vector3 _prev;
    public double _lastHud = 0.0;
    /// <summary>Los demás corredores: nombre, aros pasados y tiempo final.</summary>
    public readonly DartMap<long, (string Name, long Next, double? Time)> _others = new DartMap<long, (string Name, long Next, double? Time)>();
    public readonly DartList<(Node, Node)> _rings = new DartList<(Node, Node)>();
    /// <summary>La última largada: la revancha la repite tal cual (mismo circuito).</summary>
    public (Vector3 At, Vector3 Forward, RaceKind Kind, bool Powers, string Track)? _last;
    /// <summary>Solo: la mejor vuelta en este circuito y la que se graba ahora.</summary>
    public RaceGhost _best;
    public RaceGhost _recording;
    public BirdModel _ghostModel;
    public BirdState _ghostState;
    /// <summary>
    /// Fundido propio del fantasma: la escala del nodo ya es el tamaño del
    /// ave, así que se multiplica después de dibujarla.
    /// </summary>
    public double _ghostFadeAt = 0.0;
    public bool _ghostLeaving = false;
    public Matrix4 _ghostBase;
    // ── Poderes (`coop_loop.md` §3) ──
    public DartList<Vector3> _feathers = new DartList<Vector3>();
    public readonly DartSet<long> _taken = new DartSet<long>();
    public readonly DartList<Node> _featherNodes = new DartList<Node>();
    public RacePower _held;
    public bool _shield = false;
    public double _slapReadyAt = 0.0;
    public readonly Vector3 _push = new Vector3(default(Vector3.CtorZero));
    public double _fogUntil = 0.0;
    public string _notice;
    public double _noticeUntil = 0.0;
    public readonly DartRandom _random = new DartRandom();
    /// <summary>Nubes de neblina: dónde, hasta cuándo, quién la tiró y sus nodos.</summary>
    public readonly DartList<(Vector3 At, DartList<Node> Nodes, long Owner, double Until)> _fogs = new DartList<(Vector3 At, DartList<Node> Nodes, long Owner, double Until)>();
    public readonly DartSet<Vector3> _fogHit = new DartSet<Vector3>();
    /// <summary>Ráfagas visibles de los poderes: nodos que se van a [until].</summary>
    public readonly DartList<(DartList<Node> Nodes, double Until)> _bursts = new DartList<(DartList<Node> Nodes, double Until)>();
    /// <summary>Anillo del escudo alrededor del ave mientras dura.</summary>
    public Node _shieldNode;
    /// <summary>Los escudos de los demás (por id), para que todos los vean.</summary>
    public readonly DartMap<long, Node> _remoteShields = new DartMap<long, Node>();
    public readonly DartMap<Node, (bool Grow, bool Remove, double Start)> _fades = new DartMap<Node, (bool Grow, bool Remove, double Start)>();

    public RaceController(WorldGame game, CoopController coop)
    {
        this.Game = game;
        this.Coop = coop;
        var o9_ = Game;
        o9_.OnRaceFrame = _frame;
        o9_.RaceTags = _tags;
        Coop.OnGame = _onGame;
        // La burbuja del escudo (se carga una vez, la comparten todos).
        MaterialRegistryLib.LoadFmatMaterial("assets/materials/shield.fmat").Then((PreprocessedMaterial m) =>
        {
            _shieldMat = m;
            Game.WarmUpExtras.Add(new Node(name: "race-shield-warm", mesh: new Mesh(new SphereGeometry(radius: 1.8, segments: 28L, rings: 16L), m)));
        });
    }

    public RaceKind Kind
    {
        get => _kind;
    }

    public double _now
    {
        get => _clock.ElapsedMicroseconds / 1e6;
    }

    /// <summary>Ya no corremos: llegamos o se acabó el tiempo.</summary>
    public bool _over
    {
        get => ((_progress is { } t10_ ? ((bool?)t10_.Finished) : default(bool?)) ?? false) || _dnf;
    }

    public void _fadeIn(Node n)
    {
        var o11_ = n;
        o11_.Visible = true;
        o11_.Scale = Vector3.All(0.001);
        _fades[n] = (Grow: true, Remove: false, Start: _now);
    }

    public void _fadeOut(Node n, bool remove = false)
    {
        if (!n.Visible)
        {
            return;
        }
        (bool Grow, bool Remove, double Start)? f = _fades.Get(n);
        if ((f is not null) && (!f.Value.Grow))
        {
            return;
        }
        _fades[n] = (Grow: false, Remove: remove, Start: _now);
    }

    public void _stepFades()
    {
        double now = _now;
        DartList<Node> done = new DartList<Node>();
        _fades.ForEach((Node n, (bool Grow, bool Remove, double Start) f) =>
        {
            double t = D.Clamp((double)((now - f.Start) / _fadeTime), 0.0, 1.0);
            double k = t * t * (3L - 2L * t);
            double size = f.Grow ? k : 1L - k;
            n.Scale = Vector3.All(System.Math.Max(size, 0.001));
            if (t >= 1L)
            {
                done.Add(n);
                if (!f.Grow)
                {
                    n.Visible = false;
                    if (f.Remove)
                    {
                        Game.Scene.Remove(n);
                    }
                }
            }
        });
        foreach (var n in done)
        {
            _fades.RemoveOrNull(n);
        }
    }

    public bool Active
    {
        get => _course is not null;
    }

    /// <summary>Ya llegamos (o se cortó): en el podio.</summary>
    public bool FinishedRace
    {
        get => _over;
    }

    /// <summary>
    /// C: arma la carrera del santuario (o la abandona si ya hay una).
    /// [clean] (Mayús+C): carrera limpia, sin plumas de poder.
    /// N: desde el podio, la carrera del santuario donde estás ahora.
    /// </summary>
    public void NewRace(bool clean = false)
    {
        if (Paused.Races)
        {
            return;
        }
        bool finished = _over;
        if (Active && (!finished))
        {
            return;
        }
        (Vector3 At, Vector3 Forward)? from = _startHere();
        if (from is null)
        {
            return;
        }
        var s = Coop.Session;
        if ((s is not null) && (!s.IsHost))
        {
            s.SendGame(D.Build(new DartMap<string, object>(), l12_ =>
            {
                l12_["k"] = "pide";
                l12_["limpia"] = clean;
                l12_["revancha"] = false;
                l12_.AddAll(_wire(from.Value));
            }));
            return;
        }
        _start(clean: clean, rematch: false, from: from.Value);
    }

    /// <summary>La salida del santuario donde estás, o avisa que aquí no hay.</summary>
    public (Vector3 At, Vector3 Forward)? _startHere()
    {
        (Vector3 At, Vector3 Forward)? from = (StartPoint is { } t13_ ? t13_() : default((Vector3 At, Vector3 Forward)?));
        if (from is null)
        {
            if (OnNoStart is { } t14_) t14_();
        }
        return from;
    }

    public static DartMap<string, object> _wire((Vector3 At, Vector3 Forward) f)
    {
        return new DartMap<string, object>
        {
            { "pos", DartList<double>.Of(new double[] { f.At.X, f.At.Y, f.At.Z }) },
            { "fr", DartList<double>.Of(new double[] { f.Forward.X, f.Forward.Y, f.Forward.Z }) },
        };
    }

    /// <summary>
    /// Larga desde el rayo de un santuario (`coop_loop.md` §3.1): la
    /// carrera de ahí o, desde el podio, la revancha. Corriendo, nada.
    /// </summary>
    public void StartFromGate()
    {
        if (Active && (!_over))
        {
            return;
        }
        Toggle();
    }

    /// <summary>Abandona la carrera en curso (N). false si no había una.</summary>
    public bool Abandon()
    {
        if ((!Active) || _over)
        {
            return false;
        }
        _end();
        return true;
    }

    /// <summary>En el podio, la revancha en el mismo circuito; corriendo, abandona.</summary>
    public void Toggle(bool clean = false)
    {
        bool finished = _over;
        if (Active && (!finished))
        {
            _end();
            return;
        }
        bool rematch = finished && (_last is not null);
        (Vector3 At, Vector3 Forward)? from = rematch ? ((Vector3 At, Vector3 Forward)?)(null) : ((Vector3 At, Vector3 Forward)?)(_startHere());
        if ((!rematch) && (from is null))
        {
            return;
        }
        var s = Coop.Session;
        if ((s is not null) && (!s.IsHost))
        {
            // El invitado se la pide al anfitrión, que da la largada a todos.
            s.SendGame(D.Build(new DartMap<string, object>(), l15_ =>
            {
                l15_["k"] = "pide";
                l15_["limpia"] = clean;
                l15_["revancha"] = rematch;
                if (from is not null)
                {
                    l15_.AddAll(_wire(from.Value));
                }
            }));
            return;
        }
        _start(clean: clean, rematch: rematch, from: from);
    }

    /// <summary>
    /// Fase 12: larga una carrera de tierra o agua (§3, §5) desde [at] con
    /// rumbo [forward]; [track] es la clave de la pista (null: el altar).
    /// </summary>
    public void StartCourse(Vector3 at, Vector3 forward, RaceKind kind, string track = null)
    {
        if (Active && (!_over))
        {
            return;
        }
        (Vector3 At, Vector3 Forward) from = (At: at, Forward: forward);
        var s = Coop.Session;
        if ((s is not null) && (!s.IsHost))
        {
            s.SendGame(D.Build(new DartMap<string, object>(), l16_ =>
            {
                l16_["k"] = "pide";
                l16_["limpia"] = false;
                l16_["revancha"] = false;
                l16_["tipo"] = kind.Index;
                if (track is { } t17_) l16_["pista"] = t17_;
                l16_.AddAll(_wire(from));
            }));
            return;
        }
        _start(clean: false, rematch: false, from: from, kind: kind, track: track);
    }

    public void _start(bool clean, bool rematch, (Vector3 At, Vector3 Forward)? from = default, RaceKind kind = null, string track = null)
    {
        kind ??= RaceKind.Air;
        // Las carreras están en pausa (dueño 2026-12-11): ni C, ni N, ni el
        // rayo del santuario, ni lo que pida un invitado.
        if (Paused.Races)
        {
            return;
        }
        (Vector3 At, Vector3 Forward, RaceKind Kind, bool Powers, string Track)? last = _last;
        Vector3 at = default;
        Vector3 forward = default;
        bool powers = default;
        if (rematch && (last is not null))
        {
            _ = (at, forward, powers) = (last.Value.At, last.Value.Forward, last.Value.Powers);
            _ = (kind, track) = (last.Value.Kind, last.Value.Track);
        }
        else if (from is not null)
        {
            // El circuito del santuario: siempre el mismo para todos.
            _ = (at, forward, powers) = (from.Value.At, from.Value.Forward, !clean);
        }
        else
        {
            return;
        }
        if (Coop.Session is { } t18_) t18_.SendGame(D.Build(new DartMap<string, object>(), l19_ =>
        {
            l19_["k"] = "carrera";
            l19_["pos"] = DartList<double>.Of(new double[] { at.X, at.Y, at.Z });
            l19_["fr"] = DartList<double>.Of(new double[] { forward.X, forward.Y, forward.Z });
            l19_["en"] = Lead;
            l19_["poderes"] = powers;
            l19_["tipo"] = kind.Index;
            if (track is { } t20_) l19_["pista"] = t20_;
        }));
        _begin(at, forward, Lead, powers: powers, kind: kind, track: track);
    }

    public void _begin(Vector3 at, Vector3 forward, double delay, bool powers = true, RaceKind kind = null, string track = null)
    {
        kind ??= RaceKind.Air;
        // Tierra y agua: el circuito sobre el terreno (§2). Si no cabe, no se
        // larga (la pista no aparece si no cabe, así que es raro).
        var g = Ground;
        RaceCourse course = (kind == RaceKind.Air) ? RaceCourse.Around(position: at, forward: forward, groundRadius: Game.GroundRadius, cloudRadius: Game.RaceCloudRadius) : ((g is null) ? (RaceCourse)(null) : (RaceCourse)(TerrainCourse.Build(at: at, forward: forward, kind: kind, ground: g)));
        if (course is null)
        {
            return;
        }
        _clear();
        _kind = kind;
        _track = track;
        // Otro circuito: la mejor vuelta guardada ya no sirve.
        (Vector3 At, Vector3 Forward, RaceKind Kind, bool Powers, string Track)? last = _last;
        bool same = (last is not null) && last.Value.At.DistanceTo(at) < 0.01 && last.Value.Forward.DistanceTo(forward) < 1e-4 && (last.Value.Powers == powers) && (last.Value.Kind == kind);
        if (!same)
        {
            _best = null;
        }
        _last = (At: at.Clone(), Forward: forward.Clone(), Kind: kind, Powers: powers, Track: track);
        _recording = (Coop.Session is null) ? (RaceGhost)(new RaceGhost()) : (RaceGhost)(null);
        if ((Coop.Session is null) && (_best is not null))
        {
            _showGhost();
        }
        _course = course;
        _progress = new RaceProgress(course);
        _startAt = _now + delay;
        _racing = false;
        _finishedAt = null;
        _firstFinish = null;
        _cutAt = null;
        _dnf = false;
        _others.Clear();
        var s = Coop.Session;
        if (s is not null)
        {
            foreach (var p in s.Players.Values)
            {
                _others[p.Id] = (Name: p.Name, Next: 0L, Time: (double?)(null));
            }
        }
        foreach (var ring in course.Rings)
        {
            var bright = _ringNode(ring, _bright);
            Node faint = (kind == RaceKind.Air) ? _ringNode(ring, _faint) : _gateNode(ring);
            bright.Visible = false;
            _fadeIn(faint);
            _rings.Add((bright, faint));
        }
        _feathers = powers ? RacePowers.FeathersOf(course) : new DartList<Vector3>();
        foreach (var f in _feathers)
        {
            var node = new Node(name: "race-feather", mesh: new Mesh(new SphereGeometry(radius: 1.5, segments: 4L, rings: 2L), _featherMat));
            node.Position = f;
            Game.Scene.Add(node);
            _fadeIn(node);
            _featherNodes.Add(node);
        }
        // El cristal de la montura (§4).
        _fx = (Effects is { } t21_ ? t21_() : default(RaceEffects)) ?? RaceEffects.None;
        _held = _fx.StartPower;
        if (_fx.StartShield)
        {
            _shield = true;
            _showShield();
        }
        _place();
    }

    public void _place()
    {
        // En tierra y agua no hay teletransporte (§3): cada uno sale de donde
        // está.
        if (_kind != RaceKind.Air)
        {
            return;
        }
        var course = _course;
        Game.PlaceForRace(course.Slot((Coop.Session is { } t22_ ? ((long?)t22_.LocalId) : default(long?)) ?? 0), course.Forward);
    }

    // ── Red ───────────────────────────────────────────────────────────
    public void _onGame(long from, DartMap<string, object> d)
    {
        var s = Coop.Session;
        switch (d["k"])
        {
            case "pide":
                bool finished = _over;
                if ((s is not null) && s.IsHost && ((!Active) || finished))
                {
                    var pos3 = _vec(d["pos"]);
                    var fr2 = _vec(d["fr"]);
                    var track2 = d["pista"];
                    _start(clean: D.Eq(d["limpia"], true), rematch: (D.Eq(d["revancha"], true)) && (_last is not null), from: ((pos3 is null) || (fr2 is null)) ? ((Vector3 At, Vector3 Forward)?)(null) : ((Vector3 At, Vector3 Forward)?)((At: pos3, Forward: fr2)), kind: RaceKind.Of(d["tipo"]), track: (track2 is string) ? (string)(((string)track2)) : (string)(null));
                }
                break;
            case "carrera":
                var pos = _vec(d["pos"]);
                var fr = _vec(d["fr"]);
                var en = d["en"];
                if ((pos is null) || (fr is null) || (!(D.IsNum(en))))
                {
                    return;
                }
                // La largada llega con medio ping de atraso.
                double late = ((s is { } t23_ ? t23_.PingTo(from) : default(double?)) ?? 0.0) / 2000L;
                var track = d["pista"];
                _begin(pos, fr, D.Num(en) - late, powers: !D.Eq(d["poderes"], false), kind: RaceKind.Of(d["tipo"]), track: (track is string) ? (string)(((string)track)) : (string)(null));
                break;
            case "aro":
                (string Name, long Next, double? Time)? o = _others.Get(from);
                var n = d["n"];
                if ((o is not null) && (D.IsNum(n)))
                {
                    _others[from] = (Name: o.Value.Name, Next: D.ToInt(D.Num(n)) + 1, Time: o.Value.Time);
                }
                break;
            case "golpe":
                if ((s is null) || (!D.Eq(d["a"], s.LocalId)) || (!Active))
                {
                    return;
                }
                var dir = _vec(d["dir"]) ?? new Vector3(default(Vector3.CtorZero));
                _hit($"{D.S(d["tipo"])}", dir, _nameOf(from));
                break;
            case "efecto":
                _onEffect(from, d);
                break;
            case "niebla":
                var pos2 = _vec(d["pos"]);
                if ((pos2 is not null) && Active)
                {
                    _spawnFog(pos2, from);
                }
                break;
            case "meta":
                (string Name, long Next, double? Time)? o2 = _others.Get(from);
                var t = d["t"];
                if ((o2 is not null) && (D.IsNum(t)))
                {
                    if (Active)
                    {
                        _firstFinish ??= _now;
                    }
                    _others[from] = (Name: o2.Value.Name, Next: (_course is { } t24_ ? ((long?)t24_.Rings.Length) : default(long?)) ?? 0, Time: D.Num(t));
                }
                break;
        }
    }

    // ── Cada cuadro ───────────────────────────────────────────────────
    public void _frame(double dt)
    {
        // Los fundidos siguen aunque la carrera haya terminado.
        if (_course is null)
        {
            if (_fades.IsNotEmpty)
            {
                _stepFades();
            }
            _stepGhostFade();
            return;
        }
        var course = _course;
        var progress = _progress;
        if ((course is null) || (progress is null))
        {
            return;
        }
        double now = _now;
        double t = now - _startAt;
        var body = Game.LocalState.Active;
        var pos = body.Position.Clone();
        if (!_racing)
        {
            // Cuenta regresiva: quietos en la línea de salida.
            _place();
            if (t >= 0L)
            {
                _racing = true;
                _prev = Game.LocalState.Active.Position.Clone();
            }
        }
        else if ((!progress.Finished) && (!_dnf))
        {
            if (_recording is { } t25_) t25_.Record(t, pos, body.Forward);
            var from = _prev ?? pos;
            long? ring = progress.Advance(_prev ?? pos, pos, t);
            if (ring is not null)
            {
                long place = _place_();
                Game.AddSpeed(RaceRules.BoostFor(place: place, racers: _racers) * _fx.RingBoost);
                if (_fx.TailwindEvery is var s26_ && s26_ is { } t27_ && t27_ is var n2 && ((D.Mod((ring.Value + 1), n2)) == 0))
                {
                    Game.AddSpeed(RacePowers.TailwindBoost);
                    _say("¡Viento a favor del cristal!");
                }
                if (Coop.Session is { } t28_) t28_.SendGame(new DartMap<string, object> { { "k", "aro" }, { "n", ring.Value } });
                if (progress.Finished)
                {
                    _finishedAt = now;
                    _firstFinish ??= now;
                    var lap = _recording;
                    var best = _best;
                    if (lap is not null)
                    {
                        lap.Time = progress.FinishTime;
                        if ((best is null) || lap.Time.Value < best.Time.Value)
                        {
                            _best = lap;
                            if (best is not null)
                            {
                                _say("¡Nuevo récord!");
                            }
                        }
                    }
                    _recording = null;
                    if (Coop.Session is { } t29_) t29_.SendGame(new DartMap<string, object> { { "k", "meta" }, { "t", progress.FinishTime } });
                    if (OnFinish is { } t30_) t30_(_kind, _track, progress.FinishTime.Value);
                }
            }
            // Rebufo detrás de otro corredor.
            var s = Coop.Session;
            if (s is not null)
            {
                var others = D.Build(new DartList<Vector3>(), l31_ =>
                {
                    foreach (var p in s.Players.Values)
                    {
                        if (p.HasState)
                        {
                            l31_.Add(p.View.Active.Position);
                        }
                    }
                });
                // Cristal de estela: los demás cuentan como más cerca.
                double range = _fx.DraftRange;
                double accel = RaceRules.Draft(pos, body.Forward, D.Build(new DartList<Vector3>(), l32_ =>
                {
                    foreach (var o in others)
                    {
                        l32_.Add(pos + ((o - pos) / range));
                    }
                }));
                if (accel > 0L)
                {
                    Game.AddSpeed(accel * dt);
                }
            }
            _prev = pos;
            // Plumas de poder: se toma pasando cerca, si no llevas otra.
            if (_held is null)
            {
                for (long i = 0; i < _feathers.Length; i++)
                {
                    if (_taken.Contains(i))
                    {
                        continue;
                    }
                    if (!RacePowers.Passes(_feathers[i], from, pos))
                    {
                        continue;
                    }
                    _taken.Add(i);
                    _fadeOut(_featherNodes[i]);
                    _held = RacePowers.Draw(place: _place_(), racers: _racers, roll: _random.NextDouble());
                    _say($"Tomaste {_held.Label} · Q para usarla");
                    break;
                }
            }
            // Neblina de otros: frena y nubla al cruzarla (una vez por nube).
            foreach ((Vector3 At, DartList<Node> Nodes, long Owner, double Until) f in _fogs)
            {
                if (f.Owner == ((Coop.Session is { } t33_ ? ((long?)t33_.LocalId) : default(long?)) ?? 0))
                {
                    continue;
                }
                if (_fogHit.Contains(f.At))
                {
                    continue;
                }
                if (f.At.DistanceTo(pos) > RacePowers.FogRadius)
                {
                    continue;
                }
                _fogHit.Add(f.At);
                _hit("neblina", new Vector3(default(Vector3.CtorZero)), _nameOf(f.Owner));
            }
        }
        _moveGhost(t, dt);
        if (_ghostLeaving)
        {
            _stepGhostFade();
        }
        // Empujones: se apagan en ~0,5 s.
        if (_push.Length2 > 1e-4)
        {
            Game.Nudge(_push * dt);
            _push.Scale(System.Math.Exp((-RacePowers.PushDecay) * dt));
        }
        // Las nubes de neblina se van.
        _fogs.RemoveWhere(((Vector3 At, DartList<Node> Nodes, long Owner, double Until) f) =>
        {
            if (now < f.Until)
            {
                return false;
            }
            foreach (var n2 in f.Nodes)
            {
                _fadeOut(n2, remove: true);
            }
            return true;
        });
        // Aros: el próximo brilla, los que siguen se ven tenues, los pasados
        // se esconden.
        for (long i = 0; i < _rings.Length; i++)
        {
            var (bright, faint) = _rings[i];
            if (i == progress.Next)
            {
                // Le toca: el tenue se va y el dorado crece en su lugar.
                if (!bright.Visible)
                {
                    _fadeIn(bright);
                }
                _fadeOut(faint);
            }
            else if (i < progress.Next)
            {
                _fadeOut(bright);
                _fadeOut(faint);
            }
        }
        _bursts.RemoveWhere(((DartList<Node> Nodes, double Until) b) =>
        {
            if (now < b.Until)
            {
                return false;
            }
            foreach (var n2 in b.Nodes)
            {
                _fadeOut(n2, remove: true);
            }
            return true;
        });
        // El escudo envuelve al ave; las rayitas giran acostadas.
        var o34_ = (_shieldMat is { } t35_ ? t35_.Parameters : default(MaterialParameters));
        if (o34_ != null)
        {
            o34_.SetFloat("time", now);
            o34_.SetVec3("camera", Game.CameraPosition);
        }
        if (_shieldNode is var s36_ && s36_ is { } t37_ && t37_ is var n)
        {
            var up = pos.Normalized();
            n.Position = pos + (up * 0.15);
            n.Rotation = Quaternion.FromTwoVectors(Vector3.Create(0.0, 1.0, 0.0), up);
        }
        // Los escudos de los demás siguen a su ave.
        var session = Coop.Session;
        foreach (long id in _remoteShields.Keys.ToList())
        {
            var at = (session is { } t39_ && t39_.Players[id] is { } t38_ ? t38_.View.Active.Position : default(Vector3));
            if (at is null)
            {
                _dropRemoteShield(id);
                continue;
            }
            var up = at.Normalized();
            var o40_ = _remoteShields[id];
            o40_.Position = at + (up * 0.15);
            o40_.Rotation = Quaternion.FromTwoVectors(Vector3.Create(0.0, 1.0, 0.0), up);
        }
        // Las plumas giran y flotan.
        for (long i = 0; i < _featherNodes.Length; i++)
        {
            if (_taken.Contains(i))
            {
                continue;
            }
            var up = _feathers[i].Normalized();
            var o41_ = _featherNodes[i];
            o41_.Position = _feathers[i] + (up * (0.4 * System.Math.Sin(now * 2L + i)));
            o41_.Rotation = Quaternion.AxisAngle(up, now * 1.5 + i);
        }
        _stepFades();
        // 20 s después de que llega el primero se corta: los que no llegaron
        // quedan en el lugar que iban.
        double? first = _firstFinish;
        if ((first is not null) && (_cutAt is null) && now - first.Value > RaceRules.Cutoff)
        {
            _cutAt = now;
            if (!progress.Finished)
            {
                _dnf = true;
                _finishedAt ??= now;
                _say($"¡Tiempo! Quedas {_place_()}.º");
            }
        }
        // Se termina cuando llegaron todos (8 s de podio) o 12 s después del
        // corte.
        double? done = _finishedAt;
        if (done is not null)
        {
            bool allIn = _others.Values.Every(((string Name, long Next, double? Time) o) => o.Time is not null);
            double? cut = _cutAt;
            if ((allIn && now - done.Value > 8L) || ((cut is not null) && now - cut.Value > 12L))
            {
                _end();
                return;
            }
        }
        if (now - _lastHud > 0.05)
        {
            _lastHud = now;
            _publish(t, pos);
        }
    }

    public long _racers
    {
        get => _others.Length + 1;
    }

    /// <summary>Nuestro lugar ahora.</summary>
    public long _place_()
    {
        var progress = _progress;
        var pos = Game.LocalState.Active.Position;
        var s = Coop.Session;
        return RaceRules.PlaceOf((Dist: progress.DistanceToNext(pos), Next: progress.Next), D.Build(new DartList<(double Dist, long Next)>(), l42_ =>
        {
            foreach (var e in _others.Entries)
            {
                l42_.Add((Dist: ((((string Name, long Next, double? Time))(object)e.Value).Next >= progress.Course.Rings.Length) ? 0.0 : ((s is { } t44_ && t44_.Players[D.L(e.Key)] is { } t43_ ? t43_.View.Active.Position.DistanceTo(progress.Course.Rings[(((string Name, long Next, double? Time))(object)e.Value).Next].Center) : default(double?)) ?? 1e9), Next: (((string Name, long Next, double? Time))(object)e.Value).Next));
            }
        }));
    }

    public void _publish(double t, Vector3 pos)
    {
        var progress = _progress;
        DartList<(string Name, string Time)> podium = default;
        var rings = progress.Course.Rings;
        double now = _now;
        if (_over)
        {
            var s = Coop.Session;
            var rows = D.Build(new DartList<(double Dist, string Name, long Next, double? Time)>(), l45_ =>
            {
                l45_.Add((Dist: progress.Finished ? 0.0 : progress.DistanceToNext(pos), Name: Coop.Name, Next: progress.Next, Time: progress.FinishTime));
                foreach (var e in _others.Entries)
                {
                    l45_.Add((Dist: ((((string Name, long Next, double? Time))(object)e.Value).Next >= rings.Length) ? 0.0 : ((s is { } t47_ && t47_.Players[D.L(e.Key)] is { } t46_ ? t46_.View.Active.Position.DistanceTo(rings[(((string Name, long Next, double? Time))(object)e.Value).Next].Center) : default(double?)) ?? 1e9), Name: (((string Name, long Next, double? Time))(object)e.Value).Name, Next: (((string Name, long Next, double? Time))(object)e.Value).Next, Time: (((string Name, long Next, double? Time))(object)e.Value).Time));
                }
            });
            var order = RaceRules.Standings(D.Build(new DartList<(double Dist, long Next, double? Time)>(), l48_ =>
            {
                foreach ((double Dist, string Name, long Next, double? Time) r in rows)
                {
                    l48_.Add((Dist: r.Dist, Next: r.Next, Time: r.Time));
                }
            }));
            double? first2 = _firstFinish;
            long left = (first2 is null) ? 0L : System.Math.Max(0L, D.Ceil((RaceRules.Cutoff - (now - first2.Value))));
            podium = D.Build(new DartList<(string Name, string Time)>(), l49_ =>
            {
                foreach (long i in order)
                {
                    l49_.Add((Name: rows[i].Name, Time: ((string)(rows[i].Time switch
                    {
                        var c50_ when c50_ is { } t51_ && t51_ is var t2 => RaceLib.FormatRaceTime(t2),
                        var c52_ when (_cutAt is not null) => $"sin llegar · aro {System.Math.Min(rows[i].Next + 1, rings.Length)}/{rings.Length}",
                        _ => $"volando… {left}s",
                    }))));
                }
            });
        }
        // Flecha: el aro proyectado en el suelo, contra el rumbo de la cámara
        // (derecha de pantalla = arriba × adelante, como el radar).
        double? arrow = default;
        string distance = default;
        long climb = 0;
        if (!_over)
        {
            var ring = progress.Course.Rings[progress.Next].Center;
            var up = pos.Normalized();
            var d = ring - pos;
            double height = d.Dot(up);
            var flat = d - (up * height);
            var heading = Game.CameraHeading;
            if (heading.Length2 > 0.5 && flat.Length2 > 1e-6)
            {
                var right = up.Cross(heading);
                arrow = System.Math.Atan2(flat.Dot(right), flat.Dot(heading));
            }
            distance = $"{D.Round(d.Length)} m";
            climb = (height > 6L) ? 1L : ((height < (-6L)) ? -1L : 0L);
        }
        // Alguien llegó y seguimos volando: cuánto queda antes del corte.
        string notice = (now < _noticeUntil) ? (string)(_notice) : (string)(null);
        double? first = _firstFinish;
        if ((notice is null) && (first is not null) && (!_over))
        {
            long left = System.Math.Max(0L, D.Ceil((RaceRules.Cutoff - (now - first.Value))));
            notice = $"Ya llegó alguien · quedan {left} s";
        }
        Hud.Value = D.Let<(string, bool, bool, string, bool, string, double?, string, long, string, long, long, long, long, DartList<(string Name, string Time)>, string), (double? Arrow, string Best, long Climb, string Countdown, string Distance, bool Fogged, string Notice, long Place, DartList<(string Name, string Time)> Podium, string Power, long Racers, long Ring, long Rings, bool Shield, bool SlapReady, string Time)>(((_held is { } t54_ ? t54_.Label : default(string)), _shield, _racing && _others.IsNotEmpty && now >= _slapReadyAt, notice, now < _fogUntil, RaceLib.CountdownLabel(-t), arrow, distance, climb, RaceLib.FormatRaceTime(progress.Finished ? progress.FinishTime.Value : (_dnf ? (_cutAt ?? now) - _startAt : t)), System.Math.Min(progress.Next + 1, progress.Course.Rings.Length), progress.Course.Rings.Length, _place_(), _racers, podium, ((Coop.Session is null) && ((_best is { } t55_ ? t55_.Time : default(double?)) is not null)) ? (string)(RaceLib.FormatRaceTime(_best.Time.Value)) : (string)(null)), static r_ => (Arrow: r_.Item7, Best: r_.Item16, Climb: r_.Item9, Countdown: r_.Item6, Distance: r_.Item8, Fogged: r_.Item5, Notice: r_.Item4, Place: r_.Item13, Podium: r_.Item15, Power: r_.Item1, Racers: r_.Item14, Ring: r_.Item11, Rings: r_.Item12, Shield: r_.Item2, SlapReady: r_.Item3, Time: r_.Item10));
    }

    // ── Fantasma de la mejor vuelta (solo) ────────────────────────────
    public void _showGhost()
    {
        var genome = BirdGenome.FromSeed(Game.BirdSeed);
        (Vector3 At, Vector3 Forward) start = _best.Sample(0.0).Value;
        var state = new BirdState(genome: genome, body: new FlightState(position: start.At, forward: start.Forward, mode: MotionMode.Airborne, speed: 10.0, lift: 2.0));
        var model = new BirdModel(genome);
        Game.Scene.Add(model.Root);
        model.Update(state, (double)1L / 60L);
        _ghostModel = model;
        _ghostState = state;
        _ghostFadeAt = _now;
        _ghostLeaving = false;
        _stepGhostFade();
    }

    public void _ghostOut()
    {
        if ((_ghostModel is null) || _ghostLeaving)
        {
            return;
        }
        _ghostLeaving = true;
        _ghostFadeAt = _now;
        _ghostBase = _ghostModel.Root.LocalTransform.Clone();
    }

    public void _stepGhostFade()
    {
        var model = _ghostModel;
        if (model is null)
        {
            return;
        }
        double t = D.Clamp((double)((_now - _ghostFadeAt) / _fadeTime), 0.0, 1.0);
        double k = t * t * (3L - 2L * t);
        double size = System.Math.Max(_ghostLeaving ? 1L - k : k, 0.001);
        Matrix4 @base = _ghostLeaving ? _ghostBase : model.Root.LocalTransform;
        var o56_ = @base.Clone();
        o56_.ScaleByDouble(size, size, size, 1.0);
        model.Root.LocalTransform = o56_;
        if (_ghostLeaving && t >= 1L)
        {
            Game.Scene.Remove(model.Root);
            _ghostModel = null;
            _ghostState = null;
        }
    }

    public void _moveGhost(double t, double dt)
    {
        var model = _ghostModel;
        var state = _ghostState;
        var best = _best;
        if ((model is null) || (state is null) || (best is null))
        {
            return;
        }
        (Vector3 At, Vector3 Forward)? s = best.Sample(System.Math.Max(t, 0.0));
        if (s is null)
        {
            return;
        }
        var b = state.Body;
        double speed = b.Position.DistanceTo(s.Value.At) / System.Math.Max(dt, 1e-3);
        b.Position.SetFrom(s.Value.At);
        b.Forward.SetFrom(s.Value.Forward);
        b.Speed = (t > 0L) ? D.Clamp((double)speed, 0.0, 40.0) : 0.0;
        b.WingPhase += dt * 5L;
        // Mientras se va queda quieta (si no, la escala se acumula).
        if (!_ghostLeaving)
        {
            model.Update(state, dt);
        }
        // Al llegar a la meta se desvanece.
        if (t > best.Duration + 0.5)
        {
            _ghostOut();
        }
        if (!_ghostLeaving)
        {
            _stepGhostFade();
        }
    }

    /// <summary>Los demás corredores con posición: (id, dónde).</summary>
    public DartList<(long, Vector3)> _otherPositions()
    {
        var s = Coop.Session;
        if (s is null)
        {
            return new DartList<(long, Vector3)>();
        }
        return D.Build(new DartList<(long, Vector3)>(), l57_ =>
        {
            foreach (var p in s.Players.Values)
            {
                if (p.HasState && _others.ContainsKey(p.Id))
                {
                    l57_.Add((p.Id, p.View.Active.Position));
                }
            }
        });
    }

    public string _nameOf(long id)
    {
        return (Coop.Session is { } t59_ && t59_.Players[id] is { } t58_ ? t58_.Name : default(string)) ?? "alguien";
    }

    public void _say(string text)
    {
        _notice = text;
        _noticeUntil = _now + 2.5;
    }

    public void _send(long target, string kind, Vector3 dir)
    {
        if (Coop.Session is { } t60_) t60_.SendGame(new DartMap<string, object>
        {
            { "k", "golpe" },
            { "a", target },
            { "tipo", kind },
            { "dir", DartList<double>.Of(new double[] { dir.X, dir.Y, dir.Z }) },
        });
    }

    /// <summary>Q: usa el poder que llevas.</summary>
    public void UsePower()
    {
        var power = _held;
        if ((power is null) || (!_racing) || ((_progress is { } t61_ ? ((bool?)t61_.Finished) : default(bool?)) ?? true))
        {
            return;
        }
        var body = Game.LocalState.Active;
        var me = body.Position;
        switch (power)
        {
            case var c62_ when c62_ == RacePower.Gust:
                long? target = RacePowers.GustTarget(me, body.Forward, _otherPositions());
                if (target is null)
                {
                    _say("Nadie adelante al alcance");
                    return;
                }
                var at = Coop.Session.Players[target.Value].View.Active.Position;
                // De lado: la dirección hacia él sin lo que va hacia adelante.
                var up = at.Normalized();
                var side = up.Cross(body.Forward);
                side.Normalize();
                if ((at - me).Dot(side) < 0L)
                {
                    side = -side;
                }
                _send(target.Value, "rafaga", side);
                _effect("soplo", at, target: target.Value);
                _say($"¡Ráfaga a {_nameOf(target.Value)}!");
                break;
            case var c63_ when c63_ == RacePower.Fog:
                var at2 = me - (body.Forward * 5.0);
                _spawnFog(at2, (Coop.Session is { } t64_ ? ((long?)t64_.LocalId) : default(long?)) ?? 0);
                if (Coop.Session is { } t65_) t65_.SendGame(new DartMap<string, object>
                {
                    { "k", "niebla" },
                    { "pos", DartList<double>.Of(new double[] { at2.X, at2.Y, at2.Z }) },
                });
                _say("Dejaste neblina detrás");
                break;
            case var c66_ when c66_ == RacePower.Whirl:
                long? target2 = _justAhead();
                if (target2 is null)
                {
                    _say("Vas primero: nadie adelante");
                    return;
                }
                _send(target2.Value, "remolino", new Vector3(default(Vector3.CtorZero)));
                var at3 = (Coop.Session is { } t68_ && t68_.Players[target2.Value] is { } t67_ ? t67_.View.Active.Position : default(Vector3));
                if (at3 is not null)
                {
                    _effect("remolino", at3, target: target2.Value);
                }
                _say($"¡Remolino a {_nameOf(target2.Value)}!");
                break;
            case var c69_ when c69_ == RacePower.Shield:
                _shield = true;
                _showShield();
                if (Coop.Session is { } t70_) t70_.SendGame(new DartMap<string, object> { { "k", "efecto" }, { "tipo", "escudo" } });
                _say("Escudo de viento listo");
                break;
            case var c71_ when c71_ == RacePower.Tailwind:
                Game.AddSpeed(RacePowers.TailwindBoost);
                _effect("soplo", me - (body.Forward * 3.0));
                _say("¡Viento a favor!");
                break;
            default: throw new DartStateError("switch");
        }
        _held = null;
    }

    /// <summary>F: aletazo al que esté pegado a tu lado.</summary>
    public void Slap()
    {
        if ((!_racing) || ((_progress is { } t72_ ? ((bool?)t72_.Finished) : default(bool?)) ?? true) || _now < _slapReadyAt)
        {
            return;
        }
        var body = Game.LocalState.Active;
        var me = body.Position;
        long? target = RacePowers.SlapTarget(me, _otherPositions());
        if (target is null)
        {
            // Igual se ve el aletazo (un soplo a tu lado), pero no gasta la
            // recarga y avisa por qué no pegó.
            var up = me.Normalized();
            _burst(me + (up.Cross(body.Forward).Normalized() * 2.5), _windMat, size: 0.5);
            _say(_others.IsEmpty ? "El aletazo es contra otros corredores" : $"Nadie al alcance del aletazo ({D.Round(RacePowers.SlapRange)} m)");
            return;
        }
        _slapReadyAt = _now + RacePowers.SlapCooldown;
        var at = Coop.Session.Players[target.Value].View.Active.Position;
        _send(target.Value, "aletazo", RacePowers.PushDirection(me, at));
        _effect("soplo", at, target: target.Value, size: 0.6);
        _say($"¡Aletazo a {_nameOf(target.Value)}!");
    }

    /// <summary>El corredor que va justo adelante (el de menor ventaja).</summary>
    public long? _justAhead()
    {
        var progress = _progress;
        var s = Coop.Session;
        if (s is null)
        {
            return null;
        }
        var pos = Game.LocalState.Active.Position;
        double myDist = progress.DistanceToNext(pos);
        long? best = default;
        double bestLead = DartDouble.Infinity;
        foreach (var e in _others.Entries)
        {
            (string Name, long Next, double? Time) o = (((string Name, long Next, double? Time))(object)e.Value);
            if (o.Time is not null)
            {
                continue;
            }
            var at = (s.Players[D.L(e.Key)] is { } t73_ ? t73_.View.Active.Position : default(Vector3));
            if (at is null)
            {
                continue;
            }
            long ringsAhead = o.Next - progress.Next;
            double dist = (o.Next >= progress.Course.Rings.Length) ? 0.0 : at.DistanceTo(progress.Course.Rings[o.Next].Center);
            // Ventaja aproximada: aros de más (×100 u) y distancia que le falta.
            double lead = ringsAhead * 100.0 + (myDist - dist);
            if (lead > 0L && lead < bestLead)
            {
                bestLead = lead;
                best = D.L(e.Key);
            }
        }
        return best;
    }

    /// <summary>Nos llegó un golpe ([kind]: rafaga, aletazo, remolino, neblina).</summary>
    public void _hit(string kind, Vector3 dir, string from)
    {
        var (label, title) = (((string, string))(kind switch
        {
            "rafaga" => ("la ráfaga", "Ráfaga"),
            "aletazo" => ("el aletazo", "Aletazo"),
            "remolino" => ("el remolino", "Remolino"),
            _ => ("la neblina", "Neblina"),
        }));
        var me = Game.LocalState.Active.Position;
        if (_shield)
        {
            _shield = false;
            _hideShield();
            _effect("escudo-roto", me);
            _say($"Tu escudo paró {label} de {from}");
            return;
        }
        if (kind != "neblina")
        {
            _burst(me, (kind == "remolino") ? _whirlMat : _windMat);
        }
        double speed = Game.LocalState.Active.Speed;
        switch (kind)
        {
            case var c75_ when (c75_ == "rafaga" || c75_ == "aletazo"):
                _push.SetFrom(dir * RacePowers.PushSpeed * _fx.HitTime);
                break;
            case "remolino":
                var o76_ = Game;
                o76_.TurnBy((_random.NextBool() ? 1L : -1L) * RacePowers.WhirlTurn);
                o76_.AddSpeed((((-speed) * RacePowers.Slowdown) / 2L) * _fx.HitTime);
                break;
            default:
                Game.AddSpeed((-speed) * RacePowers.Slowdown * _fx.HitTime);
                _fogUntil = _now + RacePowers.FogSeconds * _fx.HitTime;
                break;
        }
        _say($"¡{title} de {from}!");
    }

    /// <summary>Un soplo visible: 7 bolitas que crecen y se van en ~0,8 s.</summary>
    public void _burst(Vector3 at, Material material, double size = 1.0)
    {
        var up = at.Normalized();
        var a = up.Cross(Vector3.Create(0.0, 0.0, 1.0)).Normalized();
        var b = up.Cross(a);
        DartList<Node> nodes = new DartList<Node>();
        for (long k = 0; k < 7; k++)
        {
            double angle = ((double)k / 7) * System.Math.PI * 2L;
            var offset = (((a * System.Math.Cos(angle)) + (b * System.Math.Sin(angle))) * 1.6 * size) + (up * (0.4 * System.Math.Sin(angle * 2L)));
            var node = new Node(name: "race-burst", mesh: new Mesh(new SphereGeometry(radius: 0.45 * size, segments: 6L, rings: 4L), material));
            node.Position = at + offset;
            Game.Scene.Add(node);
            _fadeIn(node);
            nodes.Add(node);
        }
        _bursts.Add((Nodes: nodes, Until: _now + 0.5));
    }

    /// <summary>
    /// Un efecto que ven todos en la sala: aquí y avisando a los demás. El
    /// golpeado ([target]) ya lo ve al recibir el golpe.
    /// </summary>
    public void _effect(string kind, Vector3 at, long? target = default, double size = 1.0)
    {
        _burst(at, _effectMat(kind), size: size);
        if (Coop.Session is { } t77_) t77_.SendGame(D.Build(new DartMap<string, object>(), l78_ =>
        {
            l78_["k"] = "efecto";
            l78_["tipo"] = kind;
            l78_["pos"] = DartList<double>.Of(new double[] { at.X, at.Y, at.Z });
            if (target is { } t79_) l78_["a"] = t79_;
            l78_["s"] = size;
        }));
    }

    public Material _effectMat(string kind)
    {
        return ((PhysicallyBasedMaterial)(kind switch
        {
            "remolino" => _whirlMat,
            "escudo-roto" => _featherMat,
            _ => _windMat,
        }));
    }

    /// <summary>Llegó un efecto de otro jugador ([from]).</summary>
    public void _onEffect(long from, DartMap<string, object> d)
    {
        var s = Coop.Session;
        if ((s is null) || (!Active) || (D.Eq(d["a"], s.LocalId)))
        {
            return;
        }
        var kind = $"{D.S(d["tipo"])}";
        if (kind == "escudo")
        {
            _dropRemoteShield(from);
            _remoteShields[from] = _newShield();
            return;
        }
        if (kind == "escudo-roto")
        {
            _dropRemoteShield(from);
        }
        var pos = _vec(d["pos"]);
        var size = d["s"];
        if (pos is not null)
        {
            _burst(pos, _effectMat(kind), size: (D.IsNum(size)) ? D.Num(size) : 1.0);
        }
    }

    public void _dropRemoteShield(long id)
    {
        var n = _remoteShields.Remove(id);
        if (n is not null)
        {
            _fadeOut(n, remove: true);
        }
    }

    public Node _newShield()
    {
        var node = new Node(name: "race-shield", mesh: new Mesh(new SphereGeometry(radius: 1.8, segments: 28L, rings: 16L), (Material)_shieldMat ?? _featherMat));
        node.ShadowCastingMode = ShadowCastingMode.Off;
        Game.Scene.Add(node);
        _fadeIn(node);
        return node;
    }

    public void _showShield()
    {
        _hideShield();
        _shieldNode = _newShield();
    }

    public void _hideShield()
    {
        var n = _shieldNode;
        if (n is not null)
        {
            _fadeOut(n, remove: true);
        }
        _shieldNode = null;
    }

    public void _spawnFog(Vector3 at, long owner)
    {
        var up = at.Normalized();
        var side = up.Cross(Vector3.Create(0.0, 0.0, 1.0)).Normalized();
        DartList<Node> nodes = new DartList<Node>();
        for (long k = 0; k < 6; k++)
        {
            double a = ((double)k / 6) * 2L * System.Math.PI;
            var offset = (side * (System.Math.Cos(a) * 2.2)) + (up.Cross(side) * (System.Math.Sin(a) * 2.2)) + (up * ((D.Mod(k, 3)) - 1.0));
            var node = new Node(name: "race-fog", mesh: new Mesh(new SphereGeometry(radius: 1.6 + 0.4 * (D.Mod(k, 2)), segments: 8L, rings: 5L), _fogMat));
            node.Position = at + offset;
            Game.Scene.Add(node);
            _fadeIn(node);
            nodes.Add(node);
        }
        _fogs.Add((At: at, Nodes: nodes, Owner: owner, Until: _now + RacePowers.FogLife));
    }

    public DartList<(Vector3 At, double Far, string Name)> _tags()
    {
        var progress = _progress;
        if ((progress is null) || progress.Finished || _dnf)
        {
            return new DartList<(Vector3 At, double Far, string Name)>();
        }
        var ring = progress.Course.Rings[progress.Next];
        long n = progress.Next + 1;
        bool last = n == progress.Course.Rings.Length;
        var ghost = (_ghostState is { } t81_ ? t81_.Body : default(FlightState));
        return D.Build(new DartList<(Vector3 At, double Far, string Name)>(), l82_ =>
        {
            if ((ghost is not null) && (!_ghostLeaving))
            {
                l82_.Add((At: ghost.Position + (ghost.Position.Normalized() * 1.2), Far: 0.0, Name: "Tu mejor vuelta"));
            }
            l82_.Add((At: ring.Center + (ring.Center.Normalized() * (RaceRing.Radius + 1L)), Far: 0.0, Name: last ? "Meta" : ((_kind == RaceKind.Air) ? $"Aro {n}" : $"Puerta {n}")));
        });
    }

    public Node _ringNode(RaceRing ring, Material material)
    {
        var node = new Node(name: "race-ring", mesh: new Mesh(new TorusGeometry(radius: RaceRing.Radius, tubeRadius: 0.4, radialSegments: 32L, tubularSegments: 8L), material));
        node.Position = ring.Center;
        // El toro de flutter_scene está en el plano XZ (eje Y): su eje va al
        // sentido del aro. Con el eje Z, el aro dibujado quedaba a 90° del
        // que cuenta y casi nunca contaba (lo reportó el dueño).
        node.Rotation = Quaternion.FromTwoVectors(Vector3.Create(0.0, 1.0, 0.0), ring.Normal);
        Game.Scene.Add(node);
        return node;
    }

    public static MeshGeometry _geo(MeshArraysOfMeshArrays m)
    {
        return MeshGeometry.FromMeshData(MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices)));
    }

    /// <summary>
    /// Arco de piedra o par de boyas, de pie en el suelo (o el agua) bajo
    /// la puerta y de cara a donde va el circuito.
    /// </summary>
    public Node _gateNode(RaceRing ring)
    {
        bool land = _kind == RaceKind.Land;
        MeshGeometry geo = land ? (_archGeo ??= _geo(GateMeshes.Arch())) : (_buoyGeo ??= _geo(GateMeshes.Buoys()));
        var up = ring.Center.Normalized();
        var z = (ring.Normal - (up * ring.Normal.Dot(up)));
        z.Normalize();
        var x = up.Cross(z);
        x.Normalize();
        double lift = land ? TerrainCourse.LandGateHeight : TerrainCourse.WaterGateHeight;
        var node = new Node(name: "race-gate", mesh: new Mesh(geo, _gateMat));
        node.Position = ring.Center - (up * lift);
        node.Rotation = Quaternion.FromRotation(Matrix3.Columns(x, up, z));
        Game.Scene.Add(node);
        return node;
    }

    // ── Terminar ──────────────────────────────────────────────────────
    public void _end()
    {
        _clear(fade: true);
        Hud.Value = null;
    }

    /// <summary>
    /// Saca los aros, plumas y nubes: encogiéndose ([fade]) o de una (al
    /// armar otra carrera o al cerrar).
    /// </summary>
    public void _clear(bool fade = false)
    {
        var nodes = D.Build(new DartList<Node>(), l83_ =>
        {
            foreach (var it84_ in _rings)
            {
                var a = it84_.Item1;
                var b = it84_.Item2;
                l83_.AddAll(DartList<Node>.Of(new Node[] { a, b }));
            }
            l83_.AddAll(_featherNodes);
            foreach ((Vector3 At, DartList<Node> Nodes, long Owner, double Until) f in _fogs)
            {
                l83_.AddAll(f.Nodes);
            }
            foreach ((DartList<Node> Nodes, double Until) b in _bursts)
            {
                l83_.AddAll(b.Nodes);
            }
            if (_shieldNode is { } t85_) l83_.Add(t85_);
            l83_.AddAll(_remoteShields.Values);
        });
        if (!fade)
        {
            foreach (var n in _fades.Keys)
            {
                if (!nodes.Contains(n))
                {
                    Game.Scene.Remove(n);
                }
            }
            _fades.Clear();
        }
        foreach (var n in nodes)
        {
            if (fade && n.Visible)
            {
                _fadeOut(n, remove: true);
            }
            else
            {
                Game.Scene.Remove(n);
            }
        }
        if (fade)
        {
            _ghostOut();
        }
        else if (_ghostModel is var s86_ && s86_ is { } t87_ && t87_ is var g)
        {
            Game.Scene.Remove(g.Root);
            _ghostModel = null;
            _ghostState = null;
        }
        _recording = null;
        _rings.Clear();
        _featherNodes.Clear();
        _feathers = new DartList<Vector3>();
        _taken.Clear();
        _fogs.Clear();
        _bursts.Clear();
        _shieldNode = null;
        _remoteShields.Clear();
        _fogHit.Clear();
        _held = null;
        _shield = false;
        _push.SetZero();
        _fogUntil = 0.0;
        _notice = null;
        _course = null;
        _progress = null;
        _racing = false;
        _finishedAt = null;
        _firstFinish = null;
        _cutAt = null;
        _dnf = false;
    }

    public void Dispose()
    {
        _clear();
        var o88_ = Game;
        o88_.OnRaceFrame = null;
        o88_.RaceTags = null;
        Coop.OnGame = null;
    }

    public static Vector3 _vec(object v)
    {
        if ((!(D.IsList(v))) || (D.AsList<object>(v).Length != 3))
        {
            return null;
        }
        var r89_ = D.AsList<object>(v);
        var x = r89_[0];
        var y = r89_[1];
        var z = r89_[2];
        if ((!(D.IsNum(x))) || (!(D.IsNum(y))) || (!(D.IsNum(z))))
        {
            return null;
        }
        return Vector3.Create(D.Num(x), D.Num(y), D.Num(z));
    }
}
