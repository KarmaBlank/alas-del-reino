// Traducido de features/combat/presentation/combat_controller.dart.
#nullable disable
namespace Worldloom.Features.Combat.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>Una pelea abierta en esta PC.</summary>
public partial class Fight
{
    public readonly FightZone Zone;
    public ActionFight FightValue;
    /// <summary>La lleva esta PC (anfitrión o solo): piensa a las salvajes.</summary>
    public readonly bool Host;
    /// <summary>Combatiente salvaje → criatura (la clave es la misma, salvo duelos).</summary>
    public readonly DartMap<string, string> WildKeys;
    /// <summary>Eventos que el anfitrión todavía no mandó.</summary>
    public readonly DartList<FightEvent> Unsent = new DartList<FightEvent>();
    public double SentAt = -1.0;
    /// <summary>
    /// Marcas de las preparaciones en curso: salvaje → (marca, radio,
    /// desde, dura).
    /// </summary>
    public readonly DartMap<string, (Vector3, double, double, double)> Marks = new DartMap<string, (Vector3, double, double, double)>();
    /// <summary>Las técnicas cuyo proyectil ya salió (§18.8).</summary>
    public readonly DartSet<string> Bolted = new DartSet<string>();
    /// <summary>Duelo (`aldeas_y_liga.md` §8): avisa al terminar.</summary>
    public readonly System.Action<bool, DartSet<string>> OnEnd;
    public bool Finished = false;
    public readonly DartSet<string> EverInside = new DartSet<string>();

    public Fight(FightZone zone, ActionFight fight, DartMap<string, string> wildKeys, bool host, System.Action<bool, DartSet<string>> onEnd = null)
    {
        this.Zone = zone;
        this.FightValue = fight;
        this.WildKeys = wildKeys;
        this.Host = host;
        this.OnEnd = onEnd;
    }
}

/// <summary>
/// Conecta el combate de acción al juego (`combate.md` v2): el arma en la
/// mano, el arco, el equipo, las peleas en tiempo real en su zona, la
/// criatura que pelea sola, la montura, las nocturnas y la sala. Se
/// engancha al cuadro de las criaturas.
/// </summary>
public partial class CombatController : DuelHost
{
    /// <summary>El de la partida (para las fotos con `--prueba`).</summary>
    public static CombatController Live;
    /// <summary>
    /// Lo que trabaja con el clic (llenar y echar el balde, regar, arar;
    /// `water.md` §12.4, `granja.md`): fuera de una pelea el clic es suyo,
    /// aunque haya salvajes o cosas cerca (`combate.md` §18.28).
    /// </summary>
    public static readonly DartSet<string> _workTools = DartSet<string>.Of(new string[] { LiquidItems.Balde, LiquidItems.BaldeAgua, FarmItems.Regadera, FarmItems.Azada });
    /// <summary>Es solo arma: el clic siempre pega (las de la forja también).</summary>
    static bool IsPureWeapon(string id) => _pureWeapons.Contains(id) || ForgedBlade.Of(id) is not null;
    public static readonly DartSet<string> _pureWeapons = DartSet<string>.Of(new string[] { CombatItems.Espada, CombatItems.EspadaEscudo, CombatItems.Mandoble, CombatItems.Lanza, CombatItems.Maza });
    public const double ChaseRest = 45.0;
    public static readonly DartList<string> _clearingKeys = DartList<string>.Unmodifiable(new string[]
    {
        "claro_muneco_a",
        "claro_muneco_b",
        "claro_brazo",
        "claro_diana",
    });
    /// <summary>
    /// La de ritmo no te sigue lejos (§18.15): si te alejas más de
    /// [rhythmLeash] u de donde apareció, se guarda sola.
    /// </summary>
    public const double RhythmLeash = 15.0;
    /// <summary>Solo medidas: cada golpe mío y cada uno que recibo.</summary>
    public static DartList<string> HitLog;
    public static System.Action OnHit;
    public const double MarkTime = 2.5;
    /// <summary>A cuánto (u, por la mirada) nace la flecha en 1.ª persona.</summary>
    public const double ShotStart = 0.6;
    /// <summary>A cuánto (u) del cuerpo se recoge una flecha clavada.</summary>
    public const double PickReach = 0.9;
    public const double AimReachMax = 60.0;
    /// <summary>Cuánto dura la estela del impulso (s).</summary>
    public const double WindWakeTime = 0.45;
    /// <summary>Cuánto antes del impacto sale el proyectil de la técnica (s).</summary>
    public const double BoltLead = 0.35;
    /// <summary>Hasta dónde llega una garra o un hocico fuera de sus esferas (u).</summary>
    public const double ClawReach = 0.4;
    public const double GearResend = 4.0;
    /// <summary>
    /// El cuadro de combate más caro desde que se puso en 0 (µs; la foto
    /// de la cueva lo anota, `picar.md` §5).
    /// </summary>
    public long WorstFrameUs = 0;
    public readonly WorldGame Game;
    public readonly CoopController Coop;
    public readonly CreatureController Creatures;
    public readonly CampController Camp;
    public readonly FightZoneView View = new FightZoneView();
    public readonly FightZones Zones = new FightZones();
    public readonly DartMap<long, Fight> _fights = new DartMap<long, Fight>();
    /// <summary>El HUD del combate (null si no hay nada que mostrar).</summary>
    public readonly ValueNotifier<CombatView> Hud = new ValueNotifier<CombatView>(null);
    /// <summary>Las 3 casillas (§6), para la esquina del HUD.</summary>
    public readonly ValueNotifier<GearView> Gear = new ValueNotifier<GearView>(new GearView());
    /// <summary>
    /// La pose de la mano del arma (§4.6), para la vista de mano de la fase 3
    /// y el brazo del viajero. Cambia cada cuadro (no reconstruye widgets).
    /// </summary>
    public WeaponPose Pose = WeaponPose.Rest;
    /// <summary>
    /// Sacudida de la cámara al conectar (§4.6): (giro, cabeceo) en rad. La
    /// engancha la página cuando la cámara la tiene.
    /// </summary>
    public System.Action<double, double> OnCameraKick;
    /// <summary>Cada parry suma uno: el HUD hace el destello blanco (§4.4).</summary>
    public readonly ValueNotifier<long> Flash = new ValueNotifier<long>(0L);
    /// <summary>Las barras grandes de abajo a la izquierda (§4.1.1).</summary>
    public readonly ValueNotifier<PlayerBars> Bars = new ValueNotifier<PlayerBars>(new PlayerBars());
    /// <summary>
    /// La tensión del arco para la mira que se cierra (−1 sin arco en la
    /// mano, §17.3). Cambia cada cuadro, sin reconstruir el HUD entero.
    /// </summary>
    public readonly ValueNotifier<double> Aim = new ValueNotifier<double>(-1.0);
    /// <summary>Cada flecha que acierta suma uno: el hit-marker (§17.3).</summary>
    public readonly ValueNotifier<long> HitMark = new ValueNotifier<long>(0L);
    /// <summary>
    /// Los números de daño de tus golpes (§18.5): saltan junto a la mira y
    /// se van en 1 s.
    /// </summary>
    public readonly ValueNotifier<DartList<DamagePop>> Pops = new ValueNotifier<DartList<DamagePop>>(new DartList<DamagePop>());
    public long _popId = 0;
    /// <summary>
    /// Las piezas de práctica por clave: el muñeco de F7 (§18.5) y las
    /// del claro de práctica (`tutorial_combate.md` §2). No entran en
    /// ninguna pelea ni en la red.
    /// </summary>
    public readonly DartMap<string, Prop> _props = new DartMap<string, Prop>();
    /// <summary>El circuito de combate (lo da la guía) y a quién avisar si avanzó.</summary>
    public System.Func<CombatCourse> Course;
    public System.Action OnCourse;
    /// <summary>Resaltar las barras (el último paso del circuito).</summary>
    public System.Func<bool> HighlightBars;
    /// <summary>El último acierto fue a tope (el hit-marker sale dorado).</summary>
    public bool HitMarkFull = false;
    /// <summary>
    /// Retroceso de las salvajes que golpeé (§4.6): hacia dónde, a qué
    /// rapidez y hasta cuándo.
    /// </summary>
    public readonly DartMap<string, (Vector3 Dir, double Speed, double Until)> _knock = new DartMap<string, (Vector3 Dir, double Speed, double Until)>();
    /// <summary>
    /// El daño que les hice (id del luchador → daño y cuándo), para el
    /// número junto a su barra (§4.6).
    /// </summary>
    public readonly DartMap<string, (long, double)> _dealt = new DartMap<string, (long, double)>();
    public bool _wasDodging = false;
    /// <summary>La salvaje de práctica que espera entrar en pelea (§4.8).</summary>
    public string _practice;
    public double _practiceT = 0.0;
    /// <summary>La de práctica es la de ritmo (F8, §18.10).</summary>
    public bool _practiceRhythm = false;
    /// <summary>
    /// Dónde se pidió la de práctica (el suelo a 3 u delante, F8): la de
    /// ritmo se queda ahí.
    /// </summary>
    public Vector3 _practiceSpot;
    // ── El jugador (§4, §5, §6) ──
    public readonly global::Worldloom.Features.Combat.Domain.Melee Melee = new global::Worldloom.Features.Combat.Domain.Melee();
    public readonly BowDraw Bow = new BowDraw();
    /// <summary>La flecha elegida con R (null: la normal).</summary>
    public string ArrowItem;
    public readonly ArrowFlight Arrows = new ArrowFlight();
    // La magia (§17.4–17.6).
    public readonly global::Worldloom.Features.Combat.Domain.Mana Mana = new global::Worldloom.Features.Combat.Domain.Mana();
    public readonly global::Worldloom.Features.Combat.Domain.SpellHand SpellHand = new global::Worldloom.Features.Combat.Domain.SpellHand();
    public readonly SpellBolts Bolts = new SpellBolts();
    /// <summary>El hechizo elegido (R / Mayús+R).</summary>
    public string Spell;
    /// <summary>El Aura escudo: lo que absorbe y cuánto le queda (s).</summary>
    public double Aura = 0.0;
    /// <summary>El Aura escudo: lo que absorbe y cuánto le queda (s).</summary>
    public double AuraLeft = 0.0;
    /// <summary>La Caída lenta: cuánto le queda (s).</summary>
    public double _slowFall = 0.0;
    public global::Worldloom.Features.Combat.Domain.Equipment Equipment = new global::Worldloom.Features.Combat.Domain.Equipment();
    public readonly CombatStep _step = new CombatStep();
    public readonly CombatStore _store = new CombatStore();
    public bool _attackHeld = false;
    public bool _blockHeld = false;
    public bool _cancelBow = false;
    /// <summary>Arco: clic derecho mantenido apunta (zoom y mira, §18.3).</summary>
    public bool _aiming = false;
    /// <summary>El empujón del escudo al hacer parry (1 → 0).</summary>
    public double _shove = 0.0;
    public double _lastClock = 0.0;
    public double _clock = 0.0;
    public double _hudAcc = 0.0;
    public double _netAcc = 0.0;
    public double _farAcc = 0.0;
    public double _mountDodge = 0.0;
    public double _blockKick = 0.0;
    /// <summary>
    /// El arma rebota al conectar y la mano se desacomoda al recibir
    /// (§4.6.1): 1 → 0.
    /// </summary>
    public double _bounce = 0.0;
    /// <summary>
    /// El arma rebota al conectar y la mano se desacomoda al recibir
    /// (§4.6.1): 1 → 0.
    /// </summary>
    public double _knockHand = 0.0;
    /// <summary>Agotado, con fundido (0–1), y la próxima respiración (s).</summary>
    public double _tired = 0.0;
    /// <summary>Agotado, con fundido (0–1), y la próxima respiración (s).</summary>
    public double _pantT = 0.0;
    /// <summary>El tirón del arco al soltar (1 → 0, §4.6).</summary>
    public double _bowRelease = 0.0;
    /// <summary>
    /// Un clic que ningún paso fijo vio todavía (§4.6): apretar y soltar en
    /// el mismo cuadro igual golpea.
    /// </summary>
    public bool _attackTap = false;
    /// <summary>
    /// Los tiros de alcance de `--foto-flecha` (§5): cuánto falta para
    /// soltar el clic (&lt; 0: nada) y desde dónde se tiró.
    /// </summary>
    public double _rangeHold = -1.0;
    public Vector3 _rangeFrom;
    public readonly DartList<string> _log = new DartList<string>();
    /// <summary>Flecha → salvaje que se miraba al soltarla (fuera de una pelea).</summary>
    public readonly DartMap<long, string> _arrowAim = new DartMap<long, string>();
    public DartList<(Vector3 Center, string Key, double Radius)> _arrowTargets = new DartList<(Vector3 Center, string Key, double Radius)>();
    /// <summary>
    /// Blancos de flecha de otros sistemas (la granja, `granja.md` §5.3)
    /// cerca de un punto, y quién atiende su golpe (true si era suyo).
    /// </summary>
    public System.Func<Vector3, DartList<(Vector3 Center, string Key, double Radius)>> ExtraArrowTargets;
    public System.Func<string, Vector3, bool> OnExtraArrowHit;
    /// <summary>
    /// El fuego (`fuego.md` §5): lo que prende las flechas cerca de un
    /// punto, y prender el suelo donde cae una encendida (true si prendió).
    /// </summary>
    public System.Func<Vector3, double, DartList<(Vector3 Center, double Radius)>> FireSources;
    public System.Func<Vector3, bool> IgniteAt;
    /// <summary>
    /// Si hay agua de celdas (lagos, canales, `water.md` §12) en un punto:
    /// la flecha que entra se hunde (§18.30).
    /// </summary>
    public System.Func<Vector3, bool> CellWaterAt;
    /// <summary>
    /// Tajos en curso (territoriales y nocturnas, §2.1), con la meta que se
    /// reusa cada cuadro.
    /// </summary>
    public readonly DartMap<string, (WildStrike, CombatDrive)> _strikes = new DartMap<string, (WildStrike, CombatDrive)>();
    /// <summary>Metas de los cuerpos en pelea (una por criatura, se reusan).</summary>
    public readonly DartMap<string, CombatDrive> _drives = new DartMap<string, CombatDrive>();
    /// <summary>Aguante de las criaturas del jugador fuera de pelea (por semilla).</summary>
    public readonly DartMap<long, double> _hp = new DartMap<long, double>();
    /// <summary>Invitado: ya pidió entrar a esta zona (espera al anfitrión).</summary>
    public long? _askedJoin;
    /// <summary>Lo que estaba en la mano (para cambiar el perfil del arma).</summary>
    public string _lastHeld = "-";
    /// <summary>
    /// Los combos con tu montura (§17.10): la caída, el tiempo bala, el
    /// rescate del ave y el +25 %. Se serializa para el coop.
    /// </summary>
    public readonly AerialCombo Air = new AerialCombo();
    /// <summary>Flechas soltadas cayendo (su acierto es un tiro en el aire).</summary>
    public readonly DartSet<long> _airShots = new DartSet<long>();
    /// <summary>El tajo de ahora es un golpe en caída (y aún no dio la recompensa).</summary>
    public bool _cutPlunge = false;
    /// <summary>Embestidas: la última a cada salvaje y dónde iba la montura.</summary>
    public readonly DartMap<string, double> _rammedAt = new DartMap<string, double>();
    public Vector3 _ramFrom;
    /// <summary>Tensando o cargando en el paso anterior (para el tiempo bala).</summary>
    public bool _wasCharging = false;
    /// <summary>Lo guardado (null hasta cargar o si no había archivo).</summary>
    public CombatSave Saved;
    /// <summary>Avisa al cargar (con null si era una partida sin `combate.json`).</summary>
    public System.Action<CombatSave> OnLoaded;
    public BirdStatus _birdSaved;
    /// <summary>Para avisar una vez al quedarse con hambre.</summary>
    public bool _wasStarving = false;
    // ── Voladoras que te persiguen (§17.10, §18.19) ────────────────────
    public double _chaseAcc = 0.0;
    /// <summary>
    /// Las que ya salieron a perseguirte y cuándo (s del reloj): no
    /// vuelven a salir hasta [chaseRest] después.
    /// </summary>
    public readonly DartMap<string, double> _chased = new DartMap<string, double>();
    /// <summary>Hacia dónde miran las fotos de hechizos.</summary>
    public Vector3 _spellHeading;
    /// <summary>Hacia dónde mira el guion de `--foto-flecha` sin árbol.</summary>
    public Vector3 _photoHeading;
    /// <summary>El tronco que mira el guion de `--foto-flecha` (§18.32).</summary>
    public Vector3 _photoTree;
    /// <summary>
    /// Los tiers de `--foto-flecha-tiers`: el rumbo de las salvas y la
    /// cámara de costado.
    /// </summary>
    public Vector3 _tierF;
    /// <summary>
    /// Los tiers de `--foto-flecha-tiers`: el rumbo de las salvas y la
    /// cámara de costado.
    /// </summary>
    public Vector3 _tierEye;
    /// <summary>
    /// Los tiers de `--foto-flecha-tiers`: el rumbo de las salvas y la
    /// cámara de costado.
    /// </summary>
    public Vector3 _tierAt;
    /// <summary>
    /// Lo que comieron las criaturas de cada jugador (`pesca_y_cocina.md`
    /// §6.5); lo leen todas las peleas.
    /// </summary>
    public readonly DartMap<string, FightMeal> _meals = new DartMap<string, FightMeal>();
    public FightMeal _mealSent = FightMeal.None;
    public double _mealSentAt = -100.0;
    /// <summary>El empujón que me dio un golpe (§18.10): velocidad y hasta cuándo.</summary>
    public Vector3 _shoveVel = new Vector3(default(Vector3.CtorZero));
    public double _shoveUntil = 0.0;
    /// <summary>
    /// El tajo en curso (§18.8): se resuelve por contacto mientras dura la
    /// fase activa.
    /// </summary>
    public MeleeStrike _cut;
    public PlayerHit _cutHit;
    public readonly DartSet<string> _cutTouched = new DartSet<string>();
    public Vector3 _cutHand;
    public Vector3 _cutTip;
    /// <summary>La hoja visible del paso anterior (para la estela, §18.16).</summary>
    public Vector3 _edgeGrip;
    /// <summary>La hoja visible del paso anterior (para la estela, §18.16).</summary>
    public Vector3 _edgeTip;
    /// <summary>La hoja de verdad del paso anterior (mundo).</summary>
    public Vector3 _realGrip;
    /// <summary>La hoja de verdad del paso anterior (mundo).</summary>
    public Vector3 _realTip;
    public MeleePhase _phaseWas = MeleePhase.Idle;
    public double _stepLeft = 0.0;
    public double _stepSpeed = 0.0;
    public Vector3 _stepDir = new Vector3(default(Vector3.CtorZero));
    /// <summary>Hasta cuándo la hoja está clavada (§3.3).</summary>
    public double _stuckUntil = 0.0;
    /// <summary>
    /// Lo último que tocó la hoja (para las medidas): cuánto le faltaba o
    /// sobraba hasta el cuerpo (u) y cuánto anduvo el paso corto.
    /// </summary>
    public (double Gap, double Step)? DebugContact;
    public double _stepped = 0.0;
    /// <summary>Pasos fijos hasta volver a mirar.</summary>
    public long _stepLook = 0;
    /// <summary>
    /// Las marcas de luz donde entró la hoja (`golpes_reales.md` §3.5): van
    /// pegadas a la parte tocada y se apagan solas. Sin sangre.
    /// </summary>
    public readonly DartList<(double Big, string Key, Vector3 Off, long Part, double Until)> _marks = new DartList<(double Big, string Key, Vector3 Off, long Part, double Until)>();
    /// <summary>El próximo número de daño mío sale grande: tocó la cabeza (§18.12).</summary>
    public double _headPopUntil = -1.0;
    /// <summary>
    /// Daño que me llega: primero lo absorbe el Aura (§17.6).
    /// De dónde vino el último golpe (para la marca de dirección, §18.4).
    /// </summary>
    public Vector3 _hurtFrom;
    /// <summary>
    /// Cada golpe recibido: la viñeta roja del borde y su dirección (0 =
    /// de frente, + a la derecha, en radianes).
    /// </summary>
    public readonly ValueNotifier<long> Hurt = new ValueNotifier<long>(0L);
    public double HurtAngle = 0.0;
    /// <summary>
    /// El Soplo (`balsa_y_viento.md` §5): de dónde y hacia dónde. Lo
    /// engancha quien mueve las balsas y lo que flota.
    /// </summary>
    public System.Action<Vector3, Vector3> OnBlow;
    /// <summary>
    /// La carga en 3.ª persona (§18.31): motas del color que caen hacia la
    /// luz de la mano del cuerpo, más seguido cuanto más cargada.
    /// </summary>
    public double _gatherDue = 0.0;
    public double _windLeft = 0.0;
    public double _windEvery = 0.0;
    /// <summary>Las luces breves de los impactos (≤ 2, §18.31).</summary>
    public readonly DartList<SpellLight> _spellLights = new DartList<SpellLight>();
    /// <summary>
    /// Cuándo se cansó cada cuerpo, cuáles ya golpearon el suelo y cuándo
    /// resopla la próxima vez la gastada (§18.13).
    /// </summary>
    public readonly DartMap<string, double> _downAt = new DartMap<string, double>();
    /// <summary>
    /// Cuándo se cansó cada cuerpo, cuáles ya golpearon el suelo y cuándo
    /// resopla la próxima vez la gastada (§18.13).
    /// </summary>
    public readonly DartMap<string, double> _breathAt = new DartMap<string, double>();
    public readonly DartSet<string> _downThud = new DartSet<string>();
    /// <summary>
    /// El golpe de una salvaje cae sobre mí: mi PC decide (§4.4, §11).
    /// Cuándo me resolví el último golpe de cada salvaje (por su id): cada
    /// golpe se resuelve una sola vez (§18.15).
    /// </summary>
    public readonly DartMap<string, double> _impactAt = new DartMap<string, double>();
    // ── Nocturnas (§10) ─────────────────────────────────────────────────
    public double _nightAcc = 0.0;
    // Lo puesto sobre el viajero y en el coop (§18.34).
    public (string, string)? _gearSent;
    public double _gearAcc = 0.0;
    // La carga de hechizo en el coop (§18.33).
    public readonly ChargeSender _chargeSender = new ChargeSender();
    public readonly global::Worldloom.Features.Combat.Domain.RemoteCharges RemoteCharges = new global::Worldloom.Features.Combat.Domain.RemoteCharges();
    public readonly DartMap<long, double> _remoteGather = new DartMap<long, double>();
    public readonly DartMap<long, double> _remoteOrb = new DartMap<long, double>();
    /// <summary>Ya avisó que la montura se cansa (§9.2).</summary>
    public bool _mountWarned = false;

    public CombatController(WorldGame game, CoopController coop, CreatureController creatures, CampController camp)
    {
        this.Game = game;
        this.Coop = coop;
        this.Creatures = creatures;
        this.Camp = camp;
        Live = this;
        System.Action<double> previous = Game.OnCreatureFrame;
        Game.OnCreatureFrame = (double dt) =>
        {
            if (previous is { } t1_) t1_(dt);
            var sw = new DartStopwatch();
            sw.Start();
            _frame(Game.Held(dt));
            long us = sw.ElapsedMicroseconds;
            if (us > WorstFrameUs)
            {
                WorstFrameUs = us;
            }
        };
        System.Action<long, DartMap<string, object>> prevGame = Coop.OnGame;
        Coop.OnGame = (long from, DartMap<string, object> data) =>
        {
            if (!_onGame(from, data))
            {
                if (prevGame is { } t2_) t2_(from, data);
            }
        };
        var o3_ = Creatures;
        o3_.OnTame = ((string key, TameMode mode, Vector3 at) =>
        {
            var s = Coop.Session;
            if ((s is not null) && (!s.IsHost))
            {
                s.SendGame(CombatNet.Tame(key, mode, DartList<double>.Of(new double[] { at.X, at.Y, at.Z })));
            }
        });
        o3_.OnWarn = _onWarn;
        o3_.ExtraTags = _tags;
        o3_.NoFights = _peaceful;
        Game.Scene.Add(View.Root);
        Camp.LightHooks.Add(_spellLightsFor);
        Camp.ArrowHeld = () => ArrowNow;
        // Las clavadas en madera se guardan con el mundo y viajan al que
        // entra (§18.30, `coop.md`).
        Camp.WorldExtra("flechas", save: _lodgedJson, load: _loadLodged);
        _load();
    }

    public void _pop(long value, bool strong = false, string tag = "", Vector3 from = null)
    {
        if (value <= 0)
        {
            return;
        }
        double now = _clock;
        Pops.Value = D.Build(new DartList<DamagePop>(), l4_ =>
        {
            foreach (var p in ((DartList<DamagePop>)(object)Pops.Value))
            {
                if (now - p.At < DamagePop.Life)
                {
                    l4_.Add(p);
                }
            }
            var (element, affinity) = ActionFight.ReadTag(tag);
            l4_.Add(new DamagePop((++_popId), value, now, strong: strong || affinity > 0) { Element = element, Affinity = affinity, At3 = from?.Clone() });
        });
    }

    /// <summary>La reacción va junto al número que la causó: el último que salió.</summary>
    void _popReaction(string name)
    {
        var list = (DartList<DamagePop>)(object)Pops.Value;
        if (list.IsEmpty || _clock - list[list.Length - 1].At > 0.1)
        {
            return;
        }
        var p = list[list.Length - 1];
        Pops.Value = D.Build(new DartList<DamagePop>(), l =>
        {
            for (long i = 0; i < list.Length - 1; i++) l.Add(list[i]);
            l.Add(new DamagePop(++_popId, p.Value, p.At, strong: true) { Element = p.Element, Affinity = p.Affinity, At3 = p.At3, Word = name });
        });
    }

    /// <summary>Lejos de la mira: su número va sobre ella (el rayo que saltó a otra).</summary>
    bool _aside(Vector3 at) => (at - _eye).Normalized().Dot(_lookDir()) < 0.9;

    /// <summary>Un punto del mundo, en px desde el centro de la pantalla.</summary>
    public Offset OnScreen(Vector3 at)
    {
        const double w = 1600, h = 900;
        var (behind, x, y) = Game.Project(at, w, h);
        return behind ? null : new Offset(x - w / 2, y - h / 2);
    }

    /// <summary>El rayo corre por el agua: se ve el camino, y si estás adentro te llega.</summary>
    void _shockSeen(Fight f, FightEvent e)
    {
        var from = f.FightValue.Fighters[e.Actor];
        if (from is null || e.At is null) return;
        var up = from.Pos.Normalized();
        bool me = e.Target == $"j:{_me}";
        var to = me ? _myPos : f.FightValue.Fighters[e.Target]?.Pos;
        if (to is null) return;
        var color = SpellColor(Spells.ById(Spells.Rayo));
        // Por la superficie: es el agua la que lo lleva.
        Vector3 Top(Vector3 p) => Creatures.WaterDepthAt(p) is > 0 and var wet ? p.Normalized() * (Game.FlightWorld.SurfaceRadius(p.Normalized()) + wet + 0.05) : p + up * 0.05;
        View.Arc(Top(from.Pos), Top(to), color, width: 0.03, bend: 0.12);
        View.Ring(Top(to), up, color, radius: 0.7, time: 0.35);
        View.Streaks(Top(to), up, color, n: 10, speed: 2.6, lift: 0.7, fall: 6, life: 0.4, size: 0.022, stretch: 4);
        GameSounds.Combat(SfxKind.SpellZap, gain: 0.6, pitch: 1.25);
        if (me && e.Value > 0) _hurt(e.Value, from: from.Pos);
    }

    public Vector3 _propCenter(string key)
    {
        return (_props[key] is { } t5_ ? t5_.Center : default(Vector3));
    }

    /// <summary>
    /// Le pasa algo al circuito y avisa si avanzó o si subió un contador
    /// (la tarjeta lo muestra).
    /// </summary>
    public void _courseDid(System.Func<CombatCourse, bool> act)
    {
        var c = (Course is { } t6_ ? t6_() : default(CombatCourse));
        if (c is null)
        {
            return;
        }
        long rev = c.Revision;
        if (act(c) || (c.Revision != rev))
        {
            if (OnCourse is { } t7_) t7_();
        }
    }

    /// <summary>Sacude la cámara del juego (y avisa a quien escuche).</summary>
    public void _kick(double yaw, double pitch)
    {
        Game.CameraKick(yaw, pitch);
        if (OnCameraKick is { } t8_) t8_(yaw, pitch);
    }

    /// <summary>`--medir`: sin peleas (§2), para medir siempre lo mismo.</summary>
    public static bool _peaceful
    {
        get => WorldGame.Autopilot;
    }

    public string _me
    {
        get => $"{((Coop.Session is { } t9_ ? ((long?)t9_.LocalId) : default(long?)) ?? 0)}";
    }

    public bool _host
    {
        get => (Coop.Session is null) || Coop.Session.IsHost;
    }

    public Vector3 _myPos
    {
        get => Game.LocalState.Rider.Position;
    }

    /// <summary>Montado en algo (criatura o ave).</summary>
    public bool _riding
    {
        get => Creatures.Riding || Game.LocalState.Mounted;
    }

    /// <summary>
    /// Montado con arco o bastón en la mano: el jinete dispara o lanza
    /// con las teclas de siempre (§17.10.4); la montura sigue con Q.
    /// </summary>
    public bool _riderRanged
    {
        get
        {
            if (!_riding)
            {
                return false;
            }
            var w = Weapons.Of(_held);
            return w.IsBow || w.IsCaster;
        }
    }

    /// <summary>
    /// Montado con un arma cuerpo a cuerpo (§17.10.4, parte 2): el clic es
    /// el tajo del jinete (de lado, desde la silla, con más alcance); el
    /// clic derecho y Q siguen siendo de la montura (no hay bloqueo
    /// montado).
    /// </summary>
    public bool _riderMelee
    {
        get => _riding && IsPureWeapon(_held);
    }

    /// <summary>Montado sin arma: clic y clic derecho son de la montura.</summary>
    public bool _mountFights
    {
        get => _riding && (!_riderRanged) && (!_riderMelee);
    }

    /// <summary>
    /// Cuánto más llega el tajo desde la silla (u): la montura te sube y
    /// te aleja del suelo.
    /// </summary>
    public double _saddleReach
    {
        get => _riding ? 0.6 + 0.5 * _mountSize : 0.0;
    }

    /// <summary>Guardia rota (§4.1): no esquiva.</summary>
    public bool Stunned
    {
        get => Melee.GuardBroken && Melee.Stagger > 0L;
    }

    /// <summary>Lo que camina mientras carga, bloquea o tensa (y la armadura).</summary>
    public double WalkFactor
    {
        get => System.Math.Min(Melee.MoveFactor, Bow.MoveFactor) * (SpellHand.Charging ? (double)(0.5) : (double)(1L)) * Equipment.WalkFactor;
    }

    /// <summary>La pelea donde estoy dentro (null si ninguna).</summary>
    public Fight _mine
    {
        get
        {
            foreach (var f in _fights.Values)
            {
                if ((!f.Finished) && f.FightValue.Players.ContainsKey(_me))
                {
                    return f;
                }
            }
            return null;
        }
    }

    public void Dispose()
    {
        if (D.Identical(Live, this))
        {
            Live = null;
        }
        foreach (var f in _fights.Values)
        {
            _release(f);
        }
        Game.Scene.Remove(View.Root);
    }

    public async Task _load()
    {
        var s = await _store.Load();
        bool old = (s is null) && (await _store.OldGame());
        Saved = s ?? new CombatSave();
        var bird = Saved.BirdStatus(oldGame: old);
        Game.SetBirdStatus(bird);
        _birdSaved = bird;
        if (s is null)
        {
            Saved.Bird = CombatSave.BirdName(bird);
            _save();
        }
        Equipment = Saved.Equipment;
        _hp.AddAll(Saved.Hp);
        Mana.Value = Saved.Mana ?? global::Worldloom.Features.Combat.Domain.Mana.Max;
        Spell = Saved.Spell;
        ArrowItem = Saved.Arrow;
        Aura = Saved.Aura;
        AuraLeft = Saved.AuraTime;
        if (OnLoaded is { } t10_) t10_(s);
        _syncGear();
    }

    /// <summary>El ave cambió (domada, a descansar o de vuelta): se guarda.</summary>
    public void _watchBird()
    {
        var b = Game.BirdStatus;
        if ((_birdSaved is null) || (b == _birdSaved) || WorldGame.Autopilot)
        {
            return;
        }
        _birdSaved = b;
        if (Saved is { } t11_) t11_.Bird = CombatSave.BirdName(b);
        _save();
    }

    /// <summary>
    /// E con el ave salvaje al lado: 3 bayas y es tuya (`mount.md` §16).
    /// El nivel de una salvaje según dónde está (`progreso_doma.md` §5).
    /// </summary>
    public long _wildLevel(CreatureGenome g, Vector3 at)
    {
        // Lo fuerte se ve en el cuerpo (`companeras_v2.md` §4).
        return BodyGrade.Of(g);
    }

    public bool FeedBird()
    {
        if (!Game.CanTameBird)
        {
            return false;
        }
        if (!Camp.Inventory.Remove(Items.Baya, Ride.TameBerries))
        {
            Creatures.Say("Tiene hambre", detail: $"Tráele {Ride.TameBerries} bayas");
            return true;
        }
        // Ahora hay que aguantar su primer vuelo (`doma_ganada.md` §5).
        var o13_ = Creatures;
        o13_.OnBirdTamed = _watchBird;
        // Sin riendas no fue culpa tuya: te quedas con las bayas.
        o13_.OnBirdSlip = (() => { Camp.Inventory.Add(Items.Baya, Ride.TameBerries); });
        o13_.WildRide.StartBird();
        return true;
    }

    public void _save()
    {
        _store.Save(new CombatSave(equipment: Equipment, hp: DartMap<long, double>.Of(_hp), bird: (Saved is { } t14_ ? t14_.Bird : default(string)), mana: Mana.Value, spell: Spell, aura: Aura, auraTime: AuraLeft, arrow: ArrowItem));
    }

    // ── Botones (los llama la página) ───────────────────────────────────
    public string _held
    {
        get => (Camp.HeldStack is { } t15_ ? t15_.Id : default(string));
    }

    /// <summary>
    /// Clic izquierdo (o RT): devuelve true si es del combate (si no, la
    /// página lo pasa a lo de la mano, `recursos.md`).
    /// </summary>
    public bool Use()
    {
        if (_peaceful)
        {
            return false;
        }
        var held = _held;
        // Armadura o complemento en la mano: se lo pone (§6).
        if (global::Worldloom.Features.Combat.Domain.Equipment.IsGear(held))
        {
            if (_mine is not null)
            {
                Creatures.Say("No disponible en combate", detail: "Cámbiate al terminar");
                return true;
            }
            _wear(held);
            return true;
        }
        if ((held is null) && HardwareKeyboard.Instance.IsShiftPressed && ((Equipment.Armor is not null) || (Equipment.Trinket is not null)) && (_mine is null))
        {
            _takeOff();
            return true;
        }
        // Bayas o pez en la mano y fuera de pelea: el clic se lo da a la
        // criatura de al lado (`criaturas.md` §17.10), nunca le pega. Antes
        // la pelea tomaba el clic si había una salvaje cerca (queja del
        // dueño 2026-12-12).
        if (FoodClick.Feeds(held, inFight: _mine is not null))
        {
            return false;
        }
        if (_mountFights)
        {
            double reach = _basicReach + 1L;
            if ((_mine is null) && _candidates(_mountPos, reach).IsEmpty)
            {
                _mountClickLog(MountMove.Basic, 0L, 0L, "sin pelea ni salvaje cerca");
                return false;
            }
            _mountPress(MountMove.Basic);
            return true;
        }
        if (_riding && TestMode.On)
        {
            _mountClickLog(MountMove.Basic, 0L, 0L, $"con {(_held ?? "?")} en la mano: pega el jinete, no la montura");
        }
        var w = Weapons.Of(held);
        // Con hacha o pico mirando madera, fuera de una pelea: es talar
        // (`recursos.md` §5.11), sin tajo ni estela.
        if (w.ChoppingTool && (_mine is null) && Camp.AimsAtWood)
        {
            return false;
        }
        if ((_mine is null) && (_workTools.Contains(held) || ToolTiers.IsKind(held, ToolKind.Hoe) || ToolTiers.IsKind(held, ToolKind.Can)))
        {
            return false;
        }
        if (w.IsBow)
        {
            if (ArrowNow is null)
            {
                Creatures.Say("No tienes flechas", detail: "Palo y pedernal, a mano (×8)");
                return true;
            }
            _attackHeld = _attackTap = true;
            return true;
        }
        // Bastón o varita: el clic carga el hechizo (§17.4).
        if (w.IsCaster)
        {
            _attackHeld = _attackTap = true;
            return true;
        }
        bool takes = (_mine is not null) || IsPureWeapon(held) || _candidates(_myPos, w.Reach + _saddleReach + 1L).IsNotEmpty || _strikes.IsNotEmpty;
        if (takes)
        {
            _attackHeld = _attackTap = true;
        }
        return takes;
    }

    /// <summary>
    /// Clic derecho: bloquear (o, montado, la segunda técnica; con el arco
    /// tensado, cancelar). Devuelve true si es del combate.
    /// </summary>
    public bool Challenge()
    {
        if (_peaceful)
        {
            return false;
        }
        if (_mountFights || _riderMelee)
        {
            if ((_mine is null) && _candidates(_mountPos, MountMoves.SecondRange).IsEmpty)
            {
                return false;
            }
            _mountPress(MountMove.Second);
            return true;
        }
        var held = _held;
        // Arco: sin bloqueo ni parry; el clic derecho apunta (§18.3).
        if (Weapons.Of(held).IsBow)
        {
            _aiming = true;
            return true;
        }
        // Con bastón o varita, la Barrera (§17.4).
        if (Weapons.Of(held).IsCaster)
        {
            _blockHeld = true;
            return true;
        }
        bool takes = (_mine is not null) || IsPureWeapon(held) || _strikes.IsNotEmpty || _candidates(_myPos, 4.0).IsNotEmpty;
        if (takes)
        {
            _blockHeld = true;
        }
        return takes;
    }

    /// <summary>Se soltó un botón del mouse: [buttons] son los que siguen apretados.</summary>
    public void Release(long buttons)
    {
        if ((buttons & EventsLib.KPrimaryMouseButton) == 0)
        {
            _attackHeld = false;
        }
        if ((buttons & EventsLib.KSecondaryMouseButton) == 0)
        {
            _blockHeld = false;
            _aiming = false;
        }
    }

    /// <summary>
    /// Z o el clic de la rueda (`combate.md` §7.3): la orden a tu criatura. A la
    /// que miras, «¡a esa!»; sin mirar a ninguna, «¡conmigo!». Montado, la
    /// técnica cargada de la montura.
    /// </summary>
    public bool Ability()
    {
        var f = _mine;
        if (_riding)
        {
            if (f is null)
            {
                return false;
            }
            _mountPress(MountMove.Charged);
            return true;
        }
        if (Creatures.Party.Out is not { } pal)
        {
            Creatures.Say("No tienes criatura afuera", detail: "V la llama");
            return true;
        }
        string target = null;
        if (f is null)
        {
            // Sin pelea: mandarla la abre.
            if (Creatures.WildAimed(OrderReach) is not { } key)
            {
                Creatures.Say("Apunta a una criatura salvaje para atacarla", detail: $"{pal.Name} pelea por su cuenta");
                return true;
            }
            _openByHit(key);
            f = _mine;
            if (f is null)
            {
                return true;
            }
            target = _aimedFighter(f);
        }
        else
        {
            target = _aimedFighter(f, OrderCone);
        }
        var duty = f.FightValue.Order(_me, target);
        if (duty is null)
        {
            Creatures.Say($"{pal.Name} está cansada", detail: "Se recupera al terminar el combate");
            return true;
        }
        if (!f.Host)
        {
            Coop.Session?.SendGame(CombatNet.Ability(f.Zone.Id, target));
        }
        GameSounds.Combat(SfxKind.HeartUp, gain: 0.5);
        Creatures.Say(duty == PalDuty.Sent ? $"¡{pal.Name}, a esa!" : duty == PalDuty.Heel ? $"¡{pal.Name}, conmigo!" : $"¡{pal.Name}, a pelear!");
        return true;
    }

    /// <summary>Hasta dónde la mandas sin pelea abierta (u), y qué tan derecho hay que mirarla en una.</summary>
    const double OrderReach = 14.0, OrderCone = 0.93;

    /// <summary>
    /// Puede esquivar (§4.7): montado siempre (la de la montura); a pie,
    /// con estamina y sin la guardia rota.
    /// Con hambre no se esquiva a pie (`progresion_y_automatizacion.md`
    /// §3.1).
    /// </summary>
    public bool CanDodge
    {
        get => _riding || ((!Stunned) && Melee.CanDodge && (!Game.Hunger.Starving));
    }

    /// <summary>
    /// Volando bajo (menos de [CreatureFlight.chaseCeiling] u) y sin
    /// pelea, una territorial con alas a menos de
    /// [CreatureFlight.chaseRange] u sale a perseguirte: se abre la pelea
    /// en el aire con ella. Cada 0,5 s.
    /// </summary>
    public void _tickAirChase(double dt)
    {
        _chaseAcc += dt;
        if (_chaseAcc < 0.5)
        {
            return;
        }
        _chaseAcc = 0.0;
        if (_peaceful || (_mine is not null) || (!_airborne()))
        {
            return;
        }
        if (_myAltitude() > CreatureFlight.ChaseCeiling)
        {
            return;
        }
        _chased.RemoveWhere((string _1, double t) => _clock - t > ChaseRest);
        var key = Creatures.FlierToChase(_myPos, CreatureFlight.ChaseRange, skip: _chased.Keys.ToSet());
        if (key is null)
        {
            return;
        }
        _chased[key] = _clock;
        _ambush(key);
    }

    /// <summary>`--foto-arco` (§18.18): el guion de poses del arco.</summary>
    public void _photoTick(double dt)
    {
        // Sin los paneles de depuración (F9) en las fotos (§18.24).
        if (((bool)(object)Camp.HudVisible.Value))
        {
            Camp.HudVisible.Value = false;
        }
        // `--foto-mano`: mirando al suelo todo lo que deja la cámara (§18.27).
        if (BowPhoto.LookDown)
        {
            Game.Look(0.0, 400.0);
        }
        double? pitch = BowPhoto.Pitch;
        if (pitch is not null)
        {
            Game.Look(0.0, (pitch.Value - Game.LookPitch) * 150L);
        }
        BowPhoto.Tick(dt, equip: DebugEquip, thirdPerson: (bool third) =>
        {
            if (third)
            {
                // La forja, de frente: por detrás el cuerpo tapa la hoja.
                if (BowPhoto.Forge)
                {
                    var (up, fwd) = (_myPos.Normalized(), _lookDir());
                    Game.PhotoCam = (_myPos + fwd * 0.95 + fwd.Cross(up).Normalized() * 0.35 + up * 0.42, _myPos + up * 0.27);
                }
                // Cerca, detrás del hombro: el arco se distingue.
                Game.Zoom(1.0);
            }
            else
            {
                var o18_ = Game;
                if (BowPhoto.Forge) o18_.PhotoCam = null;
                o18_.Zoom(-40.0);
                o18_.Zoom(-1.0);
            }
        });
    }

    /// <summary>
    /// `--foto-hechizos` (§18.31): cada hechizo en carga, disparo e
    /// impacto, con el bastón en la mano.
    /// </summary>
    public void _spellPhotoTick(double dt)
    {
        if (((bool)(object)Camp.HudVisible.Value))
        {
            Camp.HudVisible.Value = false;
        }
        SpellPhoto.Tick(dt, start: ((double Pitch, string Spell, bool Third) shot2) =>
        {
            var inv = Camp.Inventory;
            if (inv.Count(CombatItems.Baston) == 0)
            {
                inv.Add(CombatItems.Baston, 1L);
            }
            long? slot = inv.BringToBar(CombatItems.Baston, swapWith: () => D.L(Camp.Selected.Value));
            if (slot is not null)
            {
                Camp.Select(slot.Value);
            }
            Spell = shot2.Spell;
            SpellHand.Cooldowns.Clear();
            Mana.Value = global::Worldloom.Features.Combat.Domain.Mana.Max;
            Game.Health.Value = Game.Health.Tuning.Max;
            _spellHeading ??= _photoTargetHeading() ?? _photoClearHeading();
            if (shot2.Third)
            {
                Game.Zoom(1.0);
            }
            else
            {
                var o19_ = Game;
                o19_.Zoom(-40.0);
                o19_.Zoom(-1.0);
            }
        });
        // Cada cuadro (la cámara vuelve sola a su altura): de frente a campo
        // abierto, sin una roca delante que tape el impacto (§18.32), y a la
        // altura del paso.
        (double Pitch, string Spell, bool Third)? shot = SpellPhoto.Current;
        if (shot is null)
        {
            return;
        }
        if (_spellHeading is var s20_ && s20_ is { } t21_ && t21_ is var h)
        {
            _yawToward(h);
        }
        double flip = FollowCamera.InvertY ? -1.0 : 1.0;
        var o22_ = Game;
        o22_.Look(0.0, (-1e5) * flip);
        o22_.Look(0.0, ((shot.Value.Pitch + 1.45) / FollowCamera.Sensitivity) * flip);
    }

    /// <summary>
    /// `--foto-flecha` (§18.30, §18.32, `fuego.md`): la flecha con física,
    /// lo que queda donde cae y el fuego, cada toma encuadrando lo suyo.
    /// </summary>
    public void _arrowPhotoTick(double dt)
    {
        // Los tiros de alcance muestran el HUD (la barra de tensión, §5.0).
        if (((bool)(object)Camp.HudVisible.Value) != ArrowPhoto.Range)
        {
            Camp.HudVisible.Value = ArrowPhoto.Range;
        }
        // El clic de los tiros de alcance (§5): suelta al llegar a la tensión.
        if (_rangeHold >= 0L)
        {
            _rangeHold -= dt;
            if (_rangeHold < 0L)
            {
                Release(0L);
            }
        }
        Vector3 groundAhead(double k)
        {
            var d = (_myPos + (_lookDir() * k));
            d.Normalize();
            return d * Game.FlightWorld.SurfaceRadius(d);
        }
        void shootAt(Vector3 target, double draw, bool fire = false, double side = 0.0, double rise = 0.0)
        {
            var eye = Game.CameraPosition;
            if (side != 0)
            {
                var up = eye.Normalized();
                eye = eye + (_lookDir().Cross(up).Normalized() * side);
            }
            if (rise != 0)
            {
                eye = eye + (eye.Normalized() * rise);
            }
            var dir = (target - eye);
            dir.Normalize();
            var a = Arrows.Shoot(eye + (dir * ShotStart), dir, draw);
            a.Burning = fire;
        }
        // Floja y de perfil: nace 0,45 u a la izquierda, 0,75 u delante, y
        // cruza hacia la derecha (10 u/s: a la captura va por el centro).
        void crossing(bool fire = false)
        {
            var eye = Game.CameraPosition;
            var up = eye.Normalized();
            var f = _lookDir();
            var right = f.Cross(up);
            right.Normalize();
            var from = eye + (f * 0.75) - (right * 0.45) - (up * 0.03);
            var a = Arrows.Shoot(from, D.Also((right + (up * 0.08)), o23_ => { o23_.Normalize(); }), 0.0);
            a.Burning = fire;
        }
        ArrowPhoto.Tick(dt, ready: () =>
        {
            var inv = Camp.Inventory;
            if (inv.Count(CombatItems.Arco) == 0)
            {
                inv.Add(CombatItems.Arco, 1L);
            }
            if (inv.Count(CombatItems.Flecha) < 20)
            {
                inv.Add(CombatItems.Flecha, 20L);
            }
            long? slot = inv.BringToBar(CombatItems.Arco, swapWith: () => D.L(Camp.Selected.Value));
            if (slot is not null)
            {
                Camp.Select(slot.Value);
            }
            // Lejos de la base de la prueba (radio de 16 a 64 u, más 2): ahí no
            // arde nada (`fuego.md` §4). Va 8 u más allá del árbol más
            // cercano fuera de ella, o 40 u por el rumbo libre.
            var spawn = _myPos.Clone();
            var tree = Camp.NearestTreeBase(spawn, 80.0, beyond: 40.0);
            Vector3 @out = (tree is null) ? _photoClearHeading() * 40.0 : (tree - spawn) * ((tree.DistanceTo(spawn) + 8L) / tree.DistanceTo(spawn));
            var there = (spawn + @out);
            there.Normalize();
            Game.Carry((there * (Game.FlightWorld.SurfaceRadius(there) + 0.05)) - spawn);
            ArrowPhoto.Note(($"lejos de la base: {D.ToStringAsFixed(@out.Length, 1L)} u" + $"{((tree is null) ? " (sin árbol)" : "")}"));
            _photoHeading = _photoClearHeading();
            // Con armadura puesta: las tomas en 3.ª persona la muestran (§18.34).
            var o24_ = Equipment;
            o24_.Armor = CombatItems.CotaEscamas;
            o24_.Trinket = ((string)(object)CombatItems.Trinkets.First);
        }, look: ((PhotoAct Act, bool Close, double Length, string Name, double Pitch, double ShotAt, bool Third) step, bool start) =>
        {
            // Los tiers (§5.0.2): de costado, fija, a 6 u del medio de las
            // salvas (sale a la izquierda de la foto y vuela a la derecha).
            if (ArrowPhoto.Tiers && DartString.StartsWith(step.Name, "tiers_"))
            {
                // En 3.ª persona (en 1.ª la cámara fija no se aplicaba).
                if (start)
                {
                    Game.Zoom(40.0);
                }
                if (_tierF is null)
                {
                    var up2 = _myPos.Normalized();
                    var f = _lookDir();
                    _tierF = f;
                    var right = f.Cross(up2);
                    right.Normalize();
                    var mid = _myPos + (f * 4.5) + (up2 * 0.15);
                    _tierEye = mid - (right * 6.5) + (up2 * 1.2);
                    _tierAt = mid;
                    var o25_ = Game;
                    o25_.PhotoCam = (_tierEye, _tierAt);
                    o25_.FollowOverride(null, null, 0.0);
                }
                return;
            }
            if (start)
            {
                var o26_ = Game;
                o26_.Zoom(-40.0);
                o26_.Zoom(-1.0);
                // 3.ª persona, desde atrás y arriba, a ~3 u (o lo más cerca).
                if (step.Third)
                {
                    Game.Zoom(1.0);
                    if (!step.Close)
                    {
                        Game.Zoom(8.0);
                    }
                }
            }
            // Cada cuadro, para que la cámara no vuelva sola detrás.
            var eye = Game.CameraPosition;
            var up = eye.Normalized();
            var at = _photoTree;
            double pitch = step.Pitch;
            var want = _photoHeading;
            if (at is not null)
            {
                var to = at - eye;
                double rise = to.Dot(up);
                var flat = to - (up * rise);
                pitch = -System.Math.Atan2(rise, flat.Length);
                want = flat;
            }
            if (want is not null)
            {
                _yawToward(want);
            }
            double flip = FollowCamera.InvertY ? -1.0 : 1.0;
            var o27_ = Game;
            o27_.Look(0.0, (-1e5) * flip);
            o27_.Look(0.0, ((pitch + 1.45) / FollowCamera.Sensitivity) * flip);
        }, act: (PhotoAct a) =>
        {
            switch (a)
            {
                case var c28_ when c28_ == PhotoAct.Crossing:
                    crossing();
                    break;
                case var c29_ when c29_ == PhotoAct.CrossingFire:
                    crossing(fire: true);
                    break;
                case var c30_ when c30_ == PhotoAct.ShootUp:
                    _shoot(1.0);
                    break;
                case var c31_ when c31_ == PhotoAct.ShootGround:
                    // La cámara mira justo donde cae (la flecha tirada).
                    var g = groundAhead(1.6);
                    _photoTree = g;
                    shootAt(g, 0.5);
                    break;
                case var c32_ when c32_ == PhotoAct.Ignite:
                    // Tres puntos en abanico, lejos de piedras y troncos: el
                    // pasto prende en cada uno y se nota desde atrás.
                    long lit = 0;
                    foreach (var it33_ in DartList<(double, double)>.Unmodifiable(new (double, double)[] { (3.0, 0.0), (3.6, -0.9), (3.6, 0.9) }))
                    {
                        double k = it33_.Item1;
                        double side = it33_.Item2;
                        var up2 = _myPos.Normalized();
                        var f2 = _lookDir();
                        var right2 = f2.Cross(up2);
                        right2.Normalize();
                        var d2 = (_myPos + (f2 * k) + (right2 * side));
                        d2.Normalize();
                        var g2 = d2 * Game.FlightWorld.SurfaceRadius(d2);
                        if ((IgniteAt is { } t34_ ? t34_(g2) : default(bool?)) ?? false)
                        {
                            lit++;
                        }
                    }
                    ArrowPhoto.Note($"fuego prendido en {lit} de 3");
                    break;
                case var c35_ when c35_ == PhotoAct.ShootFire:
                    shootAt(groundAhead(5.5), 0.3, fire: true);
                    break;
                case var c36_ when c36_ == PhotoAct.GoTree:
                    _photoTree = _photoGoTree();
                    break;
                case var c37_ when c37_ == PhotoAct.ShootTree:
                    // Desde el costado: clavada en diagonal se ve; de frente
                    // quedaba de punta.
                    if (_photoTree is var s38_ && s38_ is { } t39_ && t39_ is var t3)
                    {
                        shootAt(t3, 0.6, side: -1.2);
                    }
                    break;
                case var c40_ when c40_ == PhotoAct.IgniteTree:
                    if (_photoTree is var s41_ && s41_ is { } t42_ && t42_ is var t4)
                    {
                        bool lit2 = (IgniteAt is { } t43_ ? t43_(t4) : default(bool?)) ?? false;
                        ArrowPhoto.Note($"árbol prendido {D.S(lit2)}");
                    }
                    break;
                case var c44_ when ((c44_ == PhotoAct.Draw02 || c44_ == PhotoAct.Draw06) || c44_ == PhotoAct.Draw10):
                    // El clic de verdad (use → bow.step → _shoot), como el
                    // jugador: aprieta y suelta al llegar a la tensión.
                    double d = ((double)(a switch
                    {
                        var c45_ when c45_ == PhotoAct.Draw02 => 0.2,
                        var c46_ when c46_ == PhotoAct.Draw06 => 0.6,
                        _ => 1.0,
                    }));
                    _rangeFrom = _myPos.Clone();
                    _rangeHold = d * BowDraw.FullTime + 0.01;
                    ArrowPhoto.Note($"aprieta para {D.S(d)} ({D.ToStringAsFixed(_rangeHold, 2L)} s)");
                    Use();
                    break;
                case var c48_ when c48_ == PhotoAct.ShootTree3:
                    // Desde la izquierda, desde arriba y desde la derecha, a tres
                    // alturas del tronco: cada una clavada como venía (§5.0.3).
                    if (_photoTree is var s49_ && s49_ is { } t50_ && t50_ is var t2)
                    {
                        var up2 = t2.Normalized();
                        shootAt(t2 + (up2 * 0.12), 0.9, side: -1.1);
                        shootAt(t2 + (up2 * 0.32), 0.9, rise: 0.9);
                        shootAt(t2 - (up2 * 0.1), 0.9, side: 1.1, rise: -0.15);
                    }
                    break;
                case var c51_ when c51_ == PhotoAct.CircleTree:
                    if (_photoTree is var s52_ && s52_ is { } t53_ && t53_ is var t)
                    {
                        var up2 = t.Normalized();
                        var @base = t - (up2 * 0.45);
                        var away = _myPos - @base;
                        away = away - (up2 * away.Dot(up2));
                        double dist = away.Length;
                        away.Normalize();
                        var side = up2.Cross(away);
                        side.Normalize();
                        var dir = (away * System.Math.Cos(1.4)) + (side * System.Math.Sin(1.4));
                        var spotDir = (@base + (dir * dist));
                        spotDir.Normalize();
                        var w = Game.FlightWorld;
                        Game.Carry((spotDir * (w.SurfaceRadius(spotDir) + 0.05)) - _myPos);
                    }
                    break;
                case var c54_ when c54_ == PhotoAct.TierVolley:
                    // Las dos salvas salen de los ojos del viajero, a 0,5 u a cada
                    // lado, horizontales (§5.0.2): rústico a la izquierda.
                    var up = _myPos.Normalized();
                    var f = _tierF ?? _lookDir();
                    var right = f.Cross(up);
                    right.Normalize();
                    var eye = _myPos + (up * TravelerBody.EyeAboveCenter());
                    foreach (var it55_ in DartList<((double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint), double)>.Of(new ((double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint), double)[]
                    {
                        (BowTiers.Rustic, -0.5),
                        (BowTiers.Composite, 0.5),
                    }))
                    {
                        (double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint) bow = it55_.Item1;
                        double side = it55_.Item2;
                        foreach (double d2 in DartList<double>.Unmodifiable(new double[] { 0.2, 0.4, 0.6 }))
                        {
                            Arrows.Shoot(eye + (right * side) + (f * 0.3), f, d2, bow: bow);
                            // Horizontal, desde ~0,6 u: cae a los √(2h/g) s.
                            double h = TravelerBody.EyeAboveCenter() + TravelerBody.FeetBelowCenter;
                            double reach = BowTiers.Speed(bow, d2) * System.Math.Sqrt((2L * h) / ArrowFlight.Gravity);
                            ArrowPhoto.Note(($"{bow.Name} a {D.S(d2)}: sale a " + $"{D.ToStringAsFixed(BowTiers.Speed(bow, d2), 1L)} u/s, cae a " + $"~{D.ToStringAsFixed(reach, 1L)} u"));
                        }
                    }
                    break;
                case var c56_ when c56_ == PhotoAct.GoLowGrass:
                    _photoTree = null;
                    var spot = _lowGrassSpot();
                    if (spot is not null)
                    {
                        Game.Carry(spot - _myPos);
                    }
                    if ((ArrowPhoto.Range || ArrowPhoto.Tiers) && (spot is not null))
                    {
                        _photoHeading = _flattestHeading(spot);
                    }
                    break;
                case var c57_ when c57_ == PhotoAct.None:
                    break;
                default: throw new DartStateError("switch");
            }
        });
    }

    /// <summary>
    /// Para los tiros de alcance (§5.0): de 16 rumbos, el de suelo más
    /// parejo hasta 40 u (el mayor desnivel respecto de [at], el menor).
    /// </summary>
    public Vector3 _flattestHeading(Vector3 at)
    {
        var up = at.Normalized();
        var (a, b) = _basis(up);
        double h0 = Game.FlightWorld.SurfaceRadius(up);
        var best = a;
        double bestRise = DartDouble.Infinity;
        for (long i = 0; i < 16; i++)
        {
            double t = (i * System.Math.PI) / 8L;
            var dir = (a * System.Math.Cos(t)) + (b * System.Math.Sin(t));
            double rise = 0.0;
            for (double k = 4.0; k <= 40L; k += 4L)
            {
                var d = (at + (dir * k));
                d.Normalize();
                rise = System.Math.Max(rise, System.Math.Abs((Game.FlightWorld.SurfaceRadius(d) - h0)));
            }
            if (rise < bestRise)
            {
                bestRise = rise;
                best = dir;
            }
        }
        ArrowPhoto.Note($"rumbo más parejo: {D.ToStringAsFixed(bestRise, 1L)} u de desnivel en 40 u");
        return best;
    }

    /// <summary>
    /// El rumbo de 16 con menos estorbo en los primeros 7 u (sin piedras ni
    /// troncos delante): ahí cruza la flecha y prende el pasto.
    /// </summary>
    public Vector3 _photoClearHeading()
    {
        var me = _myPos;
        var up = me.Normalized();
        var (a, b) = _basis(up);
        Vector3 best = default;
        double bestGap = -1.0;
        for (long i = 0; i < 16; i++)
        {
            double t = (i * System.Math.PI) / 8L;
            var dir = (a * System.Math.Cos(t)) + (b * System.Math.Sin(t));
            double gap = 8.0;
            Game.FlightWorld.Obstacles.ForEachNear(me + (dir * 4.0), 6.0, (Obstacle o) =>
            {
                var to = o.Center - me;
                double along = to.Dot(dir);
                if (along < 0L || along > 8L)
                {
                    return;
                }
                double side = (to - (dir * along) - (up * to.Dot(up))).Length;
                if (side - o.Radius - o.HalfLength > 1.6)
                {
                    return;
                }
                gap = System.Math.Min(gap, along - o.Radius);
            });
            if (gap > bestGap)
            {
                bestGap = gap;
                best = dir;
            }
        }
        ArrowPhoto.Note($"rumbo libre {D.ToStringAsFixed(bestGap, 1L)} u");
        return best ?? _lookDir();
    }

    /// <summary>Gira la cámara (solo el rumbo) hacia [want].</summary>
    public void _yawToward(Vector3 want)
    {
        var up = Game.CameraPosition.Normalized();
        var h = _lookDir();
        var w = want - (up * want.Dot(up));
        if (w.Length2 < 1e-8)
        {
            return;
        }
        w.Normalize();
        double yaw = System.Math.Atan2(up.Dot(h.Cross(w)), h.Dot(w));
        if (System.Math.Abs(yaw) > 1e-3)
        {
            Game.Look(yaw / FollowCamera.Sensitivity, 0.0);
        }
    }

    /// <summary>
    /// Hacia la piedra o el tronco más cercano a 3,5–8 u: el hechizo pega
    /// ahí, cerca y a la vista (en campo abierto se iba lejos).
    /// </summary>
    public Vector3 _photoTargetHeading()
    {
        var me = _myPos;
        var up = me.Normalized();
        Vector3 best = default;
        double bestD = DartDouble.Infinity;
        Game.FlightWorld.Obstacles.ForEachNear(me, 8.0, (Obstacle o) =>
        {
            var to = o.Center - me;
            var flat = to - (up * to.Dot(up));
            double d = flat.Length;
            if (d < 3.5 || d > 8L || d >= bestD)
            {
                return;
            }
            bestD = d;
            flat.Normalize();
            best = flat;
        });
        ArrowPhoto.Note(("blanco de hechizos: " + $"{((best is null) ? "ninguno" : $"{D.ToStringAsFixed(bestD, 1L)} u")}"));
        return best;
    }

    /// <summary>
    /// Lleva al viajero a 2,5 u del tronco más cercano (a ≤ 80 u) y
    /// devuelve el punto del tronco a la altura de los ojos. null si no hay
    /// árbol.
    /// Un lugar a ≤ 64 u con poco pasto (§18.32): playa, roca o bosque
    /// ralo; en la pradera el pasto alto tapa la flecha tirada. Null si no
    /// hay nada más bajo que las colinas.
    /// </summary>
    public Vector3 _lowGrassSpot()
    {
        var me = _myPos;
        var (e1, e2) = _basis(me.Normalized());
        var w = Game.FlightWorld;
        Vector3 best = default;
        double bestScore = 0.36;
        Biome bestBiome = default;
        for (double r = 8.0; r <= 64L && bestScore > 0L; r += 8L)
        {
            for (long k = 0; k < 12; k++)
            {
                double a = (k * System.Math.PI) / 6L;
                var d2 = (me + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * r));
                d2.Normalize();
                if (w.IsWater(d2) && w.SeaRadius >= w.SurfaceRadius(d2))
                {
                    continue;
                }
                var b = w.Sampler.Sample(d2.X, d2.Y, d2.Z).Biome;
                if ((b == Biome.DeepSea) || (b == Biome.ShallowSea))
                {
                    continue;
                }
                (double Density, double Height)? g = GrassPatchBuilderLib.Grassiness.Get(b);
                double score = (g is null) ? 0.0 : g.Value.Density * g.Value.Height;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = d2;
                    bestBiome = b;
                }
            }
        }
        ArrowPhoto.Note($"pasto bajo: {((bestBiome is { } t58_ ? t58_.EnumName : default(string)) ?? "no hallado")}");
        var d = best;
        return (d is null) ? (Vector3)(null) : (Vector3)(d * (w.SurfaceRadius(d) + 0.05));
    }

    public Vector3 _photoGoTree()
    {
        var me = _myPos;
        // De hoja ancha si hay: las ramas bajas del pino tapan la flecha.
        var best = Camp.NearestTreeBase(me, 80.0, broadleaf: true) ?? Camp.NearestTreeBase(me, 80.0);
        ArrowPhoto.Note($"árbol {((best is null) ? "no hallado" : $"a {D.ToStringAsFixed(best.DistanceTo(me), 1L)} u")}");
        var trunk = best;
        if (trunk is null)
        {
            return null;
        }
        var w = Game.FlightWorld;
        var tu = trunk.Normalized();
        var @base = tu * w.SurfaceRadius(tu);
        var away = me - @base;
        away = away - (tu * away.Dot(tu));
        if (away.Length2 < 1e-6)
        {
            away = _basis(tu).Item1;
        }
        away.Normalize();
        // A 1,7 u: más cerca, la flecha clavada se lee (§18.32).
        var spotDir = (@base + (away * 1.7));
        spotDir.Normalize();
        var spot = spotDir * (w.SurfaceRadius(spotDir) + 0.05);
        Game.Carry(spot - me);
        return @base + (tu * 0.45);
    }

    /// <summary>
    /// F6 en `--prueba` (§4.8): una salvaje de tierra a 6 u delante que
    /// entra en pelea contigo. Devuelve true si la tecla es del combate.
    /// </summary>
    public bool Practice(bool rhythm = false)
    {
        if ((!TestMode.On) || _peaceful)
        {
            return false;
        }
        var cur = _mine;
        var key = CreatureLink.PracticeKey;
        if ((cur is not null) && (!cur.WildKeys.ContainsValue(key)))
        {
            _say("Ya estás peleando", detail: "No disponible en combate");
            return true;
        }
        // La de práctica se quita siempre (§18.15, §18.16): la misma tecla
        // la guarda (F6 la de práctica, F8 la de ritmo), en pelea o no; la
        // otra tecla la cambia por la suya.
        bool there = (_practice is not null) || Creatures.Present(key);
        if (there)
        {
            bool wasRhythm = (cur is not null) ? cur.FightValue.Wild.Any((Fighter w) => w.Rhythm) : _practiceRhythm;
            if (cur is not null)
            {
                _finish(cur, FightResult.Defeat);
            }
            _practice = null;
            Creatures.Dismiss(key);
            if (rhythm == wasRhythm)
            {
                _say(rhythm ? "Salvaje de ritmo guardada" : "Salvaje de práctica guardada", detail: rhythm ? "F8 la vuelve a poner" : "F6 la vuelve a poner");
                return true;
            }
        }
        var me = _myPos;
        var up = me.Normalized();
        var look = _lookDir();
        var flat = look - (up * look.Dot(up));
        if (flat.Length2 < 1e-6)
        {
            flat = _basis(up).Item1;
        }
        flat.Normalize();
        // Volando, F6 pone la voladora de práctica 10 u adelante, a tu altura
        // (§17.10, §18.19): te persigue y pelea en el aire.
        bool flier = (!rhythm) && _airborne();
        // Montado, a 6 u del borde de la montura (no del jinete) y en suelo
        // libre: prueba al frente y luego a los costados (§9.2).
        (Vector3, double)? mount = Creatures.Ridden;
        var @base = (mount is { } t59_ ? t59_.Item1 : default(Vector3)) ?? me;
        // En el ave (no es una criatura): desde la punta del ala.
        double gap = (mount is not null) ? MountGuard.PracticeGap(mount.Value.Item2) : Game.LocalState.Mounted ? MountGuard.BirdGap(Game.BirdWingspan) : 6.0;
        Vector3 spot = flier ? me + (flat * 10.0) : rhythm ? me + (flat * 3.0) : _freeSpot(@base, flat, up, gap);
        var spawned = Creatures.SpawnPractice(spot, flier: flier);
        if (spawned is null)
        {
            _say("No hay dónde", detail: "Prueba en tierra firme");
            return true;
        }
        _practice = spawned;
        _practiceT = 0.0;
        _practiceRhythm = rhythm;
        var sd = spot.Normalized();
        _practiceSpot = sd * Game.FlightWorld.SurfaceRadius(sd);
        if (rhythm)
        {
            _say("Salvaje de ritmo", detail: $"Muerde cada {D.S(ActionFight.RhythmPeriod)} s · {RhythmLog.FileName}");
        }
        else if (flier)
        {
            _say("Voladora de práctica", detail: "Te persigue en el aire · arco, hechizos o embestir");
        }
        else
        {
            _say("Salvaje de práctica", detail: "Pelea: clic, clic derecho, Ctrl");
        }
        return true;
    }

    /// <summary>
    /// El primer lugar sin rocas ni troncos a [gap] u de [base]: al frente
    /// ([flat]) y luego abriendo a los costados y un poco más lejos.
    /// </summary>
    public Vector3 _freeSpot(Vector3 @base, Vector3 flat, Vector3 up, double gap)
    {
        var world = Game.FlightWorld;
        foreach (double extra in DartList<double>.Unmodifiable(new double[] { 0.0, 2.0, 4.0 }))
        {
            foreach (double turn in DartList<double>.Unmodifiable(new double[] { 0.0, 0.4, -0.4, 0.8, -0.8, 1.2, -1.2 }))
            {
                double c = System.Math.Cos(turn);
                double sn = System.Math.Sin(turn);
                var dir = (flat * c) + (up.Cross(flat) * sn);
                var p = @base + (dir * (gap + extra));
                var d = p.Normalized();
                var ground = d * (world.SurfaceRadius(d) + 0.6);
                if ((!world.IsWater(d)) && (world.ObstaclePush(ground, 1.2) is null))
                {
                    return p;
                }
            }
        }
        return @base + (flat * gap);
    }

    /// <summary>F8 en `--prueba` (§18.10): la salvaje de ritmo a 3 u delante.</summary>
    public bool RhythmWild()
    {
        return Practice(rhythm: true);
    }

    /// <summary>
    /// Anota una mordida de la de ritmo en el depurador y en
    /// Un clic montado en el registro de `--prueba` (§9.2): la salvaje más
    /// cerca de la montura, cuántas al alcance y en la mira, y qué pasó.
    /// </summary>
    public void _mountClickLog(MountMove move, long inReach, long aimed, string result)
    {
        if (!TestMode.On)
        {
            return;
        }
        var me = _mountPos;
        double nearest = DartDouble.Infinity;
        foreach ((Vector3 Center, string Key, double Radius) c in _candidates(me, 60.0, tired: true))
        {
            nearest = System.Math.Min(nearest, c.Center.DistanceTo(me) - c.Radius);
        }
        _mountLogWrite(MountLog.Click(t: _clock, move: move.EnumName, nearest: nearest, reach: ((double)(move switch
        {
            var c60_ when c60_ == MountMove.Basic => _basicReach,
            var c61_ when c61_ == MountMove.Second => MountMoves.SecondRange,
            var c62_ when c62_ == MountMove.Charged => MountMoves.ChargeDistance,
        })), inReach: inReach, aimed: aimed, result: result));
    }

    /// <summary>`%APPDATA%/alas_del_reino/prueba_montura.log` (en `--prueba`).</summary>
    public void _mountLogWrite(string line)
    {
        PrintLib.DebugPrint($"[montura] {line}", default);
        var @base = DartPlatform.Environment["APPDATA"];
        if (@base is null)
        {
            return;
        }
        try
        {
            var sep = DartPlatform.PathSeparator;
            var o63_ = new DartFile($"{@base}{sep}alas_del_reino{sep}{MountLog.FileName}");
            o63_.Parent.CreateSync(recursive: true);
            o63_.WriteAsStringSync($"{line}\n", mode: DartFileMode.Append);
        }
        catch (System.Exception _)
        {
        }
    }

    /// <summary>
    /// `%APPDATA%/alas_del_reino/prueba_ritmo.log` (en `--prueba`, la
    /// carpeta del sandbox).
    /// </summary>
    public void _rhythmLog(Fighter w, RhythmResult r, double dmg, double before, double? guard = default, bool armed = false)
    {
        var line = RhythmLog.Line(t: w.RhythmT, result: r, damage: dmg, staminaBefore: before, staminaAfter: Melee.Stamina.Value, guard: guard, armed: armed, withGuard: true);
        PrintLib.DebugPrint($"[ritmo] {line}", default);
        var @base = DartPlatform.Environment["APPDATA"];
        if (@base is null)
        {
            return;
        }
        try
        {
            var sep = DartPlatform.PathSeparator;
            var o64_ = new DartFile($"{@base}{sep}alas_del_reino{sep}{RhythmLog.FileName}");
            o64_.Parent.CreateSync(recursive: true);
            o64_.WriteAsStringSync($"{line}\n", mode: DartFileMode.Append);
        }
        catch (System.Exception _)
        {
        }
    }

    /// <summary>
    /// F7 en `--prueba` (§18.5): pone el muñeco de práctica a 3 u delante,
    /// en el suelo; otra vez F7 lo quita. Devuelve true si la tecla es del
    /// combate.
    /// </summary>
    public bool Dummy()
    {
        if (!TestMode.On)
        {
            return false;
        }
        if (_props.Remove(TrainingDummy.Key) is not null)
        {
            View.Dummy(null);
            _say("Muñeco guardado");
            return true;
        }
        var me = _myPos;
        var up = me.Normalized();
        var look = _lookDir();
        var flat = look - (up * look.Dot(up));
        if (flat.Length2 < 1e-6)
        {
            flat = _basis(up).Item1;
        }
        flat.Normalize();
        var dir = (me + (flat * 3.0)).Normalized();
        double g = Game.FlightWorld.SurfaceRadius(dir);
        _props[TrainingDummy.Key] = new Prop(PropKind.Sack, dir * g, -flat);
        View.Dummy(dir * g, facing: -flat);
        _say("Muñeco de práctica", detail: "Cada golpe muestra su daño · F7 lo quita");
        return true;
    }

    /// <summary>
    /// Pone las piezas del claro de práctica (null las quita): los dos
    /// muñecos de paja y el de brazo (con la diana en el pecho), con los
    /// pies en el suelo y de cara a [facing]. El armero lo pone el mundo
    /// (no se golpea).
    /// </summary>
    public void Clearing((Vector3 Arm, Vector3 DummyA, Vector3 DummyB, Vector3 Facing)? c)
    {
        foreach (var k in _clearingKeys)
        {
            if (_props.Remove(k) is not null)
            {
                View.Prop(k, null);
            }
        }
        if (c is null)
        {
            return;
        }
        void put(string k, PropKind kind, Vector3 at, Vector3 facing)
        {
            _props[k] = new Prop(kind, at, facing);
            View.Prop(k, kind, at: at, facing: facing);
        }
        put(_clearingKeys[0], PropKind.Sack, c.Value.DummyA, c.Value.Facing);
        put(_clearingKeys[1], PropKind.Sack, c.Value.DummyB, c.Value.Facing);
        // El de brazo mira al armero, con la diana de frente en el pecho
        // (dueño, 2026-12-15: antes la diana era otra pieza, al otro lado del
        // claro, y no se entendía dónde pegar).
        put(_clearingKeys[2], PropKind.Arm, c.Value.Arm, -c.Value.Facing);
    }

    /// <summary>Un golpe a una pieza: su número, chispas, que se mece y el circuito.</summary>
    public void _hitProp(string key, PlayerHit hit)
    {
        var p = _props[key];
        if (p is null)
        {
            return;
        }
        long dmg = p.Dummy.Hit(hit);
        _pop(dmg, strong: (((double At, long Damage, bool Reaction))(object)p.Dummy.Hits.Last).Reaction || hit.Charge >= 0.99);
        if (key == TrainingDummy.Key)
        {
            View.DummyHit(p.Center - _myPos);
        }
        else
        {
            View.PropHit(key, p.Center - _myPos);
        }
        double dist = _myPos.DistanceTo(p.Center);
        _courseDid((CombatCourse c) => c.Hit(new CourseHit(target: (p.Kind == PropKind.Target) || (p.Kind == PropKind.Arm), heavy: hit.Heavy, charge: hit.Charge, arrow: hit.Arrow, spell: hit.Spell is not null, distance: dist)));
    }

    /// <summary>
    /// Si hay una pieza de práctica a menos de [range] (las barras se ven
    /// como en pelea, §4.1.1).
    /// </summary>
    public bool _nearProp(double range)
    {
        var me = _myPos;
        foreach (var p in _props.Values)
        {
            if (p.At.DistanceTo(me) <= range)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Cuánto va del aviso del muñeco de brazo (0–1; para las fotos).</summary>
    public double PracticeArmWarning
    {
        get
        {
            double w = 0.0;
            foreach (var p in _props.Values)
            {
                w = System.Math.Max(w, (p.Arm is { } t66_ ? ((double?)t66_.Warning) : default(double?)) ?? 0.0);
            }
            return w;
        }
    }

    /// <summary>
    /// El muñeco de brazo (`tutorial_combate.md` §3): barre con su ritmo
    /// si estás cerca y de frente; te pega como una salvaje de nivel 1,
    /// pero solo quita estamina.
    /// </summary>
    public void _tickArms(double dt)
    {
        foreach (var e in _props.Entries)
        {
            var p = ((Prop)(object)e.Value);
            var a = p.Arm;
            if (a is null)
            {
                continue;
            }
            var me = _myPos;
            var to = me - p.At;
            var up = p.At.Normalized();
            var flat = to - (up * to.Dot(up));
            double d = flat.Length;
            bool awake = (!_riding) && d < ArmDummy.WakeRange && d > 1e-6 && (flat.Dot(p.Facing) / d) > System.Math.Cos(System.Math.PI / 3L);
            if (Game.Dodging && (!_riding))
            {
                a.NoteDodge();
            }
            if (a.Step(dt, awake: awake))
            {
                _armSweep(p, flat, d, dodged: a.DodgeSeen || Game.Dodging);
                a.DodgeSeen = false;
            }
            View.ArmPose(((string)(object)e.Key), a.Raise, a.Swing, warning: a.Warning);
        }
    }

    /// <summary>
    /// El barrido llegó al frente. [dodged]: esquivaste durante el aviso
    /// o ahora (hacia cualquier lado, aunque te hayas salido del alcance).
    /// </summary>
    public void _armSweep(Prop p, Vector3 flat, double d, bool dodged)
    {
        if (dodged)
        {
            _logLine("Esquivado");
            _courseDid((CombatCourse c2) => c2.Arm(ArmOutcome.Dodged));
            return;
        }
        if (d > ArmDummy.Reach + _myRadius())
        {
            return;
        }
        double c = flat.Dot(p.Facing) / d;
        if (c < System.Math.Cos(((ArmDummy.ArcDeg / 2L) * System.Math.PI) / 180L))
        {
            return;
        }
        var me = _myPos;
        var from = p.Center;
        var toW = (from - me);
        toW.Normalize();
        var look = _lookDir();
        bool front = _frontal(look, toW);
        ArmOutcome @out = default;
        if (SpellHand.Barrier && front)
        {
            @out = ArmOutcome.Barrier;
            _wardHit(_me, me + (look * 0.7) + (me.Normalized() * 0.3));
        }
        else
        {
            var r = Melee.Receive(frontal: front, weight: ArmDummy.Weight, relief: Equipment.PostureRelief);
            // Nunca baja la vida: un golpe limpio cuesta estamina (§3).
            if (r == GuardResult.Hit)
            {
                Melee.Stamina.Spend(ArmDummy.HitStamina);
            }
            if (r != GuardResult.Parried)
            {
                // Un empujón suave: si te pega no pasa nada grave (§3).
                double k = ((r == GuardResult.Hit) || (r == GuardResult.GuardBroken)) ? 0.12 : 0.08;
                _shoveMe(me - from, k * ArmDummy.Weight);
            }
            _guardEffects(r, me + (look * 0.6) + (me.Normalized() * 0.3));
            if (r == GuardResult.Hit)
            {
                GameSounds.Combat(SfxKind.HitFlesh, gain: 0.6, pitch: 0.8);
                _kick(-0.02, 0.025);
            }
            @out = ((ArmOutcome)(r switch
            {
                var c67_ when c67_ == GuardResult.Parried => ArmOutcome.Parried,
                var c68_ when c68_ == GuardResult.Blocked => ArmOutcome.Blocked,
                var c69_ when (c69_ == GuardResult.GuardBroken || c69_ == GuardResult.Hit) => ArmOutcome.Hit,
            }));
        }
        _courseDid((CombatCourse c2) => c2.Arm(@out));
    }

    /// <summary>La de práctica entra en pelea en cuanto su cuerpo está (§4.8).</summary>
    public void _tickPractice(double dt)
    {
        var key = _practice;
        if (key is null)
        {
            return;
        }
        _practiceT += dt;
        if (_inAnyFight(key) || _practiceT > 3L)
        {
            _practice = null;
            return;
        }
        if (Creatures.CenterOf(key) is null)
        {
            return;
        }
        _openByHit(key);
        var f = _mine;
        if ((!_practiceRhythm) || (f is null))
        {
            return;
        }
        foreach (var w in f.FightValue.Wild)
        {
            if (f.WildKeys[w.Id] != key)
            {
                continue;
            }
            w.Rhythm = true;
            // Su sitio: a 3 u justo delante, a la altura del suelo (aunque se
            // haya movido antes de que se abra la pelea).
            var spot = _practiceSpot;
            w.Home.SetFrom((spot is null) ? w.Pos : spot + (spot.Normalized() * (w.Pos.Length - _groundUnder(w.Pos))));
        }
    }

    public void _leashRhythm()
    {
        var spot = _practiceSpot;
        var f = _mine;
        if ((spot is null) || (f is null))
        {
            return;
        }
        var key = CreatureLink.PracticeKey;
        if (!f.WildKeys.ContainsValue(key))
        {
            return;
        }
        if (!f.FightValue.Wild.Any((Fighter w) => w.Rhythm))
        {
            return;
        }
        if (_flat(_myPos, spot) <= RhythmLeash)
        {
            return;
        }
        _finish(f, FightResult.Defeat);
        Creatures.Dismiss(key);
        _practiceSpot = null;
        _say("Salvaje de ritmo guardada", detail: "Te alejaste · F8 la vuelve a poner");
    }

    /// <summary>Ctrl: montado, la esquiva es de la montura.</summary>
    public void Dodge()
    {
        if (_riding)
        {
            _mountDodge = 0.35;
        }
    }

    public bool _mountDodging
    {
        get => _mountDodge > 0.1;
    }

    /// <summary>
    /// Una esquiva a pie que empieza (§4.7): gasta estamina, suena el
    /// roce y la cámara se inclina hacia el lado del paso.
    /// </summary>
    public void _watchDodge()
    {
        bool dodging = (!_riding) && Game.Dodging;
        if (dodging && (!_wasDodging))
        {
            Melee.Dodged();
            if (Bow.Drawing)
            {
                _cancelBow = true;
            }
            // la esquiva suelta la cuerda
            SpellHand.Interrupt();
            // la esquiva corta la carga (§17.8)
            GameSounds.Combat(SfxKind.Cloth);
            var rider = Game.LocalState.Rider;
            var cam = Game.CameraNode.GlobalTransform;
            var up = Vector3.Create(cam[4L], cam[5L], cam[6L]);
            var fwd = Vector3.Create(cam[8L], cam[9L], cam[10L]);
            var right = up.Cross(fwd);
            double side = (right.Length2 < 1e-9) ? 0.0 : rider.Forward.Dot(right.Normalized()) * D.Sign(rider.Speed);
            _kick(0.03 * side, 0.025);
        }
        _wasDodging = dodging;
    }

    /// <summary>
    /// Ponerse [id] desde la pantalla de personaje (`ui.md` §13.7). En
    /// plena pelea no (lo dice) y devuelve false.
    /// </summary>
    public bool Wear(string id)
    {
        if ((!global::Worldloom.Features.Combat.Domain.Equipment.IsGear(id)) || (Camp.Inventory.Count(id) == 0))
        {
            return false;
        }
        if (_mine is not null)
        {
            Creatures.Say("No disponible en combate", detail: "Cámbiate al terminar");
            return false;
        }
        _wear(id);
        return true;
    }

    /// <summary>
    /// Quitarse solo la armadura ([armor]) o solo el complemento; vuelve a
    /// la mochila (`ui.md` §13.7). En plena pelea no.
    /// </summary>
    public bool TakeOffSlot(bool armor)
    {
        if (_mine is not null)
        {
            Creatures.Say("No disponible en combate", detail: "Cámbiate al terminar");
            return false;
        }
        var old = Equipment.TakeOffSlot(armor: armor);
        if (old is null)
        {
            return false;
        }
        Camp.Inventory.Add(old, 1L);
        _save();
        _syncGear();
        return true;
    }

    public void _wear(string id)
    {
        if (!Camp.Inventory.Remove(id, 1L))
        {
            return;
        }
        var old = Equipment.Wear(id);
        if (old is not null)
        {
            Camp.Inventory.Add(old, 1L);
        }
        _save();
        _syncGear();
    }

    public void _takeOff()
    {
        var old = Equipment.TakeOff();
        if (old is null)
        {
            return;
        }
        Camp.Inventory.Add(old, 1L);
        _save();
        _syncGear();
    }

    public static string _name(string id)
    {
        foreach (var d in CombatItems.All)
        {
            if (d.Id == id)
            {
                return d.Name;
            }
        }
        return id;
    }

    public void _syncGear()
    {
        var g = new GearView(armor: Equipment.Armor, hand: _held, trinket: Equipment.Trinket);
        if (!D.Eq(((GearView)(object)Gear.Value), g))
        {
            Gear.Value = g;
        }
    }

    /// <summary>
    /// Si un golpe desde [toW] (del viajero hacia quien pega) entra en el
    /// cono del bloqueo mirando a [look], medido sobre el suelo: la
    /// inclinación de la cámara y la altura de la salvaje no cuentan
    /// (combate.md §4.4).
    /// </summary>
    public bool _frontal(Vector3 look, Vector3 toW)
    {
        var up = _myPos.Normalized();
        var l = look - (up * look.Dot(up));
        var t = toW - (up * toW.Dot(up));
        if (l.Length2 < 1e-8 || t.Length2 < 1e-8)
        {
            return true;
        }
        l.Normalize();
        t.Normalize();
        return global::Worldloom.Features.Combat.Domain.Melee.Frontal(l.X, l.Y, l.Z, t.X, t.Y, t.Z);
    }

    public Vector3 _lookDir()
    {
        var h = Game.CameraHeading.Clone();
        return (h.Length2 < 1e-8) ? Vector3.Create(0.0, 0.0, 1.0) : (D.Also(h, o70_ => { o70_.Normalize(); }));
    }

    /// <summary>Desde dónde golpeas: los ojos en 1.ª persona, el pecho en 3.ª.</summary>
    public Vector3 _eye
    {
        get => (Game.FirstPersonAmount > 0.5) ? Game.CameraPosition : _myPos + (_myPos.Normalized() * 0.35);
    }

    public Vector3 _mountPos
    {
        get
        {
            if (Creatures.Riding)
            {
                return Creatures.CenterOf(CreatureLink.CompanionKey) ?? _myPos;
            }
            return Game.LocalState.Bird.Body.Position;
        }
    }

    public double _mountSize
    {
        get
        {
            if (Creatures.Riding)
            {
                return (Creatures.GenomeOf(CreatureLink.CompanionKey) is { } t71_ ? ((double?)t71_.Size) : default(double?)) ?? 1.0;
            }
            return 1.0;
        }
    }

    /// <summary>Medio cuerpo de la montura (u): en el ave, medio ala.</summary>
    public double _mountHalf
    {
        get => Creatures.Riding ? 0.4 * _mountSize : Game.BirdWingspan / 2L;
    }

    /// <summary>
    /// Alcance del golpe básico montado desde el centro de la montura: en
    /// el ave llega a [MountAim.close] u de la punta del ala (§9.2).
    /// </summary>
    public double _basicReach
    {
        get => Creatures.Riding ? MountMoves.BasicReach(_mountSize) : System.Math.Max(MountMoves.BasicReach(1.0), _mountHalf + MountAim.Close);
    }

    public bool _airborne()
    {
        var a = Game.LocalState.Active;
        double alt = a.Position.Length - Game.FlightWorld.SurfaceRadius(a.Up);
        return (!a.IsGrounded) && alt > 6L;
    }

    public double _myAltitude()
    {
        var a = Game.LocalState.Active;
        return System.Math.Max(0.0, a.Position.Length - Game.FlightWorld.SurfaceRadius(a.Up));
    }

    /// <summary>Radio de lo que un golpe puede tocar de ti (§2.1).</summary>
    public double _myRadius()
    {
        if (Creatures.Riding)
        {
            return 0.5 * _mountSize;
        }
        return Game.LocalState.Mounted ? 0.6 : 0.3;
    }

    /// <summary>
    /// Las salvajes que un golpe tuyo puede tocar cerca de [p]: las de tu
    /// pelea; fuera de una, las que andan sueltas (no en otra pelea).
    /// Devuelve (clave de criatura, centro, radio).
    /// </summary>
    public DartList<(Vector3 Center, string Key, double Radius)> _candidates(Vector3 p, double range, bool tired = false)
    {
        DartList<(Vector3 Center, string Key, double Radius)> @out = new DartList<(Vector3 Center, string Key, double Radius)>();
        foreach (var e in _props.Entries)
        {
            var c = ((Prop)(object)e.Value).Center;
            double r = ((Prop)(object)e.Value).Radius;
            if (c.DistanceTo(p) <= range + r)
            {
                @out.Add((Center: c, Key: ((string)(object)e.Key), Radius: r));
            }
        }
        var f = _mine;
        if (f is not null)
        {
            foreach (var w in f.FightValue.Wild)
            {
                // Cansada no se le pega, pero su cuerpo sigue ahí (el choque).
                if (w.Tired && (!tired))
                {
                    continue;
                }
                var k = f.WildKeys[w.Id];
                Vector3 c = (k is null) ? (Vector3)(null) : (Vector3)(Creatures.CenterOf(k));
                if ((c is null) || c.DistanceTo(p) > range + w.Radius)
                {
                    continue;
                }
                @out.Add((Center: c, Key: k, Radius: w.Radius));
            }
            return @out;
        }
        foreach ((CreatureGenome Genome, string Key, Vector3 Position) w in Creatures.WildsNear(p, range))
        {
            if (_inAnyFight(w.Key))
            {
                continue;
            }
            @out.Add((Center: w.Position, Key: w.Key, Radius: ArrowFlight.TargetRadius(w.Genome.Size)));
        }
        return @out;
    }

    public bool _inAnyFight(string key)
    {
        return _fights.Values.Any((Fight f) => (!f.Finished) && f.WildKeys.ContainsValue(key));
    }

    /// <summary>
    /// Mi criatura para la pelea: la de afuera (o montada) o el ave montada.
    /// Null si no tengo ninguna (peleo solo).
    /// </summary>
    public Fighter _myFighter()
    {
        var c = Creatures.CompanionOut;
        if ((c is not null) && Creatures.HasFighter)
        {
            var o72_ = new Fighter(_combatantOf(c), size: c.Genome.Size, owner: _me);
            o72_.ChargeRate = Equipment.AbilityFactor * CompanionBoosts.Of(c).AbilityCharge;
            o72_.RunSpeed = Creatures.RunSpeedOf(CreatureLink.CompanionKey);
            return o72_;
        }
        if (Game.LocalState.Mounted)
        {
            const long lv = 5;
            var comb = new Combatant(id: $"p:{_me}:ave", side: Side.Party, species: 0L, seed: Game.BirdSeed, level: lv, elements: DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { CreatureElement.Wind }), maxHp: 30 + 6 * lv, atk: 8.0 + 2 * lv, def: 2L + 0.8 * lv, spd: 6L + 0.5 * lv, techniques: D.Build(new DartList<string>(), l73_ =>
            {
                foreach (var t in Techniques.Loadout(DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { CreatureElement.Wind }), 10L))
                {
                    l73_.Add(t.Id);
                }
            }), owner: _me, name: "Tu ave");
            double? hp = _hp.Get(Game.BirdSeed);
            if (hp is not null)
            {
                comb.Hp = System.Math.Min(hp.Value, (double)comb.MaxHp);
            }
            var o74_ = new Fighter(comb, owner: _me);
            o74_.ChargeRate = Equipment.AbilityFactor;
            return o74_;
        }
        return null;
    }

    public Combatant _combatantOf(Companion c)
    {
        var k = PalStats.Of(c, id: $"p:{_me}:{c.Genome.Seed}", owner: _me);
        double? hp = _hp.Get(c.Genome.Seed);
        if (hp is not null)
        {
            k.Hp = System.Math.Min(hp.Value, (double)k.MaxHp);
        }
        return k;
    }

    /// <summary>
    /// Una territorial empezó a advertir: advierte, carga y lanza un tajo;
    /// la zona se abre solo si conecta (§2.1). Ahora con o sin criatura.
    /// </summary>
    public void _onWarn(string key)
    {
        if (_peaceful || (_mine is not null) || (!_host))
        {
            return;
        }
        _startStrike(key, hunting: false);
    }

    public void _startStrike(string key, bool hunting)
    {
        if (_strikes.ContainsKey(key) || _strikes.Length >= WildStrike.MaxAtOnce)
        {
            return;
        }
        var g = Creatures.GenomeOf(key);
        var p = Creatures.CenterOf(key);
        if ((g is null) || (p is null))
        {
            return;
        }
        var s = new WildStrike(key, size: g.Size, hunting: hunting);
        _strikes[key] = (s, new CombatDrive(goal: p.Clone(), look: _myPos.Clone()));
    }

    public void _tickStrikes(double dt)
    {
        if (_strikes.IsEmpty)
        {
            return;
        }
        var me = _myPos;
        var up = me.Normalized();
        double alt = _myAltitude();
        double night = _nightness(D.R(Game.Hour.Value));
        var lights = Camp.CreatureLights;
        foreach (var it75_ in _strikes.Values.ToList())
        {
            var s = it75_.Item1;
            var drive = it75_.Item2;
            var p = Creatures.CenterOf(s.Key);
            if ((p is null) || (_mine is not null) || _peaceful)
            {
                s.Cancel();
            }
            else if (s.Hunting && (night < 0.5 || _litBy(lights, me)))
            {
                s.Cancel();
            }
            else
            {
                bool struck = s.Step(dt, p, me, alt, up, Creatures.RunSpeedOf(s.Key));
                drive.Goal.SetFrom(s.Goal);
                drive.Look = me;
                drive.Speed = System.Math.Max(0.5, s.Speed);
                drive.Gesture = s.Crouched ? BodyGesture.Sit : BodyGesture.Stand;
                Creatures.Drive(s.Key, drive);
                // Sin disco en el suelo: el cuerpo-a-cuerpo se lee en el cuerpo
                // (§18.8); el disco era el velo naranja bajo los pies.
                if (struck)
                {
                    bool hit = s.Hits(me, alt, up, dodging: Game.Dodging || _mountDodging, targetRadius: _myRadius());
                    // Bloquear también cuenta (§2.1); con parry la abres tú.
                    bool parried = false;
                    double dmg = 0.0;
                    if (hit && (!_riding))
                    {
                        var g = Creatures.GenomeOf(s.Key);
                        var toW = (p - me);
                        toW.Normalize();
                        var look = _lookDir();
                        var r = Melee.Receive(frontal: _frontal(look, toW), weight: 1.0, relief: Equipment.PostureRelief);
                        parried = r == GuardResult.Parried;
                        long lv = (g is null) ? 3L : _wildLevel(g, p);
                        dmg = Melee.DamageThrough(r, ActionFight.PlayerDamage(lv, 1.0) * (1L - Equipment.DamageReduction));
                        _guardEffects(r, s.Mark, attacker: s.Key);
                    }
                    s.Resolve(hit: hit && (!parried));
                    View.Burst(s.Mark, Vector3.Create(1.2, 0.5, 1.6), big: hit);
                    if (hit)
                    {
                        var key = s.Key;
                        _dropStrike(key);
                        if (parried)
                        {
                            _openByHit(key);
                        }
                        else
                        {
                            _ambush(key);
                            if (dmg > 0L)
                            {
                                _hurt(dmg);
                            }
                        }
                        continue;
                    }
                }
            }
            if (s.Finished)
            {
                _dropStrike(s.Key);
            }
        }
    }

    public static bool _litBy(DartList<(Vector3, double)> lights, Vector3 me)
    {
        return lights.Any(((Vector3, double) l) => l.Item1.DistanceTo(me) < l.Item2);
    }

    public void _dropStrike(string key)
    {
        if (_strikes.RemoveOrNull(key) is null)
        {
            return;
        }
        if (!_inAnyFight(key))
        {
            Creatures.Drive(key, null);
        }
    }

    /// <summary>Su tajo conectó: la zona se abre en emboscada (§2).</summary>
    public void _ambush(string key)
    {
        var mine = _myFighter();
        bool mounted = _riding && (mine is not null);
        if (_host)
        {
            _open(key, ambush: true, opener: _me, openerFighter: mine, mounted: mounted);
        }
        else
        {
            if (Coop.Session is { } t76_) t76_.SendGame(CombatNet.Challenge(key, (mine is { } t77_ ? t77_.ToJson() : default(DartMap<string, object>)), ambush: true, mounted: mounted));
        }
    }

    /// <summary>
    /// Tu golpe conectó con [key] fuera de una pelea: la abres (primer
    /// golpe, §2) y el golpe cuenta.
    /// </summary>
    public void _openByHit(string key, PlayerHit hit = null, MountMove move = null, DartList<string> targets = null)
    {
        targets ??= new DartList<string>();
        if (_inAnyFight(key))
        {
            return;
        }
        var c = Creatures.CenterOf(key);
        if ((c is null) || (Zones.At(c) is not null))
        {
            return;
        }
        _dropStrike(key);
        var mine = _myFighter();
        bool mounted = _riding && (mine is not null);
        if (_host)
        {
            if (!_open(key, ambush: false, opener: _me, openerFighter: mine, mounted: mounted))
            {
                return;
            }
            var f = _mine;
            if (f is null)
            {
                return;
            }
            if (hit is not null)
            {
                f.FightValue.PlayerHit(_me, key, hit);
            }
            if (move is not null)
            {
                f.FightValue.MountMove(_me, move, targets);
            }
        }
        else
        {
            if (Coop.Session is { } t78_) t78_.SendGame(CombatNet.Challenge(key, (mine is { } t79_ ? t79_.ToJson() : default(DartMap<string, object>)), ambush: false, mounted: mounted, air: _airborne(), hit: hit, move: move, targets: targets));
        }
    }

    /// <summary>Anfitrión: abre una zona alrededor de [key] (y su manada).</summary>
    /// <summary>La guarida de una bestia: el centro de su piso, el radio y qué pasa al terminar.</summary>
    public System.Func<string, (Vector3 Floor, double Radius, System.Action<bool> End)?> DenOf;

    public bool InFight(string key) => _inAnyFight(key);

    /// <summary>La bestia [key] se levanta a pelear. [who]: el invitado que la despertó (null: yo).</summary>
    public bool WakeDen(string key, string who = null)
    {
        if (!_host || _inAnyFight(key) || who is null && Busy) return false;
        var mine = who is null ? _myFighter() : null;
        return _open(key, ambush: false, opener: who ?? _me, openerFighter: mine, mounted: _riding && mine is not null);
    }

    public bool _open(string key, bool ambush, string opener, Fighter openerFighter, bool mounted = false, bool? air = default, DartList<(string, CreatureGenome, long)> team = null, System.Action<bool, DartSet<string>> onEnd = null, Vector3 at = null)
    {
        // En su guarida pelea sola y ahí mismo (`mazmorras_v2.md` §12.3).
        var den = team is null ? DenOf?.Invoke(key) : null;
        if (den is { } home && Creatures.GenomeOf(key) is { } beast)
        {
            team = new DartList<(string, CreatureGenome, long)> { (key, beast, _wildLevel(beast, home.Floor)) };
            (at, air) = (home.Floor, false);
            onEnd = (won, _) => home.End(won);
        }
        var center0 = at ?? Creatures.CenterOf(key);
        if (center0 is null)
        {
            return false;
        }
        DartList<string> wildKeys = (team is not null) ? D.Build(new DartList<string>(), l80_ =>
        {
            foreach ((string, CreatureGenome, long) t in team)
            {
                l80_.Add(t.Item1);
            }
        }) : D.Build(new DartList<string>(), l81_ =>
        {
            l81_.Add(key);
            l81_.AddAll(Creatures.PackOf(key, 15.0).Where((string k) => !_inAnyFight(k)).Take(3L));
        });
        double r = den?.Radius ?? FightZone.RadiusFor(wildKeys.Length + 1);
        double depth = Creatures.WaterDepthAt(center0);
        bool flying = air ?? ((opener == _me) && _airborne());
        ZoneShape shape = flying ? ZoneShape.Air : ((depth > 1L) ? ZoneShape.Water : ZoneShape.Ground);
        Vector3 center = ((Vector3)(shape switch
        {
            var c82_ when c82_ == ZoneShape.Air => (opener == _me) ? _myPos.Clone() : center0.Clone(),
            var c83_ when c83_ == ZoneShape.Water => center0.Normalized() * (Game.FlightWorld.SurfaceRadius(center0.Normalized()) + depth),
            _ when den is not null => center0.Clone(),
            var c84_ when c84_ == ZoneShape.Ground => center0.Normalized() * Game.FlightWorld.SurfaceRadius(center0.Normalized()),
        }));
        if (!Zones.CanOpen(center, r))
        {
            return false;
        }
        var z = Zones.Open(center, shape, r, waterDepth: depth);
        DartList<Fighter> wild = new DartList<Fighter>();
        for (long i = 0; i < wildKeys.Length; i++)
        {
            var k = wildKeys[i];
            var g = (team is { } t85_ ? t85_[i].Item2 : default(CreatureGenome)) ?? Creatures.GenomeOf(k);
            if (g is null)
            {
                continue;
            }
            long lv = (team is { } t86_ ? t86_[i].Item3 : default(long?)) ?? _wildLevel(g, Creatures.CenterOf(k) ?? center);
            var c = Combatant.FromGenome(k, Side.Wild, g, level: lv);
            _prepare(c, z);
            // En el aire, las de alas vuelan a su rapidez (§18.19).
            var f2 = new Fighter(c, size: g.Size);
            f2.RunSpeed = (shape == ZoneShape.Air) ? Creatures.FlySpeedOf(k) : Creatures.RunSpeedOf(k);
            var p = Creatures.CenterOf(k);
            if (p is not null)
            {
                f2.Pos.SetFrom(p);
                f2.Goal.SetFrom(p);
            }
            wild.Add(f2);
        }
        var fight = new ActionFight(zoneId: z.Id, wild: wild, ambush: ambush, waterZone: shape == ZoneShape.Water, seed: z.Id * 977 + wildKeys.Length);
        if (openerFighter is not null)
        {
            _prepare(openerFighter.C, z);
        }
        fight.Join(opener, creature: openerFighter, mounted: mounted);
        var f = _fights[z.Id] = new Fight(z, fight, D.Build(new DartMap<string, string>(), l87_ =>
        {
            foreach (var k in wildKeys)
            {
                l87_[k] = k;
            }
        }), host: true, onEnd: onEnd);
        f.EverInside.Add(opener);
        _addWall(z);
        _log.Clear();
        // Sin cartel (§18.1): la pelea empieza en el cuerpo de la salvaje.
        if (Coop.Session is { } t88_) t88_.SendGame(CombatNet.Zone(z, fight, f.WildKeys));
        return true;
    }

    /// <summary>Ajusta a una criatura a la zona (agua: lenta y hundida, §7.4).</summary>
    public void _prepare(Combatant c, FightZone z)
    {
        if ((z.Shape != ZoneShape.Water) || c.Aquatic)
        {
            return;
        }
        c.SlowInWater = true;
        var g = CreatureFamilyLib.SpeciesByNumber(c.Species);
        double size = (g is null) ? 1.0 : (g.MinSize + g.MaxSize) / 2L;
        c.Sunk = z.WaterDepth > size * 0.6;
    }

    public void _addWall(FightZone z)
    {
        DartList<double> ground = default;
        if (z.Shape == ZoneShape.Ground)
        {
            var (t, b) = _basis(z.Up);
            double @base = z.Center.Length;
            ground = D.Build(new DartList<double>(), l89_ =>
            {
                for (long iLoop = 0; iLoop < 32; iLoop++)
                {
                    long i = iLoop;
                    l89_.Add(((System.Func<double>)(() =>
                    {
                        double a = (i * 2 * System.Math.PI) / 32L;
                        var p = z.Center + (t * (System.Math.Cos(a) * z.Radius)) + (b * (System.Math.Sin(a) * z.Radius));
                        return DenOf is not null && z.Radius < 12 ? 0.0 : Game.FlightWorld.SurfaceRadius(p.Normalized()) - @base;
                    }))());
                }
            });
        }
        View.AddZone(z, ground: ground);
    }

    /// <summary>La salvaje de mi pelea que miro (o null: la primera en pie).</summary>
    public string _aimedFighter(Fight f, double cone = -2.0)
    {
        var cam = Game.CameraPosition;
        var dir = _lookDir();
        string best = default;
        double bestDot = cone;
        foreach (var w in f.FightValue.Wild)
        {
            if (w.Tired)
            {
                continue;
            }
            var k = f.WildKeys[w.Id];
            Vector3 p = (k is null) ? (Vector3)(null) : (Vector3)(Creatures.CenterOf(k));
            if (p is null)
            {
                continue;
            }
            var to = (p - cam);
            to.Normalize();
            double d = to.Dot(dir);
            if (d > bestDot)
            {
                bestDot = d;
                best = w.Id;
            }
        }
        return best;
    }

    /// <summary>Entrar y salir de las zonas (§3): cruzar la pared.</summary>
    public void _membership()
    {
        var me = _myPos;
        foreach (var f in _fights.Values)
        {
            if (f.Finished)
            {
                continue;
            }
            bool inside = f.Zone.Contains(me);
            bool joined = f.FightValue.Players.ContainsKey(_me);
            if (inside && (!joined))
            {
                if ((_askedJoin == f.Zone.Id) || (_mine is not null))
                {
                    continue;
                }
                var c = _myFighter();
                if (c is not null)
                {
                    _prepare(c.C, f.Zone);
                }
                bool mounted = _riding && (c is not null);
                if (f.Host)
                {
                    f.FightValue.Join(_me, creature: c, mounted: mounted);
                    f.EverInside.Add(_me);
                }
                else
                {
                    _askedJoin = f.Zone.Id;
                    if (Coop.Session is { } t90_) t90_.SendGame(CombatNet.Enter(f.Zone.Id, (c is { } t91_ ? t91_.ToJson() : default(DartMap<string, object>)), mounted: mounted));
                }
            }
            else if ((!inside) && joined)
            {
                _leave(f);
            }
        }
    }

    public void _leave(Fight f, bool quiet = false)
    {
        var c = f.FightValue.CreatureOf(_me);
        if (c is not null)
        {
            _hp[c.C.Seed] = c.C.Hp;
        }
        Creatures.Drive(CreatureLink.CompanionKey, null);
        f.FightValue.Leave(_me);
        if (!f.Host)
        {
            if (Coop.Session is { } t92_) t92_.SendGame(CombatNet.Leave(f.Zone.Id));
        }
    }

    /// <summary>Termina una pelea en esta PC (§3.1, §8.5).</summary>
    public void _finish(Fight f, FightResult r)
    {
        if (f.Finished)
        {
            return;
        }
        f.Finished = true;
        f.Zone.Opening = false;
        var b = f.FightValue;
        var mine = b.CreatureOf(_me);
        bool wasIn = b.Players.ContainsKey(_me) || f.EverInside.Contains(_me);
        if (wasIn && (r == FightResult.Victory))
        {
            var comp = Creatures.CompanionOut;
            if ((comp is not null) && (mine is not null) && (mine.C.Species != 0))
            {
                BondRules.FightWon(comp);
                Creatures.SaveParty();
                // Ganar con ella a tu lado (`codice_v2.md` §1, tarea 6).
                Creatures.ResearchTask(comp.Species.Number, CodexTask.Fight);
            }
            // A veces un material (1 de cada 3).
            if ((D.Mod((b.Seed + D.Round(b.Time)), 3)) == 0)
            {
                bool bird = b.Wild.Any((Fighter w) => (CreatureFamilyLib.SpeciesByNumber(w.C.Species) is { } t93_ ? t93_.Plan : default(BodyPlan)) == BodyPlan.Bird);
                Camp.Inventory.Add(bird ? CombatItems.Pluma : CombatItems.Escama, 1L);
            }
        }
        if (mine is not null)
        {
            _hp[mine.C.Seed] = mine.Tired ? mine.C.MaxHp * 0.5 : mine.C.Hp;
            _save();
        }
        _release(f);
        if (f.Host)
        {
            foreach (var w in b.Wild)
            {
                var k = f.WildKeys[w.Id];
                if (k is null)
                {
                    continue;
                }
                if (w.Tired && (r == FightResult.Victory))
                {
                    Creatures.Calm(k, 30.0);
                }
                if (DartString.StartsWith(k, "duelo:"))
                {
                    Creatures.Dismiss(k);
                }
            }
            if (Coop.Session is { } t94_) t94_.SendGame(CombatNet.End(f.Zone.Id, r));
        }
        if (f.OnEnd is { } t95_) t95_(r == FightResult.Victory, f.EverInside);
        if (_askedJoin == f.Zone.Id)
        {
            _askedJoin = null;
        }
    }

    /// <summary>Las criaturas vuelven a su vida.</summary>
    public void _release(Fight f)
    {
        foreach (var k in f.WildKeys.Values)
        {
            Creatures.Drive(k, null);
            _drives.Remove(k);
        }
        if (f.FightValue.Players.ContainsKey(_me) || f.EverInside.Contains(_me))
        {
            Creatures.Drive(CreatureLink.CompanionKey, null);
        }
    }

    /// <summary>Hay una pelea en curso para mí.</summary>
    public bool Busy
    {
        get => _mine is not null;
    }

    public void RequestDuel(DuelRequest request, System.Action<DuelOutcome> onEnd)
    {
        bool ok = OpenDuel(id: request.Id, center: request.Center, team: D.Build(new DartList<(long Level, long Seed, long Species)>(), l96_ =>
        {
            foreach (var c in request.Team)
            {
                l96_.Add((Level: c.Level, Seed: c.Seed, Species: c.Species));
            }
        }), onEnd: (bool won, DartSet<string> inside) => { onEnd(new DuelOutcome(won: won, playersInside: inside)); });
        if (!ok)
        {
            Creatures.Say(request.Title, detail: "Ahora no se puede");
        }
    }

    /// <summary>Solo fotos: [id] en la mano (y flechas).</summary>
    public void DebugEquip(string id)
    {
        var inv = Camp.Inventory;
        if (inv.Count(id) == 0)
        {
            // Las fotos prueban muchas: la hoja anterior deja su lugar.
            if (_held is { } was && ForgedBlade.Of(was) is not null) inv.Remove(was, 1L);
            inv.Add(id, 1L);
        }
        if (inv.Count(CombatItems.Flecha) == 0)
        {
            inv.Add(CombatItems.Flecha, 20L);
        }
        long? slot = inv.BringToBar(id, swapWith: () => D.L(Camp.Selected.Value));
        if (slot is not null)
        {
            Camp.Select(slot.Value);
        }
    }

    /// <summary>Solo fotos: gana ya la pelea en la que estoy.</summary>
    public void DebugWin()
    {
        var f = _mine;
        if (f is not null)
        {
            _finish(f, FightResult.Victory);
        }
    }

    /// <summary>
    /// Abre un duelo con un equipo (§14, pregunta 8: tú también peleas).
    /// [spots]: dónde aparece cada una (si no, a un costado del centro).
    /// </summary>
    public bool OpenDuel(string id, Vector3 center, DartList<(long Level, long Seed, long Species)> team, System.Action<bool, DartSet<string>> onEnd, DartList<Vector3> spots = null)
    {
        spots ??= new DartList<Vector3>();
        if ((!_host) || Busy)
        {
            return false;
        }
        var (t, b) = _basis(center.Normalized());
        DartList<(string, CreatureGenome, long)> list = new DartList<(string, CreatureGenome, long)>();
        for (long i = 0; i < team.Length && i < 4; i++)
        {
            var s = CreatureFamilyLib.SpeciesByNumber(team[i].Species);
            if (s is null)
            {
                continue;
            }
            var g = CreatureGenome.Create(s, team[i].Seed);
            Vector3 at = (i < spots.Length) ? spots[i] : center + (t * (4.0 + i * 1.5)) + (b * (i * 1.5));
            var key = Creatures.SpawnTemporary($"duelo:{id}:{i}", g, at);
            list.Add((key, g, team[i].Level));
        }
        if (list.IsEmpty)
        {
            return false;
        }
        var mine = _myFighter();
        return _open((((string, CreatureGenome, long))(object)list.First).Item1, ambush: false, opener: _me, openerFighter: mine, mounted: _riding && (mine is not null), team: list, onEnd: onEnd, at: center, air: false);
    }

    /// <summary>
    /// Pone lo mío en todas las peleas; el invitado se lo manda al
    /// anfitrión cuando cambia (y cada 10 s mientras dure).
    /// </summary>
    public void _shareMeals()
    {
        var mine = FightMeal.Of(Game.CreatureMeals);
        if (mine.IsNone)
        {
            _meals.Remove(_me);
        }
        else
        {
            _meals[_me] = mine;
        }
        foreach (var f in _fights.Values)
        {
            f.FightValue.Meals = _meals;
        }
        var s = Coop.Session;
        if ((s is null) || s.IsHost)
        {
            return;
        }
        bool changed = !D.Eq(mine, _mealSent);
        if (changed || ((!mine.IsNone) && _clock - _mealSentAt > 10L))
        {
            _mealSent = mine;
            _mealSentAt = _clock;
            s.SendGame(new DartMap<string, object> { { "k", "f6comida" }, { "m", mine.ToJson() } });
        }
    }

    public void _frame(double dt)
    {
        if (Game.PlanetSeed is null)
        {
            return;
        }
        _lastClock = _clock;
        _clock += dt;
        _glowMarks();
        if (BowPhoto.On)
        {
            _photoTick(dt);
        }
        // Las fotos de flecha y hechizos (§18.32): en la pausa de cada
        // captura ni el guion ni el combate avanzan.
        if (!PhotoHold.On)
        {
            if (ArrowPhoto.On)
            {
                _arrowPhotoTick(dt);
            }
            if (SpellPhoto.On)
            {
                _spellPhotoTick(dt);
            }
        }
        dt = PhotoHold.Pass(dt);
        _shareMeals();
        _windWake(dt);
        var o97_ = Game;
        o97_.WalkScale = _riding ? 1.0 : WalkFactor;
        o97_.FallScale = Equipment.FallFactor;
        _mountDodge = System.Math.Max(0.0, _mountDodge - dt);
        _blockKick = System.Math.Max(0.0, _blockKick - dt * 6L);
        _bounce = System.Math.Max(0.0, _bounce - (dt / HitFeedback.BounceTime));
        // Agotado (§4.1): la mano baja con fundido y se oye la respiración.
        bool @out = Melee.Stamina.Exhausted && (!_riding);
        _tired += ((@out ? 1.0 : 0.0) - _tired) * (1L - System.Math.Exp((-6L) * dt));
        if (@out)
        {
            _pantT -= dt;
            if (_pantT <= 0L)
            {
                _pantT = 0.8;
                GameSounds.Combat(SfxKind.Pant, gain: 0.8);
            }
        }
        else
        {
            _pantT = 0.0;
        }
        _knockHand = System.Math.Max(0.0, _knockHand - (dt / HitFeedback.KnockTime));
        _shove = System.Math.Max(0.0, _shove - dt * 4L);
        _bowRelease = System.Math.Max(0.0, _bowRelease - (dt / WeaponPose.BowReleaseTime));
        _tickSpells(dt);
        var s = Coop.Session;
        if ((s is not null) && (!s.IsHost) && (!Creatures.MirrorWilds))
        {
            Creatures.MirrorWilds = true;
        }
        else if (((s is null) || s.IsHost) && Creatures.MirrorWilds)
        {
            Creatures.EndMirror();
        }
        var held = _held;
        if (held != _lastHeld)
        {
            _lastHeld = held;
            Melee.Weapon = Weapons.Of(held);
            var o98_ = Bow;
            o98_.Drawing = false;
            o98_.Draw = 0.0;
            _syncGear();
        }
        // Sin vida: sales de la pelea (§4.7).
        if (Game.Health.IsDead)
        {
            var f = _mine;
            if (f is not null)
            {
                _leave(f, quiet: true);
            }
            _attackHeld = _blockHeld = _attackTap = false;
        }
        _watchBird();
        _watchDodge();
        _tickPractice(dt);
        _leashRhythm();
        if (_knock.IsNotEmpty)
        {
            _knock.RemoveWhere((string _1, (Vector3 Dir, double Speed, double Until) k) => _clock >= k.Until);
        }
        Zones.Step(dt);
        _membership();
        _swapCheck();
        _arrowTargets = (Arrows.Arrows.IsEmpty && Bolts.Bolts.IsEmpty) ? new DartList<(Vector3 Center, string Key, double Radius)>() : _targetsForArrows();
        for (long i = _step.Take(dt); i > 0; i--)
        {
            _fixed(CombatStep.Dt);
        }
        foreach (var f in _fights.Values.ToList())
        {
            if (!f.Finished)
            {
                _afterSteps(f);
            }
        }
        _fights.RemoveWhere((long id, Fight f) =>
        {
            if (f.Finished && (Zones.ById(id) is null))
            {
                View.RemoveZone(id);
                return true;
            }
            return false;
        });
        _tickNight(dt);
        _tickStrikes(dt);
        _recover(dt);
        _brote(dt);
        _net(dt);
        _netCharge(dt);
        _gear(dt);
        var w = Weapons.Of(held);
        var o99_ = Camp;
        o99_.SpellColor = SpellColor(_chosen);
        o99_.SpellBarrier = SpellHand.Barrier;
        if (w.IsBow)
        {
            Pose = BowPhoto.Pose ?? WeaponPose.Bow(Bow.Draw, release: _bowRelease);
        }
        else if (w.IsCaster)
        {
            // La izquierda carga (§17.4): la derecha en guardia o pinchando.
            Pose = WeaponPose.Of(Melee, time: _clock, blockKick: _blockKick).WithOff(SpellHand.Shown, sweep: 1.0);
        }
        else if ((w.Kind == WeaponKind.Shield) && Melee.Blocking)
        {
            // Con escudo bloquea la izquierda: la espada queda en guardia
            // (§17.2); el golpe bloqueado empuja el escudo.
            // El parry empuja con el escudo (§18.3).
            double push = System.Math.Sin(System.Math.PI * _shove);
            Pose = new WeaponPose(z: (-0.04) * _blockKick + 0.07 * push, off: 1.0);
        }
        else
        {
            Pose = WeaponPose.Of(Melee, time: _clock, blockKick: _blockKick).WithOff(0.0, sweep: w.SweepScale);
        }
        // Con `--foto-armas` manda la pose del guion (§18.23).
        if (BowPhoto.Pose is var s100_ && s100_ is { } t101_ && t101_ is var p)
        {
            Pose = p;
        }
        // La mano de la vista la dibuja (§4.6, `HandView.weapon`).
        // Rebote al conectar y desacomodo al recibir (§4.6.1), con fundido;
        // agotado, la mano baja y tiembla (§4.1).
        double bounce = _bounce * _bounce;
        double knock = _knockHand * _knockHand;
        double tired = _tired;
        double shake = tired * 0.004 * System.Math.Sin(_clock * 47L);
        Pose = Pose.Nudged(dy: (-0.04) * knock - 0.03 * tired + shake, dz: (-0.03) * bounce - 0.05 * knock, dPitch: 0.1 * bounce + 0.12 * tired);
        Camp.WeaponPose = _mountFights ? WeaponPose.Rest : Pose;
        // Las clavadas siguen a su criatura; la mira y el zoom del arco.
        if (Arrows.Arrows.IsNotEmpty)
        {
            Arrows.Follow((string k) => _propCenter(k) ?? Creatures.CenterOf(k));
        }
        View.Arrows(Arrows.Arrows);
        foreach (var b in Bolts.Bolts)
        {
            View.Trail(b.Position, SpellColor(b.Spell), size: 0.09 + 0.05 * b.Charge, core: SpellCore(b.Spell));
            _boltTrail(b.Position, b.Spell);
        }
        bool aiming = w.IsBow && (!_mountFights);
        if (!aiming)
        {
            _aiming = false;
        }
        // Con `--foto-arco` manda la pose del guion (también sobre el hombro
        // en 3.ª persona, como al tensar de verdad).
        double drawn = (BowPhoto.Pose is { } t102_ ? ((double?)t102_.Off) : default(double?)) ?? Bow.Draw;
        double zoom = System.Math.Max(drawn, _aiming ? 0.7 : 0.0);
        Game.AimZoom = aiming ? zoom : 0.0;
        // La vista con peso (§18.11): el golpe inclina y empuja la cámara (y
        // con ella los brazos).
        CombatLean lean = (_riding || aiming) ? CombatLean.None : WeightyView.Of(kind: w.Kind, phase: Melee.Phase, swing: Melee.Swing, progress: Melee.Progress, charge: (Melee.Phase == MeleePhase.Charging) ? Melee.ChargeNow : Melee.Charge);
        Game.CameraLean(lean.Roll, lean.Pitch, lean.Push);
        // Apuntar en 3.ª persona (§17.9): sobre el hombro al tensar el arco o
        // cargar un hechizo.
        Game.ShoulderAim = _riding ? 0.0 : aiming ? System.Math.Min(1.0, zoom * 1.5) : ((w.IsCaster && SpellHand.Charging) ? 1.0 : 0.0);
        // La mira no toca el suelo por el encuadre: la vista sube al tensar,
        // también montado o en el aire (§5.0).
        Game.AimLift = aiming ? System.Math.Min(1.0, zoom * 1.5) : 0.0;
        double a = aiming ? zoom : -1.0;
        if (System.Math.Abs((a - D.R(Aim.Value))) > 0.01 || ((a == (-1)) != (D.R(Aim.Value) == (-1))))
        {
            Aim.Value = a;
        }
        _tickWard(dt);
        View.Update(dt, Game.CameraPosition);
        _hudAcc += dt;
        if (_hudAcc >= 0.1)
        {
            _hudAcc = 0.0;
            _updateHud();
        }
    }

    /// <summary>La caída, el rescate del ave y la embestida, a paso fijo.</summary>
    public void _tickAir(double dt)
    {
        var rider = Game.LocalState.Rider;
        var r = Air.Step(dt, airborne: rider.IsFalling, mounted: _riding);
        if (r == Rescue.Just)
        {
            // El rescate justo: destello, campanada y el +25 % (§17.10.3).
            Flash.Value++;
            View.Burst(_myPos, Vector3.Create(2.4, 2.1, 1.2), big: true);
            GameSounds.Combat(SfxKind.Parry, pitch: 1.3);
            Game.SlowTime(0.3, 0.3);
            _say("¡Rescate justo!", detail: "+25 % al siguiente golpe");
        }
        _ram(dt);
    }

    /// <summary>Cuánto falta (s) para tocar el suelo cayendo.</summary>
    public double _fallLeft()
    {
        var rider = Game.LocalState.Rider;
        var p = rider.Position;
        var up = p.Normalized();
        double h = p.Length - Game.FlightWorld.SurfaceRadius(up);
        return AerialCombo.FallTime(h, -rider.Velocity.Dot(up));
    }

    /// <summary>Rapidez hacia abajo del viajero (u/s).</summary>
    public double _downSpeed()
    {
        var rider = Game.LocalState.Rider;
        return -rider.Velocity.Dot(rider.Position.Normalized());
    }

    /// <summary>Un combo bien hecho: el +25 % al siguiente golpe (§17.10.6).</summary>
    public void _airReward(string what)
    {
        Air.Reward();
        _say(what, detail: "+25 % al siguiente golpe");
        GameSounds.Combat(SfxKind.Clang, gain: 0.5, pitch: 1.6);
    }

    /// <summary>
    /// X cayendo (§17.10.3): se anota cómo silbaste (el ave la llama
    /// `Ride`). Llamar antes de que el ave salga.
    /// </summary>
    public void Whistled()
    {
        var r = Air.Whistled(_fallLeft(), overEnemy: _enemyBelow());
        if (r == Rescue.Late)
        {
            _logLine("Silbaste tarde");
        }
    }

    /// <summary>Hay una salvaje debajo de ti (a menos de 4 u de lado).</summary>
    public bool _enemyBelow()
    {
        var me = _myPos;
        var up = me.Normalized();
        foreach ((Vector3 Center, string Key, double Radius) c in _candidates(me, 40.0))
        {
            if (_props.ContainsKey(c.Key))
            {
                continue;
            }
            var to = c.Center - me;
            double down = -to.Dot(up);
            if (down > 0L && (to + (up * down)).Length < 4L)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Embestir con la montura a más de 8 u/s (§17.10.4): daño por peso ×
    /// rapidez a lo que toque, solo dentro de una pelea tuya.
    /// </summary>
    public void _ram(double dt)
    {
        if ((!_riding) || (_mine is null))
        {
            _ramFrom = null;
            return;
        }
        var at = _mountPos;
        var from = _ramFrom;
        _ramFrom = at.Clone();
        if ((from is null) || dt <= 0L)
        {
            return;
        }
        var v = (at - from) / dt;
        double speed = v.Length;
        double dmg = AerialCombo.RamDamage(_mountSize, speed);
        if (dmg <= 0L)
        {
            return;
        }
        foreach ((Vector3 Center, string Key, double Radius) c in _candidates(at, _mountSize + 1L))
        {
            if (_props.ContainsKey(c.Key))
            {
                continue;
            }
            if (c.Center.DistanceTo(at) > _mountSize * 0.6 + c.Radius)
            {
                continue;
            }
            double? last = _rammedAt.Get(c.Key);
            if ((last is not null) && _clock - last.Value < AerialCombo.RamEvery)
            {
                continue;
            }
            _rammedAt[c.Key] = _clock;
            _myHit(c.Key, new PlayerHit(@base: dmg, poise: 2L + speed * 0.2, heavy: true));
            Creatures.HitReaction(c.Key, v, HitFeedback.Recoil(SwingKind.Heavy));
            View.Burst(c.Center, Vector3.Create(2.0, 1.5, 0.9), big: true);
            GameSounds.Combat(SfxKind.Thump, gain: 0.9, pitch: 0.8);
            _kick(0.0, 0.03);
        }
    }

    /// <summary>Un paso fijo: el arma, el arco, las flechas y las peleas.</summary>
    public void _fixed(double dt)
    {
        _tickAir(dt);
        _tickAirChase(dt);
        foreach (var p in _props.Values)
        {
            p.Dummy.Step(dt);
        }
        _tickArms(dt);
        // Correr a pie no gasta estamina (§4.1, dueño 2026-12-09).
        foreach (var f in _fights.Values)
        {
            if (!f.Finished)
            {
                _syncPositions(f);
            }
        }
        var w = Melee.Weapon;
        bool attack = SpellPhoto.Attack ?? (_attackHeld || _attackTap);
        _attackTap = false;
        if (_mountFights || (!w.IsCaster))
        {
            Mana.Step(dt);
            var o103_ = SpellHand;
            o103_.Charging = false;
            o103_.Barrier = false;
        }
        if (_mountFights)
        {
            Melee.Step(dt, attack: false, block: false);
        }
        else if (w.IsCaster)
        {
            // Carga y suelta (§17.4); sin maná para nada, el bastón pincha.
            var sp = _chosen;
            bool canCast = (sp is not null) && Mana.Value + 1e-9 >= sp.Mana;
            bool poke = (!SpellHand.Charging) && (!canCast);
            var s = Melee.Step(dt, attack: poke && attack, block: false);
            if (s is not null)
            {
                _swing(s);
            }
            else
            {
                _sweepBlade();
            }
            (double Charge, SpellDef Spell)? cast = SpellHand.Step(dt, attack: attack && (!poke), block: _blockHeld, spell: sp, mana: Mana, speed: w.CastSpeed);
            if (cast is not null)
            {
                _cast(cast.Value);
            }
            // Cargar un hechizo no deja recuperar estamina (§4.1).
            if (SpellHand.Charging)
            {
                Melee.Stamina.Hold();
            }
        }
        else if (w.IsBow)
        {
            Melee.Step(dt, attack: false, block: false);
            Bow.Form = _held;
            double? shot = Bow.Step(dt, attack: attack, cancel: _cancelBow, hasArrows: ArrowNow is not null, quick: Equipment.HawkEye, stamina: Melee.Stamina);
            _cancelBow = false;
            if (shot is not null)
            {
                _shoot(shot.Value);
                _bowRelease = 1.0;
            }
        }
        else
        {
            // Clavada, el arma casi no avanza; lo demás sigue.
            bool stuck = _clock < _stuckUntil;
            var s = Melee.Step(stuck ? dt * 0.06 : dt, attack: attack, block: _blockHeld && (!_riding));
            if (s is not null)
            {
                _swing(s);
            }
            else
            {
                _sweepBlade();
            }
            _tickStep(dt);
        }
        // Tiempo bala al empezar a tensar o cargar cayendo (§17.10.2).
        bool charging = Bow.Draw > 0L || SpellHand.Charging;
        if (charging && (!_wasCharging) && Air.Falling && Air.TryBulletTime(stamina: Melee.Stamina.Value, timeLeft: _fallLeft()))
        {
            Melee.Stamina.Spend(AerialCombo.BulletCost);
            Game.SlowTime(AerialCombo.BulletTime, AerialCombo.BulletScale);
            GameSounds.Combat(SfxKind.Cloth, gain: 0.7, pitch: 0.6);
        }
        _wasCharging = charging;
        if (Arrows.Arrows.IsNotEmpty)
        {
            foreach ((Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface) h in Arrows.Step(dt, ground: _arrowGround, groundKind: _arrowGroundKind, solid: _arrowSolid, targets: _arrowTargets, fires: _arrowFires()))
            {
                if (DartString.IsNotEmpty(h.Arrow.Owner))
                {
                    _remoteArrowHit(h);
                }
                else
                {
                    _arrowHit(h);
                    // La que atravesó sigue volando: todavía no terminó.
                    if (h.Arrow.Stuck || h.Arrow.Done)
                    {
                        _sendArrowEnd(h.Arrow);
                    }
                }
            }
            _pickArrows();
        }
        if (Bolts.Bolts.IsNotEmpty)
        {
            foreach ((Vector3 At, SpellBolt Bolt, string Key) h in Bolts.Step(dt, ground: Game.FlightWorld.SurfaceRadius, targets: _arrowTargets))
            {
                _boltHit(h);
            }
        }
        foreach (var f in _fights.Values)
        {
            if (f.Finished || (!f.Host))
            {
                continue;
            }
            f.FightValue.Step(dt);
        }
        _separate(dt);
    }

    /// <summary>Me empuja [dist] u hacia [dir] en 0,15 s.</summary>
    public void _shoveMe(Vector3 dir, double dist)
    {
        var up = _myPos.Normalized();
        var flat = dir - (up * dir.Dot(up));
        if (flat.Length2 < 1e-8)
        {
            return;
        }
        _shoveVel = flat.Normalized() * (dist / 0.15);
        _shoveUntil = _clock + 0.15;
    }

    /// <summary>
    /// Los cuerpos no se atraviesan (§18.10): a paso fijo, me saca de cada
    /// criatura cercana (cuerpo y cabeza, con margen para la cámara) y
    /// aplica el empujón de un golpe.
    /// </summary>
    public void _separate(double dt)
    {
        if (_riding || (Game.PlanetSeed is null))
        {
            return;
        }
        var me = _myPos;
        var up = me.Normalized();
        var move = new Vector3(default(Vector3.CtorZero));
        if (_clock < _shoveUntil)
        {
            move.AddScaled(_shoveVel, dt);
        }
        if (_stepLeft > 0L)
        {
            double d = System.Math.Min(_stepLeft, _stepSpeed * dt);
            _stepLeft -= d;
            _stepped += d;
            move.AddScaled(_stepDir, d);
        }
        DartList<(Vector3, double)> spheres = new DartList<(Vector3, double)>();
        foreach ((Vector3 Center, string Key, double Radius) c in _candidates(me + move, 4.0, tired: true))
        {
            DartList<(JointKind, Vector3, double)> body = _props.ContainsKey(c.Key) ? (DartList<(JointKind, Vector3, double)>)(null) : (DartList<(JointKind, Vector3, double)>)(Creatures.PartsOf(c.Key));
            if ((body is null) || body.IsEmpty)
            {
                spheres.Add((c.Center, c.Radius));
                continue;
            }
            // Todo el cuerpo que se ve: cabeza, columna, patas y cola. La esfera
            // gorda del centro no: dejaba 0,5 u de aire (`golpes_reales.md` §3).
            foreach (var it104_ in body)
            {
                var at = it104_.Item2;
                double r = it104_.Item3;
                spheres.Add((at, r * BodyContact.VisibleScale));
            }
        }
        if (spheres.IsNotEmpty)
        {
            // De los pies a los ojos: tampoco te pasa por encima de la cámara.
            move.Add(BodyContact.PushAll(me + move, BodyContact.PlayerRadius + BodyContact.CameraMargin, spheres, up, fallback: -_lookDir(), down: BodyContact.Below, rise: BodyContact.Above));
            // En 3.ª persona la cámara va detrás: si entra en un cuerpo, el
            // viajero se aparta lo mismo (la cámara lo sigue) (§18.15).
            if (Game.FirstPersonAmount < 0.5)
            {
                var cam = Game.CameraPosition;
                var camUp = cam.Normalized();
                var @out = BodyContact.PushAll(cam + move, BodyContact.CameraMargin, spheres, camUp, fallback: _lookDir());
                if (@out.Length2 > 1e-12)
                {
                    move.Add(@out);
                }
            }
        }
        if (move.Length2 > 1e-12)
        {
            Game.Carry(move);
        }
    }

    /// <summary>Escribe dónde está cada uno (los cuerpos los mueve su controlador).</summary>
    public void _syncPositions(Fight f)
    {
        var b = f.FightValue;
        bool rain = (Game.Weather is { } sky) && sky.Now.Rain > 0.35;
        foreach (var x in b.Fighters.Values)
        {
            Vector3 p = default;
            if (x.Wild)
            {
                var k = f.WildKeys[x.Id];
                p = (k is null) ? (Vector3)(null) : (Vector3)(Creatures.CenterOf(k));
            }
            else if (x.Owner == _me)
            {
                p = (x.C.Species == 0) ? Game.LocalState.Bird.Body.Position : Creatures.CenterOf(CreatureLink.CompanionKey);
            }
            else
            {
                p = (x.C.Species == 0) ? _remotePos(x.Owner) : Creatures.CenterOf($"r:{x.Owner}");
            }
            if (p is not null)
            {
                x.Pos.SetFrom(p);
                x.InWater = Creatures.WaterDepthAt(p) > 0.08;
                x.InRain = (!x.InWater) && rain;
            }
        }
        foreach (var p in b.Players.Values)
        {
            Vector3 pos = (p.Id == _me) ? _myPos : _remotePos(p.Id);
            if (pos is not null)
            {
                p.Pos.SetFrom(pos);
                p.InWater = Creatures.WaterDepthAt(pos) > 0.08;
            }
            // Tensar, comer o cargar un hechizo es darles un momento.
            p.Busy = (p.Id == _me) && (Bow.Draw > 0.3 || SpellHand.Charging || Camp.Eating);
        }
    }

    public Vector3 _remotePos(string id)
    {
        return (Coop.Session is { } t106_ && t106_.Players.GetN(DartInt.TryParse(id)) is { } t105_ ? t105_.View.Rider.Position : default(Vector3));
    }

    /// <summary>V en la pelea (§7.1): la criatura de afuera cambió.</summary>
    public void _swapCheck()
    {
        var f = _mine;
        if (f is null)
        {
            return;
        }
        var cur = f.FightValue.CreatureOf(_me);
        var @out = Creatures.CompanionOut;
        long? outSeed = ((@out is not null) && Creatures.HasFighter) ? (long?)(@out.Genome.Seed) : (long?)(null);
        bool bird = Game.LocalState.Mounted;
        long? curSeed = (cur is { } t107_ ? ((long?)t107_.C.Seed) : default(long?));
        long? want = outSeed ?? (bird ? (long?)(Game.BirdSeed) : (long?)(null));
        if (want == curSeed)
        {
            return;
        }
        var p = f.FightValue.Players[_me];
        if (p.SwapLock > 0L)
        {
            return;
        }
        // la nueva entra al terminar la espera
        if (cur is not null)
        {
            _hp[cur.C.Seed] = cur.C.Hp;
        }
        var next = _myFighter();
        if (next is not null)
        {
            _prepare(next.C, f.Zone);
        }
        bool mounted = _riding && (next is not null);
        if (f.Host)
        {
            f.FightValue.SwapCreature(_me, next, mounted: mounted);
        }
        else
        {
            if (Coop.Session is { } t108_) t108_.SendGame(CombatNet.Swap(f.Zone.Id, (next is { } t109_ ? t109_.ToJson() : default(DartMap<string, object>)), mounted: mounted));
        }
    }

    public void _swing(MeleeStrike s)
    {
        var w = Melee.Weapon;
        _cut = s;
        _cutHit = new PlayerHit(@base: w.Damage * Equipment.MeleeFactor, mult: s.DamageMult, poise: w.Poise * s.PoiseMult, heavy: s.Heavy, charge: s.Charge, burn: w.Burns, twoHand: w.Kind == WeaponKind.TwoHand);
        // Golpe en caída (§17.10.5): bajando rápido, hacia abajo ×1,5.
        _cutPlunge = Air.Plunging(_downSpeed());
        if (_cutPlunge)
        {
            _cutHit = _cutHit.Scaled(AerialCombo.PlungeMult, 1.3);
        }
        _cutTouched.Clear();
        var (h, t) = _bladeWorld(WeaponPose.Of(Melee));
        _cutHand = h;
        _cutTip = t;
        var (g, p) = _realBlade(WeaponPose.Of(Melee));
        _realGrip = g;
        _realTip = p;
        _edgeGrip = _edgeTip = null;
        // El silbido siempre; el choque se suma si toca (§18.8).
        (double Gain, double Pitch) sw = ImpactLayers.Swish(s.Kind, Melee.Weapon.Kind);
        GameSounds.Combat(SfxKind.Swish, gain: sw.Gain, pitch: sw.Pitch);
        _sweepBlade();
    }

    /// <summary>El puño y la punta que se ven con la pose [p], en el mundo.</summary>
    public (Vector3, Vector3) _realBlade(WeaponPose p)
    {
        var (h, t) = HandView.BladeInEye(p, RealBlade.Length(Melee.Weapon.Id));
        var eye = _eye;
        var fwd = _lookDir();
        var up = eye.Normalized();
        up.Sub(fwd * up.Dot(fwd));
        up.Normalize();
        var right = up.Cross(fwd);
        Vector3 world(Vector3 v)
        {
            return eye + (right * v.X) + (up * v.Y) + (fwd * v.Z);
        }
        return (world(h), world(t));
    }

    /// <summary>
    /// Al levantar el arma mira qué hay delante y avanza lo que falta; lo
    /// vuelve a mirar hasta tocar, porque la criatura se mueve.
    /// </summary>
    public void _tickStep(double dt)
    {
        var phase = Melee.Phase;
        bool swinging = (phase == MeleePhase.Windup) || (phase == MeleePhase.Active) && _cutTouched.IsEmpty;
        if ((phase == MeleePhase.Windup) && (_phaseWas != MeleePhase.Windup))
        {
            _stepped = 0.0;
            _stepLook = 0L;
        }
        _phaseWas = phase;
        if ((!swinging) || _riding || Melee.Weapon.IsBow)
        {
            _stepLeft = 0.0;
            return;
        }
        if (_stepLook-- <= 0)
        {
            _stepLook = 3L;
            _aimStep();
        }
    }

    public void _aimStep()
    {
        _stepLeft = 0.0;
        if (_airborne())
        {
            return;
        }
        var w = Melee.Weapon;
        double most = SwingStep.Most(w) - _stepped;
        if (most <= 0L)
        {
            return;
        }
        var look = _lookDir();
        var up = _myPos.Normalized();
        var flat = look - (up * look.Dot(up));
        if (flat.Length2 < 1e-4)
        {
            return;
        }
        flat.Normalize();
        // Lo que le queda por barrer a la hoja.
        bool windup = Melee.Phase == MeleePhase.Windup;
        var pose = new global::Worldloom.Features.Combat.Domain.Melee(w);
        pose.Swing = Melee.Swing;
        pose.Charge = Melee.Charge;
        pose.Phase = MeleePhase.Active;
        double whole = pose.PhaseDuration;
        double t0 = windup ? 0.0 : Melee.T;
        var blade = D.Build(new DartList<(Vector3, Vector3)>(), l110_ =>
        {
            for (long i = 0; i <= 6; i++)
            {
                l110_.Add(_realBlade(WeaponPose.Of(D.Also(pose, o111_ => { o111_.T = t0 + (((whole - t0) * i) / 6L); }))));
            }
        });
        double? need = default;
        foreach ((Vector3 Center, string Key, double Radius) c in _candidates(_eye, w.Reach + 1.5))
        {
            double? n = SwingStep.Need(blade: blade, dir: flat, parts: _partsOf(c.Key, c.Center, c.Radius), most: most);
            if ((n is not null) && ((need is null) || n.Value < need.Value))
            {
                need = n.Value;
            }
        }
        if ((need is null) || need.Value < 0.02)
        {
            return;
        }
        // No se tira por un borde: el piso de llegada, cerca del de ahora.
        double here = Game.FlightWorld.SurfaceRadius(up);
        double there = Game.FlightWorld.SurfaceRadius((_myPos + (flat * need.Value)).Normalized());
        if (here - there > 0.6)
        {
            return;
        }
        _stepDir = flat;
        _stepLeft = need.Value;
        // Llega con el arma ya en camino: al primer tercio del tajo.
        double left = windup ? Melee.PhaseDuration - Melee.T + (whole / 3L) : (whole - Melee.T) / 2L;
        _stepSpeed = System.Math.Min(12.0, need.Value / System.Math.Max(0.03, left));
    }

    /// <summary>
    /// La hoja de la vista con la pose [p], en direcciones del mundo desde
    /// el ojo.
    /// </summary>
    public (Vector3, Vector3) _bladeWorld(WeaponPose p)
    {
        var (h, t) = HandView.BladeInView(p);
        var fwd = _lookDir();
        var up = _eye.Normalized();
        up.Sub(fwd * up.Dot(fwd));
        up.Normalize();
        var right = up.Cross(fwd);
        Vector3 world(Vector3 v)
        {
            var o112_ = ((right * v.X) + (up * v.Y) + (fwd * v.Z));
            o112_.Normalize();
            return o112_;
        }
        return (world(h), world(t));
    }

    /// <summary>
    /// Un paso del barrido: de la hoja anterior a la de ahora, contra cada
    /// blanco a la mano (§18.8). Termina al salir de la fase activa.
    /// </summary>
    public void _sweepBlade()
    {
        var s = _cut;
        var hit = _cutHit;
        if ((s is null) || (hit is null))
        {
            return;
        }
        bool ending = Melee.Phase != MeleePhase.Active;
        // Al terminar, la hoja llega al final del arco.
        WeaponPose pose = ending ? WeaponPose.Of(D.Also(new global::Worldloom.Features.Combat.Domain.Melee(Melee.Weapon), o113_ =>
        {
            o113_.Swing = s.Kind;
            o113_.Phase = MeleePhase.Active;
            o113_.T = 1e9;
        })) : WeaponPose.Of(Melee);
        var (h1, t1) = _bladeWorld(pose);
        var eye = _eye;
        double reach = Melee.Weapon.Reach + _saddleReach;
        // La estela del filo (§18.10): la mitad de afuera de la hoja, en 3
        // posiciones entre el paso anterior y este.
        Vector3 edgeColor = s.Heavy ? Vector3.Create(1.6, 1.3, 0.9) : Vector3.Create(1.4, 1.45, 1.6);
        // En 1.ª persona, pegada a la hoja que se ve (§18.16): el segmento
        // del golpe llega al alcance del arma y su estela salía lejos, en el
        // cielo. En 3.ª, el segmento (el arco del cuerpo).
        (Vector3, Vector3)? seen = (Game.FirstPersonAmount > 0.5) ? ((Vector3, Vector3)?)(Camp.VisibleBlade) : ((Vector3, Vector3)?)(null);
        if (seen is not null)
        {
            var (g12, p12) = seen.Value;
            var g0 = _edgeGrip ?? g12;
            var p0 = _edgeTip ?? p12;
            for (long i = 1; i <= 3; i++)
            {
                double k = (double)i / 3;
                var a = g0 + ((g12 - g0) * k);
                var b = p0 + ((p12 - p0) * k);
                foreach (double f in DartList<double>.Unmodifiable(new double[] { 0.55, 0.78, 1.0 }))
                {
                    View.Edge(a + ((b - a) * f), edgeColor, size: 0.009, near: FightZoneView.BladeNear);
                }
            }
            _edgeGrip = g12;
            _edgeTip = p12;
        }
        else
        {
            _edgeGrip = _edgeTip = null;
            for (long i = 1; i <= 3; i++)
            {
                double k = (double)i / 3;
                var h = (_cutHand + ((h1 - _cutHand) * k));
                h.Normalize();
                var t = (_cutTip + ((t1 - _cutTip) * k));
                t.Normalize();
                var (a, b) = BladeSweep.Segment(eye, h, t, reach);
                foreach (double f in DartList<double>.Unmodifiable(new double[] { 0.55, 0.78, 1.0 }))
                {
                    View.Edge(a + ((b - a) * f), edgeColor);
                }
            }
        }
        var (g1, p1) = _realBlade(pose);
        foreach ((Vector3 Center, string Key, double Radius) c in _candidates(eye, reach + 1.5))
        {
            if (_cutTouched.Contains(c.Key))
            {
                continue;
            }
            // Contra las esferas de su cuerpo: cabeza, torso, patas, cola
            // (§18.12). A pie pega la hoja que se ve (`golpes_reales.md` §3);
            // desde la silla, la alargada de antes: la criatura queda abajo y no
            // hay paso que dar.
            var parts = _partsOf(c.Key, c.Center, c.Radius);
            (Vector3 At, Vector3 Center, BodyPart Part)? got = _riding ? HitParts.Sweep(eye: eye, hand0: _cutHand, tip0: _cutTip, hand1: h1, tip1: t1, reach: reach, parts: parts) : RealBlade.Sweep(a0: _realGrip, b0: _realTip, a1: g1, b1: p1, parts: parts);
            if (got is null)
            {
                continue;
            }
            if (!_riding)
            {
                double gap = DartDouble.Infinity;
                foreach ((Vector3 Center, BodyPart Part, double Radius) q in parts)
                {
                    gap = System.Math.Min(gap, got.Value.At.DistanceTo(q.Center) - q.Radius);
                }
                DebugContact = (Gap: gap, Step: _stepped);
                if (HitLog is { } t114_) t114_.Add(($"{Melee.Swing.EnumName}: hoja a {D.ToStringAsFixed(gap, 3L)} u, " + $"paso {D.ToStringAsFixed(_stepped, 2L)} u, {got.Value.Part.EnumName}"));
                _stepLeft = 0.0;
                if (OnHit is { } t115_) t115_();
            }
            _contact(s, hit.Scaled(got.Value.Part.Damage, got.Value.Part.Poise), c.Key, c.Center, got.Value.At, first: _cutTouched.IsEmpty, part: got.Value.Part);
            if (_cutPlunge)
            {
                _cutPlunge = false;
                _airReward("Golpe en caída");
            }
            _cutTouched.Add(c.Key);
        }
        _cutHand = h1;
        _cutTip = t1;
        _realGrip = g1;
        _realTip = p1;
        if (ending)
        {
            _cut = null;
        }
    }

    /// <summary>
    /// Las esferas del cuerpo de [key] (§18.12); sin cuerpo cargado (o el
    /// muñeco), una sola: [center] y [radius].
    /// </summary>
    public DartList<(Vector3 Center, BodyPart Part, double Radius)> _partsOf(string key, Vector3 center, double radius)
    {
        DartList<(JointKind, Vector3, double)> raw = _props.ContainsKey(key) ? (DartList<(JointKind, Vector3, double)>)(null) : (DartList<(JointKind, Vector3, double)>)(Creatures.PartsOf(key));
        if ((raw is null) || raw.IsEmpty)
        {
            return DartList<(Vector3 Center, BodyPart Part, double Radius)>.Of(new (Vector3 Center, BodyPart Part, double Radius)[]
            {
                (Center: center, Part: BodyPart.Torso, Radius: radius),
            });
        }
        return D.Build(new DartList<(Vector3 Center, BodyPart Part, double Radius)>(), l116_ =>
        {
            foreach (var it117_ in raw)
            {
                var j = it117_.Item1;
                var c = it117_.Item2;
                double r = it117_.Item3;
                l116_.Add((Center: c, Part: ((BodyPart)(j switch
                {
                    var c118_ when c118_ == JointKind.Head => BodyPart.Head,
                    var c119_ when ((c119_ == JointKind.Thigh || c119_ == JointKind.Shin) || c119_ == JointKind.Cannon) => BodyPart.Leg,
                    var c120_ when c120_ == JointKind.Tail => BodyPart.Tail,
                    _ => BodyPart.Torso,
                })), Radius: r));
            }
        });
    }

    public void _mark(string key, Vector3 at, bool heavy)
    {
        var parts = Creatures.PartsOf(key);
        if ((parts is null) || parts.IsEmpty)
        {
            return;
        }
        long best = 0;
        for (long i = 1; i < parts.Length; i++)
        {
            (JointKind, Vector3, double) a = parts[i];
            (JointKind, Vector3, double) b = parts[best];
            if (at.DistanceTo(a.Item2) - a.Item3 < at.DistanceTo(b.Item2) - b.Item3)
            {
                best = i;
            }
        }
        // En la piel, no adentro.
        (JointKind, Vector3, double) p = parts[best];
        var @out = at - p.Item2;
        if (@out.Length2 > 1e-8)
        {
            @out.Normalize();
        }
        if (_marks.Length >= 8)
        {
            _marks.RemoveAt(0L);
        }
        _marks.Add((Big: heavy ? 1.5 : 1.0, Key: key, Off: @out * p.Item3, Part: best, Until: _clock + MarkTime));
    }

    public void _glowMarks()
    {
        if (_marks.IsEmpty)
        {
            return;
        }
        _marks.RemoveWhere(((double Big, string Key, Vector3 Off, long Part, double Until) m) => _clock > m.Until);
        foreach ((double Big, string Key, Vector3 Off, long Part, double Until) m in _marks)
        {
            var parts = Creatures.PartsOf(m.Key);
            if ((parts is null) || m.Part >= parts.Length)
            {
                continue;
            }
            double k = (m.Until - _clock) / MarkTime;
            View.Glow(parts[m.Part].Item2 + m.Off, Vector3.Create(1.3, 1.05, 0.55) * k, 0.035 * m.Big);
        }
    }

    /// <summary>La hoja tocó a [key] en [at] (§4.6.1, §18.8), en [part] (§18.12).</summary>
    public void _contact(MeleeStrike s, PlayerHit hit, string key, Vector3 center, Vector3 at, bool first, BodyPart part = null)
    {
        part ??= BodyPart.Torso;
        var w = Melee.Weapon;
        var eye = _eye;
        var up = eye.Normalized();
        if (part == BodyPart.Head)
        {
            _headPopUntil = _clock + 0.5;
        }
        _myHit(key, hit);
        // El cuerpo reacciona: la cabeza atrás y el destello (§4.6.1).
        Creatures.HitReaction(key, center - eye, HitFeedback.Recoil(s.Kind), warm: s.Heavy, at: at);
        var mat = _materialOf(key);
        _mark(key, at, s.Heavy);
        View.Burst(at, _sparkColor(mat, s.Heavy), big: s.Heavy || (part == BodyPart.Head), scale: FightZoneView.HitScale, life: FightZoneView.HitLife);
        // Retrocede alejándose de mí (§4.6), en 0,2 s.
        var away = center - eye;
        away.Sub(up * away.Dot(up));
        if (away.Length2 > 1e-6)
        {
            _knock[key] = (Dir: away.Normalized(), Speed: HitFeedback.Knockback(s.Kind) / 0.2, Until: _clock + 0.2);
        }
        if (!first)
        {
            return;
        }
        // El bastón o la varita que conecta devuelve maná (§17.8).
        if (w.IsCaster)
        {
            Mana.OnHit();
        }
        // Parón, temblor y sonido según el material (§4.6).
        // La hoja se frena donde toca (`golpes_reales.md` §3.3) en vez de
        // congelar el mundo; montado, como antes.
        double stop = HitFeedback.HitStop(s.Kind, charge: s.Charge);
        if (_riding)
        {
            Game.SlowTime(stop, 0.05);
        }
        else
        {
            _stuckUntil = _clock + stop;
        }
        _bounce = 1.0;
        var (yaw, pitch) = HitFeedback.Kick(s.Kind);
        _kick(yaw, pitch);
        // En capas (§18.11): el choque del material y la capa grave del peso.
        var wk = Melee.Weapon.Kind;
        (double Gain, double Pitch) hm = ImpactLayers.Material(s.Kind, wk);
        GameSounds.Combat(((SfxKind)(mat switch
        {
            var c122_ when c122_ == HitMaterial.Flesh => SfxKind.HitFlesh,
            var c123_ when c123_ == HitMaterial.Hard => SfxKind.HitHard,
            var c124_ when c124_ == HitMaterial.Wet => SfxKind.HitWet,
        })), gain: hm.Gain, pitch: hm.Pitch);
        (double Gain, double Pitch) th = ImpactLayers.Thump(s.Kind, wk, charge: s.Charge);
        GameSounds.Combat(SfxKind.Thump, gain: th.Gain, pitch: th.Pitch);
    }

    public HitMaterial _materialOf(string key)
    {
        var g = Creatures.GenomeOf(key);
        return (g is null) ? HitMaterial.Flesh : HitFeedback.MaterialOf(g.Species.Plan, g.Species.Elements);
    }

    public static Vector3 _sparkColor(HitMaterial m, bool heavy)
    {
        return ((Vector3)(m switch
        {
            var c125_ when c125_ == HitMaterial.Flesh => heavy ? Vector3.Create(2.0, 1.4, 0.9) : Vector3.Create(1.5, 1.2, 1.0),
            var c126_ when c126_ == HitMaterial.Hard => heavy ? Vector3.Create(2.4, 2.0, 1.2) : Vector3.Create(1.9, 1.7, 1.2),
            var c127_ when c127_ == HitMaterial.Wet => heavy ? Vector3.Create(1.0, 1.7, 2.4) : Vector3.Create(0.9, 1.4, 1.9),
        }));
    }

    /// <summary>
    /// Mi golpe a la salvaje [key] (criatura): en mi pelea cuenta; fuera,
    /// la abre (§2).
    /// </summary>
    public void _myHit(string key, PlayerHit hit)
    {
        // El +25 % de un combo bien hecho (§17.10.6), al siguiente golpe.
        double bonus = Air.TakeBonus();
        if (bonus != 1)
        {
            hit = hit.Scaled(bonus, 1.0);
        }
        if (_props.ContainsKey(key))
        {
            _hitProp(key, hit);
            return;
        }
        if (_carapaceStops(key, hit))
        {
            hit = hit.Scaled(Carapace.Damage, Carapace.Poise);
        }
        var f = _mine;
        if (f is null)
        {
            _openByHit(key, hit: hit);
            return;
        }
        var id = _combatantIdOf(f, key);
        if (id is null)
        {
            return;
        }
        if (f.Host)
        {
            f.FightValue.PlayerHit(_me, id, hit);
        }
        else
        {
            if (Coop.Session is { } t128_) t128_.SendGame(CombatNet.Damage(f.Zone.Id, id, hit));
        }
    }

    /// <summary>La coraza de [key] paró [hit]: rebota, y se ve y se oye (`combate_v3.md` §7).</summary>
    public bool _carapaceStops(string key, PlayerHit hit)
    {
        var g = Creatures.GenomeOf(key);
        var at = Creatures.CenterOf(key);
        var forward = Creatures.ForwardOf(key);
        if (g is null || at is null || forward is null || !Carapace.Has(g.Species.Elements))
        {
            return false;
        }
        var id = (_mine is { } mine) ? _combatantIdOf(mine, key) : null;
        var who = (id is null) ? null : _mine.FightValue.Fighters[id];
        bool open = who is not null && (who.Broken > 0L || who.Stagger > 0L || who.Exposed > 0L);
        if (!Carapace.Stops(hit, Carapace.InFront(at, forward, _myPos), open))
        {
            return false;
        }
        var toMe = _myPos - at;
        toMe.Normalize();
        View.Burst(at + (toMe * (0.45 * g.Size)), Vector3.Create(1.6, 1.5, 1.2));
        GameSounds.Combat(SfxKind.Clang, gain: 0.7, pitch: 1.35);
        return true;
    }

    public string _combatantIdOf(Fight f, string key)
    {
        foreach (var e in f.WildKeys.Entries)
        {
            if (((string)(object)e.Value) == key)
            {
                return ((string)(object)e.Key);
            }
        }
        return null;
    }

    // ── El arco (§5) ─────────────────────────────────────────────────────
    public void _shoot(double draw)
    {
        var kind = ArrowNow;
        if (kind is null || !Camp.Inventory.Remove(kind.Id, 1L))
        {
            return;
        }
        var eye = Game.CameraPosition;
        // Por donde mira la cámara, con su inclinación: hacia arriba sale
        // hacia arriba (§18.30; el rumbo de [_lookDir] es horizontal).
        var look = _aimDir();
        // Agotado, la flecha sale torcida (§4.1).
        if (Melee.Stamina.Exhausted)
        {
            var up = eye.Normalized();
            var side = up.Cross(look);
            side.Normalize();
            double a2 = (D.Mod((_clock * 13.7), 1L)) * 2L - 1L;
            double b = (D.Mod((_clock * 7.9), 1L)) * 2L - 1L;
            look.AddScaled(side, a2 * BowDraw.TiredSpread);
            look.AddScaled(up, b * BowDraw.TiredSpread);
            look.Normalize();
        }
        // Sale de la flecha que se ve en el arco (no del centro de la
        // cámara, donde tapaba la pantalla un cuadro) y va a lo que marca la
        // mira: el primer blanco o suelo del rayo de la vista (§18.17, §5.0).
        // A tope cae en la mira; floja, antes y por el mismo rumbo.
        var aimAt = ArrowFlight.AimPoint(eye: eye, look: look, reach: _aimReach(eye, look));
        var from = Camp.VisibleArrowTip;
        if (from is null)
        {
            from = eye + (look * 0.3);
        }
        else if (Game.FirstPersonAmount > 0.5)
        {
            // La de la vista está achicada a < 0,6 u del ojo y la que vuela es
            // de tamaño real: por el mismo rayo, más lejos (mismo punto de la
            // pantalla).
            var ray = (from - eye);
            ray.Normalize();
            from = eye + (ray * (ShotStart / System.Math.Max(0.3, ray.Dot(look))));
        }
        // A tope compensa la caída y llega a la mira; floja cae antes (§5).
        double gravityScale = (Equipment.HawkEye ? 0.5 : 1.0) * kind.Gravity;
        // El tier del arco en la mano (§5.0.2): cuánto sale y cuánto pega.
        (double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint) bow = BowTiers.Of(_held) ?? BowTiers.Rustic;
        var a = Arrows.Shoot(from, ArrowFlight.AimFor(from, aimAt, draw, gravityScale: gravityScale, bow: bow), draw, gravityScale: gravityScale, bow: bow, kind: kind);
        // Cayendo, la flecha hereda tu caída (§17.10.2) y su acierto es un
        // tiro en el aire.
        if (Air.Falling)
        {
            a.Velocity.Add(Game.LocalState.Rider.Velocity);
            _airShots.Add(a.Id);
        }
        var target = Creatures.AimedWild(eye, look, 80.0);
        if (target is not null)
        {
            _arrowAim[a.Id] = target;
        }
        _sendArrow(a);
        if (ArrowPhoto.On)
        {
            System.Func<Vector3, double> sr = Game.FlightWorld.SurfaceRadius;
            double over(Vector3 p)
            {
                return p.Length - sr(p.Normalized());
            }
            ArrowPhoto.Note(($"suelta: tensión {D.ToStringAsFixed(draw, 2L)}, " + $"{D.ToStringAsFixed(a.Velocity.Length, 1L)} u/s; mira a " + $"{D.ToStringAsFixed(eye.DistanceTo(aimAt), 1L)} u; ojo " + $"{D.ToStringAsFixed(over(eye), 2L)}, pies {D.ToStringAsFixed(over(_myPos), 2L)}, " + $"salida {D.ToStringAsFixed(over(from), 2L)} u sobre el suelo; " + $"ojo→salida {D.ToStringAsFixed(eye.DistanceTo(from), 2L)} u; " + $"mira {D.ToStringAsFixed(((System.Math.Asin(look.Dot(eye.Normalized())) * 180L) / System.Math.PI), 1L)}° " + "sobre la horizontal; rayo sobre el suelo a 1/2/4/8 u: " + $"{DartList<double>.Of(new double[] { 1.0, 2.0, 4.0, 8.0 }).Map((System.Func<double, string>)((double k) => D.ToStringAsFixed(over(eye + (look * k)), 2L))).Join(" / ")}; " + $"blancos {_targetsForArrows().Length}"));
        }
        GameSounds.Combat(SfxKind.BowString, pitch: 0.85 + 0.3 * draw);
        _arrowTargets = _targetsForArrows();
    }

    /// <summary>Hacia dónde mira la cámara de verdad (con la inclinación).</summary>
    public Vector3 _aimDir()
    {
        var m = Game.CameraNode.GlobalTransform;
        var f = Vector3.Create(m[8L], m[9L], m[10L]);
        return (f.Length2 < 1e-8) ? _lookDir() : (D.Also(f, o129_ => { o129_.Normalize(); }));
    }

    /// <summary>El suelo para la flecha: el del terreno o, sobre el mar, el agua.</summary>
    public double _arrowGround(Vector3 dir)
    {
        var w = Game.FlightWorld;
        double g = w.SurfaceRadius(dir);
        return w.IsWater(dir) ? System.Math.Max(g, w.SeaRadius) : g;
    }

    /// <summary>De qué es el suelo donde cae: agua, roca o tierra.</summary>
    public ArrowSurface _arrowGroundKind(Vector3 dir)
    {
        var w = Game.FlightWorld;
        if (w.IsWater(dir) && w.SeaRadius >= w.SurfaceRadius(dir))
        {
            return ArrowSurface.Water;
        }
        // El muestreador pide la dirección unitaria, no el punto.
        var d = dir.Normalized();
        return ((ArrowSurface)(w.Sampler.Sample(d.X, d.Y, d.Z).Biome switch
        {
            var c130_ when (c130_ == Biome.Rock || c130_ == Biome.Cliffs) => ArrowSurface.Stone,
            _ => ArrowSurface.Soil,
        }));
    }

    /// <summary>
    /// Lo sólido del mundo en el tramo: piedras (se rompe), árboles y
    /// construcciones (se clava). Los titanes no: son criaturas.
    /// </summary>
    public (ArrowSurface Surface, double T)? _arrowSolid(Vector3 from, Vector3 to)
    {
        (ArrowSurface Surface, double T)? water = _arrowCellWater(from, to);
        (object Key, bool Rock, double T)? hit = Game.FlightWorld.Obstacles.ArrowAlong(from, to, 0.01, Camp.TrunkShape);
        var k = (hit is { } t132_ ? t132_.Key : default(object));
        if ((hit is null) || ((k is (string, object)) && ((((string, object))k).Item1 == "coloso")))
        {
            return water;
        }
        if ((water is not null) && water.Value.T < hit.Value.T)
        {
            return water.Value;
        }
        return (Surface: hit.Value.Rock ? ArrowSurface.Stone : ArrowSurface.Wood, T: hit.Value.T);
    }

    /// <summary>
    /// El agua de celdas en el tramo (§18.30): el primero de
    /// [ArrowWater.samples] puntos con agua, si el comienzo no la tenía.
    /// </summary>
    public (ArrowSurface Surface, double T)? _arrowCellWater(Vector3 from, Vector3 to)
    {
        System.Func<Vector3, bool> wet = CellWaterAt;
        if (wet is null)
        {
            return null;
        }
        double? t = ArrowWater.FirstWet(from, to, wet);
        return (t is null) ? ((ArrowSurface Surface, double T)?)(null) : ((ArrowSurface Surface, double T)?)((Surface: ArrowSurface.Water, T: t.Value));
    }

    public DartList<(Vector3 Center, double Radius)> _arrowFires()
    {
        return (FireSources is { } t133_ ? t133_(_myPos, 120.0) : default(DartList<(Vector3 Center, double Radius)>)) ?? new DartList<(Vector3 Center, double Radius)>();
    }

    /// <summary>Las puntas de las flechas encendidas en vuelo (para sus llamas).</summary>
    public IEnumerable<Vector3> BurningArrowTips
    {
        get
        {
            foreach (var a in Arrows.Arrows)
            {
                if (a.Burning && (!a.Stuck))
                {
                    yield return a.Position;
                }
            }
        }
    }

    /// <summary>Recoge las clavadas en madera al pasar a su lado (§18.30).</summary>
    public void _pickArrows()
    {
        var up = _myPos.Normalized();
        var got = Arrows.PickedNear(_myPos + (up * 0.25), PickReach, a => Camp.Inventory.Add(a.Kind.Id, 1L));
        long n = got.Length;
        if (n == 0)
        {
            return;
        }
        Camp.MarkWorldDirty();
        if (Coop.Session is { } t134_) t134_.SendGame(new DartMap<string, object>
        {
            { "k", "f7recoge" },
            { "l", D.Build(new DartList<DartList<object>>(), l135_ =>
            {
                foreach (var it136_ in got)
                {
                    var o = it136_.Item1;
                    long i = it136_.Item2;
                    l135_.Add(DartList<object>.Of(new object[] { _ownerOut(o), i }));
                }
            }) },
        });
        Creatures.Say((n == 1) ? "+1 flecha" : $"+{n} flechas");
    }

    /// <summary>El dueño de una flecha para el mensaje ('' es la mía).</summary>
    public string _ownerOut(string o)
    {
        return DartString.IsEmpty(o) ? _me : o;
    }

    /// <summary>El dueño de una flecha que llega (la mía vuelve a ser '').</summary>
    public string _ownerIn(object o)
    {
        return (D.Eq(o, _me)) ? "" : $"{D.S(o)}";
    }

    public void _sendArrow(Arrow a)
    {
        if (Coop.Session is { } t137_) t137_.SendGame(new DartMap<string, object>
        {
            { "k", "f7flecha" },
            { "a", D.Build(new DartMap<string, object>(), l138_ =>
            {
                l138_.AddAll(a.ToJson());
                l138_["o"] = _me;
            }) },
        });
    }

    public void _sendArrowEnd(Arrow a)
    {
        if (a.Lodged)
        {
            Camp.MarkWorldDirty();
        }
        if (Coop.Session is { } t139_) t139_.SendGame(D.Build(new DartMap<string, object>(), l140_ =>
        {
            l140_["k"] = "f7flechafin";
            l140_["i"] = a.Id;
            if (a.Lodged)
            {
                l140_["a"] = D.Build(new DartMap<string, object>(), l141_ =>
                {
                    l141_.AddAll(a.ToJson());
                    l141_["o"] = _me;
                });
            }
            if (a.StuckTo is not null)
            {
                l140_["c"] = true;
            }
        }));
    }

    /// <summary>
    /// La flecha de otro tocó algo aquí: solo lo que se ve y se oye (el daño
    /// y lo que queda lo pone quien la disparó).
    /// </summary>
    public void _remoteArrowHit((Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface) h)
    {
        _whistle(h);
        if (h.Key is not null)
        {
            View.Burst(h.At, _sparkColor(_materialOf(h.Key), false));
            return;
        }
        switch (h.Surface)
        {
            case var c142_ when c142_ == ArrowSurface.Stone:
                View.Burst(h.At, Vector3.Create(0.7, 0.68, 0.62));
                break;
            case var c143_ when c143_ == ArrowSurface.Water:
                View.Burst(h.At, Vector3.Create(0.75, 0.88, 1.0));
                break;
            default:
                break;
        }
    }

    /// <summary>
    /// Una flecha de otro jugador [from] (`f7flecha`, `f7flechafin`,
    /// `f7recoge`).
    /// </summary>
    public void _arrowMessage(long from, string k, DartMap<string, object> d)
    {
        var who = $"{from}";
        switch (k)
        {
            case "f7flecha":
                var j = ((D.AsMap<object, object>(d["a"])) is { } t144_ ? t144_.Cast<string, object>() : default(DartMap<string, object>));
                if (j is null)
                {
                    return;
                }
                Arrows.Adopt(Arrow.FromJson(D.Build(new DartMap<string, object>(), l145_ =>
                {
                    l145_.AddAll(j);
                    l145_["o"] = who;
                })));
                break;
            case "f7flechafin":
                long? id = D.WholeOrNull(d["i"]);
                if (id is null)
                {
                    return;
                }
                var j2 = ((D.AsMap<object, object>(d["a"])) is { } t147_ ? t147_.Cast<string, object>() : default(DartMap<string, object>));
                if (j2 is not null)
                {
                    Arrows.Adopt(Arrow.FromJson(D.Build(new DartMap<string, object>(), l148_ =>
                    {
                        l148_.AddAll(j2);
                        l148_["o"] = who;
                    })));
                    Camp.MarkWorldDirty();
                }
                else if ((!D.Eq(d["c"], true)) || ((Arrows.Find(who, id.Value) is { } t149_ ? ((bool?)t149_.Lodged) : default(bool?)) ?? false))
                {
                    // Se acabó (o allá dio en una criatura y aquí en madera: no
                    // queda clavada para recogerla dos veces).
                    Arrows.RemoveAll(DartList<(string, long)>.Of(new (string, long)[] { (who, id.Value) }));
                }
                break;
            case "f7recoge":
                var l = (D.AsList<object>(d["l"])) ?? new DartList<object>();
                if (Arrows.RemoveAll(D.Build(new DartList<(string, long)>(), l150_ =>
                {
                    foreach (var e in l.Cast<DartList<object>>())
                    {
                        l150_.Add((_ownerIn(e[0]), D.Whole(e[1])));
                    }
                })) > 0)
                {
                    Camp.MarkWorldDirty();
                }
                break;
        }
    }

    /// <summary>Las clavadas en madera para guardar (con su dueño de verdad).</summary>
    public object _lodgedJson()
    {
        return D.Build(new DartList<DartMap<string, object>>(), l151_ =>
        {
            foreach (var j in Arrows.ToJson())
            {
                l151_.Add(D.Build(new DartMap<string, object>(), l152_ =>
                {
                    l152_.AddAll(j);
                    l152_["o"] = _ownerOut((string)j["o"]);
                }));
            }
        });
    }

    public void _loadLodged(object json)
    {
        var l = (D.AsList<object>(json)) ?? new DartList<object>();
        Arrows.LoadJson(D.Build(new DartList<object>(), l153_ =>
        {
            foreach (var j in l.Cast<DartMap<object, object>>())
            {
                l153_.Add(D.Build(new DartMap<string, object>(), l154_ =>
                {
                    l154_.AddAll(j.Cast<string, object>());
                    l154_["o"] = _ownerIn(j["o"]);
                }));
            }
        }));
    }

    /// <summary>
    /// Hasta dónde llega la mira (u): el primer blanco de flecha o el suelo
    /// que cruza el rayo de [eye] por [look]; si nada, [aimReachMax].
    /// </summary>
    public double _aimReach(Vector3 eye, Vector3 look)
    {
        return _aimHit(eye, look).Reach;
    }

    /// <summary>Como [_aimReach], y si lo que toca es un blanco (no el suelo).</summary>
    public (double Reach, bool Target) _aimHit(Vector3 eye, Vector3 look)
    {
        double best = AimReachMax;
        bool target = false;
        foreach ((Vector3 Center, string Key, double Radius) t in _targetsForArrows())
        {
            double k = (t.Center - eye).Dot(look);
            if (k <= 0.5 || k - t.Radius >= best)
            {
                continue;
            }
            double miss = (eye + (look * k)).DistanceTo(t.Center);
            if (miss > t.Radius)
            {
                continue;
            }
            double near = k - System.Math.Sqrt(t.Radius * t.Radius - miss * miss);
            if (near < best)
            {
                best = near;
                target = true;
            }
        }
        System.Func<Vector3, double> ground = Game.FlightWorld.SurfaceRadius;
        bool under(double k)
        {
            var p = eye + (look * k);
            return p.Length <= ground(p.Normalized());
        }
        for (double k = 1.0; k < best; k += 0.5)
        {
            if (!under(k))
            {
                continue;
            }
            // Afinado: el paso de 0,5 u dejaba la mira hasta 0,5 u pasada.
            double lo = k - 0.5;
            double hi = k;
            for (long i = 0; i < 8; i++)
            {
                double mid = (lo + hi) / 2L;
                if (under(mid))
                {
                    hi = mid;
                }
                else
                {
                    lo = mid;
                }
            }
            return (Reach: System.Math.Max(hi, 0.5), Target: false);
        }
        return (Reach: System.Math.Max(best, 1.0), Target: target);
    }

    public DartList<(Vector3 Center, string Key, double Radius)> _targetsForArrows()
    {
        DartList<(Vector3 Center, string Key, double Radius)> @out = new DartList<(Vector3 Center, string Key, double Radius)>();
        foreach ((Vector3 Center, string Key, double Radius) c in _candidates(_myPos, 70.0))
        {
            @out.Add((Center: c.Center, Key: c.Key, Radius: c.Radius));
        }
        var extra = (ExtraArrowTargets is { } t155_ ? t155_(_myPos) : default(DartList<(Vector3 Center, string Key, double Radius)>));
        if (extra is not null)
        {
            @out.AddAll(extra);
        }
        return @out;
    }

    public void _arrowHit((Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface) h)
    {
        _arrowAim.Remove(h.Arrow.Id);
        _whistle(h);
        var key = h.Key;
        if (_rangeFrom is var s156_ && s156_ is { } t157_ && t157_ is var from && DartString.IsEmpty(h.Arrow.Owner))
        {
            var up = from.Normalized();
            var to = h.At - from;
            double flat = (to - (up * to.Dot(up))).Length;
            ArrowPhoto.Note(($"cae a {D.ToStringAsFixed(flat, 1L)} u, " + $"{D.ToStringAsFixed(to.Dot(up), 1L)} u de desnivel " + $"(tensión {D.ToStringAsFixed(h.Arrow.Draw, 2L)}, {D.S(key ?? (h.Surface is { } t158_ ? t158_.EnumName : default(string)))})"));
        }
        if (key is null)
        {
            _airShots.Remove(h.Arrow.Id);
            _arrowWorld(h);
            return;
        }
        // Acierto (§17.3): chispas y sonido del material y el hit-marker.
        var mat = _materialOf(key);
        View.Burst(h.At, _sparkColor(mat, h.Arrow.Draw >= 0.95));
        GameSounds.Combat(((SfxKind)(mat switch
        {
            var c160_ when c160_ == HitMaterial.Flesh => SfxKind.HitFlesh,
            var c161_ when c161_ == HitMaterial.Hard => SfxKind.HitHard,
            var c162_ when c162_ == HitMaterial.Wet => SfxKind.HitWet,
        })), gain: 0.8, pitch: 1.15);
        HitMarkFull = h.Arrow.Draw >= 0.95;
        HitMark.Value++;
        if ((OnExtraArrowHit is { } t163_ ? t163_(key, h.At) : default(bool?)) ?? false)
        {
            _recoverArrow(h.Arrow);
            return;
        }
        // La parte más cercana a donde se clavó (§18.12).
        var part = HitParts.Nearest(_partsOf(key, Creatures.CenterOf(key) ?? h.At, 0.5), h.At);
        if (part == BodyPart.Head)
        {
            _headPopUntil = _clock + 0.5;
        }
        var hit = new PlayerHit(@base: ArrowFlight.DamageFor(h.Arrow.Draw) * h.Arrow.Power, poise: 1.5, charge: h.Arrow.Draw, arrow: true, burn: h.Burning).Scaled(part.Damage * _arrowPower(h.Arrow, key, mat), part.Poise * h.Arrow.Kind.Poise);
        _myHit(key, hit);
        if (_airShots.Remove(h.Arrow.Id))
        {
            _airReward("Tiro en el aire");
        }
        Creatures.HitReaction(key, h.Arrow.Velocity, HitFeedback.RecoilRanged(h.Arrow.Draw));
        // 1 de cada 2 se recupera (§5.1).
        _recoverArrow(h.Arrow);
    }

    /// <summary>La mitad se recupera al dar; la que sigue volando y la de fuego, no.</summary>
    public void _recoverArrow(Arrow a)
    {
        if (a.Stuck && (!a.Kind.Fire) && D.IsEven(a.Id))
        {
            Camp.Inventory.Add(a.Kind.Id, 1L);
        }
    }

    /// <summary>La silbadora suena donde cae y las salvajes van a ver (`combate_v3.md` §4).</summary>
    public void _whistle((Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface) h)
    {
        if (!h.Arrow.Kind.Whistle || (h.Surface == ArrowSurface.Water))
        {
            return;
        }
        GameSounds.Combat(SfxKind.BirdCall, gain: 1.0, pitch: 1.5);
        View.Burst(h.At, Vector3.Create(1.0, 0.95, 0.75));
        Creatures.HearNoise(h.At);
    }

    /// <summary>La flecha que saldría ahora (null: no quedan).</summary>
    public ArrowKind ArrowNow => ArrowKind.Ready(ArrowItem, id => Camp.Inventory.Count(id));

    /// <summary>R con el arco: la siguiente flecha que llevas (`combate_v3.md` §4).</summary>
    public bool _cycleArrow(long dir)
    {
        var next = ArrowKind.Next(ArrowItem, dir, id => Camp.Inventory.Count(id));
        if (next is null || next == ArrowNow)
        {
            return true;
        }
        ArrowItem = next.Id;
        // La que estaba en la cuerda se guarda: hay que volver a tensar.
        _cancelBow = Bow.Drawing;
        GameSounds.Combat(SfxKind.Cloth, gain: 0.5, pitch: 1.4);
        _save();
        return true;
    }

    /// <summary>
    /// La flecha cayó en el mundo (§18.30): según dónde, se clava, se
    /// rompe, queda tirada o se hunde. Encendida, prende lo que arde y se
    /// consume (`fuego.md` §1).
    /// </summary>
    public void _arrowWorld((Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface) h)
    {
        var a = h.Arrow;
        if (h.Burning && (h.Surface != ArrowSurface.Water) && ((IgniteAt is { } t164_ ? t164_(h.At) : default(bool?)) ?? false))
        {
            a.Done = true;
            a.Stuck = false;
            View.Burst(h.At, Vector3.Create(1.0, 0.55, 0.15));
            return;
        }
        a.Burning = false;
        if (a.Kind.Fire)
        {
            // Se consume aunque no haya prendido nada.
            a.Done = true;
            a.Stuck = false;
            View.Burst(h.At, (h.Surface == ArrowSurface.Water) ? Vector3.Create(0.75, 0.88, 1.0) : Vector3.Create(1.0, 0.55, 0.15));
            return;
        }
        switch (h.Surface)
        {
            case var c165_ when c165_ == ArrowSurface.Stone:
                // Astillas grises y el golpe duro.
                View.Burst(h.At, Vector3.Create(0.7, 0.68, 0.62));
                GameSounds.Combat(SfxKind.HitHard, gain: 0.6, pitch: 1.3);
                break;
            case var c166_ when c166_ == ArrowSurface.Water:
                View.Burst(h.At, Vector3.Create(0.75, 0.88, 1.0));
                GameSounds.Combat(SfxKind.HitWet, gain: 0.5, pitch: 1.2);
                break;
            case var c167_ when c167_ == ArrowSurface.Wood:
                GameSounds.Combat(SfxKind.HitHard, gain: 0.5, pitch: 0.8);
                break;
            case var c168_ when (c168_ == ArrowSurface.Soil || c168_ is null):
                // Queda tirada: un objeto suelto del mundo (se recoge al pasar).
                Camp.DropAt(a.Kind.Id, 1L, h.At);
                break;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>Por la clase de flecha, el cuerpo que toca y si ya atravesó a otro.</summary>
    public static double _arrowPower(Arrow a, string key, HitMaterial mat)
    {
        double k = a.Kind.Damage * ((mat == HitMaterial.Hard) ? a.Kind.Hard : 1.0);
        return (a.Through is not null && a.Through != key) ? k * BowForm.PierceDamage : k;
    }

    /// <summary>Los hechizos que conoces (tienes su pergamino), sin la Barrera.</summary>
    public DartList<SpellDef> KnownSpells
    {
        get => D.Build(new DartList<SpellDef>(), l169_ =>
        {
            foreach (var s in Spells.All)
            {
                if ((s.Kind != SpellKind.Defense) && (SpellPhoto.On || Spells.ActiveIds.Contains(s.Id)) && (TestMode.On || Camp.Inventory.Count(s.Scroll) > 0))
                {
                    l169_.Add(s);
                }
            }
        });
    }

    /// <summary>El elegido (si ya no lo conoces, el primero que conozcas).</summary>
    public SpellDef _chosen
    {
        get
        {
            var known = KnownSpells;
            if (known.IsEmpty)
            {
                return null;
            }
            return known.FirstWhere((SpellDef s) => s.Id == Spell, orElse: () => ((SpellDef)(object)known.First));
        }
    }

    /// <summary>
    /// R (+1) o Mayús+R (−1): el siguiente hechizo conocido (§17.5).
    /// Devuelve true si es del combate.
    /// </summary>
    public bool CycleSpell(long dir)
    {
        if (Weapons.Of(_held).IsBow && (!_peaceful) && (!_mountFights))
        {
            return _cycleArrow(dir);
        }
        if (_peaceful || (!Weapons.Of(_held).IsCaster) || _mountFights)
        {
            return false;
        }
        var known = KnownSpells;
        if (known.IsEmpty)
        {
            Creatures.Say("No conoces hechizos", detail: "Los pergaminos se hacen en la mesa");
            return true;
        }
        long at = known.IndexWhere((SpellDef s) => s.Id == (_chosen is { } t170_ ? t170_.Id : default(string)));
        var next = known[D.Mod((at + dir), known.Length)];
        Spell = next.Id;
        Creatures.Say(next.Name, detail: $"{D.Round(next.Mana)} de maná · R cambia");
        GameSounds.Combat(SfxKind.Cloth, gain: 0.5, pitch: 1.4);
        _save();
        return true;
    }

    /// <summary>
    /// El color de [s] (chispas, luz de la mano, estela).
    /// El color de cada hechizo (§17.6.2): saturado y con el canal más
    /// fuerte ≤ 1,4 (pasar de ahí lava el color a blanco).
    /// </summary>
    public static Vector3 SpellColor(SpellDef s)
    {
        return ((Vector3)((s is { } t179_ ? t179_.Id : default(string)) switch
        {
            var c171_ when c171_ == Spells.Fuego => Vector3.Create(1.4, 0.32, 0.04),
            var c172_ when c172_ == Spells.Hielo => Vector3.Create(0.4, 0.85, 1.35),
            var c173_ when c173_ == Spells.Rayo => Vector3.Create(0.95, 0.55, 1.4),
            var c174_ when c174_ == Spells.Tierra => Vector3.Create(0.7, 0.45, 0.2),
            var c175_ when c175_ == Spells.Agua => Vector3.Create(0.1, 0.42, 1.35),
            var c176_ when (c176_ == Spells.Curar || c176_ == Spells.Sanar) => Vector3.Create(0.3, 1.25, 0.4),
            var c177_ when (c177_ == Spells.Aura || c177_ == Spells.Vigor) => Vector3.Create(1.35, 0.9, 0.2),
            _ => Vector3.Create(0.55, 0.9, 1.35),
        }));
    }

    /// <summary>
    /// El núcleo caliente de cada uno: el centro del proyectil y del
    /// estallido (fuego amarillo dentro del rojo, rayo blanco en el violeta,
    /// tierra con polvo claro).
    /// </summary>
    public static Vector3 SpellCore(SpellDef s)
    {
        return ((Vector3)((s is { } t186_ ? t186_.Id : default(string)) switch
        {
            var c180_ when c180_ == Spells.Fuego => Vector3.Create(1.4, 0.85, 0.2),
            var c181_ when c181_ == Spells.Hielo => Vector3.Create(0.9, 1.2, 1.4),
            var c182_ when c182_ == Spells.Rayo => Vector3.Create(1.3, 1.25, 1.4),
            var c183_ when c183_ == Spells.Tierra => Vector3.Create(0.75, 0.68, 0.58),
            var c184_ when c184_ == Spells.Agua => Vector3.Create(0.55, 0.9, 1.4),
            _ => SpellColor(s),
        }));
    }

    /// <summary>
    /// El estallido de un hechizo en [at]: chispas de su color y un centro
    /// de su núcleo (la tierra levanta polvo).
    /// </summary>
    public void _spellBurst(Vector3 at, SpellDef s, bool big = false)
    {
        var o187_ = View;
        o187_.Burst(at, SpellColor(s), big: big);
        o187_.Burst(at, SpellCore(s));
        if ((s is { } t188_ ? t188_.Id : default(string)) == Spells.Tierra)
        {
            View.Burst(at, Vector3.Create(0.62, 0.58, 0.5), big: true);
        }
        if (s is not null)
        {
            _spellImpact(at, s);
        }
    }

    public static SfxKind _spellSound(SpellDef s)
    {
        return ((SfxKind)(s.Id switch
        {
            var c189_ when c189_ == Spells.Fuego => SfxKind.SpellFire,
            var c190_ when c190_ == Spells.Hielo => SfxKind.SpellIce,
            var c191_ when c191_ == Spells.Rayo => SfxKind.SpellZap,
            var c192_ when c192_ == Spells.Tierra => SfxKind.SpellEarth,
            var c193_ when c193_ == Spells.Agua => SfxKind.SpellWater,
            var c194_ when (s.Kind == SpellKind.Movement) => SfxKind.SpellWind,
            _ => SfxKind.SpellHeal,
        }));
    }

    /// <summary>Cada cuadro: el aura, la caída lenta y las chispas de la carga.</summary>
    public void _tickSpells(double dt)
    {
        _tickSpellLights(dt);
        _gatherCharge(dt);
        if (AuraLeft > 0L)
        {
            AuraLeft = System.Math.Max(0.0, AuraLeft - dt);
            if (AuraLeft <= 0L || Aura <= 0L)
            {
                AuraLeft = 0.0;
                Aura = 0.0;
            }
        }
        if (_slowFall > 0L)
        {
            _slowFall = System.Math.Max(0.0, _slowFall - dt);
            var r = Game.LocalState.Rider;
            if ((r.Mode == MotionMode.Falling) && r.Climb < (-Spells.SlowFallSpeed))
            {
                r.Climb = -Spells.SlowFallSpeed;
            }
            Game.FallScale = 0.0;
            if (_every(0.15))
            {
                View.Trail(r.Position, Vector3.Create(1.4, 1.7, 2.0), size: 0.06);
            }
        }
    }

    public void _hurt(double dmg, Vector3 from = null)
    {
        from ??= _hurtFrom;
        _hurtFrom = null;
        if (from is not null)
        {
            var cam = Game.CameraNode.GlobalTransform;
            var up = Vector3.Create(cam[4L], cam[5L], cam[6L]);
            var fwd = Vector3.Create(cam[8L], cam[9L], cam[10L]);
            var right = up.Cross(fwd);
            var to = from - _myPos;
            HurtAngle = System.Math.Atan2(to.Dot(right), to.Dot(fwd));
        }
        else
        {
            HurtAngle = DartDouble.Nan;
        }
        Hurt.Value++;
        // Pausa corta, sacudida según el daño, la mano desacomodada y el
        // golpe sordo con resoplido (§4.6.1).
        double kick = HitFeedback.HurtKick(dmg);
        _kick(kick * 0.7 * (double.IsNaN(HurtAngle) ? (double)(0L) : (double)(-D.Sign(HurtAngle))), kick);
        Game.SlowTime(HitFeedback.HurtStop, 0.05);
        _knockHand = 1.0;
        GameSounds.Combat(SfxKind.Hurt, pitch: 0.95 + 0.1 * (D.Mod((_clock * 7.3), 1L)));
        // Te pegaron cargando: se pierde la carga (§17.8).
        if (SpellHand.Interrupt(hurt: true))
        {
            View.Fizzle(_myPos + (_myPos.Normalized() * 0.2));
            _logLine("Hechizo cortado");
        }
        if (Aura > 0L && AuraLeft > 0L)
        {
            double a = System.Math.Min(Aura, dmg);
            Aura -= a;
            dmg -= a;
            View.Burst(_myPos + (_myPos.Normalized() * 0.15), Vector3.Create(2.2, 1.8, 0.7));
        }
        if (dmg > 0L)
        {
            Game.HurtPlayer(dmg);
        }
    }

    /// <summary>Salió un hechizo (§17.6).</summary>
    public void _cast((double Charge, SpellDef Spell) c)
    {
        var s = c.Spell;
        var eye = _eye;
        var look = _lookDir();
        var up = _myPos.Normalized();
        var color = SpellColor(s);
        // Nace a 1 u y abajo: el destello no tapa el centro de la vista y el
        // proyectil se ve salir y viajar (§17.6.2).
        var hand = eye + (look * 1.0) + (up * (-0.14));
        bool ok = true;
        switch (s.Id)
        {
            case var c196_ when c196_ == Spells.Impulso:
                var r = Game.LocalState.Rider;
                r.Forward = _flatLook(up, r.Forward);
                r.Mode = MotionMode.Falling;
                r.Climb = Spells.LaunchUp;
                r.Speed = Spells.LaunchAhead;
                View.Burst(_myPos, color, big: true);
                _windLeft = WindWakeTime;
                _windEvery = 0.0;
                break;
            case var c197_ when c197_ == Spells.Soplo:
                var to = _aimDir();
                if (OnBlow is { } t198_) t198_(eye, to);
                // Vetas de aire que corren por el cono.
                for (long i = 0; i < 14; i++)
                {
                    double a = i * 2.4;
                    double r2 = 0.5 * System.Math.Sqrt((double)(i + 1) / 14);
                    var side2 = up.Cross(to);
                    side2.Normalize();
                    var off = (side2 * (System.Math.Cos(a) * r2)) + (up * (System.Math.Sin(a) * r2));
                    var d = (to + (off * 0.6));
                    d.Normalize();
                    View.Rise(hand + (off * 0.3) + (d * (D.Mod(i, 4.0)) * 0.8), d, color, n: 1L, spread: 0.05, speed: 10.0, life: 0.9, size: 0.045);
                }
                break;
            case var c199_ when c199_ == Spells.PasoFugaz:
                ok = _blink(up);
                break;
            case var c200_ when c200_ == Spells.CaidaLenta:
                _slowFall = Spells.SlowFallTime;
                View.Burst(_myPos + (up * 0.2), color);
                break;
            case var c201_ when c201_ == Spells.Curar:
                _healMe(Spells.HealPlayers);
                _sendSpell(s, c.Charge);
                break;
            case var c202_ when c202_ == Spells.Aura:
                Aura = Spells.AuraAbsorb;
                AuraLeft = Spells.AuraTime;
                View.Burst(_myPos + (up * 0.2), color, big: true);
                _sendSpell(s, c.Charge);
                break;
            case var c203_ when (c203_ == Spells.Sanar || c203_ == Spells.Vigor):
                ok = _supportCreature(s, c.Charge);
                break;
            case var c204_ when ((c204_ == Spells.Fuego || c204_ == Spells.Hielo) || c204_ == Spells.Agua):
                Bolts.Shoot(s, c.Charge, hand, look, extraReach: Melee.Weapon.SpellReach);
                _arrowTargets = _targetsForArrows();
                break;
            case var c205_ when c205_ == Spells.Rayo:
                // Instantáneo: a lo que miras, hasta 18 u.
                var key = _aimedProp(eye, look, Spells.BoltRange) ?? _aimedFoe(eye, look, Spells.BoltRange) ?? Creatures.AimedWild(eye, look, Spells.BoltRange);
                // Sin blanco, al suelo que marca la mira (§18.32), no al aire.
                var aim = _aimDir();
                var at = ((key is null) ? (Vector3)(null) : (Vector3)(_propCenter(key) ?? Creatures.CenterOf(key))) ?? (eye + (aim * System.Math.Min(Spells.BoltRange, _aimReach(eye, aim))));
                View.Arc(hand, at, color, width: 0.035, bend: 0.1);
                if (key is not null)
                {
                    _spellHit(key, s, c.Charge, at);
                }
                else
                {
                    _spellImpact(at, s);
                }
                break;
            case var c206_ when c206_ == Spells.Tierra:
                // Cono de 60° y 5 u: empuja y quiebra.
                foreach ((Vector3 Center, string Key, double Radius) t in _candidates(eye, Spells.QuakeRange + 1L))
                {
                    var to2 = t.Center - eye;
                    double d = to2.Length;
                    if (d - t.Radius > Spells.QuakeRange)
                    {
                        continue;
                    }
                    if (d > 1e-6 && (to2.Dot(look) / d) < Spells.QuakeCosHalf)
                    {
                        continue;
                    }
                    _spellHit(t.Key, s, c.Charge, t.Center);
                    var away = to2;
                    away.Sub(up * to2.Dot(up));
                    if (away.Length2 > 1e-6)
                    {
                        _knock[t.Key] = (Dir: away.Normalized(), Speed: Spells.PushDistance / 0.25, Until: _clock + 0.25);
                    }
                }
                _spellBurst(_myPos + (_flatLook(up, look) * 1.5), s, big: true);
                break;
        }
        if (!ok)
        {
            // No tenía a quién: el maná vuelve.
            Mana.Value = System.Math.Min(global::Worldloom.Features.Combat.Domain.Mana.Max, Mana.Value + s.Mana);
            return;
        }
        GameSounds.Combat(_spellSound(s), pitch: 0.9 + 0.2 * c.Charge);
        // El destello del disparo (§18.31): núcleo grande y breve, unas
        // chispas, la luz de la mano que se infla y un retroceso que crece
        // con la carga.
        var (side, lift) = SpellLook.Kick(c.Charge);
        _kick(side, lift);
        var o207_ = View;
        o207_.Flash(hand, SpellCore(s), size: 0.22 + 0.14 * c.Charge);
        o207_.Burst(hand, color, scale: 0.45, life: 0.5, count: SpellLook.FlashSparks);
        o207_.Trail(hand, color, size: 0.05);
        // Un círculo del color que se abre delante de la mano, de frente a
        // la vista (§18.32): se lee «estoy lanzando».
        o207_.Ring(hand + (_aimDir() * 0.15), _aimDir(), color, radius: SpellLook.CastRing * (1L + 0.6 * c.Charge), time: SpellLook.CastRingTime);
        Camp.CastFlash();
        // Los que no viajan muestran su efecto donde caen (§18.31).
        switch (s.Id)
        {
            case var c208_ when ((((c208_ == Spells.Impulso || c208_ == Spells.CaidaLenta) || c208_ == Spells.PasoFugaz) || c208_ == Spells.Curar) || c208_ == Spells.Aura):
                _spellImpact(_myPos, s);
                break;
            default:
                break;
        }
    }

    /// <summary>
    /// La estela propia del elemento (§18.31), una mota por cuadro y
    /// proyectil: brasas que suben, escarcha, gotas.
    /// </summary>
    public void _boltTrail(Vector3 at, SpellDef s)
    {
        var look = SpellLook.Of(s.Id);
        if (look is null)
        {
            return;
        }
        var up = at.Normalized();
        switch (look.Shape)
        {
            case var c209_ when c209_ == SpellShape.Fire:
                View.Rise(at, up, Vector3.Create(1.4, 0.55, 0.08), n: 1L, spread: 0.08, speed: 0.7, life: 0.5, size: 0.035);
                break;
            case var c210_ when c210_ == SpellShape.Ice:
                View.Rise(at, up, Vector3.Create(0.85, 1.15, 1.4), n: 1L, spread: 0.05, speed: 0.0, life: 0.45, size: 0.03);
                break;
            case var c211_ when c211_ == SpellShape.Water:
                View.Rise(at, up, SpellCore(s), n: 1L, spread: 0.15, speed: 0.3, fall: 5.0, life: 0.5, size: 0.035);
                break;
            default:
                break;
        }
    }

    public void _gatherCharge(double dt)
    {
        if ((!SpellHand.Charging) || Game.FirstPersonAmount > 0.5)
        {
            _gatherDue = 0.0;
            return;
        }
        var orb = (Camp.CampView is { } t212_ ? t212_.BodyOrb : default(Node));
        if ((orb is null) || (orb.Parent is null))
        {
            return;
        }
        _gatherDue += dt * SpellLook.ChargeRate(SpellHand.Charge);
        if (_gatherDue < 1L)
        {
            return;
        }
        long n = D.Floor(_gatherDue);
        _gatherDue -= n;
        var at = orb.GlobalTransform.GetTranslation();
        View.Gather(at, SpellColor(_chosen), n: n);
    }

    /// <summary>
    /// La estela del impulso (§18.32): mientras sale disparado, cada
    /// 0,09 s un anillo de aire claro alrededor del cuerpo, de frente a
    /// donde va. La onda del suelo quedaba atrás y no se veía.
    /// </summary>
    public void _windWake(double dt)
    {
        if (_windLeft <= 0L)
        {
            return;
        }
        _windLeft -= dt;
        _windEvery -= dt;
        if (_windEvery > 0L)
        {
            return;
        }
        _windEvery = 0.09;
        var up = _myPos.Normalized();
        View.Ring(_myPos + (up * 0.45), _flatLook(up, _lookDir()), Vector3.Create(1.9, 2.1, 2.3), radius: 0.55, time: 0.4);
    }

    /// <summary>
    /// El impacto de [s] en [at] (§18.31, §18.32): el anillo, la cúpula
    /// del color, la forma de su elemento y una luz breve.
    /// </summary>
    public void _spellImpact(Vector3 at, SpellDef s)
    {
        SpellPhoto.Impact();
        var look = SpellLook.Of(s.Id);
        if (look is null)
        {
            return;
        }
        var up = at.Normalized();
        var color = SpellColor(s);
        var core = SpellCore(s);
        var o213_ = View;
        o213_.Ring(at, up, color, radius: look.Ring, time: look.RingTime);
        o213_.Flash(at + (up * 0.1), core, size: 0.18 + 0.12 * look.Dome);
        // La cúpula, solo lejos de uno: curar y guardar caen sobre ti y la
        // cúpula tapaba toda la vista.
        if ((look.Shape != SpellShape.Heal) && (look.Shape != SpellShape.Ward))
        {
            View.Dome(at, up, color, radius: look.Dome, time: look.DomeTime);
        }
        long n = look.Motes;
        switch (look.Shape)
        {
            case var c214_ when c214_ == SpellShape.Fire:
                // Brasas que saltan y suben, alargadas.
                View.Streaks(at, up, Vector3.Create(1.6, 0.7, 0.15), n: n, speed: 3.0, lift: 0.9, fall: -0.6, life: 0.8, size: 0.03, stretch: 3.5);
                break;
            case var c215_ when c215_ == SpellShape.Ice:
                // Astillas que brotan del suelo y un polvo de escarcha.
                var o216_ = View;
                o216_.Spikes(at, up, Vector3.Create(1.1, 1.5, 1.9), n: look.Extra, length: 0.8, life: 1.1, size: 0.065);
                o216_.Streaks(at, up, Vector3.Create(1.5, 1.75, 2.0), n: n, speed: 2.4, lift: 0.5, fall: 3.0, life: 0.7, size: 0.035, stretch: 2.5);
                break;
            case var c217_ when c217_ == SpellShape.Water:
                // Una columna que salpica y cae en gotas, clara y brillante.
                View.Streaks(at, up, Vector3.Create(0.95, 1.5, 2.1), n: n, speed: 3.8, lift: 2.2, fall: 8.0, life: 0.9, size: 0.05, stretch: 2.5);
                break;
            case var c218_ when c218_ == SpellShape.Zap:
                // Cae del cielo sobre el blanco y chisporrotea.
                var o219_ = View;
                o219_.Arc(at + (up * 5.0) + _jitterOn(up, 0.8), at, color, width: 0.09, bend: 0.12, branches: 3);
                o219_.Flash(at + (up * 0.15), Vector3.Create(1.8, 1.8, 2.0), size: 0.25);
                o219_.Streaks(at, up, core, n: n, speed: 3.5, lift: 0.3, life: 0.3, size: 0.02, stretch: 4.0);
                break;
            case var c220_ when c220_ == SpellShape.Earth:
                View.Rise(at, up, Vector3.Create(0.62, 0.58, 0.5), n: n, spread: 1.0, speed: 0.9, fall: 1.5, life: 1.0, size: 0.08);
                break;
            case var c221_ when (c221_ == SpellShape.Heal || c221_ == SpellShape.Ward):
                View.Rise(at, up, color, n: n, spread: 0.3, speed: 1.3, life: 1.2, size: 0.04);
                break;
            case var c222_ when c222_ == SpellShape.Wind:
                // Una onda de aire clara: dos anillos blancos que se abren (uno
                // achatado, alzado), otro de pie alrededor del cuerpo hacia donde
                // empuja y rachas que suben girando.
                var o223_ = View;
                o223_.Ring(at + (up * 0.9), _aimDir(), Vector3.Create(1.6, 1.75, 1.9), radius: look.Ring * 0.5, time: look.RingTime);
                o223_.Ring(at, up, Vector3.Create(2.0, 2.2, 2.4), radius: look.Ring * 0.6, time: look.RingTime * 0.7);
                o223_.Ring(at + (up * 0.25), up, Vector3.Create(1.7, 1.9, 2.1), radius: look.Ring * 1.2, time: look.RingTime * 1.1);
                o223_.Streaks(at, up, Vector3.Create(1.8, 2.0, 2.2), n: n, speed: 2.8, lift: 1.4, life: 0.6, size: 0.035, stretch: 4.0);
                break;
            default: throw new DartStateError("switch");
        }
        if (look.Light > 0L)
        {
            if (_spellLights.Length >= 2)
            {
                _spellLights.RemoveAt(0L);
            }
            _spellLights.Add(new SpellLight(at.Clone(), color, look.Light, look.LightTime));
        }
    }

    /// <summary>Un desvío al azar de hasta [r] u en el plano de [up].</summary>
    public Vector3 _jitterOn(Vector3 up, double r)
    {
        var (t, b) = _basis(up);
        double a = (D.Mod((_clock * 7.31), 1L)) * 2L * System.Math.PI;
        return ((t * System.Math.Cos(a)) + (b * System.Math.Sin(a))) * r;
    }

    public void _tickSpellLights(double dt)
    {
        foreach (var l in _spellLights)
        {
            l.Age += dt;
        }
        _spellLights.RemoveWhere((SpellLight l) => l.Age >= l.Life);
    }

    public void _spellLightsFor(LocalLightPicker lights)
    {
        foreach (var l in _spellLights)
        {
            double k = 1L - (l.Age / l.Life);
            double m = System.Math.Max(1e-3, System.Math.Max(l.Color.X, System.Math.Max(l.Color.Y, l.Color.Z)));
            var o224_ = lights.Ask(l);
            o224_.Position.SetFrom(l.At + (l.At.Normalized() * 0.3));
            o224_.Range = l.Range;
            o224_.Color.SetValues(l.Color.X / m, l.Color.Y / m, l.Color.Z / m);
            o224_.Intensity = 10L * k;
        }
    }

    /// <summary>La pieza de práctica en la mira a menos de [range] (la más cerca).</summary>
    /// <summary>
    /// La que miras aunque ya esté peleando: `AimedWild` solo ve a las que
    /// siguen en lo suyo, y el rayo no le daba a ninguna en plena pelea.
    /// </summary>
    string _aimedFoe(Vector3 eye, Vector3 look, double range)
    {
        string best = null;
        double at = range;
        foreach (var t in _targetsForArrows())
        {
            double k = (t.Center - eye).Dot(look);
            if (k <= 0 || k - t.Radius > at) continue;
            if ((eye + look * k).DistanceTo(t.Center) > t.Radius + 0.35) continue;
            best = t.Key;
            at = k - t.Radius;
        }
        return best;
    }

    public string _aimedProp(Vector3 eye, Vector3 look, double range)
    {
        string best = default;
        double bestAlong = range;
        foreach (var e in _props.Entries)
        {
            var to = ((Prop)(object)e.Value).Center - eye;
            double along = to.Dot(look);
            if (along < 0L || along > bestAlong)
            {
                continue;
            }
            if ((to - (look * along)).Length <= ((Prop)(object)e.Value).Radius + 0.1)
            {
                best = ((string)(object)e.Key);
                bestAlong = along;
            }
        }
        return best;
    }

    public Vector3 _flatLook(Vector3 up, Vector3 fallback)
    {
        var look = _lookDir();
        var flat = look - (up * look.Dot(up));
        if (flat.Length2 < 1e-6)
        {
            return fallback.Normalized();
        }
        flat.Normalize();
        return flat;
    }

    /// <summary>Paso fugaz: hasta 6 u adelante, sin atravesar lomas ni cosas.</summary>
    public bool _blink(Vector3 up)
    {
        var r = Game.LocalState.Rider;
        var flat = _flatLook(up, r.Forward);
        var from = r.Position.Clone();
        Vector3 best = default;
        for (double d = 0.5; d <= Spells.BlinkDistance + 1e-9; d += 0.5)
        {
            var p = from + (flat * d);
            var dir = p.Normalized();
            double g = Game.FlightWorld.SurfaceRadius(dir);
            if (g > p.Length + 0.6)
            {
                break;
            }
            // una loma o una pared
            if (Game.FlightWorld.ObstaclePush(p, 0.2) is not null)
            {
                break;
            }
            best = (r.IsGrounded || p.Length < g + 0.05) ? dir * (g + 0.02) : p;
        }
        if (best is null)
        {
            Creatures.Say("No hay lugar", detail: "Algo te tapa");
            return false;
        }
        View.Burst(from + (up * 0.15), Vector3.Create(1.5, 1.8, 2.2));
        r.Position = best;
        View.Burst(best + (up * 0.15), Vector3.Create(1.5, 1.8, 2.2), big: true);
        return true;
    }

    public void _healMe(double amount)
    {
        var h = Game.Health;
        if (h.IsDead)
        {
            return;
        }
        h.Value = System.Math.Min(h.Tuning.Max, h.Value + amount);
        View.Burst(_myPos + (_myPos.Normalized() * 0.2), Vector3.Create(0.8, 2.1, 0.9), big: true);
    }

    public void _sendSpell(SpellDef s, double charge, long? zoneId = default)
    {
        var p = _myPos;
        if (Coop.Session is { } t225_) t225_.SendGame(CombatNet.Spell(s.Id, DartList<double>.Of(new double[] { p.X, p.Y, p.Z }), charge, zoneId: zoneId));
    }

    /// <summary>Sanar o Vigor a tu criatura (a &lt; 20 u). Devuelve si había a quién.</summary>
    public bool _supportCreature(SpellDef s, double charge)
    {
        var f = _mine;
        bool heal = s.Id == Spells.Sanar;
        if (f is not null)
        {
            var c2 = f.FightValue.CreatureOf(_me);
            if ((c2 is null) || c2.Tired)
            {
                Creatures.Say("Tu criatura no está", detail: "V la saca");
                return false;
            }
            var at2 = Creatures.CenterOf(CreatureLink.CompanionKey) ?? c2.Pos;
            if (at2.DistanceTo(_myPos) > Spells.CreatureRange)
            {
                Creatures.Say("Está muy lejos", detail: "Llega a 20 u");
                return false;
            }
            if (f.Host)
            {
                if (heal)
                {
                    f.FightValue.HealCreature(_me, Spells.HealCreature);
                }
                else
                {
                    f.FightValue.Invigorate(_me);
                }
            }
            else
            {
                _sendSpell(s, charge, zoneId: f.Zone.Id);
            }
            View.Burst(at2, SpellColor(s), big: true);
            _spellImpact(at2, s);
            return true;
        }
        // Fuera de pelea: Sanar repone su aguante guardado; Vigor no sirve.
        var c = Creatures.CompanionOut;
        var at = Creatures.CenterOf(CreatureLink.CompanionKey);
        if ((c is null) || (at is null) || at.DistanceTo(_myPos) > Spells.CreatureRange)
        {
            Creatures.Say("Tu criatura no está cerca", detail: "V la saca");
            return false;
        }
        if (!heal)
        {
            Creatures.Say("Vigor solo se usa en combate", detail: "Úsalo en una zona de pelea");
            return false;
        }
        double? hp = _hp.Get(c.Genome.Seed);
        if (hp is null)
        {
            Creatures.Say("Ya está entera");
            return false;
        }
        double max = (double)_combatantOf(c).MaxHp;
        double now = System.Math.Min(max, hp.Value + max * Spells.HealCreature);
        if (now >= max)
        {
            _hp.RemoveOrNull(c.Genome.Seed);
        }
        else
        {
            _hp[c.Genome.Seed] = now;
        }
        _save();
        View.Burst(at, SpellColor(s), big: true);
        _spellImpact(at, s);
        return true;
    }

    /// <summary>El hechizo de apoyo de otro jugador [who] (`CombatNet.spell`).</summary>
    public void _remoteSpell(string who, DartMap<string, object> d, Fight f)
    {
        var s = Spells.ById((string)d["s"]);
        var p = ((D.AsList<object>(d["p"])) is { } t226_ ? t226_.Cast<double>() : default(DartList<double>));
        if ((s is null) || (p is null) || p.Length < 3)
        {
            return;
        }
        var at = Vector3.Create(p[0], p[1], p[2]);
        bool near = at.DistanceTo(_myPos) <= Spells.HealRadius;
        switch (s.Id)
        {
            case var c227_ when c227_ == Spells.Curar && near:
                _healMe(Spells.HealPlayers);
                GameSounds.Combat(SfxKind.SpellHeal, gain: 0.7);
                break;
            case var c228_ when c228_ == Spells.Aura && near:
                Aura = Spells.AuraAbsorb;
                AuraLeft = Spells.AuraTime;
                View.Burst(_myPos, SpellColor(s));
                break;
            case var c229_ when c229_ == Spells.Sanar && ((f is not null) && f.Host):
                f.FightValue.HealCreature(who, Spells.HealCreature);
                break;
            case var c230_ when c230_ == Spells.Vigor && ((f is not null) && f.Host):
                f.FightValue.Invigorate(who);
                break;
        }
    }

    /// <summary>Un proyectil llegó (a una criatura o al suelo).</summary>
    public void _boltHit((Vector3 At, SpellBolt Bolt, string Key) h)
    {
        var s = h.Bolt.Spell;
        var key = h.Key;
        if (key is null)
        {
            _spellBurst(h.At, s);
            GameSounds.Combat(_spellSound(s), gain: 0.5, pitch: 1.2);
            if (s.Id == Spells.Fuego)
            {
                if (IgniteAt is { } t231_) t231_(h.At);
            }
            return;
        }
        if ((OnExtraArrowHit is { } t232_ ? t232_(key, h.At) : default(bool?)) ?? false)
        {
            return;
        }
        _spellHit(key, s, h.Bolt.Charge, h.At);
    }

    /// <summary>Un hechizo de daño tocó a la criatura [key].</summary>
    public void _spellHit(string key, SpellDef s, double charge, Vector3 at)
    {
        var hit = new PlayerHit(@base: Spells.DamageOf(s, charge, power: Melee.Weapon.SpellPower), poise: (s.Id == Spells.Tierra) ? 3.0 : 1.0, charge: charge, spell: s.Id);
        _myHit(key, hit);
        Creatures.HitReaction(key, at - _eye, HitFeedback.RecoilRanged(charge));
        _spellBurst(at, s, big: charge >= 0.99);
        GameSounds.Combat(_spellSound(s), gain: 0.9, pitch: 1.1);
        HitMarkFull = charge >= 0.99;
        HitMark.Value++;
    }

    // ── Montado (§9) ─────────────────────────────────────────────────────
    public void _mountPress(MountMove move)
    {
        if (Creatures.WildRide.On)
        {
            return;
        }
        // solo te agarras
        var me = _mountPos;
        var look = _lookDir();
        DartList<string> keys = new DartList<string>();
        switch (move)
        {
            case var c233_ when c233_ == MountMove.Basic:
                // Desde la montura y no desde la cámara: lo pegado al costado
                // recibe y, si no hay nadie al frente, apunta solo (§9.2).
                var cs = _candidates(me, _basicReach);
                foreach (long i in MountAim.Pick(me, look, D.Build(new DartList<(Vector3, double)>(), l234_ =>
                {
                    foreach ((Vector3 Center, string Key, double Radius) c in cs)
                    {
                        l234_.Add((c.Center, c.Radius));
                    }
                }), _basicReach, mountRadius: _mountHalf))
                {
                    keys.Add(cs[i].Key);
                }
                break;
            case var c235_ when c235_ == MountMove.Second:
                // La de área toca alrededor; la de golpe, la que miras.
                var f2 = _mine;
                var m2 = (f2 is { } t236_ ? t236_.FightValue.CreatureOf(_me) : default(Fighter));
                Technique t = (m2 is null) ? (Technique)(null) : (Technique)(MountMoves.TechniqueFor(MountMove.Second, m2.C.Loadout));
                if ((t is not null) && MountMoves.IsArea(t))
                {
                    foreach ((Vector3 Center, string Key, double Radius) c in _candidates(me, MountMoves.AreaRadius))
                    {
                        keys.Add(c.Key);
                    }
                }
                else
                {
                    var k = Creatures.AimedWild(Game.CameraPosition, look, MountMoves.SecondRange);
                    var cs3 = _candidates(me, MountMoves.SecondRange);
                    if ((k is not null) && cs3.Any(((Vector3 Center, string Key, double Radius) c) => c.Key == k))
                    {
                        keys.Add(k);
                    }
                    else if (f2 is not null)
                    {
                        var a = _aimedFighter(f2);
                        string ak = (a is null) ? (string)(null) : (string)(f2.WildKeys[a]);
                        if (ak is not null)
                        {
                            keys.Add(ak);
                        }
                    }
                }
                break;
            case var c237_ when c237_ == MountMove.Charged:
                var cs2 = _candidates(me, MountMoves.ChargeDistance);
                foreach (long i in MountAim.Pick(me, look, D.Build(new DartList<(Vector3, double)>(), l238_ =>
                {
                    foreach ((Vector3 Center, string Key, double Radius) c in cs2)
                    {
                        l238_.Add((c.Center, c.Radius));
                    }
                }), MountMoves.ChargeDistance, mountRadius: _mountHalf, cone: System.Math.PI / 6L))
                {
                    keys.Add(cs2[i].Key);
                }
                break;
            default: throw new DartStateError("switch");
        }
        var f = _mine;
        long inReach = _candidates(me, ((double)(move switch
        {
            var c239_ when c239_ == MountMove.Basic => _basicReach,
            var c240_ when c240_ == MountMove.Second => MountMoves.SecondRange,
            var c241_ when c241_ == MountMove.Charged => MountMoves.ChargeDistance,
        }))).Length;
        if (f is null)
        {
            _mountClickLog(move, inReach, keys.Length, keys.IsEmpty ? "sin pelea y nadie en la mira" : "abre la pelea");
            if (keys.IsEmpty)
            {
                return;
            }
            _openByHit(((string)(object)keys.First), move: move, targets: keys);
            return;
        }
        // En pelea y sin nadie al alcance: que se sepa por qué no pega (§9.2).
        if (keys.IsEmpty && (move == MountMove.Basic))
        {
            // Solo si de verdad no hay nadie al alcance: dice quién está más
            // cerca y a cuánto de tu montura.
            string who = default;
            double gap = DartDouble.Infinity;
            foreach ((Vector3 Center, string Key, double Radius) c in _candidates(me, 60.0))
            {
                double g = c.Center.DistanceTo(me) - c.Radius - _mountHalf;
                if (g < gap)
                {
                    gap = g;
                    var id = _combatantIdOf(f, c.Key);
                    who = (id is null) ? (string)(null) : (string)((f.FightValue.Fighters[id] is { } t242_ ? t242_.C.Name : default(string)));
                }
            }
            // Sin «acércate» (`ui.md` §12): la distancia ya lo dice.
            _say("Fuera de alcance", detail: (who is null) ? ("Tu criatura pega a " + $"{D.ToStringAsFixed((_basicReach - _mountHalf), 1L)} u") : $"{who} está a {D.ToStringAsFixed(gap, 1L)} u");
        }
        var ids = D.Build(new DartList<string>(), l243_ =>
        {
            foreach (var k in keys)
            {
                if (_combatantIdOf(f, k) is { } t244_) l243_.Add(t244_);
            }
        });
        bool used = f.Host ? f.FightValue.MountMove(_me, move, ids) : _send(CombatNet.MountMove(f.Zone.Id, move, ids));
        if (TestMode.On)
        {
            var m2 = f.FightValue.CreatureOf(_me);
            _mountClickLog(move, inReach, keys.Length, used ? $"usado ({ids.Length} en la pelea)" : (m2 is null) ? "no salió: no traes montura en la pelea" : (!m2.Ridden) ? "no salió: la montura no cuenta como montada" : m2.Tired ? "no salió: la montura está cansada" : "no salió: recargando");
        }
        if (!used)
        {
            if (move == MountMove.Charged)
            {
                Creatures.Say("Todavía cargando");
            }
            return;
        }
        var m = f.FightValue.CreatureOf(_me);
        // Se ve y se siente quién pega (§9.1): la montura se lanza, baja la
        // cabeza o pisa, y la cámara acusa el golpe.
        Technique tech = (m is null) ? (Technique)(null) : (Technique)(MountMoves.TechniqueFor(move, m.C.Loadout));
        var strike = MountControls.StrikeFor(move, (tech is { } t245_ ? t245_.Kind : default(TechniqueKind)));
        Creatures.MountStrike(strike);
        var (yaw, pitch) = MountControls.KickFor(strike);
        _kick(yaw, pitch);
        var el = (m is { } t246_ ? ((CreatureElement)(object)t246_.C.Elements.FirstOrNull) : default(CreatureElement)) ?? CreatureElement.Wind;
        foreach (var k in keys)
        {
            var p = Creatures.CenterOf(k);
            if (p is not null)
            {
                View.Bolt(me + (me.Normalized() * 0.5), p, FightZoneView.ElementColor(el));
            }
        }
    }

    // ── Las peleas después de los pasos ─────────────────────────────────
    public void _afterSteps(Fight f)
    {
        var b = f.FightValue;
        if (f.Host)
        {
            // Jugadores que se fueron de la sala: salen de la pelea.
            var s = Coop.Session;
            if (s is not null)
            {
                foreach (var p in b.Players.Keys.ToList())
                {
                    if ((p != _me) && (!s.Players.ContainsKey(DartInt.TryParse(p))))
                    {
                        b.Leave(p);
                    }
                }
            }
        }
        if (b.Events.IsNotEmpty)
        {
            // Se sacan antes de jugarlos: jugar uno puede sumar otros (el parry
            // tambalea a la salvaje). Antes se agregaban a la lista que se
            // recorría, la vuelta se cortaba sin limpiarla y el mismo golpe se
            // jugaba otra vez al cuadro siguiente (§18.15).
            var evs = DartList<FightEvent>.Of(b.Events);
            b.Events.Clear();
            if (f.Host)
            {
                f.Unsent.AddAll(evs);
            }
            foreach (var e in evs)
            {
                _play(f, e);
            }
        }
        // Anfitrión: el estado a 10 Hz mientras dura.
        if (f.Host && (Coop.Session is not null) && _clock - f.SentAt >= 0.1)
        {
            f.SentAt = _clock;
            if (Coop.Session is { } t247_) t247_.SendGame(CombatNet.Battle(b, DartList<FightEvent>.Of(f.Unsent)));
            f.Unsent.Clear();
        }
        _drawMarks(f);
        _driveBodies(f);
        if ((b.Result is not null) && f.Host)
        {
            _finish(f, b.Result);
        }
    }

    public void _drawMarks(Fight f)
    {
        if (f.Marks.IsEmpty)
        {
            return;
        }
        f.Marks.RemoveWhere((string id, (Vector3, double, double, double) m) =>
        {
            var (at, radius, from, dur) = m;
            double k = D.Clamp((double)((_clock - from) / dur), 0.0, 1.0);
            var w = f.FightValue.Fighters[id];
            if ((w is null) || (w.State != BrainState.Windup) || k >= 1L)
            {
                f.Bolted.Remove(id);
                return true;
            }
            View.Mark(at, radius, k);
            // El proyectil se ve venir: sale de la cabeza y llega con el daño.
            double left = dur - (_clock - from);
            if (left <= BoltLead && f.Bolted.Add(id))
            {
                var key = f.WildKeys[id];
                Vector3 head = (key is null) ? (Vector3)(null) : (Vector3)(Creatures.HeadOf(key));
                if (head is not null)
                {
                    View.Bolt(head, at + (at.Normalized() * 0.3), FightZoneView.ElementColor(((CreatureElement)(object)w.C.Elements.First)), time: System.Math.Max(0.1, left));
                }
            }
            return false;
        });
    }

    public bool _onMe(Fighter w)
    {
        return (w.Target == $"j:{_me}") || ((w.Target is not null) && (w.Target == (_mine is { } t249_ && t249_.FightValue.CreatureOf(_me) is { } t248_ ? t248_.Id : default(string))));
    }

    /// <summary>La cansada cae en tres tiempos y la gastada se nota (§18.13).</summary>
    public void _wearDown(Fighter x, string key, CombatDrive d)
    {
        if (x.Tired)
        {
            double t = _clock - (_downAt.PutIfAbsent(key, () => _clock));
            var stage = Surrender.StageAt(t);
            var o250_ = d;
            o250_.Gesture = ((BodyGesture)(stage switch
            {
                var c251_ when c251_ == SurrenderStage.Reel => BodyGesture.Stand,
                var c252_ when c252_ == SurrenderStage.Sink => BodyGesture.Sit,
                var c253_ when c253_ == SurrenderStage.Down => BodyGesture.Sleep,
            }));
            o250_.Speed = (stage == SurrenderStage.Reel) ? 1.5 : 1.0;
            if ((stage == SurrenderStage.Down) && _downThud.Add(key))
            {
                // Golpea el suelo: polvo y el grave, más hondo cuanto más grande.
                var c = Creatures.CenterOf(key) ?? x.Pos;
                View.Soft(c - (c.Normalized() * (x.Radius * 0.6)), Vector3.Create(0.72, 0.64, 0.5));
                if (c.DistanceTo(_myPos) < 25L)
                {
                    GameSounds.Combat(SfxKind.Thump, gain: 0.5 + 0.3 * x.Size, pitch: 1.15 - 0.25 * x.Size);
                }
            }
            return;
        }
        _downAt.RemoveOrNull(key);
        _downThud.Remove(key);
        double worn = Surrender.Worn(x.C.Hp / System.Math.Max((double)1L, (double)x.C.MaxHp));
        if (worn <= 0L)
        {
            _breathAt.RemoveOrNull(key);
            return;
        }
        // Gastada: más lenta, la cabeza baja y resopla.
        d.Speed *= Surrender.SpeedScale(worn);
        var look = d.Look;
        if (look is not null)
        {
            d.Look = look - (look.Normalized() * (Surrender.HeadDrop(worn) * 1.5));
        }
        double next = _breathAt.PutIfAbsent(key, () => _clock + Surrender.BreathEvery(worn));
        if (_clock < next)
        {
            return;
        }
        _breathAt[key] = _clock + Surrender.BreathEvery(worn);
        var head = Creatures.HeadOf(key);
        if (head is null)
        {
            return;
        }
        View.Soft(head, Vector3.Create(0.85, 0.88, 0.95));
        if (head.DistanceTo(_myPos) < 8L)
        {
            GameSounds.Combat(SfxKind.Pant, gain: 0.35, pitch: 1.3 - 0.4 * x.Size);
        }
    }

    public void _driveBodies(Fight f)
    {
        var b = f.FightValue;
        void drive(Fighter x, string key)
        {
            var d = (_drives[key] ??= new CombatDrive(goal: new Vector3(default(Vector3.CtorZero))));
            Vector3 goal = (x.Goal.Length2 > 1L) ? x.Goal : x.Pos;
            d.Goal.SetFrom(goal);
            // Retroceso de mi golpe (§4.6): unos cuadros hacia atrás.
            (Vector3 Dir, double Speed, double Until)? k = x.Wild ? ((Vector3 Dir, double Speed, double Until)?)(_knock.Get(key)) : ((Vector3 Dir, double Speed, double Until)?)(null);
            if ((k is not null) && _clock < k.Value.Until)
            {
                var o254_ = d.Goal;
                o254_.SetFrom(x.Pos);
                o254_.AddScaled(k.Value.Dir, 2.0);
            }
            _keepInside(f.Zone, d.Goal);
            // Nunca encima del jugador (§18.2) salvo al lanzarse a golpear,
            // que llega hasta tocar (§18.8).
            // Con el largo de su cuerpo real: una salvaje larga frena antes,
            // y su salto no cae encima.
            if (x.Wild)
            {
                double extra = _longer(key, x);
                // Hasta donde se la deja llegar: desde ahí ya ataca.
                x.HeldAt = x.MinGap + extra + 0.4;
                _keepOff(d.Goal, (x.Lunging && (!x.Rhythm)) ? _reachToMe(key, x) + BodyContact.PlayerRadius + 0.05 : (x.Lunging ? x.TouchGap : x.MinGap) + extra, from: x.Pos);
            }
            d.Dash = x.Lunging;
            d.Look = (x.Look.Length2 > 1L) ? (Vector3)(x.Look) : (Vector3)(null);
            // Encara a su blanco aunque rodee o retroceda (§4.6.1).
            d.Face = (x.Tired || x.Look.Length2 <= 1L) ? (Vector3)(null) : (Vector3)(x.Look.Clone());
            // Corriendo a morder no se agacha: se lanza.
            d.Gesture = x.Tired ? BodyGesture.Sleep : (x.Crouch ? BodyGesture.Sit : BodyGesture.Stand);
            d.Speed = x.Tired ? 1.0 : System.Math.Max(0.5, x.Speed);
            _wearDown(x, key, d);
            if ((k is not null) && _clock < k.Value.Until)
            {
                d.Speed = k.Value.Speed;
            }
            if (x.Wild && (x.State == BrainState.Windup))
            {
                _tell(f, x, key, d);
            }
            Creatures.Drive(key, d);
        }
        if (f.Host)
        {
            foreach (var w in b.Wild)
            {
                var k = f.WildKeys[w.Id];
                if ((k is not null) && Creatures.Present(k))
                {
                    drive(w, k);
                }
            }
        }
        var mine = b.CreatureOf(_me);
        if ((mine is not null) && (mine.C.Species != 0) && (!mine.Ridden) && (!Creatures.Riding))
        {
            drive(mine, CreatureLink.CompanionKey);
        }
    }

    /// <summary>
    /// Saca [goal] a [gap] de mí (en el plano del suelo).
    /// Cuánto pasa el cuerpo real de la salvaje [key] de su radio nominal
    /// (u, ≥ 0): la cabeza de una larga está más lejos del centro.
    /// </summary>
    public double _longer(string key, Fighter x)
    {
        var c = Creatures.CenterOf(key);
        var parts = Creatures.PartsOf(key);
        if ((c is null) || (parts is null))
        {
            return 0.0;
        }
        double e = BodyContact.Extent(c, D.Build(new DartList<(Vector3, double)>(), l255_ =>
        {
            foreach (var it256_ in parts)
            {
                var at = it256_.Item2;
                double r = it256_.Item3;
                l255_.Add((at, r));
            }
        }), c.Normalized());
        return System.Math.Max(0.0, e - x.Radius);
    }

    /// <summary>
    /// Cuánto sale su cuerpo real hacia mí desde su centro (u): al lanzarse
    /// frena cuando la parte que se ve me toca (`golpes_reales.md` §3.6).
    /// </summary>
    public double _reachToMe(string key, Fighter x)
    {
        var c = Creatures.CenterOf(key);
        var parts = Creatures.PartsOf(key);
        if ((c is null) || (parts is null))
        {
            return x.Radius;
        }
        var up = _myPos.Normalized();
        var to = _myPos - c;
        to.Sub(up * to.Dot(up));
        if (to.Length2 < 1e-6)
        {
            return x.Radius;
        }
        to.Normalize();
        double far = 0.0;
        foreach (var it257_ in parts)
        {
            var at = it257_.Item2;
            double r = it257_.Item3;
            far = System.Math.Max(far, (at - c).Dot(to) + r);
        }
        return far;
    }

    /// <summary>Lo que hay entre mi cuerpo y lo más cercano de [key] que se ve (u).</summary>
    public double _gapToMe(string key, Vector3 center, double radius)
    {
        double gap = DartDouble.Infinity;
        // Contra mi cuerpo parado, de los pies a los ojos.
        var feet = _myPos;
        var up = feet.Normalized();
        foreach ((Vector3 Center, BodyPart Part, double Radius) q in _partsOf(key, center, radius))
        {
            double k = D.Clamp((double)(q.Center - feet).Dot(up), -BodyContact.Below, BodyContact.Above);
            double d = q.Center.DistanceTo(feet + (up * k));
            gap = System.Math.Min(gap, d - q.Radius);
        }
        return gap - BodyContact.PlayerRadius;
    }

    /// <summary>
    /// Corre [goal] para que quede a ≥ [gap] de mí sobre el suelo. Con
    /// [from] (donde está la salvaje), tampoco deja que el camino de ahí
    /// a la meta me cruce: el salto o el tirón frena de su lado y no pasa
    /// por encima (§18.15).
    /// </summary>
    public void _keepOff(Vector3 goal, double gap, Vector3 from = null)
    {
        var me = _myPos;
        var up = me.Normalized();
        Vector3 flat(Vector3 v)
        {
            return v - (up * v.Dot(up));
        }
        if (from is not null)
        {
            var a = flat(from - me);
            var b = flat(goal - me);
            var ab = b - a;
            double len2 = ab.Length2;
            if (len2 > 1e-8)
            {
                double t = D.Clamp((double)((-a.Dot(ab)) / len2), 0.0, 1.0);
                var near = a + (ab * t);
                if (near.Length < gap && t > 0L && t < 1L && a.Length > 1e-4)
                {
                    // Me cruzaría: la meta, a [gap] de mí, del lado de donde viene.
                    double h = goal.Dot(up) - me.Dot(up);
                    var o258_ = goal;
                    o258_.SetFrom(me);
                    o258_.AddScaled(a.Normalized(), gap);
                    o258_.AddScaled(up, h);
                    return;
                }
            }
        }
        var away = flat(goal - me);
        double d = away.Length;
        if (d >= gap)
        {
            return;
        }
        Vector3 dir = (d > 1e-4) ? away / d : _flatLook(up, Game.LocalState.Rider.Forward);
        var o259_ = goal;
        o259_.SetFrom(me);
        o259_.AddScaled(dir, gap);
        o259_.AddScaled(up, goal.Dot(up) - me.Dot(up));
    }

    /// <summary>
    /// La preparación se lee en el cuerpo (§18.2): la pose y un brillo en
    /// la cabeza que crece hasta el golpe.
    /// </summary>
    public void _tell(Fight f, Fighter w, string key, CombatDrive d)
    {
        double dur = f.FightValue.WindupOf(w);
        double p = D.Clamp((double)(w.Timer / System.Math.Max(0.05, dur)), 0.0, 1.0);
        var head = Creatures.HeadOf(key);
        var up = w.Pos.Normalized();
        Vector3 color = default;
        if (w.Technique)
        {
            color = FightZoneView.ElementColor(((CreatureElement)(object)w.C.Elements.First));
        }
        else
        {
            var m = w.Move;
            color = _moveColor(m.Kind);
            switch (m.Tell)
            {
                case var c260_ when c260_ == WildTell.RearBack:
                    // Echa la cabeza atrás: mira alto.
                    if (head is not null)
                    {
                        d.Look = head + (up * (1.5 + 2L * p));
                    }
                    d.Gesture = BodyGesture.Stand;
                    break;
                case var c261_ when (c261_ == WildTell.Crouch || c261_ == WildTell.Coil):
                    d.Gesture = (w.Crouch) ? BodyGesture.Sit : BodyGesture.Stand;
                    break;
                case var c262_ when c262_ == WildTell.LowerHead:
                    d.Gesture = BodyGesture.Eat;
                    // Raspa el suelo: polvo a los pies.
                    if (_every(0.18))
                    {
                        View.Burst(w.Pos + (up * 0.1), Vector3.Create(0.55, 0.42, 0.3));
                    }
                    break;
                default: throw new DartStateError("switch");
            }
        }
        // El brillo en la cabeza: crece y pulsa a 6 Hz (§18.6).
        if ((head is not null) && _every(0.05))
        {
            double pulse = 0.85 + 0.15 * System.Math.Sin(_clock * 2L * System.Math.PI * 6L);
            // Chico (§18.8): antes llegaba a 0,26 u y se amontonaba en nubes.
            View.Trail(head, color * (0.6 + 0.5 * p), size: (0.05 + 0.08 * p) * pulse);
        }
        // Embestida y salto: destellos en el suelo hacia donde va a caer.
        if ((!w.Technique) && w.Move.Dash > 0L && _every(0.05))
        {
            var to = w.Aim - w.Pos;
            to.Sub(up * to.Dot(up));
            double len = System.Math.Min(to.Length, w.Move.Dash);
            if (len > 0.3)
            {
                to.Normalize();
                long n = 1 + D.Floor((4L * p));
                for (long i = 1; i <= n; i++)
                {
                    var at = w.Pos + (to * ((len * i) / 5L)) + (up * 0.05);
                    View.Trail(at, color * 0.7, size: 0.05);
                }
            }
        }
    }

    /// <summary>
    /// Una vez cada [period] s, igual a 30 que a 144 FPS: si en este cuadro
    /// el reloj cruzó un múltiplo.
    /// </summary>
    public bool _every(double period)
    {
        return D.Floor((_clock / period)) != D.Floor((_lastClock / period));
    }

    public static Vector3 _moveColor(WildMoveKind k)
    {
        return ((Vector3)(k switch
        {
            var c263_ when c263_ == WildMoveKind.Bite => Vector3.Create(1.4, 0.8, 0.15),
            var c264_ when c264_ == WildMoveKind.Sweep => Vector3.Create(1.4, 0.55, 0.1),
            var c265_ when c265_ == WildMoveKind.Lunge => Vector3.Create(1.4, 0.15, 0.1),
            var c266_ when c266_ == WildMoveKind.Leap => Vector3.Create(0.9, 0.3, 1.4),
        }));
    }

    /// <summary>Las salvajes no salen (§3): a 1 u de la pared vuelven hacia dentro.</summary>
    public void _keepInside(FightZone z, Vector3 goal)
    {
        if (z.Shape == ZoneShape.Air)
        {
            return;
        }
        double d = z.FlatDistance(goal);
        double max = z.Radius - 1L;
        if (d <= max)
        {
            return;
        }
        var up = z.Up;
        var off = goal - z.Center;
        var flat = off - (up * off.Dot(up));
        if (flat.Length2 < 1e-6)
        {
            return;
        }
        goal.SetFrom(z.Center + (flat.Normalized() * max) + (up * off.Dot(up)));
    }

    /// <summary>Efectos, registro y los golpes que me caen (§8, §11).</summary>
    public void _play(Fight f, FightEvent e)
    {
        var b = f.FightValue;
        string name(string id)
        {
            return (b.Fighters[id] is { } t267_ ? t267_.C.Name : default(string)) ?? "?";
        }
        switch (e.Kind)
        {
            case var c268_ when c268_ == FightEventKind.Windup:
                var w = b.Fighters[e.Actor];
                // Solo la técnica marca el suelo; los ataques propios se leen en
                // el cuerpo (§18.2).
                if ((w is not null) && w.Wild && (e.At is not null) && DartString.IsNotEmpty(e.Text))
                {
                    f.Marks[w.Id] = (e.At.Clone(), ActionFight.MarkRadius, _clock, System.Math.Max(0.2, e.Value));
                }
                break;
            case var c269_ when c269_ == FightEventKind.Impact:
                f.Marks.RemoveOrNull(e.Actor);
                if (e.Target == $"j:{_me}")
                {
                    _impactOnMe(f, e);
                }
                var w2 = b.Fighters[e.Actor];
                if ((w2 is not null) && (e.At is not null) && DartString.IsNotEmpty(e.Text))
                {
                    // La técnica: chica y suave (§18.6), no un estallido en la cara.
                    View.Soft(e.At, FightZoneView.ElementColor(((CreatureElement)(object)w2.C.Elements.First)));
                }
                else if ((w2 is not null) && w2.Wild)
                {
                    // El golpe: destello en la cabeza (§18.2).
                    var k = f.WildKeys[w2.Id];
                    Vector3 head = (k is null) ? (Vector3)(null) : (Vector3)(Creatures.HeadOf(k));
                    if (head is not null)
                    {
                        View.Burst(head, _moveColor(w2.LastMove.Kind));
                    }
                }
                break;
            case var c270_ when c270_ == FightEventKind.Interrupt:
                f.Marks.RemoveOrNull(e.Actor);
                break;
            case var c271_ when c271_ == FightEventKind.Hit:
                if (TestMode.On)
                {
                    var mine = (b.Players[_me] is { } t272_ ? t272_.Creature : default(string));
                    if ((mine is not null) && ((e.Actor == mine) || (e.Target == mine)))
                    {
                        var to = b.Fighters[e.Target];
                        _mountLogWrite(MountLog.Hit(t: _clock, from: name(e.Actor), to: name(e.Target), damage: e.Value, hpAfter: (to is { } t273_ ? ((double?)t273_.C.Hp) : default(double?)) ?? 0.0, maxHp: (double)((to is { } t274_ ? ((long?)t274_.C.MaxHp) : default(long?)) ?? 0)));
                    }
                }
                if ((e.Actor == $"j:{_me}") && e.Value > 0L)
                {
                    _dealt[e.Target] = (D.Round(e.Value), _clock);
                    _pop(D.Round(e.Value), strong: _clock < _headPopUntil, tag: e.Text, from: (e.At is not null && _aside(e.At)) ? e.At : null);
                    _headPopUntil = -1.0;
                }
                // Montado, los golpes de tu montura también se notan (§9.2): el
                // número, el destello grande y el retroceso en la salvaje.
                var mount = (b.Players[_me] is { } t275_ ? t275_.Creature : default(string));
                if ((mount is not null) && (e.Actor == mount) && e.Value > 0L && ((b.Fighters[mount] is { } t276_ ? ((bool?)t276_.Ridden) : default(bool?)) ?? false))
                {
                    _dealt[e.Target] = (D.Round(e.Value), _clock);
                    _pop(D.Round(e.Value), strong: true, tag: e.Text);
                    var key = f.WildKeys[e.Target];
                    Vector3 at = (key is null) ? (Vector3)(null) : (Vector3)(Creatures.CenterOf(key));
                    if ((key is not null) && (at is not null))
                    {
                        Creatures.HitReaction(key, at - _mountPos, HitFeedback.Recoil(SwingKind.Heavy));
                        View.Burst(at, Vector3.Create(2.4, 2.0, 1.4), big: true);
                    }
                    GameSounds.Combat(SfxKind.Thump, gain: 0.7, pitch: 1.1);
                }
                // Las chispas de mis golpes ya salieron al darlos.
                if ((e.Actor != $"j:{_me}") && (e.At is not null))
                {
                    var from = b.Fighters[e.Actor];
                    View.Burst(e.At + (e.At.Normalized() * 0.3), (from is null) ? Vector3.Create(1.4, 1.2, 1.0) : FightZoneView.ElementColor(((CreatureElement)(object)from.C.Elements.First)));
                }
                break;
            case var c277_ when c277_ == FightEventKind.Reaction:
                if (e.At is not null)
                {
                    View.Burst(e.At, Vector3.Create(2.2, 1.8, 1.4), big: true);
                }
                _logLine($"¡{e.Text}!");
                _popReaction(e.Text);
                break;
            case var c301_ when c301_ == FightEventKind.Warded:
                // En la pelea manda la posición de la compañera que se salvó.
                _wardHit(e.Actor, e.At);
                break;
            case var c300_ when c300_ == FightEventKind.Shock:
                _shockSeen(f, e);
                break;
            case var c278_ when c278_ == FightEventKind.Broken:
                if (e.At is not null)
                {
                    View.Burst(e.At, Vector3.Create(2.4, 1.1, 0.4), big: true);
                }
                _logLine($"¡{name(e.Target)} quebrada!");
                break;
            case var c279_ when c279_ == FightEventKind.Tired:
                var tw = b.Fighters[e.Target];
                if ((tw is not null) && tw.Wild)
                {
                    // El golpe que la cansa se siente (§18.13): el tiempo se
                    // frena, la cabeza destella y suena hondo.
                    _logLine($"{name(e.Target)} se rinde");
                    var k = f.WildKeys[tw.Id];
                    Vector3 head = (k is null) ? (Vector3)(null) : (Vector3)(Creatures.HeadOf(k));
                    bool near = (head is not null) && head.DistanceTo(_myPos) < 30L;
                    if (near)
                    {
                        Game.SlowTime(Surrender.FinalSlow, Surrender.FinalSlowScale);
                        View.Burst(head, Vector3.Create(2.2, 1.9, 1.3), big: true);
                        GameSounds.Combat(SfxKind.Thump, gain: 1.2, pitch: 0.7);
                        _kick(0.0, 0.03);
                    }
                }
                else
                {
                    _logLine($"{name(e.Target)} está cansada");
                }
                break;
            case var c280_ when c280_ == FightEventKind.Ability:
                var t = Techniques.ById(e.Text);
                if ((e.At is not null) && (t is not null))
                {
                    View.Soft(e.At, FightZoneView.ElementColor(t.Element));
                }
                _logLine($"{name(e.Actor)}: {((t is { } t281_ ? t281_.Name : default(string)) ?? "habilidad")}{((e.Value == 1) ? " · ¡Combo!" : "")}");
                if ((e.Value == 1) && ((b.Fighters[e.Actor] is { } t282_ ? t282_.Owner : default(string)) == _me))
                {
                }
                break;
            case var c283_ when c283_ == FightEventKind.Parry:
                if ((e.Actor != _me) && (e.At is not null))
                {
                    View.Burst(e.At, Vector3.Create(2.4, 2.0, 0.8), big: true);
                }
                break;
            case var c284_ when c284_ == FightEventKind.Dismount:
                if (e.Actor == _me)
                {
                    if (Creatures.Riding)
                    {
                        Creatures.TryMount();
                    }
                    // baja
                    _say("Tu criatura está cansada", detail: "Sigues a pie");
                }
                break;
            case var c285_ when c285_ == FightEventKind.Staggered:
            case var c286_ when c286_ == FightEventKind.Joined:
            case var c287_ when c287_ == FightEventKind.Left:
            case var c288_ when c288_ == FightEventKind.End:
                break;
            default: throw new DartStateError("switch");
        }
    }

    public void _impactOnMe(Fight f, FightEvent e)
    {
        var w = f.FightValue.Fighters[e.Actor];
        if ((w is null) || (e.At is null))
        {
            return;
        }
        double? last = _impactAt.Get(w.Id);
        if ((last is not null) && _clock - last.Value < 0.3)
        {
            return;
        }
        _impactAt[w.Id] = _clock;
        var k = f.WildKeys[w.Id];
        var wpos = ((k is null) ? (Vector3)(null) : (Vector3)(Creatures.CenterOf(k))) ?? w.Pos;
        bool technique = DartString.IsNotEmpty(e.Text);
        double weight = (e.Value == 0) ? 1.0 : e.Value;
        if (_riding)
        {
            var mp = _mountPos;
            double r2 = _myRadius();
            bool hit2 = (!_mountDodging) && (technique ? mp.DistanceTo(e.At) <= ActionFight.MarkRadius + r2 : mp.DistanceTo(wpos) <= w.ContactReach + r2);
            if (!hit2)
            {
                return;
            }
            if (f.Host)
            {
                f.FightValue.MountHit(_me, w.Id, weight);
            }
            else
            {
                if (Coop.Session is { } t289_) t289_.SendGame(CombatNet.MountHit(f.Zone.Id, w.Id, weight));
            }
            View.Burst(mp, Vector3.Create(1.6, 0.6, 0.5));
            return;
        }
        var me = _myPos;
        double st0 = Melee.Stamina.Value;
        // La guardia antes de resolver (al contacto, en tiempo de juego).
        double? guard0 = Melee.GuardFor;
        bool armed0 = Melee.ParryArmed;
        void logR(RhythmResult r2, double dmg2 = 0.0)
        {
            if (w.Rhythm)
            {
                _rhythmLog(w, r2, dmg2, st0, guard: guard0, armed: armed0);
            }
        }
        if (Game.Dodging)
        {
            _logLine("Esquivado");
            logR(RhythmResult.Dodged);
            return;
        }
        // Una que vuela te alcanza a cualquier altura (§18.19).
        bool flying = (k is not null) && Creatures.AirborneOf(k);
        if ((!flying) && _myAltitude() > WildStrike.HeightFor(w.Size))
        {
            logR(RhythmResult.Missed);
            return;
        }
        // Contra el ataque que soltó (§18.2) y por contacto (§18.8): su
        // cuerpo real en este cuadro tiene que llegar hasta mí.
        var m = w.LastMove;
        bool hit = technique ? _flat(me, e.At) <= ActionFight.MarkRadius : me.DistanceTo(wpos) <= (w.Rhythm ? ActionFight.RhythmReach : w.ContactReach) + _myRadius() + ((k is null) ? (double)(0L) : (double)(_longer(k, w)));
        if (hit && (!technique) && m.ArcDeg < 360L)
        {
            var fwd = w.Aim - wpos;
            var to = me - wpos;
            if (fwd.Length2 > 1e-6 && to.Length2 > 1e-6)
            {
                double c = fwd.Normalized().Dot(to.Normalized());
                hit = c >= System.Math.Cos(((m.ArcDeg / 2L) * System.Math.PI) / 180L);
            }
        }
        // Pega la parte que se ve: si no llegó a mi cuerpo, falló.
        if ((k is not null) && (!technique) && (!w.Rhythm))
        {
            double gap = _gapToMe(k, wpos, w.Radius);
            bool near = hit;
            hit = hit && gap <= ClawReach;
            if (HitLog is { } t290_) t290_.Add(($"me ataca: a {D.ToStringAsFixed(gap, 2L)} u de mi cuerpo, " + $"antes {D.S(near)}, ahora {D.S(hit)}"));
        }
        if (!hit)
        {
            logR(RhythmResult.Missed);
            return;
        }
        _hurtFrom = wpos;
        var toW = (wpos - me);
        toW.Normalize();
        var look = _lookDir();
        // La Barrera para todo lo frontal; gasta maná, no estamina (§17.4).
        // La de un amigo que te cubre vale igual (`forja_y_hechizos.md` §2.7).
        string friend = f.FightValue.WardOver(me, wpos, except: _me);
        if (friend is not null)
        {
            _wardHit(friend, me + (toW * 0.5) + (me.Normalized() * 0.3));
        }
        if (friend is not null || (SpellHand.Barrier && _frontal(look, toW)))
        {
            if (friend is null) _wardHit(_me, me + (look * 0.7) + (me.Normalized() * 0.3));
            logR(RhythmResult.Blocked);
            if (f.Host)
            {
                f.FightValue.GuardOutcome(_me, w.Id, GuardResult.Blocked);
            }
            else
            {
                if (Coop.Session is { } t291_) t291_.SendGame(CombatNet.Guard(f.Zone.Id, w.Id, GuardResult.Blocked));
            }
            return;
        }
        var r = Melee.Receive(frontal: _frontal(look, toW), weight: weight, relief: Equipment.PostureRelief);
        double dmg = ActionFight.PlayerDamage(w.C.Level, weight) * (1L - Equipment.DamageReduction);
        double through = Melee.DamageThrough(r, dmg);
        if (through > 0L)
        {
            _hurt(through, from: wpos);
        }
        logR(((RhythmResult)(r switch
        {
            var c292_ when c292_ == GuardResult.Parried => RhythmResult.Parried,
            var c293_ when c293_ == GuardResult.Blocked => RhythmResult.Blocked,
            var c294_ when (c294_ == GuardResult.GuardBroken || c294_ == GuardResult.Hit) => RhythmResult.Hit,
        })), through);
        // El golpe me empuja hacia atrás según su peso (§18.10); bloqueado,
        // menos; con parry, nada.
        if (r != GuardResult.Parried)
        {
            double k2 = ((r == GuardResult.Hit) || (r == GuardResult.GuardBroken)) ? 0.22 : 0.1;
            _shoveMe(me - wpos, k2 * weight);
        }
        _guardEffects(r, me + (look * 0.6) + (me.Normalized() * 0.3), attacker: k);
        (double Gain, double Pitch)? low = ImpactLayers.Received(r, weight);
        if (low is not null)
        {
            GameSounds.Combat(SfxKind.Thump, gain: low.Value.Gain, pitch: low.Value.Pitch);
        }
        if (f.Host)
        {
            f.FightValue.GuardOutcome(_me, w.Id, r, Melee.Weapon.ParryPoise);
        }
        else
        {
            if (Coop.Session is { } t295_) t295_.SendGame(CombatNet.Guard(f.Zone.Id, w.Id, r, Melee.Weapon.ParryPoise));
        }
    }

    // ── La Barrera que cubre a los tuyos (`forja_y_hechizos.md` §2.7) ──
    WardView _wards;
    bool _wardSent;
    double _wardWait;

    /// <summary>La Barrera de [who] paró un golpe en [at]: la onda corre por la cúpula.</summary>
    void _wardHit(string who, Vector3 at)
    {
        _wards?.Hit(who);
        View.Burst(at, Vector3.Create(2.2, 1.8, 0.9));
        GameSounds.Combat(SfxKind.Clang, gain: 0.8, pitch: 1.5);
        if (who != _me) return;
        _blockKick = 1.0;
        _kick(0.01, 0.012);
    }

    void _tickWard(double dt)
    {
        _wards ??= new WardView(Game);
        var f = _mine;
        var up = SpellHand.Barrier;
        var look = _lookDir();
        if (f is not null && f.FightValue.Players[_me] is { } p)
        {
            if (up) p.Ward.SetFrom(look); else p.Ward.SetValues(0, 0, 0);
            _wardWait -= dt;
            // Al anfitrión: al subir, al bajar y, mientras tanto, cinco veces por segundo.
            if (!f.Host && (up != _wardSent || (up && _wardWait <= 0)))
            {
                _wardWait = 0.2;
                _wardSent = up;
                Coop.Session?.SendGame(CombatNet.Ward(f.Zone.Id, up ? look : null));
            }
            foreach (var o in f.FightValue.Players.Values) if (o.Id != _me && o.Ward.Length2 > 0.5) _wards.Show(o.Id, o.Pos, o.Ward);
        }
        if (up) _wards.Show(_me, _myPos, look);
        _wards.Update(dt);
    }

    /// <summary>Cuántos parry seguidos van con hoja liviana, y hasta cuándo cuenta el siguiente (`combate_v3.md` §5.1).</summary>
    int _parryRow;
    double _parryRowUntil;

    public void _guardEffects(GuardResult r, Vector3 at, string attacker = null)
    {
        if (r != GuardResult.Parried || _clock > _parryRowUntil) _parryRow = 0;
        switch (r)
        {
            case var c296_ when c296_ == GuardResult.Parried:
                if (Melee.Weapon.Kind == WeaponKind.Shield)
                {
                    _shove = 1.0;
                }
                // La salvaje se tambalea a la vista: el retroceso del fuerte.
                if (attacker is not null)
                {
                    var c = Creatures.CenterOf(attacker);
                    if (c is not null)
                    {
                        Creatures.HitReaction(attacker, c - _myPos, HitFeedback.Recoil(SwingKind.Heavy), warm: true);
                    }
                }
                // Destello, cámara lenta, campanada (§4.4).
                View.Burst(at, Vector3.Create(2.6, 2.3, 1.2), big: true);
                View.Burst(at, Vector3.Create(2.4, 2.0, 0.8), big: true);
                var (secs, scale) = HitFeedback.ParrySlow;
                Game.SlowTime(secs, scale);
                Flash.Value++;
                // Cada parry seguido suena un tono más arriba y suelta más chispas.
                GameSounds.Combat(SfxKind.Parry, pitch: System.Math.Pow(2, System.Math.Min(_parryRow, 7) / 6.0) * (Melee.Weapon.Nimble ? 1.15 : 1.0));
                if (Melee.Weapon.Nimble)
                {
                    View.Streaks(at, at.Normalized(), Vector3.Create(2.6, 2.0, 0.9), n: 6 + 3 * System.Math.Min(_parryRow, 6), speed: 3.2, fall: 5, life: 0.4, size: 0.02, stretch: 5);
                    _parryRow++;
                    _parryRowUntil = _clock + 3;
                }
                _kick(0.03, 0.02);
                break;
            case var c297_ when c297_ == GuardResult.Blocked:
                // Chispazo y metal (§4.4); con escudo, madera (§17.2).
                _blockKick = 1.0;
                bool shield = Melee.Weapon.Kind == WeaponKind.Shield;
                View.Burst(at, shield ? Vector3.Create(1.6, 1.2, 0.7) : Vector3.Create(2.2, 1.8, 1.0));
                GameSounds.Combat(SfxKind.Clang, pitch: shield ? 0.55 : 1.0);
                _kick(0.012, 0.015);
                Game.SlowTime(HitFeedback.BlockStop, 0.05);
                break;
            case var c298_ when c298_ == GuardResult.GuardBroken:
                _blockKick = 1.0;
                View.Burst(at, Vector3.Create(1.8, 0.7, 0.4), big: true);
                GameSounds.Combat(SfxKind.Clang, gain: 1.3, pitch: 0.8);
                _kick(-0.03, 0.04);
                break;
            case var c299_ when c299_ == GuardResult.Hit:
                _kick(-0.03, 0.04);
                break;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>El radio del suelo bajo [p].</summary>
    public double _groundUnder(Vector3 p)
    {
        return Game.FlightWorld.SurfaceRadius(p.Normalized());
    }

    public static double _flat(Vector3 a, Vector3 b)
    {
        var up = a.Normalized();
        var d = b - a;
        return (d - (up * d.Dot(up))).Length;
    }

    public void _tickNight(double dt)
    {
        if (_peaceful)
        {
            return;
        }
        _nightAcc += dt;
        if (_nightAcc < 0.5)
        {
            return;
        }
        _nightAcc = 0.0;
        double night = _nightness(D.R(Game.Hour.Value));
        if (night <= 0.75 || (_mine is not null))
        {
            return;
        }
        var me = _myPos;
        if (_litBy(Camp.CreatureLights, me))
        {
            return;
        }
        foreach ((CreatureGenome Genome, string Key, Vector3 Position) h in Creatures.NightHunters(me, 30.0))
        {
            _startStrike(h.Key, hunting: true);
        }
    }

    public static double _nightness(double hour)
    {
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

    /// <summary>Fuera de pelea, las criaturas recuperan 1 de aguante por segundo.</summary>
    public void _recover(double dt)
    {
        if (_hp.IsEmpty || (_mine is not null))
        {
            return;
        }
        _hp.UpdateAll((long _1, double v) => v + dt);
        long before = _hp.Length;
        _hp.RemoveWhere((long _1, double v) => v > 200L);
        if (_hp.Length != before)
        {
            _save();
        }
    }

    /// <summary>Brote (§6.2): la vida empieza a volver tras 2 s (no 5).</summary>
    public void _brote(double dt)
    {
        double? delay = Equipment.RegenDelay;
        var h = Game.Health;
        if ((delay is null) || h.IsDead || h.IsFull)
        {
            return;
        }
        if (h.SinceHurt >= delay.Value && h.SinceHurt < h.Tuning.RegenDelay)
        {
            h.Value = System.Math.Min(h.Tuning.Max, h.Value + h.Tuning.RegenRate * dt);
        }
    }

    // ── Sala (§11) ───────────────────────────────────────────────────────
    public void _net(double dt)
    {
        var s = Coop.Session;
        if ((s is null) || s.Players.IsEmpty)
        {
            Creatures.Others.Clear();
            return;
        }
        _netAcc += dt;
        if (_netAcc < 0.2)
        {
            return;
        }
        _netAcc = 0.0;
        // Mi compañera, a 5 Hz.
        s.SendGame(CombatNet.Companion(Creatures.CompanionSnapshot()));
        var o300_ = Creatures.Others;
        o300_.Clear();
        o300_.AddAll(D.Build(new DartMap<long, Vector3>(), l301_ =>
        {
            foreach (var e in s.Players.Entries)
            {
                l301_[D.L(e.Key)] = ((RemotePlayer)(object)e.Value).View.Rider.Position;
            }
        }));
        if (!s.IsHost)
        {
            return;
        }
        // Las salvajes, a 5 Hz (y las lejanas a 1 Hz).
        _farAcc += 0.2;
        bool far = _farAcc >= 1L;
        if (far)
        {
            _farAcc = 0.0;
        }
        var me = _myPos;
        var players = D.Build(new DartList<Vector3>(), l302_ =>
        {
            l302_.Add(me);
            foreach (var p in s.Players.Values)
            {
                l302_.Add(p.View.Rider.Position);
            }
        });
        // Las posiciones viajan relativas y no pasan de 500 u: para el que
        // anda lejos va otra lista, contada desde él.
        var origins = DartList<Vector3>.Of(new Vector3[] { me });
        foreach (var p in players.Skip(1L))
        {
            if (origins.Every((Vector3 o) => o.DistanceTo(p) > 250L))
            {
                origins.Add(p);
            }
        }
        foreach (var o in origins)
        {
            var list = Creatures.ExportWilds(o, players, far: far);
            if (list.IsNotEmpty)
            {
                s.SendGame(CombatNet.Wilds(DartList<double>.Of(new double[] { o.X, o.Y, o.Z }), list));
            }
        }
    }

    /// <summary>
    /// Lo puesto se ve sobre mi viajero y viaja a los demás: al cambiar y,
    /// por si alguien entró después, cada [gearResend] s.
    /// </summary>
    public void _gear(double dt)
    {
        (string, string) now = (Equipment.Armor, Equipment.Trinket);
        Game.Traveler.SetGear(GearLook.Of(now.Item1, now.Item2));
        var s = Coop.Session;
        if ((s is null) || s.Players.IsEmpty)
        {
            _gearSent = null;
            return;
        }
        _gearAcc += dt;
        if ((D.Eq(_gearSent, now)) && _gearAcc < GearResend)
        {
            return;
        }
        _gearSent = now;
        _gearAcc = 0.0;
        s.SendGame(GearLook.Message(now.Item1, now.Item2));
    }

    /// <summary>
    /// Manda mi carga y muestra la de los demás: motas que se juntan en su
    /// mano y la luz que late, como la tuya en 3.ª persona.
    /// </summary>
    public void _netCharge(double dt)
    {
        var s = Coop.Session;
        if ((s is null) || s.Players.IsEmpty)
        {
            return;
        }
        var m = _chargeSender.Tick(dt, SpellHand.Charging ? (string)((_chosen is { } t303_ ? t303_.Id : default(string))) : (string)(null), SpellHand.Charge);
        if (m is not null)
        {
            s.SendGame(m);
        }
        var seen = new DartSet<long>();
        foreach ((double Charge, long From, string Spell) c in RemoteCharges.Active(_clock))
        {
            var p = s.Players[c.From];
            var spell = Spells.ById(c.Spell);
            if ((p is null) || (spell is null))
            {
                continue;
            }
            seen.Add(c.From);
            var r = p.View.Rider;
            var up = r.Position.Normalized();
            var hand = r.Position + (up * TravelerBody.ChestAboveCenter) + (_flatLook(up, r.Forward) * 0.16);
            var color = SpellColor(spell);
            double due = (_remoteGather.Get(c.From) ?? 0.0) + dt * SpellLook.ChargeRate(c.Charge);
            if (due >= 1L)
            {
                long n = D.Floor(due);
                due -= n;
                View.Gather(hand, color, n: n);
            }
            _remoteGather[c.From] = due;
            double orb = (_remoteOrb.Get(c.From) ?? 0.0) - dt;
            if (orb <= 0L)
            {
                orb = 0.1;
                View.Flash(hand, SpellCore(spell), size: 0.07 + 0.09 * c.Charge);
            }
            _remoteOrb[c.From] = orb;
        }
        _remoteGather.RemoveWhere((long k, double _1) => !seen.Contains(k));
        _remoteOrb.RemoveWhere((long k, double _1) => !seen.Contains(k));
    }

    public bool _onGame(long from, DartMap<string, object> d)
    {
        var k = d["k"];
        if ((!(k is string)) || (!(DartString.StartsWith(((string)k), "f6") || DartString.StartsWith(((string)k), "f7"))))
        {
            return false;
        }
        var s = Coop.Session;
        if (s is null)
        {
            return true;
        }
        var who = $"{from}";
        Fight zoneFight()
        {
            return _fights[D.WholeOrNull(d["z"]) ?? (-1)];
        }
        DartMap<string, object> map(string key)
        {
            return ((D.AsMap<object, object>(d[key])) is { } t305_ ? t305_.Cast<string, object>() : default(DartMap<string, object>));
        }
        switch (((string)k))
        {
            case "f6comida":
                if (!s.IsHost)
                {
                    return true;
                }
                var m = FightMeal.FromJson(d["m"]);
                if (m.IsNone)
                {
                    _meals.Remove(who);
                }
                else
                {
                    _meals[who] = m;
                }
                break;
            case "f7carga":
                RemoteCharges.Apply(from, d, _clock);
                break;
            case "f7equipo":
                var p = s.Players[from];
                if (p is not null)
                {
                    var (armor, trinket) = GearLook.Read(d);
                    p.Armor = armor;
                    p.Trinket = trinket;
                }
                break;
            case var c306_ when ((c306_ == "f7flecha" || c306_ == "f7flechafin") || c306_ == "f7recoge"):
                _arrowMessage(from, ((string)k), d);
                break;
            case "f7salv":
                if (s.IsHost)
                {
                    return true;
                }
                var (origin, list) = CombatNet.ReadWilds(d);
                Creatures.ApplyWilds(origin, list);
                break;
            case "f7doma":
                if (!s.IsHost)
                {
                    return true;
                }
                (DartList<double> At, string Key, TameMode Mode)? t = CombatNet.ReadTame(d);
                if (t is null)
                {
                    return true;
                }
                Creatures.GuestTame(from, t.Value.Key, t.Value.Mode, Vector3.Create(t.Value.At[0], t.Value.At[1], t.Value.At[2]));
                break;
            case "f7comp":
                var p2 = s.Players[from];
                if (p2 is null)
                {
                    return true;
                }
                Creatures.ApplyRemoteCompanion(from, CombatNet.ReadCompanion(d), p2.View.Rider.Position);
                break;
            case "f6zona":
                if (s.IsHost)
                {
                    return true;
                }
                var z = FightZone.FromJson(map("z"));
                Zones.Adopt(z);
                _fights[z.Id] = new Fight(z, ActionFight.FromJson(map("b")), ((D.AsMap<object, object>(d["wk"])) ?? new DartMap<object, object>()).Cast<string, string>(), host: false);
                _addWall(z);
                break;
            case "f6bat":
                if (s.IsHost)
                {
                    return true;
                }
                var b = ActionFight.FromJson(map("b"));
                var f = _fights[b.ZoneId];
                if ((f is null) || f.Finished)
                {
                    return true;
                }
                f.FightValue = b;
                foreach (var e in ((D.AsList<object>(d["ev"])) ?? new DartList<object>()))
                {
                    _play(f, FightEvent.FromJson((D.AsMap<object, object>(e)).Cast<string, object>()));
                }
                if (b.Players.ContainsKey(_me) && (_askedJoin == b.ZoneId))
                {
                    _askedJoin = null;
                }
                if (b.Result is not null)
                {
                    _finish(f, b.Result);
                }
                break;
            case "f6fin":
                if (s.IsHost)
                {
                    return true;
                }
                var f2 = zoneFight();
                if (f2 is not null)
                {
                    _finish(f2, FightResult.Values[D.Whole(d["r"])]);
                }
                break;
            case "f6dano":
                if (!s.IsHost)
                {
                    return true;
                }
                if (zoneFight() is { } t307_) t307_.FightValue.PlayerHit(who, (string)d["w"], PlayerHit.FromJson(map("h")));
                break;
            case "f6golpe":
                if (!s.IsHost)
                {
                    return true;
                }
                if (zoneFight() is { } t308_) t308_.FightValue.GuardOutcome(who, (string)d["w"], GuardResult.Values[D.Whole(d["r"])], D.Clamp(D.NumOrNull(d["q"]) ?? WildPosture.ParryPoise, 0.0, 35.0));
                break;
            case "f6barr":
                if (s.IsHost && zoneFight()?.FightValue.Players[who] is { } mage)
                {
                    if (D.AsList<object>(d["a"]) is { } aim && aim.Length == 3) { mage.Ward.SetValues(D.Num(aim[0]), D.Num(aim[1]), D.Num(aim[2])); if (mage.Ward.Length2 > 0.5) mage.Ward.Normalize(); }
                    else mage.Ward.SetValues(0, 0, 0);
                }
                break;
            case "f6mont":
                if (!s.IsHost)
                {
                    return true;
                }
                if (zoneFight() is { } t309_) t309_.FightValue.MountHit(who, (string)d["w"], ((D.NumOrNull(d["p"])) is { } t310_ ? t310_ : default(double?)) ?? 1.0);
                break;
            case "f6hech":
                _remoteSpell(who, d, zoneFight());
                break;
            case "f6hab":
                if (!s.IsHost)
                {
                    return true;
                }
                if (zoneFight() is { } t311_) t311_.FightValue.Order(who, (string)d["w"]);
                break;
            case "f6mov":
                if (!s.IsHost)
                {
                    return true;
                }
                if (zoneFight() is { } t312_) t312_.FightValue.MountMove(who, MountMove.Values[D.Whole(d["m"])], ((D.AsList<object>(d["t"])) ?? new DartList<object>()).Cast<string>());
                break;
            case "f6cria":
                if (!s.IsHost)
                {
                    return true;
                }
                var c = map("c");
                if (zoneFight() is { } t313_) t313_.FightValue.SwapCreature(who, (c is null) ? (Fighter)(null) : (Fighter)(Fighter.FromJson(c)), mounted: D.Eq(d["m"], true));
                break;
            case "f6entra":
                if (!s.IsHost)
                {
                    return true;
                }
                var f3 = zoneFight();
                if ((f3 is null) || f3.Finished)
                {
                    return true;
                }
                var c2 = map("c");
                Fighter fighter = (c2 is null) ? (Fighter)(null) : (Fighter)(Fighter.FromJson(c2));
                if (fighter is not null)
                {
                    _prepare(fighter.C, f3.Zone);
                }
                if (f3.FightValue.Join(who, creature: fighter, mounted: D.Eq(d["m"], true)))
                {
                    f3.EverInside.Add(who);
                }
                break;
            case "f6sale":
                if (!s.IsHost)
                {
                    return true;
                }
                if (zoneFight() is { } t314_) t314_.FightValue.Leave(who);
                break;
            case "f6reto":
                if (!s.IsHost)
                {
                    return true;
                }
                var key = (string)d["w"];
                if ((key is null) || (!Creatures.Present(key)) || _inAnyFight(key))
                {
                    return true;
                }
                var c3 = map("c");
                bool ok = _open(key, ambush: D.Eq(d["em"], true), opener: who, openerFighter: (c3 is null) ? (Fighter)(null) : (Fighter)(Fighter.FromJson(c3)), mounted: D.Eq(d["m"], true), air: D.Eq(d["ai"], true));
                if (!ok)
                {
                    return true;
                }
                var f4 = _fights.Values.LastWhere((Fight f5) => f5.WildKeys.ContainsKey(key));
                var h = map("h");
                if (h is not null)
                {
                    f4.FightValue.PlayerHit(who, key, PlayerHit.FromJson(h));
                }
                double? mv = D.NumOrNull(d["mv"]);
                if (mv is not null)
                {
                    f4.FightValue.MountMove(who, MountMove.Values[D.ToInt(mv.Value)], ((D.AsList<object>(d["mt"])) ?? new DartList<object>()).Cast<string>());
                }
                break;
        }
        return true;
    }

    // ── HUD ──────────────────────────────────────────────────────────────
    public bool _send(DartMap<string, object> m)
    {
        if (Coop.Session is { } t315_) t315_.SendGame(m);
        return true;
    }

    public void _say(string line, string detail = null)
    {
        Creatures.Say(line, detail: detail);
    }

    public void _logLine(string l)
    {
        _log.Add(l);
        if (_log.Length > 4)
        {
            _log.RemoveAt(0L);
        }
    }

    public static string _statusText(Combatant c)
    {
        return D.Build(new DartList<string>(), l316_ =>
        {
            foreach (var e in c.Statuses.Entries)
            {
                if (((Status)(object)e.Key) != Status.Stun)
                {
                    l316_.Add($"{((string)(((Status)(object)e.Key) switch
                    {
                        var c317_ when c317_ == Status.Burn => "Quemadura",
                        var c318_ when c318_ == Status.Wet => "Mojado",
                        var c319_ when c319_ == Status.Charged => "Cargado",
                        var c320_ when c320_ == Status.Spores => "Esporas",
                        var c321_ when c321_ == Status.Mud => "Enlodado",
                        var c322_ when c322_ == Status.Light => "Luz",
                        var c323_ when c323_ == Status.Stun => "",
                    }))}{(Elements.Timed(((Status)(object)e.Key)) ? "" : $" {D.L(e.Value)}")}");
                }
            }
        }).Join(", ");
    }

    public static double _q(double v, long steps = 50)
    {
        return D.RoundToDouble((D.Clamp((double)v, 0.0, 1.0) * steps)) / steps;
    }

    public CombatUnit _unit(Fighter f)
    {
        return new CombatUnit(name: f.C.Name, hp: _q(f.C.Hp / f.C.MaxHp), posture: f.Wild ? _q(f.Posture.Fraction, 20L) : 0.0, level: f.C.Level, broken: f.Broken > 0L, staggered: f.Stagger > 0L, tired: f.Tired, hit: ((long)(_dealt.Get(f.Id) switch
        {
            var c324_ when c324_ is { } t325_ && t325_.Item1 is var d && t325_.Item2 is var at && (_clock - at < 1L) => d,
            _ => 0L,
        })), onMe: f.Wild && _onMe(f) && (f.State == BrainState.Windup), statuses: _statusText(f.C));
    }

    public void _updateHud()
    {
        _syncGear();
        if (_dealt.IsNotEmpty)
        {
            _dealt.RemoveWhere((string _1, (long, double) d) => _clock - d.Item2 > 2L);
        }
        var f = _mine;
        double draw = _q(Bow.Draw, 20L);
        double heavy = _q(Melee.ChargeNow, 20L);
        double stamina = _q(Melee.Stamina.Fraction, 40L);
        bool tiredOut = Melee.Stamina.Exhausted;
        // Flechas a la vista con el arco en la mano (§17.3).
        long quiver = (Weapons.Of(_held).IsBow && (!_mountFights)) ? (ArrowNow is { } an_ ? Camp.Inventory.Count(an_.Id) : 0L) : -1L;
        string arrowName = (quiver > 0) ? ArrowNow.Short : "";
        // Maná y hechizo con bastón o varita, o si no está lleno (§17.5).
        bool caster = Weapons.Of(_held).IsCaster && (!_mountFights);
        double manaShown = (caster || Mana.Value < global::Worldloom.Features.Combat.Domain.Mana.Max) ? _q(Mana.Fraction, 40L) : -1.0;
        SpellDef chosen = caster ? (SpellDef)(_chosen) : (SpellDef)(null);
        string spellText = (!caster) ? "" : (chosen is null) ? "Sin hechizos" : (SpellHand.CooldownOf(chosen.Id) > 0L) ? $"{chosen.Name} · {D.Ceil(SpellHand.CooldownOf(chosen.Id))} s" : $"{chosen.Name} · {D.Round(chosen.Mana)}";
        bool ready = (chosen is not null) && Mana.Value + 1e-9 >= chosen.Mana && SpellHand.CooldownOf(chosen.Id) <= 0L;
        bool glow = (HighlightBars is { } t327_ ? t327_() : default(bool?)) ?? false;
        var nextBars = new PlayerBars(hp: _q(Game.Health.Fraction, 100L), stamina: _q(Melee.Stamina.Fraction, 100L), mana: (manaShown < 0L) ? -1.0 : _q(Mana.Fraction, 100L), exhausted: tiredOut, inFight: (f is not null) || _nearProp(10.0) || glow, highlight: glow, satiety: _q(Game.Hunger.Fraction, 100L));
        if (!D.Eq(((PlayerBars)(object)Bars.Value), nextBars))
        {
            Bars.Value = nextBars;
        }
        // El hambre baja más peleando; al llegar a 0, un aviso (§3.1).
        Game.Fighting = f is not null;
        bool starving = Game.Hunger.Starving;
        if (starving && (!_wasStarving))
        {
            Camp.Say("Tienes hambre: no puedes correr, esquivar ni recuperar vida");
        }
        _wasStarving = starving;
        if (f is null)
        {
            bool idle = Game.Health.Fraction >= 1L && (draw == 0) && (heavy == 0) && stamina >= 1L && quiver < 0 && manaShown < 0L && DartString.IsEmpty(spellText);
            CombatView next2 = idle ? (CombatView)(null) : (CombatView)(new CombatView(stamina: stamina, exhausted: tiredOut, draw: draw, heavy: heavy, arrows: quiver, arrowName: arrowName, mana: manaShown, spell: spellText, spellReady: ready, hp: _q(Game.Health.Fraction, 40L)));
            if (!D.Eq(((CombatView)(object)Hud.Value), next2))
            {
                Hud.Value = next2;
            }
            return;
        }
        var b = f.FightValue;
        var mine = b.CreatureOf(_me);
        // Sin pistas de estado (§18.1): se lee en el cuerpo y en las barras.
        const string hint = "";
        // Montado: qué hace cada tecla y cuánto falta (§9.1).
        bool ridden = _riding && (mine is not null) && mine.Ridden;
        // Avisa una vez cuando la montura se cansa (§9.2).
        if (ridden)
        {
            double frac = mine.C.Hp / mine.C.MaxHp;
            if (MountGuard.Warn(frac, warned: _mountWarned))
            {
                _mountWarned = true;
                _say("Tu criatura está agotada", detail: "Bájate con E o aléjate un rato");
            }
            else if (frac > MountGuard.RearmAt)
            {
                _mountWarned = false;
            }
        }
        DartList<Technique> loadout = ridden ? mine.C.Loadout : new DartList<Technique>();
        DartList<(string Key, string Label, double Ready)> mountSlots = (!ridden) ? new DartList<(string Key, string Label, double Ready)>() : MountControls.Slots(rider: _riderRanged ? (Weapons.Of(_held).IsBow ? "arco" : "hechizo") : (_riderMelee ? (string)("tajo") : (string)(null)), basic: (MountMoves.TechniqueFor(MountMove.Basic, loadout) is { } t328_ ? t328_.Name : default(string)), second: (MountMoves.TechniqueFor(MountMove.Second, loadout) is { } t329_ ? t329_.Name : default(string)), charged: (MountMoves.TechniqueFor(MountMove.Charged, loadout) is { } t330_ ? t330_.Name : default(string)), basicLeft: System.Math.Ceiling((double)(mine.BasicCd * 10L)) / 10L, basicFull: MountMoves.BasicCooldown / mine.Rel, secondLeft: System.Math.Ceiling((double)(mine.SecondCd * 10L)) / 10L, secondFull: MountMoves.SecondCooldown, charge: _q(mine.Charge, 20L));
        var next = new CombatView(inFight: true, wild: D.Build(new DartList<CombatUnit>(), l331_ =>
        {
            foreach (var w in b.Wild)
            {
                l331_.Add(_unit(w));
            }
        }), mine: (mine is null) ? (CombatUnit)(null) : (CombatUnit)(_unit(mine)), charge: (mine is null) ? 0.0 : _q(mine.Charge, 20L), stamina: stamina, exhausted: tiredOut, draw: draw, heavy: heavy, arrows: quiver, arrowName: arrowName, hint: hint, duty: mine?.Duty ?? PalDuty.Alone, aiming: mine is not null && !ridden && _aimedFighter(f, OrderCone) is not null, log: new DartList<string>(), mana: manaShown, spell: spellText, spellReady: ready, hp: _q(Game.Health.Fraction, 40L), mount: mountSlots);
        if (!D.Eq(((CombatView)(object)Hud.Value), next))
        {
            Hud.Value = next;
        }
    }

    /// <summary>Desde fuera, un cartel sobre la zona (&lt; 40 u).</summary>
    public DartList<(Vector3 At, double Far, string Name)> _tags()
    {
        var me = _myPos;
        DartList<(Vector3 At, double Far, string Name)> @out = new DartList<(Vector3 At, double Far, string Name)>();
        foreach (var f in _fights.Values)
        {
            if (f.Finished || f.FightValue.Players.ContainsKey(_me))
            {
                continue;
            }
            double d = f.Zone.Center.DistanceTo(me);
            if (d > f.Zone.Radius + 40L)
            {
                continue;
            }
            long left = f.FightValue.Wild.Where((Fighter w) => !w.Tired).Length;
            @out.Add((At: f.Zone.Center + (f.Zone.Up * (FightZone.WallHeight + 2L)), Far: d, Name: $"Pelea · quedan {left}"));
        }
        return @out;
    }

    public static (Vector3, Vector3) _basis(Vector3 up)
    {
        var t = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (t.Length2 < 1e-6)
        {
            t = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        t.Normalize();
        return (t, D.Also(up.Cross(t), o332_ => { o332_.Normalize(); }));
    }
}

/// <summary>
/// Una pieza de práctica (`tutorial_combate.md` §2): los pies en [at],
/// de cara a [facing]; su saco cuenta los golpes como el muñeco (§18.5).
/// </summary>
public partial class Prop
{
    public readonly PropKind Kind;
    public readonly Vector3 At;
    public readonly Vector3 Facing;
    public readonly TrainingDummy Dummy = new TrainingDummy();
    public readonly ArmDummy Arm;

    public Prop(PropKind kind, Vector3 at, Vector3 facing)
    {
        this.Kind = kind;
        this.At = at;
        this.Facing = _flat(at, facing);
        this.Arm = (kind == PropKind.Arm) ? (ArmDummy)(new ArmDummy()) : (ArmDummy)(null);
    }

    public static Vector3 _flat(Vector3 at, Vector3 f)
    {
        var up = at.Normalized();
        var v = f - (up * f.Dot(up));
        return (v.Length2 < 1e-8) ? Vector3.Create(0.0, 0.0, 0.0) : v.Normalized();
    }

    /// <summary>Centro y radio para los golpes: el saco, o el disco de la diana.</summary>
    public Vector3 Center
    {
        get => At + (At.Normalized() * ((Kind == PropKind.Target) ? PropLook.TargetY : TrainingDummy.Center));
    }

    public double Radius
    {
        get => (Kind == PropKind.Target) ? PropLook.TargetRadius : TrainingDummy.Radius;
    }
}

/// <summary>Una luz breve del impacto de un hechizo (§18.31).</summary>
public partial class SpellLight
{
    public readonly Vector3 At;
    public readonly Vector3 Color;
    public readonly double Range;
    public readonly double Life;
    public double Age = 0.0;

    public SpellLight(Vector3 at, Vector3 color, double range, double life)
    {
        this.At = at;
        this.Color = color;
        this.Range = range;
        this.Life = life;
    }
}
