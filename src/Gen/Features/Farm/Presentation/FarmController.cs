// Traducido de features/farm/presentation/farm_controller.dart.
#nullable disable
namespace Worldloom.Features.Farm.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// La granja (`granja.md`): huerta con azada, semillas y regadera. Se
/// engancha a la fogata (`CampController`) como la fauna y la
/// construcción: un gancho por cuadro, la mano y la E.
/// </summary>
public partial class FarmController
{
    // ── Choques (§6.1) ─────────────────────────────────────────────────
    public static readonly (string, string) _solidsKey = ("granja", "gente");
    // ── Choques (§6.1) ─────────────────────────────────────────────────
    public static readonly (string, string) _floorKey = ("granja", "huerta");
    /// <summary>La capa de tierra sobre arena o nieve (`PlotRules.soilRadius`).</summary>
    public const double SoilRadius = 0.6;
    /// <summary>La capa de tierra sobre arena o nieve (`PlotRules.soilRadius`).</summary>
    public const double SoilAmount = 0.12;
    /// <summary>
    /// Id de lo atrapado en la jaula para `FaunaBodies` (fuera de los
    /// corrales y de la fauna de granja).
    /// </summary>
    public const long _cageIdBase = 33554432;
    /// <summary>
    /// Lo que cabe entero en la jaula (la gallina) va echado con su cuerpo
    /// de esqueleto (`fauna_por_planeta.md` §6); lo grande, achicado con el
    /// dibujo simple.
    /// </summary>
    public const double _cageFits = 0.2;
    public const double _drawRange = 90.0;
    public const double _shadowRange = 40.0;
    public const long _stride = 32;
    // ── Herramientas en la mano (§4.1) ─────────────────────────────────
    public readonly DartList<Node> _toolNodes = new DartList<Node>();
    public readonly WorldGame Game;
    public readonly CoopController Coop;
    public readonly CampController Camp;
    /// <summary>Lo construido (las bases y sus piezas): lo da la construcción.</summary>
    public readonly System.Func<BuildState> Build;
    public readonly CampStore _store;
    /// <summary>La lluvia del clima (0..1) en un punto; la engancha la página.</summary>
    public System.Func<Vector3, double> RainAt;
    /// <summary>El aviso de lo que hace el clic con lo de la mano.</summary>
    public readonly ValueNotifier<string> Hint = new ValueNotifier<string>(null);
    /// <summary>
    /// El balde del agua por celdas (`water.md` §12.4), que también riega
    /// (§4.4). [bucketHint] dice qué hace el clic con el balde donde no hay
    /// huerta; [bucketEmptied] lo deja vacío en la mano tras regar. Los pone
    /// `world_page`.
    /// </summary>
    public System.Func<string> BucketHint;
    public System.Action BucketEmptied;
    public FarmState _state = new FarmState();
    private FarmAuthority _authorityLate;
    private bool _authorityLateSet;
    public FarmAuthority _authority
    {
        get
        {
            if (!_authorityLateSet) { _authorityLate = D.Also(new FarmAuthority(_state, Build), o1_ => { o1_.Beds = _bedsIn; }); _authorityLateSet = true; }
            return _authorityLate;
        }
        set { _authorityLate = value; _authorityLateSet = true; }
    }
    public FarmView _view;
    public FarmBodies _bodies;
    /// <summary>Cuerpos con esqueleto del ganado cercano (`fauna_por_planeta.md` §6).</summary>
    public FaunaBodies _skin;
    public FarmWild _wild;
    public FarmPens _pens;
    public readonly DartList<SleepDart> _darts = new DartList<SleepDart>();
    public bool _viewLoading = false;
    public bool _disposed = false;
    public long? _seed;
    public double _clock = 0.0;
    public double _saveAt = 0.0;
    public bool _dirty = false;
    public object _sessionSeen;
    public bool _gotWorld = false;
    /// <summary>Cargas de la regadera (del jugador).</summary>
    public long _can = PlotRules.CanCharges;
    /// <summary>Si este mundo es del jugador (`coop.md` §9).</summary>
    public WorldOwner _owner;
    // ── Cuadro ─────────────────────────────────────────────────────────
    public readonly Vector3 _pos = new Vector3(default(Vector3.CtorZero));
    // ── Cuadro ─────────────────────────────────────────────────────────
    public readonly Vector3 _prevPos = new Vector3(default(Vector3.CtorZero));
    public double _speed = 0.0;
    // ── Apuntar (§4.2) ─────────────────────────────────────────────────
    public double _aimT = 0.0;
    /// <summary>La celda apuntada: base y (i, j), o null.</summary>
    public (long Base, long I, long J)? _aimed;
    /// <summary>Esquina donde empezó el arrastre de la azada o la semilla.</summary>
    public (long Base, long I, long J)? _anchor;
    public Tool _dragTool;
    /// <summary>
    /// El brote o arbolito plantado que se riega con la regadera
    /// (`recursos.md` §5.16).
    /// </summary>
    public long? _aimSapling;
    // ── Corral (§6) ────────────────────────────────────────────────────
    public double _penT = 0.0;
    /// <summary>
    /// Los que te siguen y ya entraron a un corral quedan encerrados
    /// (§5.4 a): se gasta 1 de la comida.
    /// </summary>
    public readonly DartSet<long> _asked = new DartSet<long>();
    // ── Faenar en el corral (`fauna_por_planeta.md` §3) ────────────────
    public (long A, long Pen)? _butcher;
    public double _butcherT = 0.0;
    public bool _aimWater = false;
    /// <summary>
    /// Suma una capa de tierra en un punto del suelo (el pico, `picar.md`):
    /// la engancha `world_page`. true si se pudo.
    /// </summary>
    public System.Func<Vector3, bool> AddSoil;
    /// <summary>Poniendo tierra: el guardia de la huerta no la frena.</summary>
    public bool _addingSoil = false;
    /// <summary>
    /// La capa de arriba del suelo en una dirección (el pico: arena, nieve
    /// o la tierra sumada encima). La engancha `world_page`.
    /// </summary>
    public System.Func<Vector3, DigMaterial> GroundTop;
    /// <summary>
    /// Marco de cada celda (base, clave), calculado una vez: se pregunta
    /// el suelo en las **cuatro esquinas** (§4.2). El bancal y su borde se
    /// arman con ejes que van de esquina a esquina (x y z no unitarios, con
    /// la caída de la loma) y arriba siempre vertical: cada esquina queda a
    /// la altura del suelo (salvo la torcedura, que la faldilla tapa) y los
    /// postes y las plantas, derechos.
    /// </summary>
    public readonly DartMap<(long, long), (Vector3 At, bool Ground, Vector3 Up, Vector3 X, Vector3 Z)> _cells = new DartMap<(long, long), (Vector3 At, bool Ground, Vector3 Up, Vector3 X, Vector3 Z)>();
    /// <summary>Arrastrar la regadera moja cada cuadro nuevo que pisa (§4.4).</summary>
    public (long Base, long I, long J)? _lastWatered;
    public bool _canHeld = false;
    public readonly DartMap<AnimalKind, DartList<PartPose>> _caughtPoses = new DartMap<AnimalKind, DartList<PartPose>>();
    /// <summary>Lo atrapado en cada jaula, para el cuerpo de esqueleto.</summary>
    public readonly DartMap<long, FaunaInput> _caughtInputs = new DartMap<long, FaunaInput>();
    /// <summary>Tus compañeras (las engancha la página).</summary>
    public System.Func<CompanionParty> Party;
    /// <summary>
    /// La base de tu establo y cómo dejar cosas en su cofre (la
    /// construcción, `construccion.md` §9).
    /// </summary>
    public System.Func<BuildBase> StableBase;
    public System.Action<long, DartMap<string, long>> ToChest;
    public double _helpedUntil = -1.0;
    /// <summary>
    /// Vueltas trabajadas por compañera (semilla del genoma), para el
    /// vínculo: +1 cada 10.
    /// </summary>
    public readonly DartMap<long, long> _trips = new DartMap<long, long>();
    /// <summary>Agua para pescar cerca de cada base (null: no hay).</summary>
    public readonly DartMap<long, FishWater> _baseWater = new DartMap<long, FishWater>();
    /// <summary>
    /// El equipo del ave (la construcción): la compañera de carga afuera
    /// suma casillas a las alforjas (§9.2).
    /// </summary>
    public global::Worldloom.Features.Creatures.Domain.Gear Gear;
    /// <summary>Bloques rotos con el pico llevando afuera a una que mina.</summary>
    public long _dug = 0;
    /// <summary>
    /// La tarea de cada compañera (semilla del genoma → `HelperTask`); la
    /// de la gente va en el estado compartido.
    /// </summary>
    public readonly DartMap<long, string> _tasks = new DartMap<long, string>();
    /// <summary>
    /// Lo que va a hacer cada ayudante al llegar: `c:&lt;semilla&gt;` o
    /// `h:&lt;id&gt;` → tarea, base y celda (o corral).
    /// </summary>
    public readonly DartMap<string, (long Base, long? Cell, FarmJob Job, long? Pen)> _targets = new DartMap<string, (long Base, long? Cell, FarmJob Job, long? Pen)>();
    /// <summary>Las compañeras del establo que se ven (lo da la construcción).</summary>
    public System.Func<IEnumerable<(Vector3 At, Companion C)>> HelpersShown;
    public FarmHandsView _handsView;
    /// <summary>«¿Despedir?» pendiente (id de la persona); se olvida al alejarse.</summary>
    public long? _firing;
    // ── Fabricar en las estaciones (§9.7) ──────────────────────────────
    public FarmCrafting _crafting;
    /// <summary>
    /// Las estaciones con trabajo de una base (`estaciones.md` §4.1) y cómo
    /// mandarles `est_atender`. Las engancha la página con Recursos.
    /// </summary>
    public System.Func<long, IEnumerable<StationJob>> StationJobs;
    public System.Action<DartMap<string, object>> StationRequest;
    public double _remoteT = 0.0;
    /// <summary>
    /// El hacha que tiene la leñera [station] (null: ninguna). La engancha
    /// la página con Recursos.
    /// </summary>
    public System.Func<long, string> StationAxe;
    // ── La hierba sobre lo arado (§4.2) ────────────────────────────────
    public System.Func<Vector3, bool> _grassPrev;
    private System.Func<Vector3, bool> _grassHookLate;
    private bool _grassHookLateSet;
    public System.Func<Vector3, bool> _grassHook
    {
        get
        {
            if (!_grassHookLateSet) { _grassHookLate = _grassHidden; _grassHookLateSet = true; }
            return _grassHookLate;
        }
        set { _grassHookLate = value; _grassHookLateSet = true; }
    }
    public long _grassKey = -1;
    // ── Lluvia (§4.4) ──────────────────────────────────────────────────
    public double _rainT = 0.0;
    // ── Dibujo (§11) ───────────────────────────────────────────────────
    public long _shownRev = -1;
    public double _syncT = 0.0;
    /// <summary>Lo que se muestra: clave → nacimiento (reloj de la vista).</summary>
    public readonly DartMap<object, double> _shown = new DartMap<object, double>();
    /// <summary>
    /// Las cápsulas del borde de la huerta de las bases a ≤ 60 u (§4.7),
    /// rearmadas cuando cambia la huerta.
    /// </summary>
    public long _borderRev = -1;
    public readonly DartSet<long> _borderBases = new DartSet<long>();

    public FarmController(WorldGame game, CoopController coop, CampController camp, System.Func<BuildState> build, CampStore store = null)
    {
        this.Game = game;
        this.Coop = coop;
        this.Camp = camp;
        this.Build = build;
        this._store = store ?? new CampStore();
        Camp.FrameHooks.Add(_frame);
        Camp.FrameHookNames[_frame] = "granja";
        System.Func<ItemStack, bool> use = Camp.OnUse;
        System.Action up = Camp.OnUseUp;
        System.Func<bool> cancel = Camp.OnCancel;
        System.Func<Vector3, bool> swing = Camp.OnSwingImpact;
        var o2_ = Camp;
        o2_.OnSwingImpact = ((Vector3 at) => HitAt(at) || ((swing is { } t3_ ? t3_(at) : default(bool?)) ?? false));
        o2_.OnUse = ((ItemStack hand) => _onUse(hand) || ((use is { } t4_ ? t4_(hand) : default(bool?)) ?? false));
        o2_.OnUseUp = (() =>
        {
            _onUseUp();
            if (up is { } t5_) t5_();
        });
        o2_.OnCancel = (() => _onCancel() || ((cancel is { } t6_ ? t6_() : default(bool?)) ?? false));
        o2_.OfferSources.Add(_offers);
        _owner = new WorldOwner(Coop.Gate, () =>
        {
            if (_dirty)
            {
                _saveWorld();
            }
        });
        System.Action<long, DartMap<string, object>> previous = Coop.OnGame;
        Coop.OnGame = (long from, DartMap<string, object> data) =>
        {
            if (!_onGame(from, data))
            {
                if (previous is { } t7_) t7_(from, data);
            }
        };
        _loadPlayer();
        _addTools();
    }

    /// <summary>
    /// La azada y la regadera se ven en la mano, como el pico: en la del
    /// viajero (3.ª persona, del codo) y en la vista (1.ª persona). Se
    /// blanden solo si el clic no fue de la granja (fuera de una base).
    /// </summary>
    public void _addTools()
    {
        var mat = new PhysicallyBasedMaterial();
        mat.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        mat.RoughnessFactor = 0.9;
        foreach (var it8_ in DartList<(string, MeshArrays, bool)>.Of(new (string, MeshArrays, bool)[]
        {
            (FarmItems.Azada, FarmToolMeshes.Hoe(), true),
            (FarmItems.Regadera, FarmToolMeshes.WateringCan(), false),
            (ToolTiers.AzadaCobre, FarmToolMeshes.Hoe(ToolTiers.AzadaCobre), true),
            (ToolTiers.AzadaHierro, FarmToolMeshes.Hoe(ToolTiers.AzadaHierro), true),
            (ToolTiers.RegaderaCobre, FarmToolMeshes.WateringCan(ToolTiers.RegaderaCobre), false),
            (ToolTiers.RegaderaHierro, FarmToolMeshes.WateringCan(ToolTiers.RegaderaHierro), false),
        }))
        {
            var id = it8_.Item1;
            var mesh = it8_.Item2;
            bool overhead = it8_.Item3;
            var geo = _geo(mesh);
            var inHand = new Node(name: id, mesh: new Mesh(geo, mat));
            inHand.ShadowCastingMode = ShadowCastingMode.Off;
            inHand.Position = Vector3.Create(0.0, -0.044, 0.0);
            inHand.Visible = false;
            Game.Traveler.Elbows[0].Add(inHand);
            var view = new Node(name: $"{id}-vista", mesh: new Mesh(geo, mat));
            view.ShadowCastingMode = ShadowCastingMode.Off;
            view.Layers = RenderLayers.Clouds;
            view.Scale = Vector3.All(TravelerBody.Scale);
            _toolNodes.Add(inHand);
            Camp.SwingTools[id] = new SwingTool(inHand: inHand, firstPerson: view, impact: (Vector3 _1, Vector3 _2) => false, overhead: overhead);
        }
    }

    public static MeshGeometry _geo(MeshArrays m)
    {
        return MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), bounds: m.Bounds, retainCpuData: false);
    }

    /// <summary>Cargas y cuadro de la regadera en la mano (§2.1 de progresión).</summary>
    public long _canMax
    {
        get => ToolTiers.CanCharges((Camp.InHand is { } t9_ ? t9_.Id : default(string)));
    }

    public DartList<(long, long)> _canSquare((long, long) c)
    {
        return ToolTiers.Square(c, ToolTiers.CanSide((Camp.InHand is { } t10_ ? t10_.Id : default(string))));
    }

    /// <summary>El rectángulo de la azada en la mano (su tier pone el lado máximo).</summary>
    public DartList<(long, long)> _hoeRect((long, long) a, (long, long) b)
    {
        return (D.Eq(a, b)) ? ToolTiers.HoeStamp((Camp.InHand is { } t11_ ? t11_.Id : default(string)), a) : PlotRules.Rect(a, b, max: ToolTiers.HoeRectMax((Camp.InHand is { } t12_ ? t12_.Id : default(string))));
    }

    public FarmState State
    {
        get => _state;
    }

    public string _me
    {
        get => $"{((Coop.Session is { } t13_ ? ((long?)t13_.LocalId) : default(long?)) ?? 0)}";
    }

    public bool _authorityHere
    {
        get => (Coop.Session is null) || Coop.Session.IsHost;
    }

    public double _age
    {
        get => Camp.WorldAge;
    }

    // ── Guardado ───────────────────────────────────────────────────────
    public void _loadPlayer()
    {
        var d = _store.ReadJson(DartList<string>.Of(new string[] { "jugador_granja.json" }));
        _trips.Clear();
        foreach (var e in ((D.AsMap<object, object>((d is { } t14_ ? t14_["vueltas"] : default(object)))) ?? new DartMap<object, object>()).Entries)
        {
            long? k = DartInt.TryParse($"{D.S(e.Key)}");
            if ((k is not null) && (D.IsNum(e.Value)))
            {
                _trips[k.Value] = D.Whole(e.Value);
            }
        }
        _tasks.Clear();
        foreach (var e in ((D.AsMap<object, object>((d is { } t15_ ? t15_["tareas"] : default(object)))) ?? new DartMap<object, object>()).Entries)
        {
            long? k = DartInt.TryParse($"{D.S(e.Key)}");
            if ((k is not null) && (e.Value is string))
            {
                _tasks[k.Value] = (string)e.Value;
            }
        }
        _can = D.Clamp((D.WholeOrNull((d is { } t17_ ? t17_["regadera"] : default(object))) ?? PlotRules.CanCharges), 0L, ToolTiers.CanCharges(ToolTiers.RegaderaHierro));
    }

    public void _savePlayer()
    {
        _store.WriteJson(DartList<string>.Of(new string[] { "jugador_granja.json" }), D.Build(new DartMap<string, object>(), l18_ =>
        {
            l18_["v"] = 1L;
            l18_["regadera"] = _can;
            l18_["vueltas"] = D.Build(new DartMap<string, long>(), l19_ =>
            {
                foreach (var e in _trips.Entries)
                {
                    l19_[$"{D.L(e.Key)}"] = D.L(e.Value);
                }
            });
            if (_tasks.IsNotEmpty)
            {
                l18_["tareas"] = D.Build(new DartMap<string, string>(), l20_ =>
                {
                    foreach (var e in _tasks.Entries)
                    {
                        l20_[$"{D.L(e.Key)}"] = ((string)(object)e.Value);
                    }
                });
            }
        }));
    }

    public void _saveWorld()
    {
        _dirty = false;
        long? seed = _seed;
        if ((seed is null) || (!_authorityHere) || (!_owner.Mine))
        {
            return;
        }
        _store.WriteJson(DartList<string>.Of(new string[] { "mundos", $"{seed.Value}", "granja.json" }), _state.ToJson());
    }

    public void _load(long seed)
    {
        if ((_seed is not null) && _dirty)
        {
            _saveWorld();
        }
        _seed = seed;
        _owner.Loaded(seed);
        _resetState();
        var d = _store.ReadJson(DartList<string>.Of(new string[] { "mundos", $"{seed}", "granja.json" }));
        if ((d is not null) && _owner.Mine && (Coop.Session is null))
        {
            _state.LoadJson(d);
        }
        _cells.Clear();
        _pens = new FarmPens(Game.FlightWorld);
        _wild = new FarmWild(seed, Game.FlightWorld, alive: (long id) => _state.Alive(id, _age), nearBase: (Vector3 at) => Build().BaseAt(at, extra: 8.0) is not null);
    }

    public void _resetState()
    {
        if (_crafting is { } t21_) t21_.Crew.Clear();
        foreach (var k in _shown.Keys.ToList())
        {
            if (_view is { } t22_) t22_.Remove(k);
        }
        _shown.Clear();
        _state = new FarmState();
        var o23_ = new FarmAuthority(_state, Build);
        o23_.Beds = _bedsIn;
        _authority = o23_;
        _shownRev = -1L;
    }

    public void Dispose()
    {
        _disposed = true;
        if (_dirty)
        {
            _saveWorld();
        }
        _owner.Dispose();
        Camp.FrameHooks.Remove(_frame);
        Game.FlightWorld.Obstacles.Remove(_solidsKey);
        Game.FlightWorld.Floors.Remove(_floorKey);
        foreach (long id in _borderBases)
        {
            Game.FlightWorld.Obstacles.Remove(("granja", "borde", id));
        }
        Camp.OfferSources.Remove(_offers);
        if (_view is { } t24_) t24_.Dispose();
        if (_bodies is { } t25_) t25_.Dispose();
        if (_skin is { } t26_) t26_.Dispose();
        if (_handsView is { } t27_) t27_.Dispose();
        if (_crafting is { } t28_) t28_.Dispose();
        foreach ((string Id, ToolKind Kind, long Tier) t in ToolTiers.All)
        {
            if ((t.Kind == ToolKind.Hoe) || (t.Kind == ToolKind.Can))
            {
                Camp.SwingTools.Remove(t.Id);
            }
        }
        foreach (var n in _toolNodes)
        {
            if (n.Parent is { } t29_) t29_.Remove(n);
        }
        var g = Game.GrassTiles;
        if ((g is not null) && D.Identical(g.HiddenAt, _grassHook))
        {
            g.HiddenAt = _grassPrev;
            g.RefreshHidden();
        }
        Hint.Dispose();
    }

    public void _frame(double dt)
    {
        dt = Game.Held(dt);
        long? seed = Game.PlanetSeed;
        if (seed is null)
        {
            return;
        }
        if ((_view is null) && (!_viewLoading))
        {
            _viewLoading = true;
            FarmView.Create(Game.Scene, shareLook: Game.ShareSceneryLook).Then((FarmView v) =>
            {
                if (_disposed)
                {
                    v.Dispose();
                }
                else
                {
                    _view = v;
                    _shownRev = -1L;
                }
            });
        }
        _bodies ??= new FarmBodies(Game.Scene);
        if (seed.Value != _seed)
        {
            _load(seed.Value);
        }
        _clock += dt;
        _watchSession();
        _prevPos.SetFrom(_pos);
        _pos.SetFrom(Game.LocalState.Rider.Position);
        if (dt > 0L)
        {
            double v = System.Math.Min(_prevPos.DistanceTo(_pos) / dt, 50.0);
            _speed += (v - _speed) * (1L - System.Math.Exp((-8L) * dt));
        }
        bool mounted = Game.LocalState.Mounted;
        if (_wild is not null) _wild.Behind ??= Game.BehindRock;
        if (_wild is { } t30_) t30_.Update(dt, _pos, _speed, mounted ? (string)(null) : (string)((Camp.InHand is { } t31_ ? t31_.Id : default(string))), Camp.NightFactor);
        SubLaps.Mark("granja:animales");
        _updateDarts(dt);
        _hookBuild();
        if (_pens is { } t32_) t32_.Update(dt, _state, Build(), _pos, Camp.NightFactor);
        _stepButcher(dt);
        _updateSolids();
        _syncBorderSolids();
        _penT -= dt;
        if (_penT <= 0L)
        {
            _penT = 0.25;
            _lureIntoPens();
            _updateCarrier();
            foreach (long id in (_wild is { } t33_ ? t33_.Snapped : default(DartList<long>)) ?? new DartList<long>())
            {
                Camp.Say("Se soltó el lazo");
                _asked.Remove(id);
            }
            if (_authorityHere)
            {
                var c = _authority.Cleanup(_age);
                if (c is not null)
                {
                    _broadcast(DartList<DartMap<string, object>>.Of(new DartMap<string, object>[] { c }));
                }
            }
        }
        _aimT -= dt;
        if (_aimT <= 0L)
        {
            _aimT = (double)1L / 30L;
            _aim();
        }
        _updateCanDrag();
        _updateRain(dt);
        _updateHelpers();
        _updateHands(dt);
        _updateCrafting(dt);
        if (_view is { } t34_) t34_.Update(dt);
        _sync(dt);
        _hookGrass();
        SubLaps.Mark("granja:resto");
        _drawBodies(dt);
        SubLaps.Mark("granja:cuerpos");
        if (_dirty && _authorityHere && _clock - _saveAt > 20L)
        {
            _saveAt = _clock;
            _saveWorld();
        }
    }

    public Vector3 _cameraForward()
    {
        var m = Game.CameraNode.GlobalTransform;
        var o35_ = Vector3.Create(m[8L], m[9L], m[10L]);
        o35_.Normalize();
        return o35_;
    }

    /// <summary>El punto del suelo en el centro de la pantalla (≤ 8 u), y si es agua.</summary>
    public (Vector3 At, bool Water)? _rayGround()
    {
        var eye = Game.CameraPosition;
        var dir = _cameraForward();
        var w = Game.FlightWorld;
        double t = 0.0;
        for (long k = 0; k < 120 && t < 8L; k++)
        {
            var p = eye + (dir * t);
            var d = p.Normalized();
            double alt = p.Length - w.SurfaceRadius(d);
            if (alt < 0.01)
            {
                return (At: d * w.SurfaceRadius(d), Water: w.IsWater(d));
            }
            t += D.Clamp((double)(alt * 0.6), 0.02, 0.6);
        }
        return null;
    }

    public Tool _tool
    {
        get
        {
            var id = (Camp.InHand is { } t36_ ? t36_.Id : default(string));
            if (id is null)
            {
                return null;
            }
            if (ToolTiers.IsKind(id, ToolKind.Hoe))
            {
                return Tool.Hoe;
            }
            if (ToolTiers.IsKind(id, ToolKind.Can))
            {
                return Tool.Can;
            }
            if (id == LiquidItems.BaldeAgua)
            {
                return Tool.Bucket;
            }
            if (Plants.OfSeed(id) is not null)
            {
                return Tool.Seed;
            }
            return null;
        }
    }

    public void _aim()
    {
        // Faenando, el aviso es el avance (no lo pisa la mira).
        if (_butcher is not null)
        {
            return;
        }
        _aimed = null;
        _aimWater = false;
        _aimSapling = null;
        if ((!Camp.FreeOnFoot) || Game.LocalState.Mounted)
        {
            _setHint(_isBucket ? (string)((BucketHint is { } t37_ ? t37_() : default(string))) : (string)(null));
            if (_view is { } t38_) t38_.ShowCells(new DartList<(Vector3 At, bool Ok, Vector3 Up, Vector3 X, Vector3 Z)>(), 0L);
            _anchor = null;
            return;
        }
        var tool = _tool;
        var handId = (Camp.InHand is { } t39_ ? t39_.Id : default(string));
        // Sin nada de la huerta en la mano ni una base al alcance, no hay qué
        // apuntar: el rayo cuesta hasta 5 ms mirando a lo lejos
        // (`rendimiento.md` §10.14).
        if ((tool is null) && (_anchor is null) && ((handId is null) || (!_farmHand(handId))) && (Build().BaseAt(_pos) is null) && (Build().BaseAt(_pos + (_cameraForward() * PlotRules.Reach)) is null))
        {
            _setHint(null);
            if (_view is { } t40_) t40_.ShowCells(new DartList<(Vector3 At, bool Ok, Vector3 Up, Vector3 X, Vector3 Z)>(), 0L);
            return;
        }
        (Vector3 At, bool Water)? hit = _rayGround();
        if ((tool is null) && (handId is not null) && _aimHand(handId, hit))
        {
            return;
        }
        // Un árbol plantado que aún crece, mirado con la regadera (§5.16).
        if ((tool == Tool.Can) && (hit is not null) && (!hit.Value.Water))
        {
            var t = Camp.SaplingAt(hit.Value.At, _pos, PlotRules.Reach);
            if (t is not null)
            {
                _aimSapling = t.Id;
                _setHint((_can > 0) ? (string)(($"Clic  Regar {((t.Stage(Camp.WorldAge) == TreeStage.Sprout) ? "brote" : "arbolito")}" + $"  ·  {System.Math.Min(_can, _canMax)}/{_canMax}")) : (string)(null));
                if (_view is { } t41_) t41_.ShowCells(new DartList<(Vector3 At, bool Ok, Vector3 Up, Vector3 X, Vector3 Z)>(), 0L);
                return;
            }
        }
        if ((hit is null) || hit.Value.At.DistanceTo(_pos) > PlotRules.Reach)
        {
            _setHint(_isBucket ? (string)((BucketHint is { } t42_ ? t42_() : default(string))) : (string)(null));
            if (_view is { } t43_) t43_.ShowCells(new DartList<(Vector3 At, bool Ok, Vector3 Up, Vector3 X, Vector3 Z)>(), 0L);
            return;
        }
        if (hit.Value.Water && (tool == Tool.Bucket))
        {
            _setHint((BucketHint is { } t44_ ? t44_() : default(string)));
            if (_view is { } t45_) t45_.ShowCells(new DartList<(Vector3 At, bool Ok, Vector3 Up, Vector3 X, Vector3 Z)>(), 0L);
            return;
        }
        if (hit.Value.Water)
        {
            _aimWater = hit.Value.At.DistanceTo(_pos) < PlotRules.RefillReach;
            _setHint(((tool == Tool.Can) && _aimWater && _can < _canMax) ? (string)("Clic  Llenar la regadera") : (string)(null));
            if (_view is { } t46_) t46_.ShowCells(new DartList<(Vector3 At, bool Ok, Vector3 Up, Vector3 X, Vector3 Z)>(), 0L);
            return;
        }
        var b = Build();
        var @base = b.BaseAt(hit.Value.At);
        if (@base is null)
        {
            _setHint((tool == Tool.Bucket) ? (string)((BucketHint is { } t47_ ? t47_() : default(string))) : (string)(null));
            if (_view is { } t48_) t48_.ShowCells(new DartList<(Vector3 At, bool Ok, Vector3 Up, Vector3 X, Vector3 Z)>(), 0L);
            return;
        }
        (double H, double X, double Z) l = @base.Frame.ToLocal(hit.Value.At);
        var (i, j) = PlotRules.CellOf(l.X, l.Z);
        _aimed = (Base: @base.Id, I: i, J: j);
        var plot = _state.Plot(@base.Id, i, j);
        var def = (plot is { } t49_ ? t49_.Def : default(PlantDef));
        // Madura: se cosecha con lo que sea en la mano (§4.6).
        if ((plot is not null) && (def is not null) && plot.Ripe(_age) && (_anchor is null))
        {
            _setHint($"Clic o E  Cosechar {DartString.ToLowerCase(def.Name)}");
            _showCells(DartList<(long, long)>.Of(new (long, long)[] { (i, j) }), @base, (long k) => true);
            return;
        }
        switch (tool)
        {
            case var c50_ when c50_ == Tool.Hoe:
                DartList<(long, long)> cells = ((_anchor is not null) && (_anchor.Value.Base == @base.Id)) ? _hoeRect((_anchor.Value.I, _anchor.Value.J), (i, j)) : ToolTiers.HoeStamp((Camp.InHand is { } t51_ ? t51_.Id : default(string)), (i, j));
                var ok = _tillable(@base, cells);
                long n = ok.Values.Where((bool v) => v).Length;
                long room = PlotRules.MaxPerBase - _state.TilledIn(@base.Id);
                bool single = _anchor is null;
                if (single && (plot is not null))
                {
                    _setHint((plot.Plant is null) ? "Arado  ·  Clic derecho  Volver a pasto" : $"{def.Name}  {D.Round((plot.Growth(_age) * 100L))} %");
                }
                else if (room <= 0)
                {
                    _setHint("La huerta está llena");
                }
                else if (single && _state.MarksOf(@base.Id).Contains(PlotRules.Key(i, j)))
                {
                    _setHint("Estaca  ·  Clic  Arar  ·  Shift + clic derecho  Quitar");
                }
                else if (single)
                {
                    // Clic derecho aplana (`picar.md` §1.1); la estaca, con Mayús.
                    _setHint((n > 0) ? "Clic  Arar  ·  Clic derecho  Aplanar  ·  Shift + clic derecho  Estaca" : $"{_tillProblem(@base, i, j)}  ·  Clic derecho  Aplanar");
                }
                else
                {
                    _setHint(($"Suelta  Arar {System.Math.Min(n, room)} " + $"{((n == 1) ? "celda" : "celdas")}"));
                }
                _showCells(cells, @base, (long k) => ok.Get(k) ?? false);
                break;
            case var c52_ when c52_ == Tool.Seed:
                var seedId = Camp.InHand.Id;
                var p = Plants.OfSeed(seedId);
                DartList<(long, long)> cells2 = ((_anchor is not null) && (_anchor.Value.Base == @base.Id)) ? PlotRules.Rect((_anchor.Value.I, _anchor.Value.J), (i, j)) : DartList<(long, long)>.Of(new (long, long)[] { (i, j) });
                bool empty((long, long) c)
                {
                    var q = _state.Plot(@base.Id, c.Item1, c.Item2);
                    return (q is not null) && (q.Plant is null);
                }
                long n2 = System.Math.Min(cells2.Where(empty).Length, Camp.Inventory.Count(seedId));
                if ((plot is null) && (_anchor is null))
                {
                    _setHint("Primero ara con la azada");
                }
                else if ((plot is not null) && (plot.Plant is not null) && (_anchor is null))
                {
                    long inSack = _state.SackOf(@base.Id).Get(seedId) ?? 0;
                    _setHint(($"{def.Name}  {D.Round((plot.Growth(_age) * 100L))} %" + $"{(plot.WetAt(_age) ? "  (regada)" : "")}" + $"  ·  Clic  Al saco ×{HelperJobs.SackPut} (hay {inSack})"));
                }
                else
                {
                    _setHint((n2 > 0) ? ($"{((_anchor is null) ? "Clic" : "Suelta")}  Sembrar " + $"{DartString.ToLowerCase(p.Name)}{((n2 > 1) ? $" ×{n2}" : "")}") : "Sin lugar arado y vacío");
                }
                _showCells(cells2, @base, (long k) =>
                {
                    var (ci, cj) = PlotRules.Unkey(k);
                    return empty((ci, cj));
                });
                break;
            case var c53_ when c53_ == Tool.Bucket:
                // Lleno sobre la huerta: la riega de una vez (§4.4); si no, el
                // balde dice qué hace (vaciarlo aquí).
                var plots2 = _state.PlotsOf(@base.Id);
                var wet = D.Build(new DartList<(long, long)>(), l54_ =>
                {
                    foreach ((long, long) c in PlotRules.BucketSquare((i, j)))
                    {
                        if (plots2.ContainsKey(PlotRules.Key(c.Item1, c.Item2)))
                        {
                            l54_.Add(c);
                        }
                    }
                });
                _setHint(wet.IsEmpty ? (BucketHint is { } t55_ ? t55_() : default(string)) : "Clic  Regar la huerta con el balde");
                _showCells(wet, @base, (long k) => true);
                break;
            case var c56_ when c56_ == Tool.Can:
                var sq = _canSquare((i, j));
                bool any = sq.Any(((long, long) c) => _state.Plot(@base.Id, c.Item1, c.Item2) is not null);
                // Solo la acción posible, con su tecla (`ui.md` R11).
                _setHint((_can > 0 && any) ? (string)($"Clic  Regar  ·  {System.Math.Min(_can, _canMax)}/{_canMax}") : (string)(null));
                // Solo se marcan las celdas aradas del cuadro: sobre el pasto
                // salían placas naranjas que se leían como cuadros beige (§4.4).
                var plots = _state.PlotsOf(@base.Id);
                _showCells(D.Build(new DartList<(long, long)>(), l57_ =>
                {
                    foreach ((long, long) c in sq)
                    {
                        if (plots.ContainsKey(PlotRules.Key(c.Item1, c.Item2)))
                        {
                            l57_.Add(c);
                        }
                    }
                }), @base, (long k) => _can > 0);
                break;
            case null:
                // Tierra en la mano sobre arena o nieve: se pone con clic (§4.2).
                string why = ((handId == DigItems.Tierra) && (plot is null)) ? (string)(_groundProblem(@base, i, j)) : (string)(null);
                if (why is not null)
                {
                    // Parado encima: en rojo y avisado antes del clic.
                    bool onIt = _onCell(@base, i, j);
                    _setHint(onIt ? "Hazte a un lado para poner la tierra" : "Clic  Poner tierra para arar aquí");
                    _showCells(DartList<(long, long)>.Of(new (long, long)[] { (i, j) }), @base, (long k) => !onIt);
                }
                else
                {
                    _setHint(_followHint());
                    if (_view is { } t58_) t58_.ShowCells(new DartList<(Vector3 At, bool Ok, Vector3 Up, Vector3 X, Vector3 Z)>(), 0L);
                }
                break;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>
    /// Avisos de lo que no es de la huerta: dardo, jaula, animal cargado o
    /// comida que atrae. true si ya puso el aviso.
    /// Lo que se apunta sin ser herramienta de la huerta ([_aimHand]).
    /// </summary>
    public static bool _farmHand(string id)
    {
        return (id == FarmItems.Dardo) || (id == FarmItems.Jaula) || (id == LiquidItems.Balde) || (FarmAnimals.OfItem(id) is not null);
    }

    public bool _aimHand(string id, (Vector3 At, bool Water)? hit)
    {
        if (id == FarmItems.Dardo)
        {
            _setHint($"Clic  Lanzar dardo de sueño  ·  {Camp.Inventory.Count(id)}");
        }
        else if (id == FarmItems.Jaula)
        {
            _setHint((_cageSpot(hit) is not null) ? (string)("Clic  Armar la jaula") : (string)(null));
        }
        else if (FarmAnimals.OfItem(id) is not null)
        {
            _setHint(_releaseHint());
        }
        else if (id == LiquidItems.Balde)
        {
            // El balde vacío: qué hace el clic lo sabe el agua (`water.md` §12.4).
            _setHint((BucketHint is { } t59_ ? t59_() : default(string)));
        }
        else
        {
            return false;
        }
        if (_view is { } t60_) t60_.ShowCells(new DartList<(Vector3 At, bool Ok, Vector3 Up, Vector3 X, Vector3 Z)>(), 0L);
        return true;
    }

    public string _followHint()
    {
        long n = (_wild is { } t61_ ? ((long?)t61_.Followers.Length) : default(long?)) ?? 0;
        if (n == 0)
        {
            return null;
        }
        return (n == 1) ? "Te sigue: llévala a un corral" : $"Te siguen {n}: llévalos a un corral";
    }

    /// <summary>Dónde armar la jaula (suelo firme cerca), o null.</summary>
    public Vector3 _cageSpot((Vector3 At, bool Water)? hit)
    {
        if ((hit is null) || hit.Value.Water)
        {
            return null;
        }
        if (hit.Value.At.DistanceTo(_pos) > CageRules.PlaceReach)
        {
            return null;
        }
        return hit.Value.At;
    }

    public string _releaseHint()
    {
        var pen = _penHere();
        if (pen is null)
        {
            return "Suéltalo dentro de un corral";
        }
        if ((_state.Pens[pen.Id] is { } t62_ ? ((bool?)t62_.Full) : default(bool?)) ?? false)
        {
            return "Este corral está lleno";
        }
        return "Clic  Soltar en el corral";
    }

    /// <summary>
    /// Los avisos de la construcción que tocan la granja (§16 de
    /// `construccion.md`). El estado de la construcción se rehace al
    /// cambiar de mundo: se enganchan cada cuadro.
    /// </summary>
    public void _hookBuild()
    {
        var o63_ = Build();
        o63_.PlaceGuard = _placeGuard;
        o63_.DismantleGuard = _dismantleGuard;
    }

    public string _placeGuard(long @base, PieceDef def, double x, double z)
    {
        return FarmGuards.Place(_state, Build(), @base, def, x, z);
    }

    public string _dismantleGuard(PieceRecord p)
    {
        return FarmGuards.Dismantle(_state, p);
    }

    /// <summary>El corral en el que estás (o en su tranquera), o null.</summary>
    public PieceRecord _penHere(Vector3 at = null)
    {
        var p = at ?? _pos;
        var b = Build();
        var @base = b.BaseAt(p, extra: 1.0);
        if (@base is null)
        {
            return null;
        }
        (double H, double X, double Z) l = @base.Frame.ToLocal(p);
        foreach (var pen in PenRules.Of(b, @base.Id))
        {
            (double X, double Z) q = PenRules.ToPen(pen, l.X, l.Z);
            if (System.Math.Abs(q.X) < PenRules.EnterReach && System.Math.Abs(q.Z) < PenRules.EnterReach)
            {
                return pen;
            }
        }
        return null;
    }

    public void _release(string item)
    {
        var sp = FarmAnimals.OfItem(item);
        var pen = _penHere();
        if (sp is null)
        {
            return;
        }
        if (pen is null)
        {
            Camp.Say("Suéltalo dentro de un corral");
            return;
        }
        if ((_state.Pens[pen.Id] is { } t64_ ? ((bool?)t64_.Full) : default(bool?)) ?? false)
        {
            Camp.Say($"Este corral está lleno ({PenRules.Capacity})");
            return;
        }
        _request(new DartMap<string, object> { { "k", "soltar" }, { "pen", pen.Id }, { "sp", sp.Id } });
    }

    public string _fedText(DartMap<string, object> c)
    {
        var a = _state.PenAnimals(D.Whole(c["pen"]))[D.Whole(c["a"])];
        if (a is null)
        {
            return "";
        }
        return a.Adult(_age) ? "¡Corazones! Dale de comer a otro de su especie" : "La cría crece más rápido";
    }

    /// <summary>El animal del corral [pen] más cercano que quiere [food], o null.</summary>
    public PenBody _feedTarget(long pen, string food)
    {
        PenBody best = default;
        double bd = DartDouble.Infinity;
        foreach (var b in (_pens is { } t66_ && t66_.Bodies[pen] is { } t65_ ? t65_.Values : default(IEnumerable<PenBody>)) ?? new DartList<PenBody>())
        {
            if (b.Leaving || (!b.Animal.Wants(food, _age)))
            {
                continue;
            }
            double d = b.At.DistanceTo(_pos);
            if (d < bd)
            {
                bd = d;
                best = b;
            }
        }
        return best;
    }

    public void _lureIntoPens()
    {
        var w = _wild;
        var hand = (Camp.InHand is { } t67_ ? t67_.Id : default(string));
        if (w is null)
        {
            return;
        }
        var b = Build();
        foreach (var l in w.Followers.ToList())
        {
            // Atado, entra con el lazo; si no, con la comida en la mano.
            string food = l.Tied ? FarmItems.Lazo : hand;
            if (food is null)
            {
                continue;
            }
            long id = l.Agent.Id;
            if (_asked.Contains(id))
            {
                continue;
            }
            var at = l.Agent.Position;
            var @base = b.BaseAt(at);
            if (@base is null)
            {
                continue;
            }
            (double H, double X, double Z) loc = @base.Frame.ToLocal(at);
            foreach (var pen in PenRules.Of(b, @base.Id))
            {
                (double X, double Z) q = PenRules.ToPen(pen, loc.X, loc.Z);
                if (!PenRules.Inside(q.X, q.Z))
                {
                    continue;
                }
                if ((_state.Pens[pen.Id] is { } t68_ ? ((bool?)t68_.Full) : default(bool?)) ?? false)
                {
                    break;
                }
                _asked.Add(id);
                _request(new DartMap<string, object>
                {
                    { "k", "encerrar" },
                    { "pen", pen.Id },
                    { "i", id },
                    { "sp", l.Species.Id },
                    { "f", food },
                });
                break;
            }
        }
    }

    public IEnumerable<InteractOffer> _penOffers()
    {
        var pens = _pens;
        if (pens is null)
        {
            yield break;
        }
        var hand = (Camp.InHand is { } t69_ ? t69_.Id : default(string));
        bool carrying = (hand is not null) && (FarmAnimals.OfItem(hand) is not null);
        if (carrying)
        {
            var pen2 = _penHere();
            if (pen2 is null)
            {
                yield break;
            }
            var base2 = Build().Bases[pen2.Base];
            if (base2 is null)
            {
                yield break;
            }
            var at = base2.Frame.ToWorld(pen2.X, pen2.Z, pen2.H);
            var sp = FarmAnimals.OfItem(hand);
            yield return new InteractOffer(key: $"granja-corral:{pen2.Id}", point: at + (at.Normalized() * 0.1), radius: PenRules.Half, reach: 1.0, label: $"E  Soltar {DartString.ToLowerCase(sp.Name)}", name: "Corral", act: () =>
            {
                _release(hand);
                return true;
            });
            yield break;
        }
        // Dar de comer (§7): con su comida en la mano, dentro del corral.
        PieceRecord here = (hand is null) ? (PieceRecord)(null) : (PieceRecord)(_penHere());
        if (here is not null)
        {
            var feed = _feedTarget(here.Id, hand);
            if (feed is not null)
            {
                var sp = feed.Animal.Species;
                bool baby = !feed.Animal.Adult(_age);
                yield return new InteractOffer(key: $"granja-comida:{here.Id}", point: feed.At + (feed.At.Normalized() * (sp.Def.Length * 0.3)), radius: PenRules.Half, reach: 1.0, label: ($"E  Dar de comer a {(baby ? "la cría de " : "")}" + $"{DartString.ToLowerCase(sp.Name)}"), name: sp.Name, act: () =>
                {
                    _request(new DartMap<string, object>
                    {
                        { "k", "alimentar" },
                        { "pen", here.Id },
                        { "a", feed.Animal.Id },
                        { "f", hand },
                    });
                    return true;
                });
                yield break;
            }
        }
        // Recoger lo listo (§8): huevos, lana, leche y trufas.
        var pen = here ?? _penHere();
        BuildBase @base = (pen is null) ? (BuildBase)(null) : (BuildBase)(Build().Bases[pen.Base]);
        if ((pen is not null) && (@base is not null))
        {
            var loot = ProductRules.Of(_state.PenAnimals(pen.Id).Values, _age);
            if (loot.IsNotEmpty)
            {
                long n = loot.Values.Fold(0L, (long a, long b) => a + b);
                var at = @base.Frame.ToWorld(pen.X, pen.Z, pen.H);
                var what = loot.Keys.Map((System.Func<string, string>)((string k) => DartString.ToLowerCase(Items.Of(k).Name)));
                yield return new InteractOffer(key: $"granja-recoger:{pen.Id}", point: at + (at.Normalized() * 0.1), radius: PenRules.Half, reach: 1.0, label: $"E  Recoger ({n}): {what.Join(", ")}", name: "Corral", act: () =>
                {
                    _request(new DartMap<string, object> { { "k", "recoger" }, { "pen", pen.Id } });
                    return true;
                });
            }
        }
        // Cargar uno del corral a la mano (para llevarlo a otro, §6).
        foreach (var m in pens.Bodies.Entries)
        {
            foreach (var b in ((DartMap<long, PenBody>)(object)m.Value).Values)
            {
                if (b.Leaving || b.At.DistanceTo(_pos) > 2L)
                {
                    continue;
                }
                var sp = b.Animal.Species;
                long pen2 = D.L(m.Key);
                long id = b.Animal.Id;
                yield return new InteractOffer(key: $"granja-encerrado:{id}", point: b.At + (b.At.Normalized() * (sp.Def.Length * 0.3)), radius: sp.Def.Length * 0.4, reach: 0.8, label: b.Animal.Adult(_age) ? $"E  Cargar {DartString.ToLowerCase(sp.Name)}  ·  Mantén F  Faenar" : $"E  Cargar {DartString.ToLowerCase(sp.Name)}", name: sp.Name, act: () =>
                {
                    _request(new DartMap<string, object> { { "k", "sacar" }, { "pen", pen2 }, { "a", id } });
                    return true;
                });
            }
        }
    }

    /// <summary>
    /// F apretada: empieza a faenar al adulto del corral más cercano (a
    /// ≤ [PenRules.butcherReach] más su tamaño). false si no hay ninguno
    /// (F sigue con lo de siempre).
    /// </summary>
    public bool ButcherDown()
    {
        var pens = _pens;
        if ((pens is null) || (!Game.LocalState.Mounted) && (!Camp.GroundedOnFoot))
        {
            return false;
        }
        PenBody best = default;
        long? bestPen = default;
        double bd = DartDouble.Infinity;
        foreach (var m in pens.Bodies.Entries)
        {
            foreach (var b in ((DartMap<long, PenBody>)(object)m.Value).Values)
            {
                if (b.Leaving || (!b.Animal.Adult(_age)))
                {
                    continue;
                }
                double d = b.At.DistanceTo(_pos) - b.Animal.Species.Def.Length * 0.5;
                if (d < PenRules.ButcherReach && d < bd)
                {
                    bd = d;
                    best = b;
                    bestPen = D.L(m.Key);
                }
            }
        }
        if (best is null)
        {
            return false;
        }
        _butcher = (A: best.Animal.Id, Pen: bestPen.Value);
        _butcherT = 0.0;
        return true;
    }

    /// <summary>F suelta: se corta.</summary>
    public void ButcherUp()
    {
        if (_butcher is not null)
        {
            _setHint(null);
        }
        _butcher = null;
    }

    public void _stepButcher(double dt)
    {
        (long A, long Pen)? b = _butcher;
        if (b is null)
        {
            return;
        }
        var body = (_pens is { } t71_ && t71_.Bodies[b.Value.Pen] is { } t70_ ? t70_[b.Value.A] : default(PenBody));
        if ((body is null) || body.At.DistanceTo(_pos) > PenRules.ButcherReach + 1L)
        {
            ButcherUp();
            return;
        }
        _butcherT += dt;
        double k = D.Clamp((double)(_butcherT / PenRules.ButcherSec), 0.0, 1.0);
        _setHint(($"Faenando {DartString.ToLowerCase(body.Animal.Species.Name)}  " + $"{D.Round((k * 100L))} %"));
        if (k < 1L)
        {
            return;
        }
        _request(new DartMap<string, object> { { "k", "faenar" }, { "pen", b.Value.Pen }, { "a", b.Value.A } });
        _butcher = null;
        _setHint(null);
    }

    public void _setHint(string t)
    {
        t ??= _animalHint();
        if (((string)(object)Hint.Value) != t)
        {
            Hint.Value = t;
        }
    }

    /// <summary>
    /// Cambió el suelo (picar, aplanar o sumar, también por coop): las
    /// celdas se vuelven a medir (`picar.md` §1.1; una loma aplanada deja de
    /// ser «Muy empinado»).
    /// </summary>
    public void GroundChanged()
    {
        _cells.Clear();
        _shownRev = -1L;
    }

    /// <summary>
    /// `--prueba-aplanar` (`picar.md` §12): ara las celdas de la base en
    /// [at] cuyo centro cae a ≤ [half] u de [at] en cada eje y que se pueden
    /// arar. Devuelve (las que se pidieron, todas las del cuadro) y el
    /// primer problema.
    /// </summary>
    public (long Ok, long Total, string Why) ProbeTill(Vector3 at, double half)
    {
        var @base = Build().BaseAt(at);
        if (@base is null)
        {
            return (Ok: 0L, Total: 0L, Why: "Sin base");
        }
        (double H, double X, double Z) l = @base.Frame.ToLocal(at);
        const double c = 0.7;
        var cells = D.Build(new DartList<(long, long)>(), l72_ =>
        {
            for (long i = D.Floor(((l.X - half) / c)); i <= D.Ceil(((l.X + half) / c)); i++)
            {
                for (long j = D.Floor(((l.Z - half) / c)); j <= D.Ceil(((l.Z + half) / c)); j++)
                {
                    if (System.Math.Abs((PlotRules.Center(i, j).Item1 - l.X)) <= half - (c / 2L) && System.Math.Abs((PlotRules.Center(i, j).Item2 - l.Z)) <= half - (c / 2L))
                    {
                        l72_.Add((i, j));
                    }
                }
            }
        });
        var ok = _tillable(@base, cells);
        var keys = D.Build(new DartList<long>(), l73_ =>
        {
            foreach (var e in ok.Entries)
            {
                if (((bool)(object)e.Value))
                {
                    l73_.Add(D.L(e.Key));
                }
            }
        });
        string why = default;
        foreach (var it74_ in cells)
        {
            long i = it74_.Item1;
            long j = it74_.Item2;
            if (ok.Get(PlotRules.Key(i, j)) != true)
            {
                why = _tillProblem(@base, i, j);
                break;
            }
        }
        if (keys.IsNotEmpty)
        {
            _request(new DartMap<string, object> { { "k", "arar" }, { "b", @base.Id }, { "c", keys } });
        }
        return (Ok: keys.Length, Total: cells.Length, Why: why);
    }

    /// <summary>Qué celdas de [cells] se pueden arar (por clave).</summary>
    public DartMap<long, bool> _tillable(BuildBase @base, DartList<(long, long)> cells)
    {
        var b = Build();
        return D.Build(new DartMap<long, bool>(), l75_ =>
        {
            foreach (var it76_ in cells)
            {
                long i = it76_.Item1;
                long j = it76_.Item2;
                l75_[PlotRules.Key(i, j)] = (!_state.PlotsOf(@base.Id).ContainsKey(PlotRules.Key(i, j))) && (PlotRules.Blocked(b, @base.Id, i, j) is null) && _cell(@base, i, j).Ground && (_groundProblem(@base, i, j) is null);
            }
        });
    }

    /// <summary>
    /// La gente contratada y las criaturas que ayudan chocan como una roca
    /// (se rearman cada cuadro: caminan), y sobre la huerta se pisa el
    /// bancal, no se hunden los pies (solo cerca de una celda arada).
    /// </summary>
    public void _updateSolids()
    {
        var w = Game.FlightWorld;
        var feet = D.Build(new DartList<(Vector3 At, double Radius)>(), l77_ =>
        {
            foreach ((Vector3 At, FarmHand H) s in (_handsView is { } t78_ ? t78_.Shown : default(IEnumerable<(Vector3 At, FarmHand H)>)) ?? new DartList<(Vector3 At, FarmHand H)>())
            {
                if (s.At.DistanceTo(_pos) < 12L)
                {
                    l77_.Add((At: s.At, Radius: FarmSolids.PersonRadius));
                }
            }
            foreach ((Vector3 At, Companion C) s in (HelpersShown is { } t79_ ? t79_() : default(IEnumerable<(Vector3 At, Companion C)>)) ?? new DartList<(Vector3 At, Companion C)>())
            {
                if (s.At.DistanceTo(_pos) < 12L)
                {
                    l77_.Add((At: s.At, Radius: FarmSolids.CreatureRadius(s.C.Genome.Size)));
                }
            }
        });
        if (feet.IsEmpty)
        {
            w.Obstacles.Remove(_solidsKey);
        }
        else
        {
            w.Obstacles.Put(_solidsKey, FarmSolids.Standing(feet));
        }
        if (PlotNear(_pos, 1.5))
        {
            w.Floors[_floorKey] = _bedFloor;
        }
        else
        {
            w.Floors.Remove(_floorKey);
        }
    }

    /// <summary>
    /// El piso de la huerta en la dirección [d]: el suelo más el bancal
    /// donde hay una celda arada, o null.
    /// </summary>
    public double? _bedFloor(Vector3 d)
    {
        var w = Game.FlightWorld;
        double ground = w.FloorRadius(d);
        var p = d * ground;
        var b = Build();
        var @base = b.BaseAt(p);
        if (@base is null)
        {
            return null;
        }
        (double H, double X, double Z) l = @base.Frame.ToLocal(p);
        var (i, j) = PlotRules.CellOf(l.X, l.Z);
        if (_state.Plot(@base.Id, i, j) is null)
        {
            return null;
        }
        return ground + PlotRules.BedTop;
    }

    /// <summary>
    /// Con tierra en la mano sobre una celda de arena o nieve: la cubre con
    /// una capa ancha y baja de tierra (una sola tierra) y queda arable
    /// (§4.2). false si esa celda no pide tierra.
    /// Estás parado sobre la celda (la capa de tierra te cubriría los pies).
    /// </summary>
    public bool _onCell(BuildBase b, long i, long j)
    {
        return _cell(b, i, j).At.DistanceTo(_pos) < PlotRules.SoilRadius;
    }

    public bool _putSoil((long Base, long I, long J) a)
    {
        var b = Build().Bases[a.Base];
        System.Func<Vector3, bool> add = AddSoil;
        if ((b is null) || (add is null))
        {
            return false;
        }
        if (_groundProblem(b, a.I, a.J) is null)
        {
            return false;
        }
        (Vector3 At, bool Ground, Vector3 Up, Vector3 X, Vector3 Z) c = _cell(b, a.I, a.J);
        if (_onCell(b, a.I, a.J))
        {
            Camp.Say("Hazte a un lado para poner la tierra");
            return true;
        }
        _addingSoil = true;
        bool ok = add(c.At);
        _addingSoil = false;
        if (!ok)
        {
            Camp.Say("Ahí no cabe");
            return true;
        }
        Camp.Spend(new DartMap<string, long> { { DigItems.Tierra, 1L } });
        // El suelo subió: se vuelven a medir las celdas.
        _cells.Clear();
        _shownRev = -1L;
        return true;
    }

    /// <summary>
    /// Arena o nieve sin tierra encima (§4.2). Se mira cada vez: sumar
    /// tierra con el pico la vuelve arable.
    /// </summary>
    public string _groundProblem(BuildBase @base, long i, long j)
    {
        System.Func<Vector3, DigMaterial> top = GroundTop;
        if (top is null)
        {
            return null;
        }
        return PlotRules.GroundProblem(top(_cell(@base, i, j).At));
    }

    public string _tillProblem(BuildBase @base, long i, long j)
    {
        var p = PlotRules.Blocked(Build(), @base.Id, i, j);
        if (p is not null)
        {
            return p;
        }
        (Vector3 At, bool Ground, Vector3 Up, Vector3 X, Vector3 Z) c = _cell(@base, i, j);
        if (!c.Ground)
        {
            return Game.FlightWorld.IsWater(c.At.Normalized()) ? "No se ara en el agua" : "Muy empinado";
        }
        var g = _groundProblem(@base, i, j);
        if (g is not null)
        {
            return g;
        }
        return "No se puede arar aquí";
    }

    public void _showCells(DartList<(long, long)> cells, BuildBase @base, System.Func<long, bool> ok)
    {
        var v = _view;
        if (v is null)
        {
            return;
        }
        long sig = @base.Id * 7919 + _can;
        DartList<(Vector3 At, bool Ok, Vector3 Up, Vector3 X, Vector3 Z)> @out = new DartList<(Vector3 At, bool Ok, Vector3 Up, Vector3 X, Vector3 Z)>();
        foreach (var it80_ in cells)
        {
            long i = it80_.Item1;
            long j = it80_.Item2;
            long k = PlotRules.Key(i, j);
            bool good = ok(k);
            sig = (sig * 31 + k * 2 + (good ? 1L : 0L)) & 0x3fffffff;
            (Vector3 At, bool Ground, Vector3 Up, Vector3 X, Vector3 Z) c = _cell(@base, i, j);
            @out.Add((At: c.At, Ok: good, Up: c.Up, X: c.X, Z: c.Z));
        }
        v.ShowCells(@out, (sig == 0) ? 1L : sig);
    }

    public (Vector3 At, bool Ground, Vector3 Up, Vector3 X, Vector3 Z) _cell(BuildBase @base, long i, long j)
    {
        return _cells.PutIfAbsent((@base.Id, PlotRules.Key(i, j)), () =>
        {
            var f = @base.Frame;
            var w = Game.FlightWorld;
            var (cx, cz) = PlotRules.Center(i, j);
            Vector3 g(double x2, double z2)
            {
                var d = f.ToWorld(x2, z2).Normalized();
                return d * w.FloorRadius(d);
            }
            const double h = 0.35;
            var sw = g(cx - h, cz - h);
            var se = g(cx + h, cz - h);
            var nw = g(cx - h, cz + h);
            var ne = g(cx + h, cz + h);
            var at = (sw + se + nw + ne);
            at.Scale(0.25);
            var x = ((se + ne) - (sw + nw));
            x.Scale(1L / (4L * h));
            var z = ((nw + ne) - (sw + se));
            z.Scale(1L / (4L * h));
            var up = at.Normalized();
            bool water = w.IsWater(at.Normalized()) || w.IsWater(g(cx, cz).Normalized());
            double hOf(Vector3 p)
            {
                return f.ToLocal(p).H;
            }
            bool steep = PlotRules.TooSteep(hOf(sw), hOf(se), hOf(nw), hOf(ne));
            return (At: at, Ground: (!steep) && (!water), Up: up, X: x, Z: z);
        });
    }

    // ── La mano: clic, soltar y clic derecho ───────────────────────────
    public bool _onUse(ItemStack hand)
    {
        var id = (hand is { } t81_ ? t81_.Id : default(string));
        if ((id == FarmItems.Dardo) && (!Game.LocalState.Mounted))
        {
            _throwDart();
            return true;
        }
        if (id == FarmItems.Jaula)
        {
            // Sin suelo cerca el clic no hace nada, en silencio (`ui.md` R11).
            var at = _cageSpot(_rayGround());
            if (at is not null)
            {
                _request(new DartMap<string, object>
                {
                    { "k", "armar" },
                    { "p", DartList<double>.Of(new double[] { at.X, at.Y, at.Z }) },
                });
            }
            return true;
        }
        if ((id is not null) && (FarmAnimals.OfItem(id) is not null))
        {
            _release(id);
            return true;
        }
        long? sapling = _aimSapling;
        if ((_tool == Tool.Can) && (sapling is not null))
        {
            // Vacía, el clic no hace nada (en silencio, `ui.md` R11).
            if (_can > 0 && Camp.WaterSapling(sapling.Value))
            {
                _can--;
                _savePlayer();
            }
            return true;
        }
        (long Base, long I, long J)? a = _aimed;
        if (a is null)
        {
            if ((_tool == Tool.Can) && _aimWater)
            {
                _refill();
                return true;
            }
            return false;
        }
        var plot = _state.Plot(a.Value.Base, a.Value.I, a.Value.J);
        if ((plot is not null) && plot.Ripe(_age))
        {
            _request(new DartMap<string, object>
            {
                { "k", "cosechar" },
                { "b", a.Value.Base },
                { "c", DartList<long>.Of(new long[] { PlotRules.Key(a.Value.I, a.Value.J) }) },
            });
            return true;
        }
        if ((id == DigItems.Tierra) && (plot is null) && _putSoil(a.Value))
        {
            return true;
        }
        switch (_tool)
        {
            case var c82_ when c82_ == Tool.Hoe:
            case var c83_ when c83_ == Tool.Seed:
                _anchor = a.Value;
                _dragTool = _tool;
                _aim();
                return true;
            case var c84_ when c84_ == Tool.Can:
                _waterAt(a.Value);
                return true;
            case var c85_ when c85_ == Tool.Bucket:
                return _bucketWater(a.Value);
            case null:
                return false;
            default: throw new DartStateError("switch");
        }
    }

    public bool _isBucket
    {
        get
        {
            var id = (Camp.InHand is { } t86_ ? t86_.Id : default(string));
            return (id == LiquidItems.Balde) || (id == LiquidItems.BaldeAgua);
        }
    }

    /// <summary>
    /// El balde lleno volcado en la huerta: moja el cuadro de 5 × 5 de una
    /// vez y queda vacío (§4.4). Sin huerta en el cuadro no hace nada (el
    /// clic sigue al balde, que lo vacía en el suelo).
    /// </summary>
    public bool _bucketWater((long Base, long I, long J) a)
    {
        var keys = D.Build(new DartList<long>(), l87_ =>
        {
            foreach (var it88_ in PlotRules.BucketSquare((a.I, a.J)))
            {
                long i = it88_.Item1;
                long j = it88_.Item2;
                if (_state.Plot(a.Base, i, j) is not null)
                {
                    l87_.Add(PlotRules.Key(i, j));
                }
            }
        });
        if (keys.IsEmpty)
        {
            return false;
        }
        _request(new DartMap<string, object> { { "k", "regar" }, { "b", a.Base }, { "c", keys } });
        if (BucketEmptied is { } t89_) t89_();
        var b = Build().Bases[a.Base];
        if (b is not null)
        {
            (Vector3 At, bool Ground, Vector3 Up, Vector3 X, Vector3 Z) c = _cell(b, a.I, a.J);
            var ps = (Camp.CampView is { } t90_ ? t90_.Particles : default(ParticleSystem));
            for (long k = 0; k < 3; k++)
            {
                if (ps is { } t91_) t91_.Chips(c.At + (c.Up * 0.2), c.X.Normalized(), c.Up, color: Vector3.Create(0.6, 0.8, 1.0));
            }
        }
        return true;
    }

    public void _onUseUp()
    {
        (long Base, long I, long J)? a = _anchor;
        var tool = _dragTool;
        _anchor = null;
        _dragTool = null;
        _lastWatered = null;
        if ((a is null) || (tool is null))
        {
            return;
        }
        (long Base, long I, long J)? end = _aimed;
        var b = Build().Bases[a.Value.Base];
        if (b is null)
        {
            return;
        }
        DartList<(long, long)> cells = ((end is not null) && (end.Value.Base == a.Value.Base)) ? ((tool == Tool.Hoe) ? _hoeRect((a.Value.I, a.Value.J), (end.Value.I, end.Value.J)) : PlotRules.Rect((a.Value.I, a.Value.J), (end.Value.I, end.Value.J))) : ((tool == Tool.Hoe) ? ToolTiers.HoeStamp((Camp.InHand is { } t92_ ? t92_.Id : default(string)), (a.Value.I, a.Value.J)) : DartList<(long, long)>.Of(new (long, long)[] { (a.Value.I, a.Value.J) }));
        if ((tool == Tool.Hoe) && (_tool == Tool.Hoe))
        {
            var ok = _tillable(b, cells);
            var keys = D.Build(new DartList<long>(), l93_ =>
            {
                foreach (var e in ok.Entries)
                {
                    if (((bool)(object)e.Value))
                    {
                        l93_.Add(D.L(e.Key));
                    }
                }
            });
            if (keys.IsEmpty)
            {
                Camp.Say(_tillProblem(b, a.Value.I, a.Value.J));
                return;
            }
            _request(new DartMap<string, object> { { "k", "arar" }, { "b", a.Value.Base }, { "c", keys } });
            _dust(b, cells);
        }
        else if ((tool == Tool.Seed) && (_tool == Tool.Seed))
        {
            var seed = Camp.InHand.Id;
            var p = Plants.OfSeed(seed);
            var keys = D.Build(new DartList<long>(), l94_ =>
            {
                foreach (var it95_ in cells)
                {
                    long i = it95_.Item1;
                    long j = it95_.Item2;
                    if (_state.Plot(a.Value.Base, i, j) is var s96_ && s96_ is { } t97_ && t97_ is var q && (q.Plant is null))
                    {
                        l94_.Add(PlotRules.Key(i, j));
                    }
                }
            });
            long n = Camp.Inventory.Count(seed);
            if (n <= 0)
            {
                return;
            }
            if (keys.IsEmpty)
            {
                // Clic sobre una celda sembrada: 5 semillas al saco (§9.2).
                if ((cells.Length == 1) && ((_state.Plot(a.Value.Base, a.Value.I, a.Value.J) is { } t98_ ? t98_.Plant : default(string)) is not null))
                {
                    _request(new DartMap<string, object>
                    {
                        { "k", "saco" },
                        { "b", a.Value.Base },
                        { "p", seed },
                        { "n", System.Math.Min((double)n, (double)HelperJobs.SackPut) },
                    });
                }
                return;
            }
            _request(new DartMap<string, object>
            {
                { "k", "sembrar" },
                { "b", a.Value.Base },
                { "c", keys },
                { "p", p.Id },
                { "n", n },
            });
        }
    }

    public bool _onCancel()
    {
        (long Base, long I, long J)? a = _aimed;
        if ((a is null) || (_tool != Tool.Hoe))
        {
            return false;
        }
        var plot = _state.Plot(a.Value.Base, a.Value.I, a.Value.J);
        if (plot is null)
        {
            // Sin Mayús, el clic derecho de la azada aplana (`picar.md` §1.1).
            if (!HardwareKeyboard.Instance.IsShiftPressed)
            {
                return false;
            }
            // Estaca para que la aren las ayudantes (§9.2).
            var b = Build().Bases[a.Value.Base];
            if (b is null)
            {
                return false;
            }
            long k = PlotRules.Key(a.Value.I, a.Value.J);
            if (_state.MarksOf(a.Value.Base).Contains(k))
            {
                _request(new DartMap<string, object>
                {
                    { "k", "estacar" },
                    { "b", a.Value.Base },
                    { "c", DartList<long>.Of(new long[] { k }) },
                    { "on", false },
                });
                return true;
            }
            if (!(_tillable(b, DartList<(long, long)>.Of(new (long, long)[] { (a.Value.I, a.Value.J) })).Get(k) ?? false))
            {
                Camp.Say(_tillProblem(b, a.Value.I, a.Value.J));
                return true;
            }
            _request(new DartMap<string, object>
            {
                { "k", "estacar" },
                { "b", a.Value.Base },
                { "c", DartList<long>.Of(new long[] { k }) },
                { "on", true },
            });
            return true;
        }
        if (plot.Plant is not null)
        {
            Camp.Say("Cosecha primero");
            return true;
        }
        _request(new DartMap<string, object>
        {
            { "k", "desarar" },
            { "b", a.Value.Base },
            { "c", DartList<long>.Of(new long[] { PlotRules.Key(a.Value.I, a.Value.J) }) },
        });
        return true;
    }

    public void _waterAt((long Base, long I, long J) a)
    {
        _canHeld = true;
        // Vacía, el clic no hace nada (en silencio, `ui.md` R11).
        if (_can <= 0)
        {
            return;
        }
        _can = System.Math.Min(_can, _canMax);
        var keys = D.Build(new DartList<long>(), l99_ =>
        {
            foreach (var it100_ in _canSquare((a.I, a.J)))
            {
                long i = it100_.Item1;
                long j = it100_.Item2;
                if (_state.Plot(a.Base, i, j) is not null)
                {
                    l99_.Add(PlotRules.Key(i, j));
                }
            }
        });
        _lastWatered = a;
        if (keys.IsEmpty)
        {
            return;
        }
        _can--;
        _savePlayer();
        _request(new DartMap<string, object> { { "k", "regar" }, { "b", a.Base }, { "c", keys } });
        var b = Build().Bases[a.Base];
        if (b is not null)
        {
            (Vector3 At, bool Ground, Vector3 Up, Vector3 X, Vector3 Z) c = _cell(b, a.I, a.J);
            if (Camp.CampView is { } t101_) t101_.Particles.Chips(c.At + (c.Up * 0.15), c.X.Normalized(), c.Up, color: Vector3.Create(0.6, 0.8, 1.0));
        }
    }

    public void _updateCanDrag()
    {
        if (!_canHeld)
        {
            return;
        }
        if (_tool != Tool.Can)
        {
            _canHeld = false;
            return;
        }
        (long Base, long I, long J)? a = _aimed;
        (long Base, long I, long J)? last = _lastWatered;
        if ((a is null) || (last is null))
        {
            return;
        }
        if ((a.Value.Base != last.Value.Base) || System.Math.Abs((a.Value.I - last.Value.I)) > 1 || System.Math.Abs((a.Value.J - last.Value.J)) > 1)
        {
            _waterAt(a.Value);
        }
    }

    public void _refill()
    {
        // Ya llena: nada que decir (`ui.md` R11); solo avisa al llenarse.
        if (_can >= _canMax)
        {
            return;
        }
        _can = _canMax;
        _savePlayer();
    }

    public void _dust(BuildBase b, DartList<(long, long)> cells)
    {
        var ps = (Camp.CampView is { } t102_ ? t102_.Particles : default(ParticleSystem));
        if (ps is null)
        {
            return;
        }
        long n = 0;
        foreach (var it103_ in cells)
        {
            long i = it103_.Item1;
            long j = it103_.Item2;
            if (n++ > 8)
            {
                break;
            }
            (Vector3 At, bool Ground, Vector3 Up, Vector3 X, Vector3 Z) c = _cell(b, i, j);
            ps.Chips(c.At + (c.Up * 0.03), c.X.Normalized(), c.Up, color: Vector3.Create(0.42, 0.3, 0.2));
        }
    }

    // ── E: cosechar (§4.6) ─────────────────────────────────────────────
    public IEnumerable<InteractOffer> _offers()
    {
        foreach (var y_ in _animalOffers()) yield return y_;
        foreach (var y_ in _penOffers()) yield return y_;
        foreach (var y_ in _helperOffers()) yield return y_;
        var b = Build();
        var @base = b.BaseAt(_pos);
        if (@base is null)
        {
            yield break;
        }
        double now = _age;
        long n = 0;
        foreach (var e in _state.PlotsOf(@base.Id).Entries)
        {
            var p = ((PlotState)(object)e.Value);
            var def = p.Def;
            if ((def is null) || (!p.Ripe(now)))
            {
                continue;
            }
            var (i, j) = PlotRules.Unkey(D.L(e.Key));
            (Vector3 At, bool Ground, Vector3 Up, Vector3 X, Vector3 Z) c = _cell(@base, i, j);
            if (c.At.DistanceTo(_pos) > 2.5)
            {
                continue;
            }
            if (n++ >= 8)
            {
                break;
            }
            long key = D.L(e.Key);
            long bid = @base.Id;
            yield return new InteractOffer(key: $"granja:{bid}:{key}", point: c.At + (c.Up * 0.08), radius: 0.12, reach: 1.2, label: $"E  Cosechar {DartString.ToLowerCase(def.Name)}", name: def.Name, act: () =>
            {
                _request(new DartMap<string, object>
                {
                    { "k", "cosechar" },
                    { "b", bid },
                    { "c", DartList<long>.Of(new long[] { key }) },
                });
                return true;
            });
        }
    }

    public IEnumerable<InteractOffer> _animalOffers()
    {
        var w = _wild;
        // El lazo (`fauna_por_planeta.md` §3): atar al más cercano, o soltar
        // al que llevas.
        if ((w is not null) && ((Camp.InHand is { } t104_ ? t104_.Id : default(string)) == FarmItems.Lazo))
        {
            var l = w.Nearest(_pos, Lasso.Reach);
            if (l is not null)
            {
                var a = l.Agent;
                var sp = l.Species;
                yield return new InteractOffer(key: $"granja-lazo:{a.Id}", point: a.Position + (a.Position.Normalized() * (a.Def.Length * 0.3)), radius: a.Def.Length * 0.4, reach: Lasso.Reach, label: l.Tied ? "E  Soltar el lazo" : $"E  Atar {DartString.ToLowerCase(sp.Name)} con el lazo", name: sp.Name, act: () =>
                {
                    l.Tied = !l.Tied;
                    l.Lure.Left = 0.0;
                    Camp.Say(l.Tied ? $"{sp.Name} atado: llévalo a un corral" : $"Soltaste a {DartString.ToLowerCase(sp.Name)}");
                    return true;
                });
            }
        }
        if (w is not null)
        {
            foreach (var l in w.Live.Values)
            {
                var a = l.Agent;
                if (a.Drowsy <= 0L || a.Dead || l.Leaving)
                {
                    continue;
                }
                if (a.Position.DistanceTo(_pos) > 3L)
                {
                    continue;
                }
                var sp = l.Species;
                long id = a.Id;
                yield return new InteractOffer(key: $"granja-animal:{id}", point: a.Position + (a.Position.Normalized() * (a.Def.Length * 0.3)), radius: a.Def.Length * 0.4, reach: 1.0, label: $"E  Cargar {DartString.ToLowerCase(sp.Name)}", name: sp.Name, act: () =>
                {
                    _request(new DartMap<string, object> { { "k", "cargar" }, { "i", id }, { "sp", sp.Id } });
                    return true;
                });
            }
        }
        foreach (var c in _state.Cages.Values)
        {
            if (c.At.DistanceTo(_pos) > 3L)
            {
                continue;
            }
            var ready = _cageCatch(c);
            long id = c.Id;
            yield return new InteractOffer(key: $"granja-jaula:{id}", point: c.At + (c.At.Normalized() * 0.1), radius: 0.15, reach: 1.0, label: (ready is not null) ? $"E  Sacar {DartString.ToLowerCase(ready.Name)}" : "E  Levantar la jaula", name: "Jaula", act: () =>
            {
                if (ready is not null)
                {
                    var hab = (_wild is { } t105_ ? t105_.HabitatAt(c.At) : default(AnimalHabitat));
                    _request(new DartMap<string, object>
                    {
                        { "k", "vaciar" },
                        { "i", id },
                        { "hab", (hab is { } t106_ ? ((long?)t106_.Index) : default(long?)) ?? (-1) },
                        { "base", _cageNearBase(c) },
                    });
                }
                else
                {
                    _request(new DartMap<string, object> { { "k", "levantar" }, { "i", id } });
                }
                return true;
            });
        }
    }

    public bool _cageNearBase(CageState c)
    {
        return Build().BaseAt(c.At, extra: 8.0) is not null;
    }

    /// <summary>Lo que tiene la jaula [c] ahora (null: vacía todavía).</summary>
    public FarmSpecies _cageCatch(CageState c)
    {
        if (!CageRules.Ready(c.Since, _age, nearBase: _cageNearBase(c)))
        {
            return null;
        }
        return CageRules.CatchOf(c.Id, c.Since, (_wild is { } t107_ ? t107_.HabitatAt(c.At) : default(AnimalHabitat)));
    }

    // ── Dardo de sueño (§5.4 b) ────────────────────────────────────────
    public void _throwDart()
    {
        if (Camp.Inventory.Count(FarmItems.Dardo) < 1)
        {
            return;
        }
        Camp.Spend(new DartMap<string, long> { { FarmItems.Dardo, 1L } });
        var eye = Game.CameraPosition;
        var dir = _cameraForward();
        _darts.Add(new SleepDart(eye + (dir * 0.15), dir));
    }

    public void _updateDarts(double dt)
    {
        var w = _wild;
        if ((w is null) || _darts.IsEmpty)
        {
            return;
        }
        foreach (var d in _darts)
        {
            long? hit = d.Advance(dt, (Vector3 p) => (w.Nearest(p, 0.05) is { } t108_ ? ((long?)t108_.Agent.Id) : default(long?)), ground: (Vector3 p) => p.Length < Game.FlightWorld.SurfaceRadius(p.Normalized()));
            if (hit is not null)
            {
                var l = w.Live[hit.Value];
                l.Agent.Drowsy = SleepDart.SleepSec;
                Camp.Say($"{l.Species.Name} dormida: E para cargarla");
            }
        }
        _darts.RemoveWhere((SleepDart d) => d.Done);
    }

    /// <summary>
    /// Un golpe (hacha, espada) en [at]: mata al instante a un animal de
    /// granja cerca. true si tocó uno.
    /// </summary>
    public bool HitAt(Vector3 at, double radius = 0.5)
    {
        var l = (_wild is { } t109_ ? t109_.Nearest(at, radius) : default(FarmWildLive));
        if (l is null)
        {
            return false;
        }
        _hunt(l);
        return true;
    }

    public void _hunt(FarmWildLive l)
    {
        if (_wild is { } t110_) t110_.Remove(l.Agent.Id, dies: true);
        if (Camp.CampView is { } t111_) t111_.Particles.Chips(l.Agent.Position, l.Agent.Heading, l.Agent.Position.Normalized(), color: Vector3.Create(0.9, 0.86, 0.8));
        // Con dónde murió: el botín cae ahí (`HuntLoot`).
        _request(new DartMap<string, object>
        {
            { "k", "cazar" },
            { "i", l.Agent.Id },
            { "sp", l.Species.Id },
            { "p", WorldChangesLib.VecJson(l.Agent.Position) },
        });
    }

    /// <summary>
    /// Blancos para las flechas del arco (`combate.md`): los animales de
    /// granja a ≤ 70 u de [near].
    /// </summary>
    public DartList<(Vector3 Center, string Key, double Radius)> ArrowTargets(Vector3 near)
    {
        return D.Build(new DartList<(Vector3 Center, string Key, double Radius)>(), l112_ =>
        {
            foreach (var l in (_wild is { } t113_ ? t113_.Live.Values : default(IEnumerable<FarmWildLive>)) ?? new DartList<FarmWildLive>())
            {
                if ((!l.Agent.Dead) && (!l.Leaving) && l.Agent.Position.DistanceTo(near) < 70L)
                {
                    foreach (var it114_ in (_skin is { } t115_ ? t115_.HitSpheres(l.Agent.Id) : default(DartList<(Vector3, double)>)) ?? AnimalHitbox.Spheres(l.Agent.Def, l.Agent.Def.Length * l.Agent.Size, l.Agent.Position, l.Agent.Heading))
                    {
                        var c = it114_.Item1;
                        double r = it114_.Item2;
                        l112_.Add((Center: c, Key: $"granja:{l.Agent.Id}", Radius: r));
                    }
                }
            }
        });
    }

    /// <summary>
    /// Una flecha tocó el blanco [key] (de [arrowTargets]): muere al
    /// instante. true si era de la granja.
    /// </summary>
    public bool ArrowHit(string key, Vector3 at)
    {
        if (!DartString.StartsWith(key, "granja:"))
        {
            return false;
        }
        long? id = DartInt.TryParse(DartString.Substring(key, 7L));
        FarmWildLive l = (id is null) ? (FarmWildLive)(null) : (FarmWildLive)((_wild is { } t116_ ? t116_.Live[id.Value] : default(FarmWildLive)));
        if ((l is not null) && (!l.Agent.Dead))
        {
            _hunt(l);
        }
        return true;
    }

    // ── Cuerpos (§11) ──────────────────────────────────────────────────
    public void _drawBodies(double dt)
    {
        var b = _bodies;
        if (b is null)
        {
            return;
        }
        b.Begin();
        var cam = Game.CameraPosition;
        // Los cercanos, con cuerpo de esqueleto (`fauna_por_planeta.md` §6).
        var skin = (_skin ??= new FaunaBodies(Game.Scene, Game.FlightWorld));
        DartList<FaunaInput> inputs = new DartList<FaunaInput>();
        if (_wild is { } t117_) t117_.Draw(b, cam, shownOf: skin.ShownOf, inputs: inputs);
        if (_pens is { } t118_) t118_.Draw(b, Build(), cam, _age, shownOf: skin.ShownOf, inputs: inputs);
        _drawCaught(b, cam, shownOf: skin.ShownOf, inputs: inputs);
        inputs.RemoveWhere(x => Game.BehindRock(x.Position));
        skin.Roofed = Game.Underground > 0.5 && Game.CaveDepth > 2.5;
        skin.Update(dt, inputs, cam, Game.ViewCone);
        foreach (var d in _darts)
        {
            b.Stick(d.Position - (d.Direction * 0.09), d.Position, 0.004, 0x8a6a44L);
            b.Ball(d.Position - (d.Direction * 0.09), 0.008, 0xe9e2d0L);
        }
        b.End();
    }

    public void _drawCaught(FarmBodies b, Vector3 cam, System.Func<long, double> shownOf = null, DartList<FaunaInput> inputs = null)
    {
        foreach (var c in _state.Cages.Values)
        {
            if (c.At.DistanceTo(cam) > 40L)
            {
                continue;
            }
            var sp = _cageCatch(c);
            if (sp is null)
            {
                continue;
            }
            var def = sp.Def;
            double k = 1.0;
            if ((inputs is not null) && def.Length <= _cageFits)
            {
                var input = _caughtInputs[c.Id];
                FaunaInput mine = ((input is not null) && (input.Kind == def.Kind)) ? input : _caughtInputs[c.Id] = new FaunaInput(_cageIdBase + c.Id, def.Kind);
                inputs.Add(D.Also(mine, o119_ =>
                {
                    o119_.Position.SetFrom(c.At);
                    o119_.Heading.SetFrom(_cageAxis(c));
                    o119_.Speed = 0.0;
                    o119_.Gesture = BodyGesture.Sleep;
                    o119_.Fade = 1.0;
                }));
                k = 1L - ((shownOf is { } t120_ ? t120_(mine.Id) : default(double?)) ?? 0.0);
                if (k <= 0.001)
                {
                    continue;
                }
            }
            var poses = _caughtPoses.PutIfAbsent(def.Kind, () => D.Build(new DartList<PartPose>(), l121_ =>
            {
                for (long i = 0; i < AnimalRig.Count(def.Kind); i++)
                {
                    l121_.Add(new PartPose());
                }
            }));
            double len = System.Math.Min(def.Length, 0.2);
            AnimalRig.Pose(def, len: len, speed: 0.0, gait: 0.0, headDown: 0.3, alertness: 0.0, t: _clock + c.Id, @out: poses, sleep: 0.6);
            var up = c.At.Normalized();
            b.Frame(up, _cageAxis(c));
            b.Body(poses, c.At + (up * 0.02), def, k, 1.0);
        }
    }

    public Vector3 _cageAxis(CageState c)
    {
        var up = c.At.Normalized();
        Vector3 @ref = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var x = up.Cross(@ref);
        x.Normalize();
        double yaw = D.Mod((c.Id * 2.399963), (2L * System.Math.PI));
        var z = x.Cross(up);
        z.Normalize();
        return (x * System.Math.Cos(yaw)) + (z * System.Math.Sin(yaw));
    }

    /// <summary>
    /// Lo que sabe hacer [c]; «Minar» no, mientras siga en pausa
    /// ([Paused.helperMining]).
    /// </summary>
    public static DartSet<FarmJob> JobsOf(Companion c)
    {
        var o122_ = HelperJobs.Of(elements: c.Species.Elements, mount: c.Species.Mount, aquatic: c.Species.Aquatic, size: c.Genome.Size);
        o122_.RemoveWhere((FarmJob j) => (j == FarmJob.Mine) && Paused.HelperMining);
        return o122_;
    }

    public void _updateCarrier()
    {
        var g = Gear;
        if (g is null)
        {
            return;
        }
        var c = (Party is { } t123_ ? t123_().Out : default(Companion));
        g.Carrier = (c is not null) && JobsOf(c).Contains(FarmJob.Carry);
    }

    /// <summary>
    /// El pico rompió un bloque (`picar.md`): con una compañera que mina
    /// afuera, uno de cada [HelperJobs.mineEvery] da uno más (§9.2).
    /// </summary>
    public void Dug(DigMaterial m, bool broke)
    {
        if (!broke)
        {
            return;
        }
        var c = (Party is { } t124_ ? t124_().Out : default(Companion));
        if ((c is null) || (!JobsOf(c).Contains(FarmJob.Mine)))
        {
            return;
        }
        var item = DigRules.YieldOf(m);
        if (item is null)
        {
            return;
        }
        if (HelperJobs.MineBonus((++_dug)))
        {
            Camp.Receive(new DartMap<string, long> { { item, 1L } });
        }
    }

    /// <summary>Lo que hace [c] del establo con su tarea.</summary>
    public DartSet<FarmJob> _activeOf(Companion c)
    {
        return HelperJobs.Active(JobsOf(c), _tasks[c.Genome.Seed] ?? HelperTask.All);
    }

    /// <summary>Adónde va a trabajar [c] del establo (§9.3), o null: pasea.</summary>
    public Vector3 WorkPoint(Companion c)
    {
        var @base = (StableBase is { } t125_ ? t125_() : default(BuildBase));
        if (@base is null)
        {
            return null;
        }
        var who = $"c:{c.Genome.Seed}";
        // Primero las estaciones (§9.7); si no hay, la huerta.
        Vector3 st = (StationJobs is null) ? (Vector3)(null) : (Vector3)(_craft.Point(who, c.Name, c.Genome.Seed, @base.Id, _activeOf(c), mine: true));
        if (st is not null)
        {
            return st;
        }
        return _pickWork(who, c.Genome.Seed, @base, _activeOf(c));
    }

    /// <summary>La compañera [c] llegó a su trabajo: ahí pasa (§9.3).</summary>
    public void HelperOnWork(Companion c, Vector3 at)
    {
        var who = $"c:{c.Genome.Seed}";
        if ((_crafting is { } t126_ ? t126_.Crew.Arrive(who) : default(bool?)) ?? false)
        {
            return;
        }
        _doWork(who, c.Strength, at);
    }

    /// <summary>
    /// Elige qué hacer en [base] con [jobs]: una estaca, una celda vacía
    /// con plan y semilla en el saco, una sembrada seca, una madura o la
    /// tranquera de un corral con productos. Cambia cada 20 s por [seed].
    /// </summary>
    public Vector3 _pickWork(string who, long seed, BuildBase @base, DartSet<FarmJob> jobs)
    {
        _targets.RemoveOrNull(who);
        if (jobs.IsEmpty)
        {
            return null;
        }
        double now = _age;
        var plots = _state.PlotsOf(@base.Id);
        var sack = _state.SackOf(@base.Id);
        DartList<(long? Cell, FarmJob Job, long? Pen)> work = new DartList<(long? Cell, FarmJob Job, long? Pen)>();
        if (jobs.Contains(FarmJob.Till))
        {
            foreach (long k in _state.MarksOf(@base.Id))
            {
                work.Add((Cell: k, Job: FarmJob.Till, Pen: (long?)(null)));
            }
        }
        foreach (var e in plots.Entries)
        {
            var p = ((PlotState)(object)e.Value);
            if (p.Plant is null)
            {
                var plan = Plants.Of(p.Plan ?? "");
                if (jobs.Contains(FarmJob.Sow) && (plan is not null) && (sack.Get(plan.Seed) ?? 0) > 0)
                {
                    work.Add((Cell: D.L(e.Key), Job: FarmJob.Sow, Pen: (long?)(null)));
                }
            }
            else if (p.Ripe(now))
            {
                if (jobs.Contains(FarmJob.Cultivate))
                {
                    work.Add((Cell: D.L(e.Key), Job: FarmJob.Cultivate, Pen: (long?)(null)));
                }
            }
            else if (jobs.Contains(FarmJob.Water) && (!p.WetAt(now)))
            {
                work.Add((Cell: D.L(e.Key), Job: FarmJob.Water, Pen: (long?)(null)));
            }
        }
        if (jobs.Contains(FarmJob.Carry))
        {
            foreach (var e in _state.Pens.Entries)
            {
                if (((PenState)(object)e.Value).Base != @base.Id)
                {
                    continue;
                }
                if (ProductRules.Of(((PenState)(object)e.Value).Animals.Values, now).IsEmpty)
                {
                    continue;
                }
                work.Add((Cell: (long?)(null), Job: FarmJob.Carry, Pen: D.L(e.Key)));
            }
        }
        if (work.IsEmpty)
        {
            return null;
        }
        (long? Cell, FarmJob Job, long? Pen) pick = work[D.Mod(PlantsLib.MixRoll(seed, D.Floor((now / 20L)), 0x77L), work.Length)];
        _targets[who] = (Base: @base.Id, Cell: pick.Cell, Job: pick.Job, Pen: pick.Pen);
        long? cell = pick.Cell;
        if (cell is not null)
        {
            var (i, j) = PlotRules.Unkey(cell.Value);
            return _cell(@base, i, j).At;
        }
        var piece = Build().Pieces.GetN(pick.Pen);
        if (piece is null)
        {
            return null;
        }
        (double X, double Z) g = PenRules.ToBase(piece, 0.0, PenRules.Half + 0.35);
        return @base.Frame.ToWorld(g.X, g.Z, piece.H);
    }

    /// <summary>
    /// Hace el trabajo elegido para [who] (nivel [level]): un pedido
    /// `ayudar` con solo esa celda o ese corral, y lo que se ve.
    /// </summary>
    public void _doWork(string who, long level, Vector3 at)
    {
        (long Base, long? Cell, FarmJob Job, long? Pen)? t = _targets.RemoveOrNull(who);
        if (t is null)
        {
            return;
        }
        var @base = Build().Bases[t.Value.Base];
        if ((@base is null) || @base.Center.DistanceTo(_pos) > StableHelp.AwakeReach)
        {
            return;
        }
        bool needsChest = (t.Value.Job == FarmJob.Cultivate) || (t.Value.Job == FarmJob.Carry);
        if (needsChest && (!_chestRoom(t.Value.Base)))
        {
            return;
        }
        var req = new DartMap<string, object> { { "k", "ayudar" }, { "b", t.Value.Base } };
        switch (t.Value.Job)
        {
            case var c127_ when c127_ == FarmJob.Till:
                req["arar"] = 1L;
                break;
            case var c128_ when c128_ == FarmJob.Sow:
                req["sembrar"] = true;
                break;
            case var c129_ when c129_ == FarmJob.Water:
                req["regar"] = true;
                break;
            case var c130_ when c130_ == FarmJob.Cultivate:
                req["cultivar"] = System.Math.Max((double)1L, (double)level);
                break;
            case var c131_ when c131_ == FarmJob.Carry:
                req["cargar"] = true;
                req["pen"] = t.Value.Pen;
                break;
            case var c132_ when ((((((c132_ == FarmJob.Mine || c132_ == FarmJob.Fish) || c132_ == FarmJob.Bench) || c132_ == FarmJob.Smelt) || c132_ == FarmJob.Forge) || c132_ == FarmJob.Chop) || c132_ == FarmJob.Weave):
                return;
            default: throw new DartStateError("switch");
        }
        long? cell = t.Value.Cell;
        if (cell is not null)
        {
            req["solo"] = DartList<long>.Of(new long[] { cell.Value });
        }
        _request(req);
        if (cell is not null)
        {
            var (i, j) = PlotRules.Unkey(cell.Value);
            if (t.Value.Job == FarmJob.Water)
            {
                _splash(@base, DartList<(long, long)>.Of(new (long, long)[] { (i, j) }));
            }
            else
            {
                _dust(@base, DartList<(long, long)>.Of(new (long, long)[] { (i, j) }));
            }
        }
    }

    public bool _chestRoom(long @base)
    {
        return Build().ChestsOf(@base).Any(((long, Inventory) c) => c.Item2.RoomFor("huevo") > 0);
    }

    /// <summary>Gotas de la regadera (o de la ayudante que riega).</summary>
    public void _splash(BuildBase b, DartList<(long, long)> cells)
    {
        var ps = (Camp.CampView is { } t133_ ? t133_.Particles : default(ParticleSystem));
        if (ps is null)
        {
            return;
        }
        foreach (var it134_ in cells.Take(9L))
        {
            long i = it134_.Item1;
            long j = it134_.Item2;
            (Vector3 At, bool Ground, Vector3 Up, Vector3 X, Vector3 Z) c = _cell(b, i, j);
            ps.Chips(c.At + (c.Up * 0.05), c.X.Normalized(), c.Up, color: Vector3.Create(0.55, 0.75, 0.95));
        }
    }

    public FarmCrafting _craft
    {
        get => (_crafting ??= D.Also(new FarmCrafting(Game.Scene, Build), o135_ =>
        {
            o135_.Crew.Jobs = StationJobs;
            o135_.Crew.Request = StationRequest;
        }));
    }

    /// <summary>
    /// La estación [station] terminó una unidad y la dejó en [chest]
    /// (`est_hecho`): la ayudante que la atendía lleva el bulto.
    /// </summary>
    public void StationDone(long station, long? chest)
    {
        if (_crafting is { } t136_) t136_.Crew.Done(station, chest);
    }

    /// <summary>Quién se ve y dónde (criaturas y gente), con su clave de viaje.</summary>
    public IEnumerable<(Vector3 At, string Who)> _shownHelpers()
    {
        foreach ((Vector3 At, Companion C) s in (HelpersShown is { } t137_ ? t137_() : default(IEnumerable<(Vector3 At, Companion C)>)) ?? new DartList<(Vector3 At, Companion C)>())
        {
            yield return (At: s.At, Who: $"c:{s.C.Genome.Seed}");
        }
        foreach ((Vector3 At, FarmHand H) s in (_handsView is { } t138_ ? t138_.Shown : default(IEnumerable<(Vector3 At, FarmHand H)>)) ?? new DartList<(Vector3 At, FarmHand H)>())
        {
            // Desde los pies a la cintura, como el centro de una criatura.
            yield return (At: s.At + (s.At.Normalized() * 0.28), Who: $"h:{s.H.Id}");
        }
    }

    public void _updateCrafting(double dt)
    {
        if (StationJobs is null)
        {
            return;
        }
        var c = _craft;
        c.Crew.Jobs = StationJobs;
        c.Crew.Request = StationRequest;
        var shown = _shownHelpers().ToList();
        c.Update(dt, shown);
        _remoteT -= dt;
        if (_remoteT > 0L)
        {
            return;
        }
        _remoteT = CraftTrips.Rethink;
        // Las que no pasean atienden desde el establo (§9.7).
        var walking = D.Build(new DartSet<string>(), l139_ =>
        {
            foreach ((Vector3 At, string Who) s in shown)
            {
                l139_.Add(s.Who);
            }
        });
        DartList<(long Base, DartSet<FarmJob> Jobs, long Seed, string Who)> helpers = new DartList<(long Base, DartSet<FarmJob> Jobs, long Seed, string Who)>();
        var p = (Party is { } t140_ ? t140_() : default(CompanionParty));
        var @base = (StableBase is { } t141_ ? t141_() : default(BuildBase));
        if ((p is not null) && (@base is not null) && @base.Center.DistanceTo(_pos) <= StableHelp.AwakeReach)
        {
            foreach (var comp in p.Stable.Take(HelperJobs.MaxPerBase))
            {
                var who = $"c:{comp.Genome.Seed}";
                if (walking.Contains(who))
                {
                    continue;
                }
                helpers.Add((Base: @base.Id, Jobs: _activeOf(comp), Seed: comp.Genome.Seed, Who: who));
            }
        }
        foreach (var h in _state.Hands.Values)
        {
            var who = $"h:{h.Id}";
            if ((h.Who != _me) || walking.Contains(who))
            {
                continue;
            }
            var b = Build().Bases[h.Base];
            if ((b is null) || b.Center.DistanceTo(_pos) > StableHelp.AwakeReach)
            {
                continue;
            }
            helpers.Add((Base: h.Base, Jobs: h.Jobs, Seed: h.Id * 31 + 7, Who: who));
        }
        c.Crew.SyncRemote(helpers);
    }

    /// <summary>Los cartelitos de quién fabrica qué (§9.7).</summary>
    public DartList<(Vector3 At, double Far, string Name)> CraftTags()
    {
        return (_crafting is { } t142_ ? t142_.Tags(_shownHelpers(), Game.CameraPosition) : default(DartList<(Vector3 At, double Far, string Name)>)) ?? new DartList<(Vector3 At, double Far, string Name)>();
    }

    /// <summary>
    /// El hacha de la leñera donde trabaja [h] (si la tomó) y si está
    /// leñando (`progresion_y_automatizacion.md` §4.1).
    /// </summary>
    public (string Axe, bool Chopping)? _handTool(FarmHand h)
    {
        var t = (_crafting is { } t143_ ? t143_.Crew.TripOf($"h:{h.Id}") : default(CraftTrip));
        if ((t is null) || (t.Kind != CraftStation.Woodpile))
        {
            return null;
        }
        var axe = (StationAxe is { } t144_ ? t144_(t.Station) : default(string));
        if (axe is null)
        {
            return null;
        }
        return (Axe: axe, Chopping: t.Attending);
    }

    /// <summary>La casa de [h]: el centro de su base.</summary>
    public Vector3 _handHome(FarmHand h)
    {
        return (Build().Bases[h.Base] is { } t145_ ? t145_.Center : default(Vector3)) ?? new Vector3(default(Vector3.CtorZero));
    }

    public void _updateHands(double dt)
    {
        if (_state.Hands.IsEmpty && (_handsView is null))
        {
            return;
        }
        var v = (_handsView ??= new FarmHandsView(Game.Scene, (Vector3 p) =>
        {
            var d = p.Normalized();
            return d * Game.FlightWorld.FloorRadius(d);
        }, FolkRoster.Of(Game.PlanetSeed ?? 0)));
        var b = Build();
        v.Tool = _handTool;
        v.Update(dt, D.Build(new DartList<FarmHand>(), l146_ =>
        {
            foreach (var h in _state.Hands.Values)
            {
                if (b.Bases.ContainsKey(h.Base))
                {
                    l146_.Add(h);
                }
            }
        }), Game.CameraPosition, home: _handHome, work: (FarmHand h) =>
        {
            var @base = b.Bases[h.Base];
            if (@base is null)
            {
                return null;
            }
            Vector3 st = (StationJobs is null) ? (Vector3)(null) : (Vector3)(_craft.Point($"h:{h.Id}", h.Name, h.Id * 31 + 7, @base.Id, h.Jobs, mine: h.Who == _me));
            if (st is not null)
            {
                return st;
            }
            return _pickWork($"h:{h.Id}", h.Id * 31 + 7, @base, h.Jobs);
        }, onWork: (FarmHand h, Vector3 at) =>
        {
            if ((_crafting is { } t147_ ? t147_.Crew.Arrive($"h:{h.Id}") : default(bool?)) ?? false)
            {
                return;
            }
            // La hace trabajar la PC de quien la contrató (§9.6).
            if (h.Who != _me)
            {
                _targets.RemoveOrNull($"h:{h.Id}");
                return;
            }
            _doWork($"h:{h.Id}", HelperJobs.PeopleLevel, at);
        }, night: Camp.NightFactor > 0.5);
        long? f = _firing;
        if (f is not null)
        {
            var h = _state.Hands[f.Value];
            if ((h is null) || _handHome(h).DistanceTo(_pos) > 30L)
            {
                _firing = null;
            }
        }
    }

    /// <summary>E mirando a una ayudante: pasa a la tarea siguiente (§9.2).</summary>
    public IEnumerable<InteractOffer> _helperOffers()
    {
        if (Game.LocalState.Mounted)
        {
            yield break;
        }
        var shown = (HelpersShown is { } t148_ ? t148_() : default(IEnumerable<(Vector3 At, Companion C)>)) ?? new DartList<(Vector3 At, Companion C)>();
        foreach ((Vector3 At, Companion C) s in shown)
        {
            if (s.At.DistanceTo(_pos) > 2.5)
            {
                continue;
            }
            var c = s.C;
            long seed = c.Genome.Seed;
            var task = _tasks[seed] ?? HelperTask.All;
            string name = DartString.IsEmpty(c.Name) ? c.Species.Name : c.Name;
            yield return new InteractOffer(key: $"granja-ayudante:{seed}", point: s.At + (s.At.Normalized() * (0.1 + 0.2 * c.Genome.Size)), radius: 0.15 + 0.2 * c.Genome.Size, reach: 1.5, label: $"E  {name}: {HelperJobs.Label(task)} · cambiar tarea", name: name, act: () =>
            {
                var next = HelperJobs.Next(JobsOf(c), task);
                if (next == HelperTask.All)
                {
                    _tasks.Remove(seed);
                }
                else
                {
                    _tasks[seed] = next;
                }
                _targets.RemoveOrNull($"c:{seed}");
                _savePlayer();
                Camp.Say($"{name} ahora: {HelperJobs.Label(next)}");
                return true;
            });
        }
        foreach ((Vector3 At, FarmHand H) s in (_handsView is { } t149_ ? t149_.Shown : default(IEnumerable<(Vector3 At, FarmHand H)>)) ?? new DartList<(Vector3 At, FarmHand H)>())
        {
            if (s.At.DistanceTo(_pos) > 2.5)
            {
                continue;
            }
            var h = s.H;
            string task = (_firing == h.Id) ? HelperJobs.Fire : h.Task_;
            yield return new InteractOffer(key: $"granja-peon:{h.Id}", point: s.At + (s.At.Normalized() * 0.28), radius: 0.22, reach: 1.5, label: (task == HelperJobs.Fire) ? $"E  Despedir a {h.Name}" : $"E  {h.Name}: {HelperJobs.Label(task)} · cambiar tarea", name: h.Name, act: () =>
            {
                if (task == HelperJobs.Fire)
                {
                    _firing = null;
                    _request(new DartMap<string, object> { { "k", "despedir" }, { "h", h.Id } });
                    Camp.Say($"{h.Name} vuelve a su aldea");
                    return true;
                }
                var next = HelperJobs.Next(h.Skills, task, canFire: true);
                if (next == HelperJobs.Fire)
                {
                    _firing = h.Id;
                    Camp.Say($"{h.Name}: ¿despedir? (E otra vez)");
                    return true;
                }
                _request(new DartMap<string, object> { { "k", "tarea" }, { "h", h.Id }, { "ta", next } });
                Camp.Say($"{h.Name} ahora: {HelperJobs.Label(next)}");
                return true;
            });
        }
    }

    /// <summary>
    /// La opción de contratar al hablar con un vecino (§9.4). La engancha
    /// la página en `VillageController.extraOptions`.
    /// </summary>
    public DartList<(string Label, System.Func<string> Run)> HireOptions(Village v, Villager p, long friendship)
    {
        if (p.Role != VillagerRole.Neighbor)
        {
            return new DartList<(string Label, System.Func<string> Run)>();
        }
        if (_state.Recommended(p.Id))
        {
            return new DartList<(string Label, System.Func<string> Run)>();
        }
        const string label = "Contratar a un pariente para tu base (azada y regadera)";
        return DartList<(string Label, System.Func<string> Run)>.Of(new (string Label, System.Func<string> Run)[]
        {
            (Label: label, Run: (System.Func<string>)(() =>
            {
                if (friendship < 30)
                {
                    return "Todavía no te conoce tanto (amistad 30)";
                }
                var @base = _nearestBase();
                if (@base is null)
                {
                    return "Primero funda una base";
                }
                if (_state.HandsAt(@base.Id).Length >= HelperJobs.PeoplePerBase)
                {
                    return $"En {@base.Name} ya trabajan {HelperJobs.PeoplePerBase}";
                }
                var inv = Camp.Inventory;
                if (inv.Count(FarmItems.Azada) < 1 || inv.Count(FarmItems.Regadera) < 1)
                {
                    return "Necesita una azada y una regadera para trabajar";
                }
                var name = new NameGen(Culture.Of(v.Culture), D.Hash(p.Id) * 31 + 17).Name();
                var kin = DartList<string>.Unmodifiable(new string[] { "mi sobrina", "mi sobrino", "mi prima", "mi hijo" });
                var who = kin[D.Mod(System.Math.Abs(D.Hash(p.Id)), kin.Length)];
                _request(new DartMap<string, object>
                {
                    { "k", "contratar" },
                    { "b", @base.Id },
                    { "n", name },
                    { "co", p.Tint },
                    { "de", p.Id },
                    { "o", new DartMap<string, long> { { FarmItems.Azada, 1L }, { FarmItems.Regadera, 1L } } },
                });
                return $"Mira, {who} {name} busca trabajo. Va a {@base.Name}.";
            })),
        });
    }

    /// <summary>Lechos puestos dentro de [base] (`aldeas_y_liga.md` §15.3).</summary>
    public long _bedsIn(long @base)
    {
        var b = Build();
        long n = 0;
        foreach (var p in Camp.Placed)
        {
            if ((p.Type == Items.Lecho) && ((b.BaseAt(p.Position) is { } t150_ ? ((long?)t150_.Id) : default(long?)) == @base))
            {
                n++;
            }
        }
        return n;
    }

    /// <summary>El oficio de la granja para el de la aldea (§9.7).</summary>
    public static HandTrade TradeOf(RecruitCraft c)
    {
        return ((HandTrade)(c switch
        {
            var c151_ when c151_ == RecruitCraft.Farmer => HandTrade.Campo,
            var c152_ when c152_ == RecruitCraft.Smith => HandTrade.Herreria,
            var c153_ when c153_ == RecruitCraft.Weaver => HandTrade.Tejido,
            var c154_ when c154_ == RecruitCraft.Carpenter => HandTrade.Carpinteria,
        }));
    }

    /// <summary>
    /// Si [r] se puede mudar a tu base (`aldeas_y_liga.md` §15.3): null, o
    /// el motivo. Lo engancha la página en `VillageController.recruitCheck`.
    /// </summary>
    public string RecruitCheck((RecruitCraft Craft, long Folk, string FolkName, string Name, long Skin, double Tall, long Tint, string Trade, long VillageId, string VillageName, string VillagerId, RecruitWay Way, double Wide) r)
    {
        if (_state.Moved(r.VillagerId))
        {
            return $"{r.Name} ya vive en una base";
        }
        var @base = _recruitBase();
        if (@base is null)
        {
            return "Primero funda una base: pon la primera pieza con el martillo";
        }
        if (_state.HandsAt(@base.Id).Length >= HelperJobs.PeoplePerBase)
        {
            return ($"En {@base.Name} ya viven {HelperJobs.PeoplePerBase}: " + "despide a alguien o funda otra base");
        }
        if (_authority.FreeBeds(@base.Id) <= 0)
        {
            return ($"Necesita un lecho libre en {@base.Name}: " + "fabrica un lecho y ponlo dentro de la base");
        }
        return null;
    }

    /// <summary>
    /// Adónde se muda quien reclutas (§15.3): la base más cercana con
    /// lugar y lecho libre, por lejos que esté la aldea; si ninguna tiene,
    /// la más cercana (para decir qué le falta). Antes solo miraba las
    /// bases a ≤ 2 000 u y, desde una aldea lejana, decía «Primero funda
    /// una base» aunque tuvieras una.
    /// </summary>
    public BuildBase _recruitBase()
    {
        BuildBase ready = default;
        BuildBase any = default;
        double dr = DartDouble.Infinity;
        double da = DartDouble.Infinity;
        foreach (var b in Build().Bases.Values)
        {
            double x = b.Center.DistanceTo(_pos);
            if (Build().IsWork(b.Id))
            {
                continue;
            }
            // una torre no es tu base
            if (x < da)
            {
                da = x;
                any = b;
            }
            bool roomy = _state.HandsAt(b.Id).Length < HelperJobs.PeoplePerBase && _authority.FreeBeds(b.Id) > 0;
            if (roomy && x < dr)
            {
                dr = x;
                ready = b;
            }
        }
        return ready ?? any;
    }

    /// <summary>
    /// La muda de [r] a tu base (§15.3): un pedido `contratar` con su
    /// oficio y su aspecto. Devuelve el texto del panel.
    /// </summary>
    public string RecruitMove((RecruitCraft Craft, long Folk, string FolkName, string Name, long Skin, double Tall, long Tint, string Trade, long VillageId, string VillageName, string VillagerId, RecruitWay Way, double Wide) r)
    {
        var @base = _recruitBase();
        if (@base is null)
        {
            return "Primero funda una base";
        }
        _request(new DartMap<string, object>
        {
            { "k", "contratar" },
            { "b", @base.Id },
            { "n", r.Name },
            { "co", r.Tint },
            { "de", r.VillagerId },
            { "of", TradeOf(r.Craft).EnumName },
            { "pi", r.Skin },
            { "al", r.Tall },
            { "an", r.Wide },
            { "ald", r.VillageName },
        });
        return $"Se muda a {@base.Name}";
    }

    /// <summary>Contrata a [name] con [trade] en [base] y le da la tarea [task].</summary>
    public FarmHand ProbeHire(long @base, string name, HandTrade trade, long tint, string task)
    {
        var from = $"prueba:{name}";
        if (!_state.Hands.Values.Any((FarmHand h2) => h2.From == from))
        {
            _request(new DartMap<string, object>
            {
                { "k", "contratar" },
                { "b", @base },
                { "n", name },
                { "co", tint },
                { "de", from },
                { "of", trade.EnumName },
            });
        }
        var h = ((FarmHand)(object)_state.Hands.Values.Where((FarmHand h2) => h2.From == from).FirstOrNull);
        if ((h is not null) && (h.Task_ != task))
        {
            _request(new DartMap<string, object> { { "k", "tarea" }, { "h", h.Id }, { "ta", task } });
        }
        return h;
    }

    /// <summary>La tarea de la criatura de semilla [seed] (como con E).</summary>
    public void ProbeTask(long seed, string task)
    {
        _tasks[seed] = task;
    }

    /// <summary>Quién se ve trabajando y dónde (criaturas y gente).</summary>
    public IEnumerable<(Vector3 At, string Who)> ProbeShown
    {
        get => _shownHelpers();
    }

    /// <summary>El viaje de estación de [who]: la estación y si la atiende.</summary>
    public (bool Attending, long Station)? ProbeTrip(string who)
    {
        var t = (_crafting is { } t155_ ? t155_.Crew.TripOf(who) : default(CraftTrip));
        if (t is not null)
        {
            return (Attending: t.Attending, Station: t.Station);
        }
        long? r = (_crafting is { } t156_ ? t156_.Crew.Remote.Get(who) : default(long?));
        return (r is null) ? ((bool Attending, long Station)?)(null) : ((bool Attending, long Station)?)((Attending: true, Station: r.Value));
    }

    /// <summary>La gente contratada que se ve ahora y dónde está (las pruebas).</summary>
    public IEnumerable<(Vector3 At, FarmHand H)> HandsShown
    {
        get => (_handsView is { } t157_ ? t157_.Shown : default(IEnumerable<(Vector3 At, FarmHand H)>)) ?? new DartList<(Vector3 At, FarmHand H)>();
    }

    /// <summary>Ya vive en una base (la aldea no la dibuja).</summary>
    public bool IsRecruited(string villagerId)
    {
        return _state.Moved(villagerId);
    }

    /// <summary>La base más cercana a ti (≤ 2 000 u), o la del establo.</summary>
    public BuildBase _nearestBase()
    {
        BuildBase best = default;
        double d = StableHelp.AwakeReach;
        foreach (var b in Build().Bases.Values)
        {
            double x = b.Center.DistanceTo(_pos);
            if (x < d && (!Build().IsWork(b.Id)))
            {
                d = x;
                best = b;
            }
        }
        return best ?? (StableBase is { } t158_ ? t158_() : default(BuildBase));
    }

    /// <summary>Afuera contigo: la que pesca alarga la ventana de clavar (§9.2).</summary>
    public double FishingScale()
    {
        var c = (Party is { } t160_ ? t160_().Out : default(Companion));
        if ((c is null) || (!JobsOf(c).Contains(FarmJob.Fish)))
        {
            return 1.0;
        }
        return 1L + HelperJobs.FishingBonus;
    }

    public void _updateHelpers()
    {
        var p = (Party is { } t161_ ? t161_() : default(CompanionParty));
        double now = _age;
        if (_helpedUntil < 0L)
        {
            _helpedUntil = now;
        }
        long trips = StableHelp.TripsBetween(_helpedUntil, now);
        if (trips <= 0)
        {
            return;
        }
        _helpedUntil = now;
        long n = System.Math.Min(trips, 5L);
        // Las compañeras del establo, en la base del establo.
        var @base = (StableBase is { } t162_ ? t162_() : default(BuildBase));
        if ((p is not null) && (@base is not null) && p.Stable.IsNotEmpty && @base.Center.DistanceTo(_pos) <= StableHelp.AwakeReach)
        {
            var mine = p.Stable.Take(HelperJobs.MaxPerBase - _state.HandsAt(@base.Id).Length).ToList();
            _work(@base, n, D.Build(new DartList<(Companion Bond, long Hearts, DartSet<FarmJob> Jobs, long Level, long Seed)>(), l163_ =>
            {
                foreach (var c in mine)
                {
                    l163_.Add((Bond: c, Hearts: c.Hearts, Jobs: _activeOf(c), Level: c.Strength, Seed: c.Genome.Seed));
                }
            }));
        }
        // La gente que contraté, en su base (§9.6).
        var byBase = new DartMap<long, DartList<FarmHand>>();
        foreach (var h in _state.Hands.Values)
        {
            if (h.Who == _me)
            {
                byBase.PutIfAbsent(h.Base, () => new DartList<FarmHand>()).Add(h);
            }
        }
        foreach (var e in byBase.Entries)
        {
            var b = Build().Bases[D.L(e.Key)];
            if ((b is null) || b.Center.DistanceTo(_pos) > StableHelp.AwakeReach)
            {
                continue;
            }
            _work(b, n, D.Build(new DartList<(Companion Bond, long Hearts, DartSet<FarmJob> Jobs, long Level, long Seed)>(), l164_ =>
            {
                foreach (var h in ((DartList<FarmHand>)(object)e.Value))
                {
                    l164_.Add((Bond: (Companion)(null), Hearts: 0L, Jobs: h.Jobs, Level: HelperJobs.PeopleLevel, Seed: h.Id * 7919));
                }
            }));
        }
    }

    /// <summary>
    /// [n] vueltas de 120 s de [who] en [base] (§9.3): Minar y Pescar al
    /// cofre; lo de la huerta y los corrales, un pedido `ayudar`.
    /// </summary>
    public void _work(BuildBase @base, long n, DartList<(Companion Bond, long Hearts, DartSet<FarmJob> Jobs, long Level, long Seed)> who)
    {
        double now = _age;
        var items = new DartMap<string, long>();
        bool water = false;
        bool carry = false;
        bool sow = false;
        long grow = 0;
        long till = 0;
        bool night = Camp.NightFactor > 0.5;
        var pond = _waterNear(@base);
        long slot = D.Floor((now / StableHelp.Interval));
        foreach ((Companion Bond, long Hearts, DartSet<FarmJob> Jobs, long Level, long Seed) w in who)
        {
            var jobs = w.Jobs;
            for (long k = 0; k < n; k++)
            {
                long roll = PlantsLib.MixRoll(w.Seed, slot - k, 0x6a7aL);
                void add(DartMap<string, long> m)
                {
                    foreach (var e in m.Entries)
                    {
                        items[((string)(object)e.Key)] = (items.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
                    }
                }
                if (jobs.Contains(FarmJob.Mine))
                {
                    add(HelperJobs.MineTrip(w.Level, w.Hearts, roll));
                }
                if (jobs.Contains(FarmJob.Fish))
                {
                    add(HelperJobs.FishTrip(pond, w.Level, roll, night: night));
                }
            }
            if (jobs.Contains(FarmJob.Water))
            {
                water = true;
            }
            if (jobs.Contains(FarmJob.Carry))
            {
                carry = true;
            }
            if (jobs.Contains(FarmJob.Sow))
            {
                sow = true;
            }
            if (jobs.Contains(FarmJob.Till))
            {
                till += HelperJobs.TillPerTrip * n;
            }
            if (jobs.Contains(FarmJob.Cultivate))
            {
                grow = System.Math.Max(grow, w.Level);
            }
            // Vínculo por trabajar (+1 cada 10 vueltas; nunca baja).
            var c = w.Bond;
            if ((c is not null) && jobs.IsNotEmpty)
            {
                long before = _trips.Get(w.Seed) ?? 0;
                _trips[w.Seed] = before + n;
                long bond = HelperJobs.BondFrom(before, before + n);
                if (bond > 0)
                {
                    c.Bond = System.Math.Min(100.0, c.Bond + bond);
                }
            }
        }
        _savePlayer();
        if (items.IsNotEmpty)
        {
            if (ToChest is { } t165_) t165_(@base.Id, items);
        }
        // Cosechar y cuidar solo si hay cofre con lugar adonde llevarlo.
        if (!_chestRoom(@base.Id))
        {
            grow = 0L;
            carry = false;
        }
        if (carry)
        {
            _feedPens(@base.Id);
        }
        if ((!water) && (grow == 0) && (!carry) && (!sow) && (till == 0))
        {
            return;
        }
        _request(D.Build(new DartMap<string, object>(), l166_ =>
        {
            l166_["k"] = "ayudar";
            l166_["b"] = @base.Id;
            l166_["regar"] = water;
            l166_["cultivar"] = grow;
            l166_["cargar"] = carry;
            if (sow)
            {
                l166_["sembrar"] = true;
            }
            if (till > 0)
            {
                l166_["arar"] = till;
            }
        }));
    }

    /// <summary>
    /// El agua más cercana a ≤ 30 u del centro de [b] (para pescar), una
    /// vez por base.
    /// </summary>
    public FishWater _waterNear(BuildBase b)
    {
        if (_baseWater.ContainsKey(b.Id))
        {
            return _baseWater[b.Id];
        }
        var w = Game.FlightWorld;
        FishWater got = default;
        var f = b.Frame;
        foreach (double r in DartList<double>.Of(new double[] { 8.0, 16.0, 24.0, HelperJobs.FishReach }))
        {
            for (long k = 0; k < 16 && (got is null); k++)
            {
                double a = (k * System.Math.PI) / 8L;
                var d = f.ToWorld(System.Math.Cos(a) * r, System.Math.Sin(a) * r).Normalized();
                if (!w.IsWater(d))
                {
                    continue;
                }
                got = FishCatalog.WaterOf(surfaceAboveSea: 0.0, depth: w.SeaRadius - w.FloorRadius(d));
            }
            if (got is not null)
            {
                break;
            }
        }
        return _baseWater[b.Id] = got;
    }

    /// <summary>
    /// Encadena la granja al escondite de teselas de hierba (lo usa también
    /// el pico): sobre la tierra arada no crece pasto. Se mira de nuevo solo
    /// cuando cambia lo arado.
    /// </summary>
    public void _hookGrass()
    {
        var g = Game.GrassTiles;
        if (g is null)
        {
            return;
        }
        bool dirty = false;
        if (!D.Identical(g.HiddenAt, _grassHook))
        {
            _grassPrev = g.HiddenAt;
            g.HiddenAt = _grassHook;
            dirty = true;
        }
        long key = DartObject.HashAll(D.Build(new DartList<object>(), l167_ =>
        {
            foreach (var e in _state.Plots.Entries)
            {
                l167_.Add(DartObject.Hash(D.L(e.Key), ((DartMap<long, PlotState>)(object)e.Value).Length));
            }
        }));
        if (key != _grassKey)
        {
            _grassKey = key;
            dirty = true;
        }
        if (dirty)
        {
            g.RefreshHidden();
        }
    }

    /// <summary>
    /// Guardia del pico (`picar.md`, §4.2): hay una celda arada a ≤
    /// [reach] de [center] (en el plano de la base).
    /// </summary>
    public bool PlotNear(Vector3 center, double reach)
    {
        if (_addingSoil || _state.Plots.IsEmpty)
        {
            return false;
        }
        var b = Build();
        foreach (var e in _state.Plots.Entries)
        {
            var @base = b.Bases[D.L(e.Key)];
            if ((@base is null) || ((DartMap<long, PlotState>)(object)e.Value).IsEmpty)
            {
                continue;
            }
            if (@base.Center.DistanceTo(center) > 60L)
            {
                continue;
            }
            (double H, double X, double Z) l = @base.Frame.ToLocal(center);
            if (PlotRules.Near(((DartMap<long, PlotState>)(object)e.Value).Keys, l.X, l.Z, reach))
            {
                return true;
            }
        }
        return false;
    }

    public bool _grassHidden(Vector3 center)
    {
        if ((_grassPrev is { } t168_ ? t168_(center) : default(bool?)) ?? false)
        {
            return true;
        }
        if (_state.Plots.IsEmpty)
        {
            return false;
        }
        var b = Build();
        foreach (var e in _state.Plots.Entries)
        {
            var @base = b.Bases[D.L(e.Key)];
            if (@base is null)
            {
                continue;
            }
            if (@base.Center.DistanceTo(center) > 40L)
            {
                continue;
            }
            (double H, double X, double Z) l = @base.Frame.ToLocal(center);
            if (PlotRules.CoversTile(((DartMap<long, PlotState>)(object)e.Value).Keys, l.X, l.Z))
            {
                return true;
            }
        }
        return false;
    }

    public void _updateRain(double dt)
    {
        System.Func<Vector3, double> rain = RainAt;
        if (rain is null)
        {
            return;
        }
        _rainT -= dt;
        if (_rainT > 0L)
        {
            return;
        }
        _rainT = PlotRules.RainEvery;
        // La regadera se llena sola bajo la lluvia.
        if (rain(_pos) >= PlotRules.RainMin && _can < _canMax)
        {
            _can = _canMax;
            _savePlayer();
        }
        if (!_authorityHere)
        {
            return;
        }
        var b = Build();
        foreach (long id in _state.Plots.Keys.ToList())
        {
            var @base = b.Bases[id];
            if ((@base is null) || rain(@base.Center) < PlotRules.RainMin)
            {
                continue;
            }
            var c = _authority.Rain(id, _age);
            if (c is not null)
            {
                _broadcast(DartList<DartMap<string, object>>.Of(new DartMap<string, object>[] { c }));
            }
        }
    }

    public void _sync(double dt)
    {
        var v = _view;
        if (v is null)
        {
            return;
        }
        _syncT -= dt;
        if ((_shownRev == _state.Revision) && _syncT > 0L)
        {
            return;
        }
        _shownRev = _state.Revision;
        _syncT = 1.0;
        var cam = Game.CameraPosition;
        double now = _age;
        var b = Build();
        var keep = new DartSet<object>();
        foreach (var entry in _state.Plots.Entries)
        {
            var @base = b.Bases[D.L(entry.Key)];
            if ((@base is null) || @base.Center.DistanceTo(cam) > _drawRange)
            {
                continue;
            }
            bool shadow = @base.Center.DistanceTo(cam) < _shadowRange;
            foreach (var e in ((DartMap<long, PlotState>)(object)entry.Value).Entries)
            {
                (string, long, long) key = ("huerta", @base.Id, D.L(e.Key));
                keep.Add(key);
                var (i, j) = PlotRules.Unkey(D.L(e.Key));
                float[] recs = _plotRecords(@base, i, j, ((PlotState)(object)e.Value), now);
                double born = _shown.PutIfAbsent(key, () => v.Clock);
                v.Put(key, recs, D.DivInt(recs.Length, _stride), shadow: shadow, born: born);
            }
        }
        foreach (var entry in _state.Plots.Entries)
        {
            var @base = b.Bases[D.L(entry.Key)];
            if ((@base is null) || ((DartMap<long, PlotState>)(object)entry.Value).IsEmpty)
            {
                continue;
            }
            if (@base.Center.DistanceTo(cam) > _drawRange)
            {
                continue;
            }
            (string, long, long) key = ("borde", @base.Id, _state.Revision);
            keep.Add(key);
            if (_shown.ContainsKey(key))
            {
                continue;
            }
            float[] recs = _borderRecords(@base, ((DartMap<long, PlotState>)(object)entry.Value).Keys);
            double born = _shown.PutIfAbsent(key, () => v.Clock - 10L);
            v.Put(key, recs, D.DivInt(recs.Length, _stride), shadow: @base.Center.DistanceTo(cam) < _shadowRange, born: born);
        }
        foreach (var entry in _state.Marks.Entries)
        {
            var @base = b.Bases[D.L(entry.Key)];
            if ((@base is null) || @base.Center.DistanceTo(cam) > _drawRange)
            {
                continue;
            }
            bool shadow = @base.Center.DistanceTo(cam) < _shadowRange;
            foreach (long k in ((DartSet<long>)(object)entry.Value))
            {
                (string, long, long) key = ("estaca", @base.Id, k);
                keep.Add(key);
                var (i, j) = PlotRules.Unkey(k);
                float[] rec = _record(_cell(@base, i, j), 1.0, FarmView.Stake, yaw: D.Mod((k * 1.7), 6.28));
                double born = _shown.PutIfAbsent(key, () => v.Clock);
                v.Put(key, rec, 1L, shadow: shadow, born: born);
            }
        }
        foreach (var c in _state.Cages.Values)
        {
            if (c.At.DistanceTo(cam) > _drawRange)
            {
                continue;
            }
            (string, long) key = ("jaula", c.Id);
            keep.Add(key);
            var up = c.At.Normalized();
            var x = _cageAxis(c);
            var z = x.Cross(up);
            z.Normalize();
            float[] rec = _record((At: c.At, Ground: true, Up: up, X: x, Z: z), 1.0, FarmView.Cage);
            double born = _shown.PutIfAbsent(key, () => v.Clock);
            v.Put(key, rec, 1L, shadow: c.At.DistanceTo(cam) < _shadowRange, born: born);
        }
        foreach (var k in _shown.Keys.ToList())
        {
            if (!keep.Contains(k))
            {
                v.Remove(k);
                _shown.RemoveOrNull(k);
            }
        }
    }

    /// <summary>
    /// El marco del lado [e] del borde (§4.7): en el suelo del medio del
    /// lado, con x a lo largo del lado.
    /// </summary>
    public (Vector3 At, bool Ground, Vector3 Up, Vector3 X, Vector3 Z) _edgeFrame(BuildBase @base, (long Dx, long Dz, long I, long J) e)
    {
        (Vector3 At, bool Ground, Vector3 Up, Vector3 X, Vector3 Z) c = _cell(@base, e.I, e.J);
        const double h = 0.35;
        var at = c.At + (c.X * (e.Dx * h)) + (c.Z * (e.Dz * h));
        return (e.Dx != 0) ? (At: at, Ground: c.Ground, Up: c.Up, X: c.Z, Z: -c.X) : (At: at, Ground: c.Ground, Up: c.Up, X: c.X, Z: c.Z);
    }

    public float[] _borderRecords(BuildBase @base, IEnumerable<long> cells)
    {
        var edges = BedBorder.Of(cells).Fence;
        float[] all = new float[edges.Length * _stride];
        for (long k = 0; k < edges.Length; k++)
        {
            all.SetAll(k * _stride, _record(_edgeFrame(@base, edges[k]), 1.0, FarmView.Border));
        }
        return all;
    }

    public void _syncBorderSolids()
    {
        var b = Build();
        var near = D.Build(new DartSet<long>(), l169_ =>
        {
            foreach (var e in _state.Plots.Entries)
            {
                if (((DartMap<long, PlotState>)(object)e.Value).IsNotEmpty && ((b.Bases[D.L(e.Key)] is { } t170_ ? t170_.Center.DistanceTo(_pos) : default(double?)) ?? 1e9) < 60L)
                {
                    l169_.Add(D.L(e.Key));
                }
            }
        });
        if ((_borderRev == _state.Revision) && (near.Length == _borderBases.Length) && near.ContainsAll(_borderBases))
        {
            return;
        }
        _borderRev = _state.Revision;
        var w = Game.FlightWorld;
        foreach (long id in _borderBases.Difference(near))
        {
            w.Obstacles.Remove(("granja", "borde", id));
        }
        var o171_ = _borderBases;
        o171_.Clear();
        o171_.AddAll(near);
        foreach (long id in near)
        {
            var @base = b.Bases[id];
            w.Obstacles.Put(("granja", "borde", id), BedBorder.Solids(_state.Plots[id].Keys, ((long Dx, long Dz, long I, long J) e) =>
            {
                (Vector3 At, bool Ground, Vector3 Up, Vector3 X, Vector3 Z) f = _edgeFrame(@base, e);
                return (Along: f.X, At: f.At, Up: f.Up);
            }));
        }
    }

    public float[] _plotRecords(BuildBase b, long i, long j, PlotState p, double now)
    {
        (Vector3 At, bool Ground, Vector3 Up, Vector3 X, Vector3 Z) c = _cell(b, i, j);
        DartList<float[]> @out = new DartList<float[]>();
        bool wet = p.WetAt(now);
        @out.Add(_record(c, 1.0, FarmView.Soil, tint: wet ? FarmMeshes.WetTint : Vector3.Create(1.0, 1.0, 1.0)));
        var def = p.Def;
        if (def is not null)
        {
            double g = p.Growth(now);
            // Cada celda gira la planta distinto (por su clave): no se ven
            // todas iguales.
            double yaw = D.Mod((PlotRules.Key(i, j) * 2.399963), (2L * System.Math.PI));
            double leaves = (0.25 + 0.75 * g) * 1.5;
            const double soil = 0.04;
            @out.Add(_record(c, leaves, FarmView.Leaves, yaw: yaw, lift: soil));
            if (g > 0.5)
            {
                double k = D.Clamp((double)((g - 0.5) / 0.5), 0.05, 1.0);
                long col = def.Color;
                @out.Add(_record(c, leaves * k, FarmView.Fruit, yaw: yaw, lift: soil + 0.12 * leaves * (1L - k), tint: Vector3.Create((double)((D.Shr(col, 16)) & 255) / 255, (double)((D.Shr(col, 8)) & 255) / 255, (double)(col & 255) / 255)));
            }
        }
        float[] all = new float[@out.Length * _stride];
        for (long k = 0; k < @out.Length; k++)
        {
            all.SetAll(k * _stride, @out[k]);
        }
        return all;
    }

    public float[] _record((Vector3 At, bool Ground, Vector3 Up, Vector3 X, Vector3 Z) c, double scale, long proto, double yaw = 0.0, double lift = 0.0, Vector3 tint = null)
    {
        double cy = System.Math.Cos(yaw);
        double sy = System.Math.Sin(yaw);
        var x = (c.X * cy) + (c.Z * sy);
        var z = (c.Z * cy) - (c.X * sy);
        var at = c.At + (c.Up * lift);
        var m = Matrix4.Columns(Vector4.Create(x.X * scale, x.Y * scale, x.Z * scale, 0.0), Vector4.Create(c.Up.X * scale, c.Up.Y * scale, c.Up.Z * scale, 0.0), Vector4.Create(z.X * scale, z.Y * scale, z.Z * scale, 0.0), Vector4.Create(at.X, at.Y, at.Z, 1.0));
        float[] r = PieceRecords.Record(m, proto, tint: tint, height: 0.2);
        // Lejos se desvanece entre 60 y 80 u (§11).
        r[17] = (float)(60.0);
        r[18] = (float)(80.0);
        return r;
    }

    // ── Pedidos y cambios (§10) ────────────────────────────────────────
    public void _request(DartMap<string, object> req)
    {
        var s = Coop.Session;
        if ((s is null) || s.IsHost)
        {
            var c = _authority.Decide(req, now: _age, who: _me);
            if (c is null)
            {
                _refused(req);
                return;
            }
            _broadcast(DartList<DartMap<string, object>>.Of(new DartMap<string, object>[] { c }));
        }
        else
        {
            s.SendGame(new DartMap<string, object> { { "k", "grpedido" }, { "r", req } });
        }
    }

    /// <summary>El anfitrión aplica y reparte.</summary>
    public void _broadcast(DartList<DartMap<string, object>> changes)
    {
        _applyAll(changes);
        var s = Coop.Session;
        if ((s is not null) && changes.IsNotEmpty)
        {
            s.SendGame(new DartMap<string, object> { { "k", "grcambios" }, { "c", changes } });
        }
    }

    public void _refused(DartMap<string, object> r)
    {
        switch (r["k"])
        {
            case "arar":
                Camp.Say("No se pudo arar");
                break;
            case "sembrar":
                Camp.Say("No se pudo sembrar");
                break;
            case "estacar":
                Camp.Say("Aquí no va una estaca (huerta llena o algo construido)");
                break;
            case "saco":
                Camp.Say("El saco de esa semilla está lleno");
                break;
            case "contratar":
                Camp.Say("No se pudo contratar");
                break;
            case "armar":
                Camp.Say($"Ya hay {CageRules.MaxPerWorld} jaulas en este mundo");
                break;
            case "soltar":
                Camp.Say("No se pudo soltar aquí");
                break;
            case "alimentar":
                Camp.Say("Ahora no quiere comer");
                break;
            case "encerrar":
                _asked.Remove(D.WholeOrNull(r["i"]));
                break;
        }
    }

    public void _applyAll(DartList<DartMap<string, object>> changes)
    {
        foreach (var c in changes)
        {
            long? s = D.WholeOrNull(c["s"]);
            if ((s is not null) && s.Value <= _state.Seq)
            {
                continue;
            }
            _apply(c);
        }
    }

    public void _apply(DartMap<string, object> c)
    {
        var fx = _state.Apply(c, me: _me);
        _dirty = true;
        if (D.Eq(c["k"], "ida"))
        {
            if (_wild is { } t174_) t174_.Remove(D.Whole(c["i"]), dies: D.Eq(c["m"], "cazar"));
        }
        if ((D.Eq(c["k"], "comida")) && (D.Eq(c["j"], _me)) && !D.Eq(c["ay"], true))
        {
            Camp.Say((c["cr"] is not null) ? "¡Nació una cría!" : _fedText(c));
        }
        if ((D.Eq(c["k"], "entra")) && (c["g"] is not null))
        {
            long g = D.Whole(c["g"]);
            if (_wild is { } t175_) t175_.Remove(g);
            _asked.Remove(g);
        }
        if (fx.Spent.IsNotEmpty)
        {
            Camp.Spend(fx.Spent);
        }
        // Faenado: se desvanece y el botín cae donde estaba.
        if ((D.Eq(c["k"], "faenado")) && fx.Gained.IsNotEmpty)
        {
            var body = (_pens is { } t177_ && t177_.Bodies[D.Whole(c["pen"])] is { } t176_ ? t176_[D.Whole(c["a"])] : default(PenBody));
            var at = (body is { } t178_ ? t178_.At : default(Vector3)) ?? _pos;
            Camp.DropLoot(fx.Gained, at, seed: D.Whole(c["a"]));
            Camp.Say(D.Build(new DartList<string>(), l179_ =>
            {
                foreach (var e in fx.Gained.Entries)
                {
                    l179_.Add($"{Items.Of(((string)(object)e.Key)).Name} ×{D.L(e.Value)}");
                }
            }).Join(", "));
            return;
        }
        System.Action<long, DartMap<string, long>> chest = ToChest;
        if ((D.Eq(c["k"], "ayudado")) && fx.Gained.IsNotEmpty && (chest is not null))
        {
            chest(D.Whole(c["b"]), fx.Gained);
            return;
        }
        // Cazado: el botín cae donde murió (dueño, 2026-12-13), no a la
        // mochila.
        if ((D.Eq(c["k"], "ida")) && (D.Eq(c["m"], "cazar")) && fx.Gained.IsNotEmpty && (D.IsList(c["p"])) && ((D.AsList<object>(c["p"])).Length == 3))
        {
            var p = D.AsList<object>(c["p"]);
            var body = Vector3.Create((D.Num(p[0])), (D.Num(p[1])), (D.Num(p[2])));
            Camp.DropLoot(fx.Gained, body, seed: D.Whole(c["i"]));
            Camp.Say(D.Build(new DartList<string>(), l180_ =>
            {
                foreach (var e in fx.Gained.Entries)
                {
                    l180_.Add($"{Items.Of(((string)(object)e.Key)).Name} ×{D.L(e.Value)}");
                }
            }).Join(", "));
            return;
        }
        if (fx.Gained.IsNotEmpty)
        {
            Camp.Receive(fx.Gained);
            Camp.Say(D.Build(new DartList<string>(), l181_ =>
            {
                foreach (var e in fx.Gained.Entries)
                {
                    l181_.Add($"{Items.Of(((string)(object)e.Key)).Name} ×{D.L(e.Value)}");
                }
            }).Join(", "));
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
        if (s is null)
        {
            _gotWorld = false;
            return;
        }
        if (!s.IsHost)
        {
            _gotWorld = false;
            s.SendGame(new DartMap<string, object> { { "k", "grhola" } });
        }
    }

    public bool _onGame(long from, DartMap<string, object> d)
    {
        var k = d["k"];
        if ((!(k is string)) || (!DartString.StartsWith(((string)k), "gr")))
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
            case "grpedido":
                if (!s.IsHost)
                {
                    return true;
                }
                var r = ((D.AsMap<object, object>(d["r"])) is { } t182_ ? t182_.Cast<string, object>() : default(DartMap<string, object>));
                if (r is null)
                {
                    return true;
                }
                var c = _authority.Decide(r, now: _age, who: $"{from}");
                if (c is not null)
                {
                    _broadcast(DartList<DartMap<string, object>>.Of(new DartMap<string, object>[] { c }));
                }
                break;
            case "grcambios":
                if (s.IsHost)
                {
                    return true;
                }
                _applyAll(D.Build(new DartList<DartMap<string, object>>(), l183_ =>
                {
                    foreach (var c2 in (D.AsList<object>(d["c"])) ?? new DartList<object>())
                    {
                        l183_.Add((D.AsMap<object, object>(c2)).Cast<string, object>());
                    }
                }));
                break;
            case "grhola":
                if (!s.IsHost)
                {
                    return true;
                }
                s.SendGame(new DartMap<string, object> { { "k", "grmundo" }, { "para", $"{from}" }, { "w", _state.ToJson() } });
                break;
            case "grmundo":
                if (s.IsHost || (!D.Eq(d["para"], $"{s.LocalId}")) || _gotWorld)
                {
                    return true;
                }
                _gotWorld = true;
                _resetState();
                var w = ((D.AsMap<object, object>(d["w"])) is { } t184_ ? t184_.Cast<string, object>() : default(DartMap<string, object>));
                if (w is not null)
                {
                    _state.LoadJson(w);
                }
                break;
        }
        return true;
    }
}

public sealed partial class Tool : DartEnum
{
    public static readonly Tool Hoe = new("hoe", 0);
    public static readonly Tool Seed = new("seed", 1);
    public static readonly Tool Can = new("can", 2);
    public static readonly Tool Bucket = new("bucket", 3);

    public static readonly DartList<Tool> Values = DartList<Tool>.Unmodifiable(new Tool[] { Hoe, Seed, Can, Bucket });

    private Tool(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}
