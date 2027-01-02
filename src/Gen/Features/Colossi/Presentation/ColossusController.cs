// Traducido de features/colossi/presentation/colossus_controller.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Presentation;


/// <summary>
/// Un colosal vivo: su especie, cómo camina, su rumbo, su choque y su
/// dibujo.
/// </summary>
public partial class Live
{
    /// <summary>Su id (§12.1: `especie@n`; la tortuga de inicio, `tortuga`).</summary>
    public readonly string Id;
    /// <summary>Su lugar en el plan (para que cada ruta sea distinta).</summary>
    public readonly long Index;
    public readonly ColossusKind Kind;
    public readonly ColossusWalker Walker;
    public readonly ColossusView View;
    /// <summary>La piedra del lomo (§11.2).</summary>
    public readonly TitanStoneView Stone;
    public readonly ColossusCollider Collider;
    public readonly ColossusSteer Steer;
    public readonly ColossusGait Gait;
    /// <summary>El de tierra domado: además cruza el mar nadando (§11.4).</summary>
    public readonly ColossusGait SwimGait;
    public ColossusPose Before;
    public long Leg = 0;
    public bool Planning = false;
    public double RetryAt = 0.0;
    public bool Solid = false;
    /// <summary>El pueblo del lomo (§10), si la especie tiene plaza y ya se armó.</summary>
    public ColossusTownView Town;
    /// <summary>El claro del lomo (§10.5); se arma la primera vez que se lo tiene cerca.</summary>
    public ColossusYardView Yard;
    public bool YardAsked;
    /// <summary>Va hacia el viajero para que lo vea (§11.1).</summary>
    public bool Approaching = false;
    /// <summary>Cuántas veces cambió de ruta (el coop la reconoce por esto, §11.5).</summary>
    public long RouteId = 0;
    /// <summary>Invitado: rapidez para alcanzar el recorrido del anfitrión.</summary>
    public double GuestPace = 1.0;
    /// <summary>Avanza barato lejos de la vista (§12.5).</summary>
    public bool Coasting = false;
    /// <summary>No vuelve a probar venir a la vista hasta entonces (s del reloj).</summary>
    public double ApproachRetry = 0.0;

    public Live(string id, long index, ColossusKind kind, ColossusWalker walker, ColossusView view)
    {
        this.Id = id;
        this.Index = index;
        this.Kind = kind;
        this.Walker = walker;
        this.View = view;
        this.Stone = new TitanStoneView(kind);
        this.Collider = new ColossusCollider(kind);
        this.Steer = new ColossusSteer(halfWidth: kind.HalfWidth);
        this.Gait = (kind.Realm == TitanRealm.Mar) ? ColossusGait.Ocean : ColossusGait.Land(kind.Height);
        this.SwimGait = (kind.Realm == TitanRealm.Tierra) ? (ColossusGait)(ColossusGait.Tamed(kind.Height)) : (ColossusGait)(null);
    }
}

/// <summary>
/// Los colosales del planeta (`colosales.md` §7, §9): la tortuga del
/// continente de inicio (pasa a la vista) y los de otros continentes.
/// Arma su mapa y sus rutas en un isolate, los hace caminar a paso fijo,
/// los dibuja con LOD y fundido, los hace sólidos cerca del viajero (con
/// el lomo como suelo que lo lleva), los desvía de lo que hay que cuidar
/// y a cada pisada levanta polvo, espanta a la fauna, tiembla la cámara
/// y suena.
/// </summary>
public partial class ColossusController
{
    /// <summary>Radio del susto de una pisada (§7.3).</summary>
    public const double ScareRadius = 160.0;
    /// <summary>Cuánto espera a las aldeas antes de armar el mapa sin ellas (s).</summary>
    public const double _villageWait = 20.0;
    /// <summary>Sólido (choque y lomo) a ≤ esto del viajero (u).</summary>
    public const double SolidReach = 1500.0;
    /// <summary>Más lejos que esto del viajero avanza barato (§12.5, u).</summary>
    public const double CoastReach = 4500.0;
    /// <summary>Hasta dónde viene a la vista el no visto más cercano (§12.4, u).</summary>
    public const double ScanReach = 12000.0;
    /// <summary>
    /// Temblor de cámara (§9.5): giro máximo (rad) a ≤ [shakeNear] u de la
    /// pisada, nada desde [shakeFar] u (por la escala de cada uno).
    /// </summary>
    public const double ShakeMax = 0.006;
    /// <summary>
    /// Temblor de cámara (§9.5): giro máximo (rad) a ≤ [shakeNear] u de la
    /// pisada, nada desde [shakeFar] u (por la escala de cada uno).
    /// </summary>
    public const double ShakeNear = 120.0;
    /// <summary>
    /// Temblor de cámara (§9.5): giro máximo (rad) a ≤ [shakeNear] u de la
    /// pisada, nada desde [shakeFar] u (por la escala de cada uno).
    /// </summary>
    public const double ShakeFar = 900.0;
    public static readonly (string, string) _campKey = ("coloso", "campamento");
    /// <summary>
    /// `--sin-sombra-nubes`: sin la sombra en las nubes (para comparar
    /// antes y después con el mismo juego).
    /// </summary>
    public static bool NoCloudShadow = false;
    /// <summary>El de la partida (para el tráiler, `trailer.md` §2).</summary>
    public static ColossusController Live;
    /// <summary>Para las tomas: todos quietos mientras carga el lugar.</summary>
    public static bool ShotHold = false;
    /// <summary>
    /// `--foto-titanes &lt;carpeta&gt;`: con `--prueba`, pasa solo por vistas
    /// fijas de los titanes (el lomo a pie, desde 300 u, desde abajo y la
    /// sombra) y escribe el nombre de cada una en `estado.txt` cuando está
    /// lista; un script de afuera saca la captura. Al final escribe «fin».
    /// </summary>
    public static string PhotoDir;
    /// <summary>
    /// `--prueba-lomo` (§12.6.2): al cargar corre la prueba del lomo de
    /// todas las especies y escribe `prueba_lomo.txt` (en la carpeta de
    /// `--foto-titanes` si la hay; si no, donde se abrió el juego).
    /// </summary>
    public static bool DeckProbe = false;
    /// <summary>
    /// `--prueba-temblor`: a pie y quieto en el centro del lomo de la
    /// tortuga, la isla y la Manta (andando), mide cuadro a cuadro dónde se
    /// dibujan el viajero y la cámara respecto del lomo dibujado, y escribe
    /// `prueba_temblor.txt`.
    /// </summary>
    public static bool JitterProbe = false;
    public static readonly DartList<ColossusKind> _jitterKinds = DartList<ColossusKind>.Unmodifiable(new ColossusKind[]
    {
        ColossusKind.Tortuga,
        ColossusKind.Isla,
        ColossusKind.Manta,
    });
    /// <summary>
    /// `--foto-titanes-planeta`: en vez de las vistas fijas, cada titán del
    /// planeta de lejos, de cerca y en su lomo (`fauna_por_planeta.md` §7).
    /// </summary>
    public static bool PlanetPhotos = false;
    /// <summary>`ALAS_FOTO_TITAN=campamento` (§10.4): el campamento del lomo de cerca.</summary>
    public static readonly bool CampPhotos = DartPlatform.Environment["ALAS_FOTO_TITAN"] == "campamento";
    public static readonly DartList<(string, ColossusKind, string)> _campPhotos = DartList<(string, ColossusKind, string)>.Unmodifiable(new (string, ColossusKind, string)[]
    {
        ("campamento_frente", ColossusKind.Tortuga, "camp0"),
        ("campamento_lado", ColossusKind.Tortuga, "camp1"),
        ("campamento_arriba", ColossusKind.Tortuga, "camp2"),
        ("campamento_lejos", ColossusKind.Tortuga, "camp3"),
    });
    /// <summary>
    /// `--foto-titan-sol` (§12.7): la Manta delante del sol, desde su sombra
    /// en el suelo, y su sombra proyectada vista de costado.
    /// </summary>
    public static bool SunPhotos = false;
    public static readonly DartList<(string, ColossusKind, string)> _sunPhotos = DartList<(string, ColossusKind, string)>.Unmodifiable(new (string, ColossusKind, string)[]
    {
        ("sol_contraluz", ColossusKind.Manta, "contraluz"),
        ("sol_contraluz_cerca", ColossusKind.Manta, "contraluz2"),
        ("sol_sombra", ColossusKind.Manta, "sombrasol"),
        ("sol_sombra_a_pie", ColossusKind.Manta, "sombrapie"),
        ("sol_agua_brillo", ColossusKind.Manta, "aguabrillo"),
    });
    /// <summary>
    /// `--foto-titan-pie <carpeta>` (§12.7): a pie dentro de la sombra de uno
    /// de tierra, de frente y mirando cada vez más abajo desde el mismo punto.
    /// </summary>
    public static bool FootPhotos = false;
    Vector3 _footEye, _footSide;
    public static readonly DartList<(string, ColossusKind, string)> _footPhotos = DartList<(string, ColossusKind, string)>.Unmodifiable(new (string, ColossusKind, string)[]
    {
        ("pie1_0", ColossusKind.Tortuga, "pie0"),
        ("pie2_20", ColossusKind.Tortuga, "pie20"),
        ("pie3_40", ColossusKind.Tortuga, "pie40"),
        ("pie4_60", ColossusKind.Tortuga, "pie60"),
        ("pie5_80", ColossusKind.Tortuga, "pie80"),
        ("pie6_0", ColossusKind.Tortuga, "pie0"),
    });
    /// <summary>
    /// `--foto-titan-cruza` (§11.4): la tortuga de la aldea, domada, a mitad
    /// de un cruce de mar hacia otro continente.
    /// </summary>
    public static bool CrossPhoto = false;
    public static DartList<(string, ColossusKind, string)> _planetList;
    public static readonly DartList<(string, ColossusKind, string)> _classicPhotos = DartList<(string, ColossusKind, string)>.Unmodifiable(new (string, ColossusKind, string)[]
    {
        ("manta_lomo", ColossusKind.Manta, "lomo"),
        ("manta_lomo_atras", ColossusKind.Manta, "atras"),
        ("manta_lomo_lado", ColossusKind.Manta, "lado"),
        ("manta_borde", ColossusKind.Manta, "borde"),
        ("manta_300", ColossusKind.Manta, "300"),
        ("manta_abajo", ColossusKind.Manta, "abajo"),
        ("manta_suelo_lejos", ColossusKind.Manta, "lejos"),
        ("manta_sombra", ColossusKind.Manta, "sombra"),
        ("manta_sombra_paso", ColossusKind.Manta, "paso"),
        ("nubes_debajo", ColossusKind.Manta, "debajo"),
        ("nubes_arriba", ColossusKind.Manta, "arriba"),
        ("tortuga_lomo", ColossusKind.Tortuga, "lomo"),
        ("tortuga_borde", ColossusKind.Tortuga, "borde"),
        ("tortuga_300", ColossusKind.Tortuga, "300"),
        ("isla_300", ColossusKind.Isla, "300"),
        ("isla_lomo", ColossusKind.Isla, "lomo"),
    });
    /// <summary>Cuánto del alto del borde del lomo va bajo el agua al nadar (§11.4).</summary>
    public const double SwimSink = 0.85;
    /// <summary>
    /// Los de mar, un poco más rápidos (§12.3): nítidamente más que uno de
    /// tierra nadando.
    /// </summary>
    public const double SeaPace = 1.3;
    /// <summary>Hasta dónde sigue abierto el panel (u de la piedra).</summary>
    public const double PanelReach = 6.0;
    public readonly WorldGame Game;
    /// <summary>Las aldeas (sus zonas protegidas); null mientras se planean.</summary>
    public readonly System.Func<VillageWorld> Villages;
    /// <summary>Asusta a la fauna a [radius] u de [at] (la fase 8).</summary>
    public readonly System.Action<Vector3, double> Scare;
    /// <summary>
    /// Lo construido por los jugadores (bases, fogatas, …) que el rumbo
    /// esquiva (§9.2). Se lee cada vez que un colosal mira adelante.
    /// </summary>
    public readonly System.Func<DartList<ProtectedZone>> Keepouts;
    /// <summary>
    /// Lo que se oye de un titán: pisadas, llamadas, crujidos y respiración
    /// (`audio.md` §13; lo hace la música: `GameSounds.Titan`).
    /// </summary>
    public readonly System.Action<TitanNote> Voice;
    readonly TitanVoices _voices = new();
    readonly System.Collections.Generic.List<TitanNear> _hearing = [];
    /// <summary>
    /// Abre el panel de un aldeano del pueblo del lomo (§10.1; lo hacen las
    /// aldeas: `VillageController.talkTo`).
    /// </summary>
    public readonly System.Action<Village, Villager> Talk;
    /// <summary>La sala (§11.5): el anfitrión simula; el invitado sigue sus rutas.</summary>
    public readonly CoopController Coop;
    /// <summary>Un aviso corto en pantalla (la fase 3).</summary>
    public readonly System.Action<string> Say;
    /// <summary>
    /// La obra del lomo de [carrier] toma su marco (centro, arriba y x en
    /// el mundo) cada cuadro (§11.3; lo hace la construcción).
    /// </summary>
    public readonly System.Action<string, Vector3, Vector3, Vector3> Carried;
    /// <summary>Funda la obra del lomo de un titán recién domado (§11.3).</summary>
    public readonly System.Action<string, string, Vector3, Vector3, Vector3> FoundBase;
    public readonly TitanStore _store;
    public long? _seed;
    public bool _loading = false;
    /// <summary>Lo que se sabe de cada titán (§11.5).</summary>
    public TitanBook _book = new TitanBook();
    public bool _bookDirty = false;
    public double _bookSaveAt = 0.0;
    public double _placeAt = 0.0;
    public double _scanAt = 0.0;
    public double _poseAt = 0.0;
    /// <summary>La calma en curso (§11.2) y de quién.</summary>
    public TitanRite _rite;
    public global::Worldloom.Features.Colossi.Presentation.Live _riteOf;
    /// <summary>El panel del titán domado (§11.4) y de cuál.</summary>
    public readonly ValueNotifier<TitanPanel> Panel = new ValueNotifier<TitanPanel>(null);
    public global::Worldloom.Features.Colossi.Presentation.Live _panelOf;
    public string _panelMsg;
    public double _panelAt = 0.0;
    /// <summary>
    /// La sala vista por última vez, y si el invitado ya recibió los
    /// titanes del anfitrión.
    /// </summary>
    public object _sessionSeen;
    public bool _gotWorld = false;
    public double _waited = 0.0;
    public double _clock = 0.0;
    public TerrainCostMap _map;
    /// <summary>
    /// El isolate que guarda una copia del mapa y arma los tramos (§9:
    /// copiar el mapa cuesta ~0,7 ms; así se copia una sola vez).
    /// </summary>
    public ColossusPlanWorker _worker;
    public DartList<ProtectedZone> _zones = new DartList<ProtectedZone>();
    public readonly DartList<global::Worldloom.Features.Colossi.Presentation.Live> _live = new DartList<global::Worldloom.Features.Colossi.Presentation.Live>();
    /// <summary>El temblor que queda: fuerza y cuánto dura.</summary>
    public double _quake = 0.0;
    /// <summary>El temblor que queda: fuerza y cuánto dura.</summary>
    public double _quakeLeft = 0.0;
    /// <summary>El temblor que queda: fuerza y cuánto dura.</summary>
    public double _quakeT = 0.0;
    /// <summary>
    /// Las mallas, una por especie (§12.5): las comparten todos los de esa
    /// especie.
    /// </summary>
    public readonly DartMap<TitanForm, Task<ColossusMeshData>> _meshes = new DartMap<TitanForm, Task<ColossusMeshData>>();
    /// <summary>Cuándo se vuelve a mirar si hay una aldea cerca (s de [_clock]).</summary>
    public double _rumorAt = 0.0;
    /// <summary>F11 (§12.6): los ya visitados y el reino que toca.</summary>
    public readonly DartSet<string> _jumped = new DartSet<string>();
    public long _jumpRealm = 0;
    public (Vector3, Vector3)? _jumpSpot;
    public bool _deckProbeStarted = false;
    public long _jitterStage = -1;
    public double _jitterAt = 0.0;
    public global::Worldloom.Features.Colossi.Presentation.Live _jitterOf;
    public bool _jitterHooked = false;
    public readonly DartList<Vector3> _jitterRider = new DartList<Vector3>();
    public readonly DartList<Vector3> _jitterEye = new DartList<Vector3>();
    public readonly DartList<Vector3> _jitterOrigin = new DartList<Vector3>();
    public readonly DartList<string> _jitterLines = new DartList<string>();
    public bool _crossReady = false;
    public long _photo = -1;
    public double _photoAt = 0.0;
    public bool _photoShot = false;
    public global::Worldloom.Features.Colossi.Presentation.Live _photoOf;
    public string _photoWhat = "";
    public bool _photoHooked = false;
    /// <summary>
    /// ms de raster y de armado de cada cuadro de la vista (de 2 a 5 s),
    /// para comparar costos (`FrameTiming`, como `--medir`).
    /// </summary>
    public DartList<(double, double)> _photoMs;
    public bool _timingsOn = false;
    /// <summary>Las cámaras ya elegidas de la vista de ahora.</summary>
    public readonly DartMap<string, Vector3> _photoEyes = new DartMap<string, Vector3>();
    /// <summary>El agua que mira la vista `aguabrillo`.</summary>
    public Vector3 _aguaAt;
    /// <summary>La vista de la sombra pasando: cámara fija desde que empieza.</summary>
    public long _pasoShot = -1;
    public Vector3 _pasoEye;
    public Vector3 _pasoLook;
    /// <summary>
    /// Si esta máquina es invitada de una sala (sus titanes son los del
    /// anfitrión).
    /// </summary>
    public bool _guest = false;

    public ColossusController(WorldGame game, System.Func<VillageWorld> villages, System.Action<Vector3, double> scare = null, System.Func<DartList<ProtectedZone>> keepouts = null, System.Action<TitanNote> voice = null, System.Action<Village, Villager> talk = null, CoopController coop = null, System.Action<string> say = null, System.Action<string, Vector3, Vector3, Vector3> carried = null, System.Action<string, string, Vector3, Vector3, Vector3> foundBase = null, TitanStore store = null)
    {
        this.Game = game;
        this.Villages = villages;
        this.Scare = scare;
        this.Keepouts = keepouts;
        this.Voice = voice;
        this.Talk = talk;
        this.Coop = coop;
        this.Say = say;
        this.Carried = carried;
        this.FoundBase = foundBase;
        this._store = store ?? new TitanStore();
        Live = this;
        Game.OnColossusFrame = _frame;
        // F11 en `--prueba` (§11.8): aparecer junto a un titán.
        System.Func<(Vector3, Vector3)?> previousSpawn = Game.SpawnSpot;
        Game.SpawnSpot = () => _jumpSpot ?? (previousSpawn is { } t1_ ? t1_() : default((Vector3, Vector3)?));
        var c = Coop;
        if (c is not null)
        {
            System.Action<long, DartMap<string, object>> previous = c.OnGame;
            c.OnGame = (long from, DartMap<string, object> data) =>
            {
                if (!_onGame(from, data))
                {
                    if (previous is { } t3_) t3_(from, data);
                }
            };
        }
    }

    /// <summary>
    /// La tortuga (null si todavía no camina): para el coop y las pruebas en
    /// vivo.
    /// </summary>
    public ColossusWalker Walker
    {
        get => _live.IsEmpty ? (ColossusWalker)(null) : (ColossusWalker)(((global::Worldloom.Features.Colossi.Presentation.Live)(object)_live.First).Walker);
    }

    /// <summary>Todos los que caminan.</summary>
    public IEnumerable<ColossusWalker> Walkers
    {
        get => _live.Map((System.Func<global::Worldloom.Features.Colossi.Presentation.Live, ColossusWalker>)((global::Worldloom.Features.Colossi.Presentation.Live l) => l.Walker));
    }

    public void Dispose()
    {
        if (D.Identical(Live, this))
        {
            Live = null;
        }
        _saveBook();
        _clearAll();
        if (_worker is { } t4_) t4_.Dispose();
        _worker = null;
        // Un `ColossusPlanWorker.start` todavía en vuelo ve otra semilla y
        // suelta su hilo (`mundos.md` §8.5).
        _seed = null;
        Panel.Dispose();
        Game.OnColossusFrame = null;
    }

    public void _clearAll()
    {
        foreach (var l in _live)
        {
            l.View.Dispose();
            l.Stone.Dispose();
            if (l.Town is { } t5_) t5_.Dispose();
            l.Yard?.Dispose();
            Game.FlightWorld.Obstacles.Remove(("coloso", l.Id));
            Game.FlightWorld.CameraSolids.Remove(("coloso", l.Id));
            Game.FlightWorld.Decks.Remove(("coloso", l.Id));
        }
        _live.Clear();
        _rite = null;
        _riteOf = null;
        _closePanel();
        Game.FlightWorld.Deck = null;
        Game.FlightWorld.Floors.Remove(_campKey);
        Game.RainRoofs.Remove(_campKey);
    }

    /// <summary>Si esta máquina simula los titanes: sola o anfitriona (§11.5).</summary>
    public bool _authority
    {
        get
        {
            var s = (Coop is { } t6_ ? t6_.Session : default(CoopSession));
            return (s is null) || s.IsHost;
        }
    }

    public void _frame(double dt)
    {
        _runDeckProbe();
        var config = Game.Config;
        if ((config is { } t7_ ? t7_.Atlas : default(WorldAtlas)) is null)
        {
            return;
        }
        if (config.Seed != _seed)
        {
            _reset(config.Seed);
        }
        _watchSession();
        if (_live.IsEmpty)
        {
            if ((!_loading) && _authority)
            {
                _waited += dt;
                var v = Villages();
                if ((v is not null) || _waited > _villageWait)
                {
                    _load(config, v);
                }
            }
            return;
        }
        _clock += dt;
        if (PhotoDir is not null)
        {
            _photoTick(dt);
        }
        if (JitterProbe)
        {
            _jitterTick();
        }
        var camera = Game.CameraPosition;
        var me = Game.LocalState.Active.Position;
        bool host = _authority;
        global::Worldloom.Features.Colossi.Presentation.Live riding = default;
        global::Worldloom.Features.Colossi.Presentation.Live shadowOf = default;
        double shadowD = ColossusView.FarOut;
        foreach (var l2 in _live)
        {
            var w = l2.Walker;
            var bond = _book[l2.Id];
            // Quieto mientras se calma o se fotografía (`--foto-titanes`).
            // (La vista de la sombra pasando lo deja andar.)
            // El de tierra domado nada por el mar (§11.4): medio hundido, con el
            // lomo y la aldea afuera.
            if (l2.SwimGait is not null)
            {
                w.SwimWater = _radius;
                w.SwimFloor = bond.Tamed ? (double?)(_radius - l2.Kind.RimY * l2.Kind.Scale * SwimSink) : (double?)(null);
            }
            w.Hold = ShotHold || bond.Holds || D.Identical(_riteOf, l2) || (D.Identical(_photoOf, l2) && (_photoWhat != "paso"));
            // Lejos de la vista, el que viene a mostrarse camina al doble.
            w.Pace = (!host) ? l2.GuestPace : ((!bond.Tamed) && l2.Approaching && w.Center.DistanceTo(me) > 4500L) ? 2.0 : 1.0;
            // Lejos de la vista y sin nadie: avanza barato (§12.5).
            l2.Coasting = w.Center.DistanceTo(me) > CoastReach && (!D.Identical(_riteOf, l2)) && (!D.Identical(_panelOf, l2));
            if (l2.Coasting)
            {
                w.Coast(dt);
                if (l2.Solid)
                {
                    _solid(l2, false);
                }
                if (host)
                {
                    _atEnd(l2, bond);
                }
                continue;
            }
            l2.Before = l2.Collider.Pose;
            w.Update(dt);
            l2.Collider.Update(w);
            if (host)
            {
                _atEnd(l2, bond);
            }
            if (host && (l2.Kind.Realm == TitanRealm.Tierra))
            {
                _steer(l2);
            }
            if ((!bond.Seen) && w.Center.DistanceTo(me) <= 3800L)
            {
                bond.Seen = true;
                _bookDirty = true;
            }
            bool near = w.Center.DistanceTo(me) < SolidReach * l2.Kind.Scale;
            _solid(l2, near);
            if (near && (riding is null) && l2.Collider.Above(me))
            {
                riding = l2;
            }
            foreach (var f in w.Footfalls)
            {
                double d = f.DistanceTo(camera);
                if (d < ColossusView.DustReach)
                {
                    l2.View.Footfall(f);
                }
                if (Scare is { } t8_) t8_(f, ScareRadius * l2.Kind.Scale);
                Voice?.Invoke(new TitanNote(TitanSay.Step, f.DistanceTo(me), Game.PanTo(f), l2.Kind.Scale, TitanVoices.VoiceOf(l2.Id), (int)l2.Kind.Realm.Index));
                // Encima de él no: pisa sin parar y la vista no dejaba de temblar
                // (§12.6.11). Sacude a quien lo ve pasar desde el suelo.
                if (!l2.Collider.Above(me)) _shake(d, l2.Kind.Scale);
            }
            w.Footfalls.Clear();
            l2.View.Update(dt, w.Frames, w.Center, camera);
            // La gran sombra del de cielo en el suelo (§12.3): la del más
            // cercano a la cámara.
            if (l2.Kind.Realm == TitanRealm.Cielo)
            {
                double d = w.Center.DistanceTo(camera);
                if (d < shadowD)
                {
                    shadowD = d;
                    shadowOf = l2;
                }
            }
            var pose = l2.Collider.Pose;
            if (pose is not null)
            {
                if (l2.Town is { } t10_) t10_.Update(dt, pose, me, Game.HourNow);
                if (l2.Yard is not null) l2.Yard.Update(dt, pose, camera);
                else if (!l2.YardAsked && l2.Kind.Plaza > 0 && ColossusYardView.Wanted(w.Center.DistanceTo(camera))) D.Unawaited(_addYard(l2, _seed));
                l2.Stone.Update(dt, pose, me, tamed: bond.Tamed, calm: D.Identical(_riteOf, l2) ? (double?)((_rite is { } t11_ ? ((double?)t11_.Fraction) : default(double?))) : (double?)(null));
                // La obra del lomo va con él (§11.3).
                if (bond.Tamed)
                {
                    var c = l2.Kind.BaseCenter;
                    c.Y += ColossusCollider.Skin;
                    if (Carried is { } t12_) t12_(l2.Id, pose.ToWorld(c), pose.Up, pose.Right);
                }
            }
        }
        _hear(dt, me);
        if (shadowOf is var s13_ && s13_ is { } t14_ && t14_ is var l)
        {
            // Proyectada por el sol; lo que tapa en la cámara apaga los rayos
            // de sol del aire (§12.3).
            Game.TitanShade = l.View.GroundShadow(dt, l.Walker.Center, Game.SunDirection, l.Walker.Heading, (l.Kind.ShellW + 150L) * l.Kind.Scale * 1.2, camera, _shadowGround);
        }
        else
        {
            TitanGroundShadow.Clear();
            Game.TitanShade = 0.0;
        }
        _cloudShadow(camera);
        _hearRumors(me);
        _ride(riding, me);
        _campFloors(riding);
        _carryBird(riding);
        if (Game.OnDecksMoved is { } t15_) t15_(_deckMotion);
        _stepQuake(dt);
        _stepRite(dt, me);
        _stepPanel(me);
        if (host)
        {
            _scan(me);
            _keepPlaces();
            _broadcastPoses();
            if (_bookDirty && _clock - _bookSaveAt > 15L)
            {
                _saveBook();
            }
        }
    }

    /// <summary>
    /// Choque cerca del viajero (§9.1): las formas del cuerpo en los
    /// obstáculos del mundo; lejos se quitan.
    /// </summary>
    public void _solid(global::Worldloom.Features.Colossi.Presentation.Live l, bool near)
    {
        var obstacles = Game.FlightWorld.Obstacles;
        (string, string) key = ("coloso", l.Id);
        if (near)
        {
            float[] body = l.Collider.Obstacles(l.Walker);
            var town = l.Town;
            var pose = l.Collider.Pose;
            if ((town is null) || (pose is null))
            {
                obstacles.Put(key, body);
            }
            else
            {
                // Las casas del pueblo van con el cuerpo, en la misma clave (§10.2).
                var @out = D.Build(new DartList<double>(), l16_ =>
                {
                    l16_.AddAll(D.Wide(body));
                });
                town.Obstacles(pose, @out);
                obstacles.Put(key, DartTyped.Float32ListFromList(@out));
            }
            // La cámara no se mete en el caparazón (§9.1), vayas encima o no.
            Game.FlightWorld.CameraSolids[key] = (town is null) ? (System.Func<Vector3, bool>)(l.Collider.InsideShell) : (System.Func<Vector3, bool>)((Vector3 p) =>
            {
                var pose2 = l.Collider.Pose;
                return l.Collider.InsideShell(p) || ((pose2 is not null) && town.InRoof(pose2, p));
            });
            // Las criaturas pisan el lomo aunque el viajero no vaya encima
            // (§12.6.4).
            Game.FlightWorld.Decks[key] = l.Collider.DeckRadius;
            l.Solid = true;
        }
        else if (l.Solid)
        {
            obstacles.Remove(key);
            Game.FlightWorld.CameraSolids.Remove(key);
            Game.FlightWorld.Decks.Remove(key);
            l.Solid = false;
        }
    }

    /// <summary>El lomo como suelo y quien va encima se mueve con él (§9.1).</summary>
    public void _ride(global::Worldloom.Features.Colossi.Presentation.Live l, Vector3 me)
    {
        var world = Game.FlightWorld;
        if (l is null)
        {
            world.Deck = null;
            return;
        }
        world.Deck = l.Collider.DeckRadius;
        var from = l.Before;
        if (from is null)
        {
            return;
        }
        // Solo si va pisándolo (no volando alto encima).
        var local = l.Collider.Pose.ToLocal(me);
        double? h = l.Collider.DeckHeight(local.X, local.Z);
        // En el campamento (§10.4) los pisos llegan más alto.
        bool camp = (l.Town is { } t17_ ? t17_.Holds(l.Collider.Pose, me) : default(bool?)) ?? false;
        // Montado, el viajero va arriba de la criatura: se mide desde sus patas
        // (§12.6.10). Antes, en una alta, el lomo se iba sin ellos.
        double grip = (h is null) ? 0.0 : DeckGrip.Of(local.Y - h.Value - (Game.OnCreature ? Game.CreatureSeat : 0.0), camp ? 5.5 : 3.0);
        if (grip <= 0.0)
        {
            return;
        }
        var delta = (l.Collider.Carry(me, from) - me) * grip;
        if (delta.Length2 > 1e-10 && delta.Length < 5L)
        {
            Game.Carry(delta);
        }
        _keepOnDeck(l);
    }

    /// <summary>
    /// Los pisos, escaleras y techos del campamento del lomo (§10.4), como
    /// los de una obra: se suben, tapan la cabeza y no dejan pasar la lluvia.
    /// </summary>
    public void _campFloors(global::Worldloom.Features.Colossi.Presentation.Live l)
    {
        var world = Game.FlightWorld;
        var state = Game.LocalState;
        FlightState body = state.Mounted ? state.Bird.Body : state.Rider;
        var town = (l is { } t18_ ? t18_.Town : default(ColossusTownView));
        var pose = (l is { } t19_ ? t19_.Collider.Pose : default(ColossusPose));
        if ((town is null) || (pose is null) || (!town.Holds(pose, body.Position)))
        {
            world.Floors.Remove(_campKey);
            Game.RainRoofs.Remove(_campKey);
            return;
        }
        Vector3 local()
        {
            return l.Collider.Pose.ToLocal(body.Position);
        }
        var at = local();
        double feet = at.Y - town.Town.Deck - (state.Mounted ? state.Bird.Genome.GroundOffset : Game.OnCreature ? Game.CreatureSeat : TravelerBody.FeetBelowCenter);
        if ((!state.Mounted) && (state.Rider.Mode != MotionMode.Grounded))
        {
            double? most = ColossusTown.Walkway.Headroom(at.X, at.Z, feet);
            if ((most is not null) && feet > most.Value)
            {
                Game.Carry((-body.Position.Normalized()) * (feet - most.Value));
                state.Rider.Climb = System.Math.Min(state.Rider.Climb, 0.0);
            }
        }
        double r = body.Position.Length;
        world.Floors[_campKey] = (Vector3 d) => town.FloorRadius(l.Collider.Pose, d, r, feet);
        Game.RainRoofs[_campKey] = (Vector3 d) => town.FloorRadius(l.Collider.Pose, d, r, DartDouble.Infinity);
    }

    /// <summary>
    /// La sombra del titán del cielo más cercano en las nubes (§12.4):
    /// la elipse de su cuerpo con las aletas, para el shader de nubes.
    /// </summary>
    public void _cloudShadow(Vector3 camera)
    {
        global::Worldloom.Features.Colossi.Presentation.Live best = default;
        double bestD = 4000.0;
        foreach (var l2 in _live)
        {
            if ((l2.Kind.Realm != TitanRealm.Cielo) || l2.Coasting)
            {
                continue;
            }
            double d = l2.Walker.Center.DistanceTo(camera);
            if (d < bestD)
            {
                bestD = d;
                best = l2;
            }
        }
        var l = best;
        if ((l is null) || NoCloudShadow)
        {
            CloudRenderer.TitanShadow = null;
            return;
        }
        var w = l.Walker;
        var k = l.Kind;
        var up = w.Center.Normalized();
        var c = w.Center + (up * (k.RimY * k.Scale));
        double half = k.HalfWidth;
        double @long = (k.ShellL + 70L) * k.Scale;
        CloudRenderer.TitanShadow = Vector4.Create(c.X, c.Y, c.Z, half);
        var f = w.Forward;
        CloudRenderer.TitanAxis = Vector4.Create(f.X, f.Y, f.Z, @long / half);
    }

    /// <summary>
    /// Caminando no se pasa del borde del lomo ([ColossusCollider.edge]):
    /// de un titán solo te baja el salto (§12.6.1; antes se salía caminando
    /// por el costado y caía a la nieve).
    /// </summary>
    public void _keepOnDeck(global::Worldloom.Features.Colossi.Presentation.Live l)
    {
        var s = Game.LocalState;
        if (s.Mounted || (!s.Rider.IsGrounded))
        {
            return;
        }
        var me = s.Rider.Position;
        var to = l.Collider.KeepIn(me);
        if (to is null)
        {
            return;
        }
        var delta = to - me;
        if (delta.Length < 5L)
        {
            Game.Carry(delta);
        }
    }

    /// <summary>
    /// El ave sola, posada en un lomo, va con él (§12.6.1: si no, el titán
    /// se iba y el ave quedaba flotando donde estaba; no se podía volver a
    /// montar). Si el viajero está en el lomo de [riding], también la lleva
    /// mientras vuela sobre él (hasta 150 u arriba): así se posa a su lado
    /// como en tierra firme (antes perseguía un punto que se le iba y no se
    /// posaba nunca).
    /// </summary>
    public void _carryBird(global::Worldloom.Features.Colossi.Presentation.Live riding)
    {
        var s = Game.LocalState;
        if (s.Mounted)
        {
            return;
        }
        // Su ancla (donde se posa o espera), si cae en un lomo: va con él
        // (§12.6.4). Hasta 150 u sobre él: se posa bajando.
        var anchor = s.Bird.Anchor;
        if (anchor.Length2 > 1L)
        {
            foreach (var l in _live)
            {
                var from = l.Before;
                if (l.Coasting || (from is null) || (!l.Solid))
                {
                    continue;
                }
                var m = l.Collider.DeckMotion(anchor, from, above: 150.0);
                if (m is null)
                {
                    continue;
                }
                if (m.Length2 > 1e-12 && m.Length < 5L)
                {
                    Game.CarryBirdAnchor(m);
                }
                break;
            }
        }
        var bird = s.Bird.Body.Position;
        foreach (var l in _live)
        {
            var from = l.Before;
            var pose = l.Collider.Pose;
            if (l.Coasting || (from is null) || (pose is null))
            {
                continue;
            }
            if (l.Walker.Center.DistanceTo(bird) > SolidReach * l.Kind.Scale)
            {
                continue;
            }
            var local = from.ToLocal(bird);
            double? h = l.Collider.DeckHeight(local.X, local.Z);
            if (h is null)
            {
                continue;
            }
            double over = local.Y - h.Value;
            bool near = D.Identical(l, riding) ? over < 150L && over > (-3L) : System.Math.Abs(over) <= 3L;
            if (!near)
            {
                continue;
            }
            var delta = pose.ToWorld(local) - bird;
            if (delta.Length2 > 1e-10 && delta.Length < 5L)
            {
                Game.CarryBird(delta);
            }
            return;
        }
    }

    /// <summary>Cuánto se movió en este paso el lomo bajo [p] (§12.6.4), o null.</summary>
    public Vector3 _deckMotion(Vector3 p, double above)
    {
        foreach (var l in _live)
        {
            var from = l.Before;
            if (l.Coasting || (from is null) || (!l.Solid))
            {
                continue;
            }
            var m = l.Collider.DeckMotion(p, from, above: above);
            if (m is not null)
            {
                return (m.Length < 5L) ? (Vector3)(m) : (Vector3)(null);
            }
        }
        return null;
    }

    /// <summary>Aparta al ave posada junto a la piedra de [l] (no tapa el panel).</summary>
    public void _clearStone(global::Worldloom.Features.Colossi.Presentation.Live l)
    {
        var s = Game.LocalState;
        var pose = l.Collider.Pose;
        if (s.Mounted || (pose is null))
        {
            return;
        }
        var stone = pose.ToWorld(l.Kind.Stone);
        var bird = s.Bird.Body.Position;
        var away = bird - stone;
        away.Sub(pose.Up * away.Dot(pose.Up));
        if (away.Length > 6L)
        {
            return;
        }
        Vector3 dir = (away.Length2 < 1e-6) ? -pose.Right : away.Normalized();
        // Del otro lado de la piedra que el viajero, a 8 u.
        var me = Game.LocalState.Active.Position - stone;
        Vector3 side = (me.Dot(dir) > 0L) ? -dir : dir;
        var to = stone + (side * 8.0);
        var local = pose.ToLocal(to);
        double? h = l.Collider.DeckHeight(local.X, local.Z);
        if (h is null)
        {
            return;
        }
        Game.CarryBird(pose.ToWorld(Vector3.Create(local.X, h.Value, local.Z)) - bird);
    }

    /// <summary>Rumbo (§9.2): cada 6 s mira adelante y se desvía si hace falta.</summary>
    public void _steer(global::Worldloom.Features.Colossi.Presentation.Live l)
    {
        if (_clock < l.Steer.NextCheck)
        {
            return;
        }
        var map = _map;
        var w = l.Walker;
        // Lo que va sobre su propio lomo (su obra, una fogata) no se esquiva
        // (§11.3): está a menos de su medio ancho de él.
        var d = w.Direction;
        double r = w.Route.PlanetRadius;
        double half = l.Kind.HalfWidth;
        var zones = D.Build(new DartList<ProtectedZone>(), l20_ =>
        {
            l20_.AddAll(_zones);
            foreach (var z in (Keepouts is { } t21_ ? t21_() : default(DartList<ProtectedZone>)) ?? new DartList<ProtectedZone>())
            {
                if (((z.X - d.X) * (z.X - d.X) + (z.Y - d.Y) * (z.Y - d.Y) + (z.Z - d.Z) * (z.Z - d.Z)) * r * r > half * half)
                {
                    l20_.Add(z);
                }
            }
        });
        if (zones.IsEmpty)
        {
            l.Steer.NextCheck = _clock + ColossusSteer.Every;
            return;
        }
        var @out = l.Steer.Update(_clock, w.Route, w.Distance, zones, walkable: (map is null) ? (System.Func<Vector3, bool>)(null) : (System.Func<Vector3, bool>)((Vector3 d2) => map.Standable(map.CellOf(d2.X, d2.Y, d2.Z), _gaitOf(l))));
        if (@out is not null)
        {
            _follow(l, @out);
        }
    }

    /// <summary>Temblor por cercanía (§9.5): suave, «que tiemble un poquito».</summary>
    public void _shake(double distance, double scale)
    {
        double near = ShakeNear * scale;
        double far = ShakeFar * scale;
        if (distance >= far)
        {
            return;
        }
        double k = 1L - D.Clamp((double)((distance - near) / (far - near)), 0.0, 1.0);
        double strength = ShakeMax * k * k;
        if (strength > _quake * (_quakeLeft / 0.6))
        {
            _quake = strength;
            _quakeLeft = 0.6;
            _quakeT = 0.0;
        }
    }

    /// <summary>Llamadas, crujidos, respiración y presencia (`audio.md` §13).</summary>
    void _hear(double dt, Vector3 me)
    {
        if (Voice is null) return;
        _hearing.Clear();
        foreach (var l in _live)
        {
            var c = l.Walker.Center;
            var d = c.DistanceTo(me);
            if (d > TitanNote.Reach(TitanSay.Call) * l.Kind.Scale) continue;
            var head = c + l.Walker.Heading * ((l.Kind.ShellL + 90) * l.Kind.Scale);
            _hearing.Add(new(l.Id, d, head.DistanceTo(me), Game.PanTo(head), l.Kind.Scale, (int)l.Kind.Realm.Index));
        }
        foreach (var n in _voices.Advance(dt, _hearing)) Voice(n);
        GameSounds.TitanPresence(TitanVoices.Presence(_hearing));
    }

    public void _stepQuake(double dt)
    {
        if (_quakeLeft <= 0L)
        {
            return;
        }
        _quakeT += dt;
        _quakeLeft -= dt;
        // Una oscilación que se apaga en ~0,6 s (la cámara suma y amortigua).
        double fade = System.Math.Max(0.0, _quakeLeft / 0.6);
        double a = _quake * fade * dt * 30L;
        Game.CameraKick(a * 0.4 * System.Math.Sin(_quakeT * 37L), a * System.Math.Sin(_quakeT * 53L + 1.3));
    }

    public void _reset(long seed)
    {
        if (_seed is not null)
        {
            _saveBook();
        }
        _seed = seed;
        _clearAll();
        _map = null;
        if (_worker is { } t22_) t22_.Dispose();
        _worker = null;
        _zones = new DartList<ProtectedZone>();
        _loading = false;
        _waited = 0.0;
        _clock = 0.0;
        _gotWorld = false;
        _book = TitanBook.FromJson(_authority ? (DartMap<string, object>)(_store.Load(seed)) : (DartMap<string, object>)(null));
        _bookDirty = false;
    }

    public async Task _load(PlanetConfig config, VillageWorld v)
    {
        _loading = true;
        long seed = config.Seed;
        var zones = D.Build(new DartList<ProtectedZone>(), l23_ =>
        {
            l23_.AddAll(ProtectedZones.FromAtlas(config.Atlas));
            if (v is not null)
            {
                l23_.AddAll(ProtectedZones.FromVillages(v));
            }
        });
        var viewer = Game.LocalState.Active.Position.Normalized();
        var (map, first, others) = await ColossusControllerLib._all(config, zones, viewer);
        if (_seed != seed)
        {
            return;
        }
        _map = map;
        // El isolate de los tramos se queda con su copia del mapa.
        D.Unawaited(ColossusPlanWorker.Start(map).Then((ColossusPlanWorker w) =>
        {
            if ((_seed == seed) && (_worker is null))
            {
                _worker = w;
            }
            else
            {
                w.Dispose();
            }
        }).CatchError((object _1) =>
        {
        }));
        _zones = zones;
        var plan = D.Build(new DartList<(string Id, ColossusKind Kind, ColossusRoute Route)>(), l24_ =>
        {
            if (first is not null)
            {
                l24_.Add((Id: "tortuga", Kind: ColossusKind.Tortuga, Route: first));
            }
            l24_.AddAll(others);
        });
        foreach (var it25_ in plan)
        {
            var id = it25_.Id;
            var kind = it25_.Kind;
            var planned = it25_.Route;
            // Domado: aparece donde quedó (§11.5).
            var bond = _book[id];
            var at = bond.At;
            var heading = bond.Heading;
            ColossusRoute parked = (bond.Tamed && (at is not null) && (heading is not null)) ? (ColossusRoute)(_parking(at, heading)) : (ColossusRoute)(null);
            var route = parked ?? planned;
            await _spawn(id, kind, route, seed, start: (parked is null) ? 0.0 : route.Length);
            if (_seed != seed)
            {
                return;
            }
            if ((parked is not null) && (bond.Order == TitanOrder.Ir))
            {
                var target = bond.Target;
                if (target is not null)
                {
                    D.Unawaited(_goToward(((global::Worldloom.Features.Colossi.Presentation.Live)(object)_live.Last), target));
                }
            }
        }
        // Sin colosales (ningún lugar a la vista ni corredores): no se
        // vuelve a probar hasta otro planeta.
    }

    /// <summary>El suelo para la sombra: el terreno o el agua, lo más alto.</summary>
    public double _shadowGround(Vector3 d)
    {
        return System.Math.Max(Game.FlightWorld.FloorRadius(d), _radius);
    }

    /// <summary>
    /// Pone a andar el titán [id] ([kind]) por [route] desde [start]: de
    /// tierra camina; de mar nada y de cielo vuela (§12.3).
    /// </summary>
    public async Task<global::Worldloom.Features.Colossi.Presentation.Live> _spawn(string id, ColossusKind kind, ColossusRoute route, long seed, double start = 0.0)
    {
        var mesh = await _meshes.PutIfAbsent(kind.Form, () => ColossusControllerLib._meshAsync(kind));
        if ((_seed != seed) || (_liveOf(id) is not null))
        {
            return null;
        }
        System.Func<Vector3, double> ground = Game.FlightWorld.FloorRadius;
        ColossusWalker w = (kind.Realm == TitanRealm.Tierra) ? (ColossusWalker)(new ColossusWalker(route, ground, speed: ColossusPlan.Speed * kind.Form.SpeedScale, start: start, scale: kind.Scale, dims: kind.Dims)) : (ColossusWalker)(new ColossusFloater(route, ground, flies: kind.Realm == TitanRealm.Cielo, seaRadius: _radius, waterY: kind.WaterY, speed: ColossusPlan.Speed * kind.Form.SpeedScale * ((kind.Realm == TitanRealm.Mar) ? (double)(SeaPace) : (double)(1L)), start: start, scale: kind.Scale, dims: kind.Dims, flyHeight: kind.Form.FlyHeight ?? ColossusFloater.SkyHeight));
        var view = new ColossusView(mesh, skyShadow: kind.Realm == TitanRealm.Cielo, skyFill: ((kind.Realm == TitanRealm.Cielo) && kind.Form.Generated) ? (Vector3)(Vector3.Create(0.09, 0.11, 0.14)) : (Vector3)(null));
        var live = new global::Worldloom.Features.Colossi.Presentation.Live(id, _live.Length, kind, w, view);
        // Lo sólido de encima del lomo (§12.6.2).
        live.Collider.Props = mesh.Props;
        Game.Scene.Add(view.Root);
        Game.Scene.Add(live.Stone.Root);
        _live.Add(live);
        if (kind.HasTown)
        {
            D.Unawaited(_addTown(live, seed));
        }
        return live;
    }

    /// <summary>
    /// Una ruta corta que termina en [at] mirando a [heading]: el titán
    /// domado vuelve a aparecer ahí, quieto.
    /// </summary>
    public ColossusRoute _parking(Vector3 at, Vector3 heading)
    {
        double r = Game.FlightWorld.FloorRadius(at.Normalized());
        var up = at.Normalized();
        var h = (heading - (up * heading.Dot(up)));
        h.Normalize();
        var back = (up - (h * (40L / r)));
        back.Normalize();
        return new ColossusRoute(DartList<Vector3>.Of(new Vector3[] { back, up }), r);
    }

    /// <summary>Arma el claro del lomo de [l] (§10.5) en otro hilo y lo pone.</summary>
    async Task _addYard(global::Worldloom.Features.Colossi.Presentation.Live l, long? seed)
    {
        l.YardAsked = true;
        var yard = await WorkerPool.Heavy.Run<(ColossusKind, long), ColossusYard>(a => new ColossusYard(a.Item1, a.Item2), (l.Kind, seed ?? 0));
        if ((_seed != seed) || (!_live.Contains(l))) return;
        l.Yard = new ColossusYardView(l.Kind, yard);
        l.Collider.Props = [.. l.Collider.Props, .. yard.Props];
        Game.Scene.Add(l.Yard.Root);
    }

    /// <summary>Arma el pueblo del lomo de [l] (§10) en un isolate y lo pone.</summary>
    public async Task _addTown(global::Worldloom.Features.Colossi.Presentation.Live l, long seed)
    {
        var town = ColossusTown.Of(l.Kind, seed);
        if (town is null)
        {
            return;
        }
        (DartList<MeshArraysOfMeshArrays> Lamps, DartList<MeshArraysOfMeshArrays> Solid) meshes = await ColossusControllerLib._townMeshAsync();
        if ((_seed != seed) || (!_live.Contains(l)))
        {
            return;
        }
        var view = new ColossusTownView(town, meshes, FolkRoster.Of(seed));
        Game.Scene.Add(view.Root);
        l.Town = view;
    }

    /// <summary>
    /// La gente de los pueblos del lomo y las piedras de los titanes a las
    /// que la E puede hablarle o tocar (`recursos.md` §5.1, §11.2).
    /// </summary>
    public IEnumerable<InteractOffer> InteractOffers()
    {
        var me = Game.LocalState.Active.Position;
        System.Action<Village, Villager> talk = this.Talk;
        foreach (var l in _live)
        {
            var town = l.Town;
            if ((town is not null) && (talk is not null))
            {
                foreach (var y_ in town.Offers(me, talk)) yield return y_;
            }
            var pose = l.Collider.Pose;
            if ((pose is null) || D.Identical(_riteOf, l))
            {
                continue;
            }
            var foot = pose.ToWorld(l.Kind.Stone);
            if (foot.DistanceTo(me) > TitanRite.StartReach + 2L)
            {
                continue;
            }
            bool tamed = _book[l.Id].Tamed;
            var name = $"la {l.Kind.Label}";
            yield return new InteractOffer(key: ("titan", l.Id), point: foot + (pose.Up * 1.7), radius: 0.8, reach: TitanRite.StartReach + 1.2, label: tamed ? $"E  Guiar a {name}" : $"E  Calmar a {name}", name: "Piedra del lomo", act: () =>
            {
                if (tamed)
                {
                    _togglePanel(l);
                }
                else
                {
                    _startRite(l);
                }
                return true;
            });
        }
    }

    /// <summary>Lo que se sabe de cada titán vivo, para las pistas (§11.8.1).</summary>
    public DartList<(Vector3 At, TitanRealm Realm, bool Rumored, bool Seen)> _spots()
    {
        return D.Build(new DartList<(Vector3 At, TitanRealm Realm, bool Rumored, bool Seen)>(), l26_ =>
        {
            foreach (var l in _live)
            {
                l26_.Add((At: l.Walker.Center, Realm: l.Kind.Realm, Rumored: _book[l.Id].Rumored, Seen: _book[l.Id].Seen || _book[l.Id].Tamed));
            }
        });
    }

    /// <summary>
    /// Dónde está cada titán vivo ahora (centro del cuerpo) y si es del
    /// cielo (`trailer.md` §2–§3).
    /// </summary>
    public DartList<(Vector3 At, bool Sky)> TitanCenters
    {
        get => D.Build(new DartList<(Vector3 At, bool Sky)>(), l27_ =>
        {
            foreach (var l in _live)
            {
                l27_.Add((At: l.Walker.Center.Clone(), Sky: l.Kind.Realm == TitanRealm.Cielo));
            }
        });
    }

    /// <summary>Los titanes vivos, para las tomas (`trailer.md` §6.2).</summary>
    public DartList<(ColossusKind Kind, ColossusWalker Walker)> Titans
    {
        get => D.Build(new DartList<(ColossusKind Kind, ColossusWalker Walker)>(), l28_ =>
        {
            foreach (var l in _live)
            {
                l28_.Add((Kind: l.Kind, Walker: l.Walker));
            }
        });
    }

    /// <summary>
    /// Para las tomas: el viajero de pie en (x, z) del lomo de [w], mirando
    /// adelante. false si el lomo todavía no tiene pose.
    /// </summary>
    public bool StandOnDeck(ColossusWalker w, double x, double z)
    {
        foreach (var l in _live)
        {
            if (!D.Identical(l.Walker, w))
            {
                continue;
            }
            w.Update(0.0);
            l.Collider.Update(w);
            return _putOnDeck(l, x: x, z: z);
        }
        return false;
    }

    /// <summary>
    /// Los titanes de la brújula (§11.8, §11.8.1; ids negativos, propios):
    /// los de tierra a ≤ 3 km, los de mar y cielo a ≤ 9 km y, de cada
    /// reino, el más cercano visto o rumoreado a cualquier distancia.
    /// </summary>
    public DartList<(Vector3 At, long Id, string Name)> RadarBlips()
    {
        var me = Game.LocalState.Active.Position;
        var spots = _spots();
        return D.Build(new DartList<(Vector3 At, long Id, string Name)>(), l29_ =>
        {
            foreach (long i in TitanHints.Marked(spots, me))
            {
                l29_.Add((At: _live[i].Walker.Center.Clone(), Id: (-100) - _live[i].Index, Name: (spots[i].Seen || (!spots[i].Rumored)) ? _live[i].Kind.Label : $"{_live[i].Kind.Label} (rumor)"));
            }
        });
    }

    /// <summary>
    /// Rumores en las aldeas (§11.8.1): cerca de una, el más cercano no
    /// visto de cada reino queda rumoreado: aparece en la brújula, sin aviso
    /// (`ui.md` §14).
    /// </summary>
    public void _hearRumors(Vector3 me)
    {
        if (_clock < _rumorAt)
        {
            return;
        }
        _rumorAt = _clock + 2L;
        var world = Villages();
        if ((world is null) || world.Near(me, TitanHints.VillageReach, _radius).IsEmpty)
        {
            return;
        }
        var spots = _spots();
        var heard = TitanHints.Rumors(spots, me);
        if (heard.IsEmpty)
        {
            return;
        }
        foreach (long i in heard)
        {
            _book[_live[i].Id].Rumored = true;
        }
        _bookDirty = true;
    }

    /// <summary>
    /// F11 en `--prueba` (§11.8, §12.6): recorre los titanes por reino (el
    /// más cercano de tierra, de cielo, de mar, y después los siguientes).
    /// Montado deja al viajero en el aire a ~60 u del costado del titán, a
    /// la altura de su lomo y mirándolo; a pie, en su plaza junto a la
    /// piedra. Cada F11 pasa al siguiente sin repetir ([_nextJump]). false si no
    /// es `--prueba`.
    /// </summary>
    public bool TestJump(bool dev = false)
    {
        if ((!TestMode.On) && (!dev))
        {
            return false;
        }
        if (_live.IsEmpty)
        {
            if (Say is { } t31_) t31_("Los titanes todavía no caminan");
            return true;
        }
        var s = Game.LocalState;
        var me = s.Active.Position;
        var l = _nextJump(me);
        var w = l.Walker;
        var k = l.Kind;
        // Si avanzaba barato, que acomode el cuerpo y el choque ya.
        if (l.Coasting)
        {
            w.Update(0.0);
            l.Collider.Update(w);
            l.Coasting = false;
        }
        // La plaza (el suelo del cuerpo está a la altura de la cadera abajo).
        double lift = (k.PlazaY - k.Dims.HipHeight) * k.Scale;
        var plaza = w.Center + (w.Up * lift);
        if (s.Mounted)
        {
            double side = k.HalfWidth + 60L;
            var air = plaza + (w.Right * side) + (w.Up * 30.0);
            Game.Carry(air - s.Active.Position);
            var body = s.Active;
            var toward = w.Center - air;
            var look = (toward - (body.Up * toward.Dot(body.Up)));
            look.Normalize();
            var f = body.Forward - (body.Up * body.Forward.Dot(body.Up));
            double ang = System.Math.Atan2(f.Cross(look).Dot(body.Up), f.Dot(look));
            // El signo del giro de `turnBy`, comprobado con el mismo cuaternión.
            var t = Quaternion.AxisAngle(body.Up, ang).Rotated(f.Normalized());
            Game.TurnBy((t.Dot(look) > 0.99) ? ang : -ang);
        }
        else if (k.Realm == TitanRealm.Tierra)
        {
            // A pie, el de tierra: en un claro a ~60 u de su costado, mirándolo
            // (pedido 2026-12-08: no en un bosque cerrado ni bajo el cuerpo).
            var spot = _clearing(w, k.HalfWidth + 60L);
            _jumpSpot = (spot, w.Center.Clone());
            Game.Respawn();
            _jumpSpot = null;
        }
        else
        {
            // A pie, el de mar o de cielo: en su plaza junto a la piedra (de
            // otro modo no se llega a pie).
            var stone = plaza + (w.Forward * (k.Stone.Z));
            var spot = stone + (w.Right * 3.0) + (w.Up * 1.5);
            _jumpSpot = (spot, stone);
            Game.Respawn();
            _jumpSpot = null;
            // El aparecer va al suelo: de ahí, al lomo (con el ave, lejos de la
            // piedra).
            var delta = spot - Game.LocalState.Active.Position;
            Game.Carry(delta);
            Game.CarryBird(delta);
            _solid(l, true);
            _clearStone(l);
        }
        string realm = ((string)(k.Realm switch
        {
            var c32_ when c32_ == TitanRealm.Tierra => "tierra",
            var c33_ when c33_ == TitanRealm.Mar => "mar",
            var c34_ when c34_ == TitanRealm.Cielo => "cielo",
        }));
        if (Say is { } t35_) t35_($"Prueba ({realm}): junto a la {k.Label} · F11 el siguiente");
        return true;
    }

    /// <summary>
    /// El lugar más despejado a [reach] u del centro de [w], alrededor de
    /// él (12 rumbos, empezando por su derecha): sin copas de árboles, ni
    /// agua, ni bajo el cuerpo.
    /// </summary>
    public Vector3 _clearing(ColossusWalker w, double reach)
    {
        var world = Game.FlightWorld;
        double sea = world.SeaRadius;
        var up = w.Direction;
        Vector3 best = default;
        double bestScore = DartDouble.Infinity;
        for (long i = 0; i < 12; i++)
        {
            double a = (i * System.Math.PI) / 6L;
            var side = (w.Right * System.Math.Cos(a)) + (w.Heading * System.Math.Sin(a));
            var dir = (up + (side * (reach / _radius)));
            dir.Normalize();
            double ground = world.FloorRadius(dir);
            double height = ground - sea;
            var p = dir * ground;
            double cover = (height <= 1L) ? 2.0 : SceneryPlacementLib.CanopyCover(p, world.Sampler.Sample(dir.X, dir.Y, dir.Z).Biome, height).Cover;
            // A igual cobertura, el de la derecha (el primero).
            double score = cover + i * 0.001;
            if (score < bestScore)
            {
                bestScore = score;
                best = p;
            }
        }
        return best ?? w.Center.Clone();
    }

    /// <summary>
    /// El próximo de F11 (§12.6): rota tierra → cielo → mar; en cada
    /// reino, el más cercano a [me] que todavía no se visitó. Nunca vuelve a
    /// uno ya visitado hasta pasar por todos (prueba 2026-12-08: volvía a la
    /// Manta y no llegaba a ninguno de mar).
    /// </summary>
    public global::Worldloom.Features.Colossi.Presentation.Live _nextJump(Vector3 me)
    {
        var order = DartList<TitanRealm>.Unmodifiable(new TitanRealm[] { TitanRealm.Tierra, TitanRealm.Cielo, TitanRealm.Mar });
        if (_live.Every((global::Worldloom.Features.Colossi.Presentation.Live l) => _jumped.Contains(l.Id)))
        {
            _jumped.Clear();
        }
        for (long k = 0; k < order.Length; k++)
        {
            var realm = order[D.Mod((_jumpRealm + k), order.Length)];
            global::Worldloom.Features.Colossi.Presentation.Live best = default;
            foreach (var l in _live)
            {
                if ((l.Kind.Realm != realm) || _jumped.Contains(l.Id))
                {
                    continue;
                }
                if ((best is null) || l.Walker.Center.DistanceTo(me) < best.Walker.Center.DistanceTo(me))
                {
                    best = l;
                }
            }
            if (best is not null)
            {
                _jumpRealm = D.Mod((_jumpRealm + k + 1), order.Length);
                _jumped.Add(best.Id);
                return best;
            }
        }
        return ((global::Worldloom.Features.Colossi.Presentation.Live)(object)_live.First);
    }

    public void _runDeckProbe()
    {
        if ((!DeckProbe) || _deckProbeStarted)
        {
            return;
        }
        _deckProbeStarted = true;
        if (Say is { } t36_) t36_("Prueba del lomo: corriendo…");
        var forms = TitanForms.Active;
        WorkerPool.Heavy.Run<DartMap<ColossusKind, TitanForm>, string>((a0) => ColossusControllerLib._deckProbeJob(a0), forms).Then((string text) =>
        {
            var dir = PhotoDir ?? DartDirectory.Current.Path;
            new DartFile($"{dir}{DartPlatform.PathSeparator}prueba_lomo.txt").WriteAsStringSync(text);
            if (Say is { } t37_) t37_($"Prueba del lomo: {((string)(object)DartString.Split(text, "\n").First)}");
        });
    }

    /// <summary>
    /// Mayús+F11 en `--prueba` (§12.6.2): a pie en el centro del lomo del
    /// titán más cercano, de cualquier reino. false si no es `--prueba`.
    /// </summary>
    public bool TestDeck()
    {
        if (!TestMode.On)
        {
            return false;
        }
        if (_live.IsEmpty)
        {
            if (Say is { } t38_) t38_("Los titanes todavía no caminan");
            return true;
        }
        var s = Game.LocalState;
        if (s.Mounted)
        {
            if (Say is { } t39_) t39_("Shift+F11 es a pie: baja del ave primero");
            return true;
        }
        var me = s.Active.Position;
        global::Worldloom.Features.Colossi.Presentation.Live l = default;
        foreach (var c in _live)
        {
            if ((l is null) || c.Walker.Center.DistanceTo(me) < l.Walker.Center.DistanceTo(me))
            {
                l = c;
            }
        }
        var live = l;
        if (!_putOnDeck(live))
        {
            return true;
        }
        if (Say is { } t40_) t40_($"Prueba: en el centro del lomo de la {live.Kind.Label}");
        return true;
    }

    /// <summary>
    /// Pone al viajero a pie en el centro del lomo de [live] (false si el
    /// lomo todavía no tiene pose).
    /// </summary>
    public bool _putOnDeck(global::Worldloom.Features.Colossi.Presentation.Live live, double x = 0.0, double z = 0.0)
    {
        var w = live.Walker;
        if (live.Coasting)
        {
            w.Update(0.0);
            live.Collider.Update(w);
            live.Coasting = false;
        }
        var col = live.Collider;
        var pose = col.Pose;
        double? h = col.DeckHeight(x, z);
        if ((pose is null) || (h is null))
        {
            return false;
        }
        var spot = pose.ToWorld(Vector3.Create(x, h.Value + 0.15, z));
        _jumpSpot = (spot, spot + (pose.Forward * 10.0));
        Game.Respawn();
        _jumpSpot = null;
        var delta = spot - Game.LocalState.Active.Position;
        Game.Carry(delta);
        Game.CarryBird(delta);
        _solid(live, true);
        _clearStone(live);
        return true;
    }

    public void _jitterTick()
    {
        if (!_jitterHooked)
        {
            // Se mide al final del cuadro: lo que se dibuja (viajero, cámara y
            // lomo) ya está puesto.
            _jitterHooked = true;
            System.Action<double> previous = Game.OnBuildFrame;
            Game.OnBuildFrame = (double dt) =>
            {
                if (previous is { } t41_) t41_(dt);
                _jitterSample();
            };
        }
        if (_jitterStage < 0)
        {
            if (_clock < 25L)
            {
                return;
            }
            _jitterStage = 0L;
            _jitterStart();
            return;
        }
        if (_jitterStage >= _jitterKinds.Length)
        {
            return;
        }
        if (_clock - _jitterAt <= 10L)
        {
            return;
        }
        _jitterReport();
        _jitterStage++;
        if (_jitterStage < _jitterKinds.Length)
        {
            _jitterStart();
            return;
        }
        var text = _jitterLines.Join("\n");
        try
        {
            new DartFile(($"{DartDirectory.Current.Path}{DartPlatform.PathSeparator}" + "prueba_temblor.txt")).WriteAsStringSync($"{text}\n");
        }
        catch (DartFileSystemException)
        {
        }
        if (Say is { } t42_) t42_("Prueba del temblor: lista");
    }

    public void _jitterStart()
    {
        _jitterAt = _clock;
        _jitterRider.Clear();
        _jitterEye.Clear();
        _jitterOrigin.Clear();
        var kind = _jitterKinds[_jitterStage];
        _jitterOf = null;
        foreach (var l2 in _live)
        {
            if (l2.Kind == kind)
            {
                _jitterOf = l2;
                break;
            }
        }
        var l = _jitterOf;
        if ((l is null) || (!_putOnDeck(l)))
        {
            _jitterOf = null;
        }
    }

    public void _jitterSample()
    {
        var l = _jitterOf;
        if ((l is null) || _jitterStage < 0)
        {
            return;
        }
        double t = _clock - _jitterAt;
        // 4 s para asentarse, 6 s de medición.
        if (t < 4L || t > 10L)
        {
            return;
        }
        var pose = l.Collider.Pose;
        if (pose is null)
        {
            return;
        }
        _jitterRider.Add(pose.ToLocal(Game.RiderDrawBase));
        _jitterEye.Add(pose.ToLocal(Game.CameraPosition));
        _jitterOrigin.Add(pose.Origin.Clone());
    }

    public void _jitterReport()
    {
        var name = _jitterKinds[_jitterStage].EnumName;
        if ((_jitterOf is null) || _jitterRider.Length < 10)
        {
            _jitterLines.Add($"{name}: sin datos");
            return;
        }
        // Paso de un cuadro al siguiente (mm) y su segunda diferencia (el
        // temblor: un movimiento parejo no la sube).
        DartList<double> steps(DartList<Vector3> p)
        {
            return D.Build(new DartList<double>(), l43_ =>
            {
                for (long i = 1; i < p.Length; i++)
                {
                    l43_.Add(p[i].DistanceTo(p[i - 1]) * 1000L);
                }
            });
        }
        DartList<double> jerk(DartList<Vector3> p)
        {
            return D.Build(new DartList<double>(), l44_ =>
            {
                for (long i = 2; i < p.Length; i++)
                {
                    l44_.Add((p[i] - (p[i - 1] * 2.0) + p[i - 2]).Length * 1000L);
                }
            });
        }
        string stats(DartList<double> v)
        {
            var s = D.Build(new DartList<double>(), l45_ =>
            {
                l45_.AddAll(v);
            });
            s.Sort();
            double mean = s.Reduce((double a, double b) => a + b) / s.Length;
            double p95 = s[D.Clamp(D.Floor((s.Length * 0.95)), 0L, s.Length - 1)];
            return ($"media {D.ToStringAsFixed(mean, 2L)} · p95 " + $"{D.ToStringAsFixed(p95, 2L)} · máx {D.ToStringAsFixed(D.R(s.Last), 2L)} mm");
        }
        var r = _jitterRider;
        var e = _jitterEye;
        var o = _jitterOrigin;
        double drift = ((Vector3)(object)r.Last).DistanceTo(((Vector3)(object)r.First)) * 1000L;
        double speed = ((Vector3)(object)o.Last).DistanceTo(((Vector3)(object)o.First)) / 6L;
        var o46_ = _jitterLines;
        o46_.Add(($"{name} ({r.Length} cuadros, el lomo anda a " + $"{D.ToStringAsFixed(speed, 2L)} u/s):"));
        o46_.Add($"  viajero/lomo, paso por cuadro: {stats(steps(r))}");
        o46_.Add($"  viajero/lomo, temblor (2.ª dif.): {stats(jerk(r))}");
        o46_.Add($"  viajero/lomo, deriva en 6 s: {D.ToStringAsFixed(drift, 1L)} mm");
        o46_.Add($"  cámara/lomo, paso por cuadro: {stats(steps(e))}");
        o46_.Add($"  cámara/lomo, temblor (2.ª dif.): {stats(jerk(e))}");
    }

    /// <summary>Las vistas: nombre, especie y qué hacer.</summary>
    public static DartList<(string, ColossusKind, string)> _photos
    {
        get => CampPhotos ? _campPhotos : FootPhotos ? _footPhotos : SunPhotos ? _sunPhotos : PlanetPhotos ? _planetPhotos() : _classicPhotos;
    }

    public static DartList<(string, ColossusKind, string)> _planetPhotos()
    {
        return (_planetList ??= CrossPhoto ? DartList<(string, ColossusKind, string)>.Of(new (string, ColossusKind, string)[]
        {
            ("cruza_aldea", ColossusKind.Tortuga, "aldea"),
            ("cruza_lejos", ColossusKind.Tortuga, "lejos2"),
            ("cruza_entero", ColossusKind.Tortuga, "entero"),
            ("cruza_perfil", ColossusKind.Tortuga, "perfil"),
            ("cruza_borde", ColossusKind.Tortuga, "borde"),
        }) : D.Build(new DartList<(string, ColossusKind, string)>(), l47_ =>
        {
            foreach (var r in TitanRealm.Values)
            {
                foreach (var k in ColossusKind.Of(r))
                {
                    l47_.AddAll(DartList<(string, ColossusKind, string)>.Of(new (string, ColossusKind, string)[]
                    {
                        ($"{k.EnumName}_lejos", k, "lejos2"),
                        ($"{k.EnumName}_entero", k, "entero"),
                        ($"{k.EnumName}_perfil", k, "perfil"),
                    }));
                }
            }
        }));
    }

    public void _photoTick(double dt)
    {
        if (!_timingsOn)
        {
            _timingsOn = true;
            SchedulerBinding.Instance.AddTimingsCallback(_onTimings);
        }
        if (!_photoHooked)
        {
            // La cámara libre se pone después de la construcción (que la apaga
            // cada cuadro).
            _photoHooked = true;
            System.Action<double> previous = Game.OnBuildFrame;
            Game.OnBuildFrame = (double dt2) =>
            {
                if (previous is { } t48_) t48_(dt2);
                _photoCamera();
            };
        }
        // Espera a que el mundo cargue alrededor.
        if (_photo < 0)
        {
            if (_clock < 25L)
            {
                return;
            }
            if (CrossPhoto && (!_crossReady))
            {
                _crossReady = _crossSetup();
                return;
            }
            _photo = 0L;
            _photoStart();
            return;
        }
        if (_photo >= _photos.Length)
        {
            return;
        }
        double t = _clock - _photoAt;
        if (t > 2L && t <= 5L)
        {
            _photoMs ??= new DartList<(double, double)>();
        }
        // La sombra pasando (§12.3): 9 cuadros, uno cada 0,5 s, cámara fija.
        if (_photoWhat == "paso")
        {
            long i = D.Floor(((t - 5L) / 0.5));
            if (i >= 0 && i < 9 && (i != _pasoShot))
            {
                if (i == 0)
                {
                    _photoLog(_photos[_photo].Item1);
                }
                _pasoShot = i;
                _photoWrite($"{_photos[_photo].Item1}_{i}");
            }
            if (t <= 10L)
            {
                return;
            }
            _photoShot = true;
        }
        if ((!_photoShot) && t > 5L)
        {
            _photoShot = true;
            _photoLog(_photos[_photo].Item1);
            var pl = _photoOf;
            if (PlanetPhotos && (pl is not null))
            {
                var c = pl.Walker.Center;
                _photoNote(($"  {pl.Id}: a {D.ToStringAsFixed(c.DistanceTo(Game.LocalState.Active.Position), 0L)} u del viajero, " + $"centro {D.ToStringAsFixed((c.Length - _radius), 0L)} u sobre el mar, " + $"coasting {D.S(pl.Coasting)}, visible {D.S(pl.View.Root.Visible)}, " + $"aldea {D.S((pl.Town is null) ? (object)("no") : (object)(pl.Town.DrawCost))}"));
            }
            if (SunPhotos && (pl is not null))
            {
                var c = pl.Walker.Center;
                double e = Game.SunDirection.Dot(c.Normalized());
                _photoNote(($"  sol a {D.ToStringAsFixed(((System.Math.Asin(D.Clamp((double)e, -1.0, 1.0)) * 180L) / System.Math.PI), 0L)}° " + $"sobre el titán, centro {D.ToStringAsFixed((c.Length - _shadowGround(c.Normalized())), 0L)} u " + $"sobre el suelo, sombra en cámara {D.ToStringAsFixed(Game.TitanShade, 2L)}"));
                var (sc, sr, ss) = pl.View.ShadowNow ?? (Vector3.Create(0.0, 1.0, 0.0), 0.0, 0.0);
                var eye = Game.CameraPosition;
                _photoNote(($"  mancha: radio {D.ToStringAsFixed(sr, 0L)} u, fuerza {D.ToStringAsFixed(ss, 2L)}, " + $"a {D.ToStringAsFixed((sc * _shadowGround(sc)).DistanceTo(eye), 0L)} u de la cámara, " + $"viajero a {D.ToStringAsFixed((sc * _shadowGround(sc)).DistanceTo(Game.LocalState.Active.Position), 0L)} u"));
            }
            _photoWrite(_photos[_photo].Item1);
        }
        else if (t > (FootPhotos ? 5.5 : 7))
        {
            _photo++;
            if (_photo >= _photos.Length)
            {
                Game.FollowOverride(null, null, 0.0);
                _photoWrite("fin");
                return;
            }
            _photoStart();
        }
    }

    public void _onTimings(DartList<FrameTiming> list)
    {
        var ms = _photoMs;
        if (ms is null)
        {
            return;
        }
        foreach (var f in list)
        {
            ms.Add(((double)f.RasterDuration.InMicroseconds / 1000, (double)f.BuildDuration.InMicroseconds / 1000));
        }
    }

    public void _photoLog(string name)
    {
        var ms = _photoMs;
        _photoMs = null;
        var dir = PhotoDir;
        if ((ms is null) || ms.IsEmpty || (dir is null))
        {
            return;
        }
        var raster = ms.Map(((double, double) m) => m.Item1).ToList();
        raster.Sort();
        double build = ms.Map(((double, double) m) => m.Item2).Reduce((double a, double b) => a + b) / ms.Length;
        double avg = raster.Reduce((double a, double b) => a + b) / raster.Length;
        double p95 = raster[D.Clamp(D.Floor((raster.Length * 0.95)), 0L, raster.Length - 1)];
        try
        {
            new DartFile($"{dir}{DartPlatform.PathSeparator}medidas.txt").WriteAsStringSync(($"{name} · raster {D.ToStringAsFixed(avg, 2L)} ms (p95 " + $"{D.ToStringAsFixed(p95, 2L)}) · armado {D.ToStringAsFixed(build, 2L)} ms · " + $"{ms.Length} cuadros\n"), mode: DartFileMode.Append);
        }
        catch (DartFileSystemException)
        {
        }
    }

    /// <summary>
    /// Doma la tortuga, le busca un cruce de mar a otro continente y la
    /// pone a mitad del tramo de agua honda más largo. False: aún no.
    /// </summary>
    public bool _crossSetup()
    {
        var map = _map;
        long? seed = _seed;
        global::Worldloom.Features.Colossi.Presentation.Live l = default;
        foreach (var x in _live)
        {
            if (x.Kind == ColossusKind.Tortuga)
            {
                l = x;
            }
        }
        var g = (l is { } t49_ ? t49_.SwimGait : default(ColossusGait));
        if ((map is null) || (seed is null) || (l is null) || (g is null))
        {
            return false;
        }
        var from = l.Walker.Direction;
        long here = (long)map.Continents[map.CellOf(from.X, from.Y, from.Z)];
        var targets = D.Build(new DartList<Vector3>(), l50_ =>
        {
            foreach (var c in map.Corridors.Values)
            {
                if (c.Continent != here)
                {
                    l50_.Add(map.Direction((long)c.Cells[D.DivInt(c.Cells.Length, 2)]));
                }
            }
        });
        targets.Sort((Vector3 a, Vector3 b) => D.Compare(b.Dot(from), a.Dot(from)));
        // La ruta con el tramo de agua honda más largo (de las 8 más cerca).
        (ColossusRoute, double, double, Vector3)? pick = default;
        foreach (var t in targets.Take(8L))
        {
            var r = ColossusPlan.Toward(map, from, t, seed.Value, g);
            if (r is null)
            {
                continue;
            }
            // El tramo de agua honda más largo.
            (double, double) best = (0.0, 0.0);
            double run = -1.0;
            for (double s = 0.0; s <= r.Length; s += 40L)
            {
                var p = r.At(s);
                bool deep = (long)map.Kinds[map.CellOf(p.X, p.Y, p.Z)] == CellKind.Deep.Index;
                if (deep && run < 0L)
                {
                    run = s;
                }
                if (((!deep) || s + 40L > r.Length) && run >= 0L)
                {
                    if (s - run > best.Item2 - best.Item1)
                    {
                        best = (run, s);
                    }
                    run = -1.0;
                }
            }
            if ((pick is null) || best.Item2 - best.Item1 > pick.Value.Item3 - pick.Value.Item2)
            {
                pick = (r, best.Item1, best.Item2, t);
            }
        }
        if (pick is not null)
        {
            var (r, a, b, t) = pick.Value;
            (double, double) best = (a, b);
            double mid = (best.Item1 + best.Item2) / 2L;
            var rest = new ColossusRoute(D.Build(new DartList<Vector3>(), l51_ =>
            {
                l51_.Add(r.At(mid));
                for (long k = 0; k < r.Points.Length; k++)
                {
                    if (r.Lengths[k] > mid + 1L)
                    {
                        l51_.Add(r.Points[k]);
                    }
                }
            }), r.PlanetRadius);
            var o52_ = _book[l.Id];
            o52_.Tamed = true;
            o52_.Order = TitanOrder.Ir;
            o52_.Target = t.Clone();
            o52_.Paused = false;
            l.Walker.Place(rest);
            l.RouteId++;
            _photoNote(($"cruce: ruta {D.ToStringAsFixed((r.Length / 1000L), 1L)} km, agua honda " + $"{D.ToStringAsFixed(((best.Item2 - best.Item1) / 1000L), 1L)} km; puesta a la " + "mitad"));
            return true;
        }
        _photoNote("cruce: sin ruta con mar hondo");
        return true;
    }

    /// <summary>Si de [eye] a [at] no hay terreno en medio.</summary>
    public bool _clearSight(Vector3 eye, Vector3 at)
    {
        for (long i = 1; i < 24; i++)
        {
            var p = eye + ((at - eye) * ((double)i / 24));
            double floor = Game.FlightWorld.FloorRadius(p.Normalized());
            if (p.Length < floor + 4L)
            {
                return false;
            }
        }
        return true;
    }

    public void _photoNote(string text)
    {
        var dir = PhotoDir;
        if (dir is null)
        {
            return;
        }
        try
        {
            new DartFile($"{dir}{DartPlatform.PathSeparator}medidas.txt").WriteAsStringSync($"{text}\n", mode: DartFileMode.Append);
        }
        catch (DartFileSystemException)
        {
        }
    }

    public void _photoWrite(string text)
    {
        if (CampPhotos && (text != "fin"))
        {
            TrailerCapture.Grab(name: text);
        }
        var dir = PhotoDir;
        if (dir is null)
        {
            return;
        }
        try
        {
            new DartFile($"{dir}{DartPlatform.PathSeparator}estado.txt").WriteAsStringSync(text);
        }
        catch (DartFileSystemException)
        {
        }
    }

    public void _photoStart()
    {
        _photoAt = _clock;
        _photoShot = false;
        _pasoShot = -1L;
        _pasoEye = null;
        var (_, kind, what) = _photos[_photo];
        _photoWhat = what;
        _photoEyes.Clear();
        _photoOf = null;
        foreach (var l2 in _live)
        {
            bool dry = false;
            if (FootPhotos)
            {
                var spot2 = TitanSunShadow.GroundPoint(l2.Walker.Center, Game.SunDirection, _shadowGround);
                dry = l2.Kind.Realm != TitanRealm.Cielo;
                if (_photo == 0) _photoNote($"  {l2.Id} {l2.Kind.EnumName} {l2.Kind.Realm}: suelo de su sombra a {Game.FlightWorld.FloorRadius(spot2) - _radius:0.0} u del mar");
            }
            if (FootPhotos ? dry : l2.Kind == kind)
            {
                _photoOf = l2;
                break;
            }
        }
        var l = _photoOf;
        if (l is null)
        {
            _photoNote(($"sin titán vivo de {kind.EnumName}; vivos: " + $"{D.Build(new DartList<string>(), l53_ =>
            {
                foreach (var x in _live)
                {
                    l53_.Add(x.Id);
                }
            }).Join(", ")}"));
            return;
        }
        var w = l.Walker;
        var k = l.Kind;
        if (l.Coasting)
        {
            w.Update(0.0);
            l.Collider.Update(w);
            l.Coasting = false;
        }
        // Las del planeta: el viajero en su lomo (lo que está a > 3800 u de
        // él no se dibuja), la cámara afuera (§7).
        if ((what == "lomo") || (what == "borde") || (what == "atras") || (what == "lado") || (what == "aldea") || DartString.StartsWith(what, "camp") || (what == "lejos2"))
        {
            var pose = l.Collider.Pose;
            // Lomo: junto a la piedra mirando adelante; borde: al 85 % del
            // ancho, mirando afuera.
            bool camp = DartString.StartsWith(what, "camp");
            double x = (what == "borde") ? k.ShellW * 0.8 * k.Scale : camp ? 1.5 : 4.0;
            double z = (what == "borde") ? 0.0 : camp ? -4.2 : k.Stone.Z;
            double h = l.Collider.DeckHeight(x, z) ?? (k.PlazaY * k.Scale);
            var spot = pose.ToWorld(Vector3.Create(x, h + 0.2, z));
            Vector3 look = ((Vector3)(what switch
            {
                "borde" => pose.ToWorld(Vector3.Create(x + 50L, h, z)),
                "atras" => pose.ToWorld(Vector3.Create(x, h, z - 60L)),
                "lado" => pose.ToWorld(Vector3.Create(x + 60L, h, z)),
                _ => pose.ToWorld(Vector3.Create(x, h, z + 60L)),
            }));
            _jumpSpot = (spot, look);
            Game.Respawn();
            _jumpSpot = null;
            var delta = spot - Game.LocalState.Active.Position;
            Game.Carry(delta);
            Game.CarryBird(delta + (pose.Right * (-8.0)));
            _solid(l, true);
            // De día donde está el titán (las del planeta, §7).
            if (PlanetPhotos || CampPhotos)
            {
                Game.SetHour(10.5);
            }
        }
        // Media mañana: el sol a media altura, detrás del titán (§12.7). El
        // viajero va a pie a su sombra: lo lejano del viajero es la malla
        // lejana del suelo, que no dibuja la sombra del titán.
        if (SunPhotos || FootPhotos)
        {
            var c = w.Center;
            var under = c.Normalized();
            _jumpSpot = (under * _shadowGround(under), c.Clone());
            Game.Respawn();
            _jumpSpot = null;
            Game.SetHour(9.5);
            var ground = TitanSunShadow.GroundPoint(c, Game.SunDirection, _shadowGround);
            _jumpSpot = (ground * _shadowGround(ground), c.Clone());
            Game.Respawn();
            _jumpSpot = null;
            Game.SetHour(9.5);
        }
    }

    /// <summary>
    /// La cámara libre de las vistas de afuera (cada cuadro: el titán
    /// se mueve un poco con el vaivén).
    /// </summary>
    public void _photoCamera()
    {
        var l = _photoOf;
        if ((l is null) || _photo < 0 || _photo >= _photos.Length)
        {
            return;
        }
        var w = l.Walker;
        var c = w.Center;
        var up = w.Direction;
        switch (_photoWhat)
        {
            case var c55_ when ((c55_ == "lejos2" || c55_ == "entero") || c55_ == "perfil"):
                // De lejos (720 u); entero (de tres cuartos, todo el titán en
                // cuadro, a ~1,8 alturas o más si es largo); de perfil, a la misma
                // distancia para todos (la hoja compara siluetas a escala).
                var k = l.Kind;
                var f = k.Form;
                var d = k.Dims;
                double h = k.Height;
                double @long = (k.ShellL * 2L + d.Neck + d.Head + d.Tail) * k.Scale;
                double span = ((f.Archetype == TitanArchetype.SkyRay) && f.Generated) ? k.ShellW * 2.15 * 2L * k.Scale : ((f.Archetype == TitanArchetype.IslandCrab) && f.Generated) ? (k.ShellW * k.Plaza * 1.8 + 110L) * 2L * k.Scale : k.ShellW * 2L * k.Scale;
                double extent = System.Math.Max(@long, span);
                // Los de mar: lo que asoma es bajo; más cerca.
                double dist0 = (k.Realm == TitanRealm.Mar) ? 0.55 * extent : System.Math.Max(1.6 * h, 0.62 * extent);
                var mid = c + (up * (h * 0.4));
                // Los de mar: se mira lo que asoma del agua.
                Vector3 aim = (k.Realm == TitanRealm.Mar) ? (up * (_radius + 25L)) + (c - (up * c.Dot(up))) : mid;
                // El rumbo pedido y, si el terreno tapa, otros alrededor (fija
                // por vista: no salta cuadro a cuadro).
                var eye = (_photoEyes[_photoWhat] ??= ((System.Func<Vector3>)(() =>
                {
                    var (dist, lift, angles) = (((double, double, DartList<double>))(_photoWhat switch
                    {
                        "lejos2" => (900.0, h * 0.7, DartList<double>.Of(new double[] { 0.3, 1.0, -0.4, 2.2, 3.4, 4.4 })),
                        "entero" => (dist0, h * 0.3, DartList<double>.Of(new double[] { 0.72, 2.4, -0.72, 3.9, 1.57 })),
                        _ => (560.0, 20.0, DartList<double>.Of(new double[] { 0.0, System.Math.PI })),
                    }));
                    foreach (double extra in DartList<double>.Of(new double[] { 0.0, 80.0, 200.0 }))
                    {
                        foreach (double a2 in angles)
                        {
                            var side2 = (w.Right * System.Math.Cos(a2)) + (w.Forward * System.Math.Sin(a2));
                            var e2 = aim + (side2 * dist) + (up * (lift + extra));
                            var g8 = e2.Normalized();
                            double floor3 = System.Math.Max(Game.FlightWorld.FloorRadius(g8), _radius);
                            if (e2.Length < floor3 + 15L)
                            {
                                e2 = g8 * (floor3 + 15L);
                            }
                            if (_clearSight(e2, aim))
                            {
                                return e2;
                            }
                        }
                    }
                    // Todo tapado: desde arriba, mirando hacia abajo.
                    var side = (w.Right * System.Math.Cos(D.R(angles.First))) + (w.Forward * System.Math.Sin(D.R(angles.First)));
                    return aim + (side * (dist * 0.7)) + (up * (dist * 0.7 + lift));
                }))());
                Game.FollowOverride(eye, D.Also((aim - eye), o57_ => { o57_.Normalize(); }), 1.0);
                break;
            case var c58_ when (((c58_ == "camp0" || c58_ == "camp1") || c58_ == "camp2") || c58_ == "camp3"):
                var pose = l.Collider.Pose;
                if (pose is null)
                {
                    return;
                }
                double y = (l.Town is { } t59_ ? ((double?)t59_.Town.Deck) : default(double?)) ?? (l.Kind.PlazaY * l.Kind.Scale);
                var (e, a) = (((Vector3, Vector3))(_photoWhat switch
                {
                    "camp0" => (Vector3.Create(-3.6, 2.4, -4.8), Vector3.Create(0.3, 1.3, 0.0)),
                    "camp1" => (Vector3.Create(5.2, 2.2, -4.4), Vector3.Create(0.8, 1.5, 0.0)),
                    "camp2" => (Vector3.Create(1.25, 1.95, -0.2), Vector3.Create(3.4, 1.8, -0.1)),
                    _ => (Vector3.Create(-26.0, 13.0, -30.0), Vector3.Create(0.0, 1.0, 0.0)),
                }));
                var eye5 = pose.ToWorld(e + Vector3.Create(0.0, y, 0.0));
                var to = pose.ToWorld(a + Vector3.Create(0.0, y, 0.0));
                Game.FollowOverride(eye5, D.Also((to - eye5), o61_ => { o61_.Normalize(); }), 1.0);
                break;
            case "aldea":
                // La aldea del lomo desde arriba y atrás, de tres cuartos (el
                // agua alrededor en cuadro).
                var pose2 = l.Collider.Pose;
                if (pose2 is null)
                {
                    return;
                }
                var k2 = l.Kind;
                double y2 = k2.PlazaY * k2.Scale;
                var at3 = pose2.ToWorld(Vector3.Create(0.0, y2, 0.0));
                var eye6 = pose2.ToWorld(Vector3.Create(110.0, y2 + 120L, -230.0));
                Game.FollowOverride(eye6, D.Also((at3 - eye6), o62_ => { o62_.Normalize(); }), 1.0);
                break;
            case var pie9 when pie9.StartsWith("pie"):
                var shade = _footEye ?? TitanSunShadow.GroundPoint(c, Game.SunDirection, _shadowGround);
                // Al borde del cuerpo, donde no haya lago.
                for (var turn = 0.0; _footEye is null && turn < 6.3; turn += 0.4)
                {
                    var g9 = shade + ((w.Right * System.Math.Cos(turn)) + (w.Forward * System.Math.Sin(turn))) * (l.Kind.ShellW * l.Kind.Scale * 0.75 / _radius);
                    g9.Normalize();
                    if (Game.FlightWorld.IsWater(g9)) continue;
                    shade = g9;
                    break;
                }
                // Hacia el titán: con el sol bajo, su sombra cae lejos de él.
                _footSide ??= ((c - shade * c.Dot(shade)) is { Length: > 1 } flat9) ? flat9.Normalized() : w.Right.Clone();
                _footEye = shade;
                var eyeF = shade * (_shadowGround(shade) + 0.44);
                double down = double.Parse(_photos[_photo].Item3[3..]) * System.Math.PI / 180;
                Game.FollowOverride(eyeF, (_footSide * System.Math.Cos(down)) - (shade * System.Math.Sin(down)), 1.0);
                break;
            case "300":
                var eye7 = c + (w.Right * 300.0) + (w.Forward * 120.0) + (up * 40.0);
                Game.FollowOverride(eye7, D.Also((c - eye7), o63_ => { o63_.Normalize(); }), 1.0);
                break;
            case "abajo":
                // Desde el suelo, a 250 u de su vertical, mirando arriba hacia él.
                var g3 = (up + (w.Right * (250L / _radius)));
                g3.Normalize();
                var eye8 = g3 * (System.Math.Max(Game.FlightWorld.FloorRadius(g3), _radius) + 3L);
                Game.FollowOverride(eye8, D.Also((c - eye8), o64_ => { o64_.Normalize(); }), 1.0);
                break;
            case "lejos":
                // Desde el suelo a 1200 u de su vertical (donde cruzan las dos
                // mallas), mirándolo.
                var g4 = (up + (w.Right * (1200L / _radius)));
                g4.Normalize();
                var eye9 = g4 * (System.Math.Max(Game.FlightWorld.FloorRadius(g4), _radius) + 3L);
                Game.FollowOverride(eye9, D.Also((c - eye9), o65_ => { o65_.Normalize(); }), 1.0);
                break;
            case "debajo":
                // Bajo la capa de nubes (a 30 u del mar o del suelo), a 150 u de
                // su vertical, mirando arriba hacia él.
                var g5 = (up + (w.Right * (150L / _radius)));
                g5.Normalize();
                double floor2 = System.Math.Max(Game.FlightWorld.FloorRadius(g5), _radius);
                var eye10 = g5 * (floor2 + 30L);
                Game.FollowOverride(eye10, D.Also((c - eye10), o66_ => { o66_.Normalize(); }), 1.0);
                break;
            case "arriba":
                // Sobre la capa de nubes, a 450 u de costado y a la altura de su
                // lomo, mirando las nubes bajo él.
                var g6 = (up - (w.Right * (450L / _radius)));
                g6.Normalize();
                var eye11 = g6 * (c.Length + 40L);
                var under = up * (_radius + 120L);
                Game.FollowOverride(eye11, D.Also((under - eye11), o67_ => { o67_.Normalize(); }), 1.0);
                break;
            case "paso":
                // A ras de suelo (2 u, los ojos del viajero) dentro de su sombra,
                // a 250 u por delante de su vertical, fija, mirando hacia adelante
                // y un poco abajo: se ve el borde suave de la sombra avanzar.
                if (_pasoEye is null)
                {
                    var world = Game.FlightWorld;
                    var g8 = (up + (w.Forward * (250L / _radius)));
                    g8.Normalize();
                    _pasoEye = g8 * (System.Math.Max(world.FloorRadius(g8), _radius) + 2L);
                    var ahead = (up + (w.Forward * (650L / _radius)));
                    ahead.Normalize();
                    var far = ahead * System.Math.Max(world.FloorRadius(ahead), _radius);
                    var o68_ = (far - _pasoEye);
                    o68_.Normalize();
                    _pasoLook = o68_;
                }
                Game.FollowOverride(_pasoEye, _pasoLook, 1.0);
                break;
            case var c69_ when (c69_ == "contraluz" || c69_ == "contraluz2"):
                // De pie en su sombra (donde la proyecta el sol), mirando al sol:
                // el titán tiene que taparlo. «2»: a mitad de camino del cuerpo.
                var ground3 = TitanSunShadow.GroundPoint(c, Game.SunDirection, _shadowGround);
                var eye13 = ground3 * (_shadowGround(ground3) + 2L);
                if (_photoWhat == "contraluz2")
                {
                    var mid2 = (eye13 + c) * 0.5;
                    eye13 = mid2.Normalized() * System.Math.Max(mid2.Length, _shadowGround(mid2.Normalized()) + 15L);
                }
                Game.FollowOverride(eye13, D.Also((c - eye13), o70_ => { o70_.Normalize(); }), 1.0);
                break;
            case "sombrasol":
                // La sombra proyectada por el sol, de cerca: desde 220 u de alto y
                // 380 u de costado (bajo el cuerpo), mirándola.
                var ground2 = TitanSunShadow.GroundPoint(c, Game.SunDirection, _shadowGround);
                var at4 = ground2 * _shadowGround(ground2);
                var g7 = (ground2 - (w.Right * (380L / _radius)));
                g7.Normalize();
                var eye4 = g7 * (_shadowGround(g7) + 220L);
                Game.FollowOverride(eye4, D.Also((at4 - eye4), o71_ => { o71_.Normalize(); }), 1.0);
                break;
            case "sombrapie":
                // A pie (2 u) al sol, a 1,3 radios del centro de la sombra, de
                // costado, mirándola: lo que ve el viajero al llegar.
                var ground = TitanSunShadow.GroundPoint(c, Game.SunDirection, _shadowGround);
                double r = (l.View.ShadowNow is { } t72_ ? t72_.Item2 : default(double?)) ?? 400.0;
                var g2 = (ground - (w.Right * ((r * 1.3) / _radius)));
                g2.Normalize();
                var eye3 = g2 * (_shadowGround(g2) + 2L);
                var at2 = ground * _shadowGround(ground);
                Game.FollowOverride(eye3, D.Also((at2 - eye3), o73_ => { o73_.Normalize(); }), 1.0);
                break;
            case "aguabrillo":
                // Agua (mar o lago al nivel del mar) dentro de la sombra, vista
                // desde donde el sol se refleja en ella (`water.md` §18): al sol,
                // ahí brilla; a la sombra, no. Fija por vista.
                var eye2 = (_photoEyes["aguabrillo"] ??= ((System.Func<Vector3>)(() =>
                {
                    var sun = Game.SunDirection;
                    var ground4 = TitanSunShadow.GroundPoint(c, sun, _shadowGround);
                    double r2 = (l.View.ShadowNow is { } t74_ ? t74_.Item2 : default(double?)) ?? 400.0;
                    var world = Game.FlightWorld;
                    Vector3 water = default;
                    for (double ring = 0.0; ring <= 0.7 && (water is null); ring += 0.1)
                    {
                        for (double a2 = 0.0; a2 < 2L * System.Math.PI; a2 += System.Math.PI / 8L)
                        {
                            var off = (w.Right * System.Math.Cos(a2)) + (w.Forward * System.Math.Sin(a2));
                            var g8 = (ground4 + (off * ((ring * r2) / _radius)));
                            g8.Normalize();
                            if (world.FloorRadius(g8) < _radius - 0.5)
                            {
                                water = g8 * _radius;
                                break;
                            }
                        }
                    }
                    var at5 = water ?? (ground4 * _shadowGround(ground4));
                    _photoNote($"  agua en la sombra: {((water is null) ? "no hay" : "sí")}");
                    var up2 = at5.Normalized();
                    var mirror = ((up2 * (2L * sun.Dot(up2))) - sun);
                    mirror.Normalize();
                    _aguaAt = at5;
                    return at5 + (mirror * 90.0);
                }))());
                var at = _aguaAt ?? c;
                Game.FollowOverride(eye2, D.Also((at - eye2), o75_ => { o75_.Normalize(); }), 1.0);
                break;
            case "sombra":
                // A 120 u del suelo, a 420 u de la sombra, mirándola.
                var floor = up * System.Math.Max(Game.FlightWorld.FloorRadius(up), _radius);
                var g = (up - (w.Right * (420L / _radius)));
                g.Normalize();
                var eye12 = g * (System.Math.Max(Game.FlightWorld.FloorRadius(g), _radius) + 120L);
                Game.FollowOverride(eye12, D.Also((floor - eye12), o76_ => { o76_.Normalize(); }), 1.0);
                break;
            default:
                Game.FollowOverride(null, null, 0.0);
                break;
        }
    }

    /// <summary>Cambia la ruta de [l] (y la manda a la sala, §11.5).</summary>
    public void _follow(global::Worldloom.Features.Colossi.Presentation.Live l, ColossusRoute route)
    {
        l.Walker.Follow(route);
        l.RouteId++;
        _send(D.Build(new DartMap<string, object>(), l77_ =>
        {
            l77_["k"] = "t9ruta";
            l77_.AddAll(_routeJson(l));
        }));
    }

    /// <summary>
    /// Al final de su ruta (§7.1, §11.4): salvaje o paseando, otra; domado
    /// con «ir», llegó y se para.
    /// </summary>
    public void _atEnd(global::Worldloom.Features.Colossi.Presentation.Live l, TitanBond bond)
    {
        var w = l.Walker;
        if (!w.AtEnd)
        {
            return;
        }
        l.Approaching = false;
        if (bond.Tamed && (bond.Order == TitanOrder.Ir))
        {
            var o78_ = bond;
            o78_.Order = TitanOrder.Parado;
            o78_.Target = null;
            _bookDirty = true;
            _sendBook();
            return;
        }
        if (bond.Tamed && (bond.Order != TitanOrder.Pasear))
        {
            return;
        }
        if ((!l.Planning) && _clock >= l.RetryAt)
        {
            _planNext(l);
        }
    }

    public async Task _planNext(global::Worldloom.Features.Colossi.Presentation.Live l)
    {
        var map = _map;
        long? seed = _seed;
        if (seed is null)
        {
            return;
        }
        var w = l.Walker;
        long leg = l.Leg + 1 + 1000 * l.Index;
        // El de cielo, en línea: al instante (§12.3).
        if (l.Kind.Realm == TitanRealm.Cielo)
        {
            l.Leg++;
            _follow(l, ColossusPlan.SkyNext(w.Direction, seed.Value, leg, _radius, Game.FlightWorld.FloorRadius));
            return;
        }
        if (map is null)
        {
            return;
        }
        l.Leg++;
        l.Planning = true;
        var from = w.Direction.Clone();
        var worker = _worker;
        ColossusRoute next = (worker is not null) ? await worker.Next(from, seed.Value, leg, l.Gait) : await ColossusControllerLib._solve(map, (0L, from, (Vector3)(null), seed.Value, leg, l.Gait));
        l.Planning = false;
        if ((_seed != seed.Value) || (!_live.Contains(l)))
        {
            return;
        }
        // Si no encontró, espera y vuelve a probar (otro destino).
        if (next is not null)
        {
            _follow(l, next);
        }
        else
        {
            l.RetryAt = _clock + 30L;
        }
    }

    /// <summary>
    /// Que lo vea pronto (§11.1, §12.4): cada 10 s, el no visto más
    /// cercano de cada reino (a ≤ [scanReach]) viene hacia el viajero: el de
    /// tierra si camina en su continente; el de mar, si hay mar hondo cerca;
    /// el de cielo, siempre.
    /// </summary>
    public void _scan(Vector3 me)
    {
        if (_clock < _scanAt)
        {
            return;
        }
        _scanAt = _clock + 10L;
        var map = _map;
        long? seed = _seed;
        if ((map is null) || (seed is null))
        {
            return;
        }
        long mine = (long)map.Continents[map.CellOf(me.X, me.Y, me.Z)];
        foreach (var realm in TitanRealm.Values)
        {
            global::Worldloom.Features.Colossi.Presentation.Live best = default;
            double bestD = ScanReach;
            bool busy = false;
            foreach (var l in _live)
            {
                if (l.Kind.Realm != realm)
                {
                    continue;
                }
                var bond = _book[l.Id];
                if (bond.Seen || bond.Tamed)
                {
                    continue;
                }
                if (l.Approaching)
                {
                    busy = true;
                }
                if (l.Planning || _clock < l.ApproachRetry)
                {
                    continue;
                }
                // La tortuga todavía en su primera ruta ya viene a la vista (§4).
                if ((l.Leg == 0) && l.Walker.Route.SightingDistance > 0L)
                {
                    continue;
                }
                var w = l.Walker;
                if (realm == TitanRealm.Tierra)
                {
                    long at = map.CellOf(w.Direction.X, w.Direction.Y, w.Direction.Z);
                    if ((long)map.Continents[at] != mine)
                    {
                        continue;
                    }
                }
                double d = w.Center.DistanceTo(me);
                if (d < bestD)
                {
                    bestD = d;
                    best = l;
                }
            }
            if ((!busy) && (best is not null))
            {
                D.Unawaited(_approach(best, me.Normalized(), seed.Value));
            }
        }
    }

    public async Task _approach(global::Worldloom.Features.Colossi.Presentation.Live l, Vector3 viewer, long seed)
    {
        var from = l.Walker.Direction.Clone();
        ColossusRoute route = default;
        if (l.Kind.Realm == TitanRealm.Cielo)
        {
            // En línea por encima del viajero y 2 km más allá: su gran sombra
            // le pasa por encima (§12.4).
            route = ColossusPlan.SkyOver(from, viewer, _radius);
        }
        else
        {
            var map = _map;
            if (map is null)
            {
                return;
            }
            l.Planning = true;
            var worker = _worker;
            route = (worker is not null) ? await worker.Approach(from, viewer, seed, l.Gait) : await ColossusControllerLib._solve(map, (2L, from, viewer, seed, 0L, l.Gait));
            l.Planning = false;
        }
        if ((_seed != seed) || (!_live.Contains(l)))
        {
            return;
        }
        if (route is null)
        {
            l.ApproachRetry = _clock + 60L;
            return;
        }
        if (_book[l.Id].Tamed)
        {
            return;
        }
        l.Approaching = true;
        _follow(l, route);
    }

    /// <summary>Cómo va [l] ahora: el de tierra domado también nada.</summary>
    public ColossusGait _gaitOf(global::Worldloom.Features.Colossi.Presentation.Live l)
    {
        return ((l.SwimGait is not null) && _book[l.Id].Tamed) ? l.SwimGait : l.Gait;
    }

    /// <summary>«Ir hacia donde miras» (§11.4) hasta [target] (dirección).</summary>
    public async Task _goToward(global::Worldloom.Features.Colossi.Presentation.Live l, Vector3 target)
    {
        var map = _map;
        long? seed = _seed;
        if (seed is null)
        {
            return;
        }
        var from = l.Walker.Direction.Clone();
        ColossusRoute route = default;
        if (l.Kind.Realm == TitanRealm.Cielo)
        {
            // Vuela en línea (§12.3).
            route = ColossusPlan.SkyLine(from, target, _radius);
        }
        else
        {
            if (map is null)
            {
                return;
            }
            l.Planning = true;
            var worker = _worker;
            route = (worker is not null) ? await worker.Toward(from, target, seed.Value, _gaitOf(l)) : await ColossusControllerLib._solve(map, (1L, from, target, seed.Value, 0L, _gaitOf(l)));
            l.Planning = false;
        }
        if ((_seed != seed.Value) || (!_live.Contains(l)))
        {
            return;
        }
        var bond = _book[l.Id];
        if (route is null)
        {
            bond.Order = TitanOrder.Parado;
            _bookDirty = true;
            _sendBook();
            _notify("No puede llegar ahí");
            return;
        }
        bond.Order = TitanOrder.Ir;
        bond.Target = target.Clone();
        bond.Paused = false;
        _bookDirty = true;
        _follow(l, route);
        _sendBook();
        _notify(($"La {l.Kind.Label} va hacia allá · " + $"{DartString.ReplaceAll(D.ToStringAsFixed((route.Length / 1000L), 1L), ".", ",")} km"));
    }

    // ── La calma (§11.2) ───────────────────────────────────────────────
    public void _startRite(global::Worldloom.Features.Colossi.Presentation.Live l)
    {
        if (_book[l.Id].Tamed || (_rite is not null))
        {
            return;
        }
        _rite = new TitanRite(l.Kind);
        _riteOf = l;
        _clearStone(l);
        _closePanel();
        if (Say is { } t79_) t79_($"Calmando a la {l.Kind.Label}… quédate junto a la piedra");
    }

    public void _stepRite(double dt, Vector3 me)
    {
        var rite = _rite;
        var l = _riteOf;
        if ((rite is null) || (l is null))
        {
            return;
        }
        var pose = l.Collider.Pose;
        if ((pose is null) || (!_live.Contains(l)))
        {
            _rite = null;
            _riteOf = null;
            return;
        }
        double d = pose.ToWorld(l.Kind.Stone).DistanceTo(me);
        switch (rite.Step(dt, d, onDeck: l.Collider.Above(me)))
        {
            case var c80_ when c80_ == RiteStep.Calming:
                break;
            case var c81_ when c81_ == RiteStep.Broken:
                _rite = null;
                _riteOf = null;
                if (Say is { } t82_) t82_("No se calmó. Inténtalo otra vez");
                break;
            case var c83_ when c83_ == RiteStep.Done:
                _rite = null;
                _riteOf = null;
                if (_authority)
                {
                    _tame(l);
                }
                else
                {
                    _send(new DartMap<string, object> { { "k", "t9pedido" }, { "q", "domar" }, { "o", l.Id } });
                }
                break;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>Domado por la sala (§11.2): parado, con su obra del lomo (§11.3).</summary>
    public void _tame(global::Worldloom.Features.Colossi.Presentation.Live l)
    {
        var bond = _book[l.Id];
        if (bond.Tamed)
        {
            return;
        }
        bond.Tamed = true;
        bond.Seen = true;
        bond.Order = TitanOrder.Parado;
        bond.Paused = false;
        bond.Target = null;
        l.Approaching = false;
        _keepPlace(l);
        _saveBook();
        var pose = l.Collider.Pose;
        if (pose is not null)
        {
            var c = l.Kind.BaseCenter;
            c.Y += ColossusCollider.Skin;
            if (FoundBase is { } t84_) t84_(l.Id, TitanDeck.BaseName(l.Kind), pose.ToWorld(c), pose.Up, pose.Right);
        }
        _sendBook(tamed: l.Id);
        _tamedNotice(l.Kind);
    }

    public void _tamedNotice(ColossusKind kind)
    {
        if (Say is { } t85_) t85_($"La {kind.Label} es de la sala: E en la piedra para guiarla");
    }

    public void _togglePanel(global::Worldloom.Features.Colossi.Presentation.Live l)
    {
        if (D.Identical(_panelOf, l))
        {
            _closePanel();
            return;
        }
        _panelOf = l;
        _panelMsg = null;
        _clearStone(l);
        _refreshPanel();
    }

    public void _closePanel()
    {
        _panelOf = null;
        _panelMsg = null;
        Panel.Value = null;
    }

    /// <summary>Esc: cierra el panel si estaba abierto.</summary>
    public bool ClosePanel()
    {
        if (_panelOf is null)
        {
            return false;
        }
        _closePanel();
        return true;
    }

    /// <summary>1–3 en el panel: ir, parar o seguir, pasear. false si no hay panel.</summary>
    public bool PanelPick(long i)
    {
        var l = _panelOf;
        if ((l is null) || i < 0 || i > 2)
        {
            return false;
        }
        var what = DartList<string>.Unmodifiable(new string[] { "ir", "parar", "pasear" })[i];
        var aim = Game.CameraHeading.Clone();
        if (_authority)
        {
            _order(l, what, aim);
        }
        else
        {
            _send(new DartMap<string, object>
            {
                { "k", "t9pedido" },
                { "q", what },
                { "o", l.Id },
                { "a", DartList<double>.Of(new double[] { aim.X, aim.Y, aim.Z }) },
            });
            _panelMsg = "Enviado al anfitrión…";
            _refreshPanel();
        }
        return true;
    }

    /// <summary>Aplica una orden (anfitrión o solo).</summary>
    public void _order(global::Worldloom.Features.Colossi.Presentation.Live l, string what, Vector3 aim)
    {
        var bond = _book[l.Id];
        if (!bond.Tamed)
        {
            return;
        }
        switch (what)
        {
            case "ir":
                var w = l.Walker;
                var target = TitanCourse.AimTarget(w.Direction, aim, w.Route.PlanetRadius);
                if (target is null)
                {
                    return;
                }
                _notify($"La {l.Kind.Label} busca el camino…");
                D.Unawaited(_goToward(l, target));
                break;
            case "parar":
                if (bond.Holds)
                {
                    bond.Paused = false;
                    if (bond.Order == TitanOrder.Parado)
                    {
                        bond.Order = TitanOrder.Pasear;
                        if (l.Walker.AtEnd && (!l.Planning))
                        {
                            _planNext(l);
                        }
                    }
                    _notify($"La {l.Kind.Label} sigue");
                }
                else
                {
                    bond.Paused = true;
                    _notify($"La {l.Kind.Label} frena");
                }
                break;
            case "pasear":
                bond.Order = TitanOrder.Pasear;
                bond.Paused = false;
                bond.Target = null;
                if (!l.Planning)
                {
                    _planNext(l);
                }
                _notify($"La {l.Kind.Label} camina libremente");
                break;
        }
        _bookDirty = true;
        _sendBook();
        _refreshPanel();
    }

    /// <summary>Un aviso de una orden: al panel si está abierto, si no en pantalla.</summary>
    public void _notify(string text)
    {
        if (_panelOf is not null)
        {
            _panelMsg = text;
            _refreshPanel();
        }
        else
        {
            if (Say is { } t86_) t86_(text);
        }
    }

    public void _stepPanel(Vector3 me)
    {
        var l = _panelOf;
        if (l is null)
        {
            return;
        }
        var pose = l.Collider.Pose;
        if ((!_live.Contains(l)) || (pose is null) || pose.ToWorld(l.Kind.Stone).DistanceTo(me) > PanelReach)
        {
            _closePanel();
            return;
        }
        if (_clock >= _panelAt)
        {
            _refreshPanel();
        }
    }

    public void _refreshPanel()
    {
        var l = _panelOf;
        if (l is null)
        {
            return;
        }
        _panelAt = _clock + 0.5;
        var bond = _book[l.Id];
        var w = l.Walker;
        string km(double u)
        {
            return $"{DartString.ReplaceAll(D.ToStringAsFixed((u / 1000L), 1L), ".", ",")} km";
        }
        string state = bond.Holds ? ((w.CurrentSpeed > 0.05) ? "Frenando…" : "Parada") : (bond.Order == TitanOrder.Ir) ? $"Va a su destino · {km(w.Route.Length - w.Distance)}" : "Camina libremente";
        Panel.Value = new TitanPanel(title: l.Kind.Label, state: state, options: TitanDeck.Orders(l.Kind.Realm, holds: bond.Holds), message: _panelMsg);
    }

    /// <summary>Cada 10 s anota dónde está cada titán domado.</summary>
    public void _keepPlaces()
    {
        if (_clock < _placeAt)
        {
            return;
        }
        _placeAt = _clock + 10L;
        foreach (var l in _live)
        {
            if (_book[l.Id].Tamed)
            {
                _keepPlace(l);
            }
        }
    }

    public void _keepPlace(global::Worldloom.Features.Colossi.Presentation.Live l)
    {
        var bond = _book[l.Id];
        var w = l.Walker;
        var at = bond.At;
        var now = w.Direction;
        if ((at is not null) && at.DistanceTo(now) < 1e-6)
        {
            return;
        }
        bond.At = now.Clone();
        bond.Heading = w.Heading.Clone();
        _bookDirty = true;
    }

    public void _saveBook()
    {
        long? seed = _seed;
        _bookSaveAt = _clock;
        if ((seed is null) || (!_bookDirty) || (!_authority))
        {
            return;
        }
        _bookDirty = false;
        _store.Save(seed.Value, _book.ToJson());
    }

    // ── Coop (§11.5) ───────────────────────────────────────────────────
    public void _send(DartMap<string, object> data)
    {
        var s = (Coop is { } t87_ ? t87_.Session : default(CoopSession));
        if (s is not null)
        {
            s.SendGame(data);
        }
    }

    public void _sendBook(string tamed = null)
    {
        if (!_authority)
        {
            return;
        }
        _send(D.Build(new DartMap<string, object>(), l88_ =>
        {
            l88_["k"] = "t9lazos";
            l88_["b"] = _book.ToJson();
            if (tamed is { } t89_) l88_["domado"] = t89_;
        }));
    }

    public DartMap<string, object> _routeJson(global::Worldloom.Features.Colossi.Presentation.Live l)
    {
        return new DartMap<string, object>
        {
            { "o", l.Id },
            { "id", l.RouteId },
            { "d", l.Walker.Distance },
            { "p", D.Build(new DartList<double>(), l90_ =>
            {
                foreach (var p in l.Walker.Route.Points)
                {
                    l90_.AddAll(DartList<double>.Of(new double[] { p.X, p.Y, p.Z }));
                }
            }) },
        };
    }

    public void _broadcastPoses()
    {
        var s = (Coop is { } t91_ ? t91_.Session : default(CoopSession));
        if ((s is null) || (!s.IsHost) || _clock < _poseAt)
        {
            return;
        }
        _poseAt = _clock + 2L;
        s.SendGame(new DartMap<string, object>
        {
            { "k", "t9pose" },
            { "p", D.Build(new DartList<DartMap<string, object>>(), l92_ =>
            {
                foreach (var l in _live)
                {
                    l92_.Add(new DartMap<string, object> { { "o", l.Id }, { "id", l.RouteId }, { "d", l.Walker.Distance } });
                }
            }) },
        });
    }

    public void _watchSession()
    {
        var s = (Coop is { } t93_ ? t93_.Session : default(CoopSession));
        if (D.Identical(s, _sessionSeen))
        {
            return;
        }
        _sessionSeen = s;
        bool guest = (s is not null) && (!s.IsHost);
        long? seed = _seed;
        // Al entrar como invitado o al dejar de serlo, se rehacen los titanes.
        if ((guest != _guest) && (seed is not null))
        {
            _guest = guest;
            _reset(seed.Value);
        }
        _guest = guest;
        if (guest)
        {
            s.SendGame(new DartMap<string, object> { { "k", "t9hola" } });
        }
    }

    public global::Worldloom.Features.Colossi.Presentation.Live _liveOf(object id)
    {
        foreach (var l in _live)
        {
            if (D.Eq(l.Id, id))
            {
                return l;
            }
        }
        return null;
    }

    public static ColossusRoute _routeFrom(object flat, double radius)
    {
        if ((!(D.IsList(flat))) || D.AsList<object>(flat).Length < 6)
        {
            return null;
        }
        DartList<Vector3> pts = new DartList<Vector3>();
        for (long i = 0; i + 2 < D.AsList<object>(flat).Length; i += 3L)
        {
            var x = D.AsList<object>(flat)[i];
            var y = D.AsList<object>(flat)[i + 1];
            var z = D.AsList<object>(flat)[i + 2];
            if ((!(D.IsNum(x))) || (!(D.IsNum(y))) || (!(D.IsNum(z))))
            {
                return null;
            }
            pts.Add(Vector3.Create(D.Num(x), D.Num(y), D.Num(z)));
        }
        return new ColossusRoute(pts, radius);
    }

    public double _radius
    {
        get => (Game.Config is { } t94_ ? ((double?)t94_.Radius) : default(double?)) ?? 12500.0;
    }

    public bool _onGame(long from, DartMap<string, object> d)
    {
        var k = d["k"];
        if ((!(k is string)) || (!DartString.StartsWith(((string)k), "t9")))
        {
            return false;
        }
        var s = (Coop is { } t95_ ? t95_.Session : default(CoopSession));
        if (s is null)
        {
            return true;
        }
        switch (((string)k))
        {
            case "t9hola":
                if (!s.IsHost)
                {
                    return true;
                }
                s.SendGame(new DartMap<string, object>
                {
                    { "k", "t9mundo" },
                    { "para", $"{from}" },
                    { "b", _book.ToJson() },
                    { "t", D.Build(new DartList<DartMap<string, object>>(), l96_ =>
                    {
                        foreach (var l3 in _live)
                        {
                            l96_.Add(_routeJson(l3));
                        }
                    }) },
                });
                break;
            case "t9mundo":
                if (s.IsHost || (!D.Eq(d["para"], $"{s.LocalId}")) || _gotWorld)
                {
                    return true;
                }
                if (_seed is null)
                {
                    return true;
                }
                _gotWorld = true;
                _book = TitanBook.FromJson(d["b"]);
                D.Unawaited(_spawnAll(d["t"]));
                break;
            case "t9ruta":
                if (s.IsHost)
                {
                    return true;
                }
                var l = _liveOf(d["o"]);
                var route = _routeFrom(d["p"], _radius);
                if ((l is null) || (route is null))
                {
                    return true;
                }
                l.Walker.Follow(route);
                l.Walker.Distance = ((D.NumOrNull(d["d"])) ?? 0L);
                l.RouteId = (D.WholeOrNull(d["id"]) ?? 0L);
                break;
            case "t9pose":
                if (s.IsHost)
                {
                    return true;
                }
                foreach (var p in (D.AsList<object>(d["p"])) ?? new DartList<object>())
                {
                    if (!(D.IsMap(p)))
                    {
                        continue;
                    }
                    var l3 = _liveOf(D.AsMap<object, object>(p)["o"]);
                    if ((l3 is null) || (!D.Eq(D.AsMap<object, object>(p)["id"], l3.RouteId)))
                    {
                        continue;
                    }
                    _correct(l3, ((D.NumOrNull(D.AsMap<object, object>(p)["d"])) ?? 0L));
                }
                break;
            case "t9lazos":
                if (s.IsHost)
                {
                    return true;
                }
                _book = TitanBook.FromJson(d["b"]);
                var tamed = TitanIds.KindOf(d["domado"]);
                if (tamed is not null)
                {
                    _tamedNotice(tamed);
                }
                _refreshPanel();
                break;
            case "t9pedido":
                if (!s.IsHost)
                {
                    return true;
                }
                var l2 = _liveOf(d["o"]);
                if (l2 is null)
                {
                    return true;
                }
                var q = d["q"];
                if (D.Eq(q, "domar"))
                {
                    _tame(l2);
                }
                else if (q is string)
                {
                    var a = d["a"];
                    Vector3 aim = ((D.IsList(a)) && (D.AsList<object>(a).Length == 3)) ? Vector3.Create((D.Num(D.AsList<object>(a)[0])), (D.Num(D.AsList<object>(a)[1])), (D.Num(D.AsList<object>(a)[2]))) : l2.Walker.Heading.Clone();
                    _order(l2, ((string)q), aim);
                }
                break;
        }
        return true;
    }

    /// <summary>Invitado: los titanes del anfitrión, cada uno en su ruta y recorrido.</summary>
    public async Task _spawnAll(object list)
    {
        long? seed = _seed;
        if ((seed is null) || (!(D.IsList(list))))
        {
            return;
        }
        foreach (var t in D.AsList<object>(list))
        {
            if (!(D.IsMap(t)))
            {
                continue;
            }
            var id = D.AsMap<object, object>(t)["o"];
            var kind = TitanIds.KindOf(id);
            var route = _routeFrom(D.AsMap<object, object>(t)["p"], _radius);
            if ((!(id is string)) || (kind is null) || (route is null) || (_liveOf(((string)id)) is not null))
            {
                continue;
            }
            var l = await _spawn(((string)id), kind, route, seed.Value, start: D.Clamp((double)((D.NumOrNull(D.AsMap<object, object>(t)["d"])) ?? 0L), 0.0, route.Length));
            if (l is null)
            {
                return;
            }
            l.RouteId = (D.WholeOrNull(D.AsMap<object, object>(t)["id"]) ?? 0L);
        }
    }

    /// <summary>
    /// Invitado: alcanza el recorrido [host] del anfitrión sin saltos (hasta
    /// ±30 % de rapidez); muy desfasado, salta solo si no se ve (§11.5).
    /// </summary>
    public void _correct(global::Worldloom.Features.Colossi.Presentation.Live l, double host)
    {
        var w = l.Walker;
        // Lo que el anfitrión avanzó mientras llegaba el mensaje (~0,1 s).
        double diff = host + w.CurrentSpeed * 0.1 - w.Distance;
        var me = Game.LocalState.Active.Position;
        if (System.Math.Abs(diff) > 300L && w.Center.DistanceTo(me) > 3800L)
        {
            w.Distance = D.Clamp((double)host, 0.0, w.Route.Length);
            l.GuestPace = 1.0;
            return;
        }
        l.GuestPace = D.Clamp((double)(1L + (diff / 60L)), 0.7, 1.3);
    }
}
public static partial class ColossusControllerLib
{

    // Fuera de la clase: los cierres no deben capturar el controlador.
    // Los isolates no ven las formas del planeta: viajan con el trabajo
    // (`fauna_por_planeta.md` §7).
    public static Task<(TerrainCostMap, ColossusRoute, DartList<(string Id, ColossusKind Kind, ColossusRoute Route)>)> _all(PlanetConfig config, DartList<ProtectedZone> zones, Vector3 viewer)
    {
        return WorkerPool.Heavy.Run<(DartMap<ColossusKind, TitanForm>, PlanetConfig, DartList<ProtectedZone>, Vector3), (TerrainCostMap, ColossusRoute, DartList<(string Id, ColossusKind Kind, ColossusRoute Route)>)>((a0) => ColossusControllerLib._allJob(a0), (TitanForms.Active, config, zones, viewer));
    }

    // Los trabajos van al pool fijo (`rendimiento.md` §9.6.2): crear un
    // isolate en pleno juego frena a todo el grupo.
    public static string _deckProbeJob(DartMap<ColossusKind, TitanForm> forms)
    {
        TitanForms.Active = forms;
        return DeckProbe.ReportAll();
    }

    public static (TerrainCostMap, ColossusRoute, DartList<(string Id, ColossusKind Kind, ColossusRoute Route)>) _allJob((DartMap<ColossusKind, TitanForm>, PlanetConfig, DartList<ProtectedZone>, Vector3) a)
    {
        TitanForms.Active = a.Item1;
        return ColossusPlan.All(a.Item2, a.Item3, a.Item4);
    }

    public static ColossusRoute _solveJob((TerrainCostMap, (long, Vector3, Vector3, long, long, ColossusGait)) a)
    {
        return ColossusPlanWorkerLib.SolvePlanJob(a.Item1, a.Item2);
    }

    public static ColossusMeshData _meshJob((DartMap<ColossusKind, TitanForm>, ColossusKind) a)
    {
        TitanForms.Active = a.Item1;
        return ColossusMeshData.Build(a.Item2);
    }

    public static (DartList<MeshArraysOfMeshArrays> Lamps, DartList<MeshArraysOfMeshArrays> Solid) _townMeshJob(long _)
    {
        return ColossusTownMesh.Build();
    }

    public static Task<ColossusRoute> _solve(TerrainCostMap map, (long, Vector3, Vector3, long, long, ColossusGait) job)
    {
        return WorkerPool.Heavy.Run<(TerrainCostMap, (long, Vector3, Vector3, long, long, ColossusGait)), ColossusRoute>((a0) => ColossusControllerLib._solveJob(a0), (map, job));
    }

    public static Task<ColossusMeshData> _meshAsync(ColossusKind kind)
    {
        return WorkerPool.Heavy.Run<(DartMap<ColossusKind, TitanForm>, ColossusKind), ColossusMeshData>((a0) => ColossusControllerLib._meshJob(a0), (TitanForms.Active, kind));
    }

    public static Task<(DartList<MeshArraysOfMeshArrays> Lamps, DartList<MeshArraysOfMeshArrays> Solid)> _townMeshAsync()
    {
        return WorkerPool.Heavy.Run<long, (DartList<MeshArraysOfMeshArrays> Lamps, DartList<MeshArraysOfMeshArrays> Solid)>((a0) => ColossusControllerLib._townMeshJob(a0), 0L);
    }
}
