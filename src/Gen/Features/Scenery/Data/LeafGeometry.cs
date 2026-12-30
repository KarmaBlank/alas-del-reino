// Traducido de features/scenery/data/leaf_geometry.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Data;


/// <summary>Especies de hoja (`scenery_v2.md` §26.1).</summary>
public sealed partial class LeafKind : DartEnum
{
    public static readonly LeafKind Oak = new("oak", 0);
    public static readonly LeafKind Pointed = new("pointed", 1);
    public static readonly LeafKind Needle = new("needle", 2);

    public static readonly DartList<LeafKind> Values = DartList<LeafKind>.Unmodifiable(new LeafKind[] { Oak, Pointed, Needle });

    private LeafKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Parámetros de una hoja: el contorno sale de una curva y la forma 3D
/// de un pliegue en el nervio y una curva a lo largo (§26.1).
///
/// El medio ancho del contorno a la fracción `t` del largo (0 base, 1
/// punta) es
///
///     w(t) = width · sin(π·t^a)^b · lobulo(t)
///
/// donde `a` corre lo más ancho hacia la base (a &lt; 1) o hacia la punta
/// (a &gt; 1), `b` afila la punta (b &gt; 1) o la redondea (b &lt; 1), y
///
///     lobulo(t) = (1 − d) + d · |cos(π·k·t)|^0,6
///
/// recorta `k` lóbulos redondeados con senos angostos (el roble).
/// </summary>
public partial class LeafParams
{
    public static readonly LeafParams Oak = new LeafParams(width: 0.34, a: 1.2, b: 0.7, lobes: 3.0, lobeDepth: 0.3, fold: 0.2, curl: 0.12, samples: 5L);
    public static readonly LeafParams Pointed = new LeafParams(width: 0.22, a: 0.75, b: 1.7, fold: 0.42, curl: 0.18, samples: 7L);
    public static readonly LeafParams Needle = new LeafParams(width: 0.045, a: 0.5, b: 0.35, fold: 0.9, curl: 0.06, samples: 2L);
    /// <summary>
    /// Puntos del nervio (con base y punta): pocos, para que la hoja se
    /// curve parejo a lo largo.
    /// </summary>
    public static readonly DartList<double> RibTs = DartList<double>.Unmodifiable(new double[] { 0.0, 0.3, 0.65, 1.0 });
    /// <summary>Medio ancho máximo, en fracciones del largo.</summary>
    public readonly double Width;
    public readonly double A;
    public readonly double B;
    /// <summary>Lóbulos por lado (`k`) y su hondura (`d`, 0–1).</summary>
    public readonly double Lobes;
    /// <summary>Lóbulos por lado (`k`) y su hondura (`d`, 0–1).</summary>
    public readonly double LobeDepth;
    /// <summary>
    /// Ángulo de cada mitad sobre el plano, en radianes (el pliegue del
    /// nervio: las dos mitades suben en V).
    /// </summary>
    public readonly double Fold;
    /// <summary>Cuánto cae la punta, en fracciones del largo (curva t²).</summary>
    public readonly double Curl;
    /// <summary>Puntos del borde por lado (sin contar base ni punta).</summary>
    public readonly long Samples;
    /// <summary>Puntos del borde por lóbulo (4 redondos; 2 en los racimos, §26.2).</summary>
    public readonly long LobePoints;

    public LeafParams(double width, double a, double b, double fold, double curl, long samples, double lobes = 0.0, double lobeDepth = 0.0, long lobePoints = 4)
    {
        this.Width = width;
        this.A = a;
        this.B = b;
        this.Lobes = lobes;
        this.LobeDepth = lobeDepth;
        this.Fold = fold;
        this.Curl = curl;
        this.Samples = samples;
        this.LobePoints = lobePoints;
    }

    /// <summary>
    /// La misma hoja con otro detalle: [lobePoints] por lóbulo o, sin
    /// lóbulos ([plain]), [samples] puntos parejos (LOD de racimo, §26.2).
    /// </summary>
    public LeafParams Detail(long? lobePoints = default, bool plain = false, long? samples = default, double widthScale = 1.0)
    {
        return new LeafParams(width: ((plain && Lobes > 0L) ? Width * (1L - LobeDepth * 0.4) : Width) * widthScale, a: A, b: B, lobes: plain ? 0.0 : Lobes, lobeDepth: plain ? 0.0 : LobeDepth, fold: Fold, curl: Curl, samples: samples ?? this.Samples, lobePoints: lobePoints ?? this.LobePoints);
    }

    public static LeafParams Of(LeafKind k)
    {
        return ((LeafParams)(k switch
        {
            var c1_ when c1_ == LeafKind.Oak => Oak,
            var c2_ when c2_ == LeafKind.Pointed => Pointed,
            var c3_ when c3_ == LeafKind.Needle => Needle,
        }));
    }

    /// <summary>Medio ancho a la fracción [t] del largo (en fracciones del largo).</summary>
    public double HalfWidth(double t)
    {
        if (t <= 0L || t >= 1L)
        {
            return 0.0;
        }
        double w = Width * D.Pow(System.Math.Sin(System.Math.PI * D.Pow(t, A)), B);
        if (Lobes > 0L)
        {
            w *= (1L - LobeDepth) + LobeDepth * D.Pow(System.Math.Abs(System.Math.Cos(System.Math.PI * Lobes * t)), 0.6);
        }
        return w;
    }

    /// <summary>
    /// Dónde se toma el borde: parejo, [samples] puntos por lado. En las
    /// de lóbulos, 4 por lóbulo, con cada cresta y cada seno justo en un
    /// punto (los lóbulos salen redondos y no en estrella).
    /// </summary>
    public DartList<double> EdgeTs()
    {
        if (Lobes > 0L)
        {
            long n = D.Round((LobePoints * Lobes));
            return D.Build(new DartList<double>(), l4_ =>
            {
                for (long j = 1; j < n; j++)
                {
                    l4_.Add((double)j / n);
                }
            });
        }
        return D.Build(new DartList<double>(), l5_ =>
        {
            for (long j = 1; j <= Samples; j++)
            {
                l5_.Add((double)j / (Samples + 1));
            }
        });
    }
}
public static partial class LeafGeometryLib
{

    /// <summary>
    /// Una hoja de largo 1 que nace en el origen y va hacia +x, con la cara
    /// de arriba hacia +y, más un pecíolo corto hacia −x. Geometría de verdad
    /// (sin recorte). Cada mitad es una tira entre el nervio (4 puntos: se
    /// curva) y el borde, cosida como un cierre: `bordes + 2` triángulos por
    /// lado, más 2 del pecíolo (roble 28, en punta 20, aguja 8 sin pecíolo).
    ///
    /// La superficie de cada mitad es P(t, q) = (t, q·w(t)·sen f − c·t²,
    /// ±q·w(t)·cos f), con q de 0 (nervio) a 1 (borde). La normal sale de sus
    /// derivadas (∂P/∂t × ∂P/∂q): luz suave a lo largo, sin vetas de los
    /// triángulos, y un quiebre neto en el nervio (cada mitad con sus propios
    /// vértices): la V del pliegue la dibuja la luz sola.
    /// </summary>
    public static MeshArraysOfMeshArrays BuildLeaf(LeafParams p, Vector3 color = null, double petiole = 0.14, DartList<double> rib = null)
    {
        rib ??= LeafParams.RibTs;
        var c = color ?? Vector3.Create(0.24, 0.55, 0.2);
        var b = new MeshBuilder();
        var (u, v) = MeshArraysLib2.LeafUv(0.0, 0.0, LeafShape.Cluster, 0L);
        double sf = System.Math.Sin(p.Fold);
        double cf = System.Math.Cos(p.Fold);
        Vector3 at(double t, double q, double side)
        {
            double w = p.HalfWidth(t) * q;
            return Vector3.Create(t, w * sf - p.Curl * t * t, side * w * cf);
        }
        Vector3 normalAt(double t, double q, double side)
        {
            const double e = 0.001;
            double dw = (p.HalfWidth(D.Clamp((double)(t + e), 0.0, 1.0)) - p.HalfWidth(D.Clamp((double)(t - e), 0.0, 1.0))) / (D.Clamp((double)(t + e), 0L, 1L) - D.Clamp((double)(t - e), 0L, 1L));
            var dt = Vector3.Create(1.0, q * dw * sf - 2L * p.Curl * t, side * q * dw * cf);
            var dq = Vector3.Create(0.0, sf, side * cf);
            var n = dt.Cross(dq);
            var o6_ = ((n.Y < 0L) ? -n : n);
            o6_.Normalize();
            return o6_;
        }
        foreach (double side in DartList<double>.Unmodifiable(new double[] { -1.0, 1.0 }))
        {
            // Dos cadenas que comparten base y punta: el nervio y el borde.
            var ribPts = D.Build(new DartList<(double, double)>(), l7_ =>
            {
                foreach (double t in rib)
                {
                    l7_.Add((t, 0.0));
                }
            });
            var edge = D.Build(new DartList<(double, double)>(), l8_ =>
            {
                l8_.Add((0.0, 1.0));
                foreach (double t in p.EdgeTs())
                {
                    l8_.Add((t, 1.0));
                }
                l8_.Add((1.0, 1.0));
            });
            var ids = new DartMap<(double, double), long>();
            long id((double, double) k)
            {
                return ids.PutIfAbsent(k, () => b.Vertex(at(k.Item1, k.Item2, side), normalAt(k.Item1, k.Item2, side), c, SurfaceMark.Leaves, u: u, v: v));
            }
            long i = 0;
            long j = 0;
            while (i < ribPts.Length - 1 || j < edge.Length - 1)
            {
                // Avanza la cadena que va más atrás (cierre).
                bool advanceRib = j >= edge.Length - 1 || (i < ribPts.Length - 1 && ribPts[i + 1].Item1 <= edge[j + 1].Item1);
                ((double, double), (double, double), (double, double)) tri = advanceRib ? (ribPts[i], ribPts[i + 1], edge[j]) : (ribPts[i], edge[j + 1], edge[j]);
                if (advanceRib)
                {
                    i++;
                }
                else
                {
                    j++;
                }
                var x = at(tri.Item1.Item1, tri.Item1.Item2, side);
                var y = at(tri.Item2.Item1, tri.Item2.Item2, side);
                var z = at(tri.Item3.Item1, tri.Item3.Item2, side);
                var n = (y - x).Cross(z - x);
                // Base y punta son el mismo punto en las dos cadenas.
                if (n.Length2 < 1e-12)
                {
                    continue;
                }
                // Orden de cara de arriba (antihorario visto desde +y).
                if (n.Y >= 0L)
                {
                    b.Triangle(id(tri.Item1), id(tri.Item2), id(tri.Item3));
                }
                else
                {
                    b.Triangle(id(tri.Item1), id(tri.Item3), id(tri.Item2));
                }
            }
        }
        if (petiole > 0L)
        {
            // El pecíolo: una tira fina y algo más amarilla hacia −x.
            const double hw = 0.014;
            var pc = c.Clone();
            pc.Multiply(Vector3.Create(1.15, 1.0, 0.7));
            var up = Vector3.Create(0.0, 1.0, 0.0);
            var k = DartList<long>.Of(new long[]
            {
                b.Vertex(Vector3.Create(-petiole, 0.0, -hw), up, pc, SurfaceMark.Leaves, u: u, v: v),
                b.Vertex(Vector3.Create(-petiole, 0.0, hw), up, pc, SurfaceMark.Leaves, u: u, v: v),
                b.Vertex(Vector3.Create(0.02, 0.0, hw), up, pc, SurfaceMark.Leaves, u: u, v: v),
                b.Vertex(Vector3.Create(0.02, 0.0, -hw), up, pc, SurfaceMark.Leaves, u: u, v: v),
            });
            b.Triangle(k[0], k[1], k[2]);
            b.Triangle(k[0], k[2], k[3]);
        }
        return b.Build();
    }
}
