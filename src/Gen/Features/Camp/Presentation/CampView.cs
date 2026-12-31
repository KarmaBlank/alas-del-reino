// Traducido de features/camp/presentation/camp_view.dart.
#nullable disable
namespace Worldloom.Features.Camp.Presentation;


/// <summary>
/// Una tanda instanciada: un draw por tipo, sin importar cuántos haya
/// (`recursos.md` §11). Quitar mueve la última instancia al hueco. Sin
/// instancias, el nodo se esconde (no cuesta un draw).
/// </summary>
public partial class Layer
{
    public readonly InstancedMesh Mesh;
    public global::Worldloom.Motor.Node Node;
    public readonly DartList<long> Ids = new DartList<long>();
    public readonly DartList<Matrix4> Full = new DartList<Matrix4>();
    public readonly DartList<Vector4> Cols = new DartList<Vector4>();
    public readonly DartMap<long, long> Slot = new DartMap<long, long>();
    /// <summary>Nacimiento (s) de los que entran con fundido de escala.</summary>
    public readonly DartMap<long, double> Born = new DartMap<long, double>();

    public Layer(MeshGeometry geo, Material mat, bool shadow = false)
    {
        this.Mesh = new InstancedMesh(geometry: geo, material: mat);
        var o1_ = new global::Worldloom.Motor.Node(name: "fase3");
        o1_.AddComponent(new InstancedMeshComponent(Mesh));
        o1_.ShadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        o1_.Layers = CampViewLib.NoReflection;
        o1_.Visible = false;
        Node = o1_;
    }

    public bool Has(long id)
    {
        return Slot.ContainsKey(id);
    }

    public void Add(long id, Matrix4 m, double? fadeFrom = default, Vector4 color = null)
    {
        Slot[id] = Ids.Length;
        Ids.Add(id);
        Full.Add(m);
        Cols.Add((color is { } t2_ ? t2_.Clone() : default(Vector4)) ?? Vector4.Create(1.0, 1.0, 1.0, 1.0));
        if (fadeFrom is not null)
        {
            Mesh.AddInstance(_scaled(m, 0.001), color: color);
            Born[id] = fadeFrom.Value;
        }
        else
        {
            Mesh.AddInstance(m, color: color);
        }
        Node.Visible = true;
    }

    public void Move(long id, Matrix4 m)
    {
        long? i = Slot.Get(id);
        if (i is null)
        {
            return;
        }
        Full[i.Value] = m;
        if (!Born.ContainsKey(id))
        {
            Mesh.SetInstanceTransform(i.Value, m);
        }
    }

    public void Color(long id, Vector4 c)
    {
        long? i = Slot.Get(id);
        if (i is null)
        {
            return;
        }
        Cols[i.Value].SetFrom(c);
        Mesh.SetInstanceColor(i.Value, c);
    }

    public void Remove(long id)
    {
        long? i = Slot.RemoveOrNull(id);
        if (i is null)
        {
            return;
        }
        Born.RemoveOrNull(id);
        long last = Ids.Length - 1;
        if (i.Value != last)
        {
            // La última pasa al hueco, con su color.
            Ids[i.Value] = Ids[last];
            Full[i.Value] = Full[last];
            Cols[i.Value] = Cols[last];
            Slot[Ids[i.Value]] = i.Value;
            var o3_ = Mesh;
            o3_.SetInstanceTransform(i.Value, Full[i.Value]);
            o3_.SetInstanceColor(i.Value, Cols[i.Value]);
        }
        Ids.RemoveLast();
        Full.RemoveLast();
        Cols.RemoveLast();
        Mesh.RemoveInstanceAt(last);
        Node.Visible = Ids.IsNotEmpty;
    }

    public static Matrix4 _scaled(Matrix4 m, double k)
    {
        var o4_ = m.Clone();
        o4_.ScaleByDouble(k, k, k, 1.0);
        return o4_;
    }

    /// <summary>Fundido de entrada (0,4 s, escala).</summary>
    public void Fade(double now)
    {
        if (Born.IsEmpty)
        {
            return;
        }
        DartList<long> done = default;
        Born.ForEach((long id, double t0) =>
        {
            long i = Slot.Get(id).Value;
            double t = D.Clamp((double)((now - t0) / 0.4), 0.0, 1.0);
            double k = t * t * (3L - 2L * t);
            Mesh.SetInstanceTransform(i, _scaled(Full[i], System.Math.Max(k, 0.001)));
            if (t >= 1L)
            {
                (done ??= new DartList<long>()).Add(id);
            }
        });
        foreach (long id in done ?? new DartList<long>())
        {
            Born.RemoveOrNull(id);
        }
    }
}

/// <summary>Un objeto recogido volando a la mano.</summary>
public partial class Flight
{
    public readonly long Id;
    public readonly string Item;
    public readonly global::Worldloom.Features.Camp.Presentation.Layer Layer;
    public readonly Vector3 From;
    public readonly Vector3 Up;
    public double T = 0.0;

    public Flight(long id, string item, global::Worldloom.Features.Camp.Presentation.Layer layer, Vector3 from, Vector3 up)
    {
        this.Id = id;
        this.Item = item;
        this.Layer = layer;
        this.From = from;
        this.Up = up;
    }
}

/// <summary>Una fogata colocada (para sus llamas y su charco de luz).</summary>
public partial class Fire
{
    public readonly long Id;
    public readonly Vector3 At;
    public readonly Vector3 Up;
    public double Emit = 0.0;
    public double SparkT = 0.0;
    public double SmokeT = 0.0;

    public Fire(long id, Vector3 at, Vector3 up)
    {
        this.Id = id;
        this.At = at;
        this.Up = up;
    }
}

/// <summary>
/// Lo que se dibuja de la fase 3 (`recursos.md` §5–7, §9.2, §11). Recibe
/// el estado y lo muestra; no decide nada. Todo lo que se repite va
/// instanciado (un draw por tipo); solo troncos, tocones y piezas
/// colocadas hacen sombra, y nada entra al reflejo.
/// </summary>
public partial class CampView
{
    public const double HaloRange = 40.0;
    /// <summary>
    /// Para medir (`cuevas_v2.md` §12): sin halos; sin las luces de las
    /// plantas (`ALAS_SIN_LUZ_HONGOS=1`).
    /// </summary>
    public static bool DebugNoHalos = false;
    /// <summary>Sin luciérnagas (tomas en las que su parpadeo sobre el pasto molesta).</summary>
    public static bool NoFlies = false;
    public static bool DebugNoGlowLights = DartPlatform.Environment["ALAS_SIN_LUZ_HONGOS"] == "1";
    public const long _fliesMax = 30;
    public static readonly Vector3 _yAxis = Vector3.Create(0.0, 1.0, 0.0);
    /// <summary>Hasta dónde se rehace el halo en cada cuadro (u).</summary>
    public const double HaloNear = 10.0;
    public static readonly Vector4 _bark = Vector4.Create(0.36, 0.25, 0.16, 1.0);
    public static readonly Vector4 _woodLight = Vector4.Create(0.86, 0.72, 0.5, 1.0);
    public static readonly Vector4 _woodDark = Vector4.Create(0.55, 0.4, 0.25, 1.0);
    public static readonly UnlitMaterial _ghostGood = D.Also(new UnlitMaterial(), o5_ =>
    {
        o5_.AlphaMode = AlphaMode.Blend;
        o5_.BaseColorFactor = Vector4.Create(0.45, 1.0, 0.5, 0.45);
    });
    public static readonly UnlitMaterial _ghostBad = D.Also(new UnlitMaterial(), o6_ =>
    {
        o6_.AlphaMode = AlphaMode.Blend;
        o6_.BaseColorFactor = Vector4.Create(1.0, 0.35, 0.3, 0.45);
    });
    public readonly global::Worldloom.Motor.Scene Scene;
    public readonly System.Func<Vector3, double> SurfaceRadius;
    public readonly Node Root = new Node(name: "fase3");
    public readonly ParticleSystem Particles = new ParticleSystem();
    public PhysicallyBasedMaterial _lit;
    public DartMap<NodeKind, Layer> _small;
    public Layer _logs;
    public Layer _notches;
    public Layer _voxels;
    public Layer _fires;
    public Layer _beds;
    public Layer _traps;
    public Layer _pools;
    /// <summary>Los brotes de los árboles plantados (`recursos.md` §5.16).</summary>
    public Layer _sprouts;
    public readonly DartMap<string, Layer> _drops = new DartMap<string, Layer>();
    public readonly DartMap<long, string> _dropItem = new DartMap<long, string>();
    /// <summary>Pose ya subida de cada tronco (para no resubirla si no cambió).</summary>
    public readonly DartMap<long, (Vector3, Vector3)> _logPose = new DartMap<long, (Vector3, Vector3)>();
    public readonly DartSet<long> _stumps = new DartSet<long>();
    public readonly DartMap<long, Fire> _fireAt = new DartMap<long, Fire>();
    public readonly DartSet<long> _placedIds = new DartSet<long>();
    public double _now = 0.0;
    // Reusado en cada cuadro (sin basura en los bucles calientes).
    public readonly Vector3 _tmp = new Vector3(default(Vector3.CtorZero));
    // ── Lo que brilla de noche (`scenery_v2.md` §21) ───────────────────
    public DartMap<GlowSpecies, Layer> _glowBody;
    // ── Lo que brilla de noche (`scenery_v2.md` §21) ───────────────────
    public DartMap<GlowSpecies, Layer> _glowTop;
    public DartMap<GlowSpecies, PhysicallyBasedMaterial> _glowMat;
    public Layer _glowPools;
    public Layer _cavePools;
    public Layer _glowHalos;
    public Layer _flies;
    public Layer _flyHalos;
    public UnlitMaterial _glowPoolMat;
    public UnlitMaterial _cavePoolMat;
    /// <summary>La cámara del último cuadro (los halos la miran de frente).</summary>
    public readonly Vector3 _cam = new Vector3(default(Vector3.CtorZero));
    /// <summary>
    /// Las plantas de luz a menos de [haloRange] (más que las que se
    /// dibujan enteras): su halo se ve de lejos (§21.1).
    /// </summary>
    public readonly DartMap<long, ResourceNode> _haloNodes = new DartMap<long, ResourceNode>();
    /// <summary>
    /// Donde puede haber un enjambre (ids de las matas y las plantas de
    /// luz cercanas que lo tienen), y los enjambres vivos.
    /// </summary>
    public readonly DartMap<long, (Vector3, Vector3)> _swarmSpots = new DartMap<long, (Vector3, Vector3)>();
    public readonly DartMap<long, FireflySwarm> _swarms = new DartMap<long, FireflySwarm>();
    public double _swarmPickAt = -10.0;
    public readonly DartList<long> _activeSwarms = new DartList<long>();
    /// <summary>
    /// Las plantas de luz cercanas agrupadas en luces de verdad
    /// (`lighting.md`, «Luz de verdad»); se arman al cambiar lo cercano.
    /// </summary>
    public DartList<GlowCluster> _glowClusters = new DartList<GlowCluster>();
    public readonly DartMap<long, GlowLightKey> _glowKeys = new DartMap<long, GlowLightKey>();
    /// <summary>Cada enjambre activo: el centro de lo que alumbra y cuánto.</summary>
    public readonly DartMap<long, (Vector3, double)> _swarmGlow = new DartMap<long, (Vector3, double)>();
    public readonly DartMap<long, SwarmLightKey> _swarmKeys = new DartMap<long, SwarmLightKey>();
    public readonly Matrix4 _flyM = new Matrix4(default(Matrix4.CtorZero));
    public readonly Vector4 _flyC = new Vector4(default(Vector4.CtorZero));
    public readonly Vector3 _toCam = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _glowAt = new Vector3(default(Vector3.CtorZero));
    public double _flyNight = 0.0;
    public long _haloFrame = 0;
    // ── Mecida de las matas (`recursos.md` §2.1) ───────────────────────
    public readonly Vector3 _windTip = new Vector3(default(Vector3.CtorZero));
    // ── Mecida de las matas (`recursos.md` §2.1) ───────────────────────
    public readonly Vector3 _swayUp = new Vector3(default(Vector3.CtorZero));
    // ── Mecida de las matas (`recursos.md` §2.1) ───────────────────────
    public readonly Vector3 _swayPos = new Vector3(default(Vector3.CtorZero));
    public readonly Matrix4 _swayM = new Matrix4(default(Matrix4.CtorZero));
    public readonly DartSet<long> _swaying = new DartSet<long>();
    public double _swayAt = 0.0;
    // ── Lo recogido vuela a la mano (`recursos.md` §5.9) ───────────────
    public readonly DartList<Flight> _flights = new DartList<Flight>();
    public long _flightId = 0;
    public readonly Vector3 _flyAt = new Vector3(default(Vector3.CtorZero));
    /// <summary>Llegaron a la mano en el último [update].</summary>
    public long ArrivedPickups = 0;
    /// <summary>Cada objeto que llega a la mano (el enganche del sonido).</summary>
    public System.Action<string> OnPickupArrived;
    /// <summary>
    /// Troncos y tocones genéricos con el material de la escenografía
    /// (§5.11.5): la misma luz de noche que los árboles. Del mundo que se ve
    /// ahora; sin escenografía (pruebas), el PBR de [_logs].
    /// </summary>
    public SceneryLogs _sceneryLogs;
    public SceneryRenderer _sceneryLogsOf;
    /// <summary>La escala del fundido de salida de cada tronco que se está yendo.</summary>
    public readonly DartMap<long, double> _logFade = new DartMap<long, double>();
    /// <summary>El árbol de cada tronco que se dibuja con la copia del árbol.</summary>
    public readonly DartMap<long, long> _logTree = new DartMap<long, long>();
    /// <summary>
    /// Por árbol talado: el punto del corte y su arriba al caer, y cuándo
    /// la punta llegó al suelo (para deshacer la copa).
    /// </summary>
    public readonly DartMap<long, (Vector3, Vector3)> _topFrom = new DartMap<long, (Vector3, Vector3)>();
    public readonly DartMap<long, double> _landedAt = new DartMap<long, double>();
    /// <summary>Lascas vistas de cada piedra a medio picar.</summary>
    public readonly DartMap<long, long> _chipped = new DartMap<long, long>();
    /// <summary>Árboles con las grietas en su propia malla, y los golpes vistos.</summary>
    public readonly DartSet<long> _notched = new DartSet<long>();
    public readonly DartMap<long, long> _notchHits = new DartMap<long, long>();
    /// <summary>
    /// Hondura con la que se armó la franja de cada árbol (para no
    /// rehacerla si no cambió) y estado de cada columna (capas que faltan).
    /// </summary>
    public readonly DartMap<long, double> _bandDepth = new DartMap<long, double>();
    public readonly DartMap<long, long> _bandState = new DartMap<long, long>();
    /// <summary>La física de cada objeto suelto que se ve (§6.1).</summary>
    public readonly DartMap<long, DropFall> _dropSims = new DartMap<long, DropFall>();
    /// <summary>Los que había lejos en la última vuelta (al acercarse no se tiran).</summary>
    public readonly DartSet<long> _dropFar = new DartSet<long>();
    public bool _dropsPrimed = false;
    public double _dropAcc = 0.0;
    public double _dropAt = 0.0;
    /// <summary>Cuánto sube cada malla para apoyarse con su parte de abajo.</summary>
    public readonly DartMap<string, double> _dropLift = new DartMap<string, double>();
    /// <summary>
    /// Dónde se ve el suelto [id] si está en el agua (lo pone el agua,
    /// `water.md` §12.11); null: no está en el agua.
    /// </summary>
    public System.Func<long, Vector3> DropAfloat;
    public readonly DartSet<long> _dropWet = new DartSet<long>();
    // ── Herramientas en la mano y vista de 1ª persona ──────────────────
    public Node AxeInHand;
    // ── Herramientas en la mano y vista de 1ª persona ──────────────────
    public Node TorchInHand;
    /// <summary>
    /// El hacha y la antorcha de las manos de la vista (1.ª persona,
    /// `primera_persona.md` §4), a la escala del viajero.
    /// </summary>
    public Node HandAxe => _axeViews[_axeId];
    readonly DartMap<string, Node> _axeViews = new DartMap<string, Node>();
    readonly DartMap<string, Mesh> _axeMeshes = new DartMap<string, Mesh>();
    string _axeId = Items.Hacha;

    /// <summary>Qué hacha se lleva: la cabeza va del color de su metal.</summary>
    public void ShowAxe(string id)
    {
        if (id is null || id == _axeId || !_axeMeshes.ContainsKey(id)) return;
        _axeId = id;
        AxeInHand.Mesh = _axeMeshes[id];
    }
    /// <summary>
    /// El hacha y la antorcha de las manos de la vista (1.ª persona,
    /// `primera_persona.md` §4), a la escala del viajero.
    /// </summary>
    public Node HandTorch;
    /// <summary>El escudo de la mano izquierda de la vista (`combate.md` §17.2).</summary>
    private Node HandShieldLate;
    private bool HandShieldLateSet;
    public Node HandShield
    {
        get
        {
            if (!HandShieldLateSet) { HandShieldLate = D.Also(new Node(name: "escudo-vista", mesh: new Mesh(CampViewLib._geo(ResourceMeshes.Shield()), _lit)), o7_ =>
            {
                o7_.ShadowCastingMode = ShadowCastingMode.Off;
                o7_.Layers = CampViewLib.NoReflection;
                o7_.Scale = Vector3.All(TravelerBody.Scale);
            }); HandShieldLateSet = true; }
            return HandShieldLate;
        }
        set { HandShieldLate = value; HandShieldLateSet = true; }
    }
    public Node TorchFlameAnchor;
    /// <summary>
    /// La luz de la mano de hechizos (`combate.md` §17.4): un centro claro
    /// del color del elemento y un halo grande y suave alrededor; la escala
    /// la pone la mano.
    /// </summary>
    private UnlitMaterial _orbMatLate;
    private bool _orbMatLateSet;
    public UnlitMaterial _orbMat
    {
        get
        {
            if (!_orbMatLateSet) { _orbMatLate = D.Also(new UnlitMaterial(), o8_ =>
            {
                o8_.AlphaMode = AlphaMode.Blend;
                o8_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 0.95);
            }); _orbMatLateSet = true; }
            return _orbMatLate;
        }
        set { _orbMatLate = value; _orbMatLateSet = true; }
    }
    private UnlitMaterial _orbHaloMatLate;
    private bool _orbHaloMatLateSet;
    public UnlitMaterial _orbHaloMat
    {
        get
        {
            if (!_orbHaloMatLateSet) { _orbHaloMatLate = D.Also(new UnlitMaterial(), o9_ =>
            {
                o9_.AlphaMode = AlphaMode.Blend;
                o9_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 0.3);
            }); _orbHaloMatLateSet = true; }
            return _orbHaloMatLate;
        }
        set { _orbHaloMatLate = value; _orbHaloMatLateSet = true; }
    }
    private Node HandOrbLate;
    private bool HandOrbLateSet;
    public Node HandOrb
    {
        get
        {
            if (!HandOrbLateSet) { HandOrbLate = D.Also(new Node(name: "hechizo-vista", mesh: new Mesh(new SphereGeometry(radius: 0.009, segments: 8L, rings: 6L), _orbMat)), o10_ =>
            {
                o10_.ShadowCastingMode = ShadowCastingMode.Off;
                o10_.Layers = CampViewLib.NoReflection;
                o10_.Scale = Vector3.All(TravelerBody.Scale);
                o10_.Add(D.Also(new Node(name: "halo", mesh: new Mesh(new SphereGeometry(radius: 0.017, segments: 10L, rings: 7L), _orbHaloMat)), o11_ =>
                {
                    o11_.ShadowCastingMode = ShadowCastingMode.Off;
                    o11_.Layers = CampViewLib.NoReflection;
                }));
            }); HandOrbLateSet = true; }
            return HandOrbLate;
        }
        set { HandOrbLate = value; HandOrbLateSet = true; }
    }
    /// <summary>
    /// Lo que se empuña, en la mano del cuerpo en 3.ª persona (`combate.md`
    /// §17.9): la misma malla de la vista, a la escala del modelo.
    /// </summary>
    public readonly DartMap<string, Node> _bodyItems = new DartMap<string, Node>();
    /// <summary>
    /// El agua de los baldes llenos (vista y cuerpo), con su chapoteo
    /// (`water.md` §12.4).
    /// </summary>
    public readonly DartMap<Node, BucketSlosh> _bucketWaters = new DartMap<Node, BucketSlosh>();
    public readonly DartMap<string, Node> _bodyBows = new DartMap<string, Node>();
    private DartList<Node> BodyBowStringLate;
    private bool BodyBowStringLateSet;
    public DartList<Node> BodyBowString
    {
        get
        {
            if (!BodyBowStringLateSet) { BodyBowStringLate = D.Build(new DartList<Node>(), l12_ =>
            {
                for (long k = 0; k < 2; k++)
                {
                    l12_.Add(D.Also(new Node(name: "cuerda-cuerpo", mesh: new Mesh(new CylinderGeometry(bottomRadius: 0.0011, topRadius: 0.0011, height: 1.0, radialSegments: 4L), D.Also(new PhysicallyBasedMaterial(), o14_ =>
                    {
                        o14_.BaseColorFactor = Vector4.Create(0.95, 0.92, 0.82, 1.0);
                        o14_.RoughnessFactor = 0.7;
                        o14_.MetallicFactor = 0.0;
                    }))), o13_ =>
                    {
                        o13_.ShadowCastingMode = ShadowCastingMode.Off;
                        o13_.Layers = CampViewLib.NoReflection;
                    }));
                }
            }); BodyBowStringLateSet = true; }
            return BodyBowStringLate;
        }
        set { BodyBowStringLate = value; BodyBowStringLateSet = true; }
    }
    private Node BodyBowArrowLate;
    private bool BodyBowArrowLateSet;
    public Node BodyBowArrow
    {
        get
        {
            if (!BodyBowArrowLateSet) { BodyBowArrowLate = D.Also(new Node(name: "flecha-cuerpo", mesh: new Mesh(CampViewLib._geo(ArrowMesh.Build(scale: BodyWeapon.ArrowScale)), _lit)), o15_ =>
            {
                o15_.ShadowCastingMode = ShadowCastingMode.Off;
                o15_.Layers = CampViewLib.NoReflection;
            }); BodyBowArrowLateSet = true; }
            return BodyBowArrowLate;
        }
        set { BodyBowArrowLate = value; BodyBowArrowLateSet = true; }
    }
    /// <summary>El escudo y la luz de la mano de hechizos del cuerpo (§17.9).</summary>
    private Node BodyShieldLate;
    private bool BodyShieldLateSet;
    public Node BodyShield
    {
        get
        {
            if (!BodyShieldLateSet) { BodyShieldLate = D.Also(new Node(name: "escudo-cuerpo", mesh: new Mesh(CampViewLib._geo(ResourceMeshes.Shield()), _lit)), o16_ =>
            {
                o16_.ShadowCastingMode = ShadowCastingMode.Off;
                o16_.Layers = CampViewLib.NoReflection;
            }); BodyShieldLateSet = true; }
            return BodyShieldLate;
        }
        set { BodyShieldLate = value; BodyShieldLateSet = true; }
    }
    private Node BodyOrbLate;
    private bool BodyOrbLateSet;
    public Node BodyOrb
    {
        get
        {
            if (!BodyOrbLateSet) { BodyOrbLate = D.Also(new Node(name: "hechizo-cuerpo", mesh: new Mesh(new SphereGeometry(radius: 0.008, segments: 8L, rings: 6L), _orbMat)), o17_ =>
            {
                o17_.ShadowCastingMode = ShadowCastingMode.Off;
                o17_.Layers = CampViewLib.NoReflection;
                o17_.Add(D.Also(new Node(name: "halo", mesh: new Mesh(new SphereGeometry(radius: 0.016, segments: 10L, rings: 7L), _orbHaloMat)), o18_ =>
                {
                    o18_.ShadowCastingMode = ShadowCastingMode.Off;
                    o18_.Layers = CampViewLib.NoReflection;
                }));
            }); BodyOrbLateSet = true; }
            return BodyOrbLate;
        }
        set { BodyOrbLate = value; BodyOrbLateSet = true; }
    }
    /// <summary>
    /// Modelos de vista de lo que se empuña sin modelo propio (azada,
    /// espada, regadera, balde, caña…), hechos la primera vez que se piden.
    /// </summary>
    public readonly DartMap<string, Node> _heldViews = new DartMap<string, Node>();
    // ── Fantasma al colocar (§7.4) ─────────────────────────────────────
    public Node _ghost;
    public string _ghostType;
    public bool? _ghostOk;
    /// <summary>
    /// A dónde vuelan los objetos recogidos (la mano; null: al pecho de
    /// donde salieron). Lo pone el campamento cada cuadro.
    /// </summary>
    public Vector3 PickupHand;
    /// <summary>
    /// Halo suave alrededor de la llama de la antorcha: un disco de cara a
    /// la cámara, con alfa que cae hasta 0 en el borde. 1 draw.
    /// </summary>
    private UnlitMaterial _haloMatLate;
    private bool _haloMatLateSet;
    public UnlitMaterial _haloMat
    {
        get
        {
            if (!_haloMatLateSet) { _haloMatLate = D.Also(new UnlitMaterial(), o19_ =>
            {
                o19_.AlphaMode = AlphaMode.Blend;
                o19_.BaseColorFactor = Vector4.Create(1.0, 0.7, 0.35, 0.0);
            }); _haloMatLateSet = true; }
            return _haloMatLate;
        }
        set { _haloMatLate = value; _haloMatLateSet = true; }
    }
    private Node _haloLate;
    private bool _haloLateSet;
    public Node _halo
    {
        get
        {
            if (!_haloLateSet) { _haloLate = ((System.Func<Node>)(() =>
            {
                var n = new Node(name: "halo-llama", mesh: new Mesh(_poolGeo(), _haloMat));
                n.Layers = CampViewLib.NoReflection;
                n.ShadowCastingMode = ShadowCastingMode.Off;
                n.Visible = false;
                Root.Add(n);
                return n;
            }))(); _haloLateSet = true; }
            return _haloLate;
        }
        set { _haloLate = value; _haloLateSet = true; }
    }
    public double _haloAlpha = 0.0;
    public readonly Vector3 _haloAt = new Vector3(default(Vector3.CtorZero));
    /// <summary>Nodos de las luces locales (a lo sumo 4), uno por lugar ocupado.</summary>
    public readonly DartList<(Node, PointLight)> _lights = new DartList<(Node, PointLight)>();
    public double _torchEmit = 0.0;
    /// <summary>
    /// El charco de luz de la antorcha (se mueve con el jugador): una
    /// instancia más de la tanda de charcos.
    /// El charco de luz de la antorcha (§9.2) y la sombra falsa del
    /// viajero (§7.3): manchas pegadas al terreno, 1 draw cada una.
    /// </summary>
    private Decal _torchLightLate;
    private bool _torchLightLateSet;
    public Decal _torchLight
    {
        get
        {
            if (!_torchLightLateSet) { _torchLightLate = new Decal(Root, Vector3.Create(1.0, 0.62, 0.3), rings: 5L, segments: 18L); _torchLightLateSet = true; }
            return _torchLightLate;
        }
        set { _torchLightLate = value; _torchLightLateSet = true; }
    }
    private Decal _torchShadowLate;
    private bool _torchShadowLateSet;
    public Decal _torchShadow
    {
        get
        {
            if (!_torchShadowLateSet) { _torchShadowLate = new Decal(Root, Vector3.Create(0.05, 0.045, 0.09), rings: 3L, segments: 14L); _torchShadowLateSet = true; }
            return _torchShadowLate;
        }
        set { _torchShadowLate = value; _torchShadowLateSet = true; }
    }

    public CampView(global::Worldloom.Motor.Scene scene, System.Func<Vector3, double> surfaceRadius)
    {
        this.Scene = scene;
        this.SurfaceRadius = surfaceRadius;
        var o20_ = new PhysicallyBasedMaterial();
        o20_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        o20_.RoughnessFactor = 0.9;
        _lit = o20_;
        _small = new DartMap<NodeKind, Layer>
        {
            { NodeKind.TallGrass, new Layer(CampViewLib._geo(ResourceMeshes.TallGrass()), _lit) },
            { NodeKind.Pebble, new Layer(CampViewLib._geo(ResourceMeshes.Pebble(seed: 1L)), _lit) },
            { NodeKind.Flint, new Layer(CampViewLib._geo(ResourceMeshes.Pebble(flint: true, seed: 2L)), _lit) },
            { NodeKind.Branch, new Layer(CampViewLib._geo(ResourceMeshes.Branch()), _lit) },
        };
        _logs = new Layer(CampViewLib._geo(ResourceMeshes.Log()), _lit, shadow: true);
        _notches = new Layer(CampViewLib._geo(ResourceMeshes.Notch()), _lit);
        _voxels = new Layer(CampViewLib._geo(ResourceMeshes.Voxel()), _lit);
        _fires = new Layer(CampViewLib._geo(ResourceMeshes.Campfire()), _lit, shadow: true);
        _beds = new Layer(CampViewLib._geo(ResourceMeshes.Bed()), _lit, shadow: true);
        _traps = new Layer(CampViewLib._geo(ResourceMeshes.Trap()), _lit);
        _sprouts = new Layer(CampViewLib._geo(ResourceMeshes.Sprout()), _lit);
        var poolMat = new UnlitMaterial();
        poolMat.AlphaMode = AlphaMode.Blend;
        poolMat.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        _pools = new Layer(_poolGeo(), poolMat);
        _buildGlow();
        // Las plantas de luz las refleja el lago de su cueva (`water.md` §20).
        foreach (var l in _glowBody.Values) l.Node.Layers = RenderLayers.Caves;
        foreach (var l in _glowTop.Values) l.Node.Layers = RenderLayers.Caves;
        _glowHalos.Node.Layers = _cavePools.Node.Layers = RenderLayers.Caves;
        foreach (var l in D.Build(new DartList<Layer>(), l21_ =>
        {
            l21_.AddAll(_glowBody.Values);
            l21_.AddAll(_glowTop.Values);
            l21_.Add(_glowPools);
            l21_.Add(_cavePools);
            l21_.Add(_glowHalos);
            l21_.Add(_flies);
            l21_.Add(_flyHalos);
            l21_.AddAll(_small.Values);
            l21_.Add(_logs);
            l21_.Add(_notches);
            l21_.Add(_voxels);
            l21_.Add(_fires);
            l21_.Add(_beds);
            l21_.Add(_traps);
            l21_.Add(_sprouts);
            l21_.Add(_pools);
        }))
        {
            Root.Add(l.Node);
        }
        Particles.Root.Layers = CampViewLib.NoReflection;
        foreach (var c in Particles.Root.Children)
        {
            c.Layers = CampViewLib.NoReflection;
        }
        Root.Add(Particles.Root);
        Scene.Add(Root);
        _buildTools();
    }

    /// <summary>
    /// Deja dibujados exactamente estos brotes (id → matriz, con su tamaño
    /// ya puesto): los que siguen solo se mueven.
    /// </summary>
    public void SyncSprouts(DartMap<long, Matrix4> want)
    {
        foreach (long id in _sprouts.Ids.ToList())
        {
            if (!want.ContainsKey(id))
            {
                _sprouts.Remove(id);
            }
        }
        want.ForEach((long id, Matrix4 m) =>
        {
            if (_sprouts.Has(id))
            {
                _sprouts.Move(id, m);
            }
            else
            {
                _sprouts.Add(id, m);
            }
        });
    }

    /// <summary>Deja dibujados exactamente [want] (los que están presentes y cerca).</summary>
    public void SyncSmall(DartMap<long, ResourceNode> want)
    {
        foreach (var entry in _small.Entries)
        {
            var layer = ((Layer)(object)entry.Value);
            foreach (long id in layer.Ids.ToList())
            {
                var n = want[id];
                if ((n is null) || (_kindOf(n) != ((NodeKind)(object)entry.Key)))
                {
                    layer.Remove(id);
                }
            }
        }
        foreach (var n in want.Values)
        {
            var layer = _small[_kindOf(n)];
            if ((layer is null) || layer.Has(n.Id))
            {
                continue;
            }
            double yaw = ChoppingLib.RollOf(n.Id, 9L) * 2L * System.Math.PI;
            var m = Matrix4.Compose(n.Base, CampViewLib._orient(n.Up, yaw), Vector3.All(n.Scale * _smallScale(n.Kind)));
            layer.Add(n.Id, m, fadeFrom: _now);
        }
        _syncGlow(want);
    }

    /// <summary>Enjambres a la vez según la calidad (Baja: ninguno).</summary>
    public static long SwarmsFor(QualityMode q)
    {
        return ((long)(q switch
        {
            var c22_ when c22_ == QualityMode.Low => 0L,
            var c23_ when c23_ == QualityMode.Medium => 3L,
            _ => 5L,
        }));
    }

    public void _buildGlow()
    {
        _glowBody = new DartMap<GlowSpecies, Layer>();
        _glowTop = new DartMap<GlowSpecies, Layer>();
        _glowMat = new DartMap<GlowSpecies, PhysicallyBasedMaterial>();
        foreach (var s in GlowSpecies.Values)
        {
            (MeshArrays Body, MeshArrays Glow) m = GlowMeshes.Of(s);
            _glowBody[s] = new Layer(CampViewLib._geo(m.Body), _lit);
            var mat = new PhysicallyBasedMaterial();
            mat.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
            mat.RoughnessFactor = 0.7;
            mat.EmissiveFactor = Vector4.Create(0.0, 0.0, 0.0, 1.0);
            _glowMat[s] = mat;
            _glowTop[s] = new Layer(CampViewLib._geo(m.Glow), mat);
        }
        var o25_ = new UnlitMaterial();
        o25_.AlphaMode = AlphaMode.Blend;
        o25_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 0.0);
        _glowPoolMat = o25_;
        _glowPools = new Layer(_poolGeo(), _glowPoolMat);
        // Los de cueva (§21.4), siempre encendidos.
        var o26_ = new UnlitMaterial();
        o26_.AlphaMode = AlphaMode.Blend;
        o26_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 0.32);
        _cavePoolMat = o26_;
        _cavePools = new Layer(_poolGeo(), _cavePoolMat);
        UnlitMaterial glowMat()
        {
            var o27_ = new UnlitMaterial();
            o27_.AlphaMode = AlphaMode.Blend;
            o27_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
            return o27_;
        }
        // El halo de cada planta: el disco del charco, de frente a la cámara.
        _glowHalos = new Layer(_poolGeo(), glowMat());
        _flies = new Layer(CampViewLib._geo(ResourceMeshes.Flame()), glowMat());
        _flyHalos = new Layer(_poolGeo(), glowMat());
        for (long i = 0; i < _fliesMax; i++)
        {
            _flies.Add((-1) - i, new Matrix4(default(Matrix4.CtorZero)), color: new Vector4(default(Vector4.CtorZero)));
            _flyHalos.Add((-1) - i, new Matrix4(default(Matrix4.CtorZero)), color: new Vector4(default(Vector4.CtorZero)));
        }
        _flies.Node.Visible = false;
        _flyHalos.Node.Visible = false;
    }

    public void _syncGlow(DartMap<long, ResourceNode> want)
    {
        foreach (var s in GlowSpecies.Values)
        {
            foreach (var layer in DartList<Layer>.Of(new Layer[] { _glowBody[s], _glowTop[s] }))
            {
                foreach (long id in layer.Ids.ToList())
                {
                    var n = want[id];
                    if ((n is null) || (n.Kind != NodeKind.GlowPlant))
                    {
                        layer.Remove(id);
                    }
                }
            }
        }
        foreach (var pools in DartList<Layer>.Of(new Layer[] { _glowPools, _cavePools }))
        {
            foreach (long id in pools.Ids.ToList())
            {
                if (!want.ContainsKey(id))
                {
                    pools.Remove(id);
                }
            }
        }
        _swarmSpots.Clear();
        foreach (var n in want.Values)
        {
            if ((n.Kind == NodeKind.TallGrass) && ChoppingLib.RollOf(n.Id, 13L) < 0.12)
            {
                _swarmSpots[n.Id] = (n.Base, n.Up);
            }
            if (n.Kind != NodeKind.GlowPlant)
            {
                continue;
            }
            if (ChoppingLib.RollOf(n.Id, 13L) < 0.6)
            {
                _swarmSpots[n.Id] = (n.Base, n.Up);
            }
            var s = GlowSpecies.Of(n.Species);
            var body = _glowBody[s];
            if (body.Has(n.Id))
            {
                continue;
            }
            double yaw = ChoppingLib.RollOf(n.Id, 9L) * 2L * System.Math.PI;
            var m = Matrix4.Compose(n.Base, CampViewLib._orient(n.Up, yaw), Vector3.All(n.Scale));
            body.Add(n.Id, m, fadeFrom: _now);
            _glowTop[s].Add(n.Id, m, fadeFrom: _now);
            // Charco falso de luz (sin luces de verdad): un disco tenue sobre
            // el pasto.
            var g = s.Glow;
            (s.AlwaysOn ? _cavePools : _glowPools).Add(n.Id, Matrix4.Compose(n.Base + (n.Up * 0.02), CampViewLib._orient(n.Up, 0.0), Vector3.All(1.1 * n.Scale * System.Math.Max(s.Halo, 0.6))), color: Vector4.Create(g.X, g.Y, g.Z, 1.0));
        }
        _glowClusters = global::Worldloom.Features.Resources.Domain.GlowLights.Cluster(D.Build(new DartList<(Vector3 Base, long Id, double Scale, GlowSpecies Species, Vector3 Up)>(), l28_ =>
        {
            foreach (var n in want.Values)
            {
                if (n.Kind == NodeKind.GlowPlant)
                {
                    l28_.Add((Base: n.Base, Id: n.Id, Scale: n.Scale, Species: GlowSpecies.Of(n.Species), Up: n.Up));
                }
            }
        }));
        _glowKeys.RemoveWhere((long id, GlowLightKey _1) => !_glowClusters.Any((GlowCluster c) => c.Key == id));
    }

    /// <summary>Los grupos de plantas de luz cercanos (para las fotos).</summary>
    public DartList<GlowCluster> GlowClusters
    {
        get => _glowClusters;
    }

    /// <summary>
    /// Pide las luces de verdad de las plantas de luz (agrupadas) y de los
    /// enjambres de luciérnagas (`lighting.md`, «Luz de verdad»). [k]: el
    /// brillo de noche de las plantas de la superficie (las de cueva
    /// siempre); [quality] Baja: solo las de cueva.
    /// </summary>
    public void GlowLights(LocalLightPicker lights, double k, QualityMode quality)
    {
        if (DebugNoGlowLights)
        {
            return;
        }
        foreach (var c in _glowClusters)
        {
            double kk = c.AlwaysOn ? 1.0 : ((quality == QualityMode.Low) ? 0.0 : k);
            if (kk < 0.01)
            {
                continue;
            }
            double pulse = 0.92 + 0.08 * System.Math.Sin(_now * 0.7 + (D.Mod(c.Key, 13)));
            var o29_ = lights.Ask((_glowKeys[c.Key] ??= new GlowLightKey(c.Key)));
            o29_.Position.SetFrom(c.Position);
            o29_.Range = c.Range;
            o29_.Color.SetFrom(c.Color);
            o29_.Intensity = c.Intensity * kk * pulse;
            o29_.Weight = c.Intensity * kk;
        }
        if (!_flies.Node.Visible)
        {
            return;
        }
        foreach (var e in _swarmGlow.Entries)
        {
            var sw = _swarms[D.L(e.Key)];
            if (sw is null)
            {
                continue;
            }
            var (at, sum) = (((Vector3, double))(object)e.Value);
            var o30_ = lights.Ask((_swarmKeys[D.L(e.Key)] ??= new SwarmLightKey(D.L(e.Key))));
            o30_.Position.SetFrom(at);
            o30_.Range = 4.5;
            o30_.Color.SetValues(1.0, 0.8, 0.38);
            o30_.Intensity = (0.6 + 1.2 * sum) * _flyNight;
            o30_.Weight = (0.6 + 0.25 * sw.Count) * _flyNight;
        }
    }

    /// <summary>
    /// Las plantas de luz a menos de [haloRange] (la lista la arma quien
    /// recorre el mundo): las que tienen halo.
    /// </summary>
    public void SyncGlowFar(IEnumerable<ResourceNode> plants)
    {
        var keep = new DartSet<long>();
        foreach (var n in plants)
        {
            if (n.Kind != NodeKind.GlowPlant)
            {
                continue;
            }
            keep.Add(n.Id);
            if (_haloNodes.ContainsKey(n.Id))
            {
                continue;
            }
            _haloNodes[n.Id] = n;
            var g = GlowSpecies.Of(n.Species).Glow;
            _glowHalos.Add(n.Id, new Matrix4(default(Matrix4.CtorZero)), color: Vector4.Create(g.X, g.Y, g.Z, 0.0));
        }
        foreach (long id in _haloNodes.Keys.ToList())
        {
            if (keep.Contains(id))
            {
                continue;
            }
            _haloNodes.Remove(id);
            _glowHalos.Remove(id);
        }
    }

    /// <summary>
    /// Lo de noche: el brillo de las plantas (con el fundido del atardecer
    /// que ya trae [night]) y las luciérnagas alrededor de [traveler].
    /// </summary>
    public void UpdateNight(double dt, Vector3 traveler, double night, QualityMode quality = null)
    {
        quality ??= QualityMode.Auto;
        double k = GlowPlants.Strength(night);
        foreach (var s in GlowSpecies.Values)
        {
            _glowBody[s].Fade(_now);
            _glowTop[s].Fade(_now);
            var e = s.Glow * (2.2 * s.Bright * (s.AlwaysOn ? 1.0 : k) * GlowPlants.Pulse(s, _now));
            _glowMat[s].EmissiveFactor = Vector4.Create(e.X, e.Y, e.Z, 1.0);
        }
        bool pools = (quality != QualityMode.Low) && k > 0.01;
        _glowPools.Node.Visible = pools && _glowPools.Ids.IsNotEmpty;
        if (pools)
        {
            _glowPoolMat.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 0.34 * k);
        }
        _cavePools.Node.Visible = (quality != QualityMode.Low) && _cavePools.Ids.IsNotEmpty;
        _updateHalos(k);
        _updateFlies(dt, traveler, k, SwarmsFor(quality));
    }

    /// <summary>Pone un disco de frente a la cámara en [at], de radio [r].</summary>
    public void _billboard(Vector3 at, double r)
    {
        var o31_ = _toCam;
        o31_.SetFrom(_cam);
        o31_.Sub(at);
        if (_toCam.Length2 < 1e-8)
        {
            _toCam.SetValues(0.0, 1.0, 0.0);
        }
        _toCam.Normalize();
        _flyM.SetFromTranslationRotationScale(at, Quaternion.FromTwoVectors(_yAxis, _toCam), Vector3.All(r));
    }

    /// <summary>
    /// El halo de cada planta de luz: un disco suave de frente, que crece
    /// un poco con la distancia para que se vea a 15–30 u (§21.1).
    /// </summary>
    public void _updateHalos(double k)
    {
        if (_haloNodes.IsEmpty || DebugNoHalos)
        {
            _glowHalos.Node.Visible = false;
            return;
        }
        bool any = false;
        // En una caverna son cientos: los de más de [haloNear] u se rehacen
        // uno de cada 3 cuadros (giran y laten despacio a esa distancia).
        _haloFrame = D.Mod((_haloFrame + 1), 3);
        for (long i = 0; i < _glowHalos.Ids.Length; i++)
        {
            var n = _haloNodes[_glowHalos.Ids[i]];
            if (n is null)
            {
                continue;
            }
            var s = GlowSpecies.Of(n.Species);
            var o32_ = _glowAt;
            o32_.SetFrom(n.Up);
            o32_.Scale(0.16 * n.Scale);
            o32_.Add(n.Base);
            double d2 = _glowAt.DistanceToSquared(_cam);
            if (d2 > HaloNear * HaloNear && ((D.Mod(i, 3)) != _haloFrame))
            {
                any = true;
                continue;
            }
            double kk = (s.AlwaysOn ? 1.0 : k) * GlowPlants.Pulse(s, _now);
            if (kk < 0.01)
            {
                _flyM.SetZero();
                _glowHalos.Mesh.SetInstanceTransform(i, _flyM);
                continue;
            }
            any = true;
            double d = System.Math.Sqrt(d2);
            _billboard(_glowAt, (0.5 + 0.035 * d) * n.Scale * s.Halo);
            var g = s.Glow;
            // Lejos, algo más opaco (el disco es más chico en pantalla); el
            // resplandor chico (halo < 1) va más tenue.
            double a = kk * (0.7 + 0.25 * D.Clamp((double)(d / HaloRange), 0.0, 1.0)) * ((s.Halo < 1L) ? 0.6 : 1.0);
            _flyC.SetValues(g.X, g.Y, g.Z, a);
            var o33_ = _glowHalos.Mesh;
            o33_.SetInstanceTransform(i, _flyM);
            o33_.SetInstanceColor(i, _flyC);
        }
        _glowHalos.Node.Visible = any;
    }

    public void _updateFlies(double dt, Vector3 traveler, double k, long maxSwarms)
    {
        if (k < 0.02 || (maxSwarms == 0) || NoFlies)
        {
            if (_flies.Node.Visible)
            {
                _flies.Node.Visible = false;
                _flyHalos.Node.Visible = false;
                _swarms.Clear();
                _activeSwarms.Clear();
                _swarmGlow.Clear();
            }
            return;
        }
        // Una vez por segundo: los enjambres más cercanos (a menos de 35 u).
        if (_now - _swarmPickAt > 1L)
        {
            _swarmPickAt = _now;
            var near = _swarmSpots.Entries.Where((DartMapEntry<long, (Vector3, Vector3)> e) => (((Vector3, Vector3))(object)e.Value).Item1.DistanceToSquared(traveler) < 35L * 35L).ToList();
            near.Sort((DartMapEntry<long, (Vector3, Vector3)> a, DartMapEntry<long, (Vector3, Vector3)> b) => D.Compare((((Vector3, Vector3))(object)a.Value).Item1.DistanceToSquared(traveler), (((Vector3, Vector3))(object)b.Value).Item1.DistanceToSquared(traveler)));
            var o34_ = _activeSwarms;
            o34_.Clear();
            o34_.AddAll(near.Take(maxSwarms).Map((DartMapEntry<long, (Vector3, Vector3)> e) => D.L(e.Key)));
            _swarms.RemoveWhere((long id, FireflySwarm _1) => !_activeSwarms.Contains(id));
            foreach (long id in _activeSwarms)
            {
                var (at, up) = _swarmSpots.Get(id).Value;
                // De 3 a 6 por enjambre (tirada del id).
                _swarms[id] ??= new FireflySwarm(at.Clone(), up.Clone(), id & 0x3FFFFFFF, count: FireflySwarm.CountFor(ChoppingLib.RollOf(id, 17L)));
            }
            _swarmGlow.RemoveWhere((long id, (Vector3, double) _1) => !_swarms.ContainsKey(id));
            _swarmKeys.RemoveWhere((long id, SwarmLightKey _1) => !_swarms.ContainsKey(id));
        }
        _flyNight = k;
        _flies.Node.Visible = true;
        _flyHalos.Node.Visible = true;
        long slot = 0;
        foreach (long id in _activeSwarms)
        {
            var sw = _swarms[id];
            if (sw is null)
            {
                continue;
            }
            sw.Advance(dt, traveler);
            (Vector3, double)? glow = _swarmGlow.Get(id);
            var at = (glow is { } t35_ ? t35_.Item1 : default(Vector3)) ?? new Vector3(default(Vector3.CtorZero));
            _swarmGlow[id] = (at, sw.GlowCenter(at));
            foreach (var f in sw.Flies)
            {
                if (slot >= _fliesMax)
                {
                    break;
                }
                double b = sw.Brightness(f) * k;
                // El punto: chico y cálido.
                var o36_ = _flyM;
                o36_.SetIdentity();
                o36_.SetTranslation(f.Position);
                o36_.ScaleByDouble(0.028, 0.028, 0.028, 1.0);
                _flyC.SetValues(1.0, 0.9, 0.45, b);
                var o37_ = _flies.Mesh;
                o37_.SetInstanceTransform(slot, _flyM);
                o37_.SetInstanceColor(slot, _flyC);
                // Su halo: se lee de lejos.
                double d = f.Position.DistanceTo(_cam);
                _billboard(f.Position, 0.14 + 0.014 * d);
                _flyC.SetValues(1.0, 0.82, 0.35, b * 0.9);
                var o38_ = _flyHalos.Mesh;
                o38_.SetInstanceTransform(slot, _flyM);
                o38_.SetInstanceColor(slot, _flyC);
                slot++;
            }
        }
        _flyM.SetZero();
        for (long i = slot; i < _fliesMax; i++)
        {
            _flies.Mesh.SetInstanceTransform(i, _flyM);
            _flyHalos.Mesh.SetInstanceTransform(i, _flyM);
        }
    }

    /// <summary>
    /// Guijarros y ramas a la escala del viajero (×1,8, `recursos.md`
    /// §2.1): ×1,5 para que se lean sin verse gigantes.
    /// </summary>
    public static double _smallScale(NodeKind k)
    {
        return ((double)(k switch
        {
            var c39_ when ((c39_ == NodeKind.Pebble || c39_ == NodeKind.Flint) || c39_ == NodeKind.Branch) => 1.5,
            _ => 1.0,
        }));
    }

    /// <summary>
    /// Mece las matas de pasto alto cercanas con el mismo viento y reloj
    /// que el prado ([time]: `WorldGame.worldTime`). Inclina la mata con
    /// una cizalla: la base queda y la punta se corre. Solo a menos de
    /// 25 u (lejos no se nota) y a 30 Hz; sin reservas por cuadro.
    /// </summary>
    public void SwayGrass(Vector3 camera, double time)
    {
        if (_now - _swayAt < ((double)1L / 30L))
        {
            return;
        }
        _swayAt = _now;
        var layer = _small[NodeKind.TallGrass];
        if ((layer is null) || layer.Ids.IsEmpty)
        {
            return;
        }
        const double range2 = 625.0;
        // El tope de la mata es más alto que una brizna del prado: se mece un
        // poco más (×1,5) para que acompañe la ola.
        const double k = 4.411764705882352;
        for (long i = 0; i < layer.Ids.Length; i++)
        {
            long id = layer.Ids[i];
            if (layer.Born.ContainsKey(id))
            {
                continue;
            }
            var m = layer.Full[i];
            _swayPos.SetValues(m[12L], m[13L], m[14L]);
            bool near = _swayPos.DistanceToSquared(camera) < range2;
            if (!near)
            {
                if (_swaying.Remove(id))
                {
                    layer.Mesh.SetInstanceTransform(i, m);
                }
                continue;
            }
            _swaying.Add(id);
            _swayUp.SetValues(m[4L], m[5L], m[6L]);
            double s = _swayUp.Length;
            if (s < 1e-9)
            {
                continue;
            }
            _swayUp.Scale(1L / s);
            GrassWind.TipOffset(_swayPos, _swayUp, CloudField.Wind, time, _windTip);
            _swayM.SetFrom(m);
            // Columna Y (el eje de la mata, con su escala) + la punta corrida.
            _swayM[4L] += _windTip.X * k * s;
            _swayM[5L] += _windTip.Y * k * s;
            _swayM[6L] += _windTip.Z * k * s;
            layer.Mesh.SetInstanceTransform(i, _swayM);
        }
    }

    /// <summary>
    /// El objeto [item] sale de [from] (con [up] arriba) y vuela a la mano
    /// (la da [update] cada cuadro). Al llegar late un destello.
    /// </summary>
    public void FlyPickup(string item, Vector3 from, Vector3 up)
    {
        if (_flights.Length >= 6)
        {
            return;
        }
        long id = (-1000000) - (D.Mod(_flightId++, 100000));
        var layer = _dropLayer(item);
        var m = Matrix4.Compose(from, CampViewLib._orient(up), Vector3.All(0.001));
        layer.Add(id, m);
        _flights.Add(new Flight(id, item, layer, from.Clone(), up.Clone()));
    }

    /// <summary>
    /// Avanza los vuelos hacia [hand]. Devuelve cuántos llegaron en este
    /// cuadro (para el gesto, el destello y el sonido).
    /// </summary>
    public long _stepFlights(double dt, Vector3 hand)
    {
        long arrived = 0;
        for (long i = _flights.Length - 1; i >= 0; i--)
        {
            var f = _flights[i];
            f.T += dt;
            var to = hand ?? f.From;
            if (PickupFlight.Done(f.T))
            {
                f.Layer.Remove(f.Id);
                _flights.RemoveAt(i);
                Particles.Glint(to, f.Up);
                if (OnPickupArrived is { } t41_) t41_(f.Item);
                arrived++;
                continue;
            }
            PickupFlight.Position(f.T, f.From, to, f.Up, _flyAt);
            double s = PickupFlight.Scale(f.T) * TravelerBody.Scale * 0.8;
            f.Layer.Move(f.Id, Matrix4.Compose(_flyAt, CampViewLib._orient(f.Up, f.T * 9L), Vector3.All(s)));
        }
        return arrived;
    }

    public NodeKind _kindOf(ResourceNode n)
    {
        return ((n.Kind == NodeKind.Pebble) && Yields.IsFlint(ChoppingLib.RollOf(n.Id, 2L))) ? NodeKind.Flint : n.Kind;
    }

    /// <summary>Los tocones usan ids negativos para no chocar con los de troncos.</summary>
    public static long _stumpKey(long treeId)
    {
        return (-1) - treeId;
    }

    public SceneryLogs _logsLit
    {
        get
        {
            var r = SceneryRenderer.Current;
            if (!D.Identical(r, _sceneryLogsOf))
            {
                if (_sceneryLogs is { } t42_) t42_.Dispose();
                _sceneryLogs = (r is null) ? (SceneryLogs)(null) : (SceneryLogs)(new SceneryLogs(r.Cuts.Material, Root));
                _sceneryLogsOf = r;
                // Lo puesto con el material anterior se vuelve a poner.
                _logPose.Clear();
                _stumps.Clear();
            }
            return _sceneryLogs;
        }
    }

    public bool _logHas(long id)
    {
        return (_logsLit is { } t43_ ? t43_.Has(id) : default(bool?)) ?? _logs.Has(id);
    }

    public void _logPut(long id, Matrix4 m, Vector4 color = null)
    {
        var lit = _logsLit;
        if (lit is null)
        {
            if (_logs.Has(id))
            {
                _logs.Move(id, m);
            }
            else
            {
                _logs.Add(id, m, color: color);
            }
            return;
        }
        if (_logs.Has(id))
        {
            _logs.Remove(id);
        }
        lit.Put(id, m, tone: D.AlsoIf((color is { } t45_ ? t45_.Rgb.Clone() : default(Vector3)), o44_ => { o44_.Divide(SceneryLogsLib.LogBark); }));
    }

    public void _logRemove(long id)
    {
        if (_sceneryLogs is { } t46_) t46_.Remove(id);
        if (_logs.Has(id))
        {
            _logs.Remove(id);
        }
    }

    /// <summary>
    /// Pone el tronco [id] con su eje [axis] centrado en [center] (si no
    /// se movió, no hace nada). Si es un árbol que se acaba de talar
    /// ([falling]), lo que cae es **el mismo árbol** (`recursos.md` §5.11): su
    /// copia cortada sigue la pose del tronco y la copa se deshace al tocar
    /// el suelo; el tronco genérico solo queda para los ya caídos de antes.
    /// [fade]: el fundido de salida del que nadie tocó (1 entero … 0;
    /// `rendimiento.md` §9.6), en escala como el de entrada.
    /// </summary>
    public void ShowLog(long id, Vector3 center, Vector3 axis, LogRecord log, bool falling = false, double fade = 1.0)
    {
        double length = log.Length;
        if ((falling || _logTree.ContainsKey(id)) && _treeTop(id, log, center, axis, length, fade: fade))
        {
            _logRemove(id);
            _logPose[id] = (center.Clone(), axis.Clone());
            return;
        }
        (Vector3, Vector3)? last = _logPose.Get(id);
        if ((last is not null) && (D.Eq(last.Value.Item1, center)) && (D.Eq(last.Value.Item2, axis)) && ((_logFade.Get(id) ?? 1.0) == fade))
        {
            return;
        }
        _logPose[id] = (center.Clone(), axis.Clone());
        if (fade < 1L)
        {
            _logFade[id] = fade;
        }
        else
        {
            _logFade.RemoveOrNull(id);
        }
        double k = System.Math.Max(fade, 0.001);
        var m = Matrix4.Compose(center, Quaternion.FromTwoVectors(CampViewLib._y, axis.Normalized()), Vector3.Create(log.Foot * k, length * k, log.Foot * k));
        if (_logsLit is { } lit)
        {
            _logRemove(id);
            lit.Put(id, m, tone: SceneryLogs.BarkOf(log.Species), taper: log.Top / System.Math.Max(log.Foot, 1e-6));
            return;
        }
        _logPut(id, m);
    }

    public void RemoveLog(long id)
    {
        _logPose.RemoveOrNull(id);
        _logFade.RemoveOrNull(id);
        _logRemove(id);
        long? tree = _logTree.RemoveOrNull(id);
        if (tree is not null)
        {
            if (SceneryRenderer.Current is { } t47_) t47_.Cuts.DropTop(tree.Value);
            _topFrom.RemoveOrNull(tree.Value);
        }
    }

    /// <summary>
    /// Lo de arriba del árbol cortado sigue al tronco [id]. False si no hay
    /// copia (un tronco de antes, o el árbol no está cargado).
    /// </summary>
    public bool _treeTop(long id, LogRecord l, Vector3 center, Vector3 axis, double length, double fade = 1.0)
    {
        var cuts = (SceneryRenderer.Current is { } t48_ ? t48_.Cuts : default(TreeCutView));
        if ((cuts is null) || l.Short)
        {
            return false;
        }
        long tree = l.Tree;
        if (!cuts.HasTop(tree))
        {
            // Recién talado (cae ahora): se parte la copia por la grieta.
            var fall = l.Fall;
            if ((fall is null) || l.Settled || _topFrom.ContainsKey(tree))
            {
                return false;
            }
            var from2 = l.Center - (l.Axis * (length / 2L));
            var up2 = l.Axis.Normalized();
            if (!cuts.Fell(tree, sideWorld: fall, cutPoint: from2, radiusWorld: l.Foot / LogShape.Of(l.Species).Foot, bites: _bitesOf(up2, l.Bites), stem: length))
            {
                return false;
            }
            _topFrom[tree] = (from2, up2);
        }
        (Vector3, Vector3)? origin = _topFrom.Get(tree);
        if (origin is null)
        {
            return false;
        }
        _logTree[id] = tree;
        var (from, up) = origin.Value;
        var bottom = center - (axis.Normalized() * (length / 2L));
        cuts.PoseTop(tree, from, up, bottom, axis, fade: fade, fadeCenter: center);
        // La copa toca el suelo (o el tronco ya está tendido): «pum», se
        // deshace en un estallido de hojas y queda solo el tronco
        // (`recursos.md` §5.11.1). Las hojas que se recogen son el botín.
        if (!_landedAt.ContainsKey(tree))
        {
            (Vector3 Center, double Radius)? crown = cuts.Crown(tree);
            bool down = axis.Normalized().Dot(up) < 0.35;
            if ((crown is not null) && (!down))
            {
                var dir = crown.Value.Center.Normalized();
                double above = crown.Value.Center.Length - SurfaceRadius(dir);
                down = above < crown.Value.Radius * 0.6;
            }
            if (down)
            {
                _landedAt[tree] = _now;
                if (crown is not null)
                {
                    var up2 = crown.Value.Center.Normalized();
                    var o49_ = Particles;
                    o49_.Leaves(crown.Value.Center, crown.Value.Radius * 0.7, up2, 14L);
                    o49_.Chips(crown.Value.Center, up2, up2, color: Vector3.Create(0.3, 0.5, 0.2), count: 24L, speed: 1.2, size: 3.5);
                }
                // Queda el mismo tronco sin ramas ni hojas (§5.11.7). Sin él (un
                // fuste que no se dejó separar), el genérico de su medida.
                if (!cuts.Strip(tree))
                {
                    cuts.DropTop(tree);
                    return false;
                }
                cuts.PoseTop(tree, from, up, bottom, axis, fade: fade, fadeCenter: center);
            }
        }
        return true;
    }

    public IEnumerable<long> LogIds
    {
        get => _logPose.Keys;
    }

    public void SyncStumps(DartMap<long, Felled> stumps)
    {
        var cuts = (SceneryRenderer.Current is { } t50_ ? t50_.Cuts : default(TreeCutView));
        foreach (long id in _stumps.ToList())
        {
            if (!stumps.ContainsKey(id))
            {
                _stumps.Remove(id);
                _logRemove(_stumpKey(id));
                if (cuts is { } t51_) t51_.DropStump(id);
            }
        }
        foreach (var e in stumps.Entries)
        {
            // El tocón de la misma malla (§5.11), si lo hay; si no, el genérico.
            if ((cuts is not null) && cuts.HasStump(D.L(e.Key)))
            {
                if (_stumps.Add(D.L(e.Key)) || _logHas(_stumpKey(D.L(e.Key))))
                {
                    _logRemove(_stumpKey(D.L(e.Key)));
                }
                continue;
            }
            if (!_stumps.Add(D.L(e.Key)))
            {
                continue;
            }
            var f = ((Felled)(object)e.Value);
            double h = f.CutHeight;
            _logPut(_stumpKey(D.L(e.Key)), Matrix4.Compose(f.Base + (f.Up * ((h / 2L) - 0.01)), CampViewLib._orient(f.Up), Vector3.Create(f.Radius, h, f.Radius)), color: f.Burned ? (Vector4)(Vector4.Create(0.16, 0.13, 0.11, 1.0)) : (Vector4)(null));
        }
    }

    /// <summary>Las mordidas de un árbol con su arriba [up], para `TreeCutView`.</summary>
    public static DartList<(double Depth, double Height, Vector3 Side)> _bitesOf(Vector3 up, DartList<(double Angle, double Depth, double Height)> bites)
    {
        return D.Build(new DartList<(double Depth, double Height, Vector3 Side)>(), l52_ =>
        {
            foreach ((double Angle, double Depth, double Height) b in bites)
            {
                l52_.Add((Depth: b.Depth, Height: b.Height, Side: WorldAuthorityLib.DirAt(up, b.Angle)));
            }
        });
    }

    /// <summary>
    /// Los árboles golpeados y sus grietas (`golpes_reales.md` §2), donde
    /// entró el filo de cada golpe.
    /// </summary>
    public void SyncNotches(DartMap<long, (DartList<(double Angle, double Depth, double Height)> Bites, double Depth, double Height, long Hits, ResourceNode Node, double Side)> m)
    {
        // Las grietas se tallan en el mismo tronco (`recursos.md` §5.11). La
        // cuña oscura y la franja de cubitos de antes solo quedan si no hay
        // copia.
        var cuts = (SceneryRenderer.Current is { } t53_ ? t53_.Cuts : default(TreeCutView));
        if (cuts is not null)
        {
            foreach (long id in _notched.ToList())
            {
                if (m.ContainsKey(id))
                {
                    continue;
                }
                // Curada (60 s sin golpes): vuelve el árbol de la escenografía.
                // Talada (ya tiene tocón: `syncStumps` va antes): la copia sigue,
                // y la parte el tronco que cae (`showLog`).
                _notched.Remove(id);
                if (_stumps.Contains(id) || _topFrom.ContainsKey(id))
                {
                    continue;
                }
                cuts.Forget(id);
            }
            var rest = new DartMap<long, (DartList<(double Angle, double Depth, double Height)> Bites, double Depth, double Height, long Hits, ResourceNode Node, double Side)>();
            foreach (var e in m.Entries)
            {
                var n = (((DartList<(double Angle, double Depth, double Height)> Bites, double Depth, double Height, long Hits, ResourceNode Node, double Side))(object)e.Value).Node;
                long? before = _notchHits.Get(D.L(e.Key));
                if (cuts.Notch(D.L(e.Key), _bitesOf(n.Up, (((DartList<(double Angle, double Depth, double Height)> Bites, double Depth, double Height, long Hits, ResourceNode Node, double Side))(object)e.Value).Bites), radiusWorld: n.TrunkRadius * n.Scale))
                {
                    _notched.Add(D.L(e.Key));
                    // Lo que salta del corte: astillas claras.
                    if ((before is not null) && (((DartList<(double Angle, double Depth, double Height)> Bites, double Depth, double Height, long Hits, ResourceNode Node, double Side))(object)e.Value).Hits > before.Value)
                    {
                        (double Angle, double Depth, double Height) b = (((double Angle, double Depth, double Height))(object)(((DartList<(double Angle, double Depth, double Height)> Bites, double Depth, double Height, long Hits, ResourceNode Node, double Side))(object)e.Value).Bites.Last);
                        var dir = WorldAuthorityLib.DirAt(n.Up, b.Angle);
                        double r = n.TrunkRadius * n.Scale;
                        Particles.Chips(n.Base + (n.Up * b.Height) + (dir * r), dir, n.Up, color: _woodLight.Rgb, count: 3L, speed: 0.6, size: D.Clamp((double)((0.3 * r) / 0.009), 1.0, 4.0));
                    }
                    _notchHits[D.L(e.Key)] = (((DartList<(double Angle, double Depth, double Height)> Bites, double Depth, double Height, long Hits, ResourceNode Node, double Side))(object)e.Value).Hits;
                }
                else
                {
                    rest[D.L(e.Key)] = (((DartList<(double Angle, double Depth, double Height)> Bites, double Depth, double Height, long Hits, ResourceNode Node, double Side))(object)e.Value);
                }
            }
            _notchHits.RemoveWhere((long id, long _1) => !m.ContainsKey(id));
            m = rest;
        }
        foreach (long id in _notches.Ids.ToList())
        {
            if (!m.ContainsKey(id))
            {
                _notches.Remove(id);
            }
        }
        foreach (var e in m.Entries)
        {
            var n = (((DartList<(double Angle, double Depth, double Height)> Bites, double Depth, double Height, long Hits, ResourceNode Node, double Side))(object)e.Value).Node;
            double r = n.TrunkRadius * n.Scale;
            var dir = WorldAuthorityLib.DirAt(n.Up, (((DartList<(double Angle, double Depth, double Height)> Bites, double Depth, double Height, long Hits, ResourceNode Node, double Side))(object)e.Value).Side);
            double depth = (0.15 + 0.85 * (((DartList<(double Angle, double Depth, double Height)> Bites, double Depth, double Height, long Hits, ResourceNode Node, double Side))(object)e.Value).Depth) * r;
            // La cuña mira hacia afuera del tronco, del lado de los golpes.
            var frame = Matrix3.Columns(D.Also(n.Up.Cross(dir), o54_ => { o54_.Normalize(); }), n.Up, dir);
            var mat = Matrix4.Compose(n.Base + (n.Up * (((DartList<(double Angle, double Depth, double Height)> Bites, double Depth, double Height, long Hits, ResourceNode Node, double Side))(object)e.Value).Height) + (dir * (r - depth)), Quaternion.FromRotation(frame), Vector3.Create(r * 1.1, r * 0.9, depth * 1.05));
            if (_notches.Has(D.L(e.Key)))
            {
                _notches.Move(D.L(e.Key), mat);
            }
            else
            {
                _notches.Add(D.L(e.Key), mat);
            }
        }
        _syncBand(m);
    }

    /// <summary>
    /// Piedras a medio picar (`recursos.md` §5.12): id → el lado (en el
    /// mundo) de cada lasca, en orden. Cada lasca nueva suelta lascas
    /// claras de piedra fresca.
    /// </summary>
    public void SyncRocks(DartMap<long, (Vector3 At, DartList<Vector3> Sides)> m)
    {
        var breaks = (SceneryRenderer.Current is { } t55_ ? t55_.Breaks : default(RockBreakView));
        if (breaks is null)
        {
            return;
        }
        foreach (long id in _chipped.Keys.ToList())
        {
            if (m.ContainsKey(id))
            {
                continue;
            }
            _chipped.RemoveOrNull(id);
            // Partida: los pedazos siguen hasta que se van solos.
            if (!breaks.Breaking(id))
            {
                breaks.Forget(id);
            }
        }
        foreach (var e in m.Entries)
        {
            long? before = _chipped.Get(D.L(e.Key));
            if (!breaks.Chip(D.L(e.Key), (((Vector3 At, DartList<Vector3> Sides))(object)e.Value).Sides))
            {
                continue;
            }
            long n = (((Vector3 At, DartList<Vector3> Sides))(object)e.Value).Sides.Length;
            if ((before is not null) && n > before.Value && n > 0)
            {
                var dir = ((Vector3)(object)(((Vector3 At, DartList<Vector3> Sides))(object)e.Value).Sides.Last);
                var up = (((Vector3 At, DartList<Vector3> Sides))(object)e.Value).At.Normalized();
                var c = (breaks.StoneColor(D.L(e.Key)) ?? Vector3.All(0.45)) * RockBreaker.FreshTone;
                Particles.Chips((((Vector3 At, DartList<Vector3> Sides))(object)e.Value).At, dir, up, color: c, count: 6L, speed: 0.8, size: 2.5);
                Particles.Dust((((Vector3 At, DartList<Vector3> Sides))(object)e.Value).At, up);
            }
            _chipped[D.L(e.Key)] = n;
        }
    }

    /// <summary>
    /// La piedra [id] se parte (`recursos.md` §5.12): pedazos con física,
    /// polvo y lascas.
    /// </summary>
    public void BreakRock(long id, DartList<Vector3> sides)
    {
        var breaks = (SceneryRenderer.Current is { } t56_ ? t56_.Breaks : default(RockBreakView));
        var at = (breaks is { } t57_ ? t57_.Shatter(id, sides) : default(Vector3));
        _chipped.RemoveOrNull(id);
        if (at is null)
        {
            return;
        }
        var up = at.Normalized();
        var c = breaks.StoneColor(id) ?? Vector3.All(0.45);
        var o58_ = Particles;
        o58_.Dust(at, up);
        o58_.Chips(at, up, up, color: c, count: 12L, speed: 1.1, size: 3.0);
    }

    /// <summary>
    /// 12 × 3 columnas alrededor del tronco a la altura del tajo. Cada una
    /// muestra cuántas capas faltan: 0 corteza (apenas saliente), 1 madera
    /// clara un poco hundida, 2 madera oscura al ras del corte. Al subir de
    /// estado salta un cubito de astilla. Solo se rehace al cambiar la
    /// hondura (en cada golpe), no por cuadro.
    /// </summary>
    public void _syncBand(DartMap<long, (DartList<(double Angle, double Depth, double Height)> Bites, double Depth, double Height, long Hits, ResourceNode Node, double Side)> m)
    {
        foreach (long id in _bandDepth.Keys.ToList())
        {
            if (m.ContainsKey(id))
            {
                continue;
            }
            _bandDepth.RemoveOrNull(id);
            for (long c = 0; c < NotchVoxels.Around * NotchVoxels.Rows; c++)
            {
                _voxels.Remove((D.Shl(id, 6)) | c);
                _bandState.RemoveOrNull((D.Shl(id, 6)) | c);
            }
        }
        foreach (var e in m.Entries)
        {
            double depth = (((DartList<(double Angle, double Depth, double Height)> Bites, double Depth, double Height, long Hits, ResourceNode Node, double Side))(object)e.Value).Depth;
            bool first = !_bandDepth.ContainsKey(D.L(e.Key));
            if ((!first) && (_bandDepth.Get(D.L(e.Key)) == depth))
            {
                continue;
            }
            _bandDepth[D.L(e.Key)] = depth;
            var n = (((DartList<(double Angle, double Depth, double Height)> Bites, double Depth, double Height, long Hits, ResourceNode Node, double Side))(object)e.Value).Node;
            double r = n.TrunkRadius * n.Scale;
            double side = (((DartList<(double Angle, double Depth, double Height)> Bites, double Depth, double Height, long Hits, ResourceNode Node, double Side))(object)e.Value).Side;
            for (long row = 0; row < NotchVoxels.Rows; row++)
            {
                for (long a = 0; a < NotchVoxels.Around; a++)
                {
                    long state = 0;
                    for (long l = 0; l < NotchVoxels.Layers; l++)
                    {
                        if (NotchVoxels.Missing(NotchVoxels.Index(a, row, l), depth, side, D.L(e.Key)))
                        {
                            state++;
                        }
                    }
                    long col = row * NotchVoxels.Around + a;
                    long id = (D.Shl(D.L(e.Key), 6)) | col;
                    long before = _bandState.Get(id) ?? 0;
                    _bandState[id] = state;
                    if ((!first) && (state == before) && _voxels.Has(id))
                    {
                        continue;
                    }
                    // Radio de adentro y de afuera según lo que falta.
                    var (lo, hi) = (((double, double))(state switch
                    {
                        0 => (0.9, 1.08),
                        1 => (0.86, 1.02),
                        _ => (0.8, 1.0),
                    }));
                    var dir = WorldAuthorityLib.DirAt(n.Up, NotchVoxels.AngleOf(NotchVoxels.Index(a, row, 0L)));
                    var at = n.Base + (n.Up * ((((DartList<(double Angle, double Depth, double Height)> Bites, double Depth, double Height, long Hits, ResourceNode Node, double Side))(object)e.Value).Height + (row - 1) * 0.45 * r)) + (dir * (((lo + hi) / 2L) * r));
                    var frame = Matrix3.Columns(D.Also(n.Up.Cross(dir), o60_ => { o60_.Normalize(); }), n.Up, dir);
                    var mat = Matrix4.Compose(at, Quaternion.FromRotation(frame), Vector3.Create(0.52 * r, 0.45 * r, (hi - lo) * r));
                    Vector4 color = ((Vector4)(state switch
                    {
                        0 => _bark,
                        1 => _woodLight,
                        _ => _woodDark,
                    }));
                    if (_voxels.Has(id))
                    {
                        var o62_ = _voxels;
                        o62_.Move(id, mat);
                        o62_.Color(id, color);
                    }
                    else
                    {
                        _voxels.Add(id, mat, fadeFrom: _now, color: color);
                    }
                    if ((!first) && state > before)
                    {
                        // El cubito que se va salta como astilla grande.
                        Particles.Chips(at + (dir * (0.1 * r)), dir, n.Up, color: ((state == 1) ? _bark : _woodLight).Rgb, count: 1L, speed: 0.5, size: D.Clamp((double)((0.3 * r) / 0.009), 1.0, 4.0));
                    }
                }
            }
        }
    }

    // ── Objetos sueltos (una tanda por objeto) ─────────────────────────
    public Layer _dropLayer(string item)
    {
        return (_drops[item] ??= ((System.Func<Layer>)(() =>
        {
            var l = new Layer(CampViewLib._geo(ResourceMeshes.Item(item)), _lit);
            Root.Add(l.Node);
            return l;
        }))());
    }

    public void SyncDrops(DartMap<long, DropRecord> drops, Vector3 near, double radius)
    {
        double r2 = radius * radius;
        foreach (long id in _dropItem.Keys.ToList())
        {
            var d = drops[id];
            if ((d is null) || d.Position.DistanceToSquared(near) > r2)
            {
                _drops[_dropItem.Remove(id)].Remove(id);
                _dropSims.Remove(id);
            }
        }
        foreach (var d in drops.Values)
        {
            if (_dropItem.ContainsKey(d.Id) || d.Position.DistanceToSquared(near) > r2)
            {
                continue;
            }
            _dropItem[d.Id] = d.Item;
            _dropLayer(d.Item).Add(d.Id, Matrix4.Translation(d.Position));
            // Nada flota (§6.1): lo recién soltado sale con impulso y cae; lo
            // que ya estaba (al cargar o al llegar de lejos) solo cae al suelo.
            _dropSims[d.Id] = (_dropsPrimed && (!_dropFar.Contains(d.Id))) ? DropFall.Thrown(d.Position, d.Id) : DropFall.Resting(d.Position);
        }
        var o63_ = _dropFar;
        o63_.Clear();
        o63_.AddAll(D.Build(new DartList<long>(), l64_ =>
        {
            foreach (var d in drops.Values)
            {
                if (!_dropItem.ContainsKey(d.Id))
                {
                    l64_.Add(d.Id);
                }
            }
        }));
        _dropsPrimed = true;
    }

    /// <summary>
    /// Dónde se ve el suelto [id] (donde cayó, §6.1); null si no se dibuja.
    /// El imán de recoger mide desde aquí (§6.2).
    /// </summary>
    public Vector3 DropShownAt(long id)
    {
        return (_dropSims[id] is { } t65_ ? t65_.Position : default(Vector3));
    }

    /// <summary>
    /// Caen, rebotan y se apoyan (§6.1); [pull] los que vuelan hacia el
    /// jugador. Quietos, no giran ni flotan: solo brillan.
    /// [age]: la hora del mundo, para el fundido de salida (§9.6).
    /// </summary>
    public void AnimateDrops(DartMap<long, DropRecord> drops, DartMap<long, Vector3> pull, double age)
    {
        _dropAcc = System.Math.Min(_dropAcc + (_now - _dropAt), 0.1);
        _dropAt = _now;
        const double step = 0.008333333333333333;
        while (_dropAcc >= step)
        {
            _dropAcc -= step;
            foreach (var f in _dropSims.Values)
            {
                f.Step(step, SurfaceRadius);
                if (f.BouncedNow)
                {
                    Particles.Dust(f.Position, f.Position.Normalized());
                }
            }
        }
        // En el agua manda el agua (`water.md` §12.11): flota y lo lleva la
        // corriente, o se hunde; al salir vuelve a caer.
        System.Func<long, Vector3> afloat = DropAfloat;
        if (afloat is not null)
        {
            _dropSims.ForEach((long id, DropFall f) =>
            {
                var at = afloat(id);
                if (at is not null)
                {
                    f.Position.SetFrom(at);
                    f.Velocity.SetZero();
                    f.Asleep = true;
                    _dropWet.Add(id);
                }
                else if (_dropWet.Remove(id))
                {
                    f.Asleep = false;
                }
            });
        }
        _dropItem.ForEach((long id, string item) =>
        {
            var d = drops[id];
            if (d is null)
            {
                return;
            }
            var f = _dropSims[id];
            var at = (pull[id] ?? (f is { } t66_ ? t66_.Position : default(Vector3))) ?? d.Position;
            var up = at.Normalized();
            double lift = _dropLift.PutIfAbsent(item, () => System.Math.Max(0.0, -ResourceMeshes.Item(item).Bounds.Min.Y) * 1.6);
            var o68_ = _tmp;
            o68_.SetFrom(at);
            o68_.AddScaled(up, lift - ((f is null) ? (double)(0L) : (double)(DropFall.Radius)));
            // Lo que vuela a la mano no se funde.
            double k = pull.ContainsKey(id) ? 1.0 : System.Math.Max(WorldChanges.FadeOf(d.Touched, age), 0.001);
            _drops[item].Move(id, Matrix4.Compose(_tmp, CampViewLib._orient(up, id * 2.39 + ((f is { } t69_ ? ((double?)t69_.Angle) : default(double?)) ?? 0L)), Vector3.All(1.6 * k)));
        });
    }

    // ── Fogatas y lechos ───────────────────────────────────────────────
    public void SyncPlaced(DartMap<long, PlacedRecord> placed)
    {
        foreach (long id in _placedIds.ToList())
        {
            if (placed.ContainsKey(id))
            {
                continue;
            }
            _placedIds.Remove(id);
            _fires.Remove(id);
            _beds.Remove(id);
            _traps.Remove(id);
            if (_fireAt.Remove(id) is not null)
            {
                _pools.Remove(id);
            }
        }
        foreach (var p in placed.Values)
        {
            if (!_placedIds.Add(p.Id))
            {
                continue;
            }
            var m = Matrix4.Compose(p.Position, CampViewLib._orient(p.Up, p.Yaw), Vector3.All(1.0));
            if (p.Type == Items.Fogata)
            {
                _fires.Add(p.Id, m, fadeFrom: _now);
                _fireAt[p.Id] = new Fire(p.Id, p.Position, p.Up);
                // Sin charco plano: la alumbra una luz de verdad (§9.2).
            }
            else if (p.Type == Items.Trampa)
            {
                // Trampa (fase 8): sin sombra, es chica.
                _traps.Add(p.Id, m, fadeFrom: _now);
            }
            else
            {
                _beds.Add(p.Id, m, fadeFrom: _now);
            }
            Particles.Dust(p.Position, p.Up);
        }
    }

    /// <summary>
    /// Charco de luz (§9.2): disco plano de radio 1 con alfa que baja al
    /// borde; cada fuego es una instancia escalada y orientada a su arriba.
    /// </summary>
    public static MeshGeometry _poolGeo()
    {
        (DartList<double> Col, DartList<long> Idx, DartList<double> Pos) disk = ResourceMeshes.LightPool(16L);
        var normals = D.Build(new DartList<double>(), l70_ =>
        {
            for (long k = 0; k < disk.Pos.Length; k += 3L)
            {
                l70_.AddAll(DartList<double>.Of(new double[] { 0.0, 1.0, 0.0 }));
            }
        });
        return MeshGeometry.FromArrays(positions: DartTyped.Float32ListFromList(disk.Pos), normals: DartTyped.Float32ListFromList(normals), colors: DartTyped.Float32ListFromList(disk.Col), indices: disk.Idx, bounds: new Aabb3(default(Aabb3.CtorMinMax), Vector3.Create(-1.0, -0.1, -1.0), Vector3.Create(1.0, 0.1, 1.0)), retainCpuData: false);
    }

    /// <summary>
    /// Pinta la luz de la mano con [c]: lo lleva a que el canal más fuerte
    /// valga 1 (el tono saturado, sin lavarse a blanco); el halo, igual y
    /// translúcido.
    /// </summary>
    public void TintOrb(Vector3 c)
    {
        double m = System.Math.Max(1e-3, System.Math.Max(c.X, System.Math.Max(c.Y, c.Z)));
        double r = c.X / m;
        double g = c.Y / m;
        double b = c.Z / m;
        // El centro un poco más claro (se aclara hacia blanco un 25 %).
        _orbMat.BaseColorFactor.SetValues(r + (1L - r) * 0.25, g + (1L - g) * 0.25, b + (1L - b) * 0.25, 0.95);
        _orbHaloMat.BaseColorFactor.SetValues(r, g, b, 0.3);
    }

    public Node BodyItem(string id)
    {
        return _bodyItems.PutIfAbsent(id, () =>
        {
            var arrays = ResourceMeshes.InHand(id);
            if (arrays is null)
            {
                return null;
            }
            return _withBucketWater(id, D.Also(new Node(name: $"cuerpo-{id}", mesh: new Mesh(CampViewLib._geo(arrays), _lit)), o71_ =>
            {
                o71_.ShadowCastingMode = ShadowCastingMode.Off;
                o71_.Layers = CampViewLib.NoReflection;
            }));
        });
    }

    public Node _withBucketWater(string id, Node item)
    {
        if (id != LiquidItems.BaldeAgua)
        {
            return item;
        }
        var w = new Node(name: "agua-balde", mesh: new Mesh(CampViewLib._geo(ResourceMeshes.BucketWater()), _lit));
        w.ShadowCastingMode = ShadowCastingMode.Off;
        w.Layers = CampViewLib.NoReflection;
        w.Position = Vector3.Create(0.0, -ResourceMeshes.BucketWaterAt, 0.0);
        item.Add(w);
        _bucketWaters[w] = new BucketSlosh();
        return item;
    }

    /// <summary>
    /// Mueve el agua de los baldes llenos que se ven: chapotea con la mano
    /// y queda casi nivelada con el mundo ([up]).
    /// </summary>
    public void SloshBuckets(double dt, Vector3 up)
    {
        foreach (var it72_ in _bucketWaters.Entries)
        {
            var w = it72_.Key;
            var slosh = it72_.Value;
            var item = w.Parent;
            if ((item is null) || (item.Parent is null))
            {
                continue;
            }
            var g = item.GlobalTransform;
            var cx = Vector3.Create(g[0L], g[1L], g[2L]);
            var cy = Vector3.Create(g[4L], g[5L], g[6L]);
            var cz = Vector3.Create(g[8L], g[9L], g[10L]);
            if (cx.Length2 < 1e-14 || cy.Length2 < 1e-14 || cz.Length2 < 1e-14)
            {
                continue;
            }
            cx.Normalize();
            cy.Normalize();
            cz.Normalize();
            slosh.Step(dt, g.Transformed3(Vector3.Create(0.0, -ResourceMeshes.BucketWaterAt, 0.0)), up);
            var n = slosh.SurfaceNormal(cy, up);
            var local = Vector3.Create(n.Dot(cx), n.Dot(cy), n.Dot(cz));
            local.Normalize();
            w.Rotation = Quaternion.FromTwoVectors(Vector3.Create(0.0, 1.0, 0.0), local);
        }
    }

    /// <summary>
    /// El arco del cuerpo en 3.ª persona (`combate.md` §18.17): la madera
    /// con el agarre en el origen, la cuerda en dos tramos (cilindros de alto
    /// 1) y la flecha montada.
    /// Uno por tier: la madera con sus refuerzos (§5.0.2).
    /// </summary>
    public Node BodyBowFor(string id)
    {
        return _bodyBows.PutIfAbsent(id, () =>
        {
            var o73_ = new Node(name: $"arco-cuerpo-{id}", mesh: new Mesh(CampViewLib._geo(ResourceMeshes.BowLimbs(null, BowTiers.Of(id))), _lit));
            o73_.ShadowCastingMode = ShadowCastingMode.Off;
            o73_.Layers = CampViewLib.NoReflection;
            return o73_;
        });
    }

    /// <summary>El modelo de vista de [id] (null si no se empuña).</summary>
    public Node HeldView(string id)
    {
        return _heldViews.PutIfAbsent(id, () =>
        {
            var arrays = ResourceMeshes.InHand(id);
            if (arrays is null)
            {
                return null;
            }
            return _withBucketWater(id, D.Also(new Node(name: $"vista-{id}", mesh: new Mesh(CampViewLib._geo(arrays), _lit)), o74_ =>
            {
                o74_.ShadowCastingMode = ShadowCastingMode.Off;
                o74_.Layers = CampViewLib.NoReflection;
                o74_.Scale = Vector3.All(TravelerBody.Scale);
            }));
        });
    }

    public void _buildTools()
    {
        var axe = CampViewLib._geo(ResourceMeshes.Axe());
        var torch = CampViewLib._geo(ResourceMeshes.Torch());
        Node tool(string name, MeshGeometry g, Material m)
        {
            var o75_ = new Node(name: name, mesh: new Mesh(g, m));
            o75_.ShadowCastingMode = ShadowCastingMode.Off;
            o75_.Layers = CampViewLib.NoReflection;
            return o75_;
        }
        var o76_ = tool("hacha", axe, _lit);
        o76_.Position = Vector3.Create(0.0, -0.044, 0.0);
        o76_.Visible = false;
        AxeInHand = o76_;
        var o77_ = tool("antorcha", torch, _lit);
        o77_.Position = Vector3.Create(0.0, -0.044, 0.0);
        o77_.Rotation = Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), System.Math.PI);
        o77_.Visible = false;
        TorchInHand = o77_;
        var o78_ = new Node(name: "llama");
        o78_.Position = Vector3.Create(0.0, -0.09, 0.0);
        TorchFlameAnchor = o78_;
        TorchInHand.Add(TorchFlameAnchor);
        foreach (var id in new[] { Items.Hacha, ToolTiers.HachaRoca, ToolTiers.HachaCobre, ToolTiers.HachaHierro })
        {
            var g = CampViewLib._geo(ResourceMeshes.Axe(id));
            _axeMeshes[id] = new Mesh(g, _lit);
            var o79_ = tool(HandView.ViewName("hacha-vista", id), g, _lit);
            o79_.Scale = Vector3.All(TravelerBody.Scale);
            _axeViews[id] = o79_;
        }
        var o80_ = tool("antorcha-vista", torch, _lit);
        o80_.Scale = Vector3.All(TravelerBody.Scale);
        HandTorch = o80_;
    }

    public void ShowGhost(string type, Vector3 at, Vector3 up, double yaw, bool ok)
    {
        if (type is null)
        {
            if (_ghost is not null)
            {
                Root.Remove(_ghost);
            }
            _ghost = null;
            _ghostType = null;
            return;
        }
        if ((_ghost is null) || (_ghostType != type) || (_ghostOk != ok))
        {
            if (_ghost is not null)
            {
                Root.Remove(_ghost);
            }
            MeshArrays mesh = (type == Items.Fogata) ? ResourceMeshes.Campfire() : (TreeSeeds.SpeciesOf(type) is not null) ? ResourceMeshes.Sprout() : ResourceMeshes.Bed();
            var o81_ = new Node(name: "fantasma", mesh: new Mesh(CampViewLib._geo(mesh), ok ? _ghostGood : _ghostBad));
            o81_.ShadowCastingMode = ShadowCastingMode.Off;
            o81_.Layers = CampViewLib.NoReflection;
            _ghost = o81_;
            Root.Add(_ghost);
            _ghostType = type;
            _ghostOk = ok;
        }
        var o82_ = _ghost;
        o82_.Position = at;
        o82_.Rotation = CampViewLib._orient(up, yaw);
        o82_.Scale = Vector3.All((TreeSeeds.SpeciesOf(type) is not null) ? ResourceMeshes.SproutScale : 1.0);
    }

    /// <summary>Avanza lo visual: fundidos, fuego, partículas. [night] 0..1.</summary>
    public void Update(double dt, Vector3 camera, double night, Vector3 torchAt = null, Vector3 torchUp = null, Vector3 torchLean = null)
    {
        _now += dt;
        _cam.SetFrom(camera);
        // Los árboles cuya copa ya estalló: se olvidan al rato.
        _landedAt.RemoveWhere((long _1, double at) => _now - at > 5L);
        // Los pedazos de las piedras partidas (§5.12).
        if (SceneryRenderer.Current is { } t83_) t83_.Breaks.Update(dt, SurfaceRadius);
        foreach (var l in _small.Values)
        {
            l.Fade(_now);
        }
        _fires.Fade(_now);
        _voxels.Fade(_now);
        ArrivedPickups = _stepFlights(dt, PickupHand);
        _beds.Fade(_now);
        // Fuego de las fogatas cercanas (lejos no se emite nada).
        foreach (var f in _fireAt.Values)
        {
            if (f.At.DistanceToSquared(camera) > 60L * 60L)
            {
                continue;
            }
            f.Emit += dt * FireLook.FlamesPerSecond;
            while (f.Emit >= 1L)
            {
                f.Emit -= 1L;
                Particles.Flame(f.At + (f.Up * 0.012), f.Up, 1.0);
            }
            f.SparkT += dt;
            if (f.SparkT > 0.25)
            {
                f.SparkT = 0.0;
                Particles.Spark(f.At + (f.Up * 0.03), f.Up, 1.0);
            }
            f.SmokeT += dt;
            if (f.SmokeT > 0.35)
            {
                f.SmokeT = 0.0;
                Particles.Smoke(f.At + (f.Up * 0.08), f.Up);
            }
        }
        if ((torchAt is not null) && (torchUp is not null))
        {
            // Llama más grande y más brillante, para que se vea de día (§7.3).
            _torchEmit += dt * 42L;
            while (_torchEmit >= 1L)
            {
                _torchEmit -= 1L;
                Particles.Flame(torchAt, torchUp, 0.65, lean: torchLean, bright: 1.6 + 0.6 * (1L - night));
            }
        }
        _updateHalo(dt, camera, night, torchAt, torchUp);
        Particles.Update(dt, camera);
    }

    public void _updateHalo(double dt, Vector3 camera, double night, Vector3 at, Vector3 up)
    {
        double want = (at is null) ? 0.0 : 0.38 + 0.17 * night;
        _haloAlpha += (want - _haloAlpha) * (1L - System.Math.Exp((-8L) * dt));
        if ((at is not null) && (up is not null))
        {
            _haloAt.SetFrom(at + (up * 0.025));
        }
        if (_haloAlpha < 0.004)
        {
            if (_halo.Visible)
            {
                _halo.Visible = false;
            }
            return;
        }
        var toCam = camera - _haloAt;
        if (toCam.Length2 < 1e-10)
        {
            return;
        }
        toCam.Normalize();
        double flick = FireLook.Flicker(_now * 1.7);
        // Más brillante que 1: el bloom lo abre como luz.
        _haloMat.BaseColorFactor = Vector4.Create(1.8, 1.15, 0.5, _haloAlpha * flick);
        var o84_ = _halo;
        o84_.Visible = true;
        o84_.LocalTransform = Matrix4.Compose(_haloAt, Quaternion.FromTwoVectors(Vector3.Create(0.0, 1.0, 0.0), toCam), Vector3.All(FireLook.HaloRadius * (0.95 + 0.05 * flick)));
    }

    /// <summary>Pone las luces locales elegidas (`LocalLightPicker`, §9.2).</summary>
    public void ShowLights(DartList<LocalLightSlot> slots)
    {
        while (_lights.Length < slots.Length)
        {
            var light = new PointLight(falloffExponent: FireLook.LightFalloff, radius: FireLook.LightSourceRadius);
            var node = new Node(name: "luz-local");
            node.AddComponent(new PointLightComponent(light));
            Root.Add(node);
            _lights.Add((node, light));
        }
        while (_lights.Length > slots.Length)
        {
            Root.Remove(_lights.RemoveLast().Item1);
        }
        for (long i = 0; i < slots.Length; i++)
        {
            var s = slots[i];
            var (node, light) = _lights[i];
            node.Position = s.Light.Position;
            light.Color = s.Light.Color;
            light.Range = s.Light.Range;
            light.Intensity = s.ShownIntensity;
        }
    }

    /// <summary>Charco de luz de la antorcha en [at] (null: se apaga con fundido).</summary>
    public void TorchPool(Vector3 at, Vector3 up, double night, double dt = 0.016666666666666666)
    {
        double alpha = (at is null) ? 0.0 : FireLook.PoolAlpha * 0.8 * (0.25 + 0.75 * night) * FireLook.Flicker(_now * 1.3);
        _torchLight.Update(dt, SurfaceRadius, center: at, up: up, major: null, rMajor: FireLook.TorchRadius, rMinor: FireLook.TorchRadius, alpha: alpha);
    }

    /// <summary>
    /// Sombra falsa del viajero con la antorcha (§7.3): una mancha oscura
    /// suave desde los pies [feet], en sentido contrario a la llama
    /// [flame], que se estira cuanto más de lado está la llama. Solo de
    /// noche ([night] la escala); null: se apaga con fundido.
    /// </summary>
    public void TorchShadow(Vector3 feet, Vector3 flame, Vector3 up, double night, double dt)
    {
        if ((feet is null) || (flame is null) || night <= 0.02)
        {
            _torchShadow.Update(dt, SurfaceRadius, center: null, up: up, major: null, rMajor: 0.0, rMinor: 0.0, alpha: 0.0);
            return;
        }
        var u = up.Normalized();
        var away = feet - flame;
        double height = System.Math.Max(0.03, flame.Dot(u) - feet.Dot(u));
        away.Sub(u * away.Dot(u));
        double side = away.Length;
        // Largo: más de lado y más baja la llama, más larga la sombra.
        double rMajor = 0.08 + 0.12 * D.Clamp((double)(side / height), 0.0, 1.5);
        Vector3 dir = (side > 1e-5) ? away / side : new Vector3(default(Vector3.CtorZero));
        _torchShadow.Update(dt, SurfaceRadius, center: feet + (dir * (rMajor * 0.75)), up: u, major: (side > 1e-5) ? (Vector3)(dir) : (Vector3)(null), rMajor: rMajor, rMinor: 0.055, alpha: 0.5 * D.Clamp((double)night, 0.0, 1.0));
    }

    public void Dispose()
    {
        Scene.Remove(Root);
    }
}

/// <summary>Números del fuego (§7.3, §7.5, §9.2), a la escala del viajero.</summary>
public static partial class FireLook
{
    public const double PoolRadius = 2.5;
    public const double TorchRadius = 1.4;
    /// <summary>Luces de verdad (§9.2): alcance, intensidad de noche y de día.</summary>
    public const double TorchRange = 6.0;
    /// <summary>Luces de verdad (§9.2): alcance, intensidad de noche y de día.</summary>
    public const double FireRange = 8.0;
    // De noche más que antes: con la noche más oscura la antorcha tiene
    // que destacar (`lighting.md`, «Noche más oscura»).
    public const double TorchNight = 7.5;
    // De noche más que antes: con la noche más oscura la antorcha tiene
    // que destacar (`lighting.md`, «Noche más oscura»).
    public const double TorchDay = 2.5;
    public const double FireNight = 9.0;
    public const double FireDay = 3.0;
    /// <summary>
    /// Caída con la distancia (exponente) y el radio de la fuente (no se
    /// pasa de su brillo pegado a la llama).
    /// </summary>
    public const double LightFalloff = 0.5;
    /// <summary>
    /// Caída con la distancia (exponente) y el radio de la fuente (no se
    /// pasa de su brillo pegado a la llama).
    /// </summary>
    public const double LightSourceRadius = 0.35;
    /// <summary>Halo de la llama de la antorcha (u).</summary>
    public const double HaloRadius = 0.11;
    public const double PoolAlpha = 0.42;
    public const double FlamesPerSecond = 45.0;

    /// <summary>Titileo: dos senos y algo de ruido (±12 %, 6–9 Hz).</summary>
    public static double Flicker(double t)
    {
        return 1L + 0.07 * System.Math.Sin((t * 6.3 * 2L * System.Math.PI) / 6L) + 0.05 * System.Math.Sin(((t * 8.7 * 2L * System.Math.PI) / 6L) + 1.3);
    }
}

/// <summary>
/// Una mancha pegada al terreno (`GroundDecalMesh`): se rearma cuando el
/// centro se mueve (a lo sumo 30 veces por segundo) y su alfa entra y
/// sale con fundido.
/// </summary>
public partial class Decal
{
    public readonly Vector3 Tint;
    public readonly long Rings;
    public readonly long Segments;
    public readonly UnlitMaterial Material;
    public global::Worldloom.Motor.Node Node;
    public Vector3 _at;
    public readonly Vector3 _major = new Vector3(default(Vector3.CtorZero));
    public double _rMajor = 0.0;
    public double _since = 1.0;
    public double _shown = 0.0;

    public Decal(global::Worldloom.Motor.Node parent, Vector3 tint, long rings, long segments)
    {
        this.Tint = tint;
        this.Rings = rings;
        this.Segments = segments;
        this.Material = D.Also(new UnlitMaterial(), o85_ =>
        {
            o85_.AlphaMode = AlphaMode.Blend;
            o85_.BaseColorFactor = Vector4.Create(tint.X, tint.Y, tint.Z, 0.0);
        });
        var o86_ = new global::Worldloom.Motor.Node(name: "mancha");
        o86_.Layers = CampViewLib.NoReflection;
        o86_.ShadowCastingMode = ShadowCastingMode.Off;
        o86_.Visible = false;
        Node = o86_;
        parent.Add(Node);
    }

    public void Update(double dt, System.Func<Vector3, double> surface, Vector3 center, Vector3 up, Vector3 major, double rMajor, double rMinor, double alpha)
    {
        _since += dt;
        double want = (center is null) ? 0.0 : alpha;
        _shown += (want - _shown) * (1L - System.Math.Exp((-8L) * dt));
        if ((center is not null) && _since >= ((double)1L / 30L))
        {
            var m = major ?? new Vector3(default(Vector3.CtorZero));
            bool moved = (_at is null) || _at.DistanceTo(center) > 0.03 || m.DistanceTo(_major) > 0.1 || System.Math.Abs((rMajor - _rMajor)) > 0.01;
            if (moved)
            {
                _since = 0.0;
                _at = center.Clone();
                _major.SetFrom(m);
                _rMajor = rMajor;
                (DartList<double> Col, DartList<long> Idx, DartList<double> Pos) d = GroundDecalMesh.Build(center: center, up: up, major: m, rMajor: rMajor, rMinor: rMinor, surface: surface, rings: Rings, segments: Segments);
                long n = D.DivInt(d.Pos.Length, 3);
                var u = up.Normalized();
                var o87_ = Node;
                o87_.Mesh = new Mesh(MeshGeometry.FromArrays(positions: DartTyped.Float32ListFromList(d.Pos), normals: DartTyped.Float32ListFromList(D.Build(new DartList<double>(), l88_ =>
                {
                    for (long i = 0; i < n; i++)
                    {
                        l88_.AddAll(DartList<double>.Of(new double[] { u.X, u.Y, u.Z }));
                    }
                })), colors: DartTyped.Float32ListFromList(d.Col), indices: d.Idx, bounds: new Aabb3(default(Aabb3.CtorMinMax), Vector3.All((-rMajor) - 0.5), Vector3.All(rMajor + 0.5)), retainCpuData: false), Material);
                o87_.Position = center.Clone();
            }
        }
        Material.BaseColorFactor = Vector4.Create(Tint.X, Tint.Y, Tint.Z, _shown);
        Node.Visible = (_at is not null) && _shown > 0.003;
    }
}

/// <summary>Clave de la luz de un grupo de plantas de luz (su menor id).</summary>
public partial class GlowLightKey
{
    public readonly long Id;

    public GlowLightKey(long id)
    {
        this.Id = id;
    }

    public override bool Equals(object other)
    {
        return (other is GlowLightKey) && (((GlowLightKey)other).Id == Id);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash("planta-luz", Id));
    }

    public static bool operator ==(GlowLightKey a, GlowLightKey b) => D.Eq(a, b);
    public static bool operator !=(GlowLightKey a, GlowLightKey b) => !D.Eq(a, b);
}

/// <summary>Clave de la luz de un enjambre de luciérnagas (el id de su lugar).</summary>
public partial class SwarmLightKey
{
    public readonly long Id;

    public SwarmLightKey(long id)
    {
        this.Id = id;
    }

    public override bool Equals(object other)
    {
        return (other is SwarmLightKey) && (((SwarmLightKey)other).Id == Id);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash("enjambre", Id));
    }

    public static bool operator ==(SwarmLightKey a, SwarmLightKey b) => D.Eq(a, b);
    public static bool operator !=(SwarmLightKey a, SwarmLightKey b) => !D.Eq(a, b);
}
public static partial class CampViewLib
{
    public static readonly Vector3 _y = Vector3.Create(0.0, 1.0, 0.0);
    /// <summary>
    /// Nada de la fase 3 entra al reflejo del agua (presupuesto de FPS: son
    /// cosas chicas). Es la capa que el reflejo ya excluye (nubes y rayas de
    /// viento).
    /// </summary>
    public const long NoReflection = 4;

    /// <summary>Gira +Y hacia [up] y luego [yaw] alrededor de [up].</summary>
    public static Quaternion _orient(Vector3 up, double yaw = 0.0)
    {
        var q = Quaternion.FromTwoVectors(CampViewLib._y, up.Normalized());
        return (yaw == 0) ? q : q * Quaternion.AxisAngle(CampViewLib._y, yaw);
    }

    public static MeshGeometry _geo(MeshArrays m)
    {
        return MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), bounds: m.Bounds, retainCpuData: false);
    }
}
