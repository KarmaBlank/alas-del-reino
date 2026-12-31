// Traducido de features/scenery/data/tree_geometry.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Data;


/// <summary>
/// Las partes de la malla, en orden, como rangos de índices (de a 3 por
/// triángulo): la tala separa tocón, tronco caído y trozos sin regenerar
/// nada (§26.4).
/// </summary>
public partial class TreePart
{
    public readonly string Name;
    /// <summary>Rango [start, end) en `indices`.</summary>
    public readonly long Start;
    /// <summary>Rango [start, end) en `indices`.</summary>
    public readonly long End;

    public TreePart(string name, long start, long end)
    {
        this.Name = name;
        this.Start = start;
        this.End = end;
    }

    public long Triangles
    {
        get => D.DivInt((End - Start), 3);
    }
}

/// <summary>Un nivel de detalle del árbol: la malla y sus partes.</summary>
public partial class TreeLod
{
    public readonly MeshArraysOfMeshArrays Mesh;
    public readonly DartList<TreePart> Parts;
    /// <summary>
    /// Triángulos «cara de atrás» de los planos (mismos vértices, giro al
    /// revés; van al final de la copa). No cuentan en el tope.
    /// </summary>
    public readonly long Twins;
    /// <summary>
    /// Caras de las hojas sueltas (§3.9 de `vegetacion_matematica.md`, con
    /// sus caras de atrás). Tienen tope propio ([maxSingleLeaves]): las
    /// manda el sobredibujo, no el triángulo.
    /// </summary>
    public readonly long LeafFaces;
    /// <summary>Caras de las ramitas (§3.12): tope propio ([maxTwigFaces]).</summary>
    public readonly long TwigFaces;

    public TreeLod(MeshArraysOfMeshArrays mesh, DartList<TreePart> parts, long twins = 0, long leafFaces = 0, long twigFaces = 0)
    {
        this.Mesh = mesh;
        this.Parts = parts;
        this.Twins = twins;
        this.LeafFaces = leafFaces;
        this.TwigFaces = twigFaces;
    }

    /// <summary>Caras de verdad: lo que cuenta en el tope del nivel.</summary>
    public long Faces
    {
        get => Mesh.TriangleCount - Twins - LeafFaces - TwigFaces;
    }

    public TreePart Part(string name)
    {
        return Parts.FirstWhere((TreePart p) => p.Name == name);
    }
}

/// <summary>El árbol de hoja matemático (§26.4).</summary>
public partial class TreeMesh
{
    public readonly TreeLod Lod0;
    public readonly TreeLod Lod1;
    public readonly global::Worldloom.Features.Scenery.Data.Skeleton Skeleton;
    public readonly Vector3 CrownCenter;
    public readonly Vector3 CrownRadii;

    public TreeMesh(TreeLod lod0, TreeLod lod1, global::Worldloom.Features.Scenery.Data.Skeleton skeleton, Vector3 crownCenter, Vector3 crownRadii)
    {
        this.Lod0 = lod0;
        this.Lod1 = lod1;
        this.Skeleton = skeleton;
        this.CrownCenter = crownCenter;
        this.CrownRadii = crownRadii;
    }
}

/// <summary>
/// Una masa de la copa: la rama madre que la lleva, sus puntas, el
/// centro, el radio y hacia dónde mira (afuera del tronco y algo arriba).
/// </summary>
public partial class CrownMass
{
    public readonly long Branch;
    public readonly DartList<long> Tips;
    public readonly Vector3 Center;
    public readonly double Radius;
    public readonly Vector3 Out;

    public CrownMass(long branch, DartList<long> tips, Vector3 center, double radius, Vector3 @out)
    {
        this.Branch = branch;
        this.Tips = tips;
        this.Center = center;
        this.Radius = radius;
        this.Out = @out;
    }
}

public partial class FacetPiece
{
    public readonly Vector3 At;
    public readonly double Radius;
    public readonly DartList<Vector3> Local;
    public readonly DartList<Vector3> Coarse;
    public readonly Vector3 Color;
    public readonly Vector3 MassC;
    public readonly double MassR;
    public readonly double Phase;
    public readonly double Weight;

    public FacetPiece(Vector3 at, double radius, DartList<Vector3> local, DartList<Vector3> coarse, Vector3 color, Vector3 massC, double massR, double phase, double weight)
    {
        this.At = at;
        this.Radius = radius;
        this.Local = local;
        this.Coarse = coarse;
        this.Color = color;
        this.MassC = massC;
        this.MassR = massR;
        this.Phase = phase;
        this.Weight = weight;
    }
}
public static partial class TreeGeometryLib
{
    /// <summary>
    /// Topes de triángulos del árbol entero (`scenery_v2.md` §26.4): la meta
    /// del 5× (≤ 37 000 triángulos de árboles por cuadro en el bosque denso;
    /// las hojas sueltas y las ramitas del LOD0 tienen tope aparte). El LOD1
    /// va a 220 (antes 120) por §3.13 de `vegetacion_matematica.md`: ~40
    /// matas más chicas y ramas, para que el paso desde el LOD0 no se note.
    /// </summary>
    public static readonly (long Lod0, long Lod1) TreeBudget = (Lod0: 600L, Lod1: 220L);
    /// <summary>Alto del corte de la tala (el tocón queda debajo).</summary>
    public const double StumpHeight = 0.6;
    /// <summary>Alto del anillo a ras del suelo (donde muerde el hacha, §26.4).</summary>
    public const double GroundRingHeight = 0.12;
    /// <summary>Radio de una ramita: el del esqueleto un poco más fino (§3.12).</summary>
    public const double TwigRadiusScale = 0.75;
    /// <summary>
    /// Tope de hojas sueltas por árbol (§3.9 y §3.13): desde que de cerca se
    /// suman encima de las matas, 400 (antes 600). Se ven igual y cuestan
    /// menos a 6 u.
    /// </summary>
    public const long MaxSingleLeaves = 400;
    /// <summary>Tope de caras de las ramitas por árbol (§3.12): medido ~1 200.</summary>
    public const long MaxTwigFaces = 1400;
    /// <summary>Parte de las matas que queda de fondo detrás de las hojas sueltas.</summary>
    public const double BackingShare = 0.3;
    /// <summary>Hojas por ramita de una mata de 1,0.</summary>
    public const double LeavesPerClumpDefault = 8.0;
    /// <summary>
    /// Antiprisma triangular (el LOD1 de cada pieza, 8 caras): un triángulo
    /// arriba y otro abajo girado 60°.
    /// </summary>
    public static readonly DartList<Vector3> FacetAntiprism = D.Build(new DartList<Vector3>(), l1_ =>
    {
        for (long k = 0; k < 6; k++)
        {
            l1_.Add(Vector3.Create(System.Math.Cos((k * System.Math.PI) / 3L), D.IsEven(k) ? 0.6 : -0.6, System.Math.Sin((k * System.Math.PI) / 3L)));
        }
    });
    public static readonly DartList<(long, long, long)> FacetAntiprismFaces = DartList<(long, long, long)>.Unmodifiable(new (long, long, long)[]
    {
        (0L, 2L, 4L),
        (1L, 3L, 5L),
        (0L, 1L, 2L),
        (2L, 3L, 4L),
        (4L, 5L, 0L),
        (1L, 2L, 3L),
        (3L, 4L, 5L),
        (5L, 0L, 1L),
    });
    /// <summary>
    /// Bipirámide hexagonal (12 caras): un hexágono en el plano xz y un pico
    /// arriba y otro abajo. Estirada en x y fina en y es una placa con nervio
    /// (las frondas del pino facetado, §3.16).
    /// </summary>
    public static readonly DartList<Vector3> FacetBipyramid = D.Build(new DartList<Vector3>(), l2_ =>
    {
        for (long k = 0; k < 6; k++)
        {
            l2_.Add(Vector3.Create(System.Math.Cos((k * System.Math.PI) / 3L), 0.0, System.Math.Sin((k * System.Math.PI) / 3L)));
        }
        l2_.Add(Vector3.Create(0.0, 1.0, 0.0));
        l2_.Add(Vector3.Create(0.0, -1.0, 0.0));
    });
    public static readonly DartList<(long, long, long)> FacetBipyramidFaces = DartList<(long, long, long)>.Unmodifiable(new (long, long, long)[]
    {
        (6L, 0L, 1L),
        (6L, 1L, 2L),
        (6L, 2L, 3L),
        (6L, 3L, 4L),
        (6L, 4L, 5L),
        (6L, 5L, 0L),
        (7L, 1L, 0L),
        (7L, 2L, 1L),
        (7L, 3L, 2L),
        (7L, 4L, 3L),
        (7L, 5L, 4L),
        (7L, 0L, 5L),
    });
    public static readonly DartList<(long, long, long)> FacetIcoFaces = DartList<(long, long, long)>.Unmodifiable(new (long, long, long)[]
    {
        (0L, 11L, 5L),
        (0L, 5L, 1L),
        (0L, 1L, 7L),
        (0L, 7L, 10L),
        (0L, 10L, 11L),
        (1L, 5L, 9L),
        (5L, 11L, 4L),
        (11L, 10L, 2L),
        (10L, 7L, 6L),
        (7L, 1L, 8L),
        (3L, 9L, 4L),
        (3L, 4L, 2L),
        (3L, 2L, 6L),
        (3L, 6L, 8L),
        (3L, 8L, 9L),
        (4L, 9L, 5L),
        (2L, 4L, 11L),
        (6L, 2L, 10L),
        (8L, 6L, 7L),
        (9L, 8L, 1L),
    });

    /// <summary>
    /// Arma el árbol de hoja de la [seed] (§26.4):
    ///
    /// 1. El esqueleto de §26.3.
    /// 2. **La copa es una sola malla.** En cada punta del esqueleto crece un
    ///    racimo de hojas candidatas (la forma de crecer, §26.2), y la prueba
    ///    de visibilidad se hace con el árbol entero: una hoja tapada por las
    ///    de otros racimos no se dibuja. Se quedan las más expuestas y
    ///    repartidas hasta el tope.
    /// 3. **La madera se poda por grosor:** lo que tapa la copa no se dibuja;
    ///    el radio de corte sube hasta entrar en el tope. Lados según el
    ///    grosor (6 / 4 / 3).
    /// 4. Luz de copa: normal mezclada con la de la envolvente y oscuro por
    ///    dentro y abajo (AO por profundidad).
    /// 5. Orden de la malla: tocón, tronco, ramas, raíces, copa.
    /// </summary>
    public static TreeMesh BuildTree(long seed, SkeletonParams @params = null, Vector3 leafColor = null, long? lod0Budget = default)
    {
        var s = @params ?? SkeletonParams.Oak;
        var sk = BranchSkeletonLib.GrowSkeleton(s, seed);
        var rng = new DartRandom(seed * 7919 + 13);
        var green = leafColor ?? Vector3.Create(0.27, 0.55, 0.2);
        var center = s.CrownCenter;
        var radii = s.CrownRadii;
        // --- Racimos: las puntas más afuera y más repartidas ----------------
        // La copa de la referencia son ~10 matas de hojas. Cada punta del
        // esqueleto es un racimo posible; se eligen por muestreo del punto más
        // lejano (cobertura pareja) entre las de afuera de la copa: las de
        // adentro las tapan las demás (la prueba de visibilidad a nivel árbol).
        Vector3 q(Vector3 p)
        {
            return Vector3.Create((p.X - center.X) / radii.X, (p.Y - center.Y) / radii.Y, (p.Z - center.Z) / radii.Z);
        }
        var outer = D.Build(new DartList<Vector3>(), l3_ =>
        {
            foreach (long i in sk.Tips)
            {
                if (q(sk.Nodes[i].P).Length > 0.55)
                {
                    l3_.Add(sk.Nodes[i].P);
                }
            }
        });
        if (outer.IsEmpty)
        {
            outer.AddAll(D.Build(new DartList<Vector3>(), l4_ =>
            {
                foreach (long i in sk.Tips)
                {
                    l4_.Add(sk.Nodes[i].P);
                }
            }));
        }
        DartList<Vector3> spread(long n)
        {
            // Primero la más alta (la copa siempre tiene tope).
            var @out = DartList<Vector3>.Of(new Vector3[] { outer.Reduce((Vector3 a, Vector3 b) => (a.Y > b.Y) ? a : b) });
            while (@out.Length < n && @out.Length < outer.Length)
            {
                Vector3 best = default;
                double bd = -1.0;
                foreach (var p in outer)
                {
                    double d = @out.Map((Vector3 o) => o.DistanceTo(p)).Reduce(System.Math.Min);
                    if (d > bd)
                    {
                        bd = d;
                        best = p;
                    }
                }
                @out.Add(best);
            }
            return @out;
        }
        // Normal de la envolvente en p (afuera de la copa).
        Vector3 envNormal(Vector3 p)
        {
            var v = q(p);
            var n = Vector3.Create(v.X / radii.X, v.Y / radii.Y, v.Z / radii.Z);
            return (n.Length2 < 1e-9) ? Vector3.Create(0.0, 1.0, 0.0) : n.Normalized();
        }
        // Una mata: [count] hojas en roseta que miran afuera, se pisan en el
        // centro (sin hueco) y caen un poco por el borde.
        DartList<LeafPlacement> clump(Vector3 tip, long count, double size)
        {
            var n = envNormal(tip);
            var t0 = n.Cross((System.Math.Abs(n.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
            t0.Normalize();
            var t1 = n.Cross(t0);
            double turn = rng.NextDouble() * 2L * System.Math.PI;
            // Un poco hacia el centro: las matas vecinas se pisan.
            var @base = center + ((tip - center) * 0.85);
            return D.Build(new DartList<LeafPlacement>(), l5_ =>
            {
                for (long kLoop = 0; kLoop < count; kLoop++)
                {
                    long k = kLoop;
                    l5_.Add(((System.Func<LeafPlacement>)(() =>
                    {
                        double a = turn + ((k * 2 * System.Math.PI) / count) + (rng.NextDouble() - 0.5) * 0.5;
                        var radial = (t0 * System.Math.Cos(a)) + (t1 * System.Math.Sin(a));
                        // Inclinada hacia afuera de la copa y un poco hacia abajo.
                        // Domo: bien inclinada hacia afuera (se ve también de costado).
                        var axis = (radial + (n * 0.75) + Vector3.Create(0.0, -0.1, 0.0));
                        axis.Normalize();
                        var up = (n - (axis * n.Dot(axis)));
                        up.Normalize();
                        double s2 = size * (0.85 + 0.3 * rng.NextDouble());
                        return new LeafPlacement(@base - (axis * s2 * 0.35), axis, up, s2);
                    }))());
                }
            });
        }
        // Luz de copa (§26.4.4).
        (Vector3, Vector3) shade(Vector3 p, Vector3 leafN, Vector3 _)
        {
            var q2 = Vector3.Create((p.X - center.X) / radii.X, (p.Y - center.Y) / radii.Y, (p.Z - center.Z) / radii.Z);
            double depth = D.Clamp((double)q2.Length, 0.0, 1.0);
            var env = Vector3.Create(q2.X / radii.X, q2.Y / radii.Y, q2.Z / radii.Z);
            env.Normalize();
            var n = ((env * 0.65) + (leafN * 0.35));
            n.Normalize();
            double h = D.Clamp((double)((p.Y - (center.Y - radii.Y)) / (2L * radii.Y)), 0.0, 1.0);
            return (n, green * ((0.55 + 0.45 * depth) * (0.78 + 0.22 * h)));
        }
        var leaf = LeafParams.Of(LeafKind.Oak);
        var leaf8 = LeafGeometryLib.BuildLeaf(leaf.Detail(plain: true, samples: 3L, widthScale: 1.5), petiole: 0.0, color: green, rib: DartList<double>.Unmodifiable(new double[] { 0.0, 0.5, 1.0 }));
        var leaf6 = LeafGeometryLib.BuildLeaf(leaf.Detail(plain: true, samples: 2L, widthScale: 1.5), petiole: 0.0, color: green, rib: DartList<double>.Unmodifiable(new double[] { 0.0, 0.5, 1.0 }));
        TreeLod lod(long budget, long woodBudget, MeshArraysOfMeshArrays leafMesh, long perClump, double size, bool roots, long trunkSides)
        {
            var b = new MeshBuilder();
            DartList<TreePart> parts = new DartList<TreePart>();
            TreeGeometryLib._wood(b, sk, parts, woodBudget, roots: roots, trunkSides: trunkSides);
            long start = b.TriangleCount * 3;
            long leaves = D.DivInt((budget - b.TriangleCount), leafMesh.TriangleCount);
            foreach (var tip in spread(D.DivInt(leaves, perClump)))
            {
                foreach (var p in clump(tip, perClump, size))
                {
                    ClusterGeometryLib.AppendLeaf(b, leafMesh, p, shade: shade);
                }
            }
            parts.Add(new TreePart("copa", start, b.TriangleCount * 3));
            return new TreeLod(b.Build(), parts);
        }
        return new TreeMesh(((System.Func<TreeLod>)(() =>
        {
            long budget = lod0Budget ?? TreeGeometryLib.TreeBudget.Lod0;
            double k = System.Math.Sqrt((double)budget / TreeGeometryLib.TreeBudget.Lod0);
            return lod(budget: budget, woodBudget: D.Round((200L * System.Math.Min(k, 1.6))), leafMesh: leaf8, perClump: D.Round((5L * k)), size: 1.8 / System.Math.Sqrt(k), roots: true, trunkSides: 6L);
        }))(), lod(budget: TreeGeometryLib.TreeBudget.Lod1, woodBudget: 30L, leafMesh: leaf6, perClump: 3L, size: 2.8, roots: false, trunkSides: 4L), sk, center, radii);
    }

    /// <summary>
    /// Radio del tronco a la altura [y] (sobre la base): el del primer nodo
    /// arriba del pie, más el ensanche de la base que se apaga en ~0,25 u
    /// (el pie está enterrado a −0,25 con todo el ensanche).
    /// </summary>
    public static double TrunkRadiusAt(Skeleton sk, double y)
    {
        var n = sk.Nodes;
        var @base = ((BranchNode)(object)n.First);
        if (@base.Children.IsEmpty)
        {
            return @base.Radius;
        }
        long main = D.L(@base.Children.First);
        foreach (long c in @base.Children)
        {
            if (n[c].Radius > n[main].Radius)
            {
                main = c;
            }
        }
        double trunk = n[main].Radius;
        double flare = @base.Radius - trunk;
        return trunk + flare * System.Math.Exp((-(y - @base.P.Y)) / 0.25);
    }

    /// <summary>
    /// La madera podada por grosor, en partes (tocón, tronco, ramas,
    /// raíces). El radio de corte sube hasta que entra en [budget]. Devuelve
    /// los nodos que dibujó (lo demás lo pueden dibujar las ramitas, §3.12).
    /// </summary>
    public static DartSet<long> _wood(MeshBuilder b, Skeleton sk, DartList<TreePart> parts, long budget, bool roots, long trunkSides, DartSet<long> keep = null)
    {
        keep ??= new DartSet<long>();
        var nodes = sk.Nodes;
        // La cadena del tronco: del pie, siempre por el hijo más grueso.
        var trunk = DartList<long>.Of(new long[] { 0L });
        while (nodes[D.L(trunk.Last)].Children.IsNotEmpty)
        {
            var n = nodes[D.L(trunk.Last)];
            long main = D.L(n.Children.First);
            foreach (long c in n.Children)
            {
                if (nodes[c].Radius > nodes[main].Radius)
                {
                    main = c;
                }
            }
            // El tronco termina en la primera horqueta de verdad (el hijo
            // principal ya no lleva casi todo el grosor): de ahí arriba son ramas.
            if (n.Children.Length > 1 && nodes[main].Radius < n.Radius * 0.85)
            {
                break;
            }
            trunk.Add(main);
        }
        var inTrunk = trunk.ToSet();
        double cut = 0.05;
        for (long guard = 0; guard < 40; guard++)
        {
            var probe = new MeshBuilder();
            TreeGeometryLib._emitWood(probe, sk, trunk, inTrunk, cut, null, roots: roots, trunkSides: trunkSides, keep: keep);
            if (probe.TriangleCount <= budget)
            {
                break;
            }
            cut *= 1.12;
        }
        return TreeGeometryLib._emitWood(b, sk, trunk, inTrunk, cut, parts, roots: roots, trunkSides: trunkSides, keep: keep);
    }

    /// <summary>
    /// Color de la corteza en [p] (§3.12): castaño oscuro, más claro arriba,
    /// con una variación de ±12 % por nodo (antes beige plano en el juego).
    /// </summary>
    public static Vector3 BarkTint(Vector3 p)
    {
        (double, double, double) bark = (0.27, 0.17, 0.11);
        double h = System.Math.Sin(p.X * 12.9898 + p.Y * 78.233 + p.Z * 37.719) * 43758.5453;
        double jitter = 1L + 0.24 * (h - System.Math.Floor((double)h) - 0.5);
        double k = (0.78 + 0.22 * D.Clamp((double)(p.Y / 2L), 0.0, 1.0)) * jitter;
        return Vector3.Create(bark.Item1 * k, bark.Item2 * k, bark.Item3 * k);
    }

    public static DartSet<long> _emitWood(MeshBuilder b, Skeleton sk, DartList<long> trunk, DartSet<long> inTrunk, double cut, DartList<TreePart> parts, bool roots, long trunkSides, DartSet<long> keep = null)
    {
        keep ??= new DartSet<long>();
        var nodes = sk.Nodes;
        Vector3 tint(Vector3 p)
        {
            return TreeGeometryLib.BarkTint(p);
        }
        // Las ramas, de 3 lados (las tapan las hojas); solo las madre muy
        // gruesas, de 4.
        long sidesOf(long i)
        {
            return inTrunk.Contains(i) ? trunkSides : ((nodes[i].Radius > 0.16 && trunkSides > 4) ? 4L : 3L);
        }
        DartList<long> ring(Vector3 c, Vector3 d, double r, long sides, double h = 0.0)
        {
            // h > 0: sección elíptica parada (aleta de raíz) de ancho r y alto h.
            Vector3 e1 = default;
            Vector3 e2 = default;
            if (h > 0L)
            {
                var o6_ = Vector3.Create(d.Z, 0.0, -d.X);
                o6_.Normalize();
                e1 = o6_;
                var o7_ = d.Cross(e1);
                o7_.Normalize();
                e2 = o7_;
            }
            else
            {
                Vector3 t0 = (System.Math.Abs(d.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 0.0, 1.0);
                var o8_ = (t0 - (d * d.Dot(t0)));
                o8_.Normalize();
                e1 = o8_;
                var o9_ = d.Cross(e1);
                o9_.Normalize();
                e2 = o9_;
            }
            double rh = (h > 0L) ? h : r;
            return D.Build(new DartList<long>(), l10_ =>
            {
                for (long kLoop = 0; kLoop < sides; kLoop++)
                {
                    long k = kLoop;
                    l10_.Add(((System.Func<long>)(() =>
                    {
                        double a = (k * 2 * System.Math.PI) / sides;
                        var o = (e1 * (r * System.Math.Cos(a))) + (e2 * (rh * System.Math.Sin(a)));
                        var n = ((e1 * (System.Math.Cos(a) / r)) + (e2 * (System.Math.Sin(a) / rh)));
                        n.Normalize();
                        return b.Vertex(c + o, n, tint(c), SurfaceMark.Bark);
                    }))());
                }
            });
        }
        void tube(DartList<long> lo, DartList<long> hi)
        {
            long s = lo.Length;
            for (long k = 0; k < s; k++)
            {
                long k1 = D.Mod((k + 1), s);
                var o11_ = b;
                o11_.Triangle(lo[k], lo[k1], hi[k]);
                o11_.Triangle(lo[k1], hi[k1], hi[k]);
            }
        }
        void cap(DartList<long> r, Vector3 at, Vector3 d)
        {
            long tip = b.Vertex(at, d, tint(at), SurfaceMark.Bark);
            for (long k = 0; k < r.Length; k++)
            {
                b.Triangle(r[k], r[D.Mod((k + 1), r.Length)], tip);
            }
        }
        Vector3 dirAt(DartList<Vector3> chain, long j)
        {
            Vector3 a = (j > 0) ? chain[j] - chain[j - 1] : chain[1] - chain[0];
            Vector3 c = (j + 1 < chain.Length) ? chain[j + 1] - chain[j] : a;
            var o12_ = (a.Normalized() + c.Normalized());
            o12_.Normalize();
            return o12_;
        }
        // Una cadena de nodos como tubo (anillos en cada nodo).
        void chainTube(DartList<long> chain, Vector3 from, double? fromR)
        {
            var pts2 = D.Build(new DartList<Vector3>(), l13_ =>
            {
                if (from is { } t14_) l13_.Add(t14_);
                foreach (long i in chain)
                {
                    l13_.Add(nodes[i].P);
                }
            });
            var rs2 = D.Build(new DartList<double>(), l15_ =>
            {
                if (fromR is { } t16_) l15_.Add(t16_);
                foreach (long i in chain)
                {
                    l15_.Add(nodes[i].Radius);
                }
            });
            long sides = sidesOf(D.L(chain.First));
            DartList<long> prev2 = default;
            for (long j = 0; j < pts2.Length; j++)
            {
                var r = ring(pts2[j], dirAt(pts2, j), rs2[j], sides);
                if (prev2 is not null)
                {
                    tube(prev2, r);
                }
                prev2 = r;
            }
            var last = ((Vector3)(object)pts2.Last);
            var d = dirAt(pts2, pts2.Length - 1);
            cap(prev2, last + (d * D.R(rs2.Last) * 1.5), d);
        }
        void mark(string name, long start2)
        {
            if (parts is { } t17_) t17_.Add(new TreePart(name, start2, b.TriangleCount * 3));
        }
        // El tronco como lista de puntos y radios. En el detalle (§26.4, la
        // tala) van además anillos a ras del suelo y en el corte del tocón:
        // ahí muerde el hacha y ahí se parte (sin ellos el primer anillo podía
        // quedar a 1,6 u y la V no encontraba el fuste).
        var pts = D.Build(new DartList<Vector3>(), l18_ =>
        {
            foreach (long i in trunk)
            {
                l18_.Add(nodes[i].P.Clone());
            }
        });
        var rs = D.Build(new DartList<double>(), l19_ =>
        {
            foreach (long i in trunk)
            {
                l19_.Add(nodes[i].Radius);
            }
        });
        // Anillos que van sí o sí (además de las dobladas y las puntas).
        var force = DartList<bool>.Filled(pts.Length, false, growable: true);
        if (trunkSides > 4)
        {
            foreach (double y in DartList<double>.Unmodifiable(new double[] { TreeGeometryLib.GroundRingHeight, TreeGeometryLib.StumpHeight }))
            {
                long j = 1;
                while (j < pts.Length && pts[j].Y <= y)
                {
                    j++;
                }
                if (j >= pts.Length)
                {
                    continue;
                }
                // Ya hay un nodo a menos de 0,05: va ese.
                if (System.Math.Abs((pts[j - 1].Y - y)) < 0.05 && j > 1)
                {
                    force[j - 1] = true;
                    continue;
                }
                if (System.Math.Abs((pts[j].Y - y)) < 0.05)
                {
                    force[j] = true;
                    continue;
                }
                var a = pts[j - 1];
                var c = pts[j];
                double f = (y - a.Y) / (c.Y - a.Y);
                pts.Insert(j, a + ((c - a) * f));
                rs.Insert(j, TreeGeometryLib.TrunkRadiusAt(sk, y));
                force.Insert(j, true);
            }
        }
        // Tocón (del pie al corte) y tronco (del corte arriba): partidos en el
        // anillo más cercano al corte.
        long split = 1;
        while (split < pts.Length - 1 && pts[split].Y < TreeGeometryLib.StumpHeight - 1e-9)
        {
            split++;
        }
        long start = b.TriangleCount * 3;
        var @base = ring(nodes[0].P, Vector3.Create(0.0, 1.0, 0.0), nodes[0].Radius, trunkSides);
        // Tapa de abajo.
        long bc = b.Vertex(nodes[0].P, Vector3.Create(0.0, -1.0, 0.0), tint(nodes[0].P), SurfaceMark.Bark);
        for (long k = 0; k < @base.Length; k++)
        {
            b.Triangle(bc, @base[D.Mod((k + 1), @base.Length)], @base[k]);
        }
        // Anillos solo donde dobla (y en el corte); el LOD1, pie-corte-punta.
        var bends = TreeGeometryLib._straighten(pts);
        bool keepRing(long j)
        {
            return (j == split) || (j == (pts.Length - 1)) || force[j] || (trunkSides > 4 && bends[j]);
        }
        var prev = @base;
        for (long j = 1; j <= split; j++)
        {
            if (!keepRing(j))
            {
                continue;
            }
            var r = ring(pts[j], dirAt(pts, j), rs[j], trunkSides);
            tube(prev, r);
            prev = r;
        }
        mark("tocon", start);
        start = b.TriangleCount * 3;
        for (long j = split + 1; j < pts.Length; j++)
        {
            if (!keepRing(j))
            {
                continue;
            }
            var r = ring(pts[j], dirAt(pts, j), rs[j], trunkSides);
            tube(prev, r);
            prev = r;
        }
        cap(prev, ((Vector3)(object)pts.Last) + (dirAt(pts, pts.Length - 1) * D.R(rs.Last)), dirAt(pts, pts.Length - 1));
        mark("tronco", start);
        // Ramas: cada nodo guardado (radio ≥ cut) que nace de otro arma una
        // cadena por su hijo más grueso.
        start = b.TriangleCount * 3;
        var done = D.Build(new DartSet<long>(), l20_ =>
        {
            l20_.AddAll(inTrunk);
        });
        for (long i = 0; i < nodes.Length; i++)
        {
            foreach (long c in nodes[i].Children)
            {
                if (done.Contains(c) || (nodes[c].Radius < cut && (!keep.Contains(c))))
                {
                    continue;
                }
                var chain = DartList<long>.Of(new long[] { c });
                done.Add(c);
                while (true)
                {
                    var n = nodes[D.L(chain.Last)];
                    long? next = default;
                    foreach (long k in n.Children)
                    {
                        if (done.Contains(k) || (nodes[k].Radius < cut && (!keep.Contains(k))))
                        {
                            continue;
                        }
                        if ((next is null) || nodes[k].Radius > nodes[next.Value].Radius)
                        {
                            next = k;
                        }
                    }
                    if (next is null)
                    {
                        break;
                    }
                    // Tramos casi rectos: se salta el anillo (menos triángulos).
                    chain.Add(next.Value);
                    done.Add(next.Value);
                }
                var simple = TreeGeometryLib._straighten(D.Build(new DartList<Vector3>(), l21_ =>
                {
                    foreach (long k in chain)
                    {
                        l21_.Add(nodes[k].P);
                    }
                }));
                chainTube(D.Build(new DartList<long>(), l22_ =>
                {
                    for (long j = 0; j < chain.Length; j++)
                    {
                        if (simple[j])
                        {
                            l22_.Add(chain[j]);
                        }
                    }
                }), nodes[i].P, nodes[c].Radius);
            }
        }
        mark("ramas", start);
        start = b.TriangleCount * 3;
        if (roots)
        {
            // 3 aletas de 4 lados, 3 anillos cada una.
            var rs2 = sk.Roots;
            for (long k = 0; k < rs2.Length && k < 3; k++)
            {
                var root = rs2[D.DivInt((k * rs2.Length), 3)];
                var sel = DartList<(Vector3, double)>.Of(new (Vector3, double)[]
                {
                    root[0],
                    root[D.DivInt(root.Length, 2)],
                    (((Vector3, double))(object)root.Last),
                });
                DartList<long> p = default;
                for (long j = 0; j < sel.Length; j++)
                {
                    var (pt, w2) = sel[j];
                    Vector3 d = (j + 1 < sel.Length) ? (sel[j + 1].Item1 - pt).Normalized() : (pt - sel[j - 1].Item1).Normalized();
                    var r = ring(pt, d, w2, 4L, h: w2 * (2.6 - ((2.0 * j) / (sel.Length - 1))));
                    if (p is not null)
                    {
                        tube(p, r);
                    }
                    p = r;
                }
                var (end, w) = (((Vector3, double))(object)sel.Last);
                cap(p, end + ((end - sel[1].Item1).Normalized() * w), (end - sel[1].Item1).Normalized());
            }
        }
        mark("raices", start);
        return done;
    }

    /// <summary>
    /// Un prisma de 3 lados por los puntos [pts] con radios [rs], con la
    /// punta en cono (las ramitas, §3.12).
    /// </summary>
    public static void _prism(MeshBuilder b, DartList<Vector3> pts, DartList<double> rs)
    {
        DartList<long> prev = default;
        Vector3 dirAt(long j)
        {
            Vector3 a = (j > 0) ? pts[j] - pts[j - 1] : pts[1] - pts[0];
            Vector3 c = (j + 1 < pts.Length) ? pts[j + 1] - pts[j] : a;
            var o23_ = (a.Normalized() + c.Normalized());
            o23_.Normalize();
            return o23_;
        }
        for (long jLoop = 0; jLoop < pts.Length; jLoop++)
        {
            long j = jLoop;
            var d2 = dirAt(j);
            Vector3 t0 = (System.Math.Abs(d2.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 0.0, 1.0);
            var e1 = (t0 - (d2 * d2.Dot(t0)));
            e1.Normalize();
            var e2 = d2.Cross(e1);
            e2.Normalize();
            var c = TreeGeometryLib.BarkTint(pts[j]);
            var ring = D.Build(new DartList<long>(), l24_ =>
            {
                for (long kLoop = 0; kLoop < 3; kLoop++)
                {
                    long k = kLoop;
                    l24_.Add(((System.Func<long>)(() =>
                    {
                        double a = (k * 2 * System.Math.PI) / 3L;
                        var o = (e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a));
                        return b.Vertex(pts[j] + (o * rs[j]), o, c, SurfaceMark.Bark);
                    }))());
                }
            });
            if (prev is not null)
            {
                for (long k = 0; k < 3; k++)
                {
                    long k1 = D.Mod((k + 1), 3);
                    var o25_ = b;
                    o25_.Triangle(prev[k], prev[k1], ring[k]);
                    o25_.Triangle(prev[k1], ring[k1], ring[k]);
                }
            }
            prev = ring;
        }
        var d = dirAt(pts.Length - 1);
        long tip = b.Vertex(((Vector3)(object)pts.Last) + (d * (D.R(rs.Last) * 2L)), d, TreeGeometryLib.BarkTint(((Vector3)(object)pts.Last)), SurfaceMark.Bark);
        for (long k = 0; k < 3; k++)
        {
            b.Triangle(prev[k], prev[D.Mod((k + 1), 3)], tip);
        }
    }

    /// <summary>
    /// Las ramitas del esqueleto que la poda no dibujó (§3.12): cadenas por
    /// el hijo más grueso, anillos solo donde dobla. Se cortan en el borde de
    /// la copa ([center], [radii]): afuera no hay hojas y quedaban palos
    /// pelados asomando.
    /// </summary>
    public static void _skeletonTwigs(MeshBuilder b, Skeleton sk, DartSet<long> drawn, Vector3 center, Vector3 radii, DartList<Vector3> foliage)
    {
        var nodes = sk.Nodes;
        // Solo las que llevan follaje (§3.12): un nodo hace falta si tiene una
        // hoja o una mata a ≤ 0,5 u, o si lleva a otro que hace falta. Así se
        // recortan las puntas peladas sin dejar ramitas sueltas.
        var need = DartList<bool>.Filled(nodes.Length, false);
        for (long i = nodes.Length - 1; i >= 0; i--)
        {
            bool near = false;
            foreach (var f in foliage)
            {
                if (f.DistanceToSquared(nodes[i].P) < 0.25)
                {
                    near = true;
                    break;
                }
            }
            need[i] = near || nodes[i].Children.Any((long c) => need[c]);
        }
        bool inside(long i)
        {
            var p = nodes[i].P;
            double ex = (p.X - center.X) / radii.X;
            double ey = (p.Y - center.Y) / radii.Y;
            double ez = (p.Z - center.Z) / radii.Z;
            return ex * ex + ey * ey + ez * ez <= 0.85;
            // (0,92 del radio)
        }
        var done = D.Build(new DartSet<long>(), l26_ =>
        {
            l26_.AddAll(drawn);
        });
        for (long i = 0; i < nodes.Length; i++)
        {
            if (!done.Contains(i))
            {
                continue;
            }
            foreach (long c in nodes[i].Children)
            {
                if (done.Contains(c) || (!inside(c)) || (!need[c]))
                {
                    continue;
                }
                var chain = DartList<long>.Of(new long[] { c });
                done.Add(c);
                while (true)
                {
                    long? next = default;
                    foreach (long k in nodes[D.L(chain.Last)].Children)
                    {
                        if (done.Contains(k) || (!inside(k)) || (!need[k]))
                        {
                            continue;
                        }
                        if ((next is null) || nodes[k].Radius > nodes[next.Value].Radius)
                        {
                            next = k;
                        }
                    }
                    if (next is null)
                    {
                        break;
                    }
                    chain.Add(next.Value);
                    done.Add(next.Value);
                }
                var pts = D.Build(new DartList<Vector3>(), l27_ =>
                {
                    l27_.Add(nodes[i].P);
                    foreach (long k in chain)
                    {
                        l27_.Add(nodes[k].P);
                    }
                });
                var rs = D.Build(new DartList<double>(), l28_ =>
                {
                    l28_.Add(nodes[c].Radius);
                    foreach (long k in chain)
                    {
                        l28_.Add(nodes[k].Radius);
                    }
                });
                var keep = TreeGeometryLib._straighten(pts);
                TreeGeometryLib._prism(b, D.Build(new DartList<Vector3>(), l29_ =>
                {
                    for (long j = 0; j < pts.Length; j++)
                    {
                        if (keep[j])
                        {
                            l29_.Add(pts[j]);
                        }
                    }
                }), D.Build(new DartList<double>(), l30_ =>
                {
                    for (long j = 0; j < pts.Length; j++)
                    {
                        if (keep[j])
                        {
                            l30_.Add(rs[j] * TreeGeometryLib.TwigRadiusScale);
                        }
                    }
                }));
            }
        }
    }

    /// <summary>El punto del esqueleto (fuera de lo grueso) más cercano a [p].</summary>
    public static Vector3 _nearestTwigPoint(Skeleton sk, Vector3 p)
    {
        var nodes = sk.Nodes;
        var best = ((BranchNode)(object)nodes.Last).P;
        double bd = DartDouble.Infinity;
        for (long i = 1; i < nodes.Length; i++)
        {
            long par = nodes[i].Parent;
            if (par < 0 || nodes[i].Radius > 0.13)
            {
                continue;
            }
            var a = nodes[par].P;
            var z = nodes[i].P;
            var s = z - a;
            double f = (s.Length2 < 1e-12) ? 0.0 : D.Clamp((double)((p - a).Dot(s) / s.Length2), 0.0, 1.0);
            var q = a + (s * f);
            double d = q.DistanceTo(p);
            if (d < bd)
            {
                bd = d;
                best = q;
            }
        }
        return best;
    }

    /// <summary>Qué puntos de una cadena se quedan: los extremos y donde dobla &gt; 15°.</summary>
    public static DartList<bool> _straighten(DartList<Vector3> p)
    {
        var keep = DartList<bool>.Filled(p.Length, true);
        long last = 0;
        for (long j = 1; j < p.Length - 1; j++)
        {
            var a = (p[j] - p[last]).Normalized();
            var c = (p[j + 1] - p[j]).Normalized();
            if (a.Dot(c) > System.Math.Cos((22L * System.Math.PI) / 180L))
            {
                keep[j] = false;
            }
            else
            {
                last = j;
            }
        }
        return keep;
    }

    /// <summary>
    /// El árbol de hoja con la copa en **planos de matas** (§26.5): cada
    /// plano es el octógono que abraza una mata del [atlas] (6 triángulos).
    ///
    /// La copa va en **masas separadas** (5–8, como la referencia): cada rama
    /// madre del esqueleto lleva la suya, alrededor de sus puntas, y entre
    /// masa y masa quedan huecos por donde se ven las ramas. Los planos se
    /// reparten por la mitad de afuera de cada masa (Fibonacci), mirando
    /// afuera de ella con tope de cielo. Color por altura (arriba lima, abajo
    /// y adentro verde azulado oscuro) con un tinte propio por masa.
    /// Alpha-test, sin mezcla; dos caras y fundido por ángulo en el shader
    /// (§26.5: un plano de canto se desvanece).
    /// </summary>
    public static TreeMesh BuildCardTree(long seed, ClumpAtlas atlas, SkeletonParams @params = null, long planes0 = 54, long planes1 = 38, double size0 = 1.0, double size1 = 1.3, long singleLeaves = 400, double backing = 0.3, double leavesPerClump = 8.0, double fillSpacing = 0.45, long maxClumps0 = 70, long wood1 = 60, double tint1 = 1.14, long? budget1 = default)
    {
        var s = @params ?? SkeletonParams.OakCards;
        var sk = BranchSkeletonLib.GrowSkeleton(s, seed);
        var nodes = sk.Nodes;
        var center = s.CrownCenter;
        var radii = s.CrownRadii;
        var masses = TreeGeometryLib.CrownMasses(sk);
        // Cada rama madre se dibuja hasta entrar en su masa (se la ve llegar),
        // aunque sea más fina que el corte de la poda.
        var reach = new DartSet<long>();
        foreach (var m in masses)
        {
            long i = m.Branch;
            DartList<long> path = new DartList<long>();
            long j = i;
            while (j >= 0)
            {
                path.Add(j);
                j = nodes[j].Parent;
            }
            reach.AddAll(path);
            while (nodes[i].Children.IsNotEmpty && nodes[i].P.DistanceTo(m.Center) > m.Radius)
            {
                long next = D.L(nodes[i].Children.First);
                foreach (long c in nodes[i].Children)
                {
                    if (nodes[c].P.DistanceTo(m.Center) < nodes[next].P.DistanceTo(m.Center))
                    {
                        next = c;
                    }
                }
                i = next;
                reach.Add(i);
            }
        }
        long budgetOf(long planes)
        {
            return (planes == planes0) ? TreeGeometryLib.TreeBudget.Lod0 : budget1 ?? TreeGeometryLib.TreeBudget.Lod1;
        }
        TreeLod lod(long planes, double size, long woodBudget, bool roots, long trunkSides, long salt, long leaves = 0)
        {
            var rng = new DartRandom(seed * 7919 + salt);
            var b = new MeshBuilder();
            DartList<TreePart> parts = new DartList<TreePart>();
            var drawn = TreeGeometryLib._wood(b, sk, parts, woodBudget, roots: roots, trunkSides: trunkSides, keep: (planes == planes0) ? reach : new DartSet<long>());
            long start = b.TriangleCount * 3;
            // Tope de matas: el de triángulos y, en el LOD0, el del sobredibujo
            // (§4 de vegetacion_matematica.md).
            long room = System.Math.Min(D.DivInt((budgetOf(planes) - b.TriangleCount), (LeafAtlasLib.OutlineSides - 2)), (planes == planes0) ? maxClumps0 : D.Shl(1L, 30));
            // Se guardan unas matas para tapar los huecos vistos de costado.
            long fillers = (room >= 30) ? 6L : 3L;
            // Cada plano: dónde, hacia dónde mira, ancho, tinte y cuánto da afuera.
            // Cada plano: dónde, hacia dónde mira, ancho, tinte, cuánto da afuera,
            // y el centro y radio de la masa a la que pertenece (su envolvente:
            // de ahí sale la normal de cada vértice).
            DartList<(Vector3, Vector3, double, Vector3, double, Vector3, double)> anchors = new DartList<(Vector3, Vector3, double, Vector3, double, Vector3, double)>();
            DartList<(long, long, long)> faces = new DartList<(long, long, long)>();
            Vector3 tintOf()
            {
                return Vector3.Create(1L + (rng.NextDouble() - 0.5) * 0.16, 1L + (rng.NextDouble() - 0.5) * 0.12, 1L + (rng.NextDouble() - 0.5) * 0.16);
            }
            // 1) Masas: planos por masa según su radio² (al menos 3).
            var weights = D.Build(new DartList<double>(), l31_ =>
            {
                foreach (var m in masses)
                {
                    l31_.Add(m.Radius * m.Radius);
                }
            });
            double total = weights.Reduce((double a, double b2) => a + b2);
            var counts = D.Build(new DartList<long>(), l32_ =>
            {
                foreach (double w in weights)
                {
                    l32_.Add(System.Math.Max(3L, D.Round(((planes * w) / total))));
                }
            });
            while (counts.Fold(0L, (long a, long c) => a + c) > room - fillers)
            {
                long big = 0;
                for (long k = 1; k < counts.Length; k++)
                {
                    if (counts[k] > counts[big])
                    {
                        big = k;
                    }
                }
                if (counts[big] <= 2)
                {
                    break;
                }
                counts[big]--;
            }
            for (long mi = 0; mi < masses.Length; mi++)
            {
                var m = masses[mi];
                var tint = tintOf();
                var dirs = D.Build(new DartList<Vector3>(), l33_ =>
                {
                    foreach (var d in ClusterGeometryLib.FibonacciSphere(counts[mi] * 3))
                    {
                        if (d.Dot(m.Out) > (-0.2))
                        {
                            l33_.Add(d);
                        }
                    }
                });
                dirs.Sort((Vector3 a, Vector3 c) => D.Compare(c.Dot(m.Out), a.Dot(m.Out)));
                var turn = Matrix3.RotationY(rng.NextDouble() * 2L * System.Math.PI);
                foreach (var d0 in dirs.Take(counts[mi]))
                {
                    var d = turn.Transformed(d0);
                    d.Normalize();
                    anchors.Add((m.Center + (d * (m.Radius * 0.7)), d, size, tint, D.Clamp((double)(d.Dot(m.Out) * 0.5 + 0.5), 0.0, 1.0), m.Center, m.Radius));
                }
            }
            // 2) Hojas a lo largo de las ramas y masas chicas en el borde: puntos
            // cada 0,5 u por todas las ramas de la copa (y las puntas), sobre todo
            // en su mitad de afuera. Se llenan primero los huecos más grandes
            // (el punto más lejano de todo plano ya puesto) hasta el tope: así
            // ninguna rama queda pelada y la silueta se abre irregular abajo.
            DartList<Vector3> pool = new DartList<Vector3>();
            for (long i = 1; i < nodes.Length; i++)
            {
                var a0 = nodes[nodes[i].Parent].P;
                var a1 = nodes[i].P;
                if (a1.Y < s.CrownBottom * 0.8)
                {
                    continue;
                }
                long steps = System.Math.Max(1L, D.Ceil((a0.DistanceTo(a1) / 0.5)));
                for (long k = 1; k <= steps; k++)
                {
                    var p = a0 + ((a1 - a0) * ((double)k / steps));
                    if (System.Math.Sqrt(p.X * p.X + p.Z * p.Z) < 0.7)
                    {
                        continue;
                    }
                    // pegado al tronco
                    // Nada afuera de la copa: una rama que asoma por arriba llevaba
                    // matas en fila (una tira diagonal arriba de la copa, 2026-12-15).
                    double ex = (p.X - center.X) / radii.X;
                    double ey = (p.Y - center.Y) / radii.Y;
                    double ez = (p.Z - center.Z) / radii.Z;
                    if (ex * ex + ey * ey + ez * ez > 1.0)
                    {
                        continue;
                    }
                    pool.Add(p);
                }
            }
            var placed = D.Build(new DartList<Vector3>(), l34_ =>
            {
                foreach ((Vector3, Vector3, double, Vector3, double, Vector3, double) a in anchors)
                {
                    l34_.Add(a.Item1);
                }
            });
            double small = size * 0.78;
            var dist = D.Build(new DartList<double>(), l35_ =>
            {
                foreach (var p in pool)
                {
                    l35_.Add(placed.IsEmpty ? 1e9 : placed.Map((Vector3 q) => q.DistanceTo(p)).Reduce(System.Math.Min));
                }
            });
            var smallTint = tintOf();
            while (anchors.Length < room - fillers && pool.IsNotEmpty)
            {
                long best = 0;
                for (long k = 1; k < pool.Length; k++)
                {
                    if (dist[k] > dist[best])
                    {
                        best = k;
                    }
                }
                if (dist[best] < small * fillSpacing)
                {
                    break;
                }
                // ya está tupido
                var p = pool[best];
                var radial = Vector3.Create(p.X, 0.0, p.Z);
                radial.Normalize();
                var d = (radial + Vector3.Create(0.0, 0.35, 0.0) + (Vector3.Create(rng.NextDouble() - 0.5, rng.NextDouble() - 0.5, rng.NextDouble() - 0.5) * 0.25));
                d.Normalize();
                // Un poco afuera de la rama: la mata la tapa sin esconderla del todo.
                anchors.Add((p + (d * 0.2), d, small, smallTint, 0.8, p - (d * (small * 0.5)), small * 0.7));
                for (long k = 0; k < pool.Length; k++)
                {
                    dist[k] = System.Math.Min(dist[k], pool[k].DistanceTo(p));
                }
            }
            // 3) Huecos vistos de 4 lados (§26.5): en cada azimut se proyectan
            // las matas (discos de 0,42 de su ancho) a una grilla de la silueta de
            // la copa; el hueco interior más grande de los 4 se tapa con una mata
            // que mira a ese lado. Así la copa se ve llena de frente y de costado,
            // no solo «en 3D».
            for (long f = 0; f < fillers && anchors.Length < room; f++)
            {
                double bestGap = 0.0;
                Vector3 bestAt = default;
                Vector3 bestView = default;
                for (long az = 0; az < 4; az++)
                {
                    double a = ((az * System.Math.PI) / 2L) + seed * 0.37;
                    var view = Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a));
                    // hacia la cámara
                    var right = Vector3.Create(-view.Z, 0.0, view.X);
                    const long g = 24;
                    double rx = radii.X * 1.1;
                    double ry = radii.Y * 1.1;
                    var cover = DartList<bool>.Filled(g * g, false);
                    foreach (var it36_ in anchors)
                    {
                        var at = it36_.Item1;
                        double w = it36_.Item3;
                        double u = (at - center).Dot(right);
                        double v = at.Y - center.Y;
                        double r = w * 0.42;
                        for (long j = 0; j < g; j++)
                        {
                            for (long i = 0; i < g; i++)
                            {
                                double cu = ((i + 0.5) / g) * 2L * rx - rx;
                                double cv = ((j + 0.5) / g) * 2L * ry - ry;
                                if ((cu - u) * (cu - u) + (cv - v) * (cv - v) < r * r)
                                {
                                    cover[j * g + i] = true;
                                }
                            }
                        }
                    }
                    for (long j = 0; j < g; j++)
                    {
                        for (long i = 0; i < g; i++)
                        {
                            double cu = ((i + 0.5) / g) * 2L * rx - rx;
                            double cv = ((j + 0.5) / g) * 2L * ry - ry;
                            // Solo adentro de la silueta de la copa (elipse al 80 %).
                            if ((cu / radii.X) * (cu / radii.X) + (cv / radii.Y) * (cv / radii.Y) > 0.64)
                            {
                                continue;
                            }
                            if (cover[j * g + i])
                            {
                                continue;
                            }
                            double gap = DartDouble.Infinity;
                            for (long k = 0; k < g * g; k++)
                            {
                                if (!cover[k])
                                {
                                    continue;
                                }
                                double du = (((D.Mod(k, g)) + 0.5) / g) * 2L * rx - rx - cu;
                                double dv = (((D.DivInt(k, g)) + 0.5) / g) * 2L * ry - ry - cv;
                                gap = System.Math.Min(gap, du * du + dv * dv);
                            }
                            if (gap > bestGap)
                            {
                                bestGap = gap;
                                bestView = view;
                                bestAt = center + (right * cu) + Vector3.Create(0.0, cv, 0.0) + (view * (radii.X * 0.35));
                            }
                        }
                    }
                }
                if ((bestAt is null) || System.Math.Sqrt(bestGap) < size * 0.15)
                {
                    break;
                }
                anchors.Add((bestAt, bestView, size, tintOf(), 0.6, bestAt - (bestView * (size * 0.6)), size * 0.8));
            }
            bool withLeaves = leaves > 0;
            foreach (var it37_ in anchors)
            {
                var at = it37_.Item1;
                double size02 = it37_.Item3;
                var tint = it37_.Item4;
                double outward = it37_.Item5;
                var hub = it37_.Item6;
                double hubR = it37_.Item7;
                // Con hojas sueltas, una parte de las matas queda de fondo (no se
                // funde de cerca, §3.9).
                double mark = (withLeaves && rng.NextDouble() < backing) ? SurfaceMark.CardBacking : SurfaceMark.CardLeaves;
                // La mata mira a la cámara (§3.10 de vegetacion_matematica.md): ya
                // no tiene normal de plano; lleva un giro propio chico en pantalla.
                double roll = (rng.NextDouble() * 2L - 1L) * LeafAtlasLib.BillboardRollMax;
                double w = size02 * (0.85 + 0.3 * rng.NextDouble());
                long variant = rng.NextInt(atlas.Variants);
                // Color: alto → lima; abajo y adentro → verde azulado oscuro.
                double h = D.Clamp((double)((at.Y - (center.Y - radii.Y)) / (2L * radii.Y)), 0.0, 1.0);
                // El lima de la cara al sol lo pone el shader (§26.5); aquí solo
                // algo por altura y lo de afuera de la masa.
                double warm = D.Clamp((double)(0.25 * h + 0.45 * outward), 0.0, 1.0);
                // Sin subir el azul abajo: en el juego LeafTone ya enfría la sombra
                // y se iba a turquesa (2026-12-15).
                var low = Vector3.Create(0.74, 0.88, 0.7) * 0.82;
                var high = Vector3.Create(1.12, 1.1, 0.78);
                var c = (low + ((high - low) * warm));
                c.Multiply(tint);
                c.Scale(0.8 + 0.2 * outward);
                // Normal de la envolvente en el centro de la mata (§26.5, el dueño:
                // «se ven súper planos»): la de la masa (esfera alrededor de su
                // centro) mezclada con la de la copa. El vértice le suma el abombado
                // hacia cada esquina (§3.10).
                var pm = (at - hub);
                pm.Scale(1L / hubR);
                var pc = Vector3.Create((at.X - center.X) / (radii.X * radii.X), (at.Y - center.Y) / (radii.Y * radii.Y), (at.Z - center.Z) / (radii.Z * radii.Z));
                var env = ((pm.Normalized() * 0.65) + (((pc.Length2 > 1e-9) ? pc.Normalized() : pm.Normalized()) * 0.35));
                env.Normalize();
                // Oclusión por hondura: adentro de la copa y abajo de cada masa,
                // más oscuro.
                double e = System.Math.Sqrt(((at.X - center.X) / radii.X) * ((at.X - center.X) / radii.X) + ((at.Y - center.Y) / radii.Y) * ((at.Y - center.Y) / radii.Y) + ((at.Z - center.Z) / radii.Z) * ((at.Z - center.Z) / radii.Z));
                double s2 = D.Clamp((double)((e - 0.35) / 0.65), 0.0, 1.0);
                double ao = (0.55 + 0.45 * s2 * s2 * (3L - 2L * s2)) * (0.78 + 0.22 * (env.Y * 0.5 + 0.5));
                var ids = D.Build(new DartList<long>(), l38_ =>
                {
                    foreach (var uv in atlas.Outlines[variant])
                    {
                        l38_.Add(((System.Func<long>)(() =>
                        {
                            var a = LeafAtlasLib.PackBillboardUv(atlas.AtlasUv(variant, uv), w, roll);
                            // El borde de abajo de la mata, algo más oscuro.
                            double k = 0.9 + 0.2 * (0.5 - uv.Y);
                            return b.Vertex(at, env, c * (ao * k * ((planes == planes0) ? (double)(1L) : (double)(tint1))), mark, u: a.X, v: a.Y);
                        }))());
                    }
                });
                for (long j = 1; j + 1 < ids.Length; j++)
                {
                    b.Triangle(ids[0], ids[j], ids[j + 1]);
                    faces.Add((ids[0], ids[j + 1], ids[j]));
                }
            }
            // La cara de atrás: los mismos vértices con el giro al revés (el
            // material recorta las caras de atrás). No cuenta en el tope: la GPU
            // la descarta al armar el triángulo si mira para el otro lado y los
            // vértices ya están transformados.
            foreach (var it39_ in faces)
            {
                long i0 = it39_.Item1;
                long i1 = it39_.Item2;
                long i2 = it39_.Item3;
                b.Triangle(i0, i1, i2);
            }
            parts.Add(new TreePart("copa", start, b.TriangleCount * 3));
            // Ramitas (§3.12, solo el LOD0): las del esqueleto que la poda no
            // dibujó y una por mata, desde el esqueleto hasta pasar su centro.
            // Fuera del tope de matas.
            DartList<(Vector3, Vector3, double, double)> twigs = new DartList<(Vector3, Vector3, double, double)>();
            DartList<(Vector3, Vector3)> stems = new DartList<(Vector3, Vector3)>();
            long twigFaces = 0;
            if (planes == planes0)
            {
                foreach (var it40_ in anchors)
                {
                    var at = it40_.Item1;
                    double w = it40_.Item3;
                    var from = TreeGeometryLib._nearestTwigPoint(sk, at);
                    var toAt = at - from;
                    Vector3 dir = (toAt.Length2 > 1e-6) ? toAt.Normalized() : Vector3.Create(0.0, 1.0, 0.0);
                    var tip = at + (dir * (w * 0.2));
                    double total2 = tip.DistanceTo(from);
                    // Un solo tramo (9 triángulos); si la mata ya está sobre una
                    // ramita del esqueleto, no hace falta.
                    if (at.DistanceTo(from) > 0.3)
                    {
                        stems.Add((from, tip));
                    }
                    // Las hojas de la mata van en el último tramo de su ramita.
                    double leafLen = System.Math.Min(w * 0.7, total2);
                    twigs.Add((tip - (dir * leafLen), dir, w, leafLen));
                }
            }
            // Las hojas primero (aparte): las ramitas se dibujan solo donde llevan
            // follaje (§3.12, las puntas peladas del borde).
            var lb = new MeshBuilder();
            var foliage = D.Build(new DartList<Vector3>(), l41_ =>
            {
                foreach ((Vector3, Vector3, double, Vector3, double, Vector3, double) a in anchors)
                {
                    l41_.Add(a.Item1);
                }
            });
            if (leaves > 0)
            {
                foliage.AddAll(TreeGeometryLib._singleLeaves(lb, sk, masses, atlas, rng, center, radii, leaves, twigs, leavesPerClump));
            }
            if (planes == planes0)
            {
                long ts = b.TriangleCount * 3;
                TreeGeometryLib._skeletonTwigs(b, sk, drawn, center, radii, foliage);
                foreach (var it42_ in stems)
                {
                    var from = it42_.Item1;
                    var tip = it42_.Item2;
                    TreeGeometryLib._prism(b, DartList<Vector3>.Of(new Vector3[] { from, tip }), DartList<double>.Of(new double[] { 0.028, 0.014 }));
                }
                parts.Add(new TreePart("ramitas", ts, b.TriangleCount * 3));
                twigFaces = b.TriangleCount - (D.DivInt(ts, 3));
            }
            long leafFaces = 0;
            if (leaves > 0)
            {
                long ls = b.TriangleCount * 3;
                b.Append(lb.Build());
                parts.Add(new TreePart("hojas", ls, b.TriangleCount * 3));
                leafFaces = b.TriangleCount - (D.DivInt(ls, 3));
            }
            return new TreeLod(b.Build(), parts, twins: faces.Length, leafFaces: leafFaces, twigFaces: twigFaces);
        }
        return new TreeMesh(lod(planes0, size0, 170L, roots: true, trunkSides: 6L, salt: 1L, leaves: (atlas.LeafVariants > 0) ? singleLeaves : 0L), lod(planes1, size1, wood1, roots: false, trunkSides: 4L, salt: 2L), sk, center, radii);
    }

    /// <summary>
    /// Hojas sueltas del LOD0 (`vegetacion_matematica.md` §3.9): un quad por
    /// hoja con una hoja del atlas, nacida en su ramita (el último 1,2 u de
    /// cada rama terminal, una cada 0,14 u, girando de a 137,5°). Fijas en el
    /// mundo: el pecíolo sale a ~50° y la lámina se abre hacia afuera de la
    /// masa y hacia arriba, con caída y giro al azar. Sin las de adentro de su
    /// masa ni de otra. Luz «lush»: 45 % la normal de la hoja, 55 % la de la
    /// envolvente de su masa.
    /// </summary>
    public static DartList<Vector3> _singleLeaves(MeshBuilder b, Skeleton sk, DartList<CrownMass> masses, ClumpAtlas atlas, DartRandom rng, Vector3 center, Vector3 radii, long most, DartList<(Vector3, Vector3, double, double)> twigs, double perClump)
    {
        var nodes = sk.Nodes;
        var up = Vector3.Create(0.0, 1.0, 0.0);
        DartList<(long, long, long)> faces = new DartList<(long, long, long)>();
        CrownMass massOf(Vector3 p)
        {
            var best = ((CrownMass)(object)masses.First);
            double bd = DartDouble.Infinity;
            foreach (var m in masses)
            {
                double d = p.DistanceTo(m.Center) / m.Radius;
                if (d < bd)
                {
                    bd = d;
                    best = m;
                }
            }
            return best;
        }
        // Cada punto candidato: dónde, hacia dónde va la ramita y su número
        // (para el ángulo áureo).
        DartList<(Vector3, Vector3, long)> spots = new DartList<(Vector3, Vector3, long)>();
        foreach (long tip in sk.Tips)
        {
            long i = tip;
            double walked = 0.0;
            double next = 0.0;
            long k = 0;
            // En grupos hacia la punta (§3.12): el último 0,9 u, una cada 0,11.
            while (nodes[i].Parent >= 0 && walked < 0.9)
            {
                var a = nodes[nodes[i].Parent].P;
                var z = nodes[i].P;
                var seg = z - a;
                double len = seg.Length;
                if (len < 1e-6)
                {
                    break;
                }
                var dir = seg / len;
                while (next <= walked + len && walked + len - next >= 0L)
                {
                    var p = z - (dir * (next - walked));
                    spots.Add((p, dir, k++));
                    next += 0.11;
                    if (next > 0.9)
                    {
                        break;
                    }
                }
                walked += len;
                i = nodes[i].Parent;
            }
        }
        // La ramita de cada mata (§3.12): la que sale del esqueleto y pasa por
        // el centro de la mata; sus hojas van en su último tramo ([len]), giran
        // de a 137,5° y quedan a ≤ 0,2 del eje. Cuántas, por el área de la mata
        // (contra una de 1,0).
        foreach (var it43_ in twigs)
        {
            var @base = it43_.Item1;
            var dir = it43_.Item2;
            double w = it43_.Item3;
            double len = it43_.Item4;
            long count = System.Math.Max(3L, D.Round((perClump * w * w)));
            var p1 = dir.Cross((System.Math.Abs(dir.Y) < 0.9) ? up : Vector3.Create(1.0, 0.0, 0.0));
            p1.Normalize();
            var p2 = dir.Cross(p1);
            for (long j = 0; j < count; j++)
            {
                double f = (j + 0.5) / count;
                double phi = j * ClusterGeometryLib.GoldenAngle;
                double r = System.Math.Min(0.2, w * 0.2) * System.Math.Sqrt(f);
                var p = @base + (dir * (len * f)) + (((p1 * System.Math.Cos(phi)) + (p2 * System.Math.Sin(phi))) * r);
                // Contadas desde la punta, como las del esqueleto.
                spots.Add((p, dir, count - 1 - j));
            }
        }
        // Primero las puntas de todas las ramitas (§3.12): con el tope de hojas
        // al azar quedaban ramitas peladas hasta la punta. Por número desde la
        // punta y, en cada número, al azar.
        DartList<Vector3> placed = new DartList<Vector3>();
        spots.Shuffle(rng);
        var byK = new DartMap<long, DartList<(Vector3, Vector3, long)>>();
        foreach ((Vector3, Vector3, long) s in spots)
        {
            byK.PutIfAbsent(s.Item3, () => new DartList<(Vector3, Vector3, long)>()).Add(s);
        }
        spots.Clear();
        spots.AddAll(D.Build(new DartList<(Vector3, Vector3, long)>(), l44_ =>
        {
            foreach (long k in D.Also(byK.Keys.ToList(), o45_ => { o45_.Sort(); }))
            {
                l44_.AddAll(byK[k]);
            }
        }));
        long made = 0;
        foreach (var it46_ in spots)
        {
            var p = it46_.Item1;
            var dir = it46_.Item2;
            long k = it46_.Item3;
            if (made >= most)
            {
                break;
            }
            var m = massOf(p);
            double rel = p.DistanceTo(m.Center) / m.Radius;
            if (rel < 0.55)
            {
                continue;
            }
            // adentro de su masa: no se ve
            bool hidden = false;
            foreach (var o in masses)
            {
                if ((!D.Identical(o, m)) && p.DistanceTo(o.Center) < 0.65 * o.Radius)
                {
                    hidden = true;
                }
            }
            if (hidden)
            {
                continue;
            }
            // Pecíolo: a ~50° de la ramita, girando por el ángulo áureo.
            var p1 = dir.Cross((System.Math.Abs(dir.Y) < 0.9) ? up : Vector3.Create(1.0, 0.0, 0.0));
            p1.Normalize();
            var p2 = dir.Cross(p1);
            double phi = k * ClusterGeometryLib.GoldenAngle + rng.NextDouble() * 0.4;
            var side = (p1 * System.Math.Cos(phi)) + (p2 * System.Math.Sin(phi));
            var petiole = ((dir * System.Math.Cos(0.87)) + (side * System.Math.Sin(0.87)));
            petiole.Normalize();
            var outward = (p - m.Center);
            outward.Normalize();
            // Lámina: sale del pecíolo y se abre hacia afuera y hacia la luz, con
            // caída al azar.
            var axis = ((petiole * 0.5) + (outward * 0.5) + (up * 0.3));
            axis.Y -= (rng.NextDouble() - 0.3) * 0.5;
            axis.Normalize();
            double roll = (rng.NextDouble() - 0.5) * 0.9;
            var want = ((up * 0.6) + (outward * 0.4));
            want.Normalize();
            var top = want - (axis * want.Dot(axis));
            if (top.Length2 < 1e-6)
            {
                top = axis.Cross(p1);
            }
            top.Normalize();
            var across = axis.Cross(top);
            across.Normalize();
            var nTop = ((top * System.Math.Cos(roll)) + (across * System.Math.Sin(roll)));
            nTop.Normalize();
            var widthDir = axis.Cross(nTop);
            widthDir.Normalize();
            double length = 0.40 + 0.12 * rng.NextDouble();
            double w = length * 1.15;
            // la casilla, con el pecíolo y el margen
            var mid = p + (petiole * 0.02) + (axis * (w * 0.47));
            // Sin hojas sueltas flotando (el giro de 12 u, 2026-12-15): la
            // lámina queda dentro de la copa (elipsoide al 105 %) y cerca de su
            // masa (≤ 1,3 radios). Las de las puntas que asoman arriba de la copa
            // se veían sueltas en el aire.
            double ex = (mid.X - center.X) / radii.X;
            double ey = (mid.Y - center.Y) / radii.Y;
            double ez = (mid.Z - center.Z) / radii.Z;
            if (ex * ex + ey * ey + ez * ez > 1.1 || mid.DistanceTo(m.Center) > 1.3 * m.Radius)
            {
                continue;
            }
            long tile = atlas.LeafTile(rng.NextInt(atlas.LeafVariants));
            // Luz: 45 % la hoja, 55 % la envolvente de su masa (y la copa).
            var pc = Vector3.Create((p.X - center.X) / (radii.X * radii.X), (p.Y - center.Y) / (radii.Y * radii.Y), (p.Z - center.Z) / (radii.Z * radii.Z));
            var env = ((outward * 0.65) + (((pc.Length2 > 1e-9) ? pc.Normalized() : outward) * 0.35));
            env.Normalize();
            var n = ((nTop * 0.45) + (env * 0.55));
            n.Normalize();
            double e = System.Math.Sqrt(((p.X - center.X) / radii.X) * ((p.X - center.X) / radii.X) + ((p.Y - center.Y) / radii.Y) * ((p.Y - center.Y) / radii.Y) + ((p.Z - center.Z) / radii.Z) * ((p.Z - center.Z) / radii.Z));
            double s = D.Clamp((double)((e - 0.35) / 0.65), 0.0, 1.0);
            double ao = (0.55 + 0.45 * s * s * (3L - 2L * s)) * (0.78 + 0.22 * (env.Y * 0.5 + 0.5));
            double h = D.Clamp((double)((p.Y - (center.Y - radii.Y)) / (2L * radii.Y)), 0.0, 1.0);
            double warm = D.Clamp((double)(0.25 * h + 0.45 * (outward.Dot(m.Out) * 0.5 + 0.5)), 0.0, 1.0);
            var low = Vector3.Create(0.74, 0.88, 0.7) * 0.82;
            var high = Vector3.Create(1.12, 1.1, 0.78);
            var c = (low + ((high - low) * warm));
            c.Scale(ao);
            var ids = D.Build(new DartList<long>(), l47_ =>
            {
                foreach (var uv in atlas.Outlines[tile])
                {
                    l47_.Add(((System.Func<long>)(() =>
                    {
                        var q = mid + (axis * ((uv.X - 0.5) * w)) + (widthDir * ((uv.Y - 0.5) * w));
                        var a = LeafAtlasLib.PackCardUv(atlas.AtlasUv(tile, uv), nTop);
                        return b.Vertex(q, n, c, SurfaceMark.SingleLeaf, u: a.X, v: a.Y);
                    }))());
                }
            });
            for (long j = 1; j + 1 < ids.Length; j++)
            {
                b.Triangle(ids[0], ids[j], ids[j + 1]);
                faces.Add((ids[0], ids[j + 1], ids[j]));
            }
            made++;
            placed.Add(p);
        }
        foreach (var it48_ in faces)
        {
            long i0 = it48_.Item1;
            long i1 = it48_.Item2;
            long i2 = it48_.Item3;
            b.Triangle(i0, i1, i2);
        }
        return placed;
    }

    /// <summary>
    /// Las masas de la copa (§26.5): se parte el esqueleto desde el pie,
    /// siempre por el grupo con más puntas, hasta tener 5–8 ramas madre; los
    /// grupos de menos de 3 puntas se suman a la masa más cercana.
    /// </summary>
    public static DartList<CrownMass> CrownMasses(Skeleton sk, long target = 7, long most = 8)
    {
        var nodes = sk.Nodes;
        var tipsUnder = DartList<long>.Filled(nodes.Length, 0L);
        for (long i = nodes.Length - 1; i >= 0; i--)
        {
            tipsUnder[i] = nodes[i].Children.IsEmpty ? 1L : nodes[i].Children.Fold(0L, (long a, long c) => a + tipsUnder[c]);
        }
        // Baja por los tramos de un solo hijo.
        long settle(long i)
        {
            while (nodes[i].Children.Length == 1)
            {
                i = D.L(nodes[i].Children.First);
            }
            return i;
        }
        var groups = DartList<long>.Of(new long[] { settle(0L) });
        while (groups.Length < target)
        {
            groups.Sort((long a, long b) => D.Compare(tipsUnder[b], tipsUnder[a]));
            long g = D.L(groups.First);
            if (nodes[g].Children.IsEmpty)
            {
                break;
            }
            var kids = D.Build(new DartList<long>(), l49_ =>
            {
                foreach (long c in nodes[g].Children)
                {
                    l49_.Add(settle(c));
                }
            });
            if (groups.Length - 1 + kids.Length > most)
            {
                break;
            }
            groups = D.Build(new DartList<long>(), l50_ =>
            {
                l50_.AddAll(groups.Skip(1L));
                l50_.AddAll(kids);
            });
        }
        DartList<long> tipsOf(long g)
        {
            DartList<long> @out = new DartList<long>();
            var stack = DartList<long>.Of(new long[] { g });
            while (stack.IsNotEmpty)
            {
                long i = stack.RemoveLast();
                if (nodes[i].Children.IsEmpty)
                {
                    @out.Add(i);
                }
                else
                {
                    stack.AddAll(nodes[i].Children);
                }
            }
            return @out;
        }
        Vector3 centroid(DartList<long> ids)
        {
            return ids.Fold(new Vector3(default(Vector3.CtorZero)), (System.Func<Vector3, long, Vector3>)((Vector3 a, long i) => a + nodes[i].P)) / (double)ids.Length;
        }
        var big = D.Build(new DartList<(long, DartList<long>)>(), l51_ =>
        {
            foreach (long g in groups)
            {
                if (tipsUnder[g] >= 3)
                {
                    l51_.Add((g, tipsOf(g)));
                }
            }
        });
        if (big.IsEmpty)
        {
            big.Add((D.L(groups.First), tipsOf(D.L(groups.First))));
        }
        foreach (long g in groups)
        {
            if (tipsUnder[g] >= 3)
            {
                continue;
            }
            var c = centroid(tipsOf(g));
            long best = 0;
            for (long k = 1; k < big.Length; k++)
            {
                if (centroid(big[k].Item2).DistanceTo(c) < centroid(big[best].Item2).DistanceTo(c))
                {
                    best = k;
                }
            }
            big[best].Item2.AddAll(tipsOf(g));
        }
        var axis = Vector3.Create(0.0, 0.0, 0.0);
        return D.Build(new DartList<CrownMass>(), l52_ =>
        {
            foreach (var it53_ in big)
            {
                long g = it53_.Item1;
                var tips = it53_.Item2;
                l52_.Add(((System.Func<CrownMass>)(() =>
                {
                    var c = centroid(tips);
                    var flat = Vector3.Create(c.X - axis.X, 0.0, c.Z - axis.Z);
                    var @out = ((flat.Length2 > 1e-6) ? flat.Normalized() : new Vector3(default(Vector3.CtorZero))) + Vector3.Create(0.0, 0.6, 0.0);
                    @out.Normalize();
                    double spread = 0.0;
                    foreach (long i in tips)
                    {
                        spread = System.Math.Max(spread, nodes[i].P.DistanceTo(c));
                    }
                    double r = D.Clamp((double)(spread * 0.75), 1.1, 2.0);
                    // Afuera del tronco: las masas se separan y dejan ver las ramas.
                    var away = @out * 0.3;
                    return new CrownMass(g, tips, c + away, r, @out);
                }))());
            }
        });
    }

    /// <summary>
    /// Copa facetada del árbol de hoja (§3.16 de vegetacion_matematica.md;
    /// el dueño, 2026-12-18: «formas simples, sin dibujos»). La madera es la
    /// del roble de planos, con el mismo esqueleto: la tala corta el mismo
    /// tronco. En cada masa de la copa va un racimo de **piezas facetadas**
    /// (icosaedros aplanados y abollados), sin textura ni recorte alfa.
    ///
    /// Etapa 2 (aprobada la 1 con «un poco más de huecos entre hojas»):
    ///
    /// - Piezas más chicas y más afuera, separadas entre sí: entre pieza y
    ///   pieza de la misma masa se ve cielo y rama. Sin alma oscura.
    /// - Color de [dark] a [light] por altura y por cuánto da afuera, con un
    ///   tinte propio por pieza (verdes amarillos y azulados, como el roble
    ///   de planos).
    /// - Vértices compartidos por pieza: la faceta la pone el shader con la
    ///   normal de la cara (marca [SurfaceMark.facetLeaves]). La normal del
    ///   vértice es la de la pieza, la masa y la copa: luz que envuelve.
    /// - Vaivén: cada pieza se mece entera, con su fase (uv.x) y su peso
    ///   (uv.y: más las de afuera y arriba).
    /// - LOD1: las mismas piezas, en los mismos lugares, con menos caras
    ///   (octaedros) y la mitad más chica de ellas fuera. Sin bolas gruesas:
    ///   el salto desde el LOD0 es suave.
    /// </summary>
    public static TreeMesh BuildFacetTree(long seed, SkeletonParams @params = null, Vector3 dark = null, Vector3 light = null, long piecesPerMass = 12, double pieceSize = 0.34, double flatten = 0.75, long wood0 = 170, long wood1 = 60)
    {
        var s = @params ?? SkeletonParams.OakCards;
        var sk = BranchSkeletonLib.GrowSkeleton(s, seed);
        var center = s.CrownCenter;
        var radii = s.CrownRadii;
        var masses = TreeGeometryLib.CrownMasses(sk);
        // Cada rama madre se dibuja hasta entrar en su masa (como el roble de
        // planos): entre racimo y racimo se ve la rama que lo lleva.
        var nodes = sk.Nodes;
        var reach = new DartSet<long>();
        foreach (var m in masses)
        {
            long i = m.Branch;
            for (long j = i; j >= 0; j = nodes[j].Parent)
            {
                reach.Add(j);
            }
            while (nodes[i].Children.IsNotEmpty && nodes[i].P.DistanceTo(m.Center) > m.Radius * 0.6)
            {
                long next = D.L(nodes[i].Children.First);
                foreach (long c in nodes[i].Children)
                {
                    if (nodes[c].P.DistanceTo(m.Center) < nodes[next].P.DistanceTo(m.Center))
                    {
                        next = c;
                    }
                }
                i = next;
                reach.Add(i);
            }
        }
        var wood = new DartList<(Vector3 A, Vector3 B)>();
        for (long j = 0; j < nodes.Length; j++)
            if (nodes[j].Parent >= 0 && reach.Contains(j)) wood.Add((nodes[nodes[j].Parent].P, nodes[j].P));
        var lo = dark ?? Vector3.Create(0.09, 0.27, 0.08);
        var hi = light ?? Vector3.Create(0.46, 0.78, 0.22);
        Vector3 crownNormal(Vector3 p)
        {
            var q = Vector3.Create((p.X - center.X) / (radii.X * radii.X), (p.Y - center.Y) / (radii.Y * radii.Y), (p.Z - center.Z) / (radii.Z * radii.Z));
            return (q.Length2 > 1e-12) ? q.Normalized() : Vector3.Create(0.0, 1.0, 0.0);
        }
        // Las piezas, una sola vez: los dos LOD las ponen en el mismo lugar.
        var rng = new DartRandom(seed * 7919 + 5);
        DartList<FacetPiece> pieces = new DartList<FacetPiece>();
        foreach (var m in masses)
        {
            double h = D.Clamp((double)((m.Center.Y - (center.Y - radii.Y)) / (2L * radii.Y)), 0.0, 1.0);
            var dirs = D.Build(new DartList<Vector3>(), l54_ =>
            {
                foreach (var d in ClusterGeometryLib.FibonacciSphere(piecesPerMass * 2))
                {
                    if (d.Dot(m.Out) > (-0.3))
                    {
                        l54_.Add(d);
                    }
                }
            });
            dirs.Sort((Vector3 a, Vector3 c) => D.Compare(c.Dot(m.Out), a.Dot(m.Out)));
            var turn = Matrix3.RotationY(rng.NextDouble() * 2L * System.Math.PI);
            foreach (var d0 in dirs.Take(piecesPerMass))
            {
                var d = turn.Transformed(d0);
                d.Normalize();
                double @out = D.Clamp((double)(d.Dot(m.Out) * 0.5 + 0.5), 0.0, 1.0);
                var at = m.Center + (d * (m.Radius * (0.62 + 0.16 * rng.NextDouble())));
                double r = m.Radius * pieceSize * (0.8 + 0.4 * rng.NextDouble());
                double tone = D.Clamp((double)(0.15 + 0.35 * h + 0.35 * @out + 0.25 * (rng.NextDouble() - 0.5)), 0.0, 1.0);
                // Tinte propio: hacia el amarillo o hacia el azul.
                double warm = rng.NextDouble() * 2L - 1L;
                var tint = Vector3.Create(1L + 0.12 * warm, 1L + 0.04 * rng.NextDouble(), 1L - 0.18 * warm);
                var col = (lo + ((hi - lo) * tone));
                col.Multiply(tint);
                var verts = D.Build(new DartList<Vector3>(), l55_ =>
                {
                    foreach (var v in TreeGeometryLib.FacetIcosahedron())
                    {
                        l55_.Add(Vector3.Create(v.X, v.Y * flatten, v.Z) * (0.86 + 0.28 * rng.NextDouble()));
                    }
                });
                var rot = Matrix3.RotationY(rng.NextDouble() * 2L * System.Math.PI);
                // De lejos, un antiprisma de la misma pieza: tapas planas y
                // contorno de hexágono (un octaedro de punta se leía como rombos).
                var octa = D.Build(new DartList<Vector3>(), l56_ =>
                {
                    foreach (var v in TreeGeometryLib.FacetAntiprism)
                    {
                        l56_.Add(Vector3.Create(v.X, v.Y * flatten, v.Z) * 1.18);
                    }
                });
                pieces.Add(new FacetPiece(at: at, radius: r, local: D.Build(new DartList<Vector3>(), l57_ =>
                {
                    foreach (var v in verts)
                    {
                        l57_.Add(D.As<Vector3>(rot * v));
                    }
                }), coarse: D.Build(new DartList<Vector3>(), l58_ =>
                {
                    foreach (var v in octa)
                    {
                        l58_.Add(D.As<Vector3>(rot * v));
                    }
                }), color: col, massC: m.Center, massR: m.Radius, phase: rng.NextDouble(), weight: (0.5 + 0.5 * @out) * (0.6 + 0.4 * h)));
            }
        }
        void draw(MeshBuilder b, FacetPiece p, bool coarse)
        {
            (Vector3, Vector3) look(Vector3 q, Vector3 own)
            {
                Vector3 mass = ((q - p.MassC).Length2 > 1e-12) ? (q - p.MassC).Normalized() : Vector3.Create(0.0, 1.0, 0.0);
                var n = ((own * 0.35) + (mass * 0.45) + (crownNormal(q) * 0.2));
                n.Normalize();
                // Algo más oscuro abajo de la pieza y hacia adentro de su masa.
                double under = 0.86 + 0.14 * (n.Y * 0.5 + 0.5);
                double inner = 0.85 + 0.15 * D.Clamp((double)((q - p.MassC).Length / p.MassR), 0.0, 1.0);
                return (n, p.Color * (under * inner));
            }
            var shape = D.Build(new DartList<Vector3>(), l59_ =>
            {
                foreach (var v in coarse ? p.Coarse : p.Local) l59_.Add(v * p.Radius);
            });
            TreeGeometryLib.AddLeafyPiece(b, p.At, shape, p.Phase, p.Weight, NearestWood(wood, p.At, p.Phase), coarse, look);
        }
        TreeLod lod(bool near)
        {
            var b = new MeshBuilder();
            DartList<TreePart> parts = new DartList<TreePart>();
            TreeGeometryLib._wood(b, sk, parts, near ? wood0 : wood1, roots: near, trunkSides: near ? 6L : 4L, keep: reach);
            long start = b.TriangleCount * 3;
            // De lejos, fuera la mitad más chica (las grandes tapan el hueco).
            IEnumerable<FacetPiece> kept = near ? (IEnumerable<FacetPiece>)(pieces) : (IEnumerable<FacetPiece>)((D.Also(DartList<FacetPiece>.Of(pieces), o60_ => { o60_.Sort((FacetPiece a, FacetPiece c) => D.Compare(c.Radius, a.Radius)); })).Take(D.Ceil((pieces.Length * 0.5))));
            foreach (var p in kept)
            {
                draw(b, p, coarse: !near);
            }
            parts.Add(new TreePart("copa", start, b.TriangleCount * 3));
            return new TreeLod(b.Build(), parts);
        }
        return new TreeMesh(lod(near: true), lod(near: false), sk, center, radii);
    }

    /// <summary>
    /// Una pieza facetada (§3.16 de vegetacion_matematica.md) con vértices
    /// compartidos: [local] son sus vértices relativos a [at] (ya escalados y
    /// girados) y [faces] sus caras, que se orientan hacia afuera. [vertex]
    /// da la normal y el color de cada vértice (con su punto y la dirección
    /// desde el centro). Marca [SurfaceMark.facetLeaves]; el uv lleva la
    /// fase y el peso del vaivén de la pieza entera.
    /// </summary>
    public static void AddFacetPiece(MeshBuilder b, Vector3 at, DartList<Vector3> local, DartList<(long, long, long)> faces, double phase, double weight, System.Func<Vector3, Vector3, (Vector3, Vector3)> vertex)
    {
        DartList<long> ids = new DartList<long>();
        foreach (var v in local)
        {
            var q = at + v;
            Vector3 own = (v.Length2 > 1e-12) ? v.Normalized() : Vector3.Create(0.0, 1.0, 0.0);
            var (n, c) = vertex(q, own);
            ids.Add(b.Vertex(q, n, c, SurfaceMark.FacetLeaves, u: phase, v: weight));
        }
        foreach (var it61_ in faces)
        {
            long i = it61_.Item1;
            long j = it61_.Item2;
            long k = it61_.Item3;
            var pa = local[i];
            var pb = local[j];
            var pc = local[k];
            bool outward = (pb - pa).Cross(pc - pa).Dot(pa + pb + pc) > 0L;
            if (outward)
            {
                b.Triangle(ids[i], ids[j], ids[k]);
            }
            else
            {
                b.Triangle(ids[i], ids[k], ids[j]);
            }
        }
    }

    /// <summary>Los 12 vértices del icosaedro de radio 1.</summary>
    public static DartList<Vector3> FacetIcosahedron()
    {
        double t = (1L + System.Math.Sqrt(5L)) / 2L;
        return D.Build(new DartList<Vector3>(), l62_ =>
        {
            foreach (var v in DartList<Vector3>.Of(new Vector3[]
            {
                Vector3.Create(-1.0, t, 0.0),
                Vector3.Create(1.0, t, 0.0),
                Vector3.Create(-1.0, -t, 0.0),
                Vector3.Create(1.0, -t, 0.0),
                Vector3.Create(0.0, -1.0, t),
                Vector3.Create(0.0, 1.0, t),
                Vector3.Create(0.0, -1.0, -t),
                Vector3.Create(0.0, 1.0, -t),
                Vector3.Create(t, 0.0, -1.0),
                Vector3.Create(t, 0.0, 1.0),
                Vector3.Create(-t, 0.0, -1.0),
                Vector3.Create(-t, 0.0, 1.0),
            }))
            {
                l62_.Add(v.Normalized());
            }
        });
    }
}
