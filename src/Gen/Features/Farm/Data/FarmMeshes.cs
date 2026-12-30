// Traducido de features/farm/data/farm_meshes.dart.
#nullable disable
namespace Worldloom.Features.Farm.Data;


/// <summary>
/// Mallas de la granja (`granja.md` §11), en el marco de su celda o de su
/// objeto: x a lo largo, y arriba, z de frente; el origen en el suelo.
/// Facetadas, con las marcas de `scenery.fmat` como las piezas.
/// </summary>
public static partial class FarmMeshes
{
    public const double _c = 0.7;
    /// <summary>
    /// Tierra húmeda (#5a3d26 en pantalla al sol) y el fondo de los surcos,
    /// más oscuro. Los colores de vértice de `scenery.fmat` van en el mismo
    /// espacio que los de las piezas (la tierra de la maceta es 0,3/0,2/0,13)
    /// y la imagen sale sin corrección de gamma: el sol aclara ~×2,2 y la
    /// sombra deja ~×0,4. Con el #5a3d26 tal cual salía tostado claro
    /// (~#c8a070); pasado a lineal (d2a7113) quedaba casi en 0 y se veía
    /// negro (prueba del 2026-12-08). De ahí el #5a3d26 ×0,6.
    /// </summary>
    public static readonly Vector3 SoilColor = Vector3.Create(0.21, 0.14, 0.085);
    public static readonly Vector3 _soil = SoilColor;
    public static readonly Vector3 _soilDark = Vector3.Create(0.16, 0.105, 0.065);
    public static readonly Vector3 _wood = Vector3.Create(0.62, 0.44, 0.27);
    public static readonly Vector3 _woodDark = Vector3.Create(0.42, 0.28, 0.17);
    public static readonly Vector3 _straw = Vector3.Create(0.86, 0.72, 0.4);
    /// <summary>
    /// Alto de la cara de arriba del cantero (sobre el suelo): las plantas
    /// nacen ahí.
    /// </summary>
    public const double SoilTop = 0.04;
    /// <summary>
    /// Tono de la tierra regada (multiplica el color): más oscura, sin
    /// llegar a negro.
    /// </summary>
    public static readonly Vector3 WetTint = Vector3.Create(0.65, 0.6, 0.62);
    public static readonly Vector3 _ribbon = Vector3.Create(0.7, 0.16, 0.12);

    /// <summary>
    /// Tierra arada: un cantero de tierra húmeda apenas alzado
    /// ([soilTop]) con tres lomos a lo largo de x. Los bordes bajan en talud
    /// hasta el suelo (sin escalón de losa) y siguen 0,12 u bajo tierra para
    /// que no se vean huecos en pendientes suaves. Color liso
    /// (`SurfaceMark.plain`): con la marca de piedra el material le ponía
    /// vetas claras y liquen, y se leía como madera.
    /// </summary>
    public static MeshArraysOfMeshArrays Soil()
    {
        var b = new MeshBuilder();
        const double h = 0.345;
        const double top = 0.295;
        const double y0 = 0.04;
        // Cara de arriba (el fondo de los surcos, el tono más oscuro).
        _quad(b, DartList<Vector3>.Of(new Vector3[]
        {
            Vector3.Create(-top, y0, -top),
            Vector3.Create(top, y0, -top),
            Vector3.Create(top, y0, top),
            Vector3.Create(-top, y0, top),
        }), _soilDark, Vector3.Create(0.0, 1.0, 0.0));
        // Taludes: de la orilla de arriba al suelo, y abajo un faldón vertical.
        var corners = DartList<(double, double)>.Of(new (double, double)[] { (-1.0, -1.0), (1.0, -1.0), (1.0, 1.0), (-1.0, 1.0) });
        for (long k = 0; k < 4; k++)
        {
            var (ax, az) = corners[k];
            var (bx, bz) = corners[D.Mod((k + 1), 4)];
            var @out = Vector3.Create((ax + bx) / 2L, 0.0, (az + bz) / 2L);
            _quad(b, DartList<Vector3>.Of(new Vector3[]
            {
                Vector3.Create(ax * top, y0, az * top),
                Vector3.Create(bx * top, y0, bz * top),
                Vector3.Create(bx * h, 0.0, bz * h),
                Vector3.Create(ax * h, 0.0, az * h),
            }), _soil * 0.92, @out + Vector3.Create(0.0, 1.0, 0.0));
            _quad(b, DartList<Vector3>.Of(new Vector3[]
            {
                Vector3.Create(ax * h, 0.0, az * h),
                Vector3.Create(bx * h, 0.0, bz * h),
                Vector3.Create(bx * h, -0.12, bz * h),
                Vector3.Create(ax * h, -0.12, az * h),
            }), _soilDark, @out);
        }
        // Tres lomos con las caras de arriba inclinadas.
        for (long k = 0; k < 3; k++)
        {
            double z = (-top) + (k + 0.5) * ((2L * top) / 3L);
            // Ancho a la escala de la celda (0,7 u desde la obra ×1,75).
            const double w = 0.07;
            const double crest = 0.064;
            const double x0 = 0.285;
            var c = _soil * (0.96 + 0.04 * k);
            var p = DartList<Vector3>.Of(new Vector3[]
            {
                Vector3.Create(-x0, y0 - 0.002, z - w),
                Vector3.Create(x0, y0 - 0.002, z - w),
                Vector3.Create(x0, crest, z - w * 0.25),
                Vector3.Create(-x0, crest, z - w * 0.25),
                Vector3.Create(-x0, crest, z + w * 0.25),
                Vector3.Create(x0, crest, z + w * 0.25),
                Vector3.Create(x0, y0 - 0.002, z + w),
                Vector3.Create(-x0, y0 - 0.002, z + w),
            });
            _quad(b, DartList<Vector3>.Of(new Vector3[] { p[0], p[1], p[2], p[3] }), c * 0.92, Vector3.Create(0.0, 1.0, -1.0));
            _quad(b, DartList<Vector3>.Of(new Vector3[] { p[3], p[2], p[5], p[4] }), c, Vector3.Create(0.0, 1.0, 0.0));
            _quad(b, DartList<Vector3>.Of(new Vector3[] { p[4], p[5], p[6], p[7] }), c * 0.88, Vector3.Create(0.0, 1.0, 1.0));
            // Puntas.
            _quad(b, DartList<Vector3>.Of(new Vector3[] { p[7], p[0], p[3], p[4] }), c * 0.85, Vector3.Create(-1.0, 0.0, 0.0));
            _quad(b, DartList<Vector3>.Of(new Vector3[] { p[1], p[6], p[5], p[2] }), c * 0.85, Vector3.Create(1.0, 0.0, 0.0));
        }
        // Terrones sueltos.
        var r = new DartRandom(17L);
        for (long k = 0; k < 8; k++)
        {
            double x = (r.NextDouble() - 0.5) * 2L * (top - 0.03);
            double z = (r.NextDouble() - 0.5) * 2L * (top - 0.03);
            const double s = 0.014;
            _clod(b, Vector3.Create(x, y0, z), s, _soil * (D.IsEven(k) ? 1.08 : 0.9));
        }
        return b.Build();
    }

    /// <summary>Un terrón: caja chica de color liso.</summary>
    public static void _clod(MeshBuilder b, Vector3 at, double s, Vector3 c)
    {
        var lo = at + Vector3.Create(-s, -0.004, -s);
        var hi = at + Vector3.Create(s, 0.016, s);
        Vector3 p(long x, long y, long z)
        {
            return Vector3.Create((x == 0) ? lo.X : hi.X, (y == 0) ? lo.Y : hi.Y, (z == 0) ? lo.Z : hi.Z);
        }
        _quad(b, DartList<Vector3>.Of(new Vector3[] { p(0L, 1L, 0L), p(1L, 1L, 0L), p(1L, 1L, 1L), p(0L, 1L, 1L) }), c, Vector3.Create(0.0, 1.0, 0.0));
        _quad(b, DartList<Vector3>.Of(new Vector3[] { p(0L, 0L, 0L), p(1L, 0L, 0L), p(1L, 1L, 0L), p(0L, 1L, 0L) }), c * 0.85, Vector3.Create(0.0, 0.0, -1.0));
        _quad(b, DartList<Vector3>.Of(new Vector3[] { p(0L, 0L, 1L), p(1L, 0L, 1L), p(1L, 1L, 1L), p(0L, 1L, 1L) }), c * 0.85, Vector3.Create(0.0, 0.0, 1.0));
        _quad(b, DartList<Vector3>.Of(new Vector3[] { p(0L, 0L, 0L), p(0L, 0L, 1L), p(0L, 1L, 1L), p(0L, 1L, 0L) }), c * 0.8, Vector3.Create(-1.0, 0.0, 0.0));
        _quad(b, DartList<Vector3>.Of(new Vector3[] { p(1L, 0L, 0L), p(1L, 0L, 1L), p(1L, 1L, 1L), p(1L, 1L, 0L) }), c * 0.8, Vector3.Create(1.0, 0.0, 0.0));
    }

    /// <summary>
    /// Jaula trampa (`granja.md` §5.4): base de tablas, barrotes de palo y
    /// una puerta levadiza arriba. 0,3 × 0,22 × 0,2 u.
    /// </summary>
    public static MeshArraysOfMeshArrays Cage()
    {
        var b = new MeshBuilder();
        const double hx = 0.15;
        const double hz = 0.11;
        const double top = 0.2;
        const double bar = 0.008;
        PieceMeshes.Box(b, Vector3.Create(-hx, 0.0, -hz), Vector3.Create(hx, 0.02, hz), _woodDark, SurfaceMark.Bark);
        PieceMeshes.Box(b, Vector3.Create(-hx, top - 0.015, -hz), Vector3.Create(hx, top, hz), _wood, SurfaceMark.Bark);
        for (long k = 0; k <= 6; k++)
        {
            double x = (-hx) + k * ((2L * hx) / 6L);
            foreach (double z in DartList<double>.Of(new double[] { -hz, hz }))
            {
                PieceMeshes.Box(b, Vector3.Create(x - bar, 0.02, z - bar), Vector3.Create(x + bar, top - 0.015, z + bar), _wood, SurfaceMark.Bark);
            }
        }
        for (long k = 1; k < 4; k++)
        {
            double z = (-hz) + k * ((2L * hz) / 4L);
            PieceMeshes.Box(b, Vector3.Create((-hx) - bar, 0.02, z - bar), Vector3.Create((-hx) + bar, top - 0.015, z + bar), _wood, SurfaceMark.Bark);
        }
        // Puerta levadiza (al frente, +x) y un poco de paja de cebo.
        PieceMeshes.Box(b, Vector3.Create(hx - 0.01, 0.02, (-hz) + 0.01), Vector3.Create(hx + 0.01, top - 0.02, hz - 0.01), _woodDark, SurfaceMark.Bark);
        PieceMeshes.Box(b, Vector3.Create(-0.05, 0.02, -0.04), Vector3.Create(0.03, 0.035, 0.05), _straw, SurfaceMark.Bark);
        return b.Build();
    }

    /// <summary>
    /// Estaca para arar (`granja.md` §9.2): un palito con una cinta roja,
    /// 0,26 u de alto, en el centro de la celda.
    /// </summary>
    public static MeshArraysOfMeshArrays Stake()
    {
        var b = new MeshBuilder();
        const double w = 0.012;
        const double top = 0.26;
        PieceMeshes.Box(b, Vector3.Create(-w, -0.04, -w), Vector3.Create(w, top, w), _wood, SurfaceMark.Bark);
        _box(b, Vector3.Create((-w) - 0.003, top - 0.06, (-w) - 0.003), Vector3.Create(w + 0.003, top - 0.035, w + 0.003), _ribbon);
        _box(b, Vector3.Create(w, top - 0.058, -0.004), Vector3.Create(w + 0.05, top - 0.04, 0.004), _ribbon);
        return b.Build();
    }

    /// <summary>
    /// Un lado del borde de la huerta (`granja.md` §4.7): una tabla baja a
    /// lo largo de x (de −c/2 a c/2, el lado de la celda) entre dos postes,
    /// [BedBorder.height] de alto, con la tabla y los postes metidos en el
    /// suelo. Los postes de las esquinas se solapan con los del lado vecino.
    /// </summary>
    public static MeshArraysOfMeshArrays Border()
    {
        var b = new MeshBuilder();
        const double h = 0.35;
        const double top = 0.16;
        const double t = 0.014;
        const double p = 0.022;
        foreach (double x in DartList<double>.Of(new double[] { -h, h }))
        {
            PieceMeshes.Box(b, Vector3.Create(x - p, -0.1, -p), Vector3.Create(x + p, top + 0.02, p), _woodDark, SurfaceMark.Bark);
        }
        // La tabla baja hasta dentro del suelo (faldón): en una loma no queda
        // hueco debajo (§4.7).
        PieceMeshes.Box(b, Vector3.Create((-h) + p, -0.08, -t), Vector3.Create(h - p, top - 0.01, t), _wood, SurfaceMark.Bark);
        // Una tabla de arriba más oscura, como en el corral.
        PieceMeshes.Box(b, Vector3.Create((-h) + p, top - 0.035, (-t) - 0.004), Vector3.Create(h - p, top - 0.01, t + 0.004), _woodDark * 1.1, SurfaceMark.Bark);
        return b.Build();
    }

    /// <summary>Caja de color liso.</summary>
    public static void _box(MeshBuilder b, Vector3 lo, Vector3 hi, Vector3 c)
    {
        Vector3 p(long x, long y, long z)
        {
            return Vector3.Create((x == 0) ? lo.X : hi.X, (y == 0) ? lo.Y : hi.Y, (z == 0) ? lo.Z : hi.Z);
        }
        _quad(b, DartList<Vector3>.Of(new Vector3[] { p(0L, 1L, 0L), p(1L, 1L, 0L), p(1L, 1L, 1L), p(0L, 1L, 1L) }), c, Vector3.Create(0.0, 1.0, 0.0));
        _quad(b, DartList<Vector3>.Of(new Vector3[] { p(0L, 0L, 0L), p(1L, 0L, 0L), p(1L, 0L, 1L), p(0L, 0L, 1L) }), c * 0.7, Vector3.Create(0.0, -1.0, 0.0));
        _quad(b, DartList<Vector3>.Of(new Vector3[] { p(0L, 0L, 0L), p(1L, 0L, 0L), p(1L, 1L, 0L), p(0L, 1L, 0L) }), c * 0.85, Vector3.Create(0.0, 0.0, -1.0));
        _quad(b, DartList<Vector3>.Of(new Vector3[] { p(0L, 0L, 1L), p(1L, 0L, 1L), p(1L, 1L, 1L), p(0L, 1L, 1L) }), c * 0.85, Vector3.Create(0.0, 0.0, 1.0));
        _quad(b, DartList<Vector3>.Of(new Vector3[] { p(0L, 0L, 0L), p(0L, 0L, 1L), p(0L, 1L, 1L), p(0L, 1L, 0L) }), c * 0.8, Vector3.Create(-1.0, 0.0, 0.0));
        _quad(b, DartList<Vector3>.Of(new Vector3[] { p(1L, 0L, 0L), p(1L, 0L, 1L), p(1L, 1L, 1L), p(1L, 1L, 0L) }), c * 0.8, Vector3.Create(1.0, 0.0, 0.0));
    }

    /// <summary>
    /// Una cara plana de 4 esquinas, vista desde [out] (el lado de afuera):
    /// antihoraria como las cajas de `PieceMeshes.box`.
    /// </summary>
    public static void _quad(MeshBuilder b, DartList<Vector3> q, Vector3 color, Vector3 @out, double mark = 1.0)
    {
        var n = (q[1] - q[0]).Cross(q[2] - q[0]);
        if (n.Dot(@out) < 0L)
        {
            q = q.Reversed.ToList();
            n = -n;
        }
        n.Normalize();
        var ids = D.Build(new DartList<long>(), l1_ =>
        {
            foreach (var p in q)
            {
                l1_.Add(b.Vertex(p, n, color, mark));
            }
        });
        var o2_ = b;
        o2_.Triangle(ids[0], ids[1], ids[2]);
        o2_.Triangle(ids[0], ids[2], ids[3]);
    }
}
