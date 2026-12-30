// Traducido de features/scenery/data/bush_geometry.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Data;

public static partial class BushGeometryLib
{
    /// <summary>
    /// Atlas del arbusto de rosetas (`vegetacion_matematica.md` §3.14): las
    /// casillas de mata son rosetas de hojas en punta.
    /// </summary>
    public static readonly ClumpAtlas RosetteClumpAtlas = LeafAtlasLib.BuildClumpAtlas(LeafKind.Pointed, rosettes: true);

    /// <summary>
    /// Arbusto de rosetas (`vegetacion_matematica.md` §3.14, etapa 2): una
    /// cúpula de matas-roseta que miran a la cámara (§3.10), con un núcleo
    /// oscuro que tapa el hueco del medio.
    ///
    /// - Las matas van en una espiral de Fibonacci sobre la cúpula
    ///   (`center`, `radii`), a 0,82–0,90 de su radio, sin las de abajo
    ///   (y &lt; −0,3; en el LOD1, &lt; −0,12): [count] chicas en el LOD0 de ancho
    ///   [width], las de abajo hasta 30 % más chicas.
    /// - Color: del verde hondo abajo al lima pálido arriba (suavizado de la
    ///   altura y un cuarto de sol); la oclusión baja hacia la base (0,6 → 1).
    /// - LOD1: [count1] matas de ancho [width1], 14 % más claras (como el
    ///   roble, §3.13: el paso no se nota).
    /// </summary>
    public static (MeshArraysOfMeshArrays Lod0, MeshArraysOfMeshArrays Lod1) BuildRosetteBush(long seed, double height, long count = 56, long count1 = 18, double? width = default, double? width1 = default, ClumpAtlas atlas = null, Vector3 low = null, Vector3 high = null, Vector3 core = null, bool grounded = false)
    {
        // Por defecto, las rosetas de §3.14; la mata WW (§3.15) pasa las matas
        // del roble y sus colores.
        var clumps = atlas ?? BushGeometryLib.RosetteClumpAtlas;
        var center = Vector3.Create(0.0, 0.46 * height, 0.0);
        var radii = Vector3.Create(0.5 * height, 0.48 * height, 0.5 * height);
        double w0 = width ?? (0.34 * height);
        double w1 = width1 ?? (0.58 * height);
        MeshArraysOfMeshArrays lod(long n, double w, double tint, long salt, double floor)
        {
            var rng = new DartRandom(seed * 7919 + salt);
            var b = new MeshBuilder();
            // [grounded] (la cúpula WW): el núcleo baja hasta la base (centro a
            // 0,22·H; su punta de abajo, a −0,6 del radio, queda a ~0,01·H), sin
            // el hueco oscuro que dejaba flotando la mata (el dueño, 2026-12-17;
            // antes la punta quedaba a 0,15·H).
            Vector3 coreCenter = grounded ? Vector3.Create(0.0, 0.22 * height, 0.0) : center;
            BushGeometryLib._core(b, coreCenter, radii * 0.72, (core ?? Vector3.Create(0.16, 0.36, 0.17)) * tint);
            double turn = rng.NextDouble() * 2L * System.Math.PI;
            // Tantos puntos de la espiral como para que [n] queden sobre [floor].
            long total = grounded ? D.Ceil(((n * 2) / (1L - floor))) : D.Round((n * 1.45));
            var dirs = D.Build(new DartList<Vector3>(), l1_ =>
            {
                foreach (var d in ClusterGeometryLib.FibonacciSphere(total))
                {
                    if (d.Y > floor)
                    {
                        l1_.Add(d);
                    }
                }
            });
            var sun = Vector3.Create(-0.45, 0.8, 0.4);
            sun.Normalize();
            DartList<(long, long, long)> faces = new DartList<(long, long, long)>();
            foreach (var d0 in dirs.Take(n))
            {
                var d = Matrix3.RotationY(turn).Transformed(d0);
                d.Normalize();
                var at = center + (Vector3.Create(d.X * radii.X, d.Y * radii.Y, d.Z * radii.Z) * (0.82 + 0.08 * rng.NextDouble()));
                double h = D.Clamp((double)((at.Y - (center.Y - radii.Y)) / (2L * radii.Y)), 0.0, 1.0);
                double lit = D.Clamp((double)(d.Dot(sun) * 0.5 + 0.5), 0.0, 1.0);
                // Contraste vertical de la referencia: abajo verde hondo, arriba
                // lima pálido casi amarillo en las puntas.
                double hs = h * h * (3L - 2L * h);
                double warm = D.Clamp((double)(0.85 * hs + 0.25 * lit - 0.08), 0.0, 1.0);
                // El lima pálido lo pone el atlas (el shader lo eleva al cuadrado:
                // multiplicar un rojo casi nulo no lo aclara); el vértice solo
                // oscurece la base hacia el verde hondo.
                var lo = low ?? Vector3.Create(0.3, 0.52, 0.36);
                var hi = high ?? Vector3.Create(1.25, 1.2, 0.95);
                double ao = 0.6 + 0.4 * h;
                var c = (lo + ((hi - lo) * warm)) * (ao * tint);
                long variant = rng.NextInt(clumps.Variants);
                double roll = (rng.NextDouble() * 2L - 1L) * LeafAtlasLib.BillboardRollMax;
                // Las de abajo, más chicas: la base se lee redonda, sin punta.
                double ww = w * (0.85 + 0.3 * rng.NextDouble()) * (0.7 + 0.3 * h);
                var n0 = d.Normalized();
                var ids = D.Build(new DartList<long>(), l2_ =>
                {
                    foreach (var uv in clumps.Outlines[variant])
                    {
                        l2_.Add(b.Vertex(at, n0, c * (0.9 + 0.2 * (0.5 - uv.Y)), SurfaceMark.CardLeaves, u: LeafAtlasLib.PackBillboardUv(clumps.AtlasUv(variant, uv), ww, roll).X, v: LeafAtlasLib.PackBillboardUv(clumps.AtlasUv(variant, uv), ww, roll).Y));
                    }
                });
                for (long j = 1; j + 1 < ids.Length; j++)
                {
                    b.Triangle(ids[0], ids[j], ids[j + 1]);
                    faces.Add((ids[0], ids[j + 1], ids[j]));
                }
            }
            // La cara de atrás (el material recorta las de atrás), como el roble.
            foreach (var it3_ in faces)
            {
                long i0 = it3_.Item1;
                long i1 = it3_.Item2;
                long i2 = it3_.Item3;
                b.Triangle(i0, i1, i2);
            }
            return b.Build();
        }
        // [grounded]: las matas bajan hasta −0,7 de la cúpula (la de más abajo,
        // a ~0,18·H con su medio ancho): la masa llega al suelo.
        return (Lod0: lod(count, w0, 1.0, 1L, grounded ? -0.7 : -0.3), Lod1: lod(count1, w1, 1.14, 2L, grounded ? -0.55 : -0.12));
    }

    /// <summary>
    /// La fruta de la mata de bayas sobre la cúpula de [buildRosetteBush] con
    /// el mismo [height] (§3.15 de vegetacion_matematica.md, `recursos.md`
    /// §5.7.1): 6–8 racimos de 3 bayas chicas, rojas o moradas, asomados
    /// entre las matas (a 0,97 del radio, donde terminan), de la mitad de
    /// arriba y los costados. Cada baya es un octaedro de 8 triángulos, oscuro
    /// abajo y con la punta de arriba clara (un brillo, no un cuadrado plano).
    /// </summary>
    public static MeshArraysOfMeshArrays BuildDomeBerries(long seed, double height)
    {
        var rng = new DartRandom(seed * 31 + 7);
        var center = Vector3.Create(0.0, 0.46 * height, 0.0);
        var radii = Vector3.Create(0.5 * height, 0.48 * height, 0.5 * height);
        var b = new MeshBuilder();
        bool red = rng.NextBool();
        Vector3 color = red ? Vector3.Create(0.5, 0.03, 0.06) : Vector3.Create(0.22, 0.05, 0.34);
        Vector3 shine = red ? Vector3.Create(0.95, 0.35, 0.3) : Vector3.Create(0.6, 0.4, 0.8);
        double r = 0.022 * height;
        var dirs = ClusterGeometryLib.FibonacciSphere(30L);
        dirs.RemoveWhere((Vector3 d) => d.Y < (-0.1));
        dirs.Shuffle(rng);
        long n = 6 + rng.NextInt(3L);
        var axes = DartList<(double, double, double)>.Unmodifiable(new (double, double, double)[]
        {
            (1.0, 0.0, 0.0),
            (-1.0, 0.0, 0.0),
            (0.0, 1.0, 0.0),
            (0.0, -1.0, 0.0),
            (0.0, 0.0, 1.0),
            (0.0, 0.0, -1.0),
        });
        var faces = DartList<DartList<long>>.Unmodifiable(new DartList<long>[]
        {
            DartList<long>.Unmodifiable(new long[] { 0L, 2L, 4L }),
            DartList<long>.Unmodifiable(new long[] { 4L, 2L, 1L }),
            DartList<long>.Unmodifiable(new long[] { 1L, 2L, 5L }),
            DartList<long>.Unmodifiable(new long[] { 5L, 2L, 0L }),
            DartList<long>.Unmodifiable(new long[] { 4L, 3L, 0L }),
            DartList<long>.Unmodifiable(new long[] { 1L, 3L, 4L }),
            DartList<long>.Unmodifiable(new long[] { 5L, 3L, 1L }),
            DartList<long>.Unmodifiable(new long[] { 0L, 3L, 5L }),
        });
        foreach (var d in dirs.Take(n))
        {
            var hub = center + (Vector3.Create(d.X * radii.X, d.Y * radii.Y, d.Z * radii.Z) * (0.97 + 0.03 * rng.NextDouble()));
            // Un racimo: 3 bayas en triángulo sobre la superficie.
            var t1 = d.Cross(Vector3.Create(0.0, 1.0, 0.01)).Normalized();
            var t2 = d.Cross(t1).Normalized();
            double tint = 0.85 + 0.3 * rng.NextDouble();
            for (long k = 0; k < 3; k++)
            {
                double a = ((2L * System.Math.PI * k) / 3L) + rng.NextDouble() * 0.6;
                var at = hub + (((t1 * System.Math.Cos(a)) + (t2 * System.Math.Sin(a))) * (r * 1.25));
                var ids = D.Build(new DartList<long>(), l4_ =>
                {
                    foreach (var it5_ in axes)
                    {
                        double x = it5_.Item1;
                        double y = it5_.Item2;
                        double z = it5_.Item3;
                        l4_.Add(b.Vertex(at + (Vector3.Create(x, y, z) * r), Vector3.Create(x, y, z), ((y > 0L) ? shine : color) * tint, SurfaceMark.Plain));
                    }
                });
                foreach (var f in faces)
                {
                    b.Triangle(ids[f[0]], ids[f[1]], ids[f[2]]);
                }
            }
        }
        return b.Build();
    }

    /// <summary>Núcleo: un octaedro achatado y oscuro (8 triángulos) bajo las matas.</summary>
    public static void _core(MeshBuilder b, Vector3 c, Vector3 r, Vector3 color)
    {
        var axes = DartList<Vector3>.Of(new Vector3[]
        {
            Vector3.Create(1.0, 0.0, 0.0),
            Vector3.Create(-1.0, 0.0, 0.0),
            Vector3.Create(0.0, 1.0, 0.0),
            Vector3.Create(0.0, -0.6, 0.0),
            Vector3.Create(0.0, 0.0, 1.0),
            Vector3.Create(0.0, 0.0, -1.0),
        });
        var ids = D.Build(new DartList<long>(), l6_ =>
        {
            foreach (var a in axes)
            {
                l6_.Add(b.Vertex(c + Vector3.Create(a.X * r.X, a.Y * r.Y, a.Z * r.Z), a.Normalized(), color, SurfaceMark.Plain));
            }
        });
        var faces = DartList<DartList<long>>.Unmodifiable(new DartList<long>[]
        {
            DartList<long>.Unmodifiable(new long[] { 0L, 2L, 4L }),
            DartList<long>.Unmodifiable(new long[] { 4L, 2L, 1L }),
            DartList<long>.Unmodifiable(new long[] { 1L, 2L, 5L }),
            DartList<long>.Unmodifiable(new long[] { 5L, 2L, 0L }),
            DartList<long>.Unmodifiable(new long[] { 4L, 3L, 0L }),
            DartList<long>.Unmodifiable(new long[] { 1L, 3L, 4L }),
            DartList<long>.Unmodifiable(new long[] { 5L, 3L, 1L }),
            DartList<long>.Unmodifiable(new long[] { 0L, 3L, 5L }),
        });
        foreach (var f in faces)
        {
            b.Triangle(ids[f[0]], ids[f[1]], ids[f[2]]);
        }
    }
}
