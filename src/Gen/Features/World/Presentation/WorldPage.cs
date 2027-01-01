// Traducido de features/world/presentation/world_page.dart.
#nullable disable
using Worldloom.Features.Graphics.Domain;
using Worldloom.Features.Graphics.Presentation;
namespace Worldloom.Features.World.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Worlds = global::Worldloom.Features.Worlds.Presentation.Worlds;


/// <summary>Pantalla principal: volar sobre el planeta, o verlo desde órbita (Tab).</summary>
public partial class WorldPage : StatefulWidget
{
    /// <summary>
    /// `--foto-dev &lt;carpeta&gt;` (`herramientas_dev.md` §7).
    /// Solo pruebas (`--entrar`): cierra el inicio al cargar, para manejar
    /// el juego con teclas de verdad (`ui.md` §13.8.1).
    /// </summary>
    public static bool AutoEnter = false;
    public static string DevPhotoDir;

    public WorldPage(Key key = null) : base(key: key)
    {
    }

    public override State<WorldPage> CreateState()
    {
        return new WorldPageState();
    }
}

public partial class WorldPageState : State<WorldPage>
{
    /// <summary>
    /// Las pruebas y la medición corren sin foco (monitor 2): no se pausan,
    /// salvo con `ALAS_FOCO=1` (para probar esto mismo).
    /// </summary>
    public static readonly bool _awayPauses = ((!TestMode.On) && (!WorldGame.Autopilot)) || (DartPlatform.Environment["ALAS_FOCO"] == "1");
    public static readonly DartSet<LogicalKeyboardKey> _synthKeys = D.Build(new DartSet<LogicalKeyboardKey>(), l1_ =>
    {
        foreach (var k in HeldKeys.Latch.PolledKeys)
        {
            if ((DartString.Length(k.KeyLabel) == 1) || (k == LogicalKeyboardKey.Space) || (k == LogicalKeyboardKey.Escape) || (k == LogicalKeyboardKey.Tab) || (k.KeyId >= LogicalKeyboardKey.F1.KeyId && k.KeyId <= LogicalKeyboardKey.F12.KeyId))
            {
                l1_.Add(k);
            }
        }
    });
    /// <summary>`ALAS_SIN_HUD=1`: sin HUD ni manos, para las fotos de prueba.</summary>
    public static readonly bool _noHud = DartPlatform.Environment["ALAS_SIN_HUD"] == "1";
    public static readonly DartList<LogicalKeyboardKey> _digits = DartList<LogicalKeyboardKey>.Unmodifiable(new LogicalKeyboardKey[]
    {
        LogicalKeyboardKey.Digit1,
        LogicalKeyboardKey.Digit2,
        LogicalKeyboardKey.Digit3,
        LogicalKeyboardKey.Digit4,
        LogicalKeyboardKey.Digit5,
        LogicalKeyboardKey.Digit6,
        LogicalKeyboardKey.Digit7,
        LogicalKeyboardKey.Digit8,
    });
    public readonly WorldGame _game = new WorldGame();
    public readonly DartRandom _random = new DartRandom();
    public readonly MouseCapture _mouse = new MouseCapture();
    public readonly IdleNotice _idle = new IdleNotice();
    /// <summary>
    /// La ventana sin foco (`ui.md` §13.8): se suelta lo que se mantenía, el
    /// mundo se detiene en solo y el render baja a 10 cuadros por segundo.
    /// </summary>
    private WindowFocus _windowLate;
    private bool _windowLateSet;
    public WindowFocus _window
    {
        get
        {
            if (!_windowLateSet) { _windowLate = new WindowFocus(onLost: _releaseAll); _windowLateSet = true; }
            return _windowLate;
        }
        set { _windowLate = value; _windowLateSet = true; }
    }
    private CoopController _coopLate;
    private bool _coopLateSet;
    public CoopController _coop
    {
        get
        {
            if (!_coopLateSet) { _coopLate = new CoopController(_game); _coopLateSet = true; }
            return _coopLate;
        }
        set { _coopLate = value; _coopLateSet = true; }
    }
    /// <summary>
    /// El buscador de versiones (lo comparten la esquina del inicio y el
    /// panel de ajustes).
    /// </summary>
    private UpdateController _updatesLate;
    private bool _updatesLateSet;
    public UpdateController _updates
    {
        get
        {
            if (!_updatesLateSet) { _updatesLate = new UpdateController(new GitHubUpdateService(currentVersion: AppVersionLib.AppVersion, beforeExit: _coop.Leave)); _updatesLateSet = true; }
            return _updatesLate;
        }
        set { _updatesLate = value; _updatesLateSet = true; }
    }
    private LoopController _loopLate;
    private bool _loopLateSet;
    public LoopController _loop
    {
        get
        {
            if (!_loopLateSet) { _loopLate = D.Also(new LoopController(_game, _coop), o4_ =>
            {
                o4_.HasFlyer = () => _creatures.HasBird || _creatures.Party.Party.Any((Companion c) => GearBody.Of(c.Species).Flies);
            }); _loopLateSet = true; }
            return _loopLate;
        }
        set { _loopLate = value; _loopLateSet = true; }
    }
    /// <summary>Recursos, inventario, fogata y noche (`recursos.md`).</summary>
    private CampController _campLate;
    private bool _campLateSet;
    public CampController _camp
    {
        get
        {
            if (!_campLateSet) { _campLate = new CampController(_game, _coop); _campLateSet = true; }
            return _campLate;
        }
        set { _campLate = value; _campLateSet = true; }
    }
    /// <summary>Caza, trampas, pesca, buceo y comidas (`pesca_y_cocina.md`).</summary>
    private WildController _wildLate;
    private bool _wildLateSet;
    public WildController _wild
    {
        get
        {
            if (!_wildLateSet) { _wildLate = D.Also(new WildController(_game, _camp, _coop), o5_ => { o5_.OfferToCreature = _creatures.OfferFood; }); _wildLateSet = true; }
            return _wildLate;
        }
        set { _wildLate = value; _wildLateSet = true; }
    }
    /// <summary>Picar y rearmar el terreno con voxels (`picar.md`).</summary>
    private DigController _digLate;
    private bool _digLateSet;
    public DigController _dig
    {
        get
        {
            if (!_digLateSet) { _digLate = new DigController(_game, _coop, _camp); _digLateSet = true; }
            return _digLate;
        }
        set { _digLate = value; _digLateSet = true; }
    }
    private LiquidController _liquidLate;
    private bool _liquidLateSet;
    public LiquidController _liquid
    {
        get
        {
            if (!_liquidLateSet) { _liquidLate = new LiquidController(_game, _coop, _camp, _dig); _liquidLateSet = true; }
            return _liquidLate;
        }
        set { _liquidLate = value; _liquidLateSet = true; }
    }
    public readonly DartStreamController<PanelCommand> _panel = DartStreamController<PanelCommand>.Broadcast();
    public bool _padHolding = false;
    public bool _padUse = false;
    /// <summary>Criaturas, doma y Códice (`criaturas.md`): J, H, V y X.</summary>
    private CreatureController _creaturesLate;
    private bool _creaturesLateSet;
    public CreatureController _creatures
    {
        get
        {
            if (!_creaturesLateSet) { _creaturesLate = D.Also(new CreatureController(_game), o6_ =>
            {
                o6_.Carried = ((string id) => _camp.Inventory.Count(id));
                o6_.InHand = () => _camp.InHand?.Id;
                o6_.OnPet = _camp.HandTouch;
                o6_.FoodNode = _camp.LooseFood;
                o6_.OnBite = _camp.CreatureBite;
                o6_.OnResearch = _researchDone;
                o6_.OnMilestone = _researchMilestone;
                o6_.OnGift = g => _camp.Gifts.Give(g);
            }); _creaturesLateSet = true; }
            return _creaturesLate;
        }
        set { _creaturesLate = value; _creaturesLateSet = true; }
    }
    /// <summary>
    /// Las pistas cercanas del Códice (`codice_v2.md` §3): en el lugar de
    /// la guía cuando ya terminó.
    /// </summary>
    private CodexHintsController _hintsLate;
    private bool _hintsLateSet;
    public CodexHintsController _hints
    {
        get
        {
            if (!_hintsLateSet) { _hintsLate = new CodexHintsController(creatures: _creatures, me: () => (_game.PlanetSeed is null) ? (Vector3)(null) : (Vector3)(_game.LocalState.Active.Position), enabled: () => CodicePhoto.Dir is not null, legends: _hintLegends, seed: () => _game.PlanetSeed); _hintsLateSet = true; }
            return _hintsLate;
        }
        set { _hintsLate = value; _hintsLateSet = true; }
    }
    /// <summary>Peleas por fases en zona y su coop (`combate.md`): 1–6, Intro, clic.</summary>
    private CombatController _combatLate;
    private bool _combatLateSet;
    public CombatController _combat
    {
        get
        {
            if (!_combatLateSet) { _combatLate = new CombatController(_game, _coop, _creatures, _camp); _combatLateSet = true; }
            return _combatLate;
        }
        set { _combatLate = value; _combatLateSet = true; }
    }
    /// <summary>El fuego que se propaga y prende flechas (`fuego.md`).</summary>
    private FireController _fireLate;
    private bool _fireLateSet;
    public FireController _fire
    {
        get
        {
            if (!_fireLateSet) { _fireLate = new FireController(_game, _camp); _fireLateSet = true; }
            return _fireLate;
        }
        set { _fireLate = value; _fireLateSet = true; }
    }
    /// <summary>Aldeas, entrenadores, liga y legendarios (`aldeas_y_liga.md`).</summary>
    private VillageController _villagesLate;
    private bool _villagesLateSet;
    public VillageController _villages
    {
        get
        {
            if (!_villagesLateSet) { _villagesLate = new VillageController(_game, inventory: () => _camp.Inventory, creatures: _creatures); _villagesLateSet = true; }
            return _villagesLate;
        }
        set { _villagesLate = value; _villagesLateSet = true; }
    }
    private DungeonController _dungeonsLate;
    private bool _dungeonsLateSet;
    public DungeonController _dungeons
    {
        get
        {
            if (!_dungeonsLateSet) { _dungeonsLate = new DungeonController(game: _game, coop: _coop, camp: _camp, villages: _villages, creatures: _creatures, combat: _combat, fire: _fire, dig: _dig); _dungeonsLateSet = true; }
            return _dungeonsLate;
        }
        set { _dungeonsLate = value; _dungeonsLateSet = true; }
    }
    LairController _lairs;
    public readonly FocusNode _focus = new FocusNode();
    /// <summary>La tortuga colosal del continente de inicio (`colosales.md` §7).</summary>
    private ColossusController _colossusLate;
    private bool _colossusLateSet;
    public ColossusController _colossus
    {
        get
        {
            if (!_colossusLateSet) { _colossusLate = new ColossusController(_game, villages: () => _villages.World, scare: _wild.ScareFrom, keepouts: () => D.Build(new DartList<ProtectedZone>(), l7_ =>
            {
                foreach (var b in _building.State.Bases.Values)
                {
                    if (b.Carrier is null)
                    {
                        l7_.Add(new ProtectedZone(default(ProtectedZone.CtorAt), b.Center.Normalized(), _building.State.RadiusOf(b.Id) + ProtectedZones.Margin));
                    }
                }
                foreach (var p in _camp.Placed)
                {
                    l7_.Add(new ProtectedZone(default(ProtectedZone.CtorAt), p.Position.Normalized(), ProtectedZones.Margin));
                }
            }), voice: GameSounds.Titan, talk: (Village v, Villager p) => { _villages.TalkTo(v, p); }, coop: _coop, say: (string t) => { _camp.Say(t); }, carried: (string k, Vector3 c, Vector3 u, Vector3 e) => { _building.MoveCarrier(k, c, u, e); }, foundBase: (string k, string n, Vector3 c, Vector3 u, Vector3 e) => { _building.FoundCarried(k, n, c, u, e); }); _colossusLateSet = true; }
            return _colossusLate;
        }
        set { _colossusLate = value; _colossusLateSet = true; }
    }
    /// <summary>La música sintetizada (`audio.md` §8).</summary>
    private MusicController _musicLate;
    private bool _musicLateSet;
    public MusicController _music
    {
        get
        {
            if (!_musicLateSet) { _musicLate = new MusicController(_game, fighting: () => _combat.Busy); _musicLateSet = true; }
            return _musicLate;
        }
        set { _musicLate = value; _musicLateSet = true; }
    }
    /// <summary>Bases, construcción, viaje rápido y equipo del ave (`construccion.md`).</summary>
    private BuildingController _buildingLate;
    private bool _buildingLateSet;
    public BuildingController _building
    {
        get
        {
            if (!_buildingLateSet) { _buildingLate = new BuildingController(_game, _coop, _camp, _creatures); _buildingLateSet = true; }
            return _buildingLate;
        }
        set { _buildingLate = value; _buildingLateSet = true; }
    }
    /// <summary>
    /// Granja: huerta, animales, corral y ayudantes (`granja.md`).
    /// Estaciones de crafteo y sus colas (`estaciones.md`).
    /// </summary>
    private StationController _stationsLate;
    private bool _stationsLateSet;
    public StationController _stations
    {
        get
        {
            if (!_stationsLateSet) { _stationsLate = new StationController(_game, _coop, _camp, _building); _stationsLateSet = true; }
            return _stationsLate;
        }
        set { _stationsLate = value; _stationsLateSet = true; }
    }
    private FarmController _farmLate;
    private bool _farmLateSet;
    public FarmController _farm
    {
        get
        {
            if (!_farmLateSet) { _farmLate = new FarmController(_game, _coop, _camp, () => _building.State); _farmLateSet = true; }
            return _farmLate;
        }
        set { _farmLate = value; _farmLateSet = true; }
    }
    /// <summary>Primeros pasos y panel de controles (`guia.md`).</summary>
    private GuideController _guideLate;
    private bool _guideLateSet;
    public GuideController _guide
    {
        get
        {
            if (!_guideLateSet) { _guideLate = new GuideController(riderPosition: () =>
            {
                var s = _game.LocalState;
                return s.Mounted ? (Vector3)(null) : (Vector3)(s.Rider.Position);
            }, snapshot: (double walked) =>
            {
                var inv = _camp.Inventory;
                if (((bool)(object)_camp.Open.Value))
                {
                    _bagOpened = true;
                }
                return new GuideSnapshot(walked: walked, items: inv.Slots.Fold(0L, (long n, ItemStack s) => n + ((s is { } t8_ ? ((long?)t8_.Count) : default(long?)) ?? 0)), bagOpened: _bagOpened, settled: inv.Count(Items.Hacha) > 0 || inv.Count(Items.Fogata) > 0 || _camp.Placed.Any((PlacedRecord p) => p.Type == Items.Fogata));
            }, facts: () =>
            {
                if (_game.PlanetLoading || _showStart)
                {
                    return null;
                }
                var s = _game.LocalState;
                var inv = _camp.Inventory;
                double hour = D.R(_game.Hour.Value);
                return new TipFacts(has: (string id) => inv.Count(id) > 0, held: (inv.Slots[D.L(_camp.Selected.Value)] is { } t9_ ? t9_.Id : default(string)), fighting: _combat.Busy, health: _game.Health.Fraction, bonded: _creatures.Codex.BondedSpecies, riding: _game.OnCreature, flying: s.Mounted && (!s.Bird.Body.IsGrounded), powers: _loop.Powers, night: hour >= 19.5 || hour < 5L, bases: _building.BaseCount, stations: _stationCount(), villages: _villages.Progress.Visited.Length, workers: _farm.WorkerCount);
            }); _guideLateSet = true; }
            return _guideLate;
        }
        set { _guideLate = value; _guideLateSet = true; }
    }
    /// <summary>Ya abrió la mochila en esta sesión (paso 2 del inicio).</summary>
    public bool _bagOpened = false;

    /// <summary>Con un menú delante, lo de la mira no se dibuja encima.</summary>
    public bool _anyMenu()
    {
        return _menu.Open || ((bool)(object)_camp.Open.Value) || (((BuildPanel)(object)_building.Panel.Value) is not null) || _villages.PanelOpen || (_mouse.Available && (!_mouse.Captured));
    }
    public long _stationsAt = -1;
    public long _stationsSeen = 0;
    /// <summary>El claro de práctica y su armero (`tutorial_combate.md`).</summary>
    private PracticeController _practiceLate;
    private bool _practiceLateSet;
    public PracticeController _practice
    {
        get
        {
            if (!_practiceLateSet) { _practiceLate = new PracticeController(game: _game, combat: _combat, camp: _camp, guide: _guide); _practiceLateSet = true; }
            return _practiceLate;
        }
        set { _practiceLate = value; _practiceLateSet = true; }
    }
    /// <summary>El gancho y el planeo del viajero (`santuarios_y_mazmorras.md` §3).</summary>
    private ThreadController _threadsLate;
    private bool _threadsLateSet;
    public ThreadController _threads
    {
        get
        {
            if (!_threadsLateSet) { _threadsLate = new ThreadController(_game, powers: () => TestMode.On ? ThreadPowers.Full : _loop.Powers, groundHit: _dig.RaycastFar, prey: _creatures.HookPrey, hands: () => _camp.Hands, friends: () => _coop.Friends); _threadsLateSet = true; }
            return _threadsLate;
        }
        set { _threadsLate = value; _threadsLateSet = true; }
    }
    /// <summary>Molinos, hilo, taladros y vetas (`energia_y_maquinas.md`).</summary>
    private EnergyController _energyLate;
    private bool _energyLateSet;
    public EnergyController _energy
    {
        get
        {
            if (!_energyLateSet) { _energyLate = new EnergyController(game: _game, coop: _coop, camp: _camp, building: _building, stations: _stations, villages: _villages, handAt: () => _threads.HandAt(0L)); _energyLateSet = true; }
            return _energyLate;
        }
        set { _energyLate = value; _energyLateSet = true; }
    }
    /// <summary>Las cintas con su carga (`cintas.md`).</summary>
    private BeltsController _beltsLate;
    private bool _beltsLateSet;
    public BeltsController _belts
    {
        get
        {
            if (!_beltsLateSet) { _beltsLate = new BeltsController(game: _game, coop: _coop, camp: _camp, building: _building, energy: _energy, handAt: () => _threads.HandAt(0L), rockAt: (Vector3 p) => _dig.SolidAt(p)); _beltsLateSet = true; }
            return _beltsLate;
        }
        set { _beltsLate = value; _beltsLateSet = true; }
    }
    /// <summary>Las torres del hilo (`obras_grandes.md`).</summary>
    private WorksController _worksLate;
    private bool _worksLateSet;
    public WorksController _works
    {
        get
        {
            if (!_worksLateSet) { _worksLate = new WorksController(game: _game, coop: _coop, camp: _camp, building: _building, villages: _villages, energy: _energy); _worksLateSet = true; }
            return _worksLate;
        }
        set { _worksLate = value; _worksLateSet = true; }
    }
    /// <summary>Las balsas y su viento (`balsa_y_viento.md`).</summary>
    private RaftController _raftsLate;
    private bool _raftsLateSet;
    public RaftController _rafts
    {
        get
        {
            if (!_raftsLateSet) { _raftsLate = new RaftController(_game, _building, _coop); _raftsLateSet = true; }
            return _raftsLate;
        }
        set { _raftsLate = value; _raftsLateSet = true; }
    }
    /// <summary>
    /// El mapa, la cartografía, las marcas y el catalejo
    /// (`mapa_y_marcas.md`).
    /// </summary>
    private MapController _mapLate;
    private bool _mapLateSet;
    public MapController _map
    {
        get
        {
            if (!_mapLateSet) { _mapLate = D.Also(new MapController(_game, _camp), o10_ =>
            {
                o10_.Say = _camp.Say;
                o10_.PlacesSource = _mapPlaces;
            }); _mapLateSet = true; }
            return _mapLate;
        }
        set { _mapLate = value; _mapLateSet = true; }
    }
    /// <summary>El control (Xbox, PlayStation…), junto con el teclado.</summary>
    private GamepadInput _padLate;
    private bool _padLateSet;
    public GamepadInput _pad
    {
        get
        {
            if (!_padLateSet) { _padLate = new GamepadInput(onAction: _onPad); _padLateSet = true; }
            return _padLate;
        }
        set { _padLate = value; _padLateSet = true; }
    }
    /// <summary>
    /// Abre o cierra el inventario: suelta el mouse al abrir y lo vuelve a
    /// capturar al cerrar si estaba capturado (`recursos.md` §8.3).
    /// </summary>
    public bool _capturedBeforeInventory = false;
    /// <summary>
    /// La pantalla de inicio (jugar solo, crear sala, unirse) sobre el mundo.
    /// Tras un cambio de mundo no: ya eligió dónde jugar (`mundos.md` §8.1).
    /// </summary>
    public bool _showStart = _askedMenu() || !(Worlds.Switches > 0 || WorldGame.Autopilot || WorldGame.BirdDemo || BowPhoto.On || (ArrowPhoto.Dir is not null) || (SpellPhoto.Dir is not null) || (ColossusController.PhotoDir is not null) || BuildingController.Probe || DigController.Probe || (RockPhoto.Dir is not null) || (TalaPhoto.Dir is not null) || (WorldPage.DevPhotoDir is not null) || (MunecoPhoto.Dir is not null) || (FiloPhoto.Dir is not null) || (DomaPhoto.Dir is not null) || (ComidaClicPhoto.On is not null) || (ManoPhoto.On is not null) || (CaidaPhoto.On is not null) || (MonturasPhoto.On is not null) || (SemillasPhoto.On is not null) || (PiedraPhoto.Dir is not null) || (FloraPhoto.Dir is not null) || (BosquePhoto.Dir is not null) || (ParejaPhoto.Dir is not null) || (NadoPhoto.Dir is not null) || (CorrerPhoto.Dir is not null) || (HilosPhoto.Dir is not null) || (EnergiaPhoto.Dir is not null) || (ObraPhoto.Dir is not null) || (CintasPhoto.Dir is not null) || (TemploPhoto.Dir is not null) || (GolpePhoto.Dir is not null) || (AguaPhoto.Dir is not null) || (ForjaPhoto.Dir is not null) || (BalsaPhoto.Dir is not null) || (PostesPhoto.Dir is not null) || (DomaGanadaPhoto.Dir is not null) || (BirdPhoto.Dir is not null) || (TensionPhoto.Dir is not null) || (VadeoPhoto.Dir is not null) || (CocinaPhoto.On is not null) || (CloudPhoto.Dir is not null) || (WindPhoto.Dir is not null) || (SkyPhoto.Dir is not null) || (MapPhoto.Dir is not null) || (LakePhoto.Dir is not null) || (StationController.PhotoDir is not null) || (RecipePhoto.Dir is not null) || (GuidePhoto.Dir is not null) || (TiersPhoto.Dir is not null) || (FaunaPhoto.On is not null) || (PulidoPhoto.On is not null) || (GearPhoto.Dir is not null) || (CodicePhoto.Dir is not null) || (RecruitProbe.Dir is not null) || (PerfProbe.Dir is not null) || (PostsProbe.Dir is not null) || (CasasPhoto.Dir is not null) || (PuebloPhoto.Dir is not null) || (CopaPhoto.Dir is not null) || (OlasPhoto.Dir is not null) || (HachaPhoto.Dir is not null) || (DigController.CavePhotoDir is not null) || CoopController.AutoCreate || (CoopController.AutoJoin is not null) || TrailerDirector.On);
    /// <summary>Si quien montó la página pidió abrir en el menú (una vez).</summary>
    public static bool _askedMenu()
    {
        bool asked = Worlds.ToMenu;
        Worlds.ToMenu = false;
        return asked;
    }

    /// <summary>El menú principal (`menu_principal.md`).</summary>
    public readonly MainMenuController _main = new MainMenuController();
    /// <summary>«Jugar con amigos» abierto desde la pausa, sobre el juego.</summary>
    public bool _friends = false;
    /// <summary>El aviso al anfitrión antes de salir al menú.</summary>
    public bool _askLeave = false;
    /// <summary>El fundido a negro al entrar y salir del menú.</summary>
    public bool _veil = false;
    /// <summary>El menú de pausa de Esc (`ui.md` §13).</summary>
    public readonly PauseMenuController _menu = new PauseMenuController();
    /// <summary>
    /// F4: el panel de desarrollo (viajero, ave, hora, cel shading); nunca
    /// sale solo (`ui.md` §13.4).
    /// </summary>
    public bool _devPanel = false;
    /// <summary>El panel de herramientas de desarrollo (F9, `herramientas_dev.md`).</summary>
    public bool _devTools = false;
    /// <summary>El aviso chico de abajo (HUD oculto, herramientas apagadas).</summary>
    public readonly KeyNoticeController _notice = new KeyNoticeController();
    /// <summary>La pestaña con que abre el panel (para `--foto-dev`).</summary>
    public long _devTab = 0;
    private DevHost _devHostLate;
    private bool _devHostLateSet;
    public DevHost _devHost
    {
        get
        {
            if (!_devHostLateSet) { _devHostLate = new DevHost(give: (string id, long n) => { _camp.Receive(new DartMap<string, long> { { id, n } }); }, spawnWild: (SpeciesDef sp) =>
            {
                var (at, f) = _groundAhead(5.0);
                _creatures.DevSpawnWild(sp, at + (at.Normalized() * 0.3), -f);
            }, tame: _creatures.DevTame, spawnAnimal: (AnimalDef a) =>
            {
                var (at, f) = _groundAhead(4.0);
                _wild.DebugPlace(a, at, -f, id: 991000 + _devAnimals++, frozen: false);
            }, hour: _game.Hour, setHour: _game.SetHour, setWeather: (double i) => { if (_game.Weather is { } t11_) t11_.Force(i, _game.WorldTime); }, goCave: _dig.DevGoCave, goTitan: () => _colossus.TestJump(dev: true), goVillage: () => _villages.TestJump(dev: true), say: _camp.Say); _devHostLateSet = true; }
            return _devHostLate;
        }
        set { _devHostLate = value; _devHostLateSet = true; }
    }
    public long _devAnimals = 0;
    /// <summary>Aviso del coop arriba al centro (p. ej. «El anfitrión cerró la sala»).</summary>
    public string _banner;
    public DartTimer _bannerTimer;
    public string _lastNotice;
    /// <summary>
    /// Las barras de abajo a la izquierda (vida, estamina, equipo): el panel
    /// de info termina encima de ellas.
    /// </summary>
    public readonly GlobalKey<State<StatefulWidget>> _barsKey = new GlobalKey<State<StatefulWidget>>();
    public double _barsHeight = 150.0;
    /// <summary>
    /// El clic derecho está apretado (y ya se usó): no se usa dos veces si
    /// llega por más de un camino.
    /// </summary>
    public bool _rightHeld = false;
    /// <summary>
    /// El izquierdo, como el derecho: leído de Windows cada cuadro con el
    /// mouse capturado (`ui.md` §13.8.1). Por eventos, con FPS bajos los
    /// clics llegaban segundos tarde, en cola, igual que las teclas.
    /// </summary>
    public bool _leftHeld = false;
    public bool _bondPolled = false;
    public bool _synthKey = false;
    public readonly DartSet<LogicalKeyboardKey> _synthDown = new DartSet<LogicalKeyboardKey>();
    /// <summary>Cuándo leyó [_pollKeys] por última vez (ms de [_pollClock]).</summary>
    public readonly DartStopwatch _pollClock = D.Also(new DartStopwatch(), o12_ => { o12_.Start(); });
    public long _pollAt = D.Shl((-1L), 30);
    /// <summary>El panel de estaciones que puso esta página (`mundos.md` §8.5).</summary>
    public System.Func<global::Worldloom.Interfaz.Widget> _stationPanel;
    public bool _ready = false;
    public bool _wasCaptured = false;
    public bool _generating = false;
    public object _error;

    /// <summary>Si la ventana está afuera y eso cuenta.</summary>
    public bool _away
    {
        get => _awayPauses && (!((bool)(object)_window.Focused.Value));
    }

    /// <summary>
    /// Al perder el foco ([WindowFocus] ya pasó las teclas a viejas con
    /// `HeldKeys.forgetAll`): se suelta todo lo que se mantenía.
    /// </summary>
    public void _releaseAll()
    {
        _creatures.SetBondHeld(false);
        _game.CrouchHeld = false;
        FlightPhysics.DevFlyDown = false;
        _camp.InteractUp();
        _farm.ButcherUp();
    }

    public void _onWindowFocus()
    {
        if (Mounted && _awayPauses)
        {
            SetState(() =>
            {
            });
        }
    }

    /// <summary>Una tarea del Códice cumplida (`codice_v2.md` §1.2): aviso arriba.</summary>
    public void _researchDone((DartList<(long Points, ResearchReward Reward)> Milestones, SpeciesDef Species, bool Studied, CodexTask Task) d)
    {
        var s = d.Species;
        if (d.Studied)
        {
            // Su pieza rara de equipo, si tiene (`fauna_por_planeta.md` §5).
            var p = GearItems.ForSpecies(s.Number);
            if (p is not null)
            {
                _camp.Give(p.Name, $"Solo para {s.Name}: {p.Effect}", new DartMap<string, long> { { p.Id, 1L } });
            }
        }
    }

    /// <summary>La página «Diario» del libro (`codice_v2.md` §4).</summary>
    public (long ExploredCells, DartList<string> LegendHomes, long LegendsDefeated, long LegendsSeen, long LegendsTotal, string Name, DartSet<long> Possible, long Seed, long ShrinesAwake, double SurveyProgress, long TotalCells, long VillagesTotal, long VillagesVisited) _diary()
    {
        long seed = _game.PlanetSeed ?? 0;
        var survey = _hints.Survey;
        var world = _villages.World;
        var progress = _villages.Progress;
        var towns = D.Build(new DartList<long>(), l13_ =>
        {
            foreach (var v in (world is { } t14_ ? t14_.Villages : default(DartList<Village>)) ?? new DartList<Village>())
            {
                if (v.Kind != VillageKind.Camp)
                {
                    l13_.Add(v.Id);
                }
            }
        });
        var me = _game.LocalState.Active.Position;
        DartList<string> homes = _creatures.Codex.HasReward(ResearchReward.LegendHint) ? D.Build(new DartList<string>(), l15_ =>
        {
            foreach ((Vector3 At, string Text) h in _hintLegends())
            {
                l15_.Add(($"{h.Text} {CodexHints.BearingName(me, h.At)} " + $"({CodexHints.DistanceLabel(h.At.DistanceTo(me))})"));
            }
        }) : new DartList<string>();
        return (ExploredCells: D.L(_map.Explored.Value), LegendHomes: homes, LegendsDefeated: progress.LegendDefeated.Length, LegendsSeen: progress.LegendSeen.Length, LegendsTotal: (world is { } t18_ ? ((long?)t18_.LegendHomes.Length) : default(long?)) ?? 0, Name: PlanetNames.Of(seed), Possible: (survey is { } t16_ ? t16_.Possible : default(DartSet<long>)), Seed: seed, ShrinesAwake: _loop.ShrineCount, SurveyProgress: (survey is { } t17_ ? ((double?)t17_.Progress) : default(double?)) ?? 0.0, TotalCells: 6 * MapGrid.N * MapGrid.N, VillagesTotal: towns.Length, VillagesVisited: towns.Where(((a0) => progress.Visited.Contains(a0))).Length);
    }

    /// <summary>
    /// Lo que el mapa grande anota solo: donde ya entraste
    /// (`mapa_y_marcas.md` §5.3).
    /// </summary>
    public DartList<MapPlace> _mapPlaces()
    {
        return MapPlaces.Of(villages: (_villages.World is { } t19_ ? t19_.Villages : default(DartList<Village>)) ?? new DartList<Village>(), visited: _villages.Progress.Visited, shrines: _loop.AwakeShrines());
    }

    /// <summary>Las moradas de los legendarios sin vencer (con su hito, §2).</summary>
    public DartList<(Vector3 At, string Text)> _hintLegends()
    {
        var world = _villages.World;
        var config = _game.Config;
        if ((world is null) || (config is null))
        {
            return new DartList<(Vector3 At, string Text)>();
        }
        return D.Build(new DartList<(Vector3 At, string Text)>(), l20_ =>
        {
            foreach (var h in world.LegendHomes)
            {
                if (!_villages.Progress.LegendDefeated.Contains(h.Number))
                {
                    l20_.Add(D.Let<(string, Vector3), (Vector3 At, string Text)>(($"{((CreatureFamilyLib.SpeciesByNumber(h.Number) is { } t21_ ? t21_.Name : default(string)) ?? "Un legendario")} vive", h.Direction.Normalized() * config.Radius), static r_ => (At: r_.Item2, Text: r_.Item1)));
                }
            }
        });
    }

    /// <summary>El premio de un hito de investigación (`codice_v2.md` §2).</summary>
    public void _researchMilestone((long Points, ResearchReward Reward) m)
    {
        var why = $"Códice: {m.Points} puntos";
        switch (m.Reward)
        {
            case var c22_ when c22_ == ResearchReward.CopperPick:
                _camp.Give(CodexResearch.RewardLabel(m.Reward), why, new DartMap<string, long> { { ToolTiers.PicoCobre, 1L } });
                break;
            case var c23_ when c23_ == ResearchReward.IronFarmTools:
                _camp.Give(CodexResearch.RewardLabel(m.Reward), why, new DartMap<string, long> { { ToolTiers.AzadaHierro, 1L }, { ToolTiers.RegaderaHierro, 1L } });
                break;
            case var c24_ when c24_ == ResearchReward.AmuletRecipes:
                _camp.Say(why);
                _camp.LearnRecipes(GearItems.Amulets);
                break;
            case var c25_ when (c25_ == ResearchReward.RareCoat || c25_ == ResearchReward.LegendHint):
                _camp.Say($"{why} · {CodexResearch.RewardLabel(m.Reward)}");
                break;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>Cuántas estaciones hay puestas; se recuenta solo si cambió la obra.</summary>
    public long _stationCount()
    {
        var b = _building.State;
        if (b.Revision != _stationsAt)
        {
            _stationsAt = b.Revision;
            _stationsSeen = D.Build(new DartList<long>(), l27_ =>
            {
                foreach (long id in b.Pieces.Keys)
                {
                    if (StationState.StationOf(b, id) is not null)
                    {
                        l27_.Add(id);
                    }
                }
            }).Length;
        }
        return _stationsSeen;
    }

    public void _onPad(PadAction action)
    {
        if (!Mounted)
        {
            return;
        }
        // Menú principal o de pausa abierto (`ui.md` §13.2): Start/B cierra o
        // vuelve, la cruceta elige y A entra.
        if (_menu.Open || _showStart || _friends || _askLeave || _bench.Open || _villages.PanelOpen)
        {
            LogicalKeyboardKey key = ((LogicalKeyboardKey)(action switch
            {
                var c28_ when (c28_ == PadAction.Menu || c28_ == PadAction.Cancel) => LogicalKeyboardKey.Escape,
                var c29_ when c29_ == PadAction.Up => LogicalKeyboardKey.ArrowUp,
                var c30_ when c30_ == PadAction.Down => LogicalKeyboardKey.ArrowDown,
                var c31_ when c31_ == PadAction.Left => LogicalKeyboardKey.ArrowLeft,
                var c32_ when c32_ == PadAction.Right => LogicalKeyboardKey.ArrowRight,
                var c33_ when (c33_ == PadAction.Interact || c33_ == PadAction.Confirm) => LogicalKeyboardKey.Enter,
                _ => null,
            }));
            if ((key is not null) && _villages.PanelOpen && !_menu.Open)
            {
                _villages.TalkKey(key);
            }
            else if ((key is not null) && _bench.Open)
            {
                _bench.Key(key);
            }
            else if ((key is not null) && (_showStart || _friends || _askLeave))
            {
                _coverKey(key);
            }
            else if (key is not null)
            {
                _menuKey(key);
            }
            return;
        }
        switch (action)
        {
            case var c35_ when c35_ == PadAction.Interact:
                if (((bool)(object)_camp.Open.Value))
                {
                    _panel.Add(PanelCommand.Split);
                }
                else if (_interact())
                {
                    _padHolding = true;
                }
                break;
            case var c36_ when c36_ == PadAction.Power:
                // Y: el inventario (`recursos.md` §8.3).
                _toggleInventory();
                break;
            case var c40_ when c40_ == PadAction.Menu:
                if (((ViewMode)(object)_game.Mode.Value) == ViewMode.Flight)
                {
                    _openMenu();
                }
                break;
            case var c41_ when c41_ == PadAction.Dodge:
                if (_combat.CanDodge)
                {
                    _game.Dodge();
                }
                break;
            case var c42_ when c42_ == PadAction.Up:
                if (((bool)(object)_camp.Open.Value))
                {
                    _panel.Add(PanelCommand.Up);
                }
                else
                {
                    _camp.ToggleTorch();
                }
                break;
            case var c43_ when c43_ == PadAction.Down:
                if (((bool)(object)_camp.Open.Value))
                {
                    _panel.Add(PanelCommand.Down);
                }
                break;
            case var c44_ when c44_ == PadAction.Left:
                if (((bool)(object)_camp.Open.Value))
                {
                    _panel.Add(PanelCommand.Left);
                }
                else
                {
                    _camp.Select(D.Mod((D.L(_camp.Selected.Value) + 7), 8));
                }
                break;
            case var c45_ when c45_ == PadAction.Right:
                if (((bool)(object)_camp.Open.Value))
                {
                    _panel.Add(PanelCommand.Right);
                }
                else
                {
                    _camp.Select(D.Mod((D.L(_camp.Selected.Value) + 1), 8));
                }
                break;
            case var c46_ when c46_ == PadAction.Confirm:
                if (((bool)(object)_camp.Open.Value))
                {
                    _panel.Add(PanelCommand.Confirm);
                }
                break;
            case var c47_ when c47_ == PadAction.Cancel:
                if (((bool)(object)_camp.Open.Value))
                {
                    _toggleInventory();
                }
                else
                {
                    _camp.Cancel();
                }
                break;
            default: throw new DartStateError("switch");
        }
    }

    public void _toggleInventory()
    {
        if (!((bool)(object)_camp.Open.Value))
        {
            _capturedBeforeInventory = _mouse.Captured;
            _setCaptured(false);
        }
        _camp.ToggleInventory();
        if ((!((bool)(object)_camp.Open.Value)) && _capturedBeforeInventory)
        {
            _setCaptured(true);
        }
        SetState(() =>
        {
        });
    }

    public void _onPadConnected()
    {
        var name = ((string)(object)_pad.Connected.Value);
        if (_bannerTimer is { } t48_) t48_.Cancel();
        SetState(() => { _banner = (name is null) ? "Control desconectado" : $"Control conectado: {name}"; });
        _bannerTimer = new DartTimer(new DartDuration(seconds: 4L), () =>
        {
            if (Mounted)
            {
                SetState(() => { _banner = null; });
            }
        });
    }

    /// <summary>El tráiler (`trailer.md` §1): solo el mundo, sin HUD ni avisos.</summary>
    public DartList<global::Worldloom.Interfaz.Widget> _trailerScene(DartList<global::Worldloom.Interfaz.Widget> all)
    {
        if (_showStart)
        {
            // En el menú principal, el mundo y el menú: nada del juego.
            all = all.Take(1L).ToList();
            all.Add(new Positioned(default(Positioned.CtorFill), child: new MainMenuView(menu: _main, coop: _coop, options: _menu, optionsBody: _optionsBody(), updates: _updates, beforeUpdate: _coop.Leave)));
            all.Add(new Positioned(default(Positioned.CtorFill), child: new ControlsPanel(guide: _guide)));
        }
        else if (_friends)
        {
            all.Add(new Positioned(default(Positioned.CtorFill), child: new UiPaperTheme(child: new UiPanel(open: true, title: "Jugar con amigos", closeHint: "Esc volver", onClose: () => { SetState(() => { _friends = false; }); }, maxWidth: 460.0, child: new FriendsPanel(coop: _coop, onClose: () => { SetState(() => { _friends = false; }); })))));
        }
        else if (all.Length > 1)
        {
            // Hablando con alguien, el HUD se va con fundido y queda la charla.
            var world = all[0];
            var hud = new Stack(children: all.Skip(1L).ToList());
            all = new DartList<global::Worldloom.Interfaz.Widget>
            {
                world,
                new Positioned(default(Positioned.CtorFill), child: new ValueListenableBuilder<VillagePanel>(valueListenable: _villages.Panel, builder: (BuildContext _1, VillagePanel p, global::Worldloom.Interfaz.Widget child) => new IgnorePointer(ignoring: p is not null, child: new UiFade(visible: p is null, child: child)), child: hud)),
                new Positioned(default(Positioned.CtorFill), child: new TalkView(_villages, _camp.Gifts)),
            };
        }
        all.Add(new Positioned(default(Positioned.CtorFill), child: new AskPanel(open: _askLeave, title: "¿Cerrar la sala?", text: "Eres el anfitrión: si sales, la sala se cierra para todos. Tu mundo queda guardado.", yes: "Guardar y salir", no: "Seguir jugando", onYes: () => { SetState(() => { _askLeave = false; }); D.Unawaited(_exitToMenu()); }, onNo: () => { SetState(() => { _askLeave = false; }); })));
        all.Add(new Positioned(default(Positioned.CtorFill), child: new IgnorePointer(ignoring: !_veil, child: new AnimatedOpacity(opacity: _veil ? 1.0 : 0.0, duration: new DartDuration(milliseconds: 300L), child: new ColoredBox(color: new Color(0xFF000000L))))));
        return (TrailerDirector.On || ColossusController.PlanetPhotos || (CopaPhoto.Dir is not null) || (OlasPhoto.Dir is not null)) ? all.Take(1L).ToList() : all;
    }

    /// <summary>La medición de gráficos (`opciones_graficas.md` §4).</summary>
    GraphicsBench _benchNow;
    GraphicsBench _bench => _benchNow ??= new GraphicsBench(_game);

    void _searchGraphics(double fps)
    {
        _menu.Close();
        _bench.Start(fps);
    }

    /// <summary>Las Opciones de la pausa, también en el menú principal.</summary>
    public global::Worldloom.Interfaz.Widget _optionsBody()
    {
        return new Options(menu: _menu, graphics: new GraphicsHooks(quality: _game.QualityMode, renderScale: _game.RenderScale, setQuality: m => _game.SetQualityMode(m), setOptions: _game.SetGraphics), onShowControls: () =>
        {
            if (!((bool)(object)_guide.ControlsOpen.Value))
            {
                _guide.ToggleControls();
            }
        }, onChanged: () =>
        {
            SetState(() =>
            {
            });
        });
    }

    /// <summary>Invitado en una sala: sin herramientas de desarrollo (§1).</summary>
    public bool _guest
    {
        get => (_coop.Session is { } t49_ ? ((bool?)t49_.IsHost) : default(bool?)) == false;
    }

    public void _toggleDevTools()
    {
        SetState(() => { _devTools = !_devTools; });
        if (_devTools)
        {
            _setCaptured(false);
        }
    }

    /// <summary>Un punto del suelo [ahead] u delante del jugador, y su frente.</summary>
    public (Vector3, Vector3) _groundAhead(double ahead)
    {
        var rider = _game.LocalState.Rider;
        var up = rider.Position.Normalized();
        var f = rider.Forward - (up * rider.Forward.Dot(up));
        if (f.Length2 < 1e-8)
        {
            f = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        }
        f.Normalize();
        var d = (rider.Position + (f * ahead)).Normalized();
        return (d * _game.FlightWorld.SurfaceRadius(d), f);
    }

    /// <summary>Qué secciones de F1 van abiertas: las de lo que estás haciendo.</summary>
    DartList<string> _doingNow()
    {
        var first = new DartList<string>();
        if (((CombatView)(object)_combat.Hud.Value)?.InFight == true) first.Add("Pelea (tiempo real)");
        if (_building.Building) first.Add("Construir (martillo)");
        if (_game.LocalState.Mounted) first.Add("Volando");
        else if (_creatures.Riding) first.Add("Criaturas");
        else first.Add("A pie");
        if (_pad.Connected.Value != null) first.Add("Control");
        return first;
    }

    /// <summary>Lo tuyo puesto y tus criaturas, para la mochila (`inventario.md` §2.3).</summary>
    WornHooks _wornLate;
    WornHooks _wornHooks => _wornLate ??= new WornHooks(_combat.Gear, () => _combat.Equipment.Armor, () => _combat.Equipment.Trinket, _combat.Wear, armor => _combat.TakeOffSlot(armor: armor));
    CreatureGearHooks _palLate;
    CreatureGearHooks _palHooks => _palLate ??= new CreatureGearHooks(Changed: Listenable.Merge(DartList<Listenable>.Of(new Listenable[] { _building.Revision, _camp.Revision, _creatures.EquippedNow })), Rows: _building.CreatureRows, Show: c => { _building.GearOf = c; }, Gear: () => _building.ShownGear, Body: () => _building.ShownBody, Bird: () => _game.LocalState.Bird.Genome, Put: _building.EquipFromSlot, TakeOff: _building.Unequip, OpenBags: _openBags, Equip: c => { _creatures.EquipCreature(c); _building.Revision.Value++; }, Blocked: () => _creatures.EquipBlocked, Coat: c => _creatures.Codex.HasReward(ResearchReward.RareCoat) && !c.Genome.Rare ? () => { _creatures.ToggleCoat(c); _building.Revision.Value++; } : null, Work: _farm.WorkOf);

    /// <summary>Las alforjas de la que va contigo: se abren como un cofre.</summary>
    public void _openBags()
    {
        _camp.CloseInventory();
        _setCaptured(false);
        _building.OpenBags();
    }

    /// <summary>Abre el menú (Esc sin nada que cerrar): suelta el mouse.</summary>
    public void _openMenu()
    {
        _setCaptured(false);
        _menu.Escape();
    }

    /// <summary>Una entrada del menú que sale al juego (§13.2).</summary>
    public async Task _onMenuChoice(PauseEntry e)
    {
        switch (e)
        {
            case var c50_ when c50_ == PauseEntry.Resume:
                _setCaptured(true);
                break;
            case var c51_ when c51_ == PauseEntry.Map:
                // El mapa cartografiado (`mapa_y_marcas.md` §4); el planeta, Mayús+M.
                _map.Open();
                break;
            case var c52_ when c52_ == PauseEntry.Inventory:
                _capturedBeforeInventory = true;
                if (!((bool)(object)_camp.Open.Value))
                {
                    _camp.ToggleInventory();
                    SetState(() =>
                    {
                    });
                }
                break;
            case var c53_ when c53_ == PauseEntry.Codex:
                if (!((bool)(object)_creatures.CodexOpen.Value))
                {
                    _creatures.ToggleCodex();
                }
                break;
            case var c54_ when c54_ == PauseEntry.Friends:
                SetState(() => { _friends = true; });
                break;
            case var c55_ when c55_ == PauseEntry.SaveQuit:
                if (_coop.InRoom && (!_guest))
                {
                    SetState(() => { _askLeave = true; });
                }
                else
                {
                    await _exitToMenu();
                }
                break;
            case var c56_ when c56_ == PauseEntry.Options:
                break;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>
    /// Teclas con el mapa abierto (`mapa_y_marcas.md` §4): M o Esc cierra,
    /// C centra, 1–6 eligen el ícono.
    /// </summary>
    public void _mapKey(LogicalKeyboardKey key)
    {
        if ((key == LogicalKeyboardKey.KeyM) || (key == LogicalKeyboardKey.Escape))
        {
            _map.Close();
        }
        else if (key == LogicalKeyboardKey.KeyC)
        {
            _map.Recenter();
        }
        else
        {
            var digits = DartList<LogicalKeyboardKey>.Unmodifiable(new LogicalKeyboardKey[]
            {
                LogicalKeyboardKey.Digit1,
                LogicalKeyboardKey.Digit2,
                LogicalKeyboardKey.Digit3,
                LogicalKeyboardKey.Digit4,
                LogicalKeyboardKey.Digit5,
                LogicalKeyboardKey.Digit6,
            });
            long i = digits.IndexOf(key);
            if (i >= 0)
            {
                _map.Icon.Value = MarkIcon.Values[i];
            }
        }
    }

    /// <summary>Abrir el mapa suelta el ratón; cerrarlo lo vuelve a tomar.</summary>
    public void _onMapOpen()
    {
        if (!Mounted)
        {
            return;
        }
        _setCaptured(!((bool)(object)_map.IsOpen.Value));
        SetState(() =>
        {
        });
    }

    /// <summary>Teclas del menú principal, de amigos y del aviso al anfitrión.</summary>
    public void _coverKey(LogicalKeyboardKey key)
    {
        if (_veil)
        {
            return;
        }
        if (_askLeave || _friends)
        {
            if (key == LogicalKeyboardKey.Escape)
            {
                SetState(() =>
                {
                    _askLeave = false;
                    _friends = false;
                });
            }
            return;
        }
        if (((bool)(object)_guide.ControlsOpen.Value))
        {
            _guide.ToggleControls();
            return;
        }
        _main.Key(key, _menu);
    }

    /// <summary>Teclas con el menú abierto: se queda con todas (§13.2).</summary>
    public void _menuKey(LogicalKeyboardKey key)
    {
        var s = _menu.State;
        if (key == LogicalKeyboardKey.Escape)
        {
            _menu.Escape();
            if (!_menu.Open)
            {
                _setCaptured(true);
            }
        }
        else if ((key == LogicalKeyboardKey.ArrowUp) || (key == LogicalKeyboardKey.KeyW))
        {
            if (s.Screen == PauseScreen.Main)
            {
                _menu.Move(-1L);
            }
        }
        else if ((key == LogicalKeyboardKey.ArrowDown) || (key == LogicalKeyboardKey.KeyS))
        {
            if (s.Screen == PauseScreen.Main)
            {
                _menu.Move(1L);
            }
        }
        else if ((key == LogicalKeyboardKey.ArrowLeft) || (key == LogicalKeyboardKey.ArrowRight))
        {
            if (s.Screen != PauseScreen.Main)
            {
                _menu.Move((key == LogicalKeyboardKey.ArrowLeft) ? -1L : 1L);
            }
        }
        else if ((key == LogicalKeyboardKey.Enter) || (key == LogicalKeyboardKey.NumpadEnter) || (key == LogicalKeyboardKey.Space))
        {
            if (s.Screen == PauseScreen.Main)
            {
                var @out = _menu.Choose(s.Current);
                if (@out is not null)
                {
                    _onMenuChoice(@out);
                }
            }
        }
    }

    public void _onCoopChange()
    {
        // Invitado: sin herramientas de desarrollo (`herramientas_dev.md` §1).
        if (_guest && (_devTools || DevTools.AnyCheat))
        {
            DevTools.Reset();
            if (_devTools)
            {
                SetState(() => { _devTools = false; });
            }
        }
        var notice = (((string Busy, string Code, bool IsHost, string Notice, long? Ping, DartList<(string Name, long? Ping)> Players))(object)_coop.View.Value).Notice;
        if (notice == _lastNotice)
        {
            return;
        }
        _lastNotice = notice;
        if ((notice is null) || _showStart)
        {
            return;
        }
        if (_bannerTimer is { } t57_) t57_.Cancel();
        SetState(() => { _banner = notice; });
        _bannerTimer = new DartTimer(new DartDuration(seconds: 6L), () =>
        {
            if (Mounted)
            {
                SetState(() => { _banner = null; });
            }
        });
    }

    public void _closeStart()
    {
        _game.EndStroll();
        SetState(() => { _showStart = false; });
        _focus.RequestFocus();
        _offerSearch();
    }

    /// <summary>
    /// La primera vez, sin nada elegido, cuenta que se puede buscar lo mejor
    /// para esta PC (`opciones_graficas.md` §4.7). No la corre sola.
    /// </summary>
    void _offerSearch()
    {
        if (CameraSettingsStore.LoadQuality() is not null || CameraSettingsStore.LoadFlag("graficos_ofrecido")) return;
        CameraSettingsStore.SaveFlag("graficos_ofrecido", true);
        _bannerTimer?.Cancel();
        SetState(() => _banner = "Esc › Opciones › Gráficos busca lo mejor para tu PC");
        _bannerTimer = new DartTimer(new DartDuration(seconds: 10L), () => { if (Mounted) SetState(() => _banner = null); });
    }

    /// <summary>[change] con la pantalla en negro (`menu_principal.md` §3).</summary>
    public async Task _veiled(System.Action change)
    {
        if (_veil)
        {
            return;
        }
        SetState(() => { _veil = true; });
        await DartFuture.Delayed(new DartDuration(milliseconds: 320L));
        if (!Mounted)
        {
            return;
        }
        change();
        await DartFuture.Delayed(new DartDuration(milliseconds: 120L));
        if (Mounted)
        {
            SetState(() => { _veil = false; });
        }
    }

    /// <summary>«Continuar»: del menú al juego, en el mundo abierto.</summary>
    public void _play()
    {
        D.Unawaited(_veiled(() =>
        {
            _main.Do(_main.State.Reset);
            _closeStart();
            _setCaptured(true);
        }));
    }

    /// <summary>«Guardar y salir al menú» (`menu_principal.md` §6).</summary>
    public async Task _exitToMenu()
    {
        _saveAll();
        await _coop.Leave();
        if (Worlds.Visiting is not null)
        {
            // El planeta cargado es el de otro: se vuelve al propio.
            await CoopController.GoHome(toMenu: true);
            return;
        }
        _setCaptured(false);
        await _veiled(() =>
        {
            _menu.Close();
            _main.Do(_main.State.Reset);
            _game.BeginStroll();
            SetState(() =>
            {
                _askLeave = false;
                _devTools = false;
                _showStart = true;
            });
        });
    }

    /// <summary>Guarda ya lo pendiente de cada sistema, como al soltar la página.</summary>
    public void _saveAll()
    {
        _camp.SaveNow();
        _creatures._saveNow();
        _combat._save();
        if (_building._worldDirty)
        {
            _building._saveWorld();
        }
        if (_building._playerDirty)
        {
            _building._savePlayer();
        }
        if (_farm._dirty)
        {
            _farm._saveWorld();
        }
        if (_dig._dirty)
        {
            _dig._save();
        }
        if (_liquid._dirty)
        {
            _liquid._save();
        }
        if (_stations._dirty)
        {
            _stations._save();
        }
        if (_energy._dirty)
        {
            _energy._save();
        }
        if (_works._dirty)
        {
            _works._save();
        }
        _belts._save();
        _colossus._saveBook();
        _villages._save();
        _wild._save();
        _loop._save();
        D.Unawaited(SaveFence.Track(_map.Save()));
    }

    /// <summary>
    /// Cuánto deja libre abajo el panel de info: la altura de las barras
    /// (medida en el cuadro anterior) + márgenes.
    /// </summary>
    public double _barsReserve()
    {
        WidgetsBinding.Instance.AddPostFrameCallback((DartDuration _1) =>
        {
            double? h = (_barsKey.CurrentContext is { } t59_ && t59_.Size is { } t58_ ? ((double?)t58_.Height) : default(double?));
            if ((h is not null) && Mounted && System.Math.Abs((h.Value - _barsHeight)) > 1L)
            {
                SetState(() => { _barsHeight = h.Value; });
            }
        });
        return 18L + _barsHeight + 12L;
    }

    /// <summary>
    /// Clic derecho con el mouse capturado (no construyendo): bloquear o
    /// apuntar; si no es del combate, cancela (`recursos.md` §4.3).
    /// </summary>
    public void _rightPress()
    {
        if (_rightHeld)
        {
            return;
        }
        _rightHeld = true;
        if (!_combat.Challenge())
        {
            _camp.Cancel();
        }
    }

    /// <summary>
    /// Cada cuadro, el derecho leído de Windows (`combate.md` §4.4): con el
    /// mouse capturado Flutter puede perder el primer clic derecho o el que
    /// llega con el izquierdo apretado. Aprieta y suelta por los bordes.
    /// </summary>
    public void _pollRight(ViewMode mode)
    {
        if ((!_mouse.Available) || (!_mouse.Captured))
        {
            return;
        }
        (bool Left, bool Right) b = _mouse.Buttons();
        if (b.Right && (!_rightHeld))
        {
            if ((mode == ViewMode.Flight) && (!_showStart) && (!_building.Building))
            {
                _rightPress();
            }
        }
        else if ((!b.Right) && _rightHeld)
        {
            _rightHeld = false;
            _combat.Release(b.Left ? EventsLib.KPrimaryMouseButton : 0L);
        }
    }

    public void _pollLeft(ViewMode mode)
    {
        if ((!_mouse.Available) || (!_mouse.Captured))
        {
            return;
        }
        (bool Left, bool Right) b = _mouse.Buttons();
        if (b.Left && (!_leftHeld))
        {
            _leftHeld = true;
            if ((mode == ViewMode.Flight) && (!_showStart) && (!_menu.Open))
            {
                if (_building.Building)
                {
                    _building.Primary();
                }
                else if (!_combat.Use())
                {
                    _camp.Use();
                }
            }
        }
        else if ((!b.Left) && _leftHeld)
        {
            _leftHeld = false;
            _combat.Release(b.Right ? EventsLib.KSecondaryMouseButton : 0L);
            _building.Release();
            if (mode == ViewMode.Flight)
            {
                _camp.UseUp();
            }
        }
    }

    /// <summary>
    /// C (agacharse, deslizarse) y H (vincularse) se mantienen: en Windows
    /// se leen cada cuadro del estado real (`ui.md` §13.8.1). Por eventos,
    /// con FPS bajos llegaban tarde y el deslizamiento fallaba. No en las
    /// pruebas (sus guiones los ponen a mano) ni escribiendo en un campo.
    /// </summary>
    public bool _holdsPolled
    {
        get => (HeldKeys.Latch.Poll is not null) && (!TestMode.On);
    }

    /// <summary>
    /// Jugando con el mouse capturado, las teclas sueltas (1–8, E, B…)
    /// llegan por el foco del juego. Si otro widget se lo quedó (un botón
    /// clicado, un panel que se cerró), el movimiento seguía y la barra no
    /// cambiaba (dueño 2026-12-18): se devuelve el foco cada cuadro, salvo
    /// escribiendo en un campo (`ui.md` §13.8.1).
    /// </summary>
    public void _keepFocus()
    {
        if ((!_mouse.Captured) || _showStart || _menu.Open || _focus.HasFocus)
        {
            return;
        }
        if (TypingGuard.TypingIn(except: _focus) is not null)
        {
            return;
        }
        _focus.RequestFocus();
    }

    /// <summary>
    /// Las teclas sueltas, sin la cola de eventos (`ui.md` §13.8.1).
    /// Solo letras, números, espacio y F1–F12: Esc, Enter, Tab y flechas siguen por
    /// eventos, porque los paneles con foco las usan primero.
    /// </summary>
    public bool _keysPolled
    {
        get => HeldKeys.Latch.Poll is not null;
    }

    public bool _shiftDown
    {
        get => _keysPolled ? HeldKeys.IsPressed(LogicalKeyboardKey.ShiftLeft) || HeldKeys.IsPressed(LogicalKeyboardKey.ShiftRight) : HardwareKeyboard.Instance.IsShiftPressed;
    }

    public bool _ctrlDown
    {
        get => _keysPolled ? HeldKeys.IsPressed(LogicalKeyboardKey.ControlLeft) || HeldKeys.IsPressed(LogicalKeyboardKey.ControlRight) : HardwareKeyboard.Instance.IsControlPressed;
    }

    /// <summary>
    /// [_pollKeys] corre ahora mismo: solo entonces se descartan los
    /// eventos de Flutter de sus teclas (si no, no llegaría nada).
    /// </summary>
    public bool _pollLive
    {
        get => _pollClock.ElapsedMilliseconds - _pollAt < 250;
    }

    public void _pollKeys()
    {
        if (!_keysPolled)
        {
            return;
        }
        if (TypingGuard.TypingIn(except: _focus) is not null)
        {
            _pollAt = D.Shl((-1L), 30);
            return;
        }
        // Tras un hueco (sin foco, escribiendo) se toma lo apretado como
        // ya visto: el Tab del Alt+Tab no abre el inventario al volver.
        bool gap = !_pollLive;
        _pollAt = _pollClock.ElapsedMilliseconds;
        if (gap)
        {
            var o60_ = _synthDown;
            o60_.Clear();
            o60_.AddAll(_synthKeys.Where(HeldKeys.IsPressed));
            return;
        }
        _synthKey = true;
        try
        {
            foreach (var k in _synthKeys)
            {
                bool now = HeldKeys.IsPressed(k);
                if (now == _synthDown.Contains(k))
                {
                    continue;
                }
                var phys = new PhysicalKeyboardKey(k.KeyId);
                if (now)
                {
                    _synthDown.Add(k);
                    _onKey(_focus, new KeyDownEvent(physicalKey: phys, logicalKey: k, timeStamp: DartDuration.Zero));
                }
                else
                {
                    _synthDown.Remove(k);
                    _onKey(_focus, new KeyUpEvent(physicalKey: phys, logicalKey: k, timeStamp: DartDuration.Zero));
                }
            }
        }
        finally
        {
            _synthKey = false;
        }
    }

    public void _pollHolds()
    {
        _keepFocus();
        _pollKeys();
        if (!_holdsPolled)
        {
            return;
        }
        bool free = (!_showStart) && (!_menu.Open) && (!((bool)(object)_map.IsOpen.Value)) && (TypingGuard.TypingIn(except: _focus) is null);
        _game.CrouchHeld = free && HeldKeys.IsPressed(LogicalKeyboardKey.KeyC);
        _threads.Held = free && (!_building.Building) && (!_ctrlDown) && (HeldKeys.IsPressed(LogicalKeyboardKey.KeyQ) || _mouse.SideButton || _pad.Hook);
        bool bond = free && HeldKeys.IsPressed(LogicalKeyboardKey.KeyH);
        if (bond != _bondPolled)
        {
            _bondPolled = bond;
            _creatures.SetBondHeld(bond);
        }
    }

    /// <summary>Con el mouse capturado en Windows, el izquierdo va por [_pollLeft].</summary>
    public bool _leftPolled
    {
        get => _mouse.Available && _mouse.Captured;
    }

    bool _talking, _capturedBeforeTalk;
    /// <summary>Al empezar a hablar suelta el mouse; al terminar lo toma como estaba.</summary>
    void _onTalk()
    {
        if (_talking == _villages.PanelOpen) return;
        _talking = _villages.PanelOpen;
        if (_talking) { _capturedBeforeTalk = _mouse.Captured; _setCaptured(false); }
        else if (_capturedBeforeTalk) _setCaptured(true);
    }

    public void _setCaptured(bool on)
    {
        if (on == _mouse.Captured)
        {
            return;
        }
        if (on)
        {
            _mouse.Capture();
        }
        else
        {
            _mouse.Release();
        }
        SetState(() =>
        {
        });
    }

    public override void Dispose()
    {
        _idle.Stop();
        _updates.Dispose();
        _mouse.Release();
        if (_bannerTimer is { } t61_) t61_.Cancel();
        _coop.View.RemoveListener(_onCoopChange);
        _threads.Dispose();
        _rafts.Dispose();
        _wild.Dispose();
        _liquid.Dispose();
        _dig.Dispose();
        _camp.Dispose();
        D.Unawaited(_panel.Close());
        _loop.Dispose();
        _practice.Dispose();
        _guide.Dispose();
        _hints.Dispose();
        _menu.Dispose();
        _main.Dispose();
        _combat.Dispose();
        _creatures.Dispose();
        _dungeons.Dispose();
        _lairs?.Dispose();
        _villages.Dispose();
        _colossus.Dispose();
        _map.IsOpen.RemoveListener(_onMapOpen);
        _map.Dispose();
        _farm.Dispose();
        if (D.Identical(BuildingOverlay.StationPanel, _stationPanel))
        {
            BuildingOverlay.StationPanel = null;
        }
        _works.Dispose();
        _belts.Dispose();
        _energy.Dispose();
        _stations.Dispose();
        _building.Dispose();
        _music.Dispose();
        _pad.Connected.RemoveListener(_onPadConnected);
        _window.Focused.RemoveListener(_onWindowFocus);
        _window.Dispose();
        _pad.Dispose();
        D.Unawaited(_coop.Dispose());
        _focus.Dispose();
        // El juego, al final: los sistemas ya soltaron lo suyo (`mundos.md`
        // §8.5).
        _game.Dispose();
        base.Dispose();
    }

    public override void InitState()
    {
        base.InitState();
        _main.OnContinue = _play;
        _main.OnQuit = () => { D.Unawaited(Worlds.Quit()); };
        _idle.Start();
        if (CodicePhoto.Dir is not null)
        {
            CodicePhoto.Creatures = _creatures;
            CodicePhoto.Hints = _hints;
            CodicePhoto.Ready = () => _game.LoadTimes.ContainsKey("shaders");
        }
        double? saved = CameraSettingsStore.LoadSensitivity();
        if (saved is not null)
        {
            FollowCamera.Sensitivity = saved.Value;
        }
        double? fov = CameraSettingsStore.LoadFirstPersonFov();
        if (fov is not null)
        {
            FollowCamera.FirstPersonFov = D.Clamp((double)fov.Value, 40.0, 100.0);
        }
        UiScale.User = D.Clamp((double)(CameraSettingsStore.LoadNumber("tamano_interfaz") ?? 1.0), UiScale.UserMin, UiScale.UserMax);
        _menu.AddListener(() =>
        {
            if (Mounted)
            {
                SetState(() =>
                {
                });
            }
        });
        // `--calidad` manda al arrancar; después, los botones de Esc.
        DrawDistance.Current = DrawDistance.Parse(System.Environment.GetEnvironmentVariable("WL_DISTANCIA") ?? CameraSettingsStore.LoadDrawDistance());
        var mode = WorldGame.MeasureQuality ?? QualityMode.Parse(CameraSettingsStore.LoadQuality());
        if (mode == QualityMode.Custom)
        {
            _game.SetGraphics((CameraSettingsStore.LoadGraphics() ?? GraphicsOptions.High) with { Distance = (int)DrawDistance.Current.Index });
        }
        else
        {
            _game.SetQualityMode(mode);
        }
        GraphicsOptions.VSync = !CameraSettingsStore.LoadFlag("sin_sincronia");
        _bench.AddListener(() =>
        {
            if (Mounted)
            {
                SetState(() =>
                {
                });
            }
        });
        WorldGame.PreferredBird = CameraSettingsStore.LoadBird();
        WorldGame.InvertFlight = CameraSettingsStore.LoadFlag("invertir_vuelo");
        // `ALAS_FPS=30`: el tope de una prueba, sin tocar lo guardado.
        WorldGame.FpsLimit = DartDouble.TryParse(DartPlatform.Environment["ALAS_FPS"] ?? "") ?? CameraSettingsStore.LoadFpsLimit();
        DevTools.Enabled = CameraSettingsStore.LoadFlag("herramientas_dev");
        FollowCamera.InvertY = CameraSettingsStore.LoadFlag("invertir_camara");
        CombatDamageView.Hidden = CameraSettingsStore.LoadFlag("sin_numeros");
        FollowCamera.SteerByCamera = CameraSettingsStore.LoadFlag("ave_con_camara");
        _coop.View.AddListener(_onCoopChange);
        _coop.SaveAll = _saveAll;
        if (_showStart && (_coop.View.Value.Notice is not null))
        {
            // Volvió porque la sala se cerró durante la carga: el motivo a la vista.
            _main.Do(() => { _main.State.Choose(MainEntry.Friends); });
        }
        _pad.Connected.AddListener(_onPadConnected);
        var o62_ = _window;
        o62_.Start();
        o62_.Focused.AddListener(_onWindowFocus);
        // Estaciones (`estaciones.md`): su panel y la luz del horno encendido.
        var stations = _stations;
        BuildingOverlay.StationPanel = () => (_stationPanel = () => new StationPanel(controller: stations))();
        // Las ayudantes de la granja trabajan en las colas (`granja.md` §9.7).
        var o63_ = _farm;
        o63_.StationJobs = ((long @base) => D.Build(new DartList<StationJob>(), l64_ =>
        {
            foreach ((Vector3 At, long? Have, long? Keep, StationOfRecipes Kind, bool Missing, string Recipe, long Station, DartSet<string> Workers) j in stations.State.OpenJobs(stations.Build, @base))
            {
                if (WorldPageLib._craftKind(j.Kind) is var s65_ && s65_ is { } t66_ && t66_ is var kind)
                {
                    l64_.Add(new StationJob(station: j.Station, kind: kind, label: Items.Of((Recipes.ById(j.Recipe) is { } t67_ ? t67_.Result : default(string)) ?? j.Recipe).Name, attending: j.Workers, missing: j.Missing, keep: j.Keep, have: j.Have));
                }
            }
        }));
        o63_.StationRequest = stations.RequestFromHelper;
        o63_.StationAxe = ((long id) =>
        {
            var q = stations.State.Queues[id];
            return ((q is not null) && q.HasAxe) ? (string)(q.Axe) : (string)(null);
        });
        stations.OnDone = _farm.StationDone;
        stations.Crew = _farm.CrewOf;
        _farm.SendToStable = c =>
        {
            bool ok = _creatures.RestCreature(c);
            _building.Revision.Value++;
            return ok;
        };
        _building.OpenPals = () =>
        {
            InventoryPanelState.Creatures = true;
            if (!_camp.Open.Value) _camp.ToggleInventory();
        };
        // Las criaturas que brillan alumbran (`lighting.md`, «Luz de verdad»).
        _camp.LightHooks.Add((LocalLightPicker lights) =>
        {
            if (!CampController.LegacyLights)
            {
                _creatures.GlowLights(lights, _camp.Darkness);
            }
        });
        // Los faroles de las casas y calles de los pueblos (§16.5).
        _camp.LightHooks.Add(_villages.HouseLights);
        _camp.LightHooks.Add((LocalLightPicker lights) =>
        {
            foreach (var it68_ in stations.KilnLights)
            {
                long id = it68_.Item1;
                var at = it68_.Item2;
                double rate = it68_.Item3;
                var o69_ = lights.Ask($"horno:{id}");
                o69_.Position.SetFrom(at);
                o69_.Range = 4.0;
                o69_.Color.SetValues(1.0, 0.55, 0.22);
                o69_.Intensity = 5L * rate;
            }
        });
        _loop.OnGift = g => _camp.Gifts.Give(g);
        // plumas y santuarios (`coop_loop.md` §2, §4)
        _ = _camp.Revision;
        // recursos e inventario (`recursos.md`)
        _ = _wild.Hud;
        // caza, pesca y cocina (`pesca_y_cocina.md`)
        _ = _dig.Edits;
        // pico y cubitos (`picar.md`)
        _ = _liquid.Sim;
        // agua líquida por celdas (`water.md` §12)
        // Las hojas que caen al agua las lleva la misma corriente que lo que
        // flota (`clima.md` §11.6, `water.md` §12.11).
        PlanetLeafWorld.Current = (Vector3 p) => _liquid.FloatWater.Current(p);
        // El Soplo corre lo que flota (`balsa_y_viento.md` §5).
        _liquid.Blow = _rafts.CurrentAt;
        _ = _creatures.Hud;
        // criaturas y Códice (`criaturas.md`)
        _ = _combat.Hud;
        // peleas (`combate.md`), después de las criaturas
        _ = _villages.Hud;
        // aldeas y liga (`aldeas_y_liga.md`)
        _ = _dungeons.WantsE;
        // El pueblo vivo (`vida_y_economia.md` §13).
        if (_villages.Towns is null)
        {
            new TownController(_game, _coop, _camp, _villages);
            _villages.Panel.AddListener(_onTalk);
            // Un golpe corta la charla.
            _combat.Hurt.AddListener(() => { if (_villages.PanelOpen) _villages.Close(); });
        }
        _lairs ??= new LairController(_game, _coop, _camp, _villages, _creatures, _combat, _dig);
        // los templos (`mazmorras.md`), después de las peleas
        _ = _energy.State;
        // la energía (`energia_y_maquinas.md`)
        _ = _belts.State;
        // las cintas, después de la energía
        _ = _works.State;
        // las obras grandes, después de la energía
        _ = _colossus.Walker;
        // la tortuga colosal (`colosales.md` §7)
        // Dónde se construye en la obra del lomo de un titán (§11.3).
        BuildState.CarrierGuard = TitanDeck.Guard;
        // Lo del campamento no viaja: sobre un titán, solo el martillo.
        _camp.PlaceBlocked = (Vector3 _1) => (_game.FlightWorld.Deck is not null) || _rafts.Aboard;
        _villages.Duels = _combat;
        // los duelos pelean de verdad (`combate.md`)
        _ = _building.Active;
        _guide.Doing = _doingNow;
        // bases y viaje (`construccion.md`)
        _combat.OnBlow = (a0, a1) => _rafts.Blow(a0, a1);
        _threads.Holding = _rafts.Holding;
        _camp.HandsBusy = () => _rafts.Steering;
        _camp.HandGrip = _rafts.Grip;
        // Granja (`granja.md`), después de la fauna y la construcción.
        _farm.RainAt = (Vector3 p) => (_game.Weather is { } t70_ ? ((double?)t70_.Field.Sample(p, _game.WorldTime).Rain) : default(double?)) ?? 0.0;
        // Las flechas pegan a la granja y a la caza (`combate.md` §5.0): antes
        // los animales de caza no eran blanco.
        var o71_ = _combat;
        o71_.ExtraArrowTargets = ((Vector3 p) => D.Build(new DartList<(Vector3 Center, string Key, double Radius)>(), l72_ =>
        {
            l72_.AddAll(_farm.ArrowTargets(p));
            l72_.AddAll(_wild.ArrowTargets(p));
        }));
        o71_.OnExtraArrowHit = ((string k, Vector3 at) => _farm.ArrowHit(k, at) || _wild.ArrowHit(k, at));
        // El fuego (`fuego.md`): la lluvia lo frena, no entra en las bases
        // (§4) y prende las flechas que pasan (§5).
        var o73_ = _fire;
        o73_.RainAt = ((Vector3 p) => (_game.Weather is { } t74_ ? ((double?)t74_.Field.Sample(p, _game.WorldTime).Rain) : default(double?)) ?? 0.0);
        o73_.ProtectedAt = ((Vector3 p) => _building.State.BaseAt(p, extra: FireController.BaseMargin) is not null);
        o73_.BurningArrows = (() => _combat.BurningArrowTips);
        var o75_ = _combat;
        o75_.FireSources = _fire.SourcesNear;
        o75_.IgniteAt = _fire.Ignite;
        // Los lagos y canales de celdas paran las flechas (`water.md` §12).
        o75_.CellWaterAt = ((Vector3 p) => _liquid.LevelAt(_liquid.CellAt(p)) > 0);
        // Ayudantes del establo en la granja (`granja.md` §9).
        var o76_ = _farm;
        o76_.Party = (() => _creatures.Party);
        o76_.StableBase = (() => _building.StableBase);
        o76_.ToChest = _building.HelpToChest;
        o76_.FromChest = _building.HelpFromChest;
        _wild.Fishing.WindowScale = _farm.FishingScale;
        // Afuera contigo (§9.2): la de carga suma casillas a las alforjas y
        // la que mina da un bloque más de cada 3; en la base, las ayudantes
        // caminan a la huerta o al corral (§9.1).
        _farm.Gear = _building.Gear;
        // Hongos de cueva (`scenery_v2.md` §21.4): salen de las esferas de las
        // cuevas que arma el pico.
        _camp.CaveOps = () => _dig.Ops;
        System.Action<DigMaterial, bool> digPrev = _dig.OnDig;
        _dig.OnDig = (DigMaterial m, bool broke) =>
        {
            if (digPrev is { } t77_) t77_(m, broke);
            _farm.Dug(m, broke);
        };
        _building.HelperWorkPoint = _farm.WorkPoint;
        // Picar, aplanar y sumar no tocan el suelo junto a la huerta
        // (`picar.md`, `granja.md` §4.2): el cantero quedaba colgando.
        _dig.Guards.Add((Vector3 c, double r) => _farm.PlotNear(c, r + 0.3) ? (string)("Hay huerta aquí") : (string)(null));
        // Arena y nieve no se aran sin tierra encima (`granja.md` §4.2).
        _farm.GroundTop = _dig.TopAt;
        // El balde avisa qué hace y también riega la huerta (`water.md`
        // §12.4, `granja.md` §4.4).
        var o78_ = _farm;
        o78_.BucketHint = _liquid.BucketHint;
        o78_.BucketEmptied = _liquid.Emptied;
        // `--choques`: las formas sólidas cercanas (`granja.md` §6.1).
        if (ObstacleDebugView.On)
        {
            var debug = new ObstacleDebugView(_game.Scene, () => _game.FlightWorld.Obstacles, () => (At: _game.LocalState.Rider.Position, Radius: 0.15));
            // Hasta que carga el planeta no hay mundo de vuelo ni viajero.
            _camp.FrameHooks.Add((double dt) =>
            {
                if (_game.PlanetSeed is not null)
                {
                    debug.Update(dt);
                }
            });
        }
        // Tierra sobre arena o nieve: una capa ancha y baja que cubre la
        // celda (`granja.md` §4.2).
        _camp.FrameHooks.Add(_threads.Frame);
        _creatures.HandAt = _threads.HandAt;
        _camp.FrameHooks.Add(_creatures.WildRide.DrawReins);
        _farm.AddSoil = (Vector3 at) => _dig.AddAt(at, DigMaterial.Soil, radius: FarmController.SoilRadius, amount: FarmController.SoilAmount);
        // El pico cambia el suelo: la granja vuelve a medir sus celdas; la
        // prueba de aplanar funda una base y ara (`picar.md` §1.1, §12).
        var o79_ = _dig;
        o79_.GroundListeners.Add((DigOp _1) => { _farm.GroundChanged(); });
        o79_.ProbeFoundBase = _building.FoundProbeBase;
        o79_.ProbeTill = _farm.ProbeTill;
        // La azada aplana con clic derecho (mantener sigue).
        o79_.LevelTool = FarmItems.Azada;
        o79_.RightHeld = (() => _rightHeld);
        o79_.OtherHint = (() => (((string)(object)_farm.Hint.Value) is not null) || _camp.AimsAtRock);
        // La vista v3_aldea de --prueba-obra (`construccion_v3.md` §11): las
        // casas de aldea más cerca, con su marco.
        _building.FolkMeshes = () => _villages.Folk.LiveMeshes;
        var roads = new global::Worldloom.Features.Villages.Presentation.VillageRoads();
        _building._underFloors.RoadsNear = (Vector3 me) => roads.Near(_villages.World, _game.FlightWorld.SeaRadius, me) is { } town && town.Frame.Center.DistanceTo(me) is var far && _lairs?.RoadNear(me, far) is null ? town : _lairs?.RoadNear(me, 140);
        _building.FolkHousesNear = (Vector3 me) =>
        {
            var w = _villages.World;
            double? r = (_game.Config is { } t80_ ? ((double?)t80_.Radius) : default(double?));
            if ((w is null) || (r is null))
            {
                return new DartList<(BaseFrame Frame, string Name, DartList<(double H, string Type, double X, double Yaw, double Z)> Pieces)>();
            }
            var m = me.Normalized();
            var near = D.Build(new DartList<Village>(), l81_ =>
            {
                l81_.AddAll(w.Villages);
            });
            near.Sort((Village a, Village b) => D.Compare(b.Direction.Dot(m), a.Direction.Dot(m)));
            return D.Build(new DartList<(BaseFrame Frame, string Name, DartList<(double H, string Type, double X, double Yaw, double Z)> Pieces)>(), l82_ =>
            {
                foreach (var v in near.Take(12L))
                {
                    foreach (var p in v.Plans)
                    {
                        l82_.Add((Frame: p.Frame(v, r.Value), Name: v.Name, Pieces: p.Pieces));
                    }
                }
            });
        };
        // Ayudantes que se ven y gente contratada (`granja.md` §9.2–§9.4).
        _building.HelperOnWork = _farm.HelperOnWork;
        _farm.HelpersShown = () => _building.HelpersShown;
        _villages.ExtraOptions.Add(_farm.HireOptions);
        // Cualquiera orienta si le preguntas (`guia.md` §2.1).
        _villages.ExtraOptions.Add((_, _, _) => new DartList<(string Label, System.Func<string> Run)> { ("¿Qué me aconsejas?", () => _guide.AskAdvice() ?? "Date una vuelta por ahí.") });
        // Reclutar aldeanos: se mudan a la base (`aldeas_y_liga.md` §15).
        var o83_ = _villages;
        o83_.RecruitCheck = _farm.RecruitCheck;
        o83_.RecruitMove = _farm.RecruitMove;
        o83_.IsRecruited = _farm.IsRecruited;
        // `--prueba-recluta`: el reclutamiento de punta a punta, con la cámara
        // después de la de la obra (`aldeas_y_liga.md` §15.7).
        // `--foto-casas`: casas en ladera de frente y de lado (§14.11).
        if (CasasPhoto.Dir is not null)
        {
            var photo = new CasasPhoto(game: _game, villages: _villages);
            bool hooked = false;
            _camp.FrameHooks.Add((double _1) =>
            {
                if (hooked)
                {
                    return;
                }
                hooked = true;
                System.Action<double> previous = _game.OnBuildFrame;
                _game.OnBuildFrame = (double dt) =>
                {
                    if (previous is { } t84_) t84_(dt);
                    photo.Frame(dt);
                };
            });
        }
        // `--foto-pueblo`: el pueblo de piezas, por dentro y por fuera (§16.9).
        GentePhoto.Start(_game, _villages);
        if (PuebloPhoto.Dir is not null)
        {
            var photo = new PuebloPhoto(game: _game, villages: _villages);
            bool hooked = false;
            _camp.FrameHooks.Add((double _1) =>
            {
                if (hooked)
                {
                    return;
                }
                hooked = true;
                System.Action<double> previous = _game.OnBuildFrame;
                _game.OnBuildFrame = (double dt) =>
                {
                    if (previous is { } t85_) t85_(dt);
                    photo.Frame(dt);
                };
            });
        }
        if (PostsProbe.Dir is not null)
        {
            var probe = new PostsProbe(game: _game, farm: _farm, building: _building, stations: _stations);
            bool hooked = false;
            _camp.FrameHooks.Add((double _1) =>
            {
                if (hooked)
                {
                    return;
                }
                hooked = true;
                System.Action<double> previous = _game.OnBuildFrame;
                _game.OnBuildFrame = (double dt) =>
                {
                    if (previous is { } t86_) t86_(dt);
                    probe.Frame(dt);
                };
            });
        }
        if (RecruitProbe.Dir is not null)
        {
            var probe = new RecruitProbe(game: _game, villages: _villages, farm: _farm, building: _building, camp: _camp, stations: _stations);
            bool hooked = false;
            _camp.FrameHooks.Add((double _1) =>
            {
                if (hooked)
                {
                    return;
                }
                hooked = true;
                System.Action<double> previous = _game.OnBuildFrame;
                _game.OnBuildFrame = (double dt) =>
                {
                    if (previous is { } t87_) t87_(dt);
                    probe.Frame(dt);
                };
            });
        }
        _game.FarmTags = _farm.CraftTags;
        _game.OnMusicFrame = _music.Frame;
        // música (`audio.md` §8)
        // Objetivo único de la E (`recursos.md` §5.1): lo de cada sistema.
        _camp.OfferSources.AddAll(DartList<System.Func<IEnumerable<InteractOffer>>>.Of(new System.Func<IEnumerable<InteractOffer>>[]
        {
            _building.InteractOffers,
            _villages.InteractOffers,
            () => _villages.Towns?.InteractOffers() ?? [],
            _colossus.InteractOffers,
            _creatures.InteractOffers,
            () => BirdOfferLib.BirdOffers(_game, feed: _combat.FeedBird),
            _practice.InteractOffers,
            () => _lairs?.InteractOffers() ?? [],
        }));
        // El minimapa no marca nada que no hayas marcado tú
        // (`mapa_y_marcas.md` §2): ni santuarios, ni titanes, ni aldeas,
        // ni el claro de práctica.
        // El viajero nuevo aparece mirando al santuario más cercano; nadie le
        // dice que vaya (`santuarios_y_mazmorras.md` §1.1).
        _game.SpawnLookAt = (Vector3 at) => _guide.Starting ? (Vector3)(_loop.FirstShrine(at)) : (Vector3)(null);
        _camp.WornGear = () => (Armor: _combat.Equipment.Armor, Trinket: _combat.Equipment.Trinket);
        // Sin manos en la pantalla de inicio (el juego corre detrás, pero no
        // estás jugando) ni en la vista de obra (cámara libre, B):
        // `primera_persona.md` §4.
        _camp.HideHands = () => _showStart || _game.TalkCam is { Amount: > 0.2 } || ((bool)(object)_building.Active.Value) || _noHud || ColossusController.PlanetPhotos;
        if (_noHud && ((bool)(object)_camp.HudVisible.Value))
        {
            _camp.ToggleHud();
        }
        _ = _guide.View;
        // primeros pasos (`guia.md`)
        _map.IsOpen.AddListener(_onMapOpen);
        // el mapa (`mapa_y_marcas.md`)
        _start();
    }

    /// <summary>La etapa de la carga, también a la ventana de carga del runner.</summary>
    public void _sendStage()
    {
        NativeLoading.Stage(((string)(object)_game.LoadStage.Value));
    }

    public async Task _start()
    {
        _game.LoadStage.AddListener(_sendStage);
        _sendStage();
        try
        {
            await _game.Init();
            // La semilla del mundo elegido (`mundos.md` §4).
            // De visita, el del amigo con su Códice (`coop.md` §9.2).
            var visit = Worlds.Visiting;
            if (visit is not null)
            {
                _game.NextCodexMode = visit.Codex;
            }
            await _game.LoadPlanet(new PlanetConfig(seed: visit?.Seed ?? Worlds.Current.Seed, terrain: Worlds.Terrain));
            if (WorldGame.LoadOnly)
            {
                // `--solo-carga`: anota cuánto tardó cada etapa y se cierra.
                new DartFile("perf_carga.json").WriteAsStringSync(D.JsonEncode(_game.LoadTimes));
                D.Exit(0L);
            }
            _game.LoadStage.RemoveListener(_sendStage);
            if (Mounted)
            {
                SetState(() => { _ready = true; });
            }
            if (_showStart)
            {
                _game.BeginStroll();
            }
            if ((visit is not null) && (!await _coop.Arrive()))
            {
                return;
            }
            // Cargó: la ventana del juego aparece y la de carga se funde
            // (`rendimiento.md` §7.0.1).
            await NativeLoading.Ready(loadTimes: _game.LoadTimes);
            // `--prueba-mundos` (`mundos.md` §8.6): sigue en cada página.
            if (WorldSwitchProbe.Dir is not null)
            {
                D.Unawaited(WorldSwitchProbe.PageReady(_game));
            }
            // `--prueba-rendimiento` (`rendimiento.md` §9.3).
            if ((PerfProbe.Dir is not null) && (Worlds.Switches == 0))
            {
                D.Unawaited(PerfProbe.PageReady(_game));
            }
            // Lo de la línea de comandos, una sola vez por proceso: no en cada
            // cambio de mundo (`mundos.md` §8.5).
            if (Worlds.Switches > 0)
            {
                return;
            }
            if (WorldPage.AutoEnter && Mounted)
            {
                _closeStart();
            }
            if (WorldPage.DevPhotoDir is not null)
            {
                D.Unawaited(_devPhoto(WorldPage.DevPhotoDir));
            }
            if (CoopController.AutoCreate)
            {
                await _coop.CreateRoom();
            }
            var join = CoopController.AutoJoin;
            if (join is not null)
            {
                await _coop.JoinRoom(join);
            }
        }
        catch (System.Exception e)
        {
            var st = new DartStackTrace();
            if (Mounted)
            {
                SetState(() => { _error = $"{D.S(e)}\n{D.S(st)}"; });
            }
            await NativeLoading.Ready();
        }
    }

    /// <summary>
    /// `--foto-dev`: la pantalla de mundos y las pestañas del panel. Cada
    /// vista va a `estado.txt` (la captura la saca un script de afuera).
    /// </summary>
    public async Task _devPhoto(string dir)
    {
        var sep = DartPlatform.PathSeparator;
        void shot(string s)
        {
            try
            {
                new DartFile($"{dir}{sep}estado.txt").WriteAsStringSync(s);
            }
            catch (System.Exception _)
            {
            }
        }
        Task wait(double s)
        {
            return DartFuture.Delayed(new DartDuration(milliseconds: D.Round((s * 1000L))));
        }
        await wait(10.0);
        // Dos mundos más en la lista (en el sandbox de la prueba).
        if (Worlds.List.Worlds.Length < 3)
        {
            Worlds.Create("Pradera nueva", 918273L);
            Worlds.Create("Islas del sur", 55501L);
        }
        _main.Do(() => { _main.State.Choose(MainEntry.Worlds); });
        SetState(() => { _showStart = true; });
        _setCaptured(false);
        await wait(2.0);
        shot("mundos");
        await wait(2.5);
        _main.Do(_main.State.Reset);
        SetState(() => { _showStart = false; });
        DevTools.Enabled = true;
        foreach (var it88_ in DartList<(long, string)>.Unmodifiable(new (long, string)[]
        {
            (0L, "dev_objetos"),
            (1L, "dev_criaturas"),
            (2L, "dev_mundo"),
        }))
        {
            long i = it88_.Item1;
            var name = it88_.Item2;
            SetState(() =>
            {
                _devTab = i;
                _devTools = true;
            });
            _setCaptured(false);
            await wait(2.0);
            shot(name);
            await wait(2.5);
        }
        // Una salvaje delante, con el sello DEV y sin daño.
        SetState(() => { _devTools = false; });
        DevTools.NoDamage = true;
        _camp.Receive(new DartMap<string, long> { { "madera", 50L } });
        var sp = ((SpeciesDef)(object)PlanetCodex.Active.Species.First);
        _devHost.SpawnWild(sp);
        await wait(2.5);
        shot("dev_salvaje");
        await wait(2.5);
        shot("fin");
        await wait(1.0);
        D.Exit(0L);
    }

    public async Task _newPlanet()
    {
        SetState(() => { _generating = true; });
        long seed = _random.NextInt(D.Shl(1L, 30));
        await _game.LoadPlanet(_game.Config.CopyWith(seed: seed));
        if (Mounted)
        {
            SetState(() => { _generating = false; });
        }
    }

    /// <summary>Suelta lo mantenido cuya subida no llegó (`KeyLatch.lost`).</summary>
    public void _releaseLost(DartList<LogicalKeyboardKey> keys)
    {
        foreach (var k in keys)
        {
            if (k == LogicalKeyboardKey.KeyH)
            {
                _creatures.SetBondHeld(false);
            }
            if (k == LogicalKeyboardKey.KeyC)
            {
                _game.CrouchHeld = false;
                FlightPhysics.DevFlyDown = false;
            }
            if (k == LogicalKeyboardKey.KeyE)
            {
                _camp.InteractUp();
            }
            if (k == LogicalKeyboardKey.KeyF)
            {
                _farm.ButcherUp();
            }
        }
    }

    public KeyEventResult _onKey(FocusNode node, KeyEvent @event)
    {
        // Letras, números y espacio jugando: los manda [_pollKeys] desde el
        // estado real de Windows; los eventos de Flutter, que con FPS bajos
        // llegan tarde (`ui.md` §13.8.1), se descartan.
        if ((!_synthKey) && _keysPolled && _pollLive && _synthKeys.Contains(@event.LogicalKey) && (TypingGuard.TypingIn(except: _focus) is null))
        {
            return KeyEventResult.Handled;
        }
        // Lo mantenido con eventos se anota, para soltarlo si la subida se
        // pierde (`KeyLatch.lost`).
        var tracked = DartList<LogicalKeyboardKey>.Unmodifiable(new LogicalKeyboardKey[]
        {
            LogicalKeyboardKey.KeyH,
            LogicalKeyboardKey.KeyC,
            LogicalKeyboardKey.KeyE,
            LogicalKeyboardKey.KeyF,
        });
        if (tracked.Contains(@event.LogicalKey))
        {
            if (@event is KeyDownEvent)
            {
                HeldKeys.Latch.Hold(((KeyDownEvent)@event).LogicalKey);
            }
            if (@event is KeyUpEvent)
            {
                HeldKeys.Latch.Release(((KeyUpEvent)@event).LogicalKey);
            }
        }
        // Escribiendo en un campo (buscador, sala…): nada llega al juego.
        var typing = TypingGuard.TypingIn(except: _focus);
        if (typing is not null)
        {
            if ((@event is KeyDownEvent) && (((KeyDownEvent)@event).LogicalKey == LogicalKeyboardKey.Escape))
            {
                typing.Unfocus();
                return KeyEventResult.Handled;
            }
            return KeyEventResult.Ignored;
        }
        // La medición de gráficos se queda con las teclas.
        if (_bench.Open && (!(@event is KeyUpEvent)))
        {
            if (@event is KeyDownEvent)
            {
                _bench.Key(((KeyDownEvent)@event).LogicalKey);
            }
            return KeyEventResult.Handled;
        }
        // El menú principal y lo que se abre sobre la pausa, igual.
        if ((_showStart || _friends || _askLeave) && (!(@event is KeyUpEvent)))
        {
            if (@event is KeyDownEvent)
            {
                _coverKey(((KeyDownEvent)@event).LogicalKey);
            }
            return KeyEventResult.Handled;
        }
        // El menú de pausa abierto se queda con las teclas (`ui.md` §13.2);
        // las que se sueltan siguen de largo (no quedan apretadas).
        if (_menu.Open && (!_showStart) && (!(@event is KeyUpEvent)))
        {
            if (@event is KeyDownEvent)
            {
                _menuKey(((KeyDownEvent)@event).LogicalKey);
            }
            return KeyEventResult.Handled;
        }
        // El mapa abierto se queda con las teclas (`mapa_y_marcas.md` §4).
        if (((bool)(object)_map.IsOpen.Value) && (!(@event is KeyUpEvent)))
        {
            if (@event is KeyDownEvent)
            {
                _mapKey(((KeyDownEvent)@event).LogicalKey);
            }
            return KeyEventResult.Handled;
        }
        // Esc cierra las herramientas de desarrollo (`herramientas_dev.md`).
        if (_devTools && (@event is KeyDownEvent) && (((KeyDownEvent)@event).LogicalKey == LogicalKeyboardKey.Escape))
        {
            SetState(() => { _devTools = false; });
            return KeyEventResult.Handled;
        }
        // Con el martillo en la mano, V (seleccionar) y Ctrl+C/V/S van a la
        // obra antes que la compañera y que agacharse (`construccion_v3.md`
        // §7).
        if ((@event is KeyDownEvent) && (!_showStart) && _building.Building && ((((KeyDownEvent)@event).LogicalKey == LogicalKeyboardKey.KeyV) || (_ctrlDown && ((((KeyDownEvent)@event).LogicalKey == LogicalKeyboardKey.KeyC) || (((KeyDownEvent)@event).LogicalKey == LogicalKeyboardKey.KeyS)))) && _onBuildKey(((KeyDownEvent)@event).LogicalKey, _shiftDown))
        {
            return KeyEventResult.Handled;
        }
        if ((@event is KeyUpEvent) && _building.Building && (((KeyUpEvent)@event).LogicalKey == LogicalKeyboardKey.KeyV))
        {
            return KeyEventResult.Handled;
        }
        // H se mantiene para vincularse (`criaturas.md` §6.3). Leída de
        // Windows, la mantiene [_pollHolds] (sin la cola de eventos).
        if ((@event.LogicalKey == LogicalKeyboardKey.KeyH) && (!_showStart))
        {
            if (!_holdsPolled)
            {
                if (@event is KeyDownEvent)
                {
                    _creatures.SetBondHeld(true);
                }
                if (@event is KeyUpEvent)
                {
                    _creatures.SetBondHeld(false);
                }
            }
            return KeyEventResult.Handled;
        }
        // V: llama o guarda a la equipada (`criaturas.md` §7.1.1).
        if ((@event.LogicalKey == LogicalKeyboardKey.KeyV) && (!_showStart))
        {
            if (@event is KeyDownEvent)
            {
                _creatures.PressCompanionKey();
            }
            return KeyEventResult.Handled;
        }
        // C se mantiene para agacharse y deslizarse (`primera_persona.md`
        // §10). Leída de Windows, la mantiene [_pollHolds].
        if ((@event.LogicalKey == LogicalKeyboardKey.KeyC) && (!_showStart))
        {
            if (!_holdsPolled)
            {
                if (@event is KeyDownEvent)
                {
                    _game.CrouchHeld = true;
                }
                if (@event is KeyUpEvent)
                {
                    _game.CrouchHeld = false;
                }
            }
            return KeyEventResult.Handled;
        }
        // E se suelta: termina lo que se mantenía (arrancar, desarmar).
        if ((@event is KeyUpEvent) && (((KeyUpEvent)@event).LogicalKey == LogicalKeyboardKey.KeyE))
        {
            _camp.InteractUp();
            return KeyEventResult.Ignored;
        }
        // Volar libre (`herramientas_dev.md` §4): C mantenida baja.
        if ((@event.LogicalKey == LogicalKeyboardKey.KeyC) && DevTools.FreeFly)
        {
            FlightPhysics.DevFlyDown = !(@event is KeyUpEvent);
        }
        // F se suelta: deja de faenar (`fauna_por_planeta.md` §3).
        if ((@event is KeyUpEvent) && (((KeyUpEvent)@event).LogicalKey == LogicalKeyboardKey.KeyF))
        {
            _farm.ButcherUp();
            return KeyEventResult.Ignored;
        }
        if ((!(@event is KeyDownEvent)) || _showStart)
        {
            return KeyEventResult.Ignored;
        }
        var key = ((KeyDownEvent)@event).LogicalKey;
        bool shift = _shiftDown;
        // Guía (`guia.md`): F1 controles y un consejo; Esc cierra.
        if (key == LogicalKeyboardKey.F1)
        {
            _guide.ToggleControls();
            return KeyEventResult.Handled;
        }
        // F4: panel de desarrollo (`ui.md` §13.4).
        if (key == LogicalKeyboardKey.F4)
        {
            SetState(() => { _devPanel = !_devPanel; });
            if (_devPanel)
            {
                _setCaptured(false);
            }
            return KeyEventResult.Handled;
        }
        // F3: cambiar la vista (`primera_persona.md` §3.2).
        if (key == LogicalKeyboardKey.F3)
        {
            _game.CycleView();
            return KeyEventResult.Handled;
        }
        if ((key == LogicalKeyboardKey.Escape) && _guide.CloseControls())
        {
            return KeyEventResult.Handled;
        }
        // Hablando con alguien, todas las teclas son de la charla (`ui.md` §12.6).
        if (_villages.PanelOpen && _digits.IndexOf(key) < 0)
        {
            _villages.TalkKey(key);
            return KeyEventResult.Handled;
        }
        // «Entendido» del aviso de cómo se doma (`criaturas.md` §17.10.1).
        if (((key == LogicalKeyboardKey.Enter) || (key == LogicalKeyboardKey.NumpadEnter)) && _creatures.CloseTameIntro())
        {
            return KeyEventResult.Handled;
        }
        // Esc deja de mirar por el catalejo (`mapa_y_marcas.md` §6.2).
        if ((key == LogicalKeyboardKey.Escape) && _map.Spying)
        {
            _map.StopSpy();
            return KeyEventResult.Handled;
        }
        // Bases, viaje y equipo del ave (`construccion.md` §5, §13).
        if (_onBuildKey(key, shift))
        {
            return KeyEventResult.Handled;
        }
        // Inventario (`recursos.md` §8.3): Tab abre y cierra; abierto, Esc
        // cierra, Q tira y R ordena (lo atiende el panel).
        if (key == LogicalKeyboardKey.Tab)
        {
            _toggleInventory();
            return KeyEventResult.Handled;
        }
        if (((bool)(object)_camp.Open.Value))
        {
            if (key == LogicalKeyboardKey.Escape)
            {
                _toggleInventory();
            }
            else if (key == LogicalKeyboardKey.KeyQ)
            {
                _panel.Add(PanelCommand.Drop);
            }
            else if (key == LogicalKeyboardKey.KeyR)
            {
                _panel.Add(PanelCommand.Sort);
            }
            else if ((key == LogicalKeyboardKey.Slash) || (key == LogicalKeyboardKey.NumpadDivide))
            {
                _panel.Add(PanelCommand.Search);
            }
            return KeyEventResult.Handled;
        }
        // Libro de la J abierto (`menu_criaturas.md` §1): Q y E pasan
        // página y Esc cierra.
        if (((bool)(object)_creatures.CodexOpen.Value))
        {
            if (key == LogicalKeyboardKey.Escape)
            {
                _creatures.ToggleCodex();
                return KeyEventResult.Handled;
            }
            if ((key == LogicalKeyboardKey.KeyQ) || (key == LogicalKeyboardKey.KeyE))
            {
                _creatures.TurnPage((key == LogicalKeyboardKey.KeyQ) ? -1L : 1L);
                return KeyEventResult.Handled;
            }
        }
        // El armero del claro de práctica: 1–4 eligen, Esc cierra
        // (`tutorial_combate.md` §5).
        if (_practice.Choose(_digits.IndexOf(key)) || ((key == LogicalKeyboardKey.Escape) && _practice.Close()))
        {
            return KeyEventResult.Handled;
        }
        // Hablando (`ui.md` §12.6) los números van directo; Esc también dice que
        // no a un entrenador (`aldeas_y_liga.md` §11).
        if (_villages.PanelOpen)
        {
            long pick = _digits.IndexOf(key);
            if (pick >= 0)
            {
                _villages.Choose(pick);
                return KeyEventResult.Handled;
            }
        }
        else if ((key == LogicalKeyboardKey.Escape) && _villages.Cancel())
        {
            return KeyEventResult.Handled;
        }
        // Panel del titán domado: 1–3 eligen, Esc cierra (`colosales.md` §11.4).
        if (_colossus.PanelPick(_digits.IndexOf(key)) || ((key == LogicalKeyboardKey.Escape) && _colossus.ClosePanel()))
        {
            return KeyEventResult.Handled;
        }
        long digit = _digits.IndexOf(key);
        if (digit >= 0)
        {
            _camp.Select(digit);
            return KeyEventResult.Handled;
        }
        // `--prueba`: una salvaje de práctica delante (`combate.md` §4.8).
        if ((key == LogicalKeyboardKey.F6) && _combat.Practice())
        {
            return KeyEventResult.Handled;
        }
        // `--prueba`: el muñeco de práctica (§18.5).
        if ((key == LogicalKeyboardKey.F7) && _combat.Dummy())
        {
            return KeyEventResult.Handled;
        }
        // `--prueba`: la salvaje de ritmo para medir guardia y esquiva (§18.10).
        if ((key == LogicalKeyboardKey.F8) && _combat.RhythmWild())
        {
            return KeyEventResult.Handled;
        }
        // `--prueba`: Mayús+F12, la obra de prueba delante (`construccion.md`
        // §7.2).
        if ((key == LogicalKeyboardKey.F12) && _shiftDown && _building.TestYard())
        {
            return KeyEventResult.Handled;
        }
        // `--prueba`: volar a un caserío, pueblo, ciudad o ruina cercanos
        // (`aldeas_y_liga.md` §14.9).
        if ((key == LogicalKeyboardKey.F12) && _villages.TestJump())
        {
            return KeyEventResult.Handled;
        }
        // F10: siempre el HUD; al ocultarlo, un aviso de cómo volverlo
        // (`ui.md` §13.9; el dueño no encontraba la barra).
        if (key == LogicalKeyboardKey.F10)
        {
            _camp.ToggleHud();
            if (!((bool)(object)_camp.HudVisible.Value))
            {
                _notice.Show(KeyNoticeLib.HudHiddenNotice, new DartDuration(seconds: 3L));
            }
            return KeyEventResult.Handled;
        }
        // F9: herramientas de desarrollo (`herramientas_dev.md` §1); apagadas
        // en Ajustes, solo un aviso.
        if (key == LogicalKeyboardKey.F9)
        {
            if (DevTools.Available(guest: _guest))
            {
                _toggleDevTools();
            }
            else
            {
                _notice.Show(KeyNoticeLib.DevToolsOffNotice, new DartDuration(seconds: 3L));
            }
            return KeyEventResult.Handled;
        }
        // Con el HUD oculto, una tecla de la barra recuerda cómo volverlo.
        if ((!((bool)(object)_camp.HudVisible.Value)) && _digits.Contains(key))
        {
            _notice.Show(KeyNoticeLib.HudHiddenNotice, new DartDuration(seconds: 2L));
        }
        // `--prueba`: junto al titán más cercano; otra vez, el siguiente
        // (`colosales.md` §11.8).
        // Mayús+F11: a pie en el centro del lomo del más cercano (§12.6.2).
        if ((key == LogicalKeyboardKey.F11) && _shiftDown && _colossus.TestDeck())
        {
            return KeyEventResult.Handled;
        }
        if ((key == LogicalKeyboardKey.F11) && _colossus.TestJump())
        {
            return KeyEventResult.Handled;
        }
        if (key == LogicalKeyboardKey.KeyM)
        {
            if (shift)
            {
                // La vista del planeta (antes M; `mapa_y_marcas.md` §4).
                _setCaptured(false);
                _game.ToggleMode();
            }
            else
            {
                _map.Open();
            }
            return KeyEventResult.Handled;
        }
        if ((key == LogicalKeyboardKey.KeyK) && _building.DepositNearby())
        {
            return KeyEventResult.Handled;
        }
        if (key == LogicalKeyboardKey.KeyJ)
        {
            _creatures.ToggleCodex();
            return KeyEventResult.Handled;
        }
        if (key == LogicalKeyboardKey.KeyX)
        {
            // Con el martillo, X abre o cierra el cuadro de la pared que se mira
            // (`construccion_v3.md` §5); si no mira una pared, silba.
            if (_building.Building && _building.HammerKey(key, shift: _shiftDown, ctrl: false))
            {
                return KeyEventResult.Handled;
            }
            _combat.Whistled();
            // cayendo: cómo silbaste (`combate.md` §17.10)
            _creatures.Whistle();
            return KeyEventResult.Handled;
        }
        // Esc sin nada que cerrar: el menú de pausa (`ui.md` §13); en la
        // vista del planeta, volver al mundo.
        if (key == LogicalKeyboardKey.Escape)
        {
            if (((ViewMode)(object)_game.Mode.Value) == ViewMode.Flight)
            {
                _openMenu();
            }
            else
            {
                _game.ToggleMode();
            }
            return KeyEventResult.Handled;
        }
        if (key == LogicalKeyboardKey.KeyL)
        {
            // Parcela de prueba de voxels chiquititos (`micro_voxels.md` §7.1).
            _setCaptured(false);
            Navigator.Of(Context).Push<object>(new MaterialPageRoute<object>(builder: (BuildContext _1) => new Scaffold(body: new VoxelLabPage())));
            return KeyEventResult.Handled;
        }
        if (key == LogicalKeyboardKey.KeyG)
        {
            // Hierba v2 en prueba: alterna con la de siempre para comparar.
            _game.ToggleGrass();
            return KeyEventResult.Handled;
        }
        if (key == LogicalKeyboardKey.KeyT)
        {
            // T: antorcha; Mayús + T adelanta una hora (prueba).
            if (shift)
            {
                _game.AdvanceHours(1.0);
            }
            else
            {
                _camp.ToggleTorch();
            }
            return KeyEventResult.Handled;
        }
        // Mirando una fogata, R la fija como reaparición (`recursos.md` §9.4).
        if ((key == LogicalKeyboardKey.KeyR) && (!shift) && _camp.FixRespawnHere())
        {
            return KeyEventResult.Handled;
        }
        // Con bastón o varita, R elige hechizo (Mayús+R el anterior,
        // `combate.md` §17.5); si no, Mayús+R reaparece.
        if ((key == LogicalKeyboardKey.KeyR) && _combat.CycleSpell(shift ? -1L : 1L))
        {
            return KeyEventResult.Handled;
        }
        // P: volver a la fogata (`volver_a_la_fogata.md`).
        if ((key == LogicalKeyboardKey.KeyP) && (!shift))
        {
            _camp.StartRecall();
            return KeyEventResult.Handled;
        }
        if ((key == LogicalKeyboardKey.KeyR) && shift)
        {
            _game.Respawn();
            return KeyEventResult.Handled;
        }
        if ((key == LogicalKeyboardKey.KeyB) && shift)
        {
            // TEMPORAL: otra ave generada, para ver variantes.
            _game.NextBird();
            return KeyEventResult.Handled;
        }
        if (key == LogicalKeyboardKey.KeyQ)
        {
            // El gancho se lee apretado (`_threads.Held`).
            return KeyEventResult.Handled;
        }
        if (key == LogicalKeyboardKey.KeyZ && (!_ctrlDown))
        {
            // Z: la orden a tu criatura (`combate.md` §7.3).
            _combat.Ability();
            return KeyEventResult.Handled;
        }
        if (key == LogicalKeyboardKey.KeyF)
        {
            // Junto a un animal adulto del corral, mantener F lo faena
            // (`fauna_por_planeta.md` §3).
            _farm.ButcherDown();
            return KeyEventResult.Handled;
        }
        if ((key == LogicalKeyboardKey.ControlLeft) || (key == LogicalKeyboardKey.ControlRight))
        {
            // Esquivar (`loop_criaturas.md` §14); aturdido o sin estamina no
            // (`combate.md` §4.7).
            if (_combat.CanDodge)
            {
                _game.Dodge();
                _combat.Dodge();
            }
            return KeyEventResult.Handled;
        }
        if (key == LogicalKeyboardKey.KeyE)
        {
            _interact();
            return KeyEventResult.Handled;
        }
        return KeyEventResult.Ignored;
    }

    /// <summary>
    /// E o X (`recursos.md` §5.1): la invitación o el panel de la aldea
    /// primero; montado en la compañera, bajar; si no, solo la acción del
    /// objetivo único. Sin objetivo a su alcance, el ave (montar si está al
    /// lado, llamarla si está lejos; `mount.md` §5–7). true: la fase 3
    /// quedó esperando que se suelte (mantener E).
    /// </summary>
    public bool _interact()
    {
        // Con la espadilla en la mano, E la suelta (`balsa_y_viento.md` §4).
        if (_rafts.Steering)
        {
            _rafts.Release();
            return true;
        }
        // Aguantando a la salvaje, E es soltarte (`doma_ganada.md` §2).
        if (_creatures.WildRide.LetGo())
        {
            return true;
        }
        if (_villages.WantsE)
        {
            _villages.Interact();
            return false;
        }
        if (_dungeons.WantsE)
        {
            _dungeons.Interact();
            return false;
        }
        if (_creatures.Riding)
        {
            _creatures.TryMount();
            return false;
        }
        if (_camp.InteractDown())
        {
            if (((BuildPanel)(object)_building.Panel.Value) is not null)
            {
                _setCaptured(false);
            }
            return true;
        }
        _game.Interact();
        return false;
    }

    /// <summary>
    /// Teclas de la fase 9. Construyendo o con un panel abierto se queda
    /// con todas (WASD, E y Q mueven la cámara libre).
    /// </summary>
    public bool _onBuildKey(LogicalKeyboardKey key, bool shift)
    {
        var b = _building;
        if ((((BuildPanel)(object)b.Panel.Value) == BuildPanel.Chest) && _chestKey(key, shift))
        {
            return true;
        }
        if (((BuildPanel)(object)b.Panel.Value) is not null)
        {
            if ((key == LogicalKeyboardKey.Escape) || (key == LogicalKeyboardKey.Tab) || (key == LogicalKeyboardKey.KeyY) || (key == LogicalKeyboardKey.KeyG) || (key == LogicalKeyboardKey.KeyE))
            {
                b.ClosePanel();
            }
            return true;
        }
        // El martillo (`construccion.md` §2): Q catálogo, G grilla, R girar,
        // F copiar, Ctrl+Z deshacer.
        bool catalogWas = ((bool)(object)b.Catalog.Value);
        if (b.HammerKey(key, shift: shift, ctrl: _ctrlDown))
        {
            if (((bool)(object)b.Catalog.Value) != catalogWas)
            {
                _setCaptured(!((bool)(object)b.Catalog.Value));
            }
            return true;
        }
        if (((bool)(object)b.Active.Value))
        {
            bool ctrl = _ctrlDown;
            long digit = _digits.IndexOf(key);
            if ((key == LogicalKeyboardKey.Escape) || ((key == LogicalKeyboardKey.KeyB) && (!shift)))
            {
                b.ToggleBuild();
            }
            else if (ctrl && (key == LogicalKeyboardKey.KeyZ))
            {
                b.Undo();
            }
            else if (digit >= 0 || (key == LogicalKeyboardKey.Digit9))
            {
                b.SelectSlot((digit >= 0) ? digit : 8L);
            }
            else if (key == LogicalKeyboardKey.KeyF)
            {
                b.NextPage();
            }
            else if (key == LogicalKeyboardKey.KeyR)
            {
                b.Rotate(shift ? -1L : 1L);
            }
            return true;
        }
        if (((bool)(object)_camp.Open.Value))
        {
            return false;
        }
        void openPanel()
        {
            if (((BuildPanel)(object)b.Panel.Value) is not null)
            {
                _setCaptured(false);
            }
        }
        if ((key == LogicalKeyboardKey.KeyB) && (!shift))
        {
            b.ToggleBuild();
            if (((bool)(object)b.Active.Value))
            {
                _setCaptured(true);
            }
            return true;
        }
        if (key == LogicalKeyboardKey.KeyY)
        {
            b.OpenTravel();
            openPanel();
            return true;
        }
        return false;
    }

    /// <summary>Teclas del panel del cofre (`inventario.md` §4). true si la usó.</summary>
    public bool _chestKey(LogicalKeyboardKey key, bool shift)
    {
        var s = _building.Storage;
        if (key == LogicalKeyboardKey.Escape)
        {
            if (s.Filter.Clear())
            {
                return true;
            }
            _building.ClosePanel();
            return true;
        }
        long digit = _digits.IndexOf(key);
        if (digit >= 0 && digit < 4)
        {
            s.OpenStack(digit);
            return true;
        }
        switch (key)
        {
            case var c89_ when c89_ == LogicalKeyboardKey.ArrowLeft:
                s.Move(-1L, 0L);
                break;
            case var c90_ when c90_ == LogicalKeyboardKey.ArrowRight:
                s.Move(1L, 0L);
                break;
            case var c91_ when c91_ == LogicalKeyboardKey.ArrowUp:
                s.Move(0L, -1L);
                break;
            case var c92_ when c92_ == LogicalKeyboardKey.ArrowDown:
                s.Move(0L, 1L);
                break;
            case var c93_ when c93_ == LogicalKeyboardKey.Tab:
                s.SwitchSide();
                break;
            case var c94_ when c94_ == LogicalKeyboardKey.Enter:
            case var c95_ when c95_ == LogicalKeyboardKey.NumpadEnter:
                s.Transfer();
                break;
            case var c96_ when c96_ == LogicalKeyboardKey.KeyK:
                s.Deposit();
                break;
            case var c97_ when c97_ == LogicalKeyboardKey.KeyT:
                s.TakeFiltered();
                break;
            case var c98_ when c98_ == LogicalKeyboardKey.KeyR:
                s.Sort();
                break;
            case var c99_ when c99_ == LogicalKeyboardKey.KeyU:
                s.Upgrade();
                break;
            case var c100_ when c100_ == LogicalKeyboardKey.Slash:
            case var c101_ when c101_ == LogicalKeyboardKey.NumpadDivide:
                s.Filter.SearchFocus.RequestFocus();
                break;
            default:
                return false;
        }
        return true;
    }

    /// <summary>
    /// Control: RT usa lo de la mano (al apretarlo) y soltar X termina lo
    /// que se mantenía.
    /// </summary>
    public void _padCamp()
    {
        bool rt = _pad.RightTriggerHeld;
        if (rt && (!_padUse) && _building.Building)
        {
            _building.Primary();
        }
        else if (rt && (!_padUse) && (!_combat.Use()))
        {
            _camp.Use();
        }
        if ((!rt) && _padUse)
        {
            _building.Release();
            _combat.Release(0L);
            _camp.UseUp();
        }
        _padUse = rt;
        if (_padHolding && (!_pad.InteractHeld))
        {
            _padHolding = false;
            _camp.InteractUp();
        }
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        if (_error is not null)
        {
            return new CenteredText($"No se pudo iniciar el motor 3D:\n{D.S(_error)}");
        }
        if (!_ready)
        {
            return new ValueListenableBuilder<string>(valueListenable: _game.LoadStage, builder: (BuildContext context2, string stage, global::Worldloom.Interfaz.Widget _1) => new CenteredText(stage, loading: true));
        }
        return new Focus(focusNode: _focus, autofocus: true, onKeyEvent: _onKey, child: new ValueListenableBuilder<ViewMode>(valueListenable: _game.Mode, builder: (BuildContext context2, ViewMode mode, global::Worldloom.Interfaz.Widget _1) => new Stack(children: _trailerScene(D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l102_ =>
        {
            l102_.Add(new Positioned(default(Positioned.CtorFill), child: new Listener(onPointerDown: (PointerDownEvent e) =>
            {
                if ((mode == ViewMode.Flight) && (!_showStart) && (!_menu.Open))
                {
                    // Ya capturado: clic izquierdo usa lo de la mano y el
                    // derecho cancela (`recursos.md` §4.3).
                    if (_mouse.Captured && _building.Building)
                    {
                        // Construyendo: colocar y desarmar (§5).
                        if ((!_leftPolled) && ((e.Buttons & EventsLib.KPrimaryMouseButton) != 0))
                        {
                            _building.Primary();
                        }
                        if ((e.Buttons & EventsLib.KSecondaryMouseButton) != 0)
                        {
                            _building.Secondary();
                        }
                        if ((e.Buttons & EventsLib.KMiddleMouseButton) != 0)
                        {
                            _building.Middle();
                        }
                    }
                    else if (_mouse.Captured)
                    {
                        if ((!_leftPolled) && ((e.Buttons & EventsLib.KPrimaryMouseButton) != 0) && (!_combat.Use()))
                        {
                            _camp.Use();
                        }
                        if ((e.Buttons & EventsLib.KSecondaryMouseButton) != 0)
                        {
                            _rightPress();
                        }
                        if ((e.Buttons & EventsLib.KMiddleMouseButton) != 0)
                        {
                            _combat.Ability();
                        }
                    }
                    else
                    {
                        // El clic que captura no hace nada más; si es el
                        // derecho, queda como apretado hasta soltarlo.
                        _rightHeld = (e.Buttons & EventsLib.KSecondaryMouseButton) != 0;
                        _leftHeld = (e.Buttons & EventsLib.KPrimaryMouseButton) != 0;
                    }
                    _setCaptured(true);
                }
            }, onPointerMove: (PointerMoveEvent e) =>
            {
                if ((mode == ViewMode.Flight) && _mouse.Captured && (!_building.Building) && ((e.Buttons & EventsLib.KSecondaryMouseButton) != 0))
                {
                    _rightPress();
                }
            }, onPointerUp: (PointerUpEvent e) =>
            {
                // Capturado: el izquierdo y el derecho los sueltan los
                // sondeos de cada cuadro; aquí solo el medio (pintar
                // huecos) y lo demás de la obra.
                if (_leftPolled)
                {
                    if (!_leftHeld)
                    {
                        _building.Release();
                    }
                    return;
                }
                if ((e.Buttons & EventsLib.KSecondaryMouseButton) == 0)
                {
                    _rightHeld = false;
                }
                _combat.Release(e.Buttons);
                _building.Release();
                if (mode == ViewMode.Flight)
                {
                    _camp.UseUp();
                }
            }, onPointerSignal: (PointerSignalEvent e) =>
            {
                if ((e is PointerScrollEvent) && (mode == ViewMode.Flight))
                {
                    // La rueda nunca hace zoom ni cambia la vista (eso es
                    // F3): a pie recorre la barra, construyendo lo de la
                    // obra (`primera_persona.md` §3.2). Windows manda la
                    // rueda con Mayús como horizontal (dx).
                    double dy = (((PointerScrollEvent)e).ScrollDelta.Dy != 0) ? ((PointerScrollEvent)e).ScrollDelta.Dy : ((PointerScrollEvent)e).ScrollDelta.Dx;
                    if (_building.Building)
                    {
                        _building.Wheel(dy / 100L);
                    }
                    else if (_map.Spying)
                    {
                        _map.SpyWheel(dy / 100L);
                        // aumento del catalejo
                    }
                    else
                    {
                        _camp.Wheel(dy / 100L);
                    }
                }
            }, child: new MouseRegion(cursor: (_mouse.Captured || TrailerDirector.On) ? (MouseCursor)(SystemMouseCursors.None) : (MouseCursor)(MouseCursor.Defer), child: new CameraControls(controller: _game.Orbit, enabled: mode == ViewMode.Planet, child: new ValueListenableBuilder<double>(valueListenable: _game.RenderScale, builder: (BuildContext context3, double scale, global::Worldloom.Interfaz.Widget _1) => TrailerCapture.Frame(context3, new SceneView(_game.Scene, pixelRatio: TrailerCapture.PixelRatio(context3) ?? (View.Of(context3).DevicePixelRatio * scale), maxFrameRate: _away ? (double?)(WindowFocus.AwayFrameRate) : GraphicsOptions.Unlocked ? (double?)null : (double?)(WorldGame.FpsLimit), onTick: (DartDuration _1, double dt) =>
            {
                // Solo pruebas: un cuadro lento a propósito.
                if (WorldGame.SlowFrameMs > 0)
                {
                    D.Sleep(new DartDuration(milliseconds: WorldGame.SlowFrameMs));
                }
                if (TrailerCapture.Holding)
                {
                    return;
                }
                dt = TrailerCapture.Step(dt);
                var (dx, dy) = _mouse.Take();
                // En pausa (menú en solo, `ui.md` §13.1) el
                // mundo no avanza: ni física, ni criaturas, ni
                // hora.
                if (PauseMenu.PausesWorld(open: _menu.Open, inRoom: _coop.InRoom))
                {
                    // Las teclas se siguen leyendo: Esc cierra. Sin
                    // [endFrame] la lectura de Windows quedaba vieja.
                    if (!_away)
                    {
                        _pollKeys();
                        HeldKeys.Latch.EndFrame();
                    }
                    return;
                }
                // Sin foco (Alt+Tab, `ui.md` §13.8): en solo el
                // mundo se detiene; en una sala sigue, sin entrada.
                // Al volver, el primer paso es de un cuadro.
                bool away = _away;
                if (away && (!_coop.InRoom))
                {
                    return;
                }
                _bench.Tick(dt);
                dt = _window.Step(dt);
                if (!away)
                {
                    _pollRight(mode);
                    _pollLeft(mode);
                    _pollHolds();
                }
                var (px, py) = away ? (0.0, 0.0) : _pad.Look(dt, FollowCamera.Sensitivity);
                if (away || _bench.Open)
                {
                    // Sin mirar ni apuntar (el mando sigue leyendo).
                }
                else if (((bool)(object)_building.Active.Value))
                {
                    _building.Look(dx + px, dy + py);
                }
                else if (!_wild.Steer(dx, dy))
                {
                    // Peleando con un pez, el ratón jala
                    // (`pesca_y_cocina.md` §4.2.2).
                    // El catalejo baja la sensibilidad
                    // (`mapa_y_marcas.md` §6.2).
                    double ls = _map.LookScale;
                    _game.Look((dx + px) * ls, (dy + py) * ls);
                }
                // Con el inicio abierto se escribe el nombre: las
                // teclas no mueven al viajero.
                GameSounds.InMenu = _showStart;
                _game.Tick(dt, (_showStart || _friends || away || _bench.Open || _villages.PanelOpen) ? FlightInput.None : _wild.FilterInput(_building.FilterInput(_camp.FilterInput(_pad.Merge(FlightKeyboard.Read())))));
                if (!away)
                {
                    _padCamp();
                }
                MemLog.Frame(dt);
                // Lo soltado vuelve al pool tras 4 cuadros.
                PooledGeometry.Pool.EndFrame();
                // Las subidas perdidas se sueltan; los toques del
                // cuadro ya se leyeron.
                _releaseLost(HeldKeys.Latch.Lost());
                HeldKeys.Latch.EndFrame();
                // Si se soltó solo (otra ventana al frente).
                if ((!_mouse.Captured) && _wasCaptured)
                {
                    _wasCaptured = false;
                    WidgetsBinding.Instance.AddPostFrameCallback((DartDuration _1) =>
                    {
                        if (Mounted)
                        {
                            SetState(() =>
                            {
                            });
                        }
                        else
                        {
                            ;
                        }
                    });
                }
                _wasCaptured = _mouse.Captured;
            }))))))));
            if ((mode != ViewMode.Flight) || (_devPanel && (!_menu.Open) && (!_showStart) && (!((bool)(object)_camp.Open.Value)) && (!WorldGame.BirdGallery) && (!BowPhoto.On)))
            {
                l102_.Add(new Positioned(left: 16.0, top: 16.0, bottom: (mode == ViewMode.Flight) ? _barsReserve() : 16.0, child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l103_ =>
                {
                    l103_.Add((mode == ViewMode.Flight) ? (StatelessWidget)(new FlightHud(data: _game.Hud)) : (StatelessWidget)(new PlanetHud(seed: _game.Config.Seed, generating: _generating, onNewPlanet: () => (_generating ? (System.Func<Task>)(null) : (System.Func<Task>)(_newPlanet))())));
                    if (mode == ViewMode.Flight)
                    {
                        l103_.AddAll(DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                        {
                            new SizedBox(height: 8.0),
                            new Flexible(child: new SingleChildScrollView(child: new CameraSettings(game: _game, pad: _pad.Connected, onChanged: () =>
                            {
                                SetState(() =>
                                {
                                });
                            }))),
                        }));
                    }
                }))));
            }
            if (mode == ViewMode.Flight)
            {
                l102_.Add(new Positioned(default(Positioned.CtorFill), child: new IgnorePointer(child: new Marks(game: _game))));
            }
            if (mode == ViewMode.Flight)
            {
                l102_.Add(new Positioned(default(Positioned.CtorFill), child: new IgnorePointer(child: new FeedCard(_creatures))));
                l102_.Add(new Positioned(default(Positioned.CtorFill), child: new IgnorePointer(child: new DietHint(_creatures.Diet))));
                l102_.Add(new Positioned(default(Positioned.CtorFill), child: new IgnorePointer(child: new PenMealView(_farm))));
                l102_.Add(new Positioned(default(Positioned.CtorFill), child: new IgnorePointer(child: new GiftView(_camp.Gifts))));
            }
            if (mode == ViewMode.Flight)
            {
                l102_.Add(new Positioned(default(Positioned.CtorFill), child: new TameIntroCard(show: _creatures.TameIntro, of: () => _creatures.IntroOf, onClose: () => _creatures.CloseTameIntro())));
            }
            if ((mode == ViewMode.Flight) && (!_showStart) && (!BowPhoto.On))
            {
                l102_.Add(new Positioned(default(Positioned.CtorFill), child: new IgnorePointer(child: new AimDotView(visible: () => AimDot.Visible(inWorld: ((ViewMode)(object)_game.Mode.Value) == ViewMode.Flight, captured: _mouse.Captured, menuOpen: _anyMenu(), bowAiming: D.R(_combat.Aim.Value) >= 0L, frontView: _camp.CameraFacing), action: () => _camp.AimOnAction))));
            }
            if (mode == ViewMode.Flight)
            {
                l102_.Add(new Positioned(default(Positioned.CtorFill), child: new IgnorePointer(child: new StaminaArc(hud: _game.MountStaminaHud))));
            }
            if (mode == ViewMode.Flight)
            {
                l102_.Add(new Positioned(default(Positioned.CtorFill), child: new IgnorePointer(child: new WildCueView(cue: _game.WildCue))));
            }
            l102_.Add(new Positioned(default(Positioned.CtorFill), child: new IgnorePointer(child: new ValueListenableBuilder<double>(valueListenable: _game.Whiteout, builder: (BuildContext context3, double w, global::Worldloom.Interfaz.Widget _1) => (w <= 0L) ? (SingleChildRenderObjectWidget)(new SizedBox(default(SizedBox.CtorShrink))) : (SingleChildRenderObjectWidget)(new ColoredBox(color: new Color(default(Color.CtorFromRGBO), 255L, 252L, 244L, D.Clamp((double)w, 0.0, 1.0))))))));
            l102_.Add(new Positioned(right: 16.0, top: 16.0, child: new Row(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l104_ =>
            {
                if (DevTools.Available(guest: _guest) && (_devTools || DevTools.AnyCheat))
                {
                    l104_.AddAll(DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                    {
                        new DevBadge(),
                        new SizedBox(width: 6.0),
                    }));
                }
                l104_.Add(new FpsBadge(fps: _game.Fps, worst: _game.WorstFrameMs));
            }))));
            l102_.Add(new Positioned(left: 0.0, right: 0.0, top: 16.0, child: new IgnorePointer(child: new Center(child: new Column(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l105_ =>
            {
                if ((_banner is not null) && (!_showStart))
                {
                    l105_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: 8.0), child: new UiToast(_banner, accent: UiColors.Sky)));
                }
                l105_.Add(new CombatTimelineView(view: _combat.Hud));
                l105_.Add(new SizedBox(height: 8.0));
                if ((mode == ViewMode.Flight) && (!_showStart))
                {
                    l105_.Add(new ToastView(model: _camp));
                }
                l105_.Add(new LoopHudView(hud: _loop.Hud));
                l105_.Add(new SizedBox(height: 8.0));
                l105_.Add(new VillageNoticeView(controller: _villages));
            }))))));
            // La esquina va debajo de los paneles: el Códice y la mochila la tapan.
            if ((mode == ViewMode.Flight) && (!_showStart))
            {
                l102_.Add(new Positioned(right: 16.0, bottom: 16.0, child: new IgnorePointer(child: new Column(crossAxisAlignment: CrossAxisAlignment.End, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new CombatMountView(view: _combat.Hud, gap: 8.0),
                    new EquippedCreatureView(_creatures.EquippedNow),
                    new SizedBox(height: 8.0),
                    new MiniMap(map: _map, others: _coop.Radar),
                })))));
            }
            if ((mode == ViewMode.Flight) && (!_showStart))
            {
                l102_.AddAll(DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                {
                    new Positioned(left: 0.0, right: 0.0, bottom: 18.0, child: new Center(child: new ListenableBuilder(listenable: Listenable.Merge(DartList<Listenable>.Of(new Listenable[] { _building.Active, _map.IsOpen, _map.Spy })), builder: (BuildContext _1, global::Worldloom.Interfaz.Widget child) => new UiFade(visible: (!((bool)(object)_building.Active.Value)) && (!((bool)(object)_map.IsOpen.Value)) && (!_map.Spying), child: child), child: new HotbarView(model: _camp)))),
                    new Positioned(left: 16.0, bottom: 18.0, child: new IgnorePointer(child: new Column(key: _barsKey, mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                    {
                        new PlayerBarsView(bars: _combat.Bars),
                        new SizedBox(height: 8.0),
                        new GearSlotsView(gear: _combat.Gear),
                    })))),
                    new Positioned(default(Positioned.CtorFill), child: new IgnorePointer(child: new ValueListenableBuilder<bool>(valueListenable: _wild.LowPrompt, builder: (BuildContext _1, bool low, global::Worldloom.Interfaz.Widget child) => new AnimatedAlign(duration: UiMotion.Quick, alignment: new Alignment(0.0, low ? 0.3 : 0.16), child: child), child: new ListenableBuilder(listenable: Listenable.Merge(DartList<Listenable>.Of(new Listenable[] { _villages.Panel, _combat.Hud })), builder: (BuildContext _1, global::Worldloom.Interfaz.Widget child) => new UiFade(visible: (((VillagePanel)(object)_villages.Panel.Value) is null) && (!((((CombatView)(object)_combat.Hud.Value) is { } t106_ ? ((bool?)t106_.InFight) : default(bool?)) ?? false)), child: child), child: new PromptView(model: _camp))))),
                    new Positioned(default(Positioned.CtorFill), child: new WildHudView(_wild)),
                    new Positioned(left: 16.0, bottom: 18L + _barsHeight + 12L, child: new IgnorePointer(child: new LootFeedView(feed: _camp.LootFeed, frame: _camp.LootFrame, clock: () => _camp.LootClock))),
                    new Positioned(right: 16.0, top: 0.0, bottom: 0.0, child: new IgnorePointer(child: new Center(child: new BuildCostView(_building)))),
                    new Positioned(default(Positioned.CtorFill), child: new BuildingOverlay(controller: _building)),
                    new Positioned(default(Positioned.CtorFill), child: new BuildCatalog(controller: _building, onClose: () => { _setCaptured(true); })),
                    new Positioned(default(Positioned.CtorFill), child: new ValueListenableBuilder<bool>(valueListenable: _camp.Open, builder: (BuildContext context3, bool open, global::Worldloom.Interfaz.Widget _1) => new AnimatedSwitcher(duration: UiMotion.Quick, child: open ? (global::Worldloom.Interfaz.Widget)(new InventoryPanel(model: _camp, commands: _panel.Stream, you: _wornHooks, pals: _palHooks)) : (global::Worldloom.Interfaz.Widget)(new SizedBox(default(SizedBox.CtorShrink)))))),
                    new Positioned(default(Positioned.CtorFill), child: new IgnorePointer(child: new ValueListenableBuilder<double>(valueListenable: _camp.SleepFade, builder: (BuildContext context3, double f, global::Worldloom.Interfaz.Widget _1) => (f <= 0L) ? (SingleChildRenderObjectWidget)(new SizedBox(default(SizedBox.CtorShrink))) : (SingleChildRenderObjectWidget)(new ColoredBox(color: new Color(default(Color.CtorFromRGBO), 8L, 10L, 24L, D.Clamp((double)f, 0.0, 1.0))))))),
                }));
            }
            if ((mode == ViewMode.Flight) && (!_showStart))
            {
                l102_.Add(new Positioned(default(Positioned.CtorFill), child: new CombatCrossView(view: _combat.Hud, flash: _combat.Flash, aim: _combat.Aim, hitMark: _combat.HitMark, hitMarkFull: () => _combat.HitMarkFull, hurt: _combat.Hurt, hurtAngle: () => _combat.HurtAngle, covered: _anyMenu)));
            }
            if ((mode == ViewMode.Flight) && (!_showStart))
            {
                l102_.Add(new Positioned(default(Positioned.CtorFill), child: new CombatDamageView(pops: _combat.Pops, place: _combat.OnScreen)));
            }
            l102_.Add(new Positioned(left: 0.0, right: 0.0, bottom: 24L + 106L * UiScale.Of(context2), child: new IgnorePointer(child: new Center(child: new Column(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l107_ =>
            {
                l107_.Add(new CombatBottomView(view: _combat.Hud));
                l107_.Add(new SizedBox(height: 8.0));
                l107_.Add(new VillagePanelView(controller: _villages));
                l107_.Add(new TitanPanelView(panel: _colossus.Panel));
                l107_.Add(new SizedBox(height: 8.0));
                l107_.Add(new CreatureHudView(hud: _creatures.Hud));
                if ((mode == ViewMode.Flight) && (!_showStart))
                {
                    l107_.AddAll(DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                    {
                        new SizedBox(height: 8.0),
                        new ValueListenableBuilder<bool>(valueListenable: _building.Active, builder: (BuildContext _1, bool building, global::Worldloom.Interfaz.Widget _2) => building ? (global::Worldloom.Interfaz.Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (global::Worldloom.Interfaz.Widget)(new BuildingHintView(controller: _building))),
                        new SizedBox(height: 8.0),
                        new FarmHintView(controller: _farm),
                        new DigHintView(controller: _dig),
                        new ValueListenableBuilder<string>(valueListenable: _camp.RecallHint, builder: (BuildContext context3, string text, global::Worldloom.Interfaz.Widget _1) => new AnimatedSwitcher(duration: UiMotion.Quick, child: (text is null) ? (global::Worldloom.Interfaz.Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (global::Worldloom.Interfaz.Widget)(new UiPrompt(text, key: new ValueKey<string>(DartString.StartsWith(text, "P") ? "p" : "canal"))))),
                    }));
                }
            }))))));
            l102_.Add(new Positioned(left: 16.0, top: 0.0, bottom: 0.0, child: new IgnorePointer(child: new Center(child: new CombatLogView(view: _combat.Hud)))));
            l102_.Add(new Positioned(default(Positioned.CtorFill), child: new IgnorePointer(child: new CodexView(controller: _creatures, diary: _diary))));
            if ((mode == ViewMode.Flight) && (!_showStart) && (!BowPhoto.On))
            {
                l102_.Add(new Positioned(right: 16.0, top: 56.0, child: new Column(crossAxisAlignment: CrossAxisAlignment.End, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l108_ =>
                {
                    l108_.Add(new IgnorePointer(child: new ValueListenableBuilder<bool>(valueListenable: _building.Active, builder: (BuildContext _1, bool building, global::Worldloom.Interfaz.Widget _2) => building ? (global::Worldloom.Interfaz.Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (global::Worldloom.Interfaz.Widget)(new ListenableBuilder(listenable: Listenable.Merge(DartList<Listenable>.Of(new Listenable[] { _map.IsOpen, _map.Spy })), builder: (BuildContext _1, global::Worldloom.Interfaz.Widget child) => new UiFade(visible: (!((bool)(object)_map.IsOpen.Value)) && (!_map.Spying), child: child), child: new Column(crossAxisAlignment: CrossAxisAlignment.End, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<global::Worldloom.Interfaz.Widget>(), l109_ =>
                    {
                        if (CodicePhoto.Dir is null)
                        {
                            l109_.Add(new GuideCard(guide: _guide));
                        }
                        l109_.Add(new CodexHintsCard(hints: _hints));
                    })))))));
                    if ((!_mouse.Captured) && (!((bool)(object)_map.IsOpen.Value)))
                    {
                        l108_.AddAll(DartList<global::Worldloom.Interfaz.Widget>.Of(new global::Worldloom.Interfaz.Widget[]
                        {
                            new SizedBox(height: 8.0),
                            new CoopRoomPanel(coop: _coop),
                        }));
                    }
                }))));
            }
            if ((mode == ViewMode.Flight) && (!_showStart))
            {
                l102_.Add(new Positioned(default(Positioned.CtorFill), child: new ControlsPanel(guide: _guide)));
            }
            if ((mode == ViewMode.Flight) && (!_showStart))
            {
                l102_.Add(new Positioned(left: 0.0, right: 0.0, bottom: 150.0, child: new RackStrip(practice: _practice)));
            }
            l102_.Add(new Positioned(default(Positioned.CtorFill), child: new KeyNotice(controller: _notice)));
            if (_devTools && (!_showStart) && DevTools.Available(guest: _guest))
            {
                l102_.Add(new Positioned(default(Positioned.CtorFill), child: new DevToolsPanel(key: new ValueKey<long>(_devTab), initialTab: _devTab, host: _devHost, onClose: () => { SetState(() => { _devTools = false; }); })));
            }
            if ((mode == ViewMode.Flight) && (!_showStart))
            {
                l102_.Add(new Positioned(default(Positioned.CtorFill), child: new SpyglassView(map: _map)));
            }
            if ((mode == ViewMode.Flight) && (!_showStart) && ((bool)(object)_map.IsOpen.Value))
            {
                l102_.Add(new Positioned(default(Positioned.CtorFill), child: new MapScreen(map: _map, onClose: _map.Close)));
            }
            if (_bench.Open)
            {
                l102_.Add(new Positioned(default(Positioned.CtorFill), child: new IgnorePointer(child: new GraphicsBenchView(_bench))));
            }
            if ((mode == ViewMode.Flight) && (!_showStart))
            {
                l102_.Add(new Positioned(default(Positioned.CtorFill), child: new PauseMenuView(menu: _menu, onChoose: (a0) => _onMenuChoice(a0), inRoom: () => _coop.InRoom, updates: _updates, graphics: new GraphicsHooks(quality: _game.QualityMode, renderScale: _game.RenderScale, setQuality: m => _game.SetQualityMode(m), setOptions: _game.SetGraphics, search: _searchGraphics), onShowControls: () =>
                {
                    _menu.Close();
                    if (!((bool)(object)_guide.ControlsOpen.Value))
                    {
                        _guide.ToggleControls();
                    }
                }, onChanged: () =>
                {
                    SetState(() =>
                    {
                    });
                })));
            }
        })))));
    }
}

/// <summary>
/// Contador de cuadros por segundo: verde si va a 55+, ámbar si baja, rojo
/// si va mal. Sirve para vigilar que todo vaya a 60.
/// «DEV»: las herramientas de desarrollo están en uso.
/// </summary>
public partial class DevBadge : StatelessWidget
{

    public DevBadge()
    {
    }

    public override Widget Build(BuildContext context)
    {
        return new DecoratedBox(decoration: new BoxDecoration(color: new Color(0xCCB0412EL), borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), 6.0)), child: new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: 7.0, vertical: 2.0), child: new Text("DEV", style: (Theme.Of(context).TextTheme.LabelSmall is { } t110_ ? t110_.CopyWith(color: Colors.White, fontWeight: FontWeight.W700, letterSpacing: 1.2) : default(TextStyle)))));
    }
}

public partial class FpsBadge : StatelessWidget
{
    public readonly ValueListenable<double> Fps;
    public readonly ValueListenable<double> Worst;

    public FpsBadge(ValueListenable<double> fps, ValueListenable<double> worst)
    {
        this.Fps = fps;
        this.Worst = worst;
    }

    public override Widget Build(BuildContext context)
    {
        return new ListenableBuilder(listenable: Listenable.Merge(DartList<Listenable>.Of(new Listenable[] { Fps, Worst })), builder: (BuildContext context2, Widget _1) =>
        {
            double v = D.R(Fps.Value);
            double w = D.R(Worst.Value);
            Color color = (v >= 55L) ? new Color(0xFF8BE38BL) : (v >= 40L) ? new Color(0xFFFFD27AL) : new Color(0xFFFF7A7AL);
            return new DecoratedBox(decoration: new BoxDecoration(color: Colors.Black.WithValues(alpha: 0.35), borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), 8.0)), child: new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: 10.0, vertical: 6.0), child: new Text($"{D.Round(v)} FPS · peor {D.Round(w)} ms", style: (Theme.Of(context2).TextTheme.BodySmall is { } t111_ ? t111_.CopyWith(color: color, fontFeatures: DartList<FontFeature>.Unmodifiable(new FontFeature[]
            {
                new FontFeature(default(FontFeature.CtorTabularFigures)),
            })) : default(TextStyle)))));
        });
    }
}

public partial class WorldPagePanel : StatelessWidget
{
    public readonly DartList<Widget> Children;

    public WorldPagePanel(DartList<Widget> children)
    {
        this.Children = children;
    }

    // Papel del cuaderno (`ui.md` R2), con el tema de papel para los
    // deslizadores, interruptores y botones de los ajustes.
    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new UiPaperTheme(child: new UiCard(padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Md * k), child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: Children)));
    }
}

public partial class FlightHud : StatelessWidget
{
    public readonly ValueListenable<(double Altitude, string Bird, bool BirdComing, bool InUpdraft, double MaxSpeed, bool Mounted, double Speed, string State)?> Data;

    public FlightHud(ValueListenable<(double Altitude, string Bird, bool BirdComing, bool InUpdraft, double MaxSpeed, bool Mounted, double Speed, string State)?> data)
    {
        this.Data = data;
    }

    public override Widget Build(BuildContext context)
    {
        var small = UiPaperTheme.Of(context).TextTheme.BodySmall;
        return new ValueListenableBuilder<(double Altitude, string Bird, bool BirdComing, bool InUpdraft, double MaxSpeed, bool Mounted, double Speed, string State)?>(valueListenable: Data, builder: (BuildContext _1, (double Altitude, string Bird, bool BirdComing, bool InUpdraft, double MaxSpeed, bool Mounted, double Speed, string State)? d, Widget _2) =>
        {
            if (d is null)
            {
                return new SizedBox(default(SizedBox.CtorShrink));
            }
            return new WorldPagePanel(children: D.Build(new DartList<Widget>(), l112_ =>
            {
                l112_.Add(new Text(d.Value.Mounted ? "En el ave" : "Viajero", style: (small is { } t113_ ? t113_.CopyWith(color: UiColors.Ink) : default(TextStyle))));
                l112_.Add(new Text($"Ave: {d.Value.Bird}", style: (small is { } t114_ ? t114_.CopyWith(color: UiColors.InkMuted) : default(TextStyle))));
                l112_.Add(new SizedBox(height: 6.0));
                l112_.Add(new Text($"{d.Value.State} · altura {D.ToStringAsFixed(d.Value.Altitude, 1L)}", style: (small is { } t115_ ? t115_.CopyWith(color: d.Value.InUpdraft ? UiColors.GoldInk : UiColors.InkMuted) : default(TextStyle))));
                if (d.Value.BirdComing)
                {
                    l112_.Add(new Text("El ave viene volando…", style: (small is { } t116_ ? t116_.CopyWith(color: UiColors.GoldInk) : default(TextStyle))));
                }
                l112_.Add(new SizedBox(height: 6.0));
                l112_.Add(new Speedometer(speed: d.Value.Speed, max: d.Value.MaxSpeed));
                l112_.Add(new SizedBox(height: 8.0));
                l112_.Add(new Text(d.Value.Mounted ? ("W/S subir·bajar · A/D girar · Espacio aletear\n" + "Shift impulso · E bajarte\n" + "F1: todos los controles · F2: primeros pasos") : ("WASD caminar · Shift correr · Espacio saltar\n" + "E montar o llamar al ave · Tab inventario\n" + "F1: todos los controles · F2: primeros pasos"), style: (small is { } t117_ ? t117_.CopyWith(color: UiColors.InkMuted, height: 1.4) : default(TextStyle))));
            }));
        });
    }
}

public partial class PlanetHud : StatelessWidget
{
    public readonly long Seed;
    public readonly bool Generating;
    public readonly System.Action OnNewPlanet;

    public PlanetHud(long seed, bool generating, System.Action onNewPlanet)
    {
        this.Seed = seed;
        this.Generating = generating;
        this.OnNewPlanet = onNewPlanet;
    }

    public override Widget Build(BuildContext context)
    {
        var text = UiPaperTheme.Of(context).TextTheme;
        return new WorldPagePanel(children: DartList<Widget>.Of(new Widget[]
        {
            new Text("Worldloom", style: (text.TitleMedium is { } t118_ ? t118_.CopyWith(color: UiColors.Ink) : default(TextStyle))),
            new Text($"Semilla {Seed}", style: (text.BodySmall is { } t119_ ? t119_.CopyWith(color: UiColors.InkMuted) : default(TextStyle))),
            new SizedBox(height: 4.0),
            new Text("Arrastra para girar · rueda para acercar · Tab volar", style: (text.BodySmall is { } t120_ ? t120_.CopyWith(color: UiColors.InkMuted) : default(TextStyle))),
            new SizedBox(height: 8.0),
            new FilledButton(default(FilledButton.CtorTonalIcon), onPressed: OnNewPlanet, icon: Generating ? (Widget)(new SizedBox(default(SizedBox.CtorSquare), dimension: 16.0, child: new CircularProgressIndicator(strokeWidth: 2.0))) : (Widget)(new Icon(Icons.Public)), label: new Text("Nuevo planeta")),
        }));
    }
}

public partial class CenteredText : StatelessWidget
{
    public readonly string Message;
    public readonly bool Loading;

    public CenteredText(string message, bool loading = false)
    {
        this.Message = message;
        this.Loading = loading;
    }

    public override Widget Build(BuildContext context)
    {
        return new ColoredBox(color: new Color(0xFF0E1A24L), child: new Center(child: new Column(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l121_ =>
        {
            if (Loading)
            {
                l121_.Add(new CircularProgressIndicator());
            }
            l121_.Add(new SizedBox(height: 16.0));
            l121_.Add(new Text(Message, textAlign: TextAlign.Center, style: new TextStyle(color: Colors.White70)));
        }))));
    }
}

/// <summary>
/// Velocímetro: la rapidez con número y una barra que se llena hacia el
/// tope; se pone dorada cuando vas a más de 3/4 del tope.
/// </summary>
public partial class Speedometer : StatelessWidget
{
    public readonly double Speed;
    public readonly double Max;

    public Speedometer(double speed, double max)
    {
        this.Speed = speed;
        this.Max = max;
    }

    public override Widget Build(BuildContext context)
    {
        var small = UiPaperTheme.Of(context).TextTheme.BodySmall;
        double fraction = D.Clamp((double)(Speed / Max), 0.0, 1.0);
        Color color = (fraction > 0.75) ? UiColors.GoldInk : UiColors.Sky;
        return new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
        {
            new SizedBox(width: 130L * UiScale.Of(context), child: new Text($"rapidez {D.ToStringAsFixed(Speed, 1L)}", style: (small is { } t122_ ? t122_.CopyWith(color: UiColors.InkMuted) : default(TextStyle)))),
            new SizedBox(width: 110L * UiScale.Of(context), height: 6.0, child: new ClipRRect(borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), 3.0), child: new LinearProgressIndicator(value: fraction, backgroundColor: UiColors.PaperDeep, valueColor: new AlwaysStoppedAnimation<Color>(color)))),
        }));
    }
}

/// <summary>
/// Ajustes de la cámara (`camera.md` §6): aparecen con el mouse suelto.
/// Panel de desarrollo (F4, `ui.md` §13.4): el ave, la hora y el cel
/// shading en vivo. Lo del jugador (calidad, sonido, controles) vive en
/// Esc › Opciones (`pause_menu_view.dart`).
/// </summary>
public partial class CameraSettings : StatelessWidget
{
    public readonly WorldGame Game;
    /// <summary>El control conectado (nombre) o null.</summary>
    public readonly ValueListenable<string> Pad;
    public readonly System.Action OnChanged;

    public CameraSettings(WorldGame game, ValueListenable<string> pad, System.Action onChanged)
    {
        this.Game = game;
        this.Pad = pad;
        this.OnChanged = onChanged;
    }

    public DartList<Widget> _celSlider(TextStyle small, string label, double value, double min, double max, string what, System.Action<double> set)
    {
        return DartList<Widget>.Of(new Widget[]
        {
            new Text($"{label} · {D.ToStringAsFixed(value, 2L)}", style: (small is { } t123_ ? t123_.CopyWith(color: UiColors.Ink) : default(TextStyle))),
            new Text(what, style: (small is { } t124_ ? t124_.CopyWith(color: UiColors.InkMuted) : default(TextStyle))),
            new SizedBox(height: 26.0, child: new Slider(value: D.Clamp((double)value, min, max), min: min, max: max, onChanged: (double v) =>
            {
                set(v);
                CelStyle.Changed();
                OnChanged();
            })),
        });
    }

    public static string _clock(double h)
    {
        long minutes = D.Mod(D.Round((h * 60L)), (24L * 60L));
        var hh = DartString.PadLeft(D.S((D.DivInt(minutes, 60))), 2L, "0");
        var mm = DartString.PadLeft(D.S((D.Mod(minutes, 60))), 2L, "0");
        return $"{hh}:{mm}";
    }

    public override Widget Build(BuildContext context)
    {
        var small = UiPaperTheme.Of(context).TextTheme.BodySmall;
        // Los clics en el papel no pasan al mundo (no capturan el mouse), y
        // los controles no se quedan con el teclado: si no, Espacio (aletear)
        // volvía a apretar el último botón o interruptor tocado.
        return new Listener(behavior: HitTestBehavior.Opaque, child: new ExcludeFocus(child: _settings(context, small)));
    }

    public Widget _settings(BuildContext context, TextStyle small)
    {
        return new SizedBox(width: 360L * UiScale.Of(context), child: new WorldPagePanel(children: D.Build(new DartList<Widget>(), l125_ =>
        {
            l125_.Add(new Text($"Desarrollo (F4) · Worldloom v{AppVersionLib.AppVersion}", style: (small is { } t126_ ? t126_.CopyWith(color: UiColors.InkMuted) : default(TextStyle))));
            l125_.Add(new ValueListenableBuilder<string>(valueListenable: Pad, builder: (BuildContext context2, string name, Widget _1) => new Text((name is null) ? "Control: ninguno detectado" : $"Control: {name}", style: (small is { } t127_ ? t127_.CopyWith(color: (name is null) ? UiColors.InkMuted : UiColors.Moss) : default(TextStyle)))));
            l125_.Add(new SizedBox(height: 4.0));
            l125_.Add(new Text($"Tu ave · {Game.BirdName}", style: (small is { } t128_ ? t128_.CopyWith(color: UiColors.Ink) : default(TextStyle))));
            l125_.Add(new SizedBox(height: 4.0));
            l125_.Add(new Wrap(spacing: 4.0, runSpacing: 4.0, children: D.Build(new DartList<Widget>(), l129_ =>
            {
                foreach (var l in BirdLineage.Values)
                {
                    l129_.Add(new ChoiceChip(label: new Text($"{DartString.ToUpperCase(DartString.At(l.Label, 0L))}{DartString.Substring(l.Label, 1L)}", style: new TextStyle(fontSize: UiFontSize.Tiny)), selected: Game.BirdLineage == l, visualDensity: VisualDensity.Compact, onSelected: (bool _1) =>
                    {
                        long seed = BirdGenomeLib.FirstSeedOf(l, from: Game.BirdSeed + 1);
                        Game.ChooseBird(seed);
                        CameraSettingsStore.SaveBird(seed);
                        OnChanged();
                    }));
                }
                l129_.Add(new ActionChip(label: new Text("Otra", style: new TextStyle(fontSize: UiFontSize.Tiny)), visualDensity: VisualDensity.Compact, onPressed: () =>
                {
                    long seed = BirdGenomeLib.FirstSeedOf(Game.BirdLineage, from: Game.BirdSeed + 1);
                    Game.ChooseBird(seed);
                    CameraSettingsStore.SaveBird(seed);
                    OnChanged();
                }));
            })));
            l125_.Add(new SizedBox(height: 8.0));
            l125_.Add(new ValueListenableBuilder<double>(valueListenable: Game.Hour, builder: (BuildContext context2, double hour, Widget _1) => new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<Widget>.Of(new Widget[]
            {
                new Text($"Hora del día · {_clock(hour)}", style: (small is { } t130_ ? t130_.CopyWith(color: UiColors.Ink) : default(TextStyle))),
                new Slider(value: D.Clamp((double)hour, 0.0, 24.0), min: 0.0, max: 24.0, onChanged: Game.SetHour),
            }))));
            l125_.Add(new Text("Cel shading", style: (small is { } t131_ ? t131_.CopyWith(color: UiColors.Ink) : default(TextStyle))));
            l125_.AddAll(_celSlider(small, "Intensidad", CelStyle.Strength, 0.0, 1.0, "0: luz realista, se ve el relieve de cada triángulo. 1: dibujo de dos tonos parejos.", (double v) => { CelStyle.Strength = v; }));
            l125_.AddAll(_celSlider(small, "Borde (duro → suave)", CelStyle.Softness, 0.005, 0.2, "Orilla de las sombras de nubes y de árboles: nítida o difuminada.", (double v) => { CelStyle.Softness = v; }));
            l125_.AddAll(_celSlider(small, "Tono medio", CelStyle.MidTone, 0.3, 1.0, "Cuánta luz queda bajo una nube y en las laderas de canto al sol.", (double v) => { CelStyle.MidTone = v; }));
            l125_.AddAll(_celSlider(small, "Fuerza del sol", CelStyle.SunGain, 0.4, 1.6, "Brillo de todo lo que da el sol (lo sombreado no cambia).", (double v) => { CelStyle.SunGain = v; }));
            l125_.AddAll(_celSlider(small, "Sombra fría", CelStyle.ShadowCool, 0.0, 1.0, "Color de las sombras: 0 gris, 1 azul lavanda. Míralo bajo una nube o un árbol.", (double v) => { CelStyle.ShadowCool = v; }));
            l125_.AddAll(_celSlider(small, "Colores planos", CelStyle.FlatColors, 0.0, 1.0, "Moteado del pasto del suelo y vetas de rocas y troncos: 0 con textura, 1 liso.", (double v) => { CelStyle.FlatColors = v; }));
            l125_.AddAll(_celSlider(small, "Brillo de contorno", CelStyle.Rim, 0.0, 2.0, "Borde claro en las siluetas de colinas y rocas al sol (más fuerte mirando al sol).", (double v) => { CelStyle.Rim = v; }));
            l125_.Add(new Text("Acuarela", style: (small is { } t132_ ? t132_.CopyWith(color: UiColors.Ink) : default(TextStyle))));
            l125_.AddAll(_celSlider(small, "Bandas que respiran", CelStyle.Breathe, 0.0, 1.0, "El borde entre luz y sombra se ondula como pincelada (fijo al mundo). Mira una ladera.", (double v) => { CelStyle.Breathe = v; }));
            l125_.AddAll(_celSlider(small, "Borde de pigmento", CelStyle.Pigment, 0.0, 1.0, "Franja oscura donde cambia el tono: orilla de sombras de árboles y nubes.", (double v) => { CelStyle.Pigment = v; }));
            l125_.AddAll(_celSlider(small, "Papel", CelStyle.Paper, 0.0, 1.0, "Textura de papel y granitos de pigmento en las sombras.", (double v) => { CelStyle.Paper = v; }));
            l125_.AddAll(_celSlider(small, "Color que sangra", CelStyle.Bleed, 0.0, 1.0, "La sombra conserva y aviva el color propio, como un lavado húmedo.", (double v) => { CelStyle.Bleed = v; }));
            l125_.AddAll(_celSlider(small, "Nubes blandas", CelStyle.CloudSoft, 0.0, 1.0, "0: con todas las bolitas. 1: bultos grandes y suaves, como pintados.", (double v) => { CelStyle.CloudSoft = v; }));
            l125_.AddAll(_celSlider(small, "Nubes cálidas", CelStyle.CloudWarm, 0.0, 1.0, "Lado al sol dorado y lado en sombra azul (0: blanco y gris).", (double v) => { CelStyle.CloudWarm = v; }));
            l125_.Add(new Align(alignment: Alignment.CenterLeft, child: new TextButton(onPressed: () =>
            {
                CelStyle.Reset();
                OnChanged();
            }, child: new Text("Valores por defecto"))));
        })));
    }
}

/// <summary>
/// Marcas sobre la imagen: «E Montar» sobre el ave y, mientras viene
/// volando, una flecha en el borde que dice desde dónde llega.
/// </summary>
public partial class Marks : StatelessWidget
{
    public readonly WorldGame Game;

    public Marks(WorldGame game)
    {
        this.Game = game;
    }

    public override Widget Build(BuildContext context)
    {
        var small = Theme.Of(context).TextTheme.BodySmall;
        return new LayoutBuilder(builder: (BuildContext context2, BoxConstraints box) => new ValueListenableBuilder<(Vector3 BirdComing, Vector3 MountPrompt, DartList<(Vector3 At, double Far, string Name)> Tags)>(valueListenable: Game.Marks, builder: (BuildContext context3, (Vector3 BirdComing, Vector3 MountPrompt, DartList<(Vector3 At, double Far, string Name)> Tags) m, Widget _1) =>
        {
            double w = box.MaxWidth;
            double h = box.MaxHeight;
            DartList<Widget> children = new DartList<Widget>();
            // «E  Montar» ya no flota sobre el ave: va en el aviso bajo la
            // mira, con el objetivo único (`recursos.md` §5.1).
            var coming = m.BirdComing;
            if (coming is not null)
            {
                (bool Behind, double X, double Y) p = Game.Project(coming, w, h);
                const double margin = 40.0;
                bool inside = (!p.Behind) && p.X > margin && p.X < w - margin && p.Y > margin && p.Y < h - margin;
                if (!inside)
                {
                    // En el borde, en la dirección donde está.
                    double dx = p.X - (w / 2L);
                    double dy = p.Y - (h / 2L);
                    double len = System.Math.Sqrt(dx * dx + dy * dy);
                    double ux = (len > 0L) ? dx / len : 0.0;
                    double uy = (len > 0L) ? dy / len : -1.0;
                    double k = System.Math.Min(((w / 2L) - margin) / System.Math.Max(System.Math.Abs(ux), 1e-6), ((h / 2L) - margin) / System.Math.Max(System.Math.Abs(uy), 1e-6));
                    children.Add(new Positioned(left: (w / 2L) + ux * k - 18L, top: (h / 2L) + uy * k - 18L, width: 36.0, height: 36.0, child: new Transform(default(Transform.CtorRotate), angle: System.Math.Atan2(uy, ux) + (System.Math.PI / 2L), child: new Icon(Icons.Navigation, color: new Color(0xFFFFD27AL).WithValues(alpha: 0.85), size: 30.0))));
                }
            }
            foreach ((Vector3 At, double Far, string Name) tag in m.Tags)
            {
                (bool Behind, double X, double Y) p = Game.Project(tag.At, w, h);
                if (p.Behind)
                {
                    continue;
                }
                double alpha = 1L - 0.6 * tag.Far;
                children.Add(new Positioned(left: p.X - 80L, top: p.Y - 26L, width: 160.0, child: new Center(child: new Text(tag.Name, style: (small is { } t133_ ? t133_.CopyWith(color: Colors.White.WithValues(alpha: alpha), shadows: DartList<Shadow>.Unmodifiable(new Shadow[] { new Shadow(blurRadius: 3.0, color: Colors.Black54) })) : default(TextStyle))))));
            }
            return new Stack(children: children);
        }));
    }
}

/// <summary>
/// El arco de la estamina de la montura (§4.2): a la derecha de la mira,
/// visible mientras se monta; dorado y más largo con comida; vacío,
/// parpadea suave.
/// </summary>
public partial class StaminaArc : StatefulWidget
{
    public readonly ValueListenable<MountStaminaHud> Hud;

    public StaminaArc(ValueListenable<MountStaminaHud> hud)
    {
        this.Hud = hud;
    }

    public override State<StaminaArc> CreateState()
    {
        return new StaminaArcState();
    }
}

public partial class StaminaArcState : TickerState<StaminaArc>
{
    private AnimationController _blinkLate;
    private bool _blinkLateSet;
    public AnimationController _blink
    {
        get
        {
            if (!_blinkLateSet) { _blinkLate = new AnimationController(vsync: this, duration: new DartDuration(milliseconds: 900L)); _blinkLateSet = true; }
            return _blinkLate;
        }
        set { _blinkLate = value; _blinkLateSet = true; }
    }
    /// <summary>El último que se vio, para seguir dibujándolo mientras se desvanece.</summary>
    public MountStaminaHud _last = new MountStaminaHud(fraction: 1.0, arcScale: 1.0, buffed: false, exhausted: false);

    public override void Dispose()
    {
        _blink.Dispose();
        base.Dispose();
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        return new RepaintBoundary(child: new ValueListenableBuilder<MountStaminaHud>(valueListenable: ((StaminaArc)(object)Widget).Hud, builder: (BuildContext context2, MountStaminaHud h, global::Worldloom.Interfaz.Widget _1) =>
        {
            if (h is not null)
            {
                _last = h;
            }
            bool blink = (h is not null) && h.Exhausted;
            if (blink && (!_blink.IsAnimating))
            {
                _blink.Repeat(reverse: true);
            }
            else if ((!blink) && _blink.IsAnimating)
            {
                _blink.Stop();
                _blink.Value = 0.0;
            }
            return new AnimatedOpacity(opacity: (h is null) ? 0.0 : 1.0, duration: new DartDuration(milliseconds: 500L), child: new Center(child: new AnimatedBuilder(animation: _blink, builder: (BuildContext context3, global::Worldloom.Interfaz.Widget _1) => new CustomPaint(size: new Size(84.0, 84.0), painter: new StaminaPainter(_last, 1L - 0.6 * _blink.Value)))));
        }));
    }
}

public partial class StaminaPainter : CustomPainter
{
    public readonly MountStaminaHud Hud;
    public readonly double Alpha;

    public StaminaPainter(MountStaminaHud hud, double alpha)
    {
        this.Hud = hud;
        this.Alpha = alpha;
    }

    public override void Paint(Canvas canvas, Size size)
    {
        var rect = Offset.Zero & size;
        // Del lado derecho, centrado a la altura de la mira; se llena de abajo
        // hacia arriba, como la vida a la izquierda.
        double sweep = System.Math.PI * 0.8 * Hud.ArcScale;
        double bottom = sweep / 2L;
        // Borde oscuro suave: se lee sobre el pasto claro y el cielo.
        var edge = new global::Worldloom.Interfaz.Paint();
        edge.Style = PaintingStyle.Stroke;
        edge.StrokeWidth = 7.0;
        edge.StrokeCap = StrokeCap.Round;
        edge.Color = new Color(0x40202818L);
        canvas.DrawArc(rect, bottom, -sweep, false, edge);
        var back = new global::Worldloom.Interfaz.Paint();
        back.Style = PaintingStyle.Stroke;
        back.StrokeWidth = 4.0;
        back.StrokeCap = StrokeCap.Round;
        back.Color = new Color(0x66FFFFFFL);
        canvas.DrawArc(rect, bottom, -sweep, false, back);
        Color @base = Hud.Buffed ? new Color(0xFFF2C14EL) : new Color(0xFF9ED68FL);
        var fill = new global::Worldloom.Interfaz.Paint();
        fill.Style = PaintingStyle.Stroke;
        fill.StrokeWidth = Hud.Buffed ? 5.0 : 4.0;
        fill.StrokeCap = StrokeCap.Round;
        fill.Color = @base.WithValues(alpha: D.Clamp((double)Alpha, 0.0, 1.0));
        if (Hud.Fraction > 0L)
        {
            canvas.DrawArc(rect, bottom, (-sweep) * Hud.Fraction, false, fill);
        }
    }

    public override bool ShouldRepaint(CustomPainter old_)
    {
        StaminaPainter old = (StaminaPainter)old_;
        return (!D.Eq(old.Hud, Hud)) || (old.Alpha != Alpha);
    }
}
public static partial class WorldPageLib
{

    /// <summary>
    /// La estación de la cola como la conoce la granja (la mesa de cantero no
    /// la atienden ayudantes, `granja.md` §9.7).
    /// </summary>
    public static CraftStation _craftKind(StationOfRecipes s)
    {
        return ((CraftStation)(s switch
        {
            var c134_ when c134_ == StationOfRecipes.Workbench => CraftStation.Bench,
            var c135_ when c135_ == StationOfRecipes.Kiln => CraftStation.Kiln,
            var c136_ when c136_ == StationOfRecipes.Loom => CraftStation.Loom,
            var c137_ when c137_ == StationOfRecipes.Anvil => CraftStation.Anvil,
            var c138_ when c138_ == StationOfRecipes.Woodpile => CraftStation.Woodpile,
            _ => null,
        }));
    }
}
