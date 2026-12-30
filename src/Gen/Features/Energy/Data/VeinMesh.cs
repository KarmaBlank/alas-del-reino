// Traducido de features/energy/data/vein_mesh.dart.
#nullable disable
namespace Worldloom.Features.Energy.Data;


/// <summary>
/// El peñasco de una veta viva (`energia_y_maquinas.md` §6), de alto 1 y
/// con el pie en el origen: una esfera cortada por planos (así salen las
/// caras de una roca partida) y cristales de mena que asoman por dos
/// franjas. [rock] y [ore] van aparte porque la mena brilla de noche.
/// </summary>
public static partial class VeinMesh
{
    public const long Shapes = 3;
    /// <summary>El gris de las piedras del mundo (`rock_instances.dart`).</summary>
    public static readonly Vector3 _rock = Vector3.Create(0.44, 0.41, 0.36);

    /// <summary>El color lineal de la mena.</summary>
    public static Vector3 ColorOf(VeinKind k)
    {
        return ((Vector3)(k switch
        {
            var c1_ when c1_ == VeinKind.Cobre => Vector3.Create(0.80, 0.30, 0.10),
            var c2_ when c2_ == VeinKind.Hierro => Vector3.Create(0.52, 0.36, 0.34),
            var c3_ when c3_ == VeinKind.Carbon => Vector3.Create(0.035, 0.035, 0.05),
            var c4_ when c4_ == VeinKind.Piedra => Vector3.Create(0.62, 0.60, 0.52),
        }));
    }

    public static double _h(long a, long b)
    {
        long x = (a * 0x9E3779B1L + b * 0x85EBCA77L + 0x5bd1e995) & 0xffffffffL;
        x ^= D.Shr(x, 15);
        x = (x * 0x2C1B3C6D) & 0xffffffffL;
        x ^= D.Shr(x, 13);
        return (double)x / 0x100000000L;
    }

    /// <summary>Los planos que tallan la forma [shape]: normal y distancia.</summary>
    public static DartList<(Vector3, double)> Planes(long shape)
    {
        return D.Build(new DartList<(Vector3, double)>(), l5_ =>
        {
            for (long kLoop = 0; kLoop < 22; kLoop++)
            {
                long k = kLoop;
                l5_.Add(((System.Func<(Vector3, double)>)(() =>
                {
                    double y = 1L - ((2L * (k + 0.5)) / 22L);
                    double a = k * 2.399963 + shape * 1.7 + 0.5 * _h(k, shape);
                    double r = System.Math.Sqrt(1L - y * y);
                    return (Vector3.Create(r * System.Math.Cos(a), y, r * System.Math.Sin(a)), 0.66 + 0.26 * _h(k * 7 + 3, shape + 11));
                }))());
            }
        });
    }

    /// <summary>El punto de la roca en la dirección [d] (alto 1, pie en 0).</summary>
    public static Vector3 Surface(Vector3 d, DartList<(Vector3, double)> cuts)
    {
        if (d.Y < 0L)
        {
            // De la cintura para abajo cae casi a plomo hasta enterrarse: sin
            // esto la roca parecía una bola apoyada, con la panza negra.
            double flat = System.Math.Sqrt(d.X * d.X + d.Z * d.Z);
            var side = Surface((flat < 1e-6) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(d.X / flat, 0.0, d.Z / flat), cuts);
            double k = System.Math.Min(1.0, flat / 0.5) * (1L - 0.08 * d.Y);
            return Vector3.Create(side.X * k, side.Y + d.Y * 0.68, side.Z * k);
        }
        double r = 1.0;
        foreach (var it6_ in cuts)
        {
            var n = it6_.Item1;
            double h = it6_.Item2;
            double c = d.Dot(n);
            if (c > 1e-6)
            {
                r = System.Math.Min(r, h / c);
            }
        }
        var p = d * r;
        // Más alta que ancha y angosta arriba; un tercio queda enterrado.
        double t = D.Clamp((double)((p.Y + 1L) / 2L), 0.0, 1.0);
        double w = 0.74 - 0.26 * t;
        return Vector3.Create(p.X * w, 0.38 + p.Y * 0.68, p.Z * w);
    }

    public static MeshArrays Rock(long shape)
    {
        var m = new MeshArrays();
        var cuts = Planes(shape);
        const long rings = 14;
        const long sides = 22;
        Vector3 at(long i, long j)
        {
            double phi = (System.Math.PI * i) / rings;
            double th = (2L * System.Math.PI * (D.Mod(j, sides))) / sides;
            return Surface(Vector3.Create(System.Math.Sin(phi) * System.Math.Cos(th), System.Math.Cos(phi), System.Math.Sin(phi) * System.Math.Sin(th)), cuts);
        }
        void tri(Vector3 a, Vector3 b, Vector3 c)
        {
            var n = (b - a).Cross(c - a);
            if (n.Length2 < 1e-12)
            {
                return;
            }
            n.Normalize();
            // Una cara, un tono: arriba más clara, abajo con tierra.
            long key = D.Round((n.X * 9L)) * 73 + D.Round((n.Y * 9L)) * 19 + D.Round((n.Z * 9L));
            double mid = (a.Y + b.Y + c.Y) / 3L;
            double k = (0.8 + 0.32 * _h(key, shape)) * (0.8 + 0.25 * D.Clamp((double)(mid / 0.8), 0.0, 1.0));
            var col = _rock * k;
            m.Tri(a, b, c, col, col, col);
        }
        for (long i = 0; i < rings; i++)
        {
            for (long j = 0; j < sides; j++)
            {
                var a = at(i, j);
                var b = at(i, j + 1);
                var c = at(i + 1, j);
                var d = at(i + 1, j + 1);
                if (i != 0)
                {
                    tri(a, b, c);
                }
                if (i != (rings - 1))
                {
                    tri(b, d, c);
                }
            }
        }
        return m;
    }

    /// <summary>Los cristales de mena: dos franjas que suben en diagonal.</summary>
    public static MeshArrays Ore(long shape, VeinKind kind)
    {
        var m = new MeshArrays();
        var cuts = Planes(shape);
        var col = ColorOf(kind);
        for (long band = 0; band < 2; band++)
        {
            double start = shape * 2.1 + band * 2.7;
            for (long k = 0; k < 26; k++)
            {
                double t = (double)k / 26;
                double th = start + t * 3.6 + 0.12 * (_h(k, band + 31) - 0.5);
                double y = (-0.42) + 1.18 * t + 0.16 * (_h(k, band + 47) - 0.5);
                double r = System.Math.Sqrt(System.Math.Max((double)0L, 1L - y * y));
                var d = Vector3.Create(r * System.Math.Cos(th), y, r * System.Math.Sin(th));
                var p = Surface(d, cuts);
                if (p.Y < 0.03)
                {
                    continue;
                }
                double e = 0.01;
                var s1 = Surface((d + (Vector3.Create(-System.Math.Sin(th), 0.0, System.Math.Cos(th)) * e)).Normalized(), cuts);
                var s2 = Surface((d + Vector3.Create(0.0, e, 0.0)).Normalized(), cuts);
                var n = (s2 - p).Cross(s1 - p);
                if (n.Length2 < 1e-14)
                {
                    n = d.Clone();
                }
                n.Normalize();
                if (n.Dot(d) < 0L)
                {
                    n.Negate();
                }
                _crystal(m, p, n, 0.034 + 0.034 * _h(k, band + 5), col * (0.8 + 0.45 * _h(k, band + 71)), k + band * 40);
            }
        }
        return m;
    }

    /// <summary>Un trozo de seis caras que asoma de la roca hacia [n].</summary>
    public static void _crystal(MeshArrays m, Vector3 at, Vector3 n, double r, Vector3 col, long seed)
    {
        Vector3 @ref = (System.Math.Abs(n.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var u = @ref.Cross(n);
        u.Normalize();
        var v = n.Cross(u);
        var lean = (u * (0.5 * (_h(seed, 3L) - 0.5))) + (v * (0.5 * (_h(seed, 4L) - 0.5)));
        var axis = (n + lean);
        axis.Normalize();
        double @long = r * (0.9 + 0.7 * _h(seed, 9L));
        Vector3 ring(long i, double k, double h)
        {
            double a = ((i * System.Math.PI) / 3L) + seed;
            return at + (((u * System.Math.Cos(a)) + (v * System.Math.Sin(a))) * (r * k)) + (axis * h);
        }
        var tip = at + (axis * (@long * 1.35));
        for (long i = 0; i < 6; i++)
        {
            var a = ring(i, 1.0, (-r) * 0.6);
            var b = ring(i + 1, 1.0, (-r) * 0.6);
            var c = ring(i, 0.86, @long * 0.7);
            var d = ring(i + 1, 0.86, @long * 0.7);
            double k = D.IsEven(i) ? 1.0 : 0.82;
            var o7_ = m;
            o7_.Tri(a, b, d, col * k, col * k, col * k);
            o7_.Tri(a, d, c, col * k, col * k, col * k);
            o7_.Tri(c, d, tip, col * (k * 1.25), col * (k * 1.25), col * (k * 1.25));
        }
    }
}
