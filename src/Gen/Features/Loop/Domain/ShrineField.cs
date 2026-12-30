// Traducido de features/loop/domain/shrine_field.dart.
#nullable disable
namespace Worldloom.Features.Loop.Domain;


/// <summary>Qué lugar eligió un santuario (`santuarios_y_mazmorras.md` §2.1).</summary>
public sealed partial class ShrineKind : DartEnum
{
    /// <summary>Lo más alto de los alrededores.</summary>
    public static readonly ShrineKind Cima = new("cima", 0);
    /// <summary>A la orilla del agua, o en una isla.</summary>
    public static readonly ShrineKind Orilla = new("orilla", 1);
    /// <summary>Al filo de una bajada grande.</summary>
    public static readonly ShrineKind Borde = new("borde", 2);
    /// <summary>Donde no hay nada de eso (y el del inicio).</summary>
    public static readonly ShrineKind Llano = new("llano", 3);
    /// <summary>En el fondo, frente a la costa: se llega nadando o buceando.</summary>
    public static readonly ShrineKind Agua = new("agua", 4);

    public static readonly DartList<ShrineKind> Values = DartList<ShrineKind>.Unmodifiable(new ShrineKind[] { Cima, Orilla, Borde, Llano, Agua });

    private ShrineKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// El arco de salida de una pista: un anillo de [radius] u con
/// centro [center] y eje [axis] (unitario, el sentido de paso).
/// </summary>
public partial class ShrineGate
{
    public readonly Vector3 Center;
    public readonly Vector3 Axis;
    public readonly double Radius;
    /// <summary>El suelo bajo el aro (de ahí baja su hilo de luz).</summary>
    public readonly Vector3 Ground;

    public ShrineGate(Vector3 center, Vector3 axis, double radius, Vector3 ground = null)
    {
        this.Center = center;
        this.Axis = axis;
        this.Radius = radius;
        this.Ground = ground;
    }

    /// <summary>
    /// Si el tramo de [from] a [to] atraviesa el anillo: corta su plano a
    /// menos de [radius] + [slack] del centro. Sirve igual a 300 u/s que
    /// caminando (no depende de cuántos cuadros tarde).
    /// </summary>
    public bool Crossed(Vector3 from, Vector3 to, double slack = 1.0)
    {
        double a = (from - Center).Dot(Axis);
        double b = (to - Center).Dot(Axis);
        if (a == b)
        {
            return false;
        }
        if ((a > 0L && b > 0L) || (a < 0L && b < 0L))
        {
            return false;
        }
        double t = a / (a - b);
        var hit = from + ((to - from) * t);
        double reach = Radius + slack;
        return hit.DistanceToSquared(Center) <= reach * reach;
    }
}

/// <summary>
/// Un santuario del planeta: un pedestal de piedra en un lugar que llama la
/// atención. Llegar lo despierta.
/// </summary>
public partial class Shrine
{
    /// <summary>A cuánto del pie ya llegaste (u): junto al pedestal, también montado.</summary>
    public const double Reach = 5.5;
    /// <summary>En los de agua, cuánto sobre el mar todavía cuenta.</summary>
    public const double OverSea = 3.0;
    public readonly long Id;
    public readonly ShrineKind Kind;
    /// <summary>El pie del pedestal, en el suelo (o en el fondo del mar).</summary>
    public readonly Vector3 Position;

    public Shrine(long id, ShrineKind kind, Vector3 position)
    {
        this.Id = id;
        this.Kind = kind;
        this.Position = position;
    }

    /// <summary>
    /// Si yendo de [from] a [to] llegaste. No depende de la rapidez ni de los
    /// cuadros. Los de agua valen desde arriba: basta nadar hasta su luz.
    /// </summary>
    public bool Reached(Vector3 from, Vector3 to, double seaRadius)
    {
        Vector3 foot = (Kind == ShrineKind.Agua) ? Position.Normalized() * D.Clamp((double)to.Length, Position.Length, seaRadius + OverSea) : Position;
        var d = to - from;
        double l2 = d.Length2;
        double t = (l2 < 1e-12) ? 0.0 : D.Clamp((double)((foot - from).Dot(d) / l2), 0.0, 1.0);
        return (from + (d * t)).DistanceToSquared(foot) <= Reach * Reach;
    }
}

/// <summary>
/// El pedestal como **suelo firme** (`coop_loop.md` §4.2): arriba es un
/// disco plano de [radius] u a [top] u del pie; el costado choca solo
/// hasta [sideTop] (más bajo que el piso, así no empuja ni hace resbalar
/// a quien está parado encima).
/// </summary>
public static partial class ShrinePedestal
{
    public const double Top = 0.9;
    public const double Radius = 2.6;
    public const double SideTop = 0.5;
    public const double SideRadius = 3.2;
    /// <summary>
    /// Cuánto por debajo del piso todavía cuenta como «encima» (un salto
    /// que llega al borde se para).
    /// </summary>
    public const double Below = 0.35;

    /// <summary>Distancia de [p] al eje del pedestal y su altura sobre el pie.</summary>
    public static (double, double) _local(Shrine s, Vector3 p)
    {
        var up = s.Position.Normalized();
        var rel = p - s.Position;
        double h = rel.Dot(up);
        return ((rel - (up * h)).Length, h);
    }

    /// <summary>Si [p] va sobre el piso del pedestal.</summary>
    public static bool Above(Shrine s, Vector3 p)
    {
        var (r, h) = _local(s, p);
        return r <= Radius && h >= Top - Below;
    }

    /// <summary>
    /// Radio (desde el centro del planeta) del piso en la dirección [dir],
    /// o null fuera del disco. Un plano de verdad: sin pendiente falsa.
    /// </summary>
    public static double? FloorAt(Shrine s, Vector3 dir)
    {
        var up = s.Position.Normalized();
        double c = dir.Dot(up);
        if (c <= 0L)
        {
            return null;
        }
        double plane = s.Position.Length + Top;
        double t = plane / c;
        // dónde la recta del centro corta el plano
        var (r, _) = _local(s, dir * t);
        return (r <= Radius) ? (double?)(t) : (double?)(null);
    }
}

/// <summary>
/// Pasa entre el mundo y el marco de un nodo girado con
/// `Quaternion.fromTwoVectors(Y, up)` (`Node.rotation`).
///
/// Ojo: en vector_math `Quaternion.rotated` gira **al revés** que la
/// matriz que usa el motor (`Matrix4.compose`); por eso los aros salían
/// en otro lado (bajo tierra o lejos) y pasar por los que se veían no
/// contaba. Aquí todo va por la matriz.
/// </summary>
public static partial class ShrineFrame
{

    public static Matrix3 _m(Vector3 up)
    {
        return Quaternion.FromTwoVectors(Vector3.Create(0.0, 1.0, 0.0), up).AsRotationMatrix();
    }

    /// <summary>Un desplazamiento del mundo [d] al marco del nodo (Y = [up]).</summary>
    public static Vector3 ToLocal(Vector3 d, Vector3 up)
    {
        return _m(up).Transposed().Transformed(d);
    }

    /// <summary>Del marco del nodo al mundo.</summary>
    public static Vector3 ToWorld(Vector3 l, Vector3 up)
    {
        return _m(up).Transformed(l);
    }
}

/// <summary>
/// Los anillos de piedra que flotan sobre cada santuario
/// (`santuarios_y_mazmorras.md` §1.1): su silueta se ve desde lejos.
/// </summary>
public static partial class ShrineRings
{
    /// <summary>Alto del centro sobre el pie, y radio y grosor de cada anillo (u).</summary>
    public const double Height = 40.0;
    public const double Outer = 24.0;
    public const double OuterThick = 3.6;
    public const long OuterBlocks = 19;
    public const double Inner = 15.0;
    public const double InnerThick = 2.3;
    public const long InnerBlocks = 13;
    /// <summary>Lo que giran dormidos (rad/s); despiertos se acuestan y giran más.</summary>
    public const double Spin = 0.1;
    /// <summary>Lo que giran dormidos (rad/s); despiertos se acuestan y giran más.</summary>
    public const double AwakeSpin = 0.32;
    /// <summary>Inclinación de cada uno dormido (rad): cruzados como un astrolabio.</summary>
    public const double OuterTilt = 1.15;
    /// <summary>Inclinación de cada uno dormido (rad): cruzados como un astrolabio.</summary>
    public const double InnerTilt = -0.75;
}

/// <summary>
/// Los santuarios del planeta, por celdas de [cell] u y sin guardar nada:
/// la misma semilla da los mismos. En cada celda se prueban lugares y gana
/// el que más llama la atención; la semilla decide qué clase prefiere cada
/// celda, para que no salgan todos en cimas.
/// </summary>
public partial class ShrineField
{
    public const long HomeCell = 127;
    public const double HomeClear = 500.0;
    /// <summary>El círculo que tiene que ser caminable en el del inicio.</summary>
    public const double GroundRing = 14.0;
    /// <summary>Pendiente máxima bajo el pedestal (alto por u recorrida).</summary>
    public const double MaxSlope = 0.45;
    /// <summary>Qué tan lejos se mira alrededor de un lugar para juzgarlo.</summary>
    public const double NearRing = 40.0;
    /// <summary>Qué tan lejos se mira alrededor de un lugar para juzgarlo.</summary>
    public const double FarRing = 140.0;
    /// <summary>Los de agua: el fondo queda entre estos (la costa, no el mar abierto).</summary>
    public const double MinDepth = 6.0;
    /// <summary>Los de agua: el fondo queda entre estos (la costa, no el mar abierto).</summary>
    public const double MaxDepth = 60.0;
    /// <summary>
    /// El fondo del mar (`FlightWorld.floorRadius`): con él hay santuarios
    /// de agua en la costa; sin él, no.
    /// </summary>
    public readonly System.Func<Vector3, double> Seabed;
    /// <summary>
    /// Si [Shrine.position] quedaría en el fondo de un lago (null: no se
    /// pregunta).
    /// </summary>
    public readonly System.Func<Vector3, bool> Drowned;
    /// <summary>
    /// El pie del santuario del inicio (`HomeShrine.of`), o null: uno más,
    /// fuera de las celdas, con una celda que el planeta no usa.
    /// </summary>
    public readonly Vector3 HomeSpot;
    public readonly long Seed;
    public readonly double SeaRadius;
    public readonly System.Func<Vector3, double> SurfaceRadius;
    public readonly double Cell;
    /// <summary>
    /// Lugares que se prueban por celda y cuántos de los secos se miran a
    /// fondo.
    /// </summary>
    public readonly long Samples;
    /// <summary>
    /// Lugares que se prueban por celda y cuántos de los secos se miran a
    /// fondo.
    /// </summary>
    public readonly long Judged;
    public readonly DartMap<long, Shrine> _cache = new DartMap<long, Shrine>();

    public ShrineField(long seed, double seaRadius, System.Func<Vector3, double> surfaceRadius, double cell = 1500.0, long samples = 42, long judged = 16, System.Func<Vector3, double> seabed = null, System.Func<Vector3, bool> drowned = null, Vector3 homeSpot = null)
    {
        this.Seed = seed;
        this.SeaRadius = seaRadius;
        this.SurfaceRadius = surfaceRadius;
        this.Cell = cell;
        this.Samples = samples;
        this.Judged = judged;
        this.Seabed = seabed;
        this.Drowned = drowned;
        this.HomeSpot = homeSpot;
    }

    public static long IdOf(long x, long y, long z)
    {
        return ((D.Shl((x + 128), 16)) | (D.Shl((y + 128), 8))) | (z + 128);
    }

    /// <summary>El santuario de este [id] ([idOf] al revés), o null si no existe.</summary>
    public Shrine ById(long id)
    {
        return At((D.Shr(id, 16)) - 128, ((D.Shr(id, 8)) & 255) - 128, (id & 255) - 128);
    }

    /// <summary>Los santuarios a menos de [radius] de [p].</summary>
    public DartList<Shrine> Near(Vector3 p, double radius)
    {
        DartList<Shrine> @out = new DartList<Shrine>();
        double r2 = radius * radius;
        long lx = D.Floor(((p.X - radius) / Cell));
        long hx = D.Floor(((p.X + radius) / Cell));
        long ly = D.Floor(((p.Y - radius) / Cell));
        long hy = D.Floor(((p.Y + radius) / Cell));
        long lz = D.Floor(((p.Z - radius) / Cell));
        long hz = D.Floor(((p.Z + radius) / Cell));
        for (long x = lx; x <= hx; x++)
        {
            for (long y = ly; y <= hy; y++)
            {
                for (long z = lz; z <= hz; z++)
                {
                    var s = At(x, y, z);
                    if ((s is not null) && s.Position.DistanceToSquared(p) <= r2)
                    {
                        @out.Add(s);
                    }
                }
            }
        }
        if (HomeSpot is var s1_ && s1_ is { } t2_ && t2_ is var h && (h.DistanceToSquared(p) <= r2))
        {
            var s = At(HomeCell, HomeCell, HomeCell);
            if (s is not null)
            {
                @out.Add(s);
            }
        }
        return @out;
    }

    public Shrine At(long x, long y, long z)
    {
        long id = IdOf(x, y, z);
        if ((x == HomeCell) && (y == HomeCell) && (z == HomeCell))
        {
            return _cache.PutIfAbsent(id, () => (HomeSpot is null) ? (Shrine)(null) : (Shrine)(new Shrine(id: id, kind: ShrineKind.Llano, position: HomeSpot)));
        }
        return _cache.PutIfAbsent(id, () => _build(x, y, z, id));
    }

    public Shrine _build(long x, long y, long z, long id)
    {
        var c = Vector3.Create((x + 0.5) * Cell, (y + 0.5) * Cell, (z + 0.5) * Cell);
        double r = c.Length;
        if (r < SeaRadius - Cell || r > SeaRadius + Cell)
        {
            return null;
        }
        DartList<Vector3> spots = new DartList<Vector3>();
        DartList<Vector3> sea = new DartList<Vector3>();
        long h = _hash(x, y, z);
        var likes = ShrineKind.Values[D.Mod((D.Shr(h, 4)), 3)];
        for (long i = 0; i < Samples; i++)
        {
            h = _next(h);
            double ox = _unit(h) - 0.5;
            h = _next(h);
            double oy = _unit(h) - 0.5;
            h = _next(h);
            double oz = _unit(h) - 0.5;
            var dir = (c + (Vector3.Create(ox, oy, oz) * Cell)).Normalized();
            var pos = dir * SurfaceRadius(dir);
            bool inCell = (D.Floor((pos.X / Cell)) == x) && (D.Floor((pos.Y / Cell)) == y) && (D.Floor((pos.Z / Cell)) == z);
            if (inCell)
            {
                spots.Add(pos);
            }
            var wet = dir * SeaRadius;
            if ((D.Floor((wet.X / Cell)) == x) && (D.Floor((wet.Y / Cell)) == y) && (D.Floor((wet.Z / Cell)) == z))
            {
                sea.Add(dir);
            }
        }
        return _bestSpot(id, spots, likes, (Vector3 p) =>
        {
            return (D.Floor((p.X / Cell)) == x) && (D.Floor((p.Y / Cell)) == y) && (D.Floor((p.Z / Cell)) == z);
        }) ?? _waterShrine(id, sea);
    }

    /// <summary>El lugar que más llama la atención entre [spots]; null sin tierra.</summary>
    public Shrine _bestSpot(long id, DartList<Vector3> spots, ShrineKind likes, System.Func<Vector3, bool> inCell)
    {
        Vector3 best = default;
        Vector3 high = default;
        var kind = ShrineKind.Llano;
        double bestScore = -1.0;
        long seen = 0;
        foreach (var p in spots)
        {
            if (p.Length < SeaRadius + 2L)
            {
                continue;
            }
            // El del inicio va solo: otro al lado le quita la gracia.
            if (HomeSpot is var s3_ && s3_ is { } t4_ && t4_ is var h && (h.DistanceTo(p) < HomeClear))
            {
                continue;
            }
            if ((++seen) > Judged)
            {
                break;
            }
            var (k, score) = _judge(p, likes);
            if (score > bestScore)
            {
                bestScore = score;
                best = p;
                kind = k;
            }
            if ((high is null) || p.Length2 > high.Length2)
            {
                high = p;
            }
        }
        // Donde se prefieren cimas, se sube hasta la punta desde lo más alto.
        if ((high is not null) && (likes == ShrineKind.Cima))
        {
            var top = _uphill(high, inCell);
            var (k, score) = _judge(top, likes);
            if (score > bestScore)
            {
                best = top;
                kind = k;
            }
        }
        return (best is null) ? (Shrine)(null) : (Shrine)(new Shrine(id: id, kind: kind, position: best));
    }

    /// <summary>Sube desde [p] a pasos cada vez más cortos, sin salir de la celda.</summary>
    public Vector3 _uphill(Vector3 p, System.Func<Vector3, bool> inCell)
    {
        var at = p;
        foreach (double step in DartList<double>.Unmodifiable(new double[] { 60.0, 60.0, 25.0, 10.0 }))
        {
            var (side, other) = _tangents(at.Normalized());
            var top = at;
            for (long k = 0; k < 6; k++)
            {
                double a = (k * System.Math.PI) / 3L;
                var q = _onGround(at + (((side * System.Math.Cos(a)) + (other * System.Math.Sin(a))) * step));
                if (q.Length2 > top.Length2 && inCell(q))
                {
                    top = q;
                }
            }
            at = top;
        }
        return at;
    }

    /// <summary>Qué clase de lugar es [p] y cuánto llama la atención (0..~1,5).</summary>
    public (ShrineKind, double) _judge(Vector3 p, ShrineKind likes)
    {
        var up = p.Normalized();
        var (side, other) = _tangents(up);
        double g = p.Length;
        if ((Drowned is { } t5_ ? t5_(up) : default(bool?)) ?? false)
        {
            return (ShrineKind.Llano, 0.0);
        }
        double at(double a, double r)
        {
            return SurfaceRadius((p + (((side * System.Math.Cos(a)) + (other * System.Math.Sin(a))) * r)).Normalized());
        }
        double steep = 0.0;
        for (long k = 0; k < 4; k++)
        {
            steep = System.Math.Max(steep, System.Math.Abs((at((k * System.Math.PI) / 2L, 5.0) - g)) / 5L);
        }
        // Muy inclinado, el pedestal quedaría en el aire: solo si no hay otro.
        if (steep > MaxSlope)
        {
            return (ShrineKind.Llano, 0.01 / (1L + steep));
        }
        long wet = 0;
        long higher = 0;
        double rise = 0.0;
        double drop = 0.0;
        for (long k = 0; k < 8; k++)
        {
            foreach (double r in DartList<double>.Unmodifiable(new double[] { NearRing, FarRing }))
            {
                double o = at(((k * System.Math.PI) / 4L) + 0.2, r);
                // La superficie no baja del mar: a su nivel es agua.
                if (o <= SeaRadius + 0.3)
                {
                    wet++;
                }
                double d = g - System.Math.Max(o, SeaRadius);
                if (d < 0L)
                {
                    higher++;
                }
                if (r == FarRing)
                {
                    rise += d / 8L;
                }
                if (r == NearRing)
                {
                    drop = System.Math.Max(drop, d);
                }
            }
        }
        double liked(ShrineKind k, double s)
        {
            return (k == likes) ? s * 1.5 : s;
        }
        var options = DartList<(ShrineKind, double)>.Of(new (ShrineKind, double)[]
        {
            (ShrineKind.Cima, (higher > 1) ? 0.0 : liked(ShrineKind.Cima, D.Clamp((double)(rise / 18L), 0.0, 1.0))),
            (ShrineKind.Orilla, (wet < 4 || g > SeaRadius + 15L) ? 0.0 : liked(ShrineKind.Orilla, 0.12 + ((double)wet / 32))),
            (ShrineKind.Borde, (drop < 12L) ? 0.0 : liked(ShrineKind.Borde, D.Clamp((double)(drop / 28L), 0.0, 1.0))),
            (ShrineKind.Llano, 0.15 - steep * 0.2),
        });
        options.Sort(((ShrineKind, double) a, (ShrineKind, double) b) => D.Compare(b.Item2, a.Item2));
        return (((ShrineKind, double))(object)options.First);
    }

    /// <summary>
    /// En la costa (celdas sin tierra alta): el primer lugar donde el fondo
    /// queda entre [minDepth] y [maxDepth] bajo el pie.
    /// </summary>
    public Shrine _waterShrine(long id, DartList<Vector3> dirs)
    {
        System.Func<Vector3, double> floor = Seabed;
        if (floor is null)
        {
            return null;
        }
        double depth(Vector3 d)
        {
            return SeaRadius - floor(d);
        }
        foreach (var dir in dirs)
        {
            double d0 = depth(dir);
            if (d0 < MinDepth || d0 > MaxDepth)
            {
                continue;
            }
            return new Shrine(id: id, kind: ShrineKind.Agua, position: dir * floor(dir));
        }
        return null;
    }

    /// <summary>Ejes del plano tangente en [up] (fijos por dirección).</summary>
    public static (Vector3, Vector3) _tangents(Vector3 up)
    {
        var side = up.Cross(Vector3.Create(0.3, 1.0, 0.2)).Normalized();
        return (side, up.Cross(side));
    }

    public Vector3 _onGround(Vector3 p)
    {
        var d = p.Normalized();
        return d * SurfaceRadius(d);
    }

    /// <summary>
    /// La pendiente más fuerte de ir de [p] al círculo de las puertas y
    /// recorrerlo, o null si toca el agua ([wet]).
    /// </summary>
    public static double? RingSlope(Vector3 p, System.Func<Vector3, double> surface, System.Func<Vector3, bool> wet)
    {
        const long steps = 12;
        var (side, other) = _tangents(p.Normalized());
        double worst = 0.0;
        double prev = p.Length;
        for (long i = 0; i <= steps; i++)
        {
            double a = ((double)i / steps) * 2L * System.Math.PI;
            var d = (p + (((side * System.Math.Cos(a)) + (other * System.Math.Sin(a))) * GroundRing)).Normalized();
            if (wet(d))
            {
                return null;
            }
            double g = surface(d);
            double from = (i == 0) ? p.Length : prev;
            double run = (i == 0) ? GroundRing : (2L * System.Math.PI * GroundRing) / steps;
            worst = System.Math.Max(worst, System.Math.Abs((g - from)) / run);
            prev = g;
        }
        return worst;
    }

    public long _hash(long x, long y, long z)
    {
        long h = Seed * 2654435761L + x * 40503 + y * 2246822519L + z * 3266489917L;
        h = (h ^ (D.Shr(h, 15))) & 0x7fffffff;
        return (h == 0) ? 1L : h;
    }

    public static long _next(long h)
    {
        return (h * 1103515245 + 12345) & 0x7fffffff;
    }

    public static double _unit(long h)
    {
        return (double)(D.Mod(h, 1000003)) / 1000003;
    }
}
