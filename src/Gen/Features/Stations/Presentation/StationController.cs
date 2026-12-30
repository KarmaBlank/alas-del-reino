// Traducido de features/stations/presentation/station_controller.dart.
#nullable disable
namespace Worldloom.Features.Stations.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// Las estaciones de crafteo (`estaciones.md`): el panel de cada una, su
/// cola compartida en coop y guardada con el mundo, el viajero que
/// trabaja y lo que se ve (barra, fuego, chispas). Se engancha a la obra
/// (`BuildingController`): E en una estación abre su panel.
/// </summary>
public partial class StationController
{
    public static StationController Live;
    /// <summary>Carpeta de las fotos; null: sin recorrido.</summary>
    public static string PhotoDir;
    public static readonly DartList<string> _photoViews = DartList<string>.Unmodifiable(new string[]
    {
        "taller",
        "mesa_trabajo",
        "horno",
        "telar",
        "yunque",
        "mesa_cantero",
        "panel_horno",
    });
    /// <summary>Las piezas del taller de prueba: en fila, de frente al sur.</summary>
    public static readonly DartList<(string, double)> _photoRow = DartList<(string, double)>.Unmodifiable(new (string, double)[]
    {
        ("mesa_trabajo", -1.6),
        ("horno", -0.8),
        ("telar", 0.0),
        ("yunque", 0.8),
        ("mesa_cantero", 1.6),
    });
    public readonly WorldGame Game;
    public readonly CoopController Coop;
    public readonly CampController Camp;
    public readonly BuildingController Building;
    public readonly StationStore _store;
    /// <summary>La estación abierta (su pieza), o null.</summary>
    public readonly ValueNotifier<long?> Opened = new ValueNotifier<long?>(null);
    /// <summary>Sube cuando cambia algo que muestra el panel.</summary>
    public readonly ValueNotifier<long> Revision = new ValueNotifier<long>(0L);
    public StationState _state = new StationState();
    public StationAuthority _authority;
    public BuildState _buildSeen;
    public StationView _view;
    public long? _seed;
    public bool _dirty = false;
    public bool _disposed = false;
    public double _clock = 0.0;
    public double _saveAt = 0.0;
    public object _sessionSeen;
    public bool _gotWorld = false;
    /// <summary>
    /// La estación terminó una unidad y la dejó en un cofre (o null): la
    /// ayudante que la atendía lleva el bulto (`granja.md` §9.7).
    /// </summary>
    public System.Action<long, long?> OnDone;
    // ── El cuadro ──────────────────────────────────────────────────────
    public bool _attending = false;
    public long? _attendingAt;
    public double _strokeT = 0.0;
    public double _impactT = -1.0;
    public readonly DartList<(long, Vector3, double)> _kilnLights = new DartList<(long, Vector3, double)>();
    public double _photoClock = 0.0;
    public double _photoAt = 0.0;
    public double _sparkT = 0.0;
    public long _photoPhase = 0;
    public long _photoView = -1;
    public bool _photoShot = false;
    public bool _photoHooked = false;
    public long? _photoBase;
    public readonly DartMap<string, long> _photoIds = new DartMap<string, long>();
    public Vector3 _eye;
    public Vector3 _look;
    /// <summary>Si este mundo es del jugador (`coop.md` §9).</summary>
    public WorldOwner _owner;

    public StationController(WorldGame game, CoopController coop, CampController camp, BuildingController building, StationStore store = null)
    {
        this.Game = game;
        this.Coop = coop;
        this.Camp = camp;
        this.Building = building;
        this._store = store ?? new StationStore();
        Live = this;
        Building.OnStation = _open;
        Building.AfterFrame.Add(_frame);
        _owner = new WorldOwner(Coop.Gate, () =>
        {
            if (_dirty)
            {
                _save();
            }
        });
        System.Action<long, DartMap<string, object>> previous = Coop.OnGame;
        Coop.OnGame = (long from, DartMap<string, object> data) =>
        {
            if (!_onGame(from, data))
            {
                if (previous is { } t1_) t1_(from, data);
            }
        };
        Building.Panel.AddListener(_panelChanged);
    }

    public StationState State
    {
        get => _state;
    }

    public BuildState Build
    {
        get => Building.State;
    }

    public global::Worldloom.Features.Inventory.Domain.Inventory Inventory
    {
        get => Camp.Inventory;
    }

    public string Me
    {
        get => $"{((Coop.Session is { } t2_ ? ((long?)t2_.LocalId) : default(long?)) ?? 0)}";
    }

    public bool _authorityHere
    {
        get => (Coop.Session is null) || Coop.Session.IsHost;
    }

    /// <summary>Las recetas conocidas de [s].</summary>
    public DartList<Recipe> KnownOf(StationOfRecipes s)
    {
        return D.Build(new DartList<Recipe>(), l3_ =>
        {
            foreach (var r in Camp.KnownRecipes)
            {
                if (r.Station == s)
                {
                    l3_.Add(r);
                }
            }
        });
    }

    /// <summary>
    /// Encarga [n] de [r] en la estación abierta: lo que lleves para el
    /// pedido entero va de adelanto (§4).
    /// </summary>
    public void Order(Recipe r, long n)
    {
        long? id = ((long?)(object)Opened.Value);
        if (id is null)
        {
            return;
        }
        var inv = new DartMap<string, long>();
        foreach (var e in r.Ingredients.Entries)
        {
            long give = D.Clamp(Inventory.Count(((string)(object)e.Key)), 0L, D.L(e.Value) * n);
            if (give > 0)
            {
                inv[((string)(object)e.Key)] = give;
            }
        }
        // El combustible que lleves (`Fuel`): el anfitrión toma lo justo.
        var fuel = Fuel.Advance(r, n, D.Build(new DartMap<string, long>(), l4_ =>
        {
            foreach (var f in Fuel.Values.Keys)
            {
                l4_[f] = Inventory.Count(f);
            }
        }));
        foreach (var e in fuel.Entries)
        {
            inv[((string)(object)e.Key)] = (inv.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
        }
        _request(new DartMap<string, object>
        {
            { "k", "est_pedir" },
            { "i", id.Value },
            { "r", r.Id },
            { "n", n },
            { "inv", inv },
        });
    }

    /// <summary>
    /// Un pedido permanente de [r] en la estación abierta: mantener
    /// [keep] en los cofres de la base (`granja.md` §9.7).
    /// </summary>
    public void Keep(Recipe r, long keep = 20)
    {
        long? id = ((long?)(object)Opened.Value);
        if (id is null)
        {
            return;
        }
        _request(new DartMap<string, object>
        {
            { "k", "est_pedir" },
            { "i", id.Value },
            { "r", r.Id },
            { "n", 1L },
            { "m", keep },
        });
    }

    /// <summary>
    /// Un pedido de las ayudantes de la granja (`est_atender`, `granja.md`
    /// §9.7): pasa por el anfitrión como los demás.
    /// </summary>
    public void RequestFromHelper(DartMap<string, object> req)
    {
        _request(req);
    }

    public void Cancel(long order)
    {
        long? id = ((long?)(object)Opened.Value);
        if (id is not null)
        {
            _request(new DartMap<string, object> { { "k", "est_cancelar" }, { "i", id.Value }, { "o", order } });
        }
    }

    public void Collect()
    {
        long? id = ((long?)(object)Opened.Value);
        if (id is not null)
        {
            _request(new DartMap<string, object> { { "k", "est_recoger" }, { "i", id.Value } });
        }
    }

    public void Close()
    {
        if (((BuildPanel)(object)Building.Panel.Value) == BuildPanel.Station)
        {
            Building.ClosePanel();
        }
    }

    /// <summary>Faltan materiales para [o] (con su adelanto y los cofres).</summary>
    public bool Waiting(StationQueue q, StationOrder o)
    {
        return ((q.Unit is { } t6_ ? ((long?)t6_.Order) : default(long?)) != o.Id) && _state.Lacks(Build, q, o);
    }

    /// <summary>
    /// Cuánto hay de [item] en la mochila y los cofres de la base de la
    /// estación abierta.
    /// </summary>
    public long Available(string item)
    {
        var p = Build.Pieces[((long?)(object)Opened.Value) ?? (-1)];
        return Build.Available(item, Inventory, (p is { } t7_ ? ((long?)t7_.Base) : default(long?)));
    }

    // ── Abrir y cerrar ─────────────────────────────────────────────────
    public bool _open(long id)
    {
        if (StationState.StationOf(Build, id) is null)
        {
            return false;
        }
        Opened.Value = id;
        Building.Panel.Value = BuildPanel.Station;
        Revision.Value++;
        return true;
    }

    public void _panelChanged()
    {
        if ((((BuildPanel)(object)Building.Panel.Value) != BuildPanel.Station) && (((long?)(object)Opened.Value) is not null))
        {
            Opened.Value = null;
        }
    }

    public void _frame(double dt)
    {
        dt = Game.Held(dt);
        long? seed = Game.PlanetSeed;
        if ((seed is null) || _disposed)
        {
            return;
        }
        if (seed.Value != _seed)
        {
            _loadPlanet(seed.Value);
        }
        if (!D.Identical(Build, _buildSeen))
        {
            _buildSeen = Build;
            _authority = new StationAuthority(_state, Build, host: Me);
        }
        _clock += dt;
        _watchSession();
        _view ??= new StationView(Game.Scene);
        // Los picos de cobre y hierro se blanden como el de piedra
        // (`estaciones.md` §2.1, `progresion_y_automatizacion.md` §2.1): la
        // misma herramienta, que registra el picar.
        var pick = Camp.SwingTools[DigItems.Pico];
        if (pick is not null)
        {
            foreach (var id in DartList<string>.Unmodifiable(new string[] { MetalItems.PicoHierro, MetalItems.PicoCobre }))
            {
                Camp.SwingTools[id] ??= pick;
            }
        }
        long rev = _state.Revision;
        if (_authorityHere)
        {
            var changes = _authority.Tick(dt);
            _applyAll(changes);
            if (changes.IsNotEmpty)
            {
                if (Coop.Session is { } t8_) t8_.SendGame(new DartMap<string, object> { { "k", "estcambios" }, { "c", changes } });
            }
        }
        else
        {
            _state.Advance(dt);
        }
        if (_state.Revision != rev)
        {
            Revision.Value++;
        }
        _updateAttend();
        _updateWork(dt);
        _updateLooks(dt);
        if (PhotoDir is not null)
        {
            _photo(dt);
        }
        if (_dirty && _clock - _saveAt > 20L)
        {
            _saveAt = _clock;
            _save();
        }
    }

    /// <summary>
    /// Atender: con el panel abierto y a su alcance (§4). Se pide una vez
    /// por cambio.
    /// </summary>
    public void _updateAttend()
    {
        long? id = ((long?)(object)Opened.Value);
        var pos = Game.LocalState.Rider.Position;
        Vector3 at = (id is null) ? (Vector3)(null) : (Vector3)(StationState.PositionOf(Build, id.Value));
        bool want = (id is not null) && (at is not null) && at.DistanceTo(pos) <= StationRules.Reach + 0.8;
        if ((want == _attending) && ((!want) || (_attendingAt == id.Value)))
        {
            return;
        }
        if (_attending && (_attendingAt is not null))
        {
            _request(new DartMap<string, object> { { "k", "est_atender" }, { "i", _attendingAt }, { "on", false } });
        }
        _attending = want;
        _attendingAt = want ? (long?)(id.Value) : (long?)(null);
        if (want)
        {
            _request(new DartMap<string, object> { { "k", "est_atender" }, { "i", id.Value }, { "on", true } });
        }
    }

    /// <summary>
    /// El viajero trabaja: un golpe cada tanto mientras la unidad avanza
    /// (§3), con chispas o lascas en el instante del golpe.
    /// </summary>
    public void _updateWork(double dt)
    {
        long? id = _attendingAt;
        StationQueue q = (id is null) ? (StationQueue)(null) : (StationQueue)(_state.Queues[id.Value]);
        StationOfRecipes kind = (id is null) ? (StationOfRecipes)(null) : (StationOfRecipes)(StationState.StationOf(Build, id.Value));
        if ((q is null) || (kind is null) || (q.Unit is null) || q.Speed <= 0L)
        {
            _strokeT = 0.0;
            _impactT = -1.0;
            return;
        }
        _strokeT -= dt;
        if (_strokeT <= 0L && Camp.WorkStroke())
        {
            _strokeT = ((double)(kind switch
            {
                var c9_ when (c9_ == StationOfRecipes.Anvil || c9_ == StationOfRecipes.Mason) => 0.9,
                var c10_ when c10_ == StationOfRecipes.Kiln => 2.0,
                _ => 1.4,
            }));
            _impactT = 0.28;
        }
        if (_impactT >= 0L)
        {
            _impactT -= dt;
            if (_impactT < 0L)
            {
                _strokeFx(id.Value, kind);
            }
        }
    }

    public void _strokeFx(long id, StationOfRecipes kind)
    {
        var view = _view;
        var p = Build.Pieces[id];
        BuildBase b = (p is null) ? (BuildBase)(null) : (BuildBase)(Build.Bases[p.Base]);
        if ((view is null) || (p is null) || (b is null))
        {
            return;
        }
        var top = _modelPoint(b, p, 0.0, p.Def.ModelHeight, 0.0);
        switch (kind)
        {
            case var c12_ when c12_ == StationOfRecipes.Anvil:
                view.AnvilSparks(top, b.Up);
                break;
            case var c13_ when c13_ == StationOfRecipes.Mason:
                view.Chips(top, b.Up, stone: true);
                break;
            case var c14_ when c14_ == StationOfRecipes.Workbench:
                view.Chips(top, b.Up, stone: false);
                break;
            default:
                break;
        }
    }

    /// <summary>
    /// Un punto del modelo de la pieza [p] (en unidades de modelo, +z al
    /// frente) en el mundo.
    /// </summary>
    public Vector3 _modelPoint(BuildBase b, PieceRecord p, double x, double y, double z)
    {
        var f = b.Frame;
        var ax = f.Direction(p.Yaw);
        var az = ax.Cross(f.Up);
        az.Normalize();
        double k = p.Def.Scale;
        return f.ToWorld(p.X, p.Z, p.H) + (ax * (x * k)) + (f.Up * (y * k)) + (az * (z * k));
    }

    /// <summary>
    /// La barra sobre la estación más cercana con cola, el fuego de los
    /// hornos y la luz de su boca (§3).
    /// </summary>
    public void _updateLooks(double dt)
    {
        var view = _view;
        if (view is null)
        {
            return;
        }
        var cam = Game.CameraPosition;
        Vector3 barAt = default;
        var barUp = Vector3.Create(0.0, 1.0, 0.0);
        double barH = 0.0;
        double barP = 0.0;
        double best = StationRules.BarReach;
        _kilnLights.Clear();
        foreach (var q in _state.Queues.Values)
        {
            var p = Build.Pieces[q.Id];
            BuildBase b = (p is null) ? (BuildBase)(null) : (BuildBase)(Build.Bases[p.Base]);
            if ((p is null) || (b is null))
            {
                continue;
            }
            var at = b.Frame.ToWorld(p.X, p.Z, p.H);
            double d = at.DistanceTo(cam);
            bool working = (q.Unit is not null) && q.Speed > 0L;
            if ((!q.Idle) && d < best)
            {
                best = d;
                barAt = at;
                barUp = b.Up;
                barH = p.Def.Height;
                barP = (q.Unit is { } t15_ ? ((double?)t15_.Progress) : default(double?)) ?? 0.0;
            }
            if ((StationRules.OfPiece(p.Type) == StationOfRecipes.Kiln) && d < 25L)
            {
                double rate = working ? 1.0 : (q.Idle ? 0.0 : 0.25);
                if (rate > 0L)
                {
                    var mouth = _modelPoint(b, p, 0.0, 0.11, 0.11);
                    view.KilnFire(mouth, _modelPoint(b, p, 0.0, 0.31, 0.0), b.Up, rate, dt);
                    _kilnLights.Add((q.Id, mouth, rate));
                }
            }
        }
        view.Bar(barAt, barUp, barH, barP, cam);
        view.Update(dt, cam);
    }

    /// <summary>
    /// Para la luz local del horno encendido (la engancha la página a
    /// `camp.lightHooks`).
    /// </summary>
    public DartList<(long, Vector3, double)> KilnLights
    {
        get => _kilnLights;
    }

    // ── Pedidos y cambios (§5) ─────────────────────────────────────────
    public void _request(DartMap<string, object> req)
    {
        var r = D.Build(new DartMap<string, object>(), l16_ =>
        {
            l16_.AddAll(req);
            l16_["j"] = Me;
        });
        var s = Coop.Session;
        if ((s is null) || s.IsHost)
        {
            var a = _authority;
            if (a is null)
            {
                return;
            }
            var changes = a.Handle(r);
            _applyAll(changes);
            if ((s is not null) && changes.IsNotEmpty)
            {
                s.SendGame(new DartMap<string, object> { { "k", "estcambios" }, { "c", changes } });
            }
            if (changes.IsEmpty && (D.Eq(r["k"], "est_pedir")))
            {
                Camp.Say("La cola está llena");
            }
        }
        else
        {
            s.SendGame(new DartMap<string, object> { { "k", "estpedido" }, { "r", r } });
        }
    }

    public void _applyAll(DartList<DartMap<string, object>> changes)
    {
        foreach (var c in changes)
        {
            var fx = _state.Apply(c, Build, me: Me);
            _dirty = true;
            if (fx.Spent.IsNotEmpty)
            {
                Camp.Spend(fx.Spent);
            }
            if (fx.Gained.IsNotEmpty)
            {
                Camp.Receive(fx.Gained);
            }
            // Los cofres cambiaron: la obra se rearma y se guarda.
            if ((c["cofres"] is not null) || (c["c"] is not null))
            {
                Building.ChestsChanged();
            }
            if (D.Eq(c["k"], "est_hecho"))
            {
                if (OnDone is { } t17_) t17_(D.ToInt((D.Num(c["i"]))), ((D.NumOrNull(c["c"])) is { } t18_ ? D.ToInt(t18_) : default(long?)));
            }
        }
        if (changes.IsNotEmpty)
        {
            Revision.Value++;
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
        _attending = false;
        _attendingAt = null;
        if (s is null)
        {
            _gotWorld = false;
            return;
        }
        if (!s.IsHost)
        {
            _gotWorld = false;
            s.SendGame(new DartMap<string, object> { { "k", "esthola" }, { "j", $"{s.LocalId}" } });
        }
    }

    public bool _onGame(long from, DartMap<string, object> d)
    {
        var k = d["k"];
        if ((!(k is string)) || (!DartString.StartsWith(((string)k), "est")))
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
            case "estpedido":
                if (!s.IsHost)
                {
                    return true;
                }
                var r = ((D.AsMap<object, object>(d["r"])) is { } t19_ ? t19_.Cast<string, object>() : default(DartMap<string, object>));
                var a = _authority;
                if ((r is null) || (a is null))
                {
                    return true;
                }
                var changes = a.Handle(D.Build(new DartMap<string, object>(), l20_ =>
                {
                    l20_.AddAll(r);
                    l20_["j"] = $"{from}";
                }));
                _applyAll(changes);
                if (changes.IsNotEmpty)
                {
                    s.SendGame(new DartMap<string, object> { { "k", "estcambios" }, { "c", changes } });
                }
                break;
            case "estcambios":
                if (s.IsHost)
                {
                    return true;
                }
                _applyAll(D.Build(new DartList<DartMap<string, object>>(), l21_ =>
                {
                    foreach (var c in (D.AsList<object>(d["c"])) ?? new DartList<object>())
                    {
                        l21_.Add((D.AsMap<object, object>(c)).Cast<string, object>());
                    }
                }));
                break;
            case "esthola":
                if (!s.IsHost)
                {
                    return true;
                }
                s.SendGame(new DartMap<string, object>
                {
                    { "k", "estmundo" },
                    { "para", $"{from}" },
                    { "w", _state.ToJson(live: true) },
                });
                break;
            case "estmundo":
                if (s.IsHost || (!D.Eq(d["para"], $"{s.LocalId}")) || _gotWorld)
                {
                    return true;
                }
                _gotWorld = true;
                var w = ((D.AsMap<object, object>(d["w"])) is { } t22_ ? t22_.Cast<string, object>() : default(DartMap<string, object>));
                _state = new StationState();
                if (w is not null)
                {
                    _state.LoadJson(w);
                }
                _authority = new StationAuthority(_state, Build, host: Me);
                Revision.Value++;
                break;
        }
        return true;
    }

    public void _photoWrite(string name, string text)
    {
        try
        {
            new DartFile($"{D.S(PhotoDir)}{DartPlatform.PathSeparator}{name}").WriteAsStringSync(text);
        }
        catch (System.Exception _)
        {
        }
    }

    public void _photo(double dt)
    {
        _photoClock += dt;
        var rider = Game.LocalState.Rider;
        switch (_photoPhase)
        {
            case 0:
                if (_photoClock < 20L || Game.LocalState.Mounted || (!rider.IsGrounded))
                {
                    return;
                }
                long? @base = _photoBase = Building.PlaceForPhoto(D.Build(new DartList<(string, double, double, double)>(), l23_ =>
                {
                    foreach (var it24_ in _photoRow)
                    {
                        var t2 = it24_.Item1;
                        double x = it24_.Item2;
                        l23_.Add((t2, x, 0.0, System.Math.PI));
                    }
                    l23_.Add(("cofre", 0.0, 0.9, System.Math.PI));
                }));
                if (@base is null)
                {
                    _photoWrite("estado.txt", "fin");
                    _photoPhase = 9L;
                    return;
                }
                foreach (var p in Build.PiecesOf(@base.Value))
                {
                    _photoIds[p.Type] = p.Id;
                }
                var chest = Build.Chests.GetN(_photoIds.Get("cofre"));
                if (chest is { } t25_) t25_.Add("mena_cobre", 20L);
                if (chest is { } t26_) t26_.Add("mena_hierro", 12L);
                if (chest is { } t27_) t27_.Add("madera", 20L);
                if (chest is { } t28_) t28_.Add("lana", 12L);
                if (chest is { } t29_) t29_.Add("palo", 10L);
                if (chest is { } t30_) t30_.Add("cuero", 6L);
                if (chest is { } t31_) t31_.Add("lingote_hierro", 6L);
                if (chest is { } t32_) t32_.Add("piedra", 12L);
                if (chest is { } t33_) t33_.Add("cuerda", 8L);
                if (chest is { } t34_) t34_.Add("fibra", 8L);
                // Que se conozcan las recetas de cada estación.
                Camp.Receive(new DartMap<string, long>
                {
                    { "mena_cobre", 1L },
                    { "mena_hierro", 1L },
                    { "lana", 1L },
                    { "lingote_hierro", 1L },
                    { "piedra", 1L },
                    { "cuerda", 1L },
                });
                foreach (var it35_ in DartList<(string, string, long)>.Unmodifiable(new (string, string, long)[]
                {
                    ("horno", "lingote_hierro", 5L),
                    ("horno", "lingote_cobre", 4L),
                    ("yunque", "hacha_hierro", 1L),
                    ("telar", "tela", 3L),
                    ("mesa_trabajo", "silla_montura", 1L),
                    ("mesa_cantero", "sillar", 6L),
                }))
                {
                    var station = it35_.Item1;
                    var recipe = it35_.Item2;
                    long n = it35_.Item3;
                    _request(new DartMap<string, object>
                    {
                        { "k", "est_pedir" },
                        { "i", _photoIds.Get(station) },
                        { "r", recipe },
                        { "n", n },
                    });
                }
                _request(new DartMap<string, object>
                {
                    { "k", "est_pedir" },
                    { "i", _photoIds.Get("telar") },
                    { "r", "tela" },
                    { "n", 1L },
                    { "m", 20L },
                });
                foreach (var it36_ in _photoRow)
                {
                    var station = it36_.Item1;
                    _request(new DartMap<string, object>
                    {
                        { "k", "est_atender" },
                        { "i", _photoIds.Get(station) },
                        { "w", "c:foto" },
                        { "on", true },
                    });
                }
                _photoPhase = 1L;
                _photoAt = _photoClock;
                break;
            case 1:
                if (_photoClock - _photoAt < 3L)
                {
                    return;
                }
                _photoPhase = 2L;
                _photoNext();
                break;
            case 2:
                double t = _photoClock - _photoAt;
                if ((!_photoShot) && t > 2.5)
                {
                    _photoShot = true;
                    _photoWrite("estado.txt", _photoViews[_photoView]);
                }
                else if (t > 4.5)
                {
                    _photoNext();
                }
                break;
        }
        // Chispas y lascas como si alguien golpeara.
        _sparkT -= dt;
        if (_photoPhase >= 1 && _sparkT <= 0L)
        {
            _sparkT = 0.9;
            _strokeFx(_photoIds.Get("yunque") ?? (-1), StationOfRecipes.Anvil);
            _strokeFx(_photoIds.Get("mesa_cantero") ?? (-1), StationOfRecipes.Mason);
        }
        if (!_photoHooked)
        {
            // La cámara va al armar el cuadro, después de la del viajero.
            _photoHooked = true;
            System.Action<double> previous = Game.OnBuildFrame;
            Game.OnBuildFrame = (double dt2) =>
            {
                if (previous is { } t37_) t37_(dt2);
                var eye = _eye;
                var look = _look;
                if ((eye is not null) && (look is not null))
                {
                    Game.FollowOverride(eye, D.Also((look - eye), o38_ => { o38_.Normalize(); }), 1.0);
                }
            };
        }
    }

    public void _photoNext()
    {
        _photoView++;
        _photoAt = _photoClock;
        _photoShot = false;
        var b = Build.Bases.GetN(_photoBase);
        if (_photoView >= _photoViews.Length || (b is null))
        {
            _eye = _look = null;
            Game.FollowOverride(null, null, 0.0);
            Close();
            _photoWrite("estado.txt", "fin");
            _photoPhase = 9L;
            return;
        }
        var f = b.Frame;
        var name = _photoViews[_photoView];
        Vector3 at(double x, double z, double h)
        {
            return f.ToWorld(x, z, h);
        }
        switch (name)
        {
            case var c39_ when (c39_ == "taller" || c39_ == "panel_horno"):
                _eye = at(0.0, -2.6, 1.2);
                _look = at(0.0, 0.0, 0.2);
                if (name == "panel_horno")
                {
                    _open(_photoIds.Get("horno").Value);
                }
                break;
            default:
                double x = _photoRow.FirstWhere(((string, double) e) => e.Item1 == name).Item2;
                _eye = at(x + 0.35, -0.8, 0.55);
                _look = at(x, 0.0, 0.2);
                break;
        }
    }

    // ── Guardado ───────────────────────────────────────────────────────
    public void _loadPlanet(long seed)
    {
        if ((_seed is not null) && _dirty)
        {
            _save();
        }
        _seed = seed;
        _owner.Loaded(seed);
        _state = new StationState();
        var d = _store.Load(seed);
        if ((d is not null) && _owner.Mine && (Coop.Session is null))
        {
            _state.LoadJson(d);
        }
        _authority = new StationAuthority(_state, Build, host: Me);
        _buildSeen = Build;
        Revision.Value++;
    }

    public void _save()
    {
        _dirty = false;
        long? seed = _seed;
        if ((seed is null) || (!_authorityHere) || (!_owner.Mine))
        {
            return;
        }
        _store.Save(seed.Value, _state.ToJson());
    }

    public void Dispose()
    {
        _disposed = true;
        if (_dirty)
        {
            _save();
        }
        _owner.Dispose();
        Building.OnStation = null;
        var o40_ = Camp.SwingTools;
        o40_.Remove(MetalItems.PicoHierro);
        o40_.Remove(MetalItems.PicoCobre);
        Building.AfterFrame.Remove(_frame);
        Building.Panel.RemoveListener(_panelChanged);
        if (_view is { } t41_) t41_.Dispose();
        Opened.Dispose();
        Revision.Dispose();
    }
}
