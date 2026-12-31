// Traducido de features/creatures/domain/body/creature_body.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain.Body;


/// <summary>Qué parte del cuerpo mueve una articulación (para armar la malla).</summary>
public sealed partial class JointKind : DartEnum
{
    public static readonly JointKind Spine = new("spine", 0);
    public static readonly JointKind Head = new("head", 1);
    public static readonly JointKind Tail = new("tail", 2);
    public static readonly JointKind Thigh = new("thigh", 3);
    public static readonly JointKind Shin = new("shin", 4);
    public static readonly JointKind Cannon = new("cannon", 5);
    public static readonly JointKind Wing = new("wing", 6);
    public static readonly JointKind Ear = new("ear", 7);
    public static readonly JointKind Eye = new("eye", 8);
    public static readonly JointKind Sail = new("sail", 9);

    public static readonly DartList<JointKind> Values = DartList<JointKind>.Unmodifiable(new JointKind[] { Spine, Head, Tail, Thigh, Shin, Cannon, Wing, Ear, Eye, Sail });

    private JointKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Una articulación del esqueleto: qué es y de qué cadena.</summary>
public partial class JointDef
{
    public readonly JointKind Kind;
    /// <summary>Cola o pata a la que pertenece; eslabón dentro de ella.</summary>
    public readonly long Chain;
    /// <summary>Cola o pata a la que pertenece; eslabón dentro de ella.</summary>
    public readonly long Index;
    /// <summary>−1 izquierda, 1 derecha, 0 al centro.</summary>
    public readonly long Side;

    public JointDef(JointKind kind, long chain = 0, long index = 0, long side = 0)
    {
        this.Kind = kind;
        this.Chain = chain;
        this.Index = index;
        this.Side = side;
    }
}

/// <summary>
/// Gestos (`criaturas.md` §4.5): metas para el mismo cuerpo, no clips.
/// [die]: se echa y cae de lado (la fauna cazada, `fauna_por_planeta.md`
/// §6); no se levanta.
/// </summary>
public sealed partial class BodyGesture : DartEnum
{
    public static readonly BodyGesture Stand = new("stand", 0);
    public static readonly BodyGesture Eat = new("eat", 1);
    public static readonly BodyGesture Sit = new("sit", 2);
    public static readonly BodyGesture Sleep = new("sleep", 3);
    public static readonly BodyGesture Shake = new("shake", 4);
    public static readonly BodyGesture Die = new("die", 5);

    public static readonly DartList<BodyGesture> Values = DartList<BodyGesture>.Unmodifiable(new BodyGesture[] { Stand, Eat, Sit, Sleep, Shake, Die });

    private BodyGesture(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// El cuerpo procedural de una criatura (`criaturas.md` §4): columna,
/// colas, patas con IK y pasos planificados, cabeza que mira, nado.
///
/// El cerebro solo da [desiredVelocity], [lookTarget] y [gesture]; el
/// resto sale de la física a paso fijo ([step], 60 Hz o 30 Hz en el nivel
/// B). Las articulaciones se escriben como marcos (posición y tres ejes)
/// para el skinning; el orden lo fija [joints] al construirse.
///
/// Convención local: +Z adelante, +Y arriba (normal del suelo), +X derecha.
/// </summary>
public partial class CreatureBody
{
    /// <summary>
    /// Separación de los hombros y de las caderas (× el radio más ancho
    /// del pecho o del anca).
    /// </summary>
    public const double ShoulderWidth = 0.85;
    /// <summary>
    /// Separación de los hombros y de las caderas (× el radio más ancho
    /// del pecho o del anca).
    /// </summary>
    public const double HipWidth = 0.8;
    /// <summary>
    /// Altura del lomo de pie de los de pezuña, en largos de pata: la cadera
    /// al corvejón queda al 95 % de muslo + pierna.
    /// </summary>
    public const double HoofStand = 0.97;
    /// <summary>Por individuo: la silla lo pide cada cuadro.</summary>
    [System.ThreadStatic] static DartExpando<double> _uncrossedOwn; [System.ThreadStatic] static bool _uncrossedHas;
    public static DartExpando<double> _uncrossed
    {
        get { if (!_uncrossedHas) { _uncrossedOwn = new DartExpando<double>("uncrossedStand"); _uncrossedHas = true; } return _uncrossedOwn; }
        set { _uncrossedOwn = value; _uncrossedHas = true; }
    }
    /// <summary>Cuánto baja la nariz de los de pezuña (≈ 14°).</summary>
    public const double HoofNod = 0.25;
    /// <summary>Volando, cuánto se pliega la caña hacia atrás (rad desde la vertical).</summary>
    public const double AirCannonFront = 1.22;
    /// <summary>Volando, cuánto se pliega la caña hacia atrás (rad desde la vertical).</summary>
    public const double AirCannonHind = 0.6;
    /// <summary>Resorte del retroceso (rad/s) y lo más que se alza la cabeza (rad).</summary>
    public const double RecoilOmega = 16.0;
    /// <summary>Resorte del retroceso (rad/s) y lo más que se alza la cabeza (rad).</summary>
    public const double RecoilLiftMax = 0.25;
    /// <summary>La cabeza: resorte crítico (rad/s) y tope de velocidad (360°/s).</summary>
    public const double LookOmega = 14.0;
    /// <summary>La cabeza: resorte crítico (rad/s) y tope de velocidad (360°/s).</summary>
    public const double LookMaxSpeed = 6.283185307179586;
    /// <summary>El cuerpo: aceleración angular (rad/s²) y tope base (rad/s, ÷ tamaño).</summary>
    public const double TurnAccel = 40.0;
    /// <summary>El cuerpo: aceleración angular (rad/s²) y tope base (rad/s, ÷ tamaño).</summary>
    public const double TurnTop = 6.0;
    /// <summary>
    /// Lo más que el frente del cuerpo (patas) se adelanta a la columna
    /// dibujada al girar (rad, §4.5.6).
    /// </summary>
    public const double SpineLead = 0.6;
    /// <summary>Giro en el lugar hacia lo que mira (rad/s, §4.5.6): despacio.</summary>
    public const double PivotTop = 1.5;
    /// <summary>
    /// Con patas y sin blanco que encarar, solo avanza dentro de este cono
    /// alrededor de su frente (rad, §4.5.6); lo demás lo gira primero.
    /// </summary>
    public const double WalkCone = 0.6;
    /// <summary>
    /// [accelScale] al lanzarse a golpear en la pelea (`combate.md` §18.8):
    /// arranca de golpe y llega a tocar en el tiempo del golpe.
    /// </summary>
    public const double DashAccel = 8.0;
    /// <summary>Volando, lo menos que queda un pie sobre el suelo (u).</summary>
    public const double AirFootClear = 0.03;
    /// <summary>Volando, por debajo de esta altura (u) cada pie mide el suelo real.</summary>
    public const double AirFootCheck = 0.5;
    /// <summary>
    /// Lo hondo que debe estar el agua (sobre su altura de pie, × el radio
    /// del lomo) para que nade en vez de caminar por el fondo.
    /// </summary>
    public const double SwimAbove = 0.3;
    /// <summary>Flotando, la línea de la columna va a esto × el radio bajo el agua.</summary>
    public const double FloatSink = 0.35;
    /// <summary>Cada cuánto se refresca el suelo quieta (s) y cuánto se adelanta.</summary>
    public const double GroundPeriod = 0.1;
    /// <summary>Cada cuánto se refresca el suelo quieta (s) y cuánto se adelanta.</summary>
    public const double GroundPeriodStill = 0.5;
    /// <summary>Cada cuánto se refresca el suelo quieta (s) y cuánto se adelanta.</summary>
    public const double GroundLead = 0.06;
    /// <summary>Desde qué fracción del alcance del parche un eslabón es «lejano».</summary>
    public const double FarShare = 0.6;
    /// <summary>Cuánto avanza un eslabón lejano antes de volver a medir el suelo (u).</summary>
    public const double FixMove = 0.04;
    /// <summary>Qué tan cerca del suelo (× tamaño) mide el suelo real un eslabón lejano.</summary>
    public const double NearGround = 0.5;
    /// <summary>
    /// Cuánto del radio del lomo baja el vientre dibujado (la malla lo
    /// achata a r × 0,9 × 0,9, `creature_mesh.dart`).
    /// </summary>
    public const double BellyFlat = 0.81;
    /// <summary>Cabeza gacha al comer.</summary>
    public const double EatPitch = 1.0;
    /// <summary>Lo que tarda el impulso: las traseras siguen en el suelo (s).</summary>
    public const double PushTime = 0.12;
    /// <summary>Cuánto del peso del aterrizaje baja la cabeza (del que baja el lomo).</summary>
    public const double LandHead = 0.5;
    /// <summary>Lo que dura el peso del aterrizaje (s).</summary>
    public const double AbsorbTime = 0.35;
    /// <summary>
    /// Lo alto del lomo sobre la línea de la columna (× radio): la malla
    /// aplana el anillo a 0,9 y el pelaje sobresale un poco.
    /// </summary>
    public const double BackTop = 0.95;
    /// <summary>
    /// Hasta dónde (u, a lo largo de la columna) las patas cuentan para las
    /// piernas del jinete: más o menos lo que ocupan muslo y caña.
    /// </summary>
    public const double RideReach = 0.15;
    /// <summary>
    /// Lo más que dobla la columna de una con patas, de la cabeza a la
    /// cadera (rad, §4.2.1): ~100°.
    /// </summary>
    public const double LegBodyBend = 1.7453292519943295;
    /// <summary>
    /// Topes de la cabeza al dibujarla (§19.3): contra su cuello (con
    /// patas, serpientes, peces y mantas) y contra la cadera (con patas,
    /// en planta).
    /// </summary>
    public const double HeadToNeckLegged = 1.3962634015954636;
    /// <summary>
    /// Topes de la cabeza al dibujarla (§19.3): contra su cuello (con
    /// patas, serpientes, peces y mantas) y contra la cadera (con patas,
    /// en planta).
    /// </summary>
    public const double HeadToNeckSerpent = 1.0471975511965976;
    /// <summary>
    /// Topes de la cabeza al dibujarla (§19.3): contra su cuello (con
    /// patas, serpientes, peces y mantas) y contra la cadera (con patas,
    /// en planta).
    /// </summary>
    public const double HeadToNeckSwimmer = 0.6981317007977318;
    /// <summary>
    /// Topes de la cabeza al dibujarla (§19.3): contra su cuello (con
    /// patas, serpientes, peces y mantas) y contra la cadera (con patas,
    /// en planta).
    /// </summary>
    public const double HeadToHips = 1.9198621771937625;
    public const double RideDryDelay = 0.4;
    /// <summary>
    /// Montada en tierra, la serpiente de agua apoya la cabeza a esta altura
    /// (× su radio) y baja hacia ella a este ritmo (1/s).
    /// </summary>
    public const double RideHeadRest = 1.3;
    /// <summary>
    /// Montada en tierra, la serpiente de agua apoya la cabeza a esta altura
    /// (× su radio) y baja hacia ella a este ritmo (1/s).
    /// </summary>
    public const double RideHeadSettle = 4.0;
    /// <summary>
    /// Desde esta rapidez (u/s) las patas ya dan pasos y buscan solas el
    /// suelo; más quieta, hay que asentarlas ([settleFeet]).
    /// </summary>
    public const double SettleBelow = 0.2;
    /// <summary>Qué tan rápido se estira el lomo nadando (1/s).</summary>
    public const double AfloatStretch = 16.0;
    /// <summary>
    /// Montada y quieta, qué tan rápido se estira la nadadora (1/s, §7.3.8):
    /// despacio, para que se vea desenroscarse y no un salto.
    /// </summary>
    public const double IdleStretch = 1.2;
    /// <summary>
    /// Bajo esta rapidez (u/s × tamaño) cuenta como quieta: nadando más
    /// rápido, la curva del giro es suya.
    /// </summary>
    public const double IdleStretchBelow = 0.6;
    /// <summary>Lo más que sube el cuello nadando, sobre el lomo (rad): 30°.</summary>
    public const double NeckAfloat = 0.5235987755982988;
    /// <summary>Cuánto tardan en recogerse al despegar (y en estirarse al bajar).</summary>
    public const double LegTuckTime = 0.3;
    /// <summary>Cuánto antes de tocar el suelo se estiran hacia él.</summary>
    public const double LegReachTime = 0.4;
    /// <summary>Tope del balanceo por la inercia (rad, ~2,3° a cada lado).</summary>
    public const double LegSwayMax = 0.04;
    /// <summary>Ángulo de la caída de lado (rad): casi acostado del todo.</summary>
    public const double FallAngle = 1.4;
    /// <summary>
    /// Tramos del ala de volador (× [wingSpan]): brazo y antebrazo; la mano
    /// con las primarias es el resto.
    /// </summary>
    public const double ArmShare = 0.28;
    /// <summary>
    /// Tramos del ala de volador (× [wingSpan]): brazo y antebrazo; la mano
    /// con las primarias es el resto.
    /// </summary>
    public const double ForeShare = 0.3;
    /// <summary>
    /// Cuánto se hunde el globo del ojo en el cráneo y su cuenca (× radio
    /// del ojo; §4.5.3). El 2026-12-07 el globo asomaba 0,65 radios y aún
    /// se veían «fuera de la cuenca, disturbantes» (dueño, 0.5.4): ahora
    /// asoma 0,3 y la cuenca, un aro apenas más ancho que el ojo, 0,25.
    /// </summary>
    public const double EyeSink = 0.7;
    /// <summary>
    /// Cuánto se hunde el globo del ojo en el cráneo y su cuenca (× radio
    /// del ojo; §4.5.3). El 2026-12-07 el globo asomaba 0,65 radios y aún
    /// se veían «fuera de la cuenca, disturbantes» (dueño, 0.5.4): ahora
    /// asoma 0,3 y la cuenca, un aro apenas más ancho que el ojo, 0,25.
    /// </summary>
    public const double SocketSink = 0.95;
    /// <summary>
    /// Cuánto se hunde el globo del ojo en el cráneo y su cuenca (× radio
    /// del ojo; §4.5.3). El 2026-12-07 el globo asomaba 0,65 radios y aún
    /// se veían «fuera de la cuenca, disturbantes» (dueño, 0.5.4): ahora
    /// asoma 0,3 y la cuenca, un aro apenas más ancho que el ojo, 0,25.
    /// </summary>
    public const double SocketScale = 1.2;
    /// <summary>
    /// El párpado de arriba (× radio del ojo): una faceta de piel que tapa
    /// el tercio de arriba del globo y le da mirada (§4.5.3).
    /// </summary>
    public const double LidRise = 0.75;
    /// <summary>
    /// El párpado de arriba (× radio del ojo): una faceta de piel que tapa
    /// el tercio de arriba del globo y le da mirada (§4.5.3).
    /// </summary>
    public const double LidHeight = 0.55;
    /// <summary>
    /// El párpado de arriba (× radio del ojo): una faceta de piel que tapa
    /// el tercio de arriba del globo y le da mirada (§4.5.3).
    /// </summary>
    public const double LidSink = 0.5;
    /// <summary>Tamaño del ojo (× radio del cráneo): bípedas y las demás.</summary>
    public const double EyeBiped = 0.22;
    /// <summary>Tamaño del ojo (× radio del cráneo): bípedas y las demás.</summary>
    public const double EyeOther = 0.15;
    /// <summary>Tope de articulaciones por criatura (§10.2).</summary>
    public const long MaxJoints = 64;
    public const double BlinkTime = 0.16;
    /// <summary>
    /// Radio mínimo de la esfera de patas (u): ni la más chica pasa por
    /// debajo de una cerca (§4.7.2).
    /// </summary>
    public const double SolidFeet = 0.12;
    /// <summary>
    /// Cuánto sobre el centro tiene que dar la consulta del suelo para
    /// leerse como «metida en la roca» (u): la del mundo empieza 0,35 u
    /// arriba, así que más que eso solo sale de adentro de un sólido.
    /// </summary>
    public const double BuriedRise = 0.4;
    public readonly CreatureGenome Genome;
    public readonly LocalGround Ground;
    /// <summary>Nivel B de LOD: la mitad de eslabones (§4.8).</summary>
    public readonly bool Reduced;
    public VerletChain Spine;
    public readonly DartList<VerletChain> Tails = new DartList<VerletChain>();
    public readonly DartList<FootState> Feet = new DartList<FootState>();
    public StepPlanner Planner;
    public readonly DartList<long> _side = new DartList<long>();
    /// <summary>
    /// Dónde cuelga cada pata sobre la columna (índice con decimales) y a
    /// qué distancia del centro, de lado (§4.3.1).
    /// </summary>
    public readonly DartList<double> _hipAt = new DartList<double>();
    /// <summary>
    /// Dónde cuelga cada pata sobre la columna (índice con decimales) y a
    /// qué distancia del centro, de lado (§4.3.1).
    /// </summary>
    public readonly DartList<double> _hipWidth = new DartList<double>();
    /// <summary>Cuánto van plegadas las cañas por volar (0–1, suave).</summary>
    public double _airFold = 0.0;
    public readonly Vector3 _sHock = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _sHock2 = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _sHoof = new Vector3(default(Vector3.CtorZero));
    /// <summary>
    /// Cuánto sube la cabeza sobre el lomo por el cuello (u), en los de
    /// pezuña (`fauna_por_planeta.md` §6): el cuello sale en arco de la
    /// cruz, a 0,35 + 0,9 × cuello rad de la horizontal. 0 en los demás.
    /// </summary>
    private double NeckLiftLate;
    private bool NeckLiftLateSet;
    public double NeckLift
    {
        get
        {
            if (!NeckLiftLateSet) { NeckLiftLate = ((System.Func<double>)(() =>
            {
                if ((!ThreeBone) || _hipAt.IsEmpty)
                {
                    return 0.0;
                }
                double len = Genome.SpineLength;
                long n = Spine.Count;
                double run = (D.R(_hipAt.First) / System.Math.Max((double)1L, (double)(n - 1))) * len;
                double neck = D.Clamp((double)Genome.Species.NeckLength, 0.0, 0.6);
                // El ave levanta el pecho con el cuello: menos ángulo, o queda parada.
                double a = Taloned ? 0.1 + 0.5 * neck : 0.35 + 0.9 * neck;
                return run * System.Math.Sin(a);
            }))(); NeckLiftLateSet = true; }
            return NeckLiftLate;
        }
        set { NeckLiftLate = value; NeckLiftLateSet = true; }
    }
    public double _neckS = -1.0;
    /// <summary>
    /// Medio ancho del cuerpo (u): el eslabón más grueso o, si sobresalen
    /// más, las caderas con el muslo (`criaturas.md` §7.2.3: el camino que
    /// rodea la obra tiene que dejar pasar las caderas, no solo la columna).
    /// </summary>
    private double HalfWidthLate;
    private bool HalfWidthLateSet;
    public double HalfWidth
    {
        get
        {
            if (!HalfWidthLateSet) { HalfWidthLate = ((System.Func<double>)(() =>
            {
                double w = Spine.Radii.Reduce(System.Math.Max);
                double legR = System.Math.Max(0.05, Genome.LegLength * 0.14) * 1.2;
                foreach (double h in _hipWidth)
                {
                    w = System.Math.Max(w, System.Math.Abs(h) + legR);
                }
                return System.Math.Max(0.12, w);
            }))(); HalfWidthLateSet = true; }
            return HalfWidthLate;
        }
        set { HalfWidthLate = value; HalfWidthLateSet = true; }
    }
    /// <summary>Orden de las articulaciones (el mismo para la malla y la pose).</summary>
    public readonly DartList<JointDef> Joints = new DartList<JointDef>();
    /// <summary>Marcos de cada articulación: posición y ejes X, Y, Z (12 por una).</summary>
    public double[] Frames;
    public double[] _prevFrames;
    // Lo que pide el cerebro.
    public readonly Vector3 DesiredVelocity = new Vector3(default(Vector3.CtorZero));
    public Vector3 LookTarget;
    /// <summary>
    /// A quién encara el cuerpo (la pelea, `combate.md` §4.6.1): si está,
    /// gira hacia ahí aunque camine de lado o hacia atrás; si no, hacia
    /// donde va.
    /// </summary>
    public Vector3 FaceTarget;
    public readonly Vector3 _recoil = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _recoilVel = new Vector3(default(Vector3.CtorZero));
    public double _recoilLift = 0.0;
    public double _turnVel = 0.0;
    public Vector3 _windupDir;
    public readonly Vector3 _headRef = Vector3.Create(0.0, 0.0, 1.0);
    public BodyGesture Gesture = BodyGesture.Stand;
    /// <summary>0 = descansada; 1 = agotada (paso corto, cabeza baja, §4.3).</summary>
    public double Tiredness = 0.0;
    /// <summary>Cuánto más rápido acelera que lo normal (montada, sigue al jinete).</summary>
    public double AccelScale = 1.0;
    /// <summary>
    /// Nado de superficie (`criaturas.md` §18.1): una nadadora que te sigue
    /// o te lleva puede subir hasta tener el lomo a ras del agua (si no, se
    /// queda a media agua).
    /// </summary>
    public bool SurfaceSwim = false;
    /// <summary>
    /// La lleva un jinete (§7.3.8): nadando sube y baja como él, sin la
    /// rampa suave ni la franja cómoda de [_swimPlane] (con ellas, al
    /// bucear montado bajaba solo el jinete).
    /// </summary>
    public bool Ridden = false;
    public bool _swimming = false;
    /// <summary>
    /// Vuela (`combate.md` §17.10, §18.19): solo las de alas. La cabeza
    /// sigue la velocidad pedida en 3D (sin pegarse al suelo), el lomo se
    /// nivela detrás de ella, las patas van recogidas y las alas baten a
    /// tope. Lo prende y apaga quien la mueve (la pelea); el suelo sigue
    /// siendo un tope.
    /// </summary>
    public bool Airborne = false;
    public bool _wasAirborne = false;
    /// <summary>Viento del clima que mece colas y bigotes.</summary>
    public readonly Vector3 Wind = new Vector3(default(Vector3.CtorZero));
    public System.Func<Vector3, Vector3> _footRaw;
    private System.Func<Vector3, Vector3> _footGuardLate;
    private bool _footGuardLateSet;
    public System.Func<Vector3, Vector3> _footGuard
    {
        get
        {
            if (!_footGuardLateSet) { _footGuardLate = _footAt; _footGuardLateSet = true; }
            return _footGuardLate;
        }
        set { _footGuardLate = value; _footGuardLateSet = true; }
    }
    /// <summary>Si la última consulta del suelo salió de adentro de la roca.</summary>
    public bool _inRock = false;
    /// <summary>
    /// De dónde sale el suelo local (§4.7.1): si está, el cuerpo lo
    /// refresca solo, adelantado a donde va, cada [groundPeriod] s o cada
    /// vez que avanza [groundRefreshDistance] (corriendo, más seguido). Si
    /// no, quien lo posee pone [ground] a mano.
    /// </summary>
    public System.Func<Vector3, double, LocalGround> GroundSource;
    /// <summary>
    /// Lo sólido del mundo (§4.7.2): si está, la cabeza, el pecho y el
    /// centro se resbalan por el costado de rocas, troncos, cercas y obra.
    /// Null: atraviesa (lejos, o saltando).
    /// </summary>
    public System.Func<Vector3, double, Vector3> Solids;
    /// <summary>
    /// Alcance del parche: media columna, entre 0,6 y 1,5 u. Más grande
    /// ajusta peor cerca (una cuadrática no sigue una loma de 5 u); lo que
    /// queda más lejos mide el suelo real (`_fixFarLinks`).
    /// </summary>
    private double GroundReachLate;
    private bool GroundReachLateSet;
    public double GroundReach
    {
        get
        {
            if (!GroundReachLateSet) { GroundReachLate = D.Clamp((double)(Spine.RestLength * 0.5), 0.6, 1.5); GroundReachLateSet = true; }
            return GroundReachLate;
        }
        set { GroundReachLate = value; GroundReachLateSet = true; }
    }
    public double _groundAge = DartDouble.Infinity;
    public double _lastDt = (double)1L / 60L;
    public readonly Vector3 _groundAt = new Vector3(default(Vector3.CtorZero));
    /// <summary>Cuántas veces refrescó el suelo (para medir el costo).</summary>
    public long GroundRefreshes = 0;
    /// <summary>Consultas exactas de eslabones lejanos (para medir el costo).</summary>
    public long FixQueries = 0;
    public readonly Vector3 _sFix = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 Velocity = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _forward = Vector3.Create(0.0, 0.0, 1.0);
    public readonly Vector3 _lookDir = Vector3.Create(0.0, 0.0, 1.0);
    public double _lookYaw = 0.0;
    public double _lookPitch = 0.0;
    /// <summary>Topes del cuello (§4.5.4): de lado, arriba y abajo.</summary>
    private double LookYawMaxLate;
    private bool LookYawMaxLateSet;
    public double LookYawMax
    {
        get
        {
            if (!LookYawMaxLateSet) { LookYawMaxLate = _isSwimmer ? 0.8 : (_legged ? 1.4 : 1.1); LookYawMaxLateSet = true; }
            return LookYawMaxLate;
        }
        set { LookYawMaxLate = value; LookYawMaxLateSet = true; }
    }
    private double LookPitchUpLate;
    private bool LookPitchUpLateSet;
    public double LookPitchUp
    {
        get
        {
            if (!LookPitchUpLateSet) { LookPitchUpLate = _isSwimmer ? 0.35 : 0.7; LookPitchUpLateSet = true; }
            return LookPitchUpLate;
        }
        set { LookPitchUpLate = value; LookPitchUpLateSet = true; }
    }
    private double LookPitchDownLate;
    private bool LookPitchDownLateSet;
    public double LookPitchDown
    {
        get
        {
            if (!LookPitchDownLateSet) { LookPitchDownLate = _isSwimmer ? 0.35 : 0.9; LookPitchDownLateSet = true; }
            return LookPitchDownLate;
        }
        set { LookPitchDownLate = value; LookPitchDownLateSet = true; }
    }
    /// <summary>
    /// Topes y rapidez del cuello de esta especie (§4.5.5): las grandes
    /// giran más lento; las nadadoras casi no tienen cuello.
    /// </summary>
    private global::Worldloom.Core.Math.HeadLimits HeadLimitsLate;
    private bool HeadLimitsLateSet;
    public global::Worldloom.Core.Math.HeadLimits HeadLimits
    {
        get
        {
            if (!HeadLimitsLateSet) { HeadLimitsLate = new global::Worldloom.Core.Math.HeadLimits(yawMax: LookYawMax, pitchUp: LookPitchUp, pitchDown: LookPitchDown, maxSpeed: LookMaxSpeed, omega: LookOmega, neckShare: _isSwimmer ? 0.25 : (_legged ? 0.5 : 0.6)).Scaled(Genome.Size); HeadLimitsLateSet = true; }
            return HeadLimitsLate;
        }
        set { HeadLimitsLate = value; HeadLimitsLateSet = true; }
    }
    private global::Worldloom.Core.Math.HeadAim _aimLate;
    private bool _aimLateSet;
    public global::Worldloom.Core.Math.HeadAim _aim
    {
        get
        {
            if (!_aimLateSet) { _aimLate = new global::Worldloom.Core.Math.HeadAim(HeadLimits); _aimLateSet = true; }
            return _aimLate;
        }
        set { _aimLate = value; _aimLateSet = true; }
    }
    /// <summary>
    /// De dónde sale la cola: sigue al anca con giro limitado, para que un
    /// giro brusco del cuerpo no la barra de golpe.
    /// </summary>
    public readonly Vector3 _tailDir = Vector3.Create(0.0, 0.0, -1.0);
    public double _standHeight = 0.3;
    /// <summary>
    /// Lo más bajo que va el lomo sobre los pies para que las rodillas no se
    /// crucen (§4.3.5, [standFor]); 0 si no hace falta. Vale en todo el lomo:
    /// la caída del lomo hacia el anca de las de garra no la baja.
    /// </summary>
    public double _standMin = 0.0;
    public double _swimPhase = 0.0;
    public double _breath = 0.0;
    public double _shake = 0.0;
    /// <summary>
    /// Aceleración hacia adelante suavizada (−1 frena, 1 arranca): el anca
    /// se agacha al arrancar y el pecho baja al frenar.
    /// </summary>
    public double _surge = 0.0;
    /// <summary>
    /// Aceleración hacia adelante suavizada (−1 frena, 1 arranca): el anca
    /// se agacha al arrancar y el pecho baja al frenar.
    /// </summary>
    public double _lastSpeed = 0.0;
    /// <summary>Anticipación: un instante agachada antes de arrancar desde quieta.</summary>
    public double _windup = 0.0;
    /// <summary>
    /// Salto (§4.3.2): cuánto va el cuerpo dibujado sobre su apoyo (u). Lo
    /// pone quien la lleva (el jinete que saltó, el saltito de destrabarse)
    /// y lo suma a lo dibujado; el cuerpo solo acomoda las patas: impulso
    /// con las traseras, recogidas en el aire, estiradas al caer y el peso
    /// que amortigua al aterrizar.
    /// </summary>
    public double Lift = 0.0;
    public double _liftPrev = 0.0;
    public double _leapT = -1.0;
    public double _absorb = 0.0;
    public double _liftV = 0.0;
    public readonly DartList<Vector3> _push = new DartList<Vector3>();
    public bool _wanted = false;
    /// <summary>Inclinación hacia dentro de la curva (rad, + hacia la derecha).</summary>
    public double _bank = 0.0;
    /// <summary>Bajada del paso, suavizada (cabeza y jinete).</summary>
    public double _dipS = 0.0;
    public readonly Vector3 _prevForward = Vector3.Create(0.0, 0.0, 1.0);
    /// <summary>Mirada de reposo (sin [lookTarget]): a los lados, a veces arriba.</summary>
    public double _idleYaw = 0.0;
    /// <summary>Mirada de reposo (sin [lookTarget]): a los lados, a veces arriba.</summary>
    public double _idlePitch = 0.0;
    /// <summary>Mirada de reposo (sin [lookTarget]): a los lados, a veces arriba.</summary>
    public double _idleLeft = 0.0;
    public long _rng = 1;
    /// <summary>
    /// Orejas: ángulo hacia atrás y hacia afuera con su velocidad, y la
    /// próxima sacudida en reposo.
    /// </summary>
    public readonly DartList<double> _earBack = DartList<double>.Of(new double[] { 0.0, 0.0 });
    /// <summary>
    /// Orejas: ángulo hacia atrás y hacia afuera con su velocidad, y la
    /// próxima sacudida en reposo.
    /// </summary>
    public readonly DartList<double> _earBackV = DartList<double>.Of(new double[] { 0.0, 0.0 });
    public readonly DartList<double> _earOut = DartList<double>.Of(new double[] { 0.0, 0.0 });
    public readonly DartList<double> _earOutV = DartList<double>.Of(new double[] { 0.0, 0.0 });
    public double _earTwitch = 2.0;
    public readonly Vector3 _headVel = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _lastHead = new Vector3(default(Vector3.CtorZero));
    public bool _headInit = false;
    /// <summary>
    /// Dónde va la silla sobre la columna (índice con decimales): en la
    /// cruz, entre los hombros y el medio del lomo; sin patas delanteras,
    /// en el medio, salvo las serpientes: sobre el cuello, el primer cuarto
    /// ([saddleShare], `criaturas.md` §7.3.6).
    /// </summary>
    private double SaddleAtLate;
    private bool SaddleAtLateSet;
    public double SaddleAt
    {
        get
        {
            if (!SaddleAtLateSet) { SaddleAtLate = (Genome.Species.LegCount == 4) ? (_hipAt[0] + (Spine.Count - 1) * 0.5) * 0.5 : (Spine.Count - 1) * SaddleShare(Genome.Species); SaddleAtLateSet = true; }
            return SaddleAtLate;
        }
        set { SaddleAtLate = value; SaddleAtLateSet = true; }
    }
    /// <summary>
    /// El corte del cuerpo bajo la silla, para las piernas del jinete
    /// (§7.3.7): círculos (afuera, altura, radio) en u, medidos desde lo alto
    /// del lomo en el medio. El lomo y, si quedan a menos de [rideReach] de
    /// la silla a lo largo de la columna, la cadera y el muslo de las patas
    /// de un lado (las mismas esferas que [hitSpheres]). En reposo: no cambia.
    /// </summary>
    private DartList<(double, double, double)> RideSectionLate;
    private bool RideSectionLateSet;
    public DartList<(double, double, double)> RideSection
    {
        get
        {
            if (!RideSectionLateSet) { RideSectionLate = ((System.Func<DartList<(double, double, double)>>)(() =>
            {
                double r = SaddleGirth;
                // El lomo de verdad (`CreatureBack`): el círculo más ancho de los dos.
                double top = r * System.Math.Max(BackShape.Half, BackShape.Top);
                var @out = DartList<(double, double, double)>.Of(new (double, double, double)[] { (0.0, -top, top) });
                double legR = System.Math.Max(0.05, Genome.LegLength * 0.14);
                double seg = Genome.SpineLength / System.Math.Max((double)1L, (double)(Spine.Count - 1));
                for (long l = 0; l < _hipAt.Length; l++)
                {
                    if (_side[l] < 0)
                    {
                        continue;
                    }
                    if (System.Math.Abs((_hipAt[l] - SaddleAt)) * seg > RideReach + legR)
                    {
                        continue;
                    }
                    @out.Add((_hipWidth[l], -top, legR * 1.2));
                    @out.Add((_hipWidth[l], (-top) - Genome.LegLength * 0.33, legR * 1.2));
                }
                return DartList<(double, double, double)>.Unmodifiable(@out);
            }))(); RideSectionLateSet = true; }
            return RideSectionLate;
        }
        set { RideSectionLate = value; RideSectionLateSet = true; }
    }
    /// <summary>Tope de la cabeza contra el cuello de esta especie (rad).</summary>
    private double HeadToNeckLate;
    private bool HeadToNeckLateSet;
    public double HeadToNeck
    {
        get
        {
            if (!HeadToNeckLateSet) { HeadToNeckLate = _legged ? HeadToNeckLegged : ((Genome.Species.Plan == BodyPlan.Serpent) ? HeadToNeckSerpent : HeadToNeckSwimmer); HeadToNeckLateSet = true; }
            return HeadToNeckLate;
        }
        set { HeadToNeckLate = value; HeadToNeckLateSet = true; }
    }
    public readonly Vector3 _drawShift = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _seatTmpP = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _seatTmpU = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _seatTmpF = new Vector3(default(Vector3.CtorZero));
    public bool _rideInWater = true;
    public double _rideDry = 0.0;
    public bool _airLegs = false;
    public readonly DartList<Vector3> _airLeg = new DartList<Vector3>();
    public readonly Vector3 _swayAng = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _swayVel = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _prevVel = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _aFwd = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _aUp = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _aRight = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _aWant = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _aAcc = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _aFoot = new Vector3(default(Vector3.CtorZero));
    public bool _reaching = false;
    /// <summary>Cuánto abre la membrana o la vela (0 plegada, 1 abierta, §20.4).</summary>
    public double _partOpen = 0.0;
    // Vectores de trabajo reutilizados en cada paso (cero basura).
    public readonly DartList<Vector3> _ideal = new DartList<Vector3>();
    public readonly Vector3 _sHip = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _sRight = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _sKnee = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _sLegDir = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _sPole = new Vector3(default(Vector3.CtorZero));
    /// <summary>Cuánto cayó de lado (0–1): sube con [BodyGesture.die].</summary>
    public double _fallen = 0.0;
    /// <summary>
    /// Cuánto abre las alas de plumas (0 plegadas, 1 abiertas), su fase de
    /// batido y la fuerza del batido de ahora (0 quietas, 1 a tope; solo
    /// las que vuelan con jinete).
    /// </summary>
    public double _wingOpen = 0.0;
    /// <summary>
    /// Cuánto abre las alas de plumas (0 plegadas, 1 abiertas), su fase de
    /// batido y la fuerza del batido de ahora (0 quietas, 1 a tope; solo
    /// las que vuelan con jinete).
    /// </summary>
    public double _wingPhase = 0.0;
    /// <summary>
    /// Cuánto abre las alas de plumas (0 plegadas, 1 abiertas), su fase de
    /// batido y la fuerza del batido de ahora (0 quietas, 1 a tope; solo
    /// las que vuelan con jinete).
    /// </summary>
    public double _flapAmp = 0.0;
    /// <summary>
    /// La fuerza del batido la da quien la monta volando (`criaturas.md`
    /// §17.13.1, portado de 61528a68): el empuje de la física sobre el
    /// aletazo (0 planeando, 1 recién aleteó). −1: la suya (sola en el aire,
    /// 0,7).
    /// </summary>
    public double FlapDrive = -1.0;
    /// <summary>
    /// Montada planeando (`criaturas.md` §17.13): las alas abiertas y casi
    /// quietas, sosteniendo el planeo. Lo prende quien la monta.
    /// </summary>
    public bool Gliding = false;
    public double _wingGlide = 0.0;
    public double _airSit = 0.0;
    /// <summary>Lo más ancho del torso (u): plegadas, las alas van por afuera.</summary>
    private double _torsoRLate;
    private bool _torsoRLateSet;
    public double _torsoR
    {
        get
        {
            if (!_torsoRLateSet) { _torsoRLate = Spine.Radii.Fold(0.0, System.Math.Max); _torsoRLateSet = true; }
            return _torsoRLate;
        }
        set { _torsoRLate = value; _torsoRLateSet = true; }
    }
    public readonly Vector3 _wOut = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _wA = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _wB = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _wC = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _wD = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _wE = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _wG = new Vector3(default(Vector3.CtorZero));
    // Sin basura en el paso fijo (alas).
    public readonly Vector3 _wF = new Vector3(default(Vector3.CtorZero));
    // Sin basura en el paso fijo (alas).
    public readonly Vector3 _wR = new Vector3(default(Vector3.CtorZero));
    // Sin basura en el paso fijo (alas).
    public readonly Vector3 _wRoot = new Vector3(default(Vector3.CtorZero));
    // Sin basura en el paso fijo (alas).
    public readonly Vector3 _wFold = new Vector3(default(Vector3.CtorZero));
    // Sin basura en el paso fijo (alas).
    public readonly Vector3 _wOpen = new Vector3(default(Vector3.CtorZero));
    // Sin basura en el paso fijo (alas).
    public readonly Vector3 _wDir = new Vector3(default(Vector3.CtorZero));
    // Sin basura en el paso fijo (alas).
    public readonly Vector3 _wRef = new Vector3(default(Vector3.CtorZero));
    // Sin basura en el paso fijo (alas).
    public readonly Vector3 _wElbow = new Vector3(default(Vector3.CtorZero));
    // Sin basura en el paso fijo (alas).
    public readonly Vector3 _wTip = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _headP = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _headZ = Vector3.Create(0.0, 0.0, 1.0);
    public readonly Vector3 _headUp = Vector3.Create(0.0, 1.0, 0.0);
    /// <summary>
    /// Lo que miran los ojos sin girar la cabeza (el jugador cerca). Si hay
    /// [lookTarget], miran eso.
    /// </summary>
    public Vector3 GazeTarget;
    /// <summary>Apertura del párpado (0 cerrado, 1 abierto) y giro de los ojos.</summary>
    public double EyeOpen = 1.0;
    /// <summary>
    /// A gusto (s que le quedan): la acariciaron y entorna los ojos
    /// (§17.10.5).
    /// </summary>
    public double Pleased = 0.0;
    /// <summary>
    /// Lo que dice con el cuerpo (§17.10.7). Las orejas: hacia adelante (−) o atrás
    /// (+). Agachada para que subas, y con la cabeza baja para tu mano (0–1: a dónde va).
    /// </summary>
    public double EarMood = 0.0;
    public double Kneel = 0.0;
    public double Bow = 0.0;
    /// <summary>El tirón del mordisco (0–1).</summary>
    public double Chew = 0.0;
    /// <summary>Contenta (s que le quedan): mueve la cola y cabecea.</summary>
    public double Joy = 0.0;
    public double _kneel, _bow;
    double _joy, _joyT;

    void _stepTalk(double dt)
    {
        double k = 1 - System.Math.Exp(-3 * dt);
        _kneel += ((Ridden ? 0 : Kneel) - _kneel) * k;
        _bow += (Bow - _bow) * k;
        Joy = System.Math.Max(0, Joy - dt);
        _joy += ((Joy > 0 ? 1 : 0) - _joy) * (1 - System.Math.Exp(-6 * dt));
        _joyT += dt;
    }

    /// <summary>Cuánto baja el cuerpo al agacharse, en partes de su alto de pie.</summary>
    double _kneelBy => BodyTalk.KneelDepth * _kneel;
    public double _blinkIn = 1.5;
    public double _blinkT = -1.0;
    public double _eyeYaw = 0.0;
    public double _eyePitch = 0.0;
    public double _saccadeIn = 1.0;
    public double _sacYaw = 0.0;
    public double _sacPitch = 0.0;
    public bool _doubleBlink = false;
    // Sin basura en el paso fijo.
    public readonly Vector3 _eyeTo = new Vector3(default(Vector3.CtorZero));
    // Sin basura en el paso fijo.
    public readonly Vector3 _eyeX = new Vector3(default(Vector3.CtorZero));
    // Sin basura en el paso fijo.
    public readonly Vector3 _eyeY = new Vector3(default(Vector3.CtorZero));
    private DartList<Vector3> _eyeLocalLate;
    private bool _eyeLocalLateSet;
    public DartList<Vector3> _eyeLocal
    {
        get
        {
            if (!_eyeLocalLateSet) { _eyeLocalLate = D.Build(new DartList<Vector3>(), l1_ =>
            {
                foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
                {
                    l1_.Add(EyeSpot(Genome, HeadRadius, side).Center);
                }
            }); _eyeLocalLateSet = true; }
            return _eyeLocalLate;
        }
        set { _eyeLocalLate = value; _eyeLocalLateSet = true; }
    }
    private long _headIndexLate;
    private bool _headIndexLateSet;
    public long _headIndex
    {
        get
        {
            if (!_headIndexLateSet) { _headIndexLate = Joints.IndexWhere((JointDef q) => q.Kind == JointKind.Head); _headIndexLateSet = true; }
            return _headIndexLate;
        }
        set { _headIndexLate = value; _headIndexLateSet = true; }
    }
    public Vector3 _steer;
    /// <summary>Lo que giró el frente en este paso (rad, + a la derecha).</summary>
    public double _yawStep = 0.0;
    public readonly Vector3 _sPivot = new Vector3(default(Vector3.CtorZero));
    /// <summary>
    /// Si algo sólido toca la esfera que envuelve todo el cuerpo (lo
    /// midió el último paso, §4.7.5): entonces se prueban el cuerpo entero
    /// y los pasos.
    /// </summary>
    public bool SolidNear = false;
    /// <summary>
    /// La esfera que envuelve el cuerpo (u, desde el centro): media
    /// columna, las patas y un margen.
    /// </summary>
    private double _bodyReachLate;
    private bool _bodyReachLateSet;
    public double _bodyReach
    {
        get
        {
            if (!_bodyReachLateSet) { _bodyReachLate = Spine.RestLength * 0.5 + Spine.Radii.Reduce(System.Math.Max) + Genome.LegLength + 0.2; _bodyReachLateSet = true; }
            return _bodyReachLate;
        }
        set { _bodyReachLate = value; _bodyReachLateSet = true; }
    }
    /// <summary>Cuántas veces lo sacó de algo sólido (para las pruebas).</summary>
    public long SolidHits = 0;
    public readonly Vector3 _sNeck = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _sRot = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _neckHead = new Vector3(default(Vector3.CtorZero));

    public CreatureBody(CreatureGenome genome, Vector3 position = null, Vector3 heading = null, LocalGround ground = null, bool reduced = false)
    {
        this.Genome = genome;
        this.Reduced = reduced;
        this.Ground = ground ?? new LocalGround();
        var sp = Genome.Species;
        var up = this.Ground.Normal;
        var fwd = _tangent(heading ?? Vector3.Create(0.0, 0.0, 1.0), up);
        var pos0 = position ?? new Vector3(default(Vector3.CtorZero));
        // Columna: el eslabón 0 es la cabeza; la cadena va hacia atrás.
        long n = sp.SpineCount;
        if (Reduced)
        {
            n = System.Math.Max(3L, D.DivInt((n + 1), 2));
        }
        var radii = _resample(Genome.SpineRadii(), n);
        double segLen = Genome.SpineLength / System.Math.Max((double)1L, (double)(n - 1));
        // Con patas, la columna entera (cuello incluido) dobla a lo más
        // [legBodyBend] (§4.2.1): nunca se enrosca, tenga los eslabones que
        // tenga. Las serpientes se pueden enroscar; peces, mantas y pulpos
        // doblan a lo más lo mismo que una con patas (§19.3).
        double totalBend = (_legged || (sp.Plan != BodyPlan.Serpent)) ? LegBodyBend : System.Math.PI;
        // Con muchos eslabones, la columna se endurece (§19.3).
        double stiff = System.Math.Max(1.0, (double)(n - 1) / 5);
        Spine = new VerletChain(segmentLengths: DartList<double>.Filled(n - 1, segLen), radii: radii, maxBend: LinkBend(n, totalBend, _isSwimmer ? 0.5 : 0.45), maxTotalBend: totalBend, drag: 0.08, straighten: (_isSwimmer ? 0.05 : 0.12) * stiff, buoyancy: _isSwimmer ? 1.0 : 2.0);
        // Los de pezuña, de pie con las patas casi rectas, en columna
        // (`fauna_por_planeta.md` §6).
        _standHeight = _legged ? Genome.LegLength * (ThreeBone ? HoofStand : 0.85) : radii[D.DivInt(n, 2)];
        var head = pos0 + (up * (_standHeight + radii[0] * 0.5));
        Spine.LayOut(head, -fwd);
        for (long i = 0; i < n; i++)
        {
            Joints.Add(new JointDef(JointKind.Spine, index: i));
        }
        Joints.Add(new JointDef(JointKind.Head));
        // Colas: cuelgan del último eslabón, abiertas en abanico.
        long tailSegs = Reduced ? System.Math.Max(2L, D.DivInt(sp.TailSegments, 2)) : sp.TailSegments;
        for (long t = 0; t < sp.TailCount; t++)
        {
            double tl = Genome.TailLength / tailSegs;
            double tipR = D.R(radii.Last) * 0.35;
            var chain = new VerletChain(segmentLengths: DartList<double>.Filled(tailSegs, tl), radii: D.Build(new DartList<double>(), l2_ =>
            {
                for (long i = 0; i <= tailSegs; i++)
                {
                    l2_.Add(D.R(radii.Last) * (1L - ((double)i / tailSegs)) * 0.8 + ((tipR * i) / tailSegs));
                }
            }), maxBend: 0.15 + (1L - sp.TailStiffness) * 0.6, drag: 0.06, gravity: 9.8 * (1L - sp.TailStiffness * 0.8), straighten: sp.TailStiffness * 0.1, buoyancy: 1.0, maxSpeed: 3L + 3L * Genome.Size, relativeDrag: 0.35);
            double spread = (sp.TailCount == 1) ? 0.0 : (((double)t / (sp.TailCount - 1)) - 0.5) * 1.6;
            var right = up.Cross(fwd);
            right.Normalize();
            var dir = ((-fwd) + (up * (0.6 * sp.TailStiffness)) + (right * spread));
            dir.Normalize();
            chain.LayOut(Spine.Point(n - 1), dir);
            Tails.Add(chain);
            for (long i = 1; i <= tailSegs; i++)
            {
                Joints.Add(new JointDef(JointKind.Tail, chain: t, index: i));
            }
        }
        // Patas: pares adelante y atrás (o un par, en las bípedas).
        long legs = sp.LegCount;
        if (legs > 0)
        {
            Planner = new StepPlanner(legCount: legs, legLength: Genome.LegLength, bounds: sp.Bounds);
            // Hombros detrás de la cabeza y el cuello (§4.3.1): antes iban a un
            // eslabón fijo (el 25 % de la columna) y quedaban pegados al anca.
            // La bípeda, con la cadera bajo el centro de masa (§19.2).
            var (front, hind) = _anchors(Genome, n, radii);
            double chest = (legs == 4) ? _widest(radii, 0L, (D.DivInt(n, 2)) + 1) : D.R(radii.Last);
            double haunch = _widest(radii, D.DivInt(n, 2), n);
            for (long l = 0; l < legs; l++)
            {
                bool isFront = l < 2 && (legs == 4);
                long side = D.IsEven(l) ? -1L : 1L;
                _hipAt.Add(isFront ? front : hind);
                _hipWidth.Add(isFront ? ShoulderWidth * chest : HipWidth * haunch);
                _side.Add(side);
                var hip = _hip(l, up, fwd, new Vector3(default(Vector3.CtorZero)));
                var foot = hip - (up * this.Ground.HeightOf(hip.X, hip.Y, hip.Z));
                _ideal.Add(foot.Clone());
                Feet.Add(new FootState(foot));
                Joints.Add(new JointDef(JointKind.Thigh, chain: l, side: side));
                Joints.Add(new JointDef(JointKind.Shin, chain: l, side: side));
                // La pata de pezuña suma la caña (`fauna_por_planeta.md` §6).
                if (ThreeBone)
                {
                    Joints.Add(new JointDef(JointKind.Cannon, chain: l, side: side));
                }
            }
        }
        // Patas largas de dos huesos (§4.3.5): de pie, que las rodillas no
        // se crucen en X.
        double cross = UncrossedStand(Genome);
        if (_legged && cross > 0L)
        {
            _standMin = cross;
            _standHeight = System.Math.Max(_standHeight, _standMin);
        }
        // Alas de manta: tres articulaciones por lado, movidas con fórmula.
        if (sp.Plan == BodyPlan.Manta)
        {
            foreach (long side in DartList<long>.Of(new long[] { -1L, 1L }))
            {
                for (long i = 1; i <= 3; i++)
                {
                    Joints.Add(new JointDef(JointKind.Wing, index: i, side: side));
                }
            }
        }
        // Alas de plumas (§16.3): raíz y punta por lado, después de las de
        // manta y antes de las orejas. Las que vuelan con jinete (§17.13.1,
        // §20.3): hombro, codo y muñeca.
        if (sp.Wings && (sp.Plan != BodyPlan.Manta))
        {
            long segments = sp.FliesMounted ? 3L : 2L;
            foreach (long side in DartList<long>.Of(new long[] { -1L, 1L }))
            {
                for (long i = 1; i <= segments; i++)
                {
                    Joints.Add(new JointDef(JointKind.Wing, index: i, side: side));
                }
            }
        }
        // Vela de costillas (`criaturas.md` §20.4): una articulación por
        // costado, después de las alas.
        if (sp.GlidePart == GlidePart.RibSail)
        {
            Joints.Add(new JointDef(JointKind.Sail, side: -1L));
            Joints.Add(new JointDef(JointKind.Sail, side: 1L));
        }
        // Orejas con resorte (§4.5): al final, para no correr los índices.
        if (sp.Ears != EarStyle.None)
        {
            Joints.Add(new JointDef(JointKind.Ear, side: -1L));
            Joints.Add(new JointDef(JointKind.Ear, side: 1L));
        }
        // Ojos (§4.5.3): parpadean y miran por su cuenta. Si no caben en el
        // tope de 64 articulaciones (Nuevefaroles y sus nueve colas), quedan
        // fijos en la cabeza.
        if (Joints.Length + 2 <= MaxJoints)
        {
            Joints.Add(new JointDef(JointKind.Eye, side: -1L));
            Joints.Add(new JointDef(JointKind.Eye, side: 1L));
        }
        _forward.SetFrom(fwd);
        _prevForward.SetFrom(fwd);
        _lookDir.SetFrom(fwd);
        _tailDir.SetFrom(-fwd);
        _rng = Genome.Seed * 2654435761L + 1;
        _pickIdleLook();
        Frames = new double[Joints.Length * 12];
        _prevFrames = new double[Joints.Length * 12];
        _writeFrames(Frames);
        _prevFrames.SetAll(0L, Frames);
    }

    /// <summary>Si las patas son de pezuña (tres huesos, `fauna_por_planeta.md` §6).</summary>
    public bool Hoofed
    {
        get => Genome.Species.Foot == FootStyle.Hoof;
    }

    /// <summary>Ave de corral (gallina, faisán): bípeda con pata de ave.</summary>
    public bool Taloned
    {
        get => Genome.Species.Foot == FootStyle.Talon;
    }

    /// <summary>Pata de tres huesos (muslo, pierna, caña): pezuña y ave.</summary>
    public bool ThreeBone
    {
        get => Hoofed || Taloned;
    }

    /// <summary>
    /// Altura de pie de una pata de dos huesos de [leg] u con las caderas a
    /// [gap] u (`criaturas.md` §4.3.5): 0,85 × la pata, o más estirada si
    /// así las rodillas (la delantera dobla atrás, la trasera adelante) se
    /// cruzarían: las dos juntas salen a lo más 0,8 × [gap] de su cadera.
    /// Con las patas más largas que el cuerpo (Itor: 1,36 u de pata, 0,63
    /// u entre caderas) a 0,85 salían 0,44 u cada una y se cruzaban.
    /// Dónde van los hombros y la cadera en la columna de [n] eslabones
    /// (índices, §4.3.1 y §19.2): hombros detrás de la cabeza y el cuello,
    /// con el centro de masa entre ellos y la cadera; la bípeda, con la
    /// cadera bajo el centro de masa.
    /// </summary>
    public static (double, double) _anchors(CreatureGenome genome, long n, DartList<double> radii)
    {
        long legs = genome.Species.LegCount;
        double hind = (legs == 2) ? BodyFit.BipedHips(radii) : (double)(n - 1);
        double headR = radii[0] * 1.15 * genome.HeadScale;
        double len = genome.SpineLength;
        double front = (legs == 4) ? BodyFit.ShouldersFor(ShoulderAt(genome, n, headR), BodyFit.MassCenter(radii), hind, minFront: (len <= 0L) ? 0.0 : (System.Math.Min(headR * 1.2, len * 0.42) / len) * (n - 1)) : hind;
        return (front, hind);
    }

    /// <summary>
    /// La altura de pie que pide [standFor] si las rodillas se cruzarían
    /// (cuadrúpeda de dos huesos), o 0 si no hace falta. La usa también la
    /// silla (`MountTuning.saddleHeight`).
    /// </summary>
    public static double UncrossedStand(CreatureGenome g)
    {
        return _uncrossed.PutIfAbsent(g, () => _computeUncrossed(g));
    }

    public static double _computeUncrossed(CreatureGenome g)
    {
        var sp = g.Species;
        if ((sp.LegCount != 4) || (sp.Foot == FootStyle.Hoof))
        {
            return 0.0;
        }
        if (sp.Foot == FootStyle.Talon)
        {
            return 0.0;
        }
        long n = sp.SpineCount;
        var (front, hind) = _anchors(g, n, _resample(g.SpineRadii(), n));
        double gap = (System.Math.Abs((front - hind)) / System.Math.Max((double)1L, (double)(n - 1))) * g.SpineLength;
        double need = StandFor(g.LegLength, gap);
        return (need > g.LegLength * 0.85 + 1e-9) ? need : 0.0;
    }

    public static double StandFor(double leg, double gap)
    {
        var (a, b, _) = LegShares(false);
        double up = leg * a;
        double low = leg * b;
        double knee(double d)
        {
            double x = (up * up - low * low + d * d) / (2L * d);
            return System.Math.Sqrt(System.Math.Max(0.0, up * up - x * x));
        }
        double lo = leg * 0.85;
        double hi = leg * 0.97;
        if (2L * knee(lo) <= 0.8 * gap)
        {
            return lo;
        }
        for (long k = 0; k < 30; k++)
        {
            double mid = (lo + hi) / 2L;
            if (2L * knee(mid) <= 0.8 * gap)
            {
                hi = mid;
            }
            else
            {
                lo = mid;
            }
        }
        return hi;
    }

    /// <summary>
    /// Partes del largo de la pata: muslo, pierna y caña. La de almohadilla
    /// no tiene caña.
    /// </summary>
    public static (double, double, double) LegShares(bool hoof)
    {
        return hoof ? (0.4, 0.34, 0.26) : (0.52, 0.48, 0.0);
    }

    /// <summary>
    /// Ángulo de la caña con la vertical (rad, hacia atrás) según el avance
    /// del paso ([swing] 0–1): 0,12 apoyada y hasta 1,2 a mitad del paso.
    /// </summary>
    public static double CannonAngle(double swing)
    {
        return 0.12 + 1.08 * System.Math.Sin(System.Math.PI * D.Clamp((double)swing, 0.0, 1.0));
    }

    /// <summary>
    /// Volando, dónde va el pie desde la cadera (adelante, arriba; × el largo
    /// de la pata, §4.3.3): dobladas y sueltas bajo el cuerpo, como en
    /// pleno salto. Las de atrás, un poco más atrás y más largas.
    /// </summary>
    public static (double, double) AirFoot(bool threeBone, bool front)
    {
        return threeBone ? (front ? (-0.18, -0.59) : (-0.22, -0.81)) : (front ? (0.0, -0.62) : (-0.17, -0.75));
    }

    /// <summary>El cuello ahora: baja al comer y a medias echada.</summary>
    public double _neckLiftNow
    {
        get => ((double)(Gesture switch
        {
            var c3_ when c3_ == BodyGesture.Eat => 0.0,
            var c4_ when (c4_ == BodyGesture.Sleep || c4_ == BodyGesture.Sit) => NeckLift * 0.5,
            var c5_ when c5_ == BodyGesture.Die => 0.0,
            _ => NeckLift,
        }));
    }

    /// <summary>
    /// Índice (con decimales) del hombro en una columna de [n] eslabones:
    /// detrás de la cabeza (radio [headR]) y del cuello de la especie, entre
    /// el 20 y el 42 % del largo.
    /// </summary>
    public static double ShoulderAt(CreatureGenome g, long n, double headR)
    {
        double len = g.SpineLength;
        if (n < 2 || len <= 0L)
        {
            return 0.0;
        }
        double neck = D.Clamp((double)g.Species.NeckLength, 0.0, 0.6);
        double d = len * (0.16 + 0.45 * neck);
        d = System.Math.Max(d, headR * 1.3);
        d = D.Clamp((double)d, len * 0.2, len * 0.42);
        return (d / len) * (n - 1);
    }

    /// <summary>Dónde cuelga cada pata: índice de la columna con decimales.</summary>
    public DartList<double> LegAnchors
    {
        get => DartList<double>.Unmodifiable(_hipAt);
    }

    /// <summary>Distancia del centro del lomo a cada hombro o cadera (u).</summary>
    public DartList<double> LegSpread
    {
        get => DartList<double>.Unmodifiable(_hipWidth);
    }

    public static double _widest(DartList<double> r, long from, long to)
    {
        double m = 0.0;
        for (long i = from; i < to && i < r.Length; i++)
        {
            if (r[i] > m)
            {
                m = r[i];
            }
        }
        return m;
    }

    /// <summary>
    /// Un golpe recibido (`combate.md` §4.6.1): un resorte crítico empuja
    /// la cabeza [peak] u (pico) hacia [dir] y la columna la sigue; la
    /// cabeza además se alza.
    /// Con [at], el golpe entra ahí (`golpes_reales.md` §3.5): el eslabón
    /// de la columna más cercano sale empujado y la cabeza acusa menos.
    /// </summary>
    public void Recoil(Vector3 dir, double peak, Vector3 at = null)
    {
        var up = Ground.Normal;
        var t = dir - (up * dir.Dot(up));
        if (t.Length2 < 1e-10 || peak <= 0L)
        {
            return;
        }
        t.Normalize();
        if (at is not null)
        {
            long best = 0;
            for (long i = 1; i < Spine.Count; i++)
            {
                if (Spine.Point(i).DistanceToSquared(at) < Spine.Point(best).DistanceToSquared(at))
                {
                    best = i;
                }
            }
            if (best > 0)
            {
                Spine.Push(best, t * (peak * 0.35));
                peak *= 0.5;
            }
        }
        // Para un resorte crítico el pico es v0 / (ω·e).
        _recoilVel.AddScaled(t, peak * RecoilOmega * System.Math.E);
        _recoilLift = System.Math.Min(RecoilLiftMax, _recoilLift + (peak / System.Math.Max(0.3, Genome.Size)));
    }

    /// <summary>El retroceso en curso (u), para probar.</summary>
    public double RecoilOffset
    {
        get => _recoil.Length;
    }

    /// <summary>
    /// Una de patas en agua más honda que su altura de pie: flota con el
    /// lomo a ras y pedalea (§18.2).
    /// </summary>
    public bool Swimming
    {
        get => _swimming;
    }

    public void _landFeet()
    {
        System.Func<Vector3, Vector3> q = FootQuery;
        if (q is null)
        {
            return;
        }
        for (long l = 0; l < Feet.Length; l++)
        {
            var f = Feet[l];
            var real = q(f.Swinging ? f.To : f.Planted);
            // Escalonadas, para que no caigan las cuatro a la vez.
            f.Lift(real, 0.12 + 0.04 * l, _standHeight * 0.1);
        }
    }

    /// <summary>
    /// Puntos del terreno exactos para los apoyos (si no, el plano local).
    /// Metida en la roca ([_inRock]), lo que da más de [buriedRise] sobre el
    /// punto preguntado sale de adentro del sólido (su cima, no un suelo):
    /// ahí vale el plano local. Si no, los pies y el lomo subían a esa cima
    /// y la siguiente consulta daba otra más arriba (2026-12-16). Fuera de
    /// la roca, la consulta tal cual (un escalón de verdad cuenta).
    /// </summary>
    public System.Func<Vector3, Vector3> FootQuery
    {
        get => (_footRaw is null) ? (System.Func<Vector3, Vector3>)(null) : (System.Func<Vector3, Vector3>)(_footGuard);
        set
        {
            _footRaw = @value;
        }
    }

    public Vector3 _footAt(Vector3 p)
    {
        var g = _footRaw(p);
        if ((!_inRock) || (g - p).Dot(Ground.WaterUp) <= BuriedRise)
        {
            return g;
        }
        return p - (Ground.Normal * Ground.HeightOf(p.X, p.Y, p.Z));
    }

    /// <summary>Cuánto avanza (u) antes de refrescar el suelo.</summary>
    public double GroundRefreshDistance
    {
        get => 0.2 + 0.1 * Genome.Size;
    }

    public void _refreshGround(double dt)
    {
        _lastDt = dt;
        System.Func<Vector3, double, LocalGround> src = GroundSource;
        if (src is null)
        {
            return;
        }
        _groundAge += dt;
        var probe = Center;
        probe.AddScaled(Velocity, GroundLead);
        // Quieta y en seco, el suelo no cambia: cada [groundPeriodStill] s.
        double period = (Speed < 0.05 && Ground.WaterHeight <= 0L) ? GroundPeriodStill : GroundPeriod;
        if (_groundAge < period && probe.DistanceToSquared(_groundAt) < GroundRefreshDistance * GroundRefreshDistance)
        {
            _fixFarLinks();
            return;
        }
        var next = src(probe, GroundReach);
        _groundAt.SetFrom(probe);
        _groundAge = 0.0;
        // Un suelo más de [buriedRise] sobre el propio centro es la roca en la
        // que se metió (una pared de cueva): la consulta busca desde 0,35 u
        // sobre el punto hacia abajo y, si empieza en la roca, da la cima del
        // sólido (hasta 1 u más arriba). El cuerpo subía a ella, la siguiente
        // daba otra más arriba y atravesaba la roca a metros por cuadro
        // (2026-12-16, «explosión de polígonos»). Se queda con el suelo que
        // tenía; la pared la empuja de lado.
        if (GroundRefreshes > 0 && (next.Point - probe).Dot(next.WaterUp) > BuriedRise)
        {
            _inRock = true;
            _fixFarLinks();
            return;
        }
        _inRock = false;
        Ground.SetFrom(next);
        if (Airborne)
        {
            // Alto, a nivel; al bajar vuelve de a poco la inclinación real, que
            // hace falta para rozar una loma y posarse (§4.3.4).
            double high = (probe - next.Point).Dot(next.WaterUp);
            double body = Spine.RestLength + _standHeight;
            double k = D.Clamp((double)((high - body) / body), 0.0, 1.0);
            if (k > 0L)
            {
                Ground.LevelOut(k * k * (3L - 2L * k));
            }
        }
        // Recién armada: los pies se apoyaron en el plano; al suelo real.
        System.Func<Vector3, Vector3> q = FootQuery;
        if ((GroundRefreshes == 0) && (q is not null) && (!_swimming))
        {
            foreach (var f in Feet)
            {
                f.Snap(q(f.Planted));
            }
        }
        GroundRefreshes++;
        _fixFarLinks(all: true);
    }

    /// <summary>
    /// Después del paso: los eslabones lejanos que quedaron cerca del suelo
    /// se miden en donde terminaron y, si quedaron adentro, salen (§4.7.1).
    /// Así nada queda dentro aunque se haya movido mucho en el paso (15 Hz).
    /// </summary>
    public void _settleFarLinks()
    {
        System.Func<Vector3, Vector3> q = FootQuery;
        if (q is null)
        {
            return;
        }
        var n = Ground.Normal;
        double far2 = (GroundReach * FarShare) * (GroundReach * FarShare);
        foreach (var c in D.Build(new DartList<VerletChain>(), l7_ =>
        {
            l7_.Add(Spine);
            l7_.AddAll(Tails);
        }))
        {
            double[] fix = c.GroundFix;
            double[] at = c.FixAt;
            double[] pos = c.Pos;
            double[] prev = c.Prev;
            for (long i = c.Pinned ? 1L : 0L; i < c.Count; i++)
            {
                long k = i * 3;
                double dx = pos[k] - Ground.Point.X;
                double dy = pos[k + 1] - Ground.Point.Y;
                double dz = pos[k + 2] - Ground.Point.Z;
                double along = dx * n.X + dy * n.Y + dz * n.Z;
                if (dx * dx + dy * dy + dz * dz - along * along < far2)
                {
                    continue;
                }
                double r = c.Radii[i];
                double est = c.HeightAt(Ground, i);
                if (est > r + NearGround * System.Math.Max(0.5, Genome.Size))
                {
                    continue;
                }
                var p = _sFix;
                p.SetValues(pos[k], pos[k + 1], pos[k + 2]);
                // Si casi no se movió desde la última medida, sirve la que hay.
                bool fresh = double.IsNaN(at[k]);
                if (!fresh)
                {
                    double mx = p.X - at[k];
                    double my = p.Y - at[k + 1];
                    double mz = p.Z - at[k + 2];
                    fresh = mx * mx + my * my + mz * mz >= FixMove * FixMove;
                }
                if (fresh)
                {
                    var g = q(p);
                    fix[i] = Ground.HeightOf(g.X, g.Y, g.Z);
                    at[k] = p.X;
                    at[k + 1] = p.Y;
                    at[k + 2] = p.Z;
                    FixQueries++;
                }
                double h = c.HeightAt(Ground, i);
                if (h >= r)
                {
                    continue;
                }
                double push = r - h;
                for (long a = 0; a < 3; a++)
                {
                    double na = (a == 0) ? n.X : ((a == 1) ? n.Y : n.Z);
                    pos[k + a] += na * push;
                    // El empujón no es velocidad (como el choque de la cadena).
                    prev[k + a] += na * push;
                }
            }
        }
    }

    /// <summary>
    /// Lejos del centro del parche (más de [farShare] de su alcance) la
    /// cuadrática se aparta del terreno: los eslabones de ahí que están
    /// cerca del suelo (colas, serpientes) miden el suelo real con
    /// [footQuery] y guardan la diferencia en `groundFix` (§4.7.1). Se
    /// vuelve a medir cuando el eslabón avanzó [fixMove] u, en el punto
    /// adelantado a donde va (como el parche); si el parche cambió, todos.
    /// </summary>
    public void _fixFarLinks(bool all = false)
    {
        System.Func<Vector3, Vector3> q = FootQuery;
        if (q is null)
        {
            return;
        }
        var n = Ground.Normal;
        double far2 = (GroundReach * FarShare) * (GroundReach * FarShare);
        double margin = NearGround * System.Math.Max(0.5, Genome.Size);
        foreach (var c in D.Build(new DartList<VerletChain>(), l8_ =>
        {
            l8_.Add(Spine);
            l8_.AddAll(Tails);
        }))
        {
            double[] fix = c.GroundFix;
            double[] at = c.FixAt;
            double[] pos = c.Pos;
            double[] prev = c.Prev;
            for (long i = 0; i < c.Count; i++)
            {
                long k = i * 3;
                // Adelantado un paso (la raíz fija no guarda su paso anterior: la
                // cabeza va con la velocidad del cuerpo).
                var p = _sFix;
                if ((i == 0) && c.Pinned)
                {
                    p.SetValues(pos[0], pos[1], pos[2]);
                    p.AddScaled(Velocity, _lastDt);
                }
                else
                {
                    p.SetValues(2L * pos[k] - prev[k], 2L * pos[k + 1] - prev[k + 1], 2L * pos[k + 2] - prev[k + 2]);
                }
                double h = Ground.HeightOf(p.X, p.Y, p.Z);
                double dx = p.X - Ground.Point.X;
                double dy = p.Y - Ground.Point.Y;
                double dz = p.Z - Ground.Point.Z;
                double along = dx * n.X + dy * n.Y + dz * n.Z;
                double off = dx * dx + dy * dy + dz * dz - along * along;
                if (off < far2 || h - fix[i] > c.Radii[i] + margin)
                {
                    fix[i] = 0.0;
                    at[k] = DartDouble.Nan;
                    continue;
                }
                if ((!all) && (!double.IsNaN(at[k])))
                {
                    double mx = p.X - at[k];
                    double my = p.Y - at[k + 1];
                    double mz = p.Z - at[k + 2];
                    if (mx * mx + my * my + mz * mz < FixMove * FixMove)
                    {
                        continue;
                    }
                }
                var g = q(p);
                fix[i] = Ground.HeightOf(g.X, g.Y, g.Z);
                at[k] = p.X;
                at[k + 1] = p.Y;
                at[k + 2] = p.Z;
                FixQueries++;
            }
        }
    }

    /// <summary>
    /// Giro (+ a la derecha) y cabeceo (+ arriba) de la cabeza respecto del
    /// cuerpo, en radianes (§4.5.4).
    /// </summary>
    public double LookYaw
    {
        get => _lookYaw;
    }

    public double LookPitch
    {
        get => _lookPitch;
    }

    /// <summary>La mirada (para probar): meta, rapidez angular y reparto.</summary>
    public global::Worldloom.Core.Math.HeadAim HeadAim
    {
        get => _aim;
    }

    /// <summary>Si va en el aire de un salto.</summary>
    public bool Leaping
    {
        get => _leapT >= 0L;
    }

    public double _rand()
    {
        _rng = (_rng * 1103515245 + 12345) & 0x7fffffff;
        return (double)_rng / 0x7fffffff;
    }

    public void _pickIdleLook()
    {
        _idleLeft = 2.0 + _rand() * 3.5;
        _idleYaw = (_rand() * 2L - 1L) * 1.1;
        _idlePitch = (_rand() < 0.2) ? 0.3 : (_rand() - 0.6) * 0.4;
    }

    /// <summary>
    /// Cuánto sube y baja el lomo con los pasos (u): para que el jinete
    /// sienta la montura (`criaturas.md` §7.3).
    /// </summary>
    public double RiderBob
    {
        get => (-_dipS) * 1.4 - System.Math.Abs(_surge) * _standHeight * 0.02;
    }

    /// <summary>Inclinación actual en la curva (rad), para el jinete.</summary>
    public double Bank
    {
        get => _bank;
    }

    /// <summary>
    /// Dónde va la silla a lo largo de la columna (0 cabeza – 1 cola) en
    /// las que no tienen patas delanteras (§7.3.1, §7.3.6): las serpientes
    /// sobre el cuello, el primer cuarto; las demás, al medio.
    /// </summary>
    public static double SaddleShare(SpeciesDef s)
    {
        return (s.Plan == BodyPlan.Serpent) ? 0.25 : 0.5;
    }

    /// <summary>
    /// La línea de la columna en la silla (sin el alto del lomo), con los
    /// eslabones de ahora: lo que el jinete lleva debajo (§7.3).
    /// Cuánto le falta al cuerpo para llevar la silla a [seat] (§7.3.8):
    /// el resorte del jinete (`CreatureController._carry`). [fwd]: hacia
    /// donde mira el jinete (unitario; las de agua, con su cabeceo).
    ///
    /// Las nadadoras llevan la cabeza a su lugar delante de la silla, a lo
    /// largo de [fwd], y el cuerpo la sigue. Con el error medido en la silla
    /// y aplicado a la cabeza (la raíz de la cadena), un cuerpo doblado no
    /// iba hacia donde lo empujaban: la cabeza daba vueltas alrededor del
    /// jinete a ~5 u/s con la serpiente enroscada en anillo, para siempre.
    /// </summary>
    public Vector3 RideError(Vector3 seat, Vector3 fwd)
    {
        if (!_isSwimmer)
        {
            return seat - SaddleSpine;
        }
        long i = D.Clamp(D.Floor(SaddleAt), 0L, Spine.Count - 1);
        double arc = 0.0;
        for (long j = 0; j < i && j < Spine.Lengths.Length; j++)
        {
            arc += Spine.Lengths[j];
        }
        if (i < Spine.Lengths.Length)
        {
            arc += Spine.Lengths[i] * (SaddleAt - i);
        }
        return seat + (fwd * arc) - Spine.Point(0L);
    }

    public Vector3 SaddleSpine
    {
        get
        {
            long i = D.Clamp(D.Floor(SaddleAt), 0L, Spine.Count - 1);
            long k = System.Math.Min(i + 1, Spine.Count - 1);
            double t = SaddleAt - i;
            var a = Spine.Point(i);
            return a + ((Spine.Point(k) - a) * t);
        }
    }

    /// <summary>
    /// Lo más que dobla un eslabón (rad): nunca más de 26°, y repartido
    /// para que la columna doble poco a poco (§19.3).
    /// </summary>
    public static double LinkBend(long n, double total, double cap)
    {
        return System.Math.Min(cap, (1.6 * total) / System.Math.Max((double)1L, (double)(n - 1)));
    }

    /// <summary>
    /// Deja [look] dentro de los topes de §19.3: primero contra la cadera
    /// (girando sobre [up]) y al final contra el cuello, que manda.
    /// </summary>
    public void _limitHead(Vector3 look, Vector3 up)
    {
        long n = Spine.Count;
        if (n < 2)
        {
            return;
        }
        double[] p = Spine.Pos;
        if (_legged && n >= 3)
        {
            long k = (n - 1) * 3;
            long m = (n - 2) * 3;
            var hips = _tangentKeep(Vector3.Create(p[m] - p[k], p[m + 1] - p[k + 1], p[m + 2] - p[k + 2]), up);
            var flat = _tangentKeep(look, up);
            if (hips.Length2 > 1e-10 && flat.Length2 > 1e-10)
            {
                hips.Normalize();
                flat.Normalize();
                double yaw = System.Math.Atan2(up.Dot(hips.Cross(flat)), hips.Dot(flat));
                if (System.Math.Abs(yaw) > HeadToHips)
                {
                    _rotAbout(look, up, D.Sign(yaw) * HeadToHips - yaw);
                }
            }
        }
        var neck = Vector3.Create(_neckHead.X - p[3], _neckHead.Y - p[4], _neckHead.Z - p[5]);
        if (neck.Length2 < 1e-10)
        {
            return;
        }
        neck.Normalize();
        double c = D.Clamp((double)look.Dot(neck), -1.0, 1.0);
        double ang = System.Math.Acos(c);
        if (ang <= HeadToNeck)
        {
            return;
        }
        var axis = neck.Cross(look);
        if (axis.Length2 < 1e-10)
        {
            axis = up.Cross(neck);
        }
        if (axis.Length2 < 1e-10)
        {
            return;
        }
        axis.Normalize();
        look.SetFrom(neck);
        _rotAbout(look, axis, HeadToNeck);
        look.Normalize();
    }

    /// <summary>
    /// Por el aire (`criaturas.md` §4.3.4, §20.9.6): corre los marcos
    /// dibujados [f] para que la silla (a [gap] sobre el lomo) quede en
    /// [seat], el jinete dibujado, a lo más [most] u. Devuelve cuánto corrió.
    ///
    /// El cuerpo persigue al jinete con un resorte medido en la silla, pero
    /// la silla va atrás de la cabeza en la cadena y se queda más atrás cuanto
    /// más rápido va (medido en picada, 17,5 u/s: 0,55 u a 60 FPS), y el
    /// controlador le pide la velocidad una vez por cuadro: a 25 FPS, 1,07 u,
    /// más que lo que se corre el jinete (0,6 × tamaño). En el aire nada lo
    /// ata al suelo, así que el dibujo va pegado al jinete y la física sigue
    /// persiguiendo detrás.
    /// </summary>
    public double SeatFramesAt(double[] f, Vector3 seat, double gap = 0.0, double most = double.PositiveInfinity)
    {
        SaddleFrom(f, _seatTmpP, _seatTmpU, _seatTmpF, gap: gap);
        var d = seat - _seatTmpP;
        double len = d.Length;
        if (len > most)
        {
            d.Scale(most / len);
        }
        _drawShift.SetFrom(d);
        _shiftFrames(f, d);
        return System.Math.Min(len, most);
    }

    /// <summary>
    /// Ya en el suelo, lo que [seatFramesAt] corría el dibujo se apaga en
    /// ~0,25 s: al posarse a 12 u/s eran ~0,4 u y saltaba de golpe.
    /// </summary>
    public void FadeSeatFrames(double[] f, double dt)
    {
        if (_drawShift.Length2 < 1e-8)
        {
            return;
        }
        _drawShift.Scale(System.Math.Exp((-12L) * dt));
        _shiftFrames(f, _drawShift);
    }

    public static void _shiftFrames(double[] f, Vector3 d)
    {
        for (long o = 0; o + 2 < f.Length; o += 12L)
        {
            f[o] += d.X;
            f[o + 1] += d.Y;
            f[o + 2] += d.Z;
        }
    }

    /// <summary>Grosor del lomo en la silla (u): para abrir las piernas del jinete.</summary>
    public double SaddleGirth
    {
        get
        {
            long i = D.Clamp(D.Floor(SaddleAt), 0L, Spine.Count - 1);
            long k = System.Math.Min(i + 1, Spine.Count - 1);
            double f = SaddleAt - i;
            return Spine.Radii[i] + (Spine.Radii[k] - Spine.Radii[i]) * f;
        }
    }

    /// <summary>
    /// La silla en los marcos [f] (los que se dibujan, ya interpolados):
    /// [pos] encima del lomo a [gap] u, [up] la normal del lomo (con su
    /// cabeceo y su alabeo reales) y [fwd] hacia la cabeza. Así el jinete
    /// sube, baja y se inclina con el cuerpo, sin flotar ni hundirse.
    /// </summary>
    public void SaddleFrom(double[] f, Vector3 pos, Vector3 up, Vector3 fwd, double gap = 0.0)
    {
        long i = D.Clamp(D.Floor(SaddleAt), 0L, Spine.Count - 1);
        long k = System.Math.Min(i + 1, Spine.Count - 1);
        double t = SaddleAt - i;
        double at(long j, long c)
        {
            return f[j * 12 + c] + (f[k * 12 + c] - f[j * 12 + c]) * t;
        }
        pos.SetValues(at(i, 0L), at(i, 1L), at(i, 2L));
        up.SetValues(at(i, 6L), at(i, 7L), at(i, 8L));
        fwd.SetValues(at(i, 9L), at(i, 10L), at(i, 11L));
        if (up.Length2 < 1e-12)
        {
            up.SetFrom(Ground.Normal);
        }
        up.Normalize();
        // Adelante, perpendicular a la normal del lomo.
        fwd.AddScaled(up, -fwd.Dot(up));
        if (fwd.Length2 < 1e-12)
        {
            fwd.SetFrom(_forward);
        }
        fwd.Normalize();
        pos.AddScaled(up, SaddleRise(gap));
    }

    /// <summary>Del centro de la columna a la silla (u), con [gap] sobre el lomo.</summary>
    public double SaddleRise(double gap)
    {
        return SaddleGirth * BackShape.Top + gap;
    }

    (double Half, double Top)? _backShape;
    /// <summary>El lomo bajo la silla, en veces su radio (`criaturas.md` §7.3.11).</summary>
    public (double Half, double Top) BackShape => _backShape ??= CreatureBack.Shape(Genome.Species, SaddleAt / System.Math.Max(1, Spine.Count - 1));

    public bool _legged
    {
        get => Genome.Species.LegCount > 0;
    }

    public bool _swimmerPlan
    {
        get => ((bool)(Genome.Species.Plan switch
        {
            var c9_ when ((c9_ == BodyPlan.Fish || c9_ == BodyPlan.Manta) || c9_ == BodyPlan.Serpent) => true,
            _ => false,
        }));
    }

    /// <summary>
    /// Nada como pez o serpiente de agua. Montada y fuera del agua no: va
    /// como una de tierra, con la cabeza y el lomo sobre el suelo. Antes la
    /// serpiente montada en la orilla quedaba con la cabeza en el aire y el
    /// lomo y la cola levantados y temblando (`criaturas.md` §7.3.8, dueño
    /// 0.5.4).
    /// </summary>
    public bool _isSwimmer
    {
        get => _swimmerPlan && (!(Ridden && (!_rideInWater)));
    }

    /// <summary>
    /// Montada: va nadando (la cabeza o el parche con agua). Pasa a tierra
    /// solo tras [rideDryDelay] s fuera del agua: en la orilla misma no
    /// salta de un modo al otro.
    /// </summary>
    public bool RideInWater
    {
        get => _rideInWater;
    }

    /// <summary>Posición de la cabeza (eslabón 0).</summary>
    public Vector3 HeadPosition
    {
        get => Spine.Point(0L);
    }

    /// <summary>Centro aproximado del cuerpo.</summary>
    public Vector3 Center
    {
        get => Spine.Point(D.DivInt(Spine.Count, 2));
    }

    /// <summary>
    /// Las esferas de su cuerpo para el contacto (`combate.md` §18.12): la
    /// cabeza, cada eslabón de la columna, cada pata (de la cadera al pie,
    /// en dos esferas) y cada eslabón de las colas. (parte, centro, radio).
    /// </summary>
    public DartList<(JointKind, Vector3, double)> HitSpheres()
    {
        var @out = DartList<(JointKind, Vector3, double)>.Of(new (JointKind, Vector3, double)[]
        {
            (JointKind.Head, HeadPosition, HeadRadius),
        });
        for (long i = 1; i < Spine.Count; i++)
        {
            @out.Add((JointKind.Spine, Spine.Point(i), System.Math.Max(0.04, Spine.Radii[i])));
        }
        var up = Ground.Normal;
        double legR = System.Math.Max(0.05, Genome.LegLength * 0.14);
        for (long l = 0; l < Feet.Length; l++)
        {
            var hip = _hip(l, up, _forward, new Vector3(default(Vector3.CtorZero)));
            var foot = Feet[l].Position;
            // La pierna: el muslo (a un tercio) y la caña (a dos tercios).
            @out.Add((JointKind.Thigh, hip + ((foot - hip) * 0.33), legR * 1.2));
            @out.Add((JointKind.Shin, hip + ((foot - hip) * 0.72), legR));
        }
        foreach (var t in Tails)
        {
            for (long i = 1; i < t.Count; i++)
            {
                @out.Add((JointKind.Tail, t.Point(i), System.Math.Max(0.03, t.Radii[i])));
            }
        }
        return @out;
    }

    public Vector3 Forward
    {
        get => _forward;
    }

    public double Speed
    {
        get => Velocity.Length;
    }

    public global::Worldloom.Features.Creatures.Domain.Body.Gait Gait
    {
        get => (Planner is { } t11_ ? t11_.Gait : default(global::Worldloom.Features.Creatures.Domain.Body.Gait));
    }

    /// <summary>Un paso fijo de física (`dt` = 1/60 en el nivel A, 1/30 en el B).</summary>
    public void Step(double dt)
    {
        _prevFrames.SetAll(0L, Frames);
        // Al despegar y al posarse mide el suelo de nuevo (§4.3.4).
        if (_wasAirborne != Airborne)
        {
            _groundAge = DartDouble.Infinity;
        }
        _refreshGround(dt);
        bool wet = (!Ridden) || Ground.WaterHeight > 0L || Spine.UnderWater(Ground, 0L);
        _rideDry = wet ? 0.0 : _rideDry + dt;
        _rideInWater = wet || _rideDry < RideDryDelay;
        // Aterrizó (§4.7.1): las patas recogidas bajan al suelo real con un
        // paso corto cada una (si no, quieta, ninguna da un paso y el lomo
        // queda sobre pies apoyados en el aire).
        if (_wasAirborne && (!Airborne))
        {
            _landFeet();
        }
        if ((!Airborne) && _airFold > 0L)
        {
            _airFold = (_airFold < 1e-3) ? 0.0 : _airFold * System.Math.Exp((-12L) * dt);
        }
        _wasAirborne = Airborne;
        var up = Ground.Normal;
        // ¿Nada una de patas? (§18.2): el agua le pasa la altura de pie.
        double midR = Spine.Radii[D.DivInt(Spine.Count, 2)];
        _swimming = (!Airborne) && _legged && (!_isSwimmer) && Ground.WaterHeight > _standHeight + midR * SwimAbove;
        double floatH = Ground.WaterHeight - midR * FloatSink;
        // ── Locomoción: la cabeza sigue la velocidad pedida ───────────────
        double maxAccel = (4.0 + 6L * Genome.Size) * AccelScale;
        var want = DesiredVelocity.Clone();
        // Anticipación: quieta y le piden andar, se agacha 0,08–0,16 s antes
        // de arrancar (no montada: ahí manda el jinete).
        bool wants = want.Length > 0.15 * System.Math.Max(0.5, Genome.Size);
        // Las chicas salen disparadas; las grandes se preparan más.
        if (_legged && Genome.Size >= 0.3 && AccelScale <= 1.5 && wants && (!_wanted) && Speed < 0.05)
        {
            _windup = 0.08 + 0.08 * System.Math.Min(1.0, Genome.Size);
        }
        _wanted = wants;
        if (_windup > 0L)
        {
            _windup -= dt;
            // Gira hacia donde va a salir y apenas avanza (si se quedara quieta,
            // las patas tendrían que alcanzarla después a saltos).
            if (want.Length2 > 1e-8)
            {
                if (_isSwimmer)
                {
                    _turnToward(_forward, _tangent(want, up), 3L * dt);
                }
                else
                {
                    _windupDir = _tangent(want, up);
                }
            }
            want.Scale(0.25);
        }
        if (Airborne)
        {
            // En el aire va donde le piden, también arriba y abajo.
        }
        else if (!_isSwimmer)
        {
            want = Ridden ? _alongSlope(want, up) : _tangentKeep(want, up);
            // Con patas gira antes de ir hacia atrás o de lado (§4.5.6): avanza
            // dentro de un cono, más lento cuanto más tiene que girar.
            // (Montada o lanzándose, accelScale alto, manda quien la lleva.)
            if (_legged && (FaceTarget is null) && AccelScale <= 1.5)
            {
                _steer = (want.Length2 > 1e-6) ? (Vector3)(want.Normalized()) : (Vector3)(null);
                want = _turnFirst(want, up);
            }
            else
            {
                _steer = null;
            }
        }
        else
        {
            want = _swimPlane(want, up);
        }
        if (_isSwimmer || Airborne)
        {
            _steer = null;
        }
        var dv = want - Velocity;
        double dvl = dv.Length;
        if (dvl > maxAccel * dt)
        {
            dv.Scale((maxAccel * dt) / dvl);
        }
        Velocity.Add(dv);
        double sp2 = Velocity.Length;
        var face = FaceTarget;
        if (_isSwimmer || Airborne)
        {
            // Gira con un tope: las grandes giran más despacio. Volando, quieta
            // en el aire, encara a su blanco.
            double turn = (6L / System.Math.Max(0.6, Genome.Size)) * dt;
            if ((!Airborne) && (face is not null) && (face - Center).Length2 > 1e-4)
            {
                // Montada (§7.3.8): mira hacia donde mira el jinete, no hacia
                // donde la empuja el resorte de la silla.
                _turnToward(_forward, (face - Center).Normalized(), turn);
            }
            else if (sp2 > 0.05)
            {
                _turnToward(_forward, Velocity.Normalized(), turn);
            }
            else if (Airborne && (face is not null) && (face - Center).Length2 > 1e-4)
            {
                _turnToward(_forward, (face - Center).Normalized(), turn);
            }
        }
        else if ((face is not null) && _tangentKeep(face - Center, up).Length2 > 1e-4)
        {
            // Encara a su blanco (§4.6.1), aunque se mueva de lado.
            _turnSmooth(_tangent(face - Center, up), up, dt);
        }
        else if (_windupDir is not null)
        {
            // La anticipación: gira hacia donde va a salir (§4.6.1, suave).
            _turnSmooth(_windupDir, up, dt);
        }
        else if ((_steer is not null) && _wanted)
        {
            // Gira hacia donde le piden ir, no hacia donde ya va (§4.5.6).
            _turnSmooth(_steer, up, dt);
        }
        else if (sp2 > 0.05)
        {
            _turnSmooth(_tangent(Velocity, up), up, dt);
        }
        else
        {
            // Quieta: si lo que mira pasa el tope del cuello, gira el cuerpo
            // (§4.5.6); si no, deja de girar.
            // Despacio, a pasitos: como mucho [pivotTop] rad/s.
            _turnSmooth(_lookBeyondNeck(up), up, dt, topScale: (PivotTop * System.Math.Max(0.6, Genome.Size)) / TurnTop);
        }
        _windupDir = null;
        // Peso: aceleración hacia adelante, suavizada.
        double accel = (dt > 0L) ? (sp2 - _lastSpeed) / dt : 0.0;
        _lastSpeed = sp2;
        // (En la anticipación solo se agacha: el anca baja con el arranque.)
        double surgeWant = (_windup > 0L) ? 0.0 : D.Clamp((double)(accel / System.Math.Max(1e-6, maxAccel / AccelScale)), -1.0, 1.0);
        _surge += (surgeWant - _surge) * System.Math.Min(1.0, 8L * dt);
        // Curva: se inclina hacia dentro (aceleración centrípeta = giro × v).
        double turnSin = up.Dot(_prevForward.Cross(_forward));
        double yawRate = (dt > 0L) ? System.Math.Asin(D.Clamp((double)turnSin, -1.0, 1.0)) / dt : 0.0;
        _prevForward.SetFrom(_forward);
        double bankWant = _isSwimmer ? D.Clamp((double)(((yawRate * sp2) / 9.8) * 0.6), -0.35, 0.35) : D.Clamp((double)(((yawRate * sp2) / 9.8) * 1.2), -0.3, 0.3);
        _bank += (bankWant - _bank) * System.Math.Min(1.0, 6L * dt);
        // Girando despacio o quieta (§4.5.6): la columna gira con el cuerpo
        // alrededor de su centro (si no, solo giraban las patas). Andando
        // rápido, la cabeza ya lleva la columna.
        if (_legged && (!Airborne) && (_yawStep != 0))
        {
            double slow = 1L - System.Math.Min(1.0, sp2 / (0.5 * System.Math.Max(0.5, Genome.Size)));
            // Despacio, a pasitos: como mucho [pivotTop] rad/s.
            double most = PivotTop * dt;
            if (slow > 0L)
            {
                _pivotSpine(up, D.Clamp((double)(_yawStep * slow), -most, most));
            }
        }
        bool turning = _yawStep != 0;
        _yawStep = 0.0;
        // Corriendo baja lo justo para que la pata apoyada llegue (§5.2.6).
        double crouch = ((Planner is null) || Ridden || Airborne || _swimming) ? 0.0 : System.Math.Max(0.0, _standHeight - RunStand * Genome.LegLength) * Planner.Fastness(sp2);
        _runDip += (crouch - _runDip) * System.Math.Min(1.0, 10L * dt);
        _stepTalk(dt);
        var head = Spine.Point(0L);
        head.AddScaled(Velocity, dt);
        if (Airborne)
        {
            // Volando: sin resorte a la altura de pie; el suelo, solo tope.
            double h = Ground.HeightOf(head.X, head.Y, head.Z) - Spine.GroundFix[0];
            double floor = Spine.Radii[0] + _standHeight * 0.5;
            if (h < floor)
            {
                head.AddScaled(up, floor - h);
            }
        }
        else if (_legged)
        {
            double ground0 = _feetHeight();
            double lower = ((double)(Gesture switch
            {
                var c12_ when c12_ == BodyGesture.Sit => 0.25,
                var c13_ when (c13_ == BodyGesture.Sleep || c13_ == BodyGesture.Die) => 0.6,
                _ => 0.0,
            }));
            double targetH = ground0 + _standHeight * (1L - lower - _kneelBy - 0.3 * _bow - Tiredness * 0.12 - ((_windup > 0L) ? (double)(0.04) : (double)(0L))) + Spine.Radii[0] * 0.5 - ((Gesture == BodyGesture.Eat) ? (double)(_standHeight * 0.55) : (double)(0L)) - _stepDip() - LandHead * _landDip * _standHeight - _runDip;
            double h = Ground.HeightOf(head.X, head.Y, head.Z) - Spine.GroundFix[0];
            // Nadando: la cabeza afuera del agua, sin buscar el fondo (§18.2),
            // pero el cuello a lo más a [neckAfloat] sobre el lomo que flota
            // (§7.3.8): con la cabeza más alta el cuello quedaba vertical.
            double want2 = _swimming ? System.Math.Min(floatH + Spine.Radii[0] * 0.9, Ground.WaterHeight - Spine.Radii[1] * FloatSink + Spine.Lengths[0] * System.Math.Sin(NeckAfloat)) : targetH;
            // El agua es un nivel: nadando se mide en vertical, no sobre el
            // suelo real bajo la cabeza (§7.3.8).
            double at = _swimming ? _level(head) : h;
            // Con rapidez acotada: si el suelo bajo ella cambia metros (el borde
            // de un escalón de cueva, el parche que salta de un nivel a otro),
            // el resorte la llevaba a 60 u/s y la columna estallaba
            // (2026-12-16). Así baja o sube a lo más [VerletChain.maxGroundLift].
            double most = VerletChain.MaxGroundLift * dt;
            double nod = D.Clamp((double)((want2 - at) * System.Math.Min(1.0, 12L * dt)), -most, most);
            // Parada, la cabeza baja derecha y no por la normal: en una ladera
            // se iba de costado (§4.5.8).
            head.AddScaled((_swimming || _resting) ? Ground.WaterUp : up, _resting ? nod / System.Math.Max(0.5, up.Dot(Ground.WaterUp)) : nod);
            if (_resting)
            {
                _reachAhead(dt, head, up);
            }
            // Nunca dentro del suelo (al subir una loma corriendo, el resorte se
            // atrasa): tope duro en su radio (§4.7.1).
            double hh = Ground.HeightOf(head.X, head.Y, head.Z) - Spine.GroundFix[0];
            if (hh < Spine.Radii[0])
            {
                head.AddScaled(up, Spine.Radii[0] - hh);
            }
        }
        else if (!_isSwimmer)
        {
            // Sin patas (serpiente…): la cabeza nunca dentro del suelo (§4.7.1).
            double h = Ground.HeightOf(head.X, head.Y, head.Z) - Spine.GroundFix[0];
            if (h < Spine.Radii[0])
            {
                head.AddScaled(up, Spine.Radii[0] - h);
            }
            // La serpiente de agua montada en tierra (§7.3.8): la cabeza baja
            // despacio a ras del suelo; nada más la sostiene en el aire.
            if (Ridden && _swimmerPlan && h > RideHeadRest * Spine.Radii[0])
            {
                double drop = (h - RideHeadRest * Spine.Radii[0]) * System.Math.Min(1.0, RideHeadSettle * dt);
                head.AddScaled(up, -drop);
                double fall = Velocity.Dot(up);
                if (fall > 0L)
                {
                    Velocity.AddScaled(up, -fall);
                }
            }
        }
        else
        {
            // Debajo de la superficie y sobre el fondo (en nado de superficie,
            // la cabeza puede asomar, §18.1). Con el suelo real si está lejos
            // del centro del parche (§4.7.1).
            // La superficie es un nivel (§7.3.8): el tope se mide en vertical.
            // Medido sobre el suelo real (lejos del parche, junto a la orilla),
            // quieta montada la cabeza se hundía donde el fondo baja y salía
            // como una columna donde sube.
            double r = Spine.Radii[0];
            double top = Ground.WaterHeight - r * (SurfaceSwim ? 0.2 : 1.5);
            double lv = _level(head);
            if (Ground.WaterHeight > 0L && lv > top)
            {
                head.AddScaled(Ground.WaterUp, top - lv);
                // Topó con la superficie: lo que subía se acaba. Si no, montada
                // quieta guardaba ~1,3 u/s hacia arriba que nunca la movían y que
                // el agua le pasaba a la cola como empuje.
                double rise = Velocity.Dot(Ground.WaterUp);
                if (rise > 0L)
                {
                    Velocity.AddScaled(Ground.WaterUp, -rise);
                }
            }
            double h = Ground.HeightOf(head.X, head.Y, head.Z) - Spine.GroundFix[0];
            if (h < r)
            {
                head.AddScaled(up, r - h);
                // Topó con el fondo (en la orilla, la playa): lo que iba hacia
                // él se acaba, y otra vez lo que subía contra la superficie. Si
                // no, montada en la orilla el resorte de la silla la empujaba
                // contra la cuña de fondo y superficie sin moverla, y el lomo y la
                // cola se doblaban hacia arriba y temblaban (§7.3.8, 0.5.4).
                if (Ridden)
                {
                    double into = Velocity.Dot(up);
                    if (into < 0L)
                    {
                        Velocity.AddScaled(up, -into);
                    }
                    if (Ground.WaterHeight > 0L && _level(head) >= top - 1e-6)
                    {
                        double rise = Velocity.Dot(Ground.WaterUp);
                        if (rise > 0L)
                        {
                            Velocity.AddScaled(Ground.WaterUp, -rise);
                        }
                    }
                }
            }
        }
        // Retroceso de un golpe (§4.6.1): resorte crítico en la cabeza; la
        // columna la sigue.
        if (_recoil.Length2 > 1e-10 || _recoilVel.Length2 > 1e-10)
        {
            // Paso exacto del resorte crítico (estable con cualquier dt):
            // x' = (x + (v + ωx)·dt)·e^(−ωdt); v' = (v − ω(v + ωx)·dt)·e^(−ωdt).
            const double w = 16.0;
            double ox = _recoil.X;
            double oy = _recoil.Y;
            double oz = _recoil.Z;
            double e = System.Math.Exp((-w) * dt);
            double bx = _recoilVel.X + w * ox;
            double by = _recoilVel.Y + w * oy;
            double bz = _recoilVel.Z + w * oz;
            _recoil.SetValues((ox + bx * dt) * e, (oy + by * dt) * e, (oz + bz * dt) * e);
            _recoilVel.SetValues((_recoilVel.X - w * bx * dt) * e, (_recoilVel.Y - w * by * dt) * e, (_recoilVel.Z - w * bz * dt) * e);
            head.X += _recoil.X - ox;
            head.Y += _recoil.Y - oy;
            head.Z += _recoil.Z - oz;
            if (_recoil.Length2 < 1e-10 && _recoilVel.Length2 < 1e-8)
            {
                head.Sub(_recoil);
                _recoil.SetZero();
                _recoilVel.SetZero();
            }
        }
        Spine.SetRoot(head.X, head.Y, head.Z);
        _tieSpineToHeading(up);
        Spine.Step(dt, Ground, windX: Wind.X, windY: Wind.Y, windZ: Wind.Z);
        // Apoyo: el lomo se sostiene sobre las patas (no se hunde al suelo).
        if (_legged && (!Airborne))
        {
            _supportSpine(dt, up);
        }
        // Parada, el tronco se queda donde está (§4.5.8).
        _holdStill(dt, turning, _legged && (!_isSwimmer) && (!Airborne) && (!_swimming) && (!Ridden) && DesiredVelocity.Length2 < 1e-8 && (face is null) && sp2 < SettleBelow && _leapT < 0L && this.Lift <= 0L && _landDip < 1e-3 && _absorb <= 0L && _recoil.Length2 == 0L && (_resting || (Gesture == BodyGesture.Eat) || Ground.Normal.Dot(Ground.WaterUp) < 0.998));
        // Nadando con patas (§7.3.8): el lomo derecho a ras del agua detrás
        // de la cabeza. Sin esto el cuello quedaba vertical (67–73°) y el
        // cuerpo colgaba como cadena bajo la cabeza.
        if (_swimming)
        {
            _stretchAfloat(dt, up, AfloatStretch);
        }
        // Montada y casi quieta, la nadadora se estira despacio detrás de la
        // cabeza (§7.3.8). El resorte de la silla sujeta el cuello bajo el
        // jinete y la cabeza es la raíz: para enderezarse la cabeza tendría
        // que alejarse de la silla, y el resorte la devolvía. Tras girar y
        // nadar, la serpiente quedaba enroscada en anillo para siempre.
        if (_isSwimmer && Ridden && (!Airborne))
        {
            double slow = 1L - System.Math.Min(1.0, sp2 / (IdleStretchBelow * System.Math.Max(0.5, Genome.Size)));
            if (slow > 0L)
            {
                _stretchAfloat(dt, Ground.WaterUp, IdleStretch * slow);
            }
        }
        // En el agua: cada eslabón flota a la altura de la cabeza (resorte al
        // plano del nado). Sin esto la cola quedaba colgando o subía sola.
        if (_isSwimmer)
        {
            // A nivel con el agua, no con el fondo (§7.3.8).
            _levelInWater(dt, Ground.WaterUp);
        }
        else if (Airborne)
        {
            _levelInAir(dt, up);
        }
        if ((!_isSwimmer) && (!Airborne))
        {
            var was = _resting ? Center : null;
            _keepOutOfSolids(up);
            if ((was is not null) && Center.DistanceToSquared(was) > 1e-10)
            {
                _resting = false;
            }
        }
        // ── Colas ─────────────────────────────────────────────────────────
        var tailRoot = Spine.Point(Spine.Count - 1);
        var hipDir = (tailRoot - Spine.Point(Spine.Count - 2));
        hipDir.Normalize();
        _turnToward(_tailDir, hipDir, 3L * dt);
        var tailDir = _tailDir;
        if (_joy > 0.01)
        {
            // Contenta mueve la cola de lado a lado; las grandes, más lento.
            var across = up.Cross(tailDir);
            tailDir = (tailDir + (across * (0.75 * _joy * System.Math.Sin(_joyT * 13 / System.Math.Sqrt(System.Math.Max(0.5, Genome.Size)))))).Normalized();
        }
        foreach (var t in Tails)
        {
            t.SetRoot(tailRoot.X, tailRoot.Y, tailRoot.Z);
            // Sale del lomo hacia atrás: nunca se dobla bajo el cuerpo.
            t.UseRootDir = true;
            t.RootDir[0] = tailDir.X;
            t.RootDir[1] = tailDir.Y;
            t.RootDir[2] = tailDir.Z;
            t.Step(dt, Ground, windX: Wind.X, windY: Wind.Y, windZ: Wind.Z);
        }
        // ── Salto (§4.3.2) ────────────────────────────────────────────────
        bool leapNow = (!Airborne) && (!_swimming) && Feet.IsNotEmpty && this.Lift > 0.04 * System.Math.Max(0.3, Genome.Size);
        _liftV = (dt > 0L) ? (this.Lift - _liftPrev) / dt : 0.0;
        _liftPrev = this.Lift;
        if (leapNow && _leapT < 0L)
        {
            _leapT = 0.0;
            // Empujan desde el suelo bajo donde estaban (corriendo, alguna iba
            // en el aire de su paso).
            var o15_ = _push;
            o15_.Clear();
            o15_.AddAll(D.Build(new DartList<Vector3>(), l16_ =>
            {
                foreach (var f in Feet)
                {
                    l16_.Add(f.Position - (up * Ground.HeightOf(f.Position.X, f.Position.Y, f.Position.Z)));
                }
            }));
        }
        else if (leapNow)
        {
            _leapT += dt;
        }
        else if (_leapT >= 0L)
        {
            _leapT = -1.0;
            // De un salto pasó a volar o planear: no aterrizó, los pies no
            // buscan el suelo (§4.3.4).
            if (!Airborne)
            {
                _land(up);
            }
        }
        _absorb = System.Math.Max(0.0, _absorb - (dt / AbsorbTime));
        // ── Patas ─────────────────────────────────────────────────────────
        var pl = Planner;
        if ((pl is not null) && _leapT >= 0L)
        {
            _tuckLegs(dt, up);
        }
        else if ((pl is not null) && Airborne)
        {
            _flyLegs(dt, up);
        }
        else if (pl is not null)
        {
            _airLegs = false;
            var fwd = _forward;
            var ideal = _ideal;
            // Volando o nadando, las patas no galopan: el adelanto de siempre.
            double lead = (Airborne || _swimming) ? pl.WalkSwingTimeFor(sp2) : pl.LeadFor(sp2);
            for (long l = 0; l < Feet.Length; l++)
            {
                var hip = _hip(l, up, fwd, _sHip);
                double h = Ground.HeightOf(hip.X, hip.Y, hip.Z);
                // Nadando, las patas pedalean a media pata, sin buscar el fondo.
                // Volando, recogidas bajo el cuerpo.
                double drop = Airborne ? Genome.LegLength * 0.35 : (_swimming ? Genome.LegLength * 0.5 : h);
                var o17_ = ideal[l];
                o17_.SetFrom(hip);
                o17_.AddScaled(up, -drop);
                o17_.AddScaled(Velocity, lead);
                // Volando bajo, las patas recogidas no se meten en el suelo
                // (§4.7.1).
                if (Airborne)
                {
                    var p = ideal[l];
                    double hi = Ground.HeightOf(p.X, p.Y, p.Z);
                    if (hi < AirFootClear)
                    {
                        p.AddScaled(up, AirFootClear - hi);
                    }
                }
            }
            bool stepping = (Gesture != BodyGesture.Sleep) && (Gesture != BodyGesture.Die);
            if (stepping)
            {
                pl.Update(dt, Feet, ideal, sp2 * (1L - Tiredness * 0.3), up, pickTarget: ((FootQuery is null) || _swimming || Airborne) ? (System.Func<long, Vector3, Vector3>)(null) : (System.Func<long, Vector3, Vector3>)((long l, Vector3 p) => _footClear(l, FootQuery(p), up)), phased: (!_swimming) && (!Airborne), heightOf: (_swimming || Airborne) ? (System.Func<Vector3, double>)(null) : (System.Func<Vector3, double>)((Vector3 p) => Ground.HeightOf(p.X, p.Y, p.Z)));
                if ((!_swimming) && (!Airborne))
                {
                    _keepLegsShort(pl, sp2, up, fwd);
                }
            }
        }
        // También volando: solo saca del suelo lo que quedó adentro (una cola
        // que roza una loma); no levanta nada que esté en el aire.
        _settleFarLinks();
        // ── Mirada, respiración, nado ─────────────────────────────────────
        var look = LookTarget;
        Vector3 wantLook = default;
        if (look is not null)
        {
            wantLook = (look - Spine.Point(0L)).Normalized();
        }
        else if (sp2 < 0.2 * System.Math.Max(0.5, Genome.Size) && _legged)
        {
            // Quieta y sin nada que mirar: mira alrededor, a ratos.
            _idleLeft -= dt;
            if (_idleLeft <= 0L)
            {
                _pickIdleLook();
            }
            var right2 = up.Cross(_forward);
            right2.Normalize();
            var o18_ = ((_forward * System.Math.Cos(_idleYaw)) + (right2 * System.Math.Sin(_idleYaw)) + (up * _idlePitch));
            o18_.Normalize();
            wantLook = o18_;
        }
        else
        {
            wantLook = _forward.Clone();
        }
        // Cuello y cabeza (§4.5.4, §4.5.5): giro y cabeceo respecto del
        // cuerpo con topes, meta estable y resorte crítico exacto (estable a
        // 60, 30 o 15 Hz). Ver `HeadAim`.
        var right = up.Cross(_forward);
        right.Normalize();
        // Estabilizada en el mundo (§4.6.1): lo que giró el cuerpo desde el
        // cuadro anterior se descuenta, así la cabeza no se arrastra con él.
        double turned = System.Math.Atan2(up.Dot(_headRef.Cross(_forward)), _headRef.Dot(_forward));
        _headRef.SetFrom(_forward);
        double wx = wantLook.Dot(right);
        double wz = wantLook.Dot(_forward);
        double yaw = System.Math.Atan2(wx, wz);
        double pitch = System.Math.Atan2(wantLook.Dot(up), System.Math.Sqrt(wx * wx + wz * wz));
        if (_legged && (!_isSwimmer))
        {
            if (Gesture == BodyGesture.Eat)
            {
                pitch = -EatPitch;
            }
            pitch -= 0.35 * Tiredness;
            // Contenta cabecea; ofreciéndote la cabeza, la baja.
            pitch += 0.35 * Chew;
            pitch += 0.3 * _joy * System.Math.Sin(_joyT * 11) - 0.45 * _bow;
        }
        // El golpe alza la cabeza un momento (sin esperar a la meta).
        double lift = _recoilLift;
        if (_recoilLift > 0L)
        {
            _recoilLift *= System.Math.Exp((-8L) * dt);
            if (_recoilLift < 1e-3)
            {
                _recoilLift = 0.0;
            }
        }
        _aim.Step(dt, wantYaw: yaw, wantPitch: pitch, bodyTurn: turned, lift: lift);
        _lookYaw = _aim.Yaw;
        _lookPitch = _aim.Pitch;
        double cp = System.Math.Cos(_lookPitch);
        var o19_ = _lookDir;
        o19_.SetFrom(_forward);
        o19_.Scale(System.Math.Cos(_lookYaw) * cp);
        o19_.AddScaled(right, System.Math.Sin(_lookYaw) * cp);
        o19_.AddScaled(up, System.Math.Sin(_lookPitch));
        o19_.Normalize();
        _breath += dt * (1.2 + 1.5 * Tiredness);
        _airSit += ((Airborne ? 1.0 : 0.0) - _airSit) * (1L - System.Math.Exp((-3L) * dt));
        if (Genome.Species.Wings)
        {
            _stepWings(dt);
        }
        if (Genome.Species.GlidePart != GlidePart.None)
        {
            // Membrana y vela (§20.4): abiertas planeando, plegadas en el suelo.
            double want2 = (Gliding || Airborne) ? 1.0 : 0.0;
            _partOpen += (want2 - _partOpen) * (1L - System.Math.Exp((-5L) * dt));
        }
        _swimPhase += dt * (2.5 + ((3.0 * sp2) / System.Math.Max(0.3, Genome.Size)));
        _stepEars(dt, up);
        _stepEyes(dt);
        // El cabeceo al pisar, suavizado (si no, la cabeza salta al levantar
        // una pata).
        _dipS += (_stepDip() - _dipS) * System.Math.Min(1.0, 10L * dt);
        double fallTo = (Gesture == BodyGesture.Die) ? 1.0 : 0.0;
        _fallen += D.Clamp((double)(fallTo - _fallen), (-dt) / 0.8, dt / 0.8);
        if (Gesture == BodyGesture.Shake)
        {
            _shake += dt;
            if (_shake > 0.6)
            {
                _shake = 0.0;
                Gesture = BodyGesture.Stand;
            }
        }
        _writeFrames(Frames);
    }

    /// <summary>
    /// Orejas con resorte: se van hacia atrás cuando la cabeza acelera
    /// hacia adelante, hacia afuera en las curvas y, en reposo, una sacudida
    /// de vez en cuando (`criaturas.md` §4.5).
    /// </summary>
    public void _stepEars(double dt, Vector3 up)
    {
        if ((Genome.Species.Ears == EarStyle.None) || dt <= 0L)
        {
            return;
        }
        var head = Spine.Point(0L);
        if (!_headInit)
        {
            _lastHead.SetFrom(head);
            _headInit = true;
        }
        var v = (head - _lastHead) / dt;
        var acc = (v - _headVel) / dt;
        _headVel.SetFrom(v);
        _lastHead.SetFrom(head);
        double fwdAcc = acc.Dot(_lookDir) / System.Math.Max(0.5, Genome.Size);
        bool rest = Speed < 0.15 * System.Math.Max(0.5, Genome.Size);
        _earTwitch -= dt;
        double kick = 0.0;
        long kickSide = 0;
        if (rest && _earTwitch <= 0L)
        {
            _earTwitch = 3L + _rand() * 5L;
            kick = 9.0;
            kickSide = (_rand() < 0.5) ? 0L : 1L;
        }
        for (long e = 0; e < 2; e++)
        {
            double side = (e == 0) ? -1.0 : 1.0;
            // Hacia atrás: con la rapidez (viento) y con el tirón al arrancar.
            double backWant = D.Clamp((double)(0.25 * System.Math.Min(1.0, Speed / System.Math.Max(0.5, Genome.Size)) + 0.04 * fwdAcc + EarMood), -0.4, 0.75);
            // Hacia afuera: la de afuera de la curva se abre.
            double outWant = D.Clamp((double)((-side) * _bank * 1.5), -0.4, 0.4);
            const double k = 90.0;
            const double damp = 9.0;
            _earBackV[e] += ((backWant - _earBack[e]) * k - _earBackV[e] * damp) * dt;
            _earOutV[e] += ((outWant - _earOut[e]) * k - _earOutV[e] * damp) * dt;
            if (kick > 0L && (e == kickSide))
            {
                _earOutV[e] += kick;
            }
            _earBack[e] += _earBackV[e] * dt;
            _earOut[e] += _earOutV[e] * dt;
            _earBack[e] = D.Clamp((double)_earBack[e], -0.5, 0.9);
            _earOut[e] = D.Clamp((double)_earOut[e], -0.6, 0.6);
        }
    }

    /// <summary>Marcos interpolados entre los dos últimos pasos ([alpha] 0–1).</summary>
    public void InterpolatedFrames(double alpha, double[] @out)
    {
        for (long i = 0; i < Frames.Length; i++)
        {
            @out[i] = _prevFrames[i] + (Frames[i] - _prevFrames[i]) * alpha;
        }
    }

    /// <summary>
    /// Vuelve a buscar el suelo de verdad bajo cada pie apoyado (§4.7):
    /// quieta, una pata nunca da un paso y se quedaría donde se apoyó al
    /// aparecer (con el terreno a medio cargar, o en una loma, quedaba
    /// hundida). Si el apoyo real está a más de [tolerance] × tamaño, da un
    /// paso corto hasta él (nada salta de golpe). Usa [footQuery]; sin ella
    /// no hace nada. Devuelve cuántas patas se movieron.
    /// </summary>
    public long SettleFeet(double tolerance = 0.03)
    {
        System.Func<Vector3, Vector3> q = FootQuery;
        if ((q is null) || Feet.IsEmpty)
        {
            return 0;
        }
        long moved = 0;
        double tol = tolerance * Genome.Size;
        foreach (var f in Feet)
        {
            if (f.Swinging)
            {
                continue;
            }
            var real = q(f.Planted);
            double d = real.DistanceTo(f.Planted);
            if (d <= tol)
            {
                continue;
            }
            // Muy lejos (el terreno recién cargó) o dormida (sus patas no dan
            // pasos): se apoya de una.
            if (d > _standHeight * 2L || (Gesture == BodyGesture.Sleep) || (Gesture == BodyGesture.Die))
            {
                f.Snap(real);
            }
            else
            {
                f.Lift(real, 0.25, System.Math.Min(d, _standHeight * 0.3));
            }
            moved++;
        }
        return moved;
    }

    /// <summary>
    /// Mueve el cuerpo entero (al aparecer o al llamarla, §7.2).
    /// La lleva algo que se mueve bajo ella (el lomo de un titán,
    /// `criaturas.md` §7.1.1): todo el cuerpo se corre [delta] sin cortar
    /// el paso ni la velocidad, y lo dibujado también (sin salto).
    /// </summary>
    public void Carry(Vector3 delta)
    {
        foreach (var c in D.Build(new DartList<VerletChain>(), l20_ =>
        {
            l20_.Add(Spine);
            l20_.AddAll(Tails);
        }))
        {
            c.Shift(delta.X, delta.Y, delta.Z);
        }
        foreach (var f in Feet)
        {
            f.Shift(delta);
        }
        Ground.Point.Add(delta);
        _restAt.Add(delta);
        for (long o = 0; o + 2 < Frames.Length; o += 12L)
        {
            Frames[o] += delta.X;
            Frames[o + 1] += delta.Y;
            Frames[o + 2] += delta.Z;
            _prevFrames[o] += delta.X;
            _prevFrames[o + 1] += delta.Y;
            _prevFrames[o + 2] += delta.Z;
        }
    }

    /// <summary>
    /// Como [carry], pero cada punto se corre lo que diga [at] en él: un
    /// lomo que avanza **y gira** (`colosales.md` §12.6.4). Con un solo
    /// [carry] (el del centro) la criatura no giraba con el titán, se
    /// reacomodaba en sus patas y resbalaba de a poco (~19 cm en 2 min con
    /// una vuelta de 70°).
    /// </summary>
    public void CarryEach(System.Func<Vector3, Vector3> at)
    {
        foreach (var c2 in D.Build(new DartList<VerletChain>(), l21_ =>
        {
            l21_.Add(Spine);
            l21_.AddAll(Tails);
        }))
        {
            c2.ShiftEach(at);
        }
        foreach (var f in Feet)
        {
            f.Shift(at(f.Planted));
        }
        var rest = at(_restAt);
        var restTip = _restAt + _restDir;
        _restDir.SetFrom((restTip + at(restTip) - (_restAt + rest)).Normalized());
        _restAt.Add(rest);
        // Gira con el lomo: el rumbo y sus referencias, también.
        var c = Center;
        var dc = at(c);
        foreach (var f in DartList<Vector3>.Of(new Vector3[] { _forward, _prevForward, _headRef, Velocity }))
        {
            if (f.Length2 < 1e-12)
            {
                continue;
            }
            double len = f.Length;
            var tip = c + (f / len);
            var moved = tip + at(tip) - (c + dc);
            f.SetFrom(moved.Normalized() * len);
        }
        Ground.Point.Add(at(Ground.Point));
        var p = new Vector3(default(Vector3.CtorZero));
        for (long o = 0; o + 2 < Frames.Length; o += 12L)
        {
            p.SetValues(Frames[o], Frames[o + 1], Frames[o + 2]);
            var d = at(p);
            Frames[o] += d.X;
            Frames[o + 1] += d.Y;
            Frames[o + 2] += d.Z;
            _prevFrames[o] += d.X;
            _prevFrames[o + 1] += d.Y;
            _prevFrames[o + 2] += d.Z;
        }
    }

    /// <summary>
    /// Pasa a ir por el aire de verdad, [by] más arriba (§4.3.4): montada y
    /// cayendo, el cuerpo iba por el suelo y se dibujaba subido. Conserva la
    /// rapidez y la postura.
    /// </summary>
    public void LiftOff(Vector3 by)
    {
        if (Airborne)
        {
            return;
        }
        foreach (var c in D.Build(new DartList<VerletChain>(), l22_ =>
        {
            l22_.Add(Spine);
            l22_.AddAll(Tails);
        }))
        {
            c.Shift(by.X, by.Y, by.Z);
        }
        foreach (var f in Feet)
        {
            f.Snap(f.Position + by);
        }
        Airborne = true;
        Lift = 0.0;
        _writeFrames(Frames);
        _prevFrames.SetAll(0L, Frames);
    }

    public void Teleport(Vector3 to)
    {
        // Otro lugar, otro suelo: se mide de nuevo en el próximo paso, también
        // si queda más arriba que el parche viejo (`fauna_por_planeta.md` §8.5).
        _groundAge = DartDouble.Infinity;
        var delta = to - Center;
        foreach (var c in D.Build(new DartList<VerletChain>(), l23_ =>
        {
            l23_.Add(Spine);
            l23_.AddAll(Tails);
        }))
        {
            c.Shift(delta.X, delta.Y, delta.Z);
        }
        foreach (var f in Feet)
        {
            f.Snap(f.Planted + delta);
        }
        Velocity.SetZero();
        _writeFrames(Frames);
        _prevFrames.SetAll(0L, Frames);
    }

    /// <summary>
    /// La para sobre [at], un punto del suelo (`fauna_por_planeta.md` §8.5):
    /// el cuerpo a su altura de pie, los pies en el suelo real y el parche
    /// del suelo medido ahí. [teleport] conserva la altura que traía, y en
    /// una ladera eso la dejaba en el aire o metida en la loma.
    /// </summary>
    public void StandAt(Vector3 at)
    {
        System.Func<Vector3, double, LocalGround> src = GroundSource;
        if (src is not null)
        {
            var was = Ground.Normal.Clone();
            Ground.SetFrom(src(at, GroundReach));
            _inRock = false;
            // Inclinada como el suelo nuevo: si no, media columna quedaba dentro
            // de la loma y el tope del suelo la estiraba al sacarla.
            // (`Quaternion.rotate` gira al revés que `fromTwoVectors`.)
            var turn = Quaternion.FromTwoVectors(Ground.Normal, was);
            var c = Center;
            foreach (var chain in D.Build(new DartList<VerletChain>(), l24_ =>
            {
                l24_.Add(Spine);
                l24_.AddAll(Tails);
            }))
            {
                chain.RotateAbout(c, turn);
            }
            turn.Rotate(_forward);
        }
        Teleport(at + (Ground.WaterUp * RestHeight));
        if (src is not null)
        {
            _groundAt.SetFrom(Center);
            _groundAge = 0.0;
            _fixFarLinks(all: true);
        }
        System.Func<Vector3, Vector3> q = FootQuery;
        if (q is null)
        {
            return;
        }
        foreach (var f in Feet)
        {
            f.Snap(q(f.Planted));
        }
        _writeFrames(Frames);
        _prevFrames.SetAll(0L, Frames);
    }

    /// <summary>A qué altura del suelo queda [center] de pie (u).</summary>
    public double RestHeight
    {
        get => _standHeight + Spine.Radii[D.DivInt(Spine.Count, 2)];
    }

    /// <summary>
    /// Velocidad de nado en un plano (`criaturas.md` §4.4): lo vertical se
    /// limita a una fracción de lo horizontal y un resorte lleva a la
    /// profundidad preferida (mitad del agua, lejos del fondo y de la
    /// superficie). Así huir de alguien que está arriba no la pone vertical.
    /// </summary>
    public Vector3 _swimPlane(Vector3 want, Vector3 up)
    {
        if (Ridden)
        {
            return want;
        }
        double vUp = want.Dot(up);
        var horiz = want - (up * vUp);
        // Sube o baja en rampa suave (≤ ~15°), nunca en picada.
        double maxV = 0.25 * horiz.Length + 0.08 * Genome.Size;
        double v = D.Clamp((double)vUp, -maxV, maxV);
        var p = Spine.Point(0L);
        double h = Ground.HeightOf(p.X, p.Y, p.Z);
        double r = Spine.Radii.Reduce(System.Math.Max);
        // Franja cómoda: ni rozando el fondo ni asomada. Dentro de ella no
        // tira (en reposo no deriva); fuera, vuelve despacio.
        double lo = r * 2.5;
        double hi = System.Math.Max(lo, Ground.WaterHeight - r * (SurfaceSwim ? (double)(0.6) : (double)(3L)));
        if (Ground.WaterHeight > 0L)
        {
            double edge = (h < lo) ? lo : ((h > hi) ? hi : h);
            v += D.Clamp((double)((edge - h) * 2L), -maxV, maxV);
        }
        horiz.AddScaled(up, D.Clamp((double)v, (-maxV) * 1.5, maxV * 1.5));
        return horiz;
    }

    /// <summary>
    /// Nadando una de patas: cada eslabón va, en planta, detrás del
    /// anterior a lo largo del rumbo (su altura la pone [_supportSpine]). Se
    /// mueven la posición y la anterior: no mete velocidad.
    /// </summary>
    public void _stretchAfloat(double dt, Vector3 up, double rate)
    {
        var back = _forward - (up * _forward.Dot(up));
        if (back.Length2 < 1e-10)
        {
            return;
        }
        back.Normalize();
        back.Negate();
        double k = System.Math.Min(1.0, rate * dt);
        double[] p = Spine.Pos;
        double[] q = Spine.Prev;
        var want = _sPivot;
        for (long i = 1; i < Spine.Count; i++)
        {
            long a = (i - 1) * 3;
            long o = i * 3;
            want.SetValues(p[a] + back.X * Spine.Lengths[i - 1] - p[o], p[a + 1] + back.Y * Spine.Lengths[i - 1] - p[o + 1], p[a + 2] + back.Z * Spine.Lengths[i - 1] - p[o + 2]);
            // Solo en planta.
            double h = want.Dot(up);
            want.AddScaled(up, -h);
            want.Scale(k);
            p[o] += want.X;
            p[o + 1] += want.Y;
            p[o + 2] += want.Z;
            q[o] += want.X;
            q[o + 1] += want.Y;
            q[o + 2] += want.Z;
        }
    }

    /// <summary>
    /// Lleva cada eslabón a la altura de la cabeza, sin sumarle velocidad, y
    /// frena lo vertical (flotación y arrastre del agua por eslabón).
    /// Volando (§18.19): cada eslabón sigue la altura de la cabeza (más
    /// suave que en el agua: el cuerpo se inclina al subir o bajar) y la
    /// gravedad de la cadena no lo cuelga.
    /// </summary>
    public void _levelInAir(double dt, Vector3 up)
    {
        double k = 1L - System.Math.Exp((-10L) * dt);
        double[] pos = Spine.Pos;
        double[] prev = Spine.Prev;
        double h0 = Ground.HeightOf(pos[0], pos[1], pos[2]);
        // Lo que sube o baja todo el cuerpo con la cabeza en este paso: el
        // amortiguado es solo del resto (§20.9.6). Antes frenaba también eso:
        // bajando a 9,5 u/s el lomo quedaba ~v/10 sobre la cabeza, de nariz a
        // −69°, y al posarse se enderezaba de golpe (cabeceo ±35°, 500°/s).
        double rootVy = Velocity.Dot(up) * dt;
        for (long i = 1; i < Spine.Count; i++)
        {
            long o = i * 3;
            double h = Ground.HeightOf(pos[o], pos[o + 1], pos[o + 2]);
            double d = (h0 - h) * k;
            double vy = (pos[o] - prev[o]) * up.X + (pos[o + 1] - prev[o + 1]) * up.Y + (pos[o + 2] - prev[o + 2]) * up.Z - rootVy;
            for (long a = 0; a < 3; a++)
            {
                double u = (a == 0) ? up.X : ((a == 1) ? up.Y : up.Z);
                pos[o + a] += u * d;
                prev[o + a] += u * (d + vy * 0.6);
                double rootV = ((a == 0) ? Velocity.X : ((a == 1) ? Velocity.Y : Velocity.Z)) * dt;
                double rel = pos[o + a] - prev[o + a] - rootV;
                prev[o + a] += rel * 0.5;
            }
        }
    }

    /// <summary>
    /// Altura de [p] en vertical: la que se compara con
    /// [LocalGround.waterHeight] (la superficie es un nivel, §7.3.8).
    /// </summary>
    public double _level(Vector3 p)
    {
        return Ground.LevelOf(p.X, p.Y, p.Z);
    }

    public void _levelInWater(double dt, Vector3 up)
    {
        double k = 1L - System.Math.Exp((-20L) * dt);
        double[] pos = Spine.Pos;
        double[] prev = Spine.Prev;
        // A la altura de la cabeza en vertical: el agua es un nivel (§7.3.8).
        double h0 = Ground.LevelOf(pos[0], pos[1], pos[2]);
        for (long i = 1; i < Spine.Count; i++)
        {
            long o = i * 3;
            // Fuera del agua (o sobre lo seco), gravedad.
            if (!Spine.UnderWater(Ground, i))
            {
                continue;
            }
            double h = Spine.LevelAt(Ground, i);
            double d = (h0 - h) * k;
            double vy = (pos[o] - prev[o]) * up.X + (pos[o + 1] - prev[o + 1]) * up.Y + (pos[o + 2] - prev[o + 2]) * up.Z;
            for (long a = 0; a < 3; a++)
            {
                double u = (a == 0) ? up.X : ((a == 1) ? up.Y : up.Z);
                pos[o + a] += u * d;
                // El arrastre del agua se come la mitad de lo vertical por paso.
                prev[o + a] += u * (d + vy * 0.5);
                // Y casi todo lo que va distinto de la cabeza: en el agua el cuerpo
                // sigue el camino de la cabeza, sin latigazos.
                double rootV = ((a == 0) ? Velocity.X : ((a == 1) ? Velocity.Y : Velocity.Z)) * dt;
                double rel = pos[o + a] - prev[o + a] - rootV;
                prev[o + a] += rel * 0.7;
            }
        }
    }

    /// <summary>
    /// Cadera u hombro de [leg], escrito en [out] (sin Vector3 nuevos):
    /// entre dos eslabones de la columna, al ancho del pecho o del anca.
    /// Si [leg] es delantera (en las de dos patas, ninguna: empujan las
    /// dos).
    /// </summary>
    public bool _front(long leg)
    {
        return Feet.Length > 2 && leg < (D.DivInt(Feet.Length, 2));
    }

    /// <summary>Si las patas van recogidas o estirándose para aterrizar.</summary>
    public bool ReachingGround
    {
        get => _reaching;
    }

    /// <summary>
    /// Ejes del cuerpo en vuelo: adelante (con la nariz arriba o abajo),
    /// derecha y arriba del cuerpo.
    /// </summary>
    public void _airAxes(Vector3 up)
    {
        _aFwd.SetFrom(_forward);
        if (_aFwd.Length2 < 1e-8)
        {
            _aFwd.SetValues(1.0, 0.0, 0.0);
        }
        _aFwd.Normalize();
        up.CrossInto(_aFwd, _aRight);
        if (_aRight.Length2 < 1e-8)
        {
            _aRight.SetValues(0.0, 0.0, 1.0);
        }
        _aRight.Normalize();
        _aFwd.CrossInto(_aRight, _aUp);
        _aUp.Normalize();
    }

    /// <summary>
    /// Ángulo (rad) de la pata [leg] en el plano adelante–arriba del cuerpo,
    /// de la cadera al pie: 0 = recta hacia abajo, positivo hacia adelante.
    /// </summary>
    public double LegPitch(long leg)
    {
        var up = Ground.Normal;
        _airAxes(up);
        var hip = _hip(leg, up, _forward, _sHip);
        var d = Feet[leg].Position - hip;
        return System.Math.Atan2(d.Dot(_aFwd), -d.Dot(_aUp));
    }

    /// <summary>
    /// Volando (también el ave que planea o la que salta lejos): las patas
    /// no hacen el paso. Al despegar se recogen en [legTuckTime]: las de
    /// adelante dobladas bajo el pecho, las de atrás estiradas hacia atrás
    /// (un caballo que salta, un ave con las patas recogidas). En vuelo solo
    /// se balancean unos grados con la inercia del aleteo y de los giros
    /// (resorte amortiguado). Cerca del suelo, bajando, se estiran hacia él
    /// [legReachTime] antes de tocar; al posarse, `_landFeet` las apoya y
    /// retoman el paso.
    /// </summary>
    public void _flyLegs(double dt, Vector3 up)
    {
        _airAxes(up);
        double leg = Genome.LegLength;
        if (!_airLegs)
        {
            _airLegs = true;
            _airLeg.Clear();
            for (long l = 0; l < Feet.Length; l++)
            {
                var d = Feet[l].Position - _hip(l, up, _forward, _sHip);
                // Un pie que venía lejos nunca sale más largo que la pata.
                if (d.Length > leg)
                {
                    d.Scale(leg / d.Length);
                }
                _airLeg.Add(Vector3.Create(d.Dot(_aFwd), d.Dot(_aRight), d.Dot(_aUp)));
            }
            _prevVel.SetFrom(Velocity);
            _swayAng.SetZero();
            _swayVel.SetZero();
        }
        // Inercia: lo que acelera el cuerpo empuja las patas al revés, con un
        // resorte amortiguado y un tope de pocos grados.
        if (dt > 0L)
        {
            var ax = _aAcc;
            ax.SetFrom(Velocity);
            ax.Sub(_prevVel);
            ax.Scale(1L / dt);
            // Adelante/atrás (cabeceo de las patas) y de costado (giros).
            double wantPitch = ((-ax.Dot(_aFwd)) - 0.5 * ax.Dot(_aUp)) * 0.006;
            double wantRoll = (-ax.Dot(_aRight)) * 0.006;
            const double k = 70.0;
            const double c = 9.0;
            var o25_ = _swayVel;
            o25_.X += (k * (wantPitch - _swayAng.X) - c * _swayVel.X) * dt;
            o25_.Y += (k * (wantRoll - _swayAng.Y) - c * _swayVel.Y) * dt;
            var o26_ = _swayAng;
            o26_.X = D.Clamp((double)(_swayAng.X + _swayVel.X * dt), -LegSwayMax, LegSwayMax);
            o26_.Y = D.Clamp((double)(_swayAng.Y + _swayVel.Y * dt), -LegSwayMax, LegSwayMax);
        }
        _prevVel.SetFrom(Velocity);
        // ¿Toca el suelo en menos de [legReachTime]?
        var hip0 = _hip(0L, up, _forward, _sHip);
        double h0 = Ground.HeightOf(hip0.X, hip0.Y, hip0.Z);
        double sink = System.Math.Max(0.0, -Velocity.Dot(up));
        _reaching = h0 < leg * 1.05 + sink * LegReachTime;
        double rate = 1L - System.Math.Exp(((-3L) * dt) / LegTuckTime);
        _airFold += ((_reaching ? 0.0 : 1.0) - _airFold) * rate;
        for (long l = 0; l < Feet.Length; l++)
        {
            bool front = _front(l);
            if (_reaching)
            {
                // Estiradas hacia el suelo, algo adelante: listas para correr.
                _aWant.SetValues((front ? 0.2 : 0.05) * leg, 0.0, (-0.95) * leg);
            }
            else if (_spread)
            {
                // Planeando con membrana (§20.4): las cuatro abiertas hacia el
                // costado, la piel tensa entre ellas.
                _aWant.SetValues((front ? 0.25 : -0.25) * leg, _side[l] * 0.65 * leg, (-0.3) * leg);
            }
            else
            {
                var (x, z) = AirFoot(ThreeBone, front);
                _aWant.SetValues(x * leg, 0.0, z * leg);
            }
            var o = _airLeg[l];
            o.X += (_aWant.X - o.X) * rate;
            o.Y += (_aWant.Y - o.Y) * rate;
            o.Z += (_aWant.Z - o.Z) * rate;
            // Balanceo: gira la pata unos grados alrededor de la cadera.
            double a = _swayAng.X;
            double b = _swayAng.Y;
            double ca = System.Math.Cos(a);
            double sa = System.Math.Sin(a);
            double fx = o.X * ca + o.Z * sa;
            double fz = (-o.X) * sa + o.Z * ca;
            double cb = System.Math.Cos(b);
            double sb = System.Math.Sin(b);
            double ry = o.Y * cb + fz * sb;
            double rz = (-o.Y) * sb + fz * cb;
            var p = _aFoot;
            p.SetFrom(_hip(l, up, _forward, _sHip));
            p.AddScaled(_aFwd, fx);
            p.AddScaled(_aRight, ry);
            p.AddScaled(_aUp, rz);
            // Volando bajo, no se meten en el suelo (§4.7.1).
            double hi = Ground.HeightOf(p.X, p.Y, p.Z);
            System.Func<Vector3, Vector3> q = FootQuery;
            if ((q is not null) && hi < AirFootCheck)
            {
                hi = (p - q(p)).Dot(up);
            }
            if (hi < AirFootClear)
            {
                p.AddScaled(up, AirFootClear - hi);
            }
            Feet[l].Snap(p);
        }
    }

    /// <summary>Planea con membrana (§20.4): abre las patas.</summary>
    public bool _spread
    {
        get => Gliding && (Genome.Species.GlidePart == GlidePart.Membrane);
    }

    public double PartOpen
    {
        get => _partOpen;
    }

    /// <summary>Largo de las costillas de la vela (u, §20.4): media columna.</summary>
    public double SailLength
    {
        get => 0.5 * Genome.SpineLength;
    }

    /// <summary>
    /// Dónde va la vela o la membrana en la columna: entre los hombros y la
    /// cadera (o al medio sin patas).
    /// </summary>
    public long _flankJoint
    {
        get
        {
            long n = Spine.Count;
            if (_hipAt.Length >= 4)
            {
                return D.Clamp(D.Round(((D.R(_hipAt.First) + D.R(_hipAt.Last)) / 2L)), 0L, n - 1);
            }
            return D.DivInt(n, 2);
        }
    }

    /// <summary>
    /// Vela de costillas (§20.4): una articulación por costado en el
    /// flanco. Abierta, el abanico mira afuera y algo arriba, plano como un
    /// ala; plegada, las costillas van atrás pegadas al flanco y el abanico
    /// se cierra (una franja de color).
    /// </summary>
    public long _writeSail(double[] @out, long j, Vector3 up)
    {
        long n = Spine.Count;
        long at = _flankJoint;
        var c = Spine.Point(at);
        var fwd = _wF;
        fwd.SetFrom(Spine.Point(System.Math.Max(0L, at - 1)));
        fwd.Sub(Spine.Point(System.Math.Min(n - 1, at + 1)));
        if (fwd.Length2 < 1e-12)
        {
            fwd.SetFrom(_forward);
        }
        fwd.Normalize();
        var right = _wR;
        up.CrossInto(fwd, right).Normalize();
        double r = Spine.Radii[at];
        double o = _partOpen;
        for (long e = 0; e < 2; e++)
        {
            double side = (e == 0) ? -1.0 : 1.0;
            var out1 = _wOut;
            out1.SetFrom(right);
            out1.Scale(side);
            var root = _wRoot;
            root.SetFrom(c);
            root.AddScaled(out1, r * 0.92);
            root.AddScaled(up, r * 0.25);
            var dir = _dir(_wA, fwd, -0.95, out1, 0.08, up, -0.12);
            _blend(dir, _open(_wD, out1, up, fwd, 0.12, 0.0), o);
            var face = _wE;
            face.SetFrom(out1);
            face.Scale(1L - o);
            face.AddScaled(up, o);
            _frame(@out, j++, root, dir, face.Normalized(), scaleX: 0.12 + 0.88 * o, fallbackRight: right);
        }
        return j;
    }

    /// <summary>
    /// En el aire de un salto (§4.3.2). Al despegar, las traseras empujan
    /// desde el suelo ([pushTime]); las delanteras se recogen enseguida.
    /// Subiendo, todas recogidas bajo el cuerpo; cayendo, se estiran hacia
    /// el suelo que viene (lo dibujado va [lift] más arriba).
    /// </summary>
    public void _tuckLegs(double dt, Vector3 up)
    {
        var fwd = _forward;
        double leg = Genome.LegLength;
        double k = System.Math.Min(1.0, 14L * dt);
        for (long l = 0; l < Feet.Length; l++)
        {
            var f = Feet[l];
            if ((!_front(l)) && _leapT < PushTime && l < _push.Length)
            {
                // Empuja: en lo dibujado el pie sigue donde estaba.
                f.Snap(_push[l] - (up * Lift));
                continue;
            }
            var hip = _hip(l, up, fwd, _sHip);
            var want = hip.Clone();
            double h = Ground.HeightOf(hip.X, hip.Y, hip.Z);
            if (_liftV < 0L)
            {
                // Cae: la pata busca el suelo, hasta casi estirada.
                want.AddScaled(up, -System.Math.Min(h + Lift, leg * 0.95));
                want.AddScaled(fwd, (_front(l) ? 0.2 : -0.05) * leg);
            }
            else
            {
                // Sube: recogidas, las delanteras hacia atrás y las traseras
                // hacia adelante, bajo el vientre.
                // A media altura de la cadera (la de pie ya va doblada).
                want.AddScaled(up, -System.Math.Min(leg * 0.5, h * 0.4));
                want.AddScaled(fwd, (_front(l) ? -0.25 : 0.25) * leg);
            }
            var p = f.Position;
            f.Snap(p + ((want - p) * k));
        }
    }

    /// <summary>
    /// Aterriza (§4.3.2): las patas bajan al suelo en un instante (primero
    /// las delanteras) y el cuerpo carga el peso.
    /// </summary>
    public void _land(Vector3 up)
    {
        _absorb = 1.0;
        var fwd = _forward;
        for (long l = 0; l < Feet.Length; l++)
        {
            var hip = _hip(l, up, fwd, _sHip);
            double h = Ground.HeightOf(hip.X, hip.Y, hip.Z);
            var at = hip - (up * h) + (Velocity * 0.05);
            System.Func<Vector3, Vector3> q = FootQuery;
            Feet[l].Lift((q is null) ? at : q(at), _front(l) ? 0.05 : 0.09, 0.0);
        }
    }

    /// <summary>
    /// Cuánto baja el cuerpo por el aterrizaje (0–1 × la altura de pie):
    /// carga el peso y se repone.
    /// </summary>
    public double _landDip
    {
        get => 0.18 * System.Math.Sin(System.Math.PI * (1L - _absorb)) * ((_absorb > 0L) ? 1L : 0L);
    }

    /// <summary>Lo más alto que va el lomo corriendo (× la pata): deja lugar a medio apoyo adelante y atrás.</summary>
    public const double RunStand = 0.88;
    double _runDip = 0.0;
    /// <summary>Parada: dónde quedó el tronco y hacia dónde (§4.5.8).</summary>
    bool _resting = false;
    /// <summary>Parada: cuánto del largo del cuello va estirado y qué tan rápido (1/s) se acomoda.</summary>
    public const double NeckStretch = 1.0;
    public const double NeckRate = 15.0;
    /// <summary>Qué tan firme se queda en su sitio (1/s).</summary>
    public const double RestHold = 40.0;
    readonly Vector3 _restAt = new Vector3(default(Vector3.CtorZero));
    readonly Vector3 _restDir = new Vector3(default(Vector3.CtorZero));

    /// <summary>
    /// Parada, la cabeza queda adelante del tronco lo que da el cuello a esa
    /// altura (§4.5.8): si solo baja, la columna se amontona y se dobla debajo.
    /// </summary>
    void _reachAhead(double dt, Vector3 head, Vector3 up)
    {
        var ahead = _tangentKeep(_restDir, up);
        if (ahead.Length2 < 1e-10)
        {
            return;
        }
        ahead.Normalize();
        double neck = 0.0;
        for (long i = 0; i < D.DivInt(Spine.Count, 2); i++)
        {
            neck += Spine.Lengths[i];
        }
        neck *= NeckStretch;
        var d = head - Center;
        double drop = System.Math.Min(System.Math.Abs(d.Dot(up)), 0.9 * neck);
        if (Gesture != BodyGesture.Eat && drop < 0.4 * neck)
        {
            return;
        }
        double want = System.Math.Sqrt(neck * neck - drop * drop);
        head.AddScaled(ahead, (want - d.Dot(ahead)) * (1L - System.Math.Exp((-NeckRate) * dt)));
    }

    /// <summary>
    /// Quieta, el tronco se queda sobre sus patas (§4.5.8). La columna cuelga
    /// de la cabeza: al bajarla a comer se llevaba el cuerpo adelante, y en una
    /// ladera el anca se iba cuesta abajo. Se corrige la posición y la anterior,
    /// sin meterle velocidad.
    /// </summary>
    void _holdStill(double dt, bool turning, bool still)
    {
        if (!still)
        {
            _resting = false;
            return;
        }
        var level = Ground.WaterUp;
        var c = Center;
        var dir = _tangentKeep(Spine.Point(0L) - Spine.Point(Spine.Count - 1), level);
        if (dir.Length2 < 1e-10)
        {
            return;
        }
        dir.Normalize();
        var d = _tangentKeep(_restAt - c, level);
        if ((!_resting) || d.Length > 0.6 * Genome.Size)
        {
            _resting = true;
            _restAt.SetFrom(c);
            _restDir.SetFrom(dir);
            return;
        }
        if (turning)
        {
            // Gira en el lugar porque quiere: el sitio gira con ella.
            _restDir.SetFrom(dir);
        }
        double k = 1L - System.Math.Exp((-RestHold) * dt);
        double yaw = System.Math.Atan2(level.Dot(dir.Cross(_restDir)), dir.Dot(_restDir));
        if (System.Math.Abs(yaw) > 1e-6)
        {
            _pivotSpine(level, yaw * k);
        }
        d.Scale(k);
        Spine.Shift(d.X, d.Y, d.Z);
        // Los eslabones, en el plano de pie de su rumbo: con la cabeza abajo la
        // columna se dobla, y en una ladera se doblaba de costado hasta quedar
        // atravesada.
        var side = level.Cross(_restDir);
        for (long i = 0; i < Spine.Count; i++)
        {
            long j = i * 3;
            double off = ((Spine.Pos[j] - _restAt.X) * side.X + (Spine.Pos[j + 1] - _restAt.Y) * side.Y + (Spine.Pos[j + 2] - _restAt.Z) * side.Z);
            Spine.Pos[j] -= side.X * off;
            Spine.Pos[j + 1] -= side.Y * off;
            Spine.Pos[j + 2] -= side.Z * off;
            Spine.Prev[j] -= side.X * off;
            Spine.Prev[j + 1] -= side.Y * off;
            Spine.Prev[j + 2] -= side.Z * off;
        }
    }

    /// <summary>El pie nunca más lejos de la cadera que esto (× la pata, §5.2.6).</summary>
    public const double LegReach = 0.99;
    /// <summary>Cuánto puede errar su lugar el que va a pisar antes de corregirse (× la pata).</summary>
    public const double AimSlack = 0.2;

    /// <summary>Arrancando, cuánto queda atrás el pie antes de despegar (× la pata).</summary>
    public const double StartLag = 0.15;

    /// <summary>Si ninguna de las que sostienen mientras vuela [l] está en el aire.</summary>
    bool _clearToLift(StepPlanner pl, long l)
    {
        foreach (long b in pl.Blockers(l))
        {
            if (b < Feet.Length && Feet[b].Swinging)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// La pata no pasa de su largo (`criaturas.md` §5.2.6): la apoyada que se
    /// estiró despega ahí mismo, la que vuela corrige dónde pisa si la rapidez
    /// cambió, y la cadera la lleva.
    /// </summary>
    void _keepLegsShort(StepPlanner pl, double speed, Vector3 up, Vector3 fwd)
    {
        double reach = Genome.LegLength * LegReach;
        double swing = pl.SwingTimeFor(speed);
        // Arrancando, el paso dura lo que durará a la rapidez pedida: corto.
        double quick = System.Math.Min(swing, pl.SwingTimeFor(System.Math.Max(speed, DesiredVelocity.Length)));
        // Lo que dura un apoyo a esta rapidez: el que lleva más se quedó.
        double stance = (speed > SettleBelow) ? (1.2 * pl.DutyFor(speed)) / pl.CyclesFor(speed) : double.PositiveInfinity;
        Vector3 land(long l, double remaining)
        {
            var p = _ideal[l].Clone();
            p.AddScaled(Velocity, remaining - swing);
            return (FootQuery is null) ? p : _footClear(l, FootQuery(p), up);
        }
        for (long l = 0; l < Feet.Length; l++)
        {
            var f = Feet[l];
            var hip = _hip(l, up, fwd, _sHip);
            if (!f.Swinging)
            {
                // Arrancando, despega antes de estirarse si le toca: así no se
                // juntan todas al final.
                bool soon = f.Resting > stance && (hip - f.Planted).Dot(Velocity) > StartLag * Genome.LegLength * speed && _clearToLift(pl, l);
                if (f.Planted.DistanceTo(hip) <= reach && !soon)
                {
                    continue;
                }
                var target = land(l, quick);
                hip = _hip(l, up, fwd, _sHip);
                // Donde el suelo cae más que la pata no hay un apoyo mejor.
                double deep = (hip - target).Dot(up);
                if (deep > reach)
                {
                    continue;
                }
                double step = target.DistanceTo(f.Planted);
                f.Lift(target, quick, System.Math.Min(Genome.LegLength * 0.3, Genome.LegLength * 0.18 + step * 0.15), climb: true, soft: pl.SoftFor(step));
            }
            if (f.Fresh)
            {
                f.Fresh = false;
                f.AimedAt.SetFrom(Velocity);
            }
            else if (f.Climb && f.AimedAt.DistanceTo(Velocity) * (f.Remaining + 0.05) > AimSlack * Genome.LegLength)
            {
                f.AimedAt.SetFrom(Velocity);
                var target = land(l, f.Remaining);
                hip = _hip(l, up, fwd, _sHip);
                if ((hip - target).Dot(up) <= reach)
                {
                    f.To.SetFrom(target);
                }
            }
            f.Hold(hip, reach);
        }
    }

    readonly Vector3 _sAlong = new Vector3(default(Vector3.CtorZero));
    readonly Vector3 _sHipSide = new Vector3(default(Vector3.CtorZero));
    readonly Vector3 _sThighFwd = new Vector3(default(Vector3.CtorZero));

    /// <summary>
    /// El frente del muslo, sacado del costado de la cadera y no del rumbo:
    /// corriendo el muslo va casi horizontal, paralelo al rumbo, y se
    /// retorcía sobre sí mismo (§5.2.8).
    /// </summary>
    Vector3 _thighFront(Vector3 hip, Vector3 knee)
    {
        var bone = hip - knee;
        _sHipSide.CrossInto(bone, _sThighFwd);
        return (_sThighFwd.Length2 > 1e-14) ? _sThighFwd : _forward;
    }

    public Vector3 _hip(long leg, Vector3 up, Vector3 fwd, Vector3 @out)
    {
        double at = _hipAt[leg];
        long i = D.Clamp(D.Floor(at), 0L, Spine.Count - 1);
        long k = System.Math.Min(i + 1, Spine.Count - 1);
        double f = at - i;
        long o = i * 3;
        long q = k * 3;
        // De costado al tramo de lomo del que cuelga, no al rumbo: girando, el
        // anca va atrasada y la cadera se salía del cuerpo (§5.2.8).
        var along = _sAlong;
        along.SetValues(Spine.Pos[o] - Spine.Pos[q], Spine.Pos[o + 1] - Spine.Pos[q + 1], Spine.Pos[o + 2] - Spine.Pos[q + 2]);
        up.CrossInto(along, _sRight);
        if (_sRight.Length2 < 1e-12)
        {
            up.CrossInto(fwd, _sRight);
        }
        _sRight.Normalize();
        var o27_ = @out;
        o27_.SetValues(Spine.Pos[o] + (Spine.Pos[q] - Spine.Pos[o]) * f, Spine.Pos[o + 1] + (Spine.Pos[q + 1] - Spine.Pos[o + 1]) * f, Spine.Pos[o + 2] + (Spine.Pos[q + 2] - Spine.Pos[o + 2]) * f);
        o27_.AddScaled(_sRight, _side[leg] * _hipWidth[leg]);
        return o27_;
    }

    public double _feetHeight()
    {
        // En el aire de un salto (§4.3.2), sobre el suelo y no sobre las
        // patas recogidas: si no, la cabeza subía con ellas y el cuerpo se
        // empinaba como un canguro (hasta 69°).
        if (Feet.IsEmpty || _leapT >= 0L)
        {
            return 0.0;
        }
        double s = 0.0;
        foreach (var f in Feet)
        {
            var p = f.Planted;
            s += Ground.HeightOf(p.X, p.Y, p.Z);
        }
        return (s / Feet.Length) * (1L - _runSupport);
    }

    /// <summary>
    /// Corriendo, el lomo se sostiene sobre el suelo bajo él, no sobre los
    /// pies apoyados (§4.3.1, `criaturas.md` §7.3.11): al galope la zancada
    /// es de 3–4 u y los pies quedan hasta 5 u atrás. Medidos contra el
    /// parche de una loma, los que seguían en el llano «estaban arriba» y el
    /// lomo subía hasta 1,5 u: montada, el jinete quedaba despegado de la
    /// silla. 0 al paso (el peso se ve en los pies), 1 desde el trote franco.
    /// Solo montada: suelta, bajando un risco, seguir a los pies la frena.
    /// </summary>
    public double _runSupport
    {
        get
        {
            var pl = Planner;
            return ((pl is null) || (!Ridden)) ? 0.0 : pl.Fastness(Velocity.Length);
        }
    }

    /// <summary>
    /// Sostiene cada eslabón a la altura de pie, interpolando entre los
    /// pies de adelante y los de atrás (en una loma el cuerpo se inclina).
    /// Peso al pisar: mientras una pata va en el aire el cuerpo baja un
    /// poco (más a mitad del paso), como un animal que carga el peso.
    /// Corriendo (§4.3.1) el vaivén es menor (la mitad) y, al galope, con
    /// todas las patas en el aire el cuerpo sube un poco: la fase en vuelo.
    /// </summary>
    public double _stepDip()
    {
        if (Feet.IsEmpty)
        {
            return 0.0;
        }
        double dip = 0.0;
        long up = 0;
        foreach (var f in Feet)
        {
            dip += System.Math.Sin(f.SwingProgress * System.Math.PI);
            if (f.Swinging)
            {
                up++;
            }
        }
        var pl = Planner;
        double fast = (pl is null) ? 0.0 : pl.Fastness(Velocity.Length);
        double @out = (dip / Feet.Length) * _standHeight * (0.06 - 0.03 * fast);
        if ((up == Feet.Length) && Feet.Length > 2 && ((pl is { } t28_ ? t28_.Gait : default(global::Worldloom.Features.Creatures.Domain.Body.Gait)) == global::Worldloom.Features.Creatures.Domain.Body.Gait.Gallop))
        {
            @out -= _standHeight * 0.04;
        }
        return @out;
    }

    /// <summary>
    /// Lo que se hunde el lomo entre la cabeza y el anca por la gravedad
    /// contra el resorte (medido: ~4 % de la pata): se suma a [_standMin].
    /// </summary>
    public double _standSag
    {
        get => (_standMin > 0L) ? Genome.LegLength * 0.04 : 0.0;
    }

    /// <summary>
    /// Montada en el suelo, el primer tramo de la columna sale hacia atrás
    /// del frente ([_forward]), con el doblez de siempre: la columna va
    /// atada al rumbo (§20.9.6). Suelta, solo seguía a la cabeza: en una
    /// ladera la silla se corría, el resorte del jinete empujaba la cabeza
    /// hacia atrás y la cadena se plegaba como un remolque en reversa
    /// (Grozis daba vueltas en el lugar, hasta 1682°/s).
    /// </summary>
    public void _tieSpineToHeading(Vector3 up)
    {
        // También la que va sin patas: una serpiente en ladera daba media vuelta.
        bool tie = Ridden && (!_isSwimmer) && (!Airborne);
        Spine.UseRootDir = tie;
        if (!tie)
        {
            return;
        }
        var back = _forward - (up * _forward.Dot(up));
        if (back.Length2 < 1e-10)
        {
            Spine.UseRootDir = false;
            return;
        }
        back.Normalize();
        back.Negate();
        Spine.RootDir[0] = back.X;
        Spine.RootDir[1] = back.Y;
        Spine.RootDir[2] = back.Z;
    }

    public void _supportSpine(double dt, Vector3 up)
    {
        long n = Spine.Count;
        double avg(long from, long to)
        {
            double s = 0.0;
            long c = 0;
            // En el aire de un salto (§4.3.2) el cuerpo no se apoya en las
            // patas recogidas; al aterrizar, en donde van a pisar.
            if (_leapT >= 0L)
            {
                return 0.0;
            }
            for (long l = from; l < to && l < Feet.Length; l++)
            {
                var f = Feet[l];
                Vector3 p = (f.Swinging && _absorb > 0L) ? f.To : f.Planted;
                s += Ground.HeightOf(p.X, p.Y, p.Z);
                c++;
            }
            return (c == 0) ? 0.0 : s / c;
        }
        double run = 1L - _runSupport;
        double frontH = avg(0L, 2L) * run;
        double hindH = ((Feet.Length > 2) ? avg(2L, 4L) : avg(0L, 2L)) * run;
        System.Func<double, double> lower = ((System.Func<double, double>)(Gesture switch
        {
            var c29_ when c29_ == BodyGesture.Sit => (double t) => 0.5 * t,
            var c30_ when (c30_ == BodyGesture.Sleep || c30_ == BodyGesture.Die) => (double t) => 0.75,
            _ => (double t) => 0.0,
        }));
        double k = System.Math.Min(1.0, 20L * dt);
        for (long i = 1; i < n; i++)
        {
            double t = (double)i / (n - 1);
            double @base = frontH + (hindH - frontH) * t;
            // Peso: al arrancar el anca baja y el pecho sube; al frenar, al
            // revés (lo marca [_surge]).
            double surge = (-_surge) * 0.09 * _standHeight * (2L * t - 1L) - _landDip * _standHeight - _runDip;
            // Nadando (§18.2): el lomo flota a ras del agua.
            double target = _swimming ? Ground.WaterHeight - Spine.Radii[i] * FloatSink : @base + System.Math.Max(_standHeight * (1L - lower(t) - _kneelBy - Tiredness * 0.12) * (1L - (Hoofed ? 0.0 : 0.1) * t), _standMin * (1L - lower(t) - _kneelBy - Tiredness * 0.12) + _standSag) + surge;
            long o = i * 3;
            double h = Spine.HeightAt(Ground, i);
            // El vientre dibujado nunca dentro del suelo (§4.7.1).
            double floor = Spine.Radii[i] * BellyFlat + 0.01;
            // Nadando, el agua es un nivel: en vertical (§7.3.8). Subir por la
            // normal sube su coseno en vertical.
            double d = _swimming ? ((target - Spine.LevelAt(Ground, i)) * k) / System.Math.Max(0.5, up.Dot(Ground.WaterUp)) : (System.Math.Max(target, floor) - h) * k;
            // El resorte con rapidez acotada, como la cabeza: el suelo que salta
            // de nivel (un escalón de cueva) no lanza el lomo metros en un paso.
            double most = VerletChain.MaxGroundLift * dt;
            d = D.Clamp((double)d, -most, most);
            if (h + d < floor)
            {
                d = floor - h;
            }
            Spine.Pos[o] += up.X * d;
            Spine.Pos[o + 1] += up.Y * d;
            Spine.Pos[o + 2] += up.Z * d;
            // Las patas sostienen: se quita la velocidad vertical (si no, la
            // gravedad la acumula y el lomo se hunde).
            double vy = (Spine.Pos[o] - Spine.Prev[o]) * up.X + (Spine.Pos[o + 1] - Spine.Prev[o + 1]) * up.Y + (Spine.Pos[o + 2] - Spine.Prev[o + 2]) * up.Z;
            Spine.Prev[o] += up.X * vy;
            Spine.Prev[o + 1] += up.Y * vy;
            Spine.Prev[o + 2] += up.Z * vy;
            // El lomo va con el cuerpo: lo que se mueve distinto de la cabeza se
            // amortigua (si no, al girar el anca se bambolea y la cola latiguea).
            Spine.Prev[o] += (Spine.Pos[o] - Spine.Prev[o] - Velocity.X * dt) * 0.5;
            Spine.Prev[o + 1] += (Spine.Pos[o + 1] - Spine.Prev[o + 1] - Velocity.Y * dt) * 0.5;
            Spine.Prev[o + 2] += (Spine.Pos[o + 2] - Spine.Prev[o + 2] - Velocity.Z * dt) * 0.5;
        }
    }

    /// <summary>Escribe el marco de cada articulación en [out].</summary>
    public void _writeFrames(double[] @out)
    {
        var up = Ground.Normal;
        var sp = Genome.Species;
        long n = Spine.Count;
        var right0 = up.Cross(_forward);
        right0.Normalize();
        long j = 0;
        // Desvío lateral del nado (§4.4): A(s)·sin(k·s − ω·t).
        bool swims = _isSwimmer || ((sp.Plan == BodyPlan.Quadruped) && _inWater());
        double total = Spine.RestLength;
        double wave(double s2)
        {
            if ((!swims) || (sp.Plan == BodyPlan.Manta))
            {
                return 0.0;
            }
            double amp = Genome.Size * 0.08 * (s2 / System.Math.Max(1e-6, total));
            return amp * System.Math.Sin((s2 / System.Math.Max(1e-6, total)) * 2L * System.Math.PI - _swimPhase);
        }
        var p = new Vector3(default(Vector3.CtorZero));
        var a = new Vector3(default(Vector3.CtorZero));
        var b = new Vector3(default(Vector3.CtorZero));
        double s = 0.0;
        // El cuello sube en arco desde la cruz (`fauna_por_planeta.md` §6):
        // solo en lo dibujado; la columna de la física sigue igual (silla,
        // saltos y giros no cambian).
        _neckS = (_neckS < 0L) ? _neckLiftNow : _neckS + (_neckLiftNow - _neckS) * 0.08;
        double shoulder = _hipAt.IsEmpty ? 0.0 : D.R(_hipAt.First);
        double neckAt(long i)
        {
            if ((_neckS == 0) || i >= shoulder)
            {
                return 0.0;
            }
            double t = 1L - (i / shoulder);
            return _neckS * t * (2L - t);
        }
        for (long i = 0; i < n; i++)
        {
            p.SetValues(Spine.Pos[i * 3], Spine.Pos[i * 3 + 1], Spine.Pos[i * 3 + 2]);
            p.AddScaled(up, neckAt(i));
            if (i > 0)
            {
                s += Spine.Lengths[i - 1];
            }
            // Adelante: hacia el eslabón anterior (la cabeza).
            if (i == 0)
            {
                a.SetFrom(p);
                b.SetValues(Spine.Pos[3], Spine.Pos[4], Spine.Pos[5]);
                b.AddScaled(up, neckAt(1L));
            }
            else
            {
                a.SetValues(Spine.Pos[(i - 1) * 3], Spine.Pos[(i - 1) * 3 + 1], Spine.Pos[(i - 1) * 3 + 2]);
                // El torso (desde la cruz) no se inclina por el cuello.
                a.AddScaled(up, (i < shoulder) ? neckAt(i - 1) : 0.0);
                b.SetFrom(p);
            }
            var fwd = (a - b);
            fwd.Normalize();
            p.AddScaled(right0, wave(s));
            // El cuello hace su parte del giro (§4.5.5): el eslabón de la
            // cabeza gira alrededor del siguiente; la cabeza, el resto.
            if ((i == 0) && n > 1)
            {
                double ny = _aim.NeckYaw;
                if (ny != 0)
                {
                    var o32_ = _sNeck;
                    o32_.SetValues(Spine.Pos[3], Spine.Pos[4], Spine.Pos[5]);
                    o32_.AddScaled(up, neckAt(1L));
                    _rotAbout(D.Also(p, o33_ => { o33_.Sub(_sNeck); }), up, ny);
                    p.Add(_sNeck);
                    _rotAbout(fwd, up, ny);
                }
                _neckHead.SetFrom(p);
            }
            // Respiración: el pecho se infla un poco (lo lleva la escala en Y).
            double breathe = (i == 1) ? 1L + 0.03 * System.Math.Sin(_breath * 2L * System.Math.PI * 0.3) : 1.0;
            // Curva: el lomo se inclina hacia dentro, más en el medio.
            double lean = _bank * (0.5 + 0.5 * System.Math.Sin((System.Math.PI * i) / System.Math.Max((double)1L, (double)(n - 1))));
            _frame(@out, j++, p, fwd, _banked(up, right0, lean), scaleY: breathe, fallbackRight: right0);
        }
        // Cabeza: en el eslabón 0, mirando a donde mira. En reposo sube y
        // baja apenas con la respiración (como las aves).
        p.SetFrom(_neckHead);
        double rest = D.Clamp((double)(1L - (Speed / System.Math.Max(0.2, Genome.Size))), 0.0, 1.0);
        p.AddScaled(up, System.Math.Sin(_breath * 2L * System.Math.PI * 0.3) * 0.012 * Genome.Size * rest);
        // Al pisar, la cabeza acompaña el peso: baja un poco y cabecea.
        double dip = _dipS;
        p.AddScaled(up, (-dip) * 1.2);
        double shake = (Gesture == BodyGesture.Shake) ? System.Math.Sin(_shake * 40L) * 0.5 * (1L - (_shake / 0.6)) : 0.0;
        var lookFwd = _lookDir.Clone();
        lookFwd.AddScaled(right0, shake);
        lookFwd.AddScaled(up, ((-dip) / System.Math.Max(1e-6, _standHeight)) * 0.5);
        lookFwd.Normalize();
        _limitHead(lookFwd, up);
        // Los de pezuña llevan la cabeza un poco gacha: la unión con el
        // cuello queda en ángulo, no en línea (`fauna_por_planeta.md` §6).
        if (Hoofed && (Gesture != BodyGesture.Eat))
        {
            lookFwd.AddScaled(up, -HoofNod);
            lookFwd.Normalize();
        }
        var headUp = _banked(up, right0, _bank * 0.5);
        _frame(@out, j++, p, lookFwd, headUp, fallbackRight: right0);
        _headP.SetFrom(p);
        _headZ.SetFrom(lookFwd);
        _headUp.SetFrom(headUp);
        // Colas.
        foreach (var t in Tails)
        {
            for (long i = 1; i < t.Count; i++)
            {
                p.SetValues(t.Pos[i * 3], t.Pos[i * 3 + 1], t.Pos[i * 3 + 2]);
                a.SetValues(t.Pos[(i - 1) * 3], t.Pos[(i - 1) * 3 + 1], t.Pos[(i - 1) * 3 + 2]);
                // El marco de la cola mira hacia su raíz (como la columna).
                var fwd = (a - p);
                fwd.Normalize();
                _frame(@out, j++, p, fwd, up, fallbackRight: right0);
            }
        }
        // Patas: muslo en la cadera, pierna en la rodilla (y caña en el
        // corvejón, la de pezuña).
        for (long l = 0; l < Feet.Length; l++)
        {
            var hip = _hip(l, up, _forward, _sHip);
            // La cadera va con su tramo de lomo, inclinado en la curva (§5.2.8).
            double lean2 = _bank * (0.5 + 0.5 * System.Math.Sin((System.Math.PI * _hipAt[l]) / System.Math.Max(1L, n - 1)));
            _banked(up, right0, lean2).CrossInto(_sAlong, _sHipSide);
            if (_sHipSide.Length2 > 1e-12)
            {
                _sHipSide.Normalize();
                double wide = _side[l] * _hipWidth[l];
                hip.AddScaled(_sRight, -wide);
                hip.AddScaled(_sHipSide, wide);
            }
            else
            {
                _sHipSide.SetFrom(_sRight);
            }
            var hoof = _sHoof;
            hoof.SetFrom(Feet[l].Position);
            var (su, sl, sc) = LegShares(ThreeBone);
            double upper = Genome.LegLength * su;
            double lower = Genome.LegLength * sl;
            // La caña: casi vertical apoyada y plegada hacia atrás al levantar
            // el pie (la pezuña se da vuelta). El resto (dos huesos) va de la
            // cadera al corvejón.
            Vector3 foot = default;
            if (ThreeBone)
            {
                double walk = CannonAngle(Feet[l].SwingProgress);
                double fold = ((Feet.Length == 4) && l < 2) ? AirCannonFront : AirCannonHind;
                double a2 = walk + ((-fold) - walk) * _airFold;
                var o34_ = _sHock;
                o34_.SetFrom(hoof);
                o34_.AddScaled(up, Genome.LegLength * sc * System.Math.Cos(a2));
                o34_.AddScaled(_forward, (-Genome.LegLength) * sc * System.Math.Sin(a2));
                foot = o34_;
                if (_spread && _airFold > 0L)
                {
                    // Con las patas abiertas de la membrana (§20.4), la caña sigue
                    // la línea de la pata hacia el costado (vertical sobre la pezuña
                    // parecía un poste en la punta de cada pata).
                    var along = _sHock2;
                    along.SetFrom(hip);
                    along.Sub(hoof);
                    if (along.Length2 > 1e-9)
                    {
                        along.Normalize();
                        along.Scale(Genome.LegLength * sc);
                        along.Add(hoof);
                        along.Sub(foot);
                        along.Scale(_airFold);
                        foot.Add(along);
                    }
                }
            }
            else
            {
                foot = hoof;
            }
            // Los huesos no se estiran (`criaturas.md` §5.2.5): si el pie quedó
            // más lejos que la pata, se levanta hacia la cadera.
            double far = foot.DistanceTo(hip);
            double most = (upper + lower) * 0.999;
            double least = System.Math.Abs((upper - lower)) * 1.001;
            if (far > most || (far < least && far > 1e-6))
            {
                // (Y más cerca que muslo − pierna tampoco cierra: se aleja.)
                double back = 1L - (((far > most) ? most : least) / far);
                double dx = (hip.X - foot.X) * back;
                double dy = (hip.Y - foot.Y) * back;
                double dz = (hip.Z - foot.Z) * back;
                if (ThreeBone)
                {
                    foot.SetValues(foot.X + dx, foot.Y + dy, foot.Z + dz);
                }
                hoof.SetValues(hoof.X + dx, hoof.Y + dy, hoof.Z + dz);
            }
            // Delanteras doblan hacia atrás; traseras hacia adelante (§4.3).
            bool isFront = (Feet.Length == 4) && l < 2;
            // El polo se toma en el plano de la pata (perpendicular a la
            // dirección cadera→pie): así la rodilla no da la vuelta cuando el pie
            // pasa muy adelante o atrás al galope.
            var legRight = up.CrossInto(_forward, _sRight);
            var legDir = _sLegDir;
            legDir.SetFrom(foot);
            legDir.Sub(hip);
            double sign = isFront ? -1.0 : 1.0;
            Vector3 pole = default;
            if (legDir.Length2 > 1e-12 && legRight.Length2 > 1e-12)
            {
                legDir.Normalize();
                legRight.Normalize();
                var o35_ = legDir.CrossInto(legRight, _sPole);
                o35_.Scale(sign);
                pole = o35_;
            }
            else
            {
                var o36_ = _sPole;
                o36_.SetFrom(_forward);
                o36_.Scale(sign);
                pole = o36_;
            }
            var knee = LegIkLib.SolveTwoBone(hip, foot, upper, lower, pole, _sKnee);
            // La rodilla nunca bajo el suelo.
            double kh = Ground.HeightOf(knee.X, knee.Y, knee.Z);
            double minK = Genome.LegLength * 0.08;
            if (kh < minK)
            {
                // Sin estirar los huesos más de un 4 % (§5.2.5): lo que no se
                // puede subir se queda.
                double rise = minK - kh;
                knee.AddScaled(up, rise);
                for (long t = 0; t < 5; t++)
                {
                    if (knee.DistanceTo(hip) <= upper * 1.04 && knee.DistanceTo(foot) <= lower * 1.04)
                    {
                        break;
                    }
                    double less = (t == 4) ? rise : rise * 0.5;
                    knee.AddScaled(up, -less);
                    rise -= less;
                }
            }
            _boneFrame(@out, j++, hip, knee, _thighFront(hip, knee));
            _boneFrame(@out, j++, knee, foot, _forward);
            if (ThreeBone)
            {
                _boneFrame(@out, j++, foot, hoof, _forward);
            }
        }
        // Alas de manta: ola de adelante hacia atrás (§4.4).
        if (sp.Plan == BodyPlan.Manta)
        {
            var c = Spine.Point(1L);
            var fwd = (Spine.Point(0L) - Spine.Point(2L));
            fwd.Normalize();
            var right = up.Cross(fwd);
            right.Normalize();
            double span = Genome.Size * 0.55;
            double calm = D.Clamp((double)(Speed / System.Math.Max(0.3, Genome.Size)), 0.25, 1.0);
            foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
            {
                for (long i = 1; i <= 3; i++)
                {
                    double x = (double)i / 3;
                    double lift = System.Math.Sin(_swimPhase * 0.6 - x * 1.8) * span * 0.35 * x * calm;
                    var q = c.Clone();
                    q.AddScaled(right, side * span * x);
                    q.AddScaled(up, lift);
                    q.AddScaled(fwd, (-span) * 0.15 * x);
                    _frame(@out, j++, q, fwd, up);
                }
            }
        }
        if (sp.Wings && (sp.Plan != BodyPlan.Manta))
        {
            j = _writeWings(@out, j, up);
        }
        if (sp.GlidePart == GlidePart.RibSail)
        {
            j = _writeSail(@out, j, up);
        }
        if (sp.Ears != EarStyle.None)
        {
            _writeEars(@out, j);
            j += 2L;
        }
        if (j + 2 <= Joints.Length)
        {
            _writeEyes(@out, j);
        }
        if (_fallen > 0L)
        {
            _rollOver(@out, up, right0);
        }
    }

    /// <summary>
    /// Muerta: el cuerpo entero (patas incluidas) gira sobre su costado
    /// alrededor de una línea en el suelo, al lado del lomo. Solo el dibujo;
    /// la física queda echada (como dormida).
    /// </summary>
    public void _rollOver(double[] @out, Vector3 up, Vector3 right)
    {
        double e = _fallen * _fallen * (3L - 2L * _fallen);
        double ang = FallAngle * e;
        var c = Spine.Point(D.DivInt(Spine.Count, 2));
        double h = Ground.HeightOf(c.X, c.Y, c.Z);
        double r = 0.0;
        foreach (double x in Spine.Radii)
        {
            r = System.Math.Max(r, x);
        }
        // El eje: en el suelo, bajo el costado hacia el que cae (el giro
        // lleva el lomo hacia −right).
        var pivot = c.Clone();
        pivot.AddScaled(up, -h);
        pivot.AddScaled(right, -r);
        var axis = _forward.Clone();
        axis.Normalize();
        var q = Quaternion.AxisAngle(axis, -ang);
        var v = new Vector3(default(Vector3.CtorZero));
        for (long j = 0; j < Joints.Length; j++)
        {
            long o = j * 12;
            v.SetValues(@out[o], @out[o + 1], @out[o + 2]);
            v.Sub(pivot);
            q.Rotate(v);
            v.Add(pivot);
            @out[o] = v.X;
            @out[o + 1] = v.Y;
            @out[o + 2] = v.Z;
            for (long k = 3; k < 12; k += 3L)
            {
                v.SetValues(@out[o + k], @out[o + k + 1], @out[o + k + 2]);
                q.Rotate(v);
                @out[o + k] = v.X;
                @out[o + k + 1] = v.Y;
                @out[o + k + 2] = v.Z;
            }
        }
    }

    public void _stepWings(double dt)
    {
        bool flier = Genome.Species.FliesMounted;
        double rel = Speed / System.Math.Max(0.2, Genome.LegLength);
        double want = (rel > 1.8) ? 0.8 : ((rel > 0.8) ? 0.35 : 0.05);
        // La que vuela montada, en el suelo, plegadas: no le pegan al jinete.
        if (flier && Ridden)
        {
            want = 0.0;
        }
        if ((Gesture == BodyGesture.Shake) || Airborne || Gliding)
        {
            want = 1.0;
        }
        _wingOpen += (want - _wingOpen) * (1L - System.Math.Exp((-(flier ? 3L : 4L)) * dt));
        _wingGlide += ((Gliding ? 1.0 : 0.0) - _wingGlide) * (1L - System.Math.Exp((-5L) * dt));
        if (flier)
        {
            double drive = (FlapDrive >= 0L) ? FlapDrive : (Airborne ? 0.7 : 0.25);
            _flapAmp += (drive - _flapAmp) * (1L - System.Math.Exp((-4L) * dt));
            // Aletazos lentos y fuertes (~1 por segundo batiendo a tope).
            _wingPhase += dt * (0.3 + 0.9 * _flapAmp);
        }
        else
        {
            _wingPhase += dt * (1.2 + 3L * _wingOpen) * (1L - 0.8 * _wingGlide);
        }
    }

    /// <summary>Cuánto planea con las alas abiertas (0–1, suave).</summary>
    public double GlideAmount
    {
        get => _wingGlide;
    }

    /// <summary>
    /// Cuánto va por el aire (0–1, suave, `criaturas.md` §4.3.4): lo que se
    /// endereza el jinete. No sigue a [glideAmount]: volando, «planea» se
    /// prende y apaga entre aletazos y el jinete cabeceaba ~27° dos veces
    /// por segundo; y las de membrana o vela no tienen alas que lo muevan.
    /// </summary>
    public double AirAmount
    {
        get => _airSit;
    }

    /// <summary>
    /// Ancho de un ala (u), de la raíz a la punta. Las cuadrúpedas que
    /// planean o vuelan (§17.13) tienen alas que sostendrían su cuerpo: antes
    /// eran 0,85 × el tamaño («alas chiquitas» que no servían de nada).
    /// Las que vuelan con jinete (§17.13.1): 1,45 × el largo del cuerpo,
    /// alas que levantarían su peso (envergadura ~3 ×).
    /// </summary>
    public double WingSpan
    {
        get => Genome.Species.FliesMounted ? 1.45 * Genome.SpineLength : Genome.Size * ((Genome.Species.Plan == BodyPlan.Biped) ? 1.1 : 1.55);
    }

    /// <summary>
    /// El ala de volador (§17.13.1) en los marcos de sus tres articulaciones:
    /// cada vértice es (tramo 0 brazo, 1 antebrazo, 2 mano; a lo largo del
    /// tramo; hacia el borde de atrás), en u para un ala de [span] u. Lo
    /// usan la malla y la prueba de que plegada no atraviesa al jinete.
    /// [WingTri.shade]: 0 cobertera, 1 secundaria, 2 primaria.
    /// </summary>
    public static DartList<WingTri> WingLayout(double span, bool reduced = false)
    {
        double a = ArmShare * span;
        double f = ForeShare * span;
        double cR = 0.22 * span;
        double cE = 0.26 * span;
        double cW = 0.2 * span;
        DartList<WingTri> @out = new DartList<WingTri>();
        void quad(long seg, (double, double) p0, (double, double) p1, (double, double) p2, (double, double) p3, long shade, long k = 0)
        {
            @out.Add(new WingTri(DartList<(long, double, double)>.Of(new (long, double, double)[]
            {
                (seg, p0.Item1, p0.Item2),
                (seg, p1.Item1, p1.Item2),
                (seg, p2.Item1, p2.Item2),
            }), shade, k));
            @out.Add(new WingTri(DartList<(long, double, double)>.Of(new (long, double, double)[]
            {
                (seg, p0.Item1, p0.Item2),
                (seg, p2.Item1, p2.Item2),
                (seg, p3.Item1, p3.Item2),
            }), shade, k));
        }
        // Brazo: coberteras del hombro al codo, todo el ancho.
        quad(0L, (0.0, 0.0), (a, 0.0), (a, cE), (0.0, cR), 0L);
        // Antebrazo: coberteras adelante y secundarias atrás, encimadas, con
        // las puntas sueltas (el borde de atrás dentado).
        quad(1L, (0.0, 0.0), (f, 0.0), (f, 0.5 * cW), (0.0, 0.5 * cE), 0L);
        long n2 = reduced ? 4L : 7L;
        for (long k = 0; k < n2; k++)
        {
            double z0 = (f * k) / n2;
            double z1 = f * System.Math.Min(1.0, (k + 1.3) / n2);
            double chord(double z)
            {
                return cE + (cW - cE) * (z / f);
            }
            double zt = (z0 + z1) * 0.5;
            quad(1L, (z0, 0.35 * chord(z0)), (z1, 0.35 * chord(z1)), (z1 - 0.012 * span, chord(z1)), (z0 + 0.012 * span, chord(z0) + 0.02 * span), 1L, k);
            @out.Add(new WingTri(DartList<(long, double, double)>.Of(new (long, double, double)[]
            {
                (1L, z1 - 0.012 * span, chord(z1)),
                (1L, zt, chord(zt) + 0.045 * span),
                (1L, z0 + 0.012 * span, chord(z0) + 0.02 * span),
            }), 1L, k));
        }
        // Mano: coberteras y primarias en abanico, las de afuera largas.
        quad(2L, (0.0, 0.0), (0.13 * span, 0.0), (0.07 * span, 0.15 * span), (0.0, 0.9 * cW), 0L);
        long n3 = reduced ? 4L : 7L;
        for (long k = 0; k < n3; k++)
        {
            double t = (double)k / (n3 - 1);
            double zb = (0.12 * (1L - t) + 0.01) * span;
            double xb = (0.02 + 0.15 * t) * span;
            double zt = 0.42 * (1L - 0.4 * t) * span;
            double xt = (0.03 + 0.22 * t) * span;
            double wb = 0.035 * span;
            double wt = 0.024 * span;
            // Perpendicular a la pluma, en el plano del ala.
            double dz = zt - zb;
            double dx = xt - xb;
            double l = System.Math.Sqrt(dz * dz + dx * dx);
            double nz = (-dx) / l;
            double nx = dz / l;
            quad(2L, (zb - nz * wb, xb - nx * wb), (zb + nz * wb, xb + nx * wb), (zt + nz * wt, xt + nx * wt), (zt - nz * wt, xt - nx * wt), 2L, k);
            @out.Add(new WingTri(DartList<(long, double, double)>.Of(new (long, double, double)[]
            {
                (2L, zt + nz * wt, xt + nx * wt),
                (2L, zt + (dz / l) * wt * 1.6, xt + (dx / l) * wt * 1.6),
                (2L, zt - nz * wt, xt - nx * wt),
            }), 2L, k));
        }
        return @out;
    }

    /// <summary>
    /// Los triángulos del ala de volador de [side] (−1 izquierda, 1 derecha)
    /// en los marcos [f] (los del cuerpo o los dibujados), en el mundo.
    /// </summary>
    public DartList<(Vector3, Vector3, Vector3)> WingTriangles(long side, double[] f)
    {
        var ids = D.Build(new DartList<long>(), l37_ =>
        {
            for (long k = 0; k < Joints.Length; k++)
            {
                if ((Joints[k].Kind == JointKind.Wing) && (Joints[k].Side == side))
                {
                    l37_.Add(k);
                }
            }
        });
        if (ids.Length < 3)
        {
            return new DartList<(Vector3, Vector3, Vector3)>();
        }
        Vector3 at((long, double, double) v)
        {
            long o = ids[v.Item1] * 12;
            double x = v.Item3 * side;
            double z = v.Item2;
            return Vector3.Create(f[o] + f[o + 3] * x + f[o + 9] * z, f[o + 1] + f[o + 4] * x + f[o + 10] * z, f[o + 2] + f[o + 5] * x + f[o + 11] * z);
        }
        return D.Build(new DartList<(Vector3, Vector3, Vector3)>(), l38_ =>
        {
            foreach (var t in WingLayout(WingSpan, reduced: Reduced))
            {
                l38_.Add((at(t.V[0]), at(t.V[1]), at(t.V[2])));
            }
        });
    }

    /// <summary>
    /// Alas de plumas (§16.3): plegadas sobre el lomo respiran; al trotar
    /// se entreabren, al galopar baten despacio y al sacudirse se abren.
    /// </summary>
    public long _writeWings(double[] @out, long j, Vector3 up)
    {
        var sp = Genome.Species;
        long n = Spine.Count;
        long at = (sp.Plan == BodyPlan.Serpent) ? System.Math.Min(2L, n - 1) : System.Math.Min(1L, n - 1);
        var c = Spine.Point(at);
        var fwd = _wF;
        fwd.SetFrom(Spine.Point(System.Math.Max(0L, at - 1)));
        fwd.Sub(Spine.Point(System.Math.Min(n - 1, at + 1)));
        if (fwd.Length2 < 1e-12)
        {
            fwd.SetFrom(_forward);
        }
        fwd.Normalize();
        var right = _wR;
        up.CrossInto(fwd, right).Normalize();
        double r = Spine.Radii[at];
        if (sp.FliesMounted)
        {
            return _writeFlierWings(@out, j, up, c, fwd, right, r);
        }
        double flap = System.Math.Sin(_wingPhase * 2L * System.Math.PI) * 0.45 * _wingOpen * (1L - 0.85 * _wingGlide);
        double breath = System.Math.Sin(_breath * 1.3) * 0.03;
        double span = WingSpan;
        double ang = 0.15 + flap;
        for (long e = 0; e < 2; e++)
        {
            double side = (e == 0) ? -1.0 : 1.0;
            var root = _wRoot;
            root.SetFrom(c);
            root.AddScaled(right, side * r * 0.7);
            root.AddScaled(up, r * 0.7);
            // Plegada: hacia atrás, apoyada en el flanco como la de un ave (se
            // lee de lado, `fauna_por_planeta.md` §6); abierta: hacia el lado.
            var folded = _wFold;
            folded.SetFrom(fwd);
            folded.Negate();
            folded.AddScaled(right, side * 0.3);
            folded.AddScaled(up, 0.05 + breath);
            folded.Normalize();
            var open = _wOpen;
            open.SetZero();
            open.AddScaled(right, side * System.Math.Cos(ang));
            open.AddScaled(up, System.Math.Sin(ang));
            open.Normalize();
            var dir = _wDir;
            dir.SetZero();
            dir.AddScaled(folded, 1L - _wingOpen);
            dir.AddScaled(open, _wingOpen);
            dir.Normalize();
            // El borde de atrás del ala: plegada cae por el flanco (la «arriba»
            // del marco mira hacia el cuerpo), abierta queda horizontal.
            var @ref = _wRef;
            @ref.SetFrom(up);
            @ref.AddScaled(right, (-side) * 0.4 * (1L - _wingOpen));
            @ref.Normalize();
            _frame(@out, j++, root, dir, @ref, fallbackRight: right);
            var elbow = _wElbow;
            elbow.SetFrom(root);
            elbow.AddScaled(dir, span * 0.45);
            var tipDir = _wTip;
            tipDir.SetFrom(dir);
            tipDir.AddScaled(up, (-0.25) * _wingOpen);
            tipDir.AddScaled(fwd, (-0.15) * _wingOpen);
            tipDir.Normalize();
            _frame(@out, j++, elbow, tipDir, @ref, fallbackRight: right);
        }
        return j;
    }

    /// <summary>
    /// Alas de volador (§17.13.1, portadas de 61528a68). Plegadas, como un
    /// manto sobre el flanco: el brazo atrás y abajo, el antebrazo adelante
    /// y la mano atrás hasta la grupa, la cara afuera y por debajo de los
    /// pies del jinete. Abiertas, hacia el lado; batiendo, la mano
    /// retrasada y la bajada más rápida que la subida.
    /// </summary>
    public long _writeFlierWings(double[] @out, long j, Vector3 up, Vector3 c, Vector3 fwd, Vector3 right, double r)
    {
        double o = _wingOpen;
        double amp = (0.06 + 0.7 * _flapAmp) * o * (1L - 0.85 * _wingGlide);
        double beat(double lag)
        {
            double p = (_wingPhase - lag) * 2L * System.Math.PI;
            return System.Math.Sin(p + 0.45 * System.Math.Sin(p));
        }
        double breath = System.Math.Sin(_breath * 1.3) * 0.02;
        double span = WingSpan;
        double a = ArmShare * span;
        double fl = ForeShare * span;
        double big = System.Math.Max(r, _torsoR);
        const double rootUp = 0.4363323129985824;
        const double elbowUp = 0.13962634015954636;
        for (long e = 0; e < 2; e++)
        {
            double side = (e == 0) ? -1.0 : 1.0;
            var out1 = _wOut;
            out1.SetFrom(right);
            out1.Scale(side);
            // Hombro: abierta, sobre la cruz; plegada, al costado del hombro.
            var root = _wRoot;
            root.SetFrom(c);
            root.AddScaled(out1, (0.55 * o + 1.02 * System.Math.Cos(rootUp) * (1L - o)) * r);
            root.AddScaled(up, (0.75 * o + System.Math.Sin(rootUp) * (1L - o)) * r);
            // Plegada: el codo atrás, por afuera del flanco y algo abajo.
            double lat = big * 1.1 * System.Math.Cos(elbowUp) - r * 1.02 * System.Math.Cos(rootUp);
            double dv = big * System.Math.Sin(elbowUp) - r * System.Math.Sin(rootUp) + breath * r;
            double back = System.Math.Sqrt(System.Math.Max(0.0, a * a - lat * lat - dv * dv));
            var arm = _dir(_wA, fwd, -back, out1, lat, up, dv);
            var fore = _dir(_wB, fwd, 1.0, out1, 0.05, up, -0.08);
            var hand = _dir(_wC, fwd, -1.0, out1, 0.06, up, -0.1);
            double t1 = 0.12 + amp * beat(0.0);
            double t2 = 0.12 + amp * 1.05 * beat(0.06);
            double t3 = 0.08 + amp * 1.2 * beat(0.14);
            _blend(arm, _open(_wD, out1, up, fwd, t1, 0.18), o);
            _blend(fore, _open(_wD, out1, up, fwd, t2, 0.04), o);
            _blend(hand, _open(_wD, out1, up, fwd, t3, -0.22), o);
            // La cara del ala: abierta, arriba; plegada, afuera (las plumas
            // cuelgan hacia el vientre).
            var faceIn = _wE;
            faceIn.SetFrom(out1);
            faceIn.Scale(-(1L - o));
            faceIn.AddScaled(up, o);
            var faceOut = _wG;
            faceOut.SetFrom(out1);
            faceOut.Scale(1L - o);
            faceOut.AddScaled(up, o);
            // Plegadas, las plumas se encogen una sobre otra: un haz angosto con
            // las primarias atrás, no una tabla.
            double narrow = 0.18 + 0.82 * o;
            double fan = 0.45 + 0.55 * o;
            _frame(@out, j++, root, arm, faceIn.Normalized(), scaleX: narrow, fallbackRight: right);
            var elbow = _wElbow;
            elbow.SetFrom(root);
            elbow.AddScaled(arm, a);
            _frame(@out, j++, elbow, fore, faceOut.Normalized(), scaleX: narrow, fallbackRight: right);
            var wrist = _wTip;
            wrist.SetFrom(elbow);
            wrist.AddScaled(fore, fl);
            _frame(@out, j++, wrist, hand, faceIn.Normalized(), scaleX: fan, fallbackRight: right);
        }
        return j;
    }

    /// <summary>[into] = adelante × [f] + afuera × [s] + arriba × [u], unitario.</summary>
    public static Vector3 _dir(Vector3 into, Vector3 fwd, double f, Vector3 @out, double s, Vector3 up, double u)
    {
        var o39_ = into;
        o39_.SetZero();
        o39_.AddScaled(fwd, f);
        o39_.AddScaled(@out, s);
        o39_.AddScaled(up, u);
        o39_.Normalize();
        return o39_;
    }

    /// <summary>
    /// Un tramo abierto: hacia afuera, alzado [angle] rad y barrido [sweep]
    /// hacia adelante (− atrás).
    /// </summary>
    public static Vector3 _open(Vector3 into, Vector3 @out, Vector3 up, Vector3 fwd, double angle, double sweep)
    {
        var o40_ = into;
        o40_.SetZero();
        o40_.AddScaled(@out, System.Math.Cos(angle));
        o40_.AddScaled(up, System.Math.Sin(angle));
        o40_.AddScaled(fwd, sweep);
        o40_.Normalize();
        return o40_;
    }

    /// <summary>[folded] pasa a ser la mezcla con [open] según [o] (unitario).</summary>
    public static void _blend(Vector3 folded, Vector3 open, double o)
    {
        var o41_ = folded;
        o41_.Scale(1L - o);
        o41_.AddScaled(open, o);
        o41_.Normalize();
    }

    /// <summary>[up] inclinado [angle] rad hacia [right] (la curva).</summary>
    public static Vector3 _banked(Vector3 up, Vector3 right, double angle)
    {
        if (System.Math.Abs(angle) < 1e-5)
        {
            return up;
        }
        var o42_ = ((up * System.Math.Cos(angle)) + (right * System.Math.Sin(angle)));
        o42_.Normalize();
        return o42_;
    }

    /// <summary>
    /// Marcos de las orejas: en su base sobre el cráneo, girados por sus
    /// resortes (hacia atrás y hacia afuera).
    /// </summary>
    public void _writeEars(double[] @out, long j)
    {
        double r = HeadRadius;
        var z = _headZ;
        var x = _headUp.Cross(z);
        x.Normalize();
        var y = z.Cross(x);
        y.Normalize();
        for (long e = 0; e < 2; e++)
        {
            double side = (e == 0) ? -1.0 : 1.0;
            var @base = _headP + (x * (side * r * 0.5)) + (y * (r * 0.72)) - (z * (r * 0.1));
            // Hacia atrás: gira alrededor de X; hacia afuera: alrededor de Z.
            double b = _earBack[e];
            double o = _earOut[e] * side;
            double cb = System.Math.Cos(b);
            double sb = System.Math.Sin(b);
            var y1 = (y * cb) - (z * sb);
            var z1 = (z * cb) + (y * sb);
            double co = System.Math.Cos(o);
            double so = System.Math.Sin(o);
            var y2 = (y1 * co) + (x * so);
            var x2 = z1.Cross(y2);
            x2.Normalize();
            long o12 = (j + e) * 12;
            @out[o12] = @base.X;
            @out[o12 + 1] = @base.Y;
            @out[o12 + 2] = @base.Z;
            @out[o12 + 3] = -x2.X;
            @out[o12 + 4] = -x2.Y;
            @out[o12 + 5] = -x2.Z;
            @out[o12 + 6] = y2.X;
            @out[o12 + 7] = y2.Y;
            @out[o12 + 8] = y2.Z;
            @out[o12 + 9] = z1.X;
            @out[o12 + 10] = z1.Y;
            @out[o12 + 11] = z1.Z;
        }
    }

    /// <summary>
    /// Radio del cráneo (u): la malla y los marcos usan el mismo. Un poco más
    /// grande que lo natural (`criaturas.md` §4.6.2).
    /// </summary>
    public double HeadRadius
    {
        get => Spine.Radii[0] * 1.15 * Genome.HeadScale * 1.1;
    }

    /// <summary>
    /// Dónde va el ojo de [side] en el marco de la cabeza (§4.5.3), con
    /// cráneo de radio [r]: el centro del iris, la normal del cráneo ahí, el
    /// radio del ojo y hacia dónde mira la pupila en reposo ([gaze]: casi
    /// al frente, no hacia afuera, para que no se vea virola). La malla y
    /// el marco del ojo usan lo mismo.
    /// </summary>
    public static (Vector3 Center, Vector3 Gaze, Vector3 Normal, Vector3 OnSkull, double Radius) EyeSpot(CreatureGenome g, double r, double side)
    {
        double er = r * ((g.Species.Plan == BodyPlan.Biped) ? EyeBiped : EyeOther) * g.EyeScale;
        var skullC = Vector3.Create(0.0, r * 0.08, 0.0);
        var skullR = Vector3.Create(r * 0.92, r * 0.86, r * 1.0);
        var d = Vector3.Create(side * 0.62, 0.34, 0.7);
        d.Normalize();
        var onSkull = Vector3.Create(skullC.X + d.X * skullR.X, skullC.Y + d.Y * skullR.Y, skullC.Z + d.Z * skullR.Z);
        var n = Vector3.Create(d.X / skullR.X, d.Y / skullR.Y, d.Z / skullR.Z);
        n.Normalize();
        var gaze = ((n * 0.35) + (Vector3.Create(0.0, 0.05, 1.0) * 0.65));
        gaze.Normalize();
        return (Center: onSkull - (n * (er * EyeSink)), Gaze: gaze, Normal: n, OnSkull: onSkull, Radius: er);
    }

    public void _stepEyes(double dt)
    {
        if (dt <= 0L)
        {
            return;
        }
        // Parpadeo: cada 2–6 s, a veces doble.
        _blinkIn -= dt;
        if (_blinkT < 0L && _blinkIn <= 0L)
        {
            _blinkT = 0.0;
            _blinkIn = _doubleBlink ? 0.22 : 2L + _rand() * 4L;
            _doubleBlink = (!_doubleBlink) && _rand() < 0.2;
        }
        double blink = 0.0;
        if (_blinkT >= 0L)
        {
            _blinkT += dt;
            double t = _blinkT / BlinkTime;
            blink = (t < 0.4) ? t / 0.4 : System.Math.Max(0.0, 1L - ((t - 0.4) / 0.6));
            if (t >= 1L)
            {
                _blinkT = -1.0;
            }
        }
        // Dormida, cerrados; comiendo, entornados; cansada, caídos.
        double rest = ((double)(Gesture switch
        {
            var c43_ when (c43_ == BodyGesture.Sleep || c43_ == BodyGesture.Die) => 0.05,
            var c44_ when c44_ == BodyGesture.Eat => 0.55,
            _ => 1.0 - 0.4 * Tiredness,
        }));
        if (Pleased > 0L)
        {
            Pleased = System.Math.Max(0.0, Pleased - dt);
        }
        double want = ((Pleased > 0L) ? System.Math.Min(rest, 0.3) : rest) * (1L - blink);
        EyeOpen += (want - EyeOpen) * System.Math.Min(1.0, ((want < EyeOpen) ? 40L : 14L) * dt);
        // Mirada: a lo que mira la cabeza, al jugador, o saltitos en reposo.
        var target = LookTarget ?? GazeTarget;
        double yaw = 0.0;
        double pitch = 0.0;
        if (target is not null)
        {
            var to = _eyeTo;
            to.SetFrom(target);
            to.Sub(_headP);
            var x = _eyeX;
            _headUp.CrossInto(_headZ, x).Normalize();
            var y = _eyeY;
            _headZ.CrossInto(x, y).Normalize();
            double fz = to.Dot(_headZ);
            yaw = System.Math.Atan2(to.Dot(x), System.Math.Max(1e-6, System.Math.Abs(fz)));
            pitch = System.Math.Atan2(to.Dot(y), System.Math.Max(1e-6, System.Math.Abs(fz)));
        }
        else
        {
            _saccadeIn -= dt;
            if (_saccadeIn <= 0L)
            {
                _saccadeIn = 0.6 + _rand() * 1.8;
                _sacYaw = (_rand() * 2L - 1L) * 0.25;
                _sacPitch = (_rand() * 2L - 1L) * 0.12;
            }
            yaw = _sacYaw;
            pitch = _sacPitch;
        }
        yaw = D.Clamp((double)yaw, -0.45, 0.45);
        pitch = D.Clamp((double)pitch, -0.25, 0.25);
        // Los ojos son rápidos: casi un salto, pero sin teletransportarse.
        double k = System.Math.Min(1.0, 18L * dt);
        _eyeYaw += (yaw - _eyeYaw) * k;
        _eyePitch += (pitch - _eyePitch) * k;
    }

    /// <summary>
    /// Marcos de los ojos: la base de la cabeza en el centro del iris,
    /// girada por la mirada y aplastada en Y por el párpado.
    /// </summary>
    public void _writeEyes(double[] @out, long j)
    {
        long h = _headIndex * 12;
        double px = @out[h];
        double py = @out[h + 1];
        double pz = @out[h + 2];
        double xx = @out[h + 3];
        double xy = @out[h + 4];
        double xz = @out[h + 5];
        double yx = @out[h + 6];
        double yy = @out[h + 7];
        double yz = @out[h + 8];
        double zx = @out[h + 9];
        double zy = @out[h + 10];
        double zz = @out[h + 11];
        double cy = System.Math.Cos(_eyeYaw);
        double sy = System.Math.Sin(_eyeYaw);
        double cp = System.Math.Cos(_eyePitch);
        double spp = System.Math.Sin(_eyePitch);
        // Giro sobre Y (Z hacia X con yaw > 0) y luego sobre X (Z hacia Y
        // con pitch > 0), como se mide en [_stepEyes].
        double x1x = xx * cy - zx * sy;
        double x1y = xy * cy - zy * sy;
        double x1z = xz * cy - zz * sy;
        double z1x = zx * cy + xx * sy;
        double z1y = zy * cy + xy * sy;
        double z1z = zz * cy + xz * sy;
        double z2x = z1x * cp + yx * spp;
        double z2y = z1y * cp + yy * spp;
        double z2z = z1z * cp + yz * spp;
        double y2x = yx * cp - z1x * spp;
        double y2y = yy * cp - z1y * spp;
        double y2z = yz * cp - z1z * spp;
        double open = System.Math.Max(0.06, EyeOpen);
        for (long e = 0; e < 2; e++)
        {
            var c = _eyeLocal[e];
            long o = (j + e) * 12;
            @out[o] = px + xx * c.X + yx * c.Y + zx * c.Z;
            @out[o + 1] = py + xy * c.X + yy * c.Y + zy * c.Z;
            @out[o + 2] = pz + xz * c.X + yz * c.Y + zz * c.Z;
            @out[o + 3] = x1x;
            @out[o + 4] = x1y;
            @out[o + 5] = x1z;
            @out[o + 6] = y2x * open;
            @out[o + 7] = y2y * open;
            @out[o + 8] = y2z * open;
            @out[o + 9] = z2x;
            @out[o + 10] = z2y;
            @out[o + 11] = z2z;
        }
    }

    public bool _inWater()
    {
        var c = Center;
        return Ground.WaterHeight > 0L && Ground.HeightOf(c.X, c.Y, c.Z) < Ground.WaterHeight;
    }

    /// <summary>Marco con Z = [fwd], Y lo más cerca posible de [up], X = Y × Z.</summary>
    public static void _frame(double[] @out, long j, Vector3 p, Vector3 fwd, Vector3 up, double scaleY = 1.0, double scaleX = 1.0, Vector3 fallbackRight = null)
    {
        var x = up.Cross(fwd);
        if (x.Length2 < 1e-4)
        {
            // Casi vertical: se usa la derecha del cuerpo (nunca se da vuelta).
            x = (fallbackRight is { } t46_ ? t46_.Clone() : default(Vector3)) ?? Vector3.Create(1.0, 0.0, 0.0);
        }
        x.Normalize();
        var y = fwd.Cross(x);
        y.Normalize();
        long o = j * 12;
        @out[o] = p.X;
        @out[o + 1] = p.Y;
        @out[o + 2] = p.Z;
        @out[o + 3] = x.X * scaleX;
        @out[o + 4] = x.Y * scaleX;
        @out[o + 5] = x.Z * scaleX;
        @out[o + 6] = y.X * scaleY;
        @out[o + 7] = y.Y * scaleY;
        @out[o + 8] = y.Z * scaleY;
        @out[o + 9] = fwd.X;
        @out[o + 10] = fwd.Y;
        @out[o + 11] = fwd.Z;
    }

    /// <summary>
    /// Marco de un hueso de pata: Y apunta del extremo al origen (hacia
    /// arriba en reposo), Z hacia adelante del cuerpo.
    /// </summary>
    public static void _boneFrame(double[] @out, long j, Vector3 from, Vector3 to, Vector3 bodyFwd)
    {
        var y = from - to;
        if (y.Length2 < 1e-12)
        {
            y = Vector3.Create(0.0, 1.0, 0.0);
        }
        y.Normalize();
        var z = bodyFwd - (y * bodyFwd.Dot(y));
        if (z.Length2 < 1e-10)
        {
            z = Vector3.Create(0.0, 0.0, 1.0);
        }
        z.Normalize();
        var x = y.Cross(z);
        x.Normalize();
        long o = j * 12;
        @out[o] = from.X;
        @out[o + 1] = from.Y;
        @out[o + 2] = from.Z;
        @out[o + 3] = x.X;
        @out[o + 4] = x.Y;
        @out[o + 5] = x.Z;
        @out[o + 6] = y.X;
        @out[o + 7] = y.Y;
        @out[o + 8] = y.Z;
        @out[o + 9] = z.X;
        @out[o + 10] = z.Y;
        @out[o + 11] = z.Z;
    }

    public static Vector3 _tangent(Vector3 v, Vector3 up)
    {
        var t = v - (up * v.Dot(up));
        if (t.Length2 < 1e-10)
        {
            return ((up.Cross(Vector3.Create(1.0, 0.0, 0.0)).Length2 > 1e-6) ? up.Cross(Vector3.Create(1.0, 0.0, 0.0)) : up.Cross(Vector3.Create(0.0, 0.0, 1.0))).Normalized();
        }
        return t.Normalized();
    }

    /// <summary>
    /// Lo pedido, dentro del cono [walkCone] alrededor del frente (§4.5.6).
    /// Fuera de él va por el borde del cono y más lento: a 180° avanza al
    /// 20 %, así traza una curva corta en vez de recular o patinar de lado.
    /// </summary>
    public Vector3 _turnFirst(Vector3 want, Vector3 up)
    {
        double l = want.Length;
        if (l < 1e-6)
        {
            return want;
        }
        // El frente, sobre la loma: a nivel, en una de más de 34° el rumbo
        // caía fuera del cono y el cuerpo se torcía (§5.2.5).
        var front = _tangent(_forward, up);
        double c = want.Dot(front) / l;
        if (c >= System.Math.Cos(WalkCone))
        {
            return want;
        }
        var side = up.Cross(front);
        double s = (want.Dot(side) >= 0L) ? 1.0 : -1.0;
        double k = System.Math.Max(0.2, (1L + c) * 0.5) * l;
        var o47_ = ((front * System.Math.Cos(WalkCone)) + (side * (s * System.Math.Sin(WalkCone))));
        o47_.Scale(k);
        return o47_;
    }

    /// <summary>
    /// Quieta: hacia dónde girar el cuerpo si lo que mira pasa el 80 % del
    /// tope de la cabeza; null si no hace falta.
    /// </summary>
    public Vector3 _lookBeyondNeck(Vector3 up)
    {
        var look = LookTarget;
        if ((look is null) || (!_legged) || Airborne)
        {
            return null;
        }
        var d = _tangentKeep(look - Center, up);
        if (d.Length2 < 1e-6)
        {
            return null;
        }
        d.Normalize();
        double err = System.Math.Atan2(up.Dot(_forward.Cross(d)), _forward.Dot(d));
        return (System.Math.Abs(err) > LookYawMax * 0.8) ? (Vector3)(d) : (Vector3)(null);
    }

    /// <summary>
    /// Gira la columna (posición y la anterior, sin meterle velocidad)
    /// [ang] rad alrededor de [up] por su centro (§4.5.6).
    /// </summary>
    public void _pivotSpine(Vector3 up, double ang)
    {
        var c = Center;
        var r = _sPivot;
        foreach (var arr in DartList<double[]>.Of(new double[][] { Spine.Pos, Spine.Prev }))
        {
            for (long i = 0; i < Spine.Count; i++)
            {
                long k = i * 3;
                r.SetValues(arr[k] - c.X, arr[k + 1] - c.Y, arr[k + 2] - c.Z);
                _rotAbout(r, up, ang);
                arr[k] = c.X + r.X;
                arr[k + 1] = c.Y + r.Y;
                arr[k + 2] = c.Z + r.Z;
            }
        }
    }

    /// <summary>
    /// Saca de lo sólido la columna entera, la cabeza y las patas
    /// (§4.7.2, §4.7.5), solo de lado y sin meterles velocidad (se mueven
    /// la posición y la anterior). Bajo cada eslabón prueba también una
    /// esfera de patas apoyada en el suelo. A la cabeza se le quita la
    /// velocidad que entra: se resbala. Primero, una sola consulta con la
    /// esfera de todo el cuerpo: lejos de todo (lo común) no hace más.
    /// </summary>
    public void _keepOutOfSolids(Vector3 up)
    {
        System.Func<Vector3, double, Vector3> q = Solids;
        if (q is null)
        {
            SolidNear = false;
            return;
        }
        SolidNear = q(Center, _bodyReach) is not null;
        if (!SolidNear)
        {
            return;
        }
        long n = Spine.Count;
        for (long i = 0; i < n; i++)
        {
            var p = Spine.Point(i);
            // La cabeza se ve más grande que su eslabón: tampoco entra en la pared.
            double r = i == 0 ? System.Math.Max(Spine.Radii[i], HeadRadius) : Spine.Radii[i];
            var push = q(p, r);
            double h = Spine.HeightAt(Ground, i);
            double rl = System.Math.Max(r, SolidFeet);
            // (La más chica, más baja que eso: la esfera de patas va más alta.)
            if (rl > r || h > rl + 0.02)
            {
                var low = q(p - (up * (h - rl)), rl);
                if (low is not null)
                {
                    push = (push is null) ? low : push + low;
                }
            }
            if (push is null)
            {
                continue;
            }
            // Solo de lado, pero lo que haga falta para salir: si la forma la
            // toca de costado y un poco de arriba (una roca baja bajo el lomo),
            // el lado solo saca una parte; se estira hasta 4 veces.
            double all2 = push.Length2;
            push.Sub(up * push.Dot(up));
            double l2 = push.Length2;
            if (l2 < 1e-12)
            {
                continue;
            }
            push.Scale(System.Math.Min(4.0, all2 / l2));
            long k = i * 3;
            foreach (var arr in DartList<double[]>.Of(new double[][] { Spine.Pos, Spine.Prev }))
            {
                arr[k] += push.X;
                arr[k + 1] += push.Y;
                arr[k + 2] += push.Z;
            }
            if (i == 0)
            {
                var nrm = push.Normalized();
                double into = Velocity.Dot(nrm);
                if (into < 0L)
                {
                    Velocity.AddScaled(nrm, -into);
                }
            }
            SolidHits++;
        }
        _hipsOutOfSolids(up, q);
        _legsOutOfSolids(up, q);
    }

    /// <summary>
    /// Las caderas van a los costados de la columna: la punta de una pared
    /// puede quedar entre la columna y una pata (§4.7.5). Si la cadera toca
    /// algo sólido, se corre de lado el eslabón del que cuelga.
    /// </summary>
    public void _hipsOutOfSolids(Vector3 up, System.Func<Vector3, double, Vector3> q)
    {
        if (Feet.IsEmpty)
        {
            return;
        }
        double legR = System.Math.Max(0.05, Genome.LegLength * 0.14) * 1.2;
        for (long l = 0; l < Feet.Length; l++)
        {
            var hip = _hip(l, up, _forward, _sHip);
            var push = q(hip, legR);
            if (push is null)
            {
                continue;
            }
            push.Sub(up * push.Dot(up));
            if (push.Length2 < 1e-12)
            {
                continue;
            }
            long i = D.Clamp(D.Round(_hipAt[l]), 0L, Spine.Count - 1);
            long k = i * 3;
            foreach (var arr in DartList<double[]>.Of(new double[][] { Spine.Pos, Spine.Prev }))
            {
                arr[k] += push.X;
                arr[k + 1] += push.Y;
                arr[k + 2] += push.Z;
            }
            SolidHits++;
        }
    }

    /// <summary>
    /// Una pata metida en algo sólido (el pie quedó del otro lado, §4.7.5):
    /// da un paso al suelo bajo su cadera, que está del lado del cuerpo; si
    /// ya iba en el aire (el arco del paso cruzaba la pared), cambia hacia
    /// allí el final del paso.
    /// </summary>
    public void _legsOutOfSolids(Vector3 up, System.Func<Vector3, double, Vector3> q)
    {
        if (Feet.IsEmpty)
        {
            return;
        }
        double legR = System.Math.Max(0.05, Genome.LegLength * 0.14);
        for (long l = 0; l < Feet.Length; l++)
        {
            var f = Feet[l];
            var hip = _hip(l, up, _forward, _sHip);
            var foot = f.Position;
            bool inside = false;
            foreach (double t in DartList<double>.Unmodifiable(new double[] { 0.33, 0.72 }))
            {
                var o48_ = _sKnee;
                o48_.SetFrom(foot);
                o48_.Sub(hip);
                o48_.Scale(t);
                o48_.Add(hip);
                if (q(_sKnee, (t < 0.5) ? legR * 1.2 : legR) is not null)
                {
                    inside = true;
                    break;
                }
            }
            if (!inside)
            {
                continue;
            }
            var under = _groundUnder(hip, up);
            if (f.Swinging)
            {
                f.To.SetFrom(under);
            }
            else
            {
                f.Lift(under, 0.12 + 0.04 * Genome.LegLength, _standHeight * 0.1);
            }
            SolidHits++;
        }
    }

    /// <summary>El suelo bajo [p] (el de los pies si lo hay; si no, el parche).</summary>
    public Vector3 _groundUnder(Vector3 p, Vector3 up)
    {
        System.Func<Vector3, Vector3> fq = FootQuery;
        if (fq is not null)
        {
            return fq(p);
        }
        double h = Ground.HeightOf(p.X, p.Y, p.Z);
        return p - (up * h);
    }

    /// <summary>
    /// Dónde apoya el pie [leg] que quiere ir a [target] (§4.7.5): si una
    /// esfera de su caña, apoyada ahí, toca algo sólido, el último punto
    /// libre entre el suelo bajo la cadera y [target] (4 muestras).
    /// </summary>
    public Vector3 _footClear(long leg, Vector3 target, Vector3 up)
    {
        System.Func<Vector3, double, Vector3> q = Solids;
        if ((q is null) || (!SolidNear))
        {
            return target;
        }
        double legR = System.Math.Max(0.05, Genome.LegLength * 0.14);
        bool free(Vector3 p)
        {
            return q(p + (up * (legR + 0.02)), legR) is null;
        }
        if (free(target))
        {
            return target;
        }
        var hip = _hip(leg, up, _forward, new Vector3(default(Vector3.CtorZero)));
        var from = _groundUnder(hip, up);
        var best = from;
        foreach (double t in DartList<double>.Unmodifiable(new double[] { 0.25, 0.5, 0.75 }))
        {
            var p = from + ((target - from) * t);
            if (!free(p))
            {
                break;
            }
            best = p;
        }
        return best;
    }

    /// <summary>La parte tangente de [v], con su largo.</summary>
    public static Vector3 _tangentKeep(Vector3 v, Vector3 up)
    {
        return v - (up * v.Dot(up));
    }

    /// <summary>
    /// Montada: [v] sobre el plano del suelo ([up], su normal) sin perder
    /// lo que avanza en planta (`criaturas.md` §7.3.11): sube la loma lo que
    /// haga falta. Quitarle la parte de la normal le restaba ×cos² a lo que
    /// avanzaba (0,73 en 31°) y, montada, el cuerpo se atrasaba del jinete
    /// en cada loma.
    /// </summary>
    public Vector3 _alongSlope(Vector3 v, Vector3 up)
    {
        var r = Center;
        r.Normalize();
        double rn = r.Dot(up);
        var flat = v - (r * v.Dot(r));
        if (rn < 0.5)
        {
            return _tangentKeep(v, up);
        }
        // Hasta 40°: el parche de un risco no es una loma que subir.
        double rise = D.Clamp((double)((-flat.Dot(up)) / rn), (-0.84) * flat.Length, 0.84 * flat.Length);
        flat.AddScaled(r, rise);
        return flat;
    }

    /// <summary>
    /// Gira el cuerpo hacia [dir] (tangente, unitario; null: deja de girar) con
    /// velocidad angular limitada (§4.6.1): sube con [turnAccel] hasta
    /// [turnTop] / tamaño y frena al llegar, sin pasarse.
    /// </summary>
    public void _turnSmooth(Vector3 dir, Vector3 up, double dt, double topScale = 1.0)
    {
        if (dir is null)
        {
            // Quieta: deja de girar (las patas plantadas no la siguen).
            _turnVel = 0.0;
            return;
        }
        double top = (TurnTop * topScale) / System.Math.Max(0.6, Genome.Size);
        double err = System.Math.Atan2(up.Dot(_forward.Cross(dir)), _forward.Dot(dir));
        // El frente no se adelanta a la columna dibujada más de [spineLead]
        // (§4.5.6): si no, las patas giran y el lomo no, y la cabeza queda
        // detrás. Frena antes de llegar al tope, como en la meta.
        double lead = 0.0;
        bool leadCheck = _legged && (!Airborne);
        if (leadCheck)
        {
            var sd = _tangentKeep(Spine.Point(0L) - Spine.Point(D.DivInt(Spine.Count, 2)), up);
            if (sd.Length2 > 1e-8)
            {
                sd.Normalize();
                lead = System.Math.Atan2(up.Dot(sd.Cross(_forward)), sd.Dot(_forward));
                double room = System.Math.Max(0.0, SpineLead - lead * D.Sign(err));
                top = System.Math.Min(top, System.Math.Sqrt(2L * TurnAccel * room));
            }
        }
        // Busca 20 × el error, pero nunca más de lo que deja frenar a tiempo
        // (ω ≤ √(2·a·|error|)): llega sin pasarse ni pararse de golpe.
        double brake = System.Math.Sqrt(2L * TurnAccel * System.Math.Abs(err)) + TurnAccel * dt * 0.5;
        double want = D.Clamp((double)(err * 20L), -System.Math.Min(top, brake), System.Math.Min(top, brake));
        double dw = D.Clamp((double)(want - _turnVel), (-TurnAccel) * dt, TurnAccel * dt);
        _turnVel += dw;
        double ang = _turnVel * dt;
        if ((D.Sign(ang) == D.Sign(err)) && System.Math.Abs(ang) > System.Math.Abs(err))
        {
            ang = err;
            _turnVel = (err / System.Math.Max(dt, 1e-6)) * 0.5;
        }
        // Tope duro, por si la columna se fue de golpe.
        if (leadCheck)
        {
            double next = lead + ang;
            if (System.Math.Abs(next) > SpineLead + 0.15 && System.Math.Abs(next) > System.Math.Abs(lead))
            {
                ang = D.Sign(next) * System.Math.Max(SpineLead + 0.15, System.Math.Abs(lead)) - lead;
            }
        }
        if (System.Math.Abs(ang) < 1e-7)
        {
            return;
        }
        _yawStep += ang;
        var side = up.Cross(_forward);
        var o49_ = _forward;
        o49_.Scale(System.Math.Cos(ang));
        o49_.AddScaled(side, System.Math.Sin(ang));
        o49_.Normalize();
    }

    /// <summary>
    /// Gira [v] (unitario) hacia [target] como mucho [maxAngle] rad.
    /// Gira [v] en su lugar [ang] rad alrededor de [axis] (unitario, mano
    /// derecha: alrededor de arriba, + va hacia la derecha).
    /// </summary>
    public void _rotAbout(Vector3 v, Vector3 axis, double ang)
    {
        double c = System.Math.Cos(ang);
        double sn = System.Math.Sin(ang);
        var k = axis.CrossInto(v, _sRot);
        double d = axis.Dot(v) * (1L - c);
        var o50_ = v;
        o50_.Scale(c);
        o50_.AddScaled(k, sn);
        o50_.AddScaled(axis, d);
    }

    public static void _turnToward(Vector3 v, Vector3 target, double maxAngle)
    {
        double dot = D.Clamp((double)v.Dot(target), -1.0, 1.0);
        double ang = System.Math.Acos(dot);
        if (ang <= maxAngle || ang < 1e-6)
        {
            v.SetFrom(target);
            v.Normalize();
            return;
        }
        double t = maxAngle / ang;
        var o51_ = v;
        o51_.Scale(1L - t);
        o51_.AddScaled(target, t);
        o51_.Normalize();
    }

    public static DartList<double> _resample(DartList<double> src, long n)
    {
        if (src.Length == n)
        {
            return src;
        }
        return D.Build(new DartList<double>(), l52_ =>
        {
            for (long iLoop = 0; iLoop < n; iLoop++)
            {
                long i = iLoop;
                l52_.Add(((System.Func<double>)(() =>
                {
                    double t = (n == 1) ? 0.0 : ((double)i / (n - 1)) * (src.Length - 1);
                    long k = D.Clamp(D.Floor(t), 0L, src.Length - 2);
                    double f = t - k;
                    return src[k] * (1L - f) + src[k + 1] * f;
                }))());
            }
        });
    }
}

/// <summary>
/// Un triángulo del ala de volador (`criaturas.md` §17.13.1): tres
/// vértices (tramo, a lo largo, hacia atrás) en u, su tono (0 cobertera,
/// 1 secundaria, 2 primaria) y qué pluma es (para alternar el tono).
/// </summary>
public partial class WingTri
{
    public readonly DartList<(long, double, double)> V;
    public readonly long Shade;
    public readonly long Feather;

    public WingTri(DartList<(long, double, double)> v, long shade, long feather = 0)
    {
        this.V = v;
        this.Shade = shade;
        this.Feather = feather;
    }
}
