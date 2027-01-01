// Traducido de features/world/presentation/world_game.dart.
#nullable disable
namespace Worldloom.Features.World.Presentation;


public sealed partial class ViewMode : DartEnum
{
    public static readonly ViewMode Flight = new("flight", 0);
    public static readonly ViewMode Planet = new("planet", 1);

    public static readonly DartList<ViewMode> Values = DartList<ViewMode>.Unmodifiable(new ViewMode[] { Flight, Planet });

    private ViewMode(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Dueño de la escena 3D: cielo, luz, cámaras, el planeta y el viajero.
///
/// Es una clase Dart normal (no un widget) para que la lógica del juego no
/// dependa del árbol de Flutter; la página solo la muestra y le pasa input.
/// </summary>
public partial class WorldGame
{
    /// <summary>`ALAS_UNA=0`: la escena dos veces y con MSAA, para comparar (§10.10).</summary>
    public static readonly bool OneScenePass = DartPlatform.Environment["ALAS_UNA"] != "0";
    /// <summary>
    /// `--escala-render N`: multiplica la resolución interna (2 = 4× los
    /// píxeles, el «proxy de 4K» de `vegetacion_matematica.md` §4).
    /// </summary>
    public static double RenderScaleFactor = 1.0;
    public static readonly DayCycle _cycle = new DayCycle();
    /// <summary>
    /// Donde amanece al empezar: el meridiano de referencia del ciclo de día
    /// (ahí son las 7:30 al arrancar el mundo).
    /// </summary>
    public static readonly Vector3 _morning = _cycle.SunDirection(((12L - _cycle.StartHour) / 24L) * _cycle.DayLength);
    /// <summary>El color de esa neblina (y de la cáscara que tapa el cielo).</summary>
    public static readonly Vector3 CaveFogColor = Vector3.Create(0.016, 0.017, 0.020);
    /// <summary>Cuánto del relleno del cielo se quita hondo en la cueva.</summary>
    public const double CaveSkyCut = 0.93;
    /// <summary>
    /// Dónde empieza y cuánto espesa la neblina de la cueva: corta y casi
    /// negra; a 20 u tapa la mitad, así el techo y los pilares se leen
    /// donde los toca una luz (`cuevas_v2.md` §7).
    /// </summary>
    public const double CaveFogStart = 16.0;
    /// <summary>
    /// Dónde empieza y cuánto espesa la neblina de la cueva: corta y casi
    /// negra; a 20 u tapa la mitad, así el techo y los pilares se leen
    /// donde los toca una luz (`cuevas_v2.md` §7).
    /// </summary>
    public const double CaveFogDensity = 0.03;
    /// <summary>`--temblor-viejo`: los titanes después del dibujo, como antes.</summary>
    public static bool LateColossus = false;
    /// <summary>
    /// Etapas de la neblina a la sombra de un titán (`colosales.md` §12.3),
    /// para fotos lado a lado con `--neblina-titan N`: 0 como antes; 1 sin
    /// brillo del sol en la neblina; 2 además sin rayos del motor; 3 además
    /// la neblina más oscura; 4 además sin destello y con menos resplandor;
    /// 5 además sin el color del cielo en la neblina. El juego usa la última.
    /// </summary>
    public static long TitanHazeStage = 5;
    /// <summary>Lo que baja el resplandor (bloom) a la sombra de un titán (etapa 4).</summary>
    public const double TitanBloomCut = 0.6;
    /// <summary>Lo que oscurece la sombra de un titán el color de la neblina (etapa 3).</summary>
    public const double TitanHazeDark = 0.35;
    public const double _fadeIn = 0.6;
    public const double _fadeOut = 0.8;
    /// <summary>
    /// Cuánto queda de la exposición con la luna alta (`NightLook`).
    /// `WL_NOCHE=&lt;número&gt;` la cambia para comparar en las fotos.
    /// </summary>
    static readonly double NightGain = DartDouble.TryParse(DartPlatform.Environment["WL_RELLENO"] ?? "") ?? 1.0;
    public static readonly double NightExposure = DartDouble.TryParse(DartPlatform.Environment["WL_NOCHE"] ?? "") ?? NightLook.ExposureKeep;
    /// <summary>
    /// El ave que eligió el jugador (`mount.md` §14.7); null: la del
    /// planeta.
    /// </summary>
    public static long? PreferredBird;
    /// <summary>Opción (Esc): en el aire W baja y S sube (como un avión).</summary>
    public static bool InvertFlight = false;
    /// <summary>
    /// Opción (Esc): tope de cuadros por segundo (`render_quality.md` §4);
    /// null: sin tope (lo que dé la pantalla).
    /// </summary>
    public static double? FpsLimit;
    /// <summary>
    /// Solo pruebas (`--cuadro-lento &lt;ms&gt;`): cada cuadro tarda al menos
    /// esto en el hilo de la interfaz, como en una PC lenta, para probar
    /// que las teclas no se atrasan (`ui.md` §13.8.1).
    /// </summary>
    public static long SlowFrameMs = 0;
    /// <summary>
    /// Vuelo de prueba (`--prueba-vuelo`): vuela solo, rápido y bajo, para
    /// medir la carga del pasto y los FPS sin nadie al teclado.
    /// </summary>
    public static bool Autopilot = false;
    /// <summary>`--toma-bosque`: el autopiloto no vuela (la cámara la pone la toma).</summary>
    public static bool AutopilotStill = false;
    /// <summary>
    /// `--medir` (`rendimiento.md` §3): vuelo fijo del autopiloto con esta
    /// calidad; graba cada cuadro, escribe `perf_medicion.json` y se cierra.
    /// </summary>
    public static global::Worldloom.Features.World.Domain.QualityMode MeasureQuality;
    /// <summary>
    /// `--solo-carga`: carga el planeta, escribe `perf_carga.json` y se
    /// cierra (para medir la carga sin volar).
    /// </summary>
    public static bool LoadOnly = false;
    /// <summary>
    /// `--codice clasico|planeta`: fuerza el modo del Códice (las fotos
    /// corren en la caja de prueba, que por defecto usa el clásico).
    /// </summary>
    public static CodexMode CodexOverride;
    /// <summary>
    /// `--titanes-semilla N`: los titanes de la semilla N en este mundo
    /// (para comparar planetas en las fotos, `fauna_por_planeta.md` §7).
    /// </summary>
    public static long? TitanSeedOverride;
    /// <summary>
    /// `--precalentar N`: tope en µs de cada tanda del precalentamiento de
    /// shaders (negativo: todo de un golpe). Con casi cero, el motor compila
    /// **un shader por tanda**: en OpenGL la compilación real ocurre al
    /// enviar el cuadro, no al crear el pipeline, así que un tope en ms
    /// dejaba pasar varios juntos y la ventana se colgaba.
    /// </summary>
    public static long WarmUpSliceUs = 1;
    /// <summary>
    /// `--registro`: anota los tirones en `perf_log.txt` (apagado para los
    /// jugadores, `distribution.md` §8).
    /// </summary>
    public static bool PerfLog = false;
    /// <summary>
    /// Hora con la que empieza el mundo donde aparece el viajero (null: la
    /// de siempre, de mañana). `--hora N`.
    /// </summary>
    public static double? StartHour;
    /// <summary>
    /// Solo pruebas (`ALAS_CUADRO_HZ=120`): cada cuadro avanza 1/120 s, para
    /// medir cuánto cuesta uno a 120 FPS con una pantalla de 60 Hz (el juego
    /// se ve a la mitad de su velocidad; `rendimiento.md` §10.19).
    /// </summary>
    public static readonly double? _measureHz = DartDouble.TryParse(DartPlatform.Environment["ALAS_CUADRO_HZ"] ?? "");
    /// <summary>Solo pruebas: [lastLaps] trae también el dibujo por pasada.</summary>
    public static bool LapPasses = false;
    /// <summary>
    /// `--prueba-rendimiento` (`rendimiento.md` §9.3): cada cuadro de más
    /// de 250 ms, una línea con lo que lo llenó (el tick anterior por
    /// partes, su render, los pipelines que compiló y lo de fuera).
    /// </summary>
    public static System.Action<string> HitchLog;
    /// <summary>
    /// Desde cuánto se anota un cuadro (s): 0,25, o los ms de `ALAS_TIRON`
    /// (`rendimiento.md` §10.14: las caídas de 60 a 40 FPS duran 25 ms).
    /// </summary>
    public static readonly double HitchOver = (DartDouble.TryParse(DartPlatform.Environment["ALAS_TIRON"] ?? "") ?? 250.0) / 1000L;
    /// <summary>
    /// TEMPORAL (`--prueba-ave`): recorre solo lo del ave para verlo en
    /// capturas: esperar a su lado, montar, subir, soltarse en picada,
    /// llamarla, que te atrape, y primera persona.
    /// </summary>
    public static bool BirdDemo = false;
    /// <summary>Esconde el ave (para las fotos de las armas, `combate.md` §18.24).</summary>
    public static bool HideBird = false;
    /// <summary>
    /// TEMPORAL (`--galeria-aves`, `mount.md` §14.5): un ave de cada linaje
    /// en fila frente al viajero, de perfil, para capturas.
    /// </summary>
    public static bool BirdGallery = false;
    public static readonly Vector3 _flashTint = Vector3.Create(0.75, 0.82, 1.0);
    /// <summary>
    /// El relleno de la roca hondo en la cueva (v2.1, `cuevas_v2.md` §7):
    /// frío y suave, que deja leer paredes, techo y pilares a 30–40 u (oscura
    /// pero legible, como la noche); antes (0,26; 0,28; 0,34) la caverna
    /// grande se veía casi negra.
    /// </summary>
    public static readonly Vector3 CaveFill = Vector3.Create(0.62, 0.68, 0.85);
    /// <summary>
    /// El relleno de la roca hondo en la cueva (v2.1, `cuevas_v2.md` §7):
    /// frío y suave, que deja leer paredes, techo y pilares a 30–40 u (oscura
    /// pero legible, como la noche); antes (0,26; 0,28; 0,34) la caverna
    /// grande se veía casi negra.
    /// </summary>
    public static readonly Vector3 CaveBounce = Vector3.Create(0.3, 0.29, 0.28);
    // Verde azulados (`lighting.md`, «Noche como BotW»; antes azul marino).
    public static readonly Vector3 _nightFill = NightLook.Fill;
    public static readonly Vector3 _nightBounce = NightLook.Bounce;
    /// <summary>
    /// Detalle del terreno al volar (multiplica a qué distancia se parten
    /// los parches): más alto, montañas lejanas más definidas.
    /// </summary>
    public const double _flightDetail = 1.5;
    /// <summary>
    /// Ancho del brillo del sol en la neblina (`pow(cos, e)`; el motor trae
    /// 8, `iluminacion.md` §3).
    /// </summary>
    public const double SunScatterExponent = 3.0;
    /// <summary>`--neblina-plana`: la neblina pareja de antes (comparar en fotos).</summary>
    public static bool FlatHaze = false;
    /// <summary>
    /// En Windows (GLES), 2 cuadros en vuelo en vez de 1: con 1, flutter_scene
    /// daba por «atrasada» a la GPU hasta que el aviso de que terminó volvía
    /// al hilo principal, y si el cuadro pesado se pasaba del vsync el
    /// siguiente no se dibujaba (7–30 % salteados con la GPU libre;
    /// `rendimiento.md` §4.7). `WL_VUELO` lo cambia para medir.
    /// </summary>
    public readonly global::Worldloom.Motor.Scene Scene = _newScene();
    /// <summary>Lo que la UI necesita redibujar sin reconstruir la escena.</summary>
    public readonly ValueNotifier<ViewMode> Mode = new ValueNotifier<ViewMode>(ViewMode.Flight);
    public readonly ValueNotifier<(double Altitude, string Bird, bool BirdComing, bool InUpdraft, double MaxSpeed, bool Mounted, double Speed, string State)?> Hud = new ValueNotifier<(double Altitude, string Bird, bool BirdComing, bool InUpdraft, double MaxSpeed, bool Mounted, double Speed, string State)?>(null);
    /// <summary>Cuadros por segundo, promediados cada medio segundo. La meta es 60.</summary>
    public readonly ValueNotifier<double> Fps = new ValueNotifier<double>(0.0);
    /// <summary>
    /// Calidad gráfica (`render_quality.md`): el modo elegido y la escala
    /// de resolución del 3D que resulta (1 = nativa).
    /// </summary>
    public readonly ValueNotifier<global::Worldloom.Features.World.Domain.QualityMode> QualityMode = new ValueNotifier<global::Worldloom.Features.World.Domain.QualityMode>(global::Worldloom.Features.World.Domain.QualityMode.Auto);
    public readonly ValueNotifier<double> RenderScale = new ValueNotifier<double>(1.0);
    public AutoQuality _autoQuality = new AutoQuality();
    /// <summary>
    /// Si la variante «completa» de los shaders lit ya está compilada. Solo
    /// la usa la oclusión ambiental (calidad Alta); las demás calidades
    /// dibujan con la variante liviana y no la precompilan al abrir
    /// (`rendimiento.md` §7.0: ~1/3 menos de carga).
    /// </summary>
    public bool _fullTierWarm = false;
    public bool _warmingFull = false;
    /// <summary>Hondo en la cueva, la resolución queda entera (ver [_applyScale]).</summary>
    public bool _caveScaleHeld = false;
    /// <summary>
    /// El cuadro más lento del último medio segundo, en milisegundos: el
    /// promedio de FPS esconde los tirones (un cuadro de 80 ms se siente).
    /// </summary>
    public readonly ValueNotifier<double> WorstFrameMs = new ValueNotifier<double>(0.0);
    public double _worst = 0.0;
    public long _frames = 0;
    public double _frameTime = 0.0;
    public OrbitCameraController Orbit;
    public bool _underwater = false;
    /// <summary>El mar apagado para medir (`WL_SIN` con «mar»).</summary>
    public bool _seaOff = false;
    public global::Worldloom.Features.Sky.Domain.CloudField _cloudField;
    public CloudRenderer _clouds;
    public bool _cloudsOff = false;
    public bool _cloudsShown = true;
    public WindLines _wind;
    public WindWispsRenderer _wisps;
    /// <summary>Los cúmulos gigantes del horizonte (`clouds.md` §18).</summary>
    public global::Worldloom.Features.Sky.Presentation.TowerRenderer _towers;
    /// <summary>Hojas y briznas que vuelan con el viento (`clima.md` §11.6).</summary>
    public LeafDriftRenderer _leaves;
    public GrassRenderer _grass;
    public bool _grassV1InScene = false;
    /// <summary>
    /// Hierba v2 (`grass_v2.md`), en prueba al lado de la de siempre: la
    /// tecla G alterna entre las dos para compararlas.
    /// </summary>
    public GrassTilesRenderer _grassTiles;
    public long _helperWaited = 0;
    public long _helperTaken = 0;
    public readonly ValueNotifier<bool> GrassV2 = new ValueNotifier<bool>(true);
    public SceneryRenderer _scenery;
    public RockPhoto _rockPhoto;
    public CloudPhoto _cloudPhoto;
    public WindPhoto _windPhoto;
    public SkyPhoto _skyPhoto;
    /// <summary>
    /// Materiales de otros sistemas con la luz de la escenografía (las
    /// piezas de las bases, `construccion.md` §11).
    /// </summary>
    public readonly DartList<PreprocessedMaterial> _sharedLook = new DartList<PreprocessedMaterial>();
    /// <summary>Arcos, cascadas y lagos de montaña (`worldgen.md` §13).</summary>
    public LandmarkRenderer _landmarks;
    /// <summary>Qué tan metida está la cámara en una nube, de 0 a 4.</summary>
    public double _cloudInside = 0.0;
    public double _cloudFog = 0.0;
    public double _underFog = 0.0;
    /// <summary>
    /// Bajo techo de roca (`picar.md` §13): 0 al aire, 1 hondo en una
    /// cueva o un túnel. Lo pone el pico cada cuadro; sin sol ni cielo, la
    /// antorcha es la luz.
    /// </summary>
    public double Underground = 0.0;
    /// <summary>
    /// Lo mismo bajo el techo de una mazmorra (`mazmorras.md` §2.2). Lo pone
    /// el controlador de las mazmorras.
    /// </summary>
    public double DungeonDark = 0.0;
    public double _cover = 0.0;
    /// <summary>
    /// Hondo en las cuevas de ruido (`cuevas_v2.md` §5): 0 cerca del suelo,
    /// 1 a más de 14 u bajo él. Lo pone el pico; con él la neblina se vuelve
    /// oscura y cierra la vista donde terminan las secciones cargadas.
    /// </summary>
    public double DeepCave = 0.0;
    /// <summary>
    /// Bajo tierra, lo que está del otro lado de la roca no se dibuja y vive a
    /// paso lento (`cuevas_v2.md` §15.7): en lo hondo, todo lo que quede 10 u más
    /// arriba; en la garganta, lo que no puede asomar por la boca (la garganta
    /// sube a 0,42: por ella solo se ve entre 0,17 y 0,9 de pendiente).
    /// </summary>
    public bool BehindRock(Vector3 p)
    {
        if (Underground < 0.5 || CaveDepth < 4) return false;
        double r = CameraPosition.Length, up = p.Length - r;
        if (up > 10 && DeepCave > 0.5) return true;
        if (up < 3) return false;
        double far = System.Math.Sqrt(System.Math.Max(0.0, p.DistanceTo(CameraPosition) * p.DistanceTo(CameraPosition) - up * up));
        return up < 0.17 * far || up > 0.9 * far;
    }
    /// <summary>
    /// Cuánto está la cámara bajo el suelo natural (u; negativo, arriba).
    /// Lo pone el pico 4 veces por segundo; con él se esconde la hierba bajo
    /// tierra (`grass_v2.md`, «Bajo tierra»).
    /// </summary>
    public double CaveDepth = 0.0;
    /// <summary>
    /// Si el viajero va bajo tierra (lo pone el pico): la cámara de 3.ª no
    /// se sube al suelo de afuera y la frena la densidad de la cueva
    /// (`cuevas_v2.md` §7).
    /// </summary>
    public System.Func<bool> CameraBuried;
    public double _deep = 0.0;
    public double _underDepth = 0.0;
    public double _underSurface = 0.0;
    public readonly Vector4 _underSent = new Vector4(default(Vector4.CtorZero));
    public long _celVersion = -1;
    /// <summary>Reloj del mundo (olas, y más adelante el día y la noche).</summary>
    public double _time = 0.0;
    public CameraComponent _orbitCamera;
    public FollowCamera _followCamera;
    public readonly TravelerModel _traveler = new TravelerModel();
    /// <summary>El ave dibujada (se rehace al cambiar de ave, tecla B).</summary>
    public BirdModel _birdModel;
    public long _birdSeed = 0;
    /// <summary>Marcas sobre la imagen; [project] las pasa a la pantalla.</summary>
    public readonly ValueNotifier<(Vector3 BirdComing, Vector3 MountPrompt, DartList<(Vector3 At, double Far, string Name)> Tags)> Marks = new ValueNotifier<(Vector3 BirdComing, Vector3 MountPrompt, DartList<(Vector3 At, double Far, string Name)> Tags)>((BirdComing: (Vector3)(null), MountPrompt: (Vector3)(null), Tags: new DartList<(Vector3 At, double Far, string Name)>()));
    /// <summary>Cada cuadro, tras la física: [dt] del cuadro.</summary>
    public System.Action<double> OnFrame;
    /// <summary>Plumas y santuarios (`coop_loop.md` §2, §4): su cuadro y marcas.</summary>
    public System.Action<double> OnLoopFrame;
    /// <summary>
    /// Recursos, fogatas y noche (`recursos.md`): su cuadro, tras las poses
    /// del viajero; y dónde reaparecer (dirección y hacia dónde mirar).
    /// </summary>
    public System.Action<double> OnCampFrame;
    /// <summary>Criaturas del Códice (`criaturas.md`): su cuadro y sus marcas.</summary>
    public System.Action<double> OnCreatureFrame;
    /// <summary>Las bases y la construcción (`construccion.md`), cada cuadro.</summary>
    public System.Action<double> OnBuildFrame;
    /// <summary>La música (`audio.md` §8), cada cuadro.</summary>
    public System.Action<double> OnMusicFrame;
    public System.Func<DartList<(Vector3 At, double Far, string Name)>> CreatureTags;
    /// <summary>Aldeas, liga y legendarios (`aldeas_y_liga.md`): su cuadro y marcas.</summary>
    public System.Action<double> OnVillageFrame;
    /// <summary>
    /// La tortuga colosal (`colosales.md` §7), cada cuadro, antes de la
    /// física (§12.6.3).
    /// </summary>
    public System.Action<double> OnColossusFrame;
    /// <summary>
    /// Las balsas (`balsa_y_viento.md` §6): se mueven y llevan a quien va
    /// encima antes de la física, como los titanes.
    /// </summary>
    public System.Action<double> OnRaftFrame;
    /// <summary>Quien lleva la espadilla: se queda con los controles de caminar.</summary>
    public System.Func<FlightInput, FlightInput> Helm;
    /// <summary>
    /// La salvaje que aguantas encima (`doma_ganada.md`): recibe tus teclas
    /// y devuelve por dónde corre ella (con [FlightInput.walk] puesto).
    /// </summary>
    public System.Func<FlightInput, double, FlightInput> WildHelm;
    /// <summary>El agarre en la prueba (null: la estamina de siempre).</summary>
    public double? WildGrip;
    public bool WildSlipping = false;
    /// <summary>La tecla, el agarre y la calma de la prueba (null: ninguna).</summary>
    public readonly ValueNotifier<global::Worldloom.Features.Creatures.Domain.WildCue> WildCue = new ValueNotifier<global::Worldloom.Features.Creatures.Domain.WildCue>(null);
    /// <summary>
    /// El mapa, la cartografía y el catalejo (`mapa_y_marcas.md`), cada
    /// cuadro.
    /// </summary>
    public System.Action<double> OnMapFrame;
    public System.Func<DartList<(Vector3 At, double Far, string Name)>> VillageTags;
    /// <summary>Quién fabrica qué en las estaciones (`granja.md` §9.7).</summary>
    public System.Func<DartList<(Vector3 At, double Far, string Name)>> FarmTags;
    public System.Func<(Vector3, Vector3)?> SpawnSpot;
    /// <summary>
    /// Hacia dónde mira el viajero al aparecer sin fogata ni cama (null: de
    /// lado al sol, como siempre): el claro de práctica mientras dure el
    /// circuito (`tutorial_combate.md` §2.1).
    /// Recibe dónde aparece: aún no hay viajero ([localState]).
    /// </summary>
    public System.Func<Vector3, Vector3> SpawnLookAt;
    /// <summary>
    /// Cámara libre de la fase 9: mezcla [amount] (0..1) hacia [eye] mirando
    /// hacia [view] (`construccion.md` §5).
    /// Para los guiones de fotos: una cámara fija (ojo, a dónde mira) que
    /// gana a cualquier [followOverride] (la cámara libre de construcción
    /// la soltaba cada cuadro). Null: nada.
    /// </summary>
    public (Vector3, Vector3)? PhotoCam;
    public double _slowLeft = 0.0;
    public double _slowScale = 1.0;
    /// <summary>Lo que la cámara tenía a pie antes de montar (para volver al bajar).</summary>
    public readonly RideCameraMode _rideCamera = new RideCameraMode();
    /// <summary>
    /// La brisa de las plumas (`fauna_por_planeta.md` §5): sube el vuelo
    /// de cualquier montura voladora (el ave, y las que planean).
    /// </summary>
    public double BoostScale = 1.0;
    /// <summary>
    /// La brisa de las plumas (`fauna_por_planeta.md` §5): sube el vuelo
    /// de cualquier montura voladora (el ave, y las que planean).
    /// </summary>
    public double TopSpeedScale = 1.0;
    /// <summary>
    /// El equipo del ave y el de la montada (§5) que no es estamina: × de
    /// lo que cae planeando y × del nado. Los ponen la obra y las criaturas.
    /// </summary>
    public double BirdGlideScale = 1.0;
    /// <summary>
    /// El equipo del ave y el de la montada (§5) que no es estamina: × de
    /// lo que cae planeando y × del nado. Los ponen la obra y las criaturas.
    /// </summary>
    public double CreatureGlideScale = 1.0;
    /// <summary>
    /// El equipo del ave y el de la montada (§5) que no es estamina: × de
    /// lo que cae planeando y × del nado. Los ponen la obra y las criaturas.
    /// </summary>
    public double CreatureSwimScale = 1.0;
    /// <summary>La montada vuela o planea (la brisa también la sube).</summary>
    public bool CreatureFlies = false;
    /// <summary>
    /// Lo que comieron tu montura y tu compañera (`pesca_y_cocina.md`
    /// §6.5): la rapidez montada la lee aquí; la pelea y, cuando exista, la
    /// estamina de las monturas, también.
    /// </summary>
    public readonly global::Worldloom.Features.Cooking.Domain.CreatureMeals CreatureMeals = new global::Worldloom.Features.Cooking.Domain.CreatureMeals();
    /// <summary>
    /// La estamina de la montura (`loop_criaturas.md` §4.2): solo mueve el
    /// boost de Shift; sin ella se va a la velocidad normal.
    /// </summary>
    public readonly global::Worldloom.Features.Mount.Domain.MountStamina MountStamina = new global::Worldloom.Features.Mount.Domain.MountStamina();
    /// <summary>
    /// Lo que el equipo cambia de la estamina: el del ave lo pone la
    /// construcción; el de la criatura montada, las criaturas.
    /// </summary>
    public StaminaGear BirdStaminaGear = StaminaGear.None;
    public StaminaGear CreatureStaminaGear = StaminaGear.None;
    /// <summary>Lo mismo por el aire (`criaturas.md` §20.11): las de alas chicas se cansan antes.</summary>
    public StaminaGear CreatureAirGear = StaminaGear.None;
    /// <summary>Para el arco de la derecha de la mira (null: no se monta).</summary>
    public readonly ValueNotifier<global::Worldloom.Features.Mount.Domain.MountStaminaHud> MountStaminaHud = new ValueNotifier<global::Worldloom.Features.Mount.Domain.MountStaminaHud>(null);
    /// <summary>
    /// Dónde está tu compañera de afuera (null: no hay o la montas) y su
    /// nombre; lo pone la fase de criaturas cada cuadro. [companionAte] la
    /// hace comer (gesto) cuando le das un plato.
    /// </summary>
    public Vector3 CompanionAt;
    public string CompanionName;
    public System.Action CompanionAte;
    public readonly WakeEmitter _riderWake = new WakeEmitter();
    public readonly WakeEmitter _birdWake = new WakeEmitter();
    // ── Sonidos del ave y del agua (`audio.md` §10.9) ─────────────────
    public readonly WingSounds _wings = new WingSounds();
    public readonly SplashGate _birdSplash = new SplashGate();
    public readonly SplashGate _riderSplash = new SplashGate();
    public WeatherRig _weather;
    /// <summary>Cambió nuestra ave (tecla B).</summary>
    public System.Action<long> OnBirdChanged;
    /// <summary>Nombres sobre los otros jugadores.</summary>
    public System.Func<DartList<(Vector3 At, double Far, string Name)>> NameTags;
    /// <summary>
    /// Lo de los demás que aparta las nubes (`clouds.md` §4.1): sus
    /// jugadores y aves, con [cloudMoversOf]. Cada PC dibuja los huecos con
    /// las posiciones que ya recibe; no se manda nada nuevo.
    /// </summary>
    public System.Func<IEnumerable<(object Id, Vector3 Position, double Size)>> CloudMovers;
    /// <summary>
    /// Techos para la lluvia (`clima.md` §10.11): cada feature pone el suyo
    /// (el picado, la construcción, los pueblos). Para una dirección desde
    /// el centro del planeta, el radio de lo sólido más alto de esa columna
    /// (null: nada). Bajo eso no caen gotas ni salpica el suelo.
    /// </summary>
    public readonly DartMap<object, System.Func<Vector3, double?>> RainRoofs = new DartMap<object, System.Func<Vector3, double?>>();
    /// <summary>
    /// Los anillos de [waterRipples] para los lagos y el agua de celdas
    /// (`water.md` §11): se arman una vez por cuadro.
    /// </summary>
    public readonly global::Worldloom.Features.Planet.Presentation.RippleUniforms RippleUniforms = new global::Worldloom.Features.Planet.Presentation.RippleUniforms();
    /// <summary>
    /// Más cosas que pisan la nieve (criaturas, `clima.md` §10.8): las pone
    /// su controlador. El viajero, su ave y los demás jugadores ya van.
    /// </summary>
    public System.Func<IEnumerable<(bool Grounded, object Id, Vector3 Position, double Width)>> SnowWalkers;
    /// <summary>Invitado: lleva la hora del mundo hacia la del anfitrión.</summary>
    public WorldClockSync ClockSync;
    /// <summary>Lugar al aparecer: cada jugador un poco al lado del anterior.</summary>
    public long SpawnSlot = 0;
    /// <summary>
    /// Cuánto oscurece la sombra del titán del cielo donde está la cámara
    /// (0 a 1; lo pone el controlador de titanes, `colosales.md` §12.3):
    /// apaga los rayos de sol del aire.
    /// </summary>
    public double TitanShade = 0.0;
    /// <summary>Lo que la cámara puede ver en este cuadro (`rendimiento.md` §10.15).</summary>
    public global::Worldloom.Features.Planet.Domain.ViewCone ViewCone;
    public SkyRig _sky;
    public Node _orbitNode;
    public TerrainRenderer _terrain;
    public OceanRenderer _ocean;
    public ThermalRenderer _thermals;
    public PlanetConfig _config;
    public TerrainSampler _sampler;
    public PlanetFlightWorld _world;
    /// <summary>El viajero y su ave (`mount.md`).</summary>
    public Ride _ride;
    /// <summary>
    /// Lo que se dibuja: entre los dos últimos pasos de la física
    /// ([_simPrev] y [_sim]), así se ve suave a cualquier FPS.
    /// </summary>
    public RideState _view;
    /// <summary>
    /// La física corre a paso fijo (120 Hz), nunca atada a los FPS
    /// (`flight.md`, «Física a paso fijo»).
    /// </summary>
    public RideState _sim;
    public RideState _simPrev;
    public readonly FixedStep _clock = new FixedStep();
    /// <summary>
    /// Un toque de la acción o de E en un cuadro sin pasos de física no se
    /// pierde: lo recibe el paso siguiente.
    /// </summary>
    public bool _actionLatch = false;
    public bool _interactLatch = false;
    /// <summary>
    /// La E de [_interactLatch] va al ave bajo el punto de mira (`mount.md`
    /// §15.7): solo así la monta.
    /// </summary>
    public bool _interactAimed = false;
    /// <summary>X: llamar al ave en el siguiente paso (`mount.md` §15).</summary>
    public bool _callLatch = false;
    /// <summary>Ctrl (o LT): esquivar en el siguiente paso de la física.</summary>
    public bool _dodgeLatch = false;
    /// <summary>La vida del jugador (`loop_criaturas.md` §14.1).</summary>
    public readonly global::Worldloom.Features.Player.Domain.Health Health = new global::Worldloom.Features.Player.Domain.Health();
    /// <summary>El hambre suave (`progresion_y_automatizacion.md` §3).</summary>
    public readonly PlayerHunger Hunger = new PlayerHunger();
    /// <summary>Hay una pelea mía (lo pone el combate): el hambre baja más.</summary>
    public bool Fighting = false;
    /// <summary>Corre a pie con Shift (lo último que pidió el paso de la física).</summary>
    public bool _runningOnFoot = false;
    /// <summary>Vida (0..1) para el arco junto a la mira; solo cambia si cambia.</summary>
    public readonly ValueNotifier<double> HealthFraction = new ValueNotifier<double>(1.0);
    /// <summary>
    /// Blanco de la pantalla al quedarse sin vida (0..1): sube, reaparece
    /// en blanco y baja.
    /// </summary>
    public readonly ValueNotifier<double> Whiteout = new ValueNotifier<double>(0.0);
    /// <summary>Segundos desde que se quedó sin vida (negativo: no está muriendo).</summary>
    public double _deathT = -1.0;
    // ── Lo que tapa el terreno (`rendimiento.md` §10.11) ───────────────
    public TerrainOcclusion _occlusion;
    public double _settledClock = 0.0;
    public Vector3 _settledAt;
    public bool _disposed = false;
    public bool _loadingPlanet = false;
    /// <summary>Qué está haciendo la carga ahora (para la pantalla de carga).</summary>
    public readonly ValueNotifier<string> LoadStage = new ValueNotifier<string>("Generando el mundo…");
    /// <summary>Cuánto tardó cada etapa de la última carga, en ms (`--medir`).</summary>
    public readonly DartMap<string, long> LoadTimes = new DartMap<string, long>();
    public readonly DartStopwatch _loadWatch = new DartStopwatch();
    /// <summary>
    /// Compila de una vez, en la pantalla de carga, todos los shaders que el
    /// juego puede necesitar. Sin esto el motor los compilaba la primera vez
    /// que algo salía en pantalla (en OpenGL, en el hilo de dibujo): al volar
    /// y darse vuelta o picar al agua, un cuadro de más de 1 s (el contador
    /// marcaba 1 FPS). Con las dos variantes de luz (con y sin oclusión
    /// ambiental). Dos pasadas: la primera espera los shaders que el motor
    /// carga a pedido y no compila nada (con una sola, el primer cuadro del
    /// juego tardaba 18 s).
    /// Cosas que no están en la escena al cargar pero se verán después (la
    /// burbuja de aire): se precompilan igual, así no dan un tirón
    /// la primera vez.
    /// </summary>
    public readonly DartList<Node> WarmUpExtras = new DartList<Node>();
    /// <summary>
    /// Corre el cuadro de una fase sin que un error suyo congele todo el
    /// juego (pasó: un NaN en la fauna dejó el juego en 0 FPS). El error se
    /// anota una vez por sistema y el resto sigue.
    /// </summary>
    public readonly DartSet<string> _failed = new DartSet<string>();
    /// <summary>
    /// El hilo de Viento del viajero (planear a pie), o null si no lo tiene
    /// (`santuarios_y_mazmorras.md` §3.1); lo pone el telar.
    /// </summary>
    public GlideLevel FootGlide;
    public bool _onSwimMount = false;
    /// <summary>Montado en una criatura: el viajero va sentado a horcajadas.</summary>
    public bool _onCreature = false;
    /// <summary>
    /// Rebote de la montura bajo el jinete (u, lo da el cuerpo de la
    /// criatura cada cuadro): solo se dibuja, la física no lo ve.
    /// </summary>
    public double CreatureBob = 0.0;
    /// <summary>
    /// Montado en una criatura: de dónde dice la física que va el jinete a
    /// la silla real sobre su columna (`criaturas.md` §7.3.1), con el
    /// cabeceo y el alabeo del lomo. Lo pone el controlador de criaturas
    /// cada cuadro; solo se dibuja.
    /// </summary>
    public readonly Vector3 CreatureSeatShift = new Vector3(default(Vector3.CtorZero));
    public double CreatureSeatPitch = 0.0;
    public double CreatureSeatBank = 0.0;
    /// <summary>Grosor del lomo montado (u), para abrir las piernas del jinete.</summary>
    public double CreatureGirth = 0.0;
    /// <summary>
    /// Apoyos de las patas de la montura de ahora desde que salió y su
    /// tamaño (`audio.md` §10.2): cada pisada suena cuando la pata toca
    /// el suelo, con el ritmo de su andar («ta-ta-tam» al galope).
    /// </summary>
    public long CreatureTouchdowns = 0;
    public double CreatureSize = 1.0;
    /// <summary>Lo que va el jinete sobre las patas de su criatura (u).</summary>
    public double CreatureSeat = 0.0;
    /// <summary>
    /// El corte del cuerpo bajo la silla (`CreatureBody.rideSection`): las
    /// piernas del jinete a horcajadas (`criaturas.md` §7.3.7).
    /// </summary>
    public DartList<(double, double, double)> CreatureSection = new DartList<(double, double, double)>();
    /// <summary>
    /// Montado en una criatura: el tamaño de la cámara en 3.ª persona
    /// (`MountCamera.sizeFor`, `criaturas.md` §7.3.3) y lo alto de su
    /// cabeza (para que la vista en 1.ª pase por encima). Los pone el
    /// controlador de criaturas.
    /// </summary>
    public double CreatureCameraSize = 0.0;
    public Vector3 CreatureHeadTop;
    /// <summary>Dónde dibuja la física al jinete este cuadro (antes de la silla).</summary>
    public readonly Vector3 RiderDrawBase = new Vector3(default(Vector3.CtorZero));
    /// <summary>
    /// Salvaje, domada o descansando (`mount.md` §16). Se conserva al
    /// reaparecer; en `--medir` siempre domada.
    /// </summary>
    public global::Worldloom.Features.Mount.Domain.BirdStatus _birdStatus = global::Worldloom.Features.Mount.Domain.BirdStatus.Tame;
    public Vector3 _nest;
    public bool _simReady = false;
    /// <summary>
    /// Segundos en que caer no duele: te tiró una salvaje, y desde el lomo
    /// de una gigante hay 2 u hasta el suelo.
    /// </summary>
    public double _softFall = 0.0;
    public Vector3 _startDir;
    /// <summary>
    /// El modo del Códice de la próxima carga (lo pone el coop: el del
    /// anfitrión).
    /// </summary>
    public CodexMode NextCodexMode;
    public PerfMeasurement _measure;
    /// <summary>
    /// Hora local (0–24) donde está el viajero; se actualiza 2 veces por
    /// segundo (para el selector de hora).
    /// </summary>
    public readonly ValueNotifier<double> Hour = new ValueNotifier<double>(7.5);
    public long _autoFrame = 0;
    public double _autoClock = 0.0;
    /// <summary>
    /// Al viajero lo llevó [carry] (el lomo de un titán): la compañera que
    /// va parada en el mismo lomo se mueve igual (`criaturas.md` §7.1.1).
    /// </summary>
    public System.Action<Vector3> OnCarried;
    /// <summary>
    /// Los lomos de los titanes avanzaron un paso (`colosales.md` §12.6.4):
    /// [motion] dice cuánto se movió el punto del lomo bajo `p` (null si `p`
    /// no va parado en uno, hasta `above` u sobre él). Las criaturas lo usan
    /// para ir firmes encima, vaya el viajero o no.
    /// </summary>
    public System.Action<System.Func<Vector3, double, Vector3>> OnDecksMoved;
    /// <summary>
    /// Cuánto camina el viajero (`combate.md` §4: cargar, bloquear o
    /// tensar el arco frenan; la cota de escamas también). La pone el
    /// combate cada cuadro.
    /// </summary>
    public double WalkScale = 1.0;
    /// <summary>
    /// Si se corrió a pie en el cuadro. Correr no gasta estamina
    /// (`combate.md` §4.1, dueño 2026-12-09): siempre se puede.
    /// </summary>
    public bool RunningOnFoot = false;
    /// <summary>Agacharse (`primera_persona.md` §10): la C mantenida lo pide.</summary>
    public bool CrouchHeld = false;
    /// <summary>
    /// Solo modos de foto (`--foto-doma`): camina o nada hacia [debugWalk]
    /// (en el mundo), con Shift si [debugBoost], como con el teclado.
    /// </summary>
    public Vector3 DebugWalk;
    public bool DebugBoost = false;
    /// <summary>
    /// Solo modos de foto (`--foto-correr`): Espacio mantenido y la física
    /// en cámara lenta (× [debugTimeScale]) para fotografiar la rodada.
    /// </summary>
    public bool DebugJump = false;
    public double DebugTimeScale = 1.0;
    /// <summary>
    /// Solo modos de foto (`--foto-vuelo`, `criaturas.md` §20): en el aire,
    /// estas teclas en vez de las del jugador (cabeceo, giro, Espacio y
    /// Shift), sin invertir ni seguir a la cámara.
    /// </summary>
    public FlightInput DebugAir;
    public readonly global::Worldloom.Features.Player.Domain.Crouch Crouch = new global::Worldloom.Features.Player.Domain.Crouch();
    /// <summary>
    /// Alto de lo que te tapa en un punto (pasto alto, arbusto); lo pone
    /// el campamento.
    /// </summary>
    public System.Func<Vector3, double> CoverAt;
    /// <summary>Cuánto duele una caída (`combate.md` §6: el manto de plumas, ×0,5).</summary>
    public double FallScale = 1.0;
    /// <summary>Cuánto se cae a pie (§14.1).</summary>
    public readonly global::Worldloom.Features.Player.Domain.FallMeter FallMeter = new global::Worldloom.Features.Player.Domain.FallMeter();
    /// <summary>Lo que cayó en el último aterrizaje a pie (u), para las fotos.</summary>
    public double LastFallDrop = 0.0;
    /// <summary>
    /// Sin vida: blanco suave, reaparece en el punto de reaparición (por
    /// ahora el prado inicial; con las fogatas, la última, §9.6) sin perder
    /// nada, y el blanco se va.
    /// Cuánto suben los ojos sobre la cabeza del ave (suavizado).
    /// </summary>
    public double _eyeLift = 0.0;
    /// <summary>
    /// Un paso de simulación; lo llama la vista en cada cuadro.
    /// Lo que pidió el jugador en el último cuadro (para las escaleras de
    /// mano de las casas de aldea).
    /// </summary>
    public FlightInput LastInput = new FlightInput();
    /// <summary>Las partes del último cuadro (ms; ver [lastLaps] arriba).</summary>
    public readonly DartMap<string, double> LastLaps = new DartMap<string, double>();
    public readonly DartMap<string, double> _hitchPrev = new DartMap<string, double>();
    public double _hitchPrevTick = 0.0;
    public double _worstTick = 0.0;
    // TEMPORAL
    public double _censusAt = 0.0;
    public readonly NodeCensus _nodeCensus = new NodeCensus();
    public bool _nodeCensusPending = false;
    public long _visitsSeen = 0;
    public long _pacedSeen = 0;
    // TEMPORAL: lo peor de cada parte del cuadro en el último medio segundo.
    public readonly DartStopwatch _lapWatch = new DartStopwatch();
    public readonly DartMap<string, double> _laps = new DartMap<string, double>();
    /// <summary>Lo de este cuadro (para `--medir`).</summary>
    public DartMap<string, double> _frameLaps = new DartMap<string, double>();
    public DartMap<string, double> _prevLaps = new DartMap<string, double>();
    public readonly DartMap<string, double> _prevTickLaps = new DartMap<string, double>();
    public double _prevTickMs = 0.0;
    public DartMap<string, long> _churnPrev = new DartMap<string, long>();
    /// <summary>Suma y cuenta del tick y del render para [MemLog].</summary>
    public readonly DartList<double> _memTick = DartList<double>.Of(new double[] { 0.0, 0.0 });
    /// <summary>Suma y cuenta del tick y del render para [MemLog].</summary>
    public readonly DartList<double> _memRender = DartList<double>.Of(new double[] { 0.0, 0.0 });
    /// <summary>
    /// El tráiler (`trailer.md` §4): cada cuadro, antes de la física, sus
    /// controles (null: los del teclado).
    /// </summary>
    public System.Func<double, FlightInput> ScriptInput;
    /// <summary>
    /// Apaga el espejo de los lagos (`water.md` §14): para medir cuánto
    /// cuesta (`--espejo`).
    /// </summary>
    public bool LakeMirrorOff = false;
    /// <summary>
    /// El agua del mar como antes de `water.md` §14.5 (sin los árboles de
    /// la orilla en el reflejo ni el piso del Fresnel), para comparar.
    /// </summary>
    public bool SeaMirrorOld = false;
    public readonly DartList<(BirdModel, BirdState)> _gallery = new DartList<(BirdModel, BirdState)>();
    public double _galleryClock = 0.0;
    public double _demoClock = 0.0;
    public long _demoBirds = 0;
    public long _demoStage = 0;
    public readonly GrassTrail _grassTrail = new GrassTrail();
    public Vector3 _lastGrassPlayer;
    public bool _oldGrassLoading = false;

    public static global::Worldloom.Motor.Scene _newScene()
    {
        var scene = new global::Worldloom.Motor.Scene();
        long? inFlight = DartInt.TryParse(DartPlatform.Environment["WL_VUELO"] ?? "") ?? (DartPlatform.IsWindows ? (long?)(2L) : (long?)(null));
        if (inFlight is not null)
        {
            scene.MaxGpuFramesInFlight = inFlight.Value;
        }
        return scene;
    }

    /// <summary>Opciones avanzadas (`opciones_graficas.md`): si no son las de un perfil, Personalizada.</summary>
    public void SetGraphics(global::Worldloom.Features.Graphics.Domain.GraphicsOptions o)
    {
        global::Worldloom.Features.Graphics.Domain.GraphicsOptions.Current = o;
        SetQualityMode(global::Worldloom.Features.World.Domain.QualityMode.Parse(o.Profile), o.Distance);
    }

    /// <summary>Qué tantas luces a la vez.</summary>
    public global::Worldloom.Features.World.Domain.QualityMode LightTier => global::Worldloom.Features.Graphics.Domain.GraphicsOptions.Current.Lights switch
    {
        0 => global::Worldloom.Features.World.Domain.QualityMode.Low, 1 => global::Worldloom.Features.World.Domain.QualityMode.Medium, _ => global::Worldloom.Features.World.Domain.QualityMode.High,
    };

    /// <summary>La cámara gira sola (la medición de gráficos).</summary>
    public void Turn(double angle) => _followCamera?.Carry(angle);

    public void SetQualityMode(global::Worldloom.Features.World.Domain.QualityMode m, int? distance = null)
    {
        // `--medir`: la calidad la fija la medición (sin la automática). Con
        // `--calidad` sola, esa es la de arranque y los botones de los ajustes
        // la siguen cambiando (antes la dejaba fija: no respondían).
        if (MeasureQuality is var s1_ && s1_ is { } t2_ && t2_ is var q && Autopilot)
        {
            m = q;
        }
        var last = _look;
        if (m != global::Worldloom.Features.World.Domain.QualityMode.Custom)
        {
            global::Worldloom.Features.Graphics.Domain.GraphicsOptions.Current = global::Worldloom.Features.Graphics.Domain.GraphicsOptions.Of(m.EnumName) with { Distance = distance ?? (int)DrawDistance.Current.Index };
        }
        if (distance is { } far) DrawDistance.Current = DrawDistance.Values[far];
        var options = _look = global::Worldloom.Features.Graphics.Domain.GraphicsOptions.Current;
        bool changed = ((global::Worldloom.Features.World.Domain.QualityMode)(object)QualityMode.Value) != m || last != options;
        QualityMode.Value = m;
        // Hojas sueltas del roble (`vegetacion_matematica.md` §4): más lejos
        // solo en Alta.
        SceneryRenderer.LeafBand = SceneryRenderer.LeafBandFor(high: options.FineEdges);
        _autoQuality = new AutoQuality();
        _applyScale(options.Scale / 100.0);
        // Los efectos caros dependen del modo (no de la escala automática:
        // rearmarlos en pleno vuelo puede compilar shaders).
        if (changed && (_config is not null))
        {
            _setUpLook(((ViewMode)(object)Mode.Value));
            if (options.Contact)
            {
                _warmFullTier();
            }
        }
    }

    /// <summary>
    /// Al pasar a Alta en plena partida: compila la variante completa de a
    /// tandas (la ventana sigue respondiendo) y recién entonces enciende la
    /// oclusión ambiental, para que no congele un cuadro al despegar.
    /// </summary>
    public async Task _warmFullTier()
    {
        var camera = Scene.Camera;
        if (_fullTierWarm || _warmingFull || (camera is null))
        {
            return;
        }
        _warmingFull = true;
        _fullTierWarm = true;
        // para que el aspecto de vuelo pida el AO
        _setUpLook(ViewMode.Flight);
        await Scene.WarmUp(DartList<RenderView>.Of(new RenderView[] { new RenderView(camera: camera) }), includeOffscreen: true, allShadingTiers: true, sliceBudget: _warmUpSlice);
        _warmingFull = false;
        _setUpLook(((ViewMode)(object)Mode.Value));
    }

    /// <summary>
    /// Hojas al viento (`clima.md` §11.6): del mundo de ahora; se arman
    /// la primera vez y de nuevo si cambia el planeta.
    /// </summary>
    public void _updateLeaves(double step)
    {
        var weather = _weather;
        if (weather is null)
        {
            return;
        }
        var leaves = _leaves;
        if ((leaves is null) || (!D.Identical(leaves.World, _world)))
        {
            if (leaves is not null)
            {
                Scene.Remove(leaves.Root);
            }
            leaves = _leaves = D.Also(new LeafDriftRenderer(_world), o3_ => { o3_.Low = D.R(RenderScale.Value) <= 0.6; });
            Scene.Add(leaves.Root);
        }
        leaves.Update(step, camera: _cameraPosition, wind: weather.Wind, gustAt: (Vector3 p) => weather.WindGustAt(p, _time), light: _sky.Daylight + 0.3 * _sky.Moonlight * (1L - _sky.Daylight), visible: ((ViewMode)(object)Mode.Value) == ViewMode.Flight);
    }

    public void _applyScale(double scale)
    {
        scale *= RenderScaleFactor;
        RenderScale.Value = scale;
        if (_leaves is { } t4_) t4_.Low = scale <= 0.6;
        if (_clouds is { } t5_) t5_.StepScale = _cloudStep;
    }

    global::Worldloom.Features.Graphics.Domain.GraphicsOptions _look;
    /// <summary>En Automática, según la resolución; si no, lo elegido.</summary>
    double _cloudStep => ((global::Worldloom.Features.World.Domain.QualityMode)(object)QualityMode.Value) == global::Worldloom.Features.World.Domain.QualityMode.Auto ? QualityLevels.CloudStepFor(D.R(RenderScale.Value)) : global::Worldloom.Features.Graphics.Domain.GraphicsOptions.Current.CloudStep;

    public LeafDriftRenderer Leaves
    {
        get => _leaves;
    }

    /// <summary>
    /// La hierba v2 (null hasta cargar): el picado esconde sus teselas
    /// sobre los trozos de voxels (`picar.md` §5).
    /// </summary>
    public GrassTilesRenderer GrassTiles
    {
        get => _grassTiles;
    }

    public void ToggleGrass()
    {
        GrassV2.Value = !((bool)(object)GrassV2.Value);
    }

    /// <summary>Suma [m] a la luz de la escenografía: cámara, sol, cel y nubes.</summary>
    public void ShareSceneryLook(PreprocessedMaterial m)
    {
        if (_sharedLook.Contains(m))
        {
            return;
        }
        _sharedLook.Add(m);
        CelStyle.ApplyTo(m);
        var clouds = _cloudField;
        if (clouds is not null)
        {
            CloudShadowParamsLib.SetCloudShadowParams(m, clouds);
        }
    }

    /// <summary>
    /// [underground] con su fundido (0..1): cuánto techo de roca hay sobre
    /// la cámara ahora. Las luces locales lo usan como «está oscuro aquí»
    /// (`lighting.md`, «Luz de verdad»).
    /// </summary>
    public double Cover
    {
        get => _cover;
    }

    /// <summary>
    /// La cámara bajo el agua (`water.md` §6.2): cuánto (0..1, con su
    /// fundido), a qué hondura (u) y el radio de la superficie sobre ella.
    /// </summary>
    public double UnderwaterAmount
    {
        get => _smooth01(_underFog);
    }

    public double UnderwaterDepth
    {
        get => _underDepth;
    }

    public double UnderwaterSurface
    {
        get => _underSurface;
    }

    public BirdModel _bird
    {
        get => _birdModel;
    }

    /// <summary>Solo la vista gira [angle] (la salvaje dobla y tú con ella).</summary>
    public void TurnView(double angle)
    {
        _followCamera.Carry(angle);
    }

    /// <summary>La vista y el cuerpo giran [angle] con la cubierta.</summary>
    public void TurnWithDeck(double angle)
    {
        _followCamera.Carry(angle);
        foreach (var r in DartList<RideState>.Of(new RideState[] { _sim, _simPrev, _view }))
        {
            var f = r.Rider;
            var up = f.Position.Normalized();
            f.Forward = (f.Forward * System.Math.Cos(angle)) + (up.Cross(f.Forward) * System.Math.Sin(angle));
        }
    }

    /// <summary>El viajero (para las poses de talar y la antorcha) y la cámara.</summary>
    public TravelerModel Traveler
    {
        get => _traveler;
    }

    /// <summary>Lo alto de la cabeza del ave, en el mundo.</summary>
    public Vector3 BirdHeadTop(Vector3 up)
    {
        return _bird.HeadTop(up);
    }

    public Node CameraNode
    {
        get => _followCamera.Node;
    }

    /// <summary>El terreno ya se ve con todo su detalle (para grabar).</summary>
    public bool TerrainSettled
    {
        get => (_terrain is { } t6_ ? t6_.SettledAt(_cameraPosition) : default(bool?)) ?? false;
    }

    /// <summary>La cámara de la charla (`ui.md` §12.6), o null.</summary>
    public (Vector3 Eye, Vector3 View, double Amount)? TalkCam;
    bool _talkCamOn;

    public void FollowOverride(Vector3 eye, Vector3 view, double amount)
    {
        if (PhotoCam is var s7_ && s7_ is { } t8_ && t8_.Item1 is var e && t8_.Item2 is var at)
        {
            eye = e;
            var o9_ = (at - e);
            o9_.Normalize();
            view = o9_;
            amount = 1.0;
        }
        var o10_ = _followCamera;
        o10_.OverrideEye = eye;
        o10_.OverrideView = view;
        o10_.OverrideAmount = amount;
    }

    public double FirstPersonAmount
    {
        get => _followCamera.FirstPersonAmount;
    }

    /// <summary>1.ª o 3.ª persona a pie (para los guiones de fotos, como F3).</summary>
    public bool FirstPersonView
    {
        set
        {
            _followCamera.FirstPerson = @value;
        }
    }

    /// <summary>Cuánto mira abajo (+) o arriba (−) la cámara (rad).</summary>
    public double LookPitch
    {
        get => _followCamera.LookPitch;
    }

    /// <summary>El campo de visión vertical de la cámara (radianes).</summary>
    public double FovY
    {
        get => _followCamera.FovY;
    }

    /// <summary>
    /// Las manos de 1.ª persona encogidas hacia los ojos: plano cercano
    /// ajustado (`combate.md` §18.27).
    /// </summary>
    public bool HandsTucked
    {
        set
        {
            _followCamera.TightNear = @value;
        }
    }

    /// <summary>Sacudida de la cámara al golpear (`primera_persona.md` §3).</summary>
    public void CameraKick(double yaw, double pitch)
    {
        _followCamera.Kick(yaw, pitch);
    }

    /// <summary>Zoom leve al tensar el arco (0–1, `combate.md` §17.3).</summary>
    public double AimZoom
    {
        set
        {
            _followCamera.AimZoom = @value;
        }
    }

    /// <summary>Aumento del catalejo (1 = sin catalejo; `mapa_y_marcas.md` §6.2).</summary>
    public double ScopeZoom
    {
        set
        {
            _followCamera.Scope = @value;
        }
    }

    /// <summary>Hacia dónde mira la cámara (unitario; el rayo del catalejo).</summary>
    public Vector3 CameraLook
    {
        get => _followCamera.View;
    }

    /// <summary>
    /// Apuntar en 3.ª persona: la cámara sobre el hombro (`combate.md`
    /// §17.9).
    /// </summary>
    public double ShoulderAim
    {
        set
        {
            _followCamera.ShoulderAim = @value;
        }
    }

    /// <summary>
    /// Tensando el arco: la vista de 3.ª persona sube a la de los ojos
    /// (`combate.md` §5.0).
    /// </summary>
    public double AimLift
    {
        set
        {
            _followCamera.AimLift = @value;
        }
    }

    /// <summary>
    /// Pescando en 3.ª persona: la cámara sobre el hombro, más suave
    /// (`pesca_y_cocina.md` §4.2.12).
    /// </summary>
    public double FishingShoulder
    {
        set
        {
            _followCamera.FishingShoulder = @value;
        }
    }

    /// <summary>
    /// La cámara hacia el lado al que jalas el pez (`pesca_y_cocina.md`
    /// §4.2.10).
    /// </summary>
    public void CameraPull(double yaw, double roll)
    {
        var o11_ = _followCamera;
        o11_.PullYaw = yaw;
        o11_.PullRoll = roll;
    }

    /// <summary>La vista con peso del golpe (`combate.md` §18.11).</summary>
    public void CameraLean(double roll, double pitch, double push)
    {
        var o12_ = _followCamera;
        o12_.LeanRoll = roll;
        o12_.LeanPitch = pitch;
        o12_.LeanPush = push;
    }

    /// <summary>
    /// Que el mundo avance a [scale] del tiempo real durante [seconds]
    /// (0: parón de impacto; 0,25: cámara lenta del parry, `combate.md`
    /// §4.6). Si ya hay uno, gana el más largo y el más lento.
    /// </summary>
    public void SlowTime(double seconds, double scale)
    {
        if (Autopilot || seconds <= 0L)
        {
            return;
        }
        if (_slowLeft <= 0L)
        {
            _slowScale = 1.0;
        }
        _slowLeft = System.Math.Max(_slowLeft, seconds);
        _slowScale = System.Math.Min(_slowScale, D.Clamp((double)scale, 0.0, 1.0));
    }

    /// <summary>El mundo para consultar el suelo (plumas, santuarios).</summary>
    public PlanetFlightWorld FlightWorld
    {
        get => _world;
    }

    /// <summary>La semilla del planeta cargado (null antes de cargar).</summary>
    public long? PlanetSeed
    {
        get => (_config is { } t13_ ? ((long?)t13_.Seed) : default(long?));
    }

    /// <summary>La capa de nubes (null antes de cargar).</summary>
    public global::Worldloom.Features.Sky.Domain.CloudField CloudField
    {
        get => _cloudField;
    }

    /// <summary>
    /// Las ondas del agua (`water.md` §11): quien toque el agua llama
    /// `waterRipples.touch(posición, fuerza)` (o usa un [WakeEmitter]).
    /// </summary>
    public global::Worldloom.Features.Planet.Domain.WaterRipples WaterRipples
    {
        get => _world.Waves.Ripples;
    }

    /// <summary>Estelas y chapuzones del viajero y del ave (`water.md` §11.2).</summary>
    public void _touchWater(double step)
    {
        var ripples = _world.Waves.Ripples;
        Vector3 surface(Vector3 p)
        {
            var d = p.Normalized();
            d.Scale(_world.SurfaceRadius(d));
            return d;
        }
        void wake(WakeEmitter e, Vector3 p, bool inWater, double size)
        {
            var d = p.Normalized();
            // Lejos del agua (o muy arriba): nada que tocar.
            if (p.Length - _world.SeaRadius > 260L || (!_world.IsWater(d)))
            {
                e.Reset();
                return;
            }
            double h = p.Length - _world.SurfaceRadius(d);
            e.Step(step, p, h, inWater, ripples, size: size, surface: surface);
        }
        var bird = _sim.Bird.Body;
        wake(_birdWake, bird.Position, bird.InWater, _sim.Mounted ? 2.0 : 1.4);
        _splashSound(_birdWake, _birdSplash, step, bird.Position, 2.0);
        if (_sim.Mounted)
        {
            _riderWake.Reset();
        }
        else
        {
            // Buceando cuenta como fuera: al sumergirse y al salir, chapuzón
            // (`pesca_y_cocina.md` §5.4.1); bajo el agua, sin estela arriba.
            var r = _sim.Rider;
            wake(_riderWake, r.Position, r.InWater && (!r.IsDiving), 1.0);
            _splashSound(_riderWake, _riderSplash, step, r.Position, 1.0);
        }
        _wingSound(step);
    }

    public double PanTo(Vector3 p) => _panTo(p);

    /// <summary>De qué lado suena [p] (0 izquierda, 1 derecha).</summary>
    public double _panTo(Vector3 p)
    {
        var to = p - _cameraPosition;
        var look = CameraLook;
        var up = _cameraPosition.Normalized();
        return WorldSoundsLib.PanFor((X: to.X, Y: to.Y, Z: to.Z), (X: look.X, Y: look.Y, Z: look.Z), (X: up.X, Y: up.Y, Z: up.Z));
    }

    public void _splashSound(WakeEmitter e, SplashGate gate, double step, Vector3 p, double size)
    {
        (double Down, bool Entering)? s = e.Splash;
        if ((!gate.Step(step, s is not null)) || (s is null))
        {
            return;
        }
        var ev = WorldSoundsLib.SplashOf(entering: s.Value.Entering, down: s.Value.Down, distance: p.DistanceTo(_cameraPosition), size: size, pan: _panTo(p));
        if (ev is not null)
        {
            GameSounds.Play(ev);
        }
    }

    public void _wingSound(double step)
    {
        var b = _sim.Bird.Body;
        foreach (var e in _wings.Step(step, wingPhase: b.WingPhase, strength: D.Clamp((double)(b.Lift / 3.5), 0.0, 1.0), airborne: (!b.IsGrounded) && (!b.InWater), speed: System.Math.Abs(b.Speed), distance: b.Position.DistanceTo(_cameraPosition), pan: _panTo(b.Position), size: 1.6))
        {
            GameSounds.Play(e);
        }
    }

    /// <summary>El clima (`clima.md` §10), null antes de cargar.</summary>
    public WeatherRig Weather
    {
        get => _weather;
    }

    /// <summary>Lo más alto de todos los [rainRoofs] en la columna [dir].</summary>
    public double? RainRoofAt(Vector3 dir)
    {
        double? top = default;
        foreach (var f in RainRoofs.Values)
        {
            double? t = f(dir);
            if ((t is not null) && ((top is null) || t.Value > top.Value))
            {
                top = t.Value;
            }
        }
        return top;
    }

    /// <summary>
    /// Quién de un viajero con su ave aparta las nubes: montado, solo el
    /// ave; si no, el viajero (a pie o cayendo) y el ave por su lado.
    /// </summary>
    public static IEnumerable<(object Id, Vector3 Position, double Size)> CloudMoversOf(object id, RideState s)
    {
        return D.Build(new DartList<(object Id, Vector3 Position, double Size)>(), l14_ =>
        {
            if (!s.Mounted)
            {
                l14_.Add((Id: (id, "viajero"), Position: s.Rider.Position, Size: 0.8));
            }
            l14_.Add((Id: (id, "ave"), Position: s.Bird.Body.Position, Size: 1.2));
        });
    }

    /// <summary>El estado de la física más reciente (lo que se manda por red).</summary>
    public RideState LocalState
    {
        get => _sim;
    }

    /// <summary>El estado que se dibuja (interpolado): para pegar cosas al ave.</summary>
    public RideState ViewState
    {
        get => _view;
    }

    public long BirdSeed
    {
        get => _birdSeed;
    }

    public double WorldTime
    {
        get => _time;
    }

    /// <summary>
    /// El paseo de la cámara tras el menú principal (`menu_principal.md` §2);
    /// null jugando.
    /// </summary>
    public global::Worldloom.Features.Menu.Domain.MenuStroll Stroll;
    public double _strollT = 0.0;
    public double _heldTime = 0.0;

    /// <summary>La hora de la partida: detenida mientras se pasea la cámara.</summary>
    public double PlayTime
    {
        get => (Stroll is null) ? _time : _heldTime;
    }

    /// <summary>
    /// [dt] para lo que en el menú principal no avanza: casi nada (no 0, que
    /// hay quien divide por él).
    /// </summary>
    public double Held(double dt)
    {
        return (Stroll is null) ? dt : 1e-6;
    }

    public void BeginStroll()
    {
        if ((_config is null) || (Stroll is not null))
        {
            return;
        }
        _heldTime = _time;
        SetHour(global::Worldloom.Features.Menu.Domain.MenuStroll.Hour);
        _strollT = 0.0;
        Stroll = new global::Worldloom.Features.Menu.Domain.MenuStroll(_sim.Rider.Position, _world.SurfaceRadius, _world.IsWater, _strollTops(_sim.Rider.Position));
    }

    /// <summary>Lo que el paseo tiene que pasar por arriba: copas, troncos y casas.</summary>
    System.Func<Vector3, double> _strollTops(Vector3 from)
    {
        var tall = new System.Collections.Generic.List<(Vector3 At, double Wide, double Top)>();
        _world.Obstacles.ForEachNear(from, 100.0, o =>
        {
            var top = o.Center.Length + o.HalfLength + o.Radius * System.Math.Max(1.0, System.Math.Abs(o.Squash));
            tall.Add((o.Center.Normalized(), o.Radius + 1.5, top));
        });
        return d =>
        {
            var best = 0.0;
            foreach (var (at, wide, top) in tall) if (top > best && at.DistanceTo(d) * top < wide) best = top;
            return best;
        };
    }

    public void EndStroll()
    {
        if (Stroll is null)
        {
            return;
        }
        Stroll = null;
        _time = _heldTime;
        if (_weather is { } w) w.ApplyEnvironment(_time);
        _followCamera.OverrideAmount = 0.0;
    }

    /// <summary>Cuánto día hay (0 noche cerrada, 1 pleno día): para la música.</summary>
    public double Daylight
    {
        get => _sky.Daylight;
    }

    /// <summary>Hacia el sol (unitario; de noche, la luna va del otro lado).</summary>
    public Vector3 SunDirection
    {
        get => _sky.SunDirection;
    }

    /// <summary>
    /// Densidad de nube donde está la cámara, 0..1 (el ambiente la usa
    /// para apagar el viento, `audio.md` §9.1).
    /// </summary>
    public double CloudInside
    {
        get => _cloudInside;
    }

    /// <summary>Los hilos de viento (su soplo suena, `audio.md` §10.4).</summary>
    public WindWispsRenderer WindWisps
    {
        get => _wisps;
    }

    /// <summary>Invitado al entrar: la hora del anfitrión, de una vez.</summary>
    public void SetWorldTime(double value)
    {
        _heldTime = value;
        _time = value;
    }

    public Vector3 CameraPosition
    {
        get => _cameraPosition;
    }

    /// <summary>
    /// Hacia dónde mira la cámara en el plano del suelo (radar, `coop.md`
    /// §6.1).
    /// </summary>
    public Vector3 CameraHeading
    {
        get => _followCamera.Heading;
    }

    /// <summary>
    /// El terreno dibujado (null hasta cargar): el picado lo hunde bajo los
    /// trozos de voxels (`picar.md` §5).
    /// </summary>
    public TerrainRenderer Terrain
    {
        get => _terrain;
    }

    public FlightPhysics _physics
    {
        get => _ride.Walker;
    }

    /// <summary>
    /// El cuerpo que se sigue y se dibuja como "el jugador": el ave montada
    /// o el viajero.
    /// </summary>
    public FlightState _flight
    {
        get => _view.Active;
    }

    /// <summary>Un paso de la estamina de la montura. Devuelve el boost que vale.</summary>
    public bool _stepMountStamina(double dt, FlightInput input, Vector3 walk)
    {
        bool riding = _sim.Mounted || _onCreature;
        // A pie, con hambre no hay impulso (`progresion_y_automatizacion.md`
        // §3.1).
        if (!riding)
        {
            return input.Boost && (!Hunger.Starving);
        }
        var body = _sim.Active;
        bool moving = (walk is not null) ? walk.Length2 > 0.04 : ((!body.IsGrounded) || System.Math.Abs(input.Pitch) > 0.1);
        bool ok = MountStamina.Step(dt, wantsBoost: input.Boost && moving, mealBonus: CreatureMeals.MountStaminaBonus, gear: _onCreature ? (body.IsGrounded ? CreatureStaminaGear : CreatureAirGear) : BirdStaminaGear);
        return input.Boost && (ok || (!moving));
    }

    public void _publishMountStamina()
    {
        bool riding = _sim.Mounted || _onCreature;
        if (!riding)
        {
            if (((global::Worldloom.Features.Mount.Domain.MountStaminaHud)(object)MountStaminaHud.Value) is not null)
            {
                MountStaminaHud.Value = null;
            }
            return;
        }
        // Aguantando a una salvaje, el agarre va con su nombre en [wildCue].
        if (WildGrip is not null)
        {
            if (((global::Worldloom.Features.Mount.Domain.MountStaminaHud)(object)MountStaminaHud.Value) is not null)
            {
                MountStaminaHud.Value = null;
            }
            return;
        }
        var s = MountStamina;
        // Redondeado: el arco se redibuja solo si cambia a la vista.
        var hud = new global::Worldloom.Features.Mount.Domain.MountStaminaHud(fraction: (double)D.Round((s.Fraction * 200L)) / 200, arcScale: (double)D.Round((s.ArcScale * 100L)) / 100, buffed: CreatureMeals.MountStaminaBonus > 0L, exhausted: s.Exhausted);
        if (!D.Eq(hud, ((global::Worldloom.Features.Mount.Domain.MountStaminaHud)(object)MountStaminaHud.Value)))
        {
            MountStaminaHud.Value = hud;
        }
    }

    public PlanetConfig Config
    {
        get => _config;
    }

    /// <summary>
    /// Suelta lo que no cuelga solo de este juego (`mundos.md` §8.5): los
    /// hilos del pasto y del agua, y los ganchos estáticos que apuntan a su
    /// planeta. Lo demás (escena, mallas) lo junta el recolector al soltar
    /// la página. Se llama después de soltar los sistemas.
    /// </summary>
    public void Dispose()
    {
        _disposed = true;
        if (_occlusion is { } t15_) t15_.Dispose();
        if (_ocean is { } t16_) t16_.Dispose();
        if (_grassTiles is { } t17_) t17_.Dispose();
        if (_grass is { } t18_) t18_.Dispose();
        if (D.Identical(SceneryRenderer.Current, _scenery))
        {
            SceneryRenderer.Current = null;
        }
        GameSounds.WindAt = null;
        PlanetLeafWorld.Current = null;
        CloudRenderer.TitanShadow = null;
        TitanGroundShadow.Clear();
        TitanShade = 0.0;
    }

    public void _hideBehindTerrain(double dt)
    {
        var terrain = _terrain;
        var config = _config;
        if ((terrain is null) || (config is null))
        {
            return;
        }
        var o = _occlusion;
        if ((o is null) || (!D.Identical(o.Config, config)))
        {
            if (o is { } t19_) t19_.Dispose();
            o = _occlusion = new TerrainOcclusion(config);
            _settledAt = null;
        }
        var eye = _cameraPosition;
        // Tras un salto largo el terreno tarda en afinarse: mientras tanto no
        // tapa nada, porque se dibuja otra forma.
        _settledClock += dt;
        if (_settledClock > 0.5)
        {
            _settledClock = 0.0;
            if (terrain.SettledAt(eye))
            {
                _settledAt = eye.Clone();
            }
        }
        double above = eye.Length - _world.FloorRadius(eye.Normalized());
        var near = _settledAt;
        o.Frame(eye, dt, terrain.Sinks, trust: (near is not null) && near.DistanceToSquared(eye) < 150L * 150L && (Underground == 0) && above > 0L && above < TerrainOcclusion.MaxHeight);
    }

    /// <summary>Ya se soltó: la carga que siga en vuelo no arma nada más.</summary>
    public bool Disposed
    {
        get => _disposed;
    }

    /// <summary>Prepara el motor y el ambiente. Se llama una sola vez.</summary>
    public async Task Init()
    {
        await global::Worldloom.Motor.Scene.InitializeStaticResources();
        _sky = new SkyRig(Scene, cycle: _cycle);
        Scene.Add(_traveler.Root);
        _wind = await WindLines.Create();
        Scene.Add(_wind.Root);
        _wisps = await WindWispsRenderer.Create();
        Scene.Add(_wisps.Root);
        _towers = await global::Worldloom.Features.Sky.Presentation.TowerRenderer.Create();
        Scene.Add(_towers.Root);
    }

    /// <summary>Genera (o regenera) el planeta y pone al viajero en un prado.</summary>
    public async Task LoadPlanet(PlanetConfig config)
    {
        _loadingPlanet = true;
        try
        {
            await _loadPlanet(config);
        }
        finally
        {
            _loadingPlanet = false;
        }
    }

    /// <summary>Si todavía carga el planeta (las fotos esperan a que termine).</summary>
    public bool PlanetLoading
    {
        get => _loadingPlanet || (_config is null);
    }

    public void _loadStep(string name)
    {
        LoadTimes[name] = _loadWatch.ElapsedMilliseconds;
        MemLog.Stage(name);
        _loadWatch.Reset();
    }

    public async Task _loadPlanet(PlanetConfig config)
    {
        // El Códice del planeta (`fauna_por_planeta.md` §6), antes que nada
        // mire las especies: el de la sala, el que pide `--codice`, o el de
        // la partida (clásico si ya existía sin modo; generado si es nuevo).
        var codexMode = (NextCodexMode ?? CodexOverride) ?? (TestSandbox.Isolated ? CodexMode.Classic : new CreatureStore().ModeOf(config.Seed));
        NextCodexMode = null;
        PlanetCodex.Use(config.Seed, codexMode);
        // Los titanes del planeta, con el mismo modo (`fauna_por_planeta.md`
        // §7): en modo clásico, los de siempre.
        long? titanSeed = TitanSeedOverride;
        TitanForms.Use(titanSeed ?? config.Seed, classic: (titanSeed is null) && (codexMode == CodexMode.Classic));
        LoadTimes.Clear();
        var o20_ = _loadWatch;
        o20_.Reset();
        o20_.Start();
        // Otro planeta (entrar a una sala desde el menú): el paseo era del viejo.
        EndStroll();
        // Continentes y puntos de interés (`worldgen.md` §15): una vez por
        // semilla, en isolates, con caché en disco.
        if (config.Atlas is null)
        {
            LoadStage.Value = "Dibujando continentes…";
            // Primero las montañas grandes: lo demás se acomoda alrededor.
            if (config.Terrain >= 2)
            {
                config = await Worldloom.Core.Workers.WorkerPool.Heavy.Run(MassifPlace.Put, config);
                _loadStep("montañas");
            }
            config = config.WithAtlas(await AtlasLoader.Load(config));
            _loadStep("atlas");
            if (config.Terrain >= 3)
            {
                config = await Worldloom.Core.Workers.WorkerPool.Heavy.Run(StartPlace.Put, config);
                _loadStep("inicio");
            }
        }
        var sampler = new TerrainSampler(config);
        var world = new PlanetFlightWorld(sampler);
        var thermals = new ThermalRenderer(world.Thermals);
        if (_ocean is { } t21_) t21_.Dispose();
        if (_grassTiles is { } t22_) t22_.Dispose();
        if (_grass is { } t23_) t23_.Dispose();
        foreach (var old in D.Build(new DartList<Node>(), l24_ =>
        {
            l24_.Add((_terrain is { } t25_ ? t25_.Root : default(Node)));
            l24_.Add((_ocean is { } t26_ ? t26_.Root : default(Node)));
            l24_.Add((_thermals is { } t27_ ? t27_.Root : default(Node)));
            if (_grassV1InScene)
            {
                l24_.Add((_grass is { } t28_ ? t28_.Root : default(Node)));
            }
            l24_.Add((_grassTiles is { } t29_ ? t29_.Root : default(Node)));
            l24_.Add((_scenery is { } t30_ ? t30_.Root : default(Node)));
            l24_.Add((_landmarks is { } t31_ ? t31_.Root : default(Node)));
        }))
        {
            if (old is not null)
            {
                Scene.Remove(old);
            }
        }
        if (_clouds is { } t32_) t32_.RemoveFrom(Scene);
        if (_weather is { } t33_) t33_.RemoveFrom(Scene);
        _grassV1InScene = false;
        bool firstLoad = _config is null;
        _config = config;
        _sampler = sampler;
        _world = world;
        _birdSeed = PreferredBird ?? (config.Seed * 31 + 1);
        var genome = BirdGenome.FromSeed(_birdSeed);
        _ride = new Ride(world: world, genome: genome);
        _setBirdModel(genome);
        if (firstLoad)
        {
            _setUpCameras(config);
        }
        else
        {
            _followCamera.World = world;
        }
        _spawn();
        Worldloom.Features.Digging.Data.EarlyCaves.Begin(config, LocalState.Rider.Position, DigController.CaveRange);
        if (firstLoad && (StartHour is not null))
        {
            SetHour(D.Mod(StartHour.Value, 24L));
        }
        // El terreno se arma alrededor de donde mira la cámara activa.
        var terrain = (await TerrainRenderer.Create(config));
        terrain.Detail = (((ViewMode)(object)Mode.Value) == ViewMode.Flight) ? _flightDetail : 2.2;
        _applyMode(((ViewMode)(object)Mode.Value));
        _loadStep("inicio");
        LoadStage.Value = "Levantando montañas y valles…";
        await terrain.Load(_cameraPosition);
        _loadStep("terreno");
        _terrain = terrain;
        _ocean = await OceanRenderer.Create(config, world.Waves, sunDirection: _sky.SunDirection);
        _cloudField = new global::Worldloom.Features.Sky.Domain.CloudField(seaRadius: config.Radius, seed: config.Seed);
        var o34_ = await CloudRenderer.Create(_cloudField);
        o34_.StepScale = _cloudStep;
        _clouds = o34_;
        var oldWeather = _weather;
        if (oldWeather is not null)
        {
            WarmUpExtras.RemoveWhere(((a0) => oldWeather.WarmUpNodes.Contains(a0)));
        }
        var o35_ = await WeatherRig.Create(sampler: sampler, seed: config.Seed, baseClouds: _cloudField);
        o35_.ApplyEnvironment(_time);
        o35_.OnHurt = HurtPlayer;
        _weather = o35_;
        WarmUpExtras.AddAll(_weather.WarmUpNodes);
        _ocean.SetClouds(_cloudField);
        terrain.SetClouds(_cloudField);
        // La hierba vieja no se arma en la carga: solo si se pide
        // ([_loadOldGrass], `rendimiento.md` §10).
        _grass = null;
        _loadStep("mar y nubes");
        LoadStage.Value = "Sembrando el pasto…";
        var o36_ = await GrassTilesRenderer.Create(config);
        o36_.SetClouds(_cloudField);
        _grassTiles = o36_;
        await _grassTiles.Load(_flight.Position);
        _loadStep("pasto");
        var o37_ = await SceneryRenderer.Create(config, world.Obstacles);
        o37_.SetClouds(_cloudField);
        _scenery = o37_;
        LoadStage.Value = "Poniendo árboles y piedras…";
        await _scenery.Load(_cameraPosition);
        _loadStep("escenografia");
        _landmarks = await LandmarkRenderer.Create(config, onSolids: (object key, float[] solids) =>
        {
            if (solids is null)
            {
                world.Obstacles.Remove(key);
            }
            else
            {
                world.Obstacles.Put(key, solids);
            }
        });
        if (_landmarks is { } t38_) t38_.SetClouds(_cloudField);
        await (_landmarks is { } t39_ ? t39_.Load(_cameraPosition) : default(Task));
        _loadStep("puntos de interes");
        LoadStage.Value = ("Preparando los gráficos…\n(tarda menos de un minuto; la primera vez, " + "un poco más)");
        _thermals = thermals;
        thermals.Root.Visible = ((ViewMode)(object)Mode.Value) == ViewMode.Flight;
        var o40_ = Scene;
        o40_.Add(terrain.Root);
        o40_.Add(_ocean.Root);
        o40_.Add(thermals.Root);
        o40_.Add(_grassTiles.Root);
        o40_.OnFrameView = ((Frustum view) => { if (_grassTiles is { } t41_) t41_.LookAhead(view); });
        o40_.Add(_scenery.Root);
        _clouds.AddTo(Scene);
        _weather.AddTo(Scene);
        if (_landmarks is not null)
        {
            Scene.Add(_landmarks.Root);
        }
        await _warmUp();
        // Para aislar costos al medir (`rendimiento.md` §3): WL_SIN=arboles,
        // puntos,pasto,nubes,mar apaga esos sistemas (solo se dibujan; la lógica sigue).
        var off = DartString.Split((DartPlatform.Environment["WL_SIN"] ?? ""), ",");
        if (off.Contains("arboles"))
        {
            _scenery.Root.Visible = false;
        }
        if (off.Contains("puntos"))
        {
            if (_landmarks is { } t42_) t42_.Root.Visible = false;
        }
        if (off.Contains("pasto"))
        {
            _grassTiles.Root.Visible = false;
        }
        if (off.Contains("nubes"))
        {
            _cloudsOff = true;
            _clouds.Visible = false;
        }
        if (off.Contains("mar"))
        {
            _seaOff = true;
            _ocean.Root.Visible = false;
        }
        _loadStep("shaders");
    }

    public void _guard(string name, System.Action<double> fn, double step)
    {
        if (fn is null)
        {
            return;
        }
        try
        {
            fn(step);
        }
        catch (System.Exception e)
        {
            var st = new DartStackTrace();
            if (_failed.Add(name))
            {
                PrintLib.DebugPrint($"Error en el cuadro de «{name}»: {D.S(e)}", default);
                PrintLib.DebugPrint($"{D.S(st)}", default);
            }
        }
    }

    public async Task _warmUp()
    {
        var camera = Scene.Camera;
        if (camera is null)
        {
            return;
        }
        // La variante completa (con AO) solo si se abre en Alta.
        bool full = global::Worldloom.Features.Graphics.Domain.GraphicsOptions.Current.Contact;
        _fullTierWarm = full;
        _setUpLook(ViewMode.Flight);
        // El motor salta lo oculto al precompilar: lo que solo aparece al
        // despegar (rayitas de velocidad, hilos de viento, motas de las
        // corrientes) se compilaba la primera vez que se veía y congelaba el
        // juego casi un segundo (el dueño: "empecé a volar y me bajó a 13").
        var hidden = D.WhereType<Node>(DartList<Node>.Of(new Node[]
        {
            (_wind is { } t43_ ? t43_.Root : default(Node)),
            (_wisps is { } t44_ ? t44_.Root : default(Node)),
        })).Where((Node n) => !n.Visible).ToList();
        foreach (var n in hidden)
        {
            n.Visible = true;
        }
        if (_thermals is { } t45_) t45_.ShowAllForWarmUp();
        // Los pipelines del motor, en cada etapa y cada minuto (rendimiento
        // §7.5).
        MemLog.Size("pipelines", () => (Scene.RenderStats.Latest is { } t46_ ? ((long?)t46_.PipelineCacheSize) : default(long?)) ?? (-1));
        // Lo que crece al jugar (`rendimiento.md` §9): nodos de la escena y
        // lo que dibujó el último cuadro.
        MemLog.Size("nodos", () =>
        {
            long n = 0;
            void walk(Node x)
            {
                n++;
                foreach (var c in x.Children)
                {
                    walk(c);
                }
            }
            walk(Scene.Root);
            return n;
        });
        MemLog.Size("draws", () => (Scene.RenderStats.Latest is { } t47_ ? ((long?)t47_.Counters.Draws) : default(long?)) ?? (-1));
        MemLog.Size("enviados", () => (Scene.RenderStats.Latest is { } t48_ ? ((long?)t48_.Counters.Submitted) : default(long?)) ?? (-1));
        MemLog.Size("descartados", () => (Scene.RenderStats.Latest is { } t49_ ? ((long?)t49_.Counters.Culled) : default(long?)) ?? (-1));
        MemLog.Size("instancias", () => (Scene.RenderStats.Latest is { } t50_ ? ((long?)t50_.Counters.Instances) : default(long?)) ?? (-1));
        // Promedios desde la línea anterior (ms ×10, enteros).
        long avg(DartList<double> acc)
        {
            long v = (acc[1] == 0) ? 0L : D.Round(((acc[0] / acc[1]) * 10L));
            acc[0] = 0.0;
            acc[1] = 0.0;
            return v;
        }
        MemLog.Size("tickMs10", () => avg(_memTick));
        MemLog.Size("renderMs10", () => avg(_memRender));
        MemLog.Stage("shaders:antes");
        // De noche el sol no da sombra y eso pide otras variantes (el reflejo
        // del agua compilaba una al anochecer: tirón de ~320 ms en vuelo).
        var light = Scene.DirectionalLight;
        bool castsShadow = (light is { } t51_ ? ((bool?)t51_.CastsShadow) : default(bool?)) ?? false;
        if (light is not null)
        {
            light.CastsShadow = !castsShadow;
            await Scene.WarmUp(DartList<RenderView>.Of(new RenderView[] { new RenderView(camera: camera) }), includeOffscreen: true, allShadingTiers: full, sliceBudget: _warmUpSlice);
            light.CastsShadow = castsShadow;
            MemLog.Stage("shaders:otra-sombra");
        }
        for (long pass = 0; pass < 2; pass++)
        {
            // De a tandas cortas que devuelven el control a Windows entre una y
            // otra: compilarlo todo de un golpe bloqueaba el hilo principal
            // tanto que Windows marcaba la ventana «No responde».
            await Scene.WarmUp(DartList<RenderView>.Of(new RenderView[] { new RenderView(camera: camera) }), includeOffscreen: true, allShadingTiers: full, sliceBudget: _warmUpSlice, extraNodes: WarmUpExtras);
            MemLog.Stage($"shaders:pasada{pass}");
        }
        foreach (var n in hidden)
        {
            n.Visible = false;
        }
        _setUpLook(((ViewMode)(object)Mode.Value));
    }

    /// <summary>
    /// Elige el ave de semilla [seed] y la recuerda (también al cambiar de
    /// planeta o entrar a una sala).
    /// </summary>
    public void ChooseBird(long seed)
    {
        PreferredBird = seed;
        SetBird(seed);
    }

    /// <summary>TEMPORAL (B): cambia a otra ave generada, para ver variantes.</summary>
    public void NextBird()
    {
        SetBird(_birdSeed + 1);
    }

    /// <summary>Cambia a el ave de semilla [seed].</summary>
    public void SetBird(long seed)
    {
        if (_config is null)
        {
            return;
        }
        _birdSeed = seed;
        if (OnBirdChanged is { } t52_) t52_(seed);
        var genome = BirdGenome.FromSeed(_birdSeed);
        foreach (var r in DartList<RideState>.Of(new RideState[] { _sim, _simPrev, _view }))
        {
            _ride.SetGenome(r, genome);
        }
        _setBirdModel(genome);
    }

    public global::Worldloom.Features.Mount.Domain.BirdLineage BirdLineage
    {
        get => _view.Bird.Genome.Lineage;
    }

    /// <summary>
    /// La envergadura del ave (u): F6 montado pone la salvaje fuera de las
    /// alas (`combate.md` §9.2).
    /// </summary>
    public double BirdWingspan
    {
        get => _view.Bird.Genome.Wingspan;
    }

    /// <summary>
    /// El nombre corto del ave, como el de cualquier criatura
    /// (`fauna_por_planeta.md` §5): «Fénix carmesí».
    /// </summary>
    public string BirdTitle
    {
        get
        {
            var n = _view.Bird.Genome.Palette.Name;
            return DartString.IsEmpty(n) ? "Ave" : $"{DartString.ToUpperCase(DartString.At(n, 0L))}{DartString.Substring(n, 1L)}";
        }
    }

    /// <summary>Nombre de la paleta del ave (para el HUD).</summary>
    public string BirdName
    {
        get
        {
            var g = _view.Bird.Genome;
            return $"{g.Palette.Name} · envergadura {D.ToStringAsFixed(g.Wingspan, 1L)} u";
        }
    }

    public void _setBirdModel(BirdGenome genome)
    {
        var old = _birdModel;
        if (old is not null)
        {
            Scene.Remove(old.Root);
        }
        _birdModel = new BirdModel(genome);
        // Se coloca en el siguiente cuadro.
        Scene.Add(_birdModel.Root);
    }

    /// <summary>
    /// E: montar, bajar o llamar al ave (lo recibe el siguiente paso).
    /// [aimed]: el ave es el objetivo bajo el punto de mira; sin eso no la
    /// monta, y si ya está cerca tampoco la llama (`mount.md` §15.7).
    /// </summary>
    public void Interact(bool aimed = false)
    {
        _interactLatch = true;
        _interactAimed = _interactAimed || aimed;
    }

    /// <summary>Llama al ave (X): viene rapidito a donde estás (`mount.md` §15).</summary>
    public void CallBird()
    {
        _callLatch = true;
    }

    /// <summary>
    /// Prende el gancho del viajero (§3.2): la física lo jala desde el
    /// próximo paso.
    /// </summary>
    public void HookOn(GrappleLine line)
    {
        var o53_ = _ride.Walker;
        o53_.GrappleArrived = false;
        o53_.Grapple = line;
    }

    /// <summary>Suelta el gancho conservando el impulso.</summary>
    public void HookOff()
    {
        _ride.Walker.ReleaseGrapple(_sim.Rider);
    }

    /// <summary>El hilo prendido ahora (null: ninguno).</summary>
    public GrappleLine HookLine
    {
        get => _ride.Walker.Grapple;
    }

    /// <summary>Si llegó al ancla desde la última vez que se preguntó.</summary>
    public bool TakeHookArrival()
    {
        bool was = _ride.Walker.GrappleArrived;
        _ride.Walker.GrappleArrived = false;
        return was;
    }

    /// <summary>Va a pie (ni en el ave ni en una criatura) y puede usar los hilos.</summary>
    public bool OnOwnFeet
    {
        get => (!_sim.Mounted) && (!_sim.Mounting) && (!_onCreature) && _deathT < 0L;
    }

    /// <summary>Llega con el gancho al ave: la monta de una.</summary>
    public void HookMountBird()
    {
        _ride.HookMount(_sim);
        _simPrev.SetFrom(_sim);
    }

    /// <summary>
    /// Montado en una criatura de tierra o agua (`criaturas.md` §7.3): el
    /// viajero usa los números de la montura (null: vuelve a pie).
    /// </summary>
    public void SetCreatureMount(FlightTuning tuning, FlightAbilities wings = null)
    {
        _ride.SetWalkerTuning(tuning, wings: wings);
        // Bajarse volando (`criaturas.md` §20.3): sin alas, se cae como al
        // saltar del ave (`mount.md` §6).
        var r = _sim.Rider;
        if ((tuning is null) && (r.Mode == MotionMode.Airborne))
        {
            r.Mode = MotionMode.Falling;
            r.Hop = false;
            r.Lift = 0.0;
            r.FlapPower = 0.0;
        }
        _onCreature = tuning is not null;
        // Las de agua bucean con el jinete encima (`criaturas.md` §18.1).
        _onSwimMount = (tuning is { } t54_ ? ((bool?)t54_.SurfaceDive) : default(bool?)) ?? false;
    }

    /// <summary>La montura te atrapó en el aire (`criaturas.md` §7.1.1): sigue volando con tu impulso.</summary>
    public void TakeWing()
    {
        var r = _sim.Rider;
        var v = r.Velocity;
        double vertical = v.Dot(r.Up), flat = (v - r.Up * vertical).Length;
        double pitch = D.Clamp(System.Math.Atan2(vertical, System.Math.Max(flat, 0.5)), -0.5, 0.3);
        r.Mode = MotionMode.Airborne;
        r.Hop = r.Fling = r.Hooked = false;
        r.Drift.SetZero();
        r.PitchAngle = pitch;
        r.Speed = System.Math.Max(System.Math.Min(System.Math.Sqrt(flat * flat + vertical * vertical), _ride.Walker.Tuning.MaxSpeed), _ride.Walker.Tuning.CruiseSpeed);
        r.Climb = System.Math.Max(vertical, -6.0);
        r.Lift = r.FlapPower = 0.0;
        r.ActionHeld = true;
    }

    /// <summary>
    /// Montado en una criatura de agua (pescar montado,
    /// `pesca_y_cocina.md` §4.2.11).
    /// </summary>
    public bool OnSwimMount
    {
        get => _onCreature && _onSwimMount;
    }

    public bool OnCreature
    {
        get => _onCreature;
    }

    /// <summary>El ave montada o llegando (para no subir a una criatura a la vez).</summary>
    public bool BirdBusy
    {
        get => _sim.Mounted || _sim.Mounting;
    }

    public global::Worldloom.Features.Mount.Domain.BirdStatus BirdStatus
    {
        get => _simReady ? _sim.Status : _birdStatus;
    }

    /// <summary>Lo pone el combate al cargar `combate.json` (§16.1).</summary>
    public void SetBirdStatus(global::Worldloom.Features.Mount.Domain.BirdStatus s)
    {
        if (Autopilot)
        {
            s = global::Worldloom.Features.Mount.Domain.BirdStatus.Tame;
        }
        // `--prueba` empieza con el ave domada (`guia.md` §6): los combos
        // aéreos se prueban sin domarla antes.
        if (TestMode.On && (s == global::Worldloom.Features.Mount.Domain.BirdStatus.Wild))
        {
            s = global::Worldloom.Features.Mount.Domain.BirdStatus.Tame;
        }
        _birdStatus = s;
        if (!_simReady)
        {
            return;
        }
        _sim.Status = s;
        if (s == global::Worldloom.Features.Mount.Domain.BirdStatus.Wild)
        {
            _toNest(_sim);
        }
        if (s == global::Worldloom.Features.Mount.Domain.BirdStatus.Resting)
        {
            _sim.Bird.Timer = Ride.RestFade;
        }
        _simPrev.SetFrom(_sim);
    }

    /// <summary>Puede darle las bayas al ave salvaje ahora.</summary>
    public bool CanTameBird
    {
        get => _simReady && _ride.CanTame(_sim);
    }

    /// <summary>Se deja montar por primera vez (`doma_ganada.md` §5).</summary>
    public bool TryWildBird()
    {
        return _simReady && _ride.TryWild(_sim);
    }

    /// <summary>Terminó la prueba con el ave del inicio.</summary>
    public void EndWildBird(bool tamed, bool thrown = false)
    {
        _ride.EndWild(_sim, tamed: tamed, thrown: thrown);
        _birdStatus = _sim.Status;
        _simPrev.SetFrom(_sim);
    }

    /// <summary>Rueda por el suelo, sin daño (te tiró la salvaje).</summary>
    public void Tumble()
    {
        _sim.Rider.Tumble = FlightTuning.Traveler.TumbleTime;
        _softFall = 3.0;
    }

    /// <summary>Solo con `--prueba`: el ave del inicio, salvaje y en su nido.</summary>
    public Vector3 DebugWildBird()
    {
        _birdStatus = _sim.Status = global::Worldloom.Features.Mount.Domain.BirdStatus.Wild;
        _toNest(_sim);
        _simPrev.SetFrom(_sim);
        return _sim.Nest.Clone();
    }

    /// <summary>El ave salvaje se deja domar.</summary>
    public void TameBird()
    {
        _ride.Tame(_sim);
        _birdStatus = _sim.Status;
    }

    /// <summary>
    /// El ave está afuera (domada, a la vista, sin jinete): V la guarda
    /// (`criaturas.md` §7.1.1).
    /// </summary>
    public bool BirdOut
    {
        get => _simReady && (_sim.Status == global::Worldloom.Features.Mount.Domain.BirdStatus.Tame) && (!BirdBusy);
    }

    /// <summary>Solo fotos y pruebas: quita el ave ya. Con V se despide (`RestBird`).</summary>
    public bool StoreBird()
    {
        if ((!_simReady) || (!_ride.Store(_sim)))
        {
            return false;
        }
        _birdStatus = _sim.Status;
        _simPrev.SetFrom(_sim);
        return true;
    }

    /// <summary>
    /// Solo fotos, pruebas y el tráiler: pone el ave en [point] (suelo o agua)
    /// mirando a [forward]; en el aire ([air]), debajo de ti y te atrapa. Con V viene
    /// volando (`CallBird`).
    /// </summary>
    public bool SummonBird(Vector3 point, Vector3 forward, bool air = false)
    {
        if ((!_simReady) || (!_ride.Summon(_sim, point, forward, air: air)))
        {
            return false;
        }
        _birdStatus = _sim.Status;
        _simPrev.SetFrom(_sim);
        return true;
    }

    /// <summary>La despides o salió una compañera: se va volando a descansar.</summary>
    public void RestBird()
    {
        if ((!_simReady) || (_sim.Status != global::Worldloom.Features.Mount.Domain.BirdStatus.Tame))
        {
            return;
        }
        _ride.Rest(_sim);
        _birdStatus = _sim.Status;
    }

    /// <summary>
    /// El punto de inicio del planeta (de la semilla, sin contar fogatas):
    /// cerca quedan el nido y la primera montura (`combate.md` §14).
    /// </summary>
    public Vector3 StartPoint
    {
        get
        {
            if (_config is null)
            {
                return null;
            }
            var dir = (_startDir ??= _config.Start?.At ?? SpawnPointLib.FindSpawnDirection(elevationAt: (Vector3 d) => _sampler.Elevation(d.X, d.Y, d.Z), preferred: _morning, seed: _config.Seed, accept: (Vector3 d) => _sampler.Plates.ContinentAt(d.X, d.Y, d.Z).Id == _sampler.Plates.StartId));
            return dir * _world.SurfaceRadius(dir);
        }
    }

    /// <summary>Pone al ave salvaje en su nido (de la semilla, cerca del inicio).</summary>
    public void _toNest(RideState r)
    {
        var nest = (_nest ??= Ride.NestFor(_world, StartPoint, _config.Seed, r.Bird.Genome.GroundOffset));
        r.Nest = nest;
        r.Bird.Body.Position = nest.Clone();
        r.Bird.Velocity.SetZero();
        _ride.Pilot.Settle(r.Bird);
    }

    /// <summary>Esquivar (`loop_criaturas.md` §14).</summary>
    public void Dodge()
    {
        _dodgeLatch = true;
    }

    /// <summary>En la ventana de esquiva (las marcas no le pegan, `combate.md` §7.1).</summary>
    public bool Dodging
    {
        get => _physics.Invulnerable(_sim.Rider);
    }

    /// <summary>Un golpe de una criatura (`combate.md` §7, §9): sin vida, reaparece.</summary>
    public void HurtPlayer(double amount)
    {
        if (Stroll is not null)
        {
            return;
        }
        if (Health.Hurt(amount) && _deathT < 0L)
        {
            _deathT = 0.0;
        }
    }

    /// <summary>
    /// Pasa [world] (un punto del mundo) a la pantalla de [width]×[height]
    /// (null si queda detrás de la cámara).
    /// </summary>
    public (bool Behind, double X, double Y) Project(Vector3 world, double width, double height)
    {
        return _followCamera.Project(world, width, height);
    }

    /// <summary>
    /// F3: 1.ª persona → 3.ª detrás → 3.ª de frente (`primera_persona.md`
    /// §3.2). Solo montado: a pie, siempre 1.ª (§3.3).
    /// </summary>
    public void CycleView()
    {
        if ((_config is null) || (((ViewMode)(object)Mode.Value) != ViewMode.Flight))
        {
            return;
        }
        if (!_rideCamera.CanCycle)
        {
            return;
        }
        _followCamera.CycleView();
    }

    /// <summary>Cambia entre volar y ver el planeta desde órbita.</summary>
    public void ToggleMode()
    {
        _applyMode((((ViewMode)(object)Mode.Value) == ViewMode.Flight) ? ViewMode.Planet : ViewMode.Flight);
    }

    /// <summary>Mirar con el mouse (solo volando): [dx], [dy] en píxeles.</summary>
    public void Look(double dx, double dy)
    {
        if ((_config is null) || (((ViewMode)(object)Mode.Value) != ViewMode.Flight))
        {
            return;
        }
        _followCamera.Look(dx, dy);
    }

    /// <summary>
    /// Acercar o alejar la cámara de vuelo (ya no la rueda: la foto del
    /// arco y la galería, `primera_persona.md` §3.2).
    /// </summary>
    public void Zoom(double steps)
    {
        if ((_config is null) || (((ViewMode)(object)Mode.Value) != ViewMode.Flight))
        {
            return;
        }
        _followCamera.Zoom(steps);
    }

    public DartDuration _warmUpSlice
    {
        get => (WarmUpSliceUs < 0) ? (DartDuration)(null) : (DartDuration)(new DartDuration(microseconds: WarmUpSliceUs));
    }

    /// <summary>
    /// Adelanta el reloj del mundo [hours] horas (tecla T, para probar la
    /// luz de cada hora sin esperar).
    /// </summary>
    public void AdvanceHours(double hours)
    {
        SetHour(D.Mod((D.R(Hour.Value) + hours), 24L));
    }

    /// <summary>
    /// Pone el reloj del mundo para que donde está el viajero sean las
    /// [value] (selector de hora: todo cambia en vivo mientras se arrastra).
    /// </summary>
    /// <summary>La hora exacta de este cuadro; [Hour] se publica cada 0,5 s y con ella la gente avanzaba a saltos.</summary>
    public double HourNow => _config is null ? D.R(Hour.Value) : _cycle.LocalHour(_flight.Up, _time);

    public void SetHour(double value)
    {
        if (_config is null)
        {
            return;
        }
        _time = _cycle.SecondsForLocalHour(_flight.Up, _time, value);
        Hour.Value = value;
        // El reloj puede ir para atrás: el clima forzado (`WL_CLIMA`) vuelve a
        // empezar desde la hora nueva (si no, quedaba en el futuro y no
        // llovía en las fotos).
        if (_weather is { } t55_) t55_.ApplyEnvironment(_time);
    }

    public FlightInput _autopilot()
    {
        _autoFrame++;
        _autoClock += (double)1L / 60L;
        // `--toma-bosque`: el reloj de la medición corre, pero a pie y quieto
        // (montado, la cámara tomaba el ladeo del ave).
        if (AutopilotStill)
        {
            return new FlightInput();
        }
        if (_autoFrame == 1)
        {
            _ride.MountNow(_sim);
            _simPrev.SetFrom(_sim);
            _view.SetFrom(_sim);
        }
        double altitude = _physics.AltitudeOf(_flight);
        if (_flight.IsGrounded)
        {
            return new FlightInput(pitch: 1.0, boost: true, action: (D.Mod(_autoFrame, 20)) == 0);
        }
        // Ciclo de 70 s (lo que hace el dueño al probar; en círculos no salía
        // el problema): 25 s recto y bajo a toda velocidad, media vuelta,
        // subida vertical 20 s, media vuelta arriba y picada hasta el suelo.
        double t = D.Mod(_autoClock, 70L);
        bool climbing = t >= 28L && t < 48L;
        bool diving = t >= 51L;
        bool turning = (t >= 25L && t < 28L) || (t >= 48L && t < 51L);
        // Sube hasta la capa de nubes (50–170) y la cruza recto a 110: entra
        // y sale de nubes (ahí el dueño notaba micro-tirones).
        double pitch = climbing ? ((altitude < 105L) ? 1.0 : D.Clamp((double)((110L - altitude) * 0.1), -1.0, 1.0)) : diving ? ((altitude > 6L) ? -1.0 : D.Clamp((double)((5L - altitude) * 0.5), -1.0, 1.0)) : (turning && altitude > 6L) ? 0.0 : D.Clamp((double)((5L - altitude) * 0.5), -1.0, 1.0);
        return new FlightInput(pitch: pitch, boost: true, turn: turning ? 1.0 : 0.0, action: (climbing && altitude < 105L && ((D.Mod(_autoFrame, 10)) == 0)) || (altitude < 1.5 && ((D.Mod(_autoFrame, 15)) == 0)));
    }

    /// <summary>Distancia del centro del planeta al suelo en la dirección [dir].</summary>
    public double GroundRadius(Vector3 dir)
    {
        return _world.SurfaceRadius(dir);
    }

    /// <summary>
    /// Altura de los aros que cruzan las nubes: en la parte baja de la capa,
    /// donde los cúmulos son más espesos (`clouds.md`).
    /// </summary>
    public double? RaceCloudRadius
    {
        get
        {
            var c = _cloudField;
            return (c is null) ? (double?)(null) : (double?)(c.SeaRadius + c.Bottom + 35L);
        }
    }

    /// <summary>
    /// Mueve al viajero (y al ave si va montado) [delta], sin salto en el
    /// dibujo: lo lleva el lomo de un colosal (`colosales.md` §9.1).
    /// </summary>
    public void Carry(Vector3 delta)
    {
        FallMeter.Carried(delta.Dot(_sim.Rider.Up));
        foreach (var r in DartList<RideState>.Of(new RideState[] { _sim, _simPrev, _view }))
        {
            r.Rider.Position = r.Rider.Position + delta;
            if (r.Mounted)
            {
                r.Bird.Body.Position = r.Bird.Body.Position + delta;
            }
        }
        _followCamera.Carry(delta);
        if (OnCarried is { } t57_) t57_(delta);
    }

    /// <summary>
    /// El ave sin jinete se mueve [delta] sin salto visible: la lleva el
    /// lomo de un titán (`colosales.md` §12.6.1).
    /// </summary>
    public void CarryBird(Vector3 delta)
    {
        foreach (var r in DartList<RideState>.Of(new RideState[] { _sim, _simPrev, _view }))
        {
            if (!r.Mounted)
            {
                r.Bird.Body.Position = r.Bird.Body.Position + delta;
            }
        }
    }

    /// <summary>
    /// El punto donde el ave sin jinete se posa o espera (su ancla) se
    /// mueve [delta]: va sobre el lomo de un titán (`colosales.md` §12.6.4;
    /// si no, se posaba persiguiendo un punto que el lomo dejaba atrás).
    /// </summary>
    public void CarryBirdAnchor(Vector3 delta)
    {
        foreach (var r in DartList<RideState>.Of(new RideState[] { _sim, _simPrev, _view }))
        {
            if (!r.Mounted)
            {
                r.Bird.Anchor.Add(delta);
            }
        }
    }

    /// <summary>Gira el rumbo del ave montada [angle] rad (remolino).</summary>
    public void TurnBy(double angle)
    {
        if (!_sim.Mounted)
        {
            return;
        }
        var body = _sim.Active;
        var q = Quaternion.AxisAngle(body.Up, angle);
        var o58_ = q.Rotated(body.Forward);
        o58_.Normalize();
        body.Forward = o58_;
    }

    /// <summary>Agachado y tapado: las criaturas no te ven (`criaturas.md` §5.2.1).</summary>
    public bool HiddenInCover
    {
        get
        {
            if (!Crouch.Crouched)
            {
                return false;
            }
            double cover = (CoverAt is { } t59_ ? t59_(_sim.Rider.Position) : default(double?)) ?? 0.0;
            return global::Worldloom.Features.Player.Domain.Crouch.Hidden(crouched: true, coverHeight: cover, eyeAboveFeet: (TravelerBody.EyeAboveCenter() + TravelerBody.FeetBelowCenter) * Crouch.EyeScale);
        }
    }

    /// <summary>
    /// Daño por caída alta y recuperación, un paso fijo a la vez (§14.1):
    /// la altura caída a pie, desde lo más alto de la caída.
    /// </summary>
    public void _stepHealth(double dt)
    {
        var rider = _sim.Rider;
        if (_softFall > 0L)
        {
            _softFall -= dt;
        }
        double drop = FallMeter.Step(radius: rider.Position.Length, falling: rider.IsFalling, landed: rider.Impact > 0L, jumped: rider.Hop, safe: _sim.Mounted || _softFall > 0L || _onCreature || rider.Gliding || rider.Hooked || (rider.Mode == MotionMode.Airborne) || (rider.Mode == MotionMode.Diving) || rider.InWater);
        if (drop > 0L)
        {
            LastFallDrop = drop;
        }
        if (drop > 0L && _deathT < 0L)
        {
            // Salir volando del gancho te sube: esa parte no cuenta.
            double fall = global::Worldloom.Features.Player.Domain.Health.FallDamage(rider.Fling ? System.Math.Max(0.0, drop - GrappleTuning.FallForgive) : drop, Health.Tuning) * FallScale;
            // 1 % por metro (§14.1): 100 m matan aun sano.
            if (Health.Hurt(fall))
            {
                _deathT = 0.0;
            }
        }
        rider.Impact = 0.0;
        Hunger.Step(dt, Fighting ? HungerPace.Fight : (rider.InWater || rider.IsDiving) ? HungerPace.Swim : _runningOnFoot ? HungerPace.Run : HungerPace.Rest);
        Health.NoRegen = Hunger.Starving;
        Health.Step(dt);
        double f = (double)D.Round((Health.Fraction * 100L)) / 100;
        if (f != D.R(HealthFraction.Value))
        {
            HealthFraction.Value = f;
        }
    }

    /// <summary>
    /// Los ojos del viajero para la primera persona. Montado, van por
    /// encima de la cabeza y la cresta del ave: en algunas aves tapaban
    /// toda la vista (pedido del dueño, 2026-12-05).
    /// </summary>
    /// <summary>`--sin-cuerpo`: la 1.ª persona de antes, para fotos lado a lado.</summary>
    public static bool BodyInView = true;

    /// <summary>Montado, cuánto van los ojos por encima de la cabeza (u): la vista despejada, como a caballo (`primera_persona.md` §3.4).</summary>
    public const double RideEyeOver = 0.2;
    double _eyeDt;
    /// <summary>Cuánto va de cabeza el cuerpo de la criatura montada (rad), para los ojos.</summary>
    public double CreatureSteep = 0.0;

    /// <summary>El cuerpo del viajero para medir a qué llega: montado, sentado en la silla (`recursos.md` §5.21).</summary>
    public Vector3 HandsFrom => _onCreature ? _view.Rider.Position : _sim.Rider.Position;

    public Vector3 _eyes(FlightState rider)
    {
        var up = rider.Up;
        // En picada, los ojos se inclinan con la montura: si no, a plomo se
        // miraba el propio regazo (`mount.md` §23).
        double steep = (_view.Mounted || _onCreature) ? D.Clamp((double)(-_view.Active.PitchAngle), 0.0, FlightPhysics.SteepestDive) : 0.0;
        if (_onCreature)
        {
            steep = CreatureSteep;
        }
        if (steep > 0L)
        {
            var ahead = rider.Forward - (up * rider.Forward.Dot(up));
            ahead.Normalize();
            up = (up * System.Math.Cos(steep)) + (ahead * System.Math.Sin(steep));
        }
        // Ojos del viajero dibujado × 1,8 (`primera_persona.md` §2-3).
        var eye = rider.Position + (up * ((TravelerBody.EyeAboveCenter(eyeHeight: _physics.Tuning.EyeHeight, seated: (_view.Mounted || _onCreature) ? 1.0 : 0.0) + TravelerBody.FeetBelowCenter) * Crouch.EyeScale - TravelerBody.FeetBelowCenter));
        double want = 0.0;
        if (_view.Mounted && (_birdModel is not null))
        {
            var top = _bird.HeadTop(up);
            want = System.Math.Max(0.0, (top - eye).Dot(up) + RideEyeOver * _view.Bird.Genome.Size);
        }
        else if (_onCreature && (CreatureHeadTop is not null))
        {
            // En una criatura, igual: la vista pasa por encima de su cabeza
            // (`criaturas.md` §7.3.3); si no, la cabeza tapa medio cuadro.
            want = System.Math.Max(0.0, (CreatureHeadTop - eye).Dot(up) + RideEyeOver + 0.12 * CreatureGirth);
        }
        // Suave: la cabeza se mueve al andar y la vista no debe temblar con ella
        // (`primera_persona.md` §3.4). Por tiempo, no por cuadro.
        _eyeLift += (want - _eyeLift) * (1L - System.Math.Exp((_onCreature ? -2.5 : -9.75) * _eyeDt));
        return eye + (up * _eyeLift);
    }

    public void _stepDeath(double dt)
    {
        if (_deathT < 0L)
        {
            return;
        }
        double before = _deathT;
        _deathT += dt;
        if (before < _fadeIn && _deathT >= _fadeIn)
        {
            _spawn();
            Health.Restore();
            HealthFraction.Value = 1.0;
        }
        if (_deathT >= _fadeIn + _fadeOut)
        {
            _deathT = -1.0;
            Whiteout.Value = 0.0;
            return;
        }
        Whiteout.Value = (_deathT < _fadeIn) ? _deathT / _fadeIn : 1L - ((_deathT - _fadeIn) / _fadeOut);
    }

    /// <summary>Vuelve a aparecer en el prado inicial (por si te pierdes).</summary>
    public void Respawn()
    {
        if (_config is null)
        {
            return;
        }
        _spawn();
    }

    public void Tick(double dt, FlightInput input)
    {
        // El contador, con lo que tardó de verdad: midiendo a 120 decía «120 FPS,
        // peor 8 ms» en pleno parón.
        _countFrame(dt);
        if (_measureHz is var s60_ && s60_ is { } t61_ && t61_ is var hz && (hz > 0L))
        {
            dt = 1L / hz;
        }
        LastInput = input;
        System.Action<string> hitch = HitchLog;
        if (hitch is not null)
        {
            // Las partes finas del picado y las cuevas (`SubLaps`) también.
            SubLaps.Sink ??= (string name, double ms2) => { _frameLaps[name] = (_frameLaps.Get(name) ?? 0.0) + ms2; };
            if (dt > HitchOver)
            {
                _logHitch(hitch, dt);
            }
        }
        if (_config is null)
        {
            return;
        }
        var sw = new DartStopwatch();
        sw.Start();
        // TEMPORAL
        var o62_ = _lapWatch;
        o62_.Reset();
        o62_.Start();
        // Parón de impacto o cámara lenta (`combate.md` §4.6): el mundo
        // avanza más lento mientras dura (cuenta en tiempo real).
        double world = dt;
        if (_slowLeft > 0L)
        {
            _slowLeft -= dt;
            world = dt * _slowScale;
        }
        _tickBody(world, input);
        _lap("resto");
        double ms = (double)sw.ElapsedMicroseconds / 1000;
        if (ms > _worstTick)
        {
            _worstTick = ms;
        }
        if (MemLog.Enabled)
        {
            _memTick[0] += ms;
            _memTick[1]++;
            if (Scene.RenderStats.Latest is var s63_ && s63_ is { } t64_ && t64_ is var r2)
            {
                _memRender[0] += (double)r2.CpuMicros / 1000;
                _memRender[1]++;
            }
        }
        HiddenCensus.Frame(Scene, _world, dt, Autopilot ? "vuelo" : "pie", $"{D.S((_occlusion is { } t65_ ? t65_.State : default(string)))} techo={D.ToStringAsFixed(Underground, 2L)}");
        if (MeasureQuality is var s66_ && s66_ is { } t67_ && t67_ is var q && Autopilot)
        {
            var m = (_measure ??= new PerfMeasurement(q, loadTimes: LoadTimes));
            if (D.Floor((_autoClock / 5L)) != D.Floor((_censusAt / 5L)))
            {
                _censusAt = _autoClock;
                m.AddCensus(_census());
                _nodeCensusPending = true;
            }
            if (_nodeCensusPending)
            {
                var n = _nodeCensus.Step(Scene);
                if (n is not null)
                {
                    _nodeCensusPending = false;
                    m.AddNodes(n);
                }
            }
            SubLaps.Sink ??= (string name, double ms2) => { _frameLaps[name] = (_frameLaps.Get(name) ?? 0.0) + ms2; };
            // [dt] es el hueco que terminó al empezar este tick: lo llenó el
            // cuadro ANTERIOR (su tick, su render y lo que corrió entre medio).
            // Antes se anotaba con las partes de este tick y el culpable de un
            // tirón no salía (`rendimiento.md` §4.4).
            var now = _frameLaps;
            var o68_ = _prevLaps;
            o68_.Clear();
            _frameLaps = o68_;
            _frameLaps.AddAll(_prevTickLaps);
            var o69_ = _prevTickLaps;
            o69_.Clear();
            o69_.AddAll(now);
            _prevLaps = now;
            double prevTick = _prevTickMs;
            _prevTickMs = ms;
            // Lo que costó en la CPU dibujar el cuadro anterior (flutter_scene
            // lo cronometra por pase) y cuántos draw calls hizo.
            if (Scene.RenderStats.Latest is var s70_ && s70_ is { } t71_ && t71_ is var r2)
            {
                _frameLaps["render"] = (double)r2.CpuMicros / 1000;
                _frameLaps["#draws"] = (double)r2.Counters.Draws;
                // Lo que el hilo que dibuja esperó al ayudante (µs) y cuántas
                // cuentas recogió hechas (`rendimiento.md` §10.18).
                _frameLaps["#ayudante espera"] = (double)(FrameLane.WaitedUs - _helperWaited);
                _frameLaps["#ayudante hechas"] = (double)(FrameLane.Taken - _helperTaken);
                _helperWaited = FrameLane.WaitedUs;
                _helperTaken = FrameLane.Taken;
                // Nodos en que entró el recorrido previo (§10, etapa 2).
                long visits = Node.DebugPrePassVisits;
                _frameLaps["#nodos"] = (double)(visits - _visitsSeen);
                _visitsSeen = visits;
                _frameLaps["#binds"] = (double)r2.Counters.PipelineBinds;
                _frameLaps["#builds"] = (double)r2.Counters.PipelineBuilds;
                foreach (var v in r2.Views)
                {
                    foreach (var pass in v.Passes)
                    {
                        var k = $"pase {pass.Name}";
                        _frameLaps[k] = (_frameLaps.Get(k) ?? 0.0) + ((double)pass.CpuMicros / 1000);
                        var d = $"#d {pass.Name}";
                        _frameLaps[d] = (_frameLaps.Get(d) ?? 0.0) + pass.Counters.Draws;
                    }
                }
            }
            if (BranchCost.Instance is { } t72_) t72_.Frame(Scene, _autoClock, _frameLaps.Get("render") ?? 0.0, _frameLaps.Get("#draws") ?? 0.0);
            // Si el render anterior no dibujó: flutter_scene volvió a presentar
            // la imagen de antes (`maxGpuFramesInFlight`). La métrica del cuadro
            // no lo ve (`rendimiento.md` §4.7).
            long paced = Scene.PacedFrameCount;
            _frameLaps["#salteado"] = (paced > _pacedSeen) ? 1.0 : 0.0;
            _pacedSeen = paced;
            // Lo que no fue ni tick ni render (otros eventos del hilo, GC,
            // widgets, esperar el vsync).
            _frameLaps["fuera"] = System.Math.Max(0.0, dt * 1000L - prevTick - (_frameLaps.Get("render") ?? 0L));
            if (BranchCost.Instance is not null)
            {
                // La fila de este cuadro lleva lo que se cambió en el anterior.
                var churn = m.Churn;
                churn.Row(dt * 1000L, prevTick, _frameLaps.Get("render") ?? 0.0, _frameLaps.Entries.Where((DartMapEntry<string, double> e) => DartString.StartsWith(((string)(object)e.Key), "pase ")).Fold(0.0, (double n, DartMapEntry<string, double> e) => n + D.R(e.Value)), _churnPrev);
                _churnPrev = churn.Scan(Scene);
            }
            if (m.Frame(clock: _autoClock, frameMs: dt * 1000L, tickMs: prevTick, laps: _frameLaps, renderScale: D.R(RenderScale.Value)))
            {
                SetHour(22.0);
            }
        }
        // Lo del último cuadro, para las pruebas que anotan sus cuadros lentos
        // (`picar.md` §5): las partes, el tick y el render del anterior.
        var o73_ = LastLaps;
        o73_.Clear();
        o73_.AddAll(_frameLaps);
        o73_["tick"] = ms;
        if (HitchLog is not null)
        {
            var o74_ = _hitchPrev;
            o74_.Clear();
            o74_.AddAll(_frameLaps);
            _hitchPrevTick = ms;
        }
        if (Scene.RenderStats.Latest is var s75_ && s75_ is { } t76_ && t76_ is var r)
        {
            LastLaps["render"] = (double)r.CpuMicros / 1000;
            LastLaps["#builds"] = (double)r.Counters.PipelineBuilds;
            LastLaps["#draws"] = (double)r.Counters.Draws;
            if (LapPasses)
            {
                foreach (var v in r.Views)
                {
                    foreach (var pass in v.Passes)
                    {
                        var k = $"pase {pass.Name}";
                        LastLaps[k] = (LastLaps.Get(k) ?? 0.0) + ((double)pass.CpuMicros / 1000);
                    }
                }
                LastLaps["#ayudante espera"] = (double)(FrameLane.WaitedUs - _helperWaited);
                LastLaps["#ayudante hechas"] = (double)(FrameLane.Taken - _helperTaken);
                _helperWaited = FrameLane.WaitedUs;
                _helperTaken = FrameLane.Taken;
            }
        }
        _frameLaps.Clear();
    }

    public void _logHitch(System.Action<string> @out, double dt)
    {
        var r = Scene.RenderStats.Latest;
        double render = (double)((r is { } t77_ ? ((long?)t77_.CpuMicros) : default(long?)) ?? 0) / 1000;
        var parts = _hitchPrev.Entries.Where((DartMapEntry<string, double> e) => (!DartString.StartsWith(((string)(object)e.Key), "#")) && D.R(e.Value) >= 1L).ToList();
        parts.Sort((DartMapEntry<string, double> a, DartMapEntry<string, double> b) => D.Compare(D.R(b.Value), D.R(a.Value)));
        @out(($"cuadro={D.Round((dt * 1000L))}ms " + $"tick={D.ToStringAsFixed(_hitchPrevTick, 0L)} " + $"render={D.ToStringAsFixed(render, 0L)} " + $"pipelines={((r is { } t78_ ? ((long?)t78_.Counters.PipelineBuilds) : default(long?)) ?? 0)} " + $"fuera={D.ToStringAsFixed((dt * 1000L - _hitchPrevTick - render), 0L)} | " + $"{parts.Take(12L).Map((System.Func<DartMapEntry<string, double>, string>)((DartMapEntry<string, double> e) => $"{((string)(object)e.Key)}={D.ToStringAsFixed(D.R(e.Value), 0L)}")).Join(" ")}"));
    }

    /// <summary>
    /// Mallas visibles por rama de la escena (para `--medir`): cuántas,
    /// cuántas dan sombra y cuántas instancias.
    /// Lo mismo que [_census], para `--prueba-rendimiento` (§9.3).
    /// </summary>
    public DartMap<string, DartMap<string, long>> Census()
    {
        return _census();
    }

    public DartMap<string, DartMap<string, long>> _census()
    {
        var @out = new DartMap<string, DartMap<string, long>>();
        var cam = Scene.Camera;
        void walk(Node n, DartMap<string, long> into)
        {
            if (!n.Visible)
            {
                return;
            }
            var mesh = n.Mesh;
            var inst = n.GetComponent<InstancedMeshComponent>();
            long draws = ((mesh is { } t79_ ? ((long?)t79_.Primitives.Length) : default(long?)) ?? 0) + ((inst is null) ? 0L : 1L);
            if (draws > 0)
            {
                into["mallas"] = (into.Get("mallas") ?? 0) + draws;
                // Las que caen en la vista (las que dibuja la escena).
                if ((cam is not null) && n.IsVisibleTo(cam, new Size(1920.0, 1080.0)))
                {
                    into["vista"] = (into.Get("vista") ?? 0) + draws;
                }
                if (n.ShadowCastingMode != ShadowCastingMode.Off)
                {
                    into["sombra"] = (into.Get("sombra") ?? 0) + draws;
                }
                if (inst is not null)
                {
                    into["instancias"] = (into.Get("instancias") ?? 0) + inst.InstancedMesh.InstanceCount;
                }
            }
            foreach (var c in n.Children)
            {
                walk(c, into);
            }
        }
        foreach (var top in Scene.Root.Children)
        {
            string name = DartString.IsEmpty(top.Name) ? "(sin nombre)" : top.Name;
            walk(top, (@out[name] ??= new DartMap<string, long>()));
            // Con `ALAS_RAMAS`, también por hijo: qué mallas hay en cada rama.
            if ((BranchCost.Instance is { } t80_ ? t80_.Names.Contains(name) : default(bool?)) ?? false)
            {
                foreach (var c in top.Children)
                {
                    walk(c, (@out[$"{name}/{c.Name}"] ??= new DartMap<string, long>()));
                }
            }
        }
        return @out;
    }

    public void _lap(string name)
    {
        double ms = (double)_lapWatch.ElapsedMicroseconds / 1000;
        _lapWatch.Reset();
        if (ms > (_laps.Get(name) ?? 0L))
        {
            _laps[name] = ms;
        }
        _frameLaps[name] = (_frameLaps.Get(name) ?? 0.0) + ms;
    }

    /// <summary>
    /// La vista a pie al bajarte del ave (true: 1.ª persona). El tráiler la
    /// pone en 3.ª antes de soltarse en el aire (`trailer.md` §3).
    /// </summary>
    public bool FootFirstPerson
    {
        set
        {
            _rideCamera.FootFirstPerson = @value;
        }
    }

    public void _setUpGallery(FlightState rider)
    {
        foreach (var it81_ in _gallery)
        {
            var model = it81_.Item1;
            Scene.Remove(model.Root);
        }
        _gallery.Clear();
        var right = rider.Right;
        for (long i = 0; i < global::Worldloom.Features.Mount.Domain.BirdLineage.Values.Length; i++)
        {
            var genome = BirdGenome.FromSeed(BirdGenomeLib.FirstSeedOf(global::Worldloom.Features.Mount.Domain.BirdLineage.Values[i], from: 3L));
            // Volando en el lugar, de perfil y un poco de espaldas, a distintas
            // alturas: se ven las alas abiertas y las cintas ondeando.
            var at = rider.Position + (rider.Forward * 9.0) + (right * (i * 5.0 - 7.5)) + (rider.Up * (D.IsEven(i) ? 0.4 : 1.3));
            var dir = at.Normalized();
            var heading = (right * 0.95) - (rider.Forward * 0.3);
            var state = new BirdState(genome: genome, body: new FlightState(position: at, forward: (heading - (dir * heading.Dot(dir))).Normalized(), mode: MotionMode.Airborne, speed: 10.0, lift: 2.2, wingPhase: i * 1.3));
            var model = new BirdModel(genome);
            Scene.Add(model.Root);
            model.Update(state, 1.0);
            _gallery.Add((model, state));
        }
        // La cámara se aleja y mira un poco hacia abajo para que quepan todas.
        // El ave propia estorbaba en la foto: la galería la esconde.
        if (_birdModel is { } t82_) t82_.Root.Visible = false;
        _followCamera.Zoom(4.0);
        SetQualityMode(global::Worldloom.Features.World.Domain.QualityMode.High);
    }

    public FlightInput _birdDemo(double dt)
    {
        _demoClock += dt;
        double t = _demoClock;
        bool interact = false;
        void at(double when, long stage, System.Action run)
        {
            if (t >= when && (_demoStage == stage))
            {
                _demoStage++;
                run();
            }
        }
        at(5.0, 0L, () => { interact = true; });
        // montar
        at(16.0, 1L, () => { interact = true; });
        // soltarse en el aire
        at(17.5, 2L, () => { interact = true; });
        // llamarla
        at(30.0, 3L, () => { _followCamera.FirstPerson = true; });
        at(36.0, 4L, () => { _followCamera.FirstPerson = false; });
        // Para las capturas: la cámara mira al ave al empezar.
        if (t > 1L && t < 2.2)
        {
            _followCamera.Look(4.0, 0.0);
        }
        // Y muestra otras aves generadas (como la tecla B).
        foreach (var it83_ in DartList<(long, double)>.Of(new (long, double)[] { (0L, 2.6), (1L, 3.4), (2L, 4.2) }))
        {
            long k = it83_.Item1;
            double at2 = it83_.Item2;
            if (t >= at2 && (_demoBirds == k))
            {
                _demoBirds++;
                NextBird();
            }
        }
        if (t < 5L)
        {
            return new FlightInput();
        }
        if (t < 16L)
        {
            // Despega y sube aleteando.
            return new FlightInput(pitch: (t < 6L) ? 0.0 : 0.9, action: D.IsEven(D.Floor((t * 4L))), boost: true, interact: interact);
        }
        if (!_view.Mounted)
        {
            // Picada con W (las alas se barren hacia atrás), y luego abierto.
            return new FlightInput(pitch: (t > 16.4 && t < 17.6) ? 1.0 : 0.0, interact: interact);
        }
        return new FlightInput(pitch: (t < 26L) ? 0.4 : 0.0, turn: 0.3, action: (D.Mod(D.Floor((t * 2L)), 3)) == 0, interact: interact);
    }

    public void _tickBody(double dt, FlightInput input)
    {
        if (Autopilot)
        {
            input = _autopilot();
        }
        if (BirdDemo)
        {
            input = _birdDemo(D.Clamp((double)dt, 0.0, _clock.MaxFrame));
            if (input.Interact)
            {
                _interactLatch = true;
            }
        }
        // El tráiler (`trailer.md`): sus controles en lugar del teclado.
        System.Func<double, FlightInput> script = ScriptInput;
        if (script is not null)
        {
            var s = script(D.Clamp((double)dt, 0.0, _clock.MaxFrame));
            if (s is not null)
            {
                input = s;
            }
            // Quien lee [lastInput] ve lo mismo que la física.
            LastInput = input;
        }
        // Lo visual avanza con el tiempo real (salvo una pausa larga, que se
        // descarta igual que en el reloj de la física).
        double step = D.Clamp((double)dt, 0.0, _clock.MaxFrame);
        if (Stroll is not null)
        {
            input = FlightInput.None;
            _strollT += step;
            var (strollEye, strollView) = Stroll.At(_strollT);
            FollowOverride(strollEye, strollView, 1.0);
        }
        if (((ViewMode)(object)Mode.Value) == ViewMode.Flight)
        {
            // Sin vida: no se controla mientras la pantalla se pone blanca.
            if (_deathT >= 0L)
            {
                input = FlightInput.None;
            }
            input = (Helm is { } t84_ ? t84_(input) : default(FlightInput)) ?? input;
            input = (WildHelm is { } t85_ ? t85_(input, step) : default(FlightInput)) ?? input;
            // Corre ella sola: ni la cámara ni tus opciones de vuelo la llevan.
            bool wild = input.Walk is not null;
            if (input.Action)
            {
                _actionLatch = true;
            }
            // En el suelo se camina en relación a la cámara (`mount.md` §3).
            var heading = _followCamera.Heading;
            var body = _sim.Active;
            Vector3 walk = default;
            RunningOnFoot = false;
            if (body.IsGrounded && heading.Length2 > 0.5 && (!Autopilot))
            {
                var up = body.Up;
                walk = (heading * input.Pitch) + (up.Cross(heading) * input.Turn);
                if (walk.Length > 1L)
                {
                    walk.Normalize();
                }
                bool run = input.Boost && (!_sim.Mounted);
                RunningOnFoot = run && walk.Length2 > 0.04;
                walk.Scale(WalkScale * Crouch.WalkScale(boost: run, walkSpeed: _physics.Tuning.WalkSpeed, runSpeed: _physics.Tuning.RunSpeed));
            }
            // Buceando a pie: nado libre hacia donde miras, también arriba o
            // abajo (`pesca_y_cocina.md` §5.5).
            if (body.IsDiving && (!_onCreature) && heading.Length2 > 0.5 && (!Autopilot) && (!BirdDemo))
            {
                var up = body.Up;
                double pitch = _followCamera.LookPitch;
                var look2 = (heading * System.Math.Cos(pitch)) - (up * System.Math.Sin(pitch));
                walk = (look2 * input.Pitch) + (up.Cross(heading) * input.Turn);
                if (walk.Length > 1L)
                {
                    walk.Normalize();
                }
            }
            // Por el aire con los hilos (`santuarios_y_mazmorras.md` §3): WASD
            // dirige el planeo, el columpio y el impulso.
            bool threads = body.IsFalling && OnOwnFeet;
            if (threads && heading.Length2 > 0.5 && (!Autopilot) && (!BirdDemo))
            {
                walk = (heading * input.Pitch) + (body.Up.Cross(heading) * input.Turn);
                if (walk.Length > 1L)
                {
                    walk.Normalize();
                }
            }
            if (wild)
            {
                walk = input.Walk;
            }
            var drive = DebugWalk;
            if ((drive is not null) && (body.IsGrounded || threads))
            {
                walk = drive.Clone();
                input = new FlightInput(turn: input.Turn, pitch: input.Pitch, action: input.Action || DebugJump, boost: DebugBoost, interact: input.Interact);
            }
            Crouch.Step(step, held: CrouchHeld, allowed: body.IsGrounded && (!_sim.Mounted) && (!body.InWater) && _deathT < 0L);
            // Opciones de control (Esc): invertir arriba/abajo en el aire y
            // manejar el ave con la cámara (va hacia donde miras).
            if ((!body.IsGrounded) && (!Autopilot) && (!BirdDemo) && (!wild))
            {
                double pitch = input.Pitch;
                double turn = input.Turn;
                if (FollowCamera.SteerByCamera && (_sim.Mounted || _onCreature) && heading.Length2 > 0.5)
                {
                    var up = body.Up;
                    var fwd = body.Forward - (up * body.Forward.Dot(up));
                    if (fwd.Length2 > 1e-6)
                    {
                        fwd.Normalize();
                        double angle = System.Math.Atan2(heading.Dot(up.Cross(fwd)), heading.Dot(fwd));
                        turn = D.Clamp((double)(turn + angle * 2.5), -1.0, 1.0);
                    }
                    // Mirar abajo pica, mirar arriba sube.
                    pitch = D.Clamp((double)(pitch - _followCamera.LookPitch * 2.5), -1.0, 1.0);
                }
                // Planeando a pie, W es hacia adelante como al caminar.
                if (InvertFlight && (!body.Gliding))
                {
                    pitch = -pitch;
                }
                // En 1.ª persona se pica mirando: la nariz va adonde miras y el
                // rumbo también (`mount.md` §23).
                double plunge = (_followCamera.FirstPerson && (_sim.Mounted || _onCreature) && (body.Mode == MotionMode.Airborne)) ? DiveLook.Of(_followCamera.LookPitch) : 0.0;
                if (plunge > 0L && heading.Length2 > 0.5)
                {
                    var flat = body.Forward - (body.Up * body.Forward.Dot(body.Up));
                    if (flat.Length2 > 1e-6)
                    {
                        flat.Normalize();
                        turn = D.Clamp((double)(turn + System.Math.Atan2(heading.Dot(body.Up.Cross(flat)), heading.Dot(flat)) * 2.5), -1.0, 1.0);
                    }
                }
                input = new FlightInput(turn: turn, pitch: pitch, action: input.Action, boost: input.Boost, interact: input.Interact, dive: plunge);
                var air = DebugAir;
                if (air is not null)
                {
                    input = new FlightInput(turn: air.Turn, pitch: air.Pitch, action: air.Action, boost: air.Boost, interact: input.Interact, dive: System.Math.Max(plunge, air.Dive));
                }
            }
            // Los titanes se mueven y llevan a quien va en su lomo ANTES de la
            // física, la cámara y el dibujo del cuadro: si no, el viajero y la
            // cámara quedaban un cuadro atrás del lomo y temblaban sobre él
            // (`colosales.md` §12.6.3).
            if (!LateColossus)
            {
                _guard("colosal", OnColossusFrame, step);
                _guard("balsas", OnRaftFrame, step);
                _lap("colosal");
            }
            long steps = _clock.Advance(dt * DebugTimeScale);
            if (Stroll is not null)
            {
                steps = 0L;
            }
            _ride.Walker.FootGlide = FootGlide;
            for (long i = 0; i < steps; i++)
            {
                _simPrev.SetFrom(_sim);
                if (_callLatch)
                {
                    _ride.Call(_sim, CameraHeading);
                    _callLatch = false;
                    // Contesta con un grito (`audio.md` §10.9.1).
                    var at = _sim.Bird.Body.Position;
                    GameSounds.Play(WorldSoundsLib.BirdCall(distance: at.DistanceTo(_cameraPosition), pan: _panTo(at)));
                }
                _ride.Aimed = _interactAimed || BirdDemo;
                // El boost montado gasta estamina; sin ella, no hay boost y la
                // montura va a su velocidad normal (§4.2).
                bool boost = _stepMountStamina(_clock.Step, input, walk);
                _runningOnFoot = boost && (!_sim.Mounted) && (!_onCreature) && _sim.Rider.IsGrounded && (walk is not null) && walk.Length2 > 0.04;
                _ride.Step(_sim, input.CopyWith(boost: boost, walk: walk, action: input.Action || _actionLatch, interact: _interactLatch, dodge: _dodgeLatch && _deathT < 0L, descend: input.Descend || (!wild) && CrouchHeld && (_onCreature || _sim.Rider.InWater || _sim.Rider.IsDiving || (!_sim.Mounted))), _clock.Step);
                _actionLatch = false;
                _interactLatch = false;
                _interactAimed = false;
                _dodgeLatch = false;
                _stepHealth(_clock.Step);
            }
            _stepDeath(step);
            _publishMountStamina();
            _view.SetLerp(_simPrev, _sim, _clock.Alpha);
            _lap("fisica");
            var rider = _view.Rider;
            RiderDrawBase.SetFrom(rider.Position);
            _followCamera.CreaturePitch = _onCreature ? rider.PitchAngle : null;
            _followCamera.Ridden = _view.Mounted || _onCreature;
            if (_onCreature)
            {
                // En la silla real (§7.3.1), con su cabeceo y su alabeo.
                rider.Position.Add(CreatureSeatShift);
                if (CreatureBob != 0)
                {
                    rider.Position.AddScaled(rider.Position.Normalized(), CreatureBob);
                }
                rider.PitchAngle = CreatureSeatPitch;
                rider.Bank = CreatureSeatBank;
            }
            _traveler.RideGirth = _onCreature ? CreatureGirth : 0.0;
            _traveler.RideSection = _onCreature ? CreatureSection : new DartList<(double, double, double)>();
            bool riding = _view.Mounted || _view.Mounting;
            // 1.ª persona a pie por defecto; al montar cualquier montura (el ave
            // o una criatura de tierra o agua), 3.ª detrás; montado, F3 puede
            // entrar a 1.ª; al bajar, lo que tenías a pie (`primera_persona.md`
            // §3, §3.2).
            bool? fp = _rideCamera.Update(riding: riding || _onCreature, firstPerson: _followCamera.FirstPerson);
            if (fp is not null)
            {
                var o86_ = _followCamera;
                o86_.FirstPerson = fp.Value;
                o86_.Facing = false;
            }
            _eyeDt = step;
            var eyes = _eyes(rider);
            if (TalkCam is { } talk) { FollowOverride(talk.Eye, talk.View, talk.Amount); _followCamera.OverrideFov = TalkCamera.Fov; _talkCamOn = true; }
            else if (_talkCamOn) { FollowOverride(null, null, 0.0); _followCamera.OverrideFov = null; _talkCamOn = false; }
            _followCamera.Update(_flight, step, size: _view.Mounted ? 2.5 * _view.Bird.Genome.Size : _onCreature ? System.Math.Max(TravelerBody.CameraSize, CreatureCameraSize) : TravelerBody.CameraSize, head: eyes, freeLook: !_view.Mounted, onFoot: !_view.Mounted);
            // En primera persona la cámara va en la cabeza del viajero: su
            // cabeza y los brazos, no: se ve el cuerpo hasta los pies
            // (`primera_persona_v2.md`).
            // Con la cámara libre se lo ve desde afuera: entero.
            _traveler.OwnEyes = _followCamera.FirstPersonAmount >= 0.5 && _followCamera.OverrideAmount < 0.5;
            _traveler.LookAt.SetFrom(_followCamera.View);
            _traveler.EyeAt.SetFrom(eyes);
            _traveler.Root.Visible = ((!_traveler.OwnEyes) || BodyInView) && (Stroll is null) && TalkCam is not { Amount: > 0.35 };
            _traveler.Crouch = Crouch.Amount;
            _traveler.Update(rider, step, riding: riding || _onCreature, birdSpeed: _onCreature ? System.Math.Abs(rider.Speed) : System.Math.Abs(_view.Bird.Body.Speed));
            // Cada mano del crol que entra al agua salpica (`pesca_y_cocina.md`
            // §5.4.1).
            foreach (var p in _traveler.HandSplashes)
            {
                var d = p.Normalized();
                WaterRipples.Touch(D.Also(d, o87_ => { o87_.Scale(_world.SurfaceRadius(d)); }), 0.22, splash: true);
            }
            _traveler.HandSplashes.Clear();
            // Con la cámara pegada a la cola, la cola se recoge (`mount.md`).
            var bp = _view.Bird.Body.Position;
            var bd = bp.Normalized();
            var o88_ = _bird;
            o88_.Camera = _cameraPosition;
            o88_.Altitude = bp.Length - _world.SurfaceRadius(bd);
            o88_.Shown = Ride.Fade(_view);
            o88_.Update(_view.Bird, step);
            // Con `--foto-arco`/`--foto-armas` el ave no sale en las fotos
            // (`combate.md` §18.24): tapaba la 3.ª persona.
            if (!BirdGallery)
            {
                _bird.Root.Visible = (!Ride.Hidden(_view)) && (!HideBird) && (Stroll is null);
            }
            // Galería: las aves se muestran y se esconden cada 15 s, para medir
            // cuánto cuestan con la misma vista (`mount.md` §14.5).
            _galleryClock += step;
            bool showGallery = D.IsEven((D.ToInt((double)_galleryClock / 15L)));
            foreach (var it89_ in _gallery)
            {
                var model = it89_.Item1;
                var state = it89_.Item2;
                model.Root.Visible = showGallery;
                state.Body.WingPhase += step * 5L;
                model.Update(state, step);
            }
            var view = CameraNode.GlobalTransform;
            ViewCone = new global::Worldloom.Features.Planet.Domain.ViewCone(_cameraPosition, Vector3.Create(view[8L], view[9L], view[10L]), System.Math.Atan(System.Math.Tan(_followCamera.FovY / 2L) * 2.7));
            _lap("camara");
            _guard("frame", OnFrame, step);
            _guard("plumas", OnLoopFrame, step);
            _lap("plumas");
            _guard("recursos", OnCampFrame, step);
            _lap("recursos");
            _guard("criaturas", OnCreatureFrame, step);
            _lap("criaturas");
            _guard("aldeas", OnVillageFrame, step);
            _lap("aldeas");
            if (LateColossus)
            {
                _guard("colosal", OnColossusFrame, step);
                _lap("colosal");
            }
            _guard("bases", OnBuildFrame, step);
            _lap("bases");
            _guard("mapa", OnMapFrame, step);
            _lap("mapa");
            _guard("musica", OnMusicFrame, step);
            _lap("musica");
            // La comida de la montura (§6.5) solo vale montado.
            double meal = (LocalState.Mounted || _onCreature) ? CreatureMeals.MountSpeedScale : 1.0;
            var o90_ = _ride.Flyer;
            o90_.BoostScale = BoostScale * meal;
            o90_.TopSpeedScale = TopSpeedScale * meal;
            o90_.RunScale = meal;
            o90_.GlideScale = BirdGlideScale;
            // La comida también vale en las monturas de tierra y agua
            // (`fauna_por_planeta.md` §6): antes solo llegaba al ave.
            double creatureMeal = _onCreature ? meal : 1.0;
            var o91_ = _ride.Walker;
            o91_.TopSpeedScale = (_onCreature && CreatureFlies) ? TopSpeedScale * creatureMeal : 1.0;
            o91_.RunScale = creatureMeal;
            o91_.GlideScale = _onCreature ? CreatureGlideScale : 1.0;
            o91_.SwimScale = _onCreature ? CreatureSwimScale : 1.0;
            _publishMarks();
            // Rayitas de viento a toda velocidad (solo volando).
            double speed01 = _flight.IsGrounded ? 0.0 : D.Clamp((double)((System.Math.Abs(_flight.Speed) - 4.5) / 17.5), 0.0, 1.0);
            _lap("marcas");
            if (_wind is { } t92_) t92_.Update(camera: _followCamera.Node.GlobalTransform, time: _time, speed01: speed01);
            // Hilos de viento a ras del suelo: de día, cerca del suelo y sin ir
            // rápido (ahí ya están las rayitas de velocidad).
            double altitude = _physics.AltitudeOf(_flight);
            double low = 1L - D.Clamp((double)((altitude - 6L) / 20L), 0.0, 1.0);
            if (_wisps is { } t93_) t93_.Update(time: _time, player: _flight.Position, camera: _cameraPosition, strength: _sky.Daylight * low * (1L - speed01) * (1 - System.Math.Max(Underground, DungeonDark)), breeze: (_weather is { } t94_ ? ((double?)t94_.Wind.Gust) : default(double?)), look: CameraLook);
            _updateLeaves(step);
            _lap("viento");
            _publishHud();
            // Al meter la cámara al agua cambia el ambiente (neblina turquesa).
            // Contra la superficie real (con sus olas), no contra el nivel del
            // mar: con olas de un metro, la cámara puede estar sobre el nivel y
            // aun así debajo de una cresta (o al revés), y el ambiente cambiaba
            // a destiempo.
            _lap("hud");
            var eye = _followCamera.Eye;
            var dir = eye.Normalized();
            // Con margen: rozando las olas, la cámara entraba y salía del agua
            // cada pocos cuadros y la vista parpadeaba entre la neblina de abajo
            // y la de arriba (el dueño: "la sombra se quitaba, se ponía").
            double depth = _world.SurfaceRadius(dir) - eye.Length;
            bool under = _world.IsWater(dir) && depth > (_underwater ? -0.1 : 0.12);
            // Al cruzar la superficie con la cámara, un salpicón donde la cruza
            // (`water.md` §6.2.1): tapa el cambio de un lado al otro.
            if ((under != _underwater) && _world.IsWater(dir))
            {
                WaterRipples.Touch(dir * _world.SurfaceRadius(dir), 0.45, splash: true);
            }
            _underwater = under;
            _underDepth = System.Math.Max(depth, 0.0);
            _underSurface = _world.SurfaceRadius(dir);
        }
        _lap("agua");
        if (_thermals is { } t95_) t95_.Update(step, _cameraPosition, ViewCone);
        // Estilo Ghibli / BotW: sombras rellenas de azul del cielo y borde de
        // luz en los contornos (de noche, la luna y casi nada de relleno).
        _lap("vuelo");
        if (_terrain is { } t96_) t96_.Update(_cameraPosition, step, sunDirection: _sky.LightDirection, fillColor: _fillColor, rimColor: _sky.SkyHorizon * (0.2 + 0.8 * _sky.Daylight), bounceColor: _bounceColor, time: _time);
        _hideBehindTerrain(dt);
        // Cáusticas y luz de agua en el fondo con la cámara abajo (`water.md`
        // §6.2): solo si cambió.
        var terrainMat = (_terrain is { } t97_ ? t97_.Material : default(PreprocessedMaterial));
        var uw = Vector4.Create(_underSurface, _smooth01(_underFog), UnderwaterLook.Caustics * _sky.Daylight, 0.0);
        // Solo si el material lo declara: escribir uno que no existe lanza cada
        // cuadro (pasó en bab2621).
        if ((terrainMat is not null) && terrainMat.Parameters.HasParameter("under_water") && (uw.Y > 0L || _underSent.Y > 0L) && (uw - _underSent).Length2 > 1e-8)
        {
            terrainMat.Parameters.SetVec4("under_water", uw);
            _underSent.SetFrom(uw);
        }
        _lap("terreno");
        SubLaps.Start();
        if (_scenery is { } t98_) t98_.Update(camera: _cameraPosition, dt: step, sunDirection: _sky.LightDirection, fillColor: _fillColor, rimColor: _sky.SkyHorizon * (0.2 + 0.8 * _sky.Daylight), bounceColor: _bounceColor, time: _time, sunColor: _sky.GlowColor);
        if (RockPhoto.Dir is not null)
        {
            (_rockPhoto ??= new RockPhoto(this)).Tick(step, _scenery);
        }
        if (CloudPhoto.Dir is not null)
        {
            (_cloudPhoto ??= new CloudPhoto(this)).Tick(step);
        }
        if (WindPhoto.Dir is not null)
        {
            (_windPhoto ??= new WindPhoto(this)).Tick(step);
        }
        if (SkyPhoto.Dir is not null)
        {
            (_skyPhoto ??= new SkyPhoto(this)).Tick(step);
        }
        foreach (var m in _sharedLook)
        {
            TerrainLookLib.SetTerrainLook(m, camera: _cameraPosition, sunDirection: _sky.LightDirection, fillColor: _fillColor, rimColor: _sky.SkyHorizon * (0.2 + 0.8 * _sky.Daylight), bounceColor: _bounceColor, time: _time);
        }
        SubLaps.Mark("escenario:resto");
        // El espejo de los lagos: fuera de Calidad Baja (`water.md` §14).
        if (_landmarks is { } t99_) t99_.MirrorAllowed = global::Worldloom.Features.Graphics.Domain.GraphicsOptions.Current.Mirrors > 0 && (!LakeMirrorOff) && DeepCave <= 0.5;
        // El mar y los lagos al nivel del mar con los árboles de la orilla y
        // el piso del Fresnel (§14.5); Baja queda como antes.
        bool seaMirror = global::Worldloom.Features.Graphics.Domain.GraphicsOptions.Current.Mirrors > 0 && (!SeaMirrorOld);
        if (_scenery is { } t100_) t100_.ReflectNearTrees = seaMirror && global::Worldloom.Features.Graphics.Domain.GraphicsOptions.Current.Mirrors >= 2;
        if (_ocean is { } t101_) t101_.MirrorFloor = seaMirror;
        if (_landmarks is { } t102_) t102_.Update(camera: _cameraPosition, dt: step, time: _time, sunDirection: _sky.LightDirection, daylight: _sky.Daylight, skyZenith: _sky.SkyZenith, skyHorizon: _sky.SkyHorizon, fillColor: _fillColor, rimColor: _sky.SkyHorizon * (0.2 + 0.8 * _sky.Daylight), bounceColor: _bounceColor, sunColor: _sky.GlowColor, cloudLit: (_sky.SunColor * (0.9 * _sky.Daylight)) + (_sky.SkyTop * 0.35), cloudShade: _sky.SkyBottom * 0.75, wind: (_weather is { } t103_ ? ((double?)t103_.Now.Wind) : default(double?)) ?? 0.0);
        SubLaps.Mark("escenario:hitos");
        _lap("escenario");
        _updateGrass(step);
        _lap("pasto");
        _time = (ClockSync is { } t104_ ? t104_.Advance(_time, step) : default(double?)) ?? (_time + step);
        _world.Time = _time;
        SubLaps.Start();
        _updateWeather(step);
        SubLaps.Mark("cielo:lo-demas");
        _touchWater(step);
        SubLaps.Mark("cielo:agua");
        _sky.Update(_flight.Up, _time);
        SubLaps.Mark("cielo:cielo");
        _lap("cielo");
        // Hondo en la cueva no se dibuja el mar: las cavernas de las cuevas
        // v2.1 bajan del nivel del mar tierra adentro y su superficie se veía
        // como un techo de agua (`cuevas_v2.md` §7).
        bool sea = (!_seaOff) && _deep < 0.5;
        if ((_ocean is not null) && (_ocean.Root.Visible != sea))
        {
            _ocean.Root.Visible = sea;
        }
        var look = CameraNode.GlobalTransform;
        if (_ocean is { } t105_) t105_.Update(_time, _cameraPosition, underwater: _underwater, sunDirection: _sky.SunDirection, daylight: _sky.Daylight, cloudLit: (_sky.SunColor * (0.9 * _sky.Daylight)) + (_sky.SkyTop * 0.35), cloudShade: _sky.SkyBottom * 0.75, skyZenith: _sky.SkyZenith, skyHorizon: _sky.SkyHorizon, forward: D.Also(Vector3.Create(look[8L], look[9L], look[10L]), o106_ => { o106_.Normalize(); }), halfView: System.Math.Atan(System.Math.Tan(_followCamera.FovY / 2L) * 2.7));
        _lap("cielo+mar");
        _updateClouds();
        // Neblina, exposición, bloom… siguen la hora y las nubes en cada cuadro
        // (solo se cambian números: rearmar todo el ambiente daba tirones).
        _lap("nubes");
        _tuneLook(step);
        if (_celVersion != CelStyle.Version)
        {
            _celVersion = CelStyle.Version;
            if (_terrain is { } t107_) t107_.ApplyCel();
            if (_scenery is { } t108_) t108_.ApplyCel();
            foreach (var m in _sharedLook)
            {
                CelStyle.ApplyTo(m);
            }
            if (_landmarks is { } t109_) t109_.ApplyCel();
            if (_grass is { } t110_) t110_.ApplyCel();
            if (_grassTiles is { } t111_) t111_.ApplyCel();
        }
    }

    /// <summary>
    /// Nieve, huellas y ráfagas (`clima.md` §10.8–10.9): quién pisa la
    /// nieve, los uniformes del terreno y del pasto, y lo que el clima le
    /// hace a la física (nieve honda frena; la tormenta empuja y cansa).
    /// </summary>
    public void _updateSnowAndGusts(WeatherRig weather)
    {
        var s = _sim;
        bool onGround(FlightState f)
        {
            return (f.Mode == MotionMode.Grounded) && (!f.InWater);
        }
        var walkers = D.Build(new DartList<(bool Grounded, object Id, Vector3 Position, double Width)>(), l112_ =>
        {
            if (!s.Mounted)
            {
                l112_.Add((Grounded: onGround(s.Rider), Id: "viajero", Position: s.Rider.Position, Width: 0.06));
            }
            l112_.Add((Grounded: onGround(s.Bird.Body), Id: "ave", Position: s.Bird.Body.Position, Width: 0.15));
            foreach ((object Id, Vector3 Position, double Size) m in (CloudMovers is { } t113_ ? t113_() : default(IEnumerable<(object Id, Vector3 Position, double Size)>)) ?? new DartList<(object Id, Vector3 Position, double Size)>())
            {
                l112_.Add((Grounded: m.Position.Length - _world.SurfaceRadius(m.Position.Normalized()) < 0.45, Id: m.Id, Position: m.Position, Width: (m.Size < 1L) ? 0.06 : 0.15));
            }
            if ((SnowWalkers is { } t114_ ? t114_() : default(IEnumerable<(bool Grounded, object Id, Vector3 Position, double Width)>)) is { } s115_) l112_.AddAll(s115_);
        });
        weather.UpdateGround(time: _time, camera: _cameraPosition, origin: TerrainLookLib.PatternOriginOf(_cameraPosition), walkers: walkers);
        var terrain = _terrain;
        if (terrain is not null)
        {
            weather.SnowUniforms.ApplyTo(terrain.Material);
            weather.ShelterUniforms.ApplyTo(terrain.Material);
        }
        foreach (var m in _sharedLook)
        {
            weather.SnowUniforms.ApplyTo(m);
            weather.ShelterUniforms.ApplyTo(m);
        }
        if (_grassTiles is { } t116_) t116_.SetSnow(weather.Now.SnowCover, weather.Now.SnowLine);
        // Viento del clima (`clima.md` §11.3): ráfagas en el pasto y la
        // escenografía; el sonido oye la misma ráfaga (`audio.md` §9.5).
        var wind = weather.WindUniforms;
        if (_grassTiles is var s117_ && s117_ is { } t118_ && t118_ is var g)
        {
            wind.ApplyTo(g.Material);
        }
        if (_terrain is { } land)
        {
            wind.ApplyTo(land.Material);
        }
        foreach (var m in (_scenery is { } t119_ ? t119_.Materials : default(IEnumerable<PreprocessedMaterial>)) ?? new DartList<PreprocessedMaterial>())
        {
            wind.ApplyTo(m);
        }
        // (Se reasigna cada cuadro: si el mundo se rearma, nunca queda el
        // clima de antes.)
        GameSounds.Install();
        GameSounds.WindAt = (Vector3 p, double t) => (Base: weather.Wind.Base, Gust: weather.WindGustAt(p, t));
        double depth = weather.SnowDepthAt("viajero", s.Rider.Position);
        var o120_ = _ride.Walker;
        o120_.GroundSpeedScale = SnowGround.WalkScale(depth);
        o120_.Gust = weather.GustAt(s.Rider.Position, _time);
        double birdDepth = weather.SnowDepthAt("ave", s.Bird.Body.Position);
        var o121_ = _ride.Flyer;
        o121_.GroundSpeedScale = SnowGround.WalkScale(birdDepth * 0.5);
        o121_.Gust = weather.GustAt(s.Bird.Body.Position, _time);
        o121_.AirDrain = weather.FlightDrain;
    }

    /// <summary>
    /// El clima donde está la cámara (`clima.md` §10): nubes que se cargan
    /// y luz gris.
    /// </summary>
    public void _updateWeather(double step)
    {
        RippleUniforms.Update(WaterRipples, _time);
        if (_landmarks is { } t122_) t122_.SetRipples(RippleUniforms);
        var weather = _weather;
        if (weather is null)
        {
            return;
        }
        SubLaps.Mark("cielo:ondas");
        weather.Update(step, _cameraPosition, _time, light: _fillColor, underwater: _underwater, roofAt: RainRoofs.IsEmpty ? (System.Func<Vector3, double?>)(null) : (System.Func<Vector3, double?>)(RainRoofAt));
        SubLaps.Mark("cielo:clima");
        _updateSnowAndGusts(weather);
        _sky.Gloom = weather.Now.Gloom;
        // Olas de tormenta (las mismas en el dibujo y al flotar).
        // Lo que se oye del clima (`audio.md` §14): la lluvia, el viento y los truenos que llegan.
        GameSounds.Storm(StormLevels.Of(System.Math.Max(weather.Now.Rain, 0.0), weather.Wind.Base, weather.Wind.Gust, weather.ShelterUniforms.CameraCover, UnderwaterAmount,
            aboveClouds: _cameraPosition.Length - weather.BaseClouds.SeaRadius > weather.BaseClouds.Bottom + 25L));
        foreach (var cue in weather.TakeThunder())
        {
            GameSounds.Thunder(cue.Loudness * (1L - 0.8 * UnderwaterAmount), cue.Distance);
        }
        if (_ocean is { } t123_) t123_.SetWeather(storm: weather.Now.Waves, rain: weather.Now.Rain);
        // Suelo mojado y charcos.
        if (_terrain is { } t124_) t124_.SetWeather(wetness: weather.Now.Wetness, rain: weather.Now.Rain);
        SubLaps.Mark("cielo:nieve");
        var f = weather.CloudsChanged();
        if (f is null)
        {
            return;
        }
        _cloudField = f;
        if (_clouds is { } t125_) t125_.Field = f;
        if (_ocean is { } t126_) t126_.SetClouds(f);
        if (_terrain is { } t127_) t127_.SetClouds(f);
        if (_grass is { } t128_) t128_.SetClouds(f);
        if (_grassTiles is { } t129_) t129_.SetClouds(f);
        if (_scenery is { } t130_) t130_.SetClouds(f);
        if (_landmarks is { } t131_) t131_.SetClouds(f);
        foreach (var m in _sharedLook)
        {
            CloudShadowParamsLib.SetCloudShadowParams(m, f);
        }
    }

    /// <summary>
    /// Nubes: el sol y, si la cámara quedó dentro de una nube, niebla blanca
    /// alrededor. Sin rastro (dueño, 2026-12-06): se cruzan sin que nada se
    /// abra ni se mueva (`clouds.md` §4.1).
    /// </summary>
    public void _updateClouds()
    {
        var @field = _cloudField;
        var clouds = _clouds;
        if ((@field is null) || (clouds is null))
        {
            return;
        }
        // Con la cámara bajo el agua no se dibujan (`water.md` §6.2): su pase
        // va después del agua y sin la niebla, y salían delante del fondo. El
        // cielo se ve por la ventana de Snell de la superficie.
        bool show = (!_cloudsOff) && _underFog < 0.5;
        if (show != _cloudsShown)
        {
            _cloudsShown = show;
            clouds.Visible = show;
        }
        if (_weather is { } sky) clouds.SetWeather(sky.Around, sky.BaseClouds, global::Worldloom.Features.Weather.Presentation.WeatherRig.LowerBy, sky.CloudLight);
        clouds.Dusk = _sky.CloudDusk;
        if (_towers is { } towers) towers.Update(_cameraPosition, _world.SeaRadius, PlanetSeed ?? 0, _time, show ? (1 - Underground) * (1 - 0.9 * System.Math.Clamp(_sky.Gloom, 0, 1)) : 0, _sky);
        clouds.Update(camera: _cameraPosition, time: _time, sunDirection: _sky.LightDirection, sunColor: _sky.SunColor * _sky.Shine * ((_weather is { } t132_ ? ((double?)t132_.CloudLight) : default(double?)) ?? 1.0), skyTop: _sky.SkyTop + (_flashTint * (2.5 * ((_weather is { } t133_ ? ((double?)t133_.Flash) : default(double?)) ?? 0L))), skyBottom: _sky.SkyBottom + (_flashTint * (2.0 * ((_weather is { } t134_ ? ((double?)t134_.Flash) : default(double?)) ?? 0L))), wakes: new DartList<(Vector4 A, Vector4 B, double Size)>(), moonDirection: _sky.MoonDirection, moonGlow: _sky.MoonGlow);
        clouds.ShaftScale = (_weather is { } t135_ ? ((double?)t135_.ShaftScale) : default(double?)) ?? 1.0;
        clouds.TitanShade = TitanShade * ((TitanHazeStage >= 2) ? 1.0 : 0.9);
        // Densidad donde está la cámara.
        _cloudInside = (((ViewMode)(object)Mode.Value) == ViewMode.Flight) ? _cloudAt(@field, _cameraPosition) : 0.0;
    }

    /// <summary>Cuánta nube hay ahora en [p] (fotos).</summary>
    public double CloudAt(Vector3 p) => _cloudAt(_cloudField, p);

    /// <summary>Cuánta nube hay en [p]: la pintada (`clouds.md` §16) y, donde el aire está cargado, la de humo.</summary>
    double _cloudAt(CloudField field, Vector3 p)
    {
        double charge = _weather is { } w ? w.Around.ChargeAt(p, _time) : 0;
        double share = CloudRenderer.Painted ? global::Worldloom.Features.Sky.Domain.PaintedClouds.Share(charge) : 0;
        double painted = share <= 0 ? 0 : System.Math.Max(global::Worldloom.Features.Sky.Domain.PaintedClouds.Low(field, p, _time, charge), global::Worldloom.Features.Sky.Domain.PaintedClouds.High(field.High, p, _time, charge));
        double smoke = share >= 1 ? 0 : System.Math.Max(field.Density(p, _time), field.High.Density(p, _time));
        return smoke + (painted - smoke) * share;
    }

    /// <summary>
    /// Luz que rebota del suelo soleado: el verde-ocre del pasto teñido por
    /// el color del sol (dorado al atardecer), nada de noche.
    /// </summary>
    public Vector3 _bounceColor
    {
        get => _inCave((D.Also(Vector3.Create(0.34, 0.36, 0.17), o136_ =>
        {
            o136_.Multiply(_sky.SunColor);
            o136_.Scale(_sky.Daylight * (1L + 0.9 * _sky.GoldenHour));
        })) + (_nightBounce * _sky.Moonlight), CaveBounce);
    }

    // De noche el cielo casi no rellena: se suma un azul de luna para que lo
    // que no da la luz quede azul oscuro, nunca negro.
    public Vector3 _fillColor
    {
        get
        {
            double g = _sky.GoldenHour;
            return _inCave((((_sky.SkyTop * (1L - 0.45 * g)) + (Vector3.Create(0.95, 0.68, 0.45) * (0.45 * g))) * (0.15 + 0.85 * _sky.Daylight)) + (_nightFill * (1L - _sky.Daylight)), CaveFill);
        }
    }

    /// <summary>
    /// Hondo en la cueva, el relleno del cielo del terreno (que va como
    /// emisivo, aparte de [Scene.environmentIntensity]) pasa a uno gris
    /// oscuro: con el del cielo el piso de la caverna se veía celeste
    /// pálido de día (`cuevas_v2.md` §7).
    /// </summary>
    public Vector3 _inCave(Vector3 sky, Vector3 cave)
    {
        return (_deep <= 0L) ? sky : (sky * (1L - _deep)) + (cave * _deep);
    }

    public void _updateGrass(double dt)
    {
        // Hacia dónde va (para tener lista la hierba donde va a llegar).
        var last = _lastGrassPlayer ?? _flight.Position;
        Vector3 velocity = (dt > 0L) ? (_flight.Position - last) / dt : new Vector3(default(Vector3.CtorZero));
        _lastGrassPlayer = _flight.Position.Clone();
        bool flying = ((ViewMode)(object)Mode.Value) == ViewMode.Flight;
        var tiles = _grassTiles;
        bool v1 = flying && ((!((bool)(object)GrassV2.Value)) || (tiles is null));
        // La hierba vieja (v1, tecla de prueba) entra a la escena solo cuando
        // se pide: si estaba siempre, su shader se compilaba al cargar
        // (3,4 s en ANGLE, `rendimiento.md` §7) para nada.
        if (v1 && (_grass is null))
        {
            D.Unawaited(_loadOldGrass());
        }
        var grass = _grass;
        if (v1 && (grass is not null) && (!_grassV1InScene))
        {
            _grassV1InScene = true;
            Scene.Add(grass.Root);
        }
        if (grass is { } t137_) t137_.Root.Visible = v1;
        if (tiles is { } t138_) t138_.Root.Visible = flying && ((bool)(object)GrassV2.Value);
        if (!flying)
        {
            return;
        }
        // Volando a ras (< 3 u), el aire de las alas aplasta la hierba.
        double altitude = _physics.AltitudeOf(_flight);
        double wing = _flight.IsGrounded ? 0.0 : (1L - D.Clamp((double)(altitude / 3L), 0.0, 1.0)) * (0.4 + 0.6 * D.Clamp((double)(System.Math.Abs(_flight.Speed) / 8L), 0.0, 1.0));
        // El rastro: solo al tocar la hierba (caminando o rozándola al volar).
        _grassTrail.Record(_flight.Position, _time, touching: _flight.IsGrounded || altitude < 0.15);
        if ((tiles is not null) && ((bool)(object)GrassV2.Value))
        {
            // El alto de verdad de la imagen: la captura va a tamaño completo.
            double rows = TrailerCapture.On ? (double)TrailerCapture.Height : ((FlutterView)(object)PlatformDispatcher.Instance.Views.First).PhysicalSize.Height * D.R(RenderScale.Value);
            tiles.Talk = TalkCam?.Amount ?? 0;
            tiles.Update(pixel: (SceneDepthReuse.Enabled && rows > 0L) ? (2L * System.Math.Tan(_followCamera.FovY / 2L)) / rows : 0.0, trail: _grassTrail.Active(_time), camera: _cameraPosition, player: _flight.Position, time: _time, wing: wing, above: altitude, buried: GrassBurialLib.GrassBuried(deep: _deep, cover: _cover, depth: CaveDepth), fillColor: _fillColor, sunDirection: _sky.LightDirection, sunColor: _sky.GlowColor, night: _sky.Moonlight, bounceColor: _bounceColor, dt: dt);
            return;
        }
        if (grass is { } t139_) t139_.Update(trail: _grassTrail.Active(_time), velocity: velocity, camera: _cameraPosition, player: _flight.Position, time: _time, wing: wing, fillColor: _fillColor, sunDirection: _sky.LightDirection, sunColor: _sky.GlowColor, bounceColor: _bounceColor, dt: dt);
    }

    public async Task _loadOldGrass()
    {
        var config = _config;
        var clouds = _cloudField;
        if (_oldGrassLoading || (config is null) || (clouds is null))
        {
            return;
        }
        _oldGrassLoading = true;
        var g = await GrassRenderer.Create(config);
        g.SetClouds(clouds);
        await g.Load(_cameraPosition);
        _oldGrassLoading = false;
        // Cambió de planeta o salió mientras se armaba.
        if (_disposed || (!D.Identical(_config, config)))
        {
            g.Dispose();
            return;
        }
        _grass = g;
    }

    public void _countFrame(double dt)
    {
        // El cuadro más trabado mientras carga: si pasa de unos segundos,
        // Windows marca «No responde».
        if (_loadingPlanet)
        {
            long ms = D.Round((dt * 1000L));
            if (ms > (LoadTimes.Get("cuadro_max_cargando") ?? 0))
            {
                LoadTimes["cuadro_max_cargando"] = ms;
            }
        }
        _frames++;
        _frameTime += dt;
        if (dt > _worst)
        {
            _worst = dt;
        }
        if (_frameTime >= 0.5)
        {
            if (Autopilot || (PerfLog && ((_frames / _frameTime) < 30L || _worst > 0.2)))
            {
                // TEMPORAL: registro de rendimiento (vuelo de prueba, o tirones
                // del dueño jugando, para cazar la caída a 1 FPS).
                new DartFile("perf_log.txt").WriteAsStringSync(($"t={D.ToStringAsFixed(_time, 1L)} fps={D.ToStringAsFixed((_frames / _frameTime), 0L)} " + $"worst={D.Round((_worst * 1000L))} tick={D.ToStringAsFixed(_worstTick, 1L)} [{_laps.Entries.Map((System.Func<DartMapEntry<string, double>, string>)((DartMapEntry<string, double> e) => $"{((string)(object)e.Key)}={D.ToStringAsFixed(D.R(e.Value), 1L)}")).Join(" ")}] nube={D.ToStringAsFixed(_cloudFog, 2L)} v={D.ToStringAsFixed(_flight.Speed, 0L)} alt={D.S((_config is null) ? (object)(0L) : (object)(D.ToStringAsFixed(_physics.AltitudeOf(_flight), 0L)))} " + $"{(((bool)(object)GrassV2.Value) ? (_grassTiles is { } t140_ ? t140_.DebugStats : default(string)) ?? "" : (_grass is { } t141_ ? t141_.DebugStats : default(string)) ?? "")} {((_terrain is { } t142_ ? t142_.DebugStats : default(string)) ?? "")} {((_scenery is { } t143_ ? t143_.DebugStats : default(string)) ?? "")}\n"), mode: DartFileMode.Append);
            }
            Fps.Value = _frames / _frameTime;
            if (((global::Worldloom.Features.World.Domain.QualityMode)(object)QualityMode.Value) == global::Worldloom.Features.World.Domain.QualityMode.Auto)
            {
                // Hondo en la cueva el cuadro es de la CPU (`cuevas_v2.md` §10):
                // bajar la resolución no lo acelera y desenfoca la pared cercana.
                // Ahí, resolución entera; al salir, vuelve el escalón automático.
                if (DeepCave > 0.5)
                {
                    _caveScaleHeld = true;
                    if (D.R(RenderScale.Value) != 1)
                    {
                        _applyScale(1.0);
                    }
                }
                else if (_caveScaleHeld)
                {
                    _caveScaleHeld = false;
                    _applyScale(_autoQuality.Scale);
                }
                else if (_autoQuality.Sample(D.R(Fps.Value), _frameTime, loading: _loadingPlanet || (_config is null)))
                {
                    _applyScale(_autoQuality.Scale);
                }
            }
            if (_config is not null)
            {
                Hour.Value = _cycle.LocalHour(_flight.Up, _time);
            }
            WorstFrameMs.Value = _worst * 1000L;
            _worst = 0.0;
            _worstTick = 0.0;
            _laps.Clear();
            _frames = 0L;
            _frameTime = 0.0;
        }
    }

    public Vector3 _cameraPosition
    {
        get => (((ViewMode)(object)Mode.Value) == ViewMode.Flight) ? _followCamera.Eye : _orbitNode.GlobalTransform.GetTranslation();
    }

    public void _publishHud()
    {
        var s = _flight;
        bool mounted = _view.Mounted;
        string state = default;
        if (_view.Mounting)
        {
            state = "Subiendo al ave";
        }
        else if (mounted)
        {
            state = s.IsGrounded ? (s.InWater ? "Ave flotando" : "Ave caminando") : ((s.Updraft > 0.5) ? "Ave en corriente" : "Volando en el ave");
        }
        else if (s.IsDiving)
        {
            state = "Buceando";
        }
        else if (s.IsFalling)
        {
            state = (s.PitchAngle < (-0.8)) ? "Picada" : "Caída libre";
        }
        else if (s.Tumble > 0L)
        {
            state = "¡Voltereta!";
        }
        else
        {
            state = (!s.InWater) ? "A pie" : (s.Wading ? "Vadeando" : ((s.Afloat || mounted) ? "Nadando" : "A pie"));
        }
        double speed = (mounted && (!s.IsGrounded)) ? System.Math.Abs(s.Speed) : s.Velocity.Length;
        Hud.Value = (Altitude: _physics.AltitudeOf(s), Bird: BirdName, BirdComing: _view.Bird.Mode == BirdMode.Coming, InUpdraft: s.Updraft > 0.5, MaxSpeed: mounted ? _ride.Flyer.Tuning.MaxSpeed : 30.0, Mounted: mounted, Speed: speed, State: state);
    }

    public void _publishMarks()
    {
        var bird = _view.Bird.Body;
        Vector3 prompt = _ride.CanMount(_sim) ? (Vector3)(bird.Position + (bird.Up * (1.2 * _view.Bird.Genome.Size))) : (Vector3)(null);
        Vector3 coming = (_view.Bird.Mode == BirdMode.Coming) ? (Vector3)(bird.Position) : (Vector3)(null);
        var tags = D.Build(new DartList<(Vector3 At, double Far, string Name)>(), l144_ =>
        {
            if ((NameTags is { } t145_ ? t145_() : default(DartList<(Vector3 At, double Far, string Name)>)) is { } s146_) l144_.AddAll(s146_);
            if ((CreatureTags is { } t151_ ? t151_() : default(DartList<(Vector3 At, double Far, string Name)>)) is { } s152_) l144_.AddAll(s152_);
            if ((VillageTags is { } t153_ ? t153_() : default(DartList<(Vector3 At, double Far, string Name)>)) is { } s154_) l144_.AddAll(s154_);
            if ((FarmTags is { } t155_ ? t155_() : default(DartList<(Vector3 At, double Far, string Name)>)) is { } s156_) l144_.AddAll(s156_);
        });
        (Vector3 BirdComing, Vector3 MountPrompt, DartList<(Vector3 At, double Far, string Name)> Tags) old = (((Vector3 BirdComing, Vector3 MountPrompt, DartList<(Vector3 At, double Far, string Name)> Tags))(object)Marks.Value);
        if ((prompt is null) && (coming is null) && tags.IsEmpty && (old.MountPrompt is null) && (old.BirdComing is null) && old.Tags.IsEmpty)
        {
            return;
        }
        Marks.Value = (BirdComing: coming, MountPrompt: prompt, Tags: tags);
    }

    public void _spawn()
    {
        // Fogata o lecho donde descansaste (`recursos.md` §9.4).
        (Vector3, Vector3)? spot = (SpawnSpot is { } t158_ ? t158_() : default((Vector3, Vector3)?));
        var dir = (spot is { } t159_ ? t159_.Item1.Normalized() : default(Vector3)) ?? _config.Start?.At.Clone() ?? SpawnPointLib.FindSpawnDirection(elevationAt: (Vector3 d) => _sampler.Elevation(d.X, d.Y, d.Z), preferred: _morning, seed: _config.Seed, accept: (Vector3 d) => _sampler.Plates.ContinentAt(d.X, d.Y, d.Z).Id == _sampler.Plates.StartId);
        // Con el sol adelante y a un lado (como la referencia): contraluz, el
        // pasto brilla y el sol entra en cuadro arriba.
        var sun = _sky.SunDirection;
        var toSun = sun - (dir * sun.Dot(dir));
        Vector3 forward = (toSun.Length2 < 1e-6) ? dir.Cross(Vector3.Create(0.0, 1.0, 0.0)) : (toSun.Normalized() * 0.75) + (dir.Cross(toSun).Normalized() * 0.65);
        forward = forward.Normalized();
        // Galería: de espaldas al sol, para ver las aves iluminadas de frente.
        if (BirdGallery)
        {
            forward = -forward;
        }
        if (spot is not null)
        {
            var look = spot.Value.Item2 - (dir * spot.Value.Item2.Dot(dir));
            if (look.Length2 > 1e-8)
            {
                forward = look.Normalized();
            }
        }
        else if (!BirdGallery && _config.Start is { } start) forward = start.Look.Clone();
        else if (!BirdGallery)
        {
            var at = (SpawnLookAt is { } t160_ ? t160_(dir * _world.SurfaceRadius(dir)) : default(Vector3));
            if (at is not null)
            {
                var to = at.Normalized() - dir;
                var look = to - (dir * to.Dot(dir));
                if (look.Length2 > 1e-12)
                {
                    forward = look.Normalized();
                }
            }
        }
        // En coop, los invitados aparecen detrás del anfitrión, alternando
        // lados, mirando hacia el mismo lado: al entrar lo ven adelante (§6).
        if (SpawnSlot > 0 && (spot is null))
        {
            var right = dir.Cross(forward).Normalized();
            double side2 = D.IsOdd(SpawnSlot) ? 1.5 : -1.5;
            double back = 3.0 + 2.0 * (D.DivInt((SpawnSlot - 1), 2));
            var offset = (right * side2) - (forward * back);
            var moved = (dir + (offset / _world.SurfaceRadius(dir))).Normalized();
            dir.SetFrom(moved);
            forward = (forward - (dir * forward.Dot(dir))).Normalized();
        }
        var rider = new FlightState(position: dir * (_world.SurfaceRadius(dir) + _physics.Tuning.GroundOffset), forward: forward);
        // El ave espera a un costado, mirándote.
        var side = (rider.Position + (rider.Right * (0.6 + 1.1 * _ride.FlyerGenome.Size)) + (forward * 0.5)).Normalized();
        var genome = _ride.FlyerGenome;
        var bird = new BirdState(genome: genome, body: new FlightState(position: side * (_world.SurfaceRadius(side) + genome.GroundOffset), forward: forward));
        _ride.Pilot.Settle(bird, face: rider.Position);
        if (_simReady)
        {
            _birdStatus = _sim.Status;
        }
        _sim = new RideState(rider: rider, bird: bird);
        _simReady = true;
        _sim.Status = _birdStatus;
        if (_birdStatus == global::Worldloom.Features.Mount.Domain.BirdStatus.Wild)
        {
            _toNest(_sim);
        }
        if (_birdStatus == global::Worldloom.Features.Mount.Domain.BirdStatus.Resting)
        {
            _sim.Bird.Timer = Ride.RestFade;
        }
        _simPrev = _sim.Copy();
        _view = _sim.Copy();
        _clock.Reset();
        _traveler.Update(_view.Rider, 1.0);
        _bird.Update(_view.Bird, 1.0);
        _followCamera.Snap(_flight);
        if (BirdGallery)
        {
            _setUpGallery(rider);
        }
        _publishHud();
    }

    public void _applyMode(ViewMode m)
    {
        Mode.Value = m;
        // Las corrientes solo sirven de cerca; desde órbita parecen pelos.
        if (_thermals is { } t161_) t161_.Root.Visible = m == ViewMode.Flight;
        if (m != ViewMode.Flight)
        {
            if (_wind is { } t162_) t162_.Root.Visible = false;
            if (_wisps is { } t163_) t163_.Root.Visible = false;
        }
        // Desde órbita todo está lejos: se pide más detalle para que las
        // costas no se vean escalonadas.
        if (_terrain is { } t164_) t164_.Detail = (m == ViewMode.Flight) ? _flightDetail : 2.2;
        if (m == ViewMode.Flight)
        {
            _followCamera.Component.MakeActive();
            _followCamera.Snap(_flight);
        }
        else
        {
            _orbitCamera.MakeActive();
        }
        _setUpLook(m);
    }

    /// <summary>
    /// Arma el ambiente completo (cielo, efectos, neblina). Solo al cambiar
    /// de modo o al meter la cámara al agua: lo que cambia con la hora y las
    /// nubes lo ajusta [_tuneLook] cada cuadro sin rearmar nada (rearmarlo al
    /// entrar y salir de una nube daba micro-tirones). Los efectos tampoco se
    /// prenden y apagan con la hora: se bajan a cero (prender uno nuevo puede
    /// pedir compilar un shader en pleno vuelo).
    /// </summary>
    public void _setUpLook(ViewMode m)
    {
        bool flying = m == ViewMode.Flight;
        // La oclusión ambiental obliga a un pase de profundidad extra (todos
        // los objetos otra vez, ~3,5 ms de CPU en la medición): solo en Alta.
        var o = global::Worldloom.Features.Graphics.Domain.GraphicsOptions.Current;
        bool ao = flying && o.Contact && _fullTierWarm;
        bool rays = flying && o.SunRays;
        // Fuera de Alta nadie lee la profundidad antes del color: sale de esa
        // pasada y la escena se dibuja una vez (`rendimiento.md` §10.10). Con
        // MSAA no se puede leer.
        SceneDepthReuse.Enabled = OneScenePass && (!o.FineEdges);
        Scene.AntiAliasingMode = SceneDepthReuse.Enabled ? AntiAliasingMode.Fxaa : AntiAliasingMode.Auto;
        // Ojo: EnvironmentSettings también lleva el cielo. Si no se pasan,
        // asignarlo borra el skybox (fondo negro).
        Scene.EnvironmentSettings = new EnvironmentSettings(skybox: Scene.Skybox, skyEnvironment: Scene.SkyEnvironment, environmentTransform: Scene.EnvironmentTransform, toneMapping: ToneMappingMode.Aces, colorGradingEnabled: true, saturation: 1.2, contrast: 1.08, bloomEnabled: true, bloomThreshold: 0.95, bloomScatter: 0.8, lensFlareEnabled: flying, lensFlareGhostCount: 2L, lensFlareHaloIntensity: 0.35, lensFlareChromaticAberration: 0.002, godRaysEnabled: rays, godRaysDensity: 0.35, godRaysAnisotropy: 0.75, godRaysStepCount: 16L, godRaysMaxDistance: 160.0, vignetteEnabled: true, vignetteIntensity: 0.2, fogEnabled: flying, fogMode: FogMode.Exponential, fogSunInScatterExponent: 9.0, fogMaxOpacity: 0.85, ambientOcclusionEnabled: ao, ambientOcclusionMethod: AmbientOcclusionMethod.GroundTruth, ambientOcclusionIntensity: 0.45);
        _tuneLook(0.0);
    }

    /// <summary>
    /// Lo que cambia con la hora, las nubes y el agua: solo números, cada
    /// cuadro (`lighting.md`, hora dorada).
    /// </summary>
    public void _tuneLook(double dt)
    {
        bool flying = ((ViewMode)(object)Mode.Value) == ViewMode.Flight;
        double rate = (dt <= 0L) ? 1.0 : System.Math.Min(1.0, dt * 5L);
        // La niebla de nube entra y sale suave (antes iba en 4 escalones).
        // Más lenta que lo demás (`clouds.md` §14): cruzando los bollos con
        // huecos la densidad en la cámara va y viene, y con el ritmo de antes
        // (0,2 s) el paisaje y las nubes de alrededor se apagaban y volvían
        // por partes al subir volando.
        double fogRate = (dt <= 0L) ? 1.0 : System.Math.Min(1.0, dt * CloudVeil.Rate);
        _cloudFog += ((flying ? _cloudInside : 0.0) - _cloudFog) * fogRate;
        double cloud = _smooth01(_cloudFog / 0.25);
        // Bajo el agua, también en una transición corta (antes de golpe).
        _underFog += (((flying && _underwater) ? 1.0 : 0.0) - _underFog) * rate;
        double under = _smooth01(_underFog);
        // La hora dorada (sol bajo): aire tibio y brumoso como la referencia
        // del dueño (un atardecer). Al mediodía queda el aspecto de siempre.
        double golden = _sky.GoldenHour;
        double day = _sky.Daylight;
        // Clima (`clima.md` §10.2): cielo gris y bruma de lluvia.
        double gloom = (_weather is { } t165_ ? ((double?)t165_.Now.Gloom) : default(double?)) ?? 0.0;
        double rain = (_weather is { } t166_ ? ((double?)t166_.Now.Precipitation) : default(double?)) ?? 0.0;
        double flash = (_weather is { } t167_ ? ((double?)t167_.Flash) : default(double?)) ?? 0.0;
        double sunUp = _smooth01((day - 0.1) / 0.2) * (1L - under) * (1L - 0.9 * gloom);
        // Bajo techo de roca: sin sol y casi sin cielo (`picar.md` §13).
        double covered = System.Math.Max(Underground, DungeonDark);
        _cover += (covered - _cover) * rate * 0.6;
        _sky.Cover = _cover;
        // Con el sol fuerte, más exposición quemaba el pasto a un verde
        // blanquecino; más al atardecer: con el sol rasante quedaba oscuro.
        // (Solo se asigna si cambió: no ensuciar el motor cada cuadro.)
        // De noche, más exposición y más cielo: la noche se lee (Ghibli).
        double night = 1L - day;
        // Bajo el agua (`water.md` §6.1), un poco más oscuro.
        // Con la luna ya alta, la mitad (`lighting.md`, «Noche más oscura»,
        // segunda vuelta): la luz de la luna casi no movía el prado; lo
        // aclaraban la exposición y el relleno del cielo.
        double exposure = (0.72 + 0.04 * golden + 0.2 * night) * (1L - 0.16 * gloom * day) * NightLook.ExposureScale(_sky.Moonlight, keep: NightExposure) * (1L - UnderwaterLook.DimAt(_underDepth) * under) * (1L + 0.35 * _cover);
        if (_differs(Scene.Exposure, exposure))
        {
            Scene.Exposure = exposure;
        }
        // El cielo rellena mucho menos que el sol: se nota de dónde viene la luz.
        // De noche menos que antes (`lighting.md`, «Noche más oscura»): que la
        // antorcha tenga sentido.
        // Hondo en la cueva, casi sin cielo: el relleno azul del cielo lavaba
        // la roca de celeste pálido; la marcan los hongos y la antorcha
        // (`cuevas_v2.md` §7).
        double env = (0.38 + 0.15 * golden + 0.12 * night + 1.6 * flash) * (1L - 0.74 * _cover) * (1L - CaveSkyCut * _deep);
        if (_differs(Scene.EnvironmentIntensity, env))
        {
            Scene.EnvironmentIntensity = env;
        }
        // Ni en la cueva ni bajo techo, y entra y sale de a poco con el día.
        double dark = night * (1L - _cover) * (1L - _deep) * (1L - under) * NightGain;
        Scene.NightFill = (NightLook.Everywhere.X * dark, NightLook.Everywhere.Y * dark, NightLook.Everywhere.Z * dark);
        var post = Scene.PostProcess;
        // Tibio de día; dorado al atardecer.
        double temperature = (0.05 + 0.12 * golden - 0.08 * night - 0.07 * gloom) * (1L - under) + UnderwaterLook.Temperature * under;
        if (_differs(post.ColorGrading.Temperature, temperature))
        {
            post.ColorGrading.Temperature = temperature;
        }
        // Bajo el agua el rojo se apaga primero: la arena del fondo se ve
        // verde azulada desde cerca, no pálida (`water.md` §6.1).
        var gain = post.ColorGrading.Gain;
        double gr = 1L + (UnderwaterLook.Gain.X - 1L) * under;
        double gg = 1L + (UnderwaterLook.Gain.Y - 1L) * under;
        double gb = 1L + (UnderwaterLook.Gain.Z - 1L) * under;
        if (_differs(gain.X, gr) || _differs(gain.Y, gg) || _differs(gain.Z, gb))
        {
            gain.SetValues(gr, gg, gb);
        }
        double vignette = 0.2 + UnderwaterLook.Vignette * under;
        if (_differs(post.Vignette.Intensity, vignette))
        {
            post.Vignette.Intensity = vignette;
        }
        // En la cueva, menos resplandor: los halos de los hongos se sumaban
        // en un velo lechoso.
        // A la sombra de un titán el sol está tapado: sin destello y con
        // menos resplandor (si no, el aro de cielo brillante alrededor del
        // cuerpo se corría hacia el medio y dejaba una mancha de luz donde
        // está el sol; `colosales.md` §12.3).
        double glare = (TitanHazeStage >= 4) ? TitanShade : 0.0;
        double bloom = (0.35 + 0.15 * golden) * (1L - 0.45 * _deep) * (1L - TitanBloomCut * glare);
        if (_differs(post.Bloom.Intensity, bloom))
        {
            post.Bloom.Intensity = bloom;
        }
        double flare = 0.18 * sunUp * (1L - glare);
        if (_differs(post.Bloom.LensFlare.Intensity, flare))
        {
            post.Bloom.LensFlare.Intensity = flare;
        }
        var rays = Scene.GodRays;
        // Bajo el agua, rayos turquesa desde la superficie, que se apagan
        // hacia lo hondo (`water.md` §6.2).
        // En la sombra de un titán del cielo, el aire no está al sol (el
        // cuerpo no va en el mapa de sombras; `colosales.md` §12.3).
        double raysIntensity = (0.35 + 0.08 * golden) * sunUp * (1L - ((TitanHazeStage >= 2) ? 1.0 : 0.9) * TitanShade) + UnderwaterLook.RaysAt(_underDepth) * under * _smooth01((day - 0.1) / 0.2);
        if (_differs(rays.Intensity, raysIntensity))
        {
            rays.Intensity = raysIntensity;
        }
        var raysColor = (_sky.SunColor * (1L - under)) + (UnderwaterLook.RaysColor * under);
        if (rays.Color.DistanceTo(raysColor) > 1e-3)
        {
            rays.Color.SetFrom(raysColor);
        }
        // Perspectiva aérea: de día verde-cian claro (capas de colinas que se
        // pierden en turquesa); al atardecer azul lavanda (la referencia: lo
        // cercano dorado, las montañas lejanas en azul).
        // Un poco más azul (0,5; 0,78; 0,55 → 0,46; 0,74; 0,66): del lado
        // contrario al sol la neblina queda azulada y hacia el sol la enciende
        // el brillo dorado (`iluminacion.md` §3).
        var air = (_sky.SkyHorizon * 0.45) + (((Vector3.Create(0.46, 0.74, 0.66) * (1L - golden)) + (Vector3.Create(0.6, 0.66, 0.9) * golden)) * (0.55 * day)) + (NightLook.HazeColor * _sky.Moonlight);
        if (gloom > 0L)
        {
            air = air + (((Vector3.Create(0.42, 0.46, 0.5) * (0.15 + 0.85 * day)) - air) * (0.7 * gloom));
        }
        // Dentro de una nube, apenas un velo blanco: lo demás (bolitas, huecos,
        // luz) lo dibuja el pase de nubes.
        var white = Vector3.Create(0.85, 0.88, 0.92) * (0.2 + 0.8 * day);
        // Más oscura y espesa cuanto más hondo (`water.md` §6.2); de noche,
        // casi negra.
        var water = UnderwaterLook.FogColorAt(_underDepth) * (0.15 + 0.85 * day * (1L - D.Clamp(_deep, 0.0, 1.0)));
        var color = (((air * (1L - cloud)) + (white * cloud)) * (1L - under)) + (water * under);
        // Casi sin neblina en el aire: un velo lejano para que el horizonte no
        // corte; más brumoso al atardecer. Arriba el aire se aclara: menos
        // neblina con la altura de la cámara y mirando hacia arriba (`lighting.md`,
        // «Neblina que baja con la altura»).
        double thin = flying ? _airThin() : 1.0;
        double density = (((0.0007 + 0.0002 * golden) * DrawDistance.Haze + 0.0016 * rain + NightLook.HazeDensity * _sky.Moonlight) * thin * (1L - cloud) + CloudVeil.Density(_cloudFog) * cloud) * (1L - under) + UnderwaterLook.FogDensityAt(_underDepth) * under;
        // Hondo en la cueva: neblina casi negra que cierra la vista.
        // Dentro de una mazmorra también: sin cielo que lave la piedra.
        _deep += (System.Math.Max(DeepCave, DungeonDark * 0.8) - _deep) * rate;
        // Buceando en el lago de una cueva manda la neblina del agua.
        double deep = (_deep < 1e-3) ? 0.0 : _deep * (1L - under);
        double open = (1L - cloud) * (1L - under) * (1L - deep);
        var fog = Scene.Fog;
        // A la sombra de un titán, el aire de cerca no recibe sol: neblina
        // más oscura (§12.3).
        Vector3 shaded = (TitanHazeStage >= 3) ? color * (1L - TitanHazeDark * TitanShade) : color;
        Vector3 fogColor = (deep > 0L) ? (shaded * (1L - deep)) + (CaveFogColor * deep) : shaded;
        double fogDensity = density * (1L - deep) + CaveFogDensity * deep;
        if (fog.Color.DistanceTo(fogColor) > 1e-3)
        {
            fog.Color.SetFrom(fogColor);
        }
        if (_differs(fog.Density, fogDensity, 1e-6))
        {
            fog.Density = fogDensity;
        }
        double fogStart = CaveFogStart * deep;
        if (_differs(fog.Start, fogStart))
        {
            fog.Start = fogStart;
        }
        // Hacia el sol la neblina se enciende (aire dorado de contraluz).
        // A la sombra de un titán, sin el color del cielo en la neblina: el
        // cielo de esa dirección es el sol (tapado), y dejaba una mancha de
        // luz en el medio del cuerpo (`colosales.md` §12.3).
        double sky = 0.25 * open * (1L - ((TitanHazeStage >= 5) ? TitanShade : 0.0));
        if (_differs(fog.SkyColorInfluence, sky))
        {
            fog.SkyColorInfluence = sky;
        }
        // Más fuerte (0,28 → 0,34) y más ancho (exponente 8 → 3: a 60° del sol
        // todavía un 12 %): el aire dorado abarca medio cielo hacia el sol
        // (`iluminacion.md` §3).
        // A la sombra de un titán del cielo, el aire de delante no recibe sol:
        // sin brillo (si no, el cuerpo se lavaba de gris a contraluz;
        // `colosales.md` §12.3).
        double scatter = (0.34 + 0.06 * golden) * open * (1L - 0.8 * gloom) * thin * (1L - ((TitanHazeStage >= 1) ? TitanShade : 0.0));
        if (_differs(fog.SunInScatter, scatter))
        {
            fog.SunInScatter = scatter;
        }
        if (fog.SunInScatterExponent != SunScatterExponent)
        {
            fog.SunInScatterExponent = SunScatterExponent;
        }
    }

    /// <summary>Cuánto de la neblina del aire queda este cuadro ([AirHaze]).</summary>
    public double _airThin()
    {
        if (FlatHaze || (_config is null))
        {
            return 1.0;
        }
        var eye = _followCamera.Eye;
        double r = eye.Length;
        if (r < 1L)
        {
            return 1.0;
        }
        var up = eye / r;
        var world = _physics.World;
        double ground = System.Math.Max(world.SurfaceRadius(up), world.SeaRadius);
        var view = _followCamera.View;
        double elevation = System.Math.Asin(D.Clamp((double)view.Dot(up), -1.0, 1.0));
        return AirHaze.Factor(r - ground, elevation, _followCamera.FovY);
    }

    public static bool _differs(double a, double b, double eps = 0.001)
    {
        return System.Math.Abs((a - b)) > eps;
    }

    public static double _smooth01(double x)
    {
        double t = D.Clamp((double)x, 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }

    public void _setUpCameras(PlanetConfig config)
    {
        double r = config.Radius;
        Orbit = new OrbitCameraController(target: new Vector3(default(Vector3.CtorZero)), distance: r * 2.8, polar: 0.35, minDistance: r * 1.12, maxDistance: r * 8L);
        _orbitCamera = new CameraComponent(projection: new PerspectiveProjection(far: r * 20L));
        var o168_ = new Node(name: "orbit-camera");
        o168_.AddComponent(_orbitCamera);
        o168_.AddComponent(Orbit);
        _orbitNode = o168_;
        Scene.Add(_orbitNode);
        var o169_ = new FollowCamera(world: _world, far: 4000.0);
        // El caparazón de un titán tapa (`colosales.md` §9.1).
        o169_.SolidAt = ((Vector3 p) => _world.CameraSolid(p));
        o169_.RockAt = ((Vector3 p) => (_world.RockAt is { } rock) && rock(p));
        // Bajo tierra la frena la cueva, no el suelo de afuera.
        o169_.Buried = () => (CameraBuried is { } t170_ ? t170_() : default(bool?)) ?? false;
        _followCamera = o169_;
        Scene.Add(_followCamera.Node);
    }
}
