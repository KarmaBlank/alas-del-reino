// Traducido de features/scenery/data/cluster_geometry.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Data;


/// <summary>
/// Dónde va una hoja: su base, el eje hacia la punta, hacia dónde mira la
/// cara de arriba y su largo (`scenery_v2.md` §26.2).
/// </summary>
public partial class LeafPlacement
{
    public readonly Vector3 Base;
    public readonly Vector3 Axis;
    public readonly Vector3 Up;
    public readonly double Size;

    public LeafPlacement(Vector3 @base, Vector3 axis, Vector3 up, double size)
    {
        this.Base = @base;
        this.Axis = axis;
        this.Up = up;
        this.Size = size;
    }
}

/// <summary>
/// Un racimo fusionado en 2 detalles (§26.2). Más lejos, el árbol pasa
/// directo al impostor (con fundido).
/// </summary>
public partial class ClusterLods
{
    public readonly MeshArraysOfMeshArrays Lod0;
    public readonly MeshArraysOfMeshArrays Lod1;
    /// <summary>La envolvente (elipsoide) del racimo, para la luz y el casco.</summary>
    public readonly Vector3 Center;
    /// <summary>La envolvente (elipsoide) del racimo, para la luz y el casco.</summary>
    public readonly Vector3 Radii;

    public ClusterLods(MeshArraysOfMeshArrays lod0, MeshArraysOfMeshArrays lod1, Vector3 center, Vector3 radii)
    {
        this.Lod0 = lod0;
        this.Lod1 = lod1;
        this.Center = center;
        this.Radii = radii;
    }
}
public static partial class ClusterGeometryLib
{
    /// <summary>Ángulo áureo (137,5°): el giro entre hojas sucesivas (filotaxis).</summary>
    public const double GoldenAngle = 2.399963229728653;
    /// <summary>
    /// Topes de triángulos por detalle (§26.2). El del LOD0 se revisa en la
    /// etapa 4, con el racimo puesto en el árbol.
    /// </summary>
    public static readonly DartList<long> ClusterBudget = DartList<long>.Unmodifiable(new long[] { 150L, 60L });

    /// <summary>
    /// Agrega [leaf] (hoja de largo 1 sobre +x, cara arriba +y) a [b] en
    /// [at]. [shade] puede cambiar la normal y el color de cada vértice
    /// (la luz de racimo, §26.2).
    /// </summary>
    public static void AppendLeaf(MeshBuilder b, MeshArraysOfMeshArrays leaf, LeafPlacement at, System.Func<Vector3, Vector3, Vector3, (Vector3, Vector3)> shade = null)
    {
        var side = at.Axis.Cross(at.Up);
        side.Normalize();
        var up = side.Cross(at.Axis);
        up.Normalize();
        long first = b.VertexCount;
        for (long i = 0; i < leaf.VertexCount; i++)
        {
            var q = leaf.Position(i);
            var m = leaf.Normal(i);
            var p = at.Base + (((at.Axis * q.X) + (up * q.Y) + (side * q.Z)) * at.Size);
            var n = ((at.Axis * m.X) + (up * m.Y) + (side * m.Z));
            n.Normalize();
            var c = Vector3.Create((double)leaf.Colors[i * 4], (double)leaf.Colors[i * 4 + 1], (double)leaf.Colors[i * 4 + 2]);
            if (shade is not null)
            {
                _ = (n, c) = shade(p, n, c);
            }
            b.Vertex(p, n, c, (double)leaf.Colors[i * 4 + 3], u: (double)leaf.Uvs[i * 2], v: (double)leaf.Uvs[i * 2 + 1]);
        }
        for (long t = 0; t < leaf.Indices.Length; t += 3L)
        {
            b.Triangle(first + (long)leaf.Indices[t], first + (long)leaf.Indices[t + 1], first + (long)leaf.Indices[t + 2]);
        }
    }

    /// <summary>
    /// La cara de arriba de una hoja con eje [axis]: lo más hacia el cielo que
    /// deja el eje (las hojas buscan la luz); si el eje es casi vertical,
    /// [fallback].
    /// </summary>
    public static Vector3 Skyward(Vector3 axis, Vector3 fallback)
    {
        var up = Vector3.Create(0.0, 1.0, 0.0) - (axis * axis.Y);
        if (up.Length2 < 0.02)
        {
            return fallback - (axis * axis.Dot(fallback));
        }
        return up.Normalized();
    }

    /// <summary>
    /// Ramita (§26.2): un tallo apenas curvo con [count] hojas alternas que
    /// giran de a [divergence] (ángulo áureo) y salen a [elevation] del
    /// tallo; el tamaño crece y achica a lo largo (más chicas en la base y
    /// la punta), más una hoja terminal.
    /// </summary>
    public static DartList<LeafPlacement> TwigLeaves(Vector3 start, Vector3 dir, double length = 1.0, long count = 7, double leafSize = 0.42, double divergence = 2.399963229728653, double elevation = 0.85, double phase = 0.0)
    {
        var d = dir.Normalized();
        var e1 = ClusterGeometryLib.Skyward(d, Vector3.Create(1.0, 0.0, 0.0));
        var e2 = d.Cross(e1);
        e2.Normalize();
        DartList<LeafPlacement> @out = new DartList<LeafPlacement>();
        for (long i = 0; i < count; i++)
        {
            double s = 0.22 + ((0.72 * i) / System.Math.Max((double)(count - 1), (double)1L));
            double phi = phase + i * divergence;
            // Las hojas se abren casi en el plano (buscan la luz): lo vertical
            // del giro se achica.
            var radial = ((e1 * System.Math.Cos(phi)) + (e2 * System.Math.Sin(phi)));
            radial.Y *= 0.35;
            radial.Normalize();
            var axis = ((d * System.Math.Cos(elevation)) + (radial * System.Math.Sin(elevation)));
            axis.Normalize();
            // Crece y achica a lo largo: sen(π·s).
            double size = leafSize * (0.45 + 0.55 * System.Math.Sin(System.Math.PI * s));
            @out.Add(new LeafPlacement(start + (d * (length * s)), axis, ClusterGeometryLib.Skyward(axis, radial), size));
        }
        // La hoja de la punta, siguiendo el tallo.
        @out.Add(new LeafPlacement(start + (d * length), d, ClusterGeometryLib.Skyward(d, e1), leafSize * 0.85));
        return @out;
    }

    /// <summary>
    /// Roseta (§26.2): verticilos de hojas desde un centro, cada anillo más
    /// chico, más parado y girado por el ángulo áureo (alcachofa o
    /// suculenta abierta).
    /// </summary>
    public static DartList<LeafPlacement> RosetteLeaves(Vector3 center, Vector3 up = null, DartList<long> rings = null, double leafSize = 0.5)
    {
        rings ??= DartList<long>.Unmodifiable(new long[] { 8L, 6L, 5L });
        var n = (up ?? Vector3.Create(0.0, 1.0, 0.0)).Normalized();
        Vector3 t0 = (System.Math.Abs(n.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 0.0, 1.0);
        var e1 = (t0 - (n * n.Dot(t0)));
        e1.Normalize();
        var e2 = n.Cross(e1);
        e2.Normalize();
        DartList<LeafPlacement> @out = new DartList<LeafPlacement>();
        for (long j = 0; j < rings.Length; j++)
        {
            double elev = 0.2 + 0.42 * j;
            double size = leafSize * (1L - 0.2 * j);
            for (long k = 0; k < rings[j]; k++)
            {
                double phi = j * ClusterGeometryLib.GoldenAngle + ((k * 2 * System.Math.PI) / rings[j]);
                var radial = (e1 * System.Math.Cos(phi)) + (e2 * System.Math.Sin(phi));
                var axis = ((radial * System.Math.Cos(elev)) + (n * System.Math.Sin(elev)));
                axis.Normalize();
                @out.Add(new LeafPlacement(center + (radial * (0.02 + 0.03 * j)) + (n * (0.02 * j)), axis, ClusterGeometryLib.Skyward(axis, n), size));
            }
        }
        return @out;
    }

    /// <summary>
    /// Tallo: tubo de 3 lados en 2 tramos (12 triángulos), del grosor [r] en
    /// la base a la mitad en la punta.
    /// </summary>
    public static void AppendStem(MeshBuilder b, Vector3 a, Vector3 z, double r, Vector3 color)
    {
        var d = (z - a);
        d.Normalize();
        var e1 = ClusterGeometryLib.Skyward(d, Vector3.Create(1.0, 0.0, 0.0)).Cross(d);
        e1.Normalize();
        var e2 = d.Cross(e1);
        e2.Normalize();
        DartList<DartList<long>> rings = new DartList<DartList<long>>();
        for (long s = 0; s <= 2; s++)
        {
            var c = a + ((z - a) * ((double)s / 2));
            double rr = r * (1L - 0.25 * s);
            rings.Add(D.Build(new DartList<long>(), l1_ =>
            {
                for (long kLoop = 0; kLoop < 3; kLoop++)
                {
                    long k = kLoop;
                    l1_.Add(((System.Func<long>)(() =>
                    {
                        double ang = (k * 2 * System.Math.PI) / 3L;
                        var o = (e1 * System.Math.Cos(ang)) + (e2 * System.Math.Sin(ang));
                        return b.Vertex(c + (o * rr), o, color, SurfaceMark.Bark);
                    }))());
                }
            }));
        }
        for (long s = 0; s < 2; s++)
        {
            for (long k = 0; k < 3; k++)
            {
                long k1 = D.Mod((k + 1), 3);
                var o2_ = b;
                o2_.Triangle(rings[s][k], rings[s][k1], rings[s + 1][k]);
                o2_.Triangle(rings[s][k1], rings[s + 1][k1], rings[s + 1][k]);
            }
        }
    }

    /// <summary>
    /// Un racimo de hoja ancha (§26.2): una bola de hojas que salen del
    /// centro como una alcachofa abierta, en direcciones de filotaxis sobre
    /// la esfera (espiral de Fibonacci, sin la parte de abajo), fusionada en
    /// una sola malla y optimizada:
    ///
    /// 1. Se descartan las hojas que no se ven desde afuera (rayos desde cada
    ///    hoja hacia 48 direcciones de Fibonacci; si todos chocan, no se ve).
    /// 2. Se quedan las hojas más expuestas y repartidas hasta el tope de
    ///    triángulos (sin casco: todo el tope va en hojas).
    ///
    /// Luz de racimo: la normal de cada vértice es 65 % la de la envolvente y
    /// 35 % la de la hoja; la oclusión (color) sale de la profundidad en la
    /// envolvente y de la altura. El racimo mide ~1 de radio.
    /// </summary>
    public static ClusterLods BuildCluster(LeafKind kind, long seed, long candidates = 26, Vector3 color = null)
    {
        var rng = new DartRandom(seed);
        var @base = color ?? Vector3.Create(0.26, 0.56, 0.2);
        var leaf = LeafParams.Of(kind);
        DartList<LeafPlacement> all = new DartList<LeafPlacement>();
        double turn = rng.NextDouble() * 2L * System.Math.PI;
        for (long i = 0; i < candidates; i++)
        {
            // Espiral de Fibonacci de y = 1 a y = −0,45 (abajo queda abierto).
            double y = 1L - ((i + 0.5) / candidates) * 1.45;
            double r = System.Math.Sqrt(System.Math.Max((double)0L, 1L - y * y));
            double phi = turn + i * ClusterGeometryLib.GoldenAngle + (rng.NextDouble() - 0.5) * 0.3;
            var dir = Vector3.Create(r * System.Math.Cos(phi), y, r * System.Math.Sin(phi));
            // Como escamas (alcachofa): la cara mira afuera y la punta cae por
            // el meridiano; cada hoja tapa la base de la de abajo.
            var down = Vector3.Create(0.0, -1.0, 0.0) - (dir * (-dir.Y));
            Vector3 tdown = (down.Length2 > 1e-6) ? down.Normalized() : Vector3.Create(1.0, 0.0, 0.0);
            var axis = ((dir * 0.8) + (tdown * 0.6));
            axis.Normalize();
            var up = (dir - (axis * axis.Dot(dir)));
            up.Normalize();
            double size = 0.85 * (0.85 + 0.3 * rng.NextDouble());
            all.Add(new LeafPlacement(dir * 0.15, axis, up, size));
        }
        var center = Vector3.Create(0.0, 0.1, 0.0);
        var radii = Vector3.Create(0.95, 0.85, 0.95);
        Vector3 envNormal(Vector3 p)
        {
            var q = p - center;
            var o3_ = Vector3.Create(q.X / (radii.X * radii.X), q.Y / (radii.Y * radii.Y), q.Z / (radii.Z * radii.Z));
            o3_.Normalize();
            return o3_;
        }
        (Vector3, Vector3) shade(Vector3 p, Vector3 n, Vector3 c)
        {
            var env = envNormal(p);
            var nn = ((env * 0.65) + (n * 0.35));
            nn.Normalize();
            var q = p - center;
            double depth = D.Clamp((double)System.Math.Sqrt(D.Pow(q.X / radii.X, 2L) + D.Pow(q.Y / radii.Y, 2L) + D.Pow(q.Z / radii.Z, 2L)), 0.0, 1.0);
            // Oscuro adentro y abajo, claro arriba y afuera.
            double ao = (0.58 + 0.42 * depth) * (0.8 + 0.2 * (env.Y * 0.5 + 0.5));
            return (nn, c * ao);
        }
        // Visibilidad: rayos desde cada hoja hacia afuera.
        var full = LeafGeometryLib.BuildLeaf(leaf, petiole: 0.0, color: @base);
        DartList<DartList<Vector3>> tris = new DartList<DartList<Vector3>>();
        DartList<long> owner = new DartList<long>();
        for (long li = 0; li < all.Length; li++)
        {
            var tb = new MeshBuilder();
            ClusterGeometryLib.AppendLeaf(tb, full, all[li]);
            var m = tb.Build();
            for (long t = 0; t < m.Indices.Length; t += 3L)
            {
                tris.Add(DartList<Vector3>.Of(new Vector3[]
                {
                    m.Position((long)m.Indices[t]),
                    m.Position((long)m.Indices[t + 1]),
                    m.Position((long)m.Indices[t + 2]),
                }));
                owner.Add(li);
            }
        }
        var dirs = ClusterGeometryLib.FibonacciSphere(48L);
        var exposure = DartList<double>.Filled(all.Length, 0.0);
        for (long li = 0; li < all.Length; li++)
        {
            var p = all[li];
            var samples = DartList<Vector3>.Of(new Vector3[]
            {
                p.Base + (p.Axis * (p.Size * 0.5)),
                p.Base + (p.Axis * (p.Size * 0.85)),
            });
            long free = 0;
            foreach (var s in samples)
            {
                foreach (var d in dirs)
                {
                    bool hit = false;
                    for (long t = 0; t < tris.Length && (!hit); t++)
                    {
                        if (owner[t] == li)
                        {
                            continue;
                        }
                        hit = ClusterGeometryLib.RayHitsTriangle(s, d, tris[t][0], tris[t][1], tris[t][2]);
                    }
                    if (!hit)
                    {
                        free++;
                    }
                }
            }
            exposure[li] = (double)free / (samples.Length * dirs.Length);
        }
        var order = D.Build(new DartList<long>(), l4_ =>
        {
            for (long i = 0; i < all.Length; i++)
            {
                l4_.Add(i);
            }
        });
        order.Sort((long a, long b) => D.Compare(exposure[b], exposure[a]));
        var visible = D.Build(new DartList<long>(), l5_ =>
        {
            foreach (long i in order)
            {
                if (exposure[i] > 0.02)
                {
                    l5_.Add(i);
                }
            }
        });
        // Sin casco (el dueño: «esa bola verde que está en medio… no»): todo
        // el tope va en hojas que se tapan entre sí; el volumen lo da la luz.
        MeshArraysOfMeshArrays lod(long budget, MeshArraysOfMeshArrays leafMesh, double grow = 1.0)
        {
            var b = new MeshBuilder();
            // Las hojas elegidas, repartidas: del orden de exposición, saltando
            // las que caen muy cerca de una ya puesta (silueta pareja).
            DartList<long> picked = new DartList<long>();
            long used = b.TriangleCount;
            foreach (double pass in DartList<double>.Of(new double[] { 0.55, 0.0 }))
            {
                foreach (long i in visible)
                {
                    if (picked.Contains(i))
                    {
                        continue;
                    }
                    if (used + leafMesh.TriangleCount > budget)
                    {
                        break;
                    }
                    if (picked.Any((long k) => all[k].Axis.Dot(all[i].Axis) > System.Math.Cos(pass)))
                    {
                        continue;
                    }
                    picked.Add(i);
                    used += leafMesh.TriangleCount;
                }
            }
            foreach (long i in picked)
            {
                var p = all[i];
                ClusterGeometryLib.AppendLeaf(b, leafMesh, new LeafPlacement(p.Base, p.Axis, p.Up, p.Size * grow), shade: shade);
            }
            return b.Build();
        }
        // Hojas de racimo anchas y gruesas (la referencia): más anchas que la
        // hoja suelta.
        double wide = (kind == LeafKind.Oak) ? 1.25 : 1.6;
        // En un racimo nadie mira una hoja sola: mejor muchas hojas simples
        // que pocas con lóbulos. Con 3 puntos por lado la hoja sigue redonda
        // (con menos sale un rombo).
        var l0 = LeafGeometryLib.BuildLeaf(leaf.Detail(plain: true, samples: 3L, widthScale: wide), petiole: 0.0, color: @base, rib: DartList<double>.Unmodifiable(new double[] { 0.0, 0.5, 1.0 }));
        // LOD1: menos y más grandes, de 6 triángulos (de lejos).
        var l1 = LeafGeometryLib.BuildLeaf(leaf.Detail(plain: true, samples: 2L, widthScale: wide), petiole: 0.0, color: @base, rib: DartList<double>.Unmodifiable(new double[] { 0.0, 0.5, 1.0 }));
        return new ClusterLods(lod(ClusterGeometryLib.ClusterBudget[0], l0), lod(ClusterGeometryLib.ClusterBudget[1], l1, grow: 1.2), center, radii);
    }

    /// <summary>[n] direcciones repartidas parejo en la esfera (espiral de Fibonacci).</summary>
    public static DartList<Vector3> FibonacciSphere(long n)
    {
        return D.Build(new DartList<Vector3>(), l6_ =>
        {
            for (long iLoop = 0; iLoop < n; iLoop++)
            {
                long i = iLoop;
                l6_.Add(((System.Func<Vector3>)(() =>
                {
                    double y = 1L - ((2L * (i + 0.5)) / n);
                    double r = System.Math.Sqrt(1L - y * y);
                    double phi = i * ClusterGeometryLib.GoldenAngle;
                    return Vector3.Create(r * System.Math.Cos(phi), y, r * System.Math.Sin(phi));
                }))());
            }
        });
    }

    /// <summary>
    /// Rayo desde [o] en la dirección [d] contra el triángulo (a, b, c)
    /// (Möller–Trumbore), adelante del origen.
    /// </summary>
    public static bool RayHitsTriangle(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
    {
        var e1 = b - a;
        var e2 = c - a;
        var p = d.Cross(e2);
        double det = e1.Dot(p);
        if (System.Math.Abs(det) < 1e-12)
        {
            return false;
        }
        double inv = 1L / det;
        var s = o - a;
        double u = s.Dot(p) * inv;
        if (u < 0L || u > 1L)
        {
            return false;
        }
        var q = s.Cross(e1);
        double v = d.Dot(q) * inv;
        if (v < 0L || u + v > 1L)
        {
            return false;
        }
        return e2.Dot(q) * inv > 1e-4;
    }
}
