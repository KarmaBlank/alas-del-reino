// Traducido de features/digging/presentation/dig_controller.dart.
#nullable disable
namespace Worldloom.Features.Digging.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// Las celdas de 0,15 u vistas desde la densidad (`picar.md` §6, §9):
/// para el agua de celdas (`water.md` §12).
/// </summary>
public partial class DigCells
{
    public readonly System.Func<long, DigMaterial> _at;

    public DigCells(System.Func<long, DigMaterial> _at)
    {
        this._at = _at;
    }

    /// <summary>
    /// El material de la celda [cell] si difiere del natural (aire:
    /// cavado), o null.
    /// </summary>
    public DigMaterial At(long cell)
    {
        return _at(cell);
    }
}

/// <summary>
/// Picar y rearmar al estilo Astroneer (`picar.md`): el pico resta
/// esferas de la densidad del suelo, el material en la mano las suma y
/// Mayús + clic aplana. Donde hay operaciones, el trozo de 2,4 u se
/// re-malla en un isolate con el material del terreno y el parche de
/// alturas se hunde debajo (`TerrainRenderer.setSinks`). Se guardan y se
/// comparten las operaciones, en el orden que pone el anfitrión.
///
/// API (`picar.md` §9): [raycast], [digAt], [addAt], [flattenAt],
/// [materialAt], [edits], [onDig], [cellListeners] y [wantChunks].
/// </summary>
public partial class DigController
{
    /// <summary>`--prueba-aplanar [carpeta]` (`picar.md` §12).</summary>
    public static bool Probe = false;
    public static string ProbeDir;
    /// <summary>`--foto-cueva &lt;carpeta&gt;` (§15.3): la caverna y el pozo con mena.</summary>
    public static string CavePhotoDir;
    /// <summary>
    /// El pico va ~1,8× más rápido que el hacha: un golpe cada ~0,36 s
    /// (`picar.md` §7).
    /// </summary>
    public const double SwingSpeed = 1.8;
    public const double NetPrefetch = 300.0;
    public const string _rainKey = "picado";
    /// <summary>
    /// Cuánto aire deja la cámara entre ella y la roca (u): con el plano
    /// cercano a ~0,1 u, más cerca un techo fino se cortaba y se veía el
    /// cielo.
    /// </summary>
    public const double CameraClearance = 0.35;
    /// <summary>
    /// Cuánto bajo el suelo natural tiene que estar la cámara para que una
    /// columna sin picar cuente como techo.
    /// </summary>
    public const double RainUnder = 2.0;
    /// <summary>Hondura máxima bajo la superficie natural (§3.1).</summary>
    public const double MaxDepth = 80.0;
    /// <summary>
    /// Se olvida a los [levelForget] s sin aplanar o a más de
    /// [levelReach] u del último tajo.
    /// </summary>
    public const double LevelForget = 30.0;
    /// <summary>
    /// Se olvida a los [levelForget] s sin aplanar o a más de
    /// [levelReach] u del último tajo.
    /// </summary>
    public const double LevelReach = 12.0;
    /// <summary>Un tajo de aplanar cada tanto mientras se mantiene (como el pico).</summary>
    public const double FlatEvery = 0.36;
    /// <summary>
    /// Con `ALAS_PRUEBA_PICAR=1` (y `--prueba-vuelo`): cada [autoDigEvery] s,
    /// una ráfaga de [autoDigStrikes] golpes de pico en el suelo bajo el
    /// viajero, cada uno 0,3 u más hondo (como el dueño cuando pica un hoyo).
    /// </summary>
    public static readonly bool AutoDig = DartPlatform.Environment["ALAS_PRUEBA_PICAR"] == "1";
    public const double AutoDigEvery = 20.0;
    public const long AutoDigStrikes = 12;
    /// <summary>
    /// Se arman las cuevas de las regiones a menos de esto (u): más que
    /// [openDrawRange], así las bocas y barrancos ya están al acercarse.
    /// </summary>
    public const double CaveRange = 280.0;
    /// <summary>
    /// Las esferas enterradas de una cueva se mallan a menos de esto (u);
    /// las de la boca, a [openDrawRange] (se ven desde afuera).
    /// </summary>
    public const double CaveDrawRange = 40.0;
    public static readonly bool _bocasCerca = DartPlatform.Environment["ALAS_BOCAS_CERCA"] == "1";
    /// <summary>
    /// Las bocas (`window`) y lo de las cuevas que llega al suelo (barrancos)
    /// se mallan a menos de esto y se sueltan a [openDropRange] (u): a 90 u
    /// no se veían ni desde el ave, y el dueño no encontraba ninguna
    /// (`cuevas_v2.md` §13.10). `ALAS_BOCAS_CERCA=1`: como antes (90 y
    /// 120 u), para comparar.
    /// </summary>
    public static readonly double OpenDrawRange = _bocasCerca ? 90.0 : 220.0;
    public static readonly double OpenDropRange = _bocasCerca ? 120.0 : 250.0;
    /// <summary>
    /// Cuánto bajo el mar va el núcleo oscuro (u): más hondo que toda
    /// cueva (a lo sumo [CaveField.bottom] bajo un suelo de mar + 6) y que
    /// el fondo del mar (25 u).
    /// </summary>
    public const double CoreDepth = 90.0;
    /// <summary>
    /// Radio de la cáscara oscura alrededor de la cámara hondo en la cueva:
    /// tapa el cielo y la superficie (que desde abajo no se dibujan) más
    /// allá de las secciones cargadas ([caveSecRange]); la neblina de la
    /// cueva (`WorldGame.caveFogColor`) la funde con la roca.
    /// </summary>
    public const double ShellRadius = 26.0;
    /// <summary>
    /// Para comparar (`ALAS_SIN_CULL=1`): la superficie tras la cáscara se
    /// manda a dibujar como antes.
    /// </summary>
    public static readonly bool KeepSurfaceBehindShell = DartPlatform.Environment["ALAS_SIN_CULL"] == "1";
    /// <summary>La oclusión por conectividad (se apaga para medir).</summary>
    public static bool Occlusion = true;
    public const long ReachBudgetUs = 3000;
    /// <summary>
    /// Margen del cono de la vista (rad): girar la cámara rápido no deja ver
    /// un hueco antes del recálculo del cuadro siguiente.
    /// </summary>
    public const double ConeMargin = 0.2;
    /// <summary>Cada cuánto (s) se vuelven a recortar todas porque llegó una.</summary>
    public const double SweepEvery = 0.15;
    /// <summary>Se arman a menos de [_drawRange] u y se sueltan a [_dropRange].</summary>
    public const double _drawRange = 90.0;
    /// <summary>Se arman a menos de [_drawRange] u y se sueltan a [_dropRange].</summary>
    public const double _dropRange = 120.0;
    /// <summary>
    /// Lo que gasta por cuadro la cuenta de los trozos deseados (µs): de una
    /// vez, cada 0,5 s, era un pico de ~8 ms volando (`rendimiento.md` §4.9).
    /// </summary>
    public const long DesiredBudgetUs = 700;
    /// <summary>
    /// Desde dónde las secciones de las cuevas generadas van a media
    /// resolución, y hasta dónde vuelven a entera (u, con margen para que no
    /// salten de una a otra).
    /// Con 26–34 u, ir y venir delante de una boca re-mallaba ~870
    /// secciones en 24 s. Con 18–28 u o 16–30 u el barranco bajaba de 1,3
    /// a ~0,85 millones de triángulos, pero volvían 530–630 re-malladas en
    /// 24 s y el p95 por la superficie no mejoró (2026-12-14): 24–40 u.
    /// </summary>
    public const double LodFar = 40.0;
    /// <summary>
    /// Desde dónde las secciones de las cuevas generadas van a media
    /// resolución, y hasta dónde vuelven a entera (u, con margen para que no
    /// salten de una a otra).
    /// Con 26–34 u, ir y venir delante de una boca re-mallaba ~870
    /// secciones en 24 s. Con 18–28 u o 16–30 u el barranco bajaba de 1,3
    /// a ~0,85 millones de triángulos, pero volvían 530–630 re-malladas en
    /// 24 s y el p95 por la superficie no mejoró (2026-12-14): 24–40 u.
    /// </summary>
    public const double LodNear = 24.0;
    public const double LodHold = 2.0;
    /// <summary>
    /// Desde dónde van a cuarta resolución (puntos cada 0,6 u, 16 veces
    /// menos triángulos que la entera) y hasta dónde vuelven a media: las
    /// bocas y barrancos se mallan hasta [openDrawRange] y de lejos el
    /// detalle fino no se ve (`cuevas_v2.md` §13.10). `ALAS_LOD4=0` lo apaga
    /// (para comparar).
    /// </summary>
    public static readonly double LodFar4 = (DartPlatform.Environment["ALAS_LOD4"] == "0") ? DartDouble.Infinity : 90.0;
    public const double LodNear4 = 80.0;
    /// <summary>
    /// Lo que se gasta por cuadro en rehacer trozos cambiados (µs): al
    /// llegar las cuevas de una región se marcaban cientos y de una vez eran
    /// cuadros de 80 ms (rendimiento, 2026-12-14). El primero siempre.
    /// </summary>
    public const long ChunkBudgetUs = 1500;
    /// <summary>
    /// Detrás de la pantalla de carga no hay cuadro que cuidar: todo lo de cerca se
    /// arma de una vez (`rendimiento.md` §12.2).
    /// </summary>
    public static bool Hurry
    {
        get => DigWorkers.Rush;
        set => DigWorkers.Rush = value;
    }
    /// <summary>Cuánto más gasta cada presupuesto con [Hurry].</summary>
    const long HurryBy = 20;
    static long Spend(long budget) => Hurry ? budget * HurryBy : budget;
    /// <summary>Hasta dónde espera la pantalla de carga (u).</summary>
    public const double SettleRange = 24;
    /// <summary>Si las cuevas y el suelo picado de alrededor ya están a la vista.</summary>
    public bool Settled
    {
        get
        {
            if (_seed is null || _cavesAt <= 0 || _cavesBuilding || _cavesReady is not null || _desiredRun is not null || _desiredAt <= _cavesAt) return false;
            foreach (var e in _chunks.Entries) if (((Chunk)(object)e.Value).Dirty) return false;
            foreach (var e in _secs.Entries)
            {
                var c = (Section)(object)e.Value;
                if (c.Built && !c.Stale && !c.Building) continue;
                if ((c.Center ??= _sectionCenter(D.L(e.Key))).DistanceToSquared(_me) < SettleRange * SettleRange) return false;
            }
            return true;
        }
    }
    /// <summary>Desde dónde (u) los trabajos van de a uno.</summary>
    public const double FarJobs = 60.0;
    /// <summary>
    /// Trabajos de mallado a la vez. `ALAS_PICADO=0` los detiene, para medir
    /// cuánto frenan (`rendimiento.md` §10.13).
    /// </summary>
    public static readonly long JobLimit = DartInt.TryParse(DartPlatform.Environment["ALAS_PICADO"] ?? "") ?? 2;
    /// <summary>
    /// Qué secciones se mandan a armar, para medir (`rendimiento.md` §10.13):
    /// tipo, distancia y si ya estaba armada.
    /// </summary>
    public static readonly DartMap<string, long> Tally = new DartMap<string, long>();
    /// <summary>El paso en que la cuenta espera a otro hilo: sigue el cuadro que viene.</summary>
    public const string _waiting = "espera";
    /// <summary>
    /// Lado del bloque (u) con que entran y salen las bocas y barrancos
    /// lejanos. De a un trozo (2,4 u), cada uno que llegaba o se iba en el
    /// borde cambiaba los lados de sus vecinos y los rehacía: corriendo,
    /// 1 200 re-malladas en 90 s a más de 90 u (`rendimiento.md` §10.13).
    /// </summary>
    public const double FarBlock = 24.0;
    /// <summary>
    /// Alcance de las secciones de cueva: en el plano y hacia abajo y arriba
    /// del viajero (u). Se sueltan [caveSecKeep] u más lejos.
    /// </summary>
    public const double CaveSecRange = 24.0;
    /// <summary>
    /// Alcance de las secciones de cueva: en el plano y hacia abajo y arriba
    /// del viajero (u). Se sueltan [caveSecKeep] u más lejos.
    /// </summary>
    public const double CaveSecDown = 18.0;
    /// <summary>
    /// Alcance de las secciones de cueva: en el plano y hacia abajo y arriba
    /// del viajero (u). Se sueltan [caveSecKeep] u más lejos.
    /// </summary>
    public const double CaveSecUp = 20.0;
    public const double CaveSecKeep = 12.0;
    /// <summary>Hondura (u bajo el suelo natural) desde la que se cargan.</summary>
    public const double CaveSecDepth = 3.0;
    /// <summary>Cuánto se adelanta la carga (s) y hasta dónde (u).</summary>
    public const double LeadTime = 0.6;
    /// <summary>Cuánto se adelanta la carga (s) y hasta dónde (u).</summary>
    public const double LeadMax = 18.0;
    /// <summary>
    /// Cuántas secciones de cueva nuevas se muestran por cuadro, a lo sumo,
    /// y cuántos triángulos (siempre al menos una).
    /// </summary>
    public const long ShowPerFrame = 3;
    public const long ShowTrisPerFrame = 30000;
    /// <summary>Y a lo sumo esto de tiempo (µs) por cuadro, después de la primera.</summary>
    public const long ShowBudgetUs = 1500;
    /// <summary>
    /// `ALAS_CUEVAS=oculto`: arma las mallas y no las muestra; `sinhundir`:
    /// las muestra sin rehacer el suelo. Para medir qué frena.
    /// </summary>
    public static readonly string _trial = DartPlatform.Environment["ALAS_CUEVAS"];
    /// <summary>Lotes rehechos por cuadro (juntar ~30 mallas cuesta ~1 ms).</summary>
    public const long BatchesPerFrame = 2;
    /// <summary>
    /// Bajo cuánta roca (u, desde su techo) una sección de picado deja de
    /// verse desde afuera más allá de [buriedSeen].
    /// </summary>
    public const double BuriedDepth = 3.0;
    /// <summary>Hasta dónde se ve desde afuera lo enterrado (por la boca).</summary>
    public const double BuriedSeen = 30.0;
    /// <summary>Segundos sin picar un trozo para que sus secciones vayan a un lote.</summary>
    public const double QuietToBatch = 4.0;
    /// <summary>
    /// Segundos sin cambios en un lote para rehacerlo: volando, las
    /// secciones entran de a una y cada una re-fundía el lote entero (~11
    /// lotes por segundo, 1,3 GB subidos en 4 min; `rendimiento.md` §7.2).
    /// Mientras tanto se ven los sueltos. Lo que sale por lejos también
    /// espera (el lote la sigue dibujando); lo re-mallado, no (el lote viejo
    /// taparía la malla nueva).
    /// </summary>
    public const double BatchSettle = 0.75;
    /// <summary>Lo que dura el fundido de entrada y de salida (s).</summary>
    public const double FadeTime = 0.5;
    /// <summary>
    /// Hasta dónde a los lados del viajero vale [_underBed] (u): su paso, su
    /// criatura y la cámara.
    /// </summary>
    public const double UnderBedReach = 6.0;
    /// <summary>
    /// El techo de roca que queda siempre entre una cueva y el lago de
    /// arriba (u, `water.md` §22): el pico no lo pasa.
    /// </summary>
    public const double LakeRoof = 2.0;
    public CavernPhotoRun _cavePhoto;
    public NetworkPhotoRun _netPhoto;
    public CaveV2PhotoRun _v2Photo;
    public GrutaPhoto _grutaPhoto;
    public MouthsPhotoRun _mouthsPhoto;
    public HolePhotoRun _holePhoto;
    public DigProbeRun _probeRun;
    /// <summary>
    /// Para la prueba: fundar una base en un punto (su id) y arar la huerta
    /// en un cuadro (los engancha la página).
    /// </summary>
    public System.Func<Vector3, long?> ProbeFoundBase;
    public System.Func<Vector3, double, (long Ok, long Total, string Why)> ProbeTill;
    public readonly WorldGame Game;
    public readonly CoopController Coop;
    public readonly CampController Camp;
    public readonly CampStore _store;
    private GroundCut _cutLate;
    private bool _cutLateSet;
    public GroundCut _cut
    {
        get
        {
            if (!_cutLateSet) { _cutLate = new GroundCut(this); _cutLateSet = true; }
            return _cutLate;
        }
        set { _cutLate = value; _cutLateSet = true; }
    }
    /// <summary>Las celdas de 0,15 u que difieren de lo natural (el agua de celdas).</summary>
    private DigCells EditsLate;
    private bool EditsLateSet;
    public DigCells Edits
    {
        get
        {
            if (!EditsLateSet) { EditsLate = new DigCells(_cellEdit); EditsLateSet = true; }
            return EditsLate;
        }
        set { EditsLate = value; EditsLateSet = true; }
    }
    /// <summary>
    /// Cada golpe que cava o suma (el sonido y las ayudantes que minan se
    /// enganchan aquí): material y si cavó (false: sumó).
    /// </summary>
    public System.Action<DigMaterial, bool> OnDig;
    /// <summary>
    /// Cada celda de 0,15 u que cambió una operación (también las de coop):
    /// el agua de celdas despierta ahí (`water.md` §12.7).
    /// </summary>
    public readonly DartList<System.Action<long>> CellListeners = new DartList<System.Action<long>>();
    /// <summary>
    /// Cada operación (propia o de coop) que cambió el suelo: la granja
    /// vuelve a medir sus celdas (`picar.md` §1.1).
    /// </summary>
    public readonly DartList<System.Action<DigOp>> GroundListeners = new DartList<System.Action<DigOp>>();
    /// <summary>
    /// La pista de la mano (`picar.md` §1): con el pico, cómo picar y
    /// aplanar. null si no hay.
    /// </summary>
    public readonly ValueNotifier<string> Hint = new ValueNotifier<string>(null);
    /// <summary>
    /// Quien no deja tocar el suelo en una esfera (centro, radio) devuelve
    /// el aviso («Hay huerta aquí»); null si se puede. Valen para picar,
    /// aplanar y sumar (`picar.md` §1). La granja pone el suyo.
    /// </summary>
    public readonly DartList<System.Func<Vector3, double, string>> Guards = new DartList<System.Func<Vector3, double, string>>();
    public readonly Node Root = new Node(name: "picar");
    /// <summary>Poza, cascada y luz de las cavernas (§15.3).</summary>
    public readonly CavernView Caverns = new CavernView();
    public readonly ParticleSystem Particles = new ParticleSystem();
    public PhysicallyBasedMaterial _toolMat;
    public UnlitMaterial _ghostMat;
    public UnlitMaterial _levelMat;
    public Node _ghost;
    public Node _levelGhost;
    public readonly DartList<Node> _picksInHand = new DartList<Node>();
    public long? _seed;
    public DigOps _ops;
    public DigBase _base;
    public double _clock = 0.0;
    public double _saveAt = 0.0;
    public bool _dirty = false;
    public bool _askedWorld = false;
    public bool _holding = false;
    /// <summary>
    /// Cambiaron las operaciones: la hierba se vuelve a mirar (una vez por
    /// cuadro como mucho).
    /// </summary>
    public bool _grassDirty = false;
    public long _idCounter = 0;
    /// <summary>
    /// Lo que tardó cada parte del último cuadro (µs; solo con la foto de
    /// la cueva).
    /// </summary>
    public readonly DartMap<string, long> LastLaps = new DartMap<string, long>();
    /// <summary>Si este mundo es del jugador (`coop.md` §9).</summary>
    public WorldOwner _owner;
    // ── Enganches al mundo (se rehacen al cambiar de planeta) ─────────
    public object _worldOf;
    // ── Enganches al mundo (se rehacen al cambiar de planeta) ─────────
    public object _terrainOf;
    // ── Enganches al mundo (se rehacen al cambiar de planeta) ─────────
    public object _grassOf;
    private System.Func<Vector3, double?> _groundFnLate;
    private bool _groundFnLateSet;
    public System.Func<Vector3, double?> _groundFn
    {
        get
        {
            if (!_groundFnLateSet) { _groundFnLate = _ground; _groundFnLateSet = true; }
            return _groundFnLate;
        }
        set { _groundFnLate = value; _groundFnLateSet = true; }
    }
    private System.Func<Vector3, double, double?> _groundForFnLate;
    private bool _groundForFnLateSet;
    public System.Func<Vector3, double, double?> _groundForFn
    {
        get
        {
            if (!_groundForFnLateSet) { _groundForFnLate = _groundFor; _groundForFnLateSet = true; }
            return _groundForFnLate;
        }
        set { _groundForFnLate = value; _groundForFnLateSet = true; }
    }
    private System.Func<Vector3, double, Vector3> _pushFnLate;
    private bool _pushFnLateSet;
    public System.Func<Vector3, double, Vector3> _pushFn
    {
        get
        {
            if (!_pushFnLateSet) { _pushFnLate = _push; _pushFnLateSet = true; }
            return _pushFnLate;
        }
        set { _pushFnLate = value; _pushFnLateSet = true; }
    }
    private System.Func<Vector3, bool> _underBedFnLate;
    private bool _underBedFnLateSet;
    public System.Func<Vector3, bool> _underBedFn
    {
        get
        {
            if (!_underBedFnLateSet) { _underBedFnLate = _underBed; _underBedFnLateSet = true; }
            return _underBedFnLate;
        }
        set { _underBedFnLate = value; _underBedFnLateSet = true; }
    }
    /// <summary>Las operaciones del trozo [chunk] (caché por versión).</summary>
    public readonly DartMap<long, OpCells> _opsCache = new DartMap<long, OpCells>();
    public long _opsCacheVersion = -1;
    /// <summary>
    /// Las cuevas de ruido de esta semilla (`cuevas_v2.md` §3), o las v3
    /// con `ALAS_CUEVAS_V3=1` (`cuevas_v3.md` §6.1).
    /// </summary>
    public CaveField _field;
    /// <summary>Redes v3 pedidas a un isolate y cuándo se miró por última vez.</summary>
    public readonly DartSet<(long, long, long)> _netPending = new DartSet<(long, long, long)>();
    public double _netPrefetchAt = -10.0;
    /// <summary>Cuántas redes v3 llegaron de un isolate (para medir).</summary>
    public long NetsAdopted = 0;
    private System.Func<Vector3, bool> _camSolidFnLate;
    private bool _camSolidFnLateSet;
    public System.Func<Vector3, bool> _camSolidFn
    {
        get
        {
            if (!_camSolidFnLateSet) { _camSolidFnLate = CameraSolidAt; _camSolidFnLateSet = true; }
            return _camSolidFnLate;
        }
        set { _camSolidFnLate = value; _camSolidFnLateSet = true; }
    }
    private System.Func<bool> _buriedFnLate;
    private bool _buriedFnLateSet;
    public System.Func<bool> _buriedFn
    {
        get
        {
            if (!_buriedFnLateSet) { _buriedFnLate = _travelerBuried; _buriedFnLateSet = true; }
            return _buriedFnLate;
        }
        set { _buriedFnLate = value; _buriedFnLateSet = true; }
    }
    private System.Func<Vector3, double?> _rainRoofFnLate;
    private bool _rainRoofFnLateSet;
    public System.Func<Vector3, double?> _rainRoofFn
    {
        get
        {
            if (!_rainRoofFnLateSet) { _rainRoofFnLate = _rainRoof; _rainRoofFnLateSet = true; }
            return _rainRoofFnLate;
        }
        set { _rainRoofFnLate = value; _rainRoofFnLateSet = true; }
    }
    /// <summary>
    /// Golpes acumulados en la piedra por lugar (celdas de 0,2 u; se
    /// olvidan a los 6 s).
    /// </summary>
    public readonly DartMap<Vector3, (double At, long Hits)> _damage = new DartMap<Vector3, (double At, long Hits)>();
    public readonly DartRandom _rng = new DartRandom();
    /// <summary>
    /// Lo cortado que no se acabó de pagar en objetos (u³ por objeto) y el
    /// relleno que todavía no se cobró (§1.1).
    /// </summary>
    public readonly DartMap<string, double> _bank = new DartMap<string, double>();
    public double _fillDebt = 0.0;
    public double _shortAt = -10.0;
    /// <summary>El nivel fijado (un radio), dónde y cuándo se aplanó por última vez.</summary>
    public double? _level;
    public Vector3 _levelPos;
    public double _levelTime = -100.0;
    /// <summary>Lo que aplana con clic derecho (la azada; la engancha la página).</summary>
    public string LevelTool;
    /// <summary>El clic derecho sigue apretado (la página; mantener sigue aplanando).</summary>
    public System.Func<bool> RightHeld;
    /// <summary>Hay otra pista en pantalla (la de la huerta): la del pico no va.</summary>
    public System.Func<bool> OtherHint;
    public bool _flatHeld = false;
    public double _flatNext = 0.0;
    /// <summary>La pista de la mano, aplanar mantenido y el disco del nivel.</summary>
    public double _levelAtClock = 0.0;
    public double _autoDigAt = 0.0;
    public double _autoStrikeAt = 0.0;
    public long _autoLeft = 0;
    public Vector3 _autoSpot;
    /// <summary>Golpes automáticos dados (para medir).</summary>
    public long AutoStrikes = 0;
    /// <summary>Región → su cueva (null: no tiene). Se arman en un isolate.</summary>
    public readonly DartMap<(long, long, long), DigCave> _caves = new DartMap<(long, long, long), DigCave>();
    public DartSet<(long, long, long)> _caveRegions = new DartSet<(long, long, long)>();
    public double _cavesAt = -10.0;
    public bool _cavesBuilding = false;
    /// <summary>
    /// Cuánto tardó el último [_setCaves] (µs) y cuántas veces corrió: la
    /// foto de la cueva los anota al recorrer (`picar.md` §5).
    /// </summary>
    public long LastSetCavesUs = 0;
    /// <summary>
    /// Cuánto tardó el último [_setCaves] (µs) y cuántas veces corrió: la
    /// foto de la cueva los anota al recorrer (`picar.md` §5).
    /// </summary>
    public long SetCavesCount = 0;
    public DartSet<(long, long, long)> _cavesReady;
    public double _coverAt = -10.0;
    public Node _core;
    public Node _shell;
    public bool _surfaceCulled = false;
    /// <summary>Lo alcanzado por la última búsqueda (null: sin oclusión).</summary>
    public DartSet<long> _reached;
    /// <summary>Cuántas secciones alcanzó la última búsqueda (−1: no se hizo).</summary>
    public long LastReached = -1;
    /// <summary>
    /// Centro y uniones de las secciones sin cargar (no cambian: salen del
    /// suelo natural). Al entrar a una cueva la búsqueda pasaba por cientos
    /// y cada una miraba el suelo: cuadros de 20–26 ms (2026-12-14).
    /// </summary>
    public readonly DartMap<long, (Vector3 Center, long Links)> _ghosts = new DartMap<long, (Vector3 Center, long Links)>();
    public readonly Vector3 _culledLook = Vector3.Create(0.0, 0.0, 1.0);
    public long _culledShows = -1;
    public Vector3 _culledAt;
    public double _culledClock = -1.0;
    public bool _culledOn = false;
    public long _culledCount = -1;
    public readonly DartMap<long, Chunk> _chunks = new DartMap<long, Chunk>();
    public readonly DartMap<long, double> _wanted = new DartMap<long, double>();
    public readonly DartMap<DigOp, DartSet<long>> _shownCache = new DartMap<DigOp, DartSet<long>>();
    public double _desiredAt = -10.0;
    /// <summary>La cuenta de los trozos deseados a medio hacer ([_desiredSteps]).</summary>
    public IEnumerator<string> _desiredRun;
    /// <summary>Lo pidió el jugador (picó, puso agua): toda la cuenta en este cuadro.</summary>
    public bool _desiredNow = true;
    public long _building = 0;
    /// <summary>
    /// Las secciones (`cuevas_v2.md` §5): las de las columnas picadas y las
    /// de las cuevas de ruido alrededor del viajero bajo tierra.
    /// </summary>
    public readonly DartMap<long, Section> _secs = new DartMap<long, Section>();
    public DartSet<long> _sunkNow = new DartSet<long>();
    /// <summary>
    /// Los trozos soltados que se siguen dibujando hasta que el terreno
    /// vuelve a cerrar su suelo ([TerrainRenderer.sinkApplied]): si la malla
    /// se iba antes, por un momento se veía a través del suelo.
    /// </summary>
    public readonly DartMap<long, Chunk> _closing = new DartMap<long, Chunk>();
    public HoleWatch _holeWatch;
    /// <summary>Lo que tardó la última sección en el isolate (µs) y cuántas van.</summary>
    public long LastSectionUs = 0;
    /// <summary>Lo que tardó la última sección en el isolate (µs) y cuántas van.</summary>
    public long SectionBuilds = 0;
    /// <summary>
    /// De esas, cuántas ya tenían malla (re-mallado) y cuántas salieron
    /// vacías (para medir, `cuevas_v2.md` §12).
    /// </summary>
    public long SectionRebuilds = 0;
    /// <summary>
    /// De esas, cuántas ya tenían malla (re-mallado) y cuántas salieron
    /// vacías (para medir, `cuevas_v2.md` §12).
    /// </summary>
    public long SectionEmpty = 0;
    /// <summary>Las últimas esquinas y de qué trozos eran.</summary>
    public DartSet<long> _cornersOf = new DartSet<long>();
    public long[] _corners = new long[0L];
    /// <summary>
    /// Sección → si puede tener cueva (lo dice un isolate con la rejilla
    /// gruesa; no cambia con la semilla).
    /// </summary>
    public readonly DartMap<long, bool> _occ = new DartMap<long, bool>();
    public bool _occBusy = false;
    public double _caveSecsAt = -10.0;
    public Vector3 _caveSecsFrom;
    /// <summary>Velocidad del viajero (u/s), suavizada, para cargar adelante.</summary>
    public readonly Vector3 _vel = new Vector3(default(Vector3.CtorZero));
    public Vector3 _velFrom;
    public double _velAt = 0.0;
    /// <summary>
    /// Por trozo, si todas sus operaciones son de cuevas (se vacían con
    /// [_opsCache]).
    /// </summary>
    public readonly DartMap<long, bool> _onlyBuriedCache = new DartMap<long, bool>();
    /// <summary>
    /// Por trozo, si todas sus operaciones son de cuevas (se vacían con
    /// [_opsCache]).
    /// </summary>
    public readonly DartMap<long, bool> _allNaturalCache = new DartMap<long, bool>();
    /// <summary>
    /// Trozos mostrados y su tiempo (µs) acumulados: la foto de la cueva
    /// mira cuánto suben en un cuadro lento (`picar.md` §5).
    /// </summary>
    public long ShowCount = 0;
    /// <summary>
    /// Trozos mostrados y su tiempo (µs) acumulados: la foto de la cueva
    /// mira cuánto suben en un cuadro lento (`picar.md` §5).
    /// </summary>
    public long ShowUs = 0;
    // ── Hongos de las cuevas de ruido (`cuevas_v2.md` §7) ──────────────
    public bool _glowDirty = false;
    public double _glowAt = -10.0;
    public readonly DartList<(long, DigChunkMesh)> _toShow = new DartList<(long, DigChunkMesh)>();
    /// <summary>
    /// Lo que costó aplicar mallas desde la última lectura (ms; las claves
    /// con «#» son cuentas). La vacía quien la lee.
    /// </summary>
    public readonly DartMap<string, double> ApplyLaps = new DartMap<string, double>();
    public bool _inFrame = false;
    public bool _sinksDirty = false;
    public double _sinksAt = -10.0;
    // ── Lotes de secciones de cueva (`cuevas_v2.md` §5) ─────────────────
    public readonly DartMap<(long, long, long, long), Batch> _batches = new DartMap<(long, long, long, long), Batch>();
    public readonly DartSet<(long, long, long, long)> _dirtyBatches = new DartSet<(long, long, long, long)>();
    public readonly DartMap<Node, long> _fadeKey = new DartMap<Node, long>();
    /// <summary>Cuándo se picó cada trozo por última vez (reloj de [_clock]).</summary>
    public readonly DartMap<long, double> _dugAt = new DartMap<long, double>();
    /// <summary>
    /// Lo mismo, con los vecinos que se muestran por ese golpe: todos cambian
    /// en el mismo cuadro ([_dugJob]).
    /// </summary>
    public readonly DartMap<long, double> _dugNear = new DartMap<long, double>();
    /// <summary>
    /// Lo que tardó el último golpe en verse (ms, desde que se pidió su
    /// malla), y el peor.
    /// </summary>
    public double DugMs = 0.0;
    /// <summary>
    /// Lo que tardó el último golpe en verse (ms, desde que se pidió su
    /// malla), y el peor.
    /// </summary>
    public double DugWorstMs = 0.0;
    /// <summary>Lo picado que espera a que su trozo se aquiete para entrar a un lote.</summary>
    public readonly DartSet<long> _waitBatch = new DartSet<long>();
    public double _waitBatchAt = 0.0;
    public readonly DartSet<(long, long, long, long)> _urgentBatches = new DartSet<(long, long, long, long)>();
    public double _pendingAt = -1.0;
    /// <summary>Lotes deshechos por el picado (para medir).</summary>
    public long LotesDeshechos = 0;
    /// <summary>Lotes deshechos por el picado y desde cuándo se pueden rehacer.</summary>
    public readonly DartMap<(long, long, long, long), double> _batchQuietAt = new DartMap<(long, long, long, long), double>();
    /// <summary>Los materiales de cobertura: `terrain.fmat` con `fade_cover` = k/8.</summary>
    public readonly DartList<PreprocessedMaterial> _fadeMats = new DartList<PreprocessedMaterial>();
    public bool _fadeLoading = false;
    public readonly DartMap<Node, double> _fadingIn = new DartMap<Node, double>();
    public readonly DartMap<Node, double> _fadingOut = new DartMap<Node, double>();
    public readonly DartMap<Node, long> _fadeStage = new DartMap<Node, long>();
    /// <summary>
    /// Una boca grande o un barranco (las operaciones de las cuevas, no las
    /// del pico que recorta el shader) abre el suelo en la tesela: sin
    /// pasto parado en el aire dentro del arco (v2.1). Mira el centro y
    /// cuatro puntos a 2,5 u.
    /// </summary>
    public readonly DartMap<long, DartList<DigOp>> _grassCuts = new DartMap<long, DartList<DigOp>>();
    /// <summary>
    /// Lo que cambió desde el último cuadro para el pasto (esferas: centro
    /// y radio con margen); [_grassDirty] es mirarlo todo.
    /// </summary>
    public readonly DartList<Vector4> _grassNear = new DartList<Vector4>();
    /// <summary>
    /// Las operaciones que recorta el shader de la hierba brizna a brizna:
    /// las [DigOps.shaderSlots] más cercanas (las demás esconden la tesela).
    /// </summary>
    public DartSet<DigOp> _inShader = new DartSet<DigOp>();
    public double _holesAt = -10.0;
    public long _holesVersion = -1;
    // ── Suelo para la física (§6) ──────────────────────────────────────
    public readonly DartMap<(long, long, long, long), double?> _groundCache = new DartMap<(long, long, long, long), double?>();
    /// <summary>
    /// Celdas de 0,5 u: si hay algo picado cerca (se rehace al cambiar las
    /// operaciones). Con muchos animales, lo común (nada picado) no recorre
    /// las operaciones en cada paso.
    /// </summary>
    public readonly DartMap<(long, long, long), bool> _digNearCell = new DartMap<(long, long, long), bool>();
    public long _digNearVersion = -1;
    public DartList<DigOp> _nearOps = new DartList<DigOp>();
    public double _nearOpsAt = -10.0;
    public long _nearOpsVersion = -1;
    // ── Fantasma ───────────────────────────────────────────────────────
    public double _ghostAt = 0.0;

    public DigController(WorldGame game, CoopController coop, CampController camp, CampStore store = null)
    {
        this.Game = game;
        this.Coop = coop;
        this.Camp = camp;
        this._store = store ?? new CampStore();
        MemLog.Size("secciones", () => _secs.Length);
        MemLog.Size("lotesDeshechos", () => LotesDeshechos);
        MemLog.Size("golpesAuto", () => AutoStrikes);
        MemLog.Size("poolVivoMB", () => D.Shr(PooledGeometry.Pool.LiveBytes, 20));
        MemLog.Size("poolLibreMB", () => D.Shr(PooledGeometry.Pool.FreeBytes, 20));
        MemLog.Size("poolCreados", () => PooledGeometry.Pool.Created);
        MemLog.Size("poolReusados", () => PooledGeometry.Pool.Reused);
        MemLog.Size("lotes", () => _batches.Length);
        MemLog.Size("mostradas", () => _shownCache.Length);
        MemLog.Size("ops", () => Ops.All.Length);
        MemLog.Size("redesV3", () => (_field is { } t2_ && t2_.V3 is { } t1_ ? ((long?)t1_.NetworkCount) : default(long?)) ?? 0);
        var o3_ = new PhysicallyBasedMaterial();
        o3_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        o3_.RoughnessFactor = 0.95;
        _toolMat = o3_;
        var o4_ = new UnlitMaterial();
        o4_.AlphaMode = AlphaMode.Blend;
        o4_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 0.3);
        _ghostMat = o4_;
        var o5_ = new Node(name: "fantasma-picar", mesh: new Mesh(_geo(DigMeshes.Sphere()), _ghostMat));
        o5_.ShadowCastingMode = ShadowCastingMode.Off;
        o5_.Layers = RenderLayers.Clouds;
        o5_.Visible = false;
        _ghost = o5_;
        var o6_ = new UnlitMaterial();
        o6_.AlphaMode = AlphaMode.Blend;
        o6_.BaseColorFactor = Vector4.Create(0.7, 1.0, 0.6, 0.28);
        _levelMat = o6_;
        var o7_ = new Node(name: "nivel-aplanar", mesh: new Mesh(_geo(DigMeshes.Sphere()), _levelMat));
        o7_.ShadowCastingMode = ShadowCastingMode.Off;
        o7_.Layers = RenderLayers.Clouds;
        o7_.Visible = false;
        _levelGhost = o7_;
        var o8_ = Root;
        o8_.Add(_ghost);
        o8_.Add(_levelGhost);
        o8_.Add(Particles.Root);
        o8_.Add(Caverns.Root);
        o8_.Add(Caverns.Water.Root);
        Camp.LightHooks.Add((LocalLightPicker l) => { Caverns.Lights(l, Game.CameraPosition); });
        Caverns.WarmInto(Game.WarmUpExtras);
        Particles.Root.Layers = RenderLayers.Clouds;
        Game.Scene.Add(Root);
        // El pico en la mano: 3.ª persona (del codo) y vista.
        // Uno por metal, del color del suyo; el gesto es el mismo.
        foreach (var id in new[] { DigItems.Pico, ToolTiers.PicoCobre, ToolTiers.PicoHierro })
        {
        var pick = _geo(DigMeshes.Pick(id));
        var o9_ = new Node(name: "pico", mesh: new Mesh(pick, _toolMat));
        o9_.ShadowCastingMode = ShadowCastingMode.Off;
        o9_.Position = Vector3.Create(0.0, -0.044, 0.0);
        o9_.Visible = false;
        _picksInHand.Add(o9_);
        Game.Traveler.Elbows[0].Add(o9_);
        var pickView = new Node(name: HandView.ViewName("pico-vista", id), mesh: new Mesh(pick, _toolMat));
        pickView.ShadowCastingMode = ShadowCastingMode.Off;
        pickView.Layers = RenderLayers.Clouds;
        pickView.Scale = Vector3.All(TravelerBody.Scale);
        Camp.SwingTools[id] = new SwingTool(inHand: o9_, firstPerson: pickView, impact: _impact, speed: SwingSpeed);
        }
        // Clic: con material, sumar; con el pico, mantener sigue picando.
        System.Func<ItemStack, bool> prevUse = Camp.OnUse;
        Camp.OnUse = (ItemStack hand) => _use(hand) || ((prevUse is { } t10_ ? t10_(hand) : default(bool?)) ?? false);
        System.Action prevUp = Camp.OnUseUp;
        Camp.OnUseUp = () =>
        {
            _holding = false;
            if (prevUp is { } t11_) t11_();
        };
        // Clic derecho con la azada: aplanar (§1.1). Lo de la huerta va
        // primero (volver a pasto una celda arada, estacas con Mayús).
        System.Func<bool> prevCancel = Camp.OnCancel;
        Camp.OnCancel = () => ((prevCancel is { } t12_ ? t12_() : default(bool?)) ?? false) || _levelPress();
        Camp.FrameHooks.Add(_frame);
        Camp.FrameHookNames[_frame] = "picar";
        SceneryRenderer.GroundCut = _cut;
        _owner = new WorldOwner(Coop.Gate, () =>
        {
            if (_dirty)
            {
                _save();
            }
        });
        System.Action<long, DartMap<string, object>> prevGame = Coop.OnGame;
        Coop.OnGame = (long from, DartMap<string, object> data) =>
        {
            if (!_onGame(from, data))
            {
                if (prevGame is { } t13_) t13_(from, data);
            }
        };
    }

    /// <summary>El primer aviso de [guards] para una esfera, o null.</summary>
    public string _guarded(Vector3 center, double radius)
    {
        foreach (var g in Guards)
        {
            var why = g(center, radius);
            if (why is not null)
            {
                return why;
            }
        }
        return null;
    }

    /// <summary>
    /// Re-malla estos trozos aunque no tengan operaciones (el agua de
    /// celdas, `water.md` §12.5); se sueltan si nadie los pide en 5 s.
    /// </summary>
    public void WantChunks(IEnumerable<long> chunks)
    {
        DartSet<long> fresh = default;
        foreach (long k in chunks)
        {
            // Solo los nuevos corren: el agua renueva los suyos a cada rato.
            if ((!_wanted.ContainsKey(k)) && (!_chunks.ContainsKey(k)) && _chunkCenter(k).DistanceTo(_me) < _drawRange)
            {
                _ = (fresh ??= new DartSet<long>()).Add(k);
            }
            _wanted[k] = _clock;
        }
        if (fresh is not null)
        {
            _addChunks(fresh);
        }
    }

    /// <summary>Las operaciones de este mundo (vacías antes de cargar un planeta).</summary>
    public DigOps Ops
    {
        get => (_ops ??= new DigOps(Game.FlightWorld.Sampler.Config.Radius));
    }

    public DigBase _b
    {
        get => (_base ??= new DigBase(Game.FlightWorld.Sampler));
    }

    public double _radius
    {
        get => Game.FlightWorld.Sampler.Config.Radius;
    }

    /// <summary>El radio del suelo natural en la dirección [d] (unitaria).</summary>
    public double _baseAtDir(Vector3 d)
    {
        (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
        return _b.RadiusAt(f.Face, f.U, f.V);
    }

    public Vector3 _me
    {
        get => Game.LocalState.Rider.Position;
    }

    // ── Cuadro ─────────────────────────────────────────────────────────
    public void _frame(double dt)
    {
        _inFrame = true;
        try
        {
            _frameIn(dt);
        }
        finally
        {
            _inFrame = false;
        }
    }

    public void _frameIn(double dt)
    {
        _clock += dt;
        long? seed = Game.PlanetSeed;
        if (seed is null)
        {
            return;
        }
        if (seed.Value != _seed)
        {
            _loadPlanet(seed.Value);
        }
        _hookWorld();
        _askWorld();
        // Mantener el clic con el pico sigue picando (`picar.md` §1).
        if (_holding)
        {
            if (ToolPower.IsPick((Camp.InHand is { } t14_ ? t14_.Id : default(string))) && Camp.GroundedOnFoot)
            {
                Camp.Use();
            }
            else
            {
                _holding = false;
            }
        }
        if (Probe)
        {
            (_probeRun ??= new DigProbeRun(this)).Tick(dt);
        }
        if (AutoDig)
        {
            _autoDigTick(dt);
        }
        if (CavePhotoDir is not null)
        {
            // Con ALAS_FOTO_RED=1, las fotos de la red de cuevas (§16).
            if (HolePhotoRun.Wanted)
            {
                // Con ALAS_FOTO_HOYO=1, la cámara dentro de un hoyo (§6).
                (_holePhoto ??= new HolePhotoRun(this)).Tick(dt);
            }
            else if (MouthsPhotoRun.Wanted)
            {
                // Con ALAS_FOTO_BOCAS=1, bocas y barrancos de lejos (§13.10).
                (_mouthsPhoto ??= new MouthsPhotoRun(this)).Tick(dt);
            }
            else if (GrutaPhoto.Wanted)
            {
                // Con ALAS_FOTO_GRUTA=1, bajando por una cueva con caverna (§15).
                (_grutaPhoto ??= new GrutaPhoto(this)).Tick(dt);
            }
            else if (CaveV2PhotoRun.Wanted)
            {
                // Con ALAS_FOTO_V2=1, las cuevas de ruido (`cuevas_v2.md` §12).
                (_v2Photo ??= new CaveV2PhotoRun(this)).Tick(dt);
            }
            else if (NetworkPhotoRun.Wanted)
            {
                (_netPhoto ??= new NetworkPhotoRun(this)).Tick(dt);
            }
            else
            {
                (_cavePhoto ??= new CavernPhotoRun(this)).Tick(dt);
            }
        }
        // Con la foto de la cueva se mide cada parte del cuadro (§5): si uno
        // tarda, el log dice cuál.
        DartMap<string, long> laps = ((CavePhotoDir is null) && (SubLaps.Sink is null)) ? (DartMap<string, long>)(null) : (DartMap<string, long>)((D.Also(LastLaps, o15_ => { o15_.Clear(); })));
        DartStopwatch sw = (laps is null) ? (DartStopwatch)(null) : (DartStopwatch)((D.Also(new DartStopwatch(), o16_ => { o16_.Start(); })));
        void lap(string name)
        {
            if (sw is null)
            {
                return;
            }
            laps[name] = sw.ElapsedMicroseconds;
            sw.Reset();
        }
        _updateCaves();
        // `WL_IR_CUEVA=18=boca;30=caverna`: los botones de «Ir a…» a esos segundos.
        if (_trips.Length > 0) _trip();
        _prefetchNetworks();
        lap("cuevas");
        var o = _ops;
        if (o is not null)
        {
            Caverns.Update(dt, o, Game.CameraPosition, day: Game.Daylight);
        }
        lap("cavernas");
        _updateCover();
        lap("techo");
        _syncChunks();
        // Cargando, todos los hilos con trabajo desde ya y no uno más por cuadro.
        for (long k = 1; Hurry && k < DigWorkers.Count * 2; k++) _syncChunks();
        lap("trozos");
        _stepFades(dt);
        _stepBatches();
        _stepSinks();
        _stepClosing();
        if (CavePhotoDir is not null && GrutaPhoto.Mode != "paseo")
        {
            (_holeWatch ??= new HoleWatch(this)).Tick(dt);
        }
        _stepWater();
        lap("fundidos");
        _updateHoles();
        lap("hoyos");
        if (_grassDirty)
        {
            _grassDirty = false;
            _grassCuts.Clear();
            _grassNear.Clear();
            // Se reparte en cuadros (`GrassTilesRenderer.hiddenBudgetUs`).
            if (Game.GrassTiles is { } t17_) t17_.RefreshHidden();
        }
        else if (_grassNear.IsNotEmpty)
        {
            // Solo las teselas cerca de lo que cambió.
            foreach (var s in _grassNear)
            {
                foreach (long k in Ops.Touched(new DigOp(DigOpKind.Dig, s.X, s.Y, s.Z, s.W, 0.0)))
                {
                    _grassCuts.Remove(k);
                }
            }
            if (Game.GrassTiles is { } t18_) t18_.RefreshHidden(near: _grassNear.ToList());
            _grassNear.Clear();
        }
        lap("pasto");
        _stepPillar();
        _stepGhost();
        _stepLevel();
        Particles.Update(dt, Game.CameraPosition);
        lap("resto");
        if (_dirty && _clock - _saveAt > 10L)
        {
            _saveAt = _clock;
            _save();
        }
        lap("guardar");
        // En `--medir`, cada parte como «picar:…» (dentro de «recursos»).
        System.Action<string, double> sink = SubLaps.Sink;
        if (sink is not null)
        {
            foreach (var e in LastLaps.Entries)
            {
                if (D.L(e.Value) > 300)
                {
                    sink($"picar:{((string)(object)e.Key)}", (double)D.L(e.Value) / 1000);
                }
            }
        }
    }

    public void _loadPlanet(long seed)
    {
        _ghosts.Clear();
        _dugAt.Clear();
        _dugNear.Clear();
        _sinksDirty = false;
        _waitBatch.Clear();
        _urgentBatches.Clear();
        _batchQuietAt.Clear();
        if ((_seed is not null) && _dirty)
        {
            _save();
        }
        _seed = seed;
        _owner.Loaded(seed);
        _base = new DigBase(Game.FlightWorld.Sampler);
        _ops = new DigOps(_radius);
        foreach (var c in _secs.Values)
        {
            if (c.Node is not null)
            {
                _detach(c.Node);
            }
            if (c.Water is not null)
            {
                Caverns.Water.Lakes.Remove(c.Water);
            }
        }
        foreach (var n in D.Build(new DartList<Node>(), l19_ =>
        {
            l19_.AddAll(_fadingIn.Keys);
            l19_.AddAll(_fadingOut.Keys);
        }))
        {
            _detach(n);
        }
        _fadingIn.Clear();
        _fadingOut.Clear();
        _fadeStage.Clear();
        _toShow.Clear();
        foreach (var b in _batches.Values)
        {
            if (b.Node is not null)
            {
                _detach(b.Node);
            }
        }
        _batches.Clear();
        _dirtyBatches.Clear();
        _reached = null;
        _fadeKey.Clear();
        _glowDirty = true;
        _caveSecsFrom = null;
        _secs.Clear();
        _occ.Clear();
        _field = CaveV3SwitchLib.CaveFieldOf(Game.FlightWorld.Sampler.Config, _b);
        // En este hilo nunca se arma una red v3: llegan de un isolate.
        if (_field.V3 is { } t20_) t20_.WaitForNetworks = true;
        _netPending.Clear();
        _netPrefetchAt = -10.0;
        _placeCore();
        _chunks.Clear();
        _closing.Clear();
        _sunkNow = new DartSet<long>();
        _wanted.Clear();
        _damage.Clear();
        _bank.Clear();
        _fillDebt = 0.0;
        _level = null;
        _groundCache.Clear();
        _opsCache.Clear();
        _opsCacheVersion = -1L;
        _onlyBuriedCache.Clear();
        _allNaturalCache.Clear();
        _grassCuts.Clear();
        _shownCache.Clear();
        _desiredRun = null;
        _desiredNow = true;
        _caves.Clear();
        _cavesReady = null;
        _caveRegions = new DartSet<(long, long, long)>();
        _cavesAt = -10.0;
        _grassDirty = true;
        _desiredAt = -10.0;
        // En coop, el invitado espera las operaciones del anfitrión.
        var s = Coop.Session;
        if (_owner.Mine && ((s is null) || s.IsHost))
        {
            var d = _store.ReadJson(DartList<string>.Of(new string[] { "mundos", $"{seed}", "terreno.json" }));
            if (d is not null)
            {
                Ops.LoadJson(d);
            }
            else
            {
                // Migración de la v1 de cubitos (§4).
                var old = _store.ReadJson(DartList<string>.Of(new string[] { "mundos", $"{seed}", "voxels.json" }));
                if (old is not null)
                {
                    foreach (var op in DigOps.MigrateV1(old, _radius, baseAt: _baseAtDir))
                    {
                        Ops.Push(op);
                    }
                    _dirty = Ops.Length > 0;
                }
            }
        }
        _askedWorld = false;
        _worldOf = null;
        _terrainOf = null;
        _grassOf = null;
    }

    public void _save()
    {
        long? seed = _seed;
        var o = _ops;
        if ((seed is null) || (o is null) || (!_owner.Mine))
        {
            return;
        }
        var s = Coop.Session;
        if ((s is not null) && (!s.IsHost))
        {
            return;
        }
        // guarda quien manda
        _dirty = false;
        _store.WriteJson(DartList<string>.Of(new string[] { "mundos", $"{seed.Value}", "terreno.json" }), o.ToJson());
    }

    public void Dispose()
    {
        if (_dirty)
        {
            _save();
        }
        _owner.Dispose();
        Camp.FrameHooks.Remove(_frame);
        Game.WarmUpExtras.RemoveWhere(((a0) => Caverns.WarmNodes.Contains(a0)));
        if (D.Identical(SceneryRenderer.GroundCut, _cut))
        {
            SceneryRenderer.GroundCut = null;
        }
        Camp.SwingTools.Remove(DigItems.Pico);
        foreach (var p in _picksInHand) p.Parent?.Remove(p);
        if (D.Identical(Game.RainRoofs[_rainKey], _rainRoofFn))
        {
            Game.RainRoofs.Remove(_rainKey);
        }
        if (D.Identical(Game.FlightWorld.CameraSolids[_rainKey], _camSolidFn))
        {
            Game.FlightWorld.CameraSolids.Remove(_rainKey);
            Game.FlightWorld.RockAt = null;
        }
        if (D.Identical(Game.CameraBuried, _buriedFn))
        {
            Game.CameraBuried = null;
        }
        if (D.Identical(Game.FlightWorld.VoxelGround, _groundFn))
        {
            Game.FlightWorld.VoxelGround = null;
        }
        if (D.Identical(Game.FlightWorld.VoxelGroundFor, _groundForFn))
        {
            Game.FlightWorld.VoxelGroundFor = null;
        }
        if (D.Identical(Game.FlightWorld.UnderBed, _underBedFn))
        {
            Game.FlightWorld.UnderBed = null;
            Game.FlightWorld.CaveLake = null;
        }
        if (D.Identical(Game.FlightWorld.VoxelPush, _pushFn))
        {
            Game.FlightWorld.VoxelPush = null;
        }
        Game.Scene.Remove(Root);
    }

    public void _hookWorld()
    {
        var w = Game.FlightWorld;
        if (!D.Identical(w, _worldOf))
        {
            _worldOf = w;
            w.VoxelGround = _groundFn;
            w.VoxelGroundFor = _groundForFn;
            w.CameraSolids[_rainKey] = _camSolidFn;
            w.RockAt = (Vector3 p) => SolidAt(p);
            w.VoxelPush = _pushFn;
            w.UnderBed = _underBedFn;
            w.CaveLake = _caveLake;
        }
        Game.RainRoofs[_rainKey] = _rainRoofFn;
        Game.CameraBuried = _buriedFn;
        var t = Game.Terrain;
        if ((t is not null) && (!D.Identical(t, _terrainOf)))
        {
            _terrainOf = t;
            t.SetSinks(_meshedChunks());
            // Los trozos se dibujan con el material del terreno: rehacerlos.
            foreach (var c in _chunks.Values)
            {
                c.Mark();
            }
        }
        var g = Game.GrassTiles;
        if ((g is not null) && (!D.Identical(g, _grassOf)))
        {
            _grassOf = g;
            g.HiddenAt = _grassHidden;
            g.RefreshHidden();
        }
    }

    public DartList<DigOp> _opsOf(long chunk)
    {
        return _digCells(chunk).All;
    }

    /// <summary>
    /// Lo mismo, repartido en celdas: para preguntar por un punto
    /// (`rendimiento.md` §10.8). Un golpe rehace solo los trozos que toca.
    /// </summary>
    public OpCells _digCells(long chunk)
    {
        var o = Ops;
        if (o.Version != _opsCacheVersion)
        {
            DartSet<long> changed = (_opsCacheVersion < 0) ? (DartSet<long>)(null) : (DartSet<long>)(o.ChangedSince(_opsCacheVersion));
            _opsCacheVersion = o.Version;
            // El pasto también depende de qué recorta el shader.
            _grassCuts.Clear();
            if (changed is null)
            {
                _opsCache.Clear();
                _onlyBuriedCache.Clear();
                _allNaturalCache.Clear();
            }
            else
            {
                foreach (long k in changed)
                {
                    _opsCache.Remove(k);
                    _onlyBuriedCache.RemoveOrNull(k);
                    _allNaturalCache.RemoveOrNull(k);
                }
            }
        }
        return (_opsCache[chunk] ??= new OpCells(o.OpsFor(chunk)));
    }

    /// <summary>
    /// Si las cuevas son las v3: la física lee el campo siempre (nunca
    /// espera a la malla, §7) y no hacen falta operaciones para entrar.
    /// </summary>
    public bool _v3
    {
        get => (_field is { } t22_ ? t22_.V3 : default(CaveWorldV3)) is not null;
    }

    /// <summary>El techo de las cuevas (u bajo el suelo natural).</summary>
    public double _caveCeiling
    {
        get => (_field is { } t23_ ? ((double?)t23_.Ceiling) : default(double?)) ?? CaveField.Top;
    }

    /// <summary>
    /// Las redes v3 a menos de [netPrefetch] u del viajero (~1,5 radios de
    /// región), armadas en un isolate antes de llegar (`cuevas_v3.md`
    /// §6.1): en el hilo del juego costaban 20–60 ms. Cada 0,5 s.
    /// </summary>
    public void _prefetchNetworks()
    {
        var w = (_field is { } t24_ ? t24_.V3 : default(CaveWorldV3));
        var config = Game.Config;
        if ((w is null) || (config is null))
        {
            return;
        }
        if (_clock - _netPrefetchAt < 0.5)
        {
            return;
        }
        _netPrefetchAt = _clock;
        long? seed = _seed;
        foreach ((long, long, long) r in DigCaves.RegionsNear(_me, NetPrefetch))
        {
            if (w.HasNetwork(r) || (!_netPending.Add(r)))
            {
                continue;
            }
            DigWorkers.Instance.Run<(PlanetConfig Config, (long, long, long) Region), CaveNetwork>(CaveV3SwitchLib.BuildCaveNetwork, (Config: config, Region: r)).Then((CaveNetwork net) =>
            {
                _netPending.Remove(r);
                if ((seed != _seed) || ((_field is { } t26_ ? t26_.V3 : default(CaveWorldV3)) != w))
                {
                    return;
                }
                w.Adopt(r, net);
                NetsAdopted++;
                // Lo que la física guardó con «roca lejos» en esa región.
                _groundCache.Clear();
            });
        }
    }

    /// <summary>
    /// Herramientas de desarrollo (`herramientas_dev.md` §5): la boca de
    /// cueva abierta más cercana (hasta [cells] celdas de 90 u a cada lado),
    /// o null. Solo cuenta donde el suelo deja abrirla
    /// ([CaveField.entranceGround]).
    /// </summary>
    public Vector3 NearestCaveMouth(long cells = 8)
    {
        var f = _field;
        if (f is null)
        {
            return null;
        }
        var w = Game.FlightWorld;
        var me = _me;
        var v3 = f.V3;
        if (v3 is not null)
        {
            return v3.NearestMouth(me.X, me.Y, me.Z);
        }
        var p = me.Normalized() * f.Sea;
        const double c = 90.0;
        long ci = D.Floor((p.X / c));
        long cj = D.Floor((p.Y / c));
        long ck = D.Floor((p.Z / c));
        Vector3 best = default;
        double bd = DartDouble.Infinity;
        for (long i = -cells; i <= cells; i++)
        {
            for (long j = -cells; j <= cells; j++)
            {
                for (long k = -cells; k <= cells; k++)
                {
                    var s = f.EntranceSite(ci + i, cj + j, ck + k);
                    if (s is null)
                    {
                        continue;
                    }
                    var dir = s.Normalized();
                    if (w.SurfaceRadius(dir) < f.Sea + CaveField.EntranceGround)
                    {
                        continue;
                    }
                    if (f.GrottoOf(s) is null) continue;
                    double d = s.DistanceToSquared(p);
                    if (d < bd)
                    {
                        bd = d;
                        best = s;
                    }
                }
            }
        }
        return best;
    }

    /// <summary>
    /// Lleva al jugador delante de la boca más cercana, mirando hacia adentro
    /// (`CaveVisit`), o con [inside] a la caverna del fondo. Antes lo dejaba a
    /// 12 u por cualquier lado, también ladera arriba, donde no se ve. false
    /// si no hay ninguna cerca.
    /// </summary>
    public bool DevGoCave(bool inside = false)
    {
        var s = NearestCaveMouth();
        if (s is null || _field.GrottoOf(s) is not { } cave) return false;
        double ground(Vector3 d) { var q = VoxelGrid.FaceUv(d); return _b.RadiusAt(q.Face, q.U, q.V); }
        var (at, look) = inside
            ? CaveVisit.Cavern(cave, p => DigOps.DensityWith(ground(p.Normalized()), p.X, p.Y, p.Z, new DartList<DigOp>(), caves: _field))
            : CaveVisit.Mouth(cave, ground);
        if (at is null) return false;
        var up = at.Normalized();
        Game.Carry(at + up * (inside ? 0.05 : 0.3) - _me);
        // La mirada la lleva la cámara: girando solo al jugador quedaba viendo para otro lado.
        Game.Face(look - (at + up * 0.45));
        Game.LocalState.Rider.Speed = 0.0;
        return true;
    }

    /// <summary>La densidad en [p] (&gt; 0 sólido), con las cuevas de ruido.</summary>
    public double _density(Vector3 p)
    {
        double len = p.Length;
        (long Face, double U, double V) f = VoxelGrid.FaceUv(p / len);
        double br = _b.RadiusAt(f.Face, f.U, f.V);
        var cells = _digCells(VoxelGrid.ChunkAtUv(f.Face, f.U, f.V));
        var list = cells.At(p.X, p.Y, p.Z);
        // Con una boca en el trozo (`cuevas_v2.md` §15) hay cueva más arriba del
        // techo: mirando solo las operaciones de ese punto, la garganta salía maciza.
        if (list.IsEmpty && br - len < _caveCeiling && (cells.All.IsEmpty || !cells.All.Any((DigOp o) => o.Kind == DigOpKind.Window)))
        {
            return br - len;
        }
        return DigOps.DensityWith(br, p.X, p.Y, p.Z, list, caves: _field);
    }

    /// <summary>
    /// Si [p] está en la capa de las cuevas de ruido (más de
    /// [CaveField.top] − 2 u bajo el suelo natural).
    /// </summary>
    public bool _inCaveLayer(Vector3 p)
    {
        double len = p.Length;
        double depth = _baseAtDir(p / len) - len;
        return (_field is { } t27_ ? t27_.InCaveLayer(depth) : default(bool?)) ?? CaveField.InLayer(depth);
    }

    /// <summary>
    /// Qué hay en [p] (`picar.md` §3): lo cubierto o el perfil del lugar,
    /// con las vetas de la piedra (§14).
    /// </summary>
    public DigMaterial _materialAtPoint(Vector3 p)
    {
        double len = p.Length;
        (long Face, double U, double V) f = VoxelGrid.FaceUv(p / len);
        (Biome Biome, LinearColor Color, double Radius, bool Wet) g = _b.At(f.Face, f.U, f.V);
        long chunk = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
        var list = _digCells(chunk).At(p.X, p.Y, p.Z);
        var r28_ = DigOps.MaterialWith(p.X, p.Y, p.Z, g.Radius, list, (long d) => DigRules.Layer(g.Biome, g.Color, d), DigRules.FlatTop(g.Biome, g.Color));
        var m = r28_.M;
        bool added = r28_.Added;
        return DigOres.Refine(_seed ?? 0, m, added, p.X, p.Y, p.Z, g.Radius - len, cave: _hasCave(chunk) ? 1.0 : 0.0);
    }

    /// <summary>Si el trozo [chunk] tiene una cueva (§13): las menas, más ricas.</summary>
    public bool _hasCave(long chunk)
    {
        return _opsOf(chunk).Any(Ops.IsNatural);
    }

    /// <summary>
    /// El radio de la superficie de arriba en la dirección [d] (unitaria):
    /// la de la densidad (lo picado, aplanado o sumado).
    /// </summary>
    public double SurfaceAt(Vector3 d)
    {
        (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
        double @base = _b.RadiusAt(f.Face, f.U, f.V);
        var cells = _digCells(VoxelGrid.ChunkAtUv(f.Face, f.U, f.V));
        if (cells.All.IsEmpty)
        {
            return @base;
        }
        double dens(double r)
        {
            return _densityIn(cells, @base, d, r);
        }
        return DigOps.SurfaceBelow(dens, @base + 3.6, @base - MaxDepth - 0.6) ?? @base;
    }

    /// <summary>La densidad en [d] a radio [r], con las operaciones de su celda.</summary>
    public double _densityIn(OpCells cells, double @base, Vector3 d, double r)
    {
        double x = d.X * r;
        double y = d.Y * r;
        double z = d.Z * r;
        return DigOps.DensityWith(@base, x, y, z, cells.At(x, y, z), caves: _field);
    }

    public bool _travelerBuried()
    {
        return _underground(_me);
    }

    /// <summary>
    /// Si la cámara en [p] queda dentro de la roca (o a menos de
    /// [cameraClearance]): la densidad completa (lo picado y las cuevas de
    /// ruido), la misma de la física. Arriba del suelo natural, nada (lo
    /// puesto encima lo frenan los obstáculos).
    /// </summary>
    public bool CameraSolidAt(Vector3 p)
    {
        return SolidAt(p, clearance: CameraClearance);
    }

    /// <summary>Si [p] está dentro de la tierra o la roca, o a menos de [clearance].</summary>
    public bool SolidAt(Vector3 p, double clearance = 0.0)
    {
        if (_seed is null)
        {
            return false;
        }
        double len = p.Length;
        if (len < 1L)
        {
            return false;
        }
        if (len > _baseAtDir(p / len) + 4L)
        {
            return false;
        }
        return _density(p) > (-clearance);
    }

    /// <summary>
    /// Lo sólido más alto sobre la columna [d] para la lluvia (`clima.md`
    /// §10.11): la superficie de arriba donde algo se picó o se puso (el
    /// suelo sobre un túnel o una cueva, un saliente); null en el suelo
    /// natural, que no tapa nada.
    /// </summary>
    public double? _rainRoof(Vector3 d)
    {
        (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
        return RainRoofFor(hasOps: _opsOf(VoxelGrid.ChunkAtUv(f.Face, f.U, f.V)).IsNotEmpty, ground: _b.RadiusAt(f.Face, f.U, f.V), camera: Game.CameraPosition.Length, surface: () => SurfaceAt(d));
    }

    /// <summary>
    /// El techo de lluvia de una columna (`clima.md` §10.11,
    /// `cuevas_v2.md` §6). Con lo picado, la superficie de arriba
    /// ([surface]). Sin nada picado, el suelo natural ([ground]) solo si
    /// la cámara está más de [rainUnder] u debajo de él: en una caverna de
    /// ruido (sin operaciones) llovía adentro. Al aire libre, null (si no,
    /// el suelo interpolado en las columnas de un valle tapaba las gotas).
    /// </summary>
    public static double? RainRoofFor(bool hasOps, double ground, double camera, System.Func<double> surface)
    {
        if (hasOps)
        {
            return surface();
        }
        return (camera < ground - RainUnder) ? (double?)(ground) : (double?)(null);
    }

    /// <summary>
    /// La capa de arriba del suelo en la dirección [dir], la que queda a la
    /// vista: lo sumado, lo aplanado (tierra en el pasto), la pared de un
    /// hoyo o la natural como se ve (`DigRules.top`; la granja no ara arena,
    /// nieve ni piedra sin tierra encima, `granja.md` §4.2).
    /// </summary>
    public DigMaterial TopAt(Vector3 dir)
    {
        var d = dir.Normalized();
        return _materialAtPoint(d * (SurfaceAt(d) - 0.06));
    }

    /// <summary>
    /// El primer punto de la superficie en el rayo desde [from] hacia
    /// [dir] (unitario), a menos de [reach] u (paso 0,03 u y bisección).
    /// </summary>
    public (Vector3 Point, bool Wet)? Raycast(Vector3 from, Vector3 dir, double reach)
    {
        const double step = 0.03;
        var p = new Vector3(default(Vector3.CtorZero));
        double prevT = 0.0;
        for (double t = 0.0; t <= reach; t += step)
        {
            p.SetFrom(from);
            p.AddScaled(dir, t);
            if (_density(p) > 0L)
            {
                // Bisección entre el último aire y este sólido.
                double a = prevT;
                double b = t;
                for (long k = 0; k < 8; k++)
                {
                    double m = (a + b) / 2L;
                    p.SetFrom(from);
                    p.AddScaled(dir, m);
                    if (_density(p) > 0L)
                    {
                        b = m;
                    }
                    else
                    {
                        a = m;
                    }
                }
                var hit = from + (dir * b);
                return (Point: hit, Wet: _wetWhy(hit) is not null);
            }
            prevT = t;
        }
        return null;
    }

    /// <summary>
    /// Como [raycast] pero para lejos (el gancho): el paso crece con lo que
    /// falta para el suelo. Devuelve la distancia, o null si no toca nada.
    /// </summary>
    public double? RaycastFar(Vector3 from, Vector3 dir, double start, double reach)
    {
        if (_seed is null)
        {
            return null;
        }
        var p = new Vector3(default(Vector3.CtorZero));
        double t = start;
        double prev = start;
        while (t <= reach)
        {
            p.SetFrom(from);
            p.AddScaled(dir, t);
            double air = -_density(p);
            if (air < 0L)
            {
                double a = prev;
                double b = t;
                for (long k = 0; k < 8; k++)
                {
                    double m = (a + b) / 2L;
                    p.SetFrom(from);
                    p.AddScaled(dir, m);
                    if (_density(p) > 0L)
                    {
                        b = m;
                    }
                    else
                    {
                        a = m;
                    }
                }
                return b;
            }
            prev = t;
            t += D.Clamp((double)(air * 0.4), 0.08, 1.5);
        }
        return null;
    }

    public Vector3 _look()
    {
        var m = Game.CameraNode.GlobalTransform;
        var look = Vector3.Create(m[8L], m[9L], m[10L]);
        if (look.Length2 < 1e-12)
        {
            return null;
        }
        look.Normalize();
        return look;
    }

    /// <summary>Si la punta llega a [p] desde donde va el cuerpo; montado, desde la silla (`recursos.md` §5.21).</summary>
    bool _reaches(Vector3 p) => p.DistanceTo(Game.HandsFrom) <= RockTuning.PickReach + 0.05;

    public (Vector3 Point, bool Wet)? _aim(Vector3 look)
    {
        var eye = Game.CameraPosition;
        return Raycast(eye, look, eye.DistanceTo(Game.HandsFrom) + RockTuning.PickReach) is { } h && _reaches(h.Point) ? h : null;
    }

    // ── El pico ────────────────────────────────────────────────────────
    public bool _impact(Vector3 eye, Vector3 look)
    {
        var hit = PickSwing.Touch(eye, look, eye.Normalized(), eye.DistanceTo(Game.HandsFrom) + RockTuning.PickReach, (Vector3 from, Vector3 way, double reach) => Raycast(from, way, reach) is { } h && _reaches(h.Point) ? h.Point : null);
        if (hit is null)
        {
            return false;
        }
        DigAt(hit + ((hit - eye).Normalized() * 0.08), at: hit);
        return true;
    }

    /// <summary>
    /// Un golpe de pico (o de una criatura que mina) en [center]: cava una
    /// esfera si el material ya aguantó sus golpes ([power] cuenta como
    /// tantos). Devuelve el material si cavó (y lo suma a la mochila si
    /// [toInventory]); null si aguantó o no se puede.
    /// </summary>
    public DigMaterial DigAt(Vector3 center, long power = 1, Vector3 at = null, bool toInventory = true)
    {
        double len = center.Length;
        (long Face, double U, double V) f = VoxelGrid.FaceUv(center / len);
        (Biome Biome, LinearColor Color, double Radius, bool Wet) g = _b.At(f.Face, f.U, f.V);
        var from = at ?? center;
        var up = center / len;
        if (_wetWhy(center, DigOps.CarveRadius) is var s29_ && s29_ is { } t30_ && t30_ is var why)
        {
            if (toInventory)
            {
                Camp.Say(why);
            }
            return null;
        }
        // Hondura máxima (§3.1): el fondo no pasa de 2,1 u bajo el suelo
        // natural; el último golpe sube su esfera para llegar justo (`DigOps.carveAt`).
        var carve = DigOps.CarveAt(center, g.Radius);
        if (carve is null)
        {
            if (toInventory)
            {
                Camp.Say("Roca demasiado dura");
            }
            _thud(DigMaterial.Stone, false);
            return null;
        }
        var m = _materialAtPoint(center);
        if (m == DigMaterial.Air)
        {
            return null;
        }
        var why2 = _guarded(center, DigOps.PickRadius);
        if (why2 is not null)
        {
            if (toInventory)
            {
                Camp.Say(why2);
            }
            return null;
        }
        // El pico de la mano: qué rompe y cuánto rinde
        // (`progresion_y_automatizacion.md` §2.2).
        string tool = (toInventory && ToolPower.IsPick((Camp.InHand is { } t31_ ? t31_.Id : default(string)))) ? (string)(Camp.InHand.Id) : (string)(null);
        if ((tool is not null) && (!ToolTiers.CanBreak(tool, m)))
        {
            Camp.Say(ToolTiers.TooHard(m));
            _thud(m, false);
            return null;
        }
        (double, double, double) rgb = DigRules.Color(m, g.Color);
        var tint = Vector3.Create(rgb.Item1, rgb.Item2, rgb.Item3);
        var @out = (Game.CameraPosition - from);
        @out.Normalize();
        Particles.Chips(from, @out, up, color: tint, count: 6L, speed: 0.7);
        long need = ToolPower.HitsWith(tool, DigRules.Hits(m));
        // Los golpes se juntan por cercanía: por casilleros, un temblor de la
        // mira cruzaba la raya y la piedra volvía a empezar.
        _damage.RemoveWhere((Vector3 _1, (double At, long Hits) d) => _clock - d.At > PickSwing.Remember);
        var key = PickSwing.Same(center, _damage.Keys) ?? center.Clone();
        long hits = ((_damage.Get(key) is { } prev) ? prev.Hits : 0L) + power;
        if (hits < need)
        {
            _damage[key] = (At: _clock, Hits: hits);
            _thud(m, false);
            if (OnDig is { } t32_) t32_(m, false);
            return null;
        }
        _damage.RemoveOrNull(key);
        _submit(carve);
        var o33_ = Particles;
        o33_.Chips(from, @out, up, color: tint, count: 8L, speed: 0.9, size: 2.0);
        o33_.Dust(from, up);
        _thud(m, true);
        var item = DigRules.YieldOf(m);
        if (toInventory && (item is not null))
        {
            // 1 de cada 8 piedras da además un pedernal (§3.1).
            bool flint = (m == DigMaterial.Stone) && (_rng.NextInt(8L) == 0);
            Camp.Receive(D.Build(new DartMap<string, long>(), l34_ =>
            {
                l34_[item] = 1L;
                if (flint)
                {
                    l34_[Items.Pedernal] = 1L;
                }
            }));
        }
        if (OnDig is { } t35_) t35_(m, true);
        return m;
    }

    /// <summary>
    /// Suma una esfera de [m] en [center]. false si no se puede (agua, muy
    /// alto o encima del viajero).
    /// </summary>
    public bool AddAt(Vector3 center, DigMaterial m, double radius = 0.35, double amount = 0.35)
    {
        if (m == DigMaterial.Air)
        {
            return false;
        }
        double len = center.Length;
        (long Face, double U, double V) f = VoxelGrid.FaceUv(center / len);
        (Biome Biome, LinearColor Color, double Radius, bool Wet) g = _b.At(f.Face, f.U, f.V);
        if ((_wetWhy(center) is not null) || len - g.Radius > 3L)
        {
            return false;
        }
        // No encima de ti.
        if (center.DistanceTo(_me) < DigOps.PickRadius + 0.15)
        {
            return false;
        }
        // Huerta u otro que no deja (el aviso lo da quien llama).
        if (_guarded(center, radius) is not null)
        {
            return false;
        }
        _submit(DigOp.Add(center, m, radius: radius, amount: amount));
        Particles.Dust(center, center / len);
        _thud(m, false);
        if (OnDig is { } t36_) t36_(m, false);
        return true;
    }

    /// <summary>
    /// Aplana alrededor de [center] hasta el radio [plane] (el nivel,
    /// `picar.md` §1.1): lo cortado va a la mochila (1 por
    /// [DigOps.flatUnit] u³ de cada material) y el relleno se paga con lo
    /// cortado y, lo que falta, con tierra; sin tierra solo corta. Devuelve
    /// lo cortado y rellenado (u³) y si solo cortó; null si no se pudo.
    /// </summary>
    public (double Cut, bool CutOnly, double Fill)? FlattenAt(Vector3 center, double plane)
    {
        double len = center.Length;
        (long Face, double U, double V) f = VoxelGrid.FaceUv(center / len);
        (Biome Biome, LinearColor Color, double Radius, bool Wet) g = _b.At(f.Face, f.U, f.V);
        if (_wetWhy(center, DigOps.FlatRadius) is var s37_ && s37_ is { } t38_ && t38_ is var why)
        {
            Camp.Say(why);
            return null;
        }
        var why2 = _guarded(center, DigOps.FlatRadius);
        if (why2 is not null)
        {
            Camp.Say(why2);
            return null;
        }
        double p = D.Clamp((double)plane, g.Radius - MaxDepth + 0.1, g.Radius + 3.0);
        var op = DigOp.Flat(center, p);
        (double Cut, DartMap<DigMaterial, double> CutBy, double Fill) x = DigOps.Exchange(op, _density, _materialAtPoint);
        // Lo que el corte no paga sale de la tierra de la mochila.
        long need = D.Floor(((_fillDebt + x.Fill - x.Cut) / DigOps.FlatUnit));
        long have = Camp.Inventory.Count(DigItems.Tierra);
        bool cutOnly = need > have;
        if (cutOnly)
        {
            op = DigOp.Flat(center, p, fill: false);
            x = DigOps.Exchange(op, _density, _materialAtPoint);
        }
        if (x.Cut <= 0L && x.Fill <= 0L)
        {
            _level = p;
            _levelTouch(center);
            return (Cut: 0.0, CutOnly: cutOnly, Fill: 0.0);
        }
        _submit(op);
        _levelTouch(center);
        _settle(x.Cut, x.Fill, x.CutBy);
        Particles.Dust(center, center / len);
        _thud(x.CutBy.ContainsKey(DigMaterial.Stone) ? DigMaterial.Stone : DigMaterial.Soil, x.Cut > 0L);
        return (Cut: x.Cut, CutOnly: cutOnly, Fill: x.Fill);
    }

    /// <summary>Paga el relleno con lo cortado y la tierra, y da lo que sobra.</summary>
    public void _settle(double cut, double fill, DartMap<DigMaterial, double> cutBy)
    {
        // El relleno se come primero lo cortado (parejo entre materiales).
        double keep = (cut <= 0L) ? 0.0 : System.Math.Max(0.0, cut - fill) / cut;
        _fillDebt += System.Math.Max(0.0, fill - cut);
        var give = new DartMap<string, long>();
        foreach (var e in cutBy.Entries)
        {
            var item = DigRules.YieldOf(((DigMaterial)(object)e.Key));
            if (item is null)
            {
                continue;
            }
            double v = (_bank.Get(item) ?? 0.0) + D.R(e.Value) * keep;
            long n = D.Floor((v / DigOps.FlatUnit));
            _bank[item] = v - n * DigOps.FlatUnit;
            if (n > 0)
            {
                give[item] = (give.Get(item) ?? 0) + n;
            }
        }
        // La tierra que sale del corte paga la deuda antes de ir a la mochila.
        long owe = D.Floor((_fillDebt / DigOps.FlatUnit));
        if (owe > 0)
        {
            long fromCut = System.Math.Min(owe, give.Get(DigItems.Tierra) ?? 0);
            if (fromCut > 0)
            {
                give[DigItems.Tierra] = give.Get(DigItems.Tierra).Value - fromCut;
            }
            long rest = owe - fromCut;
            long have = Camp.Inventory.Count(DigItems.Tierra);
            long pay = System.Math.Min(rest, have);
            if (pay > 0)
            {
                Camp.Spend(new DartMap<string, long> { { DigItems.Tierra, pay } });
            }
            _fillDebt -= (fromCut + pay) * DigOps.FlatUnit;
        }
        give.RemoveWhere((string _1, long n) => n <= 0);
        if (give.IsNotEmpty)
        {
            Camp.Receive(give);
        }
    }

    /// <summary>El nivel vigente cerca de [at], o null si no hay.</summary>
    public double? Level
    {
        get
        {
            double? l = _level;
            var at = _levelPos;
            if ((l is null) || (at is null))
            {
                return null;
            }
            if (_clock - _levelTime > LevelForget || at.DistanceTo(_me) > LevelReach)
            {
                return null;
            }
            return l.Value;
        }
    }

    /// <summary>
    /// El nivel con que se aplana en [at]: el fijado o el de tus pies (y
    /// queda fijado).
    /// </summary>
    public double LevelAt(Vector3 at)
    {
        double l = Level ?? (_me.Length - TravelerBody.FeetBelowCenter);
        _level = l;
        _levelTouch(at);
        return l;
    }

    public void _levelTouch(Vector3 at)
    {
        _levelPos = at.Clone();
        _levelTime = _clock;
    }

    public bool _levelInHand
    {
        get => (LevelTool is not null) && ((Camp.InHand is { } t39_ ? t39_.Id : default(string)) == LevelTool) && Camp.FreeOnFoot;
    }

    /// <summary>Clic derecho con la azada: aplana ya y sigue mientras se mantenga.</summary>
    public bool _levelPress()
    {
        if (!_levelInHand)
        {
            return false;
        }
        _flatHeld = true;
        _flatNext = _clock + FlatEvery;
        _flatTap();
        return true;
    }

    /// <summary>Un tajo de aplanar donde miras, al nivel (§1.1).</summary>
    public void _flatTap()
    {
        var look = _look();
        (Vector3 Point, bool Wet)? hit = (look is null) ? ((Vector3 Point, bool Wet)?)(null) : ((Vector3 Point, bool Wet)?)(_aim(look));
        if (hit is null)
        {
            Camp.Say("Apunta al suelo a tu alcance");
            _flatHeld = false;
            return;
        }
        (double Cut, bool CutOnly, double Fill)? r = FlattenAt(hit.Value.Point, LevelAt(hit.Value.Point));
        if ((r is not null) && r.Value.CutOnly && _clock - _shortAt > 3L)
        {
            _shortAt = _clock;
            Camp.Say("No tienes tierra");
        }
        if (r is null)
        {
            _flatHeld = false;
        }
    }

    public void _stepLevel()
    {
        bool pick = ToolPower.IsPick((Camp.InHand is { } t40_ ? t40_.Id : default(string))) && Camp.FreeOnFoot;
        bool hoe = _levelInHand;
        if (_flatHeld)
        {
            if ((!hoe) || (!((RightHeld is { } t41_ ? t41_() : default(bool?)) ?? false)))
            {
                _flatHeld = false;
            }
            else if (_clock >= _flatNext)
            {
                _flatNext = _clock + FlatEvery;
                _flatTap();
            }
        }
        bool other = (OtherHint is { } t42_ ? t42_() : default(bool?)) ?? false;
        string text = other ? (string)(null) : (string)(pick ? "Clic  Picar  ·  Mantener  Zanja o túnel" : hoe ? (string)("Clic derecho  Aplanar a tus pies (mantener)") : (string)(null));
        if (((string)(object)Hint.Value) != text)
        {
            Hint.Value = text;
        }
        if ((!hoe) || (!_flatHeld))
        {
            _levelGhost.Visible = false;
            return;
        }
        if (_clock - _levelAtClock < ((double)1L / 15L))
        {
            return;
        }
        _levelAtClock = _clock;
        var look = _look();
        (Vector3 Point, bool Wet)? hit = (look is null) ? ((Vector3 Point, bool Wet)?)(null) : ((Vector3 Point, bool Wet)?)(_aim(look));
        if (hit is null)
        {
            _levelGhost.Visible = false;
            return;
        }
        var up = hit.Value.Point.Normalized();
        double l = Level ?? (_me.Length - TravelerBody.FeetBelowCenter);
        bool bad = hit.Value.Wet || (_guarded(hit.Value.Point, DigOps.FlatRadius) is not null);
        _levelMat.BaseColorFactor = bad ? Vector4.Create(1.0, 0.35, 0.3, 0.3) : Vector4.Create(0.7, 1.0, 0.6, 0.28);
        var o43_ = _levelGhost;
        o43_.Position = up * (l + 0.01);
        o43_.Rotation = Quaternion.FromTwoVectors(Vector3.Create(0.0, 1.0, 0.0), up);
        o43_.Scale = Vector3.Create(DigOps.FlatRadius * 0.75, 0.015, DigOps.FlatRadius * 0.75);
        o43_.Visible = true;
    }

    /// <summary>El sonido del golpe: «tock» de piedra más grave en la piedra.</summary>
    public void _thud(DigMaterial m, bool broke)
    {
        bool stone = DigRules.IsRock(m);
        GameSounds.Combat(SfxKind.HitHard, gain: 0.6, pitch: stone ? (broke ? 0.75 : 0.9) : 0.6);
        GameSounds.Combat(SfxKind.Thump, gain: broke ? 0.8 : 0.45);
    }

    // ── Sumar con clic ─────────────────────────────────────────────────
    public bool _use(ItemStack hand)
    {
        if (hand is null)
        {
            return false;
        }
        if (ToolPower.IsPick(hand.Id))
        {
            _holding = true;
            return false;
            // el tajo lo arma el campamento
        }
        var m = DigItems.Blocks[hand.Id];
        if (m is null)
        {
            return false;
        }
        var look = _look();
        if (look is null)
        {
            return false;
        }
        (Vector3 Point, bool Wet)? hit = _aim(look);
        // Sin suelo a tu alcance, el clic queda para lo demás.
        if (hit is null)
        {
            return false;
        }
        // Mirando a tus pies: el montón va debajo de ti, en el aire del salto (§6.3).
        if (DigOps.OffAxis(_me.X, _me.Y, _me.Z, hit.Value.Point.Normalized()).Lat2 < 0.35 * 0.35 && hit.Value.Point.Length < _me.Length)
        {
            _pillar = (hand.Id, m, _clock + 0.6);
            _stepPillar();
            return true;
        }
        if (_wetWhy(hit.Value.Point) is var s44_ && s44_ is { } t45_ && t45_ is var why)
        {
            Camp.Say(why);
            return true;
        }
        var why2 = _guarded(hit.Value.Point - (look * 0.05), DigOps.PickRadius);
        if (why2 is not null)
        {
            Camp.Say(why2);
            return true;
        }
        if (AddAt(hit.Value.Point - (look * 0.05), m))
        {
            Camp.Spend(new DartMap<string, long> { { hand.Id, 1L } });
        }
        else
        {
            Camp.Say("Ahí no cabe");
        }
        return true;
    }

    (string Id, DigMaterial M, double Until)? _pillar;

    /// <summary>
    /// El clic a tus pies espera a que el salto deje lugar (hasta 0,6 s) y sube el
    /// suelo hasta ellos: así se sale de un hoyo hondo (`picar.md` §6.3).
    /// </summary>
    void _stepPillar()
    {
        if (_pillar is not { } p) return;
        var hand = Camp.Inventory.Slots[D.L(Camp.Selected.Value)];
        if (_clock > p.Until || hand is null || hand.Id != p.Id || Game.LocalState.Mounted || Game.LocalState.Rider.InWater || (bool)(object)Camp.Open.Value)
        {
            _pillar = null;
            if (_clock > p.Until) Camp.Say("Salta y pon el material bajo tus pies");
            return;
        }
        var s = Game.LocalState.Rider;
        // Subiendo todavía cerca del suelo: que gane altura.
        if (s.IsGrounded) return;
        var up = _me.Normalized();
        var feet = _me - up * TravelerBody.FeetBelowCenter;
        var op = DigOps.Pillar(_densityAt, feet, p.M);
        if (op is null || (s.Climb > 0.4 && feet.Length - op.Center.Length < 0.34)) return;
        _pillar = null;
        var f = VoxelGrid.FaceUv(up);
        var why = _wetWhy(op.Center) ?? _guarded(op.Center, op.Radius);
        if (why is not null || feet.Length - _b.At(f.Face, f.U, f.V).Radius > 3)
        {
            Camp.Say(why ?? "Ahí no cabe");
            return;
        }
        _submit(op);
        Particles.Dust(op.Center, up);
        _thud(p.M, false);
        OnDig?.Invoke(p.M, false);
        Camp.Spend(new DartMap<string, long> { { p.Id, 1L } });
    }

    public void _autoDigTick(double dt)
    {
        if (_clock - _autoDigAt >= AutoDigEvery)
        {
            _autoDigAt = _clock;
            var me = _me;
            double len = me.Length;
            if (len > 1L)
            {
                var up = me / len;
                _autoSpot = up * _baseAtDir(up);
                _autoLeft = AutoDigStrikes;
            }
        }
        var spot = _autoSpot;
        if (_autoLeft <= 0 || (spot is null) || _clock - _autoStrikeAt < 0.25)
        {
            return;
        }
        _autoStrikeAt = _clock;
        long k = AutoDigStrikes - _autoLeft;
        _autoLeft--;
        AutoStrikes++;
        _submit(DigOp.Dig(spot - (spot.Normalized() * (0.3 * k))));
    }

    /// <summary>
    /// Pica una esfera de [radius] en [c] como un golpe del pico (viaja por
    /// coop igual). Lo usan las fotos del agua (`water.md` §12.12).
    /// </summary>
    public void CarveAt(Vector3 c, double radius = 0.25)
    {
        _submit(DigOp.Carve(c, radius: radius));
    }

    public void _submit(DigOp op)
    {
        var s = Coop.Session;
        if (s is null)
        {
            Ops.Push(op);
        }
        else if (s.IsHost)
        {
            long n = Ops.Push(op);
            s.SendGame(DigOps.Message(n, op));
        }
        else
        {
            var id = $"{s.LocalId}-{_idCounter++}";
            Ops.PushPending(id, op);
            s.SendGame(DigOps.Request(id, op));
        }
        _dirty = true;
        _changed(op);
    }

    /// <summary>Rehace lo que toca [op] y despierta sus celdas.</summary>
    public void _changed(DigOp op)
    {
        foreach (long k in Ops.Touched(op))
        {
            if (_chunks[k] is { } t46_) t46_.Mark();
            _dugAt[k] = _clock;
        }
        _groundCache.Clear();
        // Si todo lo que muestra esta operación ya está armado, no hay trozo
        // nuevo que pedir: la cuenta entera (todas las cuevas y lo puesto)
        // espera a su turno de cada 0,5 s (`rendimiento.md` §10.8).
        var shown = Ops.ShownFor(op);
        foreach (long k in shown)
        {
            _dugNear[k] = _clock;
        }
        if (!shown.Every(((a0) => _chunks.ContainsKey(a0))))
        {
            bool near = Vector3.Create(op.X, op.Y, op.Z).DistanceTo(_me) <= _drawRange;
            if (near)
            {
                _addChunks(shown);
            }
        }
        _grassAround(op);
        foreach (var f in GroundListeners)
        {
            f(op);
        }
        if (CellListeners.IsEmpty)
        {
            return;
        }
        foreach (long cell in _cellsOf(op))
        {
            foreach (var f in CellListeners)
            {
                f(cell);
            }
        }
    }

    /// <summary>Las celdas de 0,15 u que toca la esfera de [op].</summary>
    public IEnumerable<long> _cellsOf(DigOp op)
    {
        var c = op.Center;
        double len = c.Length;
        long col = VoxelGrid.ColumnAt(c / len);
        long face = VoxelGrid.FaceOfColumn(col);
        long i = VoxelGrid.IOf(col);
        long j = VoxelGrid.JOf(col);
        long m = D.Ceil((op.Radius / (VoxelGrid.LocalColumnWidth(col, _radius) * 0.9))) + 1;
        long l0 = VoxelGrid.LayerAt(_radius, len - op.Radius);
        long l1 = VoxelGrid.LayerAt(_radius, len + op.Radius);
        for (long dj = -m; dj <= m; dj++)
        {
            for (long di = -m; di <= m; di++)
            {
                long ii = i + di;
                long jj = j + dj;
                if (ii < 0 || jj < 0 || ii >= VoxelGrid.Cells || jj >= VoxelGrid.Cells)
                {
                    continue;
                }
                long cc = VoxelGrid.ColumnKey(face, ii, jj);
                for (long l = l0; l <= l1; l++)
                {
                    yield return VoxelGrid.CellKey(cc, l);
                }
            }
        }
    }

    public bool _onGame(long from, DartMap<string, object> d)
    {
        var k = d["k"];
        if (!(k is string))
        {
            return false;
        }
        var s = Coop.Session;
        switch (((string)k))
        {
            case "cavar":
                if ((s is null) || s.IsHost)
                {
                    return true;
                }
                var op = DigOp.FromList(d["op"]);
                var n = d["n"];
                if ((op is null) || (!(D.IsNum(n))))
                {
                    return true;
                }
                var id = d["id"];
                var added = Ops.Confirm(D.Whole(n), op, id: (id is string) ? (string)(((string)id)) : (string)(null));
                foreach (var o in added)
                {
                    _changed(o);
                }
                return true;
            case "cavarPide":
                if ((s is null) || (!s.IsHost))
                {
                    return true;
                }
                var op2 = DigOp.FromList(d["op"]);
                var id2 = d["id"];
                if (op2 is null)
                {
                    return true;
                }
                long n2 = Ops.Push(op2);
                s.SendGame(DigOps.Message(n2, op2, id: (id2 is string) ? (string)(((string)id2)) : (string)(null)));
                _dirty = true;
                _changed(op2);
                return true;
            case "voxel":
                // Un cubito de la v1 (otra versión): como en la migración.
                if ((s is null) || (!s.IsHost))
                {
                    return true;
                }
                var c = d["c"];
                var m = d["m"];
                if ((!(D.IsNum(c))) || (!(D.IsNum(m))))
                {
                    return true;
                }
                long mi = D.Whole(m);
                if (mi < 0 || mi >= DigMaterial.Values.Length)
                {
                    return true;
                }
                var op3 = DigOps.FromCell(D.Whole(c), DigMaterial.Values[mi], _radius, baseAt: _baseAtDir);
                long n3 = Ops.Push(op3);
                s.SendGame(DigOps.Message(n3, op3));
                _dirty = true;
                _changed(op3);
                return true;
            case "vxhola":
                if ((s is null) || (!s.IsHost))
                {
                    return true;
                }
                s.SendGame(new DartMap<string, object> { { "k", "vxmundo" }, { "para", $"{from}" }, { "w", Ops.ToJson() } });
                return true;
            case "vxmundo":
                if ((s is null) || s.IsHost || (!D.Eq(d["para"], $"{s.LocalId}")))
                {
                    return true;
                }
                var w = ((D.AsMap<object, object>(d["w"])) is { } t47_ ? t47_.Cast<string, object>() : default(DartMap<string, object>));
                if (w is null)
                {
                    return true;
                }
                Ops.LoadJson(w);
                _grassDirty = true;
                foreach (var f in GroundListeners)
                {
                    f(new DigOp(DigOpKind.Add, 0.0, 0.0, 0.0, 1.0, 0.0));
                }
                foreach (var c2 in _chunks.Values)
                {
                    c2.Mark();
                }
                _groundCache.Clear();
                _desiredNow = true;
                return true;
        }
        return false;
    }

    public void _askWorld()
    {
        var s = Coop.Session;
        if (s is null)
        {
            _askedWorld = false;
            return;
        }
        if (_askedWorld || s.IsHost)
        {
            return;
        }
        _askedWorld = true;
        s.SendGame(new DartMap<string, object> { { "k", "vxhola" } });
    }

    // ── Celdas para el agua (`water.md` §12) ───────────────────────────
    public Vector3 _cellCenter(long cell)
    {
        long col = VoxelGrid.ColumnOf(cell);
        return VoxelGrid.ColumnDirection(col) * (VoxelGrid.LayerBottom(_radius, VoxelGrid.LayerOf(cell)) + (VoxelGrid.Layer / 2L));
    }

    public (double Base, Biome Biome, LinearColor Color, DartList<DigOp> Ops) _cellNature(long cell, Vector3 p)
    {
        long col = VoxelGrid.ColumnOf(cell);
        long face = VoxelGrid.FaceOfColumn(col);
        double u = VoxelGrid.Edge(VoxelGrid.IOf(col)) + (VoxelGrid.CellSize / 2L);
        double v = VoxelGrid.Edge(VoxelGrid.JOf(col)) + (VoxelGrid.CellSize / 2L);
        (Biome Biome, LinearColor Color, double Radius, bool Wet) g = _b.At(face, u, v);
        return (Base: g.Radius, Biome: g.Biome, Color: g.Color, Ops: _digCells(VoxelGrid.ChunkOfColumn(col)).At(p.X, p.Y, p.Z));
    }

    public DigMaterial _cellEdit(long cell)
    {
        if (Ops.IsEmpty)
        {
            return null;
        }
        var p = _cellCenter(cell);
        (double Base, Biome Biome, LinearColor Color, DartList<DigOp> Ops) n = _cellNature(cell, p);
        if (n.Ops.IsEmpty)
        {
            return null;
        }
        if (!n.Ops.Any((DigOp o) => o.Weight(p.X, p.Y, p.Z) > 0L))
        {
            return null;
        }
        double len = p.Length;
        bool natural = n.Base - len > 0L;
        bool now = DigOps.DensityWith(n.Base, p.X, p.Y, p.Z, n.Ops) > 0L;
        if (now == natural)
        {
            return null;
        }
        if (!now)
        {
            return DigMaterial.Air;
        }
        return DigOps.MaterialWith(p.X, p.Y, p.Z, n.Base, n.Ops, (long d) => DigRules.Layer(n.Biome, n.Color, d), DigRules.FlatTop(n.Biome, n.Color)).M;
    }

    /// <summary>De qué es la celda de 0,15 u [cell] ahora (aire si está cavada).</summary>
    public DigMaterial MaterialAt(long cell)
    {
        var p = _cellCenter(cell);
        (double Base, Biome Biome, LinearColor Color, DartList<DigOp> Ops) n = _cellNature(cell, p);
        double len = p.Length;
        double f = n.Ops.IsEmpty ? n.Base - len : DigOps.DensityWith(n.Base, p.X, p.Y, p.Z, n.Ops);
        if (f <= 0L)
        {
            return DigMaterial.Air;
        }
        return DigOps.MaterialWith(p.X, p.Y, p.Z, n.Base, n.Ops, (long d) => DigRules.Layer(n.Biome, n.Color, d), DigRules.FlatTop(n.Biome, n.Color)).M;
    }

    /// <summary>Al borde del barranco más cercano de los ya armados, mirando a lo largo.</summary>
    bool _goRavine()
    {
        (double Far, Vector3 At, Vector3 Look) best = (1e9, null, null);
        foreach (var c in _caves.Values)
            foreach (var r in c?.Ravines ?? [])
            {
                var up = ((r.From + r.To) * 0.5).Normalized(); var h = (r.To - r.From).Normalized();
                var edge = ((r.From + r.To) * 0.5 - h * (r.From.DistanceTo(r.To) * 0.25) + up.Cross(h) * (r.Width / 2 + 1.5)).Normalized();
                var q = VoxelGrid.FaceUv(edge);
                if (!_b.At(q.Face, q.U, q.V).Wet && edge.DistanceTo(_me.Normalized()) < best.Far) best = (edge.DistanceTo(_me.Normalized()), edge * (_baseAtDir(edge) + 0.3), (r.From + r.To) * 0.5 + h * 6 - up * 7);
            }
        if (best.At is null) return false;
        Game.Carry(best.At - _me);
        Game.Face(best.Look - best.At);
        return true;
    }

    string[] _trips = System.Environment.GetEnvironmentVariable("WL_IR_CUEVA")?.Split(';') ?? [];
    void _trip()
    {
        var t = _trips[0].Split('=');
        if (_clock < double.Parse(t[0], System.Globalization.CultureInfo.InvariantCulture)) return;
        _trips = _trips[1..];
        System.Console.WriteLine($"ir a {t[1]}: {(t[1] == "barranco" ? _goRavine() : DevGoCave(t[1] == "caverna"))}");
    }

    /// <summary>
    /// Las cuevas cercanas: cada 1 s mira las regiones a [caveRange]; si
    /// cambiaron, arma las que faltan (en un isolate) y las pone en [ops].
    /// </summary>
    public void _updateCaves()
    {
        // Lo que llegó del isolate se aplica aquí, dentro del cuadro (y de su
        // medida), no en la microtarea del `then`, que no se veía en ninguna
        // parte (rendimiento, 2026-12-14).
        var ready = _cavesReady;
        if (ready is not null)
        {
            _cavesReady = null;
            _setCaves(ready);
            return;
        }
        if (_cavesBuilding || _clock - _cavesAt < 1L)
        {
            return;
        }
        _cavesAt = _clock;
        long? seed = _seed;
        var config = Game.Config;
        if ((seed is null) || (config is null))
        {
            return;
        }
        var want = DigCaves.RegionsNear(_me, CaveRange);
        if (CollectionsLib.SetEquals<(long, long, long)>(want, _caveRegions))
        {
            return;
        }
        var missing = D.Build(new DartList<(long, long, long)>(), l48_ =>
        {
            foreach ((long, long, long) r in want)
            {
                if (!_caves.ContainsKey(r))
                {
                    l48_.Add(r);
                }
            }
        });
        if (missing.IsEmpty)
        {
            _setCaves(want);
            return;
        }
        _cavesBuilding = true;
        // Una región por hilo; las del comienzo ya vienen en camino ([EarlyCaves]).
        long left = missing.Length;
        foreach (var region in missing) EarlyCaves.Of(config, region).Then((DartList<DigCave> caves) =>
        {
            left--;
            if (seed.Value != _seed)
            {
                _cavesBuilding = false;
                return;
            }
            _caves[region] = caves[0];
            if (left > 0)
            {
                return;
            }
            _cavesBuilding = false;
            if (_caves.Length > 64)
            {
                _caves.RemoveWhere(((long, long, long) r, DigCave _1) => !want.Contains(r));
            }
            _cavesReady = want;
        }, onError: (object e) => { _cavesBuilding = false; });
    }

    public void _setCaves(DartSet<(long, long, long)> regions)
    {
        var sw = new DartStopwatch();
        sw.Start();
        _setCavesNow(regions);
        LastSetCavesUs = sw.ElapsedMicroseconds;
        SetCavesCount++;
    }

    public void _setCavesNow(DartSet<(long, long, long)> regions)
    {
        var before = _caveRegions;
        _caveRegions = regions;
        // En orden de región: igual en todas las máquinas.
        var sorted = regions.ToList();
        sorted.Sort(((long, long, long) a, (long, long, long) b) => (a.Item1 != b.Item1) ? a.Item1 - b.Item1 : (a.Item2 != b.Item2) ? a.Item2 - b.Item2 : a.Item3 - b.Item3);
        DartList<DigOp> list = new DartList<DigOp>();
        var open = new DartSet<DigOp>();
        DartList<(DartMap<long, DartList<long>> Chunks, long Start)> parts = new DartList<(DartMap<long, DartList<long>> Chunks, long Start)>();
        foreach ((long, long, long) r in sorted)
        {
            var c = _caves[r];
            if (c is null)
            {
                continue;
            }
            parts.Add((Chunks: c.ByChunk ?? Ops.IndexByChunk(c.Ops), Start: list.Length));
            list.AddAll(c.Ops);
            open.AddAll(c.Open);
        }
        Caverns.Shafts = D.Build(new DartList<(Vector3 Foot, double Radius, Vector3 Top)>(), l49_ =>
        {
            foreach ((long, long, long) r in sorted)
            {
                if ((_caves[r] is { } t50_ ? t50_.Shafts : default(DartList<(Vector3 Foot, double Radius, Vector3 Top)>)) is { } s51_) l49_.AddAll(s51_);
            }
        });
        var o = Ops;
        if (CollectionsLib.ListEquals<DigOp>(list, o.Natural))
        {
            return;
        }
        // Cada red llega indexada por trozo del isolate (`picar.md` §16): una
        // son ~700 esferas y armar el índice aquí costaba ~15 ms.
        o.SetNatural(list, open: open, parts: parts);
        _groundCache.Clear();
        // Las bocas y barrancos nuevos cortan el pasto (v2.1): solo alrededor
        // de las de las regiones que entraron, y que llegan al suelo.
        foreach ((long, long, long) r in regions.Difference(before))
        {
            foreach (var op in (_caves[r] is { } t52_ ? t52_.Open : default(DartSet<DigOp>)) ?? new DartSet<DigOp>())
            {
                _grassAround(op);
            }
        }
        // Llegó o se fue una región: se empieza de nuevo, repartido en cuadros.
        _desiredRun = null;
        _desiredAt = -10.0;
        // Solo los trozos de las regiones que entraron o salieron.
        foreach ((long, long, long) r in regions.Difference(before).Union(before.Difference(regions)))
        {
            var c = _caves[r];
            if (c is null)
            {
                continue;
            }
            foreach (long k in (c.ByChunk ?? Ops.IndexByChunk(c.Ops)).Keys)
            {
                if (_chunks[k] is { } t53_) t53_.Mark();
            }
        }
    }

    /// <summary>
    /// Bajo techo de roca (§13): la cámara bajo el suelo natural y con roca
    /// encima (no en un pozo abierto). De 0 a 1 en los primeros 2,5 u.
    /// 4 veces por segundo; `WorldGame` lo suaviza.
    /// </summary>
    public void _updateCover()
    {
        DartStopwatch sw = (CavePhotoDir is null) ? (DartStopwatch)(null) : (DartStopwatch)((D.Also(new DartStopwatch(), o54_ => { o54_.Start(); })));
        _stepShell();
        if (sw is not null)
        {
            LastLaps["cascara"] = sw.ElapsedMicroseconds;
        }
        if (_clock - _coverAt < 0.25)
        {
            return;
        }
        _coverAt = _clock;
        var cam = Game.CameraPosition;
        Game.Underground = CoverAt(cam);
        // Hondo en las cuevas de ruido: la neblina oscura y la cáscara
        // (`cuevas_v2.md` §5).
        double len = cam.Length;
        double depth = (len < 1L) ? 0.0 : _baseAtDir(cam / len) - len;
        Game.CaveDepth = depth;
        double t = D.Clamp((double)((depth - (_caveCeiling - 4L)) / 4L), 0.0, 1.0);
        // Solo con roca encima: en el fondo de un barranco (v2.1) se ve el
        // cielo.
        Game.DeepCave = t * t * (3L - 2L * t) * Game.Underground;
    }

    /// <summary>
    /// El núcleo del planeta (`water.md` §16): una esfera oscura bajo todas
    /// las cuevas. El planeta es hueco por dentro: por una boca o un
    /// barranco, más allá de lo mallado se veía el cielo del otro lado.
    /// Ahora, oscuridad. Un draw, sin sombra ni reflejo.
    /// </summary>
    public void _placeCore()
    {
        var core = _core;
        if (core is null)
        {
            var c = WorldGame.CaveFogColor;
            var mat = new UnlitMaterial();
            mat.BaseColorFactor = Vector4.Create(c.X * 0.6, c.Y * 0.6, c.Z * 0.6, 1.0);
            core = _core = D.Also(new Node(name: "nucleo-planeta", mesh: new Mesh(new SphereGeometry(radius: 1.0, segments: 96L, rings: 48L), mat)), o55_ =>
            {
                o55_.ShadowCastingMode = ShadowCastingMode.Off;
                o55_.Layers = RenderLayers.Clouds;
            });
            Root.Add(core);
        }
        // La cuerda de 96 lados queda hasta ~7 u adentro: más hondo, igual.
        core.Scale = Vector3.All(_radius - CoreDepth);
    }

    /// <summary>
    /// La caverna grande (`cuevas_v2.md` §15.4) que tiene a [p] adentro o a
    /// menos de [pad] u, o null.
    /// </summary>
    Grotto _hallAt(Vector3 p, double pad)
    {
        if (_field is not { V3: null } f || p is null) return null;
        double k = f.Sea / p.Length;
        foreach (var g in f.GrottosAt(p.X * k, p.Y * k, p.Z * k)) if (g.InHall(p, pad)) return g;
        return null;
    }

    /// <summary>Desde dónde (u) se cargan enteras y desde dónde se ven de punta a punta.</summary>
    public const double HallLoad = 24.0, HallSee = 14.0;
    /// <summary>El radio de la cáscara ahora: [ShellRadius], o hasta la pared del fondo de una caverna.</summary>
    internal double _shellNow = ShellRadius, _shellClock, _surfaceAt;
    double? _reachAgain;
    Grotto _hallKeysOf;
    readonly DartList<long> _hallKeys = new DartList<long>();

    /// <summary>Las secciones de la caverna [g] y lo que la rodea (una vez por caverna: son miles de cuentas).</summary>
    DartList<long> _hallSections(Grotto g)
    {
        if (ReferenceEquals(g, _hallKeysOf)) return _hallKeys;
        _hallKeysOf = g;
        _hallKeys.Clear();
        const double pad = 7;
        var up = g.Cavern.Normalized();
        var (e1, e2) = CavernDecor.Axes(up);
        double r = g.Cavern.Length;
        var band = DigChunkMesherLib.SectionsBetween(_radius, r - 2.2 - pad, r + g.Height + pad).ToList();
        var seen = new DartSet<long>();
        for (double x = -g.Length - pad; x <= g.Length + pad; x += 2)
        {
            for (double y = -g.Length - pad; y <= g.Length + pad; y += 2)
            {
                var p = g.Cavern + (e1 * x) + (e2 * y);
                if (!g.InHall(p * (r / p.Length), pad)) continue;
                var f = VoxelGrid.FaceUv(p.Normalized());
                long k = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
                if (!seen.Add(k)) continue;
                foreach (long s in band) _hallKeys.Add(VoxelGrid.SectionKey(k, s));
            }
        }
        return _hallKeys;
    }

    public void _stepShell()
    {
        bool on = Game.DeepCave > 0.02;
        // En una caverna grande la cáscara se aleja hasta pasar la pared del fondo.
        double wide = on && _hallAt(Game.CameraPosition, HallSee) is { } hall ? System.Math.Max(ShellRadius, Game.CameraPosition.DistanceTo(hall.Cavern) + hall.Length + 6) : ShellRadius;
        double passed = D.Clamp(_clock - _shellClock, 0.0, 0.1);
        _shellClock = _clock;
        _shellNow = on ? _shellNow + (wide - _shellNow) * (1 - System.Math.Exp(-2.5 * passed)) : ShellRadius;
        var shell = _shell;
        if (shell is null)
        {
            if (!on)
            {
                _cullBehindShell(false);
                return;
            }
            var c = WorldGame.CaveFogColor;
            var mat = new UnlitMaterial();
            mat.BaseColorFactor = Vector4.Create(c.X, c.Y, c.Z, 1.0);
            mat.DoubleSided = true;
            shell = _shell = D.Also(new Node(name: "cascara-cueva", mesh: new Mesh(new SphereGeometry(radius: ShellRadius, segments: 24L, rings: 12L), mat)), o56_ => { o56_.ShadowCastingMode = ShadowCastingMode.Off; });
            Root.Add(shell);
        }
        shell.Visible = on;
        if (on)
        {
            shell.Position = Game.CameraPosition;
            shell.Scale = Vector3.All(_shellNow / ShellRadius);
        }
        var t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        _cullBehindShell(on);
        LastLaps["cascara-cuevas"] = (long)System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMicroseconds;
        // Lo de la superficie entero tras la cáscara, sin mandar a dibujar
        // (`cuevas_v2.md` §13.9): 6 veces por segundo con la cáscara puesta (los
        // parches cambian, pero detrás de ella no se ven), una vez al sacarla.
        if ((!KeepSurfaceBehindShell) && (on ? !_surfaceCulled || _clock - _surfaceAt > 0.16 : _surfaceCulled))
        {
            _surfaceAt = _clock;
            _surfaceCulled = on;
            if (Game.Terrain is { } t57_) t57_.CullOutside(on ? (Vector3)(Game.CameraPosition) : (Vector3)(null), _shellNow + 1);
        }
    }

    /// <summary>
    /// Con la cáscara puesta, lo que queda entero más allá de ella no se ve:
    /// esas secciones no se dibujan (eran la mitad de los draws caminando
    /// por la caverna, `cuevas_v2.md` §5). Se rehace si la cámara se movió,
    /// giró o la cáscara cambió. Sin cáscara alcanza con 0,5 u o 0,07 rad:
    /// lo que entra por el borde en ese rato son 0,07 + 0,5/5,2 = 0,17 rad,
    /// dentro de [coneMargin] (más cerca de 5,2 u se dibuja siempre).
    /// </summary>
    public void _cullBehindShell(bool on)
    {
        var cam = Game.CameraPosition;
        var look = Game.CameraLook;
        bool again = _reachAgain is { } due && _clock > due;
        if (!again && (on == _culledOn) && (_culledAt is not null) && _culledAt.DistanceToSquared(cam) < (on ? 0.04 : 0.25) && _culledLook.Dot(look) > (on ? 0.9995 : 0.9976) && (((_secs.Length == _culledCount) && (ShowCount == _culledShows)) || _clock - _culledClock < (on ? 0.15 : SweepEvery)))
        {
            return;
        }
        _culledClock = _clock;
        _culledShows = ShowCount;
        _culledOn = on;
        _culledAt = cam.Clone();
        _culledLook.SetFrom(look);
        _culledCount = _secs.Length;
        // La sección más lejos de su centro: medio lado y media altura.
        const double reach = 5.2;
        // El cono de la vista (v2.1, `cuevas_v2.md` §5): la diagonal de la
        // pantalla (16:9) más un margen; una sección entra si su esfera toca
        // el cono.
        double half = System.Math.Atan(System.Math.Tan(Game.FovY / 2L) * 2.05) + ConeMargin;
        double cosHalf = System.Math.Cos(half);
        double sinHalf = System.Math.Sin(half);
        bool mirror = Caverns.Water.Mirroring;
        bool visible(Vector3 c, double r, bool cone)
        {
            double d2 = c.DistanceToSquared(cam);
            double @out = _shellNow + r;
            if (on && d2 >= @out * @out)
            {
                return false;
            }
            // Con espejo, lo que rodea al lago también se ve en el agua.
            if ((!cone) || d2 <= r * r || (mirror && d2 < CaveMirrorReach * CaveMirrorReach))
            {
                return true;
            }
            double dx = c.X - cam.X;
            double dy = c.Y - cam.Y;
            double dz = c.Z - cam.Z;
            double along = dx * look.X + dy * look.Y + dz * look.Z;
            // Distancia de la esfera al cono: dentro si toca.
            double across = System.Math.Sqrt(System.Math.Max(0.0, d2 - along * along));
            return along * sinHalf + r > across * cosHalf - 1e-9;
        }
        // Bajo tierra, además, solo lo que se alcanza por aire desde la cámara
        // (la oclusión por conectividad, `cuevas_v2.md` §5).
        DartSet<long> reached = (on && Occlusion && (_reachAgain is null || again)) ? (DartSet<long>)(_reachFrom(cam, (Vector3 c) => visible(c, reach, true))) : (DartSet<long>)(null);
        LastReached = (reached is { } t58_ ? ((long?)t58_.Length) : default(long?)) ?? (-1);
        // Los hongos y sus halos, solo los de lo alcanzado (se rehacen a lo
        // sumo cada 0,5 s): sin dibujar ni girar cada cuadro los de detrás de
        // la roca.
        if (!_sameReach(reached))
        {
            _reached = reached;
            _glowDirty = true;
        }
        foreach (var e in _secs.Entries)
        {
            var sec = ((Section)(object)e.Value);
            var node = sec.Node;
            // Las de un lote que todavía no se armó (espera [batchSettle] s
            // quieto) siguen en la escena: también se recortan. Antes se
            // saltaban, y volando, sin ningún lote armado, se dibujaban todas
            // (89 draws de picado donde se veían 26).
            if ((node is null) || (node.Parent is null))
            {
                continue;
            }
            var c = (sec.Center ??= _sectionCenter(D.L(e.Key)));
            // Por el cono, todas (sin sombra, `cuevas_v2.md` §13.6).
            bool show = visible(c, reach, true) && ((reached is null) || reached.Contains(D.L(e.Key))) && (on || (!_buriedOps(D.L(e.Key), sec)) || c.DistanceTo(cam) < BuriedSeen + reach);
            if (node.Visible != show)
            {
                node.Visible = show;
            }
        }
        foreach (var e in _secs.Entries)
        {
            var w = ((Section)(object)e.Value).Water;
            if (w is null)
            {
                continue;
            }
            var c = (((Section)(object)e.Value).Center ??= _sectionCenter(D.L(e.Key)));
            bool show = visible(c, reach, true) && ((reached is null) || reached.Contains(D.L(e.Key)));
            if (w.Visible != show)
            {
                w.Visible = show;
            }
        }
        foreach (var b in _batches.Values)
        {
            var node = b.Node;
            if (node is null)
            {
                continue;
            }
            // Por el cono, sin margen: ya no dan sombra (`cuevas_v2.md` §13.6).
            bool show = visible(b.Center, b.Reach, true) && ((reached is null) || b.Members.Any(((a0) => reached.Contains(a0)))) && (on || (!b.Buried) || b.Center.DistanceTo(cam) < BuriedSeen + b.Reach);
            if (node.Visible != show)
            {
                node.Visible = show;
            }
        }
    }

    public bool _sameReach(DartSet<long> r)
    {
        var old = _reached;
        if ((old is null) || (r is null))
        {
            return D.Eq(old, r);
        }
        return (old.Length == r.Length) && old.ContainsAll(r);
    }

    /// <summary>
    /// Las secciones que se ven por aire desde la cámara (`cuevas_v2.md`
    /// §5): una búsqueda a lo ancho desde la suya que cruza de una a otra
    /// solo si el lado por el que entró se une por aire con el de salida,
    /// nunca en contra de una dirección ya tomada (así no rodea la roca
    /// para volver) y solo hacia secciones dentro de [inView]. null si llega
    /// al borde de una cara del cubo (ahí no hay vecinas: se dibuja todo lo
    /// del cono).
    /// </summary>
    public DartSet<long> _reachFrom(Vector3 cam, System.Func<Vector3, bool> inView)
    {
        _reachAgain = null;
        double len = cam.Length;
        if (len < 1L)
        {
            return null;
        }
        (long Face, double U, double V) f = VoxelGrid.FaceUv(cam / len);
        long start = VoxelGrid.SectionKey(VoxelGrid.ChunkAtUv(f.Face, f.U, f.V), VoxelGrid.SectionOfLayer(VoxelGrid.LayerAt(_radius, len)));
        var reached = DartSet<long>.Of(new long[] { start });
        var keys = DartList<long>.Of(new long[] { start });
        var entered = DartList<long>.Of(new long[] { -1L });
        var dirs = DartList<long>.Of(new long[] { 0L });
        // A lo sumo [reachBudgetUs]: la primera vez en un lugar las secciones
        // sin cargar miran el suelo (cuadros de 30 ms). Si no alcanza, ese
        // cuadro va solo con el cono, y lo mirado queda en `_ghosts`.
        var sw = new DartStopwatch();
        sw.Start();
        for (long i = 0; i < keys.Length; i++)
        {
            if (((i & 31) == 31) && sw.ElapsedMicroseconds > ReachBudgetUs)
            {
                // Otra vez en un rato, no en el cuadro que sigue: en una caverna grande
                // no alcanza nunca y se iba entero en cada cuadro (§15.7).
                _reachAgain = _clock + 0.3;
                return null;
            }
            long key = keys[i];
            long from = entered[i];
            long went = dirs[i];
            long links = _linksOf(key);
            for (long side = 0; side < 6; side++)
            {
                if ((went & (D.Shl(1L, (side ^ 1)))) != 0)
                {
                    continue;
                }
                if (from >= 0 && (!DigLinks.Joins(links, from, side)))
                {
                    continue;
                }
                var near = _neighborKeys(key, touches: D.Shl(1L, side));
                if (near.IsEmpty)
                {
                    return null;
                }
                long next = D.L(near.First);
                if (reached.Contains(next))
                {
                    continue;
                }
                var c = (_secs[next] is { } t59_ ? t59_.Center : default(Vector3)) ?? _ghostOf(next).Center;
                if (!inView(c))
                {
                    continue;
                }
                reached.Add(next);
                keys.Add(next);
                entered.Add(side ^ 1);
                dirs.Add(went | (D.Shl(1L, side)));
            }
        }
        return reached;
    }

    /// <summary>
    /// Las uniones de [key]: las de su malla; sin sección, aire si toca el
    /// suelo o está por encima (ahí dibuja el terreno), roca si no.
    /// </summary>
    public long _linksOf(long key)
    {
        var sec = _secs[key];
        if (sec is not null)
        {
            return sec.Built ? sec.Links : DigLinks.All;
        }
        return _ghostOf(key).Links;
    }

    public (Vector3 Center, long Links) _ghostOf(long key)
    {
        (Vector3 Center, long Links)? g = _ghosts.Get(key);
        if (g is not null)
        {
            return g.Value;
        }
        if (_ghosts.Length > 60000)
        {
            _ghosts.Clear();
        }
        var c = _sectionCenter(key);
        double len = c.Length;
        const double half = 4.8;
        long links = (len + half + 1L > _baseAtDir(c / len)) ? DigLinks.All : DigLinks.None;
        return _ghosts[key] = (Center: c, Links: links);
    }

    /// <summary>Cuánto techo de roca hay sobre [p] (0..1, §13).</summary>
    public double CoverAt(Vector3 p)
    {
        double len = p.Length;
        if (len < 1L)
        {
            return 0.0;
        }
        var d = p / len;
        double natural = _baseAtDir(d);
        if (natural - len < DigOps.CoverStart)
        {
            return 0.0;
        }
        return DigOps.RoofCover(natural, SurfaceAt(d), len);
    }

    /// <summary>Hasta dónde se malla [op]: las cuevas enterradas, de cerca.</summary>
    public double _rangeOf(DigOp op)
    {
        return (!Ops.IsNatural(op)) ? _drawRange : (Ops.IsOpen(op) || (op.Kind == DigOpKind.Window)) ? OpenDrawRange : CaveDrawRange;
    }

    /// <summary>
    /// Los trozos con operaciones listos (todas sus secciones malladas): bajo
    /// ellos se hunde el terreno de alturas.
    ///
    /// Una malla nueva que todavía entra calada (fundido) no tapa: hasta que
    /// termina, el terreno sigue debajo. Lo ya hundido queda hundido
    /// (`cuevas_v2.md` §13.12).
    /// </summary>
    public DartSet<long> _meshedChunks()
    {
        return _sunkNow = D.Build(new DartSet<long>(), l60_ =>
        {
            foreach (var e in _chunks.Entries)
            {
                if (_chunkReady(((Chunk)(object)e.Value)) && (_sunkNow.Contains(D.L(e.Key)) || (!_chunkFading(((Chunk)(object)e.Value)))))
                {
                    l60_.Add(D.L(e.Key));
                }
            }
        });
    }

    public bool _chunkFading(Chunk c)
    {
        return (!HoleWatch.Old) && _fadingIn.IsNotEmpty && c.Secs.Any((long k) => _fadingIn.ContainsKey((_secs[k] is { } t61_ ? t61_.Node : default(Node))));
    }

    public void _stepClosing()
    {
        if (_closing.IsEmpty)
        {
            return;
        }
        var terrain = Game.Terrain;
        foreach (long k in _closing.Keys.ToList())
        {
            if ((terrain is not null) && (!terrain.SinkApplied(k)) && (!HoleWatch.Old))
            {
                continue;
            }
            foreach (long key in _closing.Remove(k).Secs)
            {
                var sec = _secs[key];
                if (sec is null)
                {
                    continue;
                }
                sec.ByOps = false;
                _maybeDrop(key, sec);
            }
        }
    }

    public bool _chunkReady(Chunk c)
    {
        return c.Secs.IsNotEmpty && c.Secs.Every((long k) => (_secs[k] is { } t62_ ? ((bool?)t62_.Built) : default(bool?)) ?? false);
    }

    /// <summary>Si el trozo [k] ya tiene su malla (todas sus secciones).</summary>
    public bool ChunkMeshed(long k)
    {
        var c = _chunks[k];
        return (c is not null) && _chunkReady(c);
    }

    /// <summary>
    /// Cambia la resolución de las secciones de picado de las cuevas
    /// generadas según la distancia (2 veces por segundo); las que cambian se
    /// re-mallan en el lugar, y sus vecinas de media, con faldón.
    /// </summary>
    public long _lodFor(long key, Section sec, Vector3 me)
    {
        if (!_allNatural(VoxelGrid.ChunkOfSection(key)))
        {
            return 1;
        }
        double d = (sec.Center ??= _sectionCenter(key)).DistanceTo(me);
        if (d < LodNear)
        {
            return 1;
        }
        if (d > LodFar4)
        {
            return 4;
        }
        if (d > LodFar && d < LodNear4)
        {
            return 2;
        }
        // En las franjas de margen sigue como estaba (entera o media de
        // 24 a 40 u, media o cuarta de 80 a 90 u).
        if (d <= LodFar)
        {
            return (sec.Lod == 4) ? 2L : sec.Lod;
        }
        return (sec.Lod == 1) ? 2L : sec.Lod;
    }

    public void _updateLod()
    {
        var me = _me;
        foreach (var e in _secs.Entries)
        {
            var sec = ((Section)(object)e.Value);
            if (!sec.ByOps)
            {
                continue;
            }
            long want = _lodFor(D.L(e.Key), sec, me);
            if (want == sec.Lod)
            {
                sec.LodSince = null;
                continue;
            }
            // Que lo pida [lodHold] s seguidos (yendo y viniendo delante de una
            // boca cambiaban ~210 por paseo).
            if (sec.Built)
            {
                double since = (sec.LodSince ??= _clock);
                if (_clock - since < LodHold)
                {
                    continue;
                }
            }
            sec.LodSince = null;
            bool finer = want < sec.Lod;
            sec.Lod = want;
            if (sec.Built)
            {
                ApplyLaps["#lod"] = (ApplyLaps.Get("#lod") ?? 0.0) + 1L;
            }
            if ((!sec.Built) && (!sec.Building))
            {
                continue;
            }
            sec.Mark();
            // Solo al volver a entera las vecinas de media necesitan faldón (al
            // pasar a media, el que tenían queda adentro y no se ve).
            if (finer)
            {
                foreach (long nk in _neighborKeys(D.L(e.Key)))
                {
                    var ns = _secs[nk];
                    if ((ns is not null) && ns.Built && ns.Stride > want)
                    {
                        ns.Mark();
                    }
                }
            }
        }
    }

    public void _refreshDirtyChunks()
    {
        // La fila se arma cuando cambió algo o se gastó: recorrer y ordenar miles de
        // trozos en cada cuadro costaba más que rehacerlos (`rendimiento.md` §12.2).
        if (Chunk.Marks != _marksSeen || _clock - _dirtyAt > DirtyEvery && _dirtyNext < _dirtyLine.Length)
        {
            _marksSeen = Chunk.Marks;
            _dirtyAt = _clock;
            _lineUpDirty();
        }
        if (_dirtyNext >= _dirtyLine.Length)
        {
            return;
        }
        var sw = new DartStopwatch();
        sw.Start();
        while (_dirtyNext < _dirtyLine.Length)
        {
            var e = _dirtyLine[_dirtyNext++];
            var c = (Chunk)(object)e.Value;
            if (!c.Dirty || !ReferenceEquals(_chunks[D.L(e.Key)], c))
            {
                continue;
            }
            _refreshChunk(D.L(e.Key), c);
            if (sw.ElapsedMicroseconds > Spend(ChunkBudgetUs))
            {
                break;
            }
        }
    }

    /// <summary>Los trozos por rehacer, del más cercano al más lejano, y por cuál va.</summary>
    DartList<DartMapEntry<long, Chunk>> _dirtyLine = new DartList<DartMapEntry<long, Chunk>>();
    long _dirtyNext, _marksSeen = -1;
    double _dirtyAt;
    /// <summary>Cada cuánto se vuelven a ordenar, porque el viajero se mueve (s).</summary>
    const double DirtyEvery = 0.5;

    void _lineUpDirty()
    {
        _dirtyNext = 0;
        DartList<DartMapEntry<long, Chunk>> dirty = _dirtyLine = new DartList<DartMapEntry<long, Chunk>>();
        foreach (var e in _chunks.Entries)
        {
            if (((Chunk)(object)e.Value).Dirty)
            {
                dirty.Add(e);
            }
        }
        // Los más cercanos primero.
        // (Por la dirección: el centro con el suelo cuesta una muestra de
        // ruido por trozo, y llegan a ser cientos.)
        if (dirty.Length > 1)
        {
            var me = _me.Normalized();
            var key = D.Build(new DartMap<long, double>(), l63_ =>
            {
                foreach (var e in dirty)
                {
                    l63_[D.L(e.Key)] = -_chunkDir(D.L(e.Key)).Dot(me);
                }
            });
            dirty.Sort((DartMapEntry<long, Chunk> a, DartMapEntry<long, Chunk> b) => D.Compare(key.Get(D.L(a.Key)).Value, key.Get(D.L(b.Key)).Value));
        }
    }

    /// <summary>El suelo de ese trozo, si ya lo midió el hilo que armó su cueva.</summary>
    (double Low, double High)? _groundOf(long k)
    {
        foreach ((long, long, long) r in _caveRegions)
        {
            if (_caves[r]?.Ground is { } g && g.TryGetValue(k, out var found)) return found;
        }
        return null;
    }

    /// <summary>Rehace la lista de secciones del trozo picado [k] (su rango cambió).</summary>
    public void _refreshChunk(long k, Chunk c)
    {
        var list = _opsOf(k);
        // Si sus operaciones no cambiaron (llegó o se fue una región de
        // cuevas que no lo toca), sus secciones no se re-mallan (rendimiento,
        // 2026-12-14: ~700 re-malladas en 24 s por la superficie sin picar).
        long sig = DartObject.HashAll(list);
        bool same = (c.Sig == sig) && c.Secs.IsNotEmpty;
        c.Sig = sig;
        (double Hi, double Lo) r = DigChunkMesherLib.DigRangeOf(_b, k, list, _groundOf(k));
        var want = D.Build(new DartSet<long>(), l64_ =>
        {
            foreach (long s in DigChunkMesherLib.SectionsBetween(_radius, r.Lo, r.Hi))
            {
                l64_.Add(VoxelGrid.SectionKey(k, s));
            }
        });
        foreach (long key in c.Secs)
        {
            if (want.Contains(key))
            {
                continue;
            }
            var sec = _secs[key];
            if (sec is null)
            {
                continue;
            }
            sec.ByOps = false;
            _maybeDrop(key, sec);
        }
        foreach (long key in want)
        {
            var sec = (_secs[key] ??= new Section());
            bool was = sec.ByOps;
            sec.ByOps = true;
            // La resolución desde el principio (si no, se mallaba entera y a
            // los 0,5 s otra vez a media).
            if ((!was) && (!sec.Built))
            {
                sec.Lod = _lodFor(key, sec, _me);
            }
            if (!(same && was))
            {
                sec.Mark();
            }
            // Las vecinas de media resolución pasan a entera, y las de media
            // que quedan al lado se re-mallan con faldón (`cuevas_v2.md` §5).
            // Solo las que de verdad cambian de resolución: antes se re-mallaban
            // las 6 vecinas siempre, también las enteras (rendimiento,
            // 2026-12-14: ~280 re-malladas por la superficie sin picar).
            if (!was)
            {
                foreach (long nk in _neighborKeys(key))
                {
                    var n = _secs[nk];
                    if (n is null)
                    {
                        continue;
                    }
                    if (n.Built && (n.Stride == _strideOf(nk, n)))
                    {
                        continue;
                    }
                    n.Mark();
                    if (!n.Built)
                    {
                        continue;
                    }
                    foreach (long nk2 in _neighborKeys(nk))
                    {
                        var ns = _secs[nk2];
                        if ((ns is not null) && ns.Built && ns.Stride > 1)
                        {
                            ns.Mark();
                        }
                    }
                }
            }
        }
        c.Secs = want;
        c.Dirty = false;
    }

    public void _maybeDrop(long key, Section sec)
    {
        if (sec.ByOps || sec.ByCave)
        {
            return;
        }
        _secs.Remove(key);
        if (sec.Spots.IsNotEmpty)
        {
            _glowDirty = true;
        }
        if (sec.Water is not null)
        {
            Caverns.Water.Lakes.Remove(sec.Water);
            sec.Water = null;
        }
        // En su lote: sale de él (está al borde del alcance, tras la cáscara o
        // la neblina).
        if (sec.InBatch)
        {
            (long, long, long, long)? bk = sec.BatchKey;
            _leaveBatch(key, sec);
            // Lejos: el lote puede seguir dibujándola un rato ([batchSettle]).
            if ((bk is not null) && (!_urgentBatches.Contains(bk.Value)))
            {
                _settleBatch(bk.Value);
            }
            // Su nodo suelto ya no estaba en la escena (lo dibujaba el lote).
            if (sec.Node is not null)
            {
                _detach(sec.Node);
            }
        }
        else if (sec.Node is not null)
        {
            _fadeOut(sec.Node);
        }
    }

    public void _tally(long key, Section c)
    {
        if (SubLaps.Sink is null)
        {
            return;
        }
        double d = (c.Center ??= _sectionCenter(key)).DistanceTo(_me);
        long k = VoxelGrid.ChunkOfSection(key);
        string kind = c.ByOps ? (_onlyBuried(k) ? "enterrada" : (_allNatural(k) ? "boca" : "picada")) : "cueva";
        string far = (d < 40L) ? "<40" : ((d < 90L) ? "<90" : ">90");
        var name = $"{kind}{far}{(c.Built ? " otra vez" : "")} x{_strideOf(key, c)}";
        Tally[name] = (Tally.Get(name) ?? 0) + 1;
    }

    /// <summary>Cada cuánto se buscan las secciones pendientes (s).</summary>
    public const double LookEvery = 0.05;
    double _lookedAt = -1;
    /// <summary>Cuántos trabajos de una vez se apartan al buscar.</summary>
    public const long LookAhead = 4;
    readonly List<(double Far, DartMapEntry<long, Section> Entry)> _line = new();
    public void _syncChunks()
    {
        // Con la foto de la cueva, cada parte por separado (¿qué tarda?).
        DartStopwatch sw = ((CavePhotoDir is null) && (SubLaps.Sink is null)) ? (DartStopwatch)(null) : (DartStopwatch)((D.Also(new DartStopwatch(), o65_ => { o65_.Start(); })));
        void sub(string name)
        {
            if (sw is null)
            {
                return;
            }
            LastLaps[name] = sw.ElapsedMicroseconds;
            sw.Reset();
        }
        _stepDesired();
        sub("deseados");
        _refreshDirtyChunks();
        sub("rangos");
        _showQueued();
        sub("mostrar");
        _updateGlow();
        sub("brillos");
        _updateCaveSecs();
        sub("secciones");
        // Hasta 2 trabajos a la vez; cada uno con las secciones pendientes más
        // cercanas (sin ordenar todas: pueden ser cientos).
        var terrain = Game.Terrain;
        var config = Game.Config;
        if ((terrain is null) || (config is null) || _building >= (Hurry ? DigWorkers.Count * 2 : JobLimit))
        {
            return;
        }
        // Primero las de adelante: la distancia se mide desde donde estará el
        // viajero en [leadTime] s (volando a 25 u/s bajo tierra, las de atrás
        // se llevaban la mitad de los trabajos).
        var me = _ahead();
        const long batch = 6;
        DartList<DartMapEntry<long, Section>> pick = new DartList<DartMapEntry<long, Section>>();
        DartList<double> dist = new DartList<double>();
        // Recorrer todas cuesta 2–3 ms y cerca de una red hay pendientes muchos
        // segundos: cada [LookEvery] alcanza (`rendimiento.md` §12.1).
        bool look = Section.Pending && (Hurry ? _line.Count == 0 : _clock - _lookedAt >= LookEvery);
        if (look)
        {
            Section.Pending = false;
            _lookedAt = _clock;
        }
        foreach (var e in look ? (IEnumerable<DartMapEntry<long, Section>>)(_secs.Entries) : (IEnumerable<DartMapEntry<long, Section>>)(new DartList<DartMapEntry<long, Section>>()))
        {
            var c = ((Section)(object)e.Value);
            if (!c.Stale)
            {
                continue;
            }
            Section.Pending = true;
            if (c.Building || _justDug(D.L(e.Key), c))
            {
                continue;
            }
            double d = (c.Center ??= _sectionCenter(D.L(e.Key))).DistanceToSquared(me);
            if (pick.Length < batch * LookAhead)
            {
                pick.Add(e);
                dist.Add(d);
                continue;
            }
            long worst = 0;
            for (long i = 1; i < dist.Length; i++)
            {
                if (dist[i] > dist[worst])
                {
                    worst = i;
                }
            }
            if (d < dist[worst])
            {
                pick[worst] = e;
                dist[worst] = d;
            }
        }
        // Las más cercanas, en este trabajo; las que siguen esperan en la fila y salen
        // en los cuadros de en medio, sin volver a buscar.
        if (look)
        {
            _line.Clear();
            for (long i = 0; i < pick.Length; i++)
            {
                _line.Add((dist[i], pick[i]));
            }
            _line.Sort(static (x, y) => x.Far.CompareTo(y.Far));
        }
        pick.Clear();
        dist.Clear();
        int taken = 0;
        while (taken < _line.Count && pick.Length < batch)
        {
            var (far, e) = _line[taken++];
            var c = ((Section)(object)e.Value);
            if (c.Stale && !c.Building && !_justDug(D.L(e.Key), c) && object.ReferenceEquals(_secs[D.L(e.Key)], c))
            {
                pick.Add(e);
                dist.Add(far);
            }
        }
        // Lo recién picado va primero, y entero.
        var dug = _dugJob() ?? new DartList<DartMapEntry<long, Section>>();
        if (dug.IsNotEmpty)
        {
            pick.Clear();
            pick.AddAll(dug);
        }
        if (pick.IsEmpty)
        {
            return;
        }
        // Lo lejano, de a un trabajo: con dos hilos a la vez corriendo por el
        // bosque el cuadro entero iba más lento (`rendimiento.md` §10.13).
        if (!Hurry && dug.IsEmpty && _building > 0 && dist.Reduce(System.Math.Min) > FarJobs * FarJobs)
        {
            return;
        }
        if (dug.IsEmpty)
        {
            _line.RemoveRange(0, taken);
        }
        // Las de las columnas picadas, de a 2 (que se vea el picado enseguida);
        // las de las cuevas, de a [batch].
        if (dug.IsEmpty && pick.Any((DartMapEntry<long, Section> e) => ((Section)(object)e.Value).ByOps))
        {
            var ordered = D.Build(new DartList<(DartMapEntry<long, Section>, double)>(), l66_ =>
            {
                for (long i = 0; i < pick.Length; i++)
                {
                    l66_.Add((pick[i], dist[i]));
                }
            });
            ordered.Sort(((DartMapEntry<long, Section>, double) x, (DartMapEntry<long, Section>, double) y) => D.Compare(x.Item2, y.Item2));
            pick.Clear();
            pick.AddAll(ordered.Take(Hurry ? batch : 2L).Map((System.Func<(DartMapEntry<long, Section>, double), DartMapEntry<long, Section>>)(((DartMapEntry<long, Section>, double) x) => x.Item1)));
        }
        var revs = new DartMap<long, long>();
        foreach (var e in pick)
        {
            _tally(D.L(e.Key), ((Section)(object)e.Value));
            ((Section)(object)e.Value).Building = true;
            ((Section)(object)e.Value).Stale = false;
            revs[D.L(e.Key)] = ((Section)(object)e.Value).Rev;
            // Una de resolución entera que aparece al lado de una de media ya
            // hecha: esa se re-malla con faldón (`cuevas_v2.md` §5).
            if ((!((Section)(object)e.Value).Built) && (_strideOf(D.L(e.Key), ((Section)(object)e.Value)) == 1))
            {
                foreach (long nk in _neighborKeys(D.L(e.Key)))
                {
                    var ns = _secs[nk];
                    if ((ns is not null) && ns.Built && ns.Stride > 1 && (!ns.Building))
                    {
                        ns.Mark();
                    }
                }
            }
        }
        _building++;
        long? seed = _seed;
        (bool Caves, DartList<(bool Cave, DartList<DartList<double>> Ops, long Section, long Sides, long Skirt, long Stride)> Chunks, PlanetConfig Config) job = (Caves: true, Chunks: D.Build(new DartList<(bool Cave, DartList<DartList<double>> Ops, long Section, long Sides, long Skirt, long Stride)>(), l67_ =>
        {
            foreach (var e in pick)
            {
                l67_.Add(D.Let<(long, long, DartList<DartList<double>>, bool, long, long), (bool Cave, DartList<DartList<double>> Ops, long Section, long Sides, long Skirt, long Stride)>((D.L(e.Key), ((Section)(object)e.Value).ByOps ? _sides(VoxelGrid.ChunkOfSection(D.L(e.Key))) : ((DigSides.LowI | DigSides.HighI) | DigSides.LowJ) | DigSides.HighJ, D.Build(new DartList<DartList<double>>(), l68_ =>
                {
                    foreach (var o in _opsOf(VoxelGrid.ChunkOfSection(D.L(e.Key))))
                    {
                        l68_.Add(o.ToList());
                    }
                }), _hasCave(VoxelGrid.ChunkOfSection(D.L(e.Key))), ((Section)(object)e.Value).Stride = _strideOf(D.L(e.Key), ((Section)(object)e.Value)), (((Section)(object)e.Value).Stride > 1) ? _skirtOf(D.L(e.Key), ((Section)(object)e.Value).Stride) : 0L), static r_ => (Cave: r_.Item4, Ops: r_.Item3, Section: r_.Item1, Sides: r_.Item2, Skirt: r_.Item6, Stride: r_.Item5)));
            }
        }), Config: config);
        var asked = new DartStopwatch();
        asked.Start();
        DigWorkers.Instance.Run<(bool Caves, DartList<(bool Cave, DartList<DartList<double>> Ops, long Section, long Sides, long Skirt, long Stride)> Chunks, PlanetConfig Config), DartList<DigChunkMesh>>(DigChunkMesherLib.BuildDigChunks, job).Then((DartList<DigChunkMesh> meshes) =>
        {
            _building--;
            if (seed != _seed)
            {
                return;
            }
            if (dug.IsNotEmpty)
            {
                DugMs = (double)asked.ElapsedMicroseconds / 1000;
                DugWorstMs = System.Math.Max(DugWorstMs, DugMs);
            }
            foreach (var m in meshes)
            {
                var c = _secs[m.Chunk];
                if (c is null)
                {
                    continue;
                }
                c.Building = false;
                if (c.Rev != revs.Get(m.Chunk))
                {
                    c.Stale = true;
                }
                LastSectionUs = m.BuildUs;
                SectionBuilds++;
                if (c.Built)
                {
                    SectionRebuilds++;
                }
                if (m.IsEmpty)
                {
                    SectionEmpty++;
                }
                // Lo picado por el jugador y las vacías, enseguida; las de las
                // cuevas (también bocas y barrancos, que son de picado), en la
                // cola con presupuesto por cuadro ([_showQueued]): subir muchas
                // mallas juntas trababa el cuadro.
                if (m.IsEmpty || dug.IsNotEmpty || (c.ByOps && (!_allNatural(VoxelGrid.ChunkOfSection(m.Chunk)))))
                {
                    _show(m.Chunk, c, m);
                }
                else
                {
                    _toShow.Add((m.Chunk, m));
                }
            }
        }, onError: (object e) =>
        {
            _building--;
            foreach (var e2 in pick)
            {
                var o69_ = ((Section)(object)e2.Value);
                o69_.Building = false;
                o69_.Stale = true;
            }
        });
    }

    /// <summary>
    /// Agrega ya los trozos [need] (el jugador picó o puso algo ahí) sin
    /// rehacer la cuenta entera, que tardaba 7–8 ms en un cuadro: solo ellos,
    /// las esquinas en L que forman con los que ya están y los bordes de sus
    /// vecinos. La cuenta sigue después, en pasos (`rendimiento.md` §10.15).
    /// </summary>
    public void _addChunks(DartSet<long> need)
    {
        // Lo mostrado a dos trozos a la redonda alcanza para las esquinas.
        var local = D.Build(new DartSet<long>(), l70_ =>
        {
            l70_.AddAll(need);
        });
        const long last = 8191;
        IEnumerable<long> around(long k, long reach)
        {
            long face = VoxelGrid.FaceOfChunk(k);
            long a = VoxelGrid.CiOf(k);
            long b = VoxelGrid.CjOf(k);
            for (long x = System.Math.Max(0L, a - reach); x <= System.Math.Min((double)last, (double)(a + reach)); x++)
            {
                for (long y = System.Math.Max(0L, b - reach); y <= System.Math.Min((double)last, (double)(b + reach)); y++)
                {
                    yield return VoxelGrid.ChunkKey(face, x, y);
                }
            }
        }
        foreach (long k in need)
        {
            local.AddAll(around(k, 2L).Where(((a0) => _chunks.ContainsKey(a0))));
        }
        foreach (var _ in _fillSteps(local))
        {
        }
        var fresh = D.Build(new DartList<long>(), l71_ =>
        {
            foreach (long k in local)
            {
                if (!_chunks.ContainsKey(k))
                {
                    l71_.Add(k);
                }
            }
        });
        if (fresh.IsEmpty)
        {
            return;
        }
        foreach (long k in fresh)
        {
            var o72_ = (_closing.Remove(k) ?? new Chunk());
            o72_.Mark();
            _chunks[k] = o72_;
        }
        _refreshSides(D.Build(new DartSet<long>(), l73_ =>
        {
            foreach (long k in fresh)
            {
                l73_.AddAll(around(k, 1L));
            }
        }));
        // La que iba a medias no los conoce: empieza de nuevo.
        _desiredRun = null;
        _desiredAt = -10.0;
    }

    /// <summary>Cambiaron los vecinos de [keys]: sus bordes se rehacen.</summary>
    public void _refreshSides(IEnumerable<long> keys)
    {
        foreach (long k in keys)
        {
            var c = _chunks[k];
            if (c is null)
            {
                continue;
            }
            long sides = _sides(k);
            if (c.Sides == sides)
            {
                continue;
            }
            c.Sides = sides;
            foreach (long key in c.Secs)
            {
                if (_secs[key] is { } t74_) t74_.Mark();
            }
        }
        if (_trial != "sinhundir")
        {
            if (Game.Terrain is { } t75_) t75_.SetSinks(_meshedChunks());
        }
        _groundCache.Clear();
    }

    public void _stepDesired()
    {
        bool now = _desiredNow;
        if (now)
        {
            _desiredNow = false;
            _desiredRun = null;
        }
        else if ((_desiredRun is null) && _clock - _desiredAt <= 0.5)
        {
            return;
        }
        var run = (_desiredRun ??= ((System.Func<IEnumerator<string>>)(() =>
        {
            _desiredAt = _clock;
            return _desiredSteps(alone: now).Iterator;
        }))());
        var sw = new DartStopwatch();
        sw.Start();
        // En `--medir`, cuánto se lleva cada paso: el que no se puede cortar
        // hace el pico.
        long at = 0;
        void lap(string name)
        {
            if (SubLaps.Sink is null)
            {
                return;
            }
            long us = sw.ElapsedMicroseconds;
            LastLaps[$"des-{name}"] = (LastLaps.Get($"des-{name}") ?? 0) + us - at;
            at = us;
        }
        while (run.MoveNext())
        {
            lap(((string)(object)run.Current));
            if (((string)(object)run.Current) == _waiting)
            {
                return;
            }
            if ((!now) && sw.ElapsedMicroseconds > Spend(DesiredBudgetUs))
            {
                return;
            }
        }
        lap("aplicar");
        _desiredRun = null;
        _updateLod();
        lap("lod");
    }

    /// <summary>
    /// La cuenta de los trozos deseados, en pasos cortos. No cambia nada
    /// hasta el último: si llega o se va una región a medias, se tira y se
    /// empieza de nuevo.
    ///
    /// [alone]: todo aquí, sin esperar a otro hilo (lo pidió el jugador).
    /// </summary>
    public IEnumerable<string> _desiredSteps(bool alone)
    {
        var me = _me.Clone();
        var want = new DartSet<long>();
        // Sin un Vector3 ni una búsqueda en el conjunto de las cuevas por
        // operación (eran ~20 000 cada 0,5 s: «deseados» 7 ms): las de las
        // cuevas, región por región; las del jugador, aparte.
        double mx = me.X;
        double my = me.Y;
        double mz = me.Z;
        bool within(DigOp op, double range)
        {
            double dx = op.X - mx;
            double dy = op.Y - my;
            double dz = op.Z - mz;
            return dx * dx + dy * dy + dz * dz <= range * range;
        }
        // Lo lejano entra y sale por bloques enteros ([farBlock]).
        bool blockWithin(double x, double y, double z, double range)
        {
            return _block2(x, mx) + _block2(y, my) + _block2(z, mz) <= range * range;
        }
        long n = 0;
        foreach ((long, long, long) r in _caveRegions.ToList())
        {
            var c = _caves[r];
            if (c is null)
            {
                continue;
            }
            foreach (var op in c.Ops)
            {
                if (((++n) & 31) == 0)
                {
                    yield return "cuevas";
                }
                // Primero lo barato: buscar la operación en un conjunto saca el
                // hash de sus 8 campos.
                if ((!blockWithin(op.X, op.Y, op.Z, OpenDrawRange)) && (!within(op, CaveDrawRange)))
                {
                    continue;
                }
                if ((!within(op, CaveDrawRange)) && (op.Kind != DigOpKind.Window) && (!c.Open.Contains(op)))
                {
                    continue;
                }
                // Las cuevas no cambian: sin margen de vecinos (§13).
                want.AddAll((_shownCache[op] ??= Ops.Touched(op)));
            }
        }
        foreach (var op in Ops.Placed.ToList())
        {
            if (((++n) & 31) == 0)
            {
                yield return "puestas";
            }
            if (!within(op, _drawRange))
            {
                continue;
            }
            want.AddAll((_shownCache[op] ??= Ops.ShownFor(op)));
        }
        _wanted.RemoveWhere((long k, double t) => _clock - t > 5L);
        foreach (long k in _wanted.Keys)
        {
            if (_chunkCenter(k).DistanceTo(me) < _drawRange)
            {
                want.Add(k);
            }
        }
        // Una red de cuevas son ~700 esferas por región (§16): con 8192 el
        // caché se vaciaba a cada rato.
        if (_shownCache.Length > 32768)
        {
            _shownCache.Clear();
        }
        yield return "pedidas";
        // Lo que se queda: lo deseado y lo que todavía no se suelta por
        // distancia. Las esquinas en L se rellenan sobre ese conjunto y no al
        // revés: si un trozo se quedaba por ser la diagonal de otros, un
        // bloque de 2 × 2 se sostenía a sí mismo para siempre (los trozos se
        // juntaban al volar sobre las cuevas: 6,5 GB a los 30 min).
        var held = new DartSet<long>();
        foreach (long k in _chunks.Keys.ToList())
        {
            if (((++n) & 15) == 0)
            {
                yield return "quedan";
            }
            if (want.Contains(k) || (!Ops.HasOps(k)))
            {
                continue;
            }
            var at = (_chunks[k].Center ??= _chunkCenter(k));
            double dist = at.DistanceTo(me);
            if (dist < CaveDrawRange + 15L || ((!_onlyBuried(k)) && (dist < _dropRange || (blockWithin(at.X, at.Y, at.Z, OpenDropRange) && _allNatural(k)))))
            {
                held.Add(k);
            }
        }
        yield return "quedan";
        // Lo mismo que [keepChunks], en pasos.
        var keep = D.Build(new DartSet<long>(), l76_ =>
        {
            l76_.AddAll(want);
            l76_.AddAll(held);
        });
        if (alone)
        {
            FillCorners(keep);
        }
        else if ((_cornersOf.Length == keep.Length) && _cornersOf.ContainsAll(keep))
        {
            // Lo mismo que la vez pasada (quieto, o sin nada nuevo cerca).
            keep.AddAll(_corners);
        }
        else
        {
            // Mirar las esquinas de cientos de trozos era casi toda la cuenta:
            // va a otro hilo (`rendimiento.md` §10.18). Si algo cambia mientras
            // tanto, esta cuenta se tira entera como siempre.
            long[] back = default;
            bool failed = false;
            WorkerPool.Shared.Run<long[], long[]>((a0) => CornersFor(a0), DartTyped.Int64ListFromList(keep.ToList()), first: true).Then((long[] r) => back = r, onError: (object _1) => { failed = true; });
            while ((back is null) && (!failed))
            {
                yield return _waiting;
            }
            if (back is var s77_ && s77_ is { } t78_ && t78_ is var corners)
            {
                _cornersOf = D.Build(new DartSet<long>(), l79_ =>
                {
                    l79_.AddAll(keep);
                });
                _corners = corners;
                keep.AddAll(corners);
            }
            else
            {
                FillCorners(keep);
            }
        }
        yield return "esquinas";
        bool changed = false;
        foreach (long k in keep)
        {
            if (_chunks.ContainsKey(k))
            {
                continue;
            }
            // Si se estaba yendo, vuelve con lo que ya tenía.
            var o80_ = (_closing.Remove(k) ?? new Chunk());
            o80_.Mark();
            _chunks[k] = o80_;
            changed = true;
        }
        foreach (long k in _chunks.Keys.ToList())
        {
            if (keep.Contains(k))
            {
                continue;
            }
            _closing[k] = _chunks.Remove(k);
            changed = true;
        }
        if (changed)
        {
            // Cambian los vecinos: los bordes se rehacen.
            _refreshSides(_chunks.Keys);
        }
    }

    /// <summary>La distancia² en un eje de [me] al centro del bloque de [x].</summary>
    public static double _block2(double x, double me)
    {
        double d = (System.Math.Floor((double)(x / FarBlock)) + 0.5) * FarBlock - me;
        return d * d;
    }

    /// <summary>
    /// Dónde cargar cuevas: si el viajero está bajo tierra, adelante de él
    /// ([_ahead]; el disco de [caveSecRange] u igual lo cubre).
    /// </summary>
    public Vector3 _caveAnchor()
    {
        var me = _me;
        double len = me.Length;
        if (len < 1L)
        {
            return null;
        }
        double g = _baseAtDir(me / len);
        if (g - len < CaveSecDepth)
        {
            return null;
        }
        return _ahead();
    }

    /// <summary>Donde estará el viajero en [leadTime] s (a lo sumo [leadMax] u).</summary>
    public Vector3 _ahead()
    {
        var me = _me;
        var from = _velFrom;
        double dt = _clock - _velAt;
        if ((from is null) || dt > 1L)
        {
            _velFrom = me.Clone();
            _velAt = _clock;
            _vel.SetZero();
        }
        else if (dt >= 0.1)
        {
            var v = (me - from) / dt;
            // Un salto (reaparecer, teletransporte) no es velocidad.
            if (v.Length > 200L)
            {
                v.SetZero();
            }
            var o81_ = _vel;
            o81_.Scale(0.5);
            o81_.Add(v * 0.5);
            _velFrom = me.Clone();
            _velAt = _clock;
        }
        var lead = _vel * LeadTime;
        double l = lead.Length;
        if (l > LeadMax)
        {
            lead.Scale(LeadMax / l);
        }
        return me + lead;
    }

    public void _updateCaveSecs()
    {
        if (_clock - _caveSecsAt < 0.5)
        {
            return;
        }
        var config = Game.Config;
        if (config is null)
        {
            return;
        }
        var anchor = _caveAnchor();
        // Solo si el viajero se movió (o llegó la ocupación): rehacer la lista
        // cuesta varios ms.
        var from = _caveSecsFrom;
        if (_caveSecsAt >= 0L && (((anchor is null) && (from is null)) || ((anchor is not null) && (from is not null) && anchor.DistanceTo(from) < 1.5)))
        {
            return;
        }
        _caveSecsAt = _clock;
        _caveSecsFrom = (anchor is { } t82_ ? t82_.Clone() : default(Vector3));
        var want = new DartSet<long>();
        // Las de ocupación desconocida, con su distancia² aproximada al
        // ancla (del disco y la altura de la sección): calcular el centro de
        // cada una para ordenarlas costaba ms volando, con miles sin saber.
        var unknown = new DartMap<long, double>();
        if (anchor is not null)
        {
            double len = anchor.Length;
            var up = anchor / len;
            var (e1, e2) = CavernDecor.Axes(up);
            var seen = new DartSet<long>();
            // El suelo del viajero para todas las columnas, con margen: pedir el
            // de cada una costaba decenas de ms tras un salto (el caché del
            // terreno, frío). Lo que sobre lo descarta la ocupación (la máscara).
            double g0 = _baseAtDir(up);
            const double slack = 10.0;
            double lo = System.Math.Max(len - CaveSecDown, g0 - ((_field is { } t84_ ? ((double?)t84_.FloorDepth) : default(double?)) ?? CaveField.Bottom) - slack);
            double hi = System.Math.Min(len + CaveSecUp, g0 - _caveCeiling + 1.5 + slack);
            DartList<long> band = (hi <= lo) ? new DartList<long>() : DigChunkMesherLib.SectionsBetween(_radius, lo, hi).ToList();
            const double step = 2.0;
            const double secH = 9.6;
            long n = D.ToInt((double)CaveSecRange / step);
            for (long a = -n; a <= n; a++)
            {
                for (long b = -n; b <= n; b++)
                {
                    if (a * a + b * b > n * n)
                    {
                        continue;
                    }
                    var d = (anchor + (e1 * (a * step)) + (e2 * (b * step))).Normalized();
                    (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
                    long k = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
                    if (!seen.Add(k))
                    {
                        continue;
                    }
                    double flat = (a * a + b * b) * step * step;
                    foreach (long s in band)
                    {
                        long key = VoxelGrid.SectionKey(k, s);
                        bool? o = _occ.Get(key);
                        if (o is null)
                        {
                            double dh = _radius + (s + 0.5) * secH - len;
                            unknown[key] = flat + dh * dh;
                        }
                        else if (o.Value)
                        {
                            want.Add(key);
                        }
                    }
                }
            }
            // Una caverna grande se carga entera: se ve de punta a punta.
            if (_hallAt(anchor, HallLoad) is { } hall)
            {
                foreach (long key in _hallSections(hall))
                {
                    bool? o = _occ.Get(key);
                    if (o is null) unknown.PutIfAbsent(key, () => 1e4);
                    else if (o.Value) want.Add(key);
                }
            }
        }
        foreach (long key in want)
        {
            var sec = (_secs[key] ??= new Section());
            if (!sec.ByCave)
            {
                sec.ByCave = true;
                if (!sec.Built)
                {
                    sec.Stale = true;
                }
            }
        }
        // Las que ya no hacen falta (con margen: no se sueltan y se piden al
        // ir y venir).
        var me = _me;
        double far = CaveSecRange + CaveSecKeep;
        foreach (var e in _secs.Entries.ToList())
        {
            var sec = ((Section)(object)e.Value);
            if ((!sec.ByCave) || want.Contains(D.L(e.Key)))
            {
                continue;
            }
            var c = (sec.Center ??= _sectionCenter(D.L(e.Key)));
            if ((anchor is not null) && c.DistanceTo(me) < far)
            {
                continue;
            }
            sec.ByCave = false;
            _maybeDrop(D.L(e.Key), sec);
        }
        if (unknown.IsNotEmpty && (!_occBusy))
        {
            var ask = (D.Also(unknown.Keys.ToList(), o85_ => { o85_.Sort((long x, long y) => D.Compare(unknown.Get(x).Value, unknown.Get(y).Value)); })).Take(600L).ToList();
            _occBusy = true;
            long? seed = _seed;
            DigWorkers.Instance.Run<(PlanetConfig Config, DartList<long> Keys), DartList<bool>>(DigCaveJobLib.CaveOccupancy, (Config: config, Keys: ask)).Then((DartList<bool> r) =>
            {
                _occBusy = false;
                if (seed != _seed)
                {
                    return;
                }
                for (long i = 0; i < ask.Length; i++)
                {
                    _occ[ask[i]] = r[i];
                }
                if (_occ.Length > 60000)
                {
                    _occ.Clear();
                }
                _caveSecsAt = -10.0;
            }, onError: (object e) => { _occBusy = false; });
        }
    }

    /// <summary>
    /// Si una sección de cueva llega a un costado, la vecina también hace
    /// falta (si no, la cueva quedaría abierta al vacío).
    /// </summary>
    public void _flood(long key, long touches)
    {
        var me = _me;
        var near = _neighborKeys(key, touches: touches);
        foreach (long k in near)
        {
            if (_secs.ContainsKey(k))
            {
                continue;
            }
            var c = _sectionCenter(k);
            if (c.DistanceTo(me) > CaveSecRange + CaveSecKeep - 2L && !(_hallAt(me, HallLoad) is { } hall && hall.InHall(c, 7)))
            {
                continue;
            }
            var o86_ = new Section();
            o86_.ByCave = true;
            o86_.Center = c;
            _secs[k] = o86_;
            _occ[k] = true;
        }
    }

    /// <summary>
    /// Las secciones vecinas de [key] (las 6, o solo las de los lados de
    /// [touches]).
    /// </summary>
    public DartList<long> _neighborKeys(long key, long touches = 63)
    {
        long chunk = VoxelGrid.ChunkOfSection(key);
        long s = VoxelGrid.SectionIndex(key);
        long face = VoxelGrid.FaceOfChunk(chunk);
        long ci = VoxelGrid.CiOf(chunk);
        long cj = VoxelGrid.CjOf(chunk);
        const long last = 8191;
        return D.Build(new DartList<long>(), l87_ =>
        {
            if (((touches & DigSides.LowI) != 0) && ci > 0)
            {
                l87_.Add(VoxelGrid.SectionKey(VoxelGrid.ChunkKey(face, ci - 1, cj), s));
            }
            if (((touches & DigSides.HighI) != 0) && ci < last)
            {
                l87_.Add(VoxelGrid.SectionKey(VoxelGrid.ChunkKey(face, ci + 1, cj), s));
            }
            if (((touches & DigSides.LowJ) != 0) && cj > 0)
            {
                l87_.Add(VoxelGrid.SectionKey(VoxelGrid.ChunkKey(face, ci, cj - 1), s));
            }
            if (((touches & DigSides.HighJ) != 0) && cj < last)
            {
                l87_.Add(VoxelGrid.SectionKey(VoxelGrid.ChunkKey(face, ci, cj + 1), s));
            }
            if ((touches & DigSides.Low) != 0)
            {
                l87_.Add(VoxelGrid.SectionKey(chunk, s - 1));
            }
            if ((touches & DigSides.High) != 0)
            {
                l87_.Add(VoxelGrid.SectionKey(chunk, s + 1));
            }
        });
    }

    /// <summary>
    /// Los lados de [key] (de media o cuarta resolución, [stride]) donde la
    /// vecina es de resolución más fina: ahí va el faldón (`cuevas_v2.md` §5).
    /// </summary>
    public long _skirtOf(long key, long stride)
    {
        var sides = DartList<long>.Unmodifiable(new long[]
        {
            DigSides.LowI,
            DigSides.HighI,
            DigSides.LowJ,
            DigSides.HighJ,
            DigSides.Low,
            DigSides.High,
        });
        long skirt = 0;
        foreach (long side in sides)
        {
            var near = _neighborKeys(key, touches: side);
            if (near.IsEmpty)
            {
                continue;
            }
            var ns = _secs[D.L(near.First)];
            if ((ns is not null) && _strideOf(D.L(near.First), ns) < stride)
            {
                skirt |= side;
            }
        }
        return skirt;
    }

    /// <summary>
    /// La resolución de la malla de [sec] (`cuevas_v2.md` §5): media (2)
    /// para las secciones solo de cueva; entera (1) con lo picado o junto a
    /// lo picado (así no se abre rendija entre resoluciones donde se pica).
    /// </summary>
    public long _strideOf(long key, Section sec)
    {
        // Las de las cuevas generadas (bocas, barrancos), de lejos a media
        // resolución (rendimiento, 2026-12-14: un barranco eran 1,3 millones
        // de triángulos a la vista); lo picado por el jugador, siempre entera.
        if (sec.ByOps)
        {
            return sec.Lod;
        }
        foreach (long nk in _neighborKeys(key))
        {
            if ((_secs[nk] is { } t88_ ? ((bool?)t88_.ByOps) : default(bool?)) ?? false)
            {
                return 1;
            }
        }
        return 2;
    }

    public Vector3 _sectionCenter(long key)
    {
        long k = VoxelGrid.ChunkOfSection(key);
        long s = VoxelGrid.SectionIndex(key);
        long face = VoxelGrid.FaceOfChunk(k);
        const double w = 0.000244140625;
        var d = VoxelGrid.Direction(face, (-1L) + (VoxelGrid.CiOf(k) + 0.5) * w, (-1L) + (VoxelGrid.CjOf(k) + 0.5) * w);
        return d * (_radius + (s + 0.5) * VoxelGrid.SectionLayers * VoxelGrid.Layer);
    }

    /// <summary>
    /// Si en el trozo [k] solo hay cuevas enterradas (esos se sueltan a
    /// [caveDrawRange] + 15 u, sin esperar a [_dropRange]).
    /// </summary>
    public bool _onlyBuried(long k)
    {
        _opsOf(k);
        return _onlyBuriedCache.PutIfAbsent(k, () => ((System.Func<bool>)(() =>
        {
            var list = _opsOf(k);
            return list.IsNotEmpty && list.Every((DigOp op) => Ops.IsNatural(op) && (!Ops.IsOpen(op)));
        }))());
    }

    public bool _allNatural(long k)
    {
        _opsOf(k);
        return _allNaturalCache.PutIfAbsent(k, () => _opsOf(k).Every(Ops.IsNatural));
    }

    /// <summary>
    /// Los trozos que se quedan: los de [want], los de [current] que
    /// todavía no se sueltan ([held]: por distancia) y las diagonales de las
    /// esquinas en L de ese conjunto ([fillCorners]). En una esquina en L
    /// (un trozo con sus dos vecinos de lado re-mallados y la diagonal no)
    /// ningún trozo lleva sus vértices a la línea del borde y quedaba una
    /// rendija hasta el parche hundido (`picar.md` §5). El relleno sale del
    /// conjunto y nunca lo sostiene: un trozo no se queda por ser diagonal
    /// de otros que solo se quedan por él.
    /// </summary>
    public static DartSet<long> KeepChunks(DartSet<long> want, IEnumerable<long> current, System.Func<long, bool> held)
    {
        var keep = D.Build(new DartSet<long>(), l89_ =>
        {
            l89_.AddAll(want);
        });
        foreach (long k in current)
        {
            if ((!keep.Contains(k)) && held(k))
            {
                keep.Add(k);
            }
        }
        FillCorners(keep);
        return keep;
    }

    /// <summary>
    /// Agrega a [chunks] las diagonales de sus esquinas en L ([needsFill])
    /// hasta que no quede ninguna. Devuelve si agregó alguna.
    /// </summary>
    public static bool FillCorners(DartSet<long> chunks)
    {
        long before = chunks.Length;
        foreach (var _ in _fillSteps(chunks))
        {
        }
        return chunks.Length > before;
    }

    /// <summary>Las que [fillCorners] agrega a [chunks], para otro hilo.</summary>
    public static long[] CornersFor(long[] chunks)
    {
        var all = D.Build(new DartSet<long>(), l90_ =>
        {
            l90_.AddAll(chunks);
        });
        FillCorners(all);
        // Un conjunto guarda el orden en que entraron: las nuevas van al final.
        return DartTyped.Int64ListFromList(all.Skip(chunks.Length).ToList());
    }

    /// <summary>
    /// [fillCorners] en pasos cortos. Uno que entra solo puede cerrar esquinas
    /// nuevas consigo mismo o con sus cuatro vecinos de lado: se vuelven a
    /// mirar esos y no todos.
    /// </summary>
    public static IEnumerable<object> _fillSteps(DartSet<long> chunks)
    {
        const long last = 8191;
        var todo = chunks.ToList();
        for (long n = 0; n < todo.Length; n++)
        {
            if ((n & 31) == 31)
            {
                yield return null;
            }
            long k = todo[n];
            if (!chunks.Contains(k))
            {
                continue;
            }
            long face = VoxelGrid.FaceOfChunk(k);
            long a = VoxelGrid.CiOf(k);
            long b = VoxelGrid.CjOf(k);
            foreach (var it91_ in DartList<(long, long)>.Unmodifiable(new (long, long)[] { (1L, 1L), (1L, -1L), (-1L, 1L), (-1L, -1L) }))
            {
                long da = it91_.Item1;
                long db = it91_.Item2;
                long x = a + da;
                long y = b + db;
                if (x < 0 || y < 0 || x > last || y > last)
                {
                    continue;
                }
                long d = VoxelGrid.ChunkKey(face, x, y);
                if (chunks.Contains(d))
                {
                    continue;
                }
                if ((!chunks.Contains(VoxelGrid.ChunkKey(face, x, b))) || (!chunks.Contains(VoxelGrid.ChunkKey(face, a, y))))
                {
                    continue;
                }
                chunks.Add(d);
                todo.Add(d);
                foreach (var it92_ in DartList<(long, long)>.Unmodifiable(new (long, long)[] { (1L, 0L), (-1L, 0L), (0L, 1L), (0L, -1L) }))
                {
                    long ea = it92_.Item1;
                    long eb = it92_.Item2;
                    long p = x + ea;
                    long q = y + eb;
                    if (p < 0 || q < 0 || p > last || q > last)
                    {
                        continue;
                    }
                    todo.Add(VoxelGrid.ChunkKey(face, p, q));
                }
            }
        }
    }

    /// <summary>Los vecinos re-mallados de [k] (misma cara), en bits de [DigSides].</summary>
    public long _sides(long k)
    {
        long face = VoxelGrid.FaceOfChunk(k);
        long a = VoxelGrid.CiOf(k);
        long b = VoxelGrid.CjOf(k);
        const long last = 8191;
        bool has(long aa, long bb)
        {
            return aa >= 0 && bb >= 0 && aa <= last && bb <= last && _chunks.ContainsKey(VoxelGrid.ChunkKey(face, aa, bb));
        }
        return (((has(a - 1, b) ? DigSides.LowI : 0L) | (has(a + 1, b) ? DigSides.HighI : 0L)) | (has(a, b - 1) ? DigSides.LowJ : 0L)) | (has(a, b + 1) ? DigSides.HighJ : 0L);
    }

    /// <summary>
    /// Hongos y flores de cueva en los puntos de piso de las secciones
    /// cargadas (con luz de verdad, como los de las redes): se rehacen a lo
    /// sumo cada 0,5 s.
    /// </summary>
    public void _updateGlow()
    {
        if ((!_glowDirty) || _clock - _glowAt < 0.5)
        {
            return;
        }
        _glowDirty = false;
        _glowAt = _clock;
        DartList<ResourceNode> @out = new DartList<ResourceNode>();
        var reached = _reached;
        foreach (var e in _secs.Entries)
        {
            if ((reached is not null) && (!reached.Contains(D.L(e.Key))))
            {
                continue;
            }
            float[] s = ((Section)(object)e.Value).Spots;
            for (long k = 0; k + 3 < s.Length; k += 4L)
            {
                if ((double)s[k + 3] != DigChunkMesherLib.SpotFloor)
                {
                    continue;
                }
                var at = Vector3.Create((double)s[k], (double)s[k + 1], (double)s[k + 2]);
                var up = at.Normalized();
                var (face, u, v) = SmallNodeField.FaceOf(up);
                const long cells = 524288;
                long i = D.Floor((((u + 1L) / 2L) * cells));
                long j = D.Floor((((v + 1L) / 2L) * cells));
                // De la posición: igual en todas las PCs.
                long h = ((i * 73856093) ^ (j * 19349663)) & 0xFFFF;
                bool flower = (D.Mod(h, 5)) == 0;
                @out.Add(new ResourceNode(id: NodeIds.Pack(face, CaveGlow.Level, i, j, 0L, NodeKind.GlowPlant.Index), kind: NodeKind.GlowPlant, @base: at, up: up, species: flower ? GlowSpecies.CaveFlower.Index : GlowSpecies.CaveMushroom.Index, height: 0.2, scale: 0.9 + ((0.5 * (D.Shr(h, 8))) / 255L)));
            }
        }
        Camp.NoiseGlow = @out;
        Camp.NoiseGlowVersion++;
    }

    /// <summary>
    /// Los puntos de techo de las secciones cargadas (`cuevas_v2.md` §7):
    /// el lugar de las estalactitas, cuando las haya.
    /// </summary>
    public DartList<Vector3> CeilingSpots
    {
        get => D.Build(new DartList<Vector3>(), l93_ =>
        {
            foreach (var sec in _secs.Values)
            {
                for (long k = 0; k + 3 < sec.Spots.Length; k += 4L)
                {
                    if ((double)sec.Spots[k + 3] == DigChunkMesherLib.SpotCeiling)
                    {
                        l93_.Add(Vector3.Create((double)sec.Spots[k], (double)sec.Spots[k + 1], (double)sec.Spots[k + 2]));
                    }
                }
            }
        });
    }

    public void _showQueued()
    {
        if (_toShow.IsEmpty)
        {
            return;
        }
        // Las más cercanas primero.
        if (_toShow.Length > 1)
        {
            var me = _me;
            double d2(long key)
            {
                return ((_secs[key] is { } t95_ ? (t95_.Center ??= _sectionCenter(key)) : default(Vector3)) is { } t94_ ? t94_.DistanceToSquared(me) : default(double?)) ?? DartDouble.Infinity;
            }
            _toShow.Sort(((long, DigChunkMesh) a, (long, DigChunkMesh) b) => D.Compare(d2(a.Item1), d2(b.Item1)));
        }
        long n = 0;
        long tris = 0;
        var sw = new DartStopwatch();
        sw.Start();
        while (_toShow.IsNotEmpty && n < Spend(ShowPerFrame) && ((n == 0) || (tris + (((long, DigChunkMesh))(object)_toShow.First).Item2.TriangleCount <= Spend(ShowTrisPerFrame) && sw.ElapsedMicroseconds < Spend(ShowBudgetUs))))
        {
            var (key, m) = _toShow.RemoveAt(0L);
            var c = _secs[key];
            if ((c is null) || c.Stale || c.Building)
            {
                continue;
            }
            _show(key, c, m);
            tris += m.TriangleCount;
            n++;
        }
    }

    public void _show(long key, Section c, DigChunkMesh m)
    {
        var sw = new DartStopwatch();
        sw.Start();
        _showNow(key, c, m);
        long us = sw.ElapsedMicroseconds;
        ShowUs += us;
        ShowCount++;
        // Para medir: lo de dentro del cuadro y lo de fuera (al llegar del
        // isolate), con sus bytes (`cuevas_v2.md` §12).
        string where = _inFrame ? "aplicar" : "aplicar fuera";
        ApplyLaps[where] = (ApplyLaps.Get(where) ?? 0.0) + ((double)us / 1000);
        ApplyLaps["#mallas"] = (ApplyLaps.Get("#mallas") ?? 0.0) + 1L;
        if (m.IsEmpty)
        {
            ApplyLaps["#vacias"] = (ApplyLaps.Get("#vacias") ?? 0.0) + 1L;
        }
        ApplyLaps["#KB"] = (ApplyLaps.Get("#KB") ?? 0.0) + ((double)(m.Positions.LengthInBytes + m.Normals.LengthInBytes + m.Colors.LengthInBytes + m.Uvs.LengthInBytes + m.Indices.LengthInBytes) / 1024);
    }

    public void _showNow(long key, Section c, DigChunkMesh m)
    {
        if (_trial == "oculto")
        {
            c.Built = true;
            return;
        }
        var material = (Game.Terrain is { } t96_ ? t96_.Material : default(PreprocessedMaterial));
        if (material is null)
        {
            c.Stale = true;
            return;
        }
        bool wasReady = c.Built;
        bool hadNode = c.Node is not null;
        c.Built = true;
        c.Tris = m.TriangleCount;
        c.Links = m.Links;
        _setWater(c, m.Water);
        if (c.Spots.IsNotEmpty || m.Spots.IsNotEmpty)
        {
            _glowDirty = true;
        }
        c.Spots = m.Spots;
        if (c.ByCave && (m.Touches != 0))
        {
            _flood(key, m.Touches);
        }
        // Se rehízo: sale de su lote (vuelve con la malla nueva).
        if (c.InBatch)
        {
            _leaveBatch(key, c);
        }
        c.Natural = c.ByOps && _allNatural(VoxelGrid.ChunkOfSection(key));
        // Todas guardan su malla para su lote: lo picado entra cuando su trozo
        // lleva [quietToBatch] s sin picarse (rendimiento, 2026-12-14: 104
        // mallas sueltas volando bajo, ~25–30 µs por draw y pase en GLES).
        c.Mesh = (!m.IsEmpty) ? (DigChunkMesh)(m) : (DigChunkMesh)(null);
        if (m.IsEmpty)
        {
            if (c.Node is not null)
            {
                _fadeOut(c.Node);
            }
            c.Node = null;
        }
        else
        {
            var node = new Node(name: "trozo-picado", mesh: new Mesh(_pooled(m.Positions, m.Normals, m.Colors, m.Uvs, m.Indices, "picado"), material));
            node.Position = m.Origin;
            node.Layers = RenderLayers.Caves;
            // Sin sombra (`cuevas_v2.md` §13.6): la luz de la roca va horneada.
            node.ShadowCastingMode = ShadowCastingMode.Off;
            // Lo que se rehace (se picó) cambia en el lugar; lo nuevo entra con
            // fundido (`cuevas_v2.md` §5).
            var old = c.Node;
            c.Node = node;
            Root.Add(node);
            // Que el recorte de la cáscara la vea el próximo cuadro.
            _culledCount = -1L;
            double? dug = _dugAt.Get(VoxelGrid.ChunkOfSection(key));
            if (old is not null)
            {
                _detach(old);
            }
            else if (c.ByOps && (dug is not null) && _clock - dug.Value < QuietToBatch)
            {
                // Recién picado: la malla repite el suelo que había y entra ya (el
                // terreno se hunde enseguida, y calada se vería a través).
            }
            else
            {
                _fadeIn(node, material);
            }
            // A su lote cuando termina de entrar (o ya, si no hay fundido).
            if (c.Mesh is not null)
            {
                if (_fadingIn.ContainsKey(node))
                {
                    _fadeKey[node] = key;
                }
                else
                {
                    _joinBatch(key, c);
                }
            }
        }
        if ((!wasReady) && c.ByOps)
        {
            // Lo del jugador, enseguida (el terreno no puede tapar el hoyo); lo
            // de las cuevas, juntado a lo sumo 2 veces por segundo: cada cambio
            // rehace parches del terreno (y su sombra guardada) fuera del tick
            // (rendimiento, 2026-12-14).
            if (c.Natural)
            {
                _sinksDirty = true;
            }
            else
            {
                _sinksDirty = false;
                if (Game.Terrain is { } t97_) t97_.SetSinks(_meshedChunks());
            }
        }
        if ((!m.IsEmpty) || hadNode)
        {
            _groundCache.Clear();
        }
    }

    public void _stepSinks()
    {
        if ((!_sinksDirty) || _clock - _sinksAt < 0.5)
        {
            return;
        }
        if (_trial == "sinhundir")
        {
            return;
        }
        _sinksDirty = false;
        _sinksAt = _clock;
        if (Game.Terrain is { } t98_) t98_.SetSinks(_meshedChunks());
    }

    /// <summary>Cuántas secciones tienen lago (para medir).</summary>
    public long WaterCount
    {
        get => _secs.Values.Where((Section s) => s.Water is not null).Length;
    }

    public void _setWater(Section c, DigWater w)
    {
        var old = c.Water;
        c.Water = null;
        if (old is not null)
        {
            _detach(old);
        }
        if (w is null)
        {
            return;
        }
        var mat = Caverns.Water.Material;
        if (mat is null)
        {
            // Vuelve a mallarse cuando esté el material.
            c.Stale = true;
            return;
        }
        MemLog.Upload("lago", D.DivInt(w.Positions.Length, 3), w.Indices.Length);
        var node = new Node(name: "lago-cueva", mesh: new Mesh(MeshGeometry.FromArrays(positions: w.Positions, normals: w.Normals, colors: w.Colors, texCoords: w.Uvs, indices: D.Wide(w.Indices), retainCpuData: false), mat));
        node.Position = w.Origin;
        node.ShadowCastingMode = ShadowCastingMode.Off;
        Caverns.Water.Lakes.Add(node);
        // Fuera de su propio espejo, como los lagos de arriba.
        node.Layers = RenderLayers.Ocean;
        c.Water = node;
        c.WaterAt = w.Origin + Vector3.Create(w.Positions[0], w.Positions[1], w.Positions[2]);
        _culledCount = -1L;
    }

    /// <summary>Hasta dónde (u) el lago de una cueva refleja.</summary>
    public const double CaveMirrorReach = 45.0;

    /// <summary>El agua de las cuevas (`water.md` §20): la misma de los lagos.</summary>
    public void _stepWater()
    {
        // El espejo, del lago a la vista más cercano y solo hondo en la cueva (los
        // de arriba apagan el suyo ahí: comparten el plano).
        Vector3 at = null;
        _byCaveLake = false;
        if (_field is { V3: null } && _underground(_me))
        {
            foreach (var s in _secs.Values)
            {
                if (s.Water is not null && s.WaterAt.DistanceToSquared(_me) < 40 * 40) { _byCaveLake = true; break; }
            }
        }
        if (Game.DeepCave > 0.5 && global::Worldloom.Features.Graphics.Domain.GraphicsOptions.Current.Mirrors > 0)
        {
            double best = CaveMirrorReach * CaveMirrorReach;
            foreach (var s in _secs.Values)
            {
                if (s.Water is null || !s.Water.Visible) continue;
                double d = s.WaterAt.DistanceToSquared(Game.CameraPosition);
                if (d < best) (best, at) = (d, s.WaterAt);
            }
        }
        Caverns.Water.Reflect(at, Game.CameraPosition);
        Caverns.Water.Step(_clock, Game.CameraPosition, Game.RippleUniforms);
    }

    /// <summary>Cuántos lotes hay y cuántos se ven (para medir).</summary>
    public long BatchCount
    {
        get => _batches.Length;
    }

    public long BatchesShown
    {
        get => _batches.Values.Where((Batch b) => (b.Node is { } t99_ ? ((bool?)t99_.Visible) : default(bool?)) ?? false).Length;
    }

    /// <summary>
    /// El lote de la sección [key]: 4×4 trozos y 2 secciones de alto; las
    /// de picado enterradas van aparte (afuera no se dibujan de lejos).
    /// </summary>
    public (long, long, long, long) _batchOf(long key, Section c)
    {
        long k = VoxelGrid.ChunkOfSection(key);
        // Las de picado al aire (bocas, barrancos), en lotes de 8 × 8 columnas
        // (4 veces menos draws; el render de la boca y el barranco era lo que
        // hacía los cuadros lentos, 2026-12-14); el resto, de 4 × 4. El último
        // número separa los tamaños: par/impar es enterrado o no, +2 grande.
        bool big = c.ByOps && (!_buriedOps(key, c));
        long shift = big ? 3L : 2L;
        return (VoxelGrid.FaceOfChunk(k), D.Shr(VoxelGrid.CiOf(k), shift), D.Shr(VoxelGrid.CjOf(k), shift), (D.Shr(VoxelGrid.SectionIndex(key), 1)) * 4 + (_buriedOps(key, c) ? 1L : 0L) + (big ? 2L : 0L));
    }

    /// <summary>
    /// Si la sección de picado [key] está entera bajo el suelo natural de todo su trozo (por
    /// más de [buriedDepth]): de afuera solo se ve por una boca, de cerca.
    /// </summary>
    public bool _buriedOps(long key, Section c)
    {
        if (!c.ByOps)
        {
            return false;
        }
        return (c.Buried ??= ((System.Func<bool>)(() =>
        {
            var ctr = (c.Center ??= _sectionCenter(key));
            double top = ctr.Length + ((VoxelGrid.SectionLayers * VoxelGrid.Layer) / 2L);
            double under = top + BuriedDepth;
            if (under >= _baseAtDir(ctr.Normalized())) return false;
            // En una pared, el centro del trozo está bajo la montaña y la cara, al aire:
            // cuenta el suelo más bajo del trozo (`worldgen.md` §23).
            long k = VoxelGrid.ChunkOfSection(key);
            return under < (_groundOf(k) ?? DigChunkMesherLib.GroundRangeOf(_b, k)).Low;
        }))());
    }

    /// <summary>Si la sección [key] es de un trozo recién picado o de su vecino.</summary>
    public bool _justDug(long key, Section c)
    {
        if ((!c.ByOps) || _dugNear.IsEmpty)
        {
            return false;
        }
        double? at = _dugNear.Get(VoxelGrid.ChunkOfSection(key));
        return (at is not null) && _clock - at.Value < QuietToBatch;
    }

    /// <summary>
    /// Las secciones pendientes de lo recién picado, todas juntas en un solo
    /// trabajo (`picar.md` §5.2): de a 2, un trozo mostraba el hoyo antes que
    /// su vecino y por la costura se veía a través. Vacía si no hay; null si
    /// falta esperar (una se está mallando o un trozo no sabe su rango).
    /// </summary>
    public DartList<DartMapEntry<long, Section>> _dugJob()
    {
        if (_dugNear.IsEmpty)
        {
            return new DartList<DartMapEntry<long, Section>>();
        }
        _dugNear.RemoveWhere((long _1, double at) => _clock - at >= QuietToBatch);
        DartList<DartMapEntry<long, Section>> @out = new DartList<DartMapEntry<long, Section>>();
        foreach (long k in _dugNear.Keys)
        {
            var c = _chunks[k];
            if (c is null)
            {
                continue;
            }
            if (c.Dirty)
            {
                return null;
            }
            foreach (long key in c.Secs)
            {
                var sec = _secs[key];
                if (sec is null)
                {
                    continue;
                }
                if (sec.Building)
                {
                    return null;
                }
                if (sec.Stale)
                {
                    @out.Add(new DartMapEntry<long, Section>(key, sec));
                }
            }
        }
        return @out;
    }

    public void _joinBatch(long key, Section c)
    {
        if (c.InBatch || (c.Mesh is null) || (c.Node is null))
        {
            return;
        }
        if (c.ByOps && (!c.Natural))
        {
            double? at = _dugAt.Get(VoxelGrid.ChunkOfSection(key));
            if ((at is not null) && _clock - at.Value < QuietToBatch)
            {
                _waitBatch.Add(key);
                return;
            }
        }
        _waitBatch.Remove(key);
        (long, long, long, long) bk = _batchOf(key, c);
        c.BatchKey = bk;
        _ = (_batches[bk] ??= new Batch()).Members.Add(key);
        c.InBatch = true;
        _dirtyBatches.Add(bk);
        _settleBatch(bk);
    }

    public void _settleBatch((long, long, long, long) bk)
    {
        double at = _clock + BatchSettle;
        double? q = _batchQuietAt.Get(bk);
        if ((q is null) || q.Value < at)
        {
            _batchQuietAt[bk] = at;
        }
    }

    public void _leaveBatch(long key, Section c)
    {
        c.InBatch = false;
        // La de cuando entró (byOps puede haber cambiado desde entonces).
        (long, long, long, long) bk = c.BatchKey ?? _batchOf(key, c);
        c.BatchKey = null;
        var b = _batches[bk];
        if (b is null)
        {
            return;
        }
        b.Members.Remove(key);
        _dirtyBatches.Add(bk);
        double? at = _dugAt.Get(VoxelGrid.ChunkOfSection(key));
        if ((at is not null) && _clock - at.Value < QuietToBatch)
        {
            _urgentBatches.Add(bk);
        }
    }

    /// <summary>
    /// Los lotes de las secciones de cueva que esperan malla (por mallar o
    /// mallándose).
    /// </summary>
    public DartSet<(long, long, long, long)> _pendingBatches()
    {
        var @out = new DartSet<(long, long, long, long)>();
        foreach (var e in _secs.Entries)
        {
            var c = ((Section)(object)e.Value);
            if ((!(c.Stale || c.Building)) || (!(c.ByCave || c.ByOps)))
            {
                continue;
            }
            @out.Add(c.BatchKey ?? _batchOf(D.L(e.Key), c));
        }
        return @out;
    }

    /// <summary>
    /// Rehace hasta [batchesPerFrame] lotes cambiados: una malla con las de
    /// sus secciones; los nodos sueltos de ellas salen de la escena.
    /// </summary>
    public void _stepBatches()
    {
        // Una vez por segundo, lo picado que ya se aquietó entra a su lote.
        if (_waitBatch.IsNotEmpty && _clock - _waitBatchAt > 1L)
        {
            _waitBatchAt = _clock;
            foreach (long key in _waitBatch.ToList())
            {
                var c = _secs[key];
                if ((c is null) || (c.Node is null) || _fadingIn.ContainsKey(c.Node))
                {
                    if ((c is null) || (c.Node is null))
                    {
                        _waitBatch.Remove(key);
                    }
                    continue;
                }
                _joinBatch(key, c);
            }
        }
        if (_dirtyBatches.IsEmpty)
        {
            return;
        }
        var material = (Game.Terrain is { } t100_ ? t100_.Material : default(PreprocessedMaterial));
        if (material is null)
        {
            return;
        }
        long n = 0;
        var sw = new DartStopwatch();
        sw.Start();
        // Donde se acaba de picar, el lote viejo taparía el hoyo nuevo: se
        // deshace al momento (sale su nodo y vuelven los sueltos de sus
        // secciones, que ya están en la GPU) y se rehace cuando ahí se deja de
        // picar ([quietToBatch]). Antes se re-fundía en el hilo del juego, sin
        // presupuesto, a cada golpe (`rendimiento.md` §7.2).
        foreach ((long, long, long, long) bk in _urgentBatches)
        {
            _batchQuietAt[bk] = _clock + QuietToBatch;
            var b = _batches[bk];
            var old = (b is { } t101_ ? t101_.Node : default(Node));
            if ((b is null) || (old is null))
            {
                continue;
            }
            b.Node = null;
            _detach(old);
            LotesDeshechos++;
            foreach (long key in b.Members)
            {
                var sn = (_secs[key] is { } t102_ ? t102_.Node : default(Node));
                if ((sn is not null) && (sn.Parent is null))
                {
                    Root.Add(sn);
                }
            }
            _culledCount = -1L;
        }
        _urgentBatches.Clear();
        // Los lotes con secciones por mallar o mallándose (una vez por
        // llamada, solo si hace falta).
        DartSet<(long, long, long, long)> pending = default;
        // Recorre todas las secciones: no en cada cuadro.
        bool look = _clock - _pendingAt >= 0.15;
        if (look)
        {
            _pendingAt = _clock;
        }
        foreach ((long, long, long, long) bk in _dirtyBatches.ToList())
        {
            double? quiet = _batchQuietAt.Get(bk);
            if (quiet is not null)
            {
                if (_clock < quiet.Value)
                {
                    // Volando, las secciones entran de a una y la espera de
                    // [batchSettle] se renovaba sin fin: ningún lote se armaba y
                    // se dibujaban 50–90 sueltas. Si ya no le falta ninguna, se
                    // arma ahora (la de 4 s del picado del jugador, no).
                    if ((!look) || quiet.Value - _clock > BatchSettle)
                    {
                        continue;
                    }
                    pending ??= _pendingBatches();
                    if (pending.Contains(bk))
                    {
                        continue;
                    }
                }
                _batchQuietAt.RemoveOrNull(bk);
            }
            // A lo sumo [batchesPerFrame], y el segundo solo si el primero costó
            // menos de 1,5 ms (los picos del cuadro venían de las mallas).
            if (n >= BatchesPerFrame || (n > 0 && sw.ElapsedMicroseconds > 1500))
            {
                break;
            }
            _dirtyBatches.Remove(bk);
            n++;
            var b = _batches[bk];
            if (b is null)
            {
                continue;
            }
            DartList<DigChunkMesh> parts = new DartList<DigChunkMesh>();
            DartList<long> keep = new DartList<long>();
            foreach (long key in b.Members)
            {
                var c = _secs[key];
                var m2 = (c is { } t103_ ? t103_.Mesh : default(DigChunkMesh));
                if ((c is null) || (m2 is null) || (!c.InBatch))
                {
                    continue;
                }
                parts.Add(m2);
                keep.Add(key);
            }
            var o104_ = b.Members;
            o104_.Clear();
            o104_.AddAll(keep);
            var old = b.Node;
            if (parts.IsEmpty)
            {
                if (old is not null)
                {
                    _detach(old);
                }
                _batches.Remove(bk);
                continue;
            }
            var m = DigChunkMesherLib.MergeDigMeshes(0L, parts);
            bool withOps = keep.Any((long k) => _secs[k].ByOps);
            b.OpsShadow = withOps;
            b.Buried = D.IsOdd(bk.Item4);
            var node = new Node(name: "lote-cueva", mesh: new Mesh(_pooled(m.Positions, m.Normals, m.Colors, m.Uvs, m.Indices, "lote"), material));
            node.Position = m.Origin;
            // Fuera del reflejo del agua de arriba (un pase menos por lote).
            node.Layers = RenderLayers.Caves;
            // El lote no se mueve ni cambia: su sombra va al caché del motor
            // (rehacerlo crea otro nodo). Dinámica, cada lote se dibujaba en
            // cada cascada cada cuadro: volando sobre lo picado el pase de
            // sombra iba de ~30 a 170–240 draws y la GPU saltaba 1 de cada 2
            // cuadros (Criaturas, 2026-12-14).
            node.ShadowStatic = true;
            // Sin sombra (`cuevas_v2.md` §13.6): adentro la luz va horneada y
            // el sol no entra; afuera, la boca y el barranco llevan la luz de
            // cielo horneada (lo hondo, más oscuro).
            node.ShadowCastingMode = ShadowCastingMode.Off;
            Root.Add(node);
            if (old is not null)
            {
                _detach(old);
            }
            b.Node = node;
            // Centro y alcance para el cono.
            var center = new Vector3(default(Vector3.CtorZero));
            foreach (long key in keep)
            {
                center.Add((_secs[key].Center ??= _sectionCenter(key)));
            }
            center.Scale((double)1 / keep.Length);
            double reach = 0.0;
            foreach (long key in keep)
            {
                reach = System.Math.Max(reach, _secs[key].Center.DistanceTo(center));
            }
            b.Center = center;
            b.Reach = reach + 5.2;
            // Los sueltos, fuera (el lote ya los dibuja).
            foreach (long key in keep)
            {
                var sn = _secs[key].Node;
                if ((sn is not null) && (sn.Parent is not null))
                {
                    Root.Remove(sn);
                }
            }
            _culledCount = -1L;
        }
    }

    public void _fadeIn(Node node, Material shared)
    {
        if (_fadeMats.IsEmpty)
        {
            _loadFadeMats();
            return;
        }
        _fadingIn[node] = 0.0;
        node.Mesh = new Mesh(((MeshPrimitive)(object)node.Mesh.Primitives.First).Geometry, ((PreprocessedMaterial)(object)_fadeMats.First));
    }

    public void _fadeOut(Node node)
    {
        if (_fadeMats.IsEmpty || (node.Mesh is null))
        {
            _detach(node);
            return;
        }
        _fadingIn.RemoveOrNull(node);
        _fadingOut[node] = 0.0;
    }

    public async Task _loadFadeMats()
    {
        if (_fadeLoading)
        {
            return;
        }
        _fadeLoading = true;
        DartList<PreprocessedMaterial> @out = new DartList<PreprocessedMaterial>();
        for (long k = 1; k < 8; k++)
        {
            var m = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/terrain.fmat");
            @out.Add(m);
        }
        _fadeMats.AddAll(@out);
    }

    /// <summary>
    /// Avanza los fundidos y copia el estado del material del terreno a los
    /// de cobertura (cada cuadro, solo si alguno se usa).
    /// </summary>
    public void _stepFades(double dt)
    {
        if (_fadingIn.IsEmpty && _fadingOut.IsEmpty)
        {
            return;
        }
        var shared = (Game.Terrain is { } t105_ ? t105_.Material : default(PreprocessedMaterial));
        if ((shared is null) || _fadeMats.IsEmpty)
        {
            return;
        }
        for (long k = 0; k < _fadeMats.Length; k++)
        {
            var o106_ = _fadeMats[k].Parameters;
            o106_.CopyStateFrom(shared.Parameters);
            o106_.SetFloat("fade_cover", (double)(k + 1) / 8);
        }
        PreprocessedMaterial at(double t)
        {
            long k = D.Floor((t * 8L)) - 1;
            if (k >= _fadeMats.Length)
            {
                return null;
            }
            return _fadeMats[D.Clamp(k, 0L, _fadeMats.Length - 1)];
        }
        foreach (var e in _fadingIn.Entries.ToList())
        {
            var node = ((Node)(object)e.Key);
            double t = D.R(e.Value) + (dt / FadeTime);
            var geo = (node.Mesh is { } t107_ ? ((MeshPrimitive)(object)t107_.Primitives.First).Geometry : default(Geometry));
            if ((geo is null) || (node.Parent is null))
            {
                _fadingIn.RemoveOrNull(node);
                // La reemplazó otra malla, que entró entera: ya tapa.
                _sinksDirty = true;
                continue;
            }
            PreprocessedMaterial m = (t >= 1L) ? (PreprocessedMaterial)(null) : (PreprocessedMaterial)(at(t));
            if (m is null)
            {
                node.Mesh = new Mesh(geo, shared);
                _fadingIn.RemoveOrNull(node);
                _fadeStage.RemoveOrNull(node);
                long? key = _fadeKey.RemoveOrNull(node);
                Section sec = (key is null) ? (Section)(null) : (Section)(_secs[key.Value]);
                if ((sec is not null) && D.Identical(sec.Node, node))
                {
                    _joinBatch(key.Value, sec);
                    // Ya tapa: el terreno puede hundirse.
                    if (sec.ByOps)
                    {
                        _sinksDirty = true;
                    }
                }
            }
            else
            {
                // Cambiar la malla solo al pasar de escalón (8 en 0,5 s).
                if (_fadeStage.Get(node) != D.Hash(m))
                {
                    _fadeStage[node] = D.Hash(m);
                    node.Mesh = new Mesh(geo, m);
                }
                _fadingIn[node] = t;
            }
        }
        foreach (var e in _fadingOut.Entries.ToList())
        {
            var node = ((Node)(object)e.Key);
            double t = D.R(e.Value) + (dt / FadeTime);
            var geo = (node.Mesh is { } t108_ ? ((MeshPrimitive)(object)t108_.Primitives.First).Geometry : default(Geometry));
            if ((geo is null) || t >= 1L)
            {
                _detach(node);
                _fadingOut.RemoveOrNull(node);
                _fadeStage.RemoveOrNull(node);
                continue;
            }
            var m = at(1L - t) ?? ((PreprocessedMaterial)(object)_fadeMats.First);
            if (_fadeStage.Get(node) != D.Hash(m))
            {
                _fadeStage[node] = D.Hash(m);
                node.Mesh = new Mesh(geo, m);
            }
            _fadingOut[node] = t;
        }
    }

    /// <summary>
    /// Saca [n] de la escena si sigue colgado de [root] (un nodo que se
    /// iba desvaneciendo y además se reemplazó se sacaba dos veces: «Child
    /// is not attached to this node» en `_stepFades`).
    /// Saca [n] para siempre: su buffer vuelve al pool
    /// ([PooledGeometry.release]). Nunca se usa para sacarlo por un rato.
    /// </summary>
    public void _detach(Node n)
    {
        n.Parent?.Remove(n);
        PooledGeometry.ReleaseOf(n);
    }

    /// <summary>
    /// La malla de lo que se rehace seguido, en un buffer del pool
    /// (`rendimiento.md` §7.2); con `ALAS_SIN_POOL=1`, como antes.
    /// </summary>
    public static Geometry _pooled(float[] positions, float[] normals, float[] colors, float[] uvs, uint[] indices, string site)
    {
        if (PooledGeometry.Enabled)
        {
            return PooledGeometry.Build(positions: positions, normals: normals, colors: colors, uvs: uvs, indices: D.Wide(indices), site: site);
        }
        MemLog.Upload(site, D.DivInt(positions.Length, 3), indices.Length);
        return MeshGeometry.FromArrays(positions: positions, normals: normals, colors: colors, texCoords: uvs, indices: D.Wide(indices), retainCpuData: false);
    }

    /// <summary>La dirección del centro del trozo [k] (unitaria, sin el suelo).</summary>
    public Vector3 _chunkDir(long k)
    {
        long face = VoxelGrid.FaceOfChunk(k);
        const double w = 0.000244140625;
        return VoxelGrid.Direction(face, (-1L) + (VoxelGrid.CiOf(k) + 0.5) * w, (-1L) + (VoxelGrid.CjOf(k) + 0.5) * w);
    }

    public Vector3 _chunkCenter(long k)
    {
        long face = VoxelGrid.FaceOfChunk(k);
        const double w = 0.000244140625;
        var d = VoxelGrid.Direction(face, (-1L) + (VoxelGrid.CiOf(k) + 0.5) * w, (-1L) + (VoxelGrid.CjOf(k) + 0.5) * w);
        // Sobre el suelo (no al radio del planeta: hay lomas de decenas de u).
        (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
        return d * _b.RadiusAt(f.Face, f.U, f.V);
    }

    /// <summary>Sin hierba en lo picado, aplanado o sumado (`picar.md` §1).</summary>
    public bool _grassHidden(Vector3 center)
    {
        return ((_ops is { } t109_ ? t109_.BareAt(center, except: _inShader) : default(bool?)) ?? false) || _caveCutsGrass(center);
    }

    public void _grassAround(DigOp o)
    {
        _grassNear.Add(Vector4.Create(o.X, o.Y, o.Z, o.Radius + DigOps.BareMargin + 2.5));
    }

    public bool _caveCutsGrass(Vector3 center)
    {
        double len = center.Length;
        if (len < 1L)
        {
            return false;
        }
        var up = center / len;
        (long Face, double U, double V) f = VoxelGrid.FaceUv(up);
        long k = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
        // Las de cada trozo, una vez (se vacía al cambiar lo picado o las del
        // shader): armarla por tesela era la mitad del costo.
        // De las cuevas, solo las que abren el suelo ([DigOps.isOpen]): las
        // enterradas no cortan pasto y eran cientos por trozo.
        // Las entradas ([DigOpKind.window]) van siempre, también las que
        // recorta el shader: no cambian la densidad, solo avisan que ahí el
        // hueco lo abre el ruido de [CaveField] (`cuevas_v2.md` §13.7). Antes
        // el pasto miraba solo las operaciones y quedaba tendido sobre el pozo
        // de una entrada (pasto flotando, 2026-12-16).
        var o = Ops;
        var cut = (_grassCuts[k] ??= D.Build(new DartList<DigOp>(), l110_ =>
        {
            foreach (var op in _opsOf(k))
            {
                if ((op.Kind == DigOpKind.Window) || ((!_inShader.Contains(op)) && ((!o.IsNatural(op)) || o.IsOpen(op))))
                {
                    l110_.Add(op);
                }
            }
        }));
        if (cut.IsEmpty)
        {
            return false;
        }
        CaveField caves = cut.Any((DigOp op) => op.Kind == DigOpKind.Window) ? (CaveField)(_field) : (CaveField)(null);
        var (e1, e2) = CavernDecor.Axes(up);
        foreach (var it111_ in DartList<(double, double)>.Unmodifiable(new (double, double)[]
        {
            (0.0, 0.0),
            (2.5, 0.0),
            (-2.5, 0.0),
            (0.0, 2.5),
            (0.0, -2.5),
        }))
        {
            double a = it111_.Item1;
            double b = it111_.Item2;
            var d = ((up * len) + (e1 * a) + (e2 * b)).Normalized();
            double g = _baseAtDir(d);
            var p = d * (g - 0.4);
            if (DigOps.DensityWith(g, p.X, p.Y, p.Z, cut, caves: caves) < 0L)
            {
                return true;
            }
        }
        return false;
    }

    public void _updateHoles()
    {
        var g = Game.GrassTiles;
        if (g is null)
        {
            return;
        }
        var o = Ops;
        if (_clock - _holesAt < 0.25 && (_holesVersion == o.Version))
        {
            return;
        }
        _holesAt = _clock;
        _holesVersion = o.Version;
        var near = o.Nearest(_me);
        (Vector4 Bound, DartList<Vector4> Holes) h = DigOps.ShaderHoles(near);
        g.Bare = h.Holes;
        g.BareBound = h.Bound;
        var set = near.ToSet();
        if ((set.Length != _inShader.Length) || (!set.ContainsAll(_inShader)))
        {
            foreach (var o2 in set.Difference(_inShader))
            {
                _grassAround(o2);
            }
            foreach (var o2 in _inShader.Difference(set))
            {
                _grassAround(o2);
            }
            _inShader = set;
        }
    }

    public double? _ground(Vector3 d)
    {
        var o = _ops;
        if ((o is null) || ((!_v3) && (o.IsEmpty || _chunks.IsEmpty)))
        {
            return null;
        }
        double r0 = _radius;
        var me = _me;
        double meLen = me.Length;
        var r112_ = DigOps.OffAxis(me.X, me.Y, me.Z, d);
        double mAlong = r112_.Along;
        double mLat2 = r112_.Lat2;
        double feet = meLen - TravelerBody.FeetBelowCenter;
        bool nearMe = mLat2 < 1.0 && mAlong > 0L;
        // Bajo tierra (en un túnel), al lado del viajero nunca vale el suelo
        // de afuera: sería subirlo de golpe a la superficie (pedido del
        // dueño, 2026-12-13: «al pegarme al borde del túnel me teletransporta
        // arriba»). Donde no hay picado, o el trozo aún no tiene malla, es
        // roca: el suelo se queda a la altura de los pies y la pared
        // ([_push]) no deja pasar.
        bool buriedHere = nearMe && (_underground(me) || _byCrag(me));
        // Rápido: alguna operación cerca de esta dirección (o el viajero en la
        // capa de las cuevas de ruido, `cuevas_v2.md` §3). Solo las del trozo
        // de [d] (en caché): recorrer todas las cercanas por cada consulta
        // era 4–5 % del hilo volando (rendimiento, 2026-12-14).
        bool near = nearMe && _inCaveLayer(me);
        (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
        long chunk = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
        var cells = _digCells(chunk);
        var list = cells.All;
        if ((!near) && list.IsEmpty)
        {
            return buriedHere ? (double?)(feet) : (double?)(null);
        }
        foreach (var op in near ? new DartList<DigOp>() : list)
        {
            var r113_ = DigOps.OffAxis(op.X, op.Y, op.Z, d);
            double along = r113_.Along;
            double lat2 = r113_.Lat2;
            if (along <= 0L)
            {
                continue;
            }
            double reach = op.Radius + 0.05;
            if (lat2 < reach * reach)
            {
                near = true;
                break;
            }
        }
        if (!near)
        {
            return buriedHere ? (double?)(feet) : (double?)(null);
        }
        long secFeet = VoxelGrid.SectionKey(chunk, VoxelGrid.SectionOfLayer(D.Floor(((System.Math.Min(feet, _b.RadiusAt(f.Face, f.U, f.V)) - _radius) / VoxelGrid.Layer))));
        if ((!_v3) && (!((_secs[secFeet] is { } t114_ ? ((bool?)t114_.Built) : default(bool?)) ?? false)))
        {
            return buriedHere ? (double?)(feet) : (double?)(null);
        }
        // Cerca del viajero: el suelo bajo sus pies (túneles); lejos, el de
        // más arriba.
        double @base = _b.RadiusAt(f.Face, f.U, f.V);
        double from = nearMe ? feet + 0.35 : @base + 3.6;
        (long, long, long, long) key = (D.Round(((d.X * r0) / 0.01)), D.Round(((d.Y * r0) / 0.01)), D.Round(((d.Z * r0) / 0.01)), D.Round((from / 0.05)));
        if (_groundCache.ContainsKey(key))
        {
            return _groundCache[key];
        }
        if (_groundCache.Length > 4096)
        {
            _groundCache.Clear();
        }
        double dens(double r)
        {
            return _densityIn(cells, @base, d, r);
        }
        double floor = @base - MaxDepth - 0.6;
        double? @out = buriedHere ? DigOps.TunnelGround(dens, feet, floor, inRock: _densityAt(me) > 0L) : DigOps.SurfaceBelow(dens, from, floor);
        _groundCache[key] = @out;
        return @out;
    }

    /// <summary>
    /// El suelo de un animal con los pies a [feet]: el de su propia sección,
    /// no el de la del viajero ([_ground] mira a `_me`). null: el natural;
    /// NaN: su sección no tiene malla aún (el animal da la vuelta).
    /// </summary>
    public double? _groundFor(Vector3 d, double feet)
    {
        var o = _ops;
        if ((o is null) || ((!_v3) && (o.IsEmpty || _chunks.IsEmpty)))
        {
            return null;
        }
        (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
        long chunk = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
        var cells = _digCells(chunk);
        var list = cells.All;
        double @base = _b.RadiusAt(f.Face, f.U, f.V);
        // Con los pies en la capa de las cuevas de ruido, el suelo es el de la
        // cueva aunque el trozo no tenga operaciones (como [_ground] con el
        // viajero). Antes devolvía el natural: la criatura que caía a una
        // cueva se iba a la superficie, 14 u arriba (2026-12-16).
        bool inCave = (_field is { } t115_ ? t115_.InCaveLayer(@base - feet) : default(bool?)) ?? CaveField.InLayer(@base - feet);
        if (list.IsEmpty && (!inCave))
        {
            return null;
        }
        double r0 = _radius;
        if (!inCave)
        {
            if (Ops.Version != _digNearVersion)
            {
                _digNearVersion = Ops.Version;
                _digNearCell.Clear();
            }
            (long, long, long) cell = (D.Floor(((d.X * r0) / 0.5)), D.Floor(((d.Y * r0) / 0.5)), D.Floor(((d.Z * r0) / 0.5)));
            bool near = _digNearCell.PutIfAbsent(cell, () => list.Any((DigOp op) =>
            {
                var r116_ = DigOps.OffAxis(op.X, op.Y, op.Z, d);
                double along = r116_.Along;
                double lat2 = r116_.Lat2;
                // Con margen: la celda mide hasta 0,87 u de punta a punta.
                double reach = op.Radius + 0.05 + 0.9;
                return along > 0L && lat2 < reach * reach;
            }));
            if (!near)
            {
                return null;
            }
        }
        long sec = VoxelGrid.SectionKey(chunk, VoxelGrid.SectionOfLayer(D.Floor(((System.Math.Min(feet, @base) - _radius) / VoxelGrid.Layer))));
        // En v3 la física lee el campo, que siempre tiene dato (§7).
        if ((!_v3) && (!((_secs[sec] is { } t117_ ? ((bool?)t117_.Built) : default(bool?)) ?? false)))
        {
            return DartDouble.Nan;
        }
        // Lo mismo que [_ground] al lado del viajero sin enterrar: la misma
        // clave de caché vale para los dos.
        double from = feet + 0.35;
        // Las criaturas, con la rejilla (también las de arriba junto a un hoyo o una boca,
        // `rendimiento.md` §12.4); al lado del viajero, lo exacto.
        if ((d * feet).DistanceToSquared(_me) > MemoFrom * MemoFrom)
        {
            return _memo.Below(d, from, @base - MaxDepth - 0.6, Ops.Version, _densityAtFn ??= _densityAt);
        }
        (long, long, long, long) key = (D.Round(((d.X * r0) / 0.01)), D.Round(((d.Y * r0) / 0.01)), D.Round(((d.Z * r0) / 0.01)), D.Round((from / 0.05)));
        if (_groundCache.ContainsKey(key))
        {
            return _groundCache[key];
        }
        if (_groundCache.Length > 4096)
        {
            _groundCache.Clear();
        }
        double dens(double r)
        {
            return _densityIn(cells, @base, d, r);
        }
        double? @out = DigOps.SurfaceBelow(dens, from, @base - MaxDepth - 0.6);
        _groundCache[key] = @out;
        return @out;
    }

    /// <summary>
    /// Si [p] está bajo tierra: más de 0,3 u bajo el suelo natural.
    /// Si el viajero va por debajo del lecho del lago que hay en [d]
    /// (`water.md` §22). Solo cerca de él: lejos, el lago es un lago.
    /// </summary>
    public bool _underBed(Vector3 d)
    {
        var me = _me;
        var r118_ = DigOps.OffAxis(me.X, me.Y, me.Z, d);
        double along = r118_.Along;
        double lat2 = r118_.Lat2;
        if (along <= 0L || lat2 > UnderBedReach * UnderBedReach)
        {
            return false;
        }
        return me.Length < _baseAtDir(d) - (LakeRoof / 2L);
    }

    /// <summary>Hay un lago de cueva cerca del viajero, que va bajo tierra (se mira una vez por cuadro).</summary>
    bool _byCaveLake;

    /// <summary>
    /// El lago de cueva en [d] (`water.md` §20): nivel y lecho. Solo a menos de
    /// [CaveLakeReach] u del viajero y con él en esa cueva, no en la superficie
    /// ni en un túnel de más abajo.
    /// </summary>
    public (double Level, double Bed)? _caveLake(Vector3 d)
    {
        if (!_byCaveLake) return null;
        var me = _me;
        var off = DigOps.OffAxis(me.X, me.Y, me.Z, d);
        if (off.Along <= 0 || off.Lat2 > CaveLakeReach * CaveLakeReach) return null;
        double level = _field.WaterLevel(d.X * _radius, d.Y * _radius, d.Z * _radius), bed = _field.LastBed;
        if (!(level > bed) || me.Length < bed - 1 || me.Length > level + 25) return null;
        return (level, bed);
    }

    public const double CaveLakeReach = 10.0;

    /// <summary>
    /// Por qué no se puede tocar [p], o null. Bajo un lago se pica como en
    /// cualquier cueva hasta [lakeRoof] del lecho; bajo el mar y los ríos,
    /// nada (su superficie se dibuja también bajo tierra, `water.md` §16).
    /// </summary>
    public string _wetWhy(Vector3 p, double radius = 0.0)
    {
        double len = p.Length;
        var d = p / len;
        // El lago de una cueva, igual que el de arriba.
        if (_field is { V3: null } cf && cf.WaterLevel(p.X, p.Y, p.Z) is var level && level > cf.LastBed && len < level + 0.3 && len > cf.LastBed - 1 - radius)
        {
            return "Aquí hay agua";
        }
        (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
        (Biome Biome, LinearColor Color, double Radius, bool Wet) g = _b.At(f.Face, f.U, f.V);
        if (!g.Wet)
        {
            return null;
        }
        double deep = g.Radius - len;
        if (g.Radius <= _radius + LakeRoof || deep < 1L)
        {
            return "Aquí hay agua";
        }
        return (deep - radius < LakeRoof) ? (string)("No puedes picar debajo de un lago") : (string)(null);
    }

    /// <summary>Junto al peñasco de una boca: ahí hay pared y techo sobre el suelo (`cuevas_v2.md` §15.11).</summary>
    bool _byCrag(Vector3 p)
    {
        if (_field is not { Crags: true } f || p.Length > _baseAtDir(p.Normalized()) + 4) return false;
        foreach (var g in f.GrottosAt(p.X, p.Y, p.Z)) if (g.ByCrag(p)) return true;
        return false;
    }

    public bool _underground(Vector3 p)
    {
        double len = p.Length;
        return len - TravelerBody.FeetBelowCenter < _baseAtDir(p / len) - 0.3;
    }

    /// <summary>A esta distancia del viajero (u) la roca sale de la rejilla.</summary>
    const double MemoFrom = 0.9;
    readonly RockMemo _memo = new();
    System.Func<Vector3, double> _densityAtFn;
    double _rock(Vector3 p) => _memo.At(p, Ops.Version, _densityAt);

    /// <summary>La densidad picada en [p] (&gt; 0 sólido).</summary>
    public double _densityAt(Vector3 p)
    {
        double len = p.Length;
        (long Face, double U, double V) f = VoxelGrid.FaceUv(p / len);
        double @base = _b.RadiusAt(f.Face, f.U, f.V);
        var list = _digCells(VoxelGrid.ChunkAtUv(f.Face, f.U, f.V)).At(p.X, p.Y, p.Z);
        return DigOps.DensityWith(@base, p.X, p.Y, p.Z, list, caves: _field);
    }

    /// <summary>
    /// Las paredes de un túnel (`picar.md` §6, [DigOps.wallPush]); solo
    /// bajo tierra (en lo picado a cielo abierto manda el suelo, como
    /// antes).
    /// </summary>
    public Vector3 _push(Vector3 center, double radius)
    {
        var o = _ops;
        if ((o is null) || ((!_v3) && (o.IsEmpty || _chunks.IsEmpty)))
        {
            return null;
        }
        bool crag = _byCrag(center);
        if (!crag && !_underground(center))
        {
            return null;
        }
        bool near = crag || _inCaveLayer(center);
        foreach (var op in near ? new DartList<DigOp>() : _desiredOps())
        {
            double reach = op.Radius + radius + 1L;
            double dx = op.X - center.X;
            double dy = op.Y - center.Y;
            double dz = op.Z - center.Z;
            if (dx * dx + dy * dy + dz * dz < reach * reach)
            {
                near = true;
                break;
            }
        }
        if (!near)
        {
            return null;
        }
        return DigOps.WallPush(center.DistanceToSquared(_me) > MemoFrom * MemoFrom && _inCaveLayer(center) ? _rock : _densityAt, center, radius);
    }

    /// <summary>Las operaciones a menos de 150 u del viajero (se rehace cada 0,5 s).</summary>
    public DartList<DigOp> _desiredOps()
    {
        if (_clock - _nearOpsAt > 0.5 || (_nearOpsVersion != Ops.Version))
        {
            _nearOpsAt = _clock;
            _nearOpsVersion = Ops.Version;
            var me = _me;
            _nearOps = D.Build(new DartList<DigOp>(), l119_ =>
            {
                foreach (var op in Ops.All)
                {
                    if (op.Center.DistanceTo(me) < _rangeOf(op) + 60L)
                    {
                        l119_.Add(op);
                    }
                }
            });
        }
        return _nearOps;
    }

    public void _stepGhost()
    {
        var hand = Camp.Inventory.Slots[D.L(Camp.Selected.Value)];
        DigMaterial m = (hand is null) ? (DigMaterial)(null) : (DigMaterial)(DigItems.Blocks[hand.Id]);
        if ((m is null) || (!Camp.FreeOnFoot))
        {
            _ghost.Visible = false;
            return;
        }
        if (_clock - _ghostAt < ((double)1L / 15L))
        {
            return;
        }
        // 15 Hz basta
        _ghostAt = _clock;
        var look = _look();
        (Vector3 Point, bool Wet)? hit = (look is null) ? ((Vector3 Point, bool Wet)?)(null) : ((Vector3 Point, bool Wet)?)(_aim(look));
        if ((hit is null) || hit.Value.Wet)
        {
            _ghost.Visible = false;
            return;
        }
        (long Face, double U, double V) f = VoxelGrid.FaceUv(hit.Value.Point.Normalized());
        (double, double, double) rgb = DigRules.Color(m, _b.At(f.Face, f.U, f.V).Color);
        _ghostMat.BaseColorFactor = Vector4.Create(rgb.Item1, rgb.Item2, rgb.Item3, 0.32);
        var o120_ = _ghost;
        o120_.Position = hit.Value.Point - (look * 0.05);
        o120_.Scale = Vector3.All(DigOps.PickRadius * 0.85);
        o120_.Visible = true;
    }

    public static MeshGeometry _geo(MeshArrays m)
    {
        MemLog.Upload("cueva-arrays", D.DivInt(m.Positions.Length, 3), m.Indices.Length);
        return _geoOf(m);
    }

    public static MeshGeometry _geoOf(MeshArrays m)
    {
        return MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), bounds: m.Bounds, retainCpuData: false);
    }
}

/// <summary>
/// Matas y piedras chicas sobre lo picado no se dibujan (`picar.md` §1):
/// su base a menos de R + 0,1 u de una operación.
/// </summary>
public partial class GroundCut : SceneryGroundCut
{
    public readonly DigController Dig;

    public GroundCut(DigController dig)
    {
        this.Dig = dig;
    }

    public long Revision
    {
        get => (Dig._ops is { } t121_ ? ((long?)t121_.Version) : default(long?)) ?? 0;
    }

    public bool Hides(double x, double y, double z)
    {
        return (Dig._ops is { } t122_ ? t122_.BareAt(Vector3.Create(x, y, z), margin: 0.1) : default(bool?)) ?? false;
    }
}

public partial class Chunk
{
    /// <summary>Sus secciones (`cuevas_v2.md` §5).</summary>
    public DartSet<long> Secs = new DartSet<long>();
    /// <summary>Su rango cambió (se picó): rehacer [secs] y marcarlas.</summary>
    public bool Dirty = true;
    /// <summary>Cuántas veces se marcó alguno: si no cambió, no hay que buscarlos.</summary>
    public static long Marks;
    public Chunk() => Marks++;
    public long Sides = -1;
    /// <summary>Huella de sus operaciones la última vez ([_refreshChunk]).</summary>
    public long? Sig;
    /// <summary>Su centro sobre el suelo (no cambia; se calcula una vez).</summary>
    public Vector3 Center;

    public void Mark()
    {
        Dirty = true;
        Marks++;
    }
}

/// <summary>
/// Una sección re-mallada (`cuevas_v2.md` §5): la piden las operaciones
/// ([byOps]) o las cuevas cerca del viajero ([byCave]).
/// Un lote de secciones de cueva vecinas (4 × 4 columnas × 2 secciones,
/// `cuevas_v2.md` §5): una sola malla, un solo draw.
/// </summary>
public partial class Batch
{
    public readonly DartSet<long> Members = new DartSet<long>();
    public global::Worldloom.Motor.Node Node;
    public bool Dirty = false;
    /// <summary>Lleva secciones de picado (bocas, barrancos).</summary>
    public bool OpsShadow = false;
    /// <summary>Solo secciones de picado enterradas (afuera, solo de cerca).</summary>
    public bool Buried = false;
    /// <summary>Centro y alcance (u) de sus secciones, para el cono de la vista.</summary>
    public Vector3 Center = new Vector3(default(Vector3.CtorZero));
    public double Reach = 0.0;
}

public partial class Section
{
    /// <summary>
    /// Si alguna puede estar pendiente: sin ninguna no se recorren todas en
    /// cada cuadro (`rendimiento.md` §10.17).
    /// </summary>
    public static bool Pending = true;
    public global::Worldloom.Motor.Node Node;
    public bool _stale = true;
    public bool Building = false;
    public bool Built = false;
    public bool ByOps = false;
    public bool ByCave = false;
    /// <summary>
    /// De picado, pero solo de las cuevas generadas (bocas, barrancos,
    /// redes): no cambia golpe a golpe y va en lote como las de cueva. Las
    /// que tocó el pico del jugador quedan sueltas (se rehacen seguido).
    /// </summary>
    public bool Natural = false;
    /// <summary>
    /// Resolución que le toca (1 entera, 2 media): solo las de picado de
    /// las cuevas generadas pasan a media lejos (`_updateLod`).
    /// </summary>
    public long Lod = 1;
    public double? LodSince;
    /// <summary>El lote en que está (`_batchOf` al entrar).</summary>
    public (long, long, long, long)? BatchKey;
    /// <summary>De picado y entera bajo tierra (se calcula una vez, `_buriedOps`).</summary>
    public bool? Buried;
    public long Rev = 0;
    /// <summary>Triángulos de su malla.</summary>
    public long Tris = 0;
    /// <summary>Con qué resolución se mandó a mallar (1 entera, 2 media).</summary>
    public long Stride = 1;
    /// <summary>Sus puntos de piso y de techo (`DigChunkMesh.spots`).</summary>
    public float[] Spots = new float[0L];
    /// <summary>Su centro (no cambia; se calcula una vez).</summary>
    public Vector3 Center;
    /// <summary>
    /// La malla en la CPU de una sección solo de cueva (para juntarla en su
    /// lote, `cuevas_v2.md` §5) y si ya está en él (su nodo, fuera de la
    /// escena).
    /// </summary>
    public DigChunkMesh Mesh;
    public bool InBatch = false;
    /// <summary>Qué lados se unen por aire ([DigLinks]; todos hasta que se malla).</summary>
    public long Links = DigLinks.All;
    /// <summary>La superficie de sus lagos (`cuevas_v2.md` §8), o null.</summary>
    public global::Worldloom.Motor.Node Water;
    /// <summary>Un punto de esa superficie.</summary>
    public Vector3 WaterAt;

    public Section()
    {
        Pending = true;
    }

    public bool Stale
    {
        get => _stale;
        set
        {
            _stale = @value;
            if (@value)
            {
                Pending = true;
            }
        }
    }

    public void Mark()
    {
        Stale = true;
        Rev++;
    }
}
