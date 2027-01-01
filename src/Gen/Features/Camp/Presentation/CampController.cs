// Traducido de features/camp/presentation/camp_controller.dart.
#nullable disable
namespace Worldloom.Features.Camp.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>Lo que se mira para actuar (§5.1).</summary>
public partial class Target
{
    public readonly TargetKind Kind;
    public readonly long Id;
    public readonly ResourceNode Node;
    public readonly global::Worldloom.Features.Resources.Domain.Felled Felled;
    public readonly LogRecord Log;
    public readonly DropRecord Drop;
    public readonly PlacedRecord Placed;
    public readonly Vector3 Point;
    public readonly double Radius;
    /// <summary>Altura del golpe sobre la base (la da el barrido de la hoja, §5.13).</summary>
    public double? HitHeight;
    /// <summary>
    /// Lo tocó la hoja del hacha (`recursos.md` §5.14): [point] es donde
    /// entró el filo, en la superficie; ahí se abre la muesca.
    /// </summary>
    public bool ByBlade = false;

    public struct CtorNode { }
    public Target(CtorNode _, ResourceNode node, Vector3 point, double radius)
    {
        this.Node = node;
        this.Point = point;
        this.Radius = radius;
        this.Kind = TargetKind.Node;
        this.Id = node.Id;
        this.Log = null;
        this.Drop = null;
        this.Placed = null;
        this.Felled = null;
    }

    public struct CtorStump { }
    public Target(CtorStump _, long id, global::Worldloom.Features.Resources.Domain.Felled felled, Vector3 point, double radius)
    {
        this.Id = id;
        this.Felled = felled;
        this.Point = point;
        this.Radius = radius;
        this.Kind = TargetKind.Stump;
        this.Node = null;
        this.Log = null;
        this.Drop = null;
        this.Placed = null;
    }

    public struct CtorLog { }
    public Target(CtorLog _, LogRecord log, Vector3 point, double radius)
    {
        this.Log = log;
        this.Point = point;
        this.Radius = radius;
        this.Kind = TargetKind.Log;
        this.Id = log.Id;
        this.Node = null;
        this.Drop = null;
        this.Placed = null;
        this.Felled = null;
    }

    public struct CtorDrop { }
    public Target(CtorDrop _, DropRecord drop, Vector3 point, double radius)
    {
        this.Drop = drop;
        this.Point = point;
        this.Radius = radius;
        this.Kind = TargetKind.Drop;
        this.Id = drop.Id;
        this.Node = null;
        this.Log = null;
        this.Placed = null;
        this.Felled = null;
    }

    public struct CtorPlaced { }
    public Target(CtorPlaced _, PlacedRecord placed, Vector3 point, double radius)
    {
        this.Placed = placed;
        this.Point = point;
        this.Radius = radius;
        this.Kind = TargetKind.Placed;
        this.Id = placed.Id;
        this.Node = null;
        this.Log = null;
        this.Drop = null;
        this.Felled = null;
    }

    public bool Same(Target o)
    {
        return (o is not null) && (o.Kind == Kind) && (o.Id == Id);
    }
}

public sealed partial class TargetKind : DartEnum
{
    public static readonly TargetKind Node = new("node", 0);
    public static readonly TargetKind Stump = new("stump", 1);
    public static readonly TargetKind Log = new("log", 2);
    public static readonly TargetKind Drop = new("drop", 3);
    public static readonly TargetKind Placed = new("placed", 4);

    public static readonly DartList<TargetKind> Values = DartList<TargetKind>.Unmodifiable(new TargetKind[] { Node, Stump, Log, Drop, Placed });

    private TargetKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// El suelo para los troncos: el terreno y las formas de choque de la
/// escenografía (las de lo talado ya no están).
/// </summary>
public partial class Ground : LogGround
{
    public readonly PlanetFlightWorld World;

    public Ground(PlanetFlightWorld world)
    {
        this.World = world;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return World.SurfaceRadius(d);
    }

    /// <summary>
    /// Solo lo bajo (troncos de pie, rocas): las formas de las copas son
    /// más anchas que lo que se ve y un tronco quedaba apoyado en el aire
    /// (`recursos.md` §5.10).
    /// </summary>
    public Vector3 ObstaclePush(Vector3 p, double r)
    {
        double len = p.Length;
        if (len < 1e-6)
        {
            return null;
        }
        double above = len - World.SurfaceRadius(p / len);
        if (above > FallingLog.ObstacleHeight)
        {
            return null;
        }
        // Solo lo fijo: los troncos no chocan entre sí ni consigo mismos
        // (`movablePush`, §5.15).
        return World.Obstacles.Push(p, r);
    }
}

/// <summary>
/// Lo talado, para la escenografía (`scenery_v2.md` §8): 1 entero, 0 no
/// se dibuja (el tocón lo pinta la fase 3), entre 0 y 1 rebrotando.
/// </summary>
public partial class Presence : SceneryPresence
{
    public readonly CampController Camp;

    public Presence(CampController camp)
    {
        this.Camp = camp;
    }

    public long Revision
    {
        get => Camp._presenceRev;
    }

    public double ScaleOf(long id)
    {
        var p = Camp._world.PresenceOf(id, Camp._age);
        return ((double)(p.Show switch
        {
            var c1_ when c1_ == NodeShow.Present => 1.0,
            var c2_ when c2_ == NodeShow.Growing => p.Growth,
            var c3_ when (c3_ == NodeShow.Stump || c3_ == NodeShow.Gone) => 0.0,
        }));
    }
}

/// <summary>
/// La fruta de las matas de bayas, para la escenografía (`recursos.md`
/// §5.7.1): 0 sacudida, 1 puesta, con fundido entre medio.
/// </summary>
public partial class BerryPresence : SceneryPresence
{
    public readonly CampController Camp;

    public BerryPresence(CampController camp)
    {
        this.Camp = camp;
    }

    public long Revision
    {
        get => Camp._berryRev;
    }

    public double ScaleOf(long id)
    {
        return Camp._world.BerriesShown(id, Camp._age);
    }
}

/// <summary>
/// La fase 3 en el juego (`recursos.md`): inventario, barra, recoger,
/// talar, troncos, fogatas, lechos, antorcha, noche, dormir y reaparecer.
/// Se engancha al juego como el loop de plumas (`onCampFrame`).
/// </summary>
public partial class CampController : InventoryUiModel
{
    /// <summary>El de la partida que se ve (para `--foto-tala`, `recursos.md` §5.11).</summary>
    public static CampController Live;
    public static readonly DayCycle _cycle = new DayCycle();
    public const double SlotHintSeconds = 2.2;
    /// <summary>Los textos (español; inglés cuando haya idioma, slang).</summary>
    public static readonly FireRecallText RecallText = new FireRecallText("es");
    /// <summary>A esta distancia (u) de una fogata cuenta como usada.</summary>
    public const double UsedReach = 2.5;
    public const double _recallFadeOut = 0.8;
    // Golpe (§5.2): anticipación, golpe a 0,33 s, rebote.
    public const double _swingTime = 0.65;
    // Golpe (§5.2): anticipación, golpe a 0,33 s, rebote.
    public const double _impactAt = 0.33;
    /// <summary>El radio del cuerpo del viajero a pie (`FlightTuning.bodyRadius`).</summary>
    public const double _bodyRadius = 0.15;
    // ── Qué hay cerca ──────────────────────────────────────────────────
    public const double _showRadius = 25.0;
    /// <summary>Lo que se agranda el tronco para el cono (§5.10).</summary>
    public const double _trunkConeExtra = 0.12;
    /// <summary>
    /// Para las fotos (`--foto-filo`): cuántos s se queda quieto el tajo
    /// en el cuadro en que el filo toca (0: nada).
    /// </summary>
    public static double PhotoHoldOnHit = 0.0;
    /// <summary>Dónde tocó el filo en el último tajo que conectó (para las fotos).</summary>
    public static Vector3 LastFiloHit;
    /// <summary>
    /// El filo del hacha (`ResourceMeshes.axe`: el borde de la cabeza, en
    /// la malla de la mano) y su medio grosor (u).
    /// </summary>
    public static readonly Vector3 _filoTop = Vector3.Create(0.035, -0.05, 0.0);
    /// <summary>
    /// El filo del hacha (`ResourceMeshes.axe`: el borde de la cabeza, en
    /// la malla de la mano) y su medio grosor (u).
    /// </summary>
    public static readonly Vector3 _filoBottom = Vector3.Create(0.035, -0.094, 0.0);
    public const double _filoEdge = 0.02;
    /// <summary>Registro de los tajos que conectan (§5.13): lo engancha una prueba.</summary>
    public static System.Action<string> HitLog;
    /// <summary>
    /// Modo de fotos (`--foto-cielo`): pide la antorcha prendida (si hay
    /// una) o apagada; null: lo decide el jugador.
    /// </summary>
    public static bool? PhotoTorch;
    /// <summary>
    /// `WL_LUZ_VIEJA=1`: las luces de antes (4, sin plantas, enjambres ni
    /// criaturas), para comparar fotos y FPS con el mismo exe.
    /// </summary>
    public static readonly bool LegacyLights = DartPlatform.Environment["WL_LUZ_VIEJA"] == "1";
    public readonly WorldGame Game;
    public readonly CoopController Coop;
    public readonly CampStore _store;
    // ── Estado del jugador ─────────────────────────────────────────────
    public global::Worldloom.Features.Inventory.Domain.Inventory Inventory { get; set; } = new global::Worldloom.Features.Inventory.Domain.Inventory(size: TestMode.On ? TestKit.BagSize : 40L);
    /// <summary>Avisos de botín abajo a la izquierda (`recursos.md` §8.2).</summary>
    public readonly global::Worldloom.Features.Inventory.Domain.LootFeed LootFeed = new global::Worldloom.Features.Inventory.Domain.LootFeed();
    /// <summary>
    /// Sube cuando hay que redibujar los avisos de botín (cada cuadro
    /// mientras haya alguno).
    /// </summary>
    public readonly ValueNotifier<long> LootFrame = new ValueNotifier<long>(0L);
    public readonly Crafting _crafting = new Crafting();
    public ValueNotifier<long> Revision { get; set; } = new ValueNotifier<long>(0L);
    public ValueNotifier<long> Selected { get; set; } = new ValueNotifier<long>(0L);
    public ValueNotifier<bool> Open { get; set; } = new ValueNotifier<bool>(false);
    public ValueNotifier<string> Prompt { get; set; } = new ValueNotifier<string>(null);
    public ValueNotifier<DartList<string>> Toasts { get; set; } = new ValueNotifier<DartList<string>>(new DartList<string>());
    /// <summary>
    /// Las manos de la vista no se ven (pantalla de inicio, vista de obra
    /// con la cámara libre): bajan y se esconden con su fundido.
    /// </summary>
    public System.Func<bool> HideHands = () => false;
    /// <summary>
    /// Qué llevas y qué hace, sobre la barra, un momento al elegir la
    /// casilla (§8.2): nunca en el centro ni volando.
    /// </summary>
    public ValueNotifier<string> SlotHint { get; set; } = new ValueNotifier<string>(null);
    public double _slotHintUntil = 0.0;
    /// <summary>Montado con comida en la mano, a quién va con el clic (null: a nadie).</summary>
    public System.Func<string> MountFood;
    public ValueNotifier<bool> HudVisible { get; set; } = new ValueNotifier<bool>(true);
    public ValueNotifier<bool> BarDimmed { get; set; } = new ValueNotifier<bool>(false);
    /// <summary>0..1: negro al dormir (§9.3).</summary>
    public readonly ValueNotifier<double> SleepFade = new ValueNotifier<double>(0.0);
    /// <summary>El cartel de la habilidad en el HUD (zona E), o null.</summary>
    public readonly ValueNotifier<string> RecallHint = new ValueNotifier<string>(null);
    public readonly FireRecall _recall = new FireRecall();
    /// <summary>Las fogatas usadas (a menos de [usedReach] u), la última manda.</summary>
    public RespawnBook _usedFires = new RespawnBook();
    /// <summary>Adónde lleva [game.respawn] al llegar (null: lo de siempre).</summary>
    public (Vector3, Vector3)? _recallTo;
    /// <summary>
    /// Al llegar sin fogata usada: el punto de inicio (ni fogata fijada ni
    /// lecho).
    /// </summary>
    public bool _recallStart = false;
    /// <summary>El velo al llegar (s desde que llegó; -1 sin velo).</summary>
    public double _recallFadeT = -1.0;
    public double _usedAt = 0.0;
    public bool _playerDirty = false;
    public double _playerSaveAt = 0.0;
    // ── Mundo ──────────────────────────────────────────────────────────
    public WorldChanges _world = new WorldChanges();
    private WorldAuthority _authorityLate;
    private bool _authorityLateSet;
    public WorldAuthority _authority
    {
        get
        {
            if (!_authorityLateSet) { _authorityLate = new WorldAuthority(_world, floor: _floorOf); _authorityLateSet = true; }
            return _authorityLate;
        }
        set { _authorityLate = value; _authorityLateSet = true; }
    }
    public long? _seed;
    public SmallNodeField _field;
    /// <summary>Nenúfares (`water.md` §13).</summary>
    public LilyPadLayer _lilies;
    /// <summary>
    /// Las operaciones del pico, con las esferas de las cuevas
    /// (`picar.md` §13): de ahí salen los hongos de cueva
    /// (`scenery_v2.md` §21.4). Lo pone quien arma la página.
    /// </summary>
    public System.Func<DigOps> CaveOps;
    public long _caveOpsVersion = -1;
    public DartList<ResourceNode> _caveGlow = new DartList<ResourceNode>();
    /// <summary>
    /// Los hongos de las cuevas de ruido (`cuevas_v2.md` §7): los pone el
    /// pico con las secciones que tiene cargadas; [noiseGlowVersion] cambia
    /// cuando cambian.
    /// </summary>
    public DartList<ResourceNode> NoiseGlow = new DartList<ResourceNode>();
    public long NoiseGlowVersion = 0;
    public long _noiseGlowSeen = -1;
    /// <summary>
    /// Cuánto tardó el último armado de las plantas de cueva (µs) y cuántas
    /// veces corrió (la foto de la cueva lo anota, `picar.md` §5).
    /// </summary>
    public long LastCaveGlowUs = 0;
    /// <summary>
    /// Cuánto tardó el último armado de las plantas de cueva (µs) y cuántas
    /// veces corrió (la foto de la cueva lo anota, `picar.md` §5).
    /// </summary>
    public long CaveGlowCount = 0;
    public SceneryTreeSource _treesV2;
    /// <summary>
    /// Para la escenografía: sube con cada cambio del mundo y, mientras
    /// algo rebrota, cada 5 s.
    /// </summary>
    public long _presenceRev = 0;
    public long _presenceWorldRev = -1;
    public double _presenceTickAt = 0.0;
    private Presence _presenceLate;
    private bool _presenceLateSet;
    public Presence _presence
    {
        get
        {
            if (!_presenceLateSet) { _presenceLate = new Presence(this); _presenceLateSet = true; }
            return _presenceLate;
        }
        set { _presenceLate = value; _presenceLateSet = true; }
    }
    private BerryPresence _berryPresenceLate;
    private bool _berryPresenceLateSet;
    public BerryPresence _berryPresence
    {
        get
        {
            if (!_berryPresenceLateSet) { _berryPresenceLate = new BerryPresence(this); _berryPresenceLateSet = true; }
            return _berryPresenceLate;
        }
        set { _berryPresenceLate = value; _berryPresenceLateSet = true; }
    }
    /// <summary>Sube cuando la fruta de alguna mata cambia (§5.7.1).</summary>
    public long _berryRev = 0;
    public long _berryWorldRev = -1;
    public bool _berryWasFading = false;
    public double _berryTickAt = -1e9;
    public global::Worldloom.Features.Camp.Presentation.CampView _view;
    public RespawnBook _respawn = new RespawnBook();
    /// <summary>
    /// Reloj del mundo para tala y rebrote (s): se guarda con los cambios y
    /// no vuelve a 0 al abrir el juego (el del cielo sí).
    /// </summary>
    public double _age = 0.0;
    public bool _worldDirty = false;
    public double _worldSaveAt = 0.0;
    public double _ageSentAt = 0.0;
    /// <summary>Invitado: ya llegó el estado del anfitrión.</summary>
    public bool _gotWorld = false;
    public object _sessionSeen;
    public double _clock = 0.0;
    /// <summary>Cada cuánto salta polvo deslizando (`flight.md` «Deslizarse con C»).</summary>
    public double _slideDust = 0.0;
    public readonly DartList<(string, double)> _toastList = new DartList<(string, double)>();
    // ── Cuadro a cuadro ────────────────────────────────────────────────
    public readonly Vector3 _pos = new Vector3(default(Vector3.CtorZero));
    /// <summary>El cuerpo desde donde llegan las manos: montado, la silla (`recursos.md` §5.21).</summary>
    readonly Vector3 _hands0 = new Vector3(default(Vector3.CtorZero));
    public Vector3 _up = Vector3.Create(0.0, 1.0, 0.0);
    public readonly Vector3 _fwd = Vector3.Create(1.0, 0.0, 0.0);
    /// <summary>Apuntar se recalcula a 20 Hz (presupuesto de lógica, §11).</summary>
    public double _pickT = 0.0;
    public readonly DartMap<long, Vector3> _pull = new DartMap<long, Vector3>();
    public bool _onFoot = false;
    public bool _grounded = false;
    public double _night = 0.0;
    public Vector3 _scanAt;
    public long _scanWorldRev = -1;
    public long _scanFieldRev = -1;
    public long _scanTreeRev = -1;
    public double _scanClock = -1.0;
    public readonly DartMap<long, ResourceNode> _small = new DartMap<long, ResourceNode>();
    public readonly DartMap<long, ResourceNode> _trees = new DartMap<long, ResourceNode>();
    /// <summary>Cuánto del radio del árbol [id] se ve abajo y en la punta de su tronco (las flechas).</summary>
    public (double Foot, double Top) TrunkShape(long id) => _trees[id] is { } n ? LogShape.Of(n.Species) : (0.85, 0.6);
    /// <summary>
    /// Lo mismo en rejillas de 4 u (y los tocones cercanos), para que la E
    /// mire solo lo que está cerca (§5.1). Se arman en `_scan`.
    /// </summary>
    public readonly PointGrid<ResourceNode> _smallGrid = new PointGrid<ResourceNode>(4.0);
    /// <summary>
    /// Lo mismo en rejillas de 4 u (y los tocones cercanos), para que la E
    /// mire solo lo que está cerca (§5.1). Se arman en `_scan`.
    /// </summary>
    public readonly PointGrid<ResourceNode> _treeGrid = new PointGrid<ResourceNode>(4.0);
    public readonly DartList<long> _nearStumps = new DartList<long>();
    public Target _target;
    /// <summary>Golpes de pico a piedras del mundo (para las pruebas de fotos).</summary>
    public long RockHits = 0;
    public double _swingT = -1.0;
    public bool _swingHit = false;
    /// <summary>
    /// El tajo pegó en algo (rebota) o siguió de largo (§5.1 de
    /// `primera_persona.md`).
    /// </summary>
    public bool _swingLanded = false;
    public readonly ChopPose _chop = new ChopPose();
    /// <summary>
    /// El tajo avanza a paso fijo (`recursos.md` §5.14, nunca por cuadro):
    /// la hoja se barre de un paso al siguiente.
    /// </summary>
    public readonly CombatStep _swingStep = new CombatStep();
    /// <summary>Cuándo tocó la hoja (s del tajo): ahí se queda y rebota.</summary>
    public double _swingHitAt = ChopSwing.ImpactAt;
    /// <summary>
    /// La altura de la hoja sobre los pies, fijada al empezar el tajo por la
    /// mira (§5.13): la usan la hoja y el brazo en 3.ª persona.
    /// </summary>
    public double _bladeHeight = TravelerBody.ChopHeight;
    /// <summary>Las manos a la vista en 1.ª persona (`primera_persona.md` §4).</summary>
    public HandView _hands;
    /// <summary>
    /// La pose del arma para la mano de la vista (`combate.md` §4.6): la pone
    /// el combate cada cuadro; las herramientas usan su propio tajo.
    /// </summary>
    public global::Worldloom.Features.Combat.Domain.WeaponPose WeaponPose = global::Worldloom.Features.Combat.Domain.WeaponPose.Rest;
    /// <summary>El arma en el cuerpo en 3.ª persona (`combate.md` §17.9).</summary>
    public BodyWeapon _bodyWeapon;
    /// <summary>El balde colgado del asa (`combate.md` §18.28).</summary>
    private HeldBucket _bucketLate;
    private bool _bucketLateSet;
    public HeldBucket _bucket
    {
        get
        {
            if (!_bucketLateSet) { _bucketLate = new HeldBucket((string id) => (_view is { } t4_ ? t4_.BodyItem(id) : default(Node))); _bucketLateSet = true; }
            return _bucketLate;
        }
        set { _bucketLate = value; _bucketLateSet = true; }
    }
    /// <summary>Bayas o pez en la mano del cuerpo (`primera_persona.md` §12.2).</summary>
    private HeldFood _foodLate;
    private bool _foodLateSet;
    public HeldFood _food
    {
        get
        {
            if (!_foodLateSet) { _foodLate = new HeldFood((string id) => (_view is { } t5_ ? t5_.BodyItem(id) : default(Node))); _foodLateSet = true; }
            return _foodLate;
        }
        set { _foodLate = value; _foodLateSet = true; }
    }
    /// <summary>
    /// La mano de hechizos (`combate.md` §17.4): el color del hechizo
    /// elegido y si la Barrera está arriba. Los pone el combate.
    /// </summary>
    public Vector3 SpellColor = Vector3.Create(0.7, 0.8, 1.0);
    public bool SpellBarrier = false;
    public double _handGait = 0.0;
    public Target _swingTarget;
    // Agacharse a recoger.
    public double _crouchT = -1.0;
    double _eatT = -1.0;
    int _eatBites;
    string _eatId;
    System.Action _eatDone;

    /// <summary>
    /// Come lo de la mano (`primera_persona.md` §13): [done] gasta y llena al
    /// tragar. Si cambia de objeto antes, no pasó nada.
    /// </summary>
    public void StartEating(string id, System.Action done)
    {
        if (_eatT >= 0) return;
        (_eatT, _eatBites, _eatId, _eatDone) = (0.0, 0, id, done);
    }

    public bool Eating => _eatT >= 0;

    void _stepEating(double dt)
    {
        if (_eatT < 0) return;
        _eatT += dt;
        // Al tragar el último ya no queda nada en la mano: eso no es cambiar.
        if (_eatT >= EatGesture.Duration || _sleepT >= 0 || (_eatDone is not null && _inHand?.Id != _eatId))
        {
            (_eatT, _eatDone) = (-1.0, null);
            return;
        }
        for (; _eatBites < EatGesture.Taken(_eatT); _eatBites++)
        {
            var pitch = 0.92 + 0.08 * _eatBites;
            MusicController.PlaySfx(new SfxEvent(SfxKind.Bite, gain: 0.9, pitch: pitch, bright: 1));
            foreach (var chew in new[] { 0.15, 0.27 }) MusicController.PlaySfx(new SfxEvent(SfxKind.Bite, gain: 0.4, pitch: pitch * 0.7, bright: 0.2, delay: chew));
            // Migas del color de lo que come, desde la boca.
            var first = Game.FirstPersonAmount > 0.5;
            var mouth = first ? Game.CameraPosition + Game.CameraLook * 0.2 - _up * 0.07 : _pos + _up * (TravelerBody.ChestAboveCenter + 0.09) + _fwd * 0.07;
            _view.Particles.Chips(mouth, _fwd, _up, color: _crumbs(_eatId), count: 5L, speed: 0.22, size: 0.45);
            if (_eatBites + 1 == EatGesture.Bites && _eatDone is { } done)
            {
                _eatDone = null;
                done();
            }
        }
    }

    /// <summary>Lo de [id] suelto, para dárselo a una criatura (`criaturas.md` §17.10.8).</summary>
    public Node LooseFood(string id) => _view?.BodyItem(id)?.Mesh is { } mesh ? new Node(name: $"bocado-{id}", mesh: mesh) { ShadowCastingMode = ShadowCastingMode.Off } : null;

    /// <summary>Un mordisco de una criatura en [mouth]: migas y ruido.</summary>
    public void CreatureBite(Vector3 mouth, Vector3 fwd, string id, int bite)
    {
        MusicController.PlaySfx(new SfxEvent(SfxKind.Bite, gain: 0.9, pitch: 0.78 + 0.06 * bite, bright: 0.8));
        MusicController.PlaySfx(new SfxEvent(SfxKind.Bite, gain: 0.4, pitch: 0.6, bright: 0.2, delay: 0.17));
        if (id is not null) _view?.Particles.Chips(mouth, fwd, _up, color: _crumbs(id), count: 7L, speed: 0.35, size: 0.8);
    }

    readonly System.Collections.Generic.Dictionary<string, Vector3> _crumbColors = [];
    /// <summary>El color medio de la malla del objeto.</summary>
    Vector3 _crumbs(string id)
    {
        if (!_crumbColors.TryGetValue(id, out var c)) _crumbColors[id] = c = (ResourceMeshes.Held(id) ?? ResourceMeshes.Item(id)).MeanColor();
        return c;
    }
    // Mantener E.
    public Target _holdTarget;
    public double _holdT = -1.0;
    public bool _holdDone = false;
    // Sentado junto al fuego / acostado.
    public long? _sittingAt;
    // Sentado junto al fuego / acostado.
    public long? _lyingOn;
    public readonly SleepVote _votes = new SleepVote();
    public double _sleepT = -1.0;
    public double _sleepTo = 0.0;
    // Antorcha.
    public bool _torchOn = false;
    /// <summary>Ya se avisó qué hace la antorcha (la primera vez que la tienes, §7.3).</summary>
    public bool _torchTipShown = false;
    // Colocar.
    public double _placeYaw = 0.0;
    public Vector3 _ghostAt;
    public bool _ghostOk = false;
    // Troncos que caen (física a paso fijo, §5.4).
    public readonly DartMap<long, FallingLog> _sims = new DartMap<long, FallingLog>();
    /// <summary>El sacudón de cada tronco golpeado: cuándo y hacia dónde (§5.17.1).</summary>
    public readonly DartMap<long, (double At, Vector3 Dir)> _logJolt = new DartMap<long, (double At, Vector3 Dir)>();
    /// <summary>Los árboles en pie que tiemblan por un golpe (§5.18.3).</summary>
    public readonly DartMap<long, (double At, Vector3 Dir)> _treeJolt = new DartMap<long, (double At, Vector3 Dir)>();
    public double _logAcc = 0.0;
    /// <summary>
    /// Los troncos que empujó el viajero (§5.15): al quedar quietos, quien
    /// los empujó manda la pose nueva.
    /// </summary>
    public readonly DartSet<long> _pushedLogs = new DartSet<long>();
    private System.Func<Vector3, double, Vector3> _logPushFnLate;
    private bool _logPushFnLateSet;
    public System.Func<Vector3, double, Vector3> _logPushFn
    {
        get
        {
            if (!_logPushFnLateSet) { _logPushFnLate = _logPush; _logPushFnLateSet = true; }
            return _logPushFnLate;
        }
        set { _logPushFnLate = value; _logPushFnLateSet = true; }
    }
    public readonly DartSet<long> _logSent = new DartSet<long>();
    // Sueltos que vuelan hacia el jugador.
    public readonly DartMap<long, double> _asked = new DartMap<long, double>();
    /// <summary>
    /// De dónde salió lo que pediste tomar (para que vuele a la mano,
    /// `recursos.md` §5.9): `n&lt;id&gt;` nodos, `i&lt;id&gt;` objetos sueltos.
    /// </summary>
    public readonly DartMap<string, Vector3> _pickFrom = new DartMap<string, Vector3>();
    /// <summary>
    /// Lo recogido llegó a la mano (`recursos.md` §5.9): el enganche del
    /// sonido «en la mano» (lo pone la música; el de entrar a la mochila
    /// sigue en [receive]).
    /// </summary>
    public System.Action<string> OnPickupInHand;
    public readonly Vector3 _pickupChest = new Vector3(default(Vector3.CtorZero));
    public double _expireAt = 0.0;
    public double _pruneAt = 0.0;
    /// <summary>`--prueba`: ya se puso la fogata de al lado.</summary>
    public bool _testFireDone = false;
    /// <summary>Si este mundo es del jugador (`coop.md` §9).</summary>
    public WorldOwner _owner;
    // ── Partes del mundo de otros (flechas clavadas, fuego; `coop.md`) ──
    public readonly DartMap<string, (System.Func<object>, System.Action<object>)> _extras = new DartMap<string, (System.Func<object>, System.Action<object>)>();
    public DartMap<string, object> _extraData = new DartMap<string, object>();
    /// <summary>El gancho del roce de hierbas que puso este campamento.</summary>
    public System.Func<Vector3, double, bool> _tallPlantsNear;
    /// <summary>Los árboles del mundo y los plantados (§5.16).</summary>
    public MergedNodeSource _treeSources;
    public long _scanPlantRev = 0;
    public PlantedTreesView _planted;
    /// <summary>
    /// Los demás sistemas que ofrecen objetivos para la E: muebles,
    /// aldeanos, la compañera y el ave. Los registra la página del mundo.
    /// </summary>
    public readonly DartList<System.Func<IEnumerable<InteractOffer>>> OfferSources = new DartList<System.Func<IEnumerable<InteractOffer>>>();
    /// <summary>El objetivo de ahora (con contorno) y si está a su alcance.</summary>
    public InteractOffer _focus;
    /// <summary>Si [_pick] ofrece lo propio (recoger, sentarse…): no nadando.</summary>
    public bool _pickOwn = true;
    public bool _focusInReach = false;
    /// <summary>El brillo de borde del objetivo.</summary>
    public TargetOutline _outline;
    /// <summary>Lo que agarra la izquierda, en el mundo (o null).</summary>
    public System.Func<Vector3> HandGrip;
    /// <summary>Las manos están en otra cosa (la espadilla de una balsa).</summary>
    public System.Func<bool> HandsBusy;
    /// <summary>
    /// Herramientas de otros sistemas que se blanden con el mismo tajo que
    /// el hacha (el pico, `picar.md` §6): id del objeto → herramienta.
    /// </summary>
    public readonly DartMap<string, SwingTool> SwingTools = new DartMap<string, SwingTool>();
    public double _swingHold = 0.0;
    /// <summary>Lo que tocó el último tajo, para medir el filo dibujado (§5.18).</summary>
    public (Vector3 A, Vector3 B, double Radius)? _hitWood;
    /// <summary>
    /// El torso del modelo antes del giro del tajo (lo guarda la pose de
    /// cada cuadro; al empezar el tajo, el de ahora).
    /// </summary>
    public Quaternion _torsoBase;
    public readonly ChopPose _filoPose = new ChopPose();
    /// <summary>El paso corto hacia el tronco de este tajo (u, todo; null: ninguno).</summary>
    public Vector3 _stepIn;
    /// <summary>Dónde estaba el blanco en la vista al empezar a guiar el tajo.</summary>
    public Vector3 _aimFrom;
    public readonly ChopPose _aimPose = new ChopPose();
    /// <summary>La corteza a la que va este tajo, fija desde que termina la carga.</summary>
    public Vector3 _swingBark;
    public double _sleepDelta = 0.0;
    // ── Herramientas, brazos y antorcha ────────────────────────────────
    public Vector3 _torchFlameAt;
    public long _cutSeen = -1;
    public double _torchGait = 0.0;
    public double _torchSway = 0.0;
    /// <summary>
    /// Luces de verdad de la antorcha y las fogatas (§9.2): hasta 4, las de
    /// mayor intensidad / distancia² a la cámara, con fundido.
    /// </summary>
    public readonly LocalLightPicker _lightPicker = new LocalLightPicker();
    /// <summary>
    /// Otras luces breves que piden su lugar entre las 4 (la del impacto de
    /// un hechizo, `combate.md` §18.31): se llaman cada cuadro.
    /// </summary>
    public readonly DartList<System.Action<LocalLightPicker>> LightHooks = new DartList<System.Action<LocalLightPicker>>();
    /// <summary>
    /// Lo que ya se dijo arriba: no se repite mientras sigas en lo mismo
    /// (`ui.md` §12, punto 4).
    /// </summary>
    public readonly NoticeLog _said = new NoticeLog();
    /// <summary>
    /// Mesa de trabajo a menos de 2 u de [at] (la pone la fase 9,
    /// `construccion.md` §4).
    /// </summary>
    public System.Func<Vector3, bool> WorkbenchNear;
    /// <summary>
    /// Si no se puede poner nada en [at] (sobre un titán: lo puesto no
    /// viaja con él, `colosales.md` §11.3; ahí se construye con el martillo).
    /// </summary>
    public System.Func<Vector3, bool> PlaceBlocked;
    /// <summary>Cada cuadro, después de lo de la fase 3.</summary>
    public readonly DartList<System.Action<double>> FrameHooks = new DartList<System.Action<double>>();
    /// <summary>
    /// El nombre de cada gancho en las partes de `--medir` (los que no lo
    /// tienen salen como «recursos:otros»).
    /// </summary>
    public readonly DartMap<System.Action<double>, string> FrameHookNames = new DartMap<System.Action<double>, string>();
    /// <summary>Clic: true si la fase 8 lo usó (caña, platos, dar de comer).</summary>
    public System.Func<ItemStack, bool> OnUse;
    /// <summary>Soltar el clic (cargar el lance).</summary>
    public System.Action OnUseUp;
    /// <summary>Clic derecho: true si lo usó (recoger la línea).</summary>
    public System.Func<bool> OnCancel;
    /// <summary>
    /// Golpe del hacha en [at]: true si pegó a un animal (antes que a los
    /// árboles).
    /// </summary>
    public System.Func<Vector3, bool> OnSwingImpact;
    /// <summary>E corto sobre una pieza que no es fogata ni lecho (la trampa).</summary>
    public System.Action<PlacedRecord> OnPlacedTap;
    /// <summary>E antes que todo lo demás (agarrar un pez buceando).</summary>
    public System.Func<bool> OnInteractFirst;
    /// <summary>Rueda antes que la barra (girar la brocheta, revolver la olla).</summary>
    public System.Func<double, bool> OnWheelFirst;
    /// <summary>
    /// El aviso de otro sistema que manda sobre el de aquí (la cocina en
    /// la fogata, `pesca_y_cocina.md` §6): null, el de siempre.
    /// </summary>
    public System.Func<string> PromptFirst;
    /// <summary>Halo para ver de noche (un plato).</summary>
    public bool NightSight = false;
    /// <summary>Lo pone el mundo: el equipo es del combate.</summary>
    public System.Func<(string Armor, string Trinket)> WornGear;

    public CampController(WorldGame game, CoopController coop, CampStore store = null)
    {
        this.Game = game;
        this.Coop = coop;
        this._store = store ?? new CampStore();
        Live = this;
        // Lo que crece al jugar (`rendimiento.md` §9).
        MemLog.Size("troncos", () => _world.Logs.Length);
        MemLog.Size("golpesArbol", () => _world.Hits.Length);
        MemLog.Size("talados", () => _world.Felled.Length);
        MemLog.Size("bayas", () => _world.Berries.Length);
        MemLog.Size("plantados", () => _world.Planted.Length);
        var o6_ = Game;
        o6_.OnCampFrame = _frame;
        o6_.SpawnSpot = _spawnSpot;
        _owner = new WorldOwner(Coop.Gate, () =>
        {
            if (_seed is not null)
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
        if (TestMode.On)
        {
            _loadTestKit();
        }
        // Lo que ya está en la mochila (partida guardada, kit de prueba)
        // enseña sus recetas: una partida con arco y sin la receta de la
        // flecha la aprende al cargar (dueño, 2026-12-13).
        foreach (var r in _crafting.LearnFromInventory(Inventory))
        {
            _playerDirty = true;
        }
        // Todo lo que entra a la mochila avisa abajo a la izquierda (§8.2) y
        // enseña sus recetas, venga de donde venga (recoger, fabricar,
        // comprar, pescar, el kit...): antes solo [receive] y [craft].
        Inventory.OnGained = (string id, long n) =>
        {
            LootFeed.Add(id, n, Inventory.Count(id), _clock);
            foreach (var r in _crafting.LearnFrom(id))
            {
                News.Learn(r.Result, _clock);
                _playerDirty = true;
            }
            if ((id == Items.Antorcha) && (!_torchTipShown))
            {
                _torchTipShown = true;
                _playerDirty = true;
            }
        };
        D.Unawaited(IconAtlas.Load());
    }

    /// <summary>El reloj de los avisos de botín.</summary>
    public double LootClock
    {
        get => _clock;
    }

    /// <summary>
    /// El suelo real para que ningún suelto nazca enterrado (`recursos.md`
    /// §6.1).
    /// </summary>
    public double _floorOf(Vector3 d)
    {
        return Game.FlightWorld.FloorRadius(d);
    }

    /// <summary>
    /// Apuntas a un árbol, un tocón, un tronco caído o una piedra: el clic
    /// con hacha o pico es talar o picar, no un tajo de pelea (`recursos.md`
    /// §5.11–5.12: el arco blanco del tajo tapaba la vista de cerca).
    /// </summary>
    public bool AimsAtWood
    {
        get
        {
            // También si la hoja alcanza madera aunque no salga el aviso (§5.13).
            var t = _target ?? (_onFoot ? (Target)(_sweep(quiet: true)) : (Target)(null));
            if (t is null)
            {
                return false;
            }
            return ((bool)(t.Kind switch
            {
                var c8_ when (c8_ == TargetKind.Stump || c8_ == TargetKind.Log) => true,
                var c9_ when c9_ == TargetKind.Node => ((t.Node is { } t10_ ? t10_.Kind : default(NodeKind)) == NodeKind.Tree) || ((t.Node is { } t11_ ? t11_.Kind : default(NodeKind)) == NodeKind.Rock),
                _ => false,
            }));
        }
    }

    /// <summary>
    /// Apuntas a una piedra del mundo: la pista del pico es la de picarla,
    /// no la del suelo (§5.12).
    /// </summary>
    public bool AimsAtRock
    {
        get => (_target is { } t14_ && t14_.Node is { } t13_ ? t13_.Kind : default(NodeKind)) == NodeKind.Rock;
    }

    /// <summary>A qué apunta la mano, para el registro de las pruebas de fotos.</summary>
    public string AimReport(long nodeId)
    {
        var n = _trees[nodeId];
        var eye = Game.CameraPosition;
        return ($"suelo={D.S(_grounded)} pie={D.S(_onFoot)} foco={D.S((_focus is { } t15_ ? t15_.Name : default(string)))} " + $"objetivo={D.S((_target is { } t16_ ? t16_.Kind.EnumName : default(string)))}/{D.S((_target is { } t18_ && t18_.Node is { } t17_ ? t17_.Kind.EnumName : default(string)))} " + $"nodo={((n is null) ? "no cargado" : $"{n.Kind.EnumName} a {D.ToStringAsFixed(n.Base.DistanceTo(_pos), 2L)} u")} " + $"ojo={((n is null) ? "-" : D.ToStringAsFixed(eye.DistanceTo(n.Base), 2L))} " + $"presencia={_world.PresenceOf(nodeId, _age).Show.EnumName} " + $"golpes={RockHits} daño={D.S((_world.Chipped[nodeId] is { } t19_ ? ((double?)t19_.Damage) : default(double?)))}");
    }

    /// <summary>El pico en la mano (la herramienta de arriba abajo, `picar.md` §7).</summary>
    public bool _pickInHand
    {
        get => (_swingTool is { } t20_ ? ((bool?)t20_.Overhead) : default(bool?)) ?? false;
    }

    /// <summary>Las manos de la 1.ª persona (el gancho y la tela salen de ellas).</summary>
    public HandView Hands
    {
        get => _hands;
    }

    /// <summary>
    /// La mano se estira hacia algo (acariciar una criatura,
    /// `criaturas.md` §17.10.5): en 1.ª persona, el gesto de agarrar.
    /// </summary>
    public void HandTouch()
    {
        if (Game.FirstPersonAmount > 0.5)
        {
            if (_hands is { } t21_) t21_.Grab();
        }
    }

    /// <summary>
    /// La hoja de la mano de la vista en el mundo (`combate.md` §18.16):
    /// null si no se ve.
    /// </summary>
    public (Vector3, Vector3)? VisibleBlade
    {
        get => (_hands is { } t22_ ? t22_.BladeWorld() : default((Vector3, Vector3)?));
    }

    /// <summary>El vaivén de la mano de 1.ª persona (fotos, `--foto-mano-quieta`).</summary>
    public HandSway DebugHandSway
    {
        get => (_hands is { } t23_ ? t23_.Sway : default(HandSway));
    }

    /// <summary>La flecha que saldría del arco (la pone el combate; null: ninguna).</summary>
    public System.Func<ArrowKind> ArrowHeld = () => ArrowKind.Normal;
    /// <summary>
    /// La punta de la flecha que se ve en el arco (`combate.md` §18.17): la
    /// de la vista en 1.ª persona o la del cuerpo en 3.ª; null si no hay.
    /// </summary>
    public Vector3 VisibleArrowTip
    {
        get => (_hands is { } t25_ ? t25_.ArrowTipWorld() : default(Vector3)) ?? (_bodyWeapon is { } t24_ ? t24_.ArrowTipWorld() : default(Vector3));
    }

    /// <summary>Al echar el agua del balde: se inclina un rato (§18.28).</summary>
    public void PourHeld()
    {
        _bucket.Pour();
    }

    /// <summary>
    /// La boca del balde que se ve (vista en 1.ª persona o cuerpo en 3.ª):
    /// de ahí sale el chorro (`water.md` §12.12).
    /// </summary>
    public (Vector3 At, double R)? BucketMouth()
    {
        return (Game.FirstPersonAmount > 0.5) ? (_hands is { } t27_ ? t27_.HangMouthWorld() : default((Vector3 At, double R)?)) : _bucket.MouthWorld();
    }

    /// <summary>El arbusto que se mece por un golpe o por sacudirlo (`recursos.md` §5.7.2).</summary>
    public (Vector3 Base, Vector3 Dir, double At, double R)? _bushJolt;

    void _swayBush()
    {
        if (_bushJolt is not { } b)
        {
            return;
        }
        double t = _age - b.At, k = ChopTuning.BushSway(t);
        bool done = t >= ChopTuning.BushTime;
        SceneryRenderer.JoltAt = Vector4.Create(b.Base.X, b.Base.Y, b.Base.Z, done ? 0.0 : b.R);
        SceneryRenderer.JoltDir = Vector4.Create(b.Dir.X * k, b.Dir.Y * k, b.Dir.Z * k, 0.0);
        if (done)
        {
            _bushJolt = null;
        }
    }

    /// <summary>
    /// El arbusto acusa el golpe (`recursos.md` §5.7.2): se mece hacia
    /// [dir], suelta hojas y suena a ramas. Al cortarlo ([cut]) se deshace.
    /// </summary>
    public void _bushFx(ResourceNode n, Vector3 dir, bool hard, bool cut)
    {
        _bushJolt = (n.Base.Clone(), dir.Clone(), _age, System.Math.Max(0.12, n.PickRadius * 0.5));
        var color = n.IsDryBush ? Vector3.Create(0.45, 0.33, 0.2) : Vector3.Create(0.6, 0.95, 0.3);
        var mid = n.Base + (n.Up * (n.Height * 0.55));
        if (_view is { } v)
        {
            v.Particles.Leaves(mid, n.PickRadius * (cut ? 1.5 : 1.3), n.Up, cut ? 34L : hard ? 14L : 9L, color: color, size: 3.0);
            if (cut)
            {
                v.Particles.Chips(mid, dir, n.Up, count: 10L, size: 2.0);
            }
        }
        GameSounds.Combat(SfxKind.Brush, gain: cut ? 2.4 : 1.8, pitch: cut ? 0.6 : 0.8);
        if (hard)
        {
            GameSounds.Combat(SfxKind.HitHard, gain: cut ? 0.55 : 0.35, pitch: cut ? 1.3 : 1.7);
        }
        if (cut)
        {
            GameSounds.Combat(SfxKind.Thump, gain: 0.45);
        }
    }

    public void _shiverTrees()
    {
        _swayBush();
        if (_treeJolt.IsEmpty)
        {
            return;
        }
        var cuts = (SceneryRenderer.Current is { } t28_ ? t28_.Cuts : default(TreeCutView));
        _treeJolt.RemoveWhere((long id, (double At, Vector3 Dir) j) =>
        {
            bool done = _age - j.At >= ChopTuning.JoltTime;
            if (cuts is { } t29_) t29_.Lean(id, j.Dir, done ? 0.0 : ChopTuning.Shiver(_age - j.At));
            return done;
        });
    }

    /// <summary>La pose de un tronco: la de su física si la tiene, si no la guardada.</summary>
    public (Vector3, Vector3) _logPose(LogRecord l)
    {
        var s = _sims[l.Id];
        return (s is null) ? (l.Center, l.Axis) : (s.Center, s.Axis);
    }

    /// <summary>
    /// Los troncos y la leña también atajan el cuerpo (§5.15): cuánto sacar
    /// una esfera [p]/[r] de todos los que toca.
    /// </summary>
    public Vector3 _logPush(Vector3 p, double r)
    {
        Vector3 @out = default;
        foreach (var l in _world.Logs.Values)
        {
            var (c, a) = _logPose(l);
            if (c.DistanceToSquared(p) > D.Pow((l.Length / 2L) + l.Radius + r, 2L))
            {
                continue;
            }
            var push = FallingLog.CapsulePush(p, r, c, a, l.Length, l.Radius);
            if (push is not null)
            {
                @out = (@out is null) ? push : @out + push;
            }
        }
        return @out;
    }

    /// <summary>
    /// A paso fijo: el viajero que camina contra un tronco lo empuja un
    /// poco (§5.15); lo liviano (la leña) se mueve, un tronco entero casi
    /// nada.
    /// </summary>
    public void _shoveLogs()
    {
        if (!_onFoot)
        {
            return;
        }
        var rider = Game.LocalState.Rider;
        var vel = (rider.Forward * rider.Speed) + rider.Drift;
        if (vel.Length2 < 1e-6)
        {
            return;
        }
        const double reach = 0.16999999999999998;
        foreach (var l in _world.Logs.Values)
        {
            var (c, a) = _logPose(l);
            if (c.DistanceToSquared(_pos) > D.Pow((l.Length / 2L) + l.Radius + reach, 2L))
            {
                continue;
            }
            var push = FallingLog.CapsulePush(_pos, reach, c, a, l.Length, l.Radius);
            if ((push is null) || push.Length2 < 1e-12)
            {
                continue;
            }
            var n = push.Normalized();
            if (vel.Dot(n) >= 0L)
            {
                continue;
            }
            // no va hacia el tronco
            var ax = a.Normalized();
            var at = c + (ax * D.Clamp((double)(_pos - c).Dot(ax), (-l.Length) / 2L, l.Length / 2L));
            var sim = (_sims[l.Id] ??= new FallingLog(default(FallingLog.CtorLying), center: c.Clone(), axis: a.Clone(), length: l.Length, radius: l.Radius));
            sim.Shove(at, n, vel);
            _pushedLogs.Add(l.Id);
            _logSent.Remove(l.Id);
        }
    }

    /// <summary>
    /// Alto de lo que te tapa en [p] (u): la mata de pasto alto o el
    /// arbusto más alto a cuyo lado estás (0: nada). Para esconderse
    /// agachado (`primera_persona.md` §10).
    /// </summary>
    public double _coverAt(Vector3 p)
    {
        double best = 0.0;
        _smallGrid.Near(p, 0.6, (ResourceNode n) =>
        {
            if (n.Kind != NodeKind.TallGrass)
            {
                return;
            }
            double r = 0.3 * n.Scale;
            if (n.Base.DistanceToSquared(p) > r * r)
            {
                return;
            }
            if (_world.PresenceOf(n.Id, _age).Show != NodeShow.Present)
            {
                return;
            }
            best = System.Math.Max(best, n.Height * n.Scale);
        });
        _treeGrid.Near(p, 2.0, (ResourceNode n) =>
        {
            if (n.Kind != NodeKind.Bush)
            {
                return;
            }
            double r = n.PickRadius * 1.2;
            if (n.Base.DistanceToSquared(p) > r * r)
            {
                return;
            }
            best = System.Math.Max(best, n.Height);
        });
        return best;
    }

    public string _me
    {
        get => $"{((Coop.Session is { } t30_ ? ((long?)t30_.LocalId) : default(long?)) ?? 0)}";
    }

    public bool _authorityHere
    {
        get => (Coop.Session is null) || Coop.Session.IsHost;
    }

    /// <summary>
    /// La limpieza (`rendimiento.md` §9.6): cada 2 s el anfitrión borra los
    /// troncos y sueltos que nadie tocó en [WorldChanges.expireAfter] (ya
    /// fundidos); cada 10 s cada PC poda de su memoria lo que volvió a su
    /// estado de semilla.
    /// </summary>
    public void _cleanUp()
    {
        if (_age - _expireAt >= 2L)
        {
            _expireAt = _age;
            if (_authorityHere && (_world.ExpiredLogs(_age).IsNotEmpty || _world.ExpiredDrops(_age).IsNotEmpty))
            {
                _request(new DartMap<string, object> { { "k", "vencer" } });
            }
        }
        if (_age - _pruneAt >= 10L)
        {
            _pruneAt = _age;
            _world.Prune(_age);
        }
    }

    // ── Guardado del jugador ───────────────────────────────────────────
    public void _loadPlayer()
    {
        var d = _store.LoadPlayer();
        if (d is null)
        {
            return;
        }
        Inventory.LoadJson(d["inventario"]);
        foreach (var r in (D.AsList<object>(d["recetas"])) ?? new DartList<object>())
        {
            _crafting.Known.Add($"{D.S(r)}");
        }
        _torchTipShown = D.Eq(d["avisoAntorcha"], true);
        Game.Hunger.Load(d["saciedad"]);
        Selected.Value = D.Clamp((D.WholeOrNull(d["barra"]) ?? 0), 0L, global::Worldloom.Features.Inventory.Domain.Inventory.HotbarSize - 1);
        Revision.Value++;
    }

    /// <summary>`--prueba` (`guia.md` §6): la mochila del kit (sin guardarla).</summary>
    public void _loadTestKit()
    {
        Inventory.LoadJson(null);
        foreach (var it32_ in TestKit.All)
        {
            var id = it32_.Item1;
            long n = it32_.Item2;
            Inventory.Add(id, n);
        }
        _torchTipShown = true;
        Selected.Value = 0L;
        Revision.Value++;
    }

    /// <summary>
    /// `--prueba`: una fogata a 1,2 u delante del viajero, la primera vez
    /// que pisa suelo (si no hay otra a menos de 6 u).
    /// </summary>
    public void _testCampfire()
    {
        _testFireDone = true;
        foreach (var p in _world.Placed.Values)
        {
            if ((p.Type == Items.Fogata) && p.Position.DistanceTo(_pos) < 6L)
            {
                return;
            }
        }
        var d = (_pos + (_fwd * 1.2)).Normalized();
        if (Game.FlightWorld.IsWater(d))
        {
            return;
        }
        var at = d * Game.FlightWorld.SurfaceRadius(d);
        var n = _normalAt(at);
        _request(new DartMap<string, object>
        {
            { "k", "colocar" },
            { "o", Items.Fogata },
            { "p", WorldChangesLib.VecJson(at) },
            { "u", WorldChangesLib.VecJson(n) },
            { "g", _yawToward(n) },
        });
    }

    /// <summary>
    /// Pruebas con guion (`--prueba-recluta`): pone [type] (fogata o
    /// lecho) en [at], sin sacarlo de la mochila.
    /// </summary>
    public void PlaceForProbe(string type, Vector3 at)
    {
        var n = _normalAt(at);
        _request(new DartMap<string, object>
        {
            { "k", "colocar" },
            { "o", type },
            { "p", WorldChangesLib.VecJson(at) },
            { "u", WorldChangesLib.VecJson(n) },
            { "g", _yawToward(n) },
        });
    }

    public void _savePlayer()
    {
        _playerDirty = false;
        // `--prueba` no guarda: la partida de siempre queda como estaba.
        if (TestMode.On)
        {
            return;
        }
        _store.SavePlayer(new DartMap<string, object>
        {
            { "inventario", Inventory.ToJson() },
            { "recetas", _crafting.Known.ToList() },
            { "barra", D.L(Selected.Value) },
            { "avisoAntorcha", _torchTipShown },
            { "saciedad", Game.Hunger.ToJson() },
        });
    }

    public void _invChanged()
    {
        _playerDirty = true;
        Revision.Value++;
    }

    public void _loadPlanet(long seed)
    {
        if (_seed is not null)
        {
            _saveWorld();
        }
        _seed = seed;
        _owner.Loaded(seed);
        _detachTools();
        if (_view is { } t33_) t33_.Dispose();
        _view = new global::Worldloom.Features.Camp.Presentation.CampView(Game.Scene, Game.FlightWorld.SurfaceRadius);
        // Los árboles plantados (`recursos.md` §5.16).
        if (_planted is { } t34_) t34_.Dispose();
        _planted = new PlantedTreesView(Game.FlightWorld.Sampler.Config.Seed, () => _world);
        _view.Root.Add(_planted.Root);
        _field = new SmallNodeField(Game.FlightWorld.Sampler);
        if (_lilies is { } t35_) t35_.Dispose();
        _lilies = new LilyPadLayer(Game.Scene, new LilyPadField(_field));
        // Roce de hierbas al pasar (`audio.md` §10.3).
        // Escondite al agacharse (`primera_persona.md` §10).
        Game.CoverAt = _coverAt;
        GameSounds.TallPlantsNear = _tallPlantsNear = (Vector3 p, double r) => (_field is { } t36_ ? t36_.Near(p, r).Any((ResourceNode n) => (n.Kind == NodeKind.TallGrass) || (n.Kind == NodeKind.Bush)) : default(bool?)) ?? false;
        _treesV2 = new SceneryTreeSource(Game.FlightWorld.Sampler);
        _treeSources = new MergedNodeSource(DartList<ResourceNodeSource>.Of(new ResourceNodeSource[] { _treesV2, _planted }));
        SceneryRenderer.Presence = _presence;
        SceneryRenderer.BerryPresence = _berryPresence;
        _resetWorld();
        var d = _store.LoadWorld(seed);
        bool mine = _owner.Mine && (Coop.Session is null);
        if ((d is not null) && mine)
        {
            _world.LoadJson(d);
            _age = ((D.NumOrNull(d["edad"])) is { } t37_ ? t37_ : default(double?)) ?? 0.0;
        }
        _loadExtras(mine ? (DartMap<string, object>)(d) : (DartMap<string, object>)(null));
        _respawn = RespawnBook.FromJson(_store.LoadRespawn(seed));
        _usedFires = RespawnBook.FromJson((_store.ReadJson(DartList<string>.Of(new string[] { "mundos", $"{seed}", "fogatas_usadas.json" })) is { } t38_ ? t38_["puntos"] : default(object)));
        _attachTools();
    }

    public void _resetWorld()
    {
        _world = new WorldChanges();
        _authority = new WorldAuthority(_world, floor: _floorOf);
        _presenceRev++;
        _sims.Clear();
        _logSent.Clear();
        _asked.Clear();
        _scanAt = null;
        var v = _view;
        if (v is not null)
        {
            foreach (long id in v.LogIds.ToList())
            {
                v.RemoveLog(id);
            }
        }
    }

    /// <summary>Guarda ya lo pendiente (Esc › Guardar y salir, `ui.md` §13.2).</summary>
    public void SaveNow()
    {
        if (_playerDirty)
        {
            _savePlayer();
        }
        if (_worldDirty)
        {
            _saveWorld();
        }
    }

    public void _saveWorld()
    {
        long? seed = _seed;
        _worldDirty = false;
        if ((seed is null) || (!_authorityHere) || (!_owner.Mine) || TestMode.On)
        {
            return;
        }
        _store.SaveWorld(seed.Value, D.Build(new DartMap<string, object>(), l39_ =>
        {
            l39_.AddAll(_world.ToJson(_age));
            l39_["edad"] = _age;
            l39_.AddAll(_extrasJson());
        }));
    }

    /// <summary>
    /// Otra parte del mundo que se guarda con él y viaja al que entra a la
    /// sala (en `f3mundo`): [save] da su JSON; [load] lo pone (null: nada
    /// guardado, empezar de cero). Si el mundo ya se cargó, [load] se llama
    /// ya.
    /// </summary>
    public void WorldExtra(string name, System.Func<object> save, System.Action<object> load)
    {
        _extras[name] = (save, load);
        load(_extraData[name]);
    }

    /// <summary>Algo de una parte de [worldExtra] cambió: guardar el mundo.</summary>
    public void MarkWorldDirty()
    {
        _worldDirty = true;
    }

    public DartMap<string, object> _extrasJson()
    {
        return new DartMap<string, object>
        {
            { "extra", D.Build(new DartMap<string, object>(), l40_ =>
            {
                foreach (var e in _extras.Entries)
                {
                    l40_[((string)(object)e.Key)] = (((System.Func<object>, System.Action<object>))(object)e.Value).Item1();
                }
            }) },
        };
    }

    public void _loadExtras(DartMap<string, object> d)
    {
        _extraData = ((D.AsMap<object, object>((d is { } t42_ ? t42_["extra"] : default(object)))) is { } t41_ ? t41_.Cast<string, object>() : default(DartMap<string, object>)) ?? new DartMap<string, object>();
        foreach (var e in _extras.Entries)
        {
            (((System.Func<object>, System.Action<object>))(object)e.Value).Item2(_extraData[((string)(object)e.Key)]);
        }
    }

    public void _attachTools()
    {
        var v = _view;
        var t = Game.Traveler;
        t.Elbows[0].Add(v.AxeInHand);
        t.Elbows[1].Add(v.TorchInHand);
        _hands = new HandView(v.Root);
        v.OnPickupArrived = (string item) => { if (OnPickupInHand is { } t43_) t43_(item); };
    }

    public void _detachTools()
    {
        var v = _view;
        if (v is null)
        {
            return;
        }
        var t = Game.Traveler;
        t.Elbows[0].Remove(v.AxeInHand);
        t.Elbows[1].Remove(v.TorchInHand);
    }

    public void Dispose()
    {
        if (D.Identical(GameSounds.TallPlantsNear, _tallPlantsNear))
        {
            GameSounds.TallPlantsNear = null;
        }
        if (D.Identical(Live, this))
        {
            Live = null;
        }
        if (D.Identical(Game.FlightWorld.MovablePush, _logPushFn))
        {
            Game.FlightWorld.MovablePush = null;
        }
        if (_playerDirty)
        {
            _savePlayer();
        }
        if (_worldDirty)
        {
            _saveWorld();
        }
        _owner.Dispose();
        _detachTools();
        if (_planted is { } t44_) t44_.Dispose();
        if (_view is { } t45_) t45_.Dispose();
        if (_lilies is { } t46_) t46_.Dispose();
        if (_outline is { } t47_) t47_.Dispose();
        if (D.Identical(SceneryRenderer.BerryPresence, _berryPresence))
        {
            SceneryRenderer.BerryPresence = null;
        }
        if (D.Identical(SceneryRenderer.Presence, _presence))
        {
            SceneryRenderer.Presence = null;
        }
        var o48_ = Game;
        o48_.OnCampFrame = null;
        o48_.SpawnSpot = null;
        foreach (var n in DartList<global::Worldloom.Interfaz.ChangeNotifier>.Of(new global::Worldloom.Interfaz.ChangeNotifier[]
        {
            Revision,
            Selected,
            Open,
            Prompt,
            Toasts,
            LootFrame,
            HudVisible,
            BarDimmed,
            SleepFade,
            RecallHint,
        }))
        {
            n.Dispose();
        }
    }

    // ── El cuadro ──────────────────────────────────────────────────────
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
        var view = _view;
        _clock += dt;
        // En el menú principal la partida no avanza (`menu_principal.md` §3).
        _age += Game.Held(dt);
        _watchSession();
        _cleanUp();
        var ride = Game.LocalState;
        var rider = ride.Rider;
        _pos.SetFrom(rider.Position);
        _hands0.SetFrom(Game.HandsFrom);
        _up = rider.Up;
        _fwd.SetFrom(rider.Forward);
        _onFoot = (!ride.Mounted) && (!ride.Mounting);
        // Vadeando (agua de la rodilla al pecho) sigue de pie, con el arma en
        // la mano; solo nadando se guarda (`pesca_y_cocina.md` §5.4.2).
        _grounded = _onFoot && rider.IsGrounded && (!rider.Afloat);
        // Deslizando: polvo o pasto que salta de los pies (`flight.md`).
        if (_onFoot && rider.Sliding && rider.IsGrounded)
        {
            _slideDust -= dt;
            if (_slideDust <= 0L)
            {
                _slideDust = 0.09;
                view.Particles.Dust(rider.Position - (_up * 0.1) + (rider.Forward * 0.12), _up);
            }
        }
        // Nadando también se busca, pero solo lo de otros sistemas (montar a
        // la acuática, `criaturas.md` §7.3.6).
        (bool Any, bool Own) gate = InteractPicker.Gate(onFoot: _onFoot, grounded: rider.IsGrounded, inWater: rider.Afloat);
        _pickOwn = gate.Own;
        BarDimmed.Value = !_grounded;
        if (TestMode.On && (!_testFireDone) && _grounded && _clock > 1.5)
        {
            _testCampfire();
        }
        _night = Night.Factor(_cycle, _up, Game.WorldTime);
        // Las partes de «recursos» en `--medir` (rendimiento, 2026-12-14).
        SubLaps.Start();
        _updatePresence();
        _checkUndermined();
        SubLaps.Mark("recursos:presencia");
        var planted = _planted;
        if (planted is not null)
        {
            view.SyncSprouts(planted.Update(_age, _pos));
        }
        _scan();
        SubLaps.Mark("recursos:barrido");
        _pickT -= dt;
        if ((!gate.Any) || ((bool)(object)Open.Value) || _sleepT >= 0L)
        {
            _clearFocus();
        }
        else if (_pickT <= 0L)
        {
            _pickT = 0.05;
            _pick();
        }
        _updateHold(dt);
        _updateSwing(dt);
        _updateRest(dt);
        _updateLogs(dt);
        _updateDrops();
        _updatePlacing();
        _updateTools(dt);
        _updateSleep(dt);
        _updateRecall(dt);
        _updatePrompt();
        _updateToasts();
        Gifts.Step(dt, wait: ((bool)(object)Open.Value));
        if (LootFeed.Entries.IsNotEmpty)
        {
            LootFeed.Step(_clock);
            LootFrame.Value++;
        }
        // El brillo de borde del objetivo único (§5.1).
        // En una charla no: la cámara está en la cara y el aro la rodeaba (`ui.md` §12.6).
        var focus = Game.TalkCam is null ? _focus : null;
        (_outline ??= new TargetOutline(Game.Scene)).Update(dt, key: (focus is { } t49_ ? t49_.Key : default(object)), point: (focus is { } t50_ ? t50_.Point : default(Vector3)), radius: (focus is { } t51_ ? ((double?)t51_.Radius) : default(double?)) ?? 0.1, camera: Game.CameraPosition);
        SubLaps.Mark("recursos:acciones");
        foreach (var h in FrameHooks)
        {
            h(dt);
            SubLaps.Mark($"recursos:{(FrameHookNames[h] ?? "otros")}");
        }
        // Lo recogido vuela a la mano de la vista o, en 3.ª, al pecho.
        var hands = _hands;
        if ((hands is not null) && hands.Showing)
        {
            view.PickupHand = hands.GrabAt;
        }
        else
        {
            var o52_ = _pickupChest;
            o52_.SetFrom(_pos);
            o52_.AddScaled(_up, TravelerBody.ChestAboveCenter);
            view.PickupHand = o52_;
        }
        view.SwayGrass(Game.CameraPosition, Game.WorldTime);
        view.Update(dt, Game.CameraPosition, _night, torchAt: _torchFlameAt, torchUp: _up, torchLean: _fwd * (-0.05));
        view.UpdateNight(dt, _pos, _night, quality: Game.LightTier);
        if (_lilies is { } t53_) t53_.Update(dt, Game.CameraPosition, _pos, (Vector3 p) => Game.WaterRipples.Height(p, Game.WorldTime));
        _updateLights(dt);
        SubLaps.Mark("recursos:vista");
        // Guardados (no en cada cuadro).
        if (_playerDirty && _clock - _playerSaveAt > 5L)
        {
            _playerSaveAt = _clock;
            _savePlayer();
        }
        if (_worldDirty && _clock - _worldSaveAt > 20L)
        {
            _worldSaveAt = _clock;
            _saveWorld();
        }
        var s = Coop.Session;
        if ((s is not null) && s.IsHost && _clock - _ageSentAt > 10L)
        {
            _ageSentAt = _clock;
            s.SendGame(new DartMap<string, object> { { "k", "f3edad" }, { "edad", _age } });
        }
    }

    public ResourceNodeSource _treeSource
    {
        get => _treeSources;
    }

    public void _updatePresence()
    {
        _updateBerries();
        if (_world.Revision != _presenceWorldRev)
        {
            _presenceWorldRev = _world.Revision;
            _presenceRev++;
        }
        if (_clock - _presenceTickAt < 5L)
        {
            return;
        }
        _presenceTickAt = _clock;
        foreach (long id in _world.Felled.Keys)
        {
            if (_world.PresenceOf(id, _age).Show == NodeShow.Growing)
            {
                _presenceRev++;
                return;
            }
        }
    }

    /// <summary>
    /// La fruta se va al sacudir y vuelve al día (§5.7.1): mientras alguna
    /// se funde, la capa de las bayas se rehace cada cuadro (solo lo
    /// cercano); si no, al cambiar el mundo y cada 2 s (por si el reloj
    /// saltó al dormir).
    /// </summary>
    public void _updateBerries()
    {
        bool fading = false;
        foreach (long id in _world.Berries.Keys)
        {
            if (_world.BerriesFading(id, _age))
            {
                fading = true;
                break;
            }
        }
        if (fading || _berryWasFading || (_world.Revision != _berryWorldRev) || _clock - _berryTickAt >= 2L)
        {
            _berryRev++;
            _berryWorldRev = _world.Revision;
            _berryTickAt = _clock;
        }
        _berryWasFading = fading;
    }

    public void _scan()
    {
        var @field = _field;
        var view = _view;
        // Al moverse, a lo sumo 10 veces por segundo (volando rápido pasaba
        // 1 u en cada cuadro); los cambios del mundo se ven enseguida.
        bool moved = (_scanAt is null) || (_scanAt.DistanceTo(_pos) > 1L && _clock - _scanClock >= 0.1);
        var caves = (CaveOps is { } t54_ ? t54_() : default(DigOps));
        bool cavesChanged = (caves is not null) && (caves.Version != _caveOpsVersion);
        if (cavesChanged)
        {
            _caveOpsVersion = caves.Version;
            var sw = new DartStopwatch();
            sw.Start();
            _caveGlow = CaveGlow.Plants(caves.Natural, open: D.Build(new DartSet<DigOp>(), l55_ =>
            {
                foreach (var o in caves.Natural)
                {
                    if (caves.IsOpen(o))
                    {
                        l55_.Add(o);
                    }
                }
            }), carved: caves.Done);
            LastCaveGlowUs = sw.ElapsedMicroseconds;
            CaveGlowCount++;
        }
        bool noiseChanged = NoiseGlowVersion != _noiseGlowSeen;
        _noiseGlowSeen = NoiseGlowVersion;
        if ((!moved) && (!cavesChanged) && (!noiseChanged) && (_scanWorldRev == _world.Revision) && (_scanFieldRev == @field.Revision) && (_scanTreeRev == _treesV2.Revision) && (_scanPlantRev == ((_planted is { } t56_ ? ((long?)t56_.Revision) : default(long?)) ?? 0)))
        {
            return;
        }
        _scanClock = _clock;
        if (moved)
        {
            _scanAt = _pos.Clone();
            @field.ForgetFar(_pos, 200.0);
            _treesV2.ForgetFar(_pos, 300.0);
        }
        _scanWorldRev = _world.Revision;
        _scanFieldRev = @field.Revision;
        _scanTreeRev = _treesV2.Revision;
        _scanPlantRev = (_planted is { } t57_ ? ((long?)t57_.Revision) : default(long?)) ?? 0;
        _small.Clear();
        foreach (var n in @field.Near(_pos, _showRadius))
        {
            if (_world.PresenceOf(n.Id, _age).Show == NodeShow.Present)
            {
                _small[n.Id] = n;
            }
        }
        // Las plantas de luz de las cuevas (cientos bajo tierra): una pasada
        // por lista, sin copiarlas (rendimiento, 2026-12-14). El halo se ve
        // más lejos (`scenery_v2.md` §21.1).
        const double glowR2 = 1600.0;
        const double showR2 = 625.0;
        DartList<ResourceNode> far = new DartList<ResourceNode>();
        foreach (var n in @field.Near(_pos, global::Worldloom.Features.Camp.Presentation.CampView.HaloRange))
        {
            if ((n.Kind == NodeKind.GlowPlant) && n.Base.DistanceToSquared(_pos) <= glowR2 && (_world.PresenceOf(n.Id, _age).Show == NodeShow.Present))
            {
                far.Add(n);
            }
        }
        foreach (var list in DartList<DartList<ResourceNode>>.Of(new DartList<ResourceNode>[] { _caveGlow, NoiseGlow }))
        {
            foreach (var n in list)
            {
                double d2 = n.Base.DistanceToSquared(_pos);
                if (d2 > glowR2 && d2 > showR2)
                {
                    continue;
                }
                if (_world.PresenceOf(n.Id, _age).Show != NodeShow.Present)
                {
                    continue;
                }
                if (d2 <= showR2)
                {
                    _small[n.Id] = n;
                }
                if ((n.Kind == NodeKind.GlowPlant) && d2 <= glowR2)
                {
                    far.Add(n);
                }
            }
        }
        view.SyncSmall(_small);
        view.SyncGlowFar(far);
        _smallGrid.Clear();
        foreach (var n in _small.Values)
        {
            _smallGrid.Add(n, n.Base);
        }
        _trees.Clear();
        _treeGrid.Clear();
        foreach (var n in _treeSource.Near(_pos, 30.0))
        {
            _trees[n.Id] = n;
            _treeGrid.Add(n, n.Base);
        }
        var stumps = new DartMap<long, Felled>();
        foreach (var e in _world.Felled.Entries)
        {
            if (((Felled)(object)e.Value).Base.DistanceTo(_pos) > 40L)
            {
                continue;
            }
            if (_world.PresenceOf(D.L(e.Key), _age).Show == NodeShow.Stump)
            {
                stumps[D.L(e.Key)] = ((Felled)(object)e.Value);
            }
        }
        var o58_ = _nearStumps;
        o58_.Clear();
        o58_.AddAll(stumps.Keys);
        view.SyncStumps(stumps);
        view.SyncPlaced(_world.Placed);
        _syncNotches();
    }

    public void _syncNotches()
    {
        var m = new DartMap<long, (DartList<(double Angle, double Depth, double Height)> Bites, double Depth, double Height, long Hits, ResourceNode Node, double Side)>();
        foreach (var e in _world.Hits.Entries)
        {
            var n = _trees[D.L(e.Key)];
            if ((n is null) || (n.Kind != NodeKind.Tree))
            {
                continue;
            }
            if (((TreeHits)(object)e.Value).Healed(_age))
            {
                continue;
            }
            if (!_world.TreeStanding(n.Id, _age))
            {
                continue;
            }
            m[D.L(e.Key)] = D.Let<(ResourceNode, double, double, double, DartList<(double Angle, double Depth, double Height)>, long), (DartList<(double Angle, double Depth, double Height)> Bites, double Depth, double Height, long Hits, ResourceNode Node, double Side)>((n, ((TreeHits)(object)e.Value).Depth(ChoppingLib.HitsFor(n)), ((TreeHits)(object)e.Value).Side, ((TreeHits)(object)e.Value).Height ?? n.HitHeight, ((TreeHits)(object)e.Value).Bites(ChoppingLib.HitsFor(n), n.HitHeight), ((TreeHits)(object)e.Value).Hits.Length), static r_ => (Bites: r_.Item5, Depth: r_.Item2, Height: r_.Item4, Hits: r_.Item6, Node: r_.Item1, Side: r_.Item3));
        }
        _view.SyncNotches(m);
        _syncRocks();
    }

    /// <summary>
    /// Las piedras a medio picar cercanas, con el lado de cada lasca
    /// (`recursos.md` §5.12).
    /// </summary>
    public void _syncRocks()
    {
        var m = new DartMap<long, (Vector3 At, DartList<Vector3> Sides)>();
        foreach (var e in _world.Chipped.Entries)
        {
            var n = _trees[D.L(e.Key)];
            if ((n is null) || (n.Kind != NodeKind.Rock))
            {
                continue;
            }
            m[D.L(e.Key)] = _rockChips(n, ((HitState)(object)e.Value));
        }
        _view.SyncRocks(m);
    }

    /// <summary>
    /// Dónde se pica la piedra [n] y el lado de cada lasca (la etapa k la
    /// abre el golpe que la alcanzó): lo mismo en todas las PCs.
    /// </summary>
    public (Vector3 At, DartList<Vector3> Sides) _rockChips(ResourceNode n, HitState h)
    {
        long need = ChoppingLib.HitsFor(n);
        long stage = (h is null) ? 0L : RockTuning.StageOf(h.Damage, need);
        DartList<Vector3> sides = new DartList<Vector3>();
        for (long k = 1; k <= stage; k++)
        {
            long i = D.Ceil(((double)(k * need) / RockTuning.Stages)) - 1;
            var list = h.Sides;
            if (list.IsEmpty)
            {
                break;
            }
            // Las listas guardan los últimos 16 golpes (más que los de una
            // piedra enorme).
            long j = D.Clamp((i - (D.Round(h.Damage) - list.Length)), 0L, list.Length - 1);
            sides.Add(WorldAuthorityLib.DirAt(n.Up, list[j]));
        }
        Vector3 side = sides.IsEmpty ? (((h is null) || h.Sides.IsEmpty) ? n.Up.Cross(Vector3.Create(0.0, 1.0, 0.0)) : WorldAuthorityLib.DirAt(n.Up, h.Side)) : ((Vector3)(object)sides.Last);
        if (side.Length2 < 1e-8)
        {
            side.SetValues(1.0, 0.0, 0.0);
        }
        return (At: n.Base + (n.Up * (n.Height * 0.45)) + (side.Normalized() * (0.95 * n.Scale)), Sides: sides);
    }

    /// <summary>
    /// Elige el objetivo único de la E (§5.1): lo propio (nodos, tocones,
    /// troncos, objetos sueltos y lo colocado) y lo que ofrecen los demás
    /// sistemas en [offerSources]; gana lo más centrado en la vista.
    /// </summary>
    public void _pick()
    {
        var eye = Game.CameraPosition;
        var m = Game.CameraNode.GlobalTransform;
        var f = Vector3.Create(m[8L], m[9L], m[10L]);
        if (f.Length2 < 1e-12)
        {
            _clearFocus();
            return;
        }
        f.Normalize();
        var me = _pos + (_up * TravelerBody.ChestAboveCenter);
        double range = InteractPicker.MaxRange;
        var prevKey = (_focus is { } t59_ ? t59_.Key : default(object));
        // Lo propio: se filtra con el cono antes de armar nada.
        Target best = default;
        double bestOff = DartDouble.Infinity;
        double bestDist = DartDouble.Infinity;
        Target kept = default;
        double keptOff = DartDouble.Infinity;
        void consider(TargetKind kind, long id, Vector3 point, double radius, System.Func<Target> make)
        {
            double? off = InteractPicker.OffCenterAt(point, radius, eye: eye, forward: f, traveler: me);
            if (off is null)
            {
                return;
            }
            double d = eye.DistanceTo(point);
            bool better = off.Value < bestOff - 1e-9 || (off.Value <= bestOff + 1e-9 && d < bestDist);
            bool isPrev = D.Eq(prevKey, (kind, id));
            if ((!better) && (!isPrev))
            {
                return;
            }
            var t = make();
            if (isPrev)
            {
                kept = t;
                keptOff = off.Value;
            }
            if (better)
            {
                best = t;
                bestOff = off.Value;
                bestDist = d;
            }
        }
        // Solo las celdas de la rejilla cerca del jugador (§5.1).
        _smallGrid.Near(_pos, range + 0.5, (ResourceNode n) =>
        {
            if (n.Base.DistanceTo(_pos) > range + 0.5)
            {
                return;
            }
            if (!_small.ContainsKey(n.Id))
            {
                return;
            }
            var at = n.Base + (n.Up * 0.02);
            consider(TargetKind.Node, n.Id, at, n.PickRadius, () => new Target(default(Target.CtorNode), n, at, n.PickRadius));
        });
        _treeGrid.Near(_pos, range + 4L, (ResourceNode n) =>
        {
            double extra = (n.Kind == NodeKind.Rock) ? n.Scale : 0.0;
            if (n.Base.DistanceTo(_pos) > range + 1L + extra)
            {
                return;
            }
            if (!_trees.ContainsKey(n.Id))
            {
                return;
            }
            var p = _world.PresenceOf(n.Id, _age);
            if (n.Kind == NodeKind.Rock)
            {
                if (p.Show != NodeShow.Present)
                {
                    return;
                }
                // Como un tronco (§5.12): el punto de su eje más cercano a la
                // vista, con el radio de su planta.
                var at = _rockPoint(n, eye, f);
                consider(TargetKind.Node, n.Id, at, n.PickRadius, () => new Target(default(Target.CtorNode), n, at, n.PickRadius));
            }
            else if (n.Kind == NodeKind.Tree)
            {
                if (!_world.TreeStanding(n.Id, _age))
                {
                    return;
                }
                // Por el tronco aunque mires la copa (§5.10): el punto del eje
                // más cercano a la vista; un poco más ancho para el cono.
                var at = _trunkPoint(n, eye, f);
                double r = n.TrunkRadius * n.Scale + _trunkConeExtra;
                consider(TargetKind.Node, n.Id, at, r, () => new Target(default(Target.CtorNode), n, at, r));
            }
            else if (p.Show == NodeShow.Present)
            {
                // El arbusto ya sacudido no se ofrece si no hay nada que hacerle:
                // su fruta ya no se ve (§5.7.1) y no lleva aviso de estado.
                if ((n.Kind == NodeKind.Bush) && (!_axeInHand) && (!_world.CanShake(n.Id, _age)))
                {
                    return;
                }
                var at = n.Base + (n.Up * 0.1);
                consider(TargetKind.Node, n.Id, at, n.PickRadius, () => new Target(default(Target.CtorNode), n, at, n.PickRadius));
            }
        });
        foreach (long id in _nearStumps)
        {
            var fl = _world.Felled[id];
            if ((fl is null) || fl.Base.DistanceTo(_pos) > range + 0.5)
            {
                continue;
            }
            if (_world.PresenceOf(id, _age).Show != NodeShow.Stump)
            {
                continue;
            }
            var at = fl.Base + (fl.Up * (fl.CutHeight / 2L));
            consider(TargetKind.Stump, id, at, fl.Radius, () => new Target(default(Target.CtorStump), id, fl, at, fl.Radius));
        }
        foreach (var l in _world.Logs.Values)
        {
            if (l.Center.DistanceTo(_pos) > (l.Length / 2L) + range)
            {
                continue;
            }
            var sim = _sims[l.Id];
            var c = (sim is { } t60_ ? t60_.Center : default(Vector3)) ?? l.Center;
            var a = (sim is { } t61_ ? t61_.Axis : default(Vector3)) ?? l.Axis;
            // El punto del eje más cercano al rayo de la vista.
            double t = D.Clamp((double)(eye + (f * (c - eye).Dot(f)) - c).Dot(a), (-l.Length) / 2L, l.Length / 2L);
            var at = c + (a * t);
            consider(TargetKind.Log, l.Id, at, l.Radius, () => new Target(default(Target.CtorLog), l, at, l.Radius));
        }
        foreach (var d in _world.Drops.Values)
        {
            // Donde se ve (donde cayó, §6.1), no donde lo soltaron.
            var at = (_view is { } t62_ ? t62_.DropShownAt(d.Id) : default(Vector3)) ?? d.Position;
            if (at.DistanceTo(_pos) > range + 0.2)
            {
                continue;
            }
            consider(TargetKind.Drop, d.Id, at, 0.05, () => new Target(default(Target.CtorDrop), d, at.Clone(), 0.05));
        }
        foreach (var p in _world.Placed.Values)
        {
            if (p.Position.DistanceTo(_pos) > range + 0.5)
            {
                continue;
            }
            var at = p.Position + (p.Up * 0.04);
            double r = (p.Type == Items.Lecho) ? 0.18 : 0.15;
            consider(TargetKind.Placed, p.Id, at, r, () => new Target(default(Target.CtorPlaced), p, at, r));
        }
        Target own = ((kept is not null) && keptOff <= bestOff + InteractPicker.KeepMargin) ? kept : best;
        var offers = D.Build(new DartList<InteractOffer>(), l63_ =>
        {
            if ((own is not null) && _pickOwn)
            {
                l63_.Add(_offerFor(own));
            }
            foreach (var src in OfferSources)
            {
                l63_.AddAll(src());
            }
        });
        var focus = InteractPicker.Pick(offers, eye: eye, forward: f, traveler: me, previous: prevKey);
        _focus = focus;
        _focusInReach = (focus is not null) && focus.InReach(me);
        _target = ((focus is not null) && (own is not null) && (D.Eq(focus.Key, (own.Kind, own.Id))) && _focusInReach) ? (Target)(own) : (Target)(null);
    }

    /// <summary>
    /// El punto del eje del tronco de [n] (de su base a 0,9 del alto) más
    /// cercano a la línea de la vista desde [eye] hacia [f] (§5.10).
    /// </summary>
    public static Vector3 _trunkPoint(ResourceNode n, Vector3 eye, Vector3 f)
    {
        var w0 = n.Base - eye;
        double b = n.Up.Dot(f);
        double d = n.Up.Dot(w0);
        double e = f.Dot(w0);
        double den = 1L - b * b;
        double lo = n.HitHeight * 0.5;
        double hi = n.Height * 0.9;
        double t = (den < 1e-6) ? n.HitHeight : D.Clamp((double)((b * e - d) / den), lo, System.Math.Max(lo, hi));
        return n.Base + (n.Up * t);
    }

    /// <summary>
    /// El punto del eje de la piedra [n] (de un 15 a un 70 % de su alto)
    /// más cercano a la línea de la vista (`recursos.md` §5.12).
    /// </summary>
    public static Vector3 _rockPoint(ResourceNode n, Vector3 eye, Vector3 f)
    {
        var w0 = n.Base - eye;
        double b = n.Up.Dot(f);
        double d = n.Up.Dot(w0);
        double e = f.Dot(w0);
        double den = 1L - b * b;
        double lo = n.Height * 0.15;
        double hi = n.Height * 0.7;
        double t = (den < 1e-6) ? lo : D.Clamp((double)((b * e - d) / den), lo, System.Math.Max(lo, hi));
        return n.Base + (n.Up * t);
    }

    /// <summary>
    /// El alcance de la oferta de [t] (§5.1, §5.10): el de siempre, salvo
    /// un árbol en pie, al que se llega a [ChopTuning.treeReach] del borde
    /// del tronco medido de costado (lo alto del punto no cuenta).
    /// </summary>
    public double _reachFor(Target t)
    {
        var n = t.Node;
        // Con el hacha, el aviso sale solo si el filo llega (§5.18).
        if (_axeInHand)
        {
            var bark = _barkOf(t);
            if ((bark is not null) && (ChopAim.Step(_bodyEye, bark, _up) is null))
            {
                return -9.0;
            }
        }
        // Una piedra (§5.12): su radio es de 0,8 a 1,2 veces su ancho; el
        // alcance se mide desde su cara, no desde su eje.
        if ((t.Kind == TargetKind.Node) && ((n is { } t64_ ? t64_.Kind : default(NodeKind)) == NodeKind.Rock))
        {
            // Con el pico, solo si la punta llega a la piedra de verdad (§5.21).
            if (_pickInHand && Game.FlightWorld.Obstacles.Touching(_hands0, RockTuning.PickReach, rock: true) is null)
            {
                return -9.0;
            }
            return TravelerBody.Reach + RockTuning.ReachExtra * n.Scale;
        }
        if ((t.Kind != TargetKind.Node) || (n is null) || (n.Kind != NodeKind.Tree))
        {
            return TravelerBody.Reach;
        }
        var me = _hands0 + (_up * TravelerBody.ChestAboveCenter);
        var rel = me - n.Base;
        double side = (rel - (n.Up * rel.Dot(n.Up))).Length;
        double trunk = n.TrunkRadius * n.Scale;
        // inReach: |me − punto| − radio ≤ alcance ⇔ side − tronco ≤ treeReach.
        return ChopTuning.TreeReach + (me.DistanceTo(t.Point) - t.Radius) - (side - trunk);
    }

    public void _clearFocus()
    {
        _focus = null;
        _focusInReach = false;
        _target = null;
    }

    /// <summary>
    /// Lo propio como oferta (§5.1): alcance 0,35 u desde el pecho hasta el
    /// borde, el de siempre.
    /// </summary>
    public InteractOffer _offerFor(Target t)
    {
        return new InteractOffer(key: (t.Kind, t.Id), point: t.Point, radius: t.Radius, reach: _reachFor(t), label: _promptFor(t), name: _nameFor(t), act: () => false);
    }

    public string _nameFor(Target t)
    {
        switch (t.Kind)
        {
            case var c65_ when c65_ == TargetKind.Node:
                var n = t.Node;
                return ((string)(n.Kind switch
                {
                    var c66_ when c66_ == NodeKind.Tree => "Árbol",
                    var c67_ when c67_ == NodeKind.Bush => "Arbusto",
                    var c68_ when c68_ == NodeKind.Branch => "Rama",
                    var c69_ when c69_ == NodeKind.Pebble => Yields.IsFlint(ChoppingLib.RollOf(n.Id, 2L)) ? "Pedernal" : "Piedra",
                    var c70_ when c70_ == NodeKind.Flint => "Pedernal",
                    var c71_ when c71_ == NodeKind.TallGrass => "Hierba alta",
                    var c72_ when c72_ == NodeKind.Rock => (n.Scale >= 1.8) ? "Peñasco" : "Roca",
                    var c73_ when c73_ == NodeKind.GlowPlant => GlowSpecies.Of(n.Species).Label,
                }));
            case var c74_ when c74_ == TargetKind.Stump:
                return "Tocón";
            case var c75_ when c75_ == TargetKind.Log:
                return "Tronco";
            case var c76_ when c76_ == TargetKind.Drop:
                return Items.Of(t.Drop.Item).Name;
            case var c77_ when c77_ == TargetKind.Placed:
                return Items.Of(t.Placed.Type).Name;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>Lo que dice el objetivo de ahora (para las pruebas).</summary>
    public string DebugFocusLabel
    {
        get => (_focus is { } t78_ ? t78_.Label : default(string));
    }

    /// <summary>
    /// Lo que está bajo el punto de mira tiene acción a tu alcance (el
    /// punto pasa a dorado, `recursos.md` §5.1.1).
    /// </summary>
    public bool AimOnAction
    {
        get => (_focus is not null) && _focusInReach;
    }

    /// <summary>
    /// La cámara te mira la cara (3.ª persona de frente): el centro de la
    /// pantalla no apunta a nada delante tuyo (§5.1.1).
    /// </summary>
    public bool CameraFacing
    {
        get
        {
            if (Game.FirstPersonAmount > 0.5)
            {
                return false;
            }
            var m = Game.CameraNode.GlobalTransform;
            var look = Vector3.Create(m[8L], m[9L], m[10L]);
            var flat = look - (_up * look.Dot(_up));
            if (flat.Length2 < 1e-8)
            {
                return false;
            }
            return flat.Normalized().Dot(_fwd) < (-0.5);
        }
    }

    /// <summary>Qué hace la E sin objetivo de la fase 3 (y qué dice el aviso).</summary>
    public InteractChoice _choice
    {
        get => InteractRuleLib.InteractChoiceOf(hasTarget: false, hasFocus: _focus is not null, focusInReach: _focusInReach);
    }

    /// <summary>Si la E de ahora tiene a qué ir (para quien decide si llama al ave).</summary>
    public bool HasTarget
    {
        get => (_focus is not null) && _focusInReach;
    }

    // ── Lo de la mano ──────────────────────────────────────────────────
    public ItemStack _inHand
    {
        get
        {
            var s = Inventory.Slots[D.L(Selected.Value)];
            if ((s is null) || (!((HandsBusy is { } t79_ ? t79_() : default(bool?)) ?? false)))
            {
                return s;
            }
            // Con la izquierda en la espadilla, la derecha solo lleva la varita o
            // el bastón (`balsa_y_viento.md` §4).
            return Weapons.Of(s.Id).IsCaster ? (ItemStack)(s) : (ItemStack)(null);
        }
    }

    /// <summary>Lo que de verdad llevas en la mano.</summary>
    public ItemStack HeldStack
    {
        get => _inHand;
    }

    public bool _axeInHand
    {
        get => ToolPower.IsAxe((_inHand is { } t80_ ? t80_.Id : default(string)));
    }

    /// <summary>
    /// Lo que vale un golpe con lo de la mano: el hierro, 1,6
    /// (`estaciones.md` §2.1).
    /// </summary>
    public double _power
    {
        get => ToolPower.Of((_inHand is { } t81_ ? t81_.Id : default(string)));
    }

    public SwingTool _swingTool
    {
        get => SwingTools[(_inHand is { } t82_ ? t82_.Id : default(string))];
    }

    public bool _placing
    {
        get => _grounded && (!Game.LocalState.Rider.InWater) && (!((bool)(object)Open.Value)) && (_inHand is not null) && ((_inHand.Def.Kind == ItemKind.Placeable) || _seedInHand);
    }

    /// <summary>
    /// Una semilla de árbol en la mano: se planta como se coloca una pieza
    /// (§5.16).
    /// </summary>
    public bool _seedInHand
    {
        get => TreeSeeds.SpeciesOf((_inHand is { } t83_ ? t83_.Id : default(string))) is not null;
    }

    /// <summary>Clic izquierdo / RT: usar lo de la mano (§4.3).</summary>
    public void Use()
    {
        if (((bool)(object)Open.Value) || _sleepT >= 0L)
        {
            return;
        }
        _standUp();
        if (Eating) return;
        var hand = _inHand;
        if ((OnUse is { } t84_ ? t84_(hand) : default(bool?)) ?? false)
        {
            return;
        }
        // La antorcha elegida en la barra: clic la prende o la guarda, igual
        // que la T (§7.3).
        if ((hand is { } t85_ ? t85_.Id : default(string)) == Items.Antorcha)
        {
            ToggleTorch();
            return;
        }
        if (_placing)
        {
            _place();
            return;
        }
        if ((hand is not null) && (hand.Def.Kind == ItemKind.Food))
        {
            StartEating(hand.Id, () =>
            {
                if (!Inventory.Remove(hand.Id, 1L)) return;
                // Lo crudo llena poco (`progresion_y_automatizacion.md` §3.1).
                Game.Hunger.EatRaw();
                _invChanged();
            });
            return;
        }
        if ((!_onFoot) || (!_grounded))
        {
            return;
        }
        if (_axeInHand || (_swingTool is not null))
        {
            if (_swingT >= 0L)
            {
                return;
            }
            _swingT = 0.0;
            _swingHit = false;
            _swingLanded = false;
            _swingHitAt = ChopSwing.ImpactAt;
            // La altura de la hoja: donde la mira cruza lo que apuntas (el
            // tronco); sin nada a la vista, al alcance del filo (§5.13, §5.14).
            var aim = _bladeAim();
            _bladeHeight = aim.HeightAt((_target is { } t86_ ? t86_.Point : default(Vector3)) ?? (_pos + (aim.Forward * (ChopBlade.Outer * 0.8))));
            _swingTarget = _target;
            _torsoBase = null;
            _swingBark = null;
            _planStepIn();
            return;
        }
        // Mano vacía: recoge lo que mira, igual que E.
        if ((hand is null) && (_target is not null))
        {
            _interactTap(_target);
        }
    }

    /// <summary>Clic derecho / B: cancela colocar.</summary>
    public void Cancel()
    {
        if ((OnCancel is { } t87_ ? t87_() : default(bool?)) ?? false)
        {
            return;
        }
        if (_placing)
        {
            Selected.Value = D.Mod((D.L(Selected.Value) + 1), global::Worldloom.Features.Inventory.Domain.Inventory.HotbarSize);
            _invChanged();
        }
    }

    /// <summary>A cuánto de la corteza está el filo que se ve en 1.ª persona (u).</summary>
    public double? EdgeGap
    {
        get
        {
            (Vector3, Vector3)? e = (_hands is { } t88_ ? t88_.AxeEdgeWorld() : default((Vector3, Vector3)?));
            (Vector3 A, Vector3 B, double Radius)? w = _hitWood;
            if ((e is null) || (w is null))
            {
                return null;
            }
            var (x, y, _) = ChopBlade.ClosestSegments(e.Value.Item1, e.Value.Item2, w.Value.A, w.Value.B);
            return x.DistanceTo(y) - w.Value.Radius;
        }
    }

    /// <summary>Hay un tajo en curso.</summary>
    public bool Swinging
    {
        get => _swingT >= 0L;
    }

    /// <summary>El tronco caído más cercano a [p] (a ≤ [range] u), quieto.</summary>
    public (Vector3 At, Vector3 Axis, double Radius)? NearestLog(Vector3 p, double range)
    {
        (Vector3 At, Vector3 Axis, double Radius)? best = default;
        double bestD = range;
        foreach (var l in _world.Logs.Values)
        {
            var s = _sims[l.Id];
            var c = (s is { } t89_ ? t89_.Center : default(Vector3)) ?? l.Center;
            double d = c.DistanceTo(p);
            if (d > bestD)
            {
                continue;
            }
            bestD = d;
            best = (At: c, Axis: ((s is { } t90_ ? t90_.Axis : default(Vector3)) ?? l.Axis).Normalized(), Radius: l.Radius);
        }
        return best;
    }

    public void _updateSwing(double dt)
    {
        if (_swingHold > 0L)
        {
            _swingHold -= dt;
            _swingStep.Take(dt);
            return;
        }
        if (_swingT < 0L)
        {
            _swingStep.Take(dt);
            // sin acumular tiempo de antes del tajo
            return;
        }
        for (long n = _swingStep.Take(dt); n > 0 && _swingT >= 0L; n--)
        {
            _stepSwing(CombatStep.Dt);
        }
    }

    /// <summary>Un paso fijo del tajo.</summary>
    public void _stepSwing(double dt)
    {
        double t0 = _swingT;
        _swingT += dt * ((_swingTool is { } t91_ ? ((double?)t91_.Speed) : default(double?)) ?? 1L);
        // El paso corto hacia el tronco, durante la carga (§5.17).
        var step = _stepIn;
        if ((step is not null) && t0 < ChopSwing.CutFrom)
        {
            double k = (System.Math.Min(_swingT, ChopSwing.CutFrom) - t0) / ChopSwing.CutFrom;
            Game.LocalState.Rider.Position.AddScaled(step, k);
            _pos.AddScaled(step, k);
        }
        // El hacha: la hoja barre lo del mundo mientras corta (§5.14), del
        // ángulo del paso anterior al de este.
        if ((_swingTool is null) && (!_swingLanded) && _swingT > ChopSwing.CutFrom && t0 < ChopSwing.CutTo)
        {
            double a = System.Math.Max(t0, ChopSwing.CutFrom);
            double b = System.Math.Min(_swingT, ChopSwing.CutTo);
            if (_bladeSweep(a, b) is var s92_ && s92_ is { } t93_ && t93_.Item1 is var target && t93_.Item2 is var at)
            {
                _swingLanded = true;
                _swingHit = true;
                _swingHitAt = at;
                _swingHold = PhotoHoldOnHit;
                LastFiloHit = target.Point.Clone();
                _hitWood = _woodOf(target);
                _hit(target);
                Game.CameraKick(-0.035, 0.02);
            }
        }
        if ((!_swingHit) && _swingT >= _impactAt)
        {
            _swingHit = true;
            var t = _swingTarget;
            var tool = _swingTool;
            if ((tool is not null) && tool.Overhead && (t is not null) && t.Same(_target) && ((t.Node is { } t94_ ? t94_.Kind : default(NodeKind)) == NodeKind.Rock))
            {
                // El pico en una piedra del mundo (`recursos.md` §5.12): pica la
                // piedra, no el suelo.
                _swingLanded = true;
                _hit(t);
                Game.CameraKick(0.006, -0.045);
            }
            else if ((tool is not null) && tool.Overhead && (t is not null) && t.Same(_target) && (((t.Node is { } t95_ ? t95_.Kind : default(NodeKind)) == NodeKind.Tree) || (t.Kind == TargetKind.Stump) || (t.Kind == TargetKind.Log)))
            {
                // El pico en un árbol, un tocón o un tronco: no cava al pie; dice
                // una vez qué hace falta (`ui.md` §12, punto 2).
                _toast("Necesitas un hacha");
            }
            else if (tool is not null)
            {
                // Herramienta de otro sistema: ella decide a qué pegó.
                var m = Game.CameraNode.GlobalTransform;
                var look = Vector3.Create(m[8L], m[9L], m[10L]);
                if (look.Length2 > 1e-12)
                {
                    look.Normalize();
                }
                _swingLanded = tool.Impact(Game.CameraPosition, look);
                if (_swingLanded)
                {
                    if (tool.Overhead)
                    {
                        Game.CameraKick(0.004, -0.035);
                    }
                    else
                    {
                        Game.CameraKick(-0.035, 0.02);
                    }
                }
            }
            else if ((OnSwingImpact is { } t96_ ? t96_(_strikePoint()) : default(bool?)) ?? false)
            {
                // Le pegó a un animal (fase 8).
                _swingLanded = true;
            }
            else if ((t is not null) && t.Same(_target) && _hitByAim(t))
            {
                // Solo lo chico del suelo. A un tronco se le pega con el filo o
                // no se le pega (`recursos.md` §5.18).
                _swingLanded = true;
                _hit(t);
            }
            // Sacudida de la cámara al pegar (`primera_persona.md` §3); al
            // aire, el silbido del hacha que no tocó nada.
            if (_swingLanded && (tool is null))
            {
                Game.CameraKick(-0.035, 0.02);
            }
            if ((!_swingLanded) && (tool is null) && _axeInHand)
            {
                GameSounds.Combat(SfxKind.Swish, gain: 0.45, pitch: 1.1);
            }
        }
        if (_swingT >= _swingTime)
        {
            _swingT = -1.0;
        }
    }

    /// <summary>
    /// Dónde cae el golpe sin objetivo: sobre el rayo del punto de mira,
    /// delante del viajero (`recursos.md` §5.1.1). De frente (F3) la cámara
    /// mira tu cara: ahí, hacia donde mira el cuerpo, como antes.
    /// </summary>
    public Vector3 _strikePoint()
    {
        var body = _pos + (_fwd * TravelerBody.StrikeForward) + (_up * TravelerBody.StrikeUp);
        if (CameraFacing)
        {
            return body;
        }
        var m = Game.CameraNode.GlobalTransform;
        var look = Vector3.Create(m[8L], m[9L], m[10L]);
        if (look.Length2 < 1e-12)
        {
            return body;
        }
        look.Normalize();
        return AimDot.StrikePoint(Game.CameraPosition, look, _pos + (_up * TravelerBody.ChestAboveCenter), ahead: TravelerBody.StrikeForward);
    }

    /// <summary>
    /// La hoja del hacha como volumen (§5.14): barre del tajo a [t0] s al
    /// de [t1] s contra los volúmenes de lo cercano (troncos en pie,
    /// arbustos, matas, tocones y troncos caídos) y devuelve lo primero que
    /// toca y cuándo. La altura de la hoja la da la mira (§5.13).
    /// </summary>
    public (Target, double)? _bladeSweep(double t0, double t1)
    {
        var blade = new ChopBlade(center: _pos, up: _up, forward: _bladeAim().Forward, height: _bladeHeight);
        double s0 = ChopSwing.SweepAt(t0);
        double s1 = ChopSwing.SweepAt(t1);
        // El filo del hacha que se ve, pose por pose (§5.18), guiado hacia la
        // corteza que apuntas.
        long n = ChopBlade.StepsFor(s0, s1) * 3;
        (Vector3, Vector3, Vector3, Vector3) frame = _viewFrame();
        var shift = _chopShift(frame);
        var path = D.Build(new DartList<(double K, (Vector3, Vector3) Seg, double Sweep)>(), l97_ =>
        {
            for (long i = 0; i <= n; i++)
            {
                l97_.Add((K: (double)i / n, Seg: _edgeAt(t0 + (((t1 - t0) * i) / n), frame, shift), Sweep: s0 + (((s1 - s0) * i) / n)));
            }
        });
        BladeHit best = default;
        System.Func<BladeHit, Target> make = default;
        void offer((Vector3 A, Vector3 B, double Radius) v, System.Func<BladeHit, Target> build2)
        {
            var h2 = blade.SweepPath(path, v, edge: _filoEdge);
            if ((h2 is null) || ((best is not null) && h2.K >= best.K))
            {
                return;
            }
            best = h2;
            make = build2;
        }
        const double r = 1.22;
        _treeGrid.Near(_pos, r + 0.5, (ResourceNode n2) =>
        {
            if (!_trees.ContainsKey(n2.Id))
            {
                return;
            }
            if (n2.Kind == NodeKind.Tree)
            {
                if (!_world.TreeStanding(n2.Id, _age))
                {
                    return;
                }
                double rad = n2.TrunkRadius * n2.Scale;
                offer((A: n2.Base, B: n2.Base + (n2.Up.Normalized() * n2.Height), Radius: rad), (BladeHit h2) =>
                {
                    var o98_ = new Target(default(Target.CtorNode), n2, h2.Point, rad);
                    o98_.HitHeight = h2.Along;
                    return o98_;
                });
            }
            else if (n2.Kind == NodeKind.Bush)
            {
                if (_world.PresenceOf(n2.Id, _age).Show != NodeShow.Present)
                {
                    return;
                }
                double rad = n2.PickRadius * 0.8;
                offer((A: n2.Base, B: n2.Base + (n2.Up.Normalized() * n2.Height), Radius: rad), (BladeHit h2) =>
                {
                    var o99_ = new Target(default(Target.CtorNode), n2, h2.Point, n2.PickRadius);
                    o99_.HitHeight = h2.Along;
                    return o99_;
                });
            }
        });
        _smallGrid.Near(_pos, r, (ResourceNode n2) =>
        {
            // Con un tronco en la mira, la hierba alta no se roba el golpe.
            if (shift is not null)
            {
                return;
            }
            if ((n2.Kind != NodeKind.TallGrass) || (!_small.ContainsKey(n2.Id)))
            {
                return;
            }
            if (_world.PresenceOf(n2.Id, _age).Show != NodeShow.Present)
            {
                return;
            }
            offer((A: n2.Base, B: n2.Base + (n2.Up.Normalized() * (n2.Height * n2.Scale)), Radius: 0.08), (BladeHit h2) =>
            {
                var o100_ = new Target(default(Target.CtorNode), n2, h2.Point, 0.08);
                o100_.HitHeight = h2.Along;
                return o100_;
            });
        });
        foreach (long id in _nearStumps)
        {
            var fl = _world.Felled[id];
            if ((fl is null) || fl.Base.DistanceTo(_pos) > r)
            {
                continue;
            }
            if (_world.PresenceOf(id, _age).Show != NodeShow.Stump)
            {
                continue;
            }
            offer((A: fl.Base, B: fl.Base + (fl.Up * fl.CutHeight), Radius: fl.Radius), (BladeHit h2) => new Target(default(Target.CtorStump), id, fl, h2.Point, fl.Radius));
        }
        foreach (var l in _world.Logs.Values)
        {
            if (l.Center.DistanceTo(_pos) > (l.Length / 2L) + r)
            {
                continue;
            }
            var sim = _sims[l.Id];
            var c = (sim is { } t101_ ? t101_.Center : default(Vector3)) ?? l.Center;
            var ax = (sim is { } t102_ ? t102_.Axis : default(Vector3)) ?? l.Axis;
            var half = ax.Normalized() * (l.Length / 2L);
            offer((A: c - half, B: c + half, Radius: l.Radius), (BladeHit h2) => new Target(default(Target.CtorLog), l, h2.Point, l.Radius));
        }
        var h = best;
        System.Func<BladeHit, Target> build = make;
        if ((h is null) || (build is null))
        {
            return null;
        }
        var target = build(h);
        target.ByBlade = true;
        double at = t0 + (t1 - t0) * h.K;
        var line = ($"[tajo] {target.Kind.EnumName} {target.Id} " + $"altura {D.ToStringAsFixed(h.Along, 2L)} " + $"lado {D.ToStringAsFixed(((_sideOf(target) * 180L) / System.Math.PI), 0L)}° " + $"barrido {D.ToStringAsFixed(((h.Sweep * 180L) / System.Math.PI), 0L)}° " + $"en {D.ToStringAsFixed(at, 3L)} s");
        PrintLib.DebugPrint(line, default);
        if (HitLog is { } t103_) t103_(line);
        return (target, at);
    }

    /// <summary>
    /// Hacia dónde va el tajo y a qué altura lo pone la mira (§5.13): la
    /// vista desde los ojos del viajero; de frente (F3), el cuerpo.
    /// </summary>
    public ToolSweep _bladeAim()
    {
        var m = Game.CameraNode.GlobalTransform;
        var look = Vector3.Create(m[8L], m[9L], m[10L]);
        bool facing = CameraFacing || look.Length2 < 1e-12;
        if (!facing)
        {
            look.Normalize();
        }
        return new ToolSweep(center: _hands0, up: _up, forward: facing ? _fwd : look, eye: facing ? (Vector3)(null) : (Vector3)(_bodyEye), look: facing ? (Vector3)(null) : (Vector3)(look));
    }

    /// <summary>
    /// Cuánto sube (+) o baja el brazo para que el hacha vaya a la altura
    /// de la hoja (§5.14), desde el hombro a ~0,5 u.
    /// </summary>
    public double _bladeTilt
    {
        get => System.Math.Atan2(_bladeHeight - (TravelerBody.ChestAboveCenter + TravelerBody.FeetBelowCenter), 0.5);
    }

    /// <summary>
    /// Dónde está el filo del hacha a los [time] s del tajo (§5.17, dueño
    /// 2026-12-15: «todavía está por aproximación… el filo no toca el
    /// tronco»): pone el brazo y el torso del modelo como los pone la
    /// animación, lee la malla del hacha en la mano y los deja como
    /// estaban. Así pega solo lo que la hoja que se ve toca. Null sin
    /// modelo o sin el hacha colgada de la mano.
    /// </summary>
    public (Vector3, Vector3)? _filoAt(double time)
    {
        var axe = (_view is { } t104_ ? t104_.AxeInHand : default(Node));
        if ((axe is null) || (axe.Parent is null))
        {
            return null;
        }
        var t = Game.Traveler;
        ChopSwing.Pose(time, false, _filoPose);
        var s0 = t.Shoulders[0].Rotation;
        var e0 = t.Elbows[0].Rotation;
        var r0 = t.Torso.Rotation;
        var @base = (_torsoBase ??= r0);
        t.Shoulders[0].Rotation = Quaternion.AxisAngle(Vector3.Create(0.0, 1.0, 0.0), -_filoPose.Sweep) * Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), (-((System.Math.PI / 2L) + _bladeTilt)) * _filoPose.Raise - 0.2);
        t.Elbows[0].Rotation = Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), -0.25);
        t.Torso.Rotation = Quaternion.AxisAngle(Vector3.Create(0.0, 1.0, 0.0), -_filoPose.Twist) * @base;
        var g = axe.GlobalTransform;
        var a = g.Transformed3(_filoTop.Clone());
        var b = g.Transformed3(_filoBottom.Clone());
        t.Shoulders[0].Rotation = s0;
        t.Elbows[0].Rotation = e0;
        t.Torso.Rotation = r0;
        return (a, b);
    }

    /// <summary>
    /// El filo ahora (para las fotos y los registros): null sin tajo.
    /// Si ya tocó, el de ese instante.
    /// </summary>
    public (Vector3, Vector3)? FiloNow
    {
        get => (_swingT < 0L) ? ((Vector3, Vector3)?)(null) : ((Vector3, Vector3)?)(_filoAt((_swingLanded && (_swingTool is null)) ? _swingHitAt : _swingT));
    }

    /// <summary>
    /// El tronco de [t] como segmento con radio, si es de talar: un árbol en
    /// pie (hasta donde corta el hacha), un tocón o un tronco caído.
    /// </summary>
    public (Vector3 A, Vector3 B, double Radius)? _woodOf(Target t)
    {
        switch (_chopKind(t))
        {
            case var c105_ when c105_ == ChopAimKind.Tree:
                var n = t.Node;
                var up = n.Up.Normalized();
                // Entre lo más bajo y lo más alto que alcanza el hacha (§5.13).
                var feet = _pos - (_up * TravelerBody.FeetBelowCenter);
                double rel = (n.Base - feet).Dot(_up);
                double along = up.Dot(_up);
                double at(double h)
                {
                    return D.Clamp((double)((h - rel) / System.Math.Max(0.2, along)), 0.0, n.Height);
                }
                return (A: n.Base + (up * at(ToolSweep.MinHeight)), B: n.Base + (up * at(ToolSweep.MaxHeight)), Radius: n.TrunkRadius * n.Scale);
            case var c106_ when c106_ == ChopAimKind.Stump:
                var f = t.Felled;
                return (A: f.Base, B: f.Base + (f.Up * f.CutHeight), Radius: f.Radius);
            case var c107_ when c107_ == ChopAimKind.Log:
                var l = t.Log;
                var s = _sims[l.Id];
                var c = (s is { } t108_ ? t108_.Center : default(Vector3)) ?? l.Center;
                var half = ((s is { } t109_ ? t109_.Axis : default(Vector3)) ?? l.Axis).Normalized() * (l.Length / 2L);
                return (A: c - half, B: c + half, Radius: l.Radius);
            case var c110_ when c110_ == ChopAimKind.Other:
                return null;
            default: throw new DartStateError("switch");
        }
    }

    public Vector3 _bodyEye
    {
        get => _hands0 + (_up * TravelerBody.EyeAboveCenter());
    }

    /// <summary>El punto de la corteza de [t] al que va el filo (§5.18).</summary>
    public Vector3 _barkOf(Target t)
    {
        (Vector3 A, Vector3 B, double Radius)? w = _woodOf(t);
        if (w is null)
        {
            return null;
        }
        return ChopAim.Bark(w.Value.A, w.Value.B, w.Value.Radius, t.Point, _bodyEye);
    }

    /// <summary>El paso corto hacia lo que apuntas, para que el filo llegue (§5.18).</summary>
    public void _planStepIn()
    {
        _stepIn = null;
        _aimFrom = null;
        var t = _swingTarget;
        Vector3 bark = (t is null) ? (Vector3)(null) : (Vector3)(_barkOf(t));
        if (bark is null)
        {
            return;
        }
        double? s = ChopAim.Step(_bodyEye, bark, _up);
        if ((s is null) || (s.Value == 0))
        {
            return;
        }
        var to = bark - _pos;
        to.Sub(_up * to.Dot(_up));
        if (to.Length2 < 1e-10)
        {
            return;
        }
        _stepIn = to.Normalized() * s.Value;
    }

    /// <summary>
    /// Los ejes de la vista (derecha, arriba, adelante) y el ojo: los de la
    /// cámara en 1.ª persona; en 3.ª, los del cuerpo hacia donde miras.
    /// </summary>
    public (Vector3, Vector3, Vector3, Vector3) _viewFrame()
    {
        var m = Game.CameraNode.GlobalTransform;
        bool first = Game.FirstPersonAmount > 0.5;
        var f = Vector3.Create(m[8L], m[9L], m[10L]);
        if (CameraFacing || f.Length2 < 1e-12)
        {
            f = _fwd.Clone();
        }
        f.Normalize();
        Vector3 u = first ? Vector3.Create(m[4L], m[5L], m[6L]) : _up.Clone();
        u.Sub(f * u.Dot(f));
        if (u.Length2 < 1e-8)
        {
            u = _fwd - (f * _fwd.Dot(f));
        }
        u.Normalize();
        var r = u.Cross(f);
        r.Normalize();
        return (r, u, f, first ? Game.CameraPosition.Clone() : _bodyEye);
    }

    /// <summary>
    /// Cuánto se guía la mano para que el filo pase por la corteza que
    /// apuntas (ejes de la cámara, §5.18). Null sin nada que talar.
    /// </summary>
    public Vector3 _chopShift((Vector3, Vector3, Vector3, Vector3) frame)
    {
        var t = _swingTarget;
        if ((t is null) || (_swingTool is not null) || _swingT < 0L)
        {
            return null;
        }
        // Lo tocado manda: el filo se queda clavado ahí.
        var bark = (_swingBark ??= _barkOf(t));
        if (bark is null)
        {
            return null;
        }
        var (r, u, f, eye) = frame;
        var v = bark - eye;
        double d = v.Length;
        if (d > ChopAim.Reach)
        {
            v.Scale(ChopAim.Reach / d);
        }
        var at = Vector3.Create(v.Dot(r), v.Dot(u), v.Dot(f));
        // Hasta el fin de la carga la mano sigue al blanco; después, solo un
        // poco: si giras mucho, el filo pasa de largo.
        var from = _aimFrom;
        if (_swingT <= ChopSwing.CutFrom || (from is null))
        {
            _aimFrom = at.Clone();
        }
        else
        {
            double dx = at.X - from.X;
            double dy = at.Y - from.Y;
            double off = System.Math.Sqrt(dx * dx + dy * dy);
            if (off > ChopAim.Follow)
            {
                double k2 = ChopAim.Follow / off;
                at.X = from.X + dx * k2;
                at.Y = from.Y + dy * k2;
            }
        }
        double k = HandView.ViewStretch(Game.FovY);
        ChopSwing.Pose(ChopSwing.ImpactAt, false, _aimPose);
        var (a, b) = HandView.AxeEdge(_aimPose, overhead: _chopDown);
        return Vector3.Create((at.X / k) - ((a.X + b.X) / 2L), (at.Y / k) - ((a.Y + b.Y) / 2L), at.Z - ((a.Z + b.Z) / 2L));
    }

    /// <summary>
    /// A un tronco caído se le pega de arriba abajo, como partiendo leña: de
    /// lado, el filo lo encontraba lejos de donde apuntas (§5.18.2).
    /// </summary>
    public bool _chopDown
    {
        get => (_swingTarget is { } t111_ ? t111_.Kind : default(TargetKind)) == TargetKind.Log;
    }

    /// <summary>El filo que se ve, a los [time] s del tajo, en el mundo (§5.18).</summary>
    public (Vector3, Vector3) _edgeAt(double time, (Vector3, Vector3, Vector3, Vector3) frame, Vector3 shift)
    {
        ChopSwing.Pose(time, false, _filoPose);
        var (a, b) = HandView.AxeEdge(_filoPose, shift: shift, stretch: HandView.ViewStretch(Game.FovY), overhead: _chopDown);
        var (r, u, f, eye) = frame;
        Vector3 w(Vector3 p)
        {
            return eye + (r * p.X) + (u * p.Y) + (f * p.Z);
        }
        return (w(a), w(b));
    }

    /// <summary>
    /// El lado del golpe alrededor del tronco (§5.14): donde entró el filo
    /// si lo tocó la hoja; si no, desde donde está el viajero.
    /// </summary>
    public double _sideOf(Target t)
    {
        var n = t.Node;
        if (n is null)
        {
            return 0.0;
        }
        return WorldAuthorityLib.AngleAround(n.Base, n.Up, t.ByBlade ? t.Point : _pos);
    }

    /// <summary>
    /// Lo que la hoja del hacha toca en su barrido (§5.13): árboles en pie,
    /// arbustos, matas, tocones y troncos caídos. Gana lo más centrado en el
    /// arco; a la par, lo más cerca.
    /// </summary>
    public Target _sweep(bool quiet = false)
    {
        var m = Game.CameraNode.GlobalTransform;
        var look = Vector3.Create(m[8L], m[9L], m[10L]);
        bool facing = CameraFacing || look.Length2 < 1e-12;
        if (!facing)
        {
            look.Normalize();
        }
        // Hacia donde mira la cámara (de frente, F3: hacia donde mira el
        // cuerpo). La altura del tajo (§5.13) es la de la vista desde los
        // ojos del viajero, no desde la cámara: en 3.ª persona la cámara va
        // atrás y arriba, y su rayo caía al pie del tronco. Mirar arriba pega
        // alto; mirar abajo, al pie.
        var sweep = new ToolSweep(center: _hands0, up: _up, forward: facing ? _fwd : look, eye: facing ? (Vector3)(null) : (Vector3)(_bodyEye), look: facing ? (Vector3)(null) : (Vector3)(look));
        Target best = default;
        double bestOff = DartDouble.Infinity;
        double bestDist = DartDouble.Infinity;
        void offer(ToolHit h, System.Func<Target> make)
        {
            if (h is null)
            {
                return;
            }
            double d = h.Point.DistanceTo(_pos);
            if (h.Off > bestOff + 1e-6 || (h.Off > bestOff - 1e-6 && d >= bestDist))
            {
                return;
            }
            var o112_ = make();
            o112_.HitHeight = h.Height;
            best = o112_;
            bestOff = h.Off;
            bestDist = d;
        }
        const double r = 1.2;
        _treeGrid.Near(_pos, r + 0.5, (ResourceNode n) =>
        {
            if (!_trees.ContainsKey(n.Id))
            {
                return;
            }
            if (n.Kind == NodeKind.Tree)
            {
                if (!_world.TreeStanding(n.Id, _age))
                {
                    return;
                }
                var h = sweep.Trunk(n.Base, n.Up, n.TrunkRadius * n.Scale, n.Height);
                offer(h, () => new Target(default(Target.CtorNode), n, h.Point, n.TrunkRadius * n.Scale));
            }
            else if (n.Kind == NodeKind.Bush)
            {
                if (_world.PresenceOf(n.Id, _age).Show != NodeShow.Present)
                {
                    return;
                }
                var h = sweep.Round(n.Base, n.PickRadius * 0.8, n.Height);
                offer(h, () => new Target(default(Target.CtorNode), n, h.Point, n.PickRadius));
            }
        });
        _smallGrid.Near(_pos, r, (ResourceNode n) =>
        {
            if ((n.Kind != NodeKind.TallGrass) || (!_small.ContainsKey(n.Id)))
            {
                return;
            }
            if (_world.PresenceOf(n.Id, _age).Show != NodeShow.Present)
            {
                return;
            }
            var h = sweep.Round(n.Base, 0.08, n.Height * n.Scale);
            offer(h, () => new Target(default(Target.CtorNode), n, h.Point, 0.08));
        });
        foreach (long id in _nearStumps)
        {
            var fl = _world.Felled[id];
            if ((fl is null) || fl.Base.DistanceTo(_pos) > r)
            {
                continue;
            }
            if (_world.PresenceOf(id, _age).Show != NodeShow.Stump)
            {
                continue;
            }
            var top = fl.Base + (fl.Up * fl.CutHeight);
            var h = sweep.Segment(fl.Base, top, fl.Radius);
            offer(h, () => new Target(default(Target.CtorStump), id, fl, h.Point, fl.Radius));
        }
        foreach (var l in _world.Logs.Values)
        {
            if (l.Center.DistanceTo(_pos) > (l.Length / 2L) + r)
            {
                continue;
            }
            var sim = _sims[l.Id];
            var c = (sim is { } t113_ ? t113_.Center : default(Vector3)) ?? l.Center;
            var a = (sim is { } t114_ ? t114_.Axis : default(Vector3)) ?? l.Axis;
            var half = a.Normalized() * (l.Length / 2L);
            var h = sweep.Segment(c - half, c + half, l.Radius);
            offer(h, () => new Target(default(Target.CtorLog), l, h.Point, l.Radius));
        }
        var b = best;
        if ((b is not null) && (!quiet))
        {
            var line = ($"[tajo] {b.Kind.EnumName} {b.Id} " + $"altura {D.S((b.HitHeight is { } t115_ ? D.ToStringAsFixed(t115_, 2L) : default(string)))} " + $"fuera {D.ToStringAsFixed(((bestOff * 180L) / System.Math.PI), 0L)}° " + $"a {D.ToStringAsFixed(bestDist, 2L)} u");
            PrintLib.DebugPrint(line, default);
            if (HitLog is { } t116_) t116_(line);
        }
        return b;
    }

    /// <summary>
    /// La altura de la muesca abierta del árbol [id], o la de su corte si ya
    /// cayó (§5.13; para `--foto-tala`). Null: ni muesca ni corte.
    /// </summary>
    public double? CutHeightOf(long id)
    {
        return (_world.Felled[id] is { } t118_ ? ((double?)t118_.CutHeight) : default(double?)) ?? (_world.Hits[id] is { } t117_ ? t117_.Height : default(double?));
    }

    /// <summary>Dónde se ve el suelto [id] (§6.1), para las pruebas.</summary>
    public Vector3 DropShownAt(long id)
    {
        return (_view is { } t120_ ? t120_.DropShownAt(id) : default(Vector3));
    }

    /// <summary>
    /// Lo que se golpea por la mira aunque la hoja no lo barra: lo chico del
    /// suelo (rama, guijarro), que el tajo recoge como la E.
    /// Qué es [t] para el hacha (`recursos.md` §5.17.1).
    /// </summary>
    public ChopAimKind _chopKind(Target t)
    {
        return ((ChopAimKind)(t.Kind switch
        {
            var c121_ when c121_ == TargetKind.Log => ChopAimKind.Log,
            var c122_ when c122_ == TargetKind.Stump => ChopAimKind.Stump,
            var c123_ when c123_ == TargetKind.Node && ((t.Node.Kind == NodeKind.Tree) && _world.TreeStanding(t.Node.Id, _age)) => ChopAimKind.Tree,
            _ => ChopAimKind.Other,
        }));
    }

    public static bool _hitByAim(Target t)
    {
        return (t.Kind == TargetKind.Node) && ((t.Node.Kind == NodeKind.Branch) || (t.Node.Kind == NodeKind.Pebble) || (t.Node.Kind == NodeKind.Flint));
    }

    public void _hit(Target t)
    {
        var view = _view;
        var @out = (_pos - t.Point);
        @out.Sub(_up * (_pos - t.Point).Dot(_up));
        if (@out.Length2 > 1e-8)
        {
            @out.Normalize();
        }
        switch (t.Kind)
        {
            case var c125_ when c125_ == TargetKind.Node:
                var n = t.Node;
                if ((n.Kind == NodeKind.Branch) || (n.Kind == NodeKind.Pebble) || (n.Kind == NodeKind.Flint))
                {
                    _interactTap(t);
                    return;
                }
                if (n.Kind == NodeKind.Rock)
                {
                    _hitRock(t, n, @out);
                    return;
                }
                // En un árbol, las astillas salen de donde entró el filo (§5.14).
                var axis = n.Base + (n.Up * (t.HitHeight ?? n.HitHeight));
                if ((n.Kind == NodeKind.Tree) && t.ByBlade)
                {
                    var side = t.Point - axis;
                    side.Sub(_up * side.Dot(_up));
                    if (side.Length2 > 1e-8)
                    {
                        @out.SetFrom(side.Normalized());
                    }
                }
                Vector3 chipAt = (n.Kind == NodeKind.Tree) ? (t.ByBlade ? t.Point : axis + (@out * (n.TrunkRadius * n.Scale))) : t.Point;
                view.Particles.Chips(chipAt, @out, _up, color: (n.Kind == NodeKind.Tree) ? (Vector3)(null) : (Vector3)(Vector3.Create(0.35, 0.5, 0.22)));
                if (n.Kind == NodeKind.Tree)
                {
                    _chopSound(n.Id, ChoppingLib.HitsFor(n));
                    _treeJolt[n.Id] = (At: _age, Dir: -@out);
                    // La copa acusa el golpe: caen 4–8 hojas, el doble en el último
                    // tercio de los golpes (`primera_persona.md` §5.2).
                    double depth = (_world.Hits[n.Id] is { } t126_ ? t126_.Depth(ChoppingLib.HitsFor(n)) : default(double?)) ?? 0.0;
                    double h = n.Height;
                    view.Particles.Leaves(n.Base + (n.Up * (h * 0.7)), h * 0.25, n.Up, (4 + (D.Mod((n.Id + D.Round((depth * 97L))), 5))) * ((depth > 0.66) ? 2L : 1L), color: n.IsPine ? (Vector3)(Vector3.Create(0.2, 0.38, 0.2)) : (Vector3)(null));
                }
                else if (n.Kind == NodeKind.Bush)
                {
                    var had = _world.Hits[n.Id];
                    bool cut = (((had is null) || had.Healed(_age)) ? 0.0 : had.Damage) + _power >= ChopTuning.BushHits;
                    _bushFx(n, -@out, hard: true, cut: cut);
                    // Lo que suelta vuela a la mano, como al recoger (§5.9).
                    _pickFrom[$"n{n.Id}"] = t.Point.Clone();
                }
                _request(D.Build(new DartMap<string, object>(), l127_ =>
                {
                    l127_["k"] = "golpe";
                    l127_["n"] = n.Id;
                    l127_["node"] = WorldAuthorityLib.NodeJson(n);
                    l127_["a"] = _sideOf(t);
                    l127_["d"] = _power;
                    if (t.HitHeight is not null)
                    {
                        l127_["y"] = t.HitHeight;
                    }
                }));
                break;
            case var c128_ when c128_ == TargetKind.Stump:
                var f = t.Felled;
                view.Particles.Chips(t.Point, @out, _up);
                _chopSoundFor(f.StumpHits, ChopTuning.StumpHits);
                _request(new DartMap<string, object>
                {
                    { "k", "golpe" },
                    { "n", t.Id },
                    { "node", WorldAuthorityLib.NodeJson(new ResourceNode(id: t.Id, kind: NodeKind.Tree, @base: f.Base, up: f.Up, height: f.Height, trunkRadius: f.Radius, species: f.Pine ? 0L : 1L)) },
                    { "a", WorldAuthorityLib.AngleAround(f.Base, f.Up, _pos) },
                    { "d", _power },
                });
                break;
            case var c129_ when c129_ == TargetKind.Log:
                var l = t.Log;
                view.Particles.Chips(t.Point, @out, _up);
                _chopSoundFor(l.Hits, l.Short ? ChopTuning.LogHits : ChopTuning.SplitHits);
                var sim = _sims[l.Id];
                if (sim is { } t130_) t130_.Wake();
                // El tronco acusa el golpe: un sacudón corto (§5.17.1).
                _logJolt[l.Id] = (At: _age, Dir: -@out);
                _request(D.Build(new DartMap<string, object>(), l131_ =>
                {
                    l131_["k"] = "golpeTronco";
                    l131_["l"] = l.Id;
                    l131_["a"] = WorldAuthorityLib.AngleAround(t.Point, t.Point.Normalized(), _pos);
                    l131_["d"] = _power;
                    if (sim is not null)
                    {
                        l131_["c"] = WorldChangesLib.VecJson(sim.Center);
                    }
                    if (sim is not null)
                    {
                        l131_["x"] = WorldChangesLib.VecJson(sim.Axis);
                    }
                }));
                break;
            case var c132_ when c132_ == TargetKind.Drop:
            case var c133_ when c133_ == TargetKind.Placed:
                break;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>
    /// Un golpe de pico a una piedra del mundo (`recursos.md` §5.12):
    /// lascas grises de su color desde donde pegó, el «tock» de piedra y
    /// el pedido. Con el hacha no se pica.
    /// </summary>
    public void _hitRock(Target t, ResourceNode n, Vector3 @out)
    {
        if (!_pickInHand)
        {
            _toast("Necesitas un pico");
            return;
        }
        RockHits++;
        var view = _view;
        var at = n.Base + (n.Up * (n.Height * 0.45)) + (((@out.Length2 > 1e-8) ? @out : _fwd * (-1.0)) * (0.95 * n.Scale));
        var color = (SceneryRenderer.Current is { } t134_ ? t134_.Breaks.StoneColor(n.Id) : default(Vector3)) ?? Vector3.All(0.45);
        view.Particles.Chips(at, @out, _up, color: color, count: 8L, speed: 0.7, size: 2.0);
        var h = _world.Chipped[n.Id];
        bool last = ((h is { } t135_ ? ((double?)t135_.Damage) : default(double?)) ?? 0.0) + _power >= ChoppingLib.HitsFor(n);
        GameSounds.Combat(SfxKind.HitHard, gain: 0.65, pitch: last ? 0.75 : 0.9);
        GameSounds.Combat(SfxKind.Thump, gain: last ? 0.9 : 0.45);
        _request(new DartMap<string, object>
        {
            { "k", "golpe" },
            { "n", n.Id },
            { "node", WorldAuthorityLib.NodeJson(n) },
            { "a", WorldAuthorityLib.AngleAround(n.Base, n.Up, _pos) },
            { "d", _power },
            { "p", WorldChangesLib.VecJson(at) },
        });
    }

    /// <summary>
    /// El «tock» de la madera (§5.10): agudo en cada golpe y grave en el
    /// que lo termina.
    /// </summary>
    public void _chopSound(long treeId, long need)
    {
        _chopSoundFor(_world.Hits[treeId], need);
    }

    public void _chopSoundFor(HitState h, long need)
    {
        double done = ((h is null) || h.Healed(_age)) ? 0.0 : h.Damage;
        bool last = done + 1L >= need;
        GameSounds.Combat(SfxKind.HitHard, gain: 0.7, pitch: last ? 0.8 : 1.25);
        GameSounds.Combat(SfxKind.Thump, gain: last ? 0.9 : 0.45);
    }

    /// <summary>La barra de golpes del aviso (§5.10): «▰▰▱▱▱».</summary>
    public string _bar(HitState h, long need)
    {
        long done = ((h is null) || h.Healed(_age)) ? 0L : D.Clamp(D.Floor(h.Damage), 0L, need);
        return $"{DartString.Repeat("▰", done)}{DartString.Repeat("▱", (need - done))}";
    }

    /// <summary>
    /// E apretada: devuelve true si la fase 3 la usó (si no, sigue siendo
    /// montar o llamar al ave).
    /// </summary>
    public bool InteractDown()
    {
        if (((bool)(object)Open.Value) || _sleepT >= 0L)
        {
            return false;
        }
        if ((OnInteractFirst is { } t136_ ? t136_() : default(bool?)) ?? false)
        {
            return true;
        }
        if ((_sittingAt is not null) || (_lyingOn is not null))
        {
            _standUp();
            return true;
        }
        var t = _target;
        if (t is null)
        {
            // La misma regla que el aviso (`InteractChoice`): lo que dice el
            // aviso es lo que hace la E.
            switch (_choice)
            {
                case var c137_ when c137_ == InteractChoice.Focus:
                    // El objetivo es de otro sistema (§5.1): solo su acción.
                    _focus.Act();
                    return true;
                case var c138_ when c138_ == InteractChoice.Approach:
                    // Algo delante pero lejos («acércate»): la E no hace nada; no
                    // cae en llamar al ave (`mount.md` §15).
                    return true;
                case var c139_ when c139_ == InteractChoice.Call:
                case var c140_ when c140_ == InteractChoice.Target:
                    // Llamar al ave (si está lejos): lo hace el juego.
                    return false;
                default: throw new DartStateError("switch");
            }
        }
        bool needsHold = ((t.Kind == TargetKind.Node) && (t.Node.Kind == NodeKind.TallGrass)) || (t.Kind == TargetKind.Placed);
        if (needsHold)
        {
            _holdTarget = t;
            _holdT = 0.0;
            _holdDone = false;
            return true;
        }
        _interactTap(t);
        return true;
    }

    public void InteractUp()
    {
        var t = _holdTarget;
        _holdTarget = null;
        if ((t is null) || _holdDone)
        {
            return;
        }
        // E corto sobre una pieza: sentarse o acostarse.
        if (t.Kind == TargetKind.Placed)
        {
            var p = t.Placed;
            if (p.Type == Items.Fogata)
            {
                _sit(p);
            }
            else if (p.Type == Items.Lecho)
            {
                _lie(p);
            }
            else
            {
                if (OnPlacedTap is { } t141_) t141_(p);
            }
        }
        _holdT = -1.0;
    }

    public void _updateHold(double dt)
    {
        var t = _holdTarget;
        if ((t is null) || _holdDone)
        {
            return;
        }
        if (!t.Same(_target))
        {
            _holdTarget = null;
            _holdT = -1.0;
            return;
        }
        _holdT += dt;
        double need = (t.Kind == TargetKind.Placed) ? 1.0 : 0.5;
        if (_holdT < need)
        {
            return;
        }
        _holdDone = true;
        _holdT = -1.0;
        if (t.Kind == TargetKind.Placed)
        {
            _request(new DartMap<string, object> { { "k", "desarmar" }, { "i", t.Id } });
        }
        else
        {
            _crouchT = 0.0;
            _pickFrom[$"n{t.Id}"] = t.Point.Clone();
            _request(_takeRequest(t.Node));
        }
    }

    public void _interactTap(Target t)
    {
        switch (t.Kind)
        {
            case var c142_ when c142_ == TargetKind.Node:
                var n = t.Node;
                _crouchT = 0.0;
                if (n.Kind == NodeKind.Bush)
                {
                    // Ya sacudido: sin fruta a la vista y sin aviso (§5.7.1).
                    if (!_world.CanShake(n.Id, _age))
                    {
                        return;
                    }
                    var toward = n.Base - _pos;
                    toward.Sub(_up * toward.Dot(_up));
                    _bushFx(n, toward.Length2 > 1e-8 ? toward.Normalized() : _fwd, hard: false, cut: false);
                }
                else if (n.Kind == NodeKind.Tree)
                {
                    // Con el hacha, el aviso ya dice «Clic  Talar»: la E calla
                    // (`ui.md` §12, punto 3).
                    if (!_axeInHand)
                    {
                        _toast("Necesitas un hacha");
                    }
                    return;
                }
                else if (n.Kind == NodeKind.Rock)
                {
                    if (!_pickInHand)
                    {
                        _toast("Necesitas un pico");
                    }
                    return;
                }
                _pickFrom[$"n{n.Id}"] = t.Point.Clone();
                _request(_takeRequest(n));
                break;
            case var c143_ when c143_ == TargetKind.Drop:
                _crouchT = 0.0;
                _pickDrop(t.Drop);
                break;
            case var c144_ when c144_ == TargetKind.Placed:
                var p = t.Placed;
                if (p.Type == Items.Fogata)
                {
                    _sit(p);
                }
                else if (p.Type == Items.Lecho)
                {
                    _lie(p);
                }
                else
                {
                    if (OnPlacedTap is { } t145_) t145_(p);
                }
                break;
            case var c146_ when c146_ == TargetKind.Stump:
            case var c147_ when c147_ == TargetKind.Log:
                if (!_axeInHand)
                {
                    _toast("Necesitas un hacha");
                }
                break;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>
    /// Pedido de tomar [n]. Una rama bajo la copa de un árbol en pie lleva
    /// su especie (`bajo`): a veces trae su semilla (§5.16).
    /// </summary>
    public DartMap<string, object> _takeRequest(ResourceNode n)
    {
        long? under = default;
        if (n.Kind == NodeKind.Branch)
        {
            double best = TreeSeeds.CrownReach;
            foreach (var t in _trees.Values)
            {
                if (t.Kind != NodeKind.Tree)
                {
                    continue;
                }
                double d = t.Base.DistanceTo(n.Base);
                if (d < best && _world.TreeStanding(t.Id, _age))
                {
                    best = d;
                    under = t.Species;
                }
            }
        }
        return D.Build(new DartMap<string, object>(), l148_ =>
        {
            l148_["k"] = "tomar";
            l148_["n"] = n.Id;
            l148_["node"] = WorldAuthorityLib.NodeJson(n);
            if (under is { } t149_) l148_["bajo"] = t149_;
        });
    }

    public void _pickDrop(DropRecord d, Vector3 shownAt = null)
    {
        if (Inventory.RoomFor(d.Item) <= 0)
        {
            _toast("Mochila llena");
            return;
        }
        double? at = _asked.Get(d.Id);
        if ((at is not null) && _clock - at.Value < 2L)
        {
            return;
        }
        _asked[d.Id] = _clock;
        _pickFrom[$"i{d.Id}"] = ((shownAt ?? (_view is { } t150_ ? t150_.DropShownAt(d.Id) : default(Vector3))) ?? d.Position).Clone();
        _request(new DartMap<string, object> { { "k", "recoger" }, { "i", d.Id } });
    }

    // ── Fogata y lecho (§7.5, §7.6, §9.3) ─────────────────────────────
    public void _sit(PlacedRecord p)
    {
        _sittingAt = p.Id;
    }

    /// <summary>
    /// R mirando una fogata: la fija como punto de reaparición, con el
    /// aviso de confirmación (`recursos.md` §9.4). False si no miras una.
    /// </summary>
    public bool FixRespawnHere()
    {
        var t = _target;
        if ((t is null) || (t.Kind != TargetKind.Placed) || (t.Placed.Type != Items.Fogata))
        {
            return false;
        }
        if (_respawn.IsCurrent(t.Placed.Id, ((a0) => _world.Placed.ContainsKey(a0))))
        {
            _toast("Ya reapareces aquí");
            return true;
        }
        _setRespawn(t.Placed);
        return true;
    }

    /// <summary>
    /// El brote o arbolito plantado más cerca de [at] (a menos de 0,6 u) y
    /// al alcance [reach] de [me], o null (§5.16).
    /// </summary>
    public PlantedTree SaplingAt(Vector3 at, Vector3 me, double reach)
    {
        PlantedTree best = default;
        double bestD = 0.6;
        foreach (var t in _world.Planted.Values)
        {
            if (t.IsAdult(_age))
            {
                continue;
            }
            double d = t.Position.DistanceTo(at);
            if (d < bestD && t.Position.DistanceTo(me) <= reach + 0.6)
            {
                bestD = d;
                best = t;
            }
        }
        return best;
    }

    /// <summary>
    /// Riega el plantado [id] (una carga de la regadera la gasta quien
    /// llama). False si ya no está o ya es árbol.
    /// </summary>
    public bool WaterSapling(long id)
    {
        var t = _world.Planted[id];
        if ((t is null) || t.IsAdult(_age))
        {
            return false;
        }
        _request(new DartMap<string, object> { { "k", "regarArbol" }, { "i", id } });
        var up = t.Position.Normalized();
        if (_view is { } t152_) t152_.Particles.Chips(t.Position + (up * 0.12), D.Also(t.Up.Cross((System.Math.Abs(up.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 0.0, 1.0)), o153_ => { o153_.Normalize(); }), up, color: Vector3.Create(0.6, 0.8, 1.0));
        return true;
    }

    /// <summary>Pone [n] de [id] en la última casilla de la barra y la elige.</summary>
    public void DebugHold(string id, long n)
    {
        const long slot = 7;
        Inventory.Slots[slot] = new ItemStack(id, n);
        Inventory.Revision++;
        Selected.Value = slot;
        _invChanged();
    }

    /// <summary>Adelanta el reloj del mundo [seconds] (como dormir, solo).</summary>
    public void DebugAdvanceAge(double seconds)
    {
        _age += seconds;
    }

    /// <summary>
    /// Un hachazo al árbol [id] (como el golpe de la hoja, §5.13), si está
    /// cerca. False si no hay tal árbol.
    /// </summary>
    public bool DebugChop(long id)
    {
        var n = _trees[id];
        if (n is null)
        {
            return false;
        }
        _request(new DartMap<string, object>
        {
            { "k", "golpe" },
            { "n", id },
            { "a", WorldAuthorityLib.AngleAround(n.Base, n.Up, _pos) },
            { "d", 1.0 },
            { "node", WorldAuthorityLib.NodeJson(n) },
        });
        return true;
    }

    /// <summary>El árbol [id] está en pie (no talado ni brote).</summary>
    public bool TreeStandingDebug(long id)
    {
        return _world.TreeStanding(id, _age) && (_world.PresenceOf(id, _age).Show == NodeShow.Present);
    }

    /// <summary>Lo plantado en este mundo.</summary>
    public IEnumerable<PlantedTree> Planted
    {
        get => _world.Planted.Values;
    }

    /// <summary>Las semillas sueltas en el suelo (id del objeto → cuántas).</summary>
    public DartMap<string, long> SeedDrops
    {
        get
        {
            var @out = new DartMap<string, long>();
            foreach (var d in _world.Drops.Values)
            {
                if (TreeSeeds.SpeciesOf(d.Item) is not null)
                {
                    @out[d.Item] = (@out.Get(d.Item) ?? 0) + d.Count;
                }
            }
            return @out;
        }
    }

    /// <summary>La fogata o lecho donde reaparecerías (null: el prado inicial).</summary>
    public global::Worldloom.Features.Camp.Domain.RespawnSpot RespawnSpot
    {
        get => _respawn.Current(((a0) => _world.Placed.ContainsKey(a0)));
    }

    public void _lie(PlacedRecord p)
    {
        _lyingOn = p.Id;
        _setRespawn(p);
        _sendBed(true);
        if (!Night.IsNight(_cycle, _up, Game.WorldTime))
        {
            _toast("Solo se puede dormir de noche");
        }
    }

    public void _standUp()
    {
        _sittingAt = null;
        if (_lyingOn is not null)
        {
            _lyingOn = null;
            _sendBed(false);
        }
    }

    public void _setRespawn(PlacedRecord p)
    {
        long? seed = _seed;
        if (seed is null)
        {
            return;
        }
        if (_respawn.IsCurrent(p.Id, ((a0) => _world.Placed.ContainsKey(a0))))
        {
            return;
        }
        _respawn.Set(new global::Worldloom.Features.Camp.Domain.RespawnSpot(p.Id, p.Type, p.Position, p.Up));
        if (_owner.Mine)
        {
            _store.SaveRespawn(seed.Value, _respawn.ToJson());
        }
        _toast((p.Type == Items.Fogata) ? "Punto de reaparición guardado" : "Reaparecerás aquí");
    }

    public void _updateRest(double dt)
    {
        long? sit = _sittingAt;
        long? lie = _lyingOn;
        if (sit is not null)
        {
            var p = _world.Placed[sit.Value];
            if ((p is null) || p.Position.DistanceTo(_pos) > 2L || (!_grounded))
            {
                _sittingAt = null;
            }
            else
            {
                Game.Health.Step(dt * 2L);
                // 3× más rápido (el juego ya suma 1×)
                // Descansar ya no fija la reaparición: se fija con R (§9.4).
            }
        }
        if ((lie is not null) && (!_world.Placed.ContainsKey(lie.Value)))
        {
            _standUp();
        }
        _checkSleep();
    }

    public void _sendBed(bool on)
    {
        _votes.Set(_me, on);
        if (Coop.Session is { } t154_) t154_.SendGame(new DartMap<string, object> { { "k", "f3cama" }, { "j", _me }, { "on", on } });
    }

    public IEnumerable<string> _room
    {
        get => D.Build(new DartList<string>(), l155_ =>
        {
            l155_.Add(_me);
            foreach (long id in (Coop.Session is { } t156_ ? t156_.Players.Keys : default(IEnumerable<long>)) ?? new DartList<long>())
            {
                l155_.Add($"{id}");
            }
        });
    }

    /// <summary>
    /// Anfitrión (o solo): si todos están acostados y es de noche, pasa la
    /// noche.
    /// </summary>
    public void _checkSleep()
    {
        if ((!_authorityHere) || _sleepT >= 0L)
        {
            return;
        }
        if (!_votes.Everyone(_room))
        {
            return;
        }
        if (!Night.IsNight(_cycle, _up, Game.WorldTime))
        {
            return;
        }
        double to = Night.WakeTime(_cycle, _up, Game.WorldTime);
        double delta = to - Game.WorldTime;
        if (Coop.Session is { } t157_) t157_.SendGame(new DartMap<string, object> { { "k", "f3dormir" }, { "tiempo", to }, { "delta", delta } });
        _startSleep(to, delta);
    }

    public void _startSleep(double to, double delta)
    {
        _sleepT = 0.0;
        _sleepTo = to;
        _sleepDelta = delta;
    }

    public void _updateSleep(double dt)
    {
        if (_sleepT < 0L)
        {
            return;
        }
        double before = _sleepT;
        _sleepT += dt;
        // 1,5 s a negro, 2 s quieto, 1,5 s de vuelta (§9.3).
        if (before < 1.5 && _sleepT >= 1.5)
        {
            Game.SetWorldTime(_sleepTo);
            _age += _sleepDelta;
            _worldDirty = true;
            _votes.InBed.Clear();
            _lyingOn = null;
            _scanAt = null;
        }
        SleepFade.Value = (_sleepT < 1.5) ? _sleepT / 1.5 : (_sleepT < 3.5) ? 1.0 : D.Clamp((double)(1L - ((_sleepT - 3.5) / 1.5)), 0.0, 1.0);
        if (_sleepT >= 5L)
        {
            _sleepT = -1.0;
            SleepFade.Value = 0.0;
        }
    }

    /// <summary>P: empieza a volver a la fogata (`volver_a_la_fogata.md`).</summary>
    public void StartRecall()
    {
        var rider = Game.LocalState.Rider;
        var r = _recall.Start(at: rider.Position, health: Game.Health.Value, grounded: rider.IsGrounded && (!rider.InWater), mounted: Game.BirdBusy || Game.OnCreature);
        switch (r)
        {
            case var c158_ when c158_ == RecallStart.Ok:
            case var c159_ when c159_ == RecallStart.Already:
                break;
            case var c160_ when c160_ == RecallStart.Cooling:
                _toast(RecallText.Cooling(_recall.CooldownLeft));
                break;
            case var c161_ when c161_ == RecallStart.Mounted:
                _toast(RecallText.Mounted);
                break;
            case var c162_ when c162_ == RecallStart.NotGrounded:
                _toast(RecallText.NotGrounded);
                break;
            default: throw new DartStateError("switch");
        }
    }

    public void _updateRecall(double dt)
    {
        var rider = Game.LocalState.Rider;
        // La fogata usada: cerca de una, cada medio segundo (§1).
        _usedAt -= dt;
        if (_usedAt <= 0L)
        {
            _usedAt = 0.5;
            _noteUsedFire(rider.Position);
        }
        var ev = _recall.Step(dt, at: rider.Position, health: Game.Health.Value);
        switch (ev)
        {
            case var c163_ when c163_ == RecallEvent.None:
                break;
            case var c164_ when c164_ == RecallEvent.MovedAway:
                _toast(RecallText.MovedAway);
                break;
            case var c165_ when c165_ == RecallEvent.Hurt:
                _toast(RecallText.Hurt);
                break;
            case var c166_ when c166_ == RecallEvent.Arrive:
                _arrive();
                break;
            default: throw new DartStateError("switch");
        }
        if (_recall.Channeling)
        {
            Game.Whiteout.Value = _recall.Glow;
        }
        else if (_recallFadeT >= 0L)
        {
            _recallFadeT += dt;
            double k = 1L - (_recallFadeT / _recallFadeOut);
            Game.Whiteout.Value = D.Clamp((double)k, 0.0, 1.0);
            if (k <= 0L)
            {
                _recallFadeT = -1.0;
            }
        }
        else if ((ev == RecallEvent.MovedAway) || (ev == RecallEvent.Hurt))
        {
            Game.Whiteout.Value = 0.0;
        }
        string hint = default;
        if (_recall.Channeling)
        {
            hint = RecallText.Channeling(_recall.ChannelLeft);
        }
        else if (_recall.Ready && Game.DeepCave > 0.5)
        {
            // Hondo en la cueva, donde más se necesita (§1).
            hint = RecallText.Prompt;
        }
        else
        {
            hint = null;
        }
        if (((string)(object)RecallHint.Value) != hint)
        {
            RecallHint.Value = hint;
        }
    }

    public void _noteUsedFire(Vector3 me)
    {
        foreach (var p in _world.Placed.Values)
        {
            if ((p.Type != Items.Fogata) || p.Position.DistanceTo(me) > UsedReach)
            {
                continue;
            }
            var cur = _usedFires.Current(((a0) => _world.Placed.ContainsKey(a0)));
            if ((cur is { } t167_ ? ((long?)t167_.PlaceId) : default(long?)) == p.Id)
            {
                return;
            }
            _usedFires.Set(new global::Worldloom.Features.Camp.Domain.RespawnSpot(p.Id, p.Type, p.Position, p.Up));
            long? seed = _seed;
            if ((seed is not null) && _owner.Mine)
            {
                _store.WriteJson(DartList<string>.Of(new string[] { "mundos", $"{seed.Value}", "fogatas_usadas.json" }), new DartMap<string, object> { { "version", 1L }, { "puntos", _usedFires.ToJson() } });
            }
            return;
        }
    }

    public void _arrive()
    {
        var s = _usedFires.Current(((a0) => _world.Placed.ContainsKey(a0)));
        if (s is not null)
        {
            var (t1, _) = WorldAuthorityLib.TangentFrame(s.Up);
            _recallTo = (s.Position + (t1 * 0.45), s.Position);
        }
        else
        {
            _recallStart = true;
        }
        Game.Respawn();
        _recallTo = null;
        _recallStart = false;
        _recallFadeT = 0.0;
        Game.Whiteout.Value = 1.0;
    }

    /// <summary>Dónde se reaparece (lo pide el juego al reaparecer).</summary>
    public (Vector3, Vector3)? _spawnSpot()
    {
        if (_recallStart)
        {
            return null;
        }
        if (_recallTo is var s168_ && s168_ is { } t169_ && t169_ is var to)
        {
            return to;
        }
        var s = _respawn.Current(((a0) => _world.Placed.ContainsKey(a0)));
        if (s is null)
        {
            return null;
        }
        var (t1, _) = WorldAuthorityLib.TangentFrame(s.Up);
        var at = s.Position + (t1 * 0.45);
        return (at, s.Position);
    }

    // ── Troncos (§5.4–5.5) ─────────────────────────────────────────────
    public void _updateLogs(double dt)
    {
        var view = _view;
        var ground = new Ground(Game.FlightWorld);
        // Quita lo que ya no está.
        foreach (long id in view.LogIds.ToList())
        {
            if (!_world.Logs.ContainsKey(id))
            {
                var l = _sims.Remove(id);
                view.RemoveLog(id);
                if (l is not null)
                {
                    view.Particles.Dust(l.Center, l.Center.Normalized());
                }
            }
        }
        _sims.RemoveWhere((long id, FallingLog _1) => !_world.Logs.ContainsKey(id));
        foreach (var l in _world.Logs.Values)
        {
            if (l.Center.DistanceTo(_pos) > 60L)
            {
                if (view.LogIds.Contains(l.Id))
                {
                    view.RemoveLog(l.Id);
                }
                continue;
            }
            if ((!l.Settled) && (!_sims.ContainsKey(l.Id)))
            {
                var fall = l.Fall;
                _sims[l.Id] = (fall is not null) ? new FallingLog(default(FallingLog.CtorStanding), pivot: l.Center - (l.Axis * (l.Length / 2L)), up: l.Axis, fall: fall, length: l.Length, radius: l.Radius) : new FallingLog(default(FallingLog.CtorLying), center: l.Center.Clone(), axis: l.Axis.Clone(), length: l.Length, radius: l.Radius);
            }
        }
        Game.FlightWorld.MovablePush = _logPushFn;
        _logAcc = System.Math.Min(_logAcc + dt, 0.1);
        const double step = 0.008333333333333333;
        while (_logAcc >= step)
        {
            _logAcc -= step;
            _shoveLogs();
            foreach (var s in _sims.Values)
            {
                s.Step(step, ground);
            }
        }
        _shiverTrees();
        _logJolt.RemoveWhere((long id, (double At, Vector3 Dir) j) => _age - j.At > ChopTuning.JoltTime || (!_world.Logs.ContainsKey(id)));
        foreach (var l in _world.Logs.Values)
        {
            if (l.Center.DistanceTo(_pos) > 60L)
            {
                continue;
            }
            var s = _sims[l.Id];
            (double At, Vector3 Dir)? j = _logJolt.Get(l.Id);
            var c = (s is { } t170_ ? t170_.Center : default(Vector3)) ?? l.Center;
            Vector3 shown = (j is null) ? c : c + (j.Value.Dir * (ChopTuning.Jolt(_age - j.Value.At) * l.Radius));
            // Sin tocarlo, se funde antes de borrarse (§9.6).
            double k = WorldChanges.FadeOf(l.Touched, _age);
            if (s is null)
            {
                view.ShowLog(l.Id, shown, l.Axis, l, fade: k);
                continue;
            }
            view.ShowLog(l.Id, shown, s.Axis, l, falling: true, fade: k);
            if (s.LandedNow)
            {
                var tip = s.Center + (s.Axis * (l.Length / 2L));
                var o171_ = view.Particles;
                o171_.Dust(tip, tip.Normalized());
                o171_.Leaves(tip, 0.4, tip.Normalized(), 40L);
            }
            // Quieto: el anfitrión fija la pose para todos.
            // Empujado por el viajero (§5.15): lo manda quien lo empujó.
            bool pushed = _pushedLogs.Contains(l.Id);
            if (s.Asleep && (pushed || ((!l.Settled) && _authorityHere)) && _logSent.Add(l.Id))
            {
                _pushedLogs.Remove(l.Id);
                _request(new DartMap<string, object>
                {
                    { "k", "tronco" },
                    { "l", l.Id },
                    { "c", WorldChangesLib.VecJson(s.Center) },
                    { "x", WorldChangesLib.VecJson(s.Axis) },
                });
            }
        }
    }

    // ── Sueltos: imán y recoger (§6) ───────────────────────────────────
    public void _updateDrops()
    {
        var view = _view;
        view.SyncDrops(_world.Drops, _pos, 30.0);
        var pull = _pull;
        pull.Clear();
        // Imán contra el cuerpo y desde donde se ve el objeto (§6.2): antes
        // se medía desde donde lo soltó el anfitrión (la copa, en el aire) y
        // lo caído quedaba lejos de esa cuenta.
        if (_onFoot && _sleepT < 0L)
        {
            var chest = _pos + (_up * 0.08);
            foreach (var d in _world.Drops.Values)
            {
                var at = view.DropShownAt(d.Id) ?? d.Position;
                if (at.DistanceToSquared(_pos) > 4L)
                {
                    continue;
                }
                double dist = DropMagnet.Distance(at, _pos, _up);
                if (_own.Holds(d.Id, d.Item, d.Position, dist, _clock))
                {
                    continue;
                }
                if (dist > DropMagnet.PullRadius)
                {
                    continue;
                }
                if (Inventory.RoomFor(d.Item) <= 0)
                {
                    continue;
                }
                pull[d.Id] = at + ((chest - at) * (DropMagnet.Pull(dist) * 0.8));
                if (DropMagnet.Picks(dist))
                {
                    _pickDrop(d, at);
                }
            }
        }
        view.AnimateDrops(_world.Drops, pull, _age);
        _asked.RemoveWhere((long id, double at) => _clock - at > 5L);
    }

    // ── Colocar (§7.4) ─────────────────────────────────────────────────
    public void RotatePlacing(double steps)
    {
        _placeYaw += (steps * System.Math.PI) / 12L;
    }

    public void _updatePlacing()
    {
        var view = _view;
        if (!_placing)
        {
            view.ShowGhost(null, _pos, _up, 0.0, false);
            _ghostAt = null;
            return;
        }
        var type = _inHand.Id;
        var ahead = _pos + (_fwd * 0.6);
        var d = ahead.Normalized();
        var at = d * Game.FlightWorld.SurfaceRadius(d);
        var n = _normalAt(at);
        double slope = System.Math.Acos(D.Clamp((double)n.Dot(d), -1.0, 1.0));
        bool ok = slope < PlaceRules.MaxSlope && (!Game.FlightWorld.IsWater(d));
        foreach (var p in _world.Placed.Values)
        {
            if (p.Position.DistanceTo(at) < PlaceRules.MinGap)
            {
                ok = false;
            }
        }
        if (_seedInHand)
        {
            // Lejos de otros plantados y de las piezas (§5.16).
            foreach (var t in _world.Planted.Values)
            {
                if (t.Position.DistanceTo(at) < PlantTuning.MinGap)
                {
                    ok = false;
                }
            }
            foreach (var p in _world.Placed.Values)
            {
                if (p.Position.DistanceTo(at) < PlantTuning.MinGap)
                {
                    ok = false;
                }
            }
            // Ni encima ni pegado a un árbol del mundo, en pie o talado: el
            // tocón rebrota en su lugar y quedaban dos árboles en el mismo
            // lugar (`recursos.md` §5.16; dueño, 2026-12-18).
            foreach (var t in (_treeSources is { } t172_ ? t172_.Near(at, PlantTuning.MinGap) : default(IEnumerable<ResourceNode>)) ?? new DartList<ResourceNode>())
            {
                if (t.Kind == NodeKind.Tree)
                {
                    ok = false;
                }
            }
        }
        if (Game.FlightWorld.ObstaclePush(at + (n * 0.05), 0.08) is not null)
        {
            ok = false;
        }
        if ((PlaceBlocked is { } t173_ ? t173_(at) : default(bool?)) ?? false)
        {
            ok = false;
        }
        double yaw = _yawToward(n) + _placeYaw;
        _ghostAt = at;
        _ghostOk = ok;
        view.ShowGhost(type, at, n, yaw, ok);
    }

    /// <summary>Ángulo para que la pieza mire al jugador.</summary>
    public double _yawToward(Vector3 up)
    {
        var (t1, t2) = WorldAuthorityLib.TangentFrame(up);
        var back = -_fwd;
        return System.Math.Atan2(back.Dot(t1), back.Dot(t2));
    }

    public Vector3 _normalAt(Vector3 at)
    {
        var up = at.Normalized();
        var (t1, t2) = WorldAuthorityLib.TangentFrame(up);
        Vector3 s(Vector3 p)
        {
            var d = p.Normalized();
            return d * Game.FlightWorld.SurfaceRadius(d);
        }
        const double e = 0.1;
        var a = s(at + (t1 * e)) - s(at - (t1 * e));
        var b = s(at + (t2 * e)) - s(at - (t2 * e));
        var n = a.Cross(b);
        n.Normalize();
        return (n.Dot(up) < 0L) ? -n : n;
    }

    public void _place()
    {
        var at = _ghostAt;
        var type = (_inHand is { } t174_ ? t174_.Id : default(string));
        if ((at is null) || (type is null))
        {
            return;
        }
        if (!_ghostOk)
        {
            _toast("Aquí no se puede");
            return;
        }
        if (_seedInHand)
        {
            if (_world.Planted.Length >= PlantTuning.MaxPerWorld)
            {
                _toast("Ya hay demasiados árboles plantados");
                return;
            }
            var n2 = _normalAt(at);
            _request(new DartMap<string, object>
            {
                { "k", "plantar" },
                { "o", type },
                { "p", WorldChangesLib.VecJson(at) },
                { "u", WorldChangesLib.VecJson(n2) },
                { "g", _yawToward(n2) + _placeYaw },
            });
            return;
        }
        long cap = WorldChanges.CapOf(type);
        if (_world.Count(type) >= cap)
        {
            _toast("Ya hay demasiadas en este mundo");
            return;
        }
        var n = _normalAt(at);
        _request(new DartMap<string, object>
        {
            { "k", "colocar" },
            { "o", type },
            { "p", WorldChangesLib.VecJson(at) },
            { "u", WorldChangesLib.VecJson(n) },
            { "g", _yawToward(n) + _placeYaw },
        });
    }

    /// <summary>La antorcha está prendida (`fuego.md` §5: también prende fuego).</summary>
    public bool TorchLit
    {
        get => _torchOn;
    }

    /// <summary>
    /// Árboles socavados (`recursos.md` §5.11.4): cuando cambia lo picado,
    /// los árboles de pie a ≤ 8 u del viajero cuyo suelo bajo el tronco
    /// bajó ≥ 0,25 u caen como talados, hacia afuera del hoyo.
    /// </summary>
    public void _checkUndermined()
    {
        var cut = SceneryRenderer.GroundCut;
        long rev = (cut is { } t175_ ? ((long?)t175_.Revision) : default(long?)) ?? (-1);
        if (rev == _cutSeen)
        {
            return;
        }
        _cutSeen = rev;
        if (cut is null)
        {
            return;
        }
        _treeGrid.Near(_pos, 8.0, (ResourceNode n) =>
        {
            if ((n.Kind != NodeKind.Tree) || (!_world.TreeStanding(n.Id, _age)))
            {
                return;
            }
            var d = n.Base.Normalized();
            double sink = n.Base.Length - _floorOf(d);
            if (sink < 0.25)
            {
                return;
            }
            // Cae hacia afuera de donde está el viajero (que picó).
            var away = n.Base - _pos;
            _request(new DartMap<string, object>
            {
                { "k", "socavado" },
                { "n", n.Id },
                { "node", WorldAuthorityLib.NodeJson(n) },
                { "fd", WorldChangesLib.VecJson(away) },
            });
        });
    }

    /// <summary>
    /// El fuego terminó de quemar en [p] (`fuego.md` §7.1): el árbol de pie
    /// cuyo tronco está a ≤ [reach] u se quema (queda chamuscado, suelta
    /// carbón y rebrota). Lo decide quien manda en el mundo.
    /// </summary>
    public void BurnTreeNear(Vector3 p, double reach = 0.9)
    {
        ResourceNode best = default;
        double bestD = reach * reach;
        _treeGrid.Near(p, reach + 1L, (ResourceNode n2) =>
        {
            if (n2.Kind != NodeKind.Tree)
            {
                return;
            }
            double d = n2.Base.DistanceToSquared(p);
            if (d > bestD || (!_world.TreeStanding(n2.Id, _age)))
            {
                return;
            }
            bestD = d;
            best = n2;
        });
        var n = best;
        if (n is null)
        {
            return;
        }
        _request(new DartMap<string, object> { { "k", "quemar" }, { "n", n.Id }, { "node", WorldAuthorityLib.NodeJson(n) } });
    }

    /// <summary>
    /// La base del árbol de pie más cercano a [p] (a ≤ [range] u y no más
    /// cerca que [beyond]; con [broadleaf], no un pino), o null.
    /// Para el guion de `--foto-flecha` (`combate.md` §18.32).
    /// </summary>
    public Vector3 NearestTreeBase(Vector3 p, double range, double beyond = 0.0, bool broadleaf = false)
    {
        return (NearestTree(p, range, beyond: beyond, broadleaf: broadleaf) is { } t176_ ? t176_.Base.Clone() : default(Vector3));
    }

    /// <summary>El árbol de pie más cercano a [p] (como [nearestTreeBase]).</summary>
    public ResourceNode NearestTree(Vector3 p, double range, double beyond = 0.0, bool broadleaf = false, System.Func<ResourceNode, bool> where = null)
    {
        ResourceNode best = default;
        double bestD = range * range;
        if (_treesV2 is null)
        {
            return null;
        }
        foreach (var n in _treeSource.Near(p, range))
        {
            if ((n.Kind != NodeKind.Tree) || (broadleaf && n.IsPine))
            {
                continue;
            }
            if ((where is not null) && (!where(n)))
            {
                continue;
            }
            double d = n.Base.DistanceToSquared(p);
            if (d < beyond * beyond)
            {
                continue;
            }
            if (d > bestD || (!_world.TreeStanding(n.Id, _age)))
            {
                continue;
            }
            bestD = d;
            best = n;
        }
        return best;
    }

    /// <summary>T: prende o apaga la antorcha (si tienes una).</summary>
    public void ToggleTorch()
    {
        if ((!_torchOn) && (Inventory.Count(Items.Antorcha) == 0))
        {
            _toast("No tienes antorcha");
            return;
        }
        _torchOn = !_torchOn;
        if (((string)(object)SlotHint.Value) is not null)
        {
            _showSlotHint();
        }
    }

    public void _updateTools(double dt)
    {
        var view = _view;
        _stepEating(dt);
        var t = Game.Traveler;
        bool first = Game.FirstPersonAmount > 0.5;
        if (PhotoTorch is var s177_ && s177_ is { } t178_ && t178_ is var want)
        {
            _torchOn = want && Inventory.Count(Items.Antorcha) > 0;
        }
        if (_torchOn && (Inventory.Count(Items.Antorcha) == 0))
        {
            _torchOn = false;
        }
        // Espada y escudo, mandoble, arco o bastón ocupan la izquierda
        // (`combate.md` §17.1): la antorcha se apaga.
        WeaponKind kind = _onFoot ? Weapons.Of((_inHand is { } t179_ ? t179_.Id : default(string))).Kind : WeaponKind.OneHand;
        if (_torchOn && kind.UsesLeftHand)
        {
            _torchOn = false;
            _toast("Necesitas la mano izquierda");
        }
        var rider = Game.LocalState.Rider;
        // Nadando o buceando a pie las manos van libres (`pesca_y_cocina.md`
        // §5.4.1): nada en la mano, ni en 1.ª ni en 3.ª persona.
        bool swim = _onFoot && (rider.Afloat || rider.IsDiving);
        // Salvo el arma, a flote: se pelea en el agua y tiene que verse.
        bool armed = swim && (!rider.IsDiving) && _inHand is { } arm && BodyWeapon.Shows(arm.Id);
        bool bare = swim && (!armed);
        if (_torchOn && rider.IsDiving)
        {
            _torchOn = false;
            view.Particles.Steam(_pos + (_up * 0.15), _up);
        }
        bool axe = _axeInHand && _onFoot && (!swim);
        if (axe) view.ShowAxe(_inHand?.Id);
        view.AxeInHand.Visible = axe && (!first);
        SwingTool tool = (_onFoot && (!swim)) ? (SwingTool)(_swingTool) : (SwingTool)(null);
        foreach (var s in SwingTools.Values)
        {
            s.InHand.Visible = D.Identical(s, tool) && (!first);
        }
        view.TorchInHand.Visible = _torchOn && (!first) && (!swim);
        // Brazo derecho: hacha (golpe) o agacharse a recoger.
        if (_crouchT >= 0L)
        {
            _crouchT += dt;
            if (_crouchT > 0.45)
            {
                _crouchT = -1.0;
            }
        }
        if (_onFoot && (!first))
        {
            if (_swingT >= 0L)
            {
                // Tajo horizontal (`primera_persona.md` §5.1): el brazo sube al
                // frente y barre de derecha a izquierda (en el modelo, +X es la
                // izquierda); el torso acompaña el giro.
                ChopSwing.Pose(_swingT, _swingLanded, _chop, hitAt: _swingHitAt);
                t.Shoulders[0].Rotation = ((tool is not null) && tool.Overhead) ? Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), (-((System.Math.PI / 2L) + 0.9 * _chop.Sweep)) * _chop.Raise - 0.2) : Quaternion.AxisAngle(Vector3.Create(0.0, 1.0, 0.0), -_chop.Sweep) * Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), (-((System.Math.PI / 2L) + _bladeTilt)) * _chop.Raise - 0.2);
                t.Elbows[0].Rotation = Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), -0.25);
                _torsoBase = t.Torso.Rotation;
                t.Torso.Rotation = Quaternion.AxisAngle(Vector3.Create(0.0, 1.0, 0.0), -_chop.Twist) * _torsoBase;
            }
            else if (_crouchT >= 0L)
            {
                double k = System.Math.Sin((_crouchT / 0.45) * System.Math.PI);
                t.Shoulders[0].Rotation = Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), (-1.1) * k);
            }
            if (_torchOn)
            {
                // Antorcha (§7.3): codo doblado, la mano a la altura del pecho y
                // un poco al costado; se mece con el paso.
                double speed = System.Math.Abs(rider.Speed);
                _torchGait += dt * 2L * System.Math.PI * (0.6 + 0.5 * speed);
                double walk = D.Clamp((double)(speed / 2.2), 0.0, 1.0);
                double sway = System.Math.Sin(_torchGait) * walk;
                t.Shoulders[1].Rotation = Quaternion.AxisAngle(Vector3.Create(0.0, 0.0, 1.0), 0.3) * Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), (-0.35) - 0.1 * sway);
                t.Elbows[1].Rotation = Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), (-1.6) + 0.08 * sway);
                _torchSway = sway;
            }
            _restPose(t);
        }
        // El arma en el cuerpo en 3.ª persona (`combate.md` §17.9).
        var held = (_inHand is { } t180_ ? t180_.Id : default(string));
        // Montado con arco o bastón, el jinete dispara o lanza (§17.10).
        var heldKind = Weapons.Of(held).Kind;
        // Con espada y demás, el jinete da tajos desde la silla (parte 2).
        bool riderRanged = (!_onFoot) && (held is not null) && BodyWeapon.Shows(held);
        if ((_onFoot || riderRanged) && (!first) && (!bare) && _swingT < 0L && (tool is null) && (_sittingAt is null) && (_lyingOn is null) && (held is not null) && BodyWeapon.Shows(held))
        {
            (_bodyWeapon ??= new BodyWeapon(itemFor: view.BodyItem, shieldFor: view.BodyShieldFor, orb: view.BodyOrb, bowFor: view.BodyBowFor, bowString: view.BodyBowString, bowArrow: view.BodyBowArrow) { ArrowFor = view.BodyArrowMesh }).Apply(t, riderRanged ? heldKind : kind, held, WeaponPose, pitch: Game.LookPitch, arrow: ArrowHeld(), loaded: ArrowHeld() is not null && WeaponPose.Off > 0L);
        }
        else
        {
            if (_bodyWeapon is { } t181_) t181_.Hide();
        }
        // El balde cuelga del asa con la boca arriba (§18.28).
        // El agua del balde lleno chapotea (`water.md` §12.4).
        if (_view is { } t182_) t182_.SloshBuckets(dt, _up);
        var o183_ = _bucket;
        o183_.Step(dt);
        o183_.Body(t, held, tilt: BowPhoto.PourTilt, show: _onFoot && (!swim) && (!first) && _swingT < 0L && (tool is null) && (_sittingAt is null) && (_lyingOn is null), up: _up, fwd: _fwd);
        // Bayas o pez en la mano, para dárselos a una criatura (§12.2).
        (_food.Lift, _food.Left) = Eating ? (EatGesture.Lift(_eatT) * (1 + 0.06 * EatGesture.Bite(_eatT)), EatGesture.Left(_eatT)) : (0, 1);
        _food.Body(t, Eating ? _eatId : held, show: _onFoot && (!swim) && (!first) && _swingT < 0L && (tool is null) && (_sittingAt is null) && (_lyingOn is null));
        // La antorcha siempre derecha, con la llama arriba (§7.3): se ubica en
        // el mundo y se pasa al espacio del codo, sea cual sea la pose.
        if (view.TorchInHand.Visible)
        {
            _uprightTorch(view, t);
        }
        var cam = Game.CameraNode.GlobalTransform;
        // Las manos a la vista (`primera_persona.md` §4): el hacha en la
        // derecha, la antorcha en la izquierda.
        var hands = _hands;
        if (hands is not null)
        {
            double speed = System.Math.Abs(rider.Speed);
            // Sobre una criatura camina ella, no tú: la mano va quieta (§3.4).
            bool walks = _onFoot && (!Game.OnCreature);
            if (walks)
            {
                _handGait += dt * 2L * System.Math.PI * (0.6 + 0.5 * speed);
            }
            // Con la tela, las dos manos; con el gancho, la izquierda
            // (`santuarios_y_mazmorras.md` §3).
            bool cloth = _onFoot && rider.Gliding;
            Vector3 pull = _onFoot ? (Vector3)(Game.Traveler.ThreadPull) : (Vector3)(null);
            bool busy = cloth || (pull is not null);
            hands.ClothHeld = cloth;
            hands.ThreadPull = pull;
            hands.GripAt = _onFoot ? (Vector3)((HandGrip is { } t184_ ? t184_() : default(Vector3))) : (Vector3)(null);
            hands.BodyFwd.SetFrom(rider.Forward);
            hands.RightItem = (bare || cloth) ? (Node)(null) : (Node)(axe ? view.HandAxe : (tool is { } t185_ ? t185_.FirstPerson : default(Node)) ?? (((_onFoot || riderRanged) && (_inHand is not null) && (kind != WeaponKind.Bow)) ? (Node)(view.HeldView(_inHand.Id)) : (Node)(null)));
            // Tragó el último: la mano baja vacía, sin el cambio de objeto de golpe.
            if (Eating && _onFoot && (!swim) && (!cloth)) hands.RightItem = view.HeldView(_eatId);
            hands.Overhead = (tool is { } t186_ ? ((bool?)t186_.Overhead) : default(bool?)) ?? (axe && _swingT >= 0L && _chopDown);
            (hands.EatLift, hands.EatBite, hands.EatLeft) = Eating ? (EatGesture.Lift(_eatT), EatGesture.Bite(_eatT), EatGesture.Left(_eatT)) : (0, 0, 1);
            hands.HangTilt = BowPhoto.PourTilt ?? _bucket.Tilt;
            // La luz del mundo: de noche los brazos se oscurecen con él (§4).
            hands.Light = 0.92 - (_torchOn ? 0.3 : 0.55) * _night;
            hands.LeftItem = (bare || busy) ? (Node)(null) : (Node)(_torchOn ? view.HandTorch : ((Node)(kind switch
            {
                var c187_ when c187_ == WeaponKind.Shield => view.HandShieldFor(_inHand.Id),
                var c188_ when c188_ == WeaponKind.Bow => view.HeldView(_inHand.Id),
                var c189_ when c189_ == WeaponKind.Caster => (D.Also(view, o190_ => { o190_.TintOrb(SpellColor); })).HandOrb,
                _ => null,
            })));
            hands.OffHand = busy ? OffHand.Free : ((OffHand)(kind switch
            {
                var c192_ when c192_ == WeaponKind.Shield => OffHand.Shield,
                var c193_ when c193_ == WeaponKind.TwoHand => OffHand.TwoHand,
                var c194_ when c194_ == WeaponKind.Bow => OffHand.Bow,
                var c195_ when c195_ == WeaponKind.Caster => OffHand.Spell,
                _ => OffHand.Free,
            }));
            hands.Barrier = (kind == WeaponKind.Caster) && SpellBarrier;
            hands.BowLoaded = ArrowHeld() is not null;
            hands.BowArrowKind = ArrowHeld() ?? ArrowKind.Normal;
            hands.BowSize = BowForm.Size(held);
            hands.Weapon = (_swingT >= 0L || (tool is not null) || axe) ? global::Worldloom.Features.Combat.Domain.WeaponPose.Rest : WeaponPose;
            hands.Seated = !walks;
            hands.Swim = _onFoot ? Game.Traveler.SwimStroke : default;
            hands.Update(dt, cam, HideHands() ? 0.0 : Game.FirstPersonAmount, gait: _handGait, walk: walks ? D.Clamp((double)(speed / 2.2), 0.0, 1.0) : 0.0, run: walks ? D.Clamp((double)((speed - 2.2) / 2L), 0.0, 1.0) : 0.0, grounded: rider.IsGrounded || Game.OnCreature, sliding: walks && rider.Sliding, swingT: BowPhoto.SwingT ?? _swingT, swingHit: _swingLanded, swingHitAt: _swingHitAt, chopShift: (axe && _swingT >= 0L) ? (Vector3)(_chopShift(_viewFrame())) : (Vector3)(null), fovY: Game.FovY);
            // En el tajo, el hacha va en su lugar de verdad: encogida hacia los
            // ojos no llegaría a la corteza (§5.18). En pantalla se ve igual.
            Game.HandsTucked = (!(axe && _swingT >= 0L)) && _tuckHands(hands) < 1L;
            // Los brazos, de los hombros del cuerpo a las manos ya puestas.
            hands.Reach(Game.Traveler);
        }
        // La antorcha alumbra con una luz de verdad (§9.2, `_updateLights`).
        _torchFlameAt = (!_torchOn) ? (Vector3)(null) : (Vector3)((first && (hands is not null) && (hands.LeftItem is not null)) ? hands.FlameAt : view.TorchFlameAnchor.GlobalTransform.GetTranslation());
        // Plato para ver de noche (fase 8): el charco pegado al suelo, sin
        // antorcha.
        view.TorchPool(((!_torchOn) && NightSight && _night > 0.05) ? (Vector3)(_pos) : (Vector3)(null), _up, _night, dt: dt);
        // Sombra falsa del viajero de noche (§7.3): a pie y con la antorcha.
        view.TorchShadow((_torchOn && _onFoot) ? (Vector3)(_pos) : (Vector3)(null), _torchFlameAt, _up, _night, dt);
    }

    /// <summary>
    /// Encoge las manos de 1.ª persona para que no entren en el mundo
    /// (`combate.md` §18.27): el suelo (o el agua), una piedra, un tronco,
    /// una pared o un coloso. Sin suelo ni nada a ~1 u de los ojos (en
    /// vuelo) ni se mira.
    /// </summary>
    public double _tuckHands(HandView hands)
    {
        var world = Game.FlightWorld;
        var eye = Game.CameraPosition;
        bool nearGround = _aboveGround(eye) < 1.2;
        // Bajo tierra las paredes no se ven desde el ojo con una esfera grande:
        // ahí se mira punto por punto.
        bool nearSolid = ((Game.CameraBuried is { } t197_ ? t197_() : default(bool?)) ?? false) || (world.ObstaclePush(eye, 1.2) is not null);
        if ((!nearGround) && (!nearSolid))
        {
            return hands.TuckAway((Vector3 _1) => false);
        }
        return hands.TuckAway(nearSolid ? (System.Func<Vector3, bool>)(_handSolid) : (System.Func<Vector3, bool>)((Vector3 _1) => false), ground: _aboveHand);
    }

    public double _aboveGround(Vector3 p)
    {
        double len = p.Length;
        return len - Game.FlightWorld.SurfaceRadius(p / len);
    }

    public double _aboveHand(Vector3 p)
    {
        return _aboveGround(p) - 0.01;
    }

    public bool _handSolid(Vector3 p)
    {
        return Game.FlightWorld.ObstaclePush(p, 0.01) is not null;
    }

    /// <summary>Luces a la vez según la calidad (`lighting.md`, «Luz de verdad»).</summary>
    public static long LightsFor(QualityMode q)
    {
        return ((long)(q switch
        {
            var c198_ when c198_ == QualityMode.Low => LocalLightPicker.DefaultLimit,
            var c199_ when c199_ == QualityMode.Medium => 8L,
            _ => LocalLightPicker.MaxLights,
        }));
    }

    /// <summary>
    /// Qué tan oscuro está donde mira la cámara (0..1): la noche o el techo
    /// de roca de una cueva, lo que sea más.
    /// </summary>
    public double Darkness
    {
        get => System.Math.Max(_night, Game.Cover);
    }

    public void _updateLights(double dt)
    {
        var view = _view;
        if (view is null)
        {
            return;
        }
        var cam = Game.CameraPosition;
        var quality = Game.LightTier;
        _lightPicker.Limit = LegacyLights ? LocalLightPicker.DefaultLimit : LightsFor(quality);
        // En la cueva, la antorcha y la fogata alumbran como de noche (§9.2).
        double dark = LegacyLights ? _night : Darkness;
        double byHour(double day, double night)
        {
            return day + (night - day) * dark;
        }
        var flame = _torchFlameAt;
        if (flame is not null)
        {
            var o201_ = _lightPicker.Ask("antorcha");
            o201_.Position.SetFrom(flame);
            o201_.Range = FireLook.TorchRange;
            o201_.Color.SetValues(1.0, 0.62, 0.3);
            o201_.Intensity = byHour(FireLook.TorchDay, FireLook.TorchNight) * FireLook.Flicker(_clock * 1.3);
        }
        foreach (var p in _world.Placed.Values)
        {
            if (p.Type != Items.Fogata)
            {
                continue;
            }
            if (p.Position.DistanceToSquared(cam) > 80L * 80L)
            {
                continue;
            }
            var o202_ = _lightPicker.Ask(p.Id);
            o202_.Position.SetFrom(p.Position);
            o202_.Position.AddScaled(p.Up, 0.08);
            o202_.Range = FireLook.FireRange;
            o202_.Color.SetValues(1.0, 0.58, 0.26);
            o202_.Intensity = byHour(FireLook.FireDay, FireLook.FireNight) * FireLook.Flicker(_clock + p.Position.X);
        }
        if (!LegacyLights)
        {
            view.GlowLights(_lightPicker, GlowPlants.Strength(_night), quality);
        }
        foreach (var h in LightHooks)
        {
            h(_lightPicker);
        }
        _lightPicker.Step(dt, cam);
        view.ShowLights(_lightPicker.Slots);
    }

    /// <summary>
    /// Pone la antorcha de la mano izquierda en el mundo: la llama (el −Y de
    /// la malla) hacia arriba, apenas inclinada con el paso, y la mano
    /// agarrándola a un cuarto del palo.
    /// </summary>
    public void _uprightTorch(global::Worldloom.Features.Camp.Presentation.CampView view, TravelerModel t)
    {
        var g = t.Elbows[1].GlobalTransform;
        var cx = Vector3.Create(g[0L], g[1L], g[2L]);
        var cy = Vector3.Create(g[4L], g[5L], g[6L]);
        var cz = Vector3.Create(g[8L], g[9L], g[10L]);
        if (cx.Length2 < 1e-12 || cy.Length2 < 1e-12 || cz.Length2 < 1e-12)
        {
            return;
        }
        var elbowRot = Quaternion.FromRotation(Matrix3.Columns(D.Also(cx, o203_ => { o203_.Normalize(); }), D.Also(cy, o204_ => { o204_.Normalize(); }), D.Also(cz, o205_ => { o205_.Normalize(); })));
        var want = (_up + (_fwd * (0.12 * _torchSway)));
        want.Normalize();
        var world = Quaternion.FromTwoVectors(Vector3.Create(0.0, -1.0, 0.0), want);
        var local = elbowRot.Conjugated() * world;
        var o206_ = view.TorchInHand;
        o206_.Rotation = local;
        // Como gira el nodo (no `rotated`, que gira al revés).
        o206_.Position = Vector3.Create(0.0, -0.044, 0.0) + NodeRotationLib.RotateLikeNode(local, Vector3.Create(0.0, 0.02, 0.0));
    }

    /// <summary>Sentado o acostado: piernas y cuerpo (procedural, simple).</summary>
    public void _restPose(TravelerModel t)
    {
        bool sitting = _sittingAt is not null;
        bool lying = _lyingOn is not null;
        if ((!sitting) && (!lying))
        {
            return;
        }
        var x = Vector3.Create(1.0, 0.0, 0.0);
        var z = Vector3.Create(0.0, 0.0, 1.0);
        for (long i = 0; i < 2; i++)
        {
            double side = (i == 0) ? -1.0 : 1.0;
            t.Hips[i].Rotation = Quaternion.AxisAngle(z, side * 0.5) * Quaternion.AxisAngle(x, lying ? -0.2 : -1.45);
            t.Knees[i].Rotation = Quaternion.AxisAngle(x, lying ? 0.3 : 2.3);
            t.Shoulders[i].Rotation = Quaternion.AxisAngle(z, side * 0.3) * Quaternion.AxisAngle(x, lying ? -0.4 : -1.0);
            t.Elbows[i].Rotation = Quaternion.AxisAngle(x, lying ? -1.6 : -0.6);
        }
        var root = Game.Traveler.Root;
        var m = root.LocalTransform.Clone();
        m.TranslateByVector3(Vector3.Create(0.0, -0.075, 0.0));
        if (lying)
        {
            m.RotateX(-1.45);
        }
        root.LocalTransform = m;
    }

    // ── Avisos ─────────────────────────────────────────────────────────
    public void _updatePrompt()
    {
        string text = default;
        var t = _target;
        if (_sleepT >= 0L)
        {
            text = null;
        }
        else if (_lyingOn is not null)
        {
            text = "E  Levantarte";
        }
        else if (_sittingAt is not null)
        {
            text = "E  Levantarte";
        }
        else if (_placing)
        {
            text = _seedInHand ? (_ghostOk ? $"Clic  Plantar {_inHand.Def.Name}" : "No se puede plantar aquí") : _ghostOk ? $"Clic  Colocar {_inHand.Def.Name}  ·  Rueda  Girar" : "No se puede colocar aquí";
        }
        else if (t is not null)
        {
            text = _promptFor(t);
        }
        else
        {
            // La misma regla que la E (`InteractChoice`).
            text = ((string)(_choice switch
            {
                var c207_ when c207_ == InteractChoice.Focus => _focus.Label,
                var c208_ when ((c208_ == InteractChoice.Approach || c208_ == InteractChoice.Call) || c208_ == InteractChoice.Target) => null,
            }));
        }
        if (_sleepT < 0L && (_lyingOn is null) && (_sittingAt is null) && (!_placing))
        {
            text = (PromptFirst is { } t209_ ? t209_() : default(string)) ?? text;
        }
        // Lo de la casilla elegida va sobre la barra un momento (no aquí).
        if (MountFood?.Invoke() is { } who)
        {
            SlotHint.Value = $"Clic  Dar a {who}";
        }
        else if ((((string)(object)SlotHint.Value) is not null) && ((!_onFoot) || _clock > _slotHintUntil))
        {
            SlotHint.Value = null;
        }
        if ((_holdTarget is not null) && _holdT >= 0L && (!_holdDone))
        {
            double need = (_holdTarget.Kind == TargetKind.Placed) ? 1.0 : 0.5;
            var dots = DartString.Repeat("●", (1 + D.Clamp(D.Floor(((_holdT / need) * 4L)), 0L, 4L)));
            text = $"{(text ?? "")}  {dots}";
        }
        // Solo acciones posibles ahora, con su tecla (`ui.md` R11, §12): lo
        // de todos los sistemas pasa por aquí.
        text = NoticeRules.Prompt(text);
        if (((string)(object)Prompt.Value) != text)
        {
            Prompt.Value = text;
        }
    }

    public string _promptFor(Target t)
    {
        bool axe = _axeInHand;
        switch (t.Kind)
        {
            case var c210_ when c210_ == TargetKind.Node:
                var n = t.Node;
                return ((string)(n.Kind switch
                {
                    var c211_ when c211_ == NodeKind.Tree => axe ? $"Clic  Talar  {_bar(_world.Hits[n.Id], ChoppingLib.HitsFor(n))}" : "Necesitas un hacha (Tab: armarla)",
                    var c212_ when c212_ == NodeKind.Bush => _world.CanShake(n.Id, _age) ? ($"E  Sacudir ({(n.HasBerries ? "bayas y ramas" : "ramas")})" + $"{(axe ? $"  ·  Clic  {(n.IsDryBush ? "Arrancar" : "Cortar")}" : "")}") : $"Clic  {(n.IsDryBush ? "Arrancar" : "Cortar")} arbusto",
                    var c213_ when c213_ == NodeKind.Branch => "E  Recoger rama",
                    var c214_ when c214_ == NodeKind.Pebble => Yields.IsFlint(ChoppingLib.RollOf(n.Id, 2L)) ? "E  Recoger pedernal" : "E  Recoger piedra",
                    var c215_ when c215_ == NodeKind.Flint => "E  Recoger pedernal",
                    var c216_ when c216_ == NodeKind.TallGrass => "Mantén E  Arrancar hierba",
                    var c217_ when c217_ == NodeKind.Rock => _pickInHand ? $"Clic  Picar  {_bar(_world.Chipped[n.Id], ChoppingLib.HitsFor(n))}" : "Necesitas un pico",
                    var c218_ when c218_ == NodeKind.GlowPlant => "E  Recoger brote de luz",
                }));
            case var c219_ when c219_ == TargetKind.Stump:
                var st = t.Felled.StumpHits;
                return axe ? $"Clic  Sacar tocón  {_bar(st, ChopTuning.StumpHits)}" : "Tocón";
            case var c220_ when c220_ == TargetKind.Log:
                var l = t.Log;
                long need = l.Short ? ChopTuning.LogHits : ChopTuning.SplitHits;
                return axe ? ($"{(l.Short ? "Clic  Hacer leña" : "Clic  Partir tronco")}" + $"  {_bar(l.Hits, need)}") : "Tronco";
            case var c221_ when c221_ == TargetKind.Drop:
                var d = t.Drop;
                return ($"E  Recoger {Items.Of(d.Item).Name}" + $"{((d.Count > 1) ? $" ×{d.Count}" : "")}");
            case var c222_ when c222_ == TargetKind.Placed:
                return ((string)(t.Placed.Type switch
                {
                    var c223_ when c223_ == Items.Fogata => _respawn.IsCurrent(t.Placed.Id, ((a0) => _world.Placed.ContainsKey(a0))) ? "E  Descansar  ·  Mantén E  Desarmar" : "E  Descansar  ·  R  Fijar reaparición  ·  Mantén E  Desarmar",
                    var c224_ when c224_ == Items.Lecho => "E  Acostarte  ·  Mantén E  Desarmar",
                    var c225_ when c225_ == Items.Trampa => "E  Revisar trampa  ·  Mantén E  Desarmar",
                    _ => "Mantén E  Desarmar",
                }));
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>Lo que te dan, al medio (`ui.md` §12.4).</summary>
    public readonly Gifts Gifts = new();

    /// <summary>Te dan [items]: van a la mochila y se ven al medio.</summary>
    public void Give(string title, string detail, DartMap<string, long> items)
    {
        Receive(items);
        Gifts.Give(new Gift(title, detail, items));
    }

    /// <summary>Recetas nuevas, juntas en un solo aviso (`ui.md` §12.7).</summary>
    public readonly RecipeNews News = new();
    public readonly ValueNotifier<long> NewsTick = new(0L);

    public void _toast(string text)
    {
        if (!_said.Admit(text, _clock))
        {
            return;
        }
        _toastList.Add((text, _clock));
        // Uno a la vez, como la línea sobre la barra de Minecraft (`ui.md` §12.7).
        if (_toastList.Length > 1)
        {
            _toastList.RemoveAt(0L);
        }
        Toasts.Value = D.Build(new DartList<string>(), l227_ =>
        {
            foreach ((string, double) t in _toastList)
            {
                l227_.Add(t.Item1);
            }
        });
    }

    public void _updateToasts()
    {
        if (News.Step(_clock)) NewsTick.Value++;
        long before = _toastList.Length;
        _toastList.RemoveWhere(((string, double) t) => _clock - t.Item2 > 2.5);
        if (_toastList.Length != before)
        {
            Toasts.Value = D.Build(new DartList<string>(), l228_ =>
            {
                foreach ((string, double) t in _toastList)
                {
                    l228_.Add(t.Item1);
                }
            });
        }
    }

    /// <summary>
    /// Pide algo al mundo: solo o anfitrión lo decide aquí; el invitado se
    /// lo manda al anfitrión.
    /// </summary>
    public void _request(DartMap<string, object> req)
    {
        var r = D.Build(new DartMap<string, object>(), l229_ =>
        {
            l229_.AddAll(req);
            l229_["j"] = _me;
        });
        var s = Coop.Session;
        if ((s is null) || s.IsHost)
        {
            var changes = _authority.Handle(r, _age);
            _applyAll(changes);
            if ((s is not null) && changes.IsNotEmpty)
            {
                s.SendGame(new DartMap<string, object> { { "k", "f3cambios" }, { "c", changes } });
            }
        }
        else
        {
            s.SendGame(new DartMap<string, object> { { "k", "f3pedido" }, { "r", r } });
        }
    }

    public void _applyAll(DartList<DartMap<string, object>> changes)
    {
        foreach (var c in changes)
        {
            long? s = D.WholeOrNull(c["s"]);
            if ((s is not null) && s.Value <= _world.Seq)
            {
                continue;
            }
            _apply(c);
        }
    }

    public void _apply(DartMap<string, object> c)
    {
        // La piedra que se parte (§5.12): sus lascas, antes de que el cambio
        // las borre.
        (Vector3 At, DartList<Vector3> Sides)? rock = default;
        if (D.Eq(c["k"], "roca"))
        {
            var n = _trees.GetN(D.WholeOrNull(c["n"]));
            if (n is not null)
            {
                rock = _rockChips(n, _world.Chipped[n.Id]);
            }
        }
        var gained = _world.Apply(c, me: _me);
        if (rock is not null)
        {
            if (_view is { } t232_) t232_.BreakRock(D.Whole(c["n"]), rock.Value.Sides);
            _presenceRev++;
        }
        _worldDirty = true;
        if (((D.Eq(c["k"], "colocado")) || (D.Eq(c["k"], "plantado"))) && (D.Eq(c["j"], _me)))
        {
            Inventory.Remove((string)c["o"], 1L);
            _invChanged();
            if (_view is { } t233_) t233_.Particles.Dust(WorldChangesLib.VecFromJson(c["p"]), WorldChangesLib.VecFromJson(c["u"]));
        }
        // «¡Cae el árbol!» ya no se dice: se ve (`ui.md` R11, §12).
        if (gained.IsEmpty)
        {
            return;
        }
        _flyGained(c, gained);
        Receive(gained);
    }

    /// <summary>
    /// Lo que tomaste vuela a tu mano (`recursos.md` §5.9): el primer
    /// objeto, desde donde estaba; en 1.ª persona la mano lo agarra.
    /// </summary>
    public void _flyGained(DartMap<string, object> c, DartMap<string, long> gained)
    {
        var k = c["k"];
        if ((!D.Eq(c["j"], _me)) || ((!D.Eq(k, "tomado")) && (!D.Eq(k, "recogido")) && (!D.Eq(k, "bayas"))))
        {
            return;
        }
        var from = _pickFrom.Remove((D.Eq(k, "recogido")) ? $"i{D.S(c["i"])}" : $"n{D.S(c["n"])}");
        if (from is null)
        {
            return;
        }
        if (_view is { } t234_) t234_.FlyPickup(((string)(object)gained.Keys.First), from, _up);
        if (Game.FirstPersonAmount > 0.5)
        {
            if (_hands is { } t235_) t235_.Grab();
        }
    }

    /// <summary>
    /// Suma [items] al inventario con sus avisos y recetas nuevas; lo que no
    /// cabe cae a los pies (lo usa también la fase 9).
    /// </summary>
    public void Receive(DartMap<string, long> items)
    {
        if (items.IsEmpty)
        {
            return;
        }
        GameSounds.Pickup();
        // `audio.md` §10.5
        var spill = new DartMap<string, long>();
        foreach (var e in items.Entries)
        {
            long left = Inventory.Add(((string)(object)e.Key), D.L(e.Value));
            // El «+N» lo avisa la pila de botín (Inventory.onGained, §8.2).
            if (left > 0)
            {
                spill[((string)(object)e.Key)] = left;
            }
            foreach (var r in _crafting.LearnFrom(((string)(object)e.Key)))
            {
                News.Learn(r.Result, _clock);
            }
        }
        _invChanged();
        if (spill.IsNotEmpty)
        {
            _toast("Mochila llena");
            foreach (var e in spill.Entries)
            {
                _dropAtFeet(((string)(object)e.Key), D.L(e.Value));
            }
        }
    }

    /// <summary>Quita [items] del inventario (lo que cobra la fase 9).</summary>
    public void Spend(DartMap<string, long> items)
    {
        if (items.IsEmpty)
        {
            return;
        }
        foreach (var e in items.Entries)
        {
            Inventory.Remove(((string)(object)e.Key), D.L(e.Value));
        }
        _invChanged();
    }

    /// <summary>Un aviso corto abajo (lo usa también la fase 9).</summary>
    public void Say(string text)
    {
        _toast(text);
    }

    /// <summary>
    /// Enseña recetas por su id (premio del Códice, `codice_v2.md` §2).
    /// Avisa las nuevas y devuelve cuántas eran nuevas.
    /// </summary>
    public long LearnRecipes(IEnumerable<string> ids)
    {
        long n = 0;
        foreach (var id in ids)
        {
            var r = Recipes.ById(id);
            if ((r is null) || (!_crafting.Known.Add(id)))
            {
                continue;
            }
            News.Learn(r.Result, _clock);
            n++;
        }
        if (n > 0)
        {
            _playerDirty = true;
        }
        return n;
    }

    /// <summary>
    /// Un golpe de trabajo en una estación (`estaciones.md` §3): el mismo
    /// vaivén del hacha, sin pegarle a nada. false si ya estaba golpeando
    /// o no está de pie.
    /// </summary>
    public bool WorkStroke()
    {
        if ((!_onFoot) || (!_grounded) || _swingT >= 0L || ((bool)(object)Open.Value))
        {
            return false;
        }
        _swingT = 0.0;
        _swingHit = true;
        _swingLanded = true;
        _swingHitAt = ChopSwing.ImpactAt;
        _swingTarget = null;
        return true;
    }

    /// <summary>Las fogatas y lechos del mundo (fase 9: fundar bases y viajar).</summary>
    public IEnumerable<PlacedRecord> Placed
    {
        get => _world.Placed.Values;
    }

    /// <summary>
    /// Los objetos sueltos del mundo: la corriente del agua de celdas los
    /// arrastra (`water.md` §12.3).
    /// </summary>
    public DartMap<long, DropRecord> Drops
    {
        get => _world.Drops;
    }

    /// <summary>
    /// Los troncos y la leña con la pose que se ve (§5.15; para las
    /// pruebas).
    /// </summary>
    public DartList<(Vector3 Axis, Vector3 Center, long Id, double Length, double Radius, bool Short)> LogPoses
    {
        get => D.Build(new DartList<(Vector3 Axis, Vector3 Center, long Id, double Length, double Radius, bool Short)>(), l236_ =>
        {
            foreach (var l in _world.Logs.Values)
            {
                l236_.Add(D.Let<(long, bool, Vector3, Vector3, double, double), (Vector3 Axis, Vector3 Center, long Id, double Length, double Radius, bool Short)>((l.Id, l.Short, _logPose(l).Item1.Clone(), _logPose(l).Item2.Normalized(), l.Length, l.Radius), static r_ => (Axis: r_.Item4, Center: r_.Item3, Id: r_.Item1, Length: r_.Item5, Radius: r_.Item6, Short: r_.Item2)));
            }
        });
    }

    public PlacedRecord PlacedById(long id)
    {
        return _world.Placed[id];
    }

    /// <summary>La fogata donde estás sentado (null: ninguna).</summary>
    public long? SittingAt
    {
        get => _sittingAt;
    }

    /// <summary>Reloj del mundo (s): el de la tala, igual en toda la sala.</summary>
    public double WorldAge
    {
        get => _age;
    }

    /// <summary>Sin inventario abierto, sin dormir, a pie y en el suelo.</summary>
    public bool FreeOnFoot
    {
        get => _grounded && (!((bool)(object)Open.Value)) && _sleepT < 0L;
    }

    public void UseUp()
    {
        if (OnUseUp is { } t237_) t237_();
    }

    public double NightFactor
    {
        get => _night;
    }

    /// <summary>
    /// Para las fotos: el grupo de plantas de luz más notorio desde la
    /// cámara (fuerza / distancia²; con o sin luces nuevas), o null.
    /// </summary>
    public Vector3 NearestGlowLight
    {
        get
        {
            var cam = Game.CameraPosition;
            Vector3 best = default;
            double score = 0.0;
            foreach (var c in (_view is { } t238_ ? t238_.GlowClusters : default(DartList<GlowCluster>)) ?? new DartList<GlowCluster>())
            {
                var p = c.Position;
                double k = c.Intensity / System.Math.Max(p.DistanceToSquared(cam), 0.5);
                if (k > score)
                {
                    score = k;
                    best = p;
                }
            }
            return (best is { } t239_ ? t239_.Clone() : default(Vector3));
        }
    }

    /// <summary>Para las fotos: luces locales encendidas ahora y sus nombres.</summary>
    public string LocalLightsLine
    {
        get => $"{_lightPicker.Slots.Length} luces: {D.Build(new DartList<string>(), l240_ =>
        {
            foreach (var l in _lightPicker.Slots)
            {
                l240_.Add($"{D.S(l.Key.GetType())}({D.ToStringAsFixed(l.ShownIntensity, 2L)})");
            }
        }).Join(", ")}";
    }

    public global::Worldloom.Features.Camp.Presentation.CampView CampView
    {
        get => _view;
    }

    public ItemStack InHand
    {
        get => _inHand;
    }

    public bool GroundedOnFoot
    {
        get => _grounded;
    }

    public bool Busy
    {
        get => ((bool)(object)Open.Value) || _sleepT >= 0L;
    }

    /// <summary>
    /// Salió un hechizo: la luz de la mano de la vista se infla
    /// (`combate.md` §18.31).
    /// </summary>
    public void CastFlash()
    {
        if (_hands is { } t241_) t241_.CastFlash();
    }

    /// <summary>
    /// Deja [count] de [item] sueltos en el suelo bajo [at] (la flecha que
    /// cae en tierra, `combate.md` §18.30): se recogen como los demás.
    /// </summary>
    public void DropAt(string item, long count, Vector3 at)
    {
        var d = at.Normalized();
        _request(new DartMap<string, object>
        {
            { "k", "soltar" },
            { "o", item },
            { "c", count },
            { "p", WorldChangesLib.VecJson(d * (Game.FlightWorld.SurfaceRadius(d) + 0.02)) },
        });
    }

    /// <summary>
    /// Deja [loot] suelto donde está el cuerpo [body] de un animal cazado
    /// (`HuntLoot`): apoyado en el suelo de ahí, no en la mochila.
    /// </summary>
    public void DropLoot(DartMap<string, long> loot, Vector3 body, long seed = 0)
    {
        var items = D.Build(new DartList<DartMapEntry<string, long>>(), l242_ =>
        {
            foreach (var e in loot.Entries)
            {
                if (D.L(e.Value) > 0)
                {
                    l242_.Add(e);
                }
            }
        });
        var spots = HuntLoot.Spots(body, items.Length, Game.FlightWorld.SurfaceRadius, seed: seed);
        for (long i = 0; i < items.Length; i++)
        {
            DropAt(((string)(object)items[i].Key), D.L(items[i].Value), spots[i]);
        }
    }

    /// <summary>Lo que solté yo: el imán lo deja hasta que me aleje.</summary>
    readonly OwnDrops _own = new();

    public void _dropAtFeet(string item, long count)
    {
        var at = _pos + (_fwd * 0.35);
        var d = at.Normalized();
        _own.Shed(item, WorldChangesLib.VecFromJson(WorldChangesLib.VecJson(d * (Game.FlightWorld.SurfaceRadius(d) + 0.02))), _clock);
        _request(new DartMap<string, object>
        {
            { "k", "soltar" },
            { "o", item },
            { "c", count },
            { "p", WorldChangesLib.VecJson(d * (Game.FlightWorld.SurfaceRadius(d) + 0.02)) },
        });
    }

    public void _watchSession()
    {
        var s = Coop.Session;
        if (D.Identical(s, _sessionSeen))
        {
            return;
        }
        _sessionSeen = s;
        _votes.InBed.Clear();
        if (s is null)
        {
            // Se salió de la sala: se sigue con lo que había.
            _gotWorld = false;
            return;
        }
        if (!s.IsHost)
        {
            _gotWorld = false;
            s.SendGame(new DartMap<string, object> { { "k", "f3hola" }, { "j", $"{s.LocalId}" } });
        }
    }

    public bool _onGame(long from, DartMap<string, object> d)
    {
        var k = d["k"];
        if ((!(k is string)) || (!DartString.StartsWith(((string)k), "f3")))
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
            case "f3pedido":
                if (!s.IsHost)
                {
                    return true;
                }
                var r = ((D.AsMap<object, object>(d["r"])) is { } t243_ ? t243_.Cast<string, object>() : default(DartMap<string, object>));
                if (r is null)
                {
                    return true;
                }
                var changes = _authority.Handle(D.Build(new DartMap<string, object>(), l244_ =>
                {
                    l244_.AddAll(r);
                    l244_["j"] = $"{from}";
                }), _age);
                _applyAll(changes);
                if (changes.IsNotEmpty)
                {
                    s.SendGame(new DartMap<string, object> { { "k", "f3cambios" }, { "c", changes } });
                }
                break;
            case "f3cambios":
                if (s.IsHost)
                {
                    return true;
                }
                _applyAll(D.Build(new DartList<DartMap<string, object>>(), l245_ =>
                {
                    foreach (var c in (D.AsList<object>(d["c"])) ?? new DartList<object>())
                    {
                        l245_.Add((D.AsMap<object, object>(c)).Cast<string, object>());
                    }
                }));
                break;
            case "f3hola":
                if (!s.IsHost)
                {
                    return true;
                }
                s.SendGame(new DartMap<string, object>
                {
                    { "k", "f3mundo" },
                    { "para", $"{from}" },
                    { "w", D.Build(new DartMap<string, object>(), l246_ =>
                    {
                        l246_.AddAll(_world.ToJson(_age));
                        l246_.AddAll(_extrasJson());
                    }) },
                    { "edad", _age },
                });
                break;
            case "f3mundo":
                if (s.IsHost || (!D.Eq(d["para"], $"{s.LocalId}")) || _gotWorld)
                {
                    return true;
                }
                _gotWorld = true;
                _resetWorld();
                var w = ((D.AsMap<object, object>(d["w"])) is { } t247_ ? t247_.Cast<string, object>() : default(DartMap<string, object>));
                if (w is not null)
                {
                    _world.LoadJson(w);
                }
                _loadExtras(w);
                _age = ((D.NumOrNull(d["edad"])) is { } t248_ ? t248_ : default(double?)) ?? _age;
                break;
            case "f3edad":
                if (s.IsHost)
                {
                    return true;
                }
                double? a = ((D.NumOrNull(d["edad"])) is { } t249_ ? t249_ : default(double?));
                if ((a is not null) && System.Math.Abs((a.Value - _age)) > 2L)
                {
                    _age = a.Value;
                }
                break;
            case "f3cama":
                _votes.Set($"{D.S(d["j"])}", D.Eq(d["on"], true));
                break;
            case "f3dormir":
                if (s.IsHost)
                {
                    return true;
                }
                _startSleep((D.Num(d["tiempo"])), (D.Num(d["delta"])));
                break;
        }
        return true;
    }

    // ── Teclas y botones (los llama la página) ────────────────────────
    public void ToggleInventory()
    {
        Open.Value = !((bool)(object)Open.Value);
        if (((bool)(object)Open.Value))
        {
            _standUp();
        }
    }

    public void CloseInventory()
    {
        Open.Value = false;
    }

    public void ToggleHud()
    {
        HudVisible.Value = !((bool)(object)HudVisible.Value);
    }

    /// <summary>
    /// Rueda: a pie recorre la barra (o gira lo que se coloca), también
    /// corriendo, saltando o nadando (`primera_persona.md` §3.2). Devuelve
    /// true si la usó.
    /// </summary>
    public bool Wheel(double steps)
    {
        if ((!_onFoot) || ((bool)(object)Open.Value) || (steps == 0))
        {
            return false;
        }
        // Cocinando, gira la brocheta o revuelve (`pesca_y_cocina.md` §6.3).
        if ((OnWheelFirst is { } t250_ ? t250_(steps) : default(bool?)) ?? false)
        {
            return true;
        }
        if (_placing)
        {
            RotatePlacing(D.Sign(steps));
            return true;
        }
        long n = global::Worldloom.Features.Inventory.Domain.Inventory.HotbarSize;
        Select(D.Mod((D.L(Selected.Value) + ((steps > 0L) ? 1L : -1L)), n));
        return true;
    }

    /// <summary>
    /// Ajusta lo que manda el jugador: con el inventario abierto o
    /// durmiendo, quieto; sentado o acostado, moverse lo levanta.
    /// </summary>
    public FlightInput FilterInput(FlightInput i)
    {
        if (((bool)(object)Open.Value) || _sleepT >= 0L)
        {
            return new FlightInput();
        }
        if ((_sittingAt is not null) || (_lyingOn is not null))
        {
            bool moving = System.Math.Abs(i.Pitch) > 0.1 || System.Math.Abs(i.Turn) > 0.1 || ((i.Walk is { } t251_ ? ((double?)t251_.Length2) : default(double?)) ?? 0.0) > 0.01 || i.Action;
            if (!moving)
            {
                return new FlightInput();
            }
            _standUp();
        }
        return i;
    }

    // ── InventoryUiModel ───────────────────────────────────────────────
    public DartList<Recipe> KnownRecipes
    {
        get => _crafting.KnownRecipes;
    }

    public (string Armor, string Trinket) Worn
    {
        get => (WornGear is { } t252_ ? t252_() : default((string Armor, string Trinket)?)) ?? (Armor: (string)(null), Trinket: (string)(null));
    }

    /// <summary>
    /// Luces que alejan a las nocturnas (`combate.md` §9): fogatas a 8 u y
    /// tu antorcha encendida a 5 u.
    /// </summary>
    public DartList<(Vector3, double)> CreatureLights
    {
        get => D.Build(new DartList<(Vector3, double)>(), l253_ =>
        {
            foreach (var p in _world.Placed.Values)
            {
                if (p.Type == Items.Fogata)
                {
                    l253_.Add((p.Position, 8.0));
                }
            }
            if (_torchOn)
            {
                l253_.Add((_pos, 5.0));
            }
        });
    }

    public bool NearCampfire()
    {
        return _world.Placed.Values.Any((PlacedRecord p) => (p.Type == Items.Fogata) && p.Position.DistanceTo(_pos) < 2L);
    }

    public bool NearWorkbench()
    {
        return (WorkbenchNear is { } t254_ ? t254_(_pos) : default(bool?)) ?? false;
    }

    public void Craft(Recipe r)
    {
        // Lo de estación se encarga en ella (`estaciones.md` §2).
        if (!Crafting.InTab(r))
        {
            return;
        }
        long? left = Crafting.Craft(r, Inventory, nearCampfire: NearCampfire(), nearWorkbench: NearWorkbench());
        if (left is null)
        {
            return;
        }
        foreach (var x in _crafting.LearnFrom(r.Result))
        {
            News.Learn(x.Result, _clock);
        }
        if (left.Value > 0)
        {
            _toast("Mochila llena");
            _dropAtFeet(r.Result, left.Value);
        }
        _invChanged();
    }

    public void Select(long slot)
    {
        if (slot < 0 || slot >= global::Worldloom.Features.Inventory.Domain.Inventory.HotbarSize)
        {
            return;
        }
        if (D.L(Selected.Value) != slot)
        {
            _placeYaw = 0.0;
        }
        Selected.Value = slot;
        _playerDirty = true;
        _showSlotHint();
    }

    /// <summary>
    /// El nombre de lo elegido y qué hace (la antorcha: cómo prenderla),
    /// sobre la barra por [slotHintSeconds]; a pie solamente.
    /// </summary>
    public void _showSlotHint()
    {
        var hand = _inHand;
        if ((hand is null) || (!_onFoot))
        {
            SlotHint.Value = null;
            return;
        }
        var name = hand.Def.Name;
        SlotHint.Value = (hand.Id == Items.Antorcha) ? _torchOn ? $"{name}  ·  Clic / T: guardar  ·  Clic mirando al pasto: prenderlo" : $"{name}  ·  Clic / T: prender" : (hand.Def.Kind == ItemKind.Food || FoodClick.IsDish(hand.Id)) ? $"{name}  ·  Clic: comer" : name;
        _slotHintUntil = _clock + SlotHintSeconds;
    }

    public void MoveSlot(long from, long to)
    {
        Inventory.Move(from, to);
        _invChanged();
    }

    public void SplitSlot(long i)
    {
        Inventory.Split(i);
        _invChanged();
    }

    public void QuickMoveSlot(long i)
    {
        Inventory.QuickMove(i);
        _invChanged();
    }

    public void DropSlot(long i)
    {
        var s = Inventory.TakeSlot(i);
        if (s is null)
        {
            return;
        }
        _invChanged();
        _dropAtFeet(s.Id, s.Count);
    }

    /// <summary>Ordena la mochila sin la barra (`inventario.md` §3).</summary>
    public void SortBag(StorageSort key = null)
    {
        key ??= StorageSort.Type;
        StorageQuery.Sort(Inventory, key, from: global::Worldloom.Features.Inventory.Domain.Inventory.HotbarSize);
        _invChanged();
    }
    ValueListenable<long> InventoryUiModel.Revision => Revision;
    ValueListenable<long> InventoryUiModel.Selected => Selected;
    ValueListenable<bool> InventoryUiModel.Open => Open;
    ValueListenable<string> InventoryUiModel.Prompt => Prompt;
    ValueListenable<DartList<string>> InventoryUiModel.Toasts => Toasts;
    ValueListenable<string> InventoryUiModel.SlotHint => SlotHint;
    ValueListenable<bool> InventoryUiModel.HudVisible => HudVisible;
    ValueListenable<bool> InventoryUiModel.BarDimmed => BarDimmed;
}

/// <summary>
/// Una herramienta que se blande con el tajo de la tala (`picar.md` §6):
/// su malla en la mano del viajero (3.ª persona, colgada del codo), su
/// malla en la vista (1.ª persona) y qué pasa al pegar.
/// </summary>
public partial class SwingTool
{
    /// <summary>En la mano del modelo (lo cuelga quien la registra).</summary>
    public readonly Node InHand;
    /// <summary>En la mano de la vista (`HandView.rightItem`).</summary>
    public readonly Node FirstPerson;
    /// <summary>
    /// En el instante del golpe: desde [eye] mirando a [look] (unitario).
    /// Devuelve si pegó (rebote, sacudida).
    /// </summary>
    public readonly System.Func<Vector3, Vector3, bool> Impact;
    /// <summary>De arriba abajo (pico) en vez de horizontal (hacha).</summary>
    public readonly bool Overhead;
    /// <summary>Cuánto más rápido va el tajo (el pico, ~1,8: `picar.md` §7).</summary>
    public readonly double Speed;

    public SwingTool(Node inHand, Node firstPerson, System.Func<Vector3, Vector3, bool> impact, bool overhead = true, double speed = 1.0)
    {
        this.InHand = inHand;
        this.FirstPerson = firstPerson;
        this.Impact = impact;
        this.Overhead = overhead;
        this.Speed = speed;
    }
}
