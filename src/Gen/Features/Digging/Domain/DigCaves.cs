// Traducido de features/digging/domain/dig_caves.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>
/// La red de cuevas de una región (`picar.md` §13 y §16): túneles de
/// esferas picadas que serpentean entre cavernas, con bocas en las
/// laderas, bifurcaciones, pozos que suben a la superficie y enlaces con
/// las redes vecinas.
/// </summary>
public partial class DigCave
{
    /// <summary>La región que la tiene (cara, a, b).</summary>
    public readonly (long, long, long) Region;
    /// <summary>Sus esferas, en orden (cada túnel sale de algo ya picado).</summary>
    public readonly DartList<DigOp> Ops;
    /// <summary>
    /// La primera boca (o la del pozo si no hay) y el centro de la caverna
    /// del medio.
    /// </summary>
    public readonly Vector3 Mouth;
    /// <summary>
    /// La primera boca (o la del pozo si no hay) y el centro de la caverna
    /// del medio.
    /// </summary>
    public readonly Vector3 Chamber;
    /// <summary>
    /// Las esferas que llegan a menos de [DigOps.bareMargin] del suelo
    /// natural: las de las bocas y los pozos, que quitan hierba, matas y
    /// piedras chicas y se ven de lejos. Las demás van enterradas.
    /// </summary>
    public readonly DartSet<DigOp> Open;
    /// <summary>Las bocas en las laderas (la primera esfera de cada una).</summary>
    public readonly DartList<Vector3> Entrances;
    /// <summary>Las cavernas: la del medio primero.</summary>
    public readonly DartList<DigOp> Halls;
    /// <summary>
    /// Las bifurcaciones: dónde nace la rama, hacia dónde sigue el túnel y
    /// hacia dónde va la rama (horizontales).
    /// </summary>
    public readonly DartList<(Vector3 At, Vector3 Branch, Vector3 Main)> Junctions;
    /// <summary>Los pozos: su boca en la superficie, su pie en la caverna y su radio.</summary>
    public readonly DartList<(Vector3 Foot, double Radius, Vector3 Top)> Shafts;
    /// <summary>Los puntos donde un túnel se junta con la red vecina.</summary>
    public readonly DartList<Vector3> Links;
    /// <summary>Dónde terminan las bajadas a las cuevas de ruido (`cuevas_v2.md` §4).</summary>
    public readonly DartList<Vector3> Descents;
    /// <summary>
    /// Las entradas de las cuevas de ruido de la región (`cuevas_v2.md`
    /// §13.7): el centro de cada una sobre el suelo natural. Reemplazan a
    /// las bocas grandes de v2.1 (un tubo barrido hasta una sala).
    /// </summary>
    public readonly DartList<Vector3> Openings;
    /// <summary>Los barrancos (`cuevas_v2.md` §4, v2.1).</summary>
    public readonly DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines;
    /// <summary>
    /// Trozo → índices (en [ops]) de las esferas que lo tocan, si ya se
    /// calculó fuera del hilo del juego ([DigOps.indexByChunk]).
    /// </summary>
    public readonly DartMap<long, DartList<long>> ByChunk;

    public DigCave((long, long, long) region, DartList<DigOp> ops, Vector3 mouth, Vector3 chamber, DartSet<DigOp> open = null, DartList<Vector3> entrances = null, DartList<DigOp> halls = null, DartList<(Vector3 At, Vector3 Branch, Vector3 Main)> junctions = null, DartList<(Vector3 Foot, double Radius, Vector3 Top)> shafts = null, DartList<Vector3> links = null, DartList<Vector3> descents = null, DartList<Vector3> openings = null, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> ravines = null, DartMap<long, DartList<long>> byChunk = null)
    {
        open ??= new DartSet<DigOp>();
        entrances ??= new DartList<Vector3>();
        halls ??= new DartList<DigOp>();
        junctions ??= new DartList<(Vector3 At, Vector3 Branch, Vector3 Main)>();
        shafts ??= new DartList<(Vector3 Foot, double Radius, Vector3 Top)>();
        links ??= new DartList<Vector3>();
        descents ??= new DartList<Vector3>();
        openings ??= new DartList<Vector3>();
        ravines ??= new DartList<(double Depth, Vector3 From, Vector3 To, double Width)>();
        this.Region = region;
        this.Ops = ops;
        this.Mouth = mouth;
        this.Chamber = chamber;
        this.Open = open;
        this.Entrances = entrances;
        this.Halls = halls;
        this.Junctions = junctions;
        this.Shafts = shafts;
        this.Links = links;
        this.Descents = descents;
        this.Openings = openings;
        this.Ravines = ravines;
        this.ByChunk = byChunk;
    }

    /// <summary>
    /// La misma red con su índice por trozo (lo arma el isolate, `picar.md`
    /// §16).
    /// </summary>
    public DigCave WithIndex(DartMap<long, DartList<long>> byChunk)
    {
        return new DigCave(Region, Ops, Mouth, Chamber, open: Open, entrances: Entrances, halls: Halls, junctions: Junctions, shafts: Shafts, links: Links, descents: Descents, openings: Openings, ravines: Ravines, byChunk: byChunk);
    }
}

/// <summary>
/// Las cuevas del planeta (`picar.md` §13): deterministas por semilla,
/// hechas de operaciones de pico ([DigOpKind.carve]) que ninguna máquina
/// guarda ni manda (todas las arman igual desde la semilla y el suelo
/// natural). Lo que se pica adentro es una operación como cualquiera.
/// Dart puro.
/// </summary>
public static partial class DigCaves
{
    /// <summary>Regiones por lado de cada cara del cubo (~400 u a radio 12 500).</summary>
    public const long Regions = 48;
    /// <summary>Pendiente mínima de la ladera de la boca (≈ 14°).</summary>
    public const double MinSlope = 0.25;
    /// <summary>
    /// Radio de las esferas del túnel (u): el viajero (0,5) y una montura
    /// de tierra (1,2) caben de pie.
    /// </summary>
    public const double MinRadius = 1.2;
    /// <summary>
    /// Radio de las esferas del túnel (u): el viajero (0,5) y una montura
    /// de tierra (1,2) caben de pie.
    /// </summary>
    public const double MaxRadius = 1.8;
    /// <summary>Largo del túnel principal (u) y de la rama.</summary>
    public const double MinLength = 40.0;
    /// <summary>Largo del túnel principal (u) y de la rama.</summary>
    public const double MaxLength = 90.0;
    /// <summary>
    /// Hondura del centro del túnel bajo el suelo natural (u), y el fondo
    /// nunca más hondo que el piso de las redes ([networkFloor]).
    /// </summary>
    public const double MinDepth = 3.5;
    /// <summary>
    /// Hondura del centro del túnel bajo el suelo natural (u), y el fondo
    /// nunca más hondo que el piso de las redes ([networkFloor]).
    /// </summary>
    public const double MaxDepth = 9.0;
    /// <summary>La sala del fondo: radio × este factor si no cabe la grande.</summary>
    public const double ChamberScale = 1.7;
    /// <summary>
    /// La caverna (`picar.md` §15.3): un elipsoide aplanado de hasta
    /// [hallWant] de ancho (radio, u), achicado de a [hallStep] hasta
    /// [chamberScale] × el túnel para que quepa entre la roca dura y un
    /// techo de 0,6 r bajo el suelo de encima. El dueño pidió cavernas
    /// (2026-12-12): más anchas que altas, sin bajar la roca dura.
    /// </summary>
    public const double HallWant = 6.0;
    /// <summary>
    /// La caverna (`picar.md` §15.3): un elipsoide aplanado de hasta
    /// [hallWant] de ancho (radio, u), achicado de a [hallStep] hasta
    /// [chamberScale] × el túnel para que quepa entre la roca dura y un
    /// techo de 0,6 r bajo el suelo de encima. El dueño pidió cavernas
    /// (2026-12-12): más anchas que altas, sin bajar la roca dura.
    /// </summary>
    public const double HallStep = 0.25;
    /// <summary>Medio alto de la caverna (u): 0,68 × el ancho entre estos dos.</summary>
    public const double HallRise = 4.0;
    /// <summary>Medio alto de la caverna (u): 0,68 × el ancho entre estos dos.</summary>
    public const double HallMinRise = 2.4;
    /// <summary>Sobre el nivel del mar: el fondo a más de esto (u).</summary>
    public const double SeaGap = 1.5;
    /// <summary>
    /// Regiones con red (las demás quedan sin red: mar, costa o nada). Desde
    /// v2.1 la red es lo menor: las bocas grandes y los barrancos ([bigOf])
    /// son la entrada de siempre.
    /// </summary>
    public const double NetworkChance = 0.5;
    /// <summary>
    /// Enlaces con la región vecina (por borde, en la misma cara): la
    /// probabilidad, la hondura del punto de encuentro bajo el suelo y el
    /// radio del túnel (igual de los dos lados, así se juntan).
    /// </summary>
    public const double LinkChance = 0.4;
    /// <summary>
    /// Enlaces con la región vecina (por borde, en la misma cara): la
    /// probabilidad, la hondura del punto de encuentro bajo el suelo y el
    /// radio del túnel (igual de los dos lados, así se juntan).
    /// </summary>
    public const double LinkDepth = 5.0;
    /// <summary>
    /// Enlaces con la región vecina (por borde, en la misma cara): la
    /// probabilidad, la hondura del punto de encuentro bajo el suelo y el
    /// radio del túnel (igual de los dos lados, así se juntan).
    /// </summary>
    public const double LinkRadius = 1.5;
    /// <summary>
    /// Probabilidad de un pozo que sube de una caverna a la superficie (por
    /// el que entra un rayo de luz). Si ninguna boca llegó, hay pozo igual.
    /// </summary>
    public const double ShaftChance = 0.7;
    /// <summary>Radio de un pozo (u).</summary>
    public const double ShaftMin = 1.0;
    /// <summary>Radio de un pozo (u).</summary>
    public const double ShaftMax = 1.3;
    /// <summary>
    /// Hasta este radio una esfera es de túnel o rampa (las salas, más
    /// grandes, quedan como están).
    /// </summary>
    public const double BridgeUpTo = 2.2;
    /// <summary>
    /// Cuánto suma la roca del puente (como las columnas): de sobra para
    /// tapar el hueco de una caverna de ruido.
    /// </summary>
    public const double BridgeAmount = 40.0;
    /// <summary>
    /// El puente en el medio de un tramo, por radio del túnel; en los
    /// extremos, + [bridgeFoot] (los estribos: se ve como un arco).
    /// </summary>
    public const double BridgeRadius = 1.1;
    /// <summary>
    /// El puente en el medio de un tramo, por radio del túnel; en los
    /// extremos, + [bridgeFoot] (los estribos: se ve como un arco).
    /// </summary>
    public const double BridgeFoot = 0.7;
    /// <summary>
    /// Barrancos: probabilidad por región, ancho de arriba, hondura y largo
    /// (u).
    /// </summary>
    public const double RavineChance = 0.6;
    /// <summary>
    /// Desde qué pendiente del suelo (alto por largo, medida a
    /// [ravineSlopeStep] u) un barranco se achica, y desde cuál no cava.
    /// </summary>
    public const double RavineSlopeFrom = 1.0;
    /// <summary>
    /// Desde qué pendiente del suelo (alto por largo, medida a
    /// [ravineSlopeStep] u) un barranco se achica, y desde cuál no cava.
    /// </summary>
    public const double RavineSlopeTo = 1.6;
    public const double RavineSlopeStep = 3.0;
    public const double RavineMinWidth = 8.0;
    public const double RavineMaxWidth = 16.0;
    public const double RavineMinDepth = 22.0;
    public const double RavineMaxDepth = 40.0;
    public const double RavineMinLength = 45.0;
    public const double RavineMaxLength = 90.0;
    /// <summary>
    /// La «fuerza» de una esfera de paso (bocas grandes, barrancos): no es
    /// una sala aunque pase de [CavernDecor.hallFrom] (sin poza ni
    /// cascada). La de las salas y los túneles de siempre es 0.
    /// </summary>
    public const double Passage = 1.0;
    /// <summary>
    /// Lo más lejos del centro de una entrada (u, en el plano) donde se
    /// busca el piso del hoyo, y cada cuánto.
    /// </summary>
    public const double RimSearch = 8.0;
    /// <summary>
    /// Lo más lejos del centro de una entrada (u, en el plano) donde se
    /// busca el piso del hoyo, y cada cuánto.
    /// </summary>
    public const double RimSearchStep = 2.0;
    /// <summary>Lo más hondo que se busca el piso del hoyo bajo el suelo.</summary>
    public const double RimDeepest = 45.0;
    /// <summary>
    /// Un hoyo menos hondo que esto (u) no lleva rampa: se sale de un
    /// salto o por su borde.
    /// </summary>
    public const double RimMinDepth = 1.0;
    /// <summary>
    /// Radio de la hélice de la rampa de una entrada: por fuera del disco
    /// donde el ruido abre el suelo ([CaveField.entranceRadius]), así sube
    /// por la roca y sale al pasto junto al hoyo.
    /// </summary>
    public const double RimHelix = 13.0;
    /// <summary>
    /// Rampas por entrada, como mucho, y cuánto (u) tienen que diferir los
    /// pisos para llevar cada uno la suya.
    /// </summary>
    public const long RimMost = 3;
    /// <summary>
    /// Rampas por entrada, como mucho, y cuánto (u) tienen que diferir los
    /// pisos para llevar cada uno la suya.
    /// </summary>
    public const double RimLevels = 2.0;
    /// <summary>Radio del túnel de la bajada (entra una montura).</summary>
    public const double DescentRadius = 1.5;
    /// <summary>
    /// La pendiente más fuerte (alto por largo) de lo que se arma para
    /// subir caminando: el tramo final de una bajada y la rampa de un pozo
    /// (≈ 22°; el viajero se traba desde ~35° de piso local).
    /// </summary>
    public const double RampGrade = 0.4;
    /// <summary>Paso entre esferas de una rampa, por radio (los túneles, 0,75).</summary>
    public const double RampStep = 0.4;
    /// <summary>Radio de las esferas de una rampa de salida (entra el viajero).</summary>
    public const double RampRadius = 1.2;
    /// <summary>Radio de la hélice con que una bajada da vueltas para llegar honda.</summary>
    public const double SpiralRadius = 3.5;
    /// <summary>Lo más lejos (en el plano) que se busca el hueco de la bajada (u).</summary>
    public const double DescentReach = 60.0;
    /// <summary>
    /// El piso de las redes de túneles (u bajo el suelo natural): la roca
    /// dura de antes de las cuevas v2. Con la roca dura a 80 u
    /// (`cuevas_v2.md` §2) las redes no cambian; solo la bajada pasa de acá.
    /// </summary>
    public const double NetworkFloor = 12.0;
    /// <summary>
    /// Lóbulos y cúpulas de la caverna: nunca más que esto (u), así no se
    /// confunden con una sala ([CavernDecor.hallFrom]).
    /// </summary>
    public const double HallLobeMax = 1.9;
    /// <summary>
    /// Columnas: a esta fracción del radio desde el eje, de sumas de este
    /// radio (u) y esta fuerza.
    /// </summary>
    public const double ColumnAcross = 0.8;
    /// <summary>
    /// Columnas: a esta fracción del radio desde el eje, de sumas de este
    /// radio (u) y esta fuerza.
    /// </summary>
    public const double ColumnRadius = 0.9;
    /// <summary>
    /// Columnas: a esta fracción del radio desde el eje, de sumas de este
    /// radio (u) y esta fuerza.
    /// </summary>
    public const double ColumnAmount = 10.0;

    /// <summary>La región (cara, a, b) de la dirección [d] (unitaria).</summary>
    public static (long, long, long) RegionOf(Vector3 d)
    {
        (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
        long cell(double t)
        {
            return D.Clamp(D.Floor((((t + 1L) / 2L) * Regions)), 0L, Regions - 1);
        }
        return (f.Face, cell(f.U), cell(f.V));
    }

    /// <summary>
    /// Las regiones cuyo centro está a menos de [range] u de [p] (y la de
    /// [p]), para armar las cuevas cercanas.
    /// </summary>
    public static DartSet<(long, long, long)> RegionsNear(Vector3 p, double range)
    {
        var d = p.Normalized();
        var @out = DartSet<(long, long, long)>.Of(new (long, long, long)[] { RegionOf(d) });
        // Muestras en un anillo: las regiones miden ~400 u, alcanza con 8.
        var up = d;
        Vector3 @ref = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var e = up.Cross(@ref);
        e.Normalize();
        var n = up.Cross(e);
        n.Normalize();
        for (long k = 0; k < 8; k++)
        {
            double a = (k * System.Math.PI) / 4L;
            var q = p + (((e * System.Math.Cos(a)) + (n * System.Math.Sin(a))) * range);
            @out.Add(RegionOf(q.Normalized()));
        }
        return @out;
    }

    /// <summary>
    /// La red de la región [region], o null si no tiene (`picar.md` §16).
    /// [ground] da el radio del suelo natural en una dirección (unitaria);
    /// [sea], el radio del nivel del mar.
    ///
    /// Una caverna en el medio (el punto más alto de 8, para que quepa);
    /// 1–2 túneles desde bocas en las laderas hasta ella; 2–3 túneles a
    /// cavernas más chicas, con ramas (algunas cierran un anillo con otra
    /// caverna); enlaces con las regiones vecinas por puntos que las dos
    /// calculan igual; y a veces un pozo vertical. Todo nace de algo ya
    /// picado: la red queda conectada.
    ///
    /// [field]: las cuevas de ruido (`cuevas_v2.md` §4): con ellas, una
    /// bajada desde la caverna del medio hasta el hueco más cercano.
    /// </summary>
    public static DigCave CaveOf(long seed, (long, long, long) region, System.Func<Vector3, double> ground, double sea, CaveField @field = null)
    {
        var net = NetworkOf(seed, region, ground, sea, @field: @field);
        (DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) big = BigOf(seed, region, ground, sea, @field: @field);
        if (big.Ops.IsEmpty)
        {
            return net;
        }
        Vector3 first = big.Openings.IsNotEmpty ? ((Vector3)(object)big.Openings.First) : (((double Depth, Vector3 From, Vector3 To, double Width))(object)big.Ravines.First).From;
        return new DigCave(region, D.Build(new DartList<DigOp>(), l1_ =>
        {
            l1_.AddAll(big.Bridges);
            if ((net is { } t2_ ? t2_.Ops : default(DartList<DigOp>)) is { } s3_) l1_.AddAll(s3_);
            l1_.AddAll(big.Ops);
        }), (net is { } t4_ ? t4_.Mouth : default(Vector3)) ?? first, (net is { } t5_ ? t5_.Chamber : default(Vector3)) ?? (big.Halls.IsNotEmpty ? ((DigOp)(object)big.Halls.First).Center : first), open: D.Build(new DartSet<DigOp>(), l6_ =>
        {
            if ((net is { } t7_ ? t7_.Open : default(DartSet<DigOp>)) is { } s8_) l6_.AddAll(s8_);
            l6_.AddAll(_openOf(big.Ops, ground));
            foreach (var o in big.Ops)
            {
                if (o.Kind == DigOpKind.Window)
                {
                    l6_.Add(o);
                }
            }
        }), entrances: (net is { } t9_ ? t9_.Entrances : default(DartList<Vector3>)) ?? new DartList<Vector3>(), halls: D.Build(new DartList<DigOp>(), l10_ =>
        {
            if ((net is { } t11_ ? t11_.Halls : default(DartList<DigOp>)) is { } s12_) l10_.AddAll(s12_);
            l10_.AddAll(big.Halls);
        }), junctions: (net is { } t13_ ? t13_.Junctions : default(DartList<(Vector3 At, Vector3 Branch, Vector3 Main)>)) ?? new DartList<(Vector3 At, Vector3 Branch, Vector3 Main)>(), shafts: (net is { } t14_ ? t14_.Shafts : default(DartList<(Vector3 Foot, double Radius, Vector3 Top)>)) ?? new DartList<(Vector3 Foot, double Radius, Vector3 Top)>(), links: (net is { } t15_ ? t15_.Links : default(DartList<Vector3>)) ?? new DartList<Vector3>(), descents: D.Build(new DartList<Vector3>(), l16_ =>
        {
            if ((net is { } t17_ ? t17_.Descents : default(DartList<Vector3>)) is { } s18_) l16_.AddAll(s18_);
            l16_.AddAll(big.Descents);
        }), openings: big.Openings, ravines: big.Ravines);
    }

    /// <summary>
    /// Las esferas que llegan a menos de [DigOps.bareMargin] del suelo
    /// natural (se ven de lejos, `DigCave.open`).
    /// </summary>
    public static DartSet<DigOp> _openOf(DartList<DigOp> ops, System.Func<Vector3, double> ground)
    {
        return D.Build(new DartSet<DigOp>(), l19_ =>
        {
            foreach (var o in ops)
            {
                if ((o.Kind == DigOpKind.Carve) && ground(o.Center.Normalized()) - o.Center.Length < o.Radius + DigOps.BareMargin)
                {
                    l19_.Add(o);
                }
            }
        });
    }

    /// <summary>
    /// La red de túneles de §16 de la región (sin las bocas grandes ni los
    /// barrancos de [bigOf]).
    /// </summary>
    public static DigCave NetworkOf(long seed, (long, long, long) region, System.Func<Vector3, double> ground, double sea, CaveField @field = null)
    {
        var (face, a, b) = region;
        var rnd = new Rand(seed, face, a, b);
        if (rnd.Next() > NetworkChance)
        {
            return null;
        }
        const double w = 0.041666666666666664;
        // El medio: el punto más alto de 8 cerca del centro de la región.
        Vector3 hubDir = default;
        double hubG = sea + 9.0;
        for (long k = 0; k < 8; k++)
        {
            double u = (-1L) + (a + 0.3 + 0.4 * rnd.Next()) * w;
            double v = (-1L) + (b + 0.3 + 0.4 * rnd.Next()) * w;
            var d = VoxelGrid.Direction(face, u, v);
            double g = ground(d);
            if (g <= hubG)
            {
                continue;
            }
            hubG = g;
            hubDir = d;
        }
        if (hubDir is null)
        {
            return null;
        }
        var net = new Net(rnd, ground, sea);
        double radius = MinRadius + (MaxRadius - MinRadius) * rnd.Next();
        double target = System.Math.Min(MinDepth + (MaxDepth - MinDepth) * rnd.Next(), _deepest(radius));
        var (e, n) = _axes(hubDir);
        Vector3 around(Vector3 from, double dist, double ang)
        {
            return ((from * ground(from)) + (((e * System.Math.Cos(ang)) + (n * System.Math.Sin(ang))) * dist)).Normalized();
        }
        var hubAt = hubDir * System.Math.Max(hubG - target, sea + SeaGap + radius);
        var hub = net.FitHall(hubAt, e, radius, HallWant);
        if (hub is null)
        {
            return null;
        }
        // Las bocas: la ladera más empinada de 10 puntos a 45–115 u del medio,
        // la segunda del otro lado. Cada túnel entra a la loma y gira hacia la
        // caverna.
        DartList<Vector3> entrances = new DartList<Vector3>();
        long mouths = (rnd.Next() < 0.55) ? 2L : 1L;
        double ang0 = rnd.Next() * 2L * System.Math.PI;
        bool reached = false;
        for (long k = 0; k < mouths; k++)
        {
            Vector3 mouthDir = default;
            Vector3 uphill = default;
            double best = -1.0;
            for (long j = 0; j < 10; j++)
            {
                double ang = ang0 + k * System.Math.PI + (rnd.Next() - 0.5) * 1.6;
                var d = around(hubDir, 45L + 70L * rnd.Next(), ang);
                double g = ground(d);
                // La primera esfera, medio enterrada, sobre el mar.
                if (g < sea + SeaGap + 1.35 * radius || g < sea + 3L)
                {
                    continue;
                }
                var (de, dn) = _axes(d);
                const double s = 1.5;
                double gx = (ground(_move(d, g, de, s)) - ground(_move(d, g, de, -s))) / (2L * s);
                double gz = (ground(_move(d, g, dn, s)) - ground(_move(d, g, dn, -s))) / (2L * s);
                double slope = System.Math.Sqrt(gx * gx + gz * gz);
                if (slope <= best)
                {
                    continue;
                }
                best = slope;
                mouthDir = d;
                var up = (de * gx) + (dn * gz);
                // En lo llano, derecho hacia la caverna.
                uphill = (slope > 1e-6) ? (D.Also(up, o20_ => { o20_.Normalize(); })) : (D.Also(net.Flat(hubAt - d, d), o21_ => { o21_.Normalize(); }));
            }
            if ((mouthDir is null) || (uphill is null))
            {
                continue;
            }
            var start = mouthDir * (ground(mouthDir) - radius * 0.35);
            long from = net.Ops.Length;
            (Vector3, Vector3)? end = net.Guide(start, uphill, radius, net.Door(hub, radius), mouth: true);
            if (end is null)
            {
                // Dio con agua antes de llegar: sería una cueva suelta. Se borra.
                net.Ops.RemoveRange(from, net.Ops.Length);
            }
            else
            {
                entrances.Add(start);
                reached = true;
            }
            // La caverna, después del primer túnel que llega (su entrada).
            if ((end is not null) && net.Halls.IsEmpty)
            {
                net.AddHall(hub, end.Value.Item2);
            }
        }
        if (net.Halls.IsEmpty)
        {
            net.AddHall(hub, e);
        }
        // Túneles a cavernas más chicas.
        DartList<(DigOp, long, long)> sides = new DartList<(DigOp, long, long)>();
        long count = 2 + ((rnd.Next() < 0.5) ? 1L : 0L);
        double turn = rnd.Next() * 2L * System.Math.PI;
        for (long k = 0; k < count; k++)
        {
            double ang = turn + (((k + 0.25 * rnd.Next()) * 2L * System.Math.PI) / count);
            var d = around(hub.Center.Normalized(), 45L + 45L * rnd.Next(), ang);
            double g = ground(d);
            if (g < sea + 8L)
            {
                continue;
            }
            double r = radius * (0.85 + 0.15 * rnd.Next());
            double depth = D.Clamp((double)(target + (rnd.Next() - 0.5) * 3L), MinDepth, _deepest(r));
            var at = d * System.Math.Max(g - depth, sea + SeaGap + r);
            var heading = net.Flat(at - hub.Center, d);
            heading.Normalize();
            var room = net.FitHall(at, heading, r, 3.5 + 2L * rnd.Next());
            var from = net.Inside(hub, heading, r);
            long first = net.Ops.Length;
            (Vector3, Vector3)? end = net.Guide(from, heading, r, (room is null) ? at : net.Door(room, r));
            if (end is null)
            {
                continue;
            }
            long last = net.Ops.Length;
            if (room is not null)
            {
                net.AddHall(room, end.Value.Item2);
                sides.Add((room, first, last));
            }
            else
            {
                sides.Add((DigOp.Carve(at, radius: r), first, last));
            }
        }
        // Ramas desde la mitad de esos túneles: un callejón (a veces con una
        // sala chica) o un anillo hasta la caverna de al lado.
        DartList<(Vector3 At, Vector3 Branch, Vector3 Main)> junctions = new DartList<(Vector3 At, Vector3 Branch, Vector3 Main)>();
        for (long k = 0; k < sides.Length; k++)
        {
            var (_, first, last) = sides[k];
            if (last - first < 16 || rnd.Next() >= 0.65)
            {
                continue;
            }
            long mid = first + (D.DivInt((last - first), 2));
            var at = net.Ops[mid].Center;
            var up = at.Normalized();
            var main = net.Flat(net.Ops[mid + 1].Center - net.Ops[mid - 1].Center, up);
            main.Normalize();
            var side = up.Cross(main);
            side.Normalize();
            var dir = (main + (side * ((rnd.Next() < 0.5) ? 1.3 : -1.3)));
            dir.Normalize();
            double r = net.Ops[mid].Radius * 0.85;
            DigOp other = (sides.Length > 1) ? (DigOp)(sides[D.Mod((k + 1), sides.Length)].Item1) : (DigOp)(null);
            bool ring = (other is not null) && rnd.Next() < 0.4;
            Vector3 goal = default;
            DigOp room = default;
            if (ring)
            {
                goal = CavernDecor.IsHall(other) ? net.Door(other, r) : other.Center;
            }
            else
            {
                var d = (at + (dir * (25L + 25L * rnd.Next()))).Normalized();
                double g = ground(d);
                if (g < sea + 8L)
                {
                    continue;
                }
                double depth = ground(up) - at.Length;
                goal = d * System.Math.Max(g - depth, sea + SeaGap + r);
                if (rnd.Next() < 0.35)
                {
                    room = net.FitHall(goal, dir, r, 3.0);
                    if (room is not null)
                    {
                        goal = net.Door(room, r);
                    }
                }
            }
            (Vector3, Vector3)? end = net.Guide(at, dir, r, goal);
            if (end is null)
            {
                continue;
            }
            junctions.Add((At: at.Clone(), Branch: dir, Main: main));
            if (room is not null)
            {
                net.AddHall(room, end.Value.Item2);
            }
        }
        // Enlaces con las redes vecinas: un punto en el borde común que las
        // dos regiones calculan igual (solo dentro de la cara).
        DartList<Vector3> links = new DartList<Vector3>();
        foreach (var it22_ in DartList<(long, long)>.Unmodifiable(new (long, long)[] { (1L, 0L), (-1L, 0L), (0L, 1L), (0L, -1L) }))
        {
            long da = it22_.Item1;
            long db = it22_.Item2;
            var link = LinkPoint(seed, face, a, b, da, db, ground, sea);
            if (link is null)
            {
                continue;
            }
            var heading = net.Flat(link - hub.Center, link.Normalized());
            heading.Normalize();
            (Vector3, Vector3)? end = net.Guide(net.Inside(hub, heading, LinkRadius), heading, LinkRadius, link, exact: true);
            if (end is not null)
            {
                links.Add(link);
            }
        }
        // Un pozo vertical desde el techo de una caverna hasta el pasto.
        DartList<(Vector3 Foot, double Radius, Vector3 Top)> shafts = new DartList<(Vector3 Foot, double Radius, Vector3 Top)>();
        if (rnd.Next() < ShaftChance || (!reached))
        {
            var halls = net.Halls;
            var h = halls[D.Mod(D.Floor((rnd.Next() * halls.Length)), halls.Length)];
            (Vector3 Foot, double Radius, Vector3 Top)? s = net.Shaft(h, rnd.Next() * 2L * System.Math.PI, ShaftMin + (ShaftMax - ShaftMin) * rnd.Next());
            if (s is not null)
            {
                shafts.Add(s.Value);
                // Sin boca caminable, el pozo es la única salida: lleva una rampa
                // en hélice por su pared (sin números al azar: lo demás no cambia).
                if (!reached)
                {
                    net.ShaftRamp(s.Value);
                }
            }
        }
        // La bajada a las cuevas de ruido (`cuevas_v2.md` §4): de la caverna
        // del medio al hueco más cercano que se alcance con la pendiente del
        // gusano. Al final, para no cambiar lo de antes.
        DartList<Vector3> descents = new DartList<Vector3>();
        if (@field is not null)
        {
            var goal = DescentGoal(@field, hub, ground, sea, e, n);
            if (goal is not null)
            {
                var heading = net.Flat(goal - hub.Center, goal.Normalized());
                heading.Normalize();
                long from = net.Ops.Length;
                (Vector3, Vector3)? end = net.Guide(net.Inside(hub, heading, DescentRadius), heading, DescentRadius, goal, exact: true, deep: CaveField.BottomFull, ramp: RampGrade);
                if (end is null)
                {
                    net.Ops.RemoveRange(from, net.Ops.Length);
                }
                else
                {
                    descents.Add(goal);
                }
            }
        }
        // Puentes de roca donde el piso de un túnel cruza una caverna de
        // ruido: van antes que todo, así lo cavado de la red los atraviesa.
        var ops = D.Build(new DartList<DigOp>(), l23_ =>
        {
            if (@field is not null)
            {
                l23_.AddAll(BridgesOf(net.Ops, @field, ground));
            }
            l23_.AddAll(net.Ops);
        });
        var open = _openOf(ops, ground);
        if (entrances.IsEmpty && shafts.IsEmpty)
        {
            return null;
        }
        return new DigCave(region, ops, entrances.IsNotEmpty ? ((Vector3)(object)entrances.First) : (((Vector3 Foot, double Radius, Vector3 Top))(object)shafts.First).Top, hub.Center, open: open, entrances: entrances, halls: net.Halls, junctions: junctions, shafts: shafts, links: links, descents: descents);
    }

    /// <summary>
    /// La roca bajo el piso de cada esfera de túnel de [ops] que pisa el
    /// hueco de una caverna de ruido (2026-12-16: las bajadas y rampas
    /// cruzaban cavernas que se comían el piso; subiendo se caía 5–50 u y
    /// no se salía caminando). Esferas de piedra ([DigOpKind.add]) bajo el
    /// piso, más gruesas en los extremos de cada tramo (los estribos de un
    /// arco natural, no una losa); van antes que [ops], que las cortan
    /// donde pasa el túnel. Dart puro y determinista: sale de [ops]. Con
    /// [isAir], el hueco es otro (el de un barranco, en las rampas de las
    /// entradas).
    /// </summary>
    public static DartList<DigOp> BridgesOf(DartList<DigOp> ops, CaveField @field, System.Func<Vector3, double> ground, System.Func<Vector3, double, bool> isAir = null)
    {
        System.Func<Vector3, double, bool> air = isAir ?? (System.Func<Vector3, double, bool>)((Vector3 q, double g) => DigOps.DensityWith(g, q.X, q.Y, q.Z, new DartList<DigOp>(), caves: @field) < 0L);
        DartList<DigOp> @out = new DartList<DigOp>();
        DartList<DigOp> run = new DartList<DigOp>();
        void flush()
        {
            long n = run.Length;
            for (long i = 0; i < n; i++)
            {
                var o = run[i];
                var up = o.Center.Normalized();
                // 0 en el medio del tramo, 1 en los extremos.
                double e = (n == 1) ? 1.0 : System.Math.Abs((((2L * (i + 0.5)) / n) - 1L));
                double r = o.Radius * (BridgeRadius + BridgeFoot * e * e);
                var c = o.Center - (up * (o.Rise + r * 0.45));
                @out.Add(new DigOp(DigOpKind.Add, c.X, c.Y, c.Z, System.Math.Min(r, 7.5), BridgeAmount, material: DigMaterial.Stone));
            }
            run.Clear();
        }
        foreach (var o in ops)
        {
            if ((o.Kind != DigOpKind.Carve) || o.Radius > BridgeUpTo)
            {
                continue;
            }
            var up = o.Center.Normalized();
            double g = ground(up);
            var (e1, e2) = CavernDecor.Axes(up);
            var foot = o.Center - (up * o.Rise);
            // Hueco bajo el piso (a tres honduras) o a los costados de abajo.
            bool hollow = false;
            foreach (var q in DartList<Vector3>.Of(new Vector3[]
            {
                foot - (up * 0.2),
                foot - (up * 0.6),
                foot - (up * 1.2),
                foot + (e1 * (o.Radius * 0.6)) + (up * (o.Rise * 0.15)),
                foot - (e1 * (o.Radius * 0.6)) + (up * (o.Rise * 0.15)),
                foot + (e2 * (o.Radius * 0.6)) + (up * (o.Rise * 0.15)),
                foot - (e2 * (o.Radius * 0.6)) + (up * (o.Rise * 0.15)),
            }))
            {
                if (air(q, g))
                {
                    hollow = true;
                    break;
                }
            }
            if (hollow)
            {
                run.Add(o);
            }
            else if (run.IsNotEmpty)
            {
                flush();
            }
        }
        if (run.IsNotEmpty)
        {
            flush();
        }
        return @out;
    }

    /// <summary>
    /// Las entradas y los barrancos de la región: de otra serie de números
    /// al azar que la red de §16 (que así no cambia).
    /// </summary>
    public static (DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) BigOf(long seed, (long, long, long) region, System.Func<Vector3, double> ground, double sea, CaveField @field = null)
    {
        var (face, a, b) = region;
        var rnd = new Rand(seed ^ 0x2C1B3C6D, face, a, b);
        var net = new Net(rnd, ground, sea);
        net.Mark = Passage;
        DartList<Vector3> openings = new DartList<Vector3>();
        DartList<DigOp> windows = new DartList<DigOp>();
        // Las rampas de las entradas, aparte (sin números al azar: lo demás
        // no cambia) y con sus puentes delante de todo (§4.1).
        var rims = new Net(rnd, ground, sea);
        rims.Mark = Passage;
        DartList<Vector3> rimFloors = new DartList<Vector3>();
        DartList<(double Depth, Vector3 From, Vector3 To, double Width)> ravines = new DartList<(double Depth, Vector3 From, Vector3 To, double Width)>();
        DartList<Vector3> descents = new DartList<Vector3>();
        // El barranco primero (la misma serie de números que antes).
        if (rnd.Next() < RavineChance)
        {
            (double Depth, Vector3 From, Vector3 To, double Width)? rv = _ravine(net, face, a, b, rnd, ground, sea);
            if (rv is not null)
            {
                ravines.Add(rv.Value);
            }
        }
        // Las entradas (`cuevas_v2.md` §13.7): las de [CaveField] cuyo centro
        // cae en la región; cada una, una operación que marca sus trozos.
        if (@field is not null)
        {
            const double w = 0.041666666666666664;
            const long n = 8;
            var seen = new DartSet<Vector3>();
            for (long i = 0; i <= n; i++)
            {
                for (long j = 0; j <= n; j++)
                {
                    var d = VoxelGrid.Direction(face, (-1L) + (a + ((double)i / n)) * w, (-1L) + (b + ((double)j / n)) * w);
                    var p = d * sea;
                    seen.AddAll(@field.EntrancesNear(p.X, p.Y, p.Z, CaveField.EntranceCell * 0.75));
                }
            }
            var sorted = seen.ToList();
            sorted.Sort((Vector3 x, Vector3 y) => (x.X != y.X) ? D.Compare(x.X, y.X) : D.Compare(x.Y, y.Y));
            foreach (var s in sorted)
            {
                var d = s.Normalized();
                if (!D.Eq(RegionOf(d), region))
                {
                    continue;
                }
                double g = ground(d);
                // Ni en la costa ni en lo bajo (`CaveField.entranceGround`).
                if (g < sea + CaveField.EntranceGround)
                {
                    continue;
                }
                var c = d * g;
                openings.Add(c);
                windows.Add(DigOp.Window(c, @field.MouthRadius + 1L));
                // En v3 la bajada es parte de la red (`cuevas_v3.md` §5.2).
                if (@field.V3 is null)
                {
                    rimFloors.AddAll(_rimRamps(rims, c, @field));
                }
            }
        }
        return D.Let<(DartList<DigOp>, DartList<DigOp>, DartList<DigOp>, DartList<Vector3>, DartList<Vector3>, DartList<(double Depth, Vector3 From, Vector3 To, double Width)>, DartList<Vector3>), (DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors)>((D.Build(new DartList<DigOp>(), l24_ =>
        {
            l24_.AddAll(net.Ops);
            if ((@field is not null) && net.Ops.IsNotEmpty)
            {
                l24_.AddAll(BridgesOf(rims.Ops, @field, ground, isAir: (Vector3 q, double g) => DigOps.DensityWith(g, q.X, q.Y, q.Z, net.Ops, caves: @field) < 0L && DigOps.DensityWith(g, q.X, q.Y, q.Z, new DartList<DigOp>(), caves: @field) >= 0L));
            }
            l24_.AddAll(rims.Ops);
            l24_.AddAll(windows);
        }), (@field is null) ? new DartList<DigOp>() : BridgesOf(rims.Ops, @field, ground), net.Halls, openings, rimFloors, ravines, descents), static r_ => (Bridges: r_.Item2, Descents: r_.Item7, Halls: r_.Item3, Openings: r_.Item4, Ops: r_.Item1, Ravines: r_.Item6, RimFloors: r_.Item5));
    }

    /// <summary>
    /// La rampa caminable de la entrada de ruido en [c] (`cuevas_v2.md`
    /// §4.1, §13.7; 2026-12-16: el hoyo tenía la forma que diera el ruido,
    /// a menudo un pozo, y quien caía no salía caminando). En cada columna
    /// abierta al cielo, el primer piso bajo el aire (donde cae quien cae);
    /// del más hondo, una rampa que va a nivel hasta [rimHelix] y sube en
    /// hélice a [rampGrade] hasta el pasto. Devuelve el centro de la primera
    /// esfera de cada una (vacío si la entrada no abre el suelo).
    /// </summary>
    public static DartList<Vector3> _rimRamps(Net rn, Vector3 c, CaveField @field)
    {
        var up = c.Normalized();
        var (e1, e2) = CavernDecor.Axes(up);
        double g0 = rn.Ground(up);
        // El primer piso bajo el aire de cada columna abierta al cielo.
        DartList<(Vector3, double, double)> found = new DartList<(Vector3, double, double)>();
        long n = D.ToInt((double)RimSearch / RimSearchStep);
        for (long i = -n; i <= n; i++)
        {
            for (long j = -n; j <= n; j++)
            {
                double dx = i * RimSearchStep;
                double dy = j * RimSearchStep;
                if (dx * dx + dy * dy > RimSearch * RimSearch)
                {
                    continue;
                }
                var d = ((up * g0) + (e1 * dx) + (e2 * dy)).Normalized();
                double g = rn.Ground(d);
                double dens(double len)
                {
                    return DigOps.DensityWith(g, d.X * len, d.Y * len, d.Z * len, new DartList<DigOp>(), caves: @field);
                }
                if (dens(g - 0.5) >= 0L)
                {
                    continue;
                }
                for (double len = g - 1L; len > g - RimDeepest; len -= 0.5)
                {
                    if (dens(len) > 0L)
                    {
                        if (g - len > RimMinDepth)
                        {
                            found.Add((d, len + 0.25, g - len));
                        }
                        break;
                    }
                }
            }
        }
        // Una rampa por piso: del más hondo, y otra para cada piso que quede
        // a más de [rimLevels] de los que ya tienen (hasta [rimMost]).
        found.Sort(((Vector3, double, double) x, (Vector3, double, double) y) => D.Compare(y.Item3, x.Item3));
        DartList<Vector3> floors = new DartList<Vector3>();
        DartList<double> levels = new DartList<double>();
        foreach (var it25_ in found)
        {
            var d = it25_.Item1;
            double floor = it25_.Item2;
            if (floors.Length >= RimMost)
            {
                break;
            }
            if (levels.Any((double l) => System.Math.Abs((l - floor)) < RimLevels))
            {
                continue;
            }
            levels.Add(floor);
            floors.Add(_rimRamp(rn, c, d, floor));
        }
        return floors;
    }

    /// <summary>
    /// La rampa desde el piso a [bestFloor] (un radio) en la dirección
    /// [bestDir], de la entrada en [c]. Devuelve el centro de su primera
    /// esfera.
    /// </summary>
    public static Vector3 _rimRamp(Net rn, Vector3 c, Vector3 bestDir, double bestFloor)
    {
        var up = c.Normalized();
        var (e1, e2) = CavernDecor.Axes(up);
        double g0 = rn.Ground(up);
        const double rr = 1.2;
        const double rise = 1.02;
        const double arc = 0.48;
        var f = bestDir * (bestFloor + rise);
        rn.Ops.Add(rn.Sphere(f, rr));
        // A nivel, del piso al radio de la hélice.
        var fl = rn.Flat(f - (up * g0), up);
        double ang0 = (fl.Length < 1e-6) ? 0.0 : System.Math.Atan2(fl.Dot(e2), fl.Dot(e1));
        Vector3 at(double ang2, double rho, double floor2)
        {
            return ((up * floor2) + (((e1 * System.Math.Cos(ang2)) + (e2 * System.Math.Sin(ang2))) * rho)).Normalized();
        }
        for (double rho = fl.Length + arc; rho < RimHelix; rho += arc)
        {
            rn.Ops.Add(rn.Sphere(at(ang0, rho, bestFloor) * (bestFloor + rise), rr));
        }
        // La hélice hasta el pasto.
        double floor = bestFloor;
        double ang = ang0;
        for (long k = 0; k < 3000; k++)
        {
            var d = at(ang, RimHelix, floor);
            rn.Ops.Add(rn.Sphere(d * (floor + rise), rr));
            if (floor >= rn.Ground(d) - 0.2)
            {
                break;
            }
            floor += RampGrade * arc;
            ang += arc / RimHelix;
        }
        return f;
    }

    /// <summary>
    /// Un barranco en la región: una grieta de [ravineMinWidth]–
    /// [ravineMaxWidth] u de ancho arriba que se angosta hacia el fondo, de
    /// [ravineMinDepth]–[ravineMaxDepth] u de hondo al medio (menos en las
    /// puntas), que serpentea suave. Esferas de paso apiladas por estación
    /// (cada 0,6 del ancho), de arriba (medio afuera del suelo) al fondo;
    /// cada capa corrida un poco a los costados: la pared queda áspera.
    /// </summary>
    public static (double Depth, Vector3 From, Vector3 To, double Width)? _ravine(Net net, long face, long a, long b, Rand rnd, System.Func<Vector3, double> ground, double sea)
    {
        const double w = 0.041666666666666664;
        // El punto más alto de 6 del medio de la región.
        Vector3 mid = default;
        double best = sea + 16.0;
        for (long k = 0; k < 6; k++)
        {
            double u = (-1L) + (a + 0.25 + 0.5 * rnd.Next()) * w;
            double v = (-1L) + (b + 0.25 + 0.5 * rnd.Next()) * w;
            var d = VoxelGrid.Direction(face, u, v);
            double g = ground(d);
            if (g <= best)
            {
                continue;
            }
            best = g;
            mid = d;
        }
        if (mid is null)
        {
            return null;
        }
        double width = RavineMinWidth + (RavineMaxWidth - RavineMinWidth) * rnd.Next();
        double deep = RavineMinDepth + (RavineMaxDepth - RavineMinDepth) * rnd.Next();
        double length = RavineMinLength + (RavineMaxLength - RavineMinLength) * rnd.Next();
        var (e, n) = _axes(mid);
        double ang = rnd.Next() * 2L * System.Math.PI;
        var h = (e * System.Math.Cos(ang)) + (n * System.Math.Sin(ang));
        double bend = (rnd.Next() - 0.5) * 0.02;
        double phase = rnd.Next() * 6.28;
        // Del medio hacia atrás, para empezar en una punta.
        var p = (mid * best) - (h * (length / 2L));
        double top = width / 2L;
        // Estaciones juntas (a lo sumo 0,5 × el radio de arriba): con 0,6 los
        // casquetes de las esferas partían el barranco en cajones.
        double step = D.Clamp((double)(0.5 * top), 1.2, 2.5);
        var start = p.Clone();
        var last = p.Clone();
        double deepest = 0.0;
        long before = net.Ops.Length;
        // Una repisa de un lado, a 35–55 % de la hondura (§4).
        double ledgeAt = 0.35 + 0.2 * rnd.Next();
        double ledgeSide = (rnd.Next() < 0.5) ? -1.0 : 1.0;
        for (double t = 0.0; t <= length; t += step)
        {
            var up = p.Normalized();
            var o26_ = net.Flat(h, up);
            o26_.Normalize();
            h = o26_;
            var side = up.Cross(h);
            side.Normalize();
            double g = ground(up);
            // Más angosto y menos hondo en las puntas; el ancho varía suave a lo
            // largo (ruido de senos, sin saltos de estación a estación).
            double tau = D.Pow(System.Math.Sin((System.Math.PI * t) / length), 0.6);
            double vary = 0.85 + 0.12 * System.Math.Sin(0.09 * t + phase) + 0.08 * System.Math.Sin(0.23 * t + 2L * phase);
            // En una pared el suelo sube varias u de una estación a la otra: las
            // esferas no se tocaban y quedaba una raja rota en huecos sueltos
            // (`cuevas_v2.md` §13.11). El barranco se cierra antes de llegar.
            double steep = 0.0;
            foreach (var d in DartList<Vector3>.Of(new Vector3[] { h, -h, side, -side }))
            {
                var q = ((up * g) + (d * RavineSlopeStep)).Normalized();
                steep = System.Math.Max(steep, System.Math.Abs((ground(q) - g)) / RavineSlopeStep);
            }
            double fit = 1L - D.Clamp((double)((steep - RavineSlopeFrom) / (RavineSlopeTo - RavineSlopeFrom)), 0.0, 1.0);
            double rTop = top * (0.5 + 0.5 * tau) * vary * (0.5 + 0.5 * fit);
            double most = fit * System.Math.Min(System.Math.Max(3.0, deep * D.Pow(tau, 0.8)), System.Math.Min(g - sea - SeaGap - 2L, CaveField.BottomFull - 4L));
            if (g > sea + 6L && most > 2L)
            {
                deepest = System.Math.Max(deepest, most);
                last = up * g;
                double z = 0.0;
                while (z <= most)
                {
                    double q = D.Clamp((double)(z / most), 0.0, 1.0);
                    // Ancho arriba, angosto abajo.
                    double r = System.Math.Max(0.9, rTop * (1L - 0.65 * D.Pow(q, 1.2)));
                    // Salientes: la pared se corre de a poco con la hondura y a lo
                    // largo; bajo la repisa, el fondo se corre al otro lado.
                    double wob = 0.2 * rTop * System.Math.Sin(0.45 * z + 0.21 * t + phase) + 0.12 * rTop * System.Math.Sin(1.3 * z + 0.5 * t);
                    if (q > ledgeAt)
                    {
                        wob -= ledgeSide * 0.45 * rTop * D.Clamp((double)((q - ledgeAt) / 0.08), 0.0, 1.0);
                    }
                    var c = (up * (g + 0.1 * rTop - z)) + (side * wob);
                    net.Ops.Add(net.Sphere(c, r));
                    z += 0.85 * r;
                }
            }
            // Gira suave y avanza.
            double turn = bend * step + 0.04 * System.Math.Sin(t * 0.05 + phase);
            var o27_ = ((h * System.Math.Cos(turn)) + (side * System.Math.Sin(turn)));
            o27_.Normalize();
            h = o27_;
            p = ((up * g) + (h * step)).Normalized() * g;
        }
        if (deepest < 10L)
        {
            // Una zanja, no un barranco: tampoco quedan sus huecos (sin barranco
            // ni boca, [caveOf] no tenía de dónde sacar su entrada).
            net.Ops.RemoveRange(before, net.Ops.Length);
            return null;
        }
        return (Depth: deepest, From: start.Normalized() * ground(start.Normalized()), To: last, Width: width);
    }

    /// <summary>
    /// Dónde termina la bajada desde [hub]: el hueco de las cuevas de ruido
    /// más cercano (en el plano) que el gusano alcanza con su pendiente
    /// (baja como mucho 0,35 u por u). null si no hay ninguno.
    /// </summary>
    public static Vector3 DescentGoal(CaveField @field, DigOp hub, System.Func<Vector3, double> ground, double sea, Vector3 e, Vector3 n)
    {
        var up = hub.Center.Normalized();
        double hubDepth = ground(up) - hub.Center.Length;
        for (double dist = 24.0; dist <= DescentReach; dist += 6L)
        {
            Vector3 best = default;
            double bestAir = 1.2;
            for (long k = 0; k < 16; k++)
            {
                double ang = (k * System.Math.PI) / 8L;
                var dir = (hub.Center + (((e * System.Math.Cos(ang)) + (n * System.Math.Sin(ang))) * dist)).Normalized();
                double g = ground(dir);
                double most = System.Math.Min(hubDepth + dist * 0.35, CaveField.BottomFull);
                for (double depth = CaveField.TopFull; depth <= most; depth += 2L)
                {
                    var p = dir * (g - depth);
                    if (p.Length < sea + SeaGap + DescentRadius + 0.5)
                    {
                        break;
                    }
                    double a = @field.Air(p.X, p.Y, p.Z, g);
                    if (a > bestAir)
                    {
                        bestAir = a;
                        best = p;
                    }
                }
            }
            if (best is not null)
            {
                return _toFloor(@field, best, ground, sea);
            }
        }
        return null;
    }

    /// <summary>
    /// [p] (en el aire de una cueva de ruido) bajado hasta su piso, con el
    /// centro de la bajada a un radio sobre él (2026-12-16: la bajada
    /// terminaba donde había más hueco, a veces en el techo o a media pared
    /// de una caverna, 5–37 u sobre su piso: se caía y no se volvía a
    /// subir). Si el piso queda a más de 30 u, [p] tal cual.
    /// </summary>
    public static Vector3 _toFloor(CaveField @field, Vector3 p, System.Func<Vector3, double> ground, double sea)
    {
        var d = p.Normalized();
        double g = ground(d);
        for (double len = p.Length; len > p.Length - 30L; len -= 0.25)
        {
            if (len < sea + SeaGap + DescentRadius)
            {
                break;
            }
            var q = d * len;
            if (@field.Air(q.X, q.Y, q.Z, g) <= 0L)
            {
                return d * (len + DescentRadius * 0.9);
            }
        }
        return p;
    }

    /// <summary>
    /// El punto donde la red de ([face], [a], [b]) se junta con la de al lado
    /// ([da], [db]), o null si ese borde no tiene enlace. Las dos regiones
    /// lo calculan igual: sale de la semilla y del borde.
    /// </summary>
    public static Vector3 LinkPoint(long seed, long face, long a, long b, long da, long db, System.Func<Vector3, double> ground, double sea)
    {
        long na = a + da;
        long nb = b + db;
        if (na < 0 || nb < 0 || na >= Regions || nb >= Regions)
        {
            return null;
        }
        // El borde, con un número que no depende de qué lado lo mira.
        long ea = (da == 0) ? 2 * a : a + na + 1;
        long eb = (db == 0) ? 2 * b : b + nb + 1;
        var rnd = new Rand(seed ^ 0x2B5A1E37, face, ea, eb);
        if (rnd.Next() >= LinkChance)
        {
            return null;
        }
        const double w = 0.041666666666666664;
        double t = 0.25 + 0.5 * rnd.Next();
        double u = (da == 0) ? (-1L) + (a + t) * w : (-1L) + System.Math.Max(a, na) * w;
        double v = (db == 0) ? (-1L) + (b + t) * w : (-1L) + System.Math.Max(b, nb) * w;
        var d = VoxelGrid.Direction(face, u, v);
        double g = ground(d);
        double at = g - LinkDepth;
        if (at - LinkRadius < sea + SeaGap || g < sea + 3L)
        {
            return null;
        }
        return d * at;
    }

    /// <summary>Las redes de las regiones a menos de [range] u de [p].</summary>
    public static DartList<DigCave> Near(long seed, Vector3 p, double range, System.Func<Vector3, double> ground, double sea)
    {
        return D.Build(new DartList<DigCave>(), l28_ =>
        {
            foreach ((long, long, long) r in RegionsNear(p, range))
            {
                if (CaveOf(seed, r, ground, sea) is { } t29_) l28_.Add(t29_);
            }
        });
    }

    /// <summary>
    /// El centro más hondo para una esfera de radio [r]: su fondo, sobre la
    /// roca dura.
    /// </summary>
    public static double _deepest(double r)
    {
        return NetworkFloor - 0.3 - r;
    }

    /// <summary>Lo mismo, con la roca dura de hoy (`cuevas_v2.md` §2).</summary>
    public static double _hardest(double r)
    {
        return CaveField.BottomFull - r;
    }

    /// <summary>
    /// El suelo natural más alto sobre la esfera en [c] de radio [r] (el
    /// del centro y el de 4 puntos a 0,7 R a los costados): donde el fondo
    /// queda más hondo respecto de su columna.
    /// </summary>
    public static double _highGround(Vector3 c, Vector3 heading, double r, System.Func<Vector3, double> ground)
    {
        var up = c.Normalized();
        var side = up.Cross(heading);
        side.Normalize();
        double high = ground(up);
        foreach (var o in DartList<Vector3>.Of(new Vector3[] { heading, -heading, side, -side }))
        {
            high = System.Math.Max(high, ground((c + (o * (0.7 * r))).Normalized()));
        }
        return high;
    }

    /// <summary>El suelo natural más bajo a [far] u de [c], hacia 8 lados.</summary>
    public static double _lowGround(Vector3 c, Vector3 heading, double far, System.Func<Vector3, double> ground)
    {
        var up = c.Normalized();
        var side = up.Cross(heading);
        side.Normalize();
        double low = DartDouble.Infinity;
        for (long k = 0; k < 8; k++)
        {
            double a = (k * System.Math.PI) / 4L;
            var o = (heading * System.Math.Cos(a)) + (side * System.Math.Sin(a));
            low = System.Math.Min(low, ground((c + (o * far)).Normalized()));
        }
        return low;
    }

    /// <summary>
    /// Medio alto de una caverna de [a] de ancho (`picar.md` §15.3): más
    /// ancha que alta, 0,68 × [a], entre [hallMinRise] y [hallRise] (y
    /// nunca más que [a]).
    /// </summary>
    public static double RiseFor(double a)
    {
        return System.Math.Min(a, D.Clamp((double)(0.68 * a), HallMinRise, HallRise));
    }

    /// <summary>
    /// Si la caverna de [a] de ancho y [b] de medio alto cabe en [c]: entre
    /// qué radios del planeta puede ir su centro, o null. En cada punto a
    /// f·[a] del eje (f = 0, 0,7 y 1) el elipsoide sube y baja √(1 − f²)·[b]:
    /// su techo, a 0,6 [r] bajo el suelo de ese punto; su fondo, sobre la
    /// roca dura y el mar.
    /// </summary>
    public static (double, double)? _hallFit(Vector3 c, Vector3 heading, double r, System.Func<Vector3, double> ground, double sea, double a, double b)
    {
        var up = c.Normalized();
        var side = up.Cross(heading);
        side.Normalize();
        double hi = ground(up) - 0.6 * r - b;
        double lo = System.Math.Max(ground(up) - NetworkFloor + 0.2 + b, sea + SeaGap + b);
        foreach (double f in DartList<double>.Unmodifiable(new double[] { 0.7, 1.0 }))
        {
            double k = System.Math.Sqrt(1L - f * f) * b;
            for (long j = 0; j < 8; j++)
            {
                double t = (j * System.Math.PI) / 4L;
                var o = (heading * System.Math.Cos(t)) + (side * System.Math.Sin(t));
                double g = ground((c + (o * (f * a))).Normalized());
                hi = System.Math.Min(hi, g - 0.6 * r - k);
                lo = System.Math.Max(lo, g - NetworkFloor + 0.2 + k);
            }
            if (lo > hi)
            {
                return null;
            }
        }
        return (lo, hi);
    }

    /// <summary>
    /// Lo que deja la caverna [hall] irregular (`picar.md` §15.3): una
    /// esfera sola se leía perfecta. Con R el ancho y H el medio alto:
    /// lóbulos que abren la pared hacia afuera (4–6, de 0,4 H hasta 1,9 u, a
    /// 0,8 R del eje y de −0,05 a +0,25 H de alto: no tocan el piso de las
    /// flores), cúpulas en el techo (2–3, de 0,32 H hasta 1,9 u, a 0,7–0,8 H
    /// de alto) y 1–2 columnas de roca (sumas apiladas cada 0,6 u del piso
    /// al techo a 0,8 R del eje: gordas
    /// donde tocan la roca y finas al medio). Nada de eso cerca de la
    /// cascada (la de [CavernDecor.fallOut], enfrente de [entrance]) ni las
    /// columnas delante de la entrada. Igual en todas las PCs.
    /// </summary>
    public static DartList<DigOp> HallShape(DigOp hall, Vector3 entrance)
    {
        // A lo ancho y de alto (la caverna es un elipsoide aplanado).
        double big = hall.Radius;
        double tall = hall.Rise;
        var c = hall.Center;
        var up = c.Normalized();
        var (e1, e2) = CavernDecor.Axes(up);
        var flat = (entrance - (up * entrance.Dot(up)));
        flat.Normalize();
        var fall = CavernDecor.FallOut(hall, entrance: flat);
        var rnd = new DartRandom(CavernDecor.HashOf(c) ^ 0x5DEECE66DL);
        Vector3 dir(double a)
        {
            return (e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a));
        }
        double gap(Vector3 a, Vector3 b)
        {
            return System.Math.Acos(D.Clamp((double)a.Dot(b), -1.0, 1.0));
        }
        bool nearFall(Vector3 d, double min)
        {
            return (fall is not null) && gap(d, fall) < min;
        }
        DartList<DigOp> @out = new DartList<DigOp>();
        double small = System.Math.Min(HallLobeMax, 0.4 * tall);
        long lobes = 4 + rnd.NextInt(3L);
        double turn = rnd.NextDouble() * 2L * System.Math.PI;
        for (long k = 0; k < lobes; k++)
        {
            double a = turn + (((k + 0.3 * rnd.NextDouble()) * 2L * System.Math.PI) / lobes);
            double h = ((-0.05) + 0.3 * rnd.NextDouble()) * tall;
            if (nearFall(dir(a), 0.7))
            {
                continue;
            }
            @out.Add(DigOp.Carve(c + (dir(a) * (0.8 * big)) + (up * h), radius: small * (0.8 + 0.2 * rnd.NextDouble())));
        }
        long domes = 2 + rnd.NextInt(2L);
        for (long k = 0; k < domes; k++)
        {
            double a = rnd.NextDouble() * 2L * System.Math.PI;
            double rho = (0.15 + 0.3 * rnd.NextDouble()) * big;
            double h = (0.7 + 0.1 * rnd.NextDouble()) * tall;
            // Del lado de la cascada no: al otro lado (su grieta sigue en roca).
            if (nearFall(dir(a), 1.2))
            {
                a += System.Math.PI;
            }
            @out.Add(DigOp.Carve(c + (dir(a) * rho) + (up * h), radius: System.Math.Min(HallLobeMax, 0.32 * tall)));
        }
        long columns = 1 + rnd.NextInt(2L);
        for (long k = 0, tries = 0; k < columns && tries < 12; tries++)
        {
            var d = dir(rnd.NextDouble() * 2L * System.Math.PI);
            if (nearFall(d, 0.9) || gap(d, flat) < 0.8)
            {
                continue;
            }
            var foot = c + (d * (ColumnAcross * big));
            double reach = hall.Drop(ColumnAcross * big);
            for (double h = -reach; h <= reach + 1e-9; h += 0.6)
            {
                @out.Add(new DigOp(DigOpKind.Add, foot.X + up.X * h, foot.Y + up.Y * h, foot.Z + up.Z * h, ColumnRadius, ColumnAmount, material: DigMaterial.Stone));
            }
            k++;
        }
        return @out;
    }

    public static (Vector3, Vector3) _axes(Vector3 up)
    {
        Vector3 @ref = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var e = up.Cross(@ref);
        e.Normalize();
        var n = up.Cross(e);
        n.Normalize();
        return (e, n);
    }

    public static Vector3 _move(Vector3 d, double r, Vector3 axis, double s)
    {
        var o30_ = ((d * r) + (axis * s));
        o30_.Normalize();
        return o30_;
    }
}

/// <summary>
/// Lo que va armando una red (`picar.md` §16): sus esferas en orden y sus
/// cavernas.
/// </summary>
public partial class Net
{
    public readonly Rand Rnd;
    public readonly System.Func<Vector3, double> Ground;
    public readonly double Sea;
    public readonly DartList<DigOp> Ops = new DartList<DigOp>();
    public readonly DartList<DigOp> Halls = new DartList<DigOp>();
    /// <summary>
    /// La «fuerza» de las esferas de los túneles ([DigCaves.passage] en las
    /// bocas grandes y los barrancos; 0 en la red de §16).
    /// </summary>
    public double Mark = 0.0;

    public Net(Rand rnd, System.Func<Vector3, double> ground, double sea)
    {
        this.Rnd = rnd;
        this.Ground = ground;
        this.Sea = sea;
    }

    /// <summary>Una esfera de túnel de radio [r] en [p], con [mark].</summary>
    public DigOp Sphere(Vector3 p, double r)
    {
        return (Mark == 0) ? DigOp.Carve(p, radius: r) : new DigOp(DigOpKind.Carve, p.X, p.Y, p.Z, r, Mark, material: DigMaterial.Air);
    }

    /// <summary>[v] sin su parte a lo largo de [up] (horizontal ahí).</summary>
    public Vector3 Flat(Vector3 v, Vector3 up)
    {
        var u = up.Normalized();
        return v - (u * v.Dot(u));
    }

    /// <summary>
    /// La caverna más ancha (de [want] hacia abajo) que cabe en [c] (`picar.md`
    /// §15.3), o la sala chica de antes, o null si ni esa cabe.
    /// </summary>
    public DigOp FitHall(Vector3 c, Vector3 heading, double r, double want)
    {
        double small = r * DigCaves.ChamberScale;
        for (double a = want; a >= small - 1e-9; a -= DigCaves.HallStep)
        {
            double b = DigCaves.RiseFor(a);
            (double, double)? span = DigCaves._hallFit(c, heading, r, Ground, Sea, a, b);
            if (span is not null)
            {
                return DigOp.Carve(c.Normalized() * D.Clamp((double)c.Length, span.Value.Item1, span.Value.Item2), radius: a, rise: b);
            }
        }
        double cg = DigCaves._highGround(c, heading, small, Ground);
        double bottom = c.Length - small;
        double lift = System.Math.Max(0.0, System.Math.Max((cg - DigCaves.NetworkFloor + 0.2) - bottom, Sea + DigCaves.SeaGap - bottom));
        var at = c.Normalized() * (c.Length + lift);
        // Muy cerca del suelo: sin sala (abriría un cráter).
        if (cg - (at.Length + small) < 0.6 * r)
        {
            return null;
        }
        return DigOp.Carve(at, radius: small);
    }

    /// <summary>
    /// Por dónde entra un túnel de radio [r] a [hall]: abajo del centro,
    /// sin que la esfera pase el fondo de la sala.
    /// </summary>
    public Vector3 Door(DigOp hall, double r)
    {
        var up = hall.Center.Normalized();
        double down = D.Clamp((double)(hall.Rise - r - 0.15), 0.0, 0.4 * hall.Rise);
        return hall.Center - (up * down);
    }

    /// <summary>
    /// Un punto adentro de [hall], hacia [heading], a la altura de [door]:
    /// de ahí sale un túnel. Cerca del centro (a 0,35 del ancho): más
    /// afuera, ajustarlo a la roca dura lo podía sacar de la sala.
    /// </summary>
    public Vector3 Inside(DigOp hall, Vector3 heading, double r)
    {
        return Door(hall, r) + (heading * (0.35 * hall.Radius));
    }

    /// <summary>
    /// Pone la caverna [hall] (y su forma, si es amplia) después del túnel
    /// que llega con rumbo [arrive].
    /// </summary>
    public void AddHall(DigOp hall, Vector3 arrive)
    {
        Ops.Add(hall);
        Halls.Add(hall);
        if (hall.Flattened)
        {
            Ops.AddAll(DigCaves.HallShape(hall, -arrive));
        }
    }

    /// <summary>
    /// Un túnel de radio [r] desde [start] con rumbo [heading] hasta [goal]:
    /// serpentea (un giro suave al azar), dobla de a poco hacia la meta y
    /// baja o sube de a lo sumo 0,45 del paso (~24°) hasta su hondura. Nunca
    /// bajo la roca dura ni el mar, y el techo a ≥ 1,5 R del suelo (salvo en
    /// las primeras 4 esferas de una boca, [mouth]). A 5 u de la meta va
    /// derecho y termina en ella (justo en ella si [exact]: el punto de un
    /// enlace, que las dos redes comparten). Devuelve la meta y el rumbo con
    /// que llegó, o null si dio con costa o agua (queda un callejón).
    /// </summary>
    public (Vector3, Vector3)? Guide(Vector3 start, Vector3 heading, double r, Vector3 goal, bool mouth = false, bool exact = false, double? deep = default, double? ramp = default)
    {
        // Una rampa, con las esferas más juntas: el piso es una fila de
        // cuencos y a 0,75 r los bordes entre uno y otro subían a 45–60°
        // (el viajero se trababa en una bajada al 0,37, 2026-12-16).
        double step = r * ((ramp is not null) ? DigCaves.RampStep : 0.75);
        // [deep]: hasta dónde puede bajar (la bajada a las cuevas de ruido).
        double deepest = deep ?? DigCaves._deepest(r);
        double goalDepth = D.Clamp((double)(Ground(goal.Normalized()) - goal.Length), DigCaves.MinDepth * 0.5, deepest);
        var p = start.Clone();
        var h = Flat(heading, p);
        h.Normalize();
        // Sale de una caverna o de otro túnel: sin pasar la roca dura ni el
        // mar (la boca sí queda donde está, medio enterrada en la ladera).
        if (!mouth)
        {
            double len = p.Length;
            // (Con la roca dura de hoy: un túnel bajo una pared va más hondo que
            // [deepest], y una rama que subiera hasta ahí quedaba suelta.)
            len = System.Math.Max(len, DigCaves._highGround(p, h, r, Ground) - DigCaves._hardest(r));
            len = System.Math.Max(len, Sea + DigCaves.SeaGap + r);
            p.Scale(len / p.Length);
        }
        double wander = 0.0;
        double swell = Rnd.Next();
        double far = Flat(goal - start, start).Length;
        long most = D.Ceil(((far / step) * 2.5)) + 30;
        for (long n = 0; n < most; n++)
        {
            // El ancho varía suave (0,85–1 × r): esferas iguales se leían como
            // anillos de un resorte. Los límites se miden con r, el mayor.
            swell = swell * 0.7 + Rnd.Next() * 0.3;
            Ops.Add(Sphere(p, r * (0.85 + 0.15 * swell)));
            var up = p.Normalized();
            var to = Flat(goal - p, up);
            double dist = to.Length;
            var o31_ = Flat(h, up);
            o31_.Normalize();
            h = o31_;
            if (dist < 5L)
            {
                if (ramp is not null)
                {
                    var (q2, qh) = _spiral(p, h, r, goal, ramp.Value, swell);
                    p = q2;
                    h = qh;
                }
                _straight(p, goal, h, r, exact: exact, deep: deep, step: (ramp is not null) ? DigCaves.RampStep : 0.75);
                return (goal.Clone(), h);
            }
            var side = up.Cross(h);
            side.Normalize();
            to.Scale(1L / dist);
            double ang = System.Math.Atan2(to.Dot(side), to.Dot(h));
            // Serpentea lejos de la meta y se calma al llegar.
            wander = wander * 0.8 + (Rnd.Next() - 0.5) * 0.35;
            double calm = D.Clamp((double)(dist / 25L), 0.0, 1.0);
            double turn = D.Clamp((double)(ang * 0.15 + wander * calm), -0.3, 0.3);
            var o32_ = ((h * System.Math.Cos(turn)) + (side * System.Math.Sin(turn)));
            o32_.Normalize();
            h = o32_;
            var next = p + (h * step);
            var nd = next.Normalized();
            double g = Ground(nd);
            // Costa, agua o tierra tan baja que el techo y el mar no dejan lugar
            // para el túnel: ahí termina (la boca, en sus primeras esferas, solo
            // pide 3 u sobre el mar).
            double low = (mouth && n <= 4) ? Sea + 3L : Sea + DigCaves.SeaGap + 2.5 * r;
            if (g < low)
            {
                return null;
            }
            double dz = D.Clamp((double)(goalDepth - (g - next.Length)), (-0.45) * step, 0.45 * step);
            double len = next.Length - dz;
            // Bajo una pared, el suelo sube más rápido que el túnel: queda más
            // hondo que [deepest] (hasta la roca dura) y sigue a su pendiente. Si
            // no, la trepaba pegado a la cara (`cuevas_v2.md` §13.11).
            double high = DigCaves._highGround(next, h, r, Ground);
            len = System.Math.Max(len, System.Math.Min(high - deepest, p.Length + 0.45 * step));
            len = System.Math.Max(len, high - DigCaves._hardest(r));
            len = System.Math.Max(len, Sea + DigCaves.SeaGap + r);
            // En una pared, 1,5 R de roca hacia arriba son centímetros hacia el
            // costado: el túnel asomaba por la cara y la rajaba de abajo arriba
            // (`cuevas_v2.md` §13.11). También bajo el suelo de los costados.
            if ((!mouth) || n > 4)
            {
                len = System.Math.Min(len, System.Math.Min(g - r * 1.5, DigCaves._lowGround(next, h, r + 1L, Ground)));
                len = System.Math.Max(len, Sea + DigCaves.SeaGap + r);
            }
            // Saliendo de una montaña, el suelo cae más rápido que el túnel: en
            // vez de bajar pegado a la cara, queda un callejón.
            if (n > 4 && p.Length - len > 2L * step)
            {
                return null;
            }
            // Con [ramp] (la bajada a las cuevas de ruido) se tiene que poder
            // subir caminando: si el suelo de arriba, el mar o la roca dura lo
            // obligan a cambiar de hondura más empinado que eso, se abandona
            // (2026-12-16: pegada bajo una ladera empinada, la seguía a 45–70°).
            if ((ramp is not null) && System.Math.Abs((len - p.Length)) > ramp.Value * step * 1.25 + 0.05)
            {
                return null;
            }
            var q = nd * len;
            // Bajo un barranco el techo empuja la esfera muy abajo (o la roca
            // dura muy arriba): se rellena el salto para que el túnel siga.
            double gap = q.DistanceTo(p);
            if (gap > 1.2 * step)
            {
                long k = D.Ceil((gap / step));
                for (long i = 1; i < k; i++)
                {
                    Ops.Add(Sphere(p + ((q - p) * ((double)i / k)), r));
                }
            }
            p = q;
        }
        return null;
    }

    /// <summary>
    /// Una rampa en hélice por la pared del pozo [s], del piso de la caverna
    /// al pasto, a la pendiente [DigCaves.rampGrade] (`cuevas_v2.md` §4,
    /// 2026-12-16: una red sin boca caminable solo tenía el pozo vertical;
    /// quien caía no salía caminando). Esferas de [DigCaves.rampRadius]
    /// a un costado del pozo: queda una cornisa tallada que da vueltas.
    /// </summary>
    public void ShaftRamp((Vector3 Foot, double Radius, Vector3 Top) s)
    {
        var axis = s.Top.Normalized();
        var (e1, e2) = CavernDecor.Axes(axis);
        const double rr = 1.2;
        double ring = s.Radius + rr * 0.8;
        const double arc = 0.8;
        double dAng = arc / ring;
        double floor = s.Foot.Length;
        double ang = 0.0;
        for (long n = 0; n < 2000; n++)
        {
            var d = ((axis * floor) + (((e1 * System.Math.Cos(ang)) + (e2 * System.Math.Sin(ang))) * ring)).Normalized();
            double g = Ground(d);
            Ops.Add(Sphere(d * (floor + rr * 0.85), rr));
            if (floor >= g - 0.2)
            {
                break;
            }
            floor += DigCaves.RampGrade * arc;
            ang += dAng;
        }
    }

    /// <summary>
    /// Si a la meta le falta más hondura de la que [ramp] (alto por largo)
    /// deja bajar en el tramo derecho, da vueltas en hélice alrededor de
    /// ella (radio [spiralRadius]) bajando a esa pendiente hasta que alcanza
    /// (`cuevas_v2.md` §4, 2026-12-16: la bajada a las cuevas de ruido
    /// terminaba con una caída de hasta 18 u en 4 u; se bajaba pero no se
    /// volvía a subir caminando). Cada vuelta baja ~9 u: no se pisa.
    /// </summary>
    public (Vector3, Vector3) _spiral(Vector3 start, Vector3 heading, double r, Vector3 goal, double ramp, double swell)
    {
        double step = r * DigCaves.RampStep;
        var p = start.Clone();
        var h = heading.Clone();
        double want = System.Math.Max(DigCaves.SpiralRadius, r * 2.5);
        for (long n = 0; n < 400; n++)
        {
            var up = p.Normalized();
            var axis = goal.Normalized();
            double dv = p.Length - goal.Length;
            var off = Flat(p - (axis * p.Length), up);
            if (off.Length < 0.5)
            {
                off = h.Clone();
            }
            double ol = off.Length;
            if (System.Math.Abs(dv) <= ramp * System.Math.Max(0.0, ol - 1L) + 0.3)
            {
                break;
            }
            var t = up.Cross(off);
            t.Normalize();
            if (t.Dot(h) < 0L)
            {
                t.Negate();
            }
            // Vuelve de a poco al radio de la hélice.
            var next = p + (t * step) + (off * (((want - ol) / ol) * 0.5));
            double drop = D.Sign(dv) * System.Math.Min(System.Math.Abs(dv), ramp * step);
            double len = next.Length - drop;
            len = System.Math.Max(len, Sea + DigCaves.SeaGap + r);
            p = next.Normalized() * len;
            var o33_ = Flat(t, p.Normalized());
            o33_.Normalize();
            h = o33_;
            Ops.Add(Sphere(p, r * (0.85 + 0.15 * swell)));
        }
        return (p, h);
    }

    /// <summary>
    /// Esferas derecho de [from] a [goal], sin pasar la roca dura ni el mar
    /// (la última, justo en [goal] si [exact]).
    /// </summary>
    public void _straight(Vector3 from, Vector3 goal, Vector3 h, double r, bool exact = false, double? deep = default, double step = 0.75)
    {
        step *= r;
        long n = System.Math.Max(1L, D.Ceil((from.DistanceTo(goal) / step)));
        double deepest = deep ?? DigCaves._hardest(r);
        for (long i = 1; i <= n; i++)
        {
            var q = from + ((goal - from) * ((double)i / n));
            if (i < n || (!exact))
            {
                double len = q.Length;
                len = System.Math.Max(len, DigCaves._highGround(q, h, r, Ground) - deepest);
                len = System.Math.Max(len, Sea + DigCaves.SeaGap + r);
                q.Scale(len / q.Length);
            }
            Ops.Add(Sphere(q, r));
        }
    }

    /// <summary>
    /// Un pozo de radio [rs] desde el techo de [hall] (a 0,35 de su ancho,
    /// hacia [ang]) derecho hasta el pasto, o null si arriba hay agua.
    /// </summary>
    public (Vector3 Foot, double Radius, Vector3 Top)? Shaft(DigOp hall, double ang, double rs)
    {
        var up = hall.Center.Normalized();
        var (e1, e2) = CavernDecor.Axes(up);
        double rho = 0.35 * hall.Radius;
        var d = (hall.Center + (((e1 * System.Math.Cos(ang)) + (e2 * System.Math.Sin(ang))) * rho)).Normalized();
        double g = Ground(d);
        if (g < Sea + 3L)
        {
            return null;
        }
        double foot = hall.Center.Length - hall.Drop(rho);
        // Hasta que la última esfera quede con el centro sobre el pasto: la
        // boca, abierta del todo.
        for (double len = hall.Center.Length + 0.5 * hall.Rise; len < g + 0.3 + 0.8 * rs; len += 0.8 * rs)
        {
            Ops.Add(DigOp.Carve(d * len, radius: rs));
        }
        return (Foot: d * foot, Radius: rs, Top: d * g);
    }
}

/// <summary>
/// Números al azar deterministas por (semilla, región): un splitmix64
/// recortado a 53 bits (igual en todas las máquinas).
/// </summary>
public partial class Rand
{
    public const long _mask = 9007199254740991;
    public long _s;

    public Rand(long seed, long face, long a, long b)
    {
        this._s = (seed * 0x9E3779B1L + face * 0x85EBCA77L + a * 0xC2B2AE3DL + b * 0x27D4EB2F) & _mask;
    }

    /// <summary>En [0, 1).</summary>
    public double Next()
    {
        _s = (_s + 0x9E3779B97F4A7L) & _mask;
        long z = _s;
        z = ((z ^ (D.Shr(z, 30))) * 0x1CE4E5B9) & _mask;
        z = ((z ^ (D.Shr(z, 27))) * 0x133111EB) & _mask;
        z = z ^ (D.Shr(z, 31));
        return (double)(z & ((D.Shl(1L, 30)) - 1L)) / (D.Shl(1L, 30));
    }
}
