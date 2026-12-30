// Traducido de features/scenery/data/branch_skeleton.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Data;


/// <summary>Parámetros del esqueleto de un árbol (`scenery_v2.md` §26.3).</summary>
public partial class SkeletonParams
{
    /// <summary>
    /// Roble con copa de planos (§26.5): copa más baja y ancha, que baja
    /// hasta la mitad del tronco como la referencia.
    /// </summary>
    public static readonly SkeletonParams OakCards = new SkeletonParams(height: 7.0, crownBottom: 1.9, crownCenter: Vector3.Create(0.0, 4.4, 0.0), crownRadii: Vector3.Create(3.3, 2.6, 3.3), tipRadius: 0.05);
    /// <summary>Roble de la referencia: copa ancha y baja.</summary>
    public static readonly SkeletonParams Oak = new SkeletonParams(height: 7.0, crownBottom: 2.3, crownCenter: Vector3.Create(0.0, 4.7, 0.0), crownRadii: Vector3.Create(3.1, 2.3, 3.1));
    /// <summary>Alto total aproximado y dónde empieza la copa.</summary>
    public readonly double Height;
    /// <summary>Alto total aproximado y dónde empieza la copa.</summary>
    public readonly double CrownBottom;
    /// <summary>La envolvente de la copa (elipsoide): adentro van los atractores.</summary>
    public readonly Vector3 CrownCenter;
    /// <summary>La envolvente de la copa (elipsoide): adentro van los atractores.</summary>
    public readonly Vector3 CrownRadii;
    /// <summary>
    /// Colonización del espacio (Runions et al., 2007): cuántos puntos
    /// atractores, el largo de cada paso, el radio de influencia (un
    /// atractor tira del nodo más cercano dentro de él) y el de muerte (el
    /// atractor alcanzado se borra).
    /// </summary>
    public readonly long Attractors;
    public readonly double Step;
    public readonly double Influence;
    public readonly double Kill;
    /// <summary>Grosor de las puntas; el resto sale de la regla de Leonardo.</summary>
    public readonly double TipRadius;
    /// <summary>Raíces que se abren al pie.</summary>
    public readonly long Roots;
    /// <summary>Tropismo: cuánto tira hacia arriba cada paso.</summary>
    public readonly double Upward;

    public SkeletonParams(double height, double crownBottom, Vector3 crownCenter, Vector3 crownRadii, long attractors = 450, double step = 0.32, double influence = 2.4, double kill = 0.7, double tipRadius = 0.034, long roots = 5, double upward = 0.12)
    {
        this.Height = height;
        this.CrownBottom = crownBottom;
        this.CrownCenter = crownCenter;
        this.CrownRadii = crownRadii;
        this.Attractors = attractors;
        this.Step = step;
        this.Influence = influence;
        this.Kill = kill;
        this.TipRadius = tipRadius;
        this.Roots = roots;
        this.Upward = upward;
    }
}

/// <summary>Un nodo del esqueleto: posición, padre (−1 la raíz) y radio.</summary>
public partial class BranchNode
{
    public readonly Vector3 P;
    public long Parent;
    public double Radius = 0.0;
    public readonly DartList<long> Children = new DartList<long>();

    public BranchNode(Vector3 p, long parent)
    {
        this.P = p;
        this.Parent = parent;
    }
}

/// <summary>El esqueleto: nodos en árbol más las raíces aparte.</summary>
public partial class Skeleton
{
    public readonly DartList<BranchNode> Nodes;
    /// <summary>Cada raíz: puntos del pie hacia afuera, con su radio.</summary>
    public readonly DartList<DartList<(Vector3, double)>> Roots;

    public Skeleton(DartList<BranchNode> nodes, DartList<DartList<(Vector3, double)>> roots)
    {
        this.Nodes = nodes;
        this.Roots = roots;
    }

    /// <summary>Las puntas (nodos sin hijos): donde van los racimos (§26.4).</summary>
    public IEnumerable<long> Tips
    {
        get
        {
            for (long i = 0; i < Nodes.Length; i++)
            {
                if (Nodes[i].Children.IsEmpty)
                {
                    yield return i;
                }
            }
        }
    }
}
public static partial class BranchSkeletonLib
{

    /// <summary>
    /// Crece el esqueleto por colonización del espacio (§26.3):
    ///
    /// 1. Atractores al azar (con [seed]) dentro del elipsoide de la copa.
    /// 2. El tronco sube derecho desde el pie hasta que algún atractor queda
    ///    a menos de `influence` de la punta.
    /// 3. Cada vuelta: cada atractor elige el nodo más cercano dentro de su
    ///    influencia; cada nodo elegido crece un paso hacia el promedio de
    ///    las direcciones a sus atractores (más un poco de tropismo hacia
    ///    arriba); los atractores a menos de `kill` de un nodo se borran.
    /// 4. Se simplifican los tramos casi rectos (menos anillos, menos
    ///    triángulos) y el grosor sale de la regla de Leonardo da Vinci:
    ///    r_padre^2,5 = Σ r_hijo^2,5, desde las puntas.
    /// 5. Raíces que se abren al pie, con la misma regla (su suma da el
    ///    tronco).
    /// </summary>
    public static Skeleton GrowSkeleton(SkeletonParams s, long seed)
    {
        var rng = new DartRandom(seed);
        // 1) Atractores.
        DartList<Vector3> pts = new DartList<Vector3>();
        while (pts.Length < s.Attractors)
        {
            var q = Vector3.Create(rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L);
            if (q.Length2 > 1L)
            {
                continue;
            }
            var p = s.CrownCenter + Vector3.Create(q.X * s.CrownRadii.X, q.Y * s.CrownRadii.Y, q.Z * s.CrownRadii.Z);
            if (p.Y < s.CrownBottom)
            {
                continue;
            }
            pts.Add(p);
        }
        // 2) El tronco, derecho (con un leve desvío por semilla).
        var nodes = DartList<BranchNode>.Of(new BranchNode[] { new BranchNode(new Vector3(default(Vector3.CtorZero)), -1L) });
        var lean = Vector3.Create((rng.NextDouble() - 0.5) * 0.08, 1.0, (rng.NextDouble() - 0.5) * 0.08);
        lean.Normalize();
        bool near(Vector3 p)
        {
            return pts.Any((Vector3 a) => a.DistanceTo(p) < s.Influence);
        }
        while ((!near(((BranchNode)(object)nodes.Last).P)) && ((BranchNode)(object)nodes.Last).P.Y < s.Height)
        {
            var n = new BranchNode(((BranchNode)(object)nodes.Last).P + (lean * s.Step), nodes.Length - 1);
            nodes[n.Parent].Children.Add(nodes.Length);
            nodes.Add(n);
        }
        // 3) Colonización.
        var up = Vector3.Create(0.0, 1.0, 0.0);
        for (long iter = 0; iter < 200 && pts.IsNotEmpty; iter++)
        {
            var pull = new DartMap<long, Vector3>();
            foreach (var a in pts)
            {
                long best = -1;
                double bd = s.Influence;
                for (long i = 0; i < nodes.Length; i++)
                {
                    double d = nodes[i].P.DistanceTo(a);
                    if (d < bd)
                    {
                        bd = d;
                        best = i;
                    }
                }
                if (best < 0)
                {
                    continue;
                }
                var dir = (a - nodes[best].P);
                dir.Normalize();
                pull.Update(best, (Vector3 v) => v + dir, ifAbsent: () => dir);
            }
            if (pull.IsEmpty)
            {
                break;
            }
            bool grew = false;
            foreach (var it1_ in pull.Entries)
            {
                long i = it1_.Key;
                var v = it1_.Value;
                var d = (v.Normalized() + (up * s.Upward));
                d.Normalize();
                // Poda: nada que vuelva hacia adentro (> ~100° con la dirección
                // del padre, ni con la de 4 pasos atrás: eso arma rizos).
                if (BranchSkeletonLib._turnsBack(nodes, i, d))
                {
                    continue;
                }
                var p = nodes[i].P + (d * s.Step);
                // Dos atractores opuestos pueden dejar el nodo quieto: no repite.
                if (nodes.Any((BranchNode n) => n.P.DistanceTo(p) < s.Step * 0.3))
                {
                    continue;
                }
                nodes[i].Children.Add(nodes.Length);
                nodes.Add(new BranchNode(p, i));
                grew = true;
            }
            pts.RemoveWhere((Vector3 a) => nodes.Any((BranchNode n) => n.P.DistanceTo(a) < s.Kill));
            if (!grew)
            {
                break;
            }
        }
        // 4) Grosor por Leonardo (de las puntas al pie).
        for (long i = nodes.Length - 1; i >= 0; i--)
        {
            var n = nodes[i];
            if (n.Children.IsEmpty)
            {
                n.Radius = s.TipRadius;
            }
            else
            {
                double sum = 0.0;
                foreach (long c in n.Children)
                {
                    sum += D.Pow(nodes[c].Radius, 2.5);
                }
                n.Radius = D.Pow(sum, 1L / 2.5);
            }
        }
        // Suavizado (Laplace) de los tramos: la colonización deja zigzag. Cada
        // nodo de un tramo se acerca al promedio de su padre y su hijo.
        for (long pass = 0; pass < 3; pass++)
        {
            var moved = D.Build(new DartList<Vector3>(), l2_ =>
            {
                foreach (var n in nodes)
                {
                    l2_.Add(n.P.Clone());
                }
            });
            for (long i = 1; i < nodes.Length; i++)
            {
                var n = nodes[i];
                if ((n.Children.Length != 1) || n.P.Y < s.CrownBottom * 0.8)
                {
                    continue;
                }
                var avg = (nodes[n.Parent].P + nodes[D.L(n.Children.First)].P) * 0.5;
                moved[i] = (n.P * 0.4) + (avg * 0.6);
            }
            for (long i = 0; i < nodes.Length; i++)
            {
                nodes[i].P.SetFrom(moved[i]);
            }
        }
        var simple = BranchSkeletonLib._spline(BranchSkeletonLib._simplify(nodes));
        // El pie se ensancha hacia las raíces (contrafuertes).
        foreach (var n in simple)
        {
            if (n.P.Y < 0.9)
            {
                double k = D.Clamp((double)(1L - (n.P.Y / 0.9)), 0.0, 1.0);
                n.Radius *= 1L + 0.9 * k * k;
            }
        }
        // La base se hunde un poco (y la malla además la tapa).
        ((BranchNode)(object)simple.First).P.Y = -0.25;
        // 5) Raíces: Σ r^2,5 = r_tronco^2,5.
        double trunkR = nodes[0].Radius;
        double rr = trunkR * D.Pow(s.Roots, (-1L) / 2.5);
        DartList<DartList<(Vector3, double)>> roots = new DartList<DartList<(Vector3, double)>>();
        double turn = rng.NextDouble() * 2L * System.Math.PI;
        for (long k = 0; k < s.Roots; k++)
        {
            double a = turn + (((k + 0.3 * (rng.NextDouble() - 0.5)) * 2L * System.Math.PI) / s.Roots);
            var @out = Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a));
            var side = Vector3.Create(-@out.Z, 0.0, @out.X) * (trunkR * 0.35 * (rng.NextDouble() - 0.5));
            double reach = trunkR * (2.7 + 0.9 * rng.NextDouble());
            // Contrafuerte: nace alto dentro del tronco, baja en curva pegado al
            // suelo y se hunde; los puntos de control se pasan por Catmull-Rom.
            var c = DartList<Vector3>.Of(new Vector3[]
            {
                (@out * (trunkR * 0.1)) + Vector3.Create(0.0, trunkR * 1.8, 0.0),
                (@out * (trunkR * 1.0)) + Vector3.Create(0.0, trunkR * 0.7, 0.0) + (side * 0.5),
                (@out * (trunkR * 2.0)) + Vector3.Create(0.0, trunkR * 0.12, 0.0) + side,
                (@out * reach) + Vector3.Create(0.0, (-trunkR) * 0.3, 0.0) + (side * 0.6),
            });
            DartList<Vector3> pts2 = new DartList<Vector3>();
            for (long j = 0; j < c.Length - 1; j++)
            {
                Vector3 p0 = (j > 0) ? c[j - 1] : (c[0] * 2.0) - c[1];
                Vector3 p3 = (j + 2 < c.Length) ? c[j + 2] : (c[j + 1] * 2.0) - c[j];
                for (long q = 0; q < 2; q++)
                {
                    pts2.Add(BranchSkeletonLib.CatmullRom(p0, c[j], c[j + 1], p3, (double)q / 2));
                }
            }
            pts2.Add(((Vector3)(object)c.Last));
            // Ancho (Σ r^2,5 = r_tronco^2,5 en el arranque, más grueso para
            // fundirse con el ensanche) que se afina en curva, no en recta.
            roots.Add(D.Build(new DartList<(Vector3, double)>(), l3_ =>
            {
                for (long j = 0; j < pts2.Length; j++)
                {
                    l3_.Add((pts2[j], rr * (0.4 + 1.0 * D.Pow(1L - ((double)j / (pts2.Length - 1)), 1.6))));
                }
            }));
        }
        return new Skeleton(simple, roots);
    }

    /// <summary>
    /// ¿La dirección [d] que sale del nodo [i] vuelve hacia atrás (&gt; ~100°)
    /// respecto de su tramo o de los últimos 4 pasos?
    /// </summary>
    public static bool _turnsBack(DartList<BranchNode> nodes, long i, Vector3 d)
    {
        const double limit = -0.17;
        // cos 100°
        long par = nodes[i].Parent;
        if (par < 0)
        {
            return false;
        }
        if (d.Dot((nodes[i].P - nodes[par].P).Normalized()) < limit)
        {
            return true;
        }
        long a = i;
        for (long k = 0; k < 4 && nodes[a].Parent >= 0; k++)
        {
            a = nodes[a].Parent;
        }
        var far = nodes[i].P - nodes[a].P;
        return far.Length2 > 1e-6 && d.Dot(far.Normalized()) < limit;
    }

    /// <summary>Catmull-Rom uniforme entre [p1] y [p2].</summary>
    public static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, double t)
    {
        double t2 = t * t;
        double t3 = t2 * t;
        return ((p1 * 2.0) + ((p2 - p0) * t) + (((p0 * 2.0) - (p1 * 5.0) + (p2 * 4.0) - p3) * t2) + (((p1 * 3.0) - p0 - (p2 * 3.0) + p3) * t3)) * 0.5;
    }

    public static long _mainChild(DartList<BranchNode> nodes, BranchNode n)
    {
        long main = D.L(n.Children.First);
        foreach (long c in n.Children)
        {
            if (nodes[c].Radius > nodes[main].Radius)
            {
                main = c;
            }
        }
        return main;
    }

    /// <summary>
    /// Curvas suaves (§26.3): donde un tramo se dobla (&gt; 18° en alguna
    /// punta), se agregan 1 o 2 nodos sobre un Catmull-Rom entre el abuelo,
    /// el padre, el nodo y su hijo principal. Lo recto no gasta anillos.
    /// </summary>
    public static DartList<BranchNode> _spline(DartList<BranchNode> nodes)
    {
        DartList<BranchNode> @out = new DartList<BranchNode>();
        var index = new DartMap<long, long>();
        for (long i = 0; i < nodes.Length; i++)
        {
            var n = nodes[i];
            if (n.Parent < 0)
            {
                index[i] = @out.Length;
                @out.Add(D.Also(new BranchNode(n.P, -1L), o4_ => { o4_.Radius = n.Radius; }));
                continue;
            }
            var par = nodes[n.Parent];
            var seg = n.P - par.P;
            bool isMain = BranchSkeletonLib._mainChild(nodes, par) == i;
            // Las laterales arrancan derechas desde el padre.
            Vector3 p0 = (isMain && par.Parent >= 0) ? nodes[par.Parent].P : par.P - seg;
            Vector3 p3 = n.Children.IsNotEmpty ? nodes[BranchSkeletonLib._mainChild(nodes, n)].P : n.P + seg;
            double bend(Vector3 a, Vector3 b)
            {
                return System.Math.Acos(D.Clamp((double)a.Normalized().Dot(b.Normalized()), -1.0, 1.0));
            }
            double turn = System.Math.Max(bend(par.P - p0, seg), bend(seg, p3 - n.P));
            long k = (turn > ((40L * System.Math.PI) / 180L)) ? 2L : ((turn > ((18L * System.Math.PI) / 180L)) ? 1L : 0L);
            long last = index.Get(n.Parent).Value;
            for (long j = 1; j <= k; j++)
            {
                double f = (double)j / (k + 1);
                // El radio del tramo (Leonardo se cumple en la bifurcación).
                var m2 = new BranchNode(BranchSkeletonLib.CatmullRom(p0, par.P, n.P, p3, f), last);
                m2.Radius = n.Radius;
                @out[last].Children.Add(@out.Length);
                last = @out.Length;
                @out.Add(m2);
            }
            var m = new BranchNode(n.P, last);
            m.Radius = n.Radius;
            @out[last].Children.Add(@out.Length);
            index[i] = @out.Length;
            @out.Add(m);
        }
        return @out;
    }

    /// <summary>
    /// Saca los nodos de tramos casi rectos (un hijo, giro &lt; 12°), hasta 4
    /// pasos seguidos: el árbol se ve igual con muchos menos anillos.
    /// </summary>
    public static DartList<BranchNode> _simplify(DartList<BranchNode> nodes)
    {
        var keep = DartList<bool>.Filled(nodes.Length, true);
        var run = DartList<long>.Filled(nodes.Length, 0L);
        for (long i = 1; i < nodes.Length; i++)
        {
            var n = nodes[i];
            if (n.Children.Length != 1)
            {
                continue;
            }
            var par = nodes[n.Parent];
            var child = nodes[D.L(n.Children.First)];
            var a = (n.P - par.P).Normalized();
            var b = (child.P - n.P).Normalized();
            long pr = keep[n.Parent] ? 0L : run[n.Parent];
            if (a.Dot(b) > System.Math.Cos((12L * System.Math.PI) / 180L) && pr < 4)
            {
                keep[i] = false;
                run[i] = pr + 1;
            }
        }
        // Rearmado: cada nodo guardado cuelga del primer antepasado guardado.
        var index = new DartMap<long, long>();
        DartList<BranchNode> @out = new DartList<BranchNode>();
        for (long i = 0; i < nodes.Length; i++)
        {
            if (!keep[i])
            {
                continue;
            }
            long par = nodes[i].Parent;
            while (par >= 0 && (!keep[par]))
            {
                par = nodes[par].Parent;
            }
            var n = new BranchNode(nodes[i].P, (par < 0) ? -1L : index.Get(par).Value);
            n.Radius = nodes[i].Radius;
            index[i] = @out.Length;
            if (n.Parent >= 0)
            {
                @out[n.Parent].Children.Add(@out.Length);
            }
            @out.Add(n);
        }
        return @out;
    }

    /// <summary>Lados del tubo según el grosor (lo fino, con menos).</summary>
    public static long _sides(double r)
    {
        return (r > 0.12) ? 7L : ((r > 0.05) ? 5L : 3L);
    }

    /// <summary>
    /// La malla de corteza del esqueleto (§26.3): un tubo por tramo. La rama
    /// que sigue al padre (la más gruesa) comparte su anillo; las demás
    /// nacen con un anillo propio dentro del padre. Color de corteza, más
    /// oscuro al pie.
    /// </summary>
    public static MeshArraysOfMeshArrays BuildSkeletonMesh(Skeleton sk, Vector3 bark = null)
    {
        var color = bark ?? Vector3.Create(0.36, 0.22, 0.13);
        var b = new MeshBuilder();
        var nodes = sk.Nodes;
        Vector3 tint(Vector3 p)
        {
            return color * (0.75 + 0.25 * D.Clamp((double)(p.Y / 2L), 0.0, 1.0));
        }
        Vector3 dirOf(long i)
        {
            var n = nodes[i];
            var d = new Vector3(default(Vector3.CtorZero));
            if (n.Parent >= 0)
            {
                d.Add((n.P - nodes[n.Parent].P).Normalized());
            }
            if (n.Children.IsNotEmpty)
            {
                long main = D.L(n.Children.First);
                foreach (long c in n.Children)
                {
                    if (nodes[c].Radius > nodes[main].Radius)
                    {
                        main = c;
                    }
                }
                d.Add((nodes[main].P - n.P).Normalized());
            }
            return (d.Length2 > 1e-8) ? d.Normalized() : Vector3.Create(0.0, 1.0, 0.0);
        }
        DartList<long> ring(Vector3 c, Vector3 d, double r, long sides)
        {
            Vector3 t0 = (System.Math.Abs(d.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 0.0, 1.0);
            var e1 = (t0 - (d * d.Dot(t0)));
            e1.Normalize();
            var e2 = d.Cross(e1);
            e2.Normalize();
            return D.Build(new DartList<long>(), l5_ =>
            {
                for (long kLoop = 0; kLoop < sides; kLoop++)
                {
                    long k = kLoop;
                    l5_.Add(((System.Func<long>)(() =>
                    {
                        double a = (k * 2 * System.Math.PI) / sides;
                        var o = (e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a));
                        return b.Vertex(c + (o * r), o, tint(c), SurfaceMark.Bark);
                    }))());
                }
            });
        }
        void tube(DartList<long> lo, DartList<long> hi)
        {
            // Mismo número de lados (el del tramo).
            long s = lo.Length;
            for (long k = 0; k < s; k++)
            {
                long k1 = D.Mod((k + 1), s);
                // Antihorario visto desde afuera: (lo[k1] − lo[k]) × (hi[k] − lo[k])
                // apunta hacia afuera.
                b.Triangle(lo[k], lo[k1], hi[k]);
                b.Triangle(lo[k1], hi[k1], hi[k]);
            }
        }
        // Anillo de cada nodo, con los lados de su grosor.
        var rings = new DartMap<long, DartList<long>>();
        for (long i = 0; i < nodes.Length; i++)
        {
            rings[i] = ring(nodes[i].P, dirOf(i), nodes[i].Radius, BranchSkeletonLib._sides(nodes[i].Radius));
        }
        for (long i = 1; i < nodes.Length; i++)
        {
            var n = nodes[i];
            var par = nodes[n.Parent];
            long main = D.L(par.Children.First);
            foreach (long c in par.Children)
            {
                if (nodes[c].Radius > nodes[main].Radius)
                {
                    main = c;
                }
            }
            long sides = BranchSkeletonLib._sides(n.Radius);
            // La que sigue al padre usa su anillo si tiene los mismos lados; si
            // no (o es una rama lateral), un anillo propio en el padre.
            DartList<long> lo = ((i == main) && (rings[n.Parent].Length == sides)) ? rings[n.Parent] : ring(par.P, (n.P - par.P).Normalized(), n.Radius, sides);
            tube(lo, rings[i]);
            // La punta, cerrada en un pico corto.
            if (n.Children.IsEmpty)
            {
                long tip = b.Vertex(n.P + ((n.P - par.P).Normalized() * n.Radius * 2.0), (n.P - par.P).Normalized(), tint(n.P), SurfaceMark.Bark);
                var r = rings[i];
                for (long k = 0; k < r.Length; k++)
                {
                    b.Triangle(r[k], r[D.Mod((k + 1), r.Length)], tip);
                }
            }
        }
        // Base del tronco: tapa hacia abajo.
        var @base = rings[0L];
        long center = b.Vertex(nodes[0].P, Vector3.Create(0.0, -1.0, 0.0), tint(nodes[0].P), SurfaceMark.Bark);
        for (long k = 0; k < @base.Length; k++)
        {
            b.Triangle(center, @base[D.Mod((k + 1), @base.Length)], @base[k]);
        }
        // Raíces: aletas (sección elíptica alta junto al tronco que se aplana
        // contra el piso), 6 lados, con la punta redondeada.
        foreach (var root in sk.Roots)
        {
            DartList<long> prev = default;
            for (long j = 0; j < root.Length; j++)
            {
                var (p, w2) = root[j];
                double f = (double)j / (root.Length - 1);
                Vector3 d2 = (j + 1 < root.Length) ? (root[j + 1].Item1 - p).Normalized() : (p - root[j - 1].Item1).Normalized();
                double h = w2 * (2.6 - 2.0 * f);
                // La aleta queda siempre parada: el ancho va de costado (horizontal)
                // y el alto, perpendicular a eso y al recorrido (d × es: antihorario).
                var es = Vector3.Create(d2.Z, 0.0, -d2.X);
                es.Normalize();
                var eu = d2.Cross(es);
                eu.Normalize();
                var cur = D.Build(new DartList<long>(), l6_ =>
                {
                    for (long kLoop = 0; kLoop < 6; kLoop++)
                    {
                        long k = kLoop;
                        l6_.Add(((System.Func<long>)(() =>
                        {
                            double a = (k * 2 * System.Math.PI) / 6L;
                            var o = (es * (w2 * System.Math.Cos(a))) + (eu * (h * System.Math.Sin(a)));
                            var nn = ((es * (System.Math.Cos(a) / w2)) + (eu * (System.Math.Sin(a) / h)));
                            nn.Normalize();
                            return b.Vertex(p + o, nn, tint(p), SurfaceMark.Bark);
                        }))());
                    }
                });
                if (prev is not null)
                {
                    tube(prev, cur);
                }
                prev = cur;
            }
            var (end, w) = (((Vector3, double))(object)root.Last);
            var d = (end - root[root.Length - 2].Item1).Normalized();
            long tip = b.Vertex(end + (d * w), d, tint(end), SurfaceMark.Bark);
            for (long k = 0; k < 6; k++)
            {
                b.Triangle(prev[k], prev[D.Mod((k + 1), 6)], tip);
            }
        }
        return b.Build();
    }
}
