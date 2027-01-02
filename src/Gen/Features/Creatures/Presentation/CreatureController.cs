// Traducido de features/creatures/presentation/creature_controller.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>Una criatura viva en la escena: genoma, cuerpo, cerebro y dibujo.</summary>
public partial class CreatureControllerLive
{
    /// <summary>«id:índice» del grupo (o «compañera»).</summary>
    public readonly string Key;
    public readonly long? PlanId;
    public readonly CreatureGenome Genome;
    public readonly CreatureBody Body;
    public readonly CreatureBrain Brain;
    public readonly bool Reduced;
    public CreatureModel Model;
    public readonly TrustState Trust;
    /// <summary>Hasta qué reloj come lo que le diste (la que manda el anfitrión).</summary>
    public double EatUntil = 0.0;
    public double Fade = 0.0;
    public bool Leaving = false;
    /// <summary>La cámara se le metió en el cuerpo: no se dibuja (§4.8.1).</summary>
    public bool CameraInside = false;
    /// <summary>Saltitos que le quedan (s): la cría al salir del huevo (§16.5).</summary>
    public double Hop = 0.0;
    /// <summary>La compañera trabada contra algo sólido (§7.2).</summary>
    public readonly FollowUnstuck Unstuck = new FollowUnstuck();
    /// <summary>Su camino alrededor de la obra (§7.2.3).</summary>
    public readonly SolidRoute Route = new SolidRoute();
    /// <summary>
    /// El destello de un golpe (`combate.md` §4.6.1): lo que queda (s), lo
    /// que dura y su color.
    /// </summary>
    public double FlashLeft = 0.0;
    /// <summary>
    /// El destello de un golpe (`combate.md` §4.6.1): lo que queda (s), lo
    /// que dura y su color.
    /// </summary>
    public double FlashTime = 0.08;
    /// <summary>Cuánto está en el agua (0–1, suavizado): el relleno frío.</summary>
    public double Wet = 0.0;
    public bool FlashWarm = false;
    /// <summary>Ya se posó al menos una vez (las lejanas se posan solo al dar paso).</summary>
    public bool Posed = false;
    /// <summary>Los huesos del dibujo quedaron atrás (no se veía).</summary>
    public bool Stale = false;
    /// <summary>
    /// Solo fotos: quieta, de pie, mirando adelante (sin cerebro). Con
    /// [walk] &gt; 0 camina derecho a esa rapidez (u/s).
    /// </summary>
    public bool Hold = false;
    public double Walk = 0.0;
    /// <summary>Con [Hold]: cómo está (null: de pie) y qué mira. La bestia de una guarida.</summary>
    public BodyGesture Pose;
    public Vector3 Look;
    public double BrainAcc = 0.0;
    public double GroundAcc = 0.0;
    public double SeenFor = 0.0;
    /// <summary>Su estela y sus chapuzones en el agua (§18.4, `water.md` §11.2).</summary>
    public readonly WakeEmitter Wake = new WakeEmitter();
    /// <summary>Paso fijo del cuerpo, desfasado por la semilla (§4.8).</summary>
    private StepClockOfCreatureLod ClockLate;
    private bool ClockLateSet;
    public StepClockOfCreatureLod Clock
    {
        get
        {
            if (!ClockLateSet) { ClockLate = new StepClockOfCreatureLod(Genome.Seed); ClockLateSet = true; }
            return ClockLate;
        }
        set { ClockLate = value; ClockLateSet = true; }
    }
    private double[] ShownLate;
    private bool ShownLateSet;
    public double[] Shown
    {
        get
        {
            if (!ShownLateSet) { ShownLate = new double[Body.Frames.Length]; ShownLateSet = true; }
            return ShownLate;
        }
        set { ShownLate = value; ShownLateSet = true; }
    }
    /// <summary>Su lugar en el presupuesto de dibujo (`CreatureLod`).</summary>
    public readonly LodCandidate Lod = new LodCandidate();
    public double Distance = 0.0;
    /// <summary>En una pelea: el combate la mueve (`combate.md`); sin cerebro.</summary>
    public CombatDrive Drive;
    /// <summary>
    /// En la sala, como invitado: la manda el anfitrión (o es la compañera
    /// de otro jugador). Sin cerebro: sigue esta meta.
    /// </summary>
    public NetTarget Net;
    /// <summary>
    /// La doma que se entiende (§17.10): el salto de los corazones y hasta
    /// qué reloj te mira, se aparta, dice «¡Le encanta!» o se deja
    /// acariciar.
    /// </summary>
    public readonly HeartPulse Pulse = new HeartPulse();
    public double LookUntil = 0.0;
    public double BackOffUntil = 0.0;
    public double PetUntil = 0.0;
    /// <summary>
    /// Ventana de calma tras pelear (`criaturas.md` §6): hasta este reloj.
    /// Mientras dura está rendida y acepta tu mano (§17.3).
    /// </summary>
    public double CalmUntil = 0.0;
    /// <summary>Se está yendo con su cuerpo (§7.1.1). Null: no.</summary>
    public Parting Parting;
    /// <summary>La llamaste: viene hasta aquí antes de seguirte, y hasta qué reloj.</summary>
    public Vector3 ArriveAt;
    public double ArriveUntil = 0.0;
    /// <summary>Es la compañera de otro jugador.</summary>
    public bool Remote = false;
    /// <summary>Cuánto se ve su marca de «te puede atacar» (0..1, §5.2.3).</summary>
    public double Hostile = 0.0;
    /// <summary>
    /// La alada que te acompaña (§17.13.1): cuándo toca el próximo vuelo
    /// corto y hasta cuándo dura el actual (reloj del controlador).
    /// </summary>
    public double StretchAt = -1.0;
    /// <summary>
    /// La alada que te acompaña (§17.13.1): cuándo toca el próximo vuelo
    /// corto y hasta cuándo dura el actual (reloj del controlador).
    /// </summary>
    public double StretchUntil = -1.0;

    public CreatureControllerLive(string key, CreatureGenome genome, CreatureBody body, CreatureBrain brain, bool reduced, TrustState trust, long? planId = default)
    {
        this.Key = key;
        this.Genome = genome;
        this.Body = body;
        this.Brain = brain;
        this.Reduced = reduced;
        this.Trust = trust;
        this.PlanId = planId;
    }
}

/// <summary>
/// Criaturas en el mundo (`criaturas.md` §4.8, §5–§8): aparición alrededor
/// del jugador, LOD por frecuencia de simulación, cerebro a 10 Hz, cuerpo
/// procedural a paso fijo, confianza, Códice y la compañera que te sigue.
/// Se engancha al juego como las plumas y las carreras.
/// </summary>
public partial class CreatureController
{
    /// <summary>Cuánto dura el aviso de cómo se doma (s), si no lo cierras antes.</summary>
    public const double IntroTime = 10.0;
    public const double CampfireReach = 3.0;
    /// <summary>Niveles de LOD (§4.8): distancias a la cámara.</summary>
    public const double LodA = 45.0;
    /// <summary>Niveles de LOD (§4.8): distancias a la cámara.</summary>
    public const double LodB = 150.0;
    /// <summary>Niveles de LOD (§4.8): distancias a la cámara.</summary>
    public const double LodC = 400.0;
    /// <summary>A cuánto miran los ojos al jugador (u) y el punto (su cara).</summary>
    public const double GazeReach = 10.0;
    public const double FadeTime = 0.5;
    /// <summary>Más lejos que esto (u²), su luz no se pide.</summary>
    public const double GlowLightRange2 = 2025.0;
    /// <summary>Cuánto dura el «viene a recogerte» del silbido (s).</summary>
    public const double PickupTime = 8.0;
    /// <summary>
    /// Tiempo por cuadro para armar criaturas de [_spawnQueue] (ms): al
    /// menos una por cuadro.
    /// </summary>
    public const double SpawnBudgetMs = 3.0;
    /// <summary>
    /// Cuánto del tamaño de la criatura cuenta como «dentro» para la
    /// cámara (§4.8.1): sus púas y cola llegan a ~0,35 × tamaño de una
    /// articulación.
    /// </summary>
    public const double CameraClip = 0.35;
    /// <summary>Hasta dónde de un invitado se mueven de verdad las del anfitrión (u).</summary>
    public const double GuestReach = 60.0;
    /// <summary>El de la partida que se ve (para `--foto-doma`).</summary>
    public static CreatureController Live;
    // ── Huevos y crías (§16.5) ──────────────────────────────────────────
    public static readonly DartSet<SiteKind> _nestKinds = DartSet<SiteKind>.Of(new SiteKind[] { SiteKind.Sanctuary, SiteKind.Nest, SiteKind.GiantTree, SiteKind.Ruin });
    /// <summary>Dos saltitos en [hopTime] s: sube todo el cuerpo y cae.</summary>
    public const double HopTime = 0.9;
    /// <summary>Distancia hasta la que dejan estela en el agua (§18.4).</summary>
    public const double TouchRange = 40.0;
    /// <summary>Cuánto se endereza el jinete planeando (rad).</summary>
    public const double GlideSitUp = 0.65;
    public readonly WorldGame Game;
    public readonly CreatureStore _store;
    /// <summary>Avisos del HUD (null: nada).</summary>
    public readonly ValueNotifier<(string Detail, string Line)?> Hud = new ValueNotifier<(string Detail, string Line)?>(null);
    public double _hudUntil = 0.0;
    /// <summary>El aviso grande de cómo se doma (§17.10.1): a la vista o no.</summary>
    /// <summary>La salvaje que miras, para mostrar lo que come.</summary>
    public readonly ValueNotifier<CreatureControllerLive> Diet = new ValueNotifier<CreatureControllerLive>(null);
    double _dietAt;
    /// <summary>A quién muestran las imágenes de cómo se doma.</summary>
    public CreatureControllerLive IntroOf;
    public readonly ValueNotifier<bool> TameIntro = new ValueNotifier<bool>(false);
    public double _introUntil = 0.0;
    /// <summary>
    /// Al acariciar: el gesto de la mano (lo conecta la página con la mano
    /// de 1.ª persona, §17.10.5).
    /// </summary>
    public System.Action OnPet;
    /// <summary>
    /// Se cumplió una tarea del Códice (`codice_v2.md` §1): el mundo avisa
    /// y entrega los premios de los hitos (§2).
    /// </summary>
    public System.Action<(DartList<(long Points, ResearchReward Reward)> Milestones, SpeciesDef Species, bool Studied, CodexTask Task)> OnResearch;
    /// <summary>
    /// Se alcanzó un hito de investigación: el mundo entrega el premio
    /// (§2). Al cargar una partida, los que faltaban llegan a los 4 s.
    /// </summary>
    public System.Action<(long Points, ResearchReward Reward)> OnMilestone;
    public DartList<(long Points, ResearchReward Reward)> _dueOnLoad = new DartList<(long Points, ResearchReward Reward)>();
    public double _dueAt = 0.0;
    /// <summary>Sube con cada tarea cumplida (para las pistas y el Diario).</summary>
    public readonly ValueNotifier<long> Research = new ValueNotifier<long>(0L);
    /// <summary>La luz de ahora (0 día, 1 noche) para la tarea de verla (§1).</summary>
    public double _nightNow = 0.0;
    /// <summary>El Códice abierto (tecla J) y su contenido.</summary>
    public readonly ValueNotifier<bool> CodexOpen = new ValueNotifier<bool>(false);
    /// <summary>La equipada y lo que hace V con ella (§7.4), para la esquina.</summary>
    public readonly ValueNotifier<EquippedCreature> EquippedNow = new ValueNotifier<EquippedCreature>(null);
    public global::Worldloom.Features.Creatures.Domain.Codex Codex = new global::Worldloom.Features.Creatures.Domain.Codex();
    public CompanionParty Party = new CompanionParty();
    public readonly DartSet<string> _tamed = new DartSet<string>();
    public WildPopulation _population;
    public FlightCreatureWorld _world;
    public long? _seed;
    public readonly DartMap<string, CreatureControllerLive> _live = new DartMap<string, CreatureControllerLive>();
    public CreatureControllerLive _companion;
    public readonly DartList<LodCandidate> _lodItems = new DartList<LodCandidate>();
    public double _clock = 0.0;
    public double _popAcc = 1e9;
    public bool _bondHeld = false;
    /// <summary>Los huevos del jugador (los que lleva, los que se incuban).</summary>
    public EggState Eggs = new EggState();
    public readonly EggNestView _nestView = new EggNestView();
    /// <summary>Las marcas de las que te pueden atacar (§5.2.3).</summary>
    public readonly HostileMarkView _hostileView = new HostileMarkView();
    public DartList<EggNest> _nests = new DartList<EggNest>();
    public readonly DartMap<long, (Vector3, Vector3)> _nestGround = new DartMap<long, (Vector3, Vector3)>();
    public double _growAcc = 0.0;
    /// <summary>Las fogatas puestas (id, punto): se incuba a &lt; 3 u de una.</summary>
    public System.Func<IEnumerable<(long, Vector3)>> Campfires;
    /// <summary>Una territorial empezó a advertir al jugador (abre zona, §2).</summary>
    public System.Action<string> OnWarn;
    /// <summary>Dónde no quedan animales.</summary>
    public System.Func<Vector3, bool> Missing;
    /// <summary>Sin peleas (`--medir`, `combate.md` §2): la territorial no advierte.</summary>
    public bool NoFights = false;
    /// <summary>Marcas extra sobre la imagen (la línea de tiempo desde fuera).</summary>
    public System.Func<DartList<(Vector3 At, double Far, string Name)>> ExtraTags;
    /// <summary>Invitado en una sala: las salvajes las manda el anfitrión.</summary>
    public bool MirrorWilds = false;
    /// <summary>
    /// Dónde están los demás de la sala (lo pone el combate): el anfitrión
    /// puebla y mueve también las de ellos.
    /// </summary>
    public readonly DartMap<long, Vector3> Others = new DartMap<long, Vector3>();
    /// <summary>Lo que haces con una salvaje, para avisarle al anfitrión.</summary>
    public System.Action<string, TameMode, Vector3> OnTame;
    public readonly TameClaims _claims = new TameClaims();
    public readonly TrustBook _book = new TrustBook();
    /// <summary>Anfitrión: las que un invitado está aguantando encima (no se ven).</summary>
    public readonly DartMap<string, CreatureControllerLive> _lent = new DartMap<string, CreatureControllerLive>();
    public double _tellAcc = 0.0;
    public readonly DartMap<long, CreatureControllerLive> _remoteCompanions = new DartMap<long, CreatureControllerLive>();
    /// <summary>Montado en la compañera (tierra o agua, §7.3).</summary>
    public bool _riding = false;
    public double _bondTime = 0.0;
    /// <summary>La salvaje que estás aguantando encima (`doma_ganada.md`).</summary>
    private global::Worldloom.Features.Creatures.Presentation.WildRide WildRideLate;
    private bool WildRideLateSet;
    public global::Worldloom.Features.Creatures.Presentation.WildRide WildRide
    {
        get
        {
            if (!WildRideLateSet) { WildRideLate = new global::Worldloom.Features.Creatures.Presentation.WildRide(default(global::Worldloom.Features.Creatures.Presentation.WildRide.CtorPrivate), this); WildRideLateSet = true; }
            return WildRideLate;
        }
        set { WildRideLate = value; WildRideLateSet = true; }
    }
    /// <summary>El ave del inicio pasó a ser tuya (lo guarda el combate).</summary>
    public System.Action OnBirdTamed;
    /// <summary>Te soltó por falta de riendas (`progreso_doma.md` §3).</summary>
    public System.Action OnBirdSlip;
    /// <summary>Cuántas hay de un objeto en tu mochila (la pone la página).</summary>
    public System.Func<string, long> Carried;
    /// <summary>Lo que llevas en la mano (`criaturas.md` §17.10.7): la salvaje lo mira.</summary>
    public System.Func<string> InHand;
    /// <summary>Dónde está tu mano (0 derecha, 1 izquierda) en la vista de ahora.</summary>
    public System.Func<long, Vector3> HandAt;
    /// <summary>Cuándo comió la compañera por última vez (§17.4).</summary>
    public double _palFedAt = -1e9;
    public readonly Vector3 _gazeAt = new Vector3(default(Vector3.CtorZero));
    /// <summary>
    /// Página del libro: 0 Tus criaturas, 1 Códice, 2 Diario del planeta
    /// (`codice_v2.md` §4).
    /// </summary>
    public readonly ValueNotifier<long> CodexPage = new ValueNotifier<long>(1L);
    private FlightSummonProbe _probeLate;
    private bool _probeLateSet;
    public FlightSummonProbe _probe
    {
        get
        {
            if (!_probeLateSet) { _probeLate = new FlightSummonProbe(Game.FlightWorld); _probeLateSet = true; }
            return _probeLate;
        }
        set { _probeLate = value; _probeLateSet = true; }
    }
    /// <summary>El efecto de magia (`criaturas.md` §7.1.1), si el juego lo dibuja.</summary>
    /// <summary>El golpe montado en curso (`combate.md` §9.1).</summary>
    public global::Worldloom.Features.Creatures.Domain.MountStrike _strike;
    public double _pickupUntil = -1.0;
    /// <summary>La que estaba afuera en la partida guardada (sale al cargar).</summary>
    public long? _pendingOut;
    /// <summary>La burbuja de la montura que bucea (estado) y su dibujo.</summary>
    public readonly AirBubble Bubble = new AirBubble();
    public AirBubbleView _bubbleView;
    /// <summary>La primera montura asegurada cerca del inicio (`combate.md` §14.3).</summary>
    public SpawnPlan _starter;
    public bool _starterDone = false;
    /// <summary>
    /// Las criaturas por aparecer: se arman de a poco ([_drainSpawns]). Al
    /// llegar a un lugar nuevo se armaban todas en un cuadro (27–29 ms,
    /// medido con la foto de la cueva, `picar.md` §5).
    /// </summary>
    public readonly DartList<(CreatureGenome Genome, string Key, long PlanId, Vector3 Spot)> _spawnQueue = new DartList<(CreatureGenome Genome, string Key, long PlanId, Vector3 Spot)>();
    /// <summary>
    /// La criatura más cara de armar desde que se puso en 0 (µs; la foto
    /// de la cueva lo anota, `picar.md` §5).
    /// </summary>
    public long WorstSpawnUs = 0;
    /// <summary>El repoblado más caro (cada 2 s) desde que se puso en 0 (µs).</summary>
    public long WorstPopulationUs = 0;
    // (Un solo cierre: sin basura por cuadro.)
    private System.Func<Vector3, double, Vector3> _solidPushLate;
    private bool _solidPushLateSet;
    public System.Func<Vector3, double, Vector3> _solidPush
    {
        get
        {
            if (!_solidPushLateSet) { _solidPushLate = _solidAt; _solidPushLateSet = true; }
            return _solidPushLate;
        }
        set { _solidPushLate = value; _solidPushLateSet = true; }
    }
    public long _devSpawns = 0;
    public double _nestAcc = 1e9;
    // Sin basura por cuadro.
    public readonly Vector3 _seatP = new Vector3(default(Vector3.CtorZero));
    // Sin basura por cuadro.
    public readonly Vector3 _seatUp = new Vector3(default(Vector3.CtorZero));
    // Sin basura por cuadro.
    public readonly Vector3 _seatFwd = new Vector3(default(Vector3.CtorZero));

    public CreatureController(WorldGame game, CreatureStore store = null)
    {
        this.Game = game;
        this._store = store ?? new CreatureStore();
        Live = this;
        // La burbuja carga su material ya (y se precalienta con lo demás).
        _bubbleView = new AirBubbleView(Game);
        var o1_ = Game;
        o1_.OnCreatureFrame = _frame;
        o1_.OnDecksMoved = _decksMoved;
        o1_.OnCarried = _carried;
        o1_.CreatureTags = _tags;
        o1_.CompanionAte = _ateDish;
    }

    /// <summary>Le diste un plato (`pesca_y_cocina.md` §6.5): lo come mirándote.</summary>
    public void _ateDish()
    {
        var pal = _companion;
        if ((pal is null) || pal.Leaving)
        {
            return;
        }
        var o2_ = pal.Body;
        o2_.Gesture = BodyGesture.Eat;
        o2_.LookTarget = Game.LocalState.Rider.Position.Clone();
    }

    /// <summary>
    /// Cierra el aviso de cómo se doma («Entendido», la X o Enter). True si
    /// estaba a la vista.
    /// </summary>
    public bool CloseTameIntro()
    {
        if (!((bool)(object)TameIntro.Value))
        {
            return false;
        }
        TameIntro.Value = false;
        _introUntil = _clock;
        return true;
    }

    /// <summary>
    /// Ya le fue bien (subió un corazón, comió o la acariciaste): el aviso
    /// se va en 1,5 s y deja ver los corazones (§17.10.1).
    /// </summary>
    public void _introDone()
    {
        if (((bool)(object)TameIntro.Value))
        {
            _introUntil = System.Math.Min(_introUntil, _clock + 1.5);
        }
    }

    /// <summary>Cumple la tarea [t] de la especie [number] (§1). Nada si ya estaba.</summary>
    public void ResearchTask(long number, CodexTask t)
    {
        (DartList<(long Points, ResearchReward Reward)> Milestones, SpeciesDef Species, bool Studied, CodexTask Task)? d = Codex.CompleteTask(number, t);
        if (d is null)
        {
            return;
        }
        Research.Value++;
        _saveNow();
        if (OnResearch is { } t3_) t3_(d.Value);
        foreach ((long Points, ResearchReward Reward) m in d.Value.Milestones)
        {
            if (OnMilestone is { } t4_) t4_(m);
        }
    }

    /// <summary>
    /// Hábitat y continente en un punto (para las pistas, `codice_v2.md`
    /// §3); null antes del planeta.
    /// </summary>
    public FlightCreatureWorld CreatureWorld
    {
        get => _world;
    }

    public bool Riding
    {
        get => _riding;
    }

    /// <summary>La montura montada: su centro y su tamaño (null a pie).</summary>
    public (Vector3, double)? Ridden
    {
        get
        {
            var c = _companion;
            if ((!_riding) || (c is null))
            {
                return null;
            }
            return (c.Body.Center.Clone(), c.Genome.Size);
        }
    }

    /// <summary>
    /// La compañera de afuera (montada o no): su centro y su tamaño, para
    /// abrirle el equipo con G (`fauna_por_planeta.md` §5). null sin ella.
    /// </summary>
    public (Vector3, double)? CompanionAt
    {
        get
        {
            var c = _companion;
            if ((c is null) || c.Leaving)
            {
                return null;
            }
            return (c.Body.Center.Clone(), c.Genome.Size);
        }
    }

    /// <summary>Si el jugador tiene ave propia (puede no tenerla nunca).</summary>
    public bool HasBird
    {
        get => !_birdWild;
    }

    /// <summary>Guarda ya (el equipo de una compañera cambió).</summary>
    public void SaveSoon()
    {
        _saveNow();
    }

    /// <summary>Cuántas criaturas hay y en qué nivel (para la medición).</summary>
    public (long A, long B, long C) LodCounts
    {
        get
        {
            long a = 0;
            long b = 0;
            long c = 0;
            var cam = Game.CameraPosition;
            foreach (var l in _live.Values)
            {
                double d = l.Body.Center.DistanceTo(cam);
                if (d < LodA)
                {
                    a++;
                }
                else if (d < LodB)
                {
                    b++;
                }
                else
                {
                    c++;
                }
            }
            return (A: a, B: b, C: c);
        }
    }

    public void Dispose()
    {
        if (Live == this)
        {
            Live = null;
        }
        _bubbleView.Dispose();
        _saveNow();
        foreach (var l in _live.Values)
        {
            if (l.Model is { } t5_) t5_.Dispose();
        }
        _live.Clear();
        if (_companion is { } t7_ && t7_.Model is { } t6_) t6_.Dispose();
        _nestView.Dispose();
        if (WildRide._reins is { } t8_) t8_.Hide();
        if (_hostileView.Root.Parent is { } t9_) t9_.Remove(_hostileView.Root);
        var o10_ = Game;
        o10_.OnCreatureFrame = null;
        o10_.OnDecksMoved = null;
        o10_.OnCarried = null;
        o10_.CreatureTags = null;
    }

    /// <summary>
    /// J: abre o cierra el libro (`menu_criaturas.md` §1), en la última página
    /// que miraste. Tus criaturas están en la mochila (`inventario.md` §2.4).
    /// </summary>
    public void ToggleCodex()
    {
        CodexOpen.Value = !((bool)(object)CodexOpen.Value);
    }

    /// <summary>Q / E con el libro abierto: página anterior o siguiente.</summary>
    public void TurnPage(long delta)
    {
        CodexPage.Value = D.Clamp((D.L(CodexPage.Value) + delta), 1L, 2L);
    }

    /// <summary>Pone o quita el pelaje raro (premio del Códice, `codice_v2.md` §2).</summary>
    public void ToggleCoat(Companion c)
    {
        c.Coat = !c.Coat;
        var live = _companion;
        if (D.Identical(Party.Out, c) && (live is not null) && (!live.Leaving) && (!_riding))
        {
            var pos = live.Body.Center.Clone();
            _retireCompanion();
            var o11_ = _makeLive("compañera", c.Genome, pos, reduced: false);
            o11_.Brain.State = BrainStateOfCreatureBrain.Follow;
            _companion = o11_;
        }
        _saveNow();
    }

    /// <summary>H (mantener): extiende la mano para vincularse (§6.3).</summary>
    public void SetBondHeld(bool held)
    {
        _bondHeld = held;
        if (!held)
        {
            _bondTime = 0.0;
        }
    }

    /// <summary>V: llama o guarda a la equipada (§7.1.1).</summary>
    public void PressCompanionKey()
    {
        if (!WildRide.On)
        {
            ToggleCompanion();
        }
    }

    /// <summary>
    /// Equipa [c] (null: el ave) desde el menú (§7.4). Si había una afuera,
    /// se guarda y sale la nueva; si no, queda lista para la V.
    /// </summary>
    public void EquipCreature(Companion c)
    {
        if ((EquipBlocked is not null) || ((c is null) && _birdWild) || D.Identical(c, Equipped))
        {
            return;
        }
        _pendingOut = null;
        bool wasOut = ((_companion is not null) && (!_companion.Leaving)) || Game.BirdOut;
        if (wasOut)
        {
            ToggleCompanion();
        }
        Party.Equip(c);
        if (wasOut)
        {
            _summonLast();
        }
        EquippedNow.Value = _equippedNow();
        _saveNow();
    }

    /// <summary>Manda [c] al establo; si estaba afuera, se va caminando. false: ahora no se puede.</summary>
    public bool RestCreature(Companion c)
    {
        if (EquipBlocked is not null || !Party.Party.Contains(c)) return false;
        if (D.Identical(c, Party.Out)) _sayGoodbye();
        Party.Rest(c);
        EquippedNow.Value = _equippedNow();
        _saveNow();
        return true;
    }

    /// <summary>Por qué no se cambia de criatura ahora (null: se puede).</summary>
    public string EquipBlocked
    {
        get => (_riding || Game.BirdBusy || WildRide.On) ? "Bájate para cambiar" : null;
    }

    /// <summary>La de afuera o, sin ninguna, la que V llamaría (null: el ave).</summary>
    public Companion Equipped
    {
        get => ((_companion is not null) && (!_companion.Leaving)) ? Party.Out : (Game.BirdOut || Game.BirdBusy) ? null : Party.Equipped;
    }

    /// <summary>La equipada y lo que hace V con ella.</summary>
    public EquippedCreature _equippedNow()
    {
        // La salvaje que aguantas encima (`doma_ganada.md`).
        if (WildRide._pal is { } wild)
        {
            return new EquippedCreature(wild.Genome.Species.Name, wild.Genome.Species.Palette.Base, null);
        }
        bool pal = (_companion is not null) && (!_companion.Leaving);
        var c = Equipped;
        if (c is not null)
        {
            return new EquippedCreature(c.Name, c.Species.Palette.Base, _riding ? "cambiar" : pal ? "despedir" : "llamar");
        }
        return _birdWild ? null : new EquippedCreature(Game.BirdTitle, _birdColor(), Game.BirdBusy ? null : Game.BirdOut ? "despedir" : "llamar");
    }

    /// <summary>El ave todavía no es tuya (`mount.md` §16).</summary>
    public bool _birdWild
    {
        get => Game.BirdStatus == BirdStatus.Wild;
    }

    /// <summary>El lomo del ave como 0xRRGGBB (icono de la rueda).</summary>
    public long _birdColor()
    {
        var c = Game.LocalState.Bird.Genome.Palette.Back;
        long ch(double v)
        {
            return D.Round((D.Clamp((double)v, 0.0, 1.0) * 255L));
        }
        return ((D.Shl(ch(c.X), 16)) | (D.Shl(ch(c.Y), 8))) | ch(c.Z);
    }

    /// <summary>
    /// V (un toque): guarda la que está afuera (la compañera o el ave) o,
    /// sin ninguna afuera, invoca la última delante de ti (§7.1.1).
    /// </summary>
    public void ToggleCompanion()
    {
        _pendingOut = null;
        // Montado no se guarda la montura (§7.1.1): en una criatura, V cambia
        // a la siguiente montura como siempre; en el ave, primero bajas.
        if (_riding)
        {
            _swapMount();
            return;
        }
        if (Game.BirdBusy)
        {
            _say("Primero bájate", detail: "E baja");
            return;
        }
        var c = _companion;
        if ((c is not null) && (!c.Leaving))
        {
            _sayGoodbye();
            Party.OutIndex = null;
            _saveNow();
            return;
        }
        if (Game.BirdOut)
        {
            // Se va volando y se pierde a lo lejos.
            Game.RestBird();
            Party.BirdLast = true;
            _saveNow();
            return;
        }
        _summonLast();
    }

    /// <summary>Invoca la última que estuvo afuera (§7.1.1).</summary>
    public void _summonLast()
    {
        bool birdOk = !_birdWild;
        if (Party.Party.IsEmpty && (!birdOk))
        {
            _say("Todavía no tienes criaturas", detail: "Doma una para llamarla");
            return;
        }
        if (Party.BirdLast && birdOk || Party.Party.IsEmpty)
        {
            _summonBird();
            return;
        }
        long i = Party.Last;
        var comp = Party.Party[i];
        // En el aire viene la que vuela, y te atrapa (§7.1.1).
        if (_upInAir())
        {
            _callInAir(i);
            return;
        }
        var need = SummonNeed.Of(comp.Genome);
        var place = _summonPlace(need, comp.Species.Name);
        if (place is null)
        {
            return;
        }
        // (En la orilla cualquiera puede estar: solo marca cuál y la última.)
        Party.Choose(i, Terrain.ShallowWater);
        _summonCompanion(comp, place, need);
    }

    /// <summary>La medida del lugar donde está el jugador (§7.1.1).</summary>
    public SummonMedium _medium()
    {
        var r = Game.LocalState.Rider;
        if (r.InWater)
        {
            return SummonMedium.Water;
        }
        return r.IsGrounded ? SummonMedium.Ground : SummonMedium.Air;
    }

    /// <summary>Dónde sale [need] (o null, con su aviso).</summary>
    public SummonPlace _summonPlace(SummonNeed need, string name)
    {
        var a = Game.LocalState.Active;
        // En un salto cuenta como el suelo de abajo.
        var here = _medium();
        if (here == SummonMedium.Air) here = SummonMedium.Ground;
        _probe.Under = a.Position.Length + SummonSpot.Level(need);
        var (place, why) = SummonSpot.Find(_probe, need, me: a.Position, forward: Game.CameraHeading, here: here);
        if (place is not null)
        {
            return place;
        }
        _say((why == SummonRefusal.Space) ? $"No hay espacio para {name} aquí" : $"Aquí no puede salir {name}", detail: (why == SummonRefusal.Space) ? (string)("Busca un lugar más abierto") : (string)(null));
        return null;
    }

    public void _summonBird()
    {
        // En el aire viene a atraparte; si no, tiene que caber donde se posa.
        if ((_medium() != SummonMedium.Air) && (_summonPlace(SummonNeed.Bird(Game.LocalState.Bird.Genome.Size), "tu ave") is null))
        {
            return;
        }
        Game.CallBird();
        Party.BirdLast = true;
        _saveNow();
    }

    /// <summary>Llamas a [c]: viene hasta [place], delante de ti (§7.1.1).</summary>
    public void _summonCompanion(Companion c, SummonPlace place, SummonNeed need)
    {
        _sayGoodbye();
        var up = place.Point.Normalized();
        _arrive(c, (place.Medium == SummonMedium.Water) ? place.Point - (up * (0.5 * need.Height)) : place.Point.Clone(), SummonPath.Far);
        _saveNow();
    }

    /// <summary>
    /// Trae a [c] hasta [to] con su cuerpo (§7.1.1): si todavía se está yendo, da la
    /// vuelta; si no, entra desde donde no la ves, a la distancia de [ring]. Sin
    /// camino libre, aparece en su lugar con fundido.
    /// </summary>
    public void _arrive(Companion c, Vector3 to, double[] ring)
    {
        var l = _takeBack(c.Genome.Seed, c.Species, c.Genome.Growth);
        if (l is null)
        {
            bool flies = CompanionFlight.Flies(c.Species);
            var from = SummonPath.From(to, Game.LocalState.Rider.Position, Game.CameraHeading, ring, _openFor(c.Genome, to, flies));
            if (from is null)
            {
                l = _makeLive("compañera", c.Genome, to, reduced: false);
                l.Body.LookTarget = Game.LocalState.Rider.Position.Clone();
            }
            else
            {
                var ground = _world.GroundPoint(from);
                var up = ground.Normalized();
                var g = _world.LocalGround(ground);
                Vector3 pos = flies ? ground + (up * 4.0) : c.Species.Aquatic ? ground + (up * System.Math.Min(g.WaterHeight * 0.5, System.Math.Max(0.0, to.Length - ground.Length))) : ground;
                l = _makeLive("compañera", c.Genome, pos, reduced: false, heading: Parting.Flat(to - pos, up));
                l.Body.Airborne = flies;
            }
        }
        l.ArriveAt = to.Clone();
        l.ArriveUntil = _clock + SummonPath.MaxTime;
        l.Brain.State = BrainStateOfCreatureBrain.Follow;
        _companion = l;
    }

    /// <summary>
    /// La que se estaba yendo (la misma: [seed], especie y tamaño), otra vez con vida
    /// normal. Null: ya no se ve.
    /// </summary>
    public CreatureControllerLive _takeBack(long seed, SpeciesDef species, double growth)
    {
        foreach (var e in _live.Entries.ToList())
        {
            var l = e.Value;
            if ((l.Parting is null) || (l.Genome.Seed != seed) || (l.Genome.Species != species) || (l.Genome.Growth != growth))
            {
                continue;
            }
            _live.Remove(e.Key);
            l.Parting = null;
            l.Leaving = false;
            return l;
        }
        return null;
    }

    /// <summary>
    /// Por dónde puede ir [g] cerca de [at] (§7.1.1): agua o suelo según su cuerpo, sin
    /// barrancos ni nada sólido.
    /// </summary>
    public System.Func<Vector3, bool> _openFor(CreatureGenome g, Vector3 at, bool flies)
    {
        var world = _world;
        double r = at.Length;
        double wet = System.Math.Max(0.3, world.LocalGround(at).WaterHeight);
        // Si ya flota (o es de los dos medios), el agua no la detiene.
        bool both = g.Species.Mount == MountKind.Amphibious || wet > 1.0;
        double half = 0.25 * g.Size;
        return (Vector3 p) =>
        {
            var ground = world.GroundPoint(p);
            double water = world.LocalGround(ground).WaterHeight;
            var up = ground.Normalized();
            if (flies)
            {
                return !_probe.Blocked(ground + (up * 4.0), half);
            }
            if (g.Species.Aquatic)
            {
                return water > 0.6 * g.Size;
            }
            if (!both && water > wet)
            {
                return false;
            }
            return System.Math.Abs(ground.Length + (both ? water : 0.0) - r) < 1.0 + 0.6 * (g.Size + p.DistanceTo(at)) && !_probe.Blocked(ground + (up * (half + 0.3)), half);
        };
    }

    /// <summary>
    /// La compañera de ahora se despide (§7.1.1): se va caminando, nadando o volando y
    /// se funde con la distancia.
    /// </summary>
    public void _sayGoodbye()
    {
        var cur = _companion;
        _companion = null;
        if (cur is not null)
        {
            _part(cur, Game.LocalState.Rider.Position);
        }
    }

    /// <summary>[l] se va, lejos de [from]. Queda entre las vivas hasta fundirse.</summary>
    public void _part(CreatureControllerLive l, Vector3 from)
    {
        var b = l.Body;
        l.Net = null;
        l.Drive = null;
        l.ArriveAt = null;
        l.Leaving = true;
        l.Unstuck.Reset();
        b.Ridden = false;
        b.Gliding = false;
        b.FlapDrive = -1.0;
        b.FaceTarget = null;
        b.LookTarget = null;
        b.AccelScale = 1.0;
        b.Gesture = BodyGesture.Stand;
        l.Parting = new Parting(Parting.WayOf(l.Genome.Species, b.Swimming), from, b.Center, l.Genome.Size);
        _live[$"se-va-{_partings++}"] = l;
    }

    public long _partings = 0;

    /// <summary>Un paso de la despedida, en cada cuadro.</summary>
    public void _partTick(CreatureControllerLive l, double dt)
    {
        var p = l.Parting;
        var b = l.Body;
        l.BrainAcc = 0.0;
        bool flies = p.Way == PartingWay.Fly;
        p.Step(dt, b.Center, _openFor(l.Genome, b.Center, flies));
        double speed = Parting.Speed(p.Way, l.Genome.Size, l.Brain.WalkSpeed, l.Brain.RunSpeed);
        if (p.Heading is null)
        {
            b.DesiredVelocity.SetZero();
            return;
        }
        b.DesiredVelocity.SetFrom(p.Heading * speed);
        if (flies)
        {
            var up = b.Center.Normalized();
            b.Airborne = true;
            double alt = b.Center.Length - Game.FlightWorld.SurfaceRadius(up);
            b.DesiredVelocity.AddScaled(up, speed * D.Clamp((Parting.FlyHeight - alt) / 6.0, -0.3, 0.7));
        }
    }

    /// <summary>
    /// Las criaturas que brillan (`palette.glow`) alumbran de verdad el
    /// suelo, las paredes y lo que tienen cerca (`lighting.md`, «Luz de
    /// verdad»): una luz en el centro del cuerpo, más fuerte cuanto más
    /// oscuro ([dark]: noche o cueva, 0..1) y más grande la criatura. Entran
    /// en el presupuesto de luces como las demás, con su fundido.
    /// </summary>
    public void GlowLights(LocalLightPicker lights, double dark)
    {
        var cam = Game.CameraPosition;
        foreach (var l in _live.Values)
        {
            long? g = l.Genome.Palette.Glow;
            if ((g is null) || (l.Model is null) || l.Fade <= 0.01)
            {
                continue;
            }
            if (l.Body.Center.DistanceToSquared(cam) > GlowLightRange2)
            {
                continue;
            }
            double size = D.Clamp((double)l.Genome.Size, 0.3, 2.0);
            double k = (0.3 + 2.4 * dark) * (0.7 + 0.5 * System.Math.Min(size, 1.5));
            var o23_ = lights.Ask(l);
            o23_.Position.SetFrom(l.Body.Center);
            o23_.Range = 2.5 + 3L * size;
            o23_.Color.SetValues((double)((D.Shr(g.Value, 16)) & 255) / 255, (double)((D.Shr(g.Value, 8)) & 255) / 255, (double)(g.Value & 255) / 255);
            o23_.Intensity = k * l.Fade;
        }
    }

    /// <summary>
    /// E cerca de la compañera montable: sube; montado, baja. Devuelve false
    /// si no hizo nada (entonces E es del ave).
    /// </summary>
    public bool TryMount()
    {
        if (WildRide.LetGo())
        {
            return true;
        }
        if (_riding)
        {
            _dismount();
            return true;
        }
        var c = _companion;
        if ((c is null) || c.Leaving || (!c.Genome.Rideable))
        {
            return false;
        }
        if ((c.Genome.Species.Mount == MountKind.Air) || Game.BirdBusy)
        {
            return false;
        }
        var me = Game.LocalState.Rider.Position;
        var (_, gap) = MountPickup.NearestLink(c.Body.Spine.Pos, c.Body.Spine.Radii, me);
        // Del borde de cualquier parte (patas incluidas), según su tamaño
        // (§7.2.2): al lado de una alta el lomo queda lejos.
        if (gap > MountPickup.GapFor(c.Genome.Size) && (_mountAim(c) is null))
        {
            return false;
        }
        _mount(c);
        return true;
    }

    /// <summary>
    /// Dónde montar [c] con E (`criaturas.md` §7.2.2): la parte del cuerpo
    /// apuntada o, al lado y mirándola, el punto de la vista.
    /// </summary>
    public (Vector3, double, bool)? _mountAim(CreatureControllerLive c)
    {
        var m = Game.CameraNode.GlobalTransform;
        var f = Vector3.Create(m[8L], m[9L], m[10L]);
        if (f.Length2 < 1e-12)
        {
            return null;
        }
        f.Normalize();
        return MountPickup.Aim(D.Build(new DartList<(Vector3, double)>(), l24_ =>
        {
            foreach (var it25_ in c.Body.HitSpheres())
            {
                var p = it25_.Item2;
                double r = it25_.Item3;
                l24_.Add((p, r));
            }
        }), eye: Game.CameraPosition, forward: f, traveler: Game.LocalState.Rider.Position, size: c.Genome.Size);
    }

    public static double _mountReach(CreatureControllerLive c)
    {
        return MountPickup.Reach(c.Genome.Size);
    }

    /// <summary>
    /// La compañera montable como objetivo único de la E (`recursos.md`
    /// §5.1): se monta solo si es el objetivo.
    /// </summary>
    public IEnumerable<InteractOffer> InteractOffers()
    {
        var c = _companion;
        foreach (var y_ in _eggOffers()) yield return y_;
        foreach (var y_ in WildRide._offers()) yield return y_;
        foreach (var y_ in _foodOffers()) yield return y_;
        foreach (var y_ in _petOffers()) yield return y_;
        if (_riding || (c is null) || c.Leaving || (!c.Genome.Rideable))
        {
            yield break;
        }
        if ((c.Genome.Species.Mount == MountKind.Air) || Game.BirdBusy || _wouldEat(c))
        {
            yield break;
        }
        // Cualquier parte de su cuerpo apuntada (la pata, el flanco, la
        // cabeza) o, a su lado, mirarla aunque el lomo vaya alto (§7.2.2,
        // dueño obra-v3: montar una alta era difícil). Tímida como el ave: lo
        // de enfrente le gana, salvo que la mires y estés al lado.
        (Vector3, double, bool)? aim = _mountAim(c);
        if (aim is null)
        {
            yield break;
        }
        var (p, r, _) = aim.Value;
        var me = Game.LocalState.Rider.Position;
        double near = me.DistanceTo(p) + 0.05;
        yield return new InteractOffer(key: "compañera", point: p, radius: r, reach: near - r, shyNear: near, label: "E  Montar", name: c.Genome.Species.Name, act: TryMount);
    }

    /// <summary>
    /// «E  Dar baya» a la que miras con comida en la mano (`criaturas.md`
    /// §17.10.11): la E es para ella y el clic para ti.
    /// </summary>
    public IEnumerable<InteractOffer> _foodOffers()
    {
        var held = InHand?.Invoke();
        if (_riding || Game.LocalState.Mounted || (Give is null) || (!FoodClick.Feeds(held, inFight: false)))
        {
            yield break;
        }
        var me = Game.LocalState.Rider.Position;
        foreach (var l in _live.Values)
        {
            // La que no la quiere también la ofrece (al darla dice por qué), salvo
            // que se deje acariciar.
            if (!_wouldEat(l) && (l.Leaving || l.Fade < 0.5 || l.Trust.CanPet || ReferenceEquals(l, _companion) || _moodOf(l) != FoodMood.Refuses || l.Brain.State == BrainStateOfCreatureBrain.Flee))
            {
                continue;
            }
            var sp = l.Body.Spine;
            var (i, gap) = MountPickup.NearestLink(sp.Pos, sp.Radii, me);
            if (gap > TrustRules.FeedReach)
            {
                continue;
            }
            yield return new InteractOffer(key: $"comida:{l.Key}", point: Vector3.Create(sp.Pos[i * 3], sp.Pos[i * 3 + 1], sp.Pos[i * 3 + 2]), radius: sp.Radii[i], reach: TrustRules.FeedReach, label: $"E  Dar {DartString.ToLowerCase(Items.Of(held).Name)}", name: l.Genome.Species.Name, act: () => Give(l.Key)) { Range = TrustRules.FeedReach };
        }
    }

    /// <summary>Le da a esa criatura lo que llevas en la mano (lo gasta quien maneja la comida).</summary>
    public System.Func<string, bool> Give;

    /// <summary>Si ahora mismo se comería lo que llevas en la mano.</summary>
    bool _wouldEat(CreatureControllerLive l)
    {
        var held = InHand?.Invoke();
        if ((Give is null) || l.Leaving || l.Fade < 0.5 || (l.Drive is not null) || _clock < l.EatUntil || (!FoodClick.Feeds(held, inFight: false)))
        {
            return false;
        }
        if (ReferenceEquals(l, _companion))
        {
            return FoodClick.IsDish(held) || _clock - _palFedAt >= BondRules.FoodCooldown;
        }
        var mood = _moodOf(l);
        return (mood == FoodMood.Wants || mood == FoodMood.Curious) && (!l.Trust.Ready) && l.Trust._foodCooldown <= 0.0 && l.Brain.State != BrainStateOfCreatureBrain.Flee;
    }

    /// <summary>Montado con comida en la mano, a quién se la das con el clic.</summary>
    public string FeedsMounted()
    {
        if (!_riding || !FoodClick.Feeds(InHand?.Invoke(), inFight: false))
        {
            return null;
        }
        var me = Game.LocalState.Rider.Position;
        CreatureControllerLive best = null;
        foreach (var l in _live.Values)
        {
            if (!ReferenceEquals(l, _companion) && _lookingAt(l) && _wouldEat(l) && _gapTo(l, me) < TrustRules.FeedReach && (best is null || _gapTo(l, me) < _gapTo(best, me)))
            {
                best = l;
            }
        }
        return best?.Genome.Species.Name ?? Party.Out?.Name ?? "tu criatura";
    }

    /// <summary>
    /// Las esferas del cuerpo que se ve, hueso por hueso, para el gancho: el
    /// cuello, las alas y los cuernos también se agarran.
    /// </summary>
    static IEnumerable<(Vector3, double)> _shownSpheres(CreatureControllerLive l)
    {
        var b = l.Body;
        double size = l.Genome.Size;
        double[] f = b.Frames;
        for (int i = 0; i < b.Joints.Length && i * 12 + 2 < f.Length; i++)
        {
            double r = b.Joints[i].Kind == JointKind.Wing ? System.Math.Max(0.2, 0.16 * b.WingSpan) : System.Math.Max(0.12, 0.14 * size);
            yield return (Vector3.Create(f[i * 12], f[i * 12 + 1], f[i * 12 + 2]), r);
        }
        var up = b.Center.Normalized();
        var head = b.HeadPosition;
        // De la espalda a la cabeza, y lo que lleva encima.
        var neck = b.Spine.Point(1);
        for (int i = 1; i <= 3; i++)
        {
            yield return (neck + (head - neck) * (i / 4.0), b.HeadRadius * 0.9);
        }
        yield return (head + up * (b.HeadRadius * 1.6), b.HeadRadius * 1.3);
        yield return (head + up * (b.HeadRadius * 3.2), b.HeadRadius * 1.5);
    }

    /// <summary>
    /// «E  Acariciar» a la salvaje con 1 ♥ o más a tu lado (§17.10.5),
    /// desde el punto de su cuerpo más cercano a ti.
    /// </summary>
    public IEnumerable<InteractOffer> _petOffers()
    {
        if (_riding || Game.LocalState.Mounted)
        {
            yield break;
        }
        var me = Game.LocalState.Rider.Position;
        foreach (var l in _live.Values)
        {
            if (l.Leaving || l.Fade < 0.5 || (l.Drive is not null))
            {
                continue;
            }
            if (WildRide._wants(l) || _wouldEat(l))
            {
                continue;
            }
            // con 3 corazones, súbete
            bool tame = l.Trust.Ready || _subdued(l);
            if ((!l.Trust.CanPet && !tame) || (l.Brain.State == BrainStateOfCreatureBrain.Flee))
            {
                continue;
            }
            var sp = l.Body.Spine;
            var (i, gap) = MountPickup.NearestLink(sp.Pos, sp.Radii, me);
            if (gap > TrustRules.PetReach + 1L)
            {
                continue;
            }
            yield return new InteractOffer(key: $"acariciar:{l.Key}", point: Vector3.Create(sp.Pos[i * 3], sp.Pos[i * 3 + 1], sp.Pos[i * 3 + 2]), radius: sp.Radii[i], reach: TrustRules.PetReach, label: tame ? "Mantén H  Domar" : "E  Acariciar", name: l.Genome.Species.Name, act: () => !tame && _pet(l));
        }
    }

    /// <summary>
    /// La acaricia (§17.10.5): suma un poco, tu mano se estira y ella
    /// entorna los ojos y acerca la cabeza.
    /// </summary>
    public bool _pet(CreatureControllerLive l)
    {
        if (TrustRules.Pet(l.Trust) <= 0L)
        {
            return false;
        }
        l.PetUntil = _clock + 1.2;
        _introDone();
        var o26_ = l.Body;
        o26_.Pleased = 1.2;
        o26_.DesiredVelocity.SetZero();
        if (OnPet is { } t27_) t27_();
        var s = l.Genome.Species;
        if (Codex.MarkKnown(s.Number))
        {
            _saveNow();
        }
        long h = l.Trust.Hearts;
        return true;
    }

    public FoodMood _moodOf(CreatureControllerLive l)
    {
        return BodyTalk.MoodFor(l.Genome.Species, InHand?.Invoke(), grown: l.Genome.Growth >= 1L);
    }

    /// <summary>
    /// Lo que dice con el cuerpo (§17.10.7): sigue tu comida con la cabeza y las
    /// orejas, o le da la espalda a la que no quiere; con la confianza llena baja el
    /// lomo si se monta, o la cabeza si no.
    /// </summary>
    public void _bodyTalk(CreatureControllerLive l, Vector3 me)
    {
        var b = l.Body;
        var state = l.Brain.State;
        bool awake = state != BrainStateOfCreatureBrain.Flee && state != BrainStateOfCreatureBrain.Sleep && state != BrainStateOfCreatureBrain.Warn && l.Drive is null;
        double dist = b.Center.DistanceTo(me);
        var mood = awake && dist < BodyTalk.Notice && _clock >= l.EatUntil ? _moodOf(l) : FoodMood.None;
        b.EarMood = BodyTalk.Ears(mood);
        var up = me.Normalized();
        if (mood == FoodMood.Refuses)
        {
            // Mira a otro lado: el que ya tenía más a mano.
            var to = me - b.Center;
            to.Sub(up * to.Dot(up));
            var side = up.Cross(to).Normalized();
            b.LookTarget = b.HeadPosition + (side * (side.Dot(b.Forward) < 0 ? -4.0 : 4.0)) - (to.Normalized() * 1.5);
        }
        else if (mood != FoodMood.None)
        {
            b.LookTarget = me + (up * 0.25);
        }
        bool offers = awake && l.Trust.Willing && _gapTo(l, me) < BodyTalk.Offer && b.DesiredVelocity.Length2 < 0.04 && !_riding;
        bool ride = offers && WildRide._wants(l);
        b.Kneel = ride ? 1.0 : 0.0;
        b.Bow = offers && !ride ? 1.0 : 0.0;
        b.FaceTarget = null;
        if (ride && l.Net is null)
        {
            // Te da el flanco, para que el lomo quede a mano.
            var to = me - b.Center;
            to.Sub(up * to.Dot(up));
            if (to.Length2 > 1e-6 && System.Math.Abs(to.Normalized().Dot(b.Forward)) > 0.45)
            {
                var side = up.Cross(to).Normalized();
                b.FaceTarget = b.Center + (side * (side.Dot(b.Forward) < 0 ? -10.0 : 10.0));
            }
        }
        if (offers) b.LookTarget = me + (up * 0.25);
    }

    /// <summary>
    /// Lo que responde a la doma (§17.10.3): asustada se aparta; al ganar
    /// un corazón te mira; acariciada, quieta, con la cabeza hacia tu mano.
    /// </summary>
    public void _respond(CreatureControllerLive l, Vector3 me)
    {
        var up = me.Normalized();
        if (_clock < l.BackOffUntil)
        {
            var away = l.Body.Center - me;
            away.Sub(up * away.Dot(up));
            if (away.Length2 > 1e-6)
            {
                l.Body.DesiredVelocity.SetFrom(away.Normalized() * (1.6 + 0.8 * l.Genome.Size));
            }
            l.Body.LookTarget = me + (up * 1.4);
        }
        else if (_clock < l.PetUntil)
        {
            l.Body.DesiredVelocity.SetZero();
            l.Body.LookTarget = me + (up * 0.9);
        }
        else if (_clock < l.LookUntil)
        {
            // Levanta la cabeza y te mira a la cara.
            l.Body.LookTarget = me + (up * 1.9);
        }
    }

    public void _mount(CreatureControllerLive c)
    {
        var tuning = MountTuning.ForGenome(c.Genome);
        if (tuning is null)
        {
            return;
        }
        // Las que vuelan con jinete despegan y aletean (§20.3).
        Game.SetCreatureMount(tuning, wings: MountTuning.Abilities(c.Genome));
        // 3.ª persona detrás de la grupa y la cola (§7.3.3).
        Game.CreatureCameraSize = MountCamera.SizeFor(c.Body);
        _riding = true;
        c.Body.AccelScale = 6.0;
        c.Brain.State = BrainStateOfCreatureBrain.Follow;
        ResearchTask(c.Genome.Species.Number, CodexTask.Ride);
    }


    public void _dismount()
    {
        // Por el aire (§20.3, §4.3.4): te bajas en el aire y ella baja
        // planeando sola
        // (`_glideDown`); no se la salta al suelo.
        bool flying = (_companion is { } t28_ ? ((bool?)t28_.Body.Airborne) : default(bool?)) ?? false;
        Game.SetCreatureMount(null);
        Game.CreatureCameraSize = 0.0;
        Game.CreatureHeadTop = null;
        Game.CreatureBob = 0.0;
        Game.CreatureSeatShift.SetZero();
        Game.CreatureSeatPitch = 0.0;
        Game.CreatureSeatBank = 0.0;
        _riding = false;
        var c = _companion;
        var o29_ = (c is { } t30_ ? t30_.Body : default(CreatureBody));
        if (o29_ != null)
        {
            o29_.AccelScale = 1.0;
            o29_.Ridden = false;
            o29_.Gliding = false;
            o29_.FlapDrive = -1.0;
            o29_.FaceTarget = null;
        }
        // Se aparta a tu costado (`combate.md` §9.2): si no, el jinete queda
        // dentro de su cuerpo y la cámara no ve nada.
        var world = _world;
        if (flying)
        {
            return;
        }
        if ((c is not null) && (!c.Leaving) && (world is not null))
        {
            var me = Game.LocalState.Rider.Position;
            var up = me.Normalized();
            var f = Game.LocalState.Active.Forward;
            var side = up.Cross(f);
            if (side.Length2 < 1e-6)
            {
                side = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
            }
            side.Normalize();
            c.Body.Teleport(world.GroundPoint(me + (side * MountPickup.Aside(c.Genome.Size))));
        }
    }

    /// <summary>
    /// Cambia de montura sin bajarse (§7.4): guarda la actual y saca la
    /// siguiente montable del grupo que pueda estar aquí, debajo del jugador.
    /// </summary>
    public void _swapMount()
    {
        // Por el aire no se cambia (§20.3, §4.3.4): la otra caería.
        if ((_companion is { } t31_ ? ((bool?)t31_.Body.Airborne) : default(bool?)) ?? false)
        {
            return;
        }
        var cur = _companion;
        var here = _terrainAt(Game.LocalState.Rider.Position);
        long n = Party.Party.Length;
        long start = Party.OutIndex ?? 0;
        for (long k = 1; k <= n; k++)
        {
            long i = D.Mod((start + k), n);
            var c = Party.Party[i];
            var kind = c.Species.Mount;
            if ((kind == MountKind.None) || (kind == MountKind.Air))
            {
                continue;
            }
            if ((!c.CanRide) || D.Identical(c.Genome, (cur is { } t32_ ? t32_.Genome : default(CreatureGenome))))
            {
                continue;
            }
            if (!CompanionParty.CanBeAt(c.Species, here))
            {
                continue;
            }
            _mountInstead(i);
            return;
        }
        _say("No hay otra criatura que se monte aquí");
    }

    /// <summary>
    /// Montado: guarda la actual y monta la [i] del grupo, debajo del
    /// jugador (§7.4).
    /// </summary>
    public void _mountInstead(long i)
    {
        var c = Party.Party[i];
        _sayGoodbye();
        Party.OutIndex = i;
        Party._last = i;
        Party.BirdLast = false;
        var me = Game.LocalState.Rider.Position;
        var spot = _world.GroundPoint(me);
        var g = _world.LocalGround(spot);
        Vector3 pos = c.Species.Aquatic ? spot + (g.Normal * (g.WaterHeight * 0.5)) : spot;
        var o33_ = _makeLive("compañera", c.Genome, pos, reduced: false);
        o33_.Fade = 0.6;
        _companion = o33_;
        _mount(_companion);
    }

    /// <summary>
    /// La compañera de ahora se funde donde está mientras ella misma, rehecha
    /// (creció o cambió de pelaje), ocupa su lugar.
    /// </summary>
    public void _retireCompanion()
    {
        var cur = _companion;
        _companion = null;
        if (cur is null)
        {
            return;
        }
        cur.Leaving = true;
        _live[$"compañera-se-va-{D.ToStringAsFixed(_clock, 3L)}"] = cur;
    }

    public Terrain _terrainAt(Vector3 p)
    {
        var g = _world.LocalGround(p);
        return (g.WaterHeight <= 0L) ? Terrain.Dry : ((g.WaterHeight < 1L) ? Terrain.ShallowWater : Terrain.DeepWater);
    }

    /// <summary>
    /// Da comida a la salvaje más cercana (§6.1): en la mano a &lt; 2 u o
    /// lanzada a &lt; 8 u. Para que el inventario de la fase 3 la llame al usar
    /// una baya, una fruta o un pez. Devuelve si alguna la comió. Con
    /// [item] (el objeto de la mano) las raras piden el suyo (§17.12).
    /// Un plato va solo a la salvaje que miras: es para ella y no para ti.
    /// </summary>
    public bool OfferFood(Food food, string item = null, string to = null)
    {
        var me = Game.LocalState.Rider.Position;
        var wilds = D.Build(new DartList<CreatureControllerLive>(), l34_ =>
        {
            foreach (var l in _live.Values)
            {
                if ((!l.Leaving) && (to is null || l.Key == to) && (to is not null || _lookingAt(l)))
                {
                    l34_.Add(l);
                }
            }
        });
        // La compañera de afuera, si está más cerca (§17.4); montado es la
        // montura y la salvaje va primero (§17.10.4).
        var pal = _companion;
        var mine = Party.Out;
        bool palOut = (food is not null) && (pal is not null) && (mine is not null) && (!pal.Leaving) && (to is null || ReferenceEquals(pal, _live[to]));
        long? pick = FoodClick.Target(D.Build(new DartList<double>(), l35_ =>
        {
            foreach (var l in wilds)
            {
                l35_.Add(_gapTo(l, me));
            }
        }), companionDistance: palOut ? (double?)(pal.Body.Center.DistanceTo(me)) : (double?)(null), riding: _riding);
        CreatureControllerLive best = ((pick is null) || pick.Value < 0) ? (CreatureControllerLive)(null) : (CreatureControllerLive)(wilds[pick.Value]);
        if ((pick == (-1)) && palOut)
        {
            double bond = mine.Bond;
            double gain2 = BondRules.Feed(mine, food, sinceLast: _clock - _palFedAt);
            if (gain2 <= 0L)
            {
                return false;
            }
            _palFedAt = _clock;
            // Montada, también es un bocado para su estamina (§4.2).
            if (_riding)
            {
                Game.MountStamina.Eat();
            }
            _feed(pal, _riding ? null : item, mine.Name, bond, mine.Bond, food == mine.Species.Favorite, "Vínculo");
            _saveNow();
            if (food == mine.Species.Favorite)
            {
                ResearchTask(mine.Species.Number, CodexTask.Favorite);
            }
            return true;
        }
        if (best is null)
        {
            return false;
        }
        var s = best.Genome.Species;
        Taste taste = (item is null) ? ((food == s.Favorite) ? Taste.Loved : Taste.Liked) : TameDiet.Taste(s, item, grown: best.Genome.Growth >= 1L);
        if (taste == Taste.Refused)
        {
            // La rara la huele y no la quiere: no suma ni gasta (§17.12).
            best.Body.LookTarget = me;
            _say($"A {s.Name} no le gusta esa comida", detail: TameDiet.Hint(s));
            return false;
        }
        if (taste == Taste.Small)
        {
            best.Body.LookTarget = me;
            _say($"{s.Name} necesita algo mejor", detail: "Quiere un plato cocinado");
            return false;
        }
        double had = best.Trust.Value;
        double gain = TrustRules.Feed(best.Trust, food ?? s.Favorite, s.Favorite, calmWindow: best.Brain.State == BrainStateOfCreatureBrain.Calm, gives: ((double)(taste switch
        {
            var c37_ when c37_ == Taste.Loved => TrustRules.FavoriteGain,
            var c38_ when c38_ == Taste.Half => TrustRules.HalfGain,
            _ => TrustRules.OtherFoodGain,
        })));
        if (gain <= 0L)
        {
            return false;
        }
        best.Brain.State = BrainStateOfCreatureBrain.Graze;
        bool fav = (item is null) ? taste == Taste.Loved : TameDiet.IsFavorite(s, item);
        bool happy = fav || (taste == Taste.Loved);
        _introDone();
        if (Codex.MarkKnown(s.Number, sawEating: fav) || fav)
        {
            _saveNow();
        }
        _feed(best, item ?? InHand?.Invoke(), s.Name, had, best.Trust.Value, happy, best.Trust.Ready ? (WildRide._wants(best) ? "E  Montar y resistir" : "Mantén H para domarla") : (taste == Taste.Half) ? "Con mejor comida es más rápido" : "Te sigue");
        if (fav)
        {
            ResearchTask(s.Number, CodexTask.Favorite);
        }
        return true;
    }

    public bool _lookingAt(CreatureControllerLive l)
    {
        var d = l.Body.Center - Game.CameraPosition;
        return d.Length2 < 1e-9 || d.Normalized().Dot(Game.CameraLook) > 0.7;
    }

    /// <summary>Lo que ganas con ella, al medio de la pantalla (`ui.md` §12.4).</summary>
    public System.Action<Gift> OnGift;
    void _gift(CreatureGenome g, string title, string detail) => OnGift?.Invoke(new Gift(title, detail, Pal: g));

    /// <summary>Hacia dónde mira el cuerpo de [key] (null si no está).</summary>
    public Vector3 ForwardOf(string key) => _live[key]?.Body.Forward;

    /// <summary>Sonó algo en [at]: las salvajes cerca lo oyen (flecha silbadora).</summary>
    public void HearNoise(Vector3 at)
    {
        foreach (var (key, l) in _live)
        {
            if (key != CreatureLink.CompanionKey && !l.Leaving && l.Body.Center.DistanceTo(at) < CreatureBrain.NoiseRange)
            {
                l.Brain.Hear(at);
            }
        }
    }

    /// <summary>La salvaje que miras a menos de [reach] u, para mandarle a la tuya (null: ninguna).</summary>
    public string WildAimed(double reach)
    {
        string best = null;
        double most = 0.0;
        foreach (var (key, l) in _live)
        {
            var d = l.Body.Center - Game.CameraPosition;
            double far = d.Length;
            if (l.Leaving || far > reach || far < 1e-6)
            {
                continue;
            }
            // Cuánto se sale la mira de su cuerpo, visto desde aquí.
            double dot = d.Dot(Game.CameraLook) / far;
            if (dot > System.Math.Cos(System.Math.Atan(0.8 * l.Genome.Size / far) + 0.05) && dot > most)
            {
                (best, most) = (key, dot);
            }
        }
        return best;
    }

    /// <summary>
    /// X: silbido, la compañera viene corriendo (§7.2) y el ave viene
    /// volando (`mount.md` §15).
    /// </summary>
    public void Whistle()
    {
        if (WildRide.On)
        {
            return;
        }
        var c = _companion;
        // Cayendo, siempre el ave: te atrapa en el aire (`combate.md` §17.10).
        if (c is not null && !c.Leaving && _catchMe(c)) return;
        if ((c is null) || c.Leaving || Game.LocalState.Rider.IsFalling)
        {
            // Sin compañera afuera viene el ave (si es tuya, §7.1).
            Game.CallBird();
            return;
        }
        var me = Game.LocalState.Rider.Position;
        if (c.Body.Center.DistanceTo(me) > 150L)
        {
            c.Body.Teleport(_groundNear(me, 2.0));
            c.Fade = 0.0;
        }
        c.Brain.State = BrainStateOfCreatureBrain.Follow;
        // A pie con una montura de tierra (o nadando con una de agua): viene
        // a recogerte y te monta al llegar (`combate.md` §17.10.5).
        var kind = c.Genome.Species.Mount;
        bool wet = Game.LocalState.Rider.InWater;
        if ((!_riding) && c.Genome.Rideable && (!Game.BirdBusy) && (((kind == MountKind.Land) && (!wet)) || ((kind == MountKind.Water) && wet)))
        {
            _pickupUntil = _clock + PickupTime;
            c.Body.AccelScale = 6.0;
            return;
        }
    }

    /// <summary>La montura que llevas pega: arranca su animación (§9.1).</summary>
    public void MountStrike(MountStrikeKind kind)
    {
        if (_riding && (!WildRide.On))
        {
            _strike = new global::Worldloom.Features.Creatures.Domain.MountStrike(kind);
        }
    }

    /// <summary>Si la compañera que viene a recogerte ya llegó, te monta.</summary>
    public void _pickupTick(Vector3 me)
    {
        if (_pickupUntil < 0L)
        {
            return;
        }
        var c = _companion;
        if (_riding || (c is null) || c.Leaving || _clock > _pickupUntil)
        {
            _pickupUntil = -1.0;
            if (!_riding)
            {
                if (c is { } t41_) t41_.Body.AccelScale = 1.0;
            }
            return;
        }
        if (c.Body.Center.DistanceTo(me) > _mountReach(c))
        {
            return;
        }
        _pickupUntil = -1.0;
        _mount(c);
    }

    /// <summary>
    /// Los lomos de los titanes avanzaron un paso (`colosales.md`
    /// §12.6.4): cada criatura parada en uno va con él, con el movimiento
    /// del lomo en SU punto. Antes la compañera recibía el paso del viajero,
    /// y solo si él iba encima: al girar el titán resbalaba, y sin él se
    /// quedaba atrás y temblaba. Montada ya va con el jinete.
    /// </summary>
    /// <summary>
    /// Algo llevó al jinete [delta] (un titán, la balsa): la montada va con él.
    /// Sin esto el cuerpo quedaba atrás y corría a alcanzarlo sin parar
    /// (`colosales.md` §12.6.10).
    /// </summary>
    bool _carriedNow;

    void _carried(Vector3 delta)
    {
        _carriedNow = true;
        if (_riding && (_companion is { Leaving: false } c))
        {
            c.Body.Carry(delta);
        }
    }

    public void _decksMoved(System.Func<Vector3, double, Vector3> motion)
    {
        bool withMe = _carriedNow;
        _carriedNow = false;
        foreach (var l in _live.Values)
        {
            if (!l.Leaving || (l.Parting is not null)) _withDeck(l, motion, l.Genome.Size * 2L + 1L);
        }
        // La tuya no está entre las de arriba: el titán la dejaba atrás (§12.6.11).
        // En el aire va con el lomo mientras tú vayas en él.
        if (_companion is { } c && !_riding && (!c.Leaving || c.Parting is not null))
        {
            _withDeck(c, motion, (withMe && c.Body.Airborne) ? 30.0 : c.Genome.Size * 2L + 1L);
        }
    }

    void _withDeck(CreatureControllerLive l, System.Func<Vector3, double, Vector3> motion, double above)
    {
        var m = motion(l.Body.Center, above);
        if ((m is null) || m.Length2 <= 1e-12)
        {
            return;
        }
        // Cada punto con el movimiento del lomo en él: también gira.
        l.Body.CarryEach((Vector3 p) => motion(p, 1e9) ?? m);
        // Y los lugares a los que va (§12.6.11): quietos en el mundo, caminaba hacia
        // donde el lomo ya no estaba.
        void With(Vector3 at) { if (at is not null) at.Add(motion(at, 1e9) ?? m); }
        With(l.ArriveAt);
        With(l.Route._goalAt);
        if (l.Route.Path is { } path) foreach (var at in path) With(at);
        if (!D.Identical(l, _companion)) { With(l.Brain.Home); With(l.Brain._goal); }
    }

    /// <summary>
    /// Sale una sola vez, apenas carga (`criaturas.md` §7.1.1). Si ya hay
    /// una afuera (venía de otro mundo o de la partida anterior) o el
    /// jugador ya sacó o guardó algo, se olvida: antes esperaba y, al
    /// guardar la de afuera, la guardada «salía sola» (dueño, obra-v3).
    /// </summary>
    public void _restoreOut()
    {
        long? i = _pendingOut;
        if (i is null)
        {
            return;
        }
        _pendingOut = null;
        if (_companion is not null)
        {
            return;
        }
        if (i.Value >= Party.Party.Length || _riding || Game.BirdBusy)
        {
            return;
        }
        var c = Party.Party[i.Value];
        Party.Choose(i.Value, Terrain.ShallowWater);
        _spawnCompanion(c);
    }

    // ── Cuadro ──────────────────────────────────────────────────────────
    public void _frame(double dt)
    {
        long? seed = Game.PlanetSeed;
        if (seed is null)
        {
            return;
        }
        if (_seed != seed.Value)
        {
            _load(seed.Value);
        }
        _clock += dt;
        _stepFeeding(dt);
        if (_dueOnLoad.IsNotEmpty && _clock >= _dueAt)
        {
            var due = _dueOnLoad;
            _dueOnLoad = new DartList<(long Points, ResearchReward Reward)>();
            Research.Value++;
            _saveNow();
            foreach ((long Points, ResearchReward Reward) m in due)
            {
                if (OnMilestone is { } t42_) t42_(m);
            }
        }
        // Lo que la montada cambia de la estamina (§4.2): su vida y su silla.
        var ridden = Party.Out;
        if (ridden is not null)
        {
            var b = CompanionBoosts.Of(ridden);
            Game.CreatureStaminaGear = new StaminaGear(max: b.Stamina, cost: b.SprintCost, regen: b.StaminaRegen);
            Game.CreatureAirGear = new StaminaGear(max: b.Stamina, cost: b.SprintCost * MountTuning.AirCost(ridden.Species), regen: b.StaminaRegen);
            // El resto del equipo de la montada (`fauna_por_planeta.md` §5).
            var o43_ = Game;
            o43_.CreatureGlideScale = b.GlideSink;
            o43_.CreatureSwimScale = b.SwimSpeed;
            o43_.CreatureFlies = GearBody.Of(ridden.Species).Flies;
        }
        if (((((string Detail, string Line)?)(object)Hud.Value) is not null) && _clock > _hudUntil)
        {
            Hud.Value = null;
        }
        if (((bool)(object)TameIntro.Value) && _clock > _introUntil)
        {
            TameIntro.Value = false;
        }
        if (_clock >= _dietAt) { _dietAt = _clock + 0.1; Diet.Value = DietHint.Find(this); }
        EquippedNow.Value = _equippedNow();
        _restoreOut();
        // Una sola afuera (`combate.md` §7.1): con una compañera afuera el
        // ave se va a descansar.
        var @out = _companion;
        if ((@out is not null) && (!@out.Leaving))
        {
            Game.RestBird();
        }
        var me = Game.LocalState.Rider.Position;
        var cam = Game.CameraPosition;
        double night = _nightness(D.R(Game.Hour.Value));
        _nightNow = night;
        DayPhase phase = (night > 0.75) ? DayPhase.Night : ((night > 0.25) ? DayPhase.Dusk : DayPhase.Day);
        // Población: se recalcula cada 2 s (no cada cuadro).
        SubLaps.Start();
        _popAcc += dt;
        bool repopulated = false;
        if (_popAcc > 2L)
        {
            _popAcc = 0.0;
            _book.Rest(2.0, (string k) => _live.ContainsKey(k) || (WildRide.Key == k));
            if (MirrorWilds)
            {
                this._dropStaleNet();
            }
            else
            {
                var sw = new DartStopwatch();
                sw.Start();
                _updatePopulation(me, phase);
                WorstPopulationUs = System.Math.Max(WorstPopulationUs, sw.ElapsedMicroseconds);
                repopulated = true;
            }
        }
        // En el cuadro del repoblado no se arma ninguna: sumadas daban
        // 12–21 ms en un cuadro tras un salto (`criaturas.md` §10).
        SubLaps.Mark("criaturas:poblar");
        if (!repopulated)
        {
            _drainSpawns(cam);
        }
        SubLaps.Mark("criaturas:armar");
        var sighting = _sighting();
        // La cara del jugador: lo que miran los ojos (una vez por cuadro).
        var o44_ = _gazeAt;
        o44_.SetFrom(me);
        o44_.Normalize();
        o44_.Scale(0.12);
        o44_.Add(me);
        _selectDrawn(cam);
        SubLaps.Mark("criaturas:elegir");
        foreach (var l in _live.Values)
        {
            _tickLive(l, dt, cam, me, sighting, night);
        }
        SubLaps.Mark("criaturas:salvajes");
        var comp = _companion;
        if (comp is not null)
        {
            _tickLive(comp, dt, cam, me, sighting, night);
        }
        _pickupTick(me);
        foreach (var r in _remoteCompanions.Values)
        {
            _tickLive(r, dt, cam, me, sighting, night);
        }
        _remoteCompanions.RemoveWhere((long _1, CreatureControllerLive l) =>
        {
            if (l.Leaving && l.Fade <= 0L)
            {
                if (l.Model is { } t45_) t45_.Dispose();
                return true;
            }
            return false;
        });
        _live.RemoveWhere((string _1, CreatureControllerLive l) =>
        {
            if (l.Leaving && l.Fade <= 0L)
            {
                if (l.Model is { } t46_) t46_.Dispose();
                return true;
            }
            return false;
        });
        if (_riding && ((_companion is null) || _companion.Leaving))
        {
            _dismount();
        }
        WildRide._frame();
        this._tameNet(dt);
        if ((_companion is not null) && _companion.Leaving && _companion.Fade <= 0L)
        {
            if (_companion.Model is { } t47_) t47_.Dispose();
            _companion = null;
        }
        // Para darle un plato (`pesca_y_cocina.md` §6.5).
        var pal = _companion;
        bool palOut = (pal is not null) && (!pal.Leaving) && (!_riding);
        Game.CompanionAt = palOut ? (Vector3)(pal.Body.Center) : (Vector3)(null);
        Game.CompanionName = (Party.Out is { } t48_ ? t48_.Name : default(string));
        SubLaps.Mark("criaturas:propias");
        _tickBond(dt, me);
        _eggFrame(dt, me);
        _bubbleFrame(dt);
        _hostileFrame(dt, me, night);
        SubLaps.Mark("criaturas:resto");
    }

    // ── Marca de las que te pueden atacar (§5.2.3) ─────────────────────
    public void _hostileFrame(double dt, Vector3 me, double night)
    {
        if (_hostileView.Root.Parent is null)
        {
            Game.Scene.Add(_hostileView.Root);
        }
        DartList<(double Alpha, Vector3 Head, double Size, Vector3 Up)> marks = new DartList<(double Alpha, Vector3 Head, double Size, Vector3 Up)>();
        DartList<double> order = new DartList<double>();
        foreach (var l in _live.Values)
        {
            var g = l.Genome;
            double d = l.Body.Center.DistanceTo(me);
            bool can = (!l.Leaving) && (l.Drive is null) && l.Fade >= 1L && _clock >= l.CalmUntil && HostileMark.CanAttack(territorial: g.Temperament == Temperament.Territorial, nocturnal: g.Species.Active == ActiveTime.Night, night: night);
            l.Hostile = HostileMark.Step(l.Hostile, HostileMark.Target(canAttack: can, distance: d, noticed: l.Brain.State == BrainStateOfCreatureBrain.Warn), dt);
            if (l.Hostile < 0.01 || (l.Model is null))
            {
                continue;
            }
            var head = l.Body.HeadPosition;
            // Las más cercanas primero.
            long i = 0;
            while (i < order.Length && order[i] < d)
            {
                i++;
            }
            order.Insert(i, d);
            marks.Insert(i, (Alpha: l.Hostile, Head: head + (head.Normalized() * l.Body.HeadRadius), Size: g.Size, Up: head.Normalized()));
        }
        _hostileView.Update(dt, marks);
    }

    /// <summary>
    /// Montado en una criatura y bajo el agua: te envuelve la burbuja (el
    /// oxígeno no baja: lo decide Pesca con `onCreature`).
    /// </summary>
    public void _bubbleFrame(double dt)
    {
        var c = _companion;
        var rider = Game.LocalState.Rider;
        bool on = _riding && (c is not null) && (!c.Leaving) && rider.IsDiving;
        if ((!on) && (!Bubble.Visible))
        {
            return;
        }
        if (c is not null)
        {
            var (at, r) = AirBubble.Enclose(c.Body.Spine.Pos, c.Body.Spine.Radii, rider.Position);
            Bubble.Step(dt, on: on, wantCenter: at, wantRadius: r);
        }
        else
        {
            Bubble.Step(dt, on: false, wantCenter: Bubble.Center, wantRadius: Bubble.Radius);
        }
        _bubbleView.Update(dt, Bubble);
    }

    /// <summary>Presupuesto de dibujo (§10): ≤ 30 draws, sombra solo cerca.</summary>
    public void _selectDrawn(Vector3 cam)
    {
        _lodItems.Clear();
        void add(CreatureControllerLive l, bool priority)
        {
            l.Distance = l.Body.Center.DistanceTo(cam);
            var c = l.Lod;
            c.Distance = l.Distance;
            c.Priority = priority;
            c.Cost = (l.Model is { } t49_ ? ((long?)t49_.DrawCost) : default(long?)) ?? ((l.Genome.Palette.Glow is not null) ? 2L : 1L);
            c.ShownNow = (l.Model is not null) && l.Fade > 0L;
            if (l.Leaving && (l.Parting is null))
            {
                // Se está yendo: cuenta si todavía se ve, pero no vuelve.
                c.Priority = false;
                c.Distance = DartDouble.Infinity;
            }
            _lodItems.Add(c);
        }
        foreach (var l in _live.Values)
        {
            add(l, l.Drive is not null);
        }
        foreach (var l in _remoteCompanions.Values)
        {
            add(l, false);
        }
        var comp = _companion;
        if (comp is not null)
        {
            add(comp, true);
        }
        CreatureLod.Select(_lodItems);
    }

    public void _load(long seed)
    {
        foreach (var l in _live.Values)
        {
            if (l.Model is { } t50_) t50_.Dispose();
        }
        _live.Clear();
        _book.Clear();
        _claims.Clear();
        foreach (var l in _lent.Values)
        {
            if (l.Model is { } t51_) t51_.Dispose();
        }
        _lent.Clear();
        _spawnQueue.Clear();
        // La de afuera era del mundo de antes: no pasa a este (§7.1.1).
        var old = _companion;
        WildRide._cancel();
        _live.Clear();
        // la que aguantabas volvió a las salvajes
        if (old is not null)
        {
            if (_riding)
            {
                _dismount();
            }
            if (old.Model is { } t52_) t52_.Dispose();
            _companion = null;
        }
        _seed = seed;
        _world = new FlightCreatureWorld(Game.FlightWorld);
        _population = new WildPopulation(new SpawnTable(seed));
        _starter = null;
        _starterDone = false;
        var (c, p, t) = _store.Load(seed);
        c.Backfill();
        Codex = c;
        // Lo que una partida de antes ya ganó (`codice_v2.md` §2).
        _dueOnLoad = Codex.ClaimDue();
        _dueAt = _clock + 4L;
        // La que estaba afuera al guardar vuelve a salir junto a ti (§7.1.1)
        // en cuanto haya dónde.
        _pendingOut = p.OutIndex;
        p.OutIndex = null;
        Party = p;
        var o53_ = _tamed;
        o53_.Clear();
        o53_.AddAll(t);
        // `--prueba` (`guia.md` §6): una criatura domada, en memoria.
        if (TestMode.On && Party.Party.IsEmpty)
        {
            var sp = TestKit.CompanionSpecies();
            Codex.MarkBonded(sp.Number);
            Party.Add(new Companion(genome: CreatureGenome.Create(sp, TestKit.CompanionSeed), name: sp.Name, bond: BondRules.Yielded));
        }
        var e = _store.LoadEggs(seed);
        try
        {
            Eggs = (e is null) ? new EggState() : EggState.FromJson(e);
        }
        catch (System.Exception _)
        {
            Eggs = new EggState();
        }
        _nests = new DartList<EggNest>();
        _nestGround.Clear();
        if (_nestView.Root.Parent is null)
        {
            Game.Scene.Add(_nestView.Root);
        }
    }

    public void _saveNow()
    {
        if (TestMode.On)
        {
            return;
        }
        // `--prueba` no guarda.
        long? s = _seed;
        if (s is not null)
        {
            _store.Save(s.Value, Codex, Party, _tamed, eggs: Eggs.ToJson());
        }
    }

    public void _updatePopulation(Vector3 me, DayPhase phase)
    {
        var pop = _population;
        var world = _world;
        if (!_starterDone)
        {
            var start = Game.StartPoint;
            if (start is not null)
            {
                _starterDone = true;
                pop.Table.Start = start;
                _starter = pop.Table.StarterMount(start, world.HabitatAt, cultureAt: world.CultureAt);
            }
        }
        var (added, leaving) = pop.Update(D.Build(new DartList<Vector3>(), l54_ =>
        {
            l54_.Add(me);
            l54_.AddAll(Others.Values);
        }), Game.WorldTime, phase, world.HabitatAt, cultureAt: world.CultureAt, starter: _starter);
        // Las que ya no tocan se van; la que alguien se está ganando, no: ni
        // por la hora ni por el cambio de grupo (`criaturas.md` §17.2).
        foreach (var l in _live.Values)
        {
            long? id = l.PlanId;
            if ((id is null) || (l.Drive is not null) || pop.Active.ContainsKey(id.Value))
            {
                continue;
            }
            if (!_wooed(l, me))
            {
                l.Leaving = true;
            }
        }
        if (leaving.IsNotEmpty)
        {
            var gone = leaving.ToSet();
            _spawnQueue.RemoveWhere(((CreatureGenome Genome, string Key, long PlanId, Vector3 Spot) q) => gone.Contains(q.PlanId));
        }
        foreach (var plan in added)
        {
            // Una bestia los espantó (`mazmorras_v2.md` §12.2).
            if (Missing?.Invoke(plan.Position) ?? false) continue;
            long n = (plan.Species.Plan == BodyPlan.Fish) ? System.Math.Min(plan.GroupSize, 8L) : System.Math.Min(plan.GroupSize, 3L);
            for (long i = 0; i < n; i++)
            {
                var key = $"{plan.Id}:{i}";
                if (_tamed.Contains(key) || _live.ContainsKey(key))
                {
                    continue;
                }
                if (_lent.ContainsKey(key) || (WildRide.Key == key))
                {
                    continue;
                }
                if (_spawnQueue.Any(((CreatureGenome Genome, string Key, long PlanId, Vector3 Spot) q) => q.Key == key))
                {
                    continue;
                }
                var genome = CreatureGenome.Create(plan.Species, plan.Seed + i * 7919);
                var spot = _spawnSpot(plan, i, genome);
                if (spot is null)
                {
                    continue;
                }
                _spawnQueue.Add((Genome: genome, Key: key, PlanId: plan.Id, Spot: spot));
            }
        }
    }

    public void _drainSpawns(Vector3 cam)
    {
        if (_spawnQueue.IsEmpty)
        {
            return;
        }
        var sw = new DartStopwatch();
        sw.Start();
        long made = 0;
        while (_spawnQueue.IsNotEmpty && ((made == 0) || sw.ElapsedMicroseconds < SpawnBudgetMs * 1000L))
        {
            (CreatureGenome Genome, string Key, long PlanId, Vector3 Spot) q = _spawnQueue.RemoveAt(0L);
            if (_tamed.Contains(q.Key) || _live.ContainsKey(q.Key))
            {
                continue;
            }
            if (_lent.ContainsKey(q.Key) || (WildRide.Key == q.Key))
            {
                continue;
            }
            var one = new DartStopwatch();
            one.Start();
            _live[q.Key] = _makeLive(q.Key, q.Genome, q.Spot, reduced: q.Spot.DistanceTo(cam) > LodB, planId: q.PlanId);
            WorstSpawnUs = System.Math.Max(WorstSpawnUs, one.ElapsedMicroseconds);
            made++;
        }
    }

    /// <summary>Más parada que 50° es pared: ni nacen ni pasean ahí.</summary>
    const double WallCos = 0.64;

    public Vector3 _spawnSpot(SpawnPlan plan, long i, CreatureGenome g)
    {
        var world = _world;
        var r = new DartRandom(plan.Seed + i);
        var @base = world.GroundPoint(plan.Position);
        var up = @base.Normalized();
        var t = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (t.Length2 < 1e-6)
        {
            t = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        t.Normalize();
        var b = up.Cross(t);
        b.Normalize();
        double spread = 1.5 + g.Size * 2L;
        var p = @base + (t * ((r.NextDouble() * 2L - 1L) * spread)) + (b * ((r.NextDouble() * 2L - 1L) * spread));
        var ground = world.GroundPoint(p);
        var lg = world.LocalGround(ground);
        bool aquatic = g.Species.Aquatic;
        if ((aquatic != (lg.WaterHeight > 0L)) && (g.Species.Mount != MountKind.Amphibious))
        {
            return null;
        }
        if (aquatic)
        {
            return ground + (lg.Normal * (lg.WaterHeight * 0.5));
        }
        // En una pared no nace nadie (`fauna_por_planeta.md` §8.11).
        if (lg.Normal.Dot(up) < WallCos)
        {
            return null;
        }
        // Nunca frente a la cara del jugador (§5.1).
        if (ground.DistanceTo(Game.LocalState.Rider.Position) < 30L)
        {
            return null;
        }
        return ground;
    }

    /// <summary>
    /// Lo que evita al pasear (§18.2): el agua las de tierra, la tierra
    /// las acuáticas; las anfibias, nada.
    /// </summary>
    public System.Func<Vector3, bool> _avoidFor(SpeciesDef s)
    {
        var w = _world.World;
        if (s.Mount == MountKind.Amphibious)
        {
            return null;
        }
        bool swims = s.Aquatic || (s.Mount == MountKind.Water);
        return swims ? (System.Func<Vector3, bool>)((Vector3 p) => !w.IsWater(p.Normalized())) : (System.Func<Vector3, bool>)((Vector3 p) => w.IsWater(p.Normalized()) || _world.LocalGround(p).Normal.Dot(p.Normalized()) < WallCos);
    }

    public CreatureControllerLive _makeLive(string key, CreatureGenome genome, Vector3 spot, bool reduced, long? planId = default, Vector3 heading = null)
    {
        var world = _world;
        var ground = world.LocalGround(spot);
        var up = ground.Normal;
        heading ??= up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (heading.Length2 < 1e-6)
        {
            heading = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        var body = new CreatureBody(genome, position: spot, heading: heading, ground: ground, reduced: reduced);
        body.FootQuery = world.GroundPoint;
        // El cuerpo refresca su suelo solo, adelantado y más seguido si
        // corre (§4.7.1).
        body.GroundSource = (Vector3 p, double reach) => world.LocalGround(p, reach: reach);
        var brain = new CreatureBrain(temperament: genome.Temperament, active: genome.Species.Active, home: spot.Clone(), size: genome.Size, seed: genome.Seed, up: spot.Normalized());
        brain.Avoid = _avoidFor(genome.Species);
        // La compañera nadadora sube a tu altura (§18.1).
        body.SurfaceSwim = key == CreatureLink.CompanionKey;
        var live = new CreatureControllerLive(key: key, genome: genome, body: body, brain: brain, reduced: reduced, planId: planId, trust: ((key == CreatureLink.CompanionKey) || DartString.StartsWith(key, "r:")) ? new TrustState() : _book.Of(key));
        // Cada una piensa y mira el suelo en un cuadro distinto (sin picos).
        double phase = (double)(genome.Seed & 1023) / 1024;
        live.BrainAcc = phase * 0.1;
        live.GroundAcc = phase * 0.1;
        long glow = genome.Palette.Glow ?? genome.Palette.Marks;
        // Del genoma, no del número: las especies por planeta
        // (`fauna_por_planeta.md` §6) no están en el Códice fijo.
        CreatureMeshData.OfAsync(genome, reduced).Then((CreatureMeshData data) =>
        {
            if (live.Leaving && live.Fade <= 0L)
            {
                return;
            }
            var model = new CreatureModel(data, crowd: CreatureCrowd.Of(Game.Scene), glowColor: Worldloom.Features.Creatures.Data.CreatureMesh.GrownGlow(genome, Vector3.Create((double)((D.Shr(glow, 16)) & 255) / 255, (double)((D.Shr(glow, 8)) & 255) / 255, (double)(glow & 255) / 255)));
            live.Model = model;
            Game.Scene.Add(model.Root);
        });
        return live;
    }

    public PlayerSighting _sighting()
    {
        var s = Game.LocalState;
        var a = s.Active;
        double speed = System.Math.Abs(a.Speed);
        PlayerMotion motion = default;
        if (s.Mounted && (!a.IsGrounded))
        {
            double alt = a.Position.Length - Game.FlightWorld.SurfaceRadius(a.Up);
            motion = (alt < 20L) ? PlayerMotion.FlyingLow : PlayerMotion.Still;
        }
        else if ((!s.Mounted) && (a.IsDiving || a.IsGrounded && a.InWater))
        {
            // Nadando (§6.1.1): en el agua no hay agacharse (la C bucea), así
            // que nadar despacio es acercarse con calma; rápido, caminar (no
            // suma ni asusta). Bucear ya no cuenta como saltar.
            motion = TrustRules.SwimMotion(speed, diving: a.IsDiving);
        }
        else if (!a.IsGrounded)
        {
            motion = PlayerMotion.Running;
            // saltando o cayendo: brusco
        }
        else if (speed < 0.3)
        {
            motion = PlayerMotion.Still;
        }
        else if (Game.Crouch.Crouched)
        {
            // Agachado con la C (`primera_persona.md` §10).
            motion = PlayerMotion.Crouched;
        }
        else if (speed < 3.5)
        {
            motion = PlayerMotion.Walking;
        }
        else
        {
            motion = PlayerMotion.Running;
        }
        // Agachado en el pasto alto o un arbusto: no te ven (§5.2.1).
        var seenAt = s.Rider.Position.Clone();
        if (Game.Stroll is not null)
        {
            // En el menú principal no estás: ni te huyen ni te atacan
            // (`menu_principal.md` §3).
            seenAt.Scale(1.05);
        }
        return new PlayerSighting(position: seenAt, motion: motion, hidden: (!s.Mounted) && Game.HiddenInCover);
    }

    public void _tickLive(CreatureControllerLive l, double dt, Vector3 cam, Vector3 me, PlayerSighting sighting, double night)
    {
        var world = _world;
        var center = l.Body.Center;
        double dist = l.Distance;
        bool isCompanion = D.Identical(l, _companion);
        // Anfitrión: la que está cerca de un invitado se mueve de verdad
        // aunque tú estés lejos (él ve lo que simulas tú).
        double guest = DartDouble.Infinity;
        if ((!MirrorWilds) && (!isCompanion))
        {
            foreach (var p in Others.Values)
            {
                guest = System.Math.Min(guest, center.DistanceTo(p));
            }
        }
        double hz = (guest < GuestReach) ? System.Math.Max(l.Lod.Hz, 30.0) : l.Lod.Hz;
        // Choca con lo sólido solo cerca (§4.7.2), y no saltando trabada.
        l.Body.Solids = (hz >= 30L && (!l.Unstuck.Hopping)) ? (System.Func<Vector3, double, Vector3>)(_solidPush) : (System.Func<Vector3, double, Vector3>)(null);
        // Fundido de aparición, salida y presupuesto (§4.8): nada aparece ni
        // se va de golpe.
        // La que se despide se funde con la distancia (§7.1.1).
        double target = ((l.Leaving && (l.Parting is null)) || (l.Model is null) || (!l.Lod.Draw)) ? 0.0 : l.Parting?.Shown ?? 1.0;
        l.Fade = (target > l.Fade) ? System.Math.Min(target, l.Fade + (dt / FadeTime)) : System.Math.Max(target, l.Fade - (dt / FadeTime));
        // El suelo lo refresca el cuerpo al dar el paso (§4.7.1); congelada
        // (sin pasos), cada 2 s. Pies y estela, a 10 Hz.
        l.GroundAcc += dt;
        if (l.GroundAcc >= ((hz > 0L) ? 0.1 : 2.0))
        {
            l.GroundAcc = 0.0;
            if (hz <= 0L || (l.Body.GroundSource is null))
            {
                l.Body.Ground.SetFrom(world.LocalGround(center, reach: l.Body.GroundReach));
            }
            // Quieta, sus patas no dan pasos: que sigan pegadas al suelo real.
            if (l.Distance < LodA && l.Body.Speed < 0.2)
            {
                l.Body.SettleFeet();
            }
            _waterTouch(l, dist);
        }
        // Los ojos siguen al jugador si está cerca y no huye de él (§4.5.3).
        l.Body.GazeTarget = (dist < GazeReach && (l.Brain.State != BrainStateOfCreatureBrain.Flee)) ? (Vector3)(_gazeAt) : (Vector3)(null);
        // Cerebro a 10 Hz (lejos, a 1 Hz).
        double brainHz = isCompanion ? 10.0 : CreatureLod.BrainHz(System.Math.Min(dist, guest));
        l.BrainAcc += dt;
        if (isCompanion || l.Drive is not null)
        {
            // Ya es tuya, o pelea: no ofrece nada (§17.10.7).
            (l.Body.Kneel, l.Body.Bow, l.Body.EarMood) = (0.0, 0.0, 0.0);
        }
        if (l.Hold)
        {
            var o55_ = l.Body;
            o55_.GazeTarget = null;
            o55_.Gesture = l.Pose ?? BodyGesture.Stand;
            o55_.LookTarget = l.Look;
            o55_.DesiredVelocity.SetFrom(l.Body.Forward * l.Walk);
        }
        else if (l.Parting is not null)
        {
            _partTick(l, dt);
        }
        else if (D.Identical(l, _joining))
        {
            // Recibe tu mano: su cerebro no decide nada, o la cabeza iba y venía.
            l.BrainAcc = 0.0;
            l.Brain.State = BrainStateOfCreatureBrain.Calm;
            var o58_ = l.Body;
            o58_.DesiredVelocity.SetZero();
            o58_.Gesture = BodyGesture.Stand;
            (o58_.Kneel, o58_.Bow, o58_.EarMood) = (0.0, 1.0, 0.0);
            o58_.LookTarget = me;
        }
        else if (l.Drive is not null)
        {
            this._applyDrive(l);
        }
        else if (_airCallStep(l, dt))
        {
        }
        else if (l.Body.Airborne && (!(isCompanion && (_riding || CompanionFlight.Flies(l.Genome.Species)))))
        {
            // La tuya que vuela sola sigue con su cerebro (§17.13.1): si no,
            // bajaba planeando apenas despegaba. Montada la lleva el jinete; si
            // te bajaste en el aire (volando o planeando), baja planeando
            // (§20.3, §4.3.4).
            _glideDown(l);
        }
        else if (l.Net is not null)
        {
            this._applyNet(l, me);
            // La confianza es tuya: la llevas aquí aunque la mueva el anfitrión.
            if ((!l.Remote) && l.BrainAcc >= (1L / brainHz))
            {
                double bdt = l.BrainAcc;
                l.BrainAcc = 0.0;
                if (_wooTick(l, sighting, me, dist, bdt) != TrustReaction.None)
                {
                    this._tellTame(l, TameMode.Scare);
                }
                _bodyTalk(l, me);
                _codexTick(l, cam, me, bdt);
            }
        }
        else if (l.BrainAcc >= (1L / brainHz))
        {
            double bdt = l.BrainAcc;
            l.BrainAcc = 0.0;
            if (isCompanion)
            {
                _companionBrain(l, me, bdt);
            }
            else
            {
                _wooTick(l, sighting, me, dist, bdt);
                // Le diste de comer: te sigue (§17.2); o al invitado que lo hizo.
                var o56_ = l.Brain;
                bool comes = BodyTalk.Comes(_moodOf(l), dist, sighting.Motion, o56_.State);
                o56_.Trail = (l.Trust.Following || comes) ? me : Others.GetN(_claims.Leader(l.Key, _clock));
                o56_.Closer = BodyTalk.Gap(l.Genome.Size, l.Trust.Hearts, l.Genome.Temperament == Temperament.Shy);
                o56_.Trusting = l.Trust.Ready;
                // La acuática que confía sube cerca de la superficie, a tu
                // alcance (§6.1.1); si no, sigue a media agua.
                l.Body.SurfaceSwim = (l.Brain.Trail is not null) || l.Trust.Ready;
                bool wasWarn = l.Brain.State == BrainStateOfCreatureBrain.Warn;
                l.Brain.Decide(bdt, center, l.Body.Forward, DartList<PlayerSighting>.Of(new PlayerSighting[] { _seenBy(l, sighting, night) }), nightness: night, calmWindow: _clock < l.CalmUntil, peaceful: NoFights);
                if ((!wasWarn) && (l.Brain.State == BrainStateOfCreatureBrain.Warn))
                {
                    if (OnWarn is { } t57_) t57_(l.Key);
                }
                l.Body.DesiredVelocity.SetFrom(l.Brain.DesiredVelocity);
                l.Body.LookTarget = l.Brain.LookAt;
                _bodyTalk(l, me);
                _respond(l, me);
                l.Body.Gesture = ((BodyGesture)(l.Brain.State switch
                {
                    var c58_ when c58_ == BrainStateOfCreatureBrain.Sleep => BodyGesture.Sleep,
                    var c59_ when c59_ == BrainStateOfCreatureBrain.Warn => BodyGesture.Stand,
                    _ => l.Brain.Eating ? BodyGesture.Eat : BodyGesture.Stand,
                }));
                _feedPose(l);
                _codexTick(l, cam, me, bdt);
            }
        }
        // Montada: sigue al jinete en cada cuadro (no a 10 Hz).
        if (isCompanion && _riding && (l.Drive is null))
        {
            if (_strike is { } t61_) t61_.Step(dt);
            if ((_strike is { } t62_ ? ((bool?)t62_.Done) : default(bool?)) ?? false)
            {
                _strike = null;
            }
            _carry(l);
        }
        // Cuerpo a paso fijo: 60 Hz cerca, 30 y 15 Hz más lejos; fuera de lo
        // que se dibuja, quieto (§4.8 y §10).
        var model = l.Model;
        // (StepClock: las lejanas dan el paso en cuadros distintos.)
        long steps = l.Clock.Advance(dt, hz);
        double step = (hz > 0L) ? 1L / hz : 0.0;
        for (long i = 0; i < steps; i++)
        {
            l.Body.Step(step);
        }
        double alpha = l.Clock.Alpha;
        if (model is not null)
        {
            // Solo en 3.ª persona: en 1.ª la cámara es los ojos del viajero y
            // la criatura de al lado tiene que verse siempre (para montarla).
            // Montada, la cámara va sobre ella a propósito: nunca se oculta.
            l.CameraInside = Game.FirstPersonAmount < 0.5 && (!(isCompanion && _riding)) && _cameraInside(l, Game.CameraPosition);
            bool visible = l.Fade > 0L && (!l.CameraInside);
            model.Root.Visible = visible;
            // Relleno frío del agua (`fauna_por_planeta.md` §6.2), suave.
            // Sin muestrear el suelo: las acuáticas viven en el agua y las de
            // patas dicen si nadan.
            bool wetNow = l.Body.Genome.Species.Aquatic || l.Body.Swimming;
            l.Wet += ((wetNow ? 1.0 : 0.0) - l.Wet) * System.Math.Min((double)1L, dt * 2L);
            if (visible)
            {
                // La que solo nada lleva casi todo el cuerpo afuera: menos.
                model.WetFill(l.Wet, Game.Daylight * (l.Body.Genome.Species.Aquatic ? 1.0 : 0.3));
            }
            // El destello de un golpe se apaga con fundido (§4.6.1).
            if (l.FlashLeft > 0L)
            {
                l.FlashLeft = System.Math.Max(0.0, l.FlashLeft - dt);
                double k = l.FlashLeft / l.FlashTime;
                // Un tinte (§18.10), no un recorte blanco: ~30 % hacia blanco
                // cálido; el fuerte, ~35 % hacia rojo. El golpe lo venden el
                // retroceso y las chispas.
                if (l.FlashWarm)
                {
                    model.Flash(k * k, 0.35, 0.1, 0.06);
                }
                else
                {
                    model.Flash(k * k, 0.3, 0.26, 0.2);
                }
            }
            // Las de 30 Hz o menos (> 30 u) se posan solo en el cuadro en que
            // dan su paso, sin interpolar: la mitad o la cuarta parte del costo
            // de mover sus articulaciones (§10). Las que aparecen o se van, la
            // compañera y la que da saltitos, en cada cuadro.
            // Las que corren también (si no, huyendo saltaban, §5.2.4).
            bool everyFrame = hz > 30L || l.Fade < 1L || l.Hop > 0L || isCompanion || (!l.Posed) || l.Stale || l.Body.Velocity.Length2 > 4L;
            if (visible && (everyFrame || steps > 0))
            {
                if (!everyFrame)
                {
                    alpha = 1.0;
                }
                l.Posed = true;
                model.CastShadow = l.Lod.Shadow;
                l.Body.InterpolatedFrames(alpha, l.Shown);
                if (l.Hop > 0L)
                {
                    _hopOffset(l, dt);
                }
                if (isCompanion && _riding)
                {
                    _seatRider(l, dt);
                }
                double ease = l.Fade * l.Fade * (3L - 2L * l.Fade);
                // Fuera de la vista y sin sombra que asome, los huesos esperan
                // (`rendimiento.md` §10.15); el cuerpo y sus golpes siguen.
                l.Stale = (!isCompanion) && (!l.Lod.Shadow) && ((Game.ViewCone is { } t63_ ? t63_.Hides(center, l.Body.Genome.Size * 3L) : default(bool?)) ?? false);
                if (!l.Stale)
                {
                    model.Pose(l.Shown, ease, center);
                }
            }
        }
    }

    /// <summary>
    /// Sin pelea que la mueva, la que volaba baja planeando hacia
    /// adelante y aterriza (`combate.md` §18.19): ~3 u/s hacia abajo.
    /// </summary>
    public void _glideDown(CreatureControllerLive l)
    {
        var b = l.Body;
        var w = _world;
        var up = b.Center.Normalized();
        var fwd = b.Forward - (up * b.Forward.Dot(up));
        if (fwd.Length2 > 1e-6)
        {
            fwd.Normalize();
        }
        var o64_ = b.DesiredVelocity;
        o64_.SetFrom(fwd * 3.0);
        o64_.AddScaled(up, -3.0);
        b.LookTarget = null;
        b.FaceTarget = null;
        if (w is null)
        {
            b.Airborne = false;
            return;
        }
        double alt = b.Center.Length - w.GroundPoint(b.Center).Length;
        if (alt < CreatureFlight.LandBody)
        {
            b.Airborne = false;
        }
    }

    /// <summary>
    /// Si la cámara está dentro del cuerpo de [l] o de sus púas
    /// (`criaturas.md` §4.8.1): a menos de [cameraClip] × su tamaño + 0,3 u
    /// de alguna articulación (para volver a verse, un 30 % más lejos).
    /// Barato: solo mira las articulaciones si el centro está cerca.
    /// </summary>
    public bool _cameraInside(CreatureControllerLive l, Vector3 cam)
    {
        double r = (CameraClip * l.Genome.Size + 0.3) * (l.CameraInside ? (double)(1.3) : (double)(1L));
        if (l.Body.Center.DistanceTo(cam) > r + 2L * l.Genome.Size + 1L)
        {
            return false;
        }
        // Los marcos del cuerpo (no los mostrados: oculta no se posa).
        double[] f = l.Body.Frames;
        double r2 = r * r;
        for (long o = 0; o + 2 < f.Length; o += 12L)
        {
            double dx = f[o] - cam.X;
            double dy = f[o + 1] - cam.Y;
            double dz = f[o + 2] - cam.Z;
            if (dx * dx + dy * dy + dz * dz < r2)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// [s] para [l], con la línea de vista (§5.2.1): solo se calcula si
    /// estás donde te vería; si no, da igual.
    /// </summary>
    public PlayerSighting _seenBy(CreatureControllerLive l, PlayerSighting s, double night)
    {
        var eye = l.Body.HeadPosition;
        double d = eye.DistanceTo(s.Position);
        if (d >= CreatureBrain.ViewRange(night: night > 0.5) || d < 1.5)
        {
            return s;
        }
        if (!_hiddenFrom(eye, s.Position))
        {
            return s;
        }
        return new PlayerSighting(position: s.Position, motion: s.Motion, id: s.Id, hidden: true);
    }

    /// <summary>
    /// Lo sólido del mundo para el cuerpo (§4.7.2): escenario, obra,
    /// granja, santuarios y colosos; y lo que solo chocan ellas (§4.7.5):
    /// los pisos altos y los techos de la obra.
    /// </summary>
    public Vector3 _solidAt(Vector3 p, double r)
    {
        var w = Game.FlightWorld;
        var a = w.ObstaclePush(p, r);
        var b = w.CreatureObstacles.Push(p, r);
        if (b is null)
        {
            return a;
        }
        return (a is null) ? b : (D.Also(a, o65_ => { o65_.Add(b); }));
    }

    /// <summary>Si algo tapa la vista de [eye] al pecho del jugador en [me].</summary>
    public bool _hiddenFrom(Vector3 eye, Vector3 me)
    {
        var w = Game.FlightWorld;
        var chest = me + (me.Normalized() * 0.12);
        return SightLine.Hidden(eye, chest, surfaceRadius: w.SurfaceRadius, blocked: (Vector3 p) => w.ObstaclePush(p, SightLine.Probe) is not null);
    }

    /// <summary>Alguien se la está ganando: no se va mientras tanto.</summary>
    public bool _wooed(CreatureControllerLive l, Vector3 me)
    {
        return TrustRules.Stays(l.Trust, distance: l.Body.Center.DistanceTo(me), claimed: _claims.Held(l.Key, _clock));
    }

    /// <summary>
    /// Un tick de la confianza de [l] contigo (§6.1): sube, se asusta y se
    /// nota. Igual si la salvaje la mueves tú o el anfitrión.
    /// </summary>
    public TrustReaction _wooTick(CreatureControllerLive l, PlayerSighting sighting, Vector3 me, double dist, double dt)
    {
        var reaction = TrustRules.Tick(l.Trust, l.Genome.Temperament, _trustContext(l, sighting, me), dt);
        if (reaction == TrustReaction.Flee)
        {
            l.Brain.State = BrainStateOfCreatureBrain.Flee;
        }
        // La curiosa asustada se aparta un poco (§17.10.3).
        if (reaction == TrustReaction.BackOff)
        {
            l.BackOffUntil = _clock + 1.2;
        }
        // Subió un corazón: salta con brillo, suena y te mira (§17.10.2–3).
        // Si está comiendo, cuando traga.
        if (_clock >= l.EatUntil && l.Pulse.Update(l.Trust.Hearts, _clock) && dist < TrustRules.ShowRadius)
        {
            l.LookUntil = _clock + 2.5;
            // Suena solo si acabas de darle algo o acariciarla: sentado cerca también
            // se encariña, y sonaba de la nada.
            if (_clock < System.Math.Max(l.EatUntil, l.PetUntil) + 3.0)
            {
                GameSounds.Play(new SfxEvent(SfxKind.HeartUp));
            }
            _introDone();
        }
        return reaction;
    }

    public TrustContext _trustContext(CreatureControllerLive l, PlayerSighting s, Vector3 me)
    {
        var to = me - l.Body.Center;
        double d = to.Length;
        bool behind = d > 0.01 && (to / d).Dot(l.Body.Forward) < System.Math.Cos(CreatureBrain.ViewAngle / 2L);
        return new TrustContext(distance: d, crouched: (s.Motion == PlayerMotion.Crouched) || (s.Motion == PlayerMotion.Still), behind: behind, abrupt: (s.Motion == PlayerMotion.Running) || (s.Motion == PlayerMotion.FlyingLow), asleep: l.Brain.State == BrainStateOfCreatureBrain.Sleep);
    }

    public void _codexTick(CreatureControllerLive l, Vector3 cam, Vector3 me, double dt)
    {
        long n = l.Genome.Species.Number;
        double d = l.Body.Center.DistanceTo(cam);
        var toC = (l.Body.Center - cam);
        toC.Normalize();
        bool inFront = toC.Dot(Game.CameraHeading) > 0.3;
        if (d < global::Worldloom.Features.Creatures.Domain.Codex.SeenRadius && inFront)
        {
            l.SeenFor += dt;
            if (l.SeenFor >= 1L && Codex.MarkSeen(n, at: DartList<double>.Of(new double[] { l.Body.Center.X, l.Body.Center.Y, l.Body.Center.Z }), rare: l.Genome.Rare))
            {
                // Se anota sin avisar: se ve en el Códice (`ui.md` §12.1).
                _saveNow();
            }
            // Tareas de verla (§1): una vez por segundo de mirarla, no por cuadro.
            if (l.SeenFor >= 1L && (D.Floor((l.SeenFor - dt)) != D.Floor(l.SeenFor)))
            {
                _sightTasks(l);
            }
        }
        // La primera salvaje a la vista y cerca: el aviso grande de cómo se
        // doma, una vez por jugador (§17.10.1).
        if ((!Codex.TameIntroSeen) && l.SeenFor >= 1L && inFront && (l.Drive is null) && (!l.Hold) && (!l.Trust.Ready) && (Missing?.Invoke(me) != true) && (!Game.LocalState.Mounted) && l.Body.Center.DistanceTo(me) < TrustRules.ShowRadius)
        {
            Codex.TameIntroSeen = true;
            IntroOf = l;
            TameIntro.Value = true;
            _introUntil = _clock + IntroTime;
            _saveNow();
        }
        if (l.Body.Center.DistanceTo(me) < global::Worldloom.Features.Creatures.Domain.Codex.KnownRadius && Codex.MarkKnown(n, sawEating: l.Brain.Eating))
        {
            // Se anota sin avisar: lo que le encanta queda en el Códice.
            _saveNow();
        }
    }

    public void _sightTasks(CreatureControllerLive l)
    {
        var s = l.Genome.Species;
        var e = Codex.Entry(s.Number);
        if ((!e.Done(CodexTask.Sight)) && CodexResearch.SightCounts(s, habitat: (_world is { } t66_ ? t66_.HabitatAt(l.Body.Center) : default(Habitat)), nightness: _nightNow))
        {
            ResearchTask(s.Number, CodexTask.Sight);
        }
        // Una cría salvaje (una etapa que crece hacia otra).
        if ((s.Adult is not null) && (!e.Done(CodexTask.Egg)))
        {
            ResearchTask(s.Number, CodexTask.Egg);
        }
    }

    /// <summary>
    /// Solo con `--prueba`: una salvaje de [s] en [spot] (la acuática, a
    /// media agua). Devuelve su clave.
    /// </summary>
    public string DebugSpawnWild(SpeciesDef s, Vector3 spot, long seed = 4242, Vector3 heading = null)
    {
        var key = $"prueba:{seed}";
        _live[key] = _makeLive(key, CreatureGenome.Create(s, seed), spot, reduced: false, heading: heading);
        return key;
    }

    /// <summary>
    /// Herramientas de desarrollo (`herramientas_dev.md` §3): una salvaje
    /// de [s] en [spot]. Cada una con su semilla (no pisa a la anterior).
    /// </summary>
    public string DevSpawnWild(SpeciesDef s, Vector3 spot, Vector3 heading)
    {
        return DebugSpawnWild(s, spot, seed: 70000 + _devSpawns++, heading: heading);
    }

    /// <summary>
    /// Herramientas de desarrollo: [s] domada, al grupo y afuera junto a ti
    /// (si no hay otra afuera). Queda guardada como cualquier domada.
    /// </summary>
    public void DevTame(SpeciesDef s)
    {
        Codex.MarkBonded(s.Number);
        Party.Add(new Companion(genome: CreatureGenome.Create(s, 80000 + _devSpawns++), name: s.Name, bond: BondRules.Yielded));
        _pendingOut = Party.Party.Length - 1;
        _saveNow();
        _say($"{s.Name} es tu criatura");
    }

    /// <summary>Solo fotos: el cuerpo de la salvaje [key] (null si ya no está).</summary>
    public CreatureBody DebugBody(string key)
    {
        return (_live[key] is { } t67_ ? t67_.Body : default(CreatureBody));
    }

    /// <summary>
    /// Solo fotos: la salvaje [key] quieta y de pie, o caminando derecho a
    /// [walk] u/s (sin cerebro).
    /// </summary>
    public void DebugHold(string key, double walk = 0.0)
    {
        var l = _live[key];
        if (l is null)
        {
            return;
        }
        l.Hold = true;
        l.Walk = walk;
    }

    /// <summary>Solo fotos: quita ya la salvaje [key], sin fundido.</summary>
    public void DebugRemoveWild(string key)
    {
        var l = _live[key];
        if (l is null)
        {
            return;
        }
        l.Leaving = true;
        l.Fade = 0.0;
    }

    /// <summary>Solo fotos: la confianza de la salvaje [key] (0–100).</summary>
    public void DebugSetTrust(string key, double value)
    {
        var l = _live[key];
        if (l is null)
        {
            return;
        }
        l.Trust.Value = value;
    }

    /// <summary>Lo que la prueba mira de la salvaje [key] (null si ya no está).</summary>
    public (Vector3 Center, double Gap, bool Tamed, double Trust)? DebugWild(string key)
    {
        var l = _live[key];
        var me = Game.LocalState.Rider.Position;
        if (l is null)
        {
            return null;
        }
        return (Center: l.Body.Center.Clone(), Gap: _gapTo(l, me), Tamed: _tamed.Contains(key), Trust: l.Trust.Value);
    }

    /// <summary>Solo con `--prueba`: por qué la salvaje [key] ofrece o no «Súbete».</summary>
    public string DebugOffer(string key)
    {
        var l = _live[key];
        if (l is null)
        {
            return "no está";
        }
        return ($"confianza {D.ToStringAsFixed(l.Trust.Value, 0L)}, alterada " + $"{D.ToStringAsFixed(l.Trust.Upset, 1L)} s, fundido " + $"{D.ToStringAsFixed(l.Fade, 2L)}, se va {D.S(l.Leaving)}, montable " + $"{D.S(l.Genome.Rideable)}, quiere {D.S(WildRide._wants(l))}, estado " + $"{l.Brain.State.EnumName}, montado {D.S(_riding)}/{D.S(Game.LocalState.Mounted)}");
    }

    /// <summary>
    /// Solo con `--prueba`: guarda la que está afuera y saca con V la
    /// compañera [i] (la recién domada), como el jugador.
    /// </summary>
    public void DebugSummon(long i)
    {
        var c = _companion;
        if ((c is not null) && (!c.Leaving))
        {
            ToggleCompanion();
        }
        if (Game.BirdOut)
        {
            Game.StoreBird();
        }
        // En la orilla cualquiera puede estar. Con agua honda, una de tierra
        // no se elegía y V sacaba la última de antes (salía el Nuevefaroles
        // guardado en vez de la pedida, `criaturas.md` §4.3.2).
        Party.Choose(i, Terrain.ShallowWater);
        var o68_ = Party;
        o68_.OutIndex = null;
        o68_.BirdLast = false;
        ToggleCompanion();
        // Las fotos la quieren ya en su lugar, no viniendo.
        if (_companion?.ArriveAt is { } at)
        {
            _companion.Body.Teleport(at);
            _companion.ArriveAt = null;
        }
    }

    /// <summary>Solo `--foto-doma`: el cuerpo de la montura de ahora.</summary>
    public CreatureBody DebugRidden
    {
        get => _riding ? (CreatureBody)((_companion is { } t69_ ? t69_.Body : default(CreatureBody))) : (CreatureBody)(null);
    }

    /// <summary>Solo `--foto-doma`: el cuerpo de la compañera de afuera.</summary>
    public CreatureBody DebugCompanion
    {
        get => ((_companion is { } t71_ ? ((bool?)t71_.Leaving) : default(bool?)) == false) ? (CreatureBody)((_companion is { } t70_ ? t70_.Body : default(CreatureBody))) : (CreatureBody)(null);
    }

    /// <summary>
    /// Tu criatura como blanco del gancho (`santuarios_y_mazmorras.md`
    /// §3.2), si se monta: dónde está su cuerpo, a cuánto se llega y qué
    /// pasa al llegar.
    /// </summary>
    public global::Worldloom.Features.Threads.Domain.HookPrey HookPrey()
    {
        var c = _companion;
        if ((c is null) || _riding || c.Leaving || (!c.Genome.Rideable))
        {
            return null;
        }
        if ((c.Genome.Species.Mount == MountKind.Air) || Game.BirdBusy)
        {
            return null;
        }
        double widest = D.Build(new DartList<double>(), l72_ =>
        {
            foreach (double r in c.Body.Spine.Radii)
            {
                l72_.Add(r);
            }
        }).Reduce(System.Math.Max);
        return new global::Worldloom.Features.Threads.Domain.HookPrey(spheres: D.Build(new DartList<(Vector3, double)>(), l73_ =>
        {
            foreach (var it74_ in c.Body.HitSpheres())
            {
                var p = it74_.Item2;
                double r = it74_.Item3;
                l73_.Add((p, r));
            }
            // Lo que sobresale también se agarra: cuernos, alas, cuello y patas.
            l73_.AddAll(_shownSpheres(c));
        }), at: () => c.Body.Center, arrive: widest + 0.7, valid: () => D.Identical(c, _companion) && (!c.Leaving) && (!_riding), mount: () => { _mount(c); });
    }

    /// <summary>
    /// Solo con `--prueba`: monta a la compañera de afuera (como E a su
    /// lado).
    /// </summary>
    public void DebugMount()
    {
        var c = _companion;
        if ((c is not null) && (!c.Leaving) && (!_riding))
        {
            _mount(c);
        }
    }

    /// <summary>
    /// Solo con `--prueba` (`--foto-vuelo`): te bajas, como con E montado
    /// (en el aire, ella baja sola, §20.3).
    /// </summary>
    public void DebugDismount()
    {
        if (_riding)
        {
            _dismount();
        }
    }

    /// <summary>La que está recibiendo tu mano ahora (§17.10.9).</summary>
    public CreatureControllerLive _joining;

    /// <summary>De [me] al borde del cuerpo de [l], en 3D (§6.1.1).</summary>
    public double _gapTo(CreatureControllerLive l, Vector3 me)
    {
        return TrustRules.BodyGap(l.Body.Spine.Pos, l.Body.Spine.Radii, me);
    }

    /// <summary>Rendida tras perder la pelea: acepta tu mano (§17.3).</summary>
    public bool _subdued(CreatureControllerLive l)
    {
        return _clock < l.CalmUntil;
    }

    /// <summary>
    /// La más cercana domable (3 corazones o rendida), a &lt; 3 u, recibe la
    /// mano (§6.3, §17.2, §17.3). También suma vínculo a la que está
    /// afuera (§17.4).
    /// </summary>
    public void _tickBond(double dt, Vector3 me)
    {
        var mine = Party.Out;
        if ((mine is not null) && (_companion is not null) && (!_companion.Leaving))
        {
            BondRules.TimeOut(mine, dt);
        }
        if (!_bondHeld)
        {
            _joining = null;
            return;
        }
        CreatureControllerLive best = default;
        // Al borde de su cuerpo, en 3D (§6.1.1): la acuática grande también.
        double bd = TrustRules.BondReach;
        foreach (var l in _live.Values)
        {
            // Alterada tampoco con H: si no, caerse la regalaba.
            if (l.Leaving || (!(l.Trust.Willing || _subdued(l))))
            {
                continue;
            }
            double d = _gapTo(l, me);
            if (d < bd)
            {
                bd = d;
                best = l;
            }
        }
        if (best is null)
        {
            _bondTime = 0.0;
            _joining = null;
            return;
        }
        // La que se monta se gana aguantándola encima (`doma_ganada.md` §2).
        if (WildRide._wants(best))
        {
            _bondHeld = false;
            _bondTime = 0.0;
            WildRide._start(best);
            return;
        }
        // Baja la cabeza hacia tu mano y se queda quieta (§17.10.9).
        if (!D.Identical(_joining, best))
        {
            _joining = best;
            OnPet?.Invoke();
        }
        _bondTime += dt;
        if (_bondTime < 1.5)
        {
            return;
        }
        _bondTime = 0.0;
        _bondHeld = false;
        _joining = null;
        var s = best.Genome.Species;
        long? milestone = Codex.MarkBonded(s.Number);
        // Rendida tras pelear: 2 corazones; por comida, lo que tenía.
        bool yielded = _subdued(best) && (!best.Trust.Ready);
        var mineNow = new Companion(genome: best.Genome, name: s.Name, bond: yielded ? BondRules.Yielded : System.Math.Max(BondRules.Start, best.Trust.Value));
        Party.Add(mineNow);
        _tamed.Add(best.Key);
        this._tellTame(best, TameMode.Mine);
        bool stays = _accept(best, mineNow);
        _saveNow();
        _gift(mineNow.Genome, $"{s.Name} es tu criatura", (milestone is not null) ? $"¡{milestone.Value} especies vinculadas en el Códice!" : $"{(stays ? "V la despide o la llama" : "V la llama")} · Tab: todas tus criaturas");
        ResearchTask(s.Number, CodexTask.Bond);
    }

    /// <summary>
    /// [l] acepta (§17.3): se levanta y se queda a tu lado con su mismo cuerpo, y la que
    /// tenías afuera se despide. Si ahora no puede quedarse (no hay lugar en el grupo, vas
    /// montado o la tuya está peleando), se va caminando.
    /// </summary>
    public bool _accept(CreatureControllerLive l, Companion mine)
    {
        _live.RemoveWhere((string _1, CreatureControllerLive o) => D.Identical(o, l));
        l.Net = null;
        l.CalmUntil = 0.0;
        l.Brain.Trail = null;
        bool stays = (!_riding) && (!Game.BirdBusy) && (!WildRide.On) && (_companion?.Drive is null);
        if (!stays)
        {
            _part(l, Game.LocalState.Rider.Position);
            return false;
        }
        _sayGoodbye();
        Party.OutIndex = null;
        // Con el grupo lleno le deja el lugar la que tenías (§17.10.9).
        Party.Equip(mine);
        Party.OutIndex = Party.Last;
        l.Body.Gesture = BodyGesture.Stand;
        l.Body.Joy = BodyTalk.JoyLoved;
        l.Body.SurfaceSwim = true;
        l.Brain.State = BrainStateOfCreatureBrain.Follow;
        _companion = l;
        return true;
    }

    /// <summary>Si se monta la recién domada (§19.4).</summary>
    public static string _rideNote(CreatureControllerLive l)
    {
        if (!l.Genome.Species.Rideable)
        {
            return "No se monta";
        }
        return l.Genome.Rideable ? "Acércate y presiona E para montarla" : "Se podrá montar de adulta";
    }

    /// <summary>Alto del huevo de [s] (u): crece con la especie.</summary>
    public static double _eggHeight(SpeciesDef s)
    {
        return D.Clamp((double)(s.MinSize * 0.25), 0.06, 0.25);
    }

    public void _eggFrame(double dt, Vector3 me)
    {
        double now = Game.PlayTime;
        Eggs.EnterCycle(EggNests.CycleAt(now));
        _nestAcc += dt;
        if (_nestAcc > 2L)
        {
            _nestAcc = 0.0;
            _refreshNests(me);
        }
        // Nacer y crecer: una vez por segundo, no en cada cuadro.
        _growAcc += dt;
        if (_growAcc >= 1L)
        {
            double step = _growAcc;
            _growAcc = 0.0;
            if (Eggs.Incubating.IsNotEmpty)
            {
                foreach (var e in Eggs.Hatch(now))
                {
                    _hatch(e, me);
                }
            }
            _grow(step);
        }
        // Sin nidos ni huevos cerca, la vista no hace nada.
        if (_nests.IsNotEmpty || Eggs.Incubating.IsNotEmpty || _nestView.Busy)
        {
            _nestView.Update(dt, _nestDraws());
        }
    }

    public void _refreshNests(Vector3 me)
    {
        var atlas = (Game.Config is { } t76_ ? t76_.Atlas : default(WorldAtlas));
        var world = _world;
        long? seed = _seed;
        if ((atlas is null) || (world is null) || (seed is null))
        {
            _nests = new DartList<EggNest>();
            return;
        }
        var sites = atlas.SitesNear(me, EggNests.Reach + 200L, kinds: _nestKinds);
        var found = EggNests.Near(planetSeed: seed.Value, sites: D.Build(new DartList<(Vector3 Direction, long Index, double Radius)>(), l77_ =>
        {
            foreach (var s in sites)
            {
                l77_.Add((Direction: s.Direction.Normalized(), Index: s.Id, Radius: s.Radius));
            }
        }), me: me, planetRadius: atlas.Radius, cycle: Eggs.Cycle, habitatAt: world.HabitatAt, cultureAt: world.CultureAt, taken: Eggs.Taken);
        _nests = D.Build(new DartList<EggNest>(), l78_ =>
        {
            foreach (var n in found)
            {
                if (_groundFor(n, atlas.Radius) is not null)
                {
                    l78_.Add(n);
                }
            }
        });
        var keep = D.Build(new DartSet<long>(), l79_ =>
        {
            foreach (var n in _nests)
            {
                l79_.Add(n.Id);
            }
        });
        _nestGround.RemoveWhere((long id, (Vector3, Vector3) _1) => !keep.Contains(id));
        // Ver un huevo en su nido (`codice_v2.md` §1, tarea 5).
        foreach (var n in _nests)
        {
            var at = (_nestGround.Get(n.Id) is { } t80_ ? t80_.Item1 : default(Vector3)) ?? (n.Direction * atlas.Radius);
            if (at.DistanceTo(me) < 20L)
            {
                ResearchTask(n.Egg.Def.Number, CodexTask.Egg);
            }
        }
    }

    /// <summary>El suelo del nido (punto y normal), o null si cae al agua.</summary>
    public (Vector3, Vector3)? _groundFor(EggNest n, double radius)
    {
        (Vector3, Vector3)? have = _nestGround.Get(n.Id);
        if (have is not null)
        {
            return have.Value;
        }
        var w = _world;
        var p = w.GroundPoint(n.Direction * radius);
        var g = w.LocalGround(p);
        if (g.WaterHeight > 0L)
        {
            return null;
        }
        return _nestGround[n.Id] = (p, g.Normal.Clone());
    }

    public IEnumerable<(long? EggColor, double EggHeight, long Id, Vector3 Position, Vector3 Up)> _nestDraws()
    {
        foreach (var n in _nests)
        {
            (Vector3, Vector3)? g = _nestGround.Get(n.Id);
            if (g is null)
            {
                continue;
            }
            var sp = n.Egg.Def;
            yield return (EggColor: sp.Palette.Base, EggHeight: _eggHeight(sp), Id: n.Id, Position: g.Value.Item1, Up: g.Value.Item2);
        }
        foreach (var e in Eggs.Incubating)
        {
            var at = e.At;
            if (at is null)
            {
                continue;
            }
            yield return D.Let<(long, Vector3, Vector3, double, long), (long EggColor, double EggHeight, long Id, Vector3 Position, Vector3 Up)>(((-1) - (D.Hash(e.Place) & 0x3fffffff), at, at.Normalized(), _eggHeight(e.Egg.Def), e.Egg.Def.Palette.Base), static r_ => (EggColor: r_.Item5, EggHeight: r_.Item4, Id: r_.Item1, Position: r_.Item2, Up: r_.Item3));
        }
    }

    /// <summary>E sobre un nido salvaje o junto a una fogata con huevos.</summary>
    public IEnumerable<InteractOffer> _eggOffers()
    {
        if (_riding)
        {
            yield break;
        }
        var me = Game.LocalState.Rider.Position;
        foreach (var n in _nests)
        {
            (Vector3, Vector3)? g = _nestGround.Get(n.Id);
            if ((g is null) || g.Value.Item1.DistanceTo(me) > InteractPicker.MaxRange)
            {
                continue;
            }
            var sp = n.Egg.Def;
            double h = _eggHeight(sp);
            yield return new InteractOffer(key: ("nido-huevo", n.Id), point: g.Value.Item1 + (g.Value.Item2 * (h * 0.6)), radius: h * 1.2, reach: 0.8, label: "E  Tomar el huevo", name: $"Huevo de {sp.Name}", act: () => _takeEgg(n));
        }
        var fires = (Campfires is { } t81_ ? t81_() : default(IEnumerable<(long, Vector3)>));
        if ((fires is null) || (Eggs.Carried.IsEmpty && Eggs.Incubating.IsEmpty))
        {
            yield break;
        }
        foreach (var it82_ in fires)
        {
            long id = it82_.Item1;
            var at = it82_.Item2;
            if (at.DistanceTo(me) > CampfireReach)
            {
                continue;
            }
            var place = $"fogata:{id}";
            var label = IncubatorPrompt(place);
            if (!DartString.StartsWith(label, "E  "))
            {
                continue;
            }
            var up = at.Normalized();
            yield return new InteractOffer(key: ("fogata-huevo", id), point: at + (up * 0.3), radius: 0.3, reach: CampfireReach, label: label, name: "Fogata", act: () => IncubateAt(place, at + (up * 0.05)));
        }
    }

    /// <summary>
    /// Un huevo de regalo (el cofre de un templo, `mazmorras.md` §4): va
    /// encima aunque ya lleves el máximo.
    /// </summary>
    public void GiveEgg(CreatureEgg egg)
    {
        Eggs.Carried.Add(egg);
        Codex.MarkSeen(egg.Species);
        _saveNow();
    }

    public bool _takeEgg(EggNest n)
    {
        var sp = n.Egg.Def;
        if (!Eggs.Take(n))
        {
            _say($"Ya llevas {EggState.MaxCarried} huevos", detail: "Incúbalos en un nido incubador o junto a una fogata");
            return true;
        }
        _nests = D.Build(new DartList<EggNest>(), l83_ =>
        {
            foreach (var o in _nests)
            {
                if (o.Id != n.Id)
                {
                    l83_.Add(o);
                }
            }
        });
        Codex.MarkSeen(sp.Number);
        _saveNow();
        ResearchTask(sp.Number, CodexTask.Egg);
        _say($"Llevas un huevo de {sp.Name}", detail: "Incúbalo en un nido incubador o junto a una fogata");
        return true;
    }

    /// <summary>
    /// Lo que dice la E en un lugar de incubar ([place]: `nido:&lt;id&gt;` o
    /// `fogata:&lt;id&gt;`). Empieza con «E  » si se puede hacer algo.
    /// </summary>
    public string IncubatorPrompt(string place)
    {
        var e = Eggs.At(place);
        if (e is not null)
        {
            long pct = D.Round((e.Progress(Game.PlayTime) * 100L));
            return $"Huevo de {e.Egg.Def.Name}  {pct} %";
        }
        if (Eggs.Carried.IsNotEmpty)
        {
            return $"E  Incubar el huevo de {((CreatureEgg)(object)Eggs.Carried.First).Def.Name}";
        }
        return DartString.StartsWith(place, "nido:") ? "Nido incubador: trae un huevo de un nido salvaje" : "";
    }

    /// <summary>E en un lugar de incubar: deja ahí el primer huevo que lleva.</summary>
    public bool IncubateAt(string place, Vector3 at)
    {
        var e = Eggs.Incubate(place, Game.PlayTime, at);
        if (e is null)
        {
            if (Eggs.Carried.IsEmpty)
            {
                return false;
            }
            _say("Ya hay un huevo aquí");
            return true;
        }
        _saveNow();
        _say($"El huevo de {e.Egg.Def.Name} se incuba", detail: $"Nace en {D.Round((IncubatingEgg.HatchSeconds / 60L))} min");
        return true;
    }

    public void _hatch(IncubatingEgg e, Vector3 me)
    {
        var c = Companion.Hatch(e.Egg);
        long? milestone = Codex.MarkBonded(c.Species.Number);
        Party.Add(c);
        // Si estás cerca y no hay otra afuera, sale del huevo con un saltito.
        var at = e.At;
        long i = Party.Party.IndexOf(c);
        if ((at is not null) && at.DistanceTo(me) < 60L && i >= 0 && (_companion is null) && (!_riding) && (_world is not null))
        {
            Party.OutIndex = i;
            var o84_ = _makeLive("compañera", c.Genome, at, reduced: false);
            o84_.Brain.State = BrainStateOfCreatureBrain.Follow;
            o84_.Hop = HopTime;
            _companion = o84_;
        }
        _saveNow();
        _say($"¡Nació una cría de {c.Species.Name}!", detail: (milestone is not null) ? $"¡{milestone.Value} especies vinculadas en el Códice!" : c.Genome.Rare ? "¡Es de la variante rara!" : "Ya está en tu grupo");
        ResearchTask(c.Species.Number, CodexTask.Bond);
        ResearchTask(c.Species.Number, CodexTask.Egg);
    }

    public void _hopOffset(CreatureControllerLive l, double dt)
    {
        l.Hop = System.Math.Max(0.0, l.Hop - dt);
        double t = 1L - (l.Hop / HopTime);
        // Dos arcos: el primero más alto.
        double arc = (t < 0.55) ? System.Math.Sin((t / 0.55) * System.Math.PI) : 0.6 * System.Math.Sin(((t - 0.55) / 0.45) * System.Math.PI);
        double h = arc * 0.5 * l.Genome.Size;
        // Con las patas del salto (§4.3.2); al terminar, aterriza.
        l.Body.Lift = (l.Hop > 0L) ? h : 0.0;
        var up = l.Body.Center.Normalized();
        double[] f = l.Shown;
        for (long o = 0; o + 2 < f.Length; o += 12L)
        {
            f[o] += up.X * h;
            f[o + 1] += up.Y * h;
            f[o + 2] += up.Z * h;
        }
    }

    /// <summary>
    /// Las crías crecen con el tiempo que pasan contigo: en el grupo y en
    /// el establo de tu base. Como mucho **un** rearmado de malla por
    /// segundo: si a otra también le toca, espera al siguiente (no caen
    /// todas en el mismo cuadro).
    /// </summary>
    public void _grow(double dt)
    {
        bool changed = false;
        long rebuilt = 0;
        bool turn(Companion c)
        {
            if (!c.WouldChange(dt))
            {
                return true;
            }
            return rebuilt++ == 0;
        }
        foreach (var c in Party.Stable)
        {
            if ((!c.IsYoung) || (!turn(c)))
            {
                continue;
            }
            long before = c.Species.Number;
            if (!c.Grow(dt))
            {
                continue;
            }
            changed = true;
            if (c.Species.Number != before)
            {
                Codex.MarkBonded(c.Species.Number);
                ResearchTask(c.Species.Number, CodexTask.Bond);
            }
        }
        for (long i = 0; i < Party.Party.Length; i++)
        {
            var c = Party.Party[i];
            if ((!c.IsYoung) || (!turn(c)))
            {
                continue;
            }
            long before = c.Species.Number;
            if (!c.Grow(dt))
            {
                continue;
            }
            changed = true;
            if (c.Species.Number != before)
            {
                Codex.MarkBonded(c.Species.Number);
                ResearchTask(c.Species.Number, CodexTask.Bond);
            }
            // La que está afuera se rearma con el tamaño nuevo, con fundido.
            var live = _companion;
            if (D.Identical(Party.Out, c) && (live is not null) && (!live.Leaving) && (!_riding))
            {
                var pos = live.Body.Center.Clone();
                _retireCompanion();
                var o85_ = _makeLive("compañera", c.Genome, pos, reduced: false);
                o85_.Brain.State = BrainStateOfCreatureBrain.Follow;
                _companion = o85_;
            }
        }
        if (changed)
        {
            _saveNow();
        }
    }

    /// <summary>
    /// Sale [c] cerca de ti. [ring]: desde qué distancia viene (`SummonPath`); sin él, sale
    /// a tu lado con fundido (al cargar la partida).
    /// </summary>
    public void _spawnCompanion(Companion c, double[] ring = null)
    {
        var me = Game.LocalState.Rider.Position;
        var spot = _groundNear(me, 2.0);
        var g = _world.LocalGround(spot);
        Terrain here = (g.WaterHeight <= 0L) ? Terrain.Dry : ((g.WaterHeight < 1L) ? Terrain.ShallowWater : Terrain.DeepWater);
        if (!CompanionParty.CanBeAt(c.Species, here))
        {
            Party.OutIndex = null;
            _say($"{c.Species.Name} no puede estar aquí", detail: c.Species.Aquatic ? "Sácala en el agua" : "Sácala en tierra");
            return;
        }
        Vector3 pos = c.Species.Aquatic ? spot + (g.Normal * (g.WaterHeight * 0.5)) : spot;
        if (ring is not null)
        {
            _arrive(c, pos, ring);
            return;
        }
        _companion = _makeLive("compañera", c.Genome, pos, reduced: false);
        _companion.Brain.State = BrainStateOfCreatureBrain.Follow;
    }

    /// <summary>La compañera va a un punto detrás y al costado del jugador (§7.2).</summary>
    public void _companionBrain(CreatureControllerLive l, Vector3 me, double dt)
    {
        var b = l.Body;
        if (_riding)
        {
            l.Unstuck.Reset();
            _carry(l);
            return;
        }
        var up = me.Normalized();
        // Te fuiste por donde no puede seguirte (§7.3.9): vuelve a descansar.
        if ((!l.Leaving) && _pickupUntil < 0L && CompanionReach.Rests(l.Genome.Species, overWater: Game.FlightWorld.IsWater(up), dist: b.Center.DistanceTo(me)))
        {
            _sayGoodbye();
            Party.OutIndex = null;
            _saveNow();
            return;
        }
        var a = Game.LocalState.Active;
        // Viniendo a recogerte (silbido, `combate.md` §17.10.5) corre hasta
        // tu costado, dentro del alcance de montar; si no, a su puesto (§7.2.1):
        // detrás de hacia donde caminas, y quieto no te rodea ni se te pega.
        bool pickup = _pickupUntil >= 0L;
        Vector3 goal = default;
        if (pickup)
        {
            var back = (-a.Forward) + (up * (-a.Forward.Dot(up)));
            if (back.Length2 < 1e-6)
            {
                back.SetValues(0.0, 0.0, -1.0);
            }
            back.Normalize();
            var side = up.Cross(back);
            side.Normalize();
            goal = me + (side * MountPickup.Gap(l.Genome.Size));
        }
        else if ((l.ArriveAt is not null) && _clock < l.ArriveUntil && b.Center.DistanceTo(l.ArriveAt) > 1.0 + 0.5 * l.Genome.Size && me.DistanceTo(l.ArriveAt) < 8L)
        {
            // La llamaste: primero llega a su lugar, delante de ti (§7.1.1).
            goal = l.ArriveAt.Clone();
        }
        else
        {
            l.ArriveAt = null;
            var (_, gap) = MountPickup.NearestLink(b.Spine.Pos, b.Spine.Radii, me);
            goal = FollowPost.Goal(me: me, up: up, velocity: a.Velocity, center: b.Center, gap: gap, dist: FollowPost.Distance(l.Genome.Size, 0.5 * b.Spine.RestLength)) ?? b.Center.Clone();
        }
        // La alada vuela cuando hace falta o de vez en cuando (§17.13.1).
        if ((!pickup) && CompanionFlight.Flies(l.Genome.Species))
        {
            if (_flyCompanion(l, me, goal, a.Velocity.Length))
            {
                return;
            }
        }
        // La nadadora te sigue también en altura, un poco más abajo que tú
        // (§18.1); las demás, por el suelo.
        bool swims = l.Genome.Species.Aquatic;
        if (swims)
        {
            goal.AddScaled(up, (-0.5) * l.Genome.Size);
        }
        var to = goal - b.Center;
        if (!swims)
        {
            to.Sub(up * to.Dot(up));
        }
        double d = to.Length;
        if (b.Center.DistanceTo(me) > 150L)
        {
            b.Teleport(_groundNear(me, 2.0));
            l.Fade = 0.0;
            return;
        }
        bool run = (l.Brain.State == BrainStateOfCreatureBrain.Follow) && d > 6L;
        double speed = pickup ? l.Brain.RunSpeed * MountPickup.Pace(d) : (d < 0.4) ? 0.0 : (run ? l.Brain.RunSpeed : l.Brain.WalkSpeed * System.Math.Min((double)2L, d / 2L));
        // Algo sólido en el camino (la obra, §7.2.3): lo rodea por un camino;
        // sin camino (la meta encerrada), se frena afuera.
        Vector3 routeDir = (swims || d < 0.4) ? (Vector3)(null) : (Vector3)(_routeStep(l, goal, up, dt));
        bool stopped = (!swims) && d >= 0.4 && l.Route.NoPath;
        // Trabada contra algo sólido (§7.2): rodea, salta o aparece a tu lado.
        // Cerca de lo sólido no salta (el salto no choca: caía dentro).
        switch (l.Unstuck.Step(dt, d, moving: (!swims) && speed > 0.05 && (!stopped)))
        {
            case var c86_ when c86_ == UnstuckAction.Hop && (!b.SolidNear):
                l.Hop = HopTime;
                break;
            case var c87_ when (c87_ == UnstuckAction.Hop || c87_ == UnstuckAction.Reappear):
                b.Teleport(_freeNear(l, me));
                l.Route.Reset();
                l.Fade = 0.0;
                return;
            case var c88_ when (c88_ == UnstuckAction.Detour || c88_ == UnstuckAction.None):
                break;
            default: throw new DartStateError("switch");
        }
        if (swims)
        {
            b.DesiredVelocity.SetFrom((d > 1e-6) ? (to / d) * speed : new Vector3(default(Vector3.CtorZero)));
        }
        else if (stopped)
        {
            b.DesiredVelocity.SetZero();
        }
        else if ((routeDir is not null) && l.Route.Detouring)
        {
            b.DesiredVelocity.SetFrom(routeDir * speed);
        }
        else
        {
            b.DesiredVelocity.SetFrom(l.Unstuck.Steer(to, up) * speed);
        }
        b.LookTarget = (d < 3L) ? (Vector3)(me) : (Vector3)(null);
        b.Gesture = BodyGesture.Stand;
    }

    /// <summary>
    /// La alada que te acompaña en el aire (§17.13.1). Devuelve si se
    /// encargó del paso (vuela, despega o baja a aterrizar).
    /// </summary>
    public bool _flyCompanion(CreatureControllerLive l, Vector3 me, Vector3 post, double playerSpeed)
    {
        var b = l.Body;
        var w = Game.FlightWorld;
        double alt(Vector3 p)
        {
            return p.Length - w.SurfaceRadius(p.Normalized());
        }
        // Parado sobre algo (una casa, un árbol) no cuenta como volar.
        double playerAlt = Game.LocalState.Active.IsGrounded ? 0.0 : alt(me);
        double toPost = post.DistanceTo(b.Center);
        // Los vuelos cortos: cerca y tranquila, de vez en cuando.
        if (l.StretchAt < 0L)
        {
            l.StretchAt = _clock + CompanionFlight.NextStretch(new DartRandom(l.Genome.Seed ^ D.Floor(_clock)).NextDouble());
        }
        if (_clock >= l.StretchAt && toPost < 6L && playerSpeed < 1L)
        {
            l.StretchUntil = _clock + CompanionFlight.StretchTime;
            l.StretchAt = -1.0;
        }
        var why = CompanionFlight.Why(dist: toPost, playerAlt: playerAlt, goalOverWater: w.IsWater(post.Normalized()), heightGap: w.SurfaceRadius(post.Normalized()) - w.SurfaceRadius(b.Center.Normalized()), stretching: _clock < l.StretchUntil, flying: b.Airborne);
        // La meta en el aire: su puesto a la altura que toca; contigo volando,
        // a tu costado y un poco atrás.
        var upP = post.Normalized();
        var goal = upP * (w.SurfaceRadius(upP) + CompanionFlight.GoalHeight(why, playerAlt));
        if (why == CompanionLift.WithYou)
        {
            var up = me.Normalized();
            var fwd = Game.LocalState.Active.Forward;
            var side = up.Cross(fwd);
            side.Normalize();
            goal.SetFrom(me);
            goal.AddScaled(side, 1.6 + l.Genome.Size);
            goal.AddScaled(fwd, -1.2);
            goal.AddScaled(up, -0.5);
        }
        else if (why == CompanionLift.Stretch)
        {
            // Un círculo corto sobre su puesto.
            double t = (l.StretchUntil - _clock) / CompanionFlight.StretchTime;
            var up = upP;
            var e = up.Cross(Vector3.Create(0.0, 0.0, 1.0));
            e.Normalize();
            var f = up.Cross(e);
            f.Normalize();
            double a = t * 2L * System.Math.PI;
            goal.AddScaled(e, System.Math.Cos(a) * 2.5);
            goal.AddScaled(f, System.Math.Sin(a) * 2.5);
        }
        b.Airborne = CreatureFlight.Airborne(goalAlt: alt(goal), bodyAlt: alt(b.Center), was: b.Airborne);
        if (!b.Airborne)
        {
            return false;
        }
        l.Unstuck.Reset();
        var to = goal - b.Center;
        double d = to.Length;
        double speed = CompanionFlight.Speed(l.Genome.Size, playerSpeed, d);
        b.DesiredVelocity.SetFrom((d > 1e-6) ? (to / d) * speed : new Vector3(default(Vector3.CtorZero)));
        b.LookTarget = (d < 3L) ? (Vector3)(me) : (Vector3)(null);
        b.Gesture = BodyGesture.Stand;
        return true;
    }

    /// <summary>
    /// Chapuzón al entrar al agua y estela al moverse en ella (§18.4), con
    /// su `WakeEmitter` (`water.md` §11.2). Corre con el suelo local
    /// (10 Hz), sin consultas nuevas al mundo.
    /// </summary>
    public void _waterTouch(CreatureControllerLive l, double dist)
    {
        var b = l.Body;
        var g = b.Ground;
        if (dist > TouchRange || g.WaterHeight <= 0.02)
        {
            l.Wake.Reset();
            return;
        }
        var c = b.Center;
        double above = g.HeightOf(c.X, c.Y, c.Z) - g.WaterHeight;
        double r = l.Genome.Size * 0.5;
        // Toca la superficie: el cuerpo cruza el plano del agua (las patas
        // de una que vadea cuentan; una nadadora honda, no).
        bool touching = above < r + 0.3 && above > (-(r + 0.3));
        Vector3 surface(Vector3 p)
        {
            return p - (g.Normal * (g.HeightOf(p.X, p.Y, p.Z) - g.WaterHeight));
        }
        l.Wake.Step(0.1, c, touching ? 0.0 : above, touching, Game.WaterRipples, size: D.Clamp((double)(l.Genome.Size * 1.2), 0.3, 3.0), surface: surface);
    }

    /// <summary>
    /// Montada: el cuerpo va debajo del jinete (§7.3). La física manda al
    /// jinete; el cuerpo procedural lo sigue con su propio andar.
    /// </summary>
    public void _carry(CreatureControllerLive l)
    {
        var b = l.Body;
        var o89_ = Game;
        o89_.CreatureTouchdowns = (b.Planner is { } t90_ ? ((long?)t90_.Touchdowns) : default(long?)) ?? 0;
        o89_.CreatureSize = l.Genome.Size;
        o89_.CreatureSeat = MountTuning.SaddleHeight(l.Genome);
        var a = Game.LocalState.Rider;
        var up = a.Position.Normalized();
        double seat = MountTuning.SaddleHeight(l.Genome);
        var target = a.Position - (up * seat);
        var fwd = a.Forward - (up * a.Forward.Dot(up));
        if (fwd.Length2 > 1e-8)
        {
            fwd.Normalize();
        }
        // Lo que va bajo el jinete es la silla, no el centro (§7.3.6): en la
        // serpiente, el cuello; así no queda muy atrás de la cabeza.
        var want = b.SaddleSpine;
        // Nadando: la de agua va por la cabeza y con el cabeceo del jinete.
        // En tierra, como una de tierra: antes la serpiente de agua montada
        // en la orilla quedaba de nariz al suelo (el resorte la empujaba
        // abajo sin parar) y levantaba el lomo y la cola, que temblaban
        // (`criaturas.md` §7.3.8, dueño 0.5.4).
        bool aquatic = l.Genome.Species.Aquatic && b.RideInWater;
        // Por el aire (§4.3.4): volando con el jinete (§20.3) o planeando de
        // verdad (§17.13, §20.4; no en un salto), el cuerpo va en 3D con el
        // jinete y las patas quietas. Antes seguía por el suelo y se dibujaba
        // subido: se sacudía con cada loma de abajo.
        bool flying = MountTuning.Flies(l.Genome.Species) && (a.Mode == MotionMode.Airborne);
        bool gliding = MountTuning.Glides(l.Genome.Species) && a.IsFalling && (!a.Hop);
        bool inAir = flying || gliding;
        if (inAir && (!b.Airborne))
        {
            b.LiftOff(up * _riderAir(l));
        }
        else if ((!inAir) && b.Airborne)
        {
            b.Airborne = false;
        }
        bool free = aquatic || inAir;
        // Por el aire se sigue también la altura: el lomo va justo bajo el
        // jinete (con la altura de montado, que mide hasta los pies, colgaba
        // una pata más abajo y el jinete flotaba).
        if (inAir)
        {
            target = a.Position - (up * b.SaddleRise(TravelerBody.SaddleGap));
        }
        // Las nadadoras, por la cabeza (§7.3.8, `CreatureBody.rideError`).
        var err = b.RideError(target, (aquatic && a.Forward.Length2 > 1e-8) ? a.Forward.Normalized() : fwd);
        if (!free)
        {
            err.Sub(up * err.Dot(up));
        }
        // Lejos (más de 3 u), se la salta bajo el jinete. Las de patas, solo
        // en planta: en un salto el cuerpo sigue en el suelo y se dibuja
        // subido en `_seatRider`; saltarla al aire la dibujaba el doble de
        // alto. Planeando va en el aire de verdad (§4.3.4).
        var gap = target - want;
        if (!free)
        {
            gap.Sub(up * gap.Dot(up));
        }
        if (gap.Length > 3L)
        {
            b.Teleport(b.Center + gap);
            return;
        }
        // Pegando montada (`combate.md` §9.1): el cuerpo se adelanta y la
        // cabeza baja al golpe; el jinete va con el lomo.
        (double Bob, double Dip, double Pitch, double Surge)? hit = (_strike is { } t91_ ? t91_.Pose(l.Genome.Size) : default((double Bob, double Dip, double Pitch, double Surge)?));
        if (hit is not null)
        {
            err.AddScaled(fwd, hit.Value.Surge);
        }
        var v = a.Velocity.Clone();
        if (!free)
        {
            v.Sub(up * v.Dot(up));
        }
        b.DesiredVelocity.SetFrom(v + (err * 6.0));
        // Mira hacia donde mira el jinete, no hacia donde la lleva el resorte
        // (§7.3.8): si se pasa al frenar, corrige de lado o hacia atrás sin
        // dar media vuelta («empieza a girar de la nada»).
        // Las de agua, con el cabeceo del jinete (bucean); las demás, en
        // planta. Sin esto, quieta, la nadadora giraba hacia el resorte y,
        // con la silla en el cuello, daba vueltas en el lugar.
        b.Ridden = true;
        b.FaceTarget = b.Center + ((aquatic ? a.Forward : fwd) * 10.0);
        b.LookTarget = b.HeadPosition + (fwd * 5.0) + WildRide._gaze(fwd, up);
        if (hit is not null)
        {
            b.LookTarget.AddScaled(up, (-hit.Value.Dip) * 5L);
        }
        b.Gesture = BodyGesture.Stand;
        // Planeando, alas (o membrana, o vela) abiertas (§17.13, §20.4); con
        // Espacio se cierran. Volando, baten con el aletazo y planean
        // abiertas entre uno y otro (§20.3); la fuerza del batido sigue al
        // empuje del aletazo (§17.13.1).
        var wings = MountTuning.Abilities(l.Genome);
        // A nivel bate tranquila; subiendo, fuerte; picando, planea (§20.11).
        double work = (a.PitchAngle < -0.1) ? 0.0 : 0.45 + 0.45 * D.Clamp((double)(a.PitchAngle / 0.5), 0.0, 1.0);
        b.FlapDrive = flying ? System.Math.Max(work, D.Clamp((double)(a.Lift / wings.FlapLift), 0.0, 1.0)) : -1.0;
        b.Gliding = flying ? (!l.Genome.Species.Wings) || b.FlapDrive < 0.3 : gliding && (!a.WingsShut);
        // El rebote de los pasos ya va en la silla (§7.3.1).
        Game.CreatureBob = 0.0;
    }

    double _tilt = 0.0;

    /// <summary>
    /// En picada el cuerpo entero va de cabeza, girado sobre la silla
    /// (`mount.md` §23). [f]: los marcos ya dibujados (posición y tres ejes).
    /// </summary>
    void _tiltBody(CreatureControllerLive l, double[] f, FlightState rider, Vector3 up, double dt)
    {
        bool flying = l.Body.Airborne && MountTuning.Flies(l.Genome.Species);
        double want = flying ? D.Clamp((double)(-rider.PitchAngle - 0.35), 0.0, FlightPhysics.SteepestDive) * (FlightPhysics.SteepestDive / (FlightPhysics.SteepestDive - 0.35)) : 0.0;
        _tilt += (want - _tilt) * (1L - System.Math.Exp((-10L) * dt));
        Game.CreatureSteep = (_tilt < 0.01) ? 0.0 : _tilt;
        if (_tilt < 0.01)
        {
            return;
        }
        var ahead = rider.Forward - (up * rider.Forward.Dot(up));
        ahead.Normalize();
        var side = up.Cross(ahead);
        double cos = System.Math.Cos(_tilt), sin = System.Math.Sin(_tilt);
        var o = Game.RiderDrawBase;
        for (long i = 0; i + 2 < f.Length; i += 3)
        {
            bool at = (i % 12) == 0;
            var v = Vector3.Create(f[i] - (at ? o.X : 0L), f[i + 1] - (at ? o.Y : 0L), f[i + 2] - (at ? o.Z : 0L));
            // Rodrigues: de «arriba» hacia adelante.
            var r = (v * cos) + (side.Cross(v) * sin) + (side * (side.Dot(v) * (1L - cos)));
            f[i] = r.X + (at ? o.X : 0L);
            f[i + 1] = r.Y + (at ? o.Y : 0L);
            f[i + 2] = r.Z + (at ? o.Z : 0L);
        }
    }

    /// <summary>Cuánto va el jinete sobre su altura de montado en el suelo (u).</summary>
    public double _riderAir(CreatureControllerLive l)
    {
        var p = Game.LocalState.Rider.Position;
        return System.Math.Max(0.0, p.Length - (Game.FlightWorld.SurfaceRadius(p.Normalized()) + MountTuning.SaddleHeight(l.Genome)));
    }

    /// <summary>
    /// El jinete en la silla real (§7.3.1). Si el jinete va por el aire
    /// (saltó, §7.3.2), primero sube a la montura con él. Luego se mide el
    /// lomo en los marcos dibujados y se le pasa al juego cuánto correr al
    /// jinete, con el cabeceo y el alabeo del lomo.
    /// </summary>
    public void _seatRider(CreatureControllerLive l, double dt)
    {
        var b = l.Body;
        double[] f = l.Shown;
        var rider = Game.LocalState.Rider;
        var up = rider.Position.Normalized();
        double air = _riderAir(l);
        // El cuerpo acomoda las patas del salto (§4.3.2) el próximo paso.
        // Planeando ya va en el aire (§4.3.4): no se sube otra vez.
        bool drawn = l.Genome.Species.Aquatic || b.Airborne;
        b.Lift = drawn ? 0.0 : air;
        if (air > 0.005 && (!drawn))
        {
            for (long o = 0; o + 2 < f.Length; o += 12L)
            {
                f[o] += up.X * air;
                f[o + 1] += up.Y * air;
                f[o + 2] += up.Z * air;
            }
        }
        // Por el aire, el cuerpo dibujado va justo bajo el jinete dibujado
        // (§20.9.6, `seatFramesAt`): picando a 25 FPS la silla quedaba a más de
        // 0,6 × tamaño y el jinete flotaba.
        if (b.Airborne && (!l.Genome.Species.Aquatic))
        {
            b.SeatFramesAt(f, Game.RiderDrawBase, gap: TravelerBody.SaddleGap, most: 1.5 * l.Genome.Size);
        }
        else
        {
            b.FadeSeatFrames(f, dt);
        }
        _tiltBody(l, f, rider, up, dt);
        b.SaddleFrom(f, _seatP, _seatUp, _seatFwd, gap: TravelerBody.SaddleGap);
        var shift = _seatP - Game.RiderDrawBase;
        double most = 0.6 * l.Genome.Size;
        if (shift.Length > most)
        {
            shift.Scale(most / shift.Length);
        }
        Game.CreatureSeatShift.SetFrom(shift);
        // Cabeceo del lomo (+ nariz arriba) y alabeo, respecto del suelo.
        var fwdFlat = _seatFwd - (up * _seatFwd.Dot(up));
        Game.CreatureSeatPitch = System.Math.Atan2(_seatFwd.Dot(up), System.Math.Max(1e-6, fwdFlat.Length));
        // Por el aire, el lomo va a nivel y el cuello queda delante: agachado
        // como en el ave, el jinete se le metía adentro. Se sienta más
        // derecho a medida que sale al aire (§4.3.4).
        // Volando, aleteando o no, igual (§4.3.4, `airAmount`).
        Game.CreatureSeatPitch += GlideSitUp * b.AirAmount;
        var right = up.Cross(_seatFwd);
        right.Normalize();
        Game.CreatureSeatBank = System.Math.Asin(D.Clamp((double)_seatUp.Dot(right), -1.0, 1.0));
        Game.CreatureSeatBank += WildRide._lean;
        // El golpe montado se siente en la silla (§9.1).
        if ((_strike is { } t94_ ? t94_.Pose(l.Genome.Size) : default((double Bob, double Dip, double Pitch, double Surge)?)) is var s92_ && s92_ is { } t93_ && t93_ is var hit)
        {
            Game.CreatureSeatPitch -= hit.Pitch;
            Game.CreatureBob = hit.Bob;
        }
        Game.CreatureGirth = b.SaddleGirth;
        Game.CreatureSection = b.RideSection;
        // Lo alto de la cabeza: en 1.ª la vista pasa por encima (§7.3.3).
        var o95_ = (Game.CreatureHeadTop ??= new Vector3(default(Vector3.CtorZero)));
        o95_.SetFrom(b.HeadPosition);
        if (_tilt >= 0.01)
        {
            // Con el cuerpo de cabeza la cabeza queda adelante, no tapando.
            o95_.SetFrom(Game.RiderDrawBase);
        }
        o95_.AddScaled(up, b.HeadRadius);
    }

    /// <summary>El medio ancho de [l] para el camino (§7.2.3), caderas incluidas.</summary>
    public static double _halfWidth(CreatureControllerLive l)
    {
        return l.Body.HalfWidth;
    }

    /// <summary>
    /// Si [l], de pie en el suelo [g], tocaría algo sólido: a la altura de
    /// las patas y a la del lomo, con [share] de su medio ancho (§7.2.3:
    /// el camino prueba 0,6; dónde aparecer, el entero).
    /// </summary>
    public bool _bodyBlocked(CreatureControllerLive l, Vector3 g, double share = 1.0)
    {
        var up = g.Normalized();
        double w = _halfWidth(l);
        double r = w * share;
        double back = System.Math.Max(w + 0.05, l.Genome.LegLength * 0.85);
        return (_solidAt(g + (up * (r + 0.02)), r) is not null) || (_solidAt(g + (up * back), r) is not null);
    }

    /// <summary>
    /// Un paso del camino de [l] a [goal] (§7.2.3): la dirección, o null
    /// (sin camino o derecho).
    /// </summary>
    public Vector3 _routeStep(CreatureControllerLive l, Vector3 goal, Vector3 up, double dt)
    {
        double w = _halfWidth(l);
        var world = _world;
        return l.Route.Steer(dt, from: l.Body.Center, goal: goal, up: up, cell: D.Clamp((double)w, 0.25, 0.6), blocked: (Vector3 g) => _bodyBlocked(l, g, share: SolidRoute.WidthShare), ground: world.GroundPoint);
    }

    /// <summary>
    /// Dónde aparece [l] a tu lado (§7.2.3): el primer lugar libre a 2 u
    /// de [me] (8 direcciones); si no hay, el de siempre.
    /// </summary>
    public Vector3 _freeNear(CreatureControllerLive l, Vector3 me)
    {
        var up = me.Normalized();
        var t = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (t.Length2 < 1e-6)
        {
            t = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        t.Normalize();
        var s = up.Cross(t);
        s.Normalize();
        for (long k = 0; k < 8; k++)
        {
            double a = (k * System.Math.PI) / 4L;
            var g = _world.GroundPoint(me + (((t * System.Math.Cos(a)) + (s * System.Math.Sin(a))) * 2.0));
            if (!_bodyBlocked(l, g))
            {
                return g;
            }
        }
        return _groundNear(me, 2.0);
    }

    public Vector3 _groundNear(Vector3 me, double off)
    {
        var up = me.Normalized();
        var t = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (t.Length2 < 1e-6)
        {
            t = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        t.Normalize();
        return _world.GroundPoint(me + (t * off));
    }

    /// <summary>
    /// Nada flota sobre las criaturas (dueño, 2026-12-30): lo que puedes hacer
    /// va bajo la mira y los corazones, en el aviso al darle de comer.
    /// </summary>
    public DartList<(Vector3 At, double Far, string Name)> _tags()
    {
        var me = Game.LocalState.Rider.Position;
        var @out = D.Build(new DartList<(Vector3 At, double Far, string Name)>(), l96_ =>
        {
            if ((ExtraTags is { } t97_ ? t97_() : default(DartList<(Vector3 At, double Far, string Name)>)) is { } s98_) l96_.AddAll(s98_);
        });
        return @out;
    }

    public void _say(string line, string detail = null)
    {
        Hud.Value = (Detail: detail, Line: line);
        _hudUntil = _clock + 3.5;
    }

    public static string _num(long n)
    {
        return DartString.PadLeft(D.S(n), 3L, "0");
    }

    /// <summary>0 de día, 1 de noche (con el crepúsculo en el medio).</summary>
    public static double _nightness(double hour)
    {
        // Sale el sol ~6, se pone ~19.
        if (hour >= 7L && hour <= 18L)
        {
            return 0.0;
        }
        if (hour >= 20L || hour <= 5L)
        {
            return 1.0;
        }
        if (hour < 7L)
        {
            return (7L - hour) / 2L;
        }
        return (hour - 18L) / 2L;
    }
}
