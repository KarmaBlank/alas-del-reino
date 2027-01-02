// Traducido de features/wildlife/presentation/wild_controller.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>El suelo de los animales, preguntado al planeta.</summary>
public partial class WildControllerGround : WaterGround, AnimalGroundAt, AnimalSolids
{
    public readonly PlanetFlightWorld World;

    public WildControllerGround(PlanetFlightWorld world)
    {
        this.World = world;
    }

    public double FloorRadius(Vector3 d)
    {
        return World.FloorRadius(d);
    }

    public double FloorRadiusAt(Vector3 d, double feet)
    {
        return World.FloorRadiusFor(d, feet);
    }

    public bool IsWater(Vector3 d)
    {
        return World.IsWater(d);
    }

    public double SurfaceRadius(Vector3 d)
    {
        return World.SurfaceRadius(d);
    }

    public Vector3 Push(Vector3 p, double r) => World.ObstaclePush(p, r);
}

/// <summary>Un animal vivo con su celda (para olvidarlo al alejarse).</summary>
public partial class WildControllerLive
{
    public readonly AnimalAgent Agent;
    public readonly AnimalSpawn Spawn;
    /// <summary>Se va (lejos): se encoge y se quita.</summary>
    public bool Leaving = false;
    public readonly DartList<PartPose> Poses = new DartList<PartPose>();
    /// <summary>
    /// Lejos va a medio ritmo (§13.6): el tiempo que le falta pasar y si
    /// dio un paso este cuadro (solo entonces se rehace la pose).
    /// </summary>
    public double Pending = 0.0;
    public bool Stepped = true;
    /// <summary>Lo que su cuerpo de esqueleto lee cada cuadro (F3a).</summary>
    private FaunaInput InputLate;
    private bool InputLateSet;
    public FaunaInput Input
    {
        get
        {
            if (!InputLateSet) { InputLate = new FaunaInput(Agent.Id, Agent.Def.Kind); InputLateSet = true; }
            return InputLate;
        }
        set { InputLate = value; InputLateSet = true; }
    }
    /// <summary>Si está en la tanda de los lejanos ([WildView.landFar]).</summary>
    public bool InFar = false;
    /// <summary>Si algo tapa la vista al jugador (§13.3.1) y cuándo se vuelve a ver.</summary>
    public bool PlayerHidden = false;
    public double SightIn = 0.0;
    /// <summary>Quieto en su lugar (para las fotos, `--foto-fauna`): no da pasos.</summary>
    public bool Frozen = false;

    public WildControllerLive(AnimalAgent agent, AnimalSpawn spawn)
    {
        this.Agent = agent;
        this.Spawn = spawn;
    }
}

/// <summary>
/// Lo que se muestra en el HUD de la fase 8 (barra de pesca, aliento y
/// efectos de comida). Se lee en cada cuadro con un `CustomPainter`.
/// </summary>
public partial class WildHud
{
    /// <summary>
    /// Pelea de pesca (`pesca_y_cocina.md` §4.2.3): visible, tensión 0–1,
    /// lado al que jalar (−1 / +1), si ya contrarresta, aviso de cambio,
    /// pez cansado, dónde va el pez entre el jugador y el tope del sedal
    /// (0–1), lado al que nada y el reloj (para latir).
    /// </summary>
    public bool Fight = false;
    public double Tension = 0.0;
    public double Line = 0.0;
    public double Time = 0.0;
    public long PullHint = 0;
    public long FishSide = 0;
    public bool Countering = false;
    public bool Warning = false;
    public bool Tired = false;
    public bool Reeling = false;
    /// <summary>Picada (§4.2.5, §4.2.6): «¡Pica! ¡Clic!» sobre la mira.</summary>
    public bool Bite = false;
    /// <summary>El pez sacado que se ve delante de la cámara (texto y opacidad).</summary>
    public string Caught;
    public double CaughtAlpha = 0.0;
    /// <summary>
    /// Cartel de un final del lance sobre la mira (§4.2.6): texto, si va
    /// en rojo y su opacidad.
    /// </summary>
    public string Notice;
    public bool NoticeRed = false;
    public double NoticeAlpha = 0.0;
    /// <summary>
    /// Anillo de dónde caerá el corcho (§4.2.7): puntos en ejes de la
    /// cámara (x, y, z por punto), su centro, si es agua y el campo
    /// vertical de la cámara (rad) para proyectarlo.
    /// </summary>
    public bool AimOn = false;
    /// <summary>
    /// Anillo de dónde caerá el corcho (§4.2.7): puntos en ejes de la
    /// cámara (x, y, z por punto), su centro, si es agua y el campo
    /// vertical de la cámara (rad) para proyectarlo.
    /// </summary>
    public bool AimWater = false;
    /// <summary>Aviso junto al anillo («Carga más para llegar al agua», §4.2.9).</summary>
    public string AimHint;
    /// <summary>El aviso de abajo está bajado (caña en la mano, §4.2.9).</summary>
    public bool LowPrompt = false;
    public readonly DartList<double> AimRing = DartList<double>.Filled(3 * (CastGuide.RingPoints + 1), 0.0);
    public readonly DartList<double> AimCenter = DartList<double>.Filled(3L, 0.0);
    public double FovY = 1.0;
    /// <summary>Carga del lance (−1: no se carga).</summary>
    public double Charge = -1.0;
    /// <summary>Oxígeno 0–1 y qué tanto se ve la barra (0: oculta, §5.3).</summary>
    public double Breath = 1.0;
    /// <summary>Oxígeno 0–1 y qué tanto se ve la barra (0: oculta, §5.3).</summary>
    public double BreathAlpha = 0.0;
    /// <summary>Efectos activos (texto corto con el tiempo).</summary>
    public DartList<string> Meals = new DartList<string>();
}

/// <summary>
/// Fase 8 (`pesca_y_cocina.md`): fauna que huye, caza, trampas, pesca,
/// buceo con cardúmenes, aliento y comidas. Se engancha al campamento
/// (sus puertas) y a la sala del coop.
/// </summary>
public partial class WildController
{
    /// <summary>Tope de animales de caza vivos (34, antes 28; §13.6).</summary>
    public const double _animalRange = 36.0;
    /// <summary>Tope de animales de caza vivos (34, antes 28; §13.6).</summary>
    public const long _maxAnimals = 34;
    /// <summary>La de la partida que se ve (para `--foto-nado`).</summary>
    public static WildController Live;
    /// <summary>Hasta dónde se le da un plato a la compañera (u).</summary>
    public const double FeedReach = 0.9;
    /// <summary>Más allá de 18 u los animales van a medio ritmo (§13.6).</summary>
    public const double _halfRateRange2 = 324.0;
    public const long _farEvery = 3;
    /// <summary>El aviso sin peces cerca del corcho (§4.2.15).</summary>
    public const string NoFishNotice = "No hay peces cerca del corcho";
    /// <summary>Largo de la caña de la mano (`ResourceMeshes.held`, en sus unidades).</summary>
    public const double _handRodTip = 0.16;
    public static readonly Vector3 _xAxis = Vector3.Create(1.0, 0.0, 0.0);
    public static readonly Vector3 _zAxis = Vector3.Create(0.0, 0.0, 1.0);
    public const double _fightScale = 2.75;
    public readonly WorldGame Game;
    public readonly CampController Camp;
    public readonly CoopController Coop;
    public readonly CampStore _store;
    /// <summary>
    /// Dar comida a una criatura salvaje cerca (fase 5,
    /// `CreatureController.offerFood`): devuelve true si alguna la comió.
    /// Lo conecta la página.
    /// </summary>
    public System.Func<Food, string, string, bool> OfferToCreature;
    public readonly WildState State = new WildState();
    public readonly MealBuffs Buffs = new MealBuffs();
    /// <summary>Cocinar con las manos en la fogata (§6.3, §6.4).</summary>
    private CookingController CookingLate;
    private bool CookingLateSet;
    public CookingController Cooking
    {
        get
        {
            if (!CookingLateSet) { CookingLate = new CookingController(Game, Camp); CookingLateSet = true; }
            return CookingLate;
        }
        set { CookingLate = value; CookingLateSet = true; }
    }
    public readonly global::Worldloom.Features.Fishing.Domain.Breath Breath = new global::Worldloom.Features.Fishing.Domain.Breath();
    /// <summary>La picada la deciden los peces a la vista (§4.2.15).</summary>
    private FishingMinigame FishingLate;
    private bool FishingLateSet;
    public FishingMinigame Fishing
    {
        get
        {
            if (!FishingLateSet) { FishingLate = D.Also(new FishingMinigame((() => _rand.NextDouble())), o1_ => { o1_.Driven = true; }); FishingLateSet = true; }
            return FishingLate;
        }
        set { FishingLate = value; FishingLateSet = true; }
    }
    public readonly WildHud Hud = new WildHud();
    /// <summary>Sube cada cuadro que el HUD cambia (repinta).</summary>
    public readonly ValueNotifier<long> HudTick = new ValueNotifier<long>(0L);
    public readonly DartRandom _rand = new DartRandom();
    public WildView _view;
    /// <summary>
    /// Cuerpos con esqueleto de la fauna cercana (`fauna_por_planeta.md`
    /// §6, F3a); el resto, con el dibujo simple.
    /// </summary>
    public global::Worldloom.Features.Wildlife.Presentation.FaunaBodies _bodies;
    public SurfaceGrid _grid;
    public WildControllerGround _ground;
    public long? _seed;
    /// <summary>Gorriones, patos, peces que saltan e insectos (§13.2).</summary>
    public WildAmbient _ambient;
    public readonly AmbientFrame _ambientFrame = new AmbientFrame();
    public double _clock = 0.0;
    public readonly DartMap<long, WildControllerLive> _live = new DartMap<long, WildControllerLive>();
    public readonly DartMap<SurfaceCell, DartList<AnimalSpawn>> _cellSpawns = new DartMap<SurfaceCell, DartList<AnimalSpawn>>();
    public Vector3 _cellsAt;
    public double _cellsT = 0.0;
    // Jugador.
    public readonly Vector3 _pos = new Vector3(default(Vector3.CtorZero));
    // Jugador.
    public readonly Vector3 _prevPos = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _up = Vector3.Create(0.0, 1.0, 0.0);
    public readonly Vector3 _fwd = Vector3.Create(0.0, 0.0, 1.0);
    public double _speed = 0.0;
    // Temporales.
    public readonly Vector3 _r = new Vector3(default(Vector3.CtorZero));
    // Temporales.
    public readonly Vector3 _u = new Vector3(default(Vector3.CtorZero));
    // Temporales.
    public readonly Vector3 _f = new Vector3(default(Vector3.CtorZero));
    // Temporales.
    public readonly Vector3 _tmp = new Vector3(default(Vector3.CtorZero));
    // Temporales.
    public readonly Vector3 _tmp2 = new Vector3(default(Vector3.CtorZero));
    public bool _dirty = false;
    public double _saveAt = 0.0;
    public object _sessionSeen;
    /// <summary>Si este mundo es del jugador (`coop.md` §9).</summary>
    public WorldOwner _owner;
    // ── Comidas (§6) ───────────────────────────────────────────────────
    public double _mealsSaveAt = 0.0;
    public double _mountAteAt = -1e9;
    public long _frameNo = 0;
    // ── Pesca (§4) ─────────────────────────────────────────────────────
    public readonly Vector3 _castFrom = new Vector3(default(Vector3.CtorZero));
    // ── Pesca (§4) ─────────────────────────────────────────────────────
    public readonly Vector3 _castTo = new Vector3(default(Vector3.CtorZero));
    // ── Pesca (§4) ─────────────────────────────────────────────────────
    public readonly Vector3 _bobber = new Vector3(default(Vector3.CtorZero));
    // ── Pesca (§4) ─────────────────────────────────────────────────────
    public readonly Vector3 _tip = new Vector3(default(Vector3.CtorZero));
    public bool _castInWater = false;
    // Apuntar y leer el lance (§4.2.6): dónde caería con la carga de
    // ahora, los anillos de agua y el cartel de los finales.
    public readonly Vector3 _aimTo = new Vector3(default(Vector3.CtorZero));
    public bool _aimInWater = false;
    public string _castHint;
    public double _ringT = -1.0;
    public double _noticeT = 0.0;
    public string _notice;
    public bool _noticeRed = false;
    public FishPhase _lastPhase = FishPhase.Idle;
    // El pez a la vista (§4.2.1, §4.2.3): dónde está, hacia dónde mira y
    // el marco de la pelea (desde el jugador hacia la boya y su derecha).
    public readonly Vector3 _fishAt = new Vector3(default(Vector3.CtorZero));
    // El pez a la vista (§4.2.1, §4.2.3): dónde está, hacia dónde mira y
    // el marco de la pelea (desde el jugador hacia la boya y su derecha).
    public readonly Vector3 _fishHead = Vector3.Create(1.0, 0.0, 0.0);
    // El pez a la vista (§4.2.1, §4.2.3): dónde está, hacia dónde mira y
    // el marco de la pelea (desde el jugador hacia la boya y su derecha).
    public readonly Vector3 _fightFrom = new Vector3(default(Vector3.CtorZero));
    // El pez a la vista (§4.2.1, §4.2.3): dónde está, hacia dónde mira y
    // el marco de la pelea (desde el jugador hacia la boya y su derecha).
    public readonly Vector3 _fightFwd = Vector3.Create(1.0, 0.0, 0.0);
    // El pez a la vista (§4.2.1, §4.2.3): dónde está, hacia dónde mira y
    // el marco de la pelea (desde el jugador hacia la boya y su derecha).
    public readonly Vector3 _fightRight = Vector3.Create(0.0, 0.0, 1.0);
    // El pez a la vista (§4.2.1, §4.2.3): dónde está, hacia dónde mira y
    // el marco de la pelea (desde el jugador hacia la boya y su derecha).
    public readonly Vector3 _headWant = new Vector3(default(Vector3.CtorZero));
    public double _fishShow = 0.0;
    public double _fishRad = 1.2;
    public double _fishAng = 0.0;
    public double _fishRoll = 0.0;
    public double _fishPitch = 0.0;
    public double _swim = 0.3;
    public double _trailT = 0.0;
    public double _lastJumpT = -1.0;
    public bool _lastWarn = false;
    public bool _fishDrawn = false;
    /// <summary>
    /// El aviso de abajo baja con la caña en la mano (§4.2.9): no tapa el
    /// anillo de la mira. Lo escucha la página.
    /// </summary>
    public readonly ValueNotifier<bool> LowPrompt = new ValueNotifier<bool>(false);
    public readonly Vector3 _aimHit = new Vector3(default(Vector3.CtorZero));
    /// <summary>Lo que dice el anillo mientras cargas (§4.2.9); null si cae en agua.</summary>
    public string _aimHint;
    // ── Población y picada (§4.2.15) ──────────────────────────────────
    public readonly BaitWatch _bait = new BaitWatch(D.Let<DartRandom, System.Func<double>>(new DartRandom(0xba17L), o_ => (() => o_.NextDouble())));
    public readonly DartMap<SurfaceCell, DartList<(StockFish, ShadowSpec)>> _stock = new DartMap<SurfaceCell, DartList<(StockFish, ShadowSpec)>>();
    public readonly DartMap<long, StockFish> _stockById = new DartMap<long, StockFish>();
    public readonly DartList<ShadowSpec> _specs = new DartList<ShadowSpec>();
    public readonly DartList<(long Id, Vector3 Position)> _baitFish = new DartList<(long Id, Vector3 Position)>();
    public Vector3 _stockAt;
    public long? _hookedId;
    public bool _quietShown = false;
    /// <summary>Para `--foto-tension`: los peces se acercan pero no pican.</summary>
    public bool DebugNoBite = false;
    /// <summary>
    /// Para `--foto-tension`: peleando, fija lo que jalas (−1..1) y la
    /// tensión (sin romper el sedal) cada cuadro. null: lo normal.
    /// </summary>
    public double? DebugPull;
    /// <summary>
    /// Para `--foto-tension`: peleando, fija lo que jalas (−1..1) y la
    /// tensión (sin romper el sedal) cada cuadro. null: lo normal.
    /// </summary>
    public double? DebugTension;
    /// <summary>Para `--foto-tension`: el ánimo del pez fijo (null: corre).</summary>
    public FishMood DebugMood;
    public readonly Vector3 _swimP = new Vector3(default(Vector3.CtorZero));
    public bool _holding = false;
    public readonly Vector3 _ringA = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _ringB = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _ringC = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _ringP = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _ringQ = new Vector3(default(Vector3.CtorZero));
    public readonly RodAim _rodAim = new RodAim();
    /// <summary>
    /// Hacia dónde apunta el palo (mundo, unitario): de ahí sale la punta
    /// doblada (§4.2.5).
    /// </summary>
    public readonly Vector3 _rodDir = Vector3.Create(0.0, 1.0, 0.0);
    public bool _lastNibble = false;
    public double _rodAimWeight3 = 0.0;
    // ── El pez sacado vuela a la cámara (§4.2.5) ──
    public FishCatch _landed;
    public double _landT = -1.0;
    public bool _landSoundDone = false;
    public string _caughtText;
    public readonly Vector3 _landFrom = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _landAt = new Vector3(default(Vector3.CtorZero));
    public readonly DartList<PartPose> _trophyPose = D.Build(new DartList<PartPose>(), l2_ =>
    {
        for (long i = 0; i < AnimalRig.TrophyParts; i++)
        {
            l2_.Add(new PartPose());
        }
    });
    public double _rodAimWeight = 0.0;
    public double _reelSpin = 0.0;
    public Node _handRodSeen;
    public double _frameDt = (double)1L / 60L;
    // ── Buceo con peces (§5) ───────────────────────────────────────────
    public readonly DartMap<SurfaceCell, DartList<FishSchool>> _schools = new DartMap<SurfaceCell, DartList<FishSchool>>();
    public Vector3 _schoolsAt;
    public double _schoolsFade = 0.0;
    /// <summary>Columnas de luz, motas y burbujas bajo el agua (`water.md` §6.2).</summary>
    public UnderwaterFx _underFx;
    /// <summary>El pez a mano buceando (§5.2), o null; lo busca [_findHandFish].</summary>
    public SchoolFish _handFish;
    public FishSchool _handSchool;
    public readonly Vector3 _look = new Vector3(default(Vector3.CtorZero));
    // ── Dibujo ─────────────────────────────────────────────────────────
    public readonly DartList<PartPose> _fishPose = DartList<PartPose>.Of(new PartPose[] { new PartPose(), new PartPose(), new PartPose() });
    public readonly DartMap<AnimalKind, DartList<PartPose>> _trapPoses = new DartMap<AnimalKind, DartList<PartPose>>();
    public readonly DartRandom _plopPitch = new DartRandom(0x91L);
    public readonly FishingLine _rope = new FishingLine();
    public readonly Vector3 _windVec = new Vector3(default(Vector3.CtorZero));
    public readonly DiveHint _diveHint = new DiveHint();
    public double _lineClock = 0.0;
    public readonly Vector3 _side = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _lineDir = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _lineFrom = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _seg = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _tmp3 = new Vector3(default(Vector3.CtorZero));
    // ── HUD ────────────────────────────────────────────────────────────
    public string _mealsKey = "";

    public WildController(WorldGame game, CampController camp, CoopController coop, CampStore store = null)
    {
        this.Game = game;
        this.Camp = camp;
        this.Coop = coop;
        this._store = store ?? new CampStore();
        Live = this;
        // Se encadena (como el pico, el balde y la granja): si se creara
        // después de ellos, reemplazarlo les quitaba el clic.
        System.Func<ItemStack, bool> prevUse = Camp.OnUse;
        var o3_ = Camp;
        o3_.FrameHooks.Add(_frame);
        o3_.FrameHookNames[_frame] = "caza";
        o3_.OnUse = ((ItemStack hand) => _onUse(hand) || ((prevUse is { } t4_ ? t4_(hand) : default(bool?)) ?? false));
        o3_.OnUseUp = _onUseUp;
        o3_.OnCancel = _onCancel;
        o3_.OnSwingImpact = _onSwing;
        o3_.OnPlacedTap = _onTrap;
        o3_.OnInteractFirst = _onInteractFirst;
        // La rueda gira la brocheta o revuelve la olla (§6.3, §6.4).
        o3_.OnWheelFirst = Cooking.Wheel;
        o3_.PromptFirst = Cooking.Prompt;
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
                if (previous is { } t5_) t5_(from, data);
            }
        };
        var meals = _store.ReadJson(DartList<string>.Of(new string[] { "comidas.json" }));
        Buffs.LoadJson((meals is { } t6_ ? t6_["activas"] : default(object)));
        Game.CreatureMeals.LoadJson((meals is { } t7_ ? t7_["criaturas"] : default(object)));
    }

    /// <summary>Solo pruebas y fotos: los cuerpos de la fauna.</summary>
    public global::Worldloom.Features.Wildlife.Presentation.FaunaBodies FaunaBodies
    {
        get => _bodies;
    }

    public bool _authorityHere
    {
        get => (Coop.Session is null) || Coop.Session.IsHost;
    }

    /// <summary>Solo `--foto-nado`: los peces de los cardúmenes cerca.</summary>
    public IEnumerable<SchoolFish> DebugFish
    {
        get
        {
            foreach (var list in _schools.Values)
            {
                foreach (var s in list)
                {
                    foreach (var y_ in s.Fish) yield return y_;
                }
            }
        }
    }

    public void Dispose()
    {
        if (D.Identical(Live, this))
        {
            Live = null;
        }
        if (D.Identical(WildAmbient.Live, _ambient))
        {
            WildAmbient.Live = null;
        }
        if (_underFx is { } t9_ && t9_.Root.Parent is { } t8_) t8_.Remove(_underFx.Root);
        _save();
        _owner.Dispose();
        Camp.FrameHooks.Remove(_frame);
        var o10_ = Camp;
        o10_.OnUse = null;
        o10_.OnUseUp = null;
        o10_.OnCancel = null;
        o10_.OnSwingImpact = null;
        o10_.OnPlacedTap = null;
        o10_.OnInteractFirst = null;
        o10_.OnWheelFirst = null;
        o10_.PromptFirst = null;
        o10_.NightSight = false;
        Cooking.Dispose();
        _detachRod();
        if (_view is { } t11_) t11_.Dispose();
        if (_bodies is { } t12_) t12_.Dispose();
        HudTick.Dispose();
        LowPrompt.Dispose();
    }

    /// <summary>
    /// Algo enorme pisó en [at] (la tortuga colosal, `colosales.md` §7.3):
    /// la fauna a menos de [radius] u huye hacia el otro lado.
    /// </summary>
    public void ScareFrom(Vector3 at, double radius)
    {
        foreach (var l in _live.Values)
        {
            var a = l.Agent;
            if (a.Position.DistanceTo(at) > radius)
            {
                continue;
            }
            a.Panic(at, 0.1 + 0.5 * _rand.NextDouble());
        }
    }

    // ── Cuadro ─────────────────────────────────────────────────────────
    public void _frame(double dt)
    {
        long? seed = Game.PlanetSeed;
        if (seed is null)
        {
            return;
        }
        if (seed.Value != _seed)
        {
            _load(seed.Value);
        }
        _clock += dt;
        _frameDt = dt;
        _watchSession();
        var rider = Game.LocalState.Rider;
        _prevPos.SetFrom(_pos);
        _pos.SetFrom(rider.Position);
        _up.SetFrom(rider.Up);
        _fwd.SetFrom(rider.Forward);
        if (dt > 0L)
        {
            double v = _prevPos.DistanceTo(_pos) / dt;
            _speed += (System.Math.Min(v, (double)50L) - _speed) * (1L - System.Math.Exp((-8L) * dt));
        }
        _updateMeals(dt);
        _updateBreath(dt);
        SubLaps.Mark("caza:antes");
        _updateAnimals(dt);
        SubLaps.Mark("caza:animales");
        _updateAmbient(dt);
        SubLaps.Mark("caza:ambiente");
        _updateFishing(dt);
        _updateSchools(dt);
        _updateUnderwater(dt);
        _findHandFish();
        SubLaps.Mark("caza:agua");
        if (_bodies is not null) _bodies.Roofed = Game.Underground > 0.5 && Game.CaveDepth > 2.5;
        if (_bodies is { } t13_) t13_.Update(dt, D.Build(new DartList<FaunaInput>(), l14_ =>
        {
            foreach (var l in _live.Values)
            {
                if (!l.Leaving && !Game.BehindRock(l.Agent.Position))
                {
                    l14_.Add(FaunaBridge.FromAgent(l.Agent, l.Input));
                }
            }
        }), Game.CameraPosition, Game.ViewCone);
        SubLaps.Mark("caza:cuerpos");
        _draw();
        SubLaps.Mark("caza:dibujo");
        _updateHud(dt);
        Cooking.Frame(dt);
        if (_dirty && _authorityHere && _clock - _saveAt > 20L)
        {
            _saveAt = _clock;
            _save();
        }
    }

    public void _load(long seed)
    {
        if (_seed is not null)
        {
            _save();
        }
        _seed = seed;
        _owner.Loaded(seed);
        if (_view is { } t15_) t15_.Dispose();
        if (_bodies is { } t16_) t16_.Dispose();
        _detachRod();
        _view = new WildView(Game.Scene);
        _bodies = new global::Worldloom.Features.Wildlife.Presentation.FaunaBodies(Game.Scene, Game.FlightWorld);
        _attachRod();
        var w = Game.FlightWorld;
        _grid = new SurfaceGrid(w.SeaRadius);
        _ground = new WildControllerGround(w);
        _ambient = new WildAmbient(seed: seed, grid: _grid, ground: _ground, seaRadius: w.SeaRadius, habitatAt: (Vector3 d2) => Animals.HabitatAt(w.FloorRadius(d2) - w.SeaRadius, WildSpawner.CellRoll(seed, _grid.CellOf(d2))));
        // Un pez que sube a picar deja un anillo en el agua (§13.2.1).
        _ambient.OnRise = (Vector3 at) =>
        {
            Game.WaterRipples.Touch(at, 0.18);
            _plop(at, 0.3);
        };
        _ambient.Jumps.OnSplash = _plop;
        _live.Clear();
        _cellSpawns.Clear();
        _schools.Clear();
        _cellsAt = null;
        var d = _store.ReadJson(DartList<string>.Of(new string[] { "mundos", $"{seed}", "fauna.json" }));
        if ((d is not null) && _owner.Mine && (Coop.Session is null))
        {
            State.LoadJson(d);
        }
        else
        {
            State.LoadJson(new DartMap<string, object>());
        }
    }

    public void _save()
    {
        long? seed = _seed;
        if ((seed is not null) && _authorityHere && _owner.Mine)
        {
            State.Prune(Camp.WorldAge);
            _store.WriteJson(DartList<string>.Of(new string[] { "mundos", $"{seed.Value}", "fauna.json" }), State.ToJson());
        }
        _store.WriteJson(DartList<string>.Of(new string[] { "comidas.json" }), new DartMap<string, object> { { "version", 1L }, { "activas", Buffs.ToJson() } });
        _dirty = false;
    }

    /// <summary>
    /// Línea de vista al jugador (§13.3.1), cada 0,25 s y solo si está a
    /// una distancia en la que importa.
    /// </summary>
    public void _updateSight(WildControllerLive l, double dt)
    {
        var a = l.Agent;
        l.SightIn -= dt;
        if (l.SightIn > 0L)
        {
            return;
        }
        l.SightIn = 0.25;
        double d = a.Position.DistanceTo(_pos);
        if (a.Dead || d > a.Def.Alert * 2L || d < 0.8)
        {
            l.PlayerHidden = false;
            return;
        }
        var w = Game.FlightWorld;
        var up = a.Position.Normalized();
        var eye = a.Position + (up * (a.Def.Length * a.Size * 0.8));
        var chest = _pos + (_pos.Normalized() * 0.12);
        l.PlayerHidden = SightLine.Hidden(eye, chest, surfaceRadius: w.SurfaceRadius, blocked: (Vector3 p) => w.ObstaclePush(p, SightLine.Probe) is not null);
    }

    public void _updateMeals(double dt)
    {
        var creatures = Game.CreatureMeals;
        long before = Buffs.Revision + creatures.Revision;
        Buffs.Step(dt);
        creatures.Step(dt);
        Camp.NightSight = Buffs.NightSight;
        // Vida 2× más rápido: se suma lo que falta a la recuperación normal.
        var h = Game.Health;
        if (Buffs.RegenMultiplier > 1L && (!h.NoRegen) && (!h.IsDead) && (!h.IsFull) && h.SinceHurt >= h.Tuning.RegenDelay)
        {
            h.Value = System.Math.Min(h.Tuning.Max, h.Value + h.Tuning.RegenRate * (Buffs.RegenMultiplier - 1L) * dt);
        }
        long now = Buffs.Revision + creatures.Revision;
        bool any = Buffs.Active.IsNotEmpty || creatures.Mount.Active.IsNotEmpty || creatures.Companion.Active.IsNotEmpty;
        if ((now != before) || (any && _clock - _mealsSaveAt > 30L))
        {
            _mealsSaveAt = _clock;
            _store.WriteJson(DartList<string>.Of(new string[] { "comidas.json" }), new DartMap<string, object>
            {
                { "version", 2L },
                { "activas", Buffs.ToJson() },
                { "criaturas", creatures.ToJson() },
            });
        }
    }

    /// <summary>La E sobre una criatura con comida en la mano: se la da a esa.</summary>
    public bool Give(string key)
    {
        var hand = Camp.InHand;
        return hand is not null && Camp.Inventory.Count(hand.Id) > 0 && _eat(hand, to: key, toPal: key == CreatureLink.CompanionKey && Dishes.OfItem(hand.Id) is not null);
    }

    /// <summary>
    /// Clic con un plato (§6.5): montado se lo das a la montura; a pie, te
    /// lo comes. Con [to] (la E), a esa criatura.
    /// </summary>
    public bool _eat(ItemStack hand, string to = null, bool toPal = false)
    {
        (DishDef, DishGrade)? dish = Dishes.OfItem(hand.Id);
        if (dish is not null)
        {
            if (Camp.Inventory.Count(hand.Id) <= 0)
            {
                return true;
            }
            var (def, grade) = dish.Value;
            bool riding = Game.LocalState.Mounted || Game.OnCreature;
            // A la salvaje que miras (`progreso_doma.md` §4): con E; montado, con el clic.
            if ((to is not null || riding) && !toPal && (OfferToCreature?.Invoke(null, hand.Id, to) ?? false))
            {
                Camp.Spend(new DartMap<string, long> { { hand.Id, 1L } });
                return true;
            }
            if (to is not null && !toPal)
            {
                return false;
            }
            if (riding || toPal)
            {
                MealBuffs who = riding ? Game.CreatureMeals.Mount : Game.CreatureMeals.Companion;
                Camp.Spend(new DartMap<string, long> { { hand.Id, 1L } });
                var got = who.Eat(def, grade: grade, creature: true);
                string name = riding ? (Game.OnCreature ? (Game.CompanionName ?? "Tu criatura") : "Tu ave") : (Game.CompanionName ?? "Tu criatura");
                foreach (var e in got)
                {
                    Camp.Say(_effectLine(e.Kind, e.Amount * Dishes.Factor(grade)));
                }
                if (!riding)
                {
                    if (Game.CompanionAte is { } t18_) t18_();
                }
                // Un bocado recarga la estamina de la montura (§4.2).
                if (riding)
                {
                    Game.MountStamina.Eat();
                }
                return true;
            }
            if (def.Player.IsEmpty)
            {
                Camp.Say("Es para tus criaturas: dáselo a tu criatura o montado");
                return true;
            }
            Camp.StartEating(hand.Id, () =>
            {
            if (Camp.Inventory.Count(hand.Id) <= 0) return;
            Camp.Spend(new DartMap<string, long> { { hand.Id, 1L } });
            Buffs.Eat(def, grade: grade);
            // Lo cocinado llena más (`progresion_y_automatizacion.md` §3.1).
            // Con cultivos llena más (`fauna_por_planeta.md` §4).
            Game.Hunger.EatDish(Dishes.Fill(def, grade));
            foreach (var e in def.Player)
            {
                Camp.Say(_effectName(e.Kind));
            }
            });
            return true;
        }
        // Pez, bayas o cosecha: si hay una criatura salvaje cerca, se le da.
        var food = FoodClick.Of(hand.Id);
        // A pie, el clic es para ti y la E para ella (`criaturas.md` §17.10.11).
        bool mounted = Game.LocalState.Mounted || Game.OnCreature;
        if ((food is not null) && (to is not null || mounted) && (OfferToCreature?.Invoke(food, hand.Id, to) ?? false))
        {
            Camp.Spend(new DartMap<string, long> { { hand.Id, 1L } });
            return true;
        }
        if (to is not null)
        {
            return false;
        }
        // Montado y sin salvaje a tiro: un bocado para tu montura (§4.2).
        if ((food is not null) && (Game.LocalState.Mounted || Game.OnCreature) && (!_mountAteRecently()))
        {
            Camp.Spend(new DartMap<string, long> { { hand.Id, 1L } });
            Game.MountStamina.Eat();
            return true;
        }
        return false;
    }

    /// <summary>
    /// Un bocado por segundo a la montura (no se vacía el bolsillo con un
    /// clic sostenido).
    /// </summary>
    public bool _mountAteRecently()
    {
        if (_clock - _mountAteAt < 1L)
        {
            return true;
        }
        _mountAteAt = _clock;
        return false;
    }

    /// <summary>Cuánto mira la cámara hacia [at] (1 de frente).</summary>
    public double _facing(Vector3 at)
    {
        var d = at - Game.CameraPosition;
        if (d.Length2 < 1e-10)
        {
            return 1.0;
        }
        return d.Normalized().Dot(Game.CameraLook);
    }

    public static string _effectName(MealEffectKind k)
    {
        return ((string)(k switch
        {
            var c20_ when c20_ == MealEffectKind.Regen => "Vida más rápido",
            var c21_ when c21_ == MealEffectKind.Breath => "Oxígeno ×2",
            var c22_ when c22_ == MealEffectKind.NightSight => "Ves mejor de noche",
            var c23_ when c23_ == MealEffectKind.Stamina => "Más estamina",
            var c24_ when c24_ == MealEffectKind.Speed => "Más rápida",
            var c25_ when c25_ == MealEffectKind.Strength => "Más ataque",
            var c26_ when c26_ == MealEffectKind.Endurance => "Más aguante",
        }));
    }

    public static string _effectLine(MealEffectKind k, double amount)
    {
        var pct = $"+{D.Round((amount * 100L))} %";
        return ((string)(k switch
        {
            var c27_ when c27_ == MealEffectKind.Stamina => $"Estamina {pct}",
            var c28_ when c28_ == MealEffectKind.Speed => $"Velocidad {pct}",
            var c29_ when c29_ == MealEffectKind.Strength => $"Ataque {pct}",
            var c30_ when c30_ == MealEffectKind.Endurance => $"Aguante {pct}",
            _ => _effectName(k),
        }));
    }

    // ── Oxígeno (§5.3) ─────────────────────────────────────────────────
    public void _updateBreath(double dt)
    {
        var ride = Game.LocalState;
        bool under = ride.Rider.IsDiving;
        // Montado (ave o criatura) no baja: la buceadora lleva su burbuja.
        bool free = ride.Mounted || Game.OnCreature;
        Breath.Step(dt, underwater: under, free: free, multiplier: Buffs.BreathMultiplier);
        // Vacío: duele poco a poco, sin sacudida (ya no sube solo).
        double hurt = global::Worldloom.Features.Fishing.Domain.Breath.DrownDamage(dt, underwater: under, empty: Breath.Empty, free: free);
        if (hurt > 0L)
        {
            Game.HurtPlayer(hurt);
        }
    }

    // ── Fauna (§3) ─────────────────────────────────────────────────────
    public bool _nearBase(Vector3 at, double range = 20.0)
    {
        foreach (var p in Camp.Placed)
        {
            if (((p.Type == Items.Fogata) || (p.Type == Items.Lecho)) && p.Position.DistanceTo(at) < range)
            {
                return true;
            }
        }
        return false;
    }

    public void _refreshCells()
    {
        var grid = _grid;
        var w = Game.FlightWorld;
        long seed = _seed.Value;
        var want = grid.CellsNear(_pos, _animalRange).ToSet();
        _cellSpawns.RemoveWhere((SurfaceCell c, DartList<AnimalSpawn> _1) => !want.Contains(c));
        foreach (var c in want)
        {
            if (_cellSpawns.ContainsKey(c))
            {
                continue;
            }
            var d = grid.Direction(c, 0.5, 0.5);
            double h = w.FloorRadius(d) - w.SeaRadius;
            bool water = w.IsWater(d);
            _cellSpawns[c] = water ? new DartList<AnimalSpawn>() : WildSpawner.SpawnsIn(seed, c, heightAboveSea: h, nearBase: _nearBase(d * w.SeaRadius));
        }
        // Los que quedaron lejos del jugador, se encogen y se quitan. Cuenta
        // dónde está el animal, no dónde nació: perseguido lejos de su casa,
        // desaparecía al lado del jugador (`fauna_por_planeta.md` §8.3).
        foreach (var l in _live.Values)
        {
            if (WildSpawner.Leaves(l.Agent.Position.DistanceTo(_pos), _animalRange, homeNear: _cellSpawns.ContainsKey(l.Spawn.Cell)))
            {
                l.Leaving = true;
            }
        }
        // Nuevos, de los más cercanos, hasta el tope.
        DartList<(double, AnimalSpawn)> cands = new DartList<(double, AnimalSpawn)>();
        double age = Camp.WorldAge;
        foreach (var list in _cellSpawns.Values)
        {
            foreach (var s in list)
            {
                if (_live.ContainsKey(s.Id) || (!State.Alive(s.Id, age)))
                {
                    continue;
                }
                var dir = grid.Direction(s.Cell, s.Fu, s.Fv, _tmp);
                var o32_ = _tmp2;
                o32_.SetFrom(dir);
                o32_.Scale(w.SeaRadius);
                cands.Add((_tmp2.DistanceTo(_pos), s));
            }
        }
        cands.Sort(((double, AnimalSpawn) a, (double, AnimalSpawn) b) => D.Compare(a.Item1, b.Item1));
        long active = _live.Values.Where((WildControllerLive l) => !l.Leaving).Length;
        double night = Camp.NightFactor;
        foreach (var it33_ in cands)
        {
            double dist = it33_.Item1;
            var s = it33_.Item2;
            if (active >= _maxAnimals || dist > _animalRange)
            {
                break;
            }
            // Los nocturnos de día no salen de su madriguera (§13.4).
            if ((!Animals.Awake(s.Def, night, 0.5)) && (s.Def.Activity == AnimalActivity.Night))
            {
                continue;
            }
            var dir = grid.Direction(s.Cell, s.Fu, s.Fv);
            if (w.IsWater(dir))
            {
                continue;
            }
            if (AnimalAgent.IsWall(w.FloorRadius, dir))
            {
                continue;
            }
            var home = dir * w.FloorRadius(dir);
            var a = new AnimalAgent(id: s.Id, def: s.Def, home: home, size: s.Size, seed: s.Seed, groundPhase: (D.Mod(active, 5)) * 0.04, group: s.Group);
            var l = new WildControllerLive(a, s);
            for (long i = 0; i < AnimalRig.Count(s.Def.Kind); i++)
            {
                l.Poses.Add(new PartPose());
            }
            _live[s.Id] = l;
            active++;
        }
    }

    public bool _far(WildControllerLive l)
    {
        var a = l.Agent;
        return (!l.Leaving) && (!a.Hidden) && (a.State != AnimalState.Flee) && (!a.Dead) && a.Position.DistanceToSquared(_pos) > _halfRateRange2;
    }

    public void _updateAnimals(double dt)
    {
        _cellsT -= dt;
        if ((_cellsAt is null) || _cellsAt.DistanceTo(_pos) > 4L || _cellsT <= 0L)
        {
            _cellsAt = _pos.Clone();
            _cellsT = 2.0;
            _refreshCells();
        }
        var g = _ground;
        double age = Camp.WorldAge;
        var ride = Game.LocalState;
        var bird = ride.Bird.Body;
        double night = Camp.NightFactor;
        DartList<long> gone = default;
        _frameNo++;
        foreach (var l in _live.Values)
        {
            var a = l.Agent;
            l.Stepped = true;
            if (l.Leaving || a.Hidden)
            {
                a.Fade -= dt / 0.8;
                if (a.Fade <= 0L)
                {
                    (gone ??= new DartList<long>()).Add(a.Id);
                }
                continue;
            }
            if ((!a.Dead) && (!State.Alive(a.Id, age)))
            {
                // Lo cazó otro jugador.
                a.Hit(99L);
            }
            // Lejos y sin huir: un paso cada [_farEvery] cuadros con el tiempo
            // junto, todos en el mismo cuadro: así su tanda ([WildView.landFar])
            // se toca solo ese cuadro (rendimiento, 2026-12-14: re-empacar las
            // tandas de los animales cada cuadro era ~9 % del hilo).
            l.Pending += dt;
            if (_far(l) && ((D.Mod(_frameNo, _farEvery)) != 0))
            {
                l.Stepped = false;
                continue;
            }
            // Tras la roca: uno de cada 8 cuadros, sin acumular.
            bool behind = Game.BehindRock(a.Position);
            if (behind && D.Mod(_frameNo + a.Id, 8) != 0)
            {
                l.Stepped = false;
                continue;
            }
            double stepDt = behind ? System.Math.Min(l.Pending, 0.04) : l.Pending;
            l.Pending = 0.0;
            if (l.Frozen)
            {
                continue;
            }
            _updateSight(l, stepDt);
            a.Step(stepDt, _pos, _speed, g, bird: bird.Position, birdSpeed: System.Math.Abs(bird.Speed), mounted: ride.Mounted, night: night, playerHidden: l.PlayerHidden, worldAge: age);
            if (a.WantsPrey)
            {
                a.Hunt(_preyFor(a));
            }
            if (a.Dead && a.DyingT > 1.2)
            {
                (gone ??= new DartList<long>()).Add(a.Id);
            }
        }
        // Manada: al huir uno, huyen los de su grupo cerca (§13.3).
        foreach (var l in _live.Values)
        {
            var a = l.Agent;
            if ((!a.StartedFleeing) || a.Group < 0 || (!Animals.Herds(a.Def)))
            {
                continue;
            }
            foreach (var o in _live.Values)
            {
                var b = o.Agent;
                if ((b.Group != a.Group) || D.Identical(b, a))
                {
                    continue;
                }
                if (b.Position.DistanceTo(a.Position) > 10L)
                {
                    continue;
                }
                b.Panic(a.Threat, 0.1 + 0.3 * _rand.NextDouble());
            }
        }
        foreach (long id in gone ?? new DartList<long>())
        {
            _live.Remove(id);
        }
    }

    /// <summary>
    /// La presa más cercana del zorro [fox] (`fauna_por_planeta.md` §8.6);
    /// se busca como mucho cada 10 s por zorro.
    /// </summary>
    AnimalAgent _preyFor(AnimalAgent fox)
    {
        AnimalAgent best = null;
        double bd = DartDouble.Infinity;
        foreach (var l in _live.Values)
        {
            if (l.Leaving || (!FaunaLife.IsPrey(fox, l.Agent)))
            {
                continue;
            }
            double d = l.Agent.Position.DistanceToSquared(fox.Position);
            if (d < bd)
            {
                bd = d;
                best = l.Agent;
            }
        }
        return best;
    }

    public void _updateAmbient(double dt)
    {
        var ride = Game.LocalState;
        var fr = _ambientFrame;
        fr.PlayerSpeed = _speed;
        fr.Bird = ride.Bird.Body.Position;
        fr.BirdSpeed = System.Math.Abs(ride.Bird.Body.Speed);
        fr.Mounted = ride.Mounted;
        fr.Night = Camp.NightFactor;
        fr.Player.SetFrom(_pos);
        // Los peces de la población y el corcho (§4.2.15).
        _refreshStock();
        if (_ambient is { } t34_) t34_.FishSpecs = _specs;
        if (_ambient is { } t35_) t35_.FishFocus = _bait.Active ? (Vector3)(_castTo) : (Vector3)(null);
        if (_ambient is { } t36_) t36_.Update(dt, fr);
    }

    /// <summary>
    /// Pega al animal más cercano a [at] a ≤ [radius] u (más su tamaño).
    /// Para el hacha (aquí) y para el arco y la espada de la fase 6
    /// (`pesca_y_cocina.md` §3.4). Devuelve true si pegó.
    /// </summary>
    public bool Hit(Vector3 at, double radius, long damage)
    {
        WildControllerLive best = default;
        double bd = DartDouble.Infinity;
        foreach (var l in _live.Values)
        {
            var a = l.Agent;
            if (a.Dead || l.Leaving)
            {
                continue;
            }
            double reach = radius + a.Def.Length * a.Size * 0.6;
            var o37_ = _tmp;
            o37_.SetFrom(a.Position);
            o37_.AddScaled(a.Position.Normalized(), a.Def.Length * a.Size * 0.3);
            // Con cuerpo de esqueleto, la distancia a su torso y sus patas.
            var spheres = (_bodies is { } t38_ ? t38_.HitSpheres(a.Id) : default(DartList<(Vector3, double)>));
            double d = (spheres is null) ? _tmp.DistanceTo(at) : FaunaHitbox.Distance(spheres, at) + a.Def.Length * a.Size * 0.6;
            if (d <= reach && d < bd)
            {
                bd = d;
                best = l;
            }
        }
        if (best is null)
        {
            return false;
        }
        _strike(best, damage);
        return true;
    }

    /// <summary>
    /// Blancos para las flechas del arco (`combate.md` §5.0): los animales
    /// de caza a ≤ 70 u de [near], con su volumen real (`AnimalHitbox`).
    /// Antes no eran blanco y las flechas los atravesaban.
    /// </summary>
    public DartList<(Vector3 Center, string Key, double Radius)> ArrowTargets(Vector3 near)
    {
        return D.Build(new DartList<(Vector3 Center, string Key, double Radius)>(), l39_ =>
        {
            foreach (var l in _live.Values)
            {
                if ((!l.Agent.Dead) && (!l.Leaving) && (!l.Agent.Hidden) && l.Agent.Position.DistanceTo(near) < 70L)
                {
                    foreach (var it40_ in (_bodies is { } t41_ ? t41_.HitSpheres(l.Agent.Id) : default(DartList<(Vector3, double)>)) ?? AnimalHitbox.Spheres(l.Agent.Def, l.Agent.Def.Length * l.Agent.Size, l.Agent.Position, l.Agent.Heading))
                    {
                        var c = it40_.Item1;
                        double r = it40_.Item2;
                        l39_.Add((Center: c, Key: $"caza:{l.Agent.Id}", Radius: r));
                    }
                }
            }
        });
    }

    /// <summary>
    /// Una flecha tocó el blanco [key] (de [arrowTargets]): cuenta como un
    /// golpe del hacha (`AnimalDef.hits`). true si era de la caza.
    /// </summary>
    public bool ArrowHit(string key, Vector3 at)
    {
        if (!DartString.StartsWith(key, "caza:"))
        {
            return false;
        }
        long? id = DartInt.TryParse(DartString.Substring(key, 5L));
        foreach (var l in _live.Values)
        {
            if ((l.Agent.Id == id) && (!l.Agent.Dead))
            {
                _strike(l, 1L);
                break;
            }
        }
        return true;
    }

    public void _strike(WildControllerLive best, long damage)
    {
        var a = best.Agent;
        bool died = a.Hit(damage);
        if (Camp.CampView is { } t42_) t42_.Particles.Chips(a.Position, a.Heading, a.Position.Normalized(), color: Vector3.Create(0.85, 0.82, 0.78));
        if (died)
        {
            double until = Camp.WorldAge + WildSpawner.RespawnSec;
            State.Kill(a.Id, until);
            _dirty = true;
            var loot = Animals.LootOf(a.Def, _rand.NextDouble());
            // Cae donde murió, no a la mochila ni a los pies del jugador.
            Camp.DropLoot(loot, a.Position, seed: a.Id);
            if (Coop.Session is { } t43_) t43_.SendGame(new DartMap<string, object> { { "k", "f8caza" }, { "i", a.Id }, { "h", until } });
        }
    }

    public static string _lootText(DartMap<string, long> loot)
    {
        return D.Build(new DartList<string>(), l44_ =>
        {
            foreach (var e in loot.Entries)
            {
                l44_.Add($"{Items.Of(((string)(object)e.Key)).Name} ×{D.L(e.Value)}");
            }
        }).Join(", ");
    }

    public bool _onSwing(Vector3 at)
    {
        return Hit(at, 0.5, 1L);
    }

    // ── Trampas (§3.5) ─────────────────────────────────────────────────
    public void _onTrap(PlacedRecord p)
    {
        if (p.Type != Items.Trampa)
        {
            return;
        }
        double age = Camp.WorldAge;
        double? since = State.TrapSince.Get(p.Id);
        if (since is null)
        {
            State.SetTrap(p.Id, age);
            return;
        }
        bool nearBase = _nearBase(p.Position);
        if (!TrapRule.Ready(since.Value, age, nearBase: nearBase))
        {
            Camp.Say("Todavía vacía");
            return;
        }
        var def = TrapRule.CatchOf(p.Id, since.Value, _habitatAt(p.Position));
        var loot = Animals.LootOf(def, _rand.NextDouble());
        Camp.Receive(loot);
        State.SetTrap(p.Id, age);
        _dirty = true;
        if (Coop.Session is { } t45_) t45_.SendGame(new DartMap<string, object> { { "k", "f8trampa" }, { "i", p.Id }, { "d", age } });
    }

    public AnimalHabitat _habitatAt(Vector3 at)
    {
        var w = Game.FlightWorld;
        var d = at.Normalized();
        var c = _grid.CellOf(d);
        return Animals.HabitatAt(w.FloorRadius(d) - w.SeaRadius, WildSpawner.CellRoll(_seed.Value, c));
    }

    public bool _rodInHand
    {
        get => (Camp.InHand is { } t46_ ? t46_.Id : default(string)) == Items.Cana;
    }

    /// <summary>A pie y tocando suelo; en el agua, solo si es bajita (§4.2.7).</summary>
    public bool _canFish
    {
        get
        {
            var ride = Game.LocalState;
            var rider = ride.Rider;
            // Montado en una de agua: quieta o lenta en la superficie (§4.2.11).
            if (Game.OnSwimMount)
            {
                return CastGuide.CanFishMounted(inWater: rider.InWater, diving: rider.IsDiving, speed: rider.Speed, lineOut: Fishing.Active);
            }
            double depth = 0.0;
            if (rider.InWater)
            {
                var d = rider.Position.Normalized();
                var w = Game.FlightWorld;
                depth = w.SurfaceRadius(d) - w.FloorRadius(d);
            }
            return CastGuide.CanFish(onFoot: (!ride.Mounted) && (!ride.Mounting), grounded: rider.IsGrounded, inWater: rider.InWater, depth: depth);
        }
    }

    /// <summary>
    /// La pelea toma A/D y el stick (§4.2.2): el viajero no camina. Lo
    /// llama la página con la entrada del cuadro.
    /// </summary>
    public FlightInput FilterInput(FlightInput i)
    {
        if (!Fishing.Fighting)
        {
            Fishing.SteerKeys(0.0);
            return i;
        }
        Fishing.SteerKeys(i.Turn);
        return new FlightInput();
    }

    /// <summary>
    /// El ratón jala mientras se pelea (y no gira la cámara): true si lo
    /// tomó.
    /// </summary>
    public bool Steer(double dx, double dy)
    {
        if (!Fishing.Fighting)
        {
            return false;
        }
        Fishing.SteerMouse(dx);
        return true;
    }

    public bool _onUse(ItemStack hand)
    {
        if (Cooking.Use(hand))
        {
            return true;
        }
        if (hand is null)
        {
            return false;
        }
        if (hand.Id == Items.Cana)
        {
            if (!_canFish)
            {
                Camp.Say(Game.OnSwimMount ? CastGuide.MountText : "Pesca con los pies en el suelo");
                return true;
            }
            // En la picada, clic clava; si no, carga, recoge o (antes de la
            // picada) se pierde.
            if (Fishing.Phase == FishPhase.Bite)
            {
                _hookFish();
            }
            else
            {
                Fishing.Press();
            }
            return true;
        }
        if (hand.Def.Kind == ItemKind.Food)
        {
            return _eat(hand);
        }
        return false;
    }

    public void _onUseUp()
    {
        if (Fishing.Phase == FishPhase.Charging)
        {
            Fishing.Release();
            _startCast();
        }
        else
        {
            Fishing.Release();
        }
    }

    public bool _onCancel()
    {
        if (!Fishing.Active)
        {
            return Cooking.Cancel();
        }
        // En la picada los dos clics clavan (§4.2.6).
        if (Fishing.Phase == FishPhase.Bite)
        {
            _hookFish();
            return true;
        }
        Fishing.ReelIn();
        return true;
    }

    /// <summary>
    /// Dónde caería el corcho con la carga [power] (en [out], sobre la
    /// superficie): hacia la mira de la cámara (§4.2.6). true si es agua.
    /// </summary>
    public bool _castTarget(double power, Vector3 @out)
    {
        var w = Game.FlightWorld;
        var cam = Game.CameraNode.GlobalTransform;
        _tmp.SetValues(cam[8L], cam[9L], cam[10L]);
        if (_tmp.Length2 > 1e-12)
        {
            _tmp.Normalize();
        }
        // Donde pega la mira, dentro del alcance de la carga (§4.2.7); y qué
        // mira aunque quede lejos, para el aviso (§4.2.9).
        double aimDist = CastGuide.Target(Game.CameraPosition, _tmp, _pos, _fwd, _up, power, w.SurfaceRadius, @out, aimHit: _aimHit);
        @out.Normalize();
        bool water = w.IsWater(@out);
        @out.Scale(w.SurfaceRadius(@out));
        _aimHint = CastGuide.AimHint(landingWater: water, aimWater: aimDist >= 0L && w.IsWater(_aimHit.Normalized()), aimDist: aimDist);
        return water;
    }

    public void _startCast()
    {
        _castFrom.SetFrom(_tip);
        _castInWater = _castTarget(Fishing.Power, _castTo);
        _castHint = _aimHint;
    }

    /// <summary>
    /// Cayó el corcho en el agua: los peces a la vista lo miran (§4.2.15).
    /// No se inventa ningún pez: pica uno de los que se ven, o nada.
    /// </summary>
    public void _rollFish()
    {
        Fishing.Fish = null;
        _hookedId = null;
        _quietShown = false;
        _bait.Start(_castTo);
        _fishShow = 0.0;
    }

    /// <summary>Solo para pruebas y fotos: el pez de la población que pica o pelea.</summary>
    public long? DebugHookedId
    {
        get => _hookedId;
    }

    /// <summary>Solo para pruebas y fotos: la picada.</summary>
    public BaitWatch DebugBait
    {
        get => _bait;
    }

    /// <summary>Los peces de la población cerca (por celda, se guarda la celda).</summary>
    public void _refreshStock()
    {
        var grid = _grid;
        long? seed = _seed;
        var g = _ground;
        if ((grid is null) || (seed is null) || (g is null))
        {
            return;
        }
        if ((_stockAt is null) || _stockAt.DistanceTo(_pos) > 4L)
        {
            _stockAt = _pos.Clone();
            var want = grid.CellsNear(_pos, 30.0).ToSet();
            _stock.RemoveWhere((SurfaceCell c, DartList<(StockFish, ShadowSpec)> l) =>
            {
                if (want.Contains(c))
                {
                    return false;
                }
                foreach (var it47_ in l)
                {
                    var s = it47_.Item1;
                    _stockById.Remove(s.Id);
                }
                return true;
            });
            var w = Game.FlightWorld;
            foreach (var c in want)
            {
                if (_stock.ContainsKey(c))
                {
                    continue;
                }
                var list = D.Build(new DartList<(StockFish, ShadowSpec)>(), l48_ =>
                {
                    foreach (var s in FishStock.CellFish(seed.Value, grid, c, g, w.SeaRadius))
                    {
                        l48_.Add((s, new ShadowSpec(s.Id, s.Home, D.Clamp((double)(FishSchool.LengthOf(s.Fish.SizeCm) * 2.5), 0.12, 0.5), FishShadows.Tint(s.Fish.Def.Color))));
                    }
                });
                _stock[c] = list;
                foreach (var it49_ in list)
                {
                    var s = it49_.Item1;
                    _stockById[s.Id] = s;
                }
            }
        }
        // Los que se ven: vivos, y los de noche solo de noche.
        double age = Camp.WorldAge;
        bool night = Camp.NightFactor > 0.5;
        _specs.Clear();
        foreach (var l in _stock.Values)
        {
            foreach (var it50_ in l)
            {
                var s = it50_.Item1;
                var spec = it50_.Item2;
                if (!State.Alive(s.Id, age))
                {
                    continue;
                }
                if (s.Fish.Def.NightOnly && (!night) && (s.Id != _hookedId))
                {
                    continue;
                }
                _specs.Add(spec);
            }
        }
    }

    /// <summary>
    /// Los peces a la vista y el corcho: se acercan, tocan y pican; los
    /// perdidos huyen (§4.2.15).
    /// </summary>
    public void _watchBait(double dt, FishPhase from, FishPhase to)
    {
        var amb = _ambient;
        if (amb is null)
        {
            return;
        }
        var sh = amb.Shadows;
        if (from != to)
        {
            long? id = _hookedId;
            if ((to == FishPhase.Won) && (id is not null))
            {
                // Sacado: sale de la población hasta que vuelva.
                double until = Camp.WorldAge + FishStockRule.RespawnFor(id.Value);
                State.Kill(id.Value, until);
                _dirty = true;
                if (Coop.Session is { } t51_) t51_.SendGame(new DartMap<string, object> { { "k", "f8caza" }, { "i", id.Value }, { "h", until } });
                _hookedId = null;
                _bait.Stop();
            }
            else if ((to == FishPhase.Lost) || (to == FishPhase.Idle))
            {
                // Se perdió o se soltó: el pez vuelve al agua y huye; el que iba
                // al corcho, también.
                ShadowFish f = (id is null) ? (ShadowFish)(null) : (ShadowFish)(sh.ById(id.Value));
                if (f is not null)
                {
                    f.Held = false;
                    f.Fade = 1.0;
                    if (_fishDrawn)
                    {
                        double surf = f.Position.Length + f.Depth;
                        var o52_ = f.Position;
                        o52_.SetFrom(_fishAt);
                        o52_.Normalize();
                        o52_.Scale(surf - f.Depth);
                    }
                    _bait.Spook(id.Value, f.Position);
                }
                else if (_bait.Biter is var s53_ && s53_ is { } t54_ && t54_ is var b)
                {
                    var g = sh.ById(b);
                    if (g is not null)
                    {
                        _bait.Spook(b, g.Position);
                    }
                }
                _hookedId = null;
                _bait.Stop();
            }
        }
        // Los candidatos: los que se ven bien, sin el del sedal.
        _baitFish.Clear();
        foreach (var f in sh.Fish)
        {
            if ((!f.Active) || f.Eaten || f.Held || f.Fade < 0.5)
            {
                continue;
            }
            _baitFish.Add((Id: f.Id, Position: f.Position));
        }
        bool waiting = Fishing.Phase == FishPhase.Waiting;
        if (_bait.Active && (!waiting) && (Fishing.Phase != FishPhase.Bite))
        {
            _bait.Stop();
        }
        var ev = _bait.Step(dt, _baitFish);
        foreach (var f in sh.Fish)
        {
            var g = _bait.GoalOf(f.Id);
            if (g is null)
            {
                f.Goal = null;
            }
            else
            {
                f.Goal = g.At;
                f.GoalSpeed = g.Speed;
                f.GoalRise = g.Rise;
            }
        }
        if (!waiting)
        {
            return;
        }
        switch (ev)
        {
            case var c55_ when c55_ == BaitEvent.Nibble:
                Fishing.NibbleNow();
                break;
            case var c56_ when c56_ == BaitEvent.Bite:
                long? id = _bait.Biter;
                StockFish s = (id is null) ? (StockFish)(null) : (StockFish)(_stockById[id.Value]);
                ShadowFish f = (id is null) ? (ShadowFish)(null) : (ShadowFish)(sh.ById(id.Value));
                if ((s is null) || (f is null) || DebugNoBite)
                {
                    // Se fue, o en las fotos no tiene que picar: se vuelve a mirar.
                    _bait.Stop();
                    _bait.Start(_castTo);
                    return;
                }
                _biteWith(s, f);
                break;
            case var c57_ when c57_ == BaitEvent.None:
                break;
            default: throw new DartStateError("switch");
        }
        if (_bait.Quiet && (!_quietShown))
        {
            _quietShown = true;
            _showNotice(NoFishNotice);
        }
    }

    /// <summary>Pica [s] (su sombra [f]): pasa a ser el pez de la vista.</summary>
    public void _biteWith(StockFish s, ShadowFish f)
    {
        Fishing.Fish = s.Fish;
        Fishing.BiteNow();
        _hookedId = s.Id;
        f.Held = true;
        // El pez de la vista sale de donde estaba la sombra.
        _upAt(_castTo, _u);
        _u.CrossInto(_xAxis, _r);
        if (_r.Length2 < 1e-6)
        {
            _u.CrossInto(_zAxis, _r);
        }
        _r.Normalize();
        _r.CrossInto(_u, _f);
        var o58_ = _tmp;
        o58_.SetFrom(f.Position);
        o58_.Sub(_castTo);
        _tmp.AddScaled(_u, -_tmp.Dot(_u));
        _fishRad = System.Math.Max(0.06, _tmp.Length);
        _fishAng = System.Math.Atan2(_tmp.Dot(_r), _tmp.Dot(_f));
        _fishShow = 1.0;
    }

    /// <summary>
    /// Para `--foto-tension`: la sombra más cerca del corcho (la acerca a
    /// [dist] u si está más lejos). Su id, o null si no hay ninguna.
    /// </summary>
    public long? DebugBringFish(double dist)
    {
        var sh = (_ambient is { } t59_ ? t59_.Shadows : default(FishShadows));
        if ((sh is null) || (!Fishing.Active))
        {
            return null;
        }
        ShadowFish best = default;
        double bd = DartDouble.Infinity;
        foreach (var f in sh.Fish)
        {
            if ((!f.Active) || f.Eaten || f.Held)
            {
                continue;
            }
            double d = f.Position.DistanceTo(_castTo);
            if (d < bd)
            {
                bd = d;
                best = f;
            }
        }
        if (best is null)
        {
            return null;
        }
        if (bd > dist)
        {
            _upAt(_castTo, _u);
            var o60_ = _tmp;
            o60_.SetFrom(best.Position);
            o60_.Sub(_castTo);
            _tmp.AddScaled(_u, -_tmp.Dot(_u));
            if (_tmp.Length2 < 1e-8)
            {
                _tmp.SetFrom(_fightRight);
            }
            _tmp.Normalize();
            double r = _castTo.Length - best.Depth;
            var o61_ = best.Position;
            o61_.SetFrom(_castTo);
            o61_.AddScaled(_tmp, dist);
            o61_.Normalize();
            o61_.Scale(r);
            best.Fade = 1.0;
            // Y su casa: si no, vuelve nadando y se aleja del corcho.
            var o62_ = best.Home;
            o62_.SetFrom(best.Position);
            o62_.Normalize();
            o62_.Scale(_castTo.Length);
        }
        return best.Id;
    }

    /// <summary>
    /// Para `--foto-tension`: pica ya el pez de la población más cerca del
    /// corcho (lo acerca si hace falta). true si picó.
    /// </summary>
    public bool DebugForceBite()
    {
        if (Fishing.Phase != FishPhase.Waiting)
        {
            return false;
        }
        long? id = DebugBringFish(0.3);
        StockFish s = (id is null) ? (StockFish)(null) : (StockFish)(_stockById[id.Value]);
        ShadowFish f = (id is null) ? (ShadowFish)(null) : (ShadowFish)((_ambient is { } t63_ ? t63_.Shadows.ById(id.Value) : default(ShadowFish)));
        if ((s is null) || (f is null))
        {
            return false;
        }
        _bait.Stop();
        _biteWith(s, f);
        return true;
    }

    /// <summary>Para `--foto-tension`: el pez que va al corcho y a cuántas u está.</summary>
    public (long, double)? DebugApproaching
    {
        get
        {
            var sh = (_ambient is { } t64_ ? t64_.Shadows : default(FishShadows));
            if (sh is null)
            {
                return null;
            }
            foreach (var f in sh.Fish)
            {
                var g = _bait.GoalOf(f.Id);
                if ((g is null) || (!g.Rise))
                {
                    continue;
                }
                return (f.Id, f.Position.DistanceTo(_castTo));
            }
            return null;
        }
    }

    /// <summary>
    /// Para `--foto-tension`: el medio del sedal menos el medio de la recta
    /// de la punta al corcho.
    /// </summary>
    public Vector3 DebugLineOffset
    {
        get
        {
            var p = _rope.Points;
            if (p.Length < 3)
            {
                return null;
            }
            return p[D.DivInt(p.Length, 2)] - ((((Vector3)(object)p.First) + ((Vector3)(object)p.Last)) * 0.5);
        }
    }

    /// <summary>
    /// Para `--foto-tension`: el medio del sedal de lado (u), lo que hay
    /// de la punta al corcho, el hilo que sobra y si el pez pisa tierra.
    /// </summary>
    public double? DebugLineSide
    {
        get
        {
            var m = DebugLineOffset;
            return (m is { } t65_ ? t65_.Dot(_side) : default(double?));
        }
    }

    public double DebugLineLength
    {
        get => (_rope.Points.Length < 2) ? 0.0 : ((Vector3)(object)_rope.Points.First).DistanceTo(((Vector3)(object)_rope.Points.Last));
    }

    public double DebugLineSlack
    {
        get => _rope.Slack;
    }

    public bool DebugFishOnLand
    {
        get => Fishing.Fighting && (!_fishCanSwim(Fishing.Distance, Fishing.Lateral));
    }

    /// <summary>Para `--foto-tension`: cómo va la picada (para el registro).</summary>
    public string DebugBaitState
    {
        get
        {
            var sh = (_ambient is { } t66_ ? t66_.Shadows : default(FishShadows));
            double near = DartDouble.Infinity;
            long seen = 0;
            foreach (var f in (sh is { } t67_ ? t67_.Fish : default(DartList<ShadowFish>)) ?? new DartList<ShadowFish>())
            {
                if ((!f.Active) || f.Held)
                {
                    continue;
                }
                seen++;
                near = System.Math.Min(near, f.Position.DistanceTo(_castTo));
            }
            (long, double)? ap = DebugApproaching;
            return ($"fase {Fishing.Phase.EnumName}, mirando {D.S(_bait.Active)}, peces a la " + $"vista {seen} (población cerca {_specs.Length}), el más cerca del " + $"corcho a {D.ToStringAsFixed(near, 1L)} u, interesados {_bait.Watching}, " + $"va uno: {((ap is null) ? "no" : $"{ap.Value.Item1} a {D.ToStringAsFixed(ap.Value.Item2, 2L)} u")}");
        }
    }

    /// <summary>Para `--foto-tension`: el punto del medio del sedal.</summary>
    public Vector3 DebugLineMid
    {
        get => _rope.Points.IsEmpty ? (Vector3)(null) : (Vector3)(_rope.Points[D.DivInt(_rope.Points.Length, 2)]);
    }

    /// <summary>Para `--foto-tension`: peces a la vista a ≤ [r] u del corcho.</summary>
    public long DebugFishNear(double r)
    {
        return (_ambient is { } t68_ ? ((long?)t68_.Shadows.Fish.Where((ShadowFish f) => f.Active && (!f.Held) && f.Position.DistanceTo(_castTo) <= r).Length) : default(long?)) ?? 0;
    }

    /// <summary>
    /// Para `--foto-tension`: lanza con [power] como si soltaras el clic.
    /// Pone un [def] quieto, de pie, en [at] mirando a [heading] (para las
    /// fotos de tamaño, `fauna_por_planeta.md` §8.2). Devuelve su id.
    /// </summary>
    public long DebugPlace(AnimalDef def, Vector3 at, Vector3 heading, long id = 990001, bool frozen = true)
    {
        DebugRemove(id);
        var grid = _grid;
        var w = Game.FlightWorld;
        var d = at.Normalized();
        var a = new AnimalAgent(id: id, def: def, home: d * w.FloorRadius(d), size: 1.0, seed: id);
        a.Position.SetFrom(d * w.FloorRadius(d));
        a.Heading.SetFrom(heading - (d * heading.Dot(d)));
        a.Heading.Normalize();
        a.Fade = 1.0;
        var l = new WildControllerLive(a, new AnimalSpawn(id: id, def: def, cell: grid.CellOf(d), fu: 0.5, fv: 0.5, size: 1.0, shade: 1.0, seed: id));
        l.Frozen = frozen;
        for (long i = 0; i < AnimalRig.Count(def.Kind); i++)
        {
            l.Poses.Add(new PartPose());
        }
        _live[id] = l;
        return id;
    }

    /// <summary>
    /// Solo fotos: el cerebro de uno puesto con [debugPlace] (para moverlo
    /// a mano).
    /// </summary>
    public AnimalAgent DebugAgent(long id)
    {
        return (_live[id] is { } t69_ ? t69_.Agent : default(AnimalAgent));
    }

    /// <summary>Solo fotos: el centro del cuerpo de [id], o su cerebro si no tiene.</summary>
    public Vector3 DebugBodyCenter(long id)
    {
        return (_bodies is { } t71_ ? t71_.CenterOf(id) : default(Vector3)) ?? (_live[id] is { } t70_ ? t70_.Agent.Position.Clone() : default(Vector3));
    }

    /// <summary>Quita uno puesto con [debugPlace].</summary>
    public void DebugRemove(long id)
    {
        _live.Remove(id);
    }

    public void DebugCast(double power)
    {
        Fishing.Press();
        Fishing.Power = power;
        Fishing.Release();
        _startCast();
    }

    /// <summary>Para `--foto-tension`: clava si está picando (true si clavó).</summary>
    public bool DebugHook()
    {
        if (Fishing.Phase != FishPhase.Bite)
        {
            return false;
        }
        _hookFish();
        return Fishing.Fighting;
    }

    /// <summary>Cuánto cuelga el sedal bajo la recta (u), para las fotos.</summary>
    public double DebugLineSag
    {
        get => _rope.SagBelow(_up);
    }

    /// <summary>Lo que se ve de la tensión ahora (para medir en las fotos).</summary>
    public RodAim DebugRodAim
    {
        get => _rodAim;
    }

    /// <summary>Para `--foto-tension`: la caña en la mano (no guardada).</summary>
    public bool DebugRodVisible
    {
        get => _holding;
    }

    /// <summary>
    /// Para `--foto-tension`: si la caña de 3.ª se dibuja, su punta respecto
    /// del jinete (u) y el ángulo del hombro derecho (rad).
    /// </summary>
    public string DebugRodPose
    {
        get
        {
            var v = _view;
            if (v is null)
            {
                return "sin vista";
            }
            var tip = v.RodTip.GlobalTransform.GetTranslation() - Game.LocalState.Rider.Position;
            var q = Game.Traveler.Shoulders[0].Rotation;
            return ($"caña 3.ª {D.S(v.RodInHand.Visible)}, cuerpo {D.S(Game.Traveler.Root.Visible)}, " + $"punta a {D.ToStringAsFixed(tip.Length, 2L)} u del jinete, hombro " + $"{D.ToStringAsFixed((2L * System.Math.Acos(D.Clamp((double)q.W, -1.0, 1.0))), 2L)} rad, " + $"peso {D.ToStringAsFixed(_rodAimWeight3, 2L)}");
        }
    }

    /// <summary>
    /// ¿Cabe el pez a [distance] u adelante y [lateral] de lado, en el
    /// marco de la pelea? Agua, y honda al menos su alto.
    /// </summary>
    public bool _fishCanSwim(double distance, double lateral)
    {
        var g = _ground;
        if (g is null)
        {
            return true;
        }
        var o73_ = _swimP;
        o73_.SetFrom(_fightFrom);
        o73_.AddScaled(_fightFwd, distance);
        o73_.AddScaled(_fightRight, lateral);
        o73_.Normalize();
        if (!g.IsWater(_swimP))
        {
            return false;
        }
        double body = System.Math.Max(0.12, 0.3 * _fishLen);
        return g.SurfaceRadius(_swimP) - g.FloorRadius(_swimP) >= body;
    }

    public void _hookFish()
    {
        // Marco de la pelea: del jugador hacia la boya, con su derecha.
        _fightFrom.SetFrom(_pos);
        _upAt(_pos, _u);
        var o74_ = _fightFwd;
        o74_.SetFrom(_castTo);
        o74_.Sub(_pos);
        o74_.AddScaled(_u, -(_castTo - _pos).Dot(_u));
        if (_fightFwd.Length2 < 1e-9)
        {
            _fightFwd.SetFrom(_fwd);
        }
        _fightFwd.Normalize();
        // Derecha = arriba × adelante (como el caminar de `world_game`).
        _u.CrossInto(_fightFwd, _fightRight);
        _fightRight.Normalize();
        var o75_ = _tmp;
        o75_.SetFrom(_castTo);
        o75_.Sub(_pos);
        double dist = (_tmp - (_u * _tmp.Dot(_u))).Length;
        // El pez solo va por agua de verdad, más honda que su cuerpo
        // (§4.2.15): si no, cerca de la orilla nadaba a través del suelo.
        Fishing.CanSwim = _fishCanSwim;
        Fishing.Hook(null, dist);
        _splash(_castTo, 1.0);
    }

    public void _updateFishing(double dt)
    {
        var view = _view;
        bool first = Game.FirstPersonAmount > 0.5;
        bool hold = _rodInHand && _canFish && (!Camp.Busy);
        _holding = hold;
        view.RodInHand.Visible = hold && (!first);
        double? dp = DebugPull;
        double? dtn = DebugTension;
        if (Fishing.Fighting && (dp is not null) && (dtn is not null))
        {
            var o76_ = Fishing;
            o76_.SteerKeys(dp.Value);
            o76_.Tension = dtn.Value;
            o76_.BreakHold = 0.0;
            o76_.Mood = DebugMood ?? FishMood.Run;
        }
        _rodAim.Step(Fishing, dt, _clock);
        // Con la línea afuera en 3.ª persona, sobre el hombro (§4.2.12):
        // detrás, el cartel y la barra de la pelea tapaban el cuerpo.
        Game.FishingShoulder = (hold && Fishing.Active && (!first)) ? (Game.OnSwimMount ? CastGuide.MountedShoulder : 0.6) : 0.0;
        // La cámara se va un poco hacia el lado al que jalas (§4.2.10).
        Game.CameraPull(hold ? _rodAim.CamYaw : 0.0, hold ? _rodAim.CamRoll : 0.0);
        var viewTip = _placeRodView(first && hold);
        if ((!first) && hold)
        {
            _poseArmForRod();
        }
        if (first)
        {
            _tip.SetFrom(viewTip);
        }
        else
        {
            _tip.SetFrom(view.RodTip.GlobalTransform.GetTranslation());
            // Del codo a la punta: la dirección del palo en el cuerpo.
            var o77_ = _rodDir;
            o77_.SetFrom(_tip);
            o77_.Sub(view.RodInHand.GlobalTransform.GetTranslation());
            if (_rodDir.Length2 > 1e-12)
            {
                _rodDir.Normalize();
            }
        }
        if ((!hold) && Fishing.Active)
        {
            Fishing.ReelIn();
        }
        Fishing.Tick(dt);
        var ph = Fishing.Phase;
        // Sonidos del lance y la picada (§4.2.5).
        if ((ph == FishPhase.Flying) && (_lastPhase != FishPhase.Flying))
        {
            GameSounds.Combat(SfxKind.Whoosh, gain: 0.5, pitch: 1.2);
        }
        if ((ph == FishPhase.Waiting) && (_lastPhase == FishPhase.Flying))
        {
            if (!_castInWater)
            {
                // Pasa a perdido en este mismo cuadro: el cartel va aquí, la
                // rama de abajo ya no lo vería cambiar.
                Fishing.Fail("Cayó en tierra");
                _showNotice(_castHint ?? CastGuide.LandText, red: true);
                GameSounds.Combat(SfxKind.HitWet, gain: 0.25, pitch: 0.7);
            }
            else
            {
                _ringT = 0.0;
                _splash(_castTo, 0.5);
                GameSounds.Combat(SfxKind.HitWet, gain: 0.35, pitch: 1.5);
                _rollFish();
            }
        }
        if (Fishing.Nibbling && (!_lastNibble))
        {
            GameSounds.Combat(SfxKind.HitWet, gain: 0.3, pitch: 1.7);
            _splash(_castTo, 0.3);
        }
        _lastNibble = Fishing.Nibbling;
        if ((ph == FishPhase.Bite) && (_lastPhase != FishPhase.Bite))
        {
            _splash(_castTo, 1.0);
            GameSounds.Combat(SfxKind.HitWet, gain: 0.9, pitch: 1.4);
        }
        if ((ph == FishPhase.Won) && (_lastPhase != FishPhase.Won))
        {
            var c = Fishing.Fish;
            Camp.Receive(new DartMap<string, long> { { c.Def.ItemId, 1L } });
            _caughtText = ($"¡{c.Def.Name}! · {c.SizeCm} cm" + $"{((c.Def.Rarity == FishRarity.Common) ? "" : $" · {c.Def.Rarity.Label}")}");
            _splash(_fishAt, 1.0);
            // Sale volando a la cámara (§4.2.5).
            _landed = c;
            _landT = 0.0;
            _landFrom.SetFrom(_fishAt);
            _landSoundDone = false;
        }
        if ((ph == FishPhase.Lost) && (_lastPhase != FishPhase.Lost))
        {
            var why = Fishing.LostReason;
            if (why is not null)
            {
                _showNotice(CastGuide.LostNotice(why));
            }
            if (_fishDrawn)
            {
                _splash(_fishAt, 0.7);
            }
        }
        _watchBait(dt, _lastPhase, Fishing.Phase);
        _lastPhase = Fishing.Phase;
        _updateLanding(dt);
        // Dónde caería mientras cargas; anillos de agua; el cartel se acaba.
        if (Fishing.Phase == FishPhase.Charging)
        {
            _aimInWater = _castTarget(Fishing.Power, _aimTo);
        }
        bool ringOn = (Fishing.Phase == FishPhase.Waiting) || (Fishing.Phase == FishPhase.Bite);
        _ringT = ringOn ? System.Math.Max(_ringT, (double)0L) + dt : -1.0;
        _noticeT = System.Math.Max(0.0, _noticeT - dt);
        // Lejos de la boya: se recoge sola.
        if (Fishing.Active && (ph != FishPhase.Charging) && _castTo.DistanceTo(_pos) > 16L)
        {
            Fishing.ReelIn();
        }
        _updateFish(dt);
        // La boya.
        switch (Fishing.Phase)
        {
            case var c78_ when c78_ == FishPhase.Flying:
                double t = D.Clamp((double)(Fishing.PhaseTime / FishingTuning.FlySec), 0.0, 1.0);
                var o79_ = _bobber;
                o79_.SetFrom(_castFrom);
                o79_.Scale(1L - t);
                o79_.AddScaled(_castTo, t);
                o79_.AddScaled(_up, System.Math.Sin(t * System.Math.PI) * (0.5 + 0.15 * _castFrom.DistanceTo(_castTo)));
                break;
            case var c80_ when (c80_ == FishPhase.Waiting || c80_ == FishPhase.Bite):
                var d = _castTo.Normalized();
                double y = System.Math.Sin(_clock * 2L * System.Math.PI * 1.3) * 0.02;
                if (Fishing.Nibbling)
                {
                    y -= 0.02;
                }
                if (Fishing.Phase == FishPhase.Bite)
                {
                    y -= 0.07 + 0.015 * System.Math.Sin(_clock * 40L);
                }
                var o81_ = _bobber;
                o81_.SetFrom(d);
                o81_.Scale(_castTo.Length + y);
                break;
            case var c82_ when c82_ == FishPhase.Fight:
                // Pegada a la boca del pez, medio hundida (más con la tensión).
                var o83_ = _tmp;
                o83_.SetFrom(_fishAt);
                o83_.Normalize();
                double r = _castTo.Length - 0.01 - 0.02 * Fishing.Tension + System.Math.Sin(_clock * 2L * System.Math.PI * 1.3) * 0.01;
                var o84_ = _bobber;
                o84_.SetFrom(_tmp);
                o84_.Scale((Fishing.JumpT >= 0L) ? System.Math.Max(r, _fishAt.Length) : r);
                break;
            default:
                break;
        }
    }

    /// <summary>
    /// Mueve el pez a la vista (§4.2.1 y §4.2.3), todo por fórmulas y
    /// suavizado.
    /// </summary>
    public void _updateFish(double dt)
    {
        var ph = Fishing.Phase;
        double surf = _castTo.Length;
        bool see = (ph == FishPhase.Waiting) || (ph == FishPhase.Bite) || (ph == FishPhase.Fight);
        _fishDrawn = see && (Fishing.Fish is not null);
        if (!_fishDrawn)
        {
            _fishShow = 0.0;
            return;
        }
        double ease = 1L - System.Math.Exp((-6L) * dt);
        if (ph == FishPhase.Fight)
        {
            _fishShow = 1.0;
            // En el marco de la pelea: adelante la distancia, de lado el
            // corrimiento.
            var o85_ = _tmp;
            o85_.SetFrom(_fightFrom);
            o85_.AddScaled(_fightFwd, Fishing.Distance);
            o85_.AddScaled(_fightRight, Fishing.Lateral);
            o85_.Normalize();
            double r = surf - 0.025;
            double j = Fishing.JumpT;
            if (j >= 0L)
            {
                r = surf + 4L * Fishing.JumpHeight * j * (1L - j) - 0.02;
            }
            var o86_ = _fishAt;
            o86_.SetFrom(_tmp);
            o86_.Scale(r);
            bool run = Fishing.Mood == FishMood.Run;
            if (run)
            {
                // Nada de lado y alejándose; sacude la cabeza en el aviso.
                var o87_ = _headWant;
                o87_.SetFrom(_fightRight);
                o87_.Scale(Fishing.FishSide * 0.8);
                o87_.AddScaled(_fightFwd, 0.6);
                if (Fishing.Warning)
                {
                    _headWant.AddScaled(_fightRight, System.Math.Sin(_clock * 30L) * 0.5);
                }
            }
            else
            {
                // Cansado: de lado, arrastrado por la boca hacia el jugador.
                var o88_ = _headWant;
                o88_.SetFrom(_fightFwd);
                o88_.Scale(-1.0);
            }
            _swim += ((run ? 1.0 : 0.1) - _swim) * ease;
            _fishRoll += ((run ? 0.0 : 1.2) - _fishRoll) * ease;
            _fishPitch = (j >= 0L) ? (j - 0.5) * 2.0 : 0.0;
            // Saltos y estela.
            if (j >= 0L && _lastJumpT < 0L)
            {
                _splash(_surfaceAt(_fishAt, surf), 0.9);
            }
            if (j < 0L && _lastJumpT >= 0L && run)
            {
                _splash(_surfaceAt(_fishAt, surf), 1.0);
            }
            _lastJumpT = j;
            if (Fishing.Warning && (!_lastWarn))
            {
                _splash(_surfaceAt(_fishAt, surf), 0.6);
            }
            _lastWarn = Fishing.Warning;
            _trailT -= dt;
            if (run && j < 0L && _trailT <= 0L)
            {
                _trailT = 0.2;
                _splash(_surfaceAt(_fishAt, surf), 0.35);
            }
        }
        else
        {
            // Espera: nada en círculos que se cierran hacia la boya; en un
            // señuelo o en la picada se lanza a ella.
            double t = (Fishing.PhaseTime - FishingTuning.FishShowSec) / FishingTuning.FishFadeSec;
            _fishShow = (ph == FishPhase.Bite) ? 1.0 : D.Clamp((double)t, 0.0, 1.0);
            double want = (Fishing.Nibbling || (ph == FishPhase.Bite)) ? 0.05 : 1.2 * (1L - Fishing.Approach) + 0.12;
            _fishRad += (want - _fishRad) * (1L - System.Math.Exp((-8L) * dt));
            _fishAng += dt * System.Math.Min(3.0, 0.25 / _fishRad);
            _upAt(_castTo, _u);
            // Un marco fijo en el plano de la boya (no gira con el jugador).
            _u.CrossInto(_xAxis, _r);
            if (_r.Length2 < 1e-6)
            {
                _u.CrossInto(_zAxis, _r);
            }
            _r.Normalize();
            _r.CrossInto(_u, _f);
            double c = System.Math.Cos(_fishAng);
            double s = System.Math.Sin(_fishAng);
            var o89_ = _fishAt;
            o89_.SetFrom(_castTo);
            o89_.AddScaled(_f, c * _fishRad);
            o89_.AddScaled(_r, s * _fishRad);
            o89_.Normalize();
            o89_.Scale(surf - 0.08);
            var o90_ = _headWant;
            o90_.SetFrom(_f);
            o90_.Scale(-s);
            o90_.AddScaled(_r, c);
            if (ph == FishPhase.Bite)
            {
                _headWant.AddScaled(_r, System.Math.Sin(_clock * 35L) * 0.6);
            }
            _swim += (((ph == FishPhase.Bite) ? 1.0 : 0.35) - _swim) * ease;
            _fishRoll += (0L - _fishRoll) * ease;
            _fishPitch = 0.0;
            _lastJumpT = -1.0;
            _lastWarn = false;
        }
        // La cabeza gira suave (no salta de un cuadro a otro).
        if (_headWant.Length2 > 1e-9)
        {
            _headWant.Normalize();
            var o91_ = _fishHead;
            o91_.Scale(1L - ease);
            o91_.AddScaled(_headWant, ease);
            if (_fishHead.Length2 < 1e-9)
            {
                _fishHead.SetFrom(_headWant);
            }
            _fishHead.Normalize();
        }
    }

    /// <summary>[at] llevado a la superficie (radio [surf]).</summary>
    public Vector3 _surfaceAt(Vector3 at, double surf)
    {
        var o92_ = _tmp2;
        o92_.SetFrom(at);
        o92_.Normalize();
        o92_.Scale(surf);
        return o92_;
    }

    /// <summary>Arriba en [at] (hacia afuera del planeta) en [out].</summary>
    public static void _upAt(Vector3 at, Vector3 @out)
    {
        var o93_ = @out;
        o93_.SetFrom(at);
        o93_.Normalize();
    }

    public void _splash(Vector3 at, double size)
    {
        var o94_ = _tmp;
        o94_.SetFrom(at);
        o94_.Normalize();
        if (_ambient is { } t95_) t95_.Splash(at, _tmp, size);
    }

    /// <summary>
    /// Un anillo plano de [rad] u en la superficie en [at] (24 tramos de
    /// grosor [width]).
    /// </summary>
    public void _ring(PartBatch b, Vector3 at, double rad, double width, long rgb)
    {
        _tangentAt(at);
        var o96_ = _ringC;
        o96_.SetFrom(_u);
        o96_.Scale(at.Length + 0.006);
        const long n = 24;
        for (long i = 0; i <= n; i++)
        {
            double t = ((double)i / n) * 2L * System.Math.PI;
            var o97_ = _ringP;
            o97_.SetFrom(_ringC);
            o97_.AddScaled(_ringA, System.Math.Cos(t) * rad);
            o97_.AddScaled(_ringB, System.Math.Sin(t) * rad);
            if (i > 0)
            {
                b.Stretch(_ringQ, _ringP, width, rgb);
            }
            _ringQ.SetFrom(_ringP);
        }
    }

    /// <summary>
    /// Dos ejes del plano tangente en [at] en [_ringA] y [_ringB] (y el
    /// arriba en [_u]).
    /// </summary>
    public void _tangentAt(Vector3 at)
    {
        _upAt(at, _u);
        _ringA.SetValues((System.Math.Abs(_u.X) < 0.9) ? 1.0 : 0.0, (System.Math.Abs(_u.X) < 0.9) ? 0.0 : 1.0, 0.0);
        _u.CrossInto(_ringA, _ringA);
        _ringA.Normalize();
        _u.CrossInto(_ringA, _ringB);
    }

    /// <summary>
    /// El anillo de dónde caerá, en ejes de la cámara (x derecha, y
    /// arriba, z adelante) para el HUD (§4.2.7): 25 puntos en [hud].
    /// </summary>
    public void _aimRingToHud()
    {
        bool on = (Fishing.Phase == FishPhase.Charging) && _rodInHand && _canFish;
        Hud.AimOn = on;
        if (!on)
        {
            return;
        }
        var cam = Game.CameraNode.GlobalTransform;
        var f = Vector3.Create(cam[8L], cam[9L], cam[10L]);
        f.Normalize();
        var u = Vector3.Create(cam[4L], cam[5L], cam[6L]);
        u.Normalize();
        var r = u.Cross(f);
        r.Normalize();
        var eye = Game.CameraPosition;
        _tangentAt(_aimTo);
        double rad = CastGuide.RingRadius(Fishing.Power);
        var pts = Hud.AimRing;
        for (long i = 0; i <= CastGuide.RingPoints; i++)
        {
            double t = ((double)i / CastGuide.RingPoints) * 2L * System.Math.PI;
            var o98_ = _ringP;
            o98_.SetFrom(_aimTo);
            o98_.AddScaled(_ringA, System.Math.Cos(t) * rad);
            o98_.AddScaled(_ringB, System.Math.Sin(t) * rad);
            o98_.Sub(eye);
            pts[3 * i] = _ringP.Dot(r);
            pts[3 * i + 1] = _ringP.Dot(u);
            pts[3 * i + 2] = _ringP.Dot(f);
        }
        var o99_ = _ringP;
        o99_.SetFrom(_aimTo);
        o99_.Sub(eye);
        var o100_ = Hud;
        o100_.AimCenter[0] = _ringP.Dot(r);
        o100_.AimCenter[1] = _ringP.Dot(u);
        o100_.AimCenter[2] = _ringP.Dot(f);
        o100_.AimWater = _aimInWater;
        o100_.AimHint = _aimHint;
        o100_.FovY = Game.FovY;
    }

    /// <summary>Muestra [text] en el cartel sobre la mira (§4.2.6).</summary>
    public void _showNotice(string text, bool red = false)
    {
        _notice = text;
        _noticeRed = red;
        _noticeT = CastGuide.NoticeSec;
    }

    /// <summary>
    /// La caña en 1.ª persona (§4.2.3). Si la vista de manos la lleva
    /// (`HandView`, la malla `held` de la caña), se apunta esa: la mano la
    /// sigue sosteniendo y solo se gira el palo en el puño. Si no (manos
    /// escondidas), la caña suelta de antes frente a la cámara. Devuelve la
    /// punta, de donde sale el sedal.
    /// </summary>
    public Vector3 _placeRodView(bool on)
    {
        var view = _view;
        var v = view.RodView;
        var cam = Game.CameraNode.GlobalTransform;
        var f = Vector3.Create(cam[8L], cam[9L], cam[10L]);
        f.Normalize();
        var u = Vector3.Create(cam[4L], cam[5L], cam[6L]);
        u.Normalize();
        // La derecha de la pantalla (arriba × adelante, como `HandView`).
        var r = u.Cross(f);
        r.Normalize();
        // Con la línea afuera la caña apunta al agua; si no, la guardia de la
        // mano (peso 0).
        _rodAimWeight += ((Fishing.Active ? 1.0 : 0.0) - _rodAimWeight) * (1L - System.Math.Exp((-8L) * _frameDt));
        double e = _rodAim.Elevation;
        double sd = _rodAim.Side;
        // Dirección de la punta: adelante y arriba, girada hacia el lado.
        var d = ((f * (System.Math.Cos(e) * System.Math.Cos(sd))) + (u * System.Math.Sin(e)) + (r * (System.Math.Cos(e) * System.Math.Sin(sd))));
        d.Normalize();
        _rodDir.SetFrom(d);
        Node hand = on ? (Node)(_handRod()) : (Node)(null);
        if (hand is not null)
        {
            v.Visible = false;
            _attachReel(hand);
            var parent = hand.Parent;
            // Giro buscado en el mundo: −Y de la malla hacia [d], X hacia la
            // derecha de la pantalla; pasado al espacio del puño.
            var y2 = -d;
            var x2 = (r - (y2 * r.Dot(y2)));
            x2.Normalize();
            var z2 = x2.Cross(y2);
            z2.Normalize();
            var want = Quaternion.FromRotation(Matrix3.Columns(x2, y2, z2));
            var pm = parent.GlobalTransform.GetRotation();
            for (long c = 0; c < 3; c++)
            {
                var col = Vector3.Create(pm.Entry(0L, c), pm.Entry(1L, c), pm.Entry(2L, c));
                col.Normalize();
                pm.SetColumn(c, col);
            }
            var local = Quaternion.FromRotation(pm).Conjugated() * want;
            hand.Rotation = _nlerp(Quaternion.Identity(), local, _rodAimWeight);
            // El carrete gira al recoger (2 vueltas por u recogida).
            if (Fishing.Reeling)
            {
                _reelSpin += _frameDt * 2L * System.Math.PI * 2L * ((Fishing.Fighting && (Fishing.Mood == FishMood.Tired)) ? FishingTuning.ReelSpeed : 0.5);
            }
            view.Reel.Rotation = Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), _reelSpin);
            return hand.GlobalTransform.Transformed3(Vector3.Create(0.0, -_handRodTip, 0.0));
        }
        _releaseHandRod();
        v.Visible = on;
        if (!on)
        {
            return v.GlobalTransform.Transformed3(Vector3.Create(0.0, -1.0, 0.0));
        }
        // La caña suelta: el mismo ángulo, frente a la cámara.
        var y = -d;
        var x = (r - (y * r.Dot(y)));
        x.Normalize();
        var z = x.Cross(y);
        z.Normalize();
        v.Position = Game.CameraPosition + (r * 0.05) - (u * 0.03) + (f * 0.12);
        v.Rotation = Quaternion.FromRotation(Matrix3.Columns(x, y, z));
        return v.GlobalTransform.Transformed3(Vector3.Create(0.0, -1.0, 0.0));
    }

    /// <summary>
    /// 3.ª persona (§4.2.5): con la línea afuera el brazo derecho levanta
    /// la caña adelante y la abre al lado con [RodAim]. Pisa la pose del
    /// campamento (los ganchos van después).
    /// </summary>
    public void _poseArmForRod()
    {
        double w = _rodAimWeight3;
        _rodAimWeight3 += ((Fishing.Active ? 1.0 : 0.0) - w) * (1L - System.Math.Exp((-8L) * _frameDt));
        if (_rodAimWeight3 < 0.01)
        {
            return;
        }
        var t = Game.Traveler;
        double k = _rodAimWeight3;
        double lift = _rodAim.Elevation - RodAim.RestElevation;
        // Montado (§4.2.13): la caña alta, sobre la cabeza; a la altura de
        // siempre quedaba detrás del jinete visto desde atrás.
        double mounted = Game.OnSwimMount ? CastGuide.MountedLift : 0.0;
        var shoulder = Quaternion.AxisAngle(Vector3.Create(0.0, 1.0, 0.0), (_rodAim.Side - RodAim.CenterBias) * k) * Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), ((-1.0) - 0.4 * lift - mounted) * k);
        t.Shoulders[0].Rotation = shoulder;
        t.Elbows[0].Rotation = Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), (-0.9) * k);
        // El tronco gira e inclina hacia el lado al que jalas, sin moverse
        // del sitio (§4.2.10).
        t.Torso.Rotation = Quaternion.AxisAngle(Vector3.Create(0.0, 1.0, 0.0), _rodAim.TorsoYaw * k) * Quaternion.AxisAngle(Vector3.Create(0.0, 0.0, 1.0), _rodAim.TorsoRoll * k) * t.Torso.Rotation;
    }

    public void _updateLanding(double dt)
    {
        if (_landed is null)
        {
            return;
        }
        _landT += dt;
        if (FishLanding.Done(_landT))
        {
            _landed = null;
            _landT = -1.0;
            _caughtText = null;
            return;
        }
        var cam = Game.CameraNode.GlobalTransform;
        var f = Vector3.Create(cam[8L], cam[9L], cam[10L]);
        f.Normalize();
        var u = Vector3.Create(cam[4L], cam[5L], cam[6L]);
        u.Normalize();
        var to = Game.CameraPosition + (f * FishLanding.Ahead) - (u * FishLanding.Below);
        double x = FishLanding.Travel(_landT);
        var o101_ = _landAt;
        o101_.SetFrom(_landFrom);
        o101_.Scale(1L - x);
        o101_.AddScaled(to, x);
        o101_.AddScaled(_up, FishLanding.Lift(_landT));
        if ((!_landSoundDone) && _landT >= FishLanding.FlySec)
        {
            _landSoundDone = true;
            GameSounds.Pickup();
        }
    }

    /// <summary>
    /// Dibuja el pez que vuela a la cámara: de perfil, girando en el aire
    /// y coleteando quieto.
    /// </summary>
    public void _drawLanding(PartBatch water)
    {
        var c = _landed;
        if ((c is null) || _landT < 0L)
        {
            return;
        }
        double len = FishSchool.LengthOf(c.SizeCm) * _fightScale;
        AnimalRig.TrophyFishPose(len, _clock, _trophyPose);
        var cam = Game.CameraNode.GlobalTransform;
        var camF = Vector3.Create(cam[8L], cam[9L], cam[10L]);
        camF.Normalize();
        _u.SetValues(cam[4L], cam[5L], cam[6L]);
        _u.Normalize();
        // De perfil: la cabeza a la derecha de la pantalla.
        _u.CrossInto(camF, _f);
        _f.Normalize();
        _f.CrossInto(_u, _r);
        _r.Negate();
        _tilt(FishLanding.Spin(_landT) + System.Math.Sin(_clock * 9L) * 0.15, 0.0);
        double a = FishLanding.Alpha(_landT);
        // Colores (§4.2.8): el de la especie más claro, panza crema, aletas
        // más oscuras, ojo blanco con pupila.
        long body = c.Def.Color;
        var rgbs = DartList<long>.Of(new long[]
        {
            body,
            _mix(body, 0xf4eedcL, 0.6),
            _mix(body, 0x1a1c20L, 0.3),
            0xf8f8f4L,
            0x15171aL,
        });
        var shades = DartList<double>.Unmodifiable(new double[] { FishLanding.Shade, FishLanding.Shade, 1.1, 1.2, 1.0 });
        foreach (var p in _trophyPose)
        {
            water.Part(p, _landAt, _r, _u, _f, a, rgbs[p.Slot], shades[p.Slot]);
        }
    }

    /// <summary>Mezcla dos colores hex: [t] = 0 da [a], 1 da [b].</summary>
    public static long _mix(long a, long b, double t)
    {
        long ch(long s)
        {
            long x = (D.Shr(a, s)) & 0xff;
            long y = (D.Shr(b, s)) & 0xff;
            return D.Shl(D.Clamp(D.Round((x + (y - x) * t)), 0L, 255L), s);
        }
        return (ch(16L) | ch(8L)) | ch(0L);
    }

    /// <summary>La caña en la mano de la vista, si está a la vista.</summary>
    public Node _handRod()
    {
        var n = (Camp.CampView is { } t102_ ? t102_.HeldView(Items.Cana) : default(Node));
        if (n is null)
        {
            return null;
        }
        var slot = n.Parent;
        var arm = (slot is { } t103_ ? t103_.Parent : default(Node));
        if ((slot is null) || (arm is null) || (!arm.Visible))
        {
            return null;
        }
        _handRodSeen = n;
        return n;
    }

    /// <summary>Sin pescar en 1.ª persona: la caña de la mano vuelve a su guardia.</summary>
    public void _releaseHandRod()
    {
        var n = _handRodSeen;
        if (n is null)
        {
            return;
        }
        n.Rotation = Quaternion.Identity();
        _rodAimWeight = 0.0;
        _handRodSeen = null;
    }

    public void _attachReel(Node rod)
    {
        var reel = _view.Reel;
        if (D.Identical(reel.Parent, rod))
        {
            return;
        }
        if (reel.Parent is { } t104_) t104_.Remove(reel);
        rod.Add(reel);
    }

    public static Quaternion _nlerp(Quaternion a, Quaternion b, double t)
    {
        double sgn = (a.X * b.X + a.Y * b.Y + a.Z * b.Z + a.W * b.W < 0L) ? -1.0 : 1.0;
        var o105_ = Quaternion.Create(a.X + (b.X * sgn - a.X) * t, a.Y + (b.Y * sgn - a.Y) * t, a.Z + (b.Z * sgn - a.Z) * t, a.W + (b.W * sgn - a.W) * t);
        o105_.Normalize();
        return o105_;
    }

    public void _attachRod()
    {
        var v = _view;
        if (v is null)
        {
            return;
        }
        Game.Traveler.Elbows[0].Add(v.RodInHand);
    }

    public void _detachRod()
    {
        var v = _view;
        if (v is null)
        {
            return;
        }
        Game.Traveler.Elbows[0].Remove(v.RodInHand);
    }

    public void _updateSchools(double dt)
    {
        bool diving = Game.LocalState.Rider.IsDiving;
        _schoolsFade = D.Clamp((double)(_schoolsFade + ((diving ? dt : -dt) / 0.8)), 0.0, 1.0);
        if (_schoolsFade <= 0L)
        {
            if (_schools.IsNotEmpty)
            {
                _schools.Clear();
            }
            _schoolsAt = null;
            return;
        }
        if (diving && ((_schoolsAt is null) || _schoolsAt.DistanceTo(_pos) > 4L))
        {
            _schoolsAt = _pos.Clone();
            _refreshSchools();
        }
        double age = Camp.WorldAge;
        foreach (var list in _schools.Values)
        {
            foreach (var s in list)
            {
                s.Fish.RemoveWhere((SchoolFish f) => (!State.Alive(f.Id, age)) && f.Fade >= 1L);
                s.Step(dt, _pos, _speed);
            }
        }
    }

    public void _refreshSchools()
    {
        var grid = _grid;
        var w = Game.FlightWorld;
        long seed = _seed.Value;
        var want = grid.CellsNear(_pos, 30.0).ToSet();
        _schools.RemoveWhere((SurfaceCell c, DartList<FishSchool> _1) => !want.Contains(c));
        double age = Camp.WorldAge;
        long total = 0;
        foreach (var l in _schools.Values)
        {
            foreach (var s in l)
            {
                total += s.Fish.Length;
            }
        }
        foreach (var c in want)
        {
            if (_schools.ContainsKey(c))
            {
                continue;
            }
            DartList<FishSchool> list = new DartList<FishSchool>();
            _schools[c] = list;
            var d = grid.Direction(c, 0.5, 0.5);
            if (!w.IsWater(d))
            {
                continue;
            }
            double surf = w.SurfaceRadius(d);
            double floor = w.FloorRadius(d);
            if (surf - floor < 2L)
            {
                continue;
            }
            var water = FishCatalog.WaterOf(surfaceAboveSea: surf - w.SeaRadius, depth: surf - floor);
            var kinds = D.Build(new DartList<FishDef>(), l106_ =>
            {
                foreach (var f in FishCatalog.All)
                {
                    if ((f.Water == water) && ((f.Rarity == FishRarity.Common) || (f.Rarity == FishRarity.Rare)))
                    {
                        l106_.Add(f);
                    }
                }
            });
            if (kinds.IsEmpty)
            {
                continue;
            }
            var r = new DartRandom(CreatureGenomeLib.MixSeed(seed, c.Face * 1000003 + c.I, c.J, 0xf15L));
            long n = r.NextInt(3L);
            long @base = (CreatureGenomeLib.MixSeed(seed, c.Face, c.I, c.J ^ 0x5c400) & 0x1ffffff) * 32;
            for (long k = 0; k < n && total < 40; k++)
            {
                FishDef def = (r.NextDouble() < 0.8) ? kinds.FirstWhere((FishDef f) => f.Rarity == FishRarity.Common, orElse: () => ((FishDef)(object)kinds.First)) : kinds[r.NextInt(kinds.Length)];
                var hd = grid.Direction(c, 0.2 + 0.6 * r.NextDouble(), 0.2 + 0.6 * r.NextDouble());
                double hs = w.SurfaceRadius(hd);
                double hf = w.FloorRadius(hd);
                if (hs - hf < 1.5)
                {
                    continue;
                }
                var home = hd * (hf + (hs - hf) * 0.5);
                long count = 6 + r.NextInt(5L);
                double len = FishSchool.LengthOf(D.DivInt((def.MinCm + def.MaxCm), 2));
                DartList<SchoolFish> fish = new DartList<SchoolFish>();
                for (long i = 0; i < count; i++)
                {
                    long id = @base + k * 12 + i;
                    if (!State.Alive(id, age))
                    {
                        continue;
                    }
                    var off = Vector3.Create(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5) * 1.5;
                    var vel = Vector3.Create(r.NextDouble() - 0.5, 0.0, r.NextDouble() - 0.5);
                    vel.Scale(0.8);
                    fish.Add(D.Also(new SchoolFish(id, home + off, vel), o107_ => { o107_.Phase = r.NextDouble() * 6L; }));
                }
                total += fish.Length;
                list.Add(D.Also(new FishSchool(def: def, home: home, fish: fish, length: len), o108_ =>
                {
                    o108_.Floor = hf;
                    o108_.Surface = hs;
                }));
            }
        }
    }

    /// <summary>Solo `--foto-nado`: las burbujas vivas.</summary>
    public long DebugBubbles
    {
        get => (_underFx is { } t109_ ? ((long?)t109_.BubblesAlive) : default(long?)) ?? 0;
    }

    public void _updateUnderwater(double dt)
    {
        var fx = (_underFx ??= new UnderwaterFx(Game.Scene));
        var ride = Game.LocalState;
        var r = ride.Rider;
        // Burbujas del viajero solo buceando a pie (montado, la burbuja de
        // aire de la criatura, `criaturas.md` §18.6).
        bool diving = r.IsDiving && (!ride.Mounted) && (!Game.OnCreature);
        fx.Update(dt, camera: Game.CameraPosition, under: Game.UnderwaterAmount, surface: Game.UnderwaterSurface, sun: Game.SunDirection, daylight: Game.Daylight, diver: diving ? (Vector3)(r.Position + (r.Forward * 0.18) + (r.Up * 0.12)) : (Vector3)(null), diverSpeed: _speed, surfaceAt: Game.FlightWorld.SurfaceRadius);
    }

    /// <summary>Busca el pez a mano: delante de los ojos y dentro de la mirada.</summary>
    public void _findHandFish()
    {
        _handFish = null;
        _handSchool = null;
        var ride = Game.LocalState;
        if ((!ride.Rider.IsDiving) || ride.Mounted || _schoolsFade < 0.5)
        {
            return;
        }
        var cam = Game.CameraNode.GlobalTransform;
        _look.SetValues((double)cam.Storage[8], (double)cam.Storage[9], (double)cam.Storage[10]);
        if (_look.Length2 < 1e-8)
        {
            return;
        }
        _look.Normalize();
        var eye = Game.CameraPosition;
        double best = DartDouble.Infinity;
        foreach (var list in _schools.Values)
        {
            foreach (var s in list)
            {
                var f = s.InReach(eye, _look);
                if (f is null)
                {
                    continue;
                }
                double d = f.Position.DistanceToSquared(eye);
                if (d < best)
                {
                    best = d;
                    _handFish = f;
                    _handSchool = s;
                }
            }
        }
    }

    public bool _onInteractFirst()
    {
        if (Cooking.Interact())
        {
            return true;
        }
        var rider = Game.LocalState.Rider;
        if ((!rider.IsDiving) || Game.LocalState.Mounted)
        {
            return false;
        }
        _findHandFish();
        var f = _handFish;
        var s = _handSchool;
        // Sin pez a mano, la E no es de la pesca (§5.2).
        if ((f is null) || (s is null))
        {
            return false;
        }
        if (_speed > FishSchool.ScareSpeed)
        {
            Camp.Say("Nada despacio para agarrarlo");
            return true;
        }
        s.Fish.Remove(f);
        double until = Camp.WorldAge + 300L;
        State.Kill(f.Id, until);
        _dirty = true;
        Camp.Receive(new DartMap<string, long> { { s.Def.ItemId, 1L } });
        if (Coop.Session is { } t110_) t110_.SendGame(new DartMap<string, object> { { "k", "f8caza" }, { "i", f.Id }, { "h", until } });
        _handFish = null;
        return true;
    }

    public void _draw()
    {
        var view = _view;
        var land = view.Land;
        land.Begin();
        // Los lejanos y del todo visibles van a su tanda, que se rehace solo
        // en el cuadro en que dan su paso; los demás, a la de cada cuadro.
        bool farFrame = (D.Mod(_frameNo, _farEvery)) == 0;
        var farBatch = view.LandFar;
        if (farFrame)
        {
            farBatch.Begin();
        }
        foreach (var l in _live.Values)
        {
            var a = l.Agent;
            // Con cuerpo de esqueleto, el dibujo simple se funde hacia afuera.
            double k = _fadeK(a) * (1L - ((_bodies is { } t111_ ? t111_.ShownOf(a.Id) : default(double?)) ?? 0L));
            if (k <= 0.001)
            {
                if (farFrame)
                {
                    l.InFar = false;
                }
                continue;
            }
            bool far = k >= 0.999 && _far(l);
            if (far && (!farFrame) && l.InFar)
            {
                continue;
            }
            PartBatch into = (far && farFrame) ? farBatch : land;
            if (farFrame)
            {
                l.InFar = far;
            }
            double len = a.Def.Length * a.Size;
            if (l.Stepped)
            {
                AnimalRig.Pose(a.Def, len: len, speed: a.Speed, gait: a.Gait, headDown: a.HeadDown, alertness: a.Alertness, t: _clock + (D.Mod(a.Id, 97)), @out: l.Poses, lookYaw: a.LookYaw, sleep: a.SleepK, crouch: a.Crouch);
            }
            var o112_ = _u;
            o112_.SetFrom(a.Position);
            o112_.Normalize();
            _f.SetFrom(a.Heading);
            if (a.Def.Kind == AnimalKind.Crab)
            {
                // El cangrejo camina de lado.
                _u.CrossInto(_f, _r);
                _f.SetFrom(_r);
            }
            _f.CrossInto(_u, _r);
            // derecha = adelante × arriba (mano derecha)
            _r.Negate();
            (double Pitch, double Roll) tilt = AnimalRig.BodyTilt(a.Def, speed: a.Speed, gait: a.Gait, turnRate: a.TurnRate);
            _tilt(tilt.Roll, tilt.Pitch);
            _lieDown(a.DyingT);
            _drawBody(into, l.Poses, a.Position, a.Def, k, l.Spawn.Shade);
        }
        if (farFrame)
        {
            farBatch.End();
        }
        _drawTraps(land);
        var water = view.Water;
        water.Begin();
        var glow = view.Glow;
        glow.Begin();
        if (_ambient is { } t113_) t113_.Draw(land, water, glow, _pos);
        glow.End();
        land.End();
        if (_schoolsFade > 0L)
        {
            foreach (var list in _schools.Values)
            {
                foreach (var s in list)
                {
                    foreach (var f in s.Fish)
                    {
                        double k = System.Math.Min(f.Fade, _schoolsFade);
                        AnimalRig.FishPose(s.Length, f.Phase, D.Clamp((double)(f.Velocity.Length / 2L), 0.0, 1.0), _fishPose);
                        var o114_ = _u;
                        o114_.SetFrom(f.Position);
                        o114_.Normalize();
                        _f.SetFrom(f.Velocity);
                        _f.AddScaled(_u, -_f.Dot(_u));
                        if (_f.Length2 < 1e-12)
                        {
                            _f.SetValues(1.0, 0.0, 0.0);
                        }
                        _f.Normalize();
                        _f.CrossInto(_u, _r);
                        _r.Negate();
                        foreach (var p in _fishPose)
                        {
                            water.Part(p, f.Position, _r, _u, _f, k, (p.Slot == 0) ? s.Def.Color : 0xd8dde0L, 1.0);
                        }
                    }
                }
            }
        }
        if (_fishDrawn && _fishShow > 0.001)
        {
            _drawFish(water);
        }
        _drawLanding(water);
        var eye = Game.CameraPosition;
        // Anillos de agua del corcho: al caer y, esperando, uno chico.
        if (_ringT >= 0L)
        {
            double w = System.Math.Max(0.003, 0.001 * _castTo.DistanceTo(eye));
            foreach (var it115_ in DartList<(double, double)>.Of(new (double, double)[]
            {
                CastGuide.SplashRing(_ringT),
                CastGuide.IdleRing(_ringT),
            }))
            {
                double r = it115_.Item1;
                double a = it115_.Item2;
                if (a > 0.02)
                {
                    _ring(water, _castTo, r, w * a, 0xf4f8faL);
                }
            }
        }
        if (Fishing.Active && (Fishing.Phase != FishPhase.Charging))
        {
            // El corcho (§4.2.5): abajo rojo, arriba blanco y un palito; más
            // grande de lejos para verlo desde la orilla (§4.2.6).
            double k = CastGuide.BobberScale(_bobber.DistanceTo(eye));
            water.Ball(_bobber, 0.022 * k, 0xd8403aL);
            var o116_ = _tmp;
            o116_.SetFrom(_bobber);
            o116_.AddScaled(_bobber.Normalized(), 0.02 * k);
            water.Ball(_tmp, 0.013 * k, 0xf4f0e6L);
            var o117_ = _tmp2;
            o117_.SetFrom(_tmp);
            o117_.AddScaled(_bobber.Normalized(), 0.03 * k);
            water.Stretch(_tmp, _tmp2, 0.003 * k, 0xf4f0e6L);
            // Montado, la cámara va más lejos: sedal y punta más gruesos.
            double thick = Game.OnSwimMount ? CastGuide.MountedLine : 1.0;
            double width(Vector3 at)
            {
                return System.Math.Max(0.0012, 0.0009 * at.DistanceTo(eye)) * thick;
            }
            // Punta doblada: 3 tramos que se curvan del palo hacia el sedal,
            // 0,9·tensión rad en total.
            var o118_ = _lineDir;
            o118_.SetFrom(_bobber);
            o118_.Sub(_tip);
            if (_lineDir.Length2 > 1e-12)
            {
                _lineDir.Normalize();
            }
            _tmp2.SetFrom(_tip);
            _seg.SetFrom(_rodDir);
            // En arco con la tensión, temblando cerca del tope (§4.2.10).
            double bend = (Fishing.Phase == FishPhase.Flying) ? 0.0 : _rodAim.Bend(_clock);
            for (long i = 0; i < 3; i++)
            {
                // Gira el tramo hacia el sedal (mezcla, no pasa de largo).
                var o119_ = _seg;
                o119_.Scale(1L - (bend / 3L));
                o119_.AddScaled(_lineDir, bend / 3L);
                o119_.Normalize();
                var o120_ = _tmp;
                o120_.SetFrom(_tmp2);
                o120_.AddScaled(_seg, 0.03);
                water.Stretch(_tmp2, _tmp, (0.0025 - 0.0005 * i) * thick, 0x6b4a2aL);
                _tmp2.SetFrom(_tmp);
            }
            _lineFrom.SetFrom(_tmp2);
            // Sedal: una cuerda (§4.2.14): cuelga floja y flota donde toca el
            // agua, se pone recta cuando el pez tira o recoges, y vibra cerca
            // del tope. Recta mientras vuela el corcho.
            long rgb = (Fishing.Fighting && Fishing.Tension > 0.85) ? 0xf0b0a0L : 0xe8e4daL;
            double dt = D.Clamp((double)(_clock - _lineClock), 0.0, 0.1);
            _lineClock = _clock;
            if (Fishing.Phase == FishPhase.Flying)
            {
                _rope.Reset(_lineFrom, _bobber);
            }
            else
            {
                // El viento mece lo que sobra; la vibración sigue a la tensión
                // (§4.2.15).
                var wind = (Game.Weather is { } t121_ ? t121_.Wind : default(WindSample));
                _rope.Update(dt, _lineFrom, _bobber, _up, Game.FlightWorld.SurfaceRadius, _rodAim.Taut, _clock, wind: ((wind is null) || wind.Strength <= 0L) ? (Vector3)(null) : (Vector3)((D.Also(_windVec, o122_ =>
                {
                    o122_.SetFrom(wind.Direction);
                    o122_.Scale(wind.Strength);
                }))), strain: _rodAim.Strain);
            }
            var o123_ = _side;
            o123_.SetFrom(_lineDir);
            o123_.CrossInto(_up, _side);
            if (_side.Length2 > 1e-12)
            {
                _side.Normalize();
            }
            var pts = _rope.Points;
            _tmp2.SetFrom(((Vector3)(object)pts.First));
            for (long i = 1; i < pts.Length; i++)
            {
                var o124_ = _tmp;
                o124_.SetFrom(pts[i]);
                o124_.AddScaled(_side, _rope.HumAt(i));
                water.Stretch(_tmp2, _tmp, width(_tmp), rgb);
                _tmp2.SetFrom(_tmp);
            }
            // Bajo el agua, de la boya a la boca del pez.
            if (Fishing.Fighting)
            {
                var o125_ = _tmp;
                o125_.SetFrom(_fishAt);
                o125_.AddScaled(_fishHead, _fishLen * 0.4);
                water.Stretch(_bobber, _tmp, width(_bobber), rgb);
            }
        }
        water.End();
    }

    /// <summary>
    /// Largo del pez a la vista (§4.2.5): el del cardumen × 2 esperando y
    /// × 2,75 peleando (se lee desde la orilla).
    /// </summary>
    public double _fishLen
    {
        get
        {
            var c = Fishing.Fish;
            if (c is null)
            {
                return 0.08;
            }
            return FishSchool.LengthOf(c.SizeCm) * (Fishing.Fighting ? _fightScale : 2.0);
        }
    }

    /// <summary>El «plop» de un pez (`audio.md` §10.9.5), con su lado y distancia.</summary>
    public void _plop(Vector3 at, double size)
    {
        var cam = Game.CameraPosition;
        var to = at - cam;
        var look = Game.CameraLook;
        var up = cam.Normalized();
        var ev = WorldSoundsLib.FishPlop(size: size, distance: to.Length, pan: WorldSoundsLib.PanFor((X: to.X, Y: to.Y, Z: to.Z), (X: look.X, Y: look.Y, Z: look.Z), (X: up.X, Y: up.Y, Z: up.Z)), pitch: 0.85 + 0.35 * _plopPitch.NextDouble());
        if (ev is null)
        {
            return;
        }
        GameSounds.Play(ev);
        var log = (_ambient is { } t126_ ? t126_.Plops : default(DartList<(DartDateTime, double, double)>));
        if (log is not null)
        {
            if (log.Length >= 64)
            {
                log.RemoveAt(0L);
            }
            log.Add((DartDateTime.Now(), size, ev.Gain));
        }
    }

    /// <summary>El pez del anzuelo: tres piezas como las del cardumen.</summary>
    public void _drawFish(PartBatch water)
    {
        var c = Fishing.Fish;
        double len = _fishLen;
        AnimalRig.FishPose(len, _clock, _swim, _fishPose);
        var o127_ = _u;
        o127_.SetFrom(_fishAt);
        o127_.Normalize();
        var o128_ = _f;
        o128_.SetFrom(_fishHead);
        o128_.AddScaled(_u, -_fishHead.Dot(_u));
        if (_f.Length2 < 1e-12)
        {
            _u.CrossInto(_xAxis, _f);
        }
        _f.Normalize();
        _f.CrossInto(_u, _r);
        _r.Negate();
        _tilt(_fishRoll, _fishPitch);
        double k = _fishShow * _fishShow * (3L - 2L * _fishShow);
        foreach (var p in _fishPose)
        {
            water.Part(p, _fishAt, _r, _u, _f, k, (p.Slot == 0) ? c.Def.Color : 0xd8dde0L, 1.0);
        }
        if ((!Fishing.Fighting) || Fishing.JumpT >= 0L)
        {
            return;
        }
        // Sombra oscura en el agua sobre el pez (§4.2.5): se lee aunque el
        // agua refleje.
        double surf = _castTo.Length;
        // Casi toda bajo la superficie: asoma una tapa oscura y plana.
        double shade = len * 0.3;
        _surfaceAt(_fishAt, surf - shade * 0.8);
        var o129_ = _tmp;
        o129_.SetFrom(_tmp2);
        o129_.AddScaled(_f, len * 0.55);
        var o130_ = _tmp3;
        o130_.SetFrom(_tmp2);
        o130_.AddScaled(_f, (-len) * 0.55);
        water.Stretch(_tmp3, _tmp, shade, 0x1d3440L);
        // Estela en V mientras tira: dos líneas de espuma desde la cabeza
        // hacia atrás, abiertas ±25°.
        if (Fishing.Mood != FishMood.Run)
        {
            return;
        }
        _surfaceAt(_fishAt, surf);
        double d = FishingTuning.Difficulty(Fishing.Fish.Def.Rarity);
        double wake = 0.35 + 0.1 * d;
        const double open = 0.4363;
        // 25°
        foreach (double side in DartList<double>.Unmodifiable(new double[] { -1.0, 1.0 }))
        {
            var o131_ = _tmp;
            o131_.SetFrom(_tmp2);
            o131_.AddScaled(_f, len * 0.5);
            var o132_ = _tmp3;
            o132_.SetFrom(_tmp);
            o132_.AddScaled(_f, (-System.Math.Cos(open)) * wake);
            o132_.AddScaled(_r, side * System.Math.Sin(open) * wake);
            o132_.AddScaled(_u, 0.004);
            water.Stretch(_tmp, _tmp3, 0.006, 0xf4f8faL);
        }
    }

    /// <summary>
    /// Inclina la base: [roll] gira alrededor de adelante (+ baja el lado
    /// derecho, hacia adentro de una curva a la derecha) y [pitch]
    /// alrededor de la derecha (+ baja la nariz) (§13.5).
    /// </summary>
    public void _tilt(double roll, double pitch)
    {
        if (roll != 0)
        {
            double c = System.Math.Cos(roll);
            double s = System.Math.Sin(roll);
            var o133_ = _tmp;
            o133_.SetFrom(_u);
            o133_.Scale(c);
            o133_.AddScaled(_r, s);
            var o134_ = _r;
            o134_.Scale(c);
            o134_.AddScaled(_u, -s);
            _u.SetFrom(_tmp);
        }
        if (pitch != 0)
        {
            double c = System.Math.Cos(pitch);
            double s = System.Math.Sin(pitch);
            var o135_ = _tmp;
            o135_.SetFrom(_u);
            o135_.Scale(c);
            o135_.AddScaled(_f, s);
            var o136_ = _f;
            o136_.Scale(c);
            o136_.AddScaled(_u, -s);
            _u.SetFrom(_tmp);
        }
    }

    /// <summary>Al morir se tumba de lado (gira la base alrededor de adelante).</summary>
    public void _lieDown(double dyingT)
    {
        if (dyingT < 0L)
        {
            return;
        }
        double ang = (D.Clamp((double)(dyingT / 0.5), 0.0, 1.0) * System.Math.PI) / 2L;
        double c = System.Math.Cos(ang);
        double s = System.Math.Sin(ang);
        // u' = u·c + r·s ; r' = r·c − u·s
        var o137_ = _tmp;
        o137_.SetFrom(_u);
        o137_.Scale(c);
        o137_.AddScaled(_r, s);
        var o138_ = _r;
        o138_.Scale(c);
        o138_.AddScaled(_u, -s);
        _u.SetFrom(_tmp);
    }

    public double _fadeK(AnimalAgent a)
    {
        double k = a.Fade;
        if (a.Dead && a.DyingT > 0.6)
        {
            k *= D.Clamp((double)(1L - ((a.DyingT - 0.6) / 0.6)), 0.0, 1.0);
        }
        return k * k * (3L - 2L * k);
    }

    public void _drawBody(PartBatch b, DartList<PartPose> poses, Vector3 at, AnimalDef def, double k, double shade)
    {
        foreach (var p in poses)
        {
            b.Part(p, at, _r, _u, _f, k, def.Colors[p.Slot], shade);
        }
    }

    public void _drawTraps(PartBatch land)
    {
        double age = Camp.WorldAge;
        foreach (var p in Camp.Placed)
        {
            if (p.Type != Items.Trampa)
            {
                continue;
            }
            if (p.Position.DistanceTo(_pos) > 40L)
            {
                continue;
            }
            double? since = State.TrapSince.Get(p.Id);
            if (since is null)
            {
                // Recién puesta: cuenta desde ahora (el anfitrión la guarda).
                State.TrapSince[p.Id] = age;
                _dirty = true;
                continue;
            }
            if (!TrapRule.Ready(since.Value, age, nearBase: _nearBase(p.Position)))
            {
                continue;
            }
            var def = TrapRule.CatchOf(p.Id, since.Value, _habitatAt(p.Position));
            var poses = _trapPoses.PutIfAbsent(def.Kind, () => D.Build(new DartList<PartPose>(), l139_ =>
            {
                for (long i = 0; i < AnimalRig.Count(def.Kind); i++)
                {
                    l139_.Add(new PartPose());
                }
            }));
            AnimalRig.Pose(def, len: def.Length, speed: 0.0, gait: 0.0, headDown: 0.0, alertness: 0.0, t: _clock, @out: poses);
            _u.SetFrom(p.Up);
            var o140_ = _f;
            o140_.SetValues(System.Math.Cos(p.Yaw), 0.0, System.Math.Sin(p.Yaw));
            o140_.AddScaled(_u, -_f.Dot(_u));
            if (_f.Length2 < 1e-9)
            {
                _u.CrossInto(_xAxis, _f);
            }
            if (_f.Length2 < 1e-9)
            {
                _u.CrossInto(_zAxis, _f);
            }
            _f.Normalize();
            _f.CrossInto(_u, _r);
            _r.Negate();
            _lieDown(1.0);
            var o141_ = _tmp;
            o141_.SetFrom(p.Position);
            o141_.AddScaled(p.Up, 0.012);
            _drawBody(land, poses, _tmp, def, 1.0, 1.0);
        }
    }

    /// <summary>La guía en palabras (§4.2.5): hacia dónde tira y qué tecla.</summary>
    public string _pullSentence()
    {
        // Con el aviso, ya el lado nuevo (como las flechas).
        bool right = Fishing.PullHint < 0;
        return ($"El pez tira a la {(right ? "derecha" : "izquierda")} → " + $"jala a la {(right ? "izquierda (A)" : "derecha (D)")}");
    }

    public void _updateHud(double dt)
    {
        bool fight = Fishing.Fighting;
        LowPrompt.Value = _rodInHand && _canFish && (!Camp.Busy);
        Hud.LowPrompt = ((bool)(object)LowPrompt.Value);
        _aimRingToHud();
        var o142_ = Hud;
        o142_.Fight = fight;
        o142_.Tension = Fishing.Tension;
        o142_.Line = fight ? D.Clamp((double)((Fishing.Distance - FishingTuning.LandDist) / (Fishing.LineMax - FishingTuning.LandDist)), 0.0, 1.0) : 0.0;
        o142_.Time = _clock;
        o142_.PullHint = Fishing.PullHint;
        o142_.FishSide = Fishing.FishSide;
        o142_.Countering = Fishing.PullKind == PullKind.Counter;
        o142_.Warning = Fishing.Warning;
        o142_.Tired = Fishing.Mood == FishMood.Tired;
        o142_.Reeling = Fishing.Reeling;
        o142_.Bite = Fishing.Phase == FishPhase.Bite;
        o142_.Notice = (_noticeT > 0L && (!Fishing.Active)) ? (string)(_notice) : (string)(null);
        o142_.NoticeRed = _noticeRed;
        o142_.NoticeAlpha = D.Clamp((double)(_noticeT / 0.4), 0.0, 1.0);
        o142_.Caught = (_landT >= FishLanding.FlySec * 0.6) ? (string)(_caughtText) : (string)(null);
        o142_.CaughtAlpha = (_landT < 0L) ? 0.0 : FishLanding.Alpha(_landT);
        o142_.Charge = (Fishing.Phase == FishPhase.Charging) ? Fishing.Power : -1.0;
        o142_.Breath = Breath.Fraction;
        o142_.BreathAlpha = Breath.Shown;
        // Efectos (texto solo cuando cambia el minuto): los tuyos y los de
        // tus criaturas (§6.5).
        var cm = Game.CreatureMeals;
        string line(ActiveMeal a, string who)
        {
            var time = $"{D.Ceil((a.Left / 60L))} min";
            return (a.Amount > 0L) ? $"{who}{_effectLine(a.Kind, a.Amount)} · {time}" : $"{who}{_effectName(a.Kind)} · {time}";
        }
        var key = D.Build(new DartList<string>(), l143_ =>
        {
            foreach (var a in Buffs.Active)
            {
                l143_.Add($"j{a.Kind.Index}:{D.Ceil((a.Left / 60L))}");
            }
            foreach (var a in cm.Mount.Active)
            {
                l143_.Add($"m{a.Kind.Index}:{D.Ceil((a.Left / 60L))}");
            }
            foreach (var a in cm.Companion.Active)
            {
                l143_.Add($"c{a.Kind.Index}:{D.Ceil((a.Left / 60L))}");
            }
        }).Join(",");
        if (key != _mealsKey)
        {
            _mealsKey = key;
            Hud.Meals = D.Build(new DartList<string>(), l144_ =>
            {
                foreach (var a in Buffs.Active)
                {
                    l144_.Add(line(a, ""));
                }
                foreach (var a in cm.Mount.Active)
                {
                    l144_.Add(line(a, "Montura: "));
                }
                foreach (var a in cm.Companion.Active)
                {
                    l144_.Add(line(a, "Compañera: "));
                }
            });
        }
        var rider = Game.LocalState.Rider;
        (string Prompt, string Toast) dive = _diveHint.Update(dt, swimMount: Game.OnSwimMount && (Game.WildHelm is null), inWater: rider.InWater, diving: rider.IsDiving);
        // El aviso de lo que se puede hacer (encima del de la fase 3).
        if (_rodInHand && _canFish && (!Camp.Busy))
        {
            Camp.Prompt.Value = ((string)(Fishing.Phase switch
            {
                var c145_ when ((c145_ == FishPhase.Idle || c145_ == FishPhase.Won) || c145_ == FishPhase.Lost) => "Mantén clic  Cargar el lance",
                var c146_ when c146_ == FishPhase.Charging => "Suelta para lanzar",
                var c147_ when (c147_ == FishPhase.Flying || c147_ == FishPhase.Waiting) => "Espera la picada  ·  Clic derecho  Recoger",
                var c148_ when c148_ == FishPhase.Bite => "¡Pica!  Clic para clavar",
                var c149_ when c149_ == FishPhase.Fight => (Fishing.Mood == FishMood.Tired) ? "Se cansó: mantén clic para recoger" : _pullSentence(),
            }));
        }
        else if ((_handFish is not null) && (_handSchool is not null))
        {
            // Solo con un pez a mano (§5.2); sin pez, ningún aviso.
            Camp.Prompt.Value = (_speed > FishSchool.ScareSpeed) ? "Nada despacio para agarrarlo" : $"E  Agarrar {DartString.ToLowerCase(_handSchool.Def.Name)}";
        }
        else if (dive.Prompt is var s150_ && s150_ is { } t151_ && t151_ is var text && (!Camp.Busy))
        {
            // Bucear montado (§5.6): que se sepa que se puede.
            Camp.Prompt.Value = text;
        }
        if (dive.Toast is var s152_ && s152_ is { } t153_ && t153_ is var text2)
        {
            Camp.Say(text2);
        }
        HudTick.Value++;
    }

    // ── Coop (§9) ──────────────────────────────────────────────────────
    public void _watchSession()
    {
        var s = Coop.Session;
        if (D.Identical(s, _sessionSeen))
        {
            return;
        }
        _sessionSeen = s;
        if ((s is not null) && (!s.IsHost))
        {
            s.SendGame(new DartMap<string, object> { { "k", "f8hola" } });
        }
    }

    public bool _onGame(long from, DartMap<string, object> d)
    {
        switch (d["k"])
        {
            case "f8caza":
                long? id = D.WholeOrNull(d["i"]);
                double? h = ((D.NumOrNull(d["h"])) is { } t155_ ? t155_ : default(double?));
                if ((id is null) || (h is null))
                {
                    return true;
                }
                State.Kill(id.Value, h.Value);
                _dirty = true;
                foreach (var list in _schools.Values)
                {
                    foreach (var s2 in list)
                    {
                        s2.Fish.RemoveWhere((SchoolFish f) => f.Id == id.Value);
                    }
                }
                return true;
            case "f8trampa":
                long? id2 = D.WholeOrNull(d["i"]);
                double? t = ((D.NumOrNull(d["d"])) is { } t157_ ? t157_ : default(double?));
                if ((id2 is not null) && (t is not null))
                {
                    State.SetTrap(id2.Value, t.Value);
                    _dirty = true;
                }
                return true;
            case "f8hola":
                var s = Coop.Session;
                if ((s is not null) && s.IsHost)
                {
                    s.SendGame(new DartMap<string, object> { { "k", "f8mundo" }, { "w", State.ToJson() } });
                }
                return true;
            case "f8mundo":
                var w = d["w"];
                if (D.IsMap(w))
                {
                    State.LoadJson(D.AsMap<string, object>(w));
                }
                return true;
        }
        return false;
    }
}
