// Traducido de features/building/presentation/building_controller.dart.
#nullable disable
namespace Worldloom.Features.Building.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>Qué panel de la fase 9 está abierto.</summary>
public sealed partial class BuildPanel : DartEnum
{
    public static readonly BuildPanel Chest = new("chest", 0);
    public static readonly BuildPanel Travel = new("travel", 1);
    public static readonly BuildPanel Gear = new("gear", 2);
    public static readonly BuildPanel Bags = new("bags", 3);
    /// <summary>El panel de una estación (`estaciones.md` §4).</summary>
    public static readonly BuildPanel Station = new("station", 4);

    public static readonly DartList<BuildPanel> Values = DartList<BuildPanel>.Unmodifiable(new BuildPanel[] { Chest, Travel, Gear, Bags, Station });

    private BuildPanel(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Una pieza mostrada: su registro, en qué capa y desde cuándo.</summary>
public partial class Shown
{
    public readonly long Base;
    public PieceRecord Piece;
    public readonly double Born;
    /// <summary>Animación de entrada (0..1) o de salida (−1: no se va).</summary>
    public double Grow = 1.0;
    /// <summary>Animación de entrada (0..1) o de salida (−1: no se va).</summary>
    public double Dying = -1.0;
    public bool Shadow = false;
    public double PlantGrowth = -1.0;
    public bool Lit = false;
    /// <summary>El giro de la flecha de la veleta (`construccion.md` §5.4).</summary>
    public double Vane = 0.0;

    public Shown(long @base, PieceRecord piece, double born)
    {
        this.Base = @base;
        this.Piece = piece;
        this.Born = born;
    }
}

/// <summary>
/// La fase 9 en el juego (`construccion.md`): bases, modo construcción con
/// cámara libre, deshacer de la sala, cofres, macetas, establo con
/// compañeras que ayudan, viaje rápido y equipo del ave. Se engancha como
/// la fase 3 (`onBuildFrame`) y usa su inventario.
/// </summary>
public partial class BuildingController : ChestHost
{
    public static readonly DayCycle _cycle = new DayCycle();
    public const long PageSize = 9;
    /// <summary>`--prueba-obra`: arma la obra de prueba, la recorre y saca las vistas.</summary>
    public static bool Probe = false;
    /// <summary>
    /// `--prueba-casas &lt;carpeta&gt;`: en vez de la obra de prueba, arma las
    /// casas de [TownHouses] y las fotografía (`aldeas_y_liga.md` §17.6).
    /// </summary>
    public static bool TownProbe = false;
    /// <summary>Carpeta de `prueba_obra.txt` y de las vistas (null: donde se abrió).</summary>
    public static string ProbeDir;
    public const long MaxPlans = 40;
    public const long _scaffoldGroup = 32;
    // ── Pisar lo construido (§7) ───────────────────────────────────────
    public static readonly (string, long) _floorKey = ("obra", 0L);
    public static readonly (string, string) _rainKey = ("obra", "lluvia");
    /// <summary>El de la partida que se ve (para `--foto-equipo`).</summary>
    public static BuildingController Live;
    public static readonly DartMap<string, Vector4> _amuletColor = new DartMap<string, Vector4>
    {
        { GearItems.AmuletoSaciedad, Vector4.Create(0.9, 0.35, 0.4, 1.0) },
        { GearItems.AmuletoAliento, Vector4.Create(0.45, 0.8, 0.95, 1.0) },
        { GearItems.AmuletoPlaneo, Vector4.Create(0.6, 0.9, 0.45, 1.0) },
    };
    /// <summary>El borde de las bases y el aviso al cruzarlo (§4.1).</summary>
    public readonly WorldGame Game;
    public readonly CoopController Coop;
    public readonly CampController Camp;
    public readonly CreatureController Creatures;
    public readonly BuildingStore _store;
    /// <summary>Modo construcción (B).</summary>
    public readonly ValueNotifier<bool> Active = new ValueNotifier<bool>(false);
    /// <summary>Sube cuando hay que rearmar la barra o un panel.</summary>
    public readonly ValueNotifier<long> Revision = new ValueNotifier<long>(0L);
    /// <summary>Aviso de la tecla E (o del modo construcción) abajo.</summary>
    public readonly ValueNotifier<string> Hint = new ValueNotifier<string>(null);
    /// <summary>Panel abierto (cofre, viaje, ave, alforjas).</summary>
    public readonly ValueNotifier<BuildPanel> Panel = new ValueNotifier<BuildPanel>(null);
    /// <summary>0..1: negro del viaje rápido.</summary>
    public readonly ValueNotifier<double> Fade = new ValueNotifier<double>(0.0);
    /// <summary>Pieza elegida (índice en [Pieces.all]).</summary>
    public readonly ValueNotifier<long> Selected = new ValueNotifier<long>(0L);
    // ── Estado ─────────────────────────────────────────────────────────
    public BuildState _state = new BuildState();
    private BuildAuthority _authorityLate;
    private bool _authorityLateSet;
    public BuildAuthority _authority
    {
        get
        {
            if (!_authorityLateSet) { _authorityLate = _newAuthority(); _authorityLateSet = true; }
            return _authorityLate;
        }
        set { _authorityLate = value; _authorityLateSet = true; }
    }
    public long? _seed;
    public BuildingView _view;
    public StableWalkers _walkers;
    public bool _disposed = false;
    public bool _worldDirty = false;
    public bool _playerDirty = false;
    public double _clock = 0.0;
    public double _worldSaveAt = 0.0;
    public object _sessionSeen;
    public bool _gotWorld = false;
    public readonly global::Worldloom.Features.Creatures.Domain.Gear Gear = new global::Worldloom.Features.Creatures.Domain.Gear();
    /// <summary>En qué base está tu establo, por semilla.</summary>
    public readonly DartMap<long, long> _stableBase = new DartMap<long, long>();
    /// <summary>Hasta qué hora del mundo ya se contaron las ayudas.</summary>
    public double _helpedUntil = -1.0;
    /// <summary>Si este mundo es del jugador (`coop.md` §9).</summary>
    public WorldOwner _owner;
    public double _vanesAt = 0.0;
    // ── El cuadro ──────────────────────────────────────────────────────
    public readonly Vector3 _pos = new Vector3(default(Vector3.CtorZero));
    public Vector3 _up = Vector3.Create(0.0, 1.0, 0.0);
    public double _pickT = 0.0;
    /// <summary>
    /// Otros sistemas de la base que corren tras su cuadro (las estaciones,
    /// `estaciones.md`).
    /// </summary>
    public readonly DartList<System.Action<double>> AfterFrame = new DartList<System.Action<double>>();
    public ObraProbeRun _probeRun;
    // ── Modo construcción y cámara libre (§5) ─────────────────────────
    public double _freeAmount = 0.0;
    public readonly Vector3 _camEye = new Vector3(default(Vector3.CtorZero));
    public double _camYaw = 0.0;
    public double _camPitch = -0.4;
    public long? _activeBase;
    /// <summary>
    /// La fogata con la que se entró a B: la cámara libre no sale de su
    /// esfera.
    /// </summary>
    public Vector3 _fireAt;
    public double _fireCheckT = 0.0;
    public FlightInput _lastInput = new FlightInput();
    // ── Apuntar y colocar ──────────────────────────────────────────────
    private Hammer _hammerLate;
    private bool _hammerLateSet;
    public Hammer _hammer
    {
        get
        {
            if (!_hammerLateSet) { _hammerLate = new Hammer(this); _hammerLateSet = true; }
            return _hammerLate;
        }
        set { _hammerLate = value; _hammerLateSet = true; }
    }
    /// <summary>El catálogo de piezas (Q con el martillo, C en la vista de obra).</summary>
    public readonly ValueNotifier<bool> Catalog = new ValueNotifier<bool>(false);
    /// <summary>Los planos propios del jugador (§9.3), hasta [maxPlans].</summary>
    public readonly DartList<Blueprint> MyPlans = new DartList<Blueprint>();
    public readonly DartMap<(long, long), long> _scaffoldShown = new DartMap<(long, long), long>();
    public readonly DartMap<long, long> _scaffoldSeen = new DartMap<long, long>();
    // ── El martillo en la mano y las estaciones (§2, §5) ───────────────
    public Node _hammerNode;
    public long _walkBase = -1;
    public long _walkRev = -1;
    public WalkSurfaces _walk;
    public long _rainBase = -1;
    public long _rainRev = -1;
    public WalkSurfaces _rainWalk;
    // ── Usar piezas a pie (E) ──────────────────────────────────────────
    public PieceRecord _usable;
    /// <summary>
    /// Las casas de aldea más cerca de [me] (su aldea, su marco y sus
    /// piezas), para la vista `v3_aldea` de `--prueba-obra`
    /// (`construccion_v3.md` §11). Lo engancha la página.
    /// </summary>
    public System.Func<Vector3, DartList<(BaseFrame Frame, string Name, DartList<(double H, string Type, double X, double Yaw, double Z)> Pieces)>> FolkHousesNear;
    /// <summary>
    /// Mallas de las casas de aldea en la escena (para medir los dibujos en
    /// `--prueba-obra`, `construccion_v3.md` §10). Lo engancha la página.
    /// </summary>
    public System.Func<long> FolkMeshes;
    /// <summary>
    /// La espadilla de una balsa (`balsa_y_viento.md` §4): E la toma. Lo
    /// engancha el controlador de las balsas.
    /// </summary>
    public System.Func<PieceRecord, bool> OnOar;
    /// <summary>Lo que hacen las teclas llevando la espadilla (null: no la llevas).</summary>
    public string HelmHint;
    /// <summary>
    /// El altar de carreras (`carreras_tierra_agua.md` §5): abre las pistas
    /// cercanas y larga una carrera. Lo engancha la página.
    /// </summary>
    public System.Action<Vector3> OnAltar;
    /// <summary>
    /// Abre el panel de la estación [id] (`estaciones.md` §4); true si lo
    /// abrió. Lo engancha el controlador de las estaciones.
    /// </summary>
    public System.Func<long, bool> OnStation;
    /// <summary>
    /// Los muebles con uso que la E puede tomar como objetivo único
    /// (`recursos.md` §5.1): cofre, maceta y establo.
    /// Por qué el lugar no sirve para una pieza (una rueda fuera del río, un
    /// taladro sin veta), y qué piezas ceden la E (`energia_y_maquinas.md`).
    /// </summary>
    public System.Func<PieceDef, Vector3, string> SiteGuard;
    public System.Func<PieceRecord, bool> OfferBlocked;
    /// <summary>Lo que daría la pieza ahí («Aquí genera 6 pulsos»), o null.</summary>
    public System.Func<PieceDef, Vector3, string> SiteHint;
    /// <summary>
    /// El panel de cofres con filtro, orden, pila, nivel y depósito
    /// (`inventario.md`).
    /// </summary>
    private ChestStorage StorageLate;
    private bool StorageLateSet;
    public ChestStorage Storage
    {
        get
        {
            if (!StorageLateSet) { StorageLate = new ChestStorage(this); StorageLateSet = true; }
            return StorageLate;
        }
        set { StorageLate = value; StorageLateSet = true; }
    }
    public long? _chestOpen;
    public readonly DartMap<string, long> _pendingDeposit = new DartMap<string, long>();
    // ── Viaje rápido (§7) ──────────────────────────────────────────────
    public (Vector3, Vector3)? _travelTo;
    public double _travelT = -1.0;
    public TravelSpot _travelDest;
    public ShrineField _shrines;
    public DartSet<long> _awake = new DartSet<long>();
    public double _awakeReadAt = -99.0;
    /// <summary>Bloquea el viaje (zona de pelea, carrera; fases 6 y 12).</summary>
    public System.Func<bool> TravelBlocked;
    /// <summary>A quién le abrió G el equipo: null el ave; si no, la compañera.</summary>
    public Companion _gearOf;
    /// <summary>
    /// Adónde va a trabajar cada compañera del establo (la huerta o el
    /// corral, `granja.md` §9.1); null: pasea. Lo engancha la granja.
    /// </summary>
    public System.Func<Companion, Vector3> HelperWorkPoint;
    /// <summary>
    /// La compañera llegó a su trabajo (`granja.md` §9.3); la engancha la
    /// granja, que hace ahí el trabajo.
    /// </summary>
    public System.Action<Companion, Vector3> HelperOnWork;
    // ── Mostrar (§11) ──────────────────────────────────────────────────
    public readonly DartMap<long, Shown> _shown = new DartMap<long, Shown>();
    public long _shownRev = -1;
    public long _shownLayout = -1;
    /// <summary>Las que entran o salen con su animación (lo demás está quieto).</summary>
    public readonly DartSet<long> _moving = new DartSet<long>();
    /// <summary>Las que cambian solas: veletas, macetas y faroles.</summary>
    public readonly DartList<Shown> _alive = new DartList<Shown>();
    /// <summary>Hay que mirar qué unir: algo cambió desde el último repaso.</summary>
    public bool _bakeDirty = true;
    public readonly DartSet<long> _bakeSelected = new DartSet<long>();
    public readonly DartMap<long, bool> _baseNear = new DartMap<long, bool>();
    public double _plantT = 0.0;
    public bool _nightLit = false;
    /// <summary>
    /// La marca de lo que choca de cada obra (sus piezas y sus puertas) la
    /// última vez que se armó.
    /// </summary>
    public readonly DartMap<long, long> _solidSig = new DartMap<long, long>();
    /// <summary>
    /// Lo horneado en la malla unida de cada obra: id → la pieza tal como
    /// entró (otra máscara es otra pieza).
    /// </summary>
    public readonly DartMap<long, DartMap<long, PieceRecord>> _baked = new DartMap<long, DartMap<long, PieceRecord>>();
    /// <summary>Obras con un horneado en marcha, y desde cuándo cada obra quiere uno.</summary>
    public readonly DartSet<long> _baking = new DartSet<long>();
    public readonly DartMap<long, double> _bakeWanted = new DartMap<long, double>();
    public long _bakeGen = 0;
    public double _bakeT = 0.0;
    /// <summary>
    /// Capas de variante nuevas que se pueden armar en este cuadro (corrida
    /// 16: un plano con 40 cimientos armaba 40 de golpe).
    /// </summary>
    public long _variantBudget = 1;
    /// <summary>Lo que tardó el último horneado (ms) y cuántas piezas llevaba.</summary>
    public double LastBakeMs = 0.0;
    public long LastBakePieces = 0;
    public readonly DartSet<long> _variantLater = new DartSet<long>();
    /// <summary>
    /// La copia de cada obra que viaja con el marco local (origen, x, y, z):
    /// sus registros y choques se arman ahí.
    /// </summary>
    public readonly DartMap<long, BuildBase> _localBases = new DartMap<long, BuildBase>();
    /// <summary>Lo que choca de cada obra que viaja, en su marco local.</summary>
    public readonly DartMap<long, float[]> _carriedSolids = new DartMap<long, float[]>();

    public BuildingController(WorldGame game, CoopController coop, CampController camp, CreatureController creatures, BuildingStore store = null)
    {
        this.Game = game;
        this.Coop = coop;
        this.Camp = camp;
        this.Creatures = creatures;
        this._store = store ?? new BuildingStore();
        Live = this;
        // Lo que crece al jugar (`rendimiento.md` §9).
        MemLog.Size("bases", () => _state.Bases.Length);
        MemLog.Size("piezas", () => _state.Pieces.Length);
        Game.OnBuildFrame = _frame;
        System.Func<(Vector3, Vector3)?> previousSpawn = Game.SpawnSpot;
        Game.SpawnSpot = () => _travelTo ?? (previousSpawn is { } t1_ ? t1_() : default((Vector3, Vector3)?));
        Camp.WorkbenchNear = _workbenchNear;
        Crafting.NearStation = _stationNear;
        _hookHammer();
        // Se incuba junto a una fogata (`criaturas.md` §16.5).
        Creatures.Campfires = () => D.Build(new DartList<(long, Vector3)>(), l3_ =>
        {
            foreach (var p in Camp.Placed)
            {
                if (p.Type == Items.Fogata)
                {
                    l3_.Add((p.Id, p.Position));
                }
            }
        });
        _owner = new WorldOwner(Coop.Gate, () =>
        {
            if (_worldDirty)
            {
                _saveWorld();
            }
        });
        System.Action<long, DartMap<string, object>> previous = Coop.OnGame;
        Coop.OnGame = (long from, DartMap<string, object> data) =>
        {
            if (!_onGame(from, data))
            {
                if (previous is { } t4_) t4_(from, data);
            }
        };
        _loadPlayer();
        D.Unawaited(BuildingView.Create(Game.Scene).Then((BuildingView v) =>
        {
            if (_disposed)
            {
                v.Dispose();
                return;
            }
            _view = v;
            Game.ShareSceneryLook(v.Material);
            _shownRev = _shownLayout = -1L;
        }));
    }

    public BuildState State
    {
        get => _state;
    }

    public global::Worldloom.Features.Inventory.Domain.Inventory Inventory
    {
        get => Camp.Inventory;
    }

    public string _me
    {
        get => $"{((Coop.Session is { } t5_ ? ((long?)t5_.LocalId) : default(long?)) ?? 0)}";
    }

    public bool _authorityHere
    {
        get => (Coop.Session is null) || Coop.Session.IsHost;
    }

    public double _age
    {
        get => Camp.WorldAge;
    }

    /// <summary>
    /// La autoridad de la obra. Engancha también el terreno de cada obra
    /// al estado nuevo, para el apoyo (`construccion_v3.md` §4).
    /// </summary>
    public BuildAuthority _newAuthority()
    {
        _state.SupportGround = (long id) =>
        {
            var f = (_state.Bases[id] is { } t6_ ? t6_.Frame : default(BaseFrame));
            return (f is null) ? (System.Func<double, double, double>)((double x, double z) => -1e9) : (System.Func<double, double, double>)((double x, double z) => ObraLaps.Time<double>("apoyo (terreno)", () => _hammer._groundH(f, x, z)));
        };
        return new BuildAuthority(_state);
    }

    // ── Guardado ───────────────────────────────────────────────────────
    public void _loadPlayer()
    {
        var d = _store.LoadPlayer();
        if (d is null)
        {
            return;
        }
        Gear.LoadJson(d["equipo"]);
        var s = d["establos"];
        if (D.IsMap(s))
        {
            foreach (var e in D.AsMap<object, object>(s).Entries)
            {
                long? k = DartInt.TryParse($"{D.S(e.Key)}");
                var v = e.Value;
                if ((k is not null) && (D.IsNum(v)))
                {
                    _stableBase[k.Value] = D.ToInt(D.Num(v));
                }
            }
        }
        // Planos propios (`construccion.md` §9.3): son del jugador.
        foreach (var p in (D.AsList<object>(d["planos"])) ?? new DartList<object>())
        {
            var bp = Blueprint.FromJson(p);
            if ((bp is not null) && MyPlans.Length < MaxPlans)
            {
                MyPlans.Add(bp);
            }
        }
    }

    public void _savePlayer()
    {
        _playerDirty = false;
        _store.SavePlayer(new DartMap<string, object>
        {
            { "equipo", Gear.ToJson() },
            { "establos", D.Build(new DartMap<string, long>(), l7_ =>
            {
                foreach (var e in _stableBase.Entries)
                {
                    l7_[$"{D.L(e.Key)}"] = D.L(e.Value);
                }
            }) },
            { "planos", D.Build(new DartList<DartMap<string, object>>(), l8_ =>
            {
                foreach (var p in MyPlans)
                {
                    l8_.Add(p.ToJson());
                }
            }) },
        });
    }

    public void _saveWorld()
    {
        _worldDirty = false;
        long? seed = _seed;
        if ((seed is null) || (!_authorityHere) || (!_owner.Mine))
        {
            return;
        }
        _store.SaveWorld(seed.Value, _state.ToJson());
    }

    public void _loadPlanet(long seed)
    {
        if ((_seed is not null) && _worldDirty)
        {
            _saveWorld();
        }
        _seed = seed;
        _owner.Loaded(seed);
        _resetState();
        var d = _store.LoadWorld(seed);
        if ((d is not null) && _owner.Mine && (Coop.Session is null))
        {
            _state.LoadJson(d);
        }
        if (_walkers is { } t9_) t9_.Dispose();
        var o10_ = new StableWalkers(Game.Scene, new FlightCreatureWorld(Game.FlightWorld));
        o10_.WorkPoint = ((Companion c) => (HelperWorkPoint is { } t11_ ? t11_(c) : default(Vector3)));
        o10_.OnWork = ((Companion c, Vector3 at) => { if (HelperOnWork is { } t12_) t12_(c, at); });
        _walkers = o10_;
        _helpedUntil = -1.0;
    }

    /// <summary>
    /// Las veletas cercanas siguen el viento y se mecen con las ráfagas
    /// (§5.4), 5 veces por segundo y a menos de 60 u.
    /// </summary>
    public void _updateVanes(double dt)
    {
        var v = _view;
        if ((v is null) || _clock - _vanesAt < 0.2)
        {
            return;
        }
        _vanesAt = _clock;
        var cam = Game.CameraPosition;
        foreach (var s in _alive)
        {
            if ((s.Piece.Type != Pieces.VeletaCobre) || s.Dying >= 0L)
            {
                continue;
            }
            var b = _state.Bases[s.Base];
            if ((b is null) || b.Center.DistanceTo(cam) > 60L + _state.RadiusOf(b.Id))
            {
                continue;
            }
            if (System.Math.Abs((_vaneAngle(b, s) - s.Vane)) > 0.01)
            {
                _put(v, s);
            }
        }
    }

    /// <summary>
    /// A dónde mira la flecha de la veleta [s]: de donde viene el viento,
    /// con un vaivén que crece con la ráfaga.
    /// </summary>
    public double _vaneAngle(BuildBase b, Shown s)
    {
        var at = b.Frame.ToWorld(s.Piece.X, s.Piece.Z, s.Piece.H);
        double gust = (Game.Weather is { } t13_ ? t13_.WindGustAt(at, _clock) : default(double?)) ?? 0.0;
        double sway = (0.08 + 0.35 * D.Clamp((double)gust, 0.0, 1.0)) * System.Math.Sin(_clock * 2.3 + s.Piece.Id);
        return PieceRecords.VaneAngle(b, s.Piece, WindField.Direction, sway: sway);
    }

    public void _resetState()
    {
        _clearView();
        _state = new BuildState();
        // Los andamios del otro mundo se rearman aunque coincidan.
        var o14_ = _scaffoldSeen;
        o14_.Clear();
        o14_[-1L] = 0L;
        _scaffoldShown.UpdateAll(((long, long) _1, long _2) => -1);
        _authority = _newAuthority();
        _shownRev = _shownLayout = -1L;
        Revision.Value++;
    }

    public void Dispose()
    {
        _disposed = true;
        if (_worldDirty)
        {
            _saveWorld();
        }
        _owner.Dispose();
        if (_playerDirty)
        {
            _savePlayer();
        }
        _clearView();
        if (_view is { } t15_) t15_.Dispose();
        if (_walkers is { } t16_) t16_.Dispose();
        var o17_ = Game;
        o17_.OnBuildFrame = null;
        o17_.FollowOverride(null, null, 0.0);
        Camp.WorkbenchNear = null;
        if (D.Eq(Crafting.NearStation, _stationNear))
        {
            Crafting.NearStation = null;
        }
        if (D.Identical(Live, this))
        {
            Live = null;
        }
        Camp.SwingTools.Remove(BuildMaterials.Martillo);
        if (_hammerNode is { } t19_ && t19_.Parent is { } t18_) t18_.Remove(_hammerNode);
        Game.FlightWorld.Floors.Remove(_floorKey);
        Game.RainRoofs.Remove(_rainKey);
        foreach (var n in DartList<global::Worldloom.Interfaz.ChangeNotifier>.Of(new global::Worldloom.Interfaz.ChangeNotifier[]
        {
            Active,
            Revision,
            Hint,
            Panel,
            Fade,
            Selected,
            Catalog,
        }))
        {
            n.Dispose();
        }
    }

    public void _frame(double dt)
    {
        long? seed = Game.PlanetSeed;
        if (seed is null)
        {
            return;
        }
        if (seed.Value != _seed)
        {
            _loadPlanet(seed.Value);
        }
        _clock += dt;
        // Lo que el equipo del ave cambia de su estamina (§4.2).
        var fx = Gear.Effects;
        Game.BirdStaminaGear = new StaminaGear(max: fx.MaxStamina, cost: fx.SprintCost, regen: fx.StaminaRegen);
        Game.BirdGlideScale = fx.GlideSink;
        _watchSession();
        var rider = Game.LocalState.Rider;
        _pos.SetFrom(rider.Position);
        _up = rider.Up;
        _watchFire(dt);
        _updateFreeCam(dt);
        if (Probe)
        {
            (_probeRun ??= new ObraProbeRun(this)).Tick(dt);
            _probeRun.Camera();
        }
        // El martillo apunta cada cuadro (`construccion.md` §2); sin él, lo
        // que se usa con E, a 30 Hz.
        _hammer.Frame(dt);
        if (!_hammer.Live)
        {
            _pickT -= dt;
            if (_pickT <= 0L)
            {
                _pickT = (double)1L / 30L;
                _aimUse();
            }
        }
        else if (((bool)(object)Catalog.Value) && (!_hammer.InHand) && (!((bool)(object)Active.Value)))
        {
            Catalog.Value = false;
        }
        _updateFloors(dt);
        _updateRainRoof();
        _updateTravel(dt);
        _updateHelp();
        ObraLaps.Time("obras", () => { _syncView(dt); });
        _syncScaffolds();
        _updateGear();
        if (_walkers is { } t20_) t20_.Update(dt, Creatures.Party.Stable, _stablePosition(), Game.CameraPosition);
        if (_view is { } t21_) t21_.Update(dt, Game.CameraPosition);
        _updateVanes(dt);
        if (_worldDirty && _clock - _worldSaveAt > 20L)
        {
            _worldSaveAt = _clock;
            _saveWorld();
        }
        if (_playerDirty)
        {
            _savePlayer();
        }
        foreach (var f in AfterFrame.ToList())
        {
            f(dt);
        }
    }

    /// <summary>
    /// Otro sistema tocó los cofres (las colas de las estaciones): rearmar
    /// la vista y guardar el mundo de la obra.
    /// </summary>
    public void ChestsChanged()
    {
        _worldDirty = true;
        Revision.Value++;
    }

    /// <summary>
    /// `--foto-estaciones` (`estaciones.md` §6): jugando solo, funda una
    /// base al pie del viajero y pone las piezas [items] (tipo, x, z, giro)
    /// sobre el suelo, sin pagar. Devuelve la base, o null.
    /// Con [onWater], sobre el agua, como apunta el martillo.
    /// </summary>
    public long? PlaceForPhoto(DartList<(string, double, double, double)> items, bool onWater = false)
    {
        if (Coop.Session is not null)
        {
            return null;
        }
        var w = Game.FlightWorld;
        var dir = _pos.Normalized();
        double foot(Vector3 d)
        {
            return onWater ? w.SurfaceRadius(d) : w.FloorRadius(d);
        }
        var center = dir * foot(dir);
        long seq = _state.Seq;
        long @base = _state.NextId;
        var changes = DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
        {
            new DartMap<string, object>
            {
                { "k", "fundada" },
                { "b", @base },
                { "c", BuildStateLib.BuildVecJson(center) },
                { "u", BuildStateLib.BuildVecJson(dir) },
                { "nombre", "Taller de prueba" },
                { "s", (++seq) },
            },
        });
        var frame = new BuildBase(@base, center, dir, "").Frame;
        long id = @base + 1;
        foreach (var it22_ in items)
        {
            var type = it22_.Item1;
            double x = it22_.Item2;
            double z = it22_.Item3;
            double yaw = it22_.Item4;
            var at = frame.ToWorld(x, z);
            var d = at.Normalized();
            changes.Add(new DartMap<string, object>
            {
                { "k", "construida" },
                { "i", id++ },
                { "b", @base },
                { "o", type },
                { "x", x },
                { "z", z },
                { "h", ((d * foot(d)) - center).Dot(dir) },
                { "g", yaw },
                { "l", true },
                { "s", (++seq) },
            });
        }
        _applyAll(changes);
        return @base;
    }

    /// <summary>
    /// Proyecta [bp] delante de [from] mirando hacia [ahead] y, con [build],
    /// lo construye entero. null si se pudo; si no, por qué.
    /// </summary>
    public string ShotPlan(Blueprint bp, Vector3 from, Vector3 ahead, bool build, bool front = false)
    {
        // Con [front], el giro que deja la puerta hacia quien mira.
        var f = new BaseFrame(from, from.Normalized());
        double e = ahead.Dot(f.East);
        double n = ahead.Dot(f.North);
        var o23_ = _hammer;
        o23_.HideGhost = true;
        o23_.ShotTurn = (!front) ? 0L : (System.Math.Abs(n) >= System.Math.Abs(e)) ? ((n > 0L) ? 2L : 0L) : ((e > 0L) ? 1L : 3L);
        var why = _hammer.BuildPlanAhead(bp, search: true, from: from, ahead: ahead, build: false);
        // La búsqueda pudo girar el rumbo: si la puerta quedó atrás, al revés.
        var all = ShotPending();
        var door = all.Where(((Vector3 At, double H, long Index, string Type) p) => DartString.StartsWith(p.Type, "marco_puerta"));
        if (front && (why is null) && door.IsNotEmpty)
        {
            var mid = all.Fold(new Vector3(default(Vector3.CtorZero)), (System.Func<Vector3, (Vector3 At, double H, long Index, string Type), Vector3>)((Vector3 s, (Vector3 At, double H, long Index, string Type) p) => s + p.At)) / (double)all.Length;
            if ((((Vector3 At, double H, long Index, string Type))(object)door.First).At.DistanceTo(from) > mid.DistanceTo(from))
            {
                _request(new DartMap<string, object> { { "k", "quitar_andamio" }, { "i", _hammer.TestScaffold } });
                _hammer.ShotTurn = D.Mod((_hammer.ShotTurn + 2), 4);
                why = _hammer.BuildPlanAhead(bp, search: true, from: from, ahead: ahead, build: false);
            }
        }
        _hammer.ShotTurn = 0L;
        var sc = _state.Scaffolds.GetN(_hammer.TestScaffold);
        if ((why is null) && build && (sc is not null))
        {
            _hammer.BuildAll(only: sc);
        }
        return why;
    }

    /// <summary>Los ejes de la obra de la toma (sus lados van a lo largo de ellos).</summary>
    public (Vector3, Vector3)? ShotAxes()
    {
        var f = (_state.Bases.GetN(_hammer.TestBase) is { } t24_ ? t24_.Frame : default(BaseFrame));
        return (f is null) ? ((Vector3, Vector3)?)(null) : ((Vector3, Vector3)?)((f.East.Clone(), f.North.Clone()));
    }

    /// <summary>Lo que falta del andamio de la toma, con su lugar en el mundo.</summary>
    public DartList<(Vector3 At, double H, long Index, string Type)> ShotPending()
    {
        var sc = _state.Scaffolds.GetN(_hammer.TestScaffold);
        var f = (_state.Bases.GetN((sc is { } t26_ ? ((long?)t26_.Base) : default(long?))) is { } t25_ ? t25_.Frame : default(BaseFrame));
        if ((sc is null) || (f is null))
        {
            return new DartList<(Vector3 At, double H, long Index, string Type)>();
        }
        return D.Build(new DartList<(Vector3 At, double H, long Index, string Type)>(), l27_ =>
        {
            foreach (var e in sc.Pending.Entries)
            {
                l27_.Add((At: f.ToWorld((((double H, string Type, double X, double Yaw, double Z))(object)e.Value).X, (((double H, string Type, double X, double Yaw, double Z))(object)e.Value).Z, (((double H, string Type, double X, double Yaw, double Z))(object)e.Value).H), H: (((double H, string Type, double X, double Yaw, double Z))(object)e.Value).H, Index: D.L(e.Key), Type: (((double H, string Type, double X, double Yaw, double Z))(object)e.Value).Type));
            }
        });
    }

    /// <summary>El medio de la obra de la toma.</summary>
    public Vector3 ShotCenter()
    {
        var b = _state.Bases.GetN(_hammer.TestBase);
        if (b is null)
        {
            return null;
        }
        var all = _state.PiecesOf(b.Id).ToList();
        if (all.IsEmpty)
        {
            return null;
        }
        return all.Fold(new Vector3(default(Vector3.CtorZero)), (System.Func<Vector3, PieceRecord, Vector3>)((Vector3 s, PieceRecord p) => s + b.Frame.ToWorld(p.X, p.Z, p.H))) / (double)all.Length;
    }

    /// <summary>Construye la pieza [index] del andamio, como el clic del martillo.</summary>
    public void ShotBuild(long index)
    {
        _hammer.BuildIndex(index);
    }

    /// <summary>
    /// `--prueba-aplanar` (`picar.md` §12): funda una base en [at] con un
    /// andamio de una cerca, que se quita enseguida. El id de la base, o
    /// null si no se pudo.
    /// </summary>
    public long? FoundProbeBase(Vector3 at)
    {
        var before = _state.Scaffolds.Keys.ToSet();
        _request(new DartMap<string, object>
        {
            { "k", "proyectar" },
            { "fb", new DartMap<string, DartList<double>>
            {
                { "c", BuildStateLib.BuildVecJson(at) },
                { "u", BuildStateLib.BuildVecJson(at.Normalized()) },
            } },
            { "nombre", "Prueba" },
            { "p", DartList<DartList<object>>.Of(new DartList<object>[]
            {
                DartList<object>.Of(new object[] { Pieces.Cerca, 6.3, 0.0, 0.0, 0.0 }),
            }) },
        });
        foreach (var e in _state.Scaffolds.Entries)
        {
            if (before.Contains(D.L(e.Key)))
            {
                continue;
            }
            _request(new DartMap<string, object> { { "k", "quitar_andamio" }, { "i", D.L(e.Key) } });
            return ((ScaffoldOfBlueprints)(object)e.Value).Base;
        }
        return null;
    }

    /// <summary>
    /// Mayús+F12 en `--prueba`: la obra de prueba delante (un suelo, una
    /// escalera a un piso alto, una pared con puerta y una cerca). false si
    /// no es `--prueba`.
    /// </summary>
    public bool TestYard()
    {
        if (!TestMode.On)
        {
            return false;
        }
        if (Game.LocalState.Mounted)
        {
            Camp.Say("Shift+F12 es a pie: baja de la montura");
            return true;
        }
        var why = _hammer.BuildTestYard();
        if (why is not null)
        {
            Camp.Say($"Obra de prueba: {why}");
        }
        return true;
    }

    public BuildBase ActiveBase
    {
        get => (_activeBase is null) ? (BuildBase)(null) : (BuildBase)(_state.Bases.GetN(_activeBase));
    }

    /// <summary>
    /// B: entra o sale de la vista de obra (cámara libre, §2). Pide una
    /// fogata a menos de 40 u (`construccion_v3.md` §7.1); la primera pieza
    /// sigue fundando la obra (§4).
    /// </summary>
    public void ToggleBuild()
    {
        if (((bool)(object)Active.Value))
        {
            Active.Value = false;
            _fireAt = null;
            _hammer.Release();
            if (_view is { } t28_) t28_.ShowGhost(null, null, false);
            Hint.Value = null;
            return;
        }
        if ((!Camp.FreeOnFoot) || Game.LocalState.Mounted)
        {
            Camp.Say("Construye a pie");
            return;
        }
        var fire = FireNear;
        if (fire is null)
        {
            Camp.Say(BuildFire.Warning);
            return;
        }
        _fireAt = fire.Clone();
        _activeBase = (_state.BaseAt(_pos, extra: 2.0) is { } t29_ ? ((long?)t29_.Id) : default(long?));
        // La cámara libre arranca donde está la de seguir, mirando igual.
        _camEye.SetFrom(Game.CameraPosition);
        var f = _cameraForward();
        var frame = _frameHere();
        var local = Vector3.Create(f.Dot(frame.East), f.Dot(frame.Up), f.Dot(frame.North));
        _camYaw = System.Math.Atan2(local.Z, local.X);
        _camPitch = D.Clamp((double)System.Math.Asin(D.Clamp((double)local.Y, -1.0, 1.0)), -1.4, 1.4);
        _clampCam();
        Active.Value = true;
        Revision.Value++;
    }

    /// <summary>Las fogatas puestas en el mundo (de cualquier jugador).</summary>
    public IEnumerable<Vector3> _fires
    {
        get => D.Build(new DartList<Vector3>(), l30_ =>
        {
            foreach (var p in Camp.Placed)
            {
                if (p.Type == Items.Fogata)
                {
                    l30_.Add(p.Position);
                }
            }
        });
    }

    /// <summary>
    /// La fogata más cercana a menos de 40 u del viajero (null: no hay
    /// modo obra completo aquí).
    /// </summary>
    public Vector3 FireNear
    {
        get => BuildFire.Nearest(_fires, _pos);
    }

    /// <summary>true (y el aviso) si las teclas del modo obra no valen aquí.</summary>
    public bool _needFire()
    {
        if (FireNear is not null)
        {
            return false;
        }
        Camp.Say(BuildFire.Warning);
        return true;
    }

    /// <summary>
    /// Salir del radio o quitar la fogata: fuera B, V, la selección y lo
    /// copiado o movido en la mano. 4 veces por segundo.
    /// </summary>
    public void _watchFire(double dt)
    {
        _fireCheckT -= dt;
        if (_fireCheckT > 0L)
        {
            return;
        }
        _fireCheckT = 0.25;
        var h = _hammer;
        bool pasted = (h.Plan is not null) && D.Identical(h.Plan, h.Clipboard);
        if ((!((bool)(object)Active.Value)) && (!h.Selecting) && h.Selected.IsEmpty && (!pasted))
        {
            return;
        }
        if (FireNear is not null)
        {
            return;
        }
        if (((bool)(object)Active.Value))
        {
            ToggleBuild();
        }
        if (h.Selecting)
        {
            h.Selecting = false;
            h.Plan = null;
        }
        h.ClearSelection();
        if (pasted)
        {
            h.Plan = null;
        }
        Camp.Say(BuildFire.Warning);
        Revision.Value++;
    }

    public BaseFrame _frameHere()
    {
        return (ActiveBase is { } t31_ ? t31_.Frame : default(BaseFrame)) ?? new BaseFrame(_pos.Clone(), _pos.Normalized());
    }

    public Vector3 _cameraForward()
    {
        var m = Game.CameraNode.GlobalTransform;
        var o32_ = Vector3.Create(m[8L], m[9L], m[10L]);
        o32_.Normalize();
        return o32_;
    }

    public Vector3 _freeView
    {
        get
        {
            var f = _frameHere();
            return ((f.East * (System.Math.Cos(_camYaw) * System.Math.Cos(_camPitch))) + (f.North * (System.Math.Sin(_camYaw) * System.Math.Cos(_camPitch))) + (f.Up * System.Math.Sin(_camPitch))).Normalized();
        }
    }

    /// <summary>Mouse o stick derecho, construyendo.</summary>
    public void Look(double dx, double dy)
    {
        _camYaw -= dx * 0.0022;
        _camPitch = D.Clamp((double)(_camPitch - dy * 0.0022), -1.45, 1.45);
    }

    /// <summary>Rueda: en la vista de obra acerca o aleja; con el martillo, gira.</summary>
    public void Wheel(double steps)
    {
        if (!((bool)(object)Active.Value))
        {
            if (steps != 0)
            {
                _hammer.Turn((steps > 0L) ? 1L : -1L);
            }
            return;
        }
        _camEye.Add(_freeView * ((-steps) * 0.6));
        _clampCam();
    }

    public void _updateFreeCam(double dt)
    {
        double target = ((bool)(object)Active.Value) ? 1.0 : 0.0;
        // Hacia el objetivo sin pasarse: con `target > amount ? +dt : -dt`,
        // ya en 1 bajaba a ~0,96 y volvía cada cuadro, y la cámara libre
        // temblaba entre su ojo y el del jugador (hasta 40 u de distancia).
        double stepAmt = dt / 0.4;
        _freeAmount = (target > _freeAmount) ? System.Math.Min(target, _freeAmount + stepAmt) : System.Math.Max(target, _freeAmount - stepAmt);
        if (_freeAmount <= 0L)
        {
            Game.FollowOverride(null, null, 0.0);
            return;
        }
        if (((bool)(object)Active.Value))
        {
            var keys = HeldKeys.Pressed;
            bool down(LogicalKeyboardKey k)
            {
                return keys.Contains(k);
            }
            var f = _frameHere();
            var view = _freeView;
            var flat = (view - (f.Up * view.Dot(f.Up)));
            Vector3 fwd = (flat.Length2 > 1e-8) ? flat.Normalized() : f.North;
            // El marco es (este, arriba, norte) con norte = este × arriba: la
            // derecha de lo que se mira es arriba × adelante (con adelante ×
            // arriba, A y D iban al revés).
            var right = f.Up.Cross(fwd);
            right.Normalize();
            var move = new Vector3(default(Vector3.CtorZero));
            if (down(LogicalKeyboardKey.KeyW))
            {
                move.Add(fwd);
            }
            if (down(LogicalKeyboardKey.KeyS))
            {
                move.Sub(fwd);
            }
            if (down(LogicalKeyboardKey.KeyD))
            {
                move.Add(right);
            }
            if (down(LogicalKeyboardKey.KeyA))
            {
                move.Sub(right);
            }
            // Espacio sube; Ctrl o C bajan; Mayús más rápido (pedido del
            // dueño, 2026-12-18; `construccion_v3.md` §7).
            if (down(LogicalKeyboardKey.Space))
            {
                move.Add(f.Up);
            }
            if (down(LogicalKeyboardKey.ControlLeft) || down(LogicalKeyboardKey.ControlRight) || down(LogicalKeyboardKey.KeyC))
            {
                move.Sub(f.Up);
            }
            bool fast = down(LogicalKeyboardKey.ShiftLeft) || down(LogicalKeyboardKey.ShiftRight);
            if (move.Length2 > 0L)
            {
                _camEye.Add(move.Normalized() * ((fast ? 6.0 : 3.0) * dt));
                _clampCam();
            }
        }
        Game.FollowOverride(_camEye, _freeView, _freeAmount);
    }

    public void _clampCam()
    {
        var f = _frameHere();
        var b = ActiveBase;
        // Cámara libre de la obra (`construccion_v3.md` §7): se vuela
        // alrededor y por encima (hasta 40 u) para elegir desde arriba.
        double reach = ((b is null) ? 6.0 : _state.RadiusOf(b.Id)) + 24L;
        (double H, double X, double Z) l = f.ToLocal(_camEye);
        double x = l.X;
        double z = l.Z;
        double r = System.Math.Sqrt(x * x + z * z);
        if (r > reach)
        {
            x *= reach / r;
            z *= reach / r;
        }
        double h = D.Clamp((double)l.H, -20.0, 40.0);
        // Y dentro de la esfera de la fogata (§7.1).
        var fire = _fireAt;
        if (fire is not null)
        {
            (double H, double X, double Z) inside = f.ToLocal(BuildFire.ClampToSphere(fire, f.ToWorld(x, z, h)));
            x = inside.X;
            z = inside.Z;
            h = inside.H;
        }
        var p = f.ToWorld(x, z, h);
        var d = p.Normalized();
        double ground = Game.FlightWorld.SurfaceRadius(d) + 0.2;
        if (p.Length < ground)
        {
            h += ground - p.Length;
        }
        _camEye.SetFrom(f.ToWorld(x, z, h));
    }

    /// <summary>Lo que deja el jugador quieto mientras se construye.</summary>
    public FlightInput FilterInput(FlightInput i)
    {
        FlightInput @out = (((bool)(object)Active.Value) || (((BuildPanel)(object)Panel.Value) is not null) || ((bool)(object)Catalog.Value)) ? new FlightInput() : i;
        _lastInput = @out;
        return @out;
    }

    public PieceDef SelectedPiece
    {
        get => Pieces.All[D.L(Selected.Value)];
    }

    /// <summary>Con el martillo o en la vista de obra: los clics son de la obra.</summary>
    public bool Building
    {
        get => _hammer.Live;
    }

    /// <summary>Grilla sí / no (para la UI).</summary>
    public bool GridOn
    {
        get => _hammer.Grid;
    }

    public void SelectSlot(long i)
    {
        long page = D.DivInt(D.L(Selected.Value), PageSize);
        long k = page * PageSize + i;
        if (k < Pieces.All.Length)
        {
            Select(k);
        }
    }

    /// <summary>Elige la pieza [index] de [Pieces.all] (catálogo).</summary>
    public void Select(long index)
    {
        if (index < 0 || index >= Pieces.All.Length)
        {
            return;
        }
        // El altar de carreras, en pausa (dueño 2026-12-11).
        if (Paused.Races && (Pieces.All[index].Id == Pieces.Altar))
        {
            return;
        }
        if (!Pieces.Placeable(Pieces.All[index].Id))
        {
            return;
        }
        Selected.Value = index;
        _hammer.Rotate = 0.0;
        _hammer.Plan = null;
        Revision.Value++;
    }

    /// <summary>El plano elegido (null: una pieza).</summary>
    public Blueprint Plan
    {
        get => _hammer.Plan;
    }

    /// <summary>Elige un plano del catálogo: el martillo muestra su fantasma.</summary>
    public void SelectPlan(Blueprint b)
    {
        var o33_ = _hammer;
        o33_.Plan = b;
        o33_.PlanTurn = 0L;
        Revision.Value++;
    }

    /// <summary>
    /// Lo que falta de [cost] (inventario y cofres de [base], o de la obra
    /// donde estás): §9.2.
    /// </summary>
    public DartMap<string, long> MissingFor(DartMap<string, long> cost, long? @base = default)
    {
        return _state.Missing(cost, Inventory, @base ?? (_state.BaseAt(_pos) is { } t34_ ? ((long?)t34_.Id) : default(long?)));
    }

    /// <summary>«Faltan: 12 tabla, 4 sillar» o «Tienes todo».</summary>
    public string MissingText(DartMap<string, long> cost, long? @base = default)
    {
        var m = MissingFor(cost, @base: @base);
        if (m.IsEmpty)
        {
            return "Tienes todo";
        }
        return $"Faltan: {D.Build(new DartList<string>(), l36_ =>
        {
            foreach (var e in m.Entries)
            {
                l36_.Add($"{D.L(e.Value)} {DartString.ToLowerCase(Items.Of(((string)(object)e.Key)).Name)}");
            }
        }).Join(", ")}";
    }

    public void AddPlan(Blueprint b)
    {
        if (MyPlans.Length >= MaxPlans)
        {
            Camp.Say($"Ya tienes {MaxPlans} planos: borra uno");
            return;
        }
        MyPlans.Add(b);
        _playerDirty = true;
        Camp.Say($"Guardaste {b.Name} ({b.Pieces.Length} piezas)");
        Revision.Value++;
    }

    public void RemovePlan(Blueprint b)
    {
        if (MyPlans.Remove(b))
        {
            _playerDirty = true;
            Revision.Value++;
        }
    }

    /// <summary>Los andamios como mallas unidas azules (se rearman al cambiar).</summary>
    public void _syncScaffolds()
    {
        var v = _view;
        if (v is null)
        {
            return;
        }
        var all = _state.Scaffolds;
        if ((all.Length == _scaffoldSeen.Length) && all.Values.Every((ScaffoldOfBlueprints s) => _scaffoldSeen.Get(s.Id) == s.Pending.Length))
        {
            return;
        }
        var o37_ = _scaffoldSeen;
        o37_.Clear();
        o37_.AddAll(D.Build(new DartMap<long, long>(), l38_ =>
        {
            foreach (var s in all.Values)
            {
                if (_state.Bases.ContainsKey(s.Base))
                {
                    l38_[s.Id] = s.Pending.Length;
                }
            }
        }));
        // Por grupos de piezas: subir una rehace su grupo, no el andamio
        // entero (`obras_grandes.md` §6: una torre tiene casi 300 pendientes).
        var want = new DartMap<(long, long), long>();
        foreach (var sc in _state.Scaffolds.Values)
        {
            if (!_state.Bases.ContainsKey(sc.Base))
            {
                continue;
            }
            foreach (long i in sc.Pending.Keys)
            {
                (long, long) k = (sc.Id, D.DivInt(i, _scaffoldGroup));
                want[k] = (want.Get(k) ?? 0) + 1;
            }
        }
        foreach ((long, long) k in _scaffoldShown.Keys.ToList())
        {
            if (want.ContainsKey(k))
            {
                continue;
            }
            _scaffoldShown.RemoveOrNull(k);
            v.SetPlanMesh(("andamio", k), null);
        }
        foreach (var it39_ in want.Entries)
        {
            (long, long) k = it39_.Key;
            long n = it39_.Value;
            if (_scaffoldShown.Get(k) == n)
            {
                continue;
            }
            var sc = _state.Scaffolds[k.Item1];
            var b = _state.Bases[sc.Base];
            _scaffoldShown[k] = n;
            v.SetPlanMesh(("andamio", k), PlanMeshes.Merge(D.Build(new DartList<(string, Matrix4)>(), l40_ =>
            {
                foreach (var it41_ in sc.Pending.Entries)
                {
                    long i = it41_.Key;
                    (double H, string Type, double X, double Yaw, double Z) p = it41_.Value;
                    if ((D.DivInt(i, _scaffoldGroup)) == k.Item2)
                    {
                        l40_.Add((p.Type, PieceRecords.Matrix(b, Hammer._planRecord(b.Id, p))));
                    }
                }
            })));
        }
    }

    public void NextPage()
    {
        long pages = D.Ceil(((double)Pieces.All.Length / PageSize));
        long page = D.Mod(((D.DivInt(D.L(Selected.Value), PageSize)) + 1), pages);
        Selected.Value = page * PageSize;
        Revision.Value++;
    }

    public void CyclePiece(long dir)
    {
        long n = Pieces.All.Length;
        Selected.Value = D.Mod((D.L(Selected.Value) + dir + n), n);
        Revision.Value++;
    }

    public void Rotate(long dir)
    {
        _hammer.Turn(dir);
    }

    public void ToggleCatalog()
    {
        Catalog.Value = !((bool)(object)Catalog.Value);
        Revision.Value++;
    }

    /// <summary>Clic izquierdo: coloca (mantenido, pinta).</summary>
    public void Primary()
    {
        _hammer.Primary();
    }

    /// <summary>Soltar el clic.</summary>
    public void Release()
    {
        _hammer.SelectRelease();
        _hammer.Release();
        _hammer.HoleRelease();
    }

    /// <summary>Clic derecho: desarma lo apuntado.</summary>
    public void Secondary()
    {
        _hammer.Secondary();
    }

    /// <summary>
    /// Clic medio: abre o cierra el cuadro de la pared (`construccion_v3.md`
    /// §5); mantenido, pinta.
    /// </summary>
    public void Middle()
    {
        _hammer.Hole(middle: true);
    }

    /// <summary>Teclas del martillo (§2). true si la usó.</summary>
    public bool HammerKey(LogicalKeyboardKey key, bool shift, bool ctrl)
    {
        if (((bool)(object)Catalog.Value) && (key == LogicalKeyboardKey.Escape))
        {
            Catalog.Value = false;
            return true;
        }
        if (!_hammer.Live)
        {
            return false;
        }
        // El modo obra completo pide una fogata a menos de 40 u (§7.1): fuera
        // del radio, estas teclas solo dan el aviso.
        bool full = ((bool)(key switch
        {
            var c42_ when c42_ == LogicalKeyboardKey.KeyV => true,
            var c43_ when (c43_ == LogicalKeyboardKey.KeyS || c43_ == LogicalKeyboardKey.KeyC) => ctrl,
            var c44_ when c44_ == LogicalKeyboardKey.KeyM => _hammer.Selected.IsNotEmpty,
            _ => false,
        }));
        if (full && _needFire())
        {
            return true;
        }
        switch (key)
        {
            case var c46_ when c46_ == LogicalKeyboardKey.KeyV && ctrl:
                return _hammer.Paste();
            case var c47_ when c47_ == LogicalKeyboardKey.KeyV:
                _hammer.ToggleSelect();
                break;
            case var c48_ when c48_ == LogicalKeyboardKey.KeyS && ctrl:
                return _hammer.SaveSelection();
            case var c49_ when c49_ == LogicalKeyboardKey.KeyM && _hammer.Selected.IsNotEmpty:
                return _hammer.MoveSelection();
            case var c50_ when c50_ == LogicalKeyboardKey.Escape && _hammer.Selected.IsNotEmpty:
                return _hammer.ClearSelection();
            case var c51_ when c51_ == LogicalKeyboardKey.Delete && _hammer.Selected.IsNotEmpty:
                return _hammer.DeleteSelection();
            case var c52_ when c52_ == LogicalKeyboardKey.KeyC && (ctrl && _hammer.Selected.IsNotEmpty):
                return _hammer.CopySelection();
            case var c53_ when c53_ == LogicalKeyboardKey.KeyC && ctrl:
                return _hammer.CopyCorner();
            case var c54_ when (c54_ == LogicalKeyboardKey.Enter || c54_ == LogicalKeyboardKey.NumpadEnter):
                return _hammer.BuildAll();
            case var c55_ when c55_ == LogicalKeyboardKey.Delete:
                return _hammer.RemoveScaffold();
            case var c56_ when c56_ == LogicalKeyboardKey.KeyQ:
                ToggleCatalog();
                break;
            case var c57_ when c57_ == LogicalKeyboardKey.KeyG:
                _hammer.ToggleGrid();
                break;
            case var c58_ when c58_ == LogicalKeyboardKey.KeyR:
                _hammer.Turn(shift ? -1L : 1L);
                break;
            case var c59_ when c59_ == LogicalKeyboardKey.KeyF:
                return _hammer.Pick();
            case var c60_ when c60_ == LogicalKeyboardKey.KeyX:
                return _hammer.Hole(glass: shift);
            case var c61_ when c61_ == LogicalKeyboardKey.KeyZ && ctrl:
                Undo();
                break;
            default:
                return false;
        }
        return true;
    }

    public void _hookHammer()
    {
        var mat = new PhysicallyBasedMaterial();
        mat.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        mat.RoughnessFactor = 0.9;
        // Sin esto es metálico (1 por defecto) y en 1.ª persona se ve negro.
        mat.MetallicFactor = 0.0;
        var m = BuildingControllerLib._hammerMesh();
        var geo = MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), bounds: m.Bounds);
        var inHand = _hammerNode = D.Also(new Node(name: "martillo", mesh: new Mesh(geo, mat)), o62_ =>
        {
            o62_.ShadowCastingMode = ShadowCastingMode.Off;
            o62_.Position = Vector3.Create(0.0, -0.044, 0.0);
            o62_.Visible = false;
        });
        Game.Traveler.Elbows[0].Add(inHand);
        var view = new Node(name: "martillo-vista", mesh: new Mesh(geo, mat));
        view.ShadowCastingMode = ShadowCastingMode.Off;
        view.Layers = RenderLayers.Clouds;
        view.Scale = Vector3.All(TravelerBody.Scale);
        // Se ve en la mano como el pico; sus clics los toma la obra.
        Camp.SwingTools[BuildMaterials.Martillo] = new SwingTool(inHand: inHand, firstPerson: view, impact: (Vector3 _1, Vector3 _2) => false);
    }

    /// <summary>El horno y la mesa de cantero a menos de 3 u (`construccion.md` §5).</summary>
    public bool _stationNear(StationOfRecipes s)
    {
        PieceUse use = ((PieceUse)(s switch
        {
            var c63_ when c63_ == StationOfRecipes.Kiln => PieceUse.Kiln,
            var c64_ when c64_ == StationOfRecipes.Mason => PieceUse.Mason,
            _ => null,
        }));
        if (use is null)
        {
            return false;
        }
        var b = _state.BaseAt(_pos);
        if (b is null)
        {
            return false;
        }
        foreach (var p in _state.Pieces.WithUse(b.Id, use))
        {
            if (b.Frame.ToWorld(p.X, p.Z, p.H).DistanceTo(_pos) < 3L)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Suelos, bloques, escaleras y techos se pisan; la escalera de mano
    /// sube y baja con adelante / atrás. Un piso de la base donde estás, a
    /// través de `FlightWorld.floors`.
    /// </summary>
    public void _updateFloors(double dt)
    {
        var floors = Game.FlightWorld.Floors;
        // Montado, la montura (de tierra, o el ave en el suelo) también pisa
        // la obra y sube escaleras (§7.3): sus pies, bajo su cuerpo.
        bool mounted = Game.LocalState.Mounted;
        FlightState body = mounted ? Game.LocalState.Bird.Body : Game.LocalState.Rider;
        var at = body.Position;
        var b = _state.BaseAt(at, extra: 1.0);
        if (b is null)
        {
            floors.Remove(_floorKey);
            return;
        }
        if ((_walk is null) || (_walkBase != b.Id) || (_walkRev != _state.Pieces.RevOf(b.Id)))
        {
            _walkBase = b.Id;
            _walkRev = _state.Pieces.RevOf(b.Id);
            _walk = new WalkSurfaces(D.Build(new DartList<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)>(), l66_ =>
            {
                foreach (var p in _state.PiecesOf(b.Id))
                {
                    if ((p.Def.Walk != WalkShape.None) && (!p.Def.IsPath))
                    {
                        l66_.Add((H: p.H, Id: p.Id, Shape: p.Def.Walk, X: p.X, Yaw: p.Yaw, Z: p.Z));
                    }
                }
            }));
        }
        var w = _walk;
        var f = b.Frame;
        (double H, double X, double Z) me = f.ToLocal(at);
        double feet = me.H - (mounted ? Game.LocalState.Bird.Genome.GroundOffset : TravelerBody.FeetBelowCenter);
        double r = at.Length;
        // Escalera de mano: adelante sube, atrás baja (§7.2); solo a pie.
        (double Bottom, double Fx, double Fz, long Id, double Top)? ladder = mounted ? ((double Bottom, double Fx, double Fz, long Id, double Top)?)(null) : ((double Bottom, double Fx, double Fz, long Id, double Top)?)(w.LadderAt(me.X, me.Z, feet));
        double? climbed = default;
        if (ladder is not null)
        {
            var toward = (f.East * ladder.Value.Fx) + (f.North * ladder.Value.Fz);
            var walk = _lastInput.Walk;
            double push = ((walk is not null) && walk.Length2 > 0.01) ? D.Clamp((double)walk.Dot(toward), -1.0, 1.0) : _lastInput.Pitch;
            climbed = WalkSurfaces.Climb(ladder.Value, feet, push, dt);
        }
        // Saltando bajo un piso alto o un techo, la cabeza da contra él y se
        // vuelve a caer (§7.1).
        var rider = Game.LocalState.Rider;
        if ((!mounted) && (rider.Mode != MotionMode.Grounded) && (climbed is null))
        {
            double? most = w.Headroom(me.X, me.Z, feet);
            if ((most is not null) && feet > most.Value)
            {
                Game.Carry((-_pos.Normalized()) * (feet - most.Value));
                rider.Climb = System.Math.Min(rider.Climb, 0.0);
            }
        }
        floors[_floorKey] = (Vector3 d) =>
        {
            (double H, double X, double Z) l = f.ToLocal(d * r);
            double? top = w.FloorAt(l.X, l.Z, feet);
            if ((climbed is not null) && ((top is null) || climbed.Value > top.Value))
            {
                top = climbed.Value;
            }
            if (top is null)
            {
                return null;
            }
            return f.ToWorld(l.X, l.Z, top.Value).Length;
        };
    }

    /// <summary>
    /// Los techos y pisos altos de la base donde está la cámara: bajo ellos
    /// no llueve (`clima.md` §10.11). Lo más alto que se pisa en cada
    /// columna (un techo, un piso alto, un bloque) es el techo de la lluvia.
    /// </summary>
    public void _updateRainRoof()
    {
        var roofs = Game.RainRoofs;
        var cam = Game.CameraPosition;
        var b = _state.BaseAt(cam, extra: 6.0);
        if (b is null)
        {
            roofs.Remove(_rainKey);
            return;
        }
        if ((_rainWalk is null) || (_rainBase != b.Id) || (_rainRev != _state.Pieces.RevOf(b.Id)))
        {
            _rainBase = b.Id;
            _rainRev = _state.Pieces.RevOf(b.Id);
            _rainWalk = new WalkSurfaces(D.Build(new DartList<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)>(), l67_ =>
            {
                foreach (var p in _state.PiecesOf(b.Id))
                {
                    if ((p.Def.Walk != WalkShape.None) && (!p.Def.IsPath))
                    {
                        l67_.Add((H: p.H, Id: p.Id, Shape: p.Def.Walk, X: p.X, Yaw: p.Yaw, Z: p.Z));
                    }
                }
            }));
        }
        var w = _rainWalk;
        if (w.IsEmpty)
        {
            roofs.Remove(_rainKey);
            return;
        }
        var f = b.Frame;
        double r = f.Center.Length;
        roofs[_rainKey] = (Vector3 d) =>
        {
            (double H, double X, double Z) l = f.ToLocal(d * r);
            double? top = w.FloorAt(l.X, l.Z, DartDouble.Infinity);
            return (top is null) ? (double?)(null) : (double?)(f.ToWorld(l.X, l.Z, top.Value).Length);
        };
    }

    /// <summary>Ctrl + Z: deshace la última acción de la sala que todavía vale.</summary>
    public void Undo()
    {
        (UndoEntry Entry, long Pop)? t = _state.UndoTarget();
        if (t is null)
        {
            Camp.Say("Nada que deshacer");
            return;
        }
        var e = t.Value.Entry;
        var req = new DartMap<string, object> { { "k", "deshacer" }, { "e", e.Id } };
        if (!e.Placed)
        {
            (DartMap<long, DartMap<string, long>> Chests, DartMap<string, long> Inv)? plan = BuildState.PlanPayment(e.Piece.Def.Cost, Inventory, _state.ChestsOf(e.Piece.Base));
            if (plan is null)
            {
                Camp.Say("Te faltan materiales para deshacer");
                return;
            }
            req["inv"] = plan.Value.Inv;
            req["cofres"] = D.Build(new DartMap<string, DartMap<string, long>>(), l68_ =>
            {
                foreach (var x in plan.Value.Chests.Entries)
                {
                    l68_[$"{D.L(x.Key)}"] = ((DartMap<string, long>)(object)x.Value);
                }
            });
        }
        _request(req);
    }

    public long UndoCount
    {
        get => _state.Undo.Length;
    }

    /// <summary>Cuántas bases hay fundadas (para la guía, `guia.md`).</summary>
    public long BaseCount
    {
        get => _state.Bases.Length;
    }

    public void _aimUse()
    {
        _usable = null;
        if (HelmHint is var s69_ && s69_ is { } t70_ && t70_ is var h)
        {
            if (((string)(object)Hint.Value) != h)
            {
                Hint.Value = h;
            }
            return;
        }
        if ((((BuildPanel)(object)Panel.Value) is not null) || (!Camp.FreeOnFoot))
        {
            if (((string)(object)Hint.Value) is not null)
            {
                Hint.Value = null;
            }
            return;
        }
        var @base = _state.BaseAt(_pos);
        string text = default;
        if (@base is not null)
        {
            double best = 0.6;
            var fwd = Game.LocalState.Rider.Forward;
            var probe = _pos + (fwd * 0.15);
            foreach (var p in _state.Pieces.Usable(@base.Id))
            {
                var at = @base.Frame.ToWorld(p.X, p.Z, p.H);
                double d = at.DistanceTo(probe) - p.Def.Radius;
                if (d < best)
                {
                    best = d;
                    _usable = p;
                }
            }
        }
        var u = _usable;
        if (u is not null)
        {
            // Las acciones con E van en el aviso del objetivo único
            // (`recursos.md` §5.1); aquí quedan solo los avisos sin E.
            var t = _promptFor(u);
            if ((t is not null) && (!DartString.StartsWith(t, "E  ")))
            {
                text = t;
            }
        }
        if ((text is null) && (_canTravelHere() is not null))
        {
            text = "Y  Viaje rápido";
        }
        if ((text is null) && NearCreature)
        {
            text = "G  Equipo de tu criatura";
        }
        // Con el martillo en la mano, que se vea cómo abrir el modo obra
        // (`construccion_v3.md` §7.1; pedido del dueño, 2026-12-18).
        if ((text is null) && _hammer.Live)
        {
            text = (FireNear is not null) ? "B  Cámara libre  ·  V  Seleccionar" : "Cerca de una fogata: B cámara libre y V seleccionar";
        }
        if (((string)(object)Hint.Value) != text)
        {
            Hint.Value = text;
        }
    }

    public string _promptFor(PieceRecord p)
    {
        switch (p.Def.Use)
        {
            case var c71_ when c71_ == PieceUse.Chest:
                return "E  Abrir cofre  ·  K  Depositar";
            case var c72_ when c72_ == PieceUse.Pot:
                var pot = _state.Pots[p.Id];
                var def = (pot is { } t73_ ? t73_.Def : default(PlantDef));
                if ((pot is null) || (def is null))
                {
                    return (Plants.OfSeed(_handItem ?? "") is not null) ? $"E  Plantar {DartString.ToLowerCase(Items.Of(_handItem).Name)}" : "Maceta vacía: lleva una semilla en la mano";
                }
                if (pot.Ripe(_age))
                {
                    return $"E  Cosechar {DartString.ToLowerCase(def.Name)}";
                }
                long pct = D.Round((pot.Growth(_age) * 100L));
                return pot.WateredAt(_age) ? $"{def.Name}  {pct} %  (regada)" : $"E  Regar  ·  {def.Name}  {pct} %";
            case var c74_ when c74_ == PieceUse.Stable:
                return (_stableBase.GetNV(_seed) == p.Base) ? "Establo: tus criaturas viven aquí" : "E  Llevar a tus criaturas aquí";
            case var c75_ when c75_ == PieceUse.Workbench:
            case var c76_ when c76_ == PieceUse.Kiln:
            case var c77_ when c77_ == PieceUse.Mason:
            case var c78_ when c78_ == PieceUse.Loom:
            case var c79_ when c79_ == PieceUse.Anvil:
            case var c80_ when c80_ == PieceUse.Woodpile:
                return (OnStation is null) ? (string)(null) : (string)($"E  Usar {DartString.ToLowerCase(p.Def.Name)}");
            case var c81_ when c81_ == PieceUse.Nest:
                return Creatures.IncubatorPrompt($"nido:{p.Id}");
            case var c82_ when c82_ == PieceUse.Altar:
                return (OnAltar is null) ? "Altar de carreras" : "E  Altar de carreras: abrir pistas y correr";
            case var c83_ when c83_ == PieceUse.Door:
                return _state.OpenDoors.Contains(p.Id) ? "E  Cerrar la puerta" : "E  Abrir la puerta";
            case var c84_ when c84_ == PieceUse.Oar:
                return (OnOar is null) ? (string)(null) : (string)("E  Tomar la espadilla");
            case var c85_ when c85_ == PieceUse.Lantern:
            case var c86_ when c86_ == PieceUse.Pen:
            case var c87_ when c87_ == PieceUse.None:
                return null;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>
    /// Para `--foto-balsa`: elegir la pieza, por qué no va donde se mira,
    /// el clic del martillo y la balsa que hay.
    /// </summary>
    public void DebugPick(string id)
    {
        Selected.Value = Pieces.All.IndexWhere((PieceDef p) => p.Id == id);
    }

    public string DebugAim
    {
        get
        {
            var a = _hammer.Aim;
            return (!_hammer.Live) ? "sin martillo" : (a is null) ? "sin blanco" : a.Why;
        }
    }

    public void DebugClick()
    {
        _hammer.Primary();
        _hammer.Release();
    }

    /// <summary>Para `--foto-postes`: elegir y copiar la obra entera [base].</summary>
    public void DebugCopy(long @base)
    {
        var o88_ = _hammer.Selected;
        o88_.Clear();
        o88_.AddAll(D.Build(new DartList<long>(), l89_ =>
        {
            foreach (var p in _state.PiecesOf(@base))
            {
                l89_.Add(p.Id);
            }
        }));
        _hammer.CopySelection();
        _hammer.Selected.Clear();
    }

    public bool DebugBuildAll()
    {
        return _state.Scaffolds.IsNotEmpty && _hammer.BuildAll(only: ((ScaffoldOfBlueprints)(object)_state.Scaffolds.Values.Last));
    }

    public BuildBase RaftBase
    {
        get => ((BuildBase)(object)_state.Bases.Values.Where((BuildBase b) => RaftRules.IsRaft(b.Carrier)).FirstOrNull);
    }

    public long RaftPieces
    {
        get => (RaftBase is null) ? 0L : _state.PiecesOf(RaftBase.Id).Length;
    }

    public PieceRecord RaftOar
    {
        get => (RaftBase is null) ? (PieceRecord)(null) : (PieceRecord)(((PieceRecord)(object)_state.PiecesOf(RaftBase.Id).Where((PieceRecord p) => p.Type == Pieces.Espadilla).FirstOrNull));
    }

    /// <summary>Algo que viaja se movió: hay que volver a guardar.</summary>
    public void MovedCarried()
    {
        _worldDirty = true;
    }

    public string _handItem
    {
        get => (Inventory.Slots[D.L(Camp.Selected.Value)] is { } t90_ ? t90_.Id : default(string));
    }

    /// <summary>Lo que muestra el martillo ahora: la pieza y dónde caería.</summary>
    public (Vector3 At, PieceDef Def, BaseFrame Frame, double Yaw)? Ghost
    {
        get
        {
            HammerAim a = (_hammer.Live && (!_hammer.HideGhost)) ? (HammerAim)(_hammer.Aim) : (HammerAim)(null);
            if ((a is null) || (a.Plan is not null) || (a.Pending is not null) || _hammer.Selecting)
            {
                return null;
            }
            return (At: a.Frame.ToWorld(a.Place.X, a.Place.Z, a.Place.H), Def: _hammer.Def, Frame: a.Frame, Yaw: a.Place.Yaw);
        }
    }

    public IEnumerable<InteractOffer> InteractOffers()
    {
        if (((bool)(object)Active.Value) || (((BuildPanel)(object)Panel.Value) is not null) || (!Camp.FreeOnFoot))
        {
            yield break;
        }
        if (HelmHint is not null)
        {
            yield break;
        }
        var @base = _state.BaseAt(_pos, extra: InteractPicker.MaxRange);
        if (@base is null)
        {
            yield break;
        }
        foreach (var p in _state.Pieces.Usable(@base.Id))
        {
            var label = _promptFor(p);
            if ((label is null) || (!DartString.StartsWith(label, "E  ")))
            {
                continue;
            }
            if ((OfferBlocked is { } t91_ ? t91_(p) : default(bool?)) ?? false)
            {
                continue;
            }
            var at = @base.Frame.ToWorld(p.X, p.Z, p.H);
            double r = p.Def.Radius;
            yield return new InteractOffer(key: ("pieza", p.Id), point: at + (at.Normalized() * (r * 0.6)), radius: r, reach: 0.6, label: label, name: p.Def.Name, act: () =>
            {
                _usable = p;
                return Interact();
            });
        }
    }

    /// <summary>E a pie: usa la pieza de delante. true si la usó.</summary>
    public bool Interact()
    {
        if (((bool)(object)Active.Value) || (((BuildPanel)(object)Panel.Value) is not null))
        {
            return false;
        }
        var p = _usable;
        if (p is null)
        {
            return false;
        }
        switch (p.Def.Use)
        {
            case var c92_ when c92_ == PieceUse.Chest:
                _chestOpen = p.Id;
                Storage.Opened();
                Panel.Value = BuildPanel.Chest;
                Revision.Value++;
                return true;
            case var c93_ when c93_ == PieceUse.Pot:
                var pot = _state.Pots[p.Id];
                if (pot is null)
                {
                    return false;
                }
                if (pot.Plant is null)
                {
                    var seed2 = _handItem;
                    if ((seed2 is null) || (Plants.OfSeed(seed2) is null))
                    {
                        Camp.Say("Lleva una semilla en la mano");
                        return true;
                    }
                    _request(new DartMap<string, object> { { "k", "plantar" }, { "m", p.Id }, { "o", seed2 } });
                }
                else if (pot.Ripe(_age))
                {
                    _request(new DartMap<string, object> { { "k", "cosechar" }, { "m", p.Id } });
                }
                else if (!pot.WateredAt(_age))
                {
                    _request(new DartMap<string, object> { { "k", "regar" }, { "m", p.Id } });
                }
                return true;
            case var c94_ when c94_ == PieceUse.Stable:
                long? seed = _seed;
                if (seed is not null)
                {
                    _stableBase[seed.Value] = p.Base;
                    _playerDirty = true;
                    Camp.Say("Tus criaturas del establo vivirán aquí");
                }
                return true;
            case var c95_ when c95_ == PieceUse.Nest:
                var b = _state.Bases[p.Base];
                if (b is null)
                {
                    return false;
                }
                return Creatures.IncubateAt($"nido:{p.Id}", b.Frame.ToWorld(p.X, p.Z, p.H) + (b.Up * 0.15));
            case var c96_ when c96_ == PieceUse.Altar:
                var b2 = _state.Bases[p.Base];
                System.Action<Vector3> open = OnAltar;
                if ((b2 is null) || (open is null))
                {
                    return false;
                }
                open(b2.Frame.ToWorld(p.X, p.Z, p.H));
                return true;
            case var c97_ when c97_ == PieceUse.Door:
                _request(new DartMap<string, object> { { "k", "puerta" }, { "p", p.Id }, { "a", !_state.OpenDoors.Contains(p.Id) } });
                return true;
            case var c98_ when c98_ == PieceUse.Workbench:
            case var c99_ when c99_ == PieceUse.Kiln:
            case var c100_ when c100_ == PieceUse.Mason:
            case var c101_ when c101_ == PieceUse.Loom:
            case var c102_ when c102_ == PieceUse.Anvil:
            case var c103_ when c103_ == PieceUse.Woodpile:
                return (OnStation is { } t104_ ? t104_(p.Id) : default(bool?)) ?? false;
            case var c105_ when c105_ == PieceUse.Oar:
                return (OnOar is { } t106_ ? t106_(p) : default(bool?)) ?? false;
            default:
                return false;
        }
    }

    public Vector3 PlayerPos
    {
        get => _pos;
    }

    public long? OpenChestId
    {
        get => (((BuildPanel)(object)Panel.Value) == BuildPanel.Chest) ? (long?)(_chestOpen) : (long?)(null);
        set
        {
            _chestOpen = @value;
            Revision.Value++;
        }
    }

    public void SendRequest(DartMap<string, object> req)
    {
        _request(req);
    }

    public void Say(string text)
    {
        Camp.Say(text);
    }

    public void SortBag(StorageSort key)
    {
        Camp.SortBag(key);
    }

    /// <summary>
    /// K a pie junto a los cofres de la base: depósito rápido
    /// (`inventario.md` §5). false si no hay cofres cerca.
    /// </summary>
    public bool DepositNearby()
    {
        if (((bool)(object)Active.Value) || (!Camp.FreeOnFoot))
        {
            return false;
        }
        if (Storage.NearbyChests().IsEmpty)
        {
            return false;
        }
        Storage.Deposit();
        return true;
    }

    public global::Worldloom.Features.Inventory.Domain.Inventory OpenChest
    {
        get => ((global::Worldloom.Features.Inventory.Domain.Inventory)(((BuildPanel)(object)Panel.Value) switch
        {
            var c107_ when c107_ == BuildPanel.Chest => (_chestOpen is null) ? (global::Worldloom.Features.Inventory.Domain.Inventory)(null) : (global::Worldloom.Features.Inventory.Domain.Inventory)(_state.Chests.GetN(_chestOpen)),
            var c108_ when c108_ == BuildPanel.Bags => ShownGear.Bags,
            _ => null,
        }));
    }

    public string OpenChestName
    {
        get => (((BuildPanel)(object)Panel.Value) == BuildPanel.Bags) ? $"Alforjas de {ShownName}" : "Cofre";
    }

    /// <summary>Clic en la casilla [i] del cofre o las alforjas: a la mochila.</summary>
    public void TakeFromChest(long i)
    {
        var c = OpenChest;
        var s = (c is { } t110_ ? t110_.Slots[i] : default(ItemStack));
        if ((c is null) || (s is null))
        {
            return;
        }
        if (((BuildPanel)(object)Panel.Value) == BuildPanel.Bags)
        {
            long left = Inventory.Add(s.Id, s.Count);
            c.Remove(s.Id, s.Count - left);
            _gearChanged();
            Camp.Receive(new DartMap<string, long>());
            Revision.Value++;
            return;
        }
        long room = Inventory.RoomFor(s.Id);
        long n = System.Math.Min(room, s.Count);
        if (n <= 0)
        {
            Camp.Say("Mochila llena");
            return;
        }
        _request(new DartMap<string, object> { { "k", "cofre" }, { "c", _chestOpen }, { "o", s.Id }, { "n", -n } });
    }

    /// <summary>Clic en la casilla [i] de la mochila: al cofre o a las alforjas.</summary>
    public void PutInChest(long i)
    {
        var c = OpenChest;
        var s = Inventory.Slots[i];
        if ((c is null) || (s is null))
        {
            return;
        }
        if (((BuildPanel)(object)Panel.Value) == BuildPanel.Bags)
        {
            // Las alforjas: 4 casillas más con una compañera de carga
            // (`granja.md` §9.2).
            long room = ShownGear.PutInBags(s.Id, s.Count);
            if (room <= 0)
            {
                return;
            }
            Camp.Spend(new DartMap<string, long> { { s.Id, room } });
            _gearChanged();
            return;
        }
        long pending = _pendingDeposit.Get(s.Id) ?? 0;
        long n = System.Math.Min(c.RoomFor(s.Id), Inventory.Count(s.Id) - pending);
        long give = System.Math.Min(n, s.Count);
        if (give <= 0)
        {
            return;
        }
        _pendingDeposit[s.Id] = pending + give;
        _request(new DartMap<string, object> { { "k", "cofre" }, { "c", _chestOpen }, { "o", s.Id }, { "n", give } });
    }

    /// <summary>«Dejar todo lo que ya hay en el cofre».</summary>
    public void DepositMatching()
    {
        var c = OpenChest;
        if (c is null)
        {
            return;
        }
        var ids = D.Build(new DartSet<string>(), l111_ =>
        {
            foreach (var s in c.Slots)
            {
                if (s is not null)
                {
                    l111_.Add(s.Id);
                }
            }
        });
        for (long i = 0; i < Inventory.Size; i++)
        {
            var s = Inventory.Slots[i];
            if ((s is not null) && ids.Contains(s.Id) && (!s.Def.IsTool))
            {
                PutInChest(i);
            }
        }
    }

    public void ClosePanel()
    {
        Panel.Value = null;
        _chestOpen = null;
        Revision.Value++;
    }

    /// <summary>
    /// Se puede salir de viaje aquí: la posición del lugar (fogata o
    /// santuario), o null.
    /// </summary>
    public Vector3 _canTravelHere()
    {
        long? sit = Camp.SittingAt;
        if (sit is not null)
        {
            return (Camp.PlacedById(sit.Value) is { } t112_ ? t112_.Position : default(Vector3));
        }
        foreach (var s in _shrineSpots())
        {
            if (s.Position.DistanceTo(_pos) < TravelRules.ShrineReach)
            {
                return s.Position;
            }
        }
        return null;
    }

    public DartList<TravelSpot> _shrineSpots()
    {
        long? seed = _seed;
        if (seed is null)
        {
            return new DartList<TravelSpot>();
        }
        if (_clock - _awakeReadAt > 10L)
        {
            _awakeReadAt = _clock;
            _awake = new ProgressStore().Load(seed.Value).Shrines;
        }
        var @field = (_shrines ??= HomeShrineLib.ShrineFieldOf(Game.FlightWorld.Sampler));
        return D.Build(new DartList<TravelSpot>(), l113_ =>
        {
            foreach (long id in _awake)
            {
                if (@field.At(((D.Shr(id, 16)) & 255) - 128, ((D.Shr(id, 8)) & 255) - 128, (id & 255) - 128) is var s114_ && s114_ is { } t115_ && t115_ is var s)
                {
                    l113_.Add(new TravelSpot($"s:{id}", "Santuario", s.Position, shrine: true));
                }
            }
        });
    }

    /// <summary>Los destinos desde aquí (para el panel), con su costo.</summary>
    public DartList<(TravelSpot, long)> Destinations
    {
        get
        {
            var from = _canTravelHere();
            if (from is null)
            {
                return new DartList<(TravelSpot, long)>();
            }
            var spots = D.Build(new DartList<TravelSpot>(), l116_ =>
            {
                foreach (var p in Camp.Placed)
                {
                    if (p.Type == Items.Fogata)
                    {
                        l116_.Add(new TravelSpot($"f:{p.Id}", _fireName(p.Id, p.Position), p.Position));
                    }
                }
                l116_.AddAll(_shrineSpots());
            });
            return D.Build(new DartList<(TravelSpot, long)>(), l117_ =>
            {
                foreach (var s in TravelRules.Destinations(from, spots))
                {
                    l117_.Add((s, TravelRules.CostTo(from, s)));
                }
            });
        }
    }

    /// <summary>Distancia sobre la superficie hasta [spot] (para el panel).</summary>
    public double DistanceTo(TravelSpot spot)
    {
        return TravelRules.SurfaceDistance(_pos, spot.Position);
    }

    public string _fireName(long id, Vector3 at)
    {
        foreach (var b2 in _state.Bases.Values)
        {
            if (b2.Campfire == id)
            {
                return b2.Name;
            }
        }
        var b = _state.BaseAt(at);
        return (b is null) ? "Fogata" : $"Fogata de {b.Name}";
    }

    /// <summary>Y: abre el viaje rápido (en una fogata o un santuario).</summary>
    public void OpenTravel()
    {
        if (((BuildPanel)(object)Panel.Value) == BuildPanel.Travel)
        {
            ClosePanel();
            return;
        }
        if (_canTravelHere() is null)
        {
            Camp.Say("Siéntate en una fogata o ve a un santuario despierto");
            return;
        }
        Panel.Value = BuildPanel.Travel;
        Revision.Value++;
    }

    public void Travel(TravelSpot to, long cost)
    {
        if ((TravelBlocked is { } t118_ ? t118_() : default(bool?)) ?? false)
        {
            Camp.Say("Ahora no se puede viajar");
            return;
        }
        long have = Inventory.Count(TravelRules.Crystal);
        if (have < cost)
        {
            Camp.Say($"Necesitas {cost} {((cost == 1) ? "cristal" : "cristales")} de viaje");
            return;
        }
        if (cost > 0)
        {
            Camp.Spend(new DartMap<string, long> { { TravelRules.Crystal, cost } });
        }
        ClosePanel();
        _travelDest = to;
        _travelT = 0.0;
    }

    public void _updateTravel(double dt)
    {
        if (_travelT < 0L)
        {
            return;
        }
        double before = _travelT;
        _travelT += dt;
        // 0,6 s a negro, se aparece, 0,6 s de vuelta.
        if (before < 0.6 && _travelT >= 0.6)
        {
            var to = _travelDest;
            var up = to.Position.Normalized();
            Vector3 @ref = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
            var side = up.Cross(@ref);
            side.Normalize();
            var at = to.Position + (side * (to.Shrine ? 2.5 : 0.45));
            _travelTo = (at, to.Position);
            Game.Respawn();
            _travelTo = null;
        }
        Fade.Value = (_travelT < 0.6) ? _travelT / 0.6 : D.Clamp((double)(1L - ((_travelT - 0.6) / 0.6)), 0.0, 1.0);
        if (_travelT >= 1.2)
        {
            _travelT = -1.0;
            Fade.Value = 0.0;
            Camp.Say($"Llegaste: {((_travelDest is { } t119_ ? t119_.Name : default(string)) ?? "")}");
        }
    }

    /// <summary>El equipo que muestra el panel: el del ave o el de la compañera.</summary>
    public global::Worldloom.Features.Creatures.Domain.Gear ShownGear
    {
        get => (_gearOf is { } t120_ ? t120_.Gear : default(global::Worldloom.Features.Creatures.Domain.Gear)) ?? Gear;
    }

    /// <summary>Para qué cuerpo es lo que se pone ahora.</summary>
    public GearBody ShownBody
    {
        get => (_gearOf is null) ? GearBody.Bird : GearBody.Of(_gearOf.Species);
    }

    /// <summary>El nombre de la criatura del panel.</summary>
    public string ShownName
    {
        get => (_gearOf is { } t121_ ? t121_.Name : default(string)) ?? Game.BirdTitle;
    }

    /// <summary>
    /// A quién le abriría G el equipo ahora (§5): la montada; si no, la
    /// más cercana a mano entre tu ave y tu compañera de afuera. `bird`:
    /// es el ave; null: nadie cerca.
    /// </summary>
    public (bool Bird, Companion Pal)? _gearTarget()
    {
        var pal = Creatures.Party.Out;
        (Vector3, double)? at = Creatures.CompanionAt;
        if (Creatures.Riding && (pal is not null))
        {
            return (Bird: false, Pal: pal);
        }
        var s = Game.LocalState;
        bool hasBird = Creatures.HasBird;
        if (s.Mounted && hasBird)
        {
            return (Bird: true, Pal: (Companion)(null));
        }
        double best = DartDouble.Infinity;
        (bool Bird, Companion Pal)? @out = default;
        if (hasBird)
        {
            double d = s.Bird.Body.Position.DistanceTo(_pos);
            if (d < 2L + s.Bird.Genome.Size)
            {
                best = d;
                @out = (Bird: true, Pal: (Companion)(null));
            }
        }
        if ((pal is not null) && (at is not null))
        {
            double d = at.Value.Item1.DistanceTo(_pos);
            if (d < 2L + 2L * at.Value.Item2 && d < best)
            {
                @out = (Bird: false, Pal: pal);
            }
        }
        return @out;
    }

    /// <summary>Hay una criatura a mano para G.</summary>
    public bool NearCreature
    {
        get => _gearTarget() is not null;
    }

    /// <summary>G: abre «Equipo de tu criatura» con la montada o la más cercana.</summary>
    public void OpenGear()
    {
        if ((((BuildPanel)(object)Panel.Value) == BuildPanel.Gear) || (((BuildPanel)(object)Panel.Value) == BuildPanel.Bags))
        {
            ClosePanel();
            return;
        }
        (bool Bird, Companion Pal)? t = _gearTarget();
        if (t is null)
        {
            Camp.Say("Acércate a tu criatura");
            return;
        }
        _gearOf = t.Value.Pal;
        Panel.Value = BuildPanel.Gear;
        Revision.Value++;
    }

    /// <summary>
    /// Solo `--foto-equipo`: abre el equipo de [pal] (null: el ave) sin
    /// mirar la distancia.
    /// </summary>
    public void DebugOpenGear(Companion pal)
    {
        _gearOf = pal;
        Panel.Value = BuildPanel.Gear;
        Revision.Value++;
    }

    /// <summary>Cambió el equipo del panel: guarda al dueño que toque.</summary>
    public void _gearChanged()
    {
        if (_gearOf is null)
        {
            _playerDirty = true;
        }
        else
        {
            Creatures.SaveSoon();
        }
        Revision.Value++;
    }

    public void OpenBags()
    {
        if (!ShownGear.HasBags)
        {
            return;
        }
        Panel.Value = BuildPanel.Bags;
        Revision.Value++;
    }

    /// <summary>Pone el objeto de la casilla [i] de la mochila.</summary>
    public void EquipFromSlot(long i)
    {
        var s = Inventory.Slots[i];
        if (s is null)
        {
            return;
        }
        (bool Ok, string Previous, GearRefusal Why) r = ShownGear.Equip(s.Id, ShownBody);
        if (!r.Ok)
        {
            var p = GearItems.ById(s.Id);
            Camp.Say(((string)(r.Why switch
            {
                var c122_ when c122_ == GearRefusal.Duplicate => "Ya lleva ese amuleto",
                var c123_ when c123_ == GearRefusal.DoesNotFit && (((p is { } t124_ ? t124_.Slot : default(GearSlot)) == GearSlot.Saddle) && (!ShownBody.Rideable)) => "No se monta: no lleva silla",
                var c125_ when c125_ == GearRefusal.DoesNotFit => $"No le va: {((p is { } t126_ ? t126_.ForWhom : default(string)) ?? "")}",
                _ => "Eso no se pone",
            })));
            return;
        }
        Camp.Spend(new DartMap<string, long> { { s.Id, 1L } });
        var prev = r.Previous;
        if (prev is not null)
        {
            Camp.Receive(new DartMap<string, long> { { prev, 1L } });
        }
        _gearChanged();
    }

    public void Unequip(GearSlot slot, long index = 0)
    {
        var g = ShownGear;
        var id = g.Unequip(slot, index);
        if (id is null)
        {
            if ((slot == GearSlot.Bags) && g.HasBags)
            {
                Camp.Say("Vacía las alforjas primero");
            }
            return;
        }
        Camp.Receive(new DartMap<string, long> { { id, 1L } });
        _gearChanged();
    }

    public void _updateGear()
    {
        var view = _view;
        if (view is null)
        {
            return;
        }
        var bird = Game.ViewState.Bird;
        var b = bird.Body;
        double size = bird.Genome.Size;
        var up = b.Up;
        var fwd = (b.Forward - (up * b.Forward.Dot(up)));
        if (fwd.Length2 < 1e-8)
        {
            return;
        }
        fwd.Normalize();
        var right = fwd.Cross(up);
        right.Normalize();
        var rot = Quaternion.FromRotation(Matrix3.Columns(right, up, fwd));
        bool near = b.Position.DistanceTo(Game.CameraPosition) < 60L;
        foreach (var e in view.Gear.Entries)
        {
            var worn = Gear.Worn(((GearSlot)(object)e.Key));
            var n = ((Node)(object)e.Value);
            n.Visible = (worn is not null) && near;
            if (!n.Visible)
            {
                continue;
            }
            Vector3 at = ((Vector3)(((GearSlot)(object)e.Key) switch
            {
                var c128_ when (c128_ == GearSlot.Saddle || c128_ == GearSlot.Bags) => bird.Saddle - (up * (0.02 * size)),
                var c129_ when c129_ == GearSlot.Amulet => b.Position + (fwd * (0.35 * size)) + (up * (0.05 * size)),
            }));
            n.Position = at;
            n.Rotation = rot;
            n.Scale = Vector3.All(size);
            if ((((GearSlot)(object)e.Key) == GearSlot.Amulet) && (worn is not null))
            {
                view.SetAmuletColor(_amuletColor[worn] ?? Vector4.Create(1.0, 1.0, 1.0, 1.0));
            }
        }
    }

    /// <summary>
    /// La base de tu establo: ahí trabajan tus compañeras también en la
    /// granja (`granja.md` §9).
    /// </summary>
    public BuildBase StableBase
    {
        get => _myStableBase;
    }

    /// <summary>
    /// Deja [items] en el primer cofre de [base] (lo que traen las
    /// ayudantes de la granja; lo que no cabe se queda afuera).
    /// </summary>
    public void HelpToChest(long @base, DartMap<string, long> items)
    {
        if (items.IsNotEmpty)
        {
            _request(new DartMap<string, object> { { "k", "ayuda" }, { "b", @base }, { "o", items } });
        }
    }

    /// <summary>Las compañeras del establo que se ven y dónde están (para la E).</summary>
    public IEnumerable<(Vector3 At, Companion C)> HelpersShown
    {
        get => (_walkers is { } t130_ ? t130_.Shown : default(IEnumerable<(Vector3 At, Companion C)>)) ?? new DartList<(Vector3 At, Companion C)>();
    }

    public BuildBase _myStableBase
    {
        get
        {
            long? id = _stableBase.GetNV(_seed);
            BuildBase b = (id is null) ? (BuildBase)(null) : (BuildBase)(_state.Bases[id.Value]);
            if ((b is null) || (!_state.HasUse(b.Id, PieceUse.Stable)))
            {
                // Por defecto, la del primer establo.
                PieceRecord first = default;
                foreach (long o in _state.Bases.Keys)
                {
                    var p = ((PieceRecord)(object)_state.Pieces.WithUse(o, PieceUse.Stable).FirstOrNull);
                    if ((p is not null) && ((first is null) || p.Id < first.Id))
                    {
                        first = p;
                    }
                }
                b = (first is null) ? (BuildBase)(null) : (BuildBase)(_state.Bases[first.Base]);
            }
            return b;
        }
    }

    public Vector3 _stablePosition()
    {
        var b = _myStableBase;
        if (b is null)
        {
            return null;
        }
        var p = ((PieceRecord)(object)_state.Pieces.WithUse(b.Id, PieceUse.Stable).FirstOrNull);
        return (p is null) ? (Vector3)(null) : (Vector3)(b.Frame.ToWorld(p.X, p.Z, p.H));
    }

    public void _updateHelp()
    {
        var b = _myStableBase;
        double now = _age;
        if ((b is null) || Creatures.Party.Stable.IsEmpty)
        {
            _helpedUntil = now;
            return;
        }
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
        if (b.Center.DistanceTo(_pos) > StableHelp.AwakeReach)
        {
            return;
        }
        var items = new DartMap<string, long>();
        bool water = false;
        foreach (var c in Creatures.Party.Stable)
        {
            var jobs = StableHelp.JobsFor(c.Species.Elements);
            if (jobs.Contains(HelpJob.Water))
            {
                water = true;
            }
            for (long k = 0; k < System.Math.Min((double)trips, (double)5L); k++)
            {
                var got = StableHelp.Trip(jobs, PlantsLib.MixRoll(c.Genome.Seed, D.Floor((now / StableHelp.Interval)) - k));
                foreach (var e in got.Entries)
                {
                    items[((string)(object)e.Key)] = (items.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
                }
            }
        }
        if (items.IsEmpty && (!water))
        {
            return;
        }
        _request(new DartMap<string, object> { { "k", "ayuda" }, { "b", b.Id }, { "o", items }, { "regar", water } });
    }

    public bool _lightHelp(long @base)
    {
        var b = _myStableBase;
        if ((b is null) || (b.Id != @base))
        {
            return false;
        }
        foreach (var c in Creatures.Party.Stable)
        {
            var jobs = StableHelp.JobsFor(c.Species.Elements);
            if (jobs.Contains(HelpJob.Light))
            {
                return true;
            }
        }
        return false;
    }

    public bool _workbenchNear(Vector3 at)
    {
        var b = _state.BaseAt(at);
        if (b is null)
        {
            return false;
        }
        foreach (var p in _state.PiecesOf(b.Id))
        {
            if ((p.Def.Use == PieceUse.Workbench) && b.Frame.ToWorld(p.X, p.Z, p.H).DistanceTo(at) < 2L)
            {
                return true;
            }
        }
        return false;
    }

    public void _clearView()
    {
        var v = _view;
        foreach (long id in _shown.Keys)
        {
            if (v is { } t131_) t131_.Remove(id);
            if (v is { } t132_) t132_.Remove(-id);
        }
        _shown.Clear();
        _moving.Clear();
        _alive.Clear();
        _bakeDirty = true;
        foreach (long id in (v is { } t133_ ? t133_.FusedBases.ToList() : default(DartList<long>)) ?? new DartList<long>())
        {
            if (v is { } t134_) t134_.DropFused(id);
        }
        _baked.Clear();
        _baking.Clear();
        _bakeGen++;
        foreach (long id in _carriedSolids.Keys)
        {
            if (v is { } t135_) t135_.DropCarried(id);
        }
        _carriedSolids.Clear();
        _localBases.Clear();
        foreach (long b in _baseNear.Keys)
        {
            Game.FlightWorld.Obstacles.Remove(("base", b));
            Game.FlightWorld.CreatureObstacles.Remove(("base", b));
        }
        _baseNear.Clear();
        _solidSig.Clear();
    }

    public void _syncView(double dt)
    {
        var v = _view;
        if (v is null)
        {
            return;
        }
        var cam = Game.CameraPosition;
        // Un cofre que recibe algo no toca lo construido (`rendimiento.md`
        // §10.12): solo avisa a quien escucha.
        bool changed = _state.LayoutRev != _shownLayout;
        bool told = _state.Revision != _shownRev;
        _shownRev = _state.Revision;
        // Las obras cuyas piezas hay que volver a poner (corrida 16: antes,
        // todas las de todas las obras en cada cambio).
        var dirty = new DartSet<long>();
        // Cerca o lejos por base (con margen para no alternar).
        foreach (var b in _state.Bases.Values)
        {
            double d = b.Center.DistanceTo(cam);
            bool? was = _baseNear.Get(b.Id);
            bool near = (was == true) ? d < 70L : d < 60L;
            if (was != near)
            {
                _baseNear[b.Id] = near;
                v.SetFusedNear(b.Id, near);
                foreach (var s in _shown.Values)
                {
                    if (s.Base == b.Id)
                    {
                        s.Shadow = near;
                    }
                }
                changed = true;
                dirty.Add(b.Id);
            }
        }
        if (changed)
        {
            _shownLayout = _state.LayoutRev;
            _bakeDirty = true;
            // Polvo: como mucho 12 nubes por cambio (un plano entero no echa
            // 130 de golpe).
            long dust = 12;
            var w0 = new DartStopwatch();
            w0.Start();
            // Nuevas.
            foreach (var p in _state.Pieces.Values)
            {
                var s = _shown[p.Id];
                // La misma pieza con otros huecos (§5 v3): el registro nuevo.
                if ((s is not null) && s.Dying < 0L && (!D.Identical(s.Piece, p)))
                {
                    s.Piece = p;
                }
                if (s is null)
                {
                    bool fresh = _age - p.Born < 2L;
                    var o136_ = new Shown(p.Base, p, v.Clock);
                    o136_.Grow = fresh ? 0.0 : 1.0;
                    o136_.Shadow = _baseNear.Get(p.Base) ?? false;
                    _shown[p.Id] = o136_;
                    if (fresh)
                    {
                        _moving.Add(p.Id);
                    }
                    if (fresh && dust > 0)
                    {
                        var b = _state.Bases[p.Base];
                        if (b is not null)
                        {
                            dust--;
                            v.Particles.Dust(b.Frame.ToWorld(p.X, p.Z, p.H), b.Up);
                        }
                    }
                }
            }
            // Se van: se achican.
            foreach (var e in _shown.Entries)
            {
                if ((!_state.Pieces.ContainsKey(D.L(e.Key))) && ((Shown)(object)e.Value).Dying < 0L)
                {
                    ((Shown)(object)e.Value).Dying = 0.0;
                    _moving.Add(D.L(e.Key));
                    var b = _state.Bases[((Shown)(object)e.Value).Base];
                    var p = ((Shown)(object)e.Value).Piece;
                    if ((b is not null) && dust > 0)
                    {
                        dust--;
                        v.Particles.Dust(b.Frame.ToWorld(p.X, p.Z, p.H), b.Up);
                    }
                }
            }
            // Lo que choca, por base: solo las obras que cambiaron (corrida 16:
            // se rearmaban todas, con el terreno bajo cada cimiento, en cada
            // cambio). La obra que viaja lo arma en su marco local y lo pasa al
            // mundo cada vez que se mueve.
            ObraLaps.Add("nuevas+polvo", (double)w0.ElapsedMicroseconds / 1000);
            var touched = ObraLaps.Time<DartSet<long>>("huella", () => D.Build(new DartSet<long>(), l137_ =>
            {
                foreach (var b in _state.Bases.Values)
                {
                    if (_solidsChanged(b.Id))
                    {
                        l137_.Add(b.Id);
                    }
                }
            }));
            dirty.AddAll(touched);
            w0.Reset();
            long put = 0;
            foreach (var s in _shown.Values)
            {
                if (dirty.Contains(s.Base) || (!_state.Bases.ContainsKey(s.Base)))
                {
                    _put(v, s);
                    put++;
                }
            }
            ObraLaps.Add("poner piezas", (double)w0.ElapsedMicroseconds / 1000);
            ObraLaps.Add("#puestas", (double)put);
            w0.Reset();
            foreach (var b in _state.Bases.Values)
            {
                if (!touched.Contains(b.Id))
                {
                    continue;
                }
                if (b.Carrier is not null)
                {
                    _carriedSolids[b.Id] = PieceRecords.Solids(_localOf(b), _state.PiecesOf(b.Id), open: _state.OpenDoors);
                    _placeCarriedSolids(b);
                    continue;
                }
                Game.FlightWorld.Obstacles.Put(("base", b.Id), PieceRecords.Solids(b, _state.PiecesOf(b.Id), open: _state.OpenDoors, groundAt: (double x, double z) => _terrainH(b.Frame, x, z)));
                // Pisos altos y techos: solo para las criaturas (§4.7.5 de
                // `criaturas.md`).
                Game.FlightWorld.CreatureObstacles.Put(("base", b.Id), PieceRecords.CreatureSolids(b, _state.PiecesOf(b.Id)));
            }
            ObraLaps.Add("choques", (double)w0.ElapsedMicroseconds / 1000);
            foreach (long id in _carriedSolids.Keys.ToList())
            {
                if ((_state.Bases[id] is { } t138_ ? t138_.Carrier : default(string)) is null)
                {
                    _carriedSolids.Remove(id);
                    _localBases.Remove(id);
                    v.DropCarried(id);
                }
            }
            foreach (long id in _baseNear.Keys.ToList())
            {
                if (!_state.Bases.ContainsKey(id))
                {
                    Game.FlightWorld.Obstacles.Remove(("base", id));
                    Game.FlightWorld.CreatureObstacles.Remove(("base", id));
                    _baseNear.RemoveOrNull(id);
                    _solidSig.RemoveOrNull(id);
                    v.DropFused(id);
                    _baked.Remove(id);
                }
            }
            var o139_ = _alive;
            o139_.Clear();
            o139_.AddAll(_shown.Values.Where((Shown s) => (s.Piece.Type == Pieces.VeletaCobre) || (s.Piece.Def.Use == PieceUse.Pot) || (s.Piece.Def.Use == PieceUse.Lantern)));
        }
        // Quien escucha la revisión (paneles, huertas…) corre aquí.
        if (changed || told)
        {
            ObraLaps.Time<long>("revisión", () => Revision.Value++);
        }
        // Animaciones de entrada y salida, pieza por pieza.
        var anim = new DartStopwatch();
        anim.Start();
        DartList<long> gone = new DartList<long>();
        if (_moving.IsNotEmpty)
        {
            _bakeDirty = true;
        }
        foreach (long id in _moving.ToList())
        {
            var s = _shown[id];
            if (s is null)
            {
                _moving.Remove(id);
            }
            else if (s.Dying >= 0L)
            {
                s.Dying += dt / 0.35;
                if (s.Dying >= 1L)
                {
                    gone.Add(id);
                }
                else
                {
                    _put(v, s);
                }
            }
            else if (s.Grow < 1L)
            {
                s.Grow = System.Math.Min(1.0, s.Grow + (dt / 0.4));
                _put(v, s);
            }
            else
            {
                _moving.Remove(id);
            }
        }
        foreach (long id in gone)
        {
            _moving.Remove(id);
            _shown.Remove(id);
            v.Remove(id);
            v.Remove(-id);
        }
        ObraLaps.Add("crecer", (double)anim.ElapsedMicroseconds / 1000);
        // Las obras unidas (§10 de v3): un trozo subido por cuadro; lo que
        // hay que hornear, cada 0,1 s.
        ObraLaps.Time("subir trozo", v.PumpFused);
        _variantBudget = 1L;
        if (_variantLater.IsNotEmpty)
        {
            long id = D.L(_variantLater.First);
            _variantLater.Remove(id);
            var s = _shown[id];
            if ((s is not null) && s.Dying < 0L)
            {
                ObraLaps.Time("variante", () => { _put(v, s); });
            }
        }
        _bakeT -= dt;
        if (_bakeT <= 0L)
        {
            _bakeT = 0.1;
            var picked = _hammer.Selected;
            if ((picked.Length != _bakeSelected.Length) || (!_bakeSelected.ContainsAll(picked)))
            {
                _bakeDirty = true;
                var o140_ = _bakeSelected;
                o140_.Clear();
                o140_.AddAll(picked);
            }
            if (_bakeDirty)
            {
                ObraLaps.Time("hornear (pedir)", () => { _bakeTick(v); });
            }
        }
        // Plantas que crecen y faroles de noche, cada 1 s.
        _plantT -= dt;
        if (_plantT <= 0L)
        {
            _plantT = 1.0;
            bool night = Night.IsNight(_cycle, _up, Game.WorldTime);
            bool relight = night != _nightLit;
            _nightLit = night;
            foreach (var s in _alive)
            {
                if (s.Dying >= 0L)
                {
                    continue;
                }
                if (s.Piece.Def.Use == PieceUse.Pot)
                {
                    double g = (_state.Pots[s.Piece.Id] is { } t141_ ? t141_.Growth(_age) : default(double?)) ?? (-1.0);
                    if (System.Math.Abs((g - s.PlantGrowth)) > 0.01)
                    {
                        _put(v, s);
                    }
                }
                else if ((s.Piece.Def.Use == PieceUse.Lantern) && (relight || (s.Lit != (night && _lightHelp(s.Base)))))
                {
                    _put(v, s);
                }
            }
        }
    }

    public bool _solidsChanged(long @base)
    {
        long rev = _state.SolidRevOf(@base);
        if (_solidSig.Get(@base) == rev)
        {
            return false;
        }
        _solidSig[@base] = rev;
        return true;
    }

    /// <summary>
    /// Sube la pieza (y su planta) a la capa que toca.
    /// El alto del terreno (sin la obra) en (x, z) del marco [f].
    /// </summary>
    public double _terrainH(BaseFrame f, double x, double z)
    {
        if (f.Afloat)
        {
            return 0.0;
        }
        var d = f.ToWorld(x, z).Normalized();
        return f.ToLocal(d * Game.FlightWorld.FloorRadius(d)).H;
    }

    /// <summary>Vuelve a poner las piezas [ids] (cambió su tinte de selección).</summary>
    public void _refreshPieces(IEnumerable<long> ids)
    {
        var v = _view;
        if (v is null)
        {
            return;
        }
        foreach (long id in ids)
        {
            var s = _shown[id];
            if ((s is not null) && s.Dying < 0L)
            {
                _put(v, s);
            }
        }
    }

    /// <summary>
    /// Una pieza quieta: sin animación, sin elegir, que no cambia de luz y
    /// de una obra que no viaja.
    /// </summary>
    public bool _bakeable(Shown s)
    {
        var b = _state.Bases[s.Base];
        return (b is not null) && (b.Carrier is null) && s.Dying < 0L && s.Grow >= 1L && (s.Piece.Def.Use != PieceUse.Lantern) && (!_hammer.Selected.Contains(s.Piece.Id));
    }

    public void _bakeTick(BuildingView v)
    {
        // Hasta que algo cambie no hay que mirar otra vez; lo que queda a
        // medias (en el isolate, o esperando sus 0,3 s) lo vuelve a pedir.
        _bakeDirty = false;
        var want = new DartMap<long, DartMap<long, PieceRecord>>();
        foreach (var s in _shown.Values)
        {
            if (_bakeable(s))
            {
                (want[s.Base] ??= new DartMap<long, PieceRecord>())[s.Piece.Id] = s.Piece;
            }
        }
        foreach (long @base in D.Build(new DartSet<long>(), l142_ =>
        {
            l142_.AddAll(want.Keys);
            l142_.AddAll(_baked.Keys);
        }))
        {
            if (_baking.Contains(@base))
            {
                _bakeDirty = true;
                continue;
            }
            var w = want[@base] ?? new DartMap<long, PieceRecord>();
            var have = _baked[@base] ?? new DartMap<long, PieceRecord>();
            bool same = w.Length == have.Length;
            // Una horneada que ya no va (se fue, se eligió, cambió): enseguida;
            // si solo hay nuevas, espera 0,3 s quietas (se arma de a muchas).
            bool urgent = false;
            foreach (var e in have.Entries)
            {
                if (!D.Identical(w[D.L(e.Key)], ((PieceRecord)(object)e.Value)))
                {
                    same = false;
                    urgent = true;
                    break;
                }
            }
            if (same)
            {
                _bakeWanted.RemoveOrNull(@base);
                continue;
            }
            _bakeDirty = true;
            double since = _bakeWanted.PutIfAbsent(@base, () => _clock);
            if ((!urgent) && _clock - since < 0.3)
            {
                continue;
            }
            _bakeWanted.RemoveOrNull(@base);
            _bake(v, @base, DartMap<long, PieceRecord>.Of(w));
        }
    }

    public void _bake(BuildingView v, long @base, DartMap<long, PieceRecord> w)
    {
        var b = _state.Bases[@base];
        if ((b is null) || w.IsEmpty)
        {
            v.DropFused(@base);
            _baked.Remove(@base);
            foreach (var s in _shown.Values)
            {
                if (s.Base == @base)
                {
                    _put(v, s);
                }
            }
            return;
        }
        var local = new BuildBase(@base, new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.0, 1.0, 0.0), "", east: Vector3.Create(1.0, 0.0, 0.0));
        // Paredes apiladas: sin la viga ni la solera que se juntan (§2.4).
        var joints = WallJoints.Of(_state.PiecesOf(@base));
        var parts = D.Build(new DartList<FusePart>(), l143_ =>
        {
            foreach (var p in w.Values)
            {
                l143_.Add(new FusePart(p.Type, p.Mask, DartTyped.Float32ListFromList(PieceRecords.Matrix(local, p).Storage), joints: joints.Get(p.Id) ?? 0));
            }
        });
        _baking.Add(@base);
        long gen = _bakeGen;
        var watch = new DartStopwatch();
        watch.Start();
        ObraFuseWorker.Instance.Fuse(parts).Then((PackedObra m) =>
        {
            var arrived = new DartStopwatch();
            arrived.Start();
            ObraLaps.Add("#horneado llega", 1.0);
            // Lo que tardó desde pedirlo (en el isolate, no en este hilo).
            ObraLaps.Add("horneado isolate", (double)watch.ElapsedMicroseconds / 1000);
            try
            {
                if (_disposed || (gen != _bakeGen) || (!D.Identical(_view, v)))
                {
                    _baking.Remove(@base);
                    return;
                }
                var bb = _state.Bases[@base];
                if (bb is null)
                {
                    _baking.Remove(@base);
                    return;
                }
                LastBakeMs = (double)watch.ElapsedMicroseconds / 1000;
                var f = bb.Frame;
                v.PutFused(@base, Matrix4.Columns(Vector4.Create(f.East.X, f.East.Y, f.East.Z, 0.0), Vector4.Create(f.Up.X, f.Up.Y, f.Up.Z, 0.0), Vector4.Create(f.North.X, f.North.Y, f.North.Z, 0.0), Vector4.Create(f.Center.X, f.Center.Y, f.Center.Z, 1.0)), m, near: _baseNear.Get(@base) ?? false, ready: () =>
                {
                    // Ya se dibuja la malla unida (subida de a un trozo por cuadro):
                    // recién ahora salen las piezas sueltas.
                    _baking.Remove(@base);
                    if (_disposed || (gen != _bakeGen))
                    {
                        return;
                    }
                    _baked[@base] = w;
                    LastBakePieces = w.Length;
                    ObraLaps.Time("cambio a unida", () =>
                    {
                        foreach (var s in _shown.Values)
                        {
                            if (s.Base == @base)
                            {
                                _put(v, s);
                            }
                        }
                    });
                });
            }
            finally
            {
                ObraLaps.Add("horneado llega", (double)arrived.ElapsedMicroseconds / 1000);
            }
        }, onError: (object e) =>
        {
            _baking.Remove(@base);
            PrintLib.DebugPrint($"obra unida {@base}: {D.S(e)}", default);
        });
    }

    /// <summary>
    /// Si [s] va ya con la capa de su variante. Lo que se va a hornear en
    /// un momento (recién puesto, quieto) va con la malla de siempre hasta
    /// entonces: no se arma una capa por cada pilar de un plano (corrida
    /// 16). Lo que queda suelto (elegido) la arma, de a una por cuadro; las
    /// demás esperan en [_variantLater].
    /// </summary>
    public bool _variantNow(BuildingView v, Shown s)
    {
        if (v.HasVariant(s.Piece.Type, s.Piece.Mask))
        {
            return true;
        }
        if (!_hammer.Selected.Contains(s.Piece.Id))
        {
            return false;
        }
        if (_variantBudget > 0)
        {
            _variantBudget--;
            _variantLater.Remove(s.Piece.Id);
            return true;
        }
        _variantLater.Add(s.Piece.Id);
        return false;
    }

    public void _put(BuildingView v, Shown s)
    {
        var b = _state.Bases[s.Base];
        if (b is null)
        {
            v.Remove(s.Piece.Id);
            v.Remove(-s.Piece.Id);
            return;
        }
        double scale = (s.Dying >= 0L) ? System.Math.Max(0.001, 1L - s.Dying) : 0.85 + 0.15 * (s.Grow * s.Grow * (3L - 2L * s.Grow));
        // La obra que viaja: en su marco local, en su capa (§11.3).
        bool carried = b.Carrier is not null;
        float[] rec = PieceRecords.PieceRecord(carried ? _localOf(b) : b, s.Piece, scale: scale);
        // Lo elegido (`construccion_v3.md` §7): un tinte claro y azulado.
        if (_hammer.Selected.Contains(s.Piece.Id))
        {
            rec[20] = (float)(1.25);
            rec[21] = (float)(1.35);
            rec[22] = (float)(1.6);
        }
        if (s.Piece.Def.Use == PieceUse.Lantern)
        {
            s.Lit = _nightLit && _lightHelp(s.Base);
            double k = _nightLit ? (s.Lit ? 1.5 : 1.2) : 1.0;
            rec[20] = (float)(k);
            rec[21] = (float)(k);
            rec[22] = (float)(k);
        }
        // En la malla unida de su obra (§10), o la versión de antes ahí
        // hasta que llegue la nueva (un hueco con X sin parpadeo, §5).
        var inFused = (_baked[s.Base] is { } t144_ ? t144_[s.Piece.Id] : default(PieceRecord));
        var show = FuseSwap.Of(baked: D.Identical(inFused, s.Piece), older: (inFused is not null) && (!D.Identical(inFused, s.Piece)), bakeable: _bakeable(s));
        if (carried)
        {
            v.PutCarried(b.Id, s.Piece.Id, rec, shadow: s.Shadow, born: s.Born);
        }
        else if (show != FuseShow.Loose)
        {
            v.Remove(s.Piece.Id);
        }
        else if (PieceMasks.Variant(s.Piece.Type, s.Piece.Mask) && _variantNow(v, s))
        {
            // Pared con huecos (`construccion_v3.md` §5) o pilar a la medida del
            // terreno (§2.1): la capa de su variante.
            v.PutVariant(s.Piece.Id, s.Piece.Type, s.Piece.Mask, rec, shadow: s.Shadow, born: s.Born);
        }
        else
        {
            v.Put(s.Piece.Id, rec, shadow: s.Shadow, born: s.Born);
        }
        // La flecha de la veleta (§5.4): la clave negativa, como la hoja.
        if (s.Piece.Type == Pieces.VeletaCobre)
        {
            s.Vane = _vaneAngle(b, s);
            float[] arrow = PieceRecords.VaneRecord(carried ? _localOf(b) : b, s.Piece, s.Vane, scale: scale);
            if (carried)
            {
                v.PutCarried(b.Id, -s.Piece.Id, arrow, shadow: s.Shadow, born: s.Born);
            }
            else
            {
                v.Put(-s.Piece.Id, arrow, shadow: s.Shadow, born: s.Born);
            }
            return;
        }
        // La hoja de la puerta (§7.3): la clave negativa (una puerta no es
        // maceta).
        if (s.Piece.Def.Use == PieceUse.Door)
        {
            float[] leaf = PieceRecords.LeafRecord(carried ? _localOf(b) : b, s.Piece, open: _state.OpenDoors.Contains(s.Piece.Id), scale: scale);
            if (carried)
            {
                v.PutCarried(b.Id, -s.Piece.Id, leaf, shadow: s.Shadow, born: s.Born);
            }
            else
            {
                v.Put(-s.Piece.Id, leaf, shadow: s.Shadow, born: s.Born);
            }
            return;
        }
        // La planta de la maceta: la clave negativa.
        var pot = _state.Pots[s.Piece.Id];
        var def = (pot is { } t145_ ? t145_.Def : default(PlantDef));
        if ((pot is null) || (def is null) || s.Dying >= 0L)
        {
            v.Remove(-s.Piece.Id);
            s.PlantGrowth = -1.0;
            return;
        }
        double g = pot.Growth(_age);
        s.PlantGrowth = g;
        var recs = PieceRecords.PlantRecords(carried ? _localOf(b) : b, s.Piece, def, g);
        float[] all = new float[recs.Length * (((long, float[]))(object)recs.First).Item2.Length];
        for (long i = 0; i < recs.Length; i++)
        {
            all.SetAll(i * (((long, float[]))(object)recs.First).Item2.Length, recs[i].Item2);
        }
        if (carried)
        {
            v.PutManyCarried(b.Id, -s.Piece.Id, all, recs.Length, shadow: s.Shadow, born: s.Born);
        }
        else
        {
            v.PutMany(-s.Piece.Id, all, recs.Length, shadow: s.Shadow, born: s.Born);
        }
    }

    public BuildBase _localOf(BuildBase b)
    {
        return (_localBases[b.Id] ??= new BuildBase(b.Id, new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.0, 1.0, 0.0), b.Name, carrier: b.Carrier, east: Vector3.Create(1.0, 0.0, 0.0)));
    }

    /// <summary>Si hay una obra que viaja sobre [carrier] (la especie del titán).</summary>
    public bool HasCarried(string carrier)
    {
        return _state.Bases.Values.Any((BuildBase b) => b.Carrier == carrier);
    }

    /// <summary>
    /// El titán [carrier] se movió: su obra toma el marco nuevo (centro,
    /// arriba y x en el mundo). Lo llama el titán cada cuadro, después de
    /// caminar, así las piezas, los pisos y el martillo no se atrasan.
    /// </summary>
    public void MoveCarrier(string carrier, Vector3 center, Vector3 up, Vector3 east)
    {
        foreach (var b in _state.Bases.Values)
        {
            if (b.Carrier != carrier)
            {
                continue;
            }
            b.Frame.MoveTo(center, up, east);
            var f = b.Frame;
            if (_view is { } t146_) t146_.Carry(b.Id, Matrix4.Columns(Vector4.Create(f.East.X, f.East.Y, f.East.Z, 0.0), Vector4.Create(f.Up.X, f.Up.Y, f.Up.Z, 0.0), Vector4.Create(f.North.X, f.North.Y, f.North.Z, 0.0), Vector4.Create(f.Center.X, f.Center.Y, f.Center.Z, 1.0)));
            _placeCarriedSolids(b);
        }
    }

    /// <summary>Pasa lo que choca de la obra que viaja [b] de su marco al mundo.</summary>
    public void _placeCarriedSolids(BuildBase b)
    {
        float[] local = _carriedSolids[b.Id];
        if (local is null)
        {
            return;
        }
        Game.FlightWorld.Obstacles.Put(("base", b.Id), PieceRecords.CarrySolids(local, b.Frame));
    }

    /// <summary>
    /// Funda la obra del lomo del titán [carrier] recién domado, con su
    /// marco ahora (la sala la valida: una por titán).
    /// </summary>
    public void FoundCarried(string carrier, string name, Vector3 center, Vector3 up, Vector3 east)
    {
        if (HasCarried(carrier))
        {
            return;
        }
        _request(new DartMap<string, object>
        {
            { "k", "fundar_lomo" },
            { "lomo", carrier },
            { "nombre", name },
            { "c", BuildStateLib.BuildVecJson(center) },
            { "u", BuildStateLib.BuildVecJson(up) },
            { "e", BuildStateLib.BuildVecJson(east) },
        });
    }

    /// <summary>Hace [req] a nombre de la obra. Lo que cambió, vacío si no se pudo.</summary>
    public DartList<DartMap<string, object>> _asWork(DartMap<string, object> req)
    {
        var s = Coop.Session;
        if ((s is not null) && (!s.IsHost))
        {
            return new DartList<DartMap<string, object>>();
        }
        var changes = _authority.Handle(D.Build(new DartMap<string, object>(), l147_ =>
        {
            l147_.AddAll(req);
            l147_["j"] = BuildState.WorksAuthor;
        }), _age);
        if (changes.IsEmpty)
        {
            return changes;
        }
        _applyAll(changes);
        if (s is { } t148_) t148_.SendGame(new DartMap<string, object> { { "k", "f9cambios" }, { "c", changes } });
        return changes;
    }

    /// <summary>Funda una obra en [at] con [piece] en el medio, a [h] del suelo.</summary>
    public (long Base, long Piece)? FoundWork(Vector3 at, string piece, double h)
    {
        var got = _asWork(new DartMap<string, object>
        {
            { "k", "proyectar" },
            { "fb", new DartMap<string, DartList<double>>
            {
                { "c", BuildStateLib.BuildVecJson(at) },
                { "u", BuildStateLib.BuildVecJson(at.Normalized()) },
            } },
            { "nombre", "Torre del hilo" },
            { "p", DartList<DartList<object>>.Of(new DartList<object>[]
            {
                DartList<object>.Of(new object[] { piece, 0.0, 0.0, h, 0.0 }),
            }) },
        });
        var plan = ((DartMap<string, object>)(object)got.Where((DartMap<string, object> c) => D.Eq(c["k"], "proyectado")).FirstOrNull);
        if (plan is null)
        {
            return null;
        }
        long @base = D.ToInt((D.Num(plan["b"])));
        if (!RaiseWork(D.ToInt((D.Num(plan["i"]))), 0L))
        {
            return null;
        }
        return (Base: @base, Piece: ((PieceRecord)(object)_state.PiecesOf(@base).First).Id);
    }

    public bool ProjectWork(long @base, string name, DartList<DartList<object>> rows)
    {
        return _asWork(new DartMap<string, object> { { "k", "proyectar" }, { "b", @base }, { "nombre", name }, { "p", rows } }).IsNotEmpty;
    }

    /// <summary>Sube la pieza [index] del andamio [scaffold]: la pagó la obra.</summary>
    public bool RaiseWork(long scaffold, long index)
    {
        var sc = _state.Scaffolds[scaffold];
        (double H, string Type, double X, double Yaw, double Z)? p = (sc is { } t149_ ? t149_.Pending.Get(index) : default((double H, string Type, double X, double Yaw, double Z)?));
        if ((sc is null) || (p is null))
        {
            return false;
        }
        return _asWork(new DartMap<string, object>
        {
            { "k", "construir" },
            { "b", sc.Base },
            { "o", p.Value.Type },
            { "x", p.Value.X },
            { "z", p.Value.Z },
            { "h", p.Value.H },
            { "g", p.Value.Yaw },
            { "a", DartList<long>.Of(new long[] { scaffold, index }) },
            { "inv", (p.Value.Type == Pieces.CorazonTorre) ? new DartMap<string, long>() : Pieces.Of(p.Value.Type).Cost },
            { "cofres", new DartMap<string, object>() },
        }).IsNotEmpty;
    }

    /// <summary>Saca del andamio una pieza que no entra.</summary>
    public void DropWork(long scaffold, long index)
    {
        _asWork(new DartMap<string, object> { { "k", "quitar_pendiente" }, { "i", scaffold }, { "x", index } });
    }

    public void _request(DartMap<string, object> req)
    {
        var r = D.Build(new DartMap<string, object>(), l150_ =>
        {
            l150_.AddAll(req);
            l150_["j"] = _me;
        });
        var s = Coop.Session;
        if ((s is null) || s.IsHost)
        {
            var changes = _authority.Handle(r, _age);
            _applyAll(changes);
            if ((s is not null) && changes.IsNotEmpty)
            {
                s.SendGame(new DartMap<string, object> { { "k", "f9cambios" }, { "c", changes } });
            }
            if (changes.IsEmpty)
            {
                _refused(r);
            }
        }
        else
        {
            s.SendGame(new DartMap<string, object> { { "k", "f9pedido" }, { "r", r } });
        }
    }

    public void _refused(DartMap<string, object> r)
    {
        if (D.Eq(r["k"], "cofre"))
        {
            _pendingDeposit.RemoveOrNull(r["o"]);
        }
        switch (r["k"])
        {
            case "construir":
                Camp.Say("No se pudo colocar");
                break;
            case "deshacer":
                Camp.Say("No se pudo deshacer");
                break;
        }
    }

    public void _applyAll(DartList<DartMap<string, object>> changes)
    {
        foreach (var c in changes)
        {
            long? s = ((D.NumOrNull(c["s"])) is { } t151_ ? D.ToInt(t151_) : default(long?));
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
        _worldDirty = true;
        if ((D.Eq(c["k"], "cofre")) && (D.Eq(c["j"], _me)))
        {
            var id = ((string)c["o"]) ?? "";
            long n = ((D.NumOrNull(c["n"])) is { } t152_ ? D.ToInt(t152_) : default(long?)) ?? 0;
            if (n > 0)
            {
                long left = (_pendingDeposit.Get(id) ?? 0) - n;
                if (left > 0)
                {
                    _pendingDeposit[id] = left;
                }
                else
                {
                    _pendingDeposit.RemoveOrNull(id);
                }
            }
        }
        if (fx.Spent.IsNotEmpty)
        {
            Camp.Spend(fx.Spent);
        }
        if (fx.Gained.IsNotEmpty)
        {
            Camp.Receive(fx.Gained);
        }
        if (D.Eq(c["j"], _me))
        {
            switch (c["k"])
            {
                case "fundada":
                    _activeBase = D.ToInt((D.Num(c["b"])));
                    // La del lomo la anuncia el titán (`colosales.md` §11.2).
                    if (c["lomo"] is null)
                    {
                        Camp.Say($"Fundaste {D.S(c["nombre"])}");
                    }
                    break;
                case "deshecha":
                    break;
            }
        }
        if ((D.Eq(c["k"], "borrada")) && (_activeBase == ((D.NumOrNull(c["b"])) is { } t153_ ? D.ToInt(t153_) : default(long?))))
        {
            _activeBase = null;
            if (((bool)(object)Active.Value))
            {
                ToggleBuild();
            }
        }
        Revision.Value++;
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
            // Con la versión de obra: una v2 y una v3 no se mezclan
            // (`construccion_v3.md` §9).
            s.SendGame(new DartMap<string, object> { { "k", "f9hola" }, { "j", $"{s.LocalId}" }, { "v", BuildState.FormatVersion } });
        }
    }

    public bool _onGame(long from, DartMap<string, object> d)
    {
        var k = d["k"];
        if ((!(k is string)) || (!DartString.StartsWith(((string)k), "f9")))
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
            case "f9pedido":
                if (!s.IsHost)
                {
                    return true;
                }
                var r = ((D.AsMap<object, object>(d["r"])) is { } t154_ ? t154_.Cast<string, object>() : default(DartMap<string, object>));
                if (r is null)
                {
                    return true;
                }
                var changes = _authority.Handle(D.Build(new DartMap<string, object>(), l155_ =>
                {
                    l155_.AddAll(r);
                    l155_["j"] = $"{from}";
                }), _age);
                _applyAll(changes);
                if (changes.IsNotEmpty)
                {
                    s.SendGame(new DartMap<string, object> { { "k", "f9cambios" }, { "c", changes } });
                }
                break;
            case "f9cambios":
                if (s.IsHost)
                {
                    return true;
                }
                _applyAll(D.Build(new DartList<DartMap<string, object>>(), l156_ =>
                {
                    foreach (var c in (D.AsList<object>(d["c"])) ?? new DartList<object>())
                    {
                        l156_.Add((D.AsMap<object, object>(c)).Cast<string, object>());
                    }
                }));
                break;
            case "f9hola":
                if (!s.IsHost)
                {
                    return true;
                }
                if (!D.Eq(d["v"], BuildState.FormatVersion))
                {
                    return true;
                }
                s.SendGame(new DartMap<string, object> { { "k", "f9mundo" }, { "para", $"{from}" }, { "w", _state.ToJson() } });
                break;
            case "f9mundo":
                if (s.IsHost || (!D.Eq(d["para"], $"{s.LocalId}")) || _gotWorld)
                {
                    return true;
                }
                _gotWorld = true;
                _resetState();
                var w = ((D.AsMap<object, object>(d["w"])) is { } t157_ ? t157_.Cast<string, object>() : default(DartMap<string, object>));
                if (w is not null)
                {
                    _state.LoadJson(w);
                }
                break;
        }
        return true;
    }
}
