// Traducido de features/race/data/gate_meshes.dart.
#nullable disable
namespace Worldloom.Features.Race.Data;


/// <summary>
/// Mallas facetadas de las carreras de tierra y agua y de las arenas
/// (`carreras_tierra_agua.md` §1, §3, §6). Marco local: y arriba, z hacia
/// donde va el circuito (la normal de la puerta), x de costado. El origen
/// es el suelo (o el agua) bajo el centro.
/// </summary>
public static partial class GateMeshes
{
    public static readonly Vector3 _stone = Vector3.Create(0.62, 0.6, 0.55);
    public static readonly Vector3 _stoneDark = Vector3.Create(0.48, 0.47, 0.44);
    public static readonly Vector3 _moss = Vector3.Create(0.42, 0.52, 0.3);
    public static readonly Vector3 _wood = Vector3.Create(0.62, 0.43, 0.26);
    public static readonly Vector3 _woodDark = Vector3.Create(0.42, 0.29, 0.17);
    public static readonly Vector3 _buoy = Vector3.Create(0.92, 0.42, 0.26);
    public static readonly Vector3 _white = Vector3.Create(0.95, 0.93, 0.88);
    public static readonly Vector3 _gold = Vector3.Create(1.0, 0.78, 0.3);
    /// <summary>Medio ancho del arco (u): el aro que cuenta mide 4,5 × 1,3.</summary>
    public const double ArchHalf = 4.8;

    /// <summary>
    /// Arco de piedra: dos menhires y un dintel (~120 triángulos). El
    /// centro de la puerta queda a [lift] u del suelo.
    /// </summary>
    public static MeshArraysOfMeshArrays Arch(double lift = 1.6, long seed = 0)
    {
        var b = new MeshBuilder();
        // El dintel va sobre el aro dorado (radio 4,5) que marca la próxima.
        double top = lift + 4.9;
        foreach (double s in DartList<double>.Unmodifiable(new double[] { -1.0, 1.0 }))
        {
            _rock(b, Vector3.Create(s * ArchHalf, -0.6, 0.0), Vector3.Create(1.1, top + 0.6, 1.0), _stone, seed + ((s > 0L) ? 1L : 2L), taper: 0.75);
            // Una piedra chica al pie.
            _rock(b, Vector3.Create(s * (ArchHalf + 1.1), -0.3, 0.6), Vector3.Create(0.7, 0.8, 0.7), _stoneDark, seed + ((s > 0L) ? 3L : 4L));
        }
        _rock(b, Vector3.Create(0.0, top, 0.0), Vector3.Create(ArchHalf * 2L + 1.6, 0.9, 1.2), _stone, seed + 5);
        // Musgo encima del dintel.
        _rock(b, Vector3.Create(-1.2, top + 0.85, 0.0), Vector3.Create(3.2, 0.18, 1.0), _moss, seed + 6);
        return b.Build();
    }

    /// <summary>
    /// Par de boyas con una cinta de luz entre ellas (~80 triángulos). El
    /// origen está en el agua.
    /// </summary>
    public static MeshArraysOfMeshArrays Buoys(long seed = 0)
    {
        var b = new MeshBuilder();
        foreach (double s in DartList<double>.Unmodifiable(new double[] { -1.0, 1.0 }))
        {
            double x = s * ArchHalf;
            _cone(b, Vector3.Create(x, -0.6, 0.0), 0.9, 0.5, 1.6, 7L, _buoy);
            _cone(b, Vector3.Create(x, 1.0, 0.0), 0.5, 0.15, 1.2, 7L, _white);
        }
        // La cinta, alta y fina: brilla con el material.
        _box(b, Vector3.Create(0.0, 2.3, 0.0), Vector3.Create(ArchHalf * 2L, 0.25, 0.08), _gold);
        return b.Build();
    }

    /// <summary>Poste de salida: un tronco con banderín.</summary>
    public static MeshArraysOfMeshArrays Post()
    {
        var b = new MeshBuilder();
        _cone(b, Vector3.Create(0.0, -0.4, 0.0), 0.22, 0.18, 3.6, 6L, _wood);
        _box(b, Vector3.Create(0.55, 2.8, 0.0), Vector3.Create(1.0, 0.6, 0.05), _buoy);
        _rock(b, Vector3.Create(0.0, -0.2, 0.0), Vector3.Create(0.9, 0.5, 0.9), _stoneDark, 11L);
        return b.Build();
    }

    /// <summary>Muelle: tablas sobre pilotes que entran al agua por z.</summary>
    public static MeshArraysOfMeshArrays Dock()
    {
        var b = new MeshBuilder();
        for (long k = 0; k < 6; k++)
        {
            Vector3 tint = D.IsEven(k) ? _wood : _woodDark;
            _box(b, Vector3.Create(0.0, 0.5, k * 0.8), Vector3.Create(2.4, 0.12, 0.72), tint);
        }
        foreach (double x in DartList<double>.Unmodifiable(new double[] { -1.1, 1.1 }))
        {
            foreach (double z in DartList<double>.Unmodifiable(new double[] { 0.0, 4.0 }))
            {
                _cone(b, Vector3.Create(x, -2.0, z), 0.14, 0.12, 2.8, 5L, _woodDark);
            }
        }
        _cone(b, Vector3.Create(1.1, 0.4, 4.0), 0.12, 0.1, 2.6, 5L, _wood);
        _box(b, Vector3.Create(1.55, 2.6, 4.0), Vector3.Create(0.8, 0.5, 0.05), _buoy);
        return b.Build();
    }

    /// <summary>
    /// Arena: un círculo de piedras de [radius] u y dos estandartes de
    /// color [banner].
    /// </summary>
    public static MeshArraysOfMeshArrays Arena(double radius, Vector3 banner, long seed = 0)
    {
        var b = new MeshBuilder();
        const long stones = 18;
        for (long k = 0; k < stones; k++)
        {
            double a = (k * 2 * System.Math.PI) / stones;
            bool tall = (D.Mod(k, 3)) == 0;
            _rock(b, Vector3.Create(System.Math.Cos(a) * radius, -0.4, System.Math.Sin(a) * radius), Vector3.Create(1.2, tall ? 2.6 : 1.3, 1.0), D.IsEven(k) ? _stone : _stoneDark, seed + k, taper: 0.7);
        }
        foreach (double s in DartList<double>.Unmodifiable(new double[] { -1.0, 1.0 }))
        {
            double x = s * (radius + 1.5);
            _cone(b, Vector3.Create(x, -0.3, 0.0), 0.16, 0.13, 5.5, 6L, _woodDark);
            _box(b, Vector3.Create(x, 3.9, 0.6), Vector3.Create(0.06, 2.2, 1.1), banner);
        }
        return b.Build();
    }

    // ── Piezas ──────────────────────────────────────────────────────────
    public static double _hash(long a, long b)
    {
        long h = (a * 374761393 + b * 668265263) & 0x7fffffff;
        h = ((h ^ (D.Shr(h, 13))) * 1274126177) & 0x7fffffff;
        return (double)(h & 0xffff) / 0xffff;
    }

    /// <summary>
    /// Caja con los vértices de arriba movidos un poco (piedra tallada),
    /// angostada arriba por [taper], con una normal por triángulo.
    /// </summary>
    public static void _rock(MeshBuilder b, Vector3 @base, Vector3 size, Vector3 color, long seed, double taper = 0.9)
    {
        double hx = size.X / 2L;
        double hz = size.Z / 2L;
        Vector3 corner(long i, bool up)
        {
            double sx = ((i & 1) == 0) ? -1.0 : 1.0;
            double sz = ((i & 2) == 0) ? -1.0 : 1.0;
            double k = up ? taper : 1.0;
            double j = up ? 0.18 : 0.08;
            return Vector3.Create(@base.X + sx * hx * k + (_hash(seed, i * 3 + (up ? 1L : 0L)) - 0.5) * j * size.X, @base.Y + (up ? (double)(size.Y * (0.9 + 0.15 * _hash(seed, i + 20))) : (double)(0L)), @base.Z + sz * hz * k + (_hash(seed, i * 5 + (up ? 2L : 0L)) - 0.5) * j * size.Z);
        }
        var lo = D.Build(new DartList<Vector3>(), l1_ =>
        {
            for (long i = 0; i < 4; i++)
            {
                l1_.Add(corner(i, false));
            }
        });
        var hi = D.Build(new DartList<Vector3>(), l2_ =>
        {
            for (long i = 0; i < 4; i++)
            {
                l2_.Add(corner(i, true));
            }
        });
        var inside = @base + Vector3.Create(0.0, size.Y * 0.45, 0.0);
        // Caras: arriba, y los cuatro costados (el fondo no se ve).
        _quad(b, hi[0], hi[2], hi[3], hi[1], color * 1.05, inside);
        _quad(b, lo[0], lo[1], hi[1], hi[0], color, inside);
        _quad(b, lo[1], lo[3], hi[3], hi[1], color * 0.95, inside);
        _quad(b, lo[3], lo[2], hi[2], hi[3], color, inside);
        _quad(b, lo[2], lo[0], hi[0], hi[2], color * 0.92, inside);
    }

    public static void _box(MeshBuilder b, Vector3 c, Vector3 size, Vector3 color)
    {
        var h = size / 2.0;
        Vector3 p(double x, double y, double z)
        {
            return Vector3.Create(c.X + x * h.X, c.Y + y * h.Y, c.Z + z * h.Z);
        }
        _quad(b, p(-1.0, 1.0, -1.0), p(-1.0, 1.0, 1.0), p(1.0, 1.0, 1.0), p(1.0, 1.0, -1.0), color, c);
        _quad(b, p(-1.0, -1.0, -1.0), p(1.0, -1.0, -1.0), p(1.0, -1.0, 1.0), p(-1.0, -1.0, 1.0), color, c);
        _quad(b, p(-1.0, -1.0, -1.0), p(-1.0, 1.0, -1.0), p(1.0, 1.0, -1.0), p(1.0, -1.0, -1.0), color, c);
        _quad(b, p(1.0, -1.0, 1.0), p(1.0, 1.0, 1.0), p(-1.0, 1.0, 1.0), p(-1.0, -1.0, 1.0), color, c);
        _quad(b, p(-1.0, -1.0, 1.0), p(-1.0, 1.0, 1.0), p(-1.0, 1.0, -1.0), p(-1.0, -1.0, -1.0), color, c);
        _quad(b, p(1.0, -1.0, -1.0), p(1.0, 1.0, -1.0), p(1.0, 1.0, 1.0), p(1.0, -1.0, 1.0), color, c);
    }

    /// <summary>Tronco de cono facetado de [sides] lados, con tapa.</summary>
    public static void _cone(MeshBuilder b, Vector3 @base, double r0, double r1, double height, long sides, Vector3 color)
    {
        Vector3 ring(long k, double r, double y)
        {
            double a = (k * 2 * System.Math.PI) / sides;
            return Vector3.Create(@base.X + System.Math.Cos(a) * r, @base.Y + y, @base.Z + System.Math.Sin(a) * r);
        }
        var top = @base + Vector3.Create(0.0, height, 0.0);
        for (long k = 0; k < sides; k++)
        {
            var a0 = ring(k, r0, 0.0);
            var a1 = ring(k + 1, r0, 0.0);
            var b0 = ring(k, r1, height);
            var b1 = ring(k + 1, r1, height);
            var inside = @base + Vector3.Create(0.0, height / 2L, 0.0);
            _quad(b, a0, b0, b1, a1, D.IsEven(k) ? color : color * 0.93, inside);
            _tri(b, top, b1, b0, color * 1.05, @base);
        }
    }

    public static void _quad(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 color, Vector3 inside)
    {
        _tri(b, p0, p1, p2, color, inside);
        _tri(b, p0, p2, p3, color, inside);
    }

    /// <summary>
    /// Un triángulo de cara hacia afuera de [inside] (lo da vuelta si hace
    /// falta: la normal y el orden siempre de acuerdo).
    /// </summary>
    public static void _tri(MeshBuilder b, Vector3 a, Vector3 c, Vector3 d, Vector3 color, Vector3 inside)
    {
        var n = (c - a).Cross(d - a);
        if (n.Length2 < 1e-12)
        {
            return;
        }
        n.Normalize();
        if (n.Dot(((a + c + d) / 3.0) - inside) < 0L)
        {
            _ = (c, d) = (d, c);
            n = -n;
        }
        long i = b.Vertex(a, n, color, SurfaceMark.Stone);
        long j = b.Vertex(c, n, color, SurfaceMark.Stone);
        long k = b.Vertex(d, n, color, SurfaceMark.Stone);
        b.Triangle(i, j, k);
    }
}
