// Traducido de features/digging/domain/cave_network.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>
/// Una pieza de la red: una galería sola, una cerradura o una galería con
/// su sala. [evaluate] es su SDF (negativo en el aire).
///
/// Su alcance: el eje con su serpenteo (un punto cada [boundStep] u, en
/// el techo), engordado [lateral] u de costado, [above] u hacia arriba y
/// [below] u hacia abajo; y, si tiene sala, una esfera. Fuera de eso su
/// aire no llega, así que la distancia al alcance es una cota de abajo
/// de la suya ([boundDistance]).
/// </summary>
public partial class CavePiece
{
    /// <summary>
    /// Cada cuánto un punto del eje del alcance (u), y lo que se suma de
    /// costado por la cuerda.
    /// </summary>
    public const double BoundStep = 8.0;
    /// <summary>
    /// Cada cuánto un punto del eje del alcance (u), y lo que se suma de
    /// costado por la cuerda.
    /// </summary>
    public const double ChordSlack = 0.6;
    public readonly CavePieceKind Kind;
    /// <summary>La galería, si la pieza es una; su nivel (el estrato del techo).</summary>
    public readonly PhreaticGallery Gallery;
    public readonly long? Level;
    /// <summary>
    /// La vertical del lugar y puntos en el aire de la pieza (para ver con
    /// quién se junta).
    /// </summary>
    public readonly (double, double, double) Up;
    public readonly DartList<(double, double, double)> Probes;
    public readonly System.Func<double, double, double, (double Distance, GallerySurface Surface)> Evaluate;
    /// <summary>
    /// Sin facetas, y las facetas propias (de ellas la red toma solo qué
    /// tipo de faceta va en cada superficie: las losas son de la red).
    /// </summary>
    public readonly System.Func<double, double, double, (double Distance, GallerySurface Surface)> Base;
    public readonly FacetRock Facets;
    public readonly double Lateral;
    public readonly double Above;
    public readonly double Below;
    public readonly ((double, double, double) C, double R)? Sphere;
    public readonly DartList<(double, double, double)> Axis;

    public CavePiece(CavePieceKind kind, System.Func<double, double, double, (double Distance, GallerySurface Surface)> evaluate, System.Func<double, double, double, (double Distance, GallerySurface Surface)> @base, FacetRock facets, DartList<(double, double, double)> axis, (double, double, double) up, DartList<(double, double, double)> probes, double lateral, double above, double below, PhreaticGallery gallery = null, long? level = default, ((double, double, double) C, double R)? sphere = default)
    {
        this.Kind = kind;
        this.Evaluate = evaluate;
        this.Base = @base;
        this.Facets = facets;
        this.Axis = axis;
        this.Up = up;
        this.Probes = probes;
        this.Lateral = lateral;
        this.Above = above;
        this.Below = below;
        this.Gallery = gallery;
        this.Level = level;
        this.Sphere = sphere;
    }

    /// <summary>Una galería (sola, cerradura o con sala): el eje sigue su serpenteo.</summary>
    public static CavePiece OfGallery(CavePieceKind kind, PhreaticGallery g, System.Func<double, double, double, (double Distance, GallerySurface Surface)> evaluate, System.Func<double, double, double, (double Distance, GallerySurface Surface)> @base, FacetRock facets, double lateral, double above, double below, ((double, double, double) C, double R)? sphere = default)
    {
        long n = System.Math.Max(1L, D.Ceil((g.Length / BoundStep)));
        // El serpenteo entre dos puntos se aparta de la cuerda: a lo sumo
        // amp·(k·h/2)²/2 por onda; con ondas de ≥ 18 u y h = 8, < 0,6 u.
        return new CavePiece(kind, evaluate, @base: @base, facets: facets, axis: D.Build(new DartList<(double, double, double)>(), l1_ =>
        {
            for (long iLoop = 0; iLoop <= n; iLoop++)
            {
                long i = iLoop;
                l1_.Add(((System.Func<(double, double, double)>)(() =>
                {
                    double a = ((-g.Length) / 2L) + ((i * g.Length) / n);
                    return g.PointAt(a, g.MeanderAt(a), 0.0);
                }))());
            }
        }), up: g.Up, probes: D.Build(new DartList<(double, double, double)>(), l2_ =>
        {
            for (double a = (-g.Length) / 2L; a <= (g.Length / 2L); a += 1L)
            {
                l2_.Add(g.PointAt(a, g.MeanderAt(a), -1.0));
            }
        }), lateral: lateral, above: above, below: below, gallery: g, level: g.CeilingLayer, sphere: sphere);
    }

    public (double, double, double) A
    {
        get => (((double, double, double))(object)Axis.First);
    }

    public (double, double, double) B
    {
        get => (((double, double, double))(object)Axis.Last);
    }

    /// <summary>
    /// La distancia de (x, y, z) al alcance (0 adentro), mirando solo los
    /// tramos del eje [from]..[to] (por defecto todos; la red los filtra por
    /// ladrillo con [segmentsNear]).
    /// </summary>
    public double BoundDistance(double x, double y, double z, long from = 0, long? to = default)
    {
        double best = DartDouble.Infinity;
        long end = to ?? (Axis.Length - 1);
        for (long i = from; i < end; i++)
        {
            (double, double, double) p = Axis[i];
            (double, double, double) q = Axis[i + 1];
            double abx = q.Item1 - p.Item1;
            double aby = q.Item2 - p.Item2;
            double abz = q.Item3 - p.Item3;
            double apx = x - p.Item1;
            double apy = y - p.Item2;
            double apz = z - p.Item3;
            double h = D.Clamp((double)((apx * abx + apy * aby + apz * abz) / (abx * abx + aby * aby + abz * abz)), 0.0, 1.0);
            double dx = apx - abx * h;
            double dy = apy - aby * h;
            double dz = apz - abz * h;
            double v = dx * Up.Item1 + dy * Up.Item2 + dz * Up.Item3;
            double hx = dx - Up.Item1 * v;
            double hy = dy - Up.Item2 * v;
            double hz = dz - Up.Item3 * v;
            double lat = System.Math.Max(0.0, System.Math.Sqrt(hx * hx + hy * hy + hz * hz) - Lateral - ChordSlack);
            double ver = (v > Above) ? v - Above : ((v < (-Below)) ? (-Below) - v : 0.0);
            double d = System.Math.Sqrt(lat * lat + ver * ver);
            if (d < best)
            {
                best = d;
            }
        }
        ((double, double, double) C, double R)? sp = Sphere;
        if ((sp is not null) && from <= 0)
        {
            double dx = x - sp.Value.C.Item1;
            double dy = y - sp.Value.C.Item2;
            double dz = z - sp.Value.C.Item3;
            double d = System.Math.Max(0.0, System.Math.Sqrt(dx * dx + dy * dy + dz * dz) - sp.Value.R);
            if (d < best)
            {
                best = d;
            }
        }
        return best;
    }
}

public sealed partial class CavePieceKind : DartEnum
{
    public static readonly CavePieceKind Phreatic = new("phreatic", 0);
    public static readonly CavePieceKind Keyhole = new("keyhole", 1);
    public static readonly CavePieceKind Room = new("room", 2);
    public static readonly CavePieceKind Shaft = new("shaft", 3);
    public static readonly CavePieceKind Ramp = new("ramp", 4);

    public static readonly DartList<CavePieceKind> Values = DartList<CavePieceKind>.Unmodifiable(new CavePieceKind[] { Phreatic, Keyhole, Room, Shaft, Ramp });

    private CavePieceKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// La red de cuevas v3 de una región de v2 (`cuevas_v3.md` §4 y §6.1):
/// galerías por niveles con el rumbo de las fracturas, que se cruzan en el
/// mismo techo de estrato; algunas son cerraduras y algunas llevan sala de
/// colapso. Determinista por semilla y región.
///
/// [ground] da el radio del suelo natural en una dirección (unitaria).
/// </summary>
public partial class CaveNetwork
{
    /// <summary>Por qué no salió cada boca probada (para medir).</summary>
    [System.ThreadStatic] static DartMap<string, long> MouthMissOwn; [System.ThreadStatic] static bool MouthMissHas;
    public static DartMap<string, long> MouthMiss
    {
        get { if (!MouthMissHas) { MouthMissOwn = new DartMap<string, long>(); MouthMissHas = true; } return MouthMissOwn; }
        set { MouthMissOwn = value; MouthMissHas = true; }
    }
    public const long MaxMouths = 2;
    public const double MouthSpacing = 60.0;
    /// <summary>Hasta dónde baja el arranque de una bajada a buscar el piso (u).</summary>
    public const double MaxRampDrop = 6.0;
    public const double MouthGround = 8.0;
    public const double MouthInset = 14.0;
    public const long MouthSides = 4;
    /// <summary>
    /// El techo de las cuevas v3 (`CaveWorldV3.top`) y la mitad del tramo
    /// que puede pasarlo (u): con el radio del pasillo y 1 u de margen
    /// queda en el disco de la boca (`CaveWorldV3.mouthRadius`, 18 u).
    /// </summary>
    public const double MouthCeiling = 9.0;
    /// <summary>
    /// El techo de las cuevas v3 (`CaveWorldV3.top`) y la mitad del tramo
    /// que puede pasarlo (u): con el radio del pasillo y 1 u de margen
    /// queda en el disco de la boca (`CaveWorldV3.mouthRadius`, 18 u).
    /// </summary>
    public const double MouthSpan = 15.0;
    /// <summary>
    /// Los giros respecto del costado de la galería de abajo (rad, hasta
    /// 60°: más, el piso sale de la pared muy arriba).
    /// </summary>
    public static readonly DartList<double> RampTurns = DartList<double>.Unmodifiable(new double[] { 0.0, 0.26, -0.26, 0.52, -0.52, 0.79, -0.79, 1.05, -1.05 });
    /// <summary>
    /// Cuánto lejos de la punta de la galería de abajo arranca la bajada
    /// entre niveles, y cuánto sigue pasado el piso de arriba (u).
    /// </summary>
    public const double RampMargin = 4.0;
    /// <summary>
    /// Cuánto lejos de la punta de la galería de abajo arranca la bajada
    /// entre niveles, y cuánto sigue pasado el piso de arriba (u).
    /// </summary>
    public const double LevelOvershoot = 1.5;
    /// <summary>
    /// Cuánto adentro de la punta de la galería de abajo arranca una
    /// bajada por la punta (u).
    /// </summary>
    public const double TipInset = 1.5;
    /// <summary>
    /// Hasta dónde se busca el cruce en planta, cuántos pozos por par de
    /// niveles y cuánto se separan (u).
    /// </summary>
    public const double ShaftReach = 3.0;
    /// <summary>
    /// Hasta dónde se busca el cruce en planta, cuántos pozos por par de
    /// niveles y cuánto se separan (u).
    /// </summary>
    public const long ShaftsPerPair = 2;
    /// <summary>
    /// Hasta dónde se busca el cruce en planta, cuántos pozos por par de
    /// niveles y cuánto se separan (u).
    /// </summary>
    public const double ShaftSpacing = 40.0;
    /// <summary>Regiones por lado de cada cara (las de v2).</summary>
    public const long Regions = 48;
    /// <summary>Cuánto gira cada cruzada (°, a cada lado).</summary>
    public const double CrossJitter = 12.0;
    /// <summary>El ángulo mínimo entre la cruzada y la principal (°).</summary>
    public const double MinCrossing = 55.0;
    /// <summary>Hondura de cada nivel bajo el suelo del centro (u).</summary>
    public static readonly DartList<double> LevelDepths = DartList<double>.Unmodifiable(new double[] { 24.0, 42.0, 60.0 });
    /// <summary>
    /// La galería no puede pasar a menos de esto bajo el suelo (u) ni más
    /// hondo que [maxDepth]: la sacan las bocas (§5), no el azar.
    /// </summary>
    public const double MinCover = 12.0;
    /// <summary>
    /// La galería no puede pasar a menos de esto bajo el suelo (u) ni más
    /// hondo que [maxDepth]: la sacan las bocas (§5), no el azar.
    /// </summary>
    public const double MaxDepth = 80.0;
    /// <summary>Más corta que esto, una galería no vale (u).</summary>
    public const double MinLength = 40.0;
    /// <summary>Lo que las facetas y los bloques pueden correr la pared (u).</summary>
    public const double FacetMargin = 2.5;
    /// <summary>
    /// El radio de la esfera que cubre una sala (techo escalonado, planta
    /// de hasta ~16 u de lado y el cono).
    /// </summary>
    public const double RoomReach = 18.0;
    /// <summary>Lejos de toda pieza: roca a esta distancia o más.</summary>
    public const double Far = 8.0;
    /// <summary>
    /// Los sitios de las bocas (en la esfera del mar, como las entradas de
    /// v2: `CaveField.entrancesNear`).
    /// </summary>
    public readonly DartList<(double, double, double)> Mouths = new DartList<(double, double, double)>();
    /// <summary>
    /// Bajadas entre niveles armadas (una por pozo, si cabe) y pozos que
    /// no fueron por no tener ninguna.
    /// </summary>
    public long LevelRamps = 0;
    /// <summary>
    /// Bajadas entre niveles armadas (una por pozo, si cabe) y pozos que
    /// no fueron por no tener ninguna.
    /// </summary>
    public long ShaftsDropped = 0;
    public readonly CaveGeology Geology;
    public readonly (long, long, long) Region;
    public readonly DartList<CavePiece> Pieces = new DartList<CavePiece>();
    /// <summary>
    /// Las galerías que no entraron y las acortadas (por la hondura), para
    /// el informe.
    /// </summary>
    public long Dropped = 0;
    /// <summary>
    /// Las galerías que no entraron y las acortadas (por la hondura), para
    /// el informe.
    /// </summary>
    public long Shortened = 0;
    public DartList<long> _order = new DartList<long>();
    public DartList<double> _bound = new DartList<double>();

    public CaveNetwork(CaveGeology geology, (long, long, long) region, System.Func<double, double, double, double> ground)
    {
        this.Geology = geology;
        this.Region = region;
        var g = Geology;
        var (face, ra, rb) = Region;
        long h = g.Seed * 92821 + face * 7919 + ra * 389 + rb * 17 + 3;
        double next()
        {
            h = (h * 1103515245 + 12345) & 0x7FFFFFFF;
            return g.Unit(h);
        }
        double cellUv(long i)
        {
            return (-1L) + (((i + 0.5) * 2L) / Regions);
        }
        var c = VoxelGrid.Direction(face, cellUv(ra), cellUv(rb));
        (double, double, double) up = (c.X, c.Y, c.Z);
        // Dos direcciones del horizonte: la de la familia principal y la de
        // otra (la cruzada).
        (double, double, double) strike(long f)
        {
            (double, double, double) p = g.Families[f].Pole;
            return _unit(_cross(p, up));
        }
        (double, double, double) main = strike(0L);
        (double, double, double) side = _unit(_cross(up, main));
        // La cruzada: la familia más abierta respecto de la principal; si
        // ninguna abre ≥ [minCrossing]°, la principal girada 60–90° (una
        // diaclasa de alivio). Sin cruce, los niveles quedan en paralelo y
        // la red no se une.
        (double, double, double) cross = side;
        double best = 0.0;
        for (long f = 1; f < g.Families.Length; f++)
        {
            (double, double, double) s = strike(f);
            double sin = System.Math.Sqrt(System.Math.Max(0.0, 1L - D.Pow(_dot(s, main), 2L)));
            if (sin > best)
            {
                best = sin;
                cross = s;
            }
        }
        if (best < System.Math.Sin((MinCrossing * System.Math.PI) / 180L))
        {
            double a = ((60L + next() * 30L) * System.Math.PI) / 180L;
            cross = _add(_scale(main, System.Math.Cos(a)), _scale(side, System.Math.Sin(a)));
        }
        double groundC = ground(up.Item1, up.Item2, up.Item3);
        long id = D.Hash(Region) & 0xFFFF;
        // Un punto a (x, y) u del centro de la región en el horizonte y a
        // la altura estratigráfica [hs].
        (double, double, double) at(double x, double y, double hs)
        {
            (double, double, double) p = _add(_scale(up, groundC), _add(_scale(main, x), _scale(side, y)));
            // Bajar a la altura pedida (|∇h| ≈ 1 en la vertical).
            for (long i = 0; i < 4; i++)
            {
                double off = hs - g.StrataHeight(p.Item1, p.Item2, p.Item3);
                double l = System.Math.Sqrt(_dot(p, p));
                p = _add(p, _scale((p.Item1 / l, p.Item2 / l, p.Item3 / l), off));
            }
            return p;
        }
        long levels = (next() < 0.35) ? 3L : 2L;
        for (long lv = 0; lv < levels; lv++)
        {
            double depth = LevelDepths[lv] + (next() - 0.5) * 8L;
            (double, double, double) centerP = _scale(up, groundC - depth);
            double hs = g.StrataHeight(centerP.Item1, centerP.Item2, centerP.Item3);
            // Galerías a lo largo de la familia principal, en paralelo.
            long mains = 2 + D.Floor((next() * 2L));
            DartList<double> offsets = new DartList<double>();
            for (long i = 0; i < mains; i++)
            {
                offsets.Add((i - ((double)(mains - 1) / 2)) * (70L + next() * 50L) + (next() - 0.5) * 30L);
            }
            // 1–2 cruzadas por la otra familia. Primero ellas: cada paralela
            // se centra donde la cortan (la cruzada avanza cot θ a lo largo de
            // la principal por cada u de costado), así todas se tocan.
            // Cada cruzada gira hasta ±[crossJitter]° (las diaclasas no son
            // paralelas), y cada paralela sigue 8–58 u pasado el último cruce
            // de cada lado: a veces una T, a veces una cruz. Así no se lee una
            // cuadrícula de calles.
            long crosses = 1 + D.Floor((next() * 2L));
            double yMid = (D.R(offsets.First) + D.R(offsets.Last)) / 2L;
            DartList<double> xs = new DartList<double>();
            DartList<(double, double, double)> dirs = new DartList<(double, double, double)>();
            DartList<double> cots = new DartList<double>();
            for (long i = 0; i < crosses; i++)
            {
                xs.Add((i - ((double)(crosses - 1) / 2)) * 80L + (next() - 0.5) * 30L);
                double j = ((next() - 0.5) * 2L * CrossJitter * System.Math.PI) / 180L;
                (double, double, double) d = _unit(_add(_scale(cross, System.Math.Cos(j)), _scale(_cross(up, cross), System.Math.Sin(j))));
                dirs.Add(d);
                double sinX = _dot(d, side);
                cots.Add(_dot(d, main) / ((System.Math.Abs(sinX) < 0.2) ? 0.2 * D.Sign(sinX) : sinX));
            }
            foreach (double y in offsets)
            {
                var hits = D.Build(new DartList<double>(), l3_ =>
                {
                    for (long i = 0; i < crosses; i++)
                    {
                        l3_.Add(xs[i] + (y - yMid) * cots[i]);
                    }
                });
                double lo = hits.Reduce(System.Math.Min);
                double hi = hits.Reduce(System.Math.Max);
                double before = 8L + next() * 50L;
                double after = 8L + next() * 50L;
                double x = (lo - before + hi + after) / 2L;
                double len = System.Math.Max(60.0, hi - lo + before + after);
                double kind = next();
                _addGallery(at(x, y, hs), len, id++, null, (kind < 0.25) ? CavePieceKind.Room : (kind < 0.5) ? CavePieceKind.Keyhole : CavePieceKind.Phreatic, ground);
            }
            for (long i = 0; i < crosses; i++)
            {
                double sinX = System.Math.Abs(_dot(dirs[i], side));
                double span = (System.Math.Abs((D.R(offsets.Last) - D.R(offsets.First))) / sinX) + 40L;
                _addGallery(at(xs[i], yMid, hs), System.Math.Max(100.0, span), id++, dirs[i], (next() < 0.3) ? CavePieceKind.Keyhole : CavePieceKind.Phreatic, ground);
            }
        }
        _addShafts(up, id);
        _addMouths(id + 64, ground);
    }

    /// <summary>
    /// Las bocas sobre el terreno real (§5.2): de una galería del nivel de
    /// arriba, una bajada de [CaveRamp.slopeDeg]° hasta el suelo. Se prueba
    /// desde las dos puntas (siguiendo la galería) y desde [mouthSides]
    /// puntos de su largo hacia cada costado; gana la más corta de cada
    /// galería. A lo sumo [maxMouths] por región, separadas ≥
    /// [mouthSpacing] u, con el suelo ≥ [mouthGround] u sobre el mar (ni
    /// costa ni agua) y a ≥ [mouthInset] u del borde de la región (así
    /// quien mira las bocas cerca de un punto mira solo su región).
    /// </summary>
    public void _addMouths(long id, System.Func<double, double, double, double> ground)
    {
        var galleries = D.Build(new DartList<CavePiece>(), l4_ =>
        {
            foreach (var p in Pieces)
            {
                if (p.Gallery is not null)
                {
                    l4_.Add(p);
                }
            }
        });
        if (galleries.IsEmpty)
        {
            return;
        }
        long top = galleries.Map((CavePiece p) => p.Level.Value).Reduce(System.Math.Max);
        foreach (var p in galleries)
        {
            if (Mouths.Length >= MaxMouths)
            {
                return;
            }
            if (p.Level != top)
            {
                continue;
            }
            var g = p.Gallery;
            ((double, double, double) Heading, double Length, (double, double, double) Site, (double, double, double) Start, (double, double, double) Up)? best = default;
            void consider(double a, double side, double sign)
            {
                ((double, double, double) P, (double, double, double) Side, (double, double, double) Tangent) c = g.OnCurve(a, 0.0, g.FloorAt(a) + CaveRamp.FloorBelow);
                (double, double, double) upv = _unit(c.P);
                (double, double, double) h = (side == 0) ? _scale(c.Tangent, sign) : _scale(c.Side, side);
                h = _unit(_add(h, _scale(upv, -_dot(h, upv))));
                // Empieza a subir en la pared de la galería, no en su medio: si
                // no, a la pared llega 1,5–3 u más alta que el piso (un escalón;
                // visto con el caminante de §7). Se busca a 0,3 u sobre el piso,
                // solo si desde el medio ya sirve (lo barato descarta casi todo).
                if (_mouthFrom(c.P, h, upv, ground) is null)
                {
                    return;
                }
                // Solo las piezas cerca del camino (12 u desde el medio).
                var among = PiecesNear(_add(c.P, _scale(h, 6.0)), 7.0);
                double w = 0.0;
                while (w < 12L)
                {
                    (double, double, double) q = _add(_add(c.P, _scale(h, w + 0.25)), _scale(upv, 0.3 - CaveRamp.FloorBelow));
                    if (Evaluate(q.Item1, q.Item2, q.Item3, among: among).Distance > 0L)
                    {
                        break;
                    }
                    w += 0.25;
                }
                (double, double, double) start2 = _add(c.P, _scale(h, System.Math.Max(0.0, w - 0.5)));
                (double Length, (double, double, double) Site)? m = _mouthFrom(start2, h, upv, ground);
                if (m is null)
                {
                    return;
                }
                if ((best is null) || m.Value.Length < best.Value.Length)
                {
                    best = (Heading: h, Length: m.Value.Length, Site: m.Value.Site, Start: start2, Up: upv);
                }
            }
            consider((g.Length / 2L) - 3L, 0.0, 1.0);
            consider(-((g.Length / 2L) - 3L), 0.0, -1.0);
            for (long k = 1; k <= MouthSides; k++)
            {
                double a = ((-g.Length) / 2L) + ((g.Length * k) / (MouthSides + 1));
                consider(a, 1.0, 0.0);
                consider(a, -1.0, 0.0);
            }
            ((double, double, double) Heading, double Length, (double, double, double) Site, (double, double, double) Start, (double, double, double) Up)? b = best;
            if (b is null)
            {
                continue;
            }
            if (Mouths.Any(((double, double, double) o) => _dist(o, b.Value.Site) < MouthSpacing))
            {
                MouthMiss["cerca"] = (MouthMiss.Get("cerca") ?? 0) + 1;
                continue;
            }
            // El piso de verdad bajo el arranque (el cañón de una cerradura, una
            // galería que cruza más abajo): la bajada empieza atrás y abajo
            // hasta él, así no queda un escalón (2–4 u, visto con el
            // caminante de §7).
            (double, double, double) floor0 = _add(b.Value.Start, _scale(b.Value.Up, -CaveRamp.FloorBelow));
            var under = PiecesNear(_add(floor0, _scale(b.Value.Up, (-MaxRampDrop) / 2L)), (MaxRampDrop / 2L) + 1L);
            double drop = 0.0;
            while (drop < MaxRampDrop)
            {
                (double, double, double) q = _add(floor0, _scale(b.Value.Up, -(drop + 0.25)));
                if (Evaluate(q.Item1, q.Item2, q.Item3, among: under).Distance > 0L)
                {
                    break;
                }
                drop += 0.25;
            }
            const double sl = 0.6108652381980153;
            double back = (drop / System.Math.Sin(sl)) + ((drop > 0L) ? (double)(0.5) : (double)(0L));
            (double, double, double) dir = _add(_scale(b.Value.Heading, System.Math.Cos(sl)), _scale(b.Value.Up, System.Math.Sin(sl)));
            (double, double, double) start = _add(b.Value.Start, _scale(dir, -back));
            double len = b.Value.Length + back;
            // Una bajada que pasa sobre un pozo tiene un hoyo en el piso: quien
            // baja cae al pozo (visto con el caminante de §7). Esa no va.
            bool overShaft = false;
            for (double t = 0.0; t <= len && (!overShaft); t += 1L)
            {
                (double, double, double) q = _add(start, _scale(dir, t));
                foreach ((long From, CavePiece Piece, long To) c in PiecesNear(q, 1.0, 0.0))
                {
                    if (c.Piece.Kind != CavePieceKind.Shaft)
                    {
                        continue;
                    }
                    if (c.Piece.Evaluate(q.Item1, q.Item2, q.Item3).Distance < CaveRamp.Radius + 1.5)
                    {
                        overShaft = true;
                        break;
                    }
                }
            }
            if (overShaft)
            {
                MouthMiss["pozo"] = (MouthMiss.Get("pozo") ?? 0) + 1;
                continue;
            }
            var ramp = new CaveRamp(Geology, start, b.Value.Heading, b.Value.Up, len, id: id++);
            long n = System.Math.Max(1L, D.Ceil((len / CavePiece.BoundStep)));
            const double reach = 4.4;
            Pieces.Add(new CavePiece(CavePieceKind.Ramp, ramp.Evaluate, @base: ramp.EvaluateBase, facets: ramp.Facets, axis: D.Build(new DartList<(double, double, double)>(), l5_ =>
            {
                for (long i = 0; i <= n; i++)
                {
                    l5_.Add(_add(start, _scale(ramp.Dir, (len * i) / n)));
                }
            }), up: b.Value.Up, probes: D.Build(new DartList<(double, double, double)>(), l6_ =>
            {
                for (double t = 0.0; t <= len; t += 1L)
                {
                    l6_.Add(_add(start, _scale(ramp.Dir, t)));
                }
            }), lateral: reach, above: reach, below: reach));
            Mouths.Add(b.Value.Site);
        }
    }

    /// <summary>
    /// La bajada desde [start] con rumbo [h]: su largo (ya con
    /// [CaveRamp.overshoot]) y el sitio de la boca (en la esfera del mar, en
    /// medio del tramo que pasa el techo de las cuevas), o null si no sirve.
    /// </summary>
    public (double Length, (double, double, double) Site)? _mouthFrom((double, double, double) start, (double, double, double) h, (double, double, double) upv, System.Func<double, double, double, double> ground)
    {
        const double sl = 0.6108652381980153;
        (double, double, double) d = _add(_scale(h, System.Math.Cos(sl)), _scale(upv, System.Math.Sin(sl)));
        double? exit = default;
        double? shallow = default;
        for (double t = 0.0; t <= CaveRamp.MaxLength; t += 1L)
        {
            (double, double, double) q = _add(start, _scale(d, t));
            double r = System.Math.Sqrt(_dot(q, q));
            double gr = ground(q.Item1 / r, q.Item2 / r, q.Item3 / r);
            // Bajo el agua no sale (se corta antes de seguir; el suelo bajo
            // seco puede pasar por encima hasta subir).
            if (gr <= Geology.Sea + 0.5)
            {
                MouthMiss["bajo"] = (MouthMiss.Get("bajo") ?? 0) + 1;
                return null;
            }
            double depth = gr - r;
            // Desde acá el campo se lee solo junto a la boca (el techo v3).
            if ((shallow is null) && depth < MouthCeiling)
            {
                shallow = t;
            }
            if (depth < (-0.3))
            {
                exit = t;
                break;
            }
        }
        if ((exit is null) || (shallow is null))
        {
            MouthMiss["largo"] = (MouthMiss.Get("largo") ?? 0) + 1;
            return null;
        }
        // Ese tramo cabe en el disco de la boca.
        (double, double, double) a = _add(start, _scale(d, shallow.Value));
        (double, double, double) e = _add(start, _scale(d, exit.Value));
        if (_dist(a, e) > 2L * MouthSpan)
        {
            MouthMiss["tendida"] = (MouthMiss.Get("tendida") ?? 0) + 1;
            return null;
        }
        (double, double, double) m = _unit(_scale(_add(a, e), 0.5));
        (double, double, double) ua = _unit(a);
        (double, double, double) ue = _unit(e);
        double sea = Geology.Sea;
        if (ground(m.Item1, m.Item2, m.Item3) < sea + MouthGround || ground(ua.Item1, ua.Item2, ua.Item3) < sea + MouthGround || ground(ue.Item1, ue.Item2, ue.Item3) < sea + MouthGround)
        {
            MouthMiss["bajo"] = (MouthMiss.Get("bajo") ?? 0) + 1;
            return null;
        }
        if (!_inside(m, upv))
        {
            MouthMiss["borde"] = (MouthMiss.Get("borde") ?? 0) + 1;
            return null;
        }
        return (Length: exit.Value + CaveRamp.Overshoot, Site: _scale(m, sea));
    }

    /// <summary>
    /// Si el sitio de dirección [m] queda a ≥ [mouthInset] u del borde de
    /// esta región.
    /// </summary>
    public bool _inside((double, double, double) m, (double, double, double) up)
    {
        (double, double, double) @ref = (System.Math.Abs(up.Item3) < 0.9) ? (0.0, 0.0, 1.0) : (1.0, 0.0, 0.0);
        (double, double, double) e1 = _unit(_cross(up, @ref));
        (double, double, double) e2 = _cross(up, e1);
        double k = MouthInset / Geology.Sea;
        foreach ((double, double, double) o in DartList<(double, double, double)>.Of(new (double, double, double)[]
        {
            e1,
            e2,
            _scale(e1, -1.0),
            _scale(e2, -1.0),
        }))
        {
            (double, double, double) q = _add(m, _scale(o, k));
            (long Face, double U, double V) f = VoxelGrid.FaceUv(Vector3.Create(q.Item1, q.Item2, q.Item3).Normalized());
            long cell(double u)
            {
                return D.Clamp(D.Floor((((u + 1L) / 2L) * Regions)), 0L, Regions - 1);
            }
            if ((f.Face != Region.Item1) || (cell(f.U) != Region.Item2) || (cell(f.V) != Region.Item3))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Los pozos (§4): entre cada par de niveles, en los cruces en planta
    /// de una galería de abajo con una de arriba (a ≤ [shaftReach] u en el
    /// horizonte), hasta [shaftsPerPair], separados ≥ [shaftSpacing] u.
    /// </summary>
    public void _addShafts((double, double, double) up, long id)
    {
        var levels = D.Build(new DartSet<long>(), l7_ =>
        {
            foreach (var p in Pieces)
            {
                if (p.Level is { } t8_) l7_.Add(t8_);
            }
        }).ToList();
        levels.Sort();
        var galleries = D.Build(new DartList<CavePiece>(), l9_ =>
        {
            foreach (var p in Pieces)
            {
                if (p.Gallery is not null)
                {
                    l9_.Add(p);
                }
            }
        });
        for (long i = 0; i + 1 < levels.Length; i++)
        {
            var lower = D.Build(new DartList<CavePiece>(), l10_ =>
            {
                foreach (var p in galleries)
                {
                    if (p.Level == levels[i])
                    {
                        l10_.Add(p);
                    }
                }
            });
            var upper = D.Build(new DartList<CavePiece>(), l11_ =>
            {
                foreach (var p in galleries)
                {
                    if (p.Level == levels[i + 1])
                    {
                        l11_.Add(p);
                    }
                }
            });
            DartList<(double AHi, double ALo, (double, double, double) At, double Gap, PhreaticGallery Hi, PhreaticGallery Lo)> found = new DartList<(double AHi, double ALo, (double, double, double) At, double Gap, PhreaticGallery Hi, PhreaticGallery Lo)>();
            foreach (var l in lower)
            {
                var gl = l.Gallery;
                foreach (var u in upper)
                {
                    var gu = u.Gallery;
                    (double A, (double, double, double) At, double B, double Gap) best = (A: 0.0, At: (0.0, 0.0, 0.0), B: 0.0, Gap: DartDouble.Infinity);
                    // Pasos de 2 u por la de abajo contra pasos de 2 u por la de
                    // arriba, en el horizonte.
                    for (double a = ((-gl.Length) / 2L) + 6L; a <= (gl.Length / 2L) - 6L; a += 2L)
                    {
                        (double, double, double) p = gl.PointAt(a, gl.MeanderAt(a), 0.0);
                        for (double b = ((-gu.Length) / 2L) + 6L; b <= (gu.Length / 2L) - 6L; b += 2L)
                        {
                            (double, double, double) q = gu.PointAt(b, gu.MeanderAt(b), 0.0);
                            (double, double, double) d = (q.Item1 - p.Item1, q.Item2 - p.Item2, q.Item3 - p.Item3);
                            double v = _dot(d, up);
                            double hx = d.Item1 - up.Item1 * v;
                            double hy = d.Item2 - up.Item2 * v;
                            double hz = d.Item3 - up.Item3 * v;
                            double gap = System.Math.Sqrt(hx * hx + hy * hy + hz * hz);
                            if (gap < best.Gap)
                            {
                                best = (A: a, At: p, B: b, Gap: gap);
                            }
                        }
                    }
                    if (best.Gap <= ShaftReach)
                    {
                        found.Add((AHi: best.B, ALo: best.A, At: best.At, Gap: best.Gap, Hi: gu, Lo: gl));
                    }
                }
            }
            found.Sort(((double AHi, double ALo, (double, double, double) At, double Gap, PhreaticGallery Hi, PhreaticGallery Lo) x, (double AHi, double ALo, (double, double, double) At, double Gap, PhreaticGallery Hi, PhreaticGallery Lo) y) => D.Compare(x.Gap, y.Gap));
            DartList<(double, double, double)> placed = new DartList<(double, double, double)>();
            DartList<CavePiece> shafts = new DartList<CavePiece>();
            DartList<CavePiece> links = new DartList<CavePiece>();
            foreach ((double AHi, double ALo, (double, double, double) At, double Gap, PhreaticGallery Hi, PhreaticGallery Lo) f in found)
            {
                if (placed.Length >= ShaftsPerPair)
                {
                    break;
                }
                if (placed.Any(((double, double, double) p) => _dist(p, f.At) < ShaftSpacing))
                {
                    continue;
                }
                placed.Add(f.At);
                // Del techo de abajo (un poco adentro del aire) al aire de arriba
                // (1 u bajo su techo).
                var s = new CaveShaft(Geology, f.At, _unit(f.At), f.Lo.Ceiling - 0.5, f.Hi.Ceiling - 1L, id: id++);
                (double, double, double) upAt = _unit(f.At);
                double rise = (f.Hi.Ceiling - f.Lo.Ceiling) + 1L;
                shafts.Add(new CavePiece(CavePieceKind.Shaft, s.Evaluate, @base: s.EvaluateBase, facets: s.Facets, axis: DartList<(double, double, double)>.Of(new (double, double, double)[]
                {
                    f.At,
                    _add(f.At, _scale(upAt, rise)),
                }), up: upAt, probes: D.Build(new DartList<(double, double, double)>(), l12_ =>
                {
                    for (double t = 0.0; t <= rise; t += 1L)
                    {
                        l12_.Add(_add(f.At, _scale(upAt, t - 0.6)));
                    }
                }), lateral: s.Reach + FacetMargin, above: FacetMargin, below: FacetMargin));
                // Junto al pozo, la bajada entre los dos niveles: quien cae por el
                // pozo vuelve a subir caminando (§7).
                var link = _levelRamp(f.Lo, f.Hi, f.ALo, id + 32);
                if (link is not null)
                {
                    links.Add(link);
                }
            }
            // Si ningún pozo de este par la tuvo, otra galería de abajo hacia
            // otra de arriba: entre dos niveles con pozo siempre hay por dónde
            // volver a subir.
            if (shafts.IsNotEmpty && links.IsEmpty)
            {
                foreach (var l in lower)
                {
                    foreach (var u in upper)
                    {
                        var link = _levelRamp(l.Gallery, u.Gallery, 0.0, id + 48);
                        if (link is not null)
                        {
                            links.Add(link);
                            goto searchBreak;
                        }
                    }
                    searchContinue: ;
                }
                searchBreak: ;
            }
            // Un pozo sin bajada entre sus niveles es una trampa (no se sube
            // caminando): no va.
            if (links.IsEmpty)
            {
                ShaftsDropped += shafts.Length;
                continue;
            }
            var o13_ = Pieces;
            o13_.AddAll(shafts);
            o13_.AddAll(links);
            LevelRamps += links.Length;
        }
    }

    /// <summary>
    /// La bajada recta de [CaveRamp.slopeDeg]° del piso de [lo] al piso de
    /// [hi], cerca de donde se cruzan en planta ([aLo] en la de abajo).
    ///
    /// Sale **de costado**, desde la pared de [lo] (de frente o girada
    /// hasta 60°, [rampTurns]): así su piso es roca desde el arranque. Una que
    /// siguiera a lo largo de [lo] tendría aire bajo su piso (el de la
    /// galería) y quedaba como una ranura en el techo, 4 u sobre los pies.
    /// Arriba llega al piso de [hi], a ≤ 30 % del ancho de su eje. Se
    /// busca por toda [lo], desde el pozo hacia las puntas; de las que
    /// entran, la que arranca más cerca del pozo. Null si ninguna.
    /// </summary>
    public CavePiece _levelRamp(PhreaticGallery lo, PhreaticGallery hi, double aLo, long id)
    {
        const double sl = 0.6108652381980153;
        ((double, double, double) Heading, double Len, double Score, (double, double, double) Start, (double, double, double) Up)? best = default;
        // Las salidas: de costado (desde la pared, a lo largo de [lo]) y por
        // las dos puntas (a lo largo, hacia afuera, como las bajadas de las
        // bocas).
        double tipA = (lo.Length / 2L) - TipInset;
        var exits = D.Build(new DartList<(double A, double Sgn, bool Tip)>(), l14_ =>
        {
            for (double da = 0.0; da <= lo.Length; da += 2L)
            {
                foreach (double a in DartSet<double>.Of(new double[] { aLo + da, aLo - da }))
                {
                    if (System.Math.Abs(a) <= (lo.Length / 2L) - RampMargin)
                    {
                        foreach (double sgn in DartList<double>.Unmodifiable(new double[] { 1.0, -1.0 }))
                        {
                            l14_.Add((A: a, Sgn: sgn, Tip: false));
                        }
                    }
                }
            }
            l14_.Add((A: tipA, Sgn: 1.0, Tip: true));
            l14_.Add((A: -tipA, Sgn: -1.0, Tip: true));
        });
        foreach ((double A, double Sgn, bool Tip) x in exits)
        {
            double a = x.A;
            double sgn = x.Sgn;
            double da = System.Math.Abs((a - aLo));
            // Ya hay una más cerca del pozo que todo lo que queda (las de
            // costado van de cerca a lejos).
            if ((best is not null) && (!x.Tip) && best.Value.Score < da)
            {
                continue;
            }
            {
                double w = 0.5 * lo.WidthAt(a + (lo.Length / 2L));
                {
                    ((double, double, double) P, (double, double, double) Side, (double, double, double) Tangent) c = lo.OnCurve(a, 0.0, lo.FloorAt(a));
                    (double, double, double) floor = lo.PointAt(a, lo.MeanderAt(a), lo.FloorAt(a));
                    (double, double, double) upB = _unit(floor);
                    // La dirección de salida, horizontal: de costado, o la tangente
                    // hacia afuera en una punta.
                    (double, double, double) side = _scale(x.Tip ? c.Tangent : c.Side, sgn);
                    side = _unit(_sub(side, _scale(upB, _dot(side, upB))));
                    (double, double, double) fwd = _unit(_cross(upB, side));
                    (double, double, double) wall = x.Tip ? floor : _add(floor, _scale(side, 0.8 * w));
                    foreach (double turn in RampTurns)
                    {
                        (double, double, double) heading = _add(_scale(side, System.Math.Cos(turn)), _scale(fwd, System.Math.Sin(turn)));
                        // La subida: hasta el piso de [hi] sobre la punta (3 vueltas).
                        double rise = System.Math.Abs((hi.Ceiling - lo.Ceiling));
                        (double, double, double)? top = default;
                        for (long it = 0; it < 3; it++)
                        {
                            double run = rise / System.Math.Tan(sl);
                            (double, double, double) e = _add(_add(wall, _scale(heading, run)), _scale(upB, rise));
                            // Descarte barato (sin el Newton): lejos del eje de [hi] en
                            // planta o pasada su punta.
                            (double A, double B) l0 = hi.Plan(e.Item1, e.Item2, e.Item3);
                            if (System.Math.Abs(l0.A) > (hi.Length / 2L) || System.Math.Abs((l0.B - hi.MeanderAt(l0.A))) > hi.BaseWidth * 1.5)
                            {
                                top = null;
                                break;
                            }
                            (double A, double B, (double Along, double Lateral) Nearest, double T) at = hi.Coords(e.Item1, e.Item2, e.Item3);
                            double x2 = at.Nearest.Along;
                            if (System.Math.Abs(x2) > (hi.Length / 2L) - RampMargin || System.Math.Abs(at.Nearest.Lateral) > 0.3 * hi.WidthAt(x2 + (hi.Length / 2L)))
                            {
                                top = null;
                                break;
                            }
                            // Cuánto le falta (o sobra) para el piso de [hi].
                            rise += hi.FloorAt(x2) - at.T;
                            top = e;
                        }
                        if ((top is null) || rise < 4L)
                        {
                            continue;
                        }
                        double score = da + 0.5 * System.Math.Abs(turn);
                        if ((best is not null) && best.Value.Score <= score)
                        {
                            continue;
                        }
                        best = (Heading: heading, Len: (rise / System.Math.Sin(sl)) + LevelOvershoot, Score: score, Start: _add(wall, _scale(upB, CaveRamp.FloorBelow)), Up: upB);
                    }
                }
            }
        }
        if (best is null)
        {
            return null;
        }
        (double, double, double) end = _add(best.Value.Start, _scale(best.Value.Heading, best.Value.Len));
        if ((!_inside(_unit(best.Value.Start), best.Value.Up)) || (!_inside(_unit(end), best.Value.Up)))
        {
            return null;
        }
        var ramp = new CaveRamp(Geology, best.Value.Start, best.Value.Heading, best.Value.Up, best.Value.Len, id: id);
        long n = System.Math.Max(1L, D.Ceil((best.Value.Len / CavePiece.BoundStep)));
        const double reach = 4.4;
        return new CavePiece(CavePieceKind.Ramp, ramp.Evaluate, @base: ramp.EvaluateBase, facets: ramp.Facets, axis: D.Build(new DartList<(double, double, double)>(), l15_ =>
        {
            for (long i = 0; i <= n; i++)
            {
                l15_.Add(_add(best.Value.Start, _scale(ramp.Dir, (best.Value.Len * i) / n)));
            }
        }), up: best.Value.Up, probes: D.Build(new DartList<(double, double, double)>(), l16_ =>
        {
            for (double t = 0.0; t <= best.Value.Len; t += 1L)
            {
                l16_.Add(_add(best.Value.Start, _scale(ramp.Dir, t)));
            }
        }), lateral: reach, above: reach, below: reach);
    }

    public static double _dist((double, double, double) a, (double, double, double) b)
    {
        double dx = a.Item1 - b.Item1;
        double dy = a.Item2 - b.Item2;
        double dz = a.Item3 - b.Item3;
        return System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
    }

    public void _addGallery((double, double, double) o, double length, long id, (double, double, double)? heading, CavePieceKind kind, System.Func<double, double, double, double> ground)
    {
        // La hondura del techo en todo el eje: donde se sale de
        // [minCover]–[maxDepth], se acorta desde ese lado (queda el tramo del
        // medio que entra), o se saca si queda menos de [minLength].
        var gal = new PhreaticGallery(Geology, o.Item1, o.Item2, o.Item3, length: length, id: id, direction: heading);
        bool ok(double a)
        {
            (double, double, double) p = gal.PointAt(a, gal.MeanderAt(a), 0.0);
            double r = System.Math.Sqrt(_dot(p, p));
            double gr = ground(p.Item1 / r, p.Item2 / r, p.Item3 / r);
            return gr - r >= MinCover && gr - r <= MaxDepth;
        }
        if (!ok(0.0))
        {
            Dropped++;
            return;
        }
        double lo = 0.0;
        double hi = 0.0;
        while (hi < (length / 2L) && ok(hi + 3L))
        {
            hi += 3L;
        }
        while (lo > ((-length) / 2L) && ok(lo - 3L))
        {
            lo -= 3L;
        }
        if (hi - lo < length - 6L)
        {
            if (hi - lo < MinLength)
            {
                Dropped++;
                return;
            }
            // El medio del tramo que entra, corrido sobre el eje.
            (double, double, double) m = gal.PointAt((lo + hi) / 2L, gal.MeanderAt((lo + hi) / 2L), 0.0);
            (double, double, double) c = gal.PointAt(0.0, 0.0, 0.0);
            (double, double, double) shifted = (o.Item1 + m.Item1 - c.Item1, o.Item2 + m.Item2 - c.Item2, o.Item3 + m.Item3 - c.Item3);
            gal = new PhreaticGallery(Geology, shifted.Item1, shifted.Item2, shifted.Item3, length: hi - lo, id: id, direction: heading);
            Shortened++;
        }
        // El alcance: medio ancho (con el 25 % que cambia y la erosión de
        // las láminas), el alto del tubo y el margen de las facetas.
        double lat = 0.5 * gal.BaseWidth * 1.25 + FacetMargin;
        double below = 0.75 * gal.Ratio * gal.BaseWidth * 1.25 + FacetMargin;
        switch (kind)
        {
            case var c17_ when c17_ == CavePieceKind.Phreatic:
                Pieces.Add(CavePiece.OfGallery(kind, gal, gal.Evaluate, @base: (a0, a1, a2) => gal.EvaluateBase(a0, a1, a2), facets: gal.Facets, lateral: lat, above: FacetMargin, below: below));
                break;
            case var c18_ when c18_ == CavePieceKind.Keyhole:
                var canyon = new VadoseCanyon(gal, id: id);
                var k = new KeyholeCave(gal, canyon);
                Pieces.Add(CavePiece.OfGallery(kind, gal, k.Evaluate, @base: k.EvaluateBase, facets: k.Facets, lateral: lat + canyon.Amplitude + canyon.HalfWidth, above: FacetMargin, below: below + canyon.Depth + 1L));
                break;
            case var c19_ when c19_ == CavePieceKind.Room:
                var room = new CollapseRoom(gal, id: id);
                var c = new CollapseCave(gal, room);
                (double, double, double) rc = gal.PointAt(room.Center.Item1, room.Center.Item2, 0.0);
                Pieces.Add(CavePiece.OfGallery(kind, gal, c.Evaluate, @base: c.EvaluateBase, facets: c.Facets, lateral: lat, above: FacetMargin, below: below, sphere: (C: rc, R: RoomReach)));
                break;
            case var c20_ when (c20_ == CavePieceKind.Shaft || c20_ == CavePieceKind.Ramp):
                throw new DartArgumentError("un pozo o una bajada no es una galería");
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>
    /// Los pares de piezas cuyo aire se junta (un punto del eje de una, a
    /// 1 u bajo el techo, en el aire de la otra), cuántas piezas quedan
    /// unidas en el grupo más grande, los grupos sueltos y los niveles
    /// (techos distintos).
    /// </summary>
    public (long Groups, long Joined, long Junctions, long Levels) Connectivity()
    {
        long n = Pieces.Length;
        var parent = DartList<long>.Generate(n, (long i) => i);
        long root(long i)
        {
            return (parent[i] == i) ? i : parent[i] = root(parent[i]);
        }
        long junctions = 0;
        for (long i = 0; i < n; i++)
        {
            for (long j = i + 1; j < n; j++)
            {
                bool met = false;
                foreach (var it21_ in DartList<(long, long)>.Of(new (long, long)[] { (i, j), (j, i) }))
                {
                    long x = it21_.Item1;
                    long y = it21_.Item2;
                    foreach ((double, double, double) p in Pieces[x].Probes)
                    {
                        if (met)
                        {
                            break;
                        }
                        if (Pieces[y].BoundDistance(p.Item1, p.Item2, p.Item3) > 0L)
                        {
                            continue;
                        }
                        met = Pieces[y].Base(p.Item1, p.Item2, p.Item3).Distance < 0L;
                    }
                }
                if (met)
                {
                    junctions++;
                    parent[root(i)] = root(j);
                }
            }
        }
        var size = new DartMap<long, long>();
        for (long i = 0; i < n; i++)
        {
            size[root(i)] = (size.Get(root(i)) ?? 0) + 1;
        }
        return (Groups: size.Length, Joined: size.Values.Fold(0L, System.Math.Max), Junctions: junctions, Levels: D.Build(new DartSet<long>(), l22_ =>
        {
            foreach (var p in Pieces)
            {
                if (p.Level is { } t23_) l22_.Add(t23_);
            }
        }).Length);
    }

    /// <summary>
    /// El SDF de la red en (x, y, z) entre [among] (por defecto todas), con
    /// las piezas cuya cápsula queda más lejos que la mejor descartadas.
    /// </summary>
    public (double Distance, GallerySurface Surface) Evaluate(double x, double y, double z, DartList<(long From, CavePiece Piece, long To)> among = null)
    {
        // De la cápsula más cercana a la más lejana: la pieza en cuyo aire
        // está el punto va primero, y su distancia descarta a las demás.
        var list = among ?? D.Build(new DartList<(long From, CavePiece Piece, long To)>(), l24_ =>
        {
            foreach (var p in Pieces)
            {
                l24_.Add((From: 0L, Piece: p, To: p.Axis.Length - 1));
            }
        });
        long n = list.Length;
        if (_order.Length < n)
        {
            _order = DartList<long>.Filled(n * 2, 0L);
            _bound = DartList<double>.Filled(n * 2, 0.0);
        }
        long m = 0;
        for (long i = 0; i < n; i++)
        {
            (long From, CavePiece Piece, long To) c = list[i];
            double b = c.Piece.BoundDistance(x, y, z, c.From, c.To);
            if (b >= Far)
            {
                continue;
            }
            long k = m++;
            while (k > 0 && _bound[k - 1] > b)
            {
                _bound[k] = _bound[k - 1];
                _order[k] = _order[k - 1];
                k--;
            }
            _bound[k] = b;
            _order[k] = i;
        }
        (double Distance, GallerySurface Surface) best = (Distance: Far, Surface: GallerySurface.Wall);
        for (long k = 0; k < m; k++)
        {
            // La cota (0 adentro del alcance) solo descarta lo que no puede
            // ganar: con el punto en el aire de otra pieza, una cuyo alcance lo
            // toca puede dar más aire (en un cruce el mínimo es la unión).
            if (_bound[k] > 0L && _bound[k] >= best.Distance)
            {
                break;
            }
            (double Distance, GallerySurface Surface) e = list[_order[k]].Piece.Evaluate(x, y, z);
            if (e.Distance < best.Distance)
            {
                best = e;
            }
        }
        return best;
    }

    /// <summary>
    /// Las piezas cuyo alcance queda a menos de [margin] de la caja de
    /// centro [c] y semilado [half], con los tramos del eje que la tocan.
    /// Con [margin] ≥ [far] la cota sigue segura: un tramo que no entra
    /// queda a más de [far] de todo punto de la caja, donde no cuenta.
    /// [c] recortada a los tramos que llegan a menos de [half]·√3 +
    /// [margin] de (x, y, z) (null si ninguno): la cota de cada punto de un
    /// ladrillo mira 2–3 tramos en vez de los del trozo entero.
    /// </summary>
    public static (long From, CavePiece Piece, long To)? Narrow((long From, CavePiece Piece, long To) c, double x, double y, double z, double half, double margin = 8.0)
    {
        double r = half * System.Math.Sqrt(3L) + margin;
        var p = c.Piece;
        long from = -1;
        long to = -1;
        for (long i = c.From; i < c.To; i++)
        {
            if (p.BoundDistance(x, y, z, i, i + 1) < r)
            {
                if (from < 0)
                {
                    from = i;
                }
                to = i + 1;
            }
        }
        ((double, double, double) C, double R)? sp = p.Sphere;
        bool inSphere = (sp is not null) && c.From <= 0 && System.Math.Sqrt((x - sp.Value.C.Item1) * (x - sp.Value.C.Item1) + (y - sp.Value.C.Item2) * (y - sp.Value.C.Item2) + (z - sp.Value.C.Item3) * (z - sp.Value.C.Item3)) - sp.Value.R < r;
        if (from < 0 && (!inSphere))
        {
            return null;
        }
        return (From: inSphere ? 0L : from, Piece: p, To: (from < 0) ? 1L : to);
    }

    public DartList<(long From, CavePiece Piece, long To)> PiecesNear((double, double, double) c, double half, double margin = 8.0)
    {
        double r = half * System.Math.Sqrt(3L) + margin;
        DartList<(long From, CavePiece Piece, long To)> @out = new DartList<(long From, CavePiece Piece, long To)>();
        foreach (var p in Pieces)
        {
            long from = -1;
            long to = -1;
            for (long i = 0; i + 1 < p.Axis.Length; i++)
            {
                if (p.BoundDistance(c.Item1, c.Item2, c.Item3, i, i + 1) < r)
                {
                    if (from < 0)
                    {
                        from = i;
                    }
                    to = i + 1;
                }
            }
            ((double, double, double) C, double R)? sp = p.Sphere;
            bool inSphere = (sp is not null) && System.Math.Sqrt(D.Pow(c.Item1 - sp.Value.C.Item1, 2L) + D.Pow(c.Item2 - sp.Value.C.Item2, 2L) + D.Pow(c.Item3 - sp.Value.C.Item3, 2L)) - sp.Value.R < r;
            if (from < 0 && (!inSphere))
            {
                continue;
            }
            // Con la esfera, from = 0 la incluye en boundDistance (un tramo de
            // más no cambia la cota: es un mínimo).
            @out.Add((From: inSphere ? 0L : from, Piece: p, To: (from < 0) ? 1L : to));
        }
        return @out;
    }

    public static double _dot((double, double, double) a, (double, double, double) b)
    {
        return a.Item1 * b.Item1 + a.Item2 * b.Item2 + a.Item3 * b.Item3;
    }

    public static (double, double, double) _sub((double, double, double) a, (double, double, double) b)
    {
        return (a.Item1 - b.Item1, a.Item2 - b.Item2, a.Item3 - b.Item3);
    }

    public static (double, double, double) _add((double, double, double) a, (double, double, double) b)
    {
        return (a.Item1 + b.Item1, a.Item2 + b.Item2, a.Item3 + b.Item3);
    }

    public static (double, double, double) _scale((double, double, double) a, double k)
    {
        return (a.Item1 * k, a.Item2 * k, a.Item3 * k);
    }

    public static (double, double, double) _cross((double, double, double) a, (double, double, double) b)
    {
        return (a.Item2 * b.Item3 - a.Item3 * b.Item2, a.Item3 * b.Item1 - a.Item1 * b.Item3, a.Item1 * b.Item2 - a.Item2 * b.Item1);
    }

    public static (double, double, double) _unit((double, double, double) a)
    {
        double l = System.Math.Sqrt(_dot(a, a));
        return (a.Item1 / l, a.Item2 / l, a.Item3 / l);
    }
}
