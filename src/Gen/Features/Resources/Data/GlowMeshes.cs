// Traducido de features/resources/data/glow_meshes.dart.
#nullable disable
namespace Worldloom.Features.Resources.Data;


/// <summary>
/// Las mallas de las plantas que brillan (`scenery_v2.md` §21.1), en dos
/// partes: el [body] (tallo, hojas: material de siempre) y lo que
/// [glow] (sombrero, corola, puntas: material con emisivo que sube de
/// noche). Facetadas, unidades del mundo, pie en el origen y +Y arriba.
/// </summary>
public static partial class GlowMeshes
{
    public static readonly Vector3 _stem = Vector3.Create(0.86, 0.84, 0.76);
    public static readonly Vector3 _leaf = Vector3.Create(0.22, 0.42, 0.2);
    public static readonly Vector3 _leafDark = Vector3.Create(0.15, 0.3, 0.15);

    public static (MeshArrays Body, MeshArrays Glow) Of(GlowSpecies s)
    {
        return (((MeshArrays Body, MeshArrays Glow))(s switch
        {
            var c1_ when c1_ == GlowSpecies.Mushroom => _mushrooms(),
            var c2_ when c2_ == GlowSpecies.CaveMushroom => _mushrooms(cave: true),
            var c3_ when c3_ == GlowSpecies.Flower => _flower(),
            var c4_ when c4_ == GlowSpecies.CaveFlower => _flower(cave: true),
            var c5_ when c5_ == GlowSpecies.Fern => _fern(),
        }));
    }

    /// <summary>Racimo de 3 hongos: pie pálido, sombrero cian pálido.</summary>
    public static (MeshArrays Body, MeshArrays Glow) _mushrooms(bool cave = false)
    {
        var body = new MeshArrays();
        var glow = new MeshArrays();
        // El de cueva: 5 sombreritos, más azules.
        var spots = DartList<(double, double, double)>.Unmodifiable(new (double, double, double)[]
        {
            (0.0, 0.0, 1.0),
            (0.07, 0.03, 0.7),
            (-0.04, 0.07, 0.55),
        });
        var caveSpots = DartList<(double, double, double)>.Unmodifiable(new (double, double, double)[]
        {
            (0.0, 0.0, 1.1),
            (0.08, 0.02, 0.75),
            (-0.05, 0.08, 0.6),
            (0.03, -0.09, 0.5),
            (-0.09, -0.03, 0.65),
        });
        Vector3 cap = cave ? Vector3.Create(0.5, 0.65, 0.92) : Vector3.Create(0.62, 0.8, 0.86);
        Vector3 under = cave ? Vector3.Create(0.38, 0.5, 0.78) : Vector3.Create(0.5, 0.66, 0.72);
        foreach (var it6_ in cave ? caveSpots : spots)
        {
            double x = it6_.Item1;
            double z = it6_.Item2;
            double k = it6_.Item3;
            double h = 0.1 * k;
            double r = 0.055 * k;
            var a = Vector3.Create(x, 0.0, z);
            var b = Vector3.Create(x, h, z);
            _prism(body, a, b, 0.012 * k + 0.004, 5L, _stem);
            // Sombrero: cono bajo de 7 caras.
            var top = b + Vector3.Create(0.0, r * 0.7, 0.0);
            for (long i = 0; i < 7; i++)
            {
                double t0 = (i * 2 * System.Math.PI) / 7L;
                double t1 = ((i + 1) * 2 * System.Math.PI) / 7L;
                var p0 = b + Vector3.Create(System.Math.Cos(t0) * r, (-r) * 0.1, System.Math.Sin(t0) * r);
                var p1 = b + Vector3.Create(System.Math.Cos(t1) * r, (-r) * 0.1, System.Math.Sin(t1) * r);
                glow.Tri(top, p1, p0, cap, cap, cap);
                glow.Tri(b, p0, p1, under, under, under);
            }
        }
        return (Body: body, Glow: glow);
    }

    /// <summary>
    /// Flor de luna: tallo con dos hojas y una corola de 5 pétalos.
    /// [cave]: la flor de cueva (`picar.md` §15.3), más alta, de 6
    /// pétalos violetas anchos (la flor misma es la que brilla).
    /// </summary>
    public static (MeshArrays Body, MeshArrays Glow) _flower(bool cave = false)
    {
        var body = new MeshArrays();
        var glow = new MeshArrays();
        double h = cave ? 0.32 : 0.2;
        _prism(body, new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.01, h, 0.0), 0.008, 4L, _leaf);
        foreach (double s in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            var root = Vector3.Create(0.0, 0.05, 0.0);
            body.Tri2(root, Vector3.Create(0.1 * s, 0.09, 0.02), Vector3.Create(0.05 * s, 0.12, -0.02), _leaf, _leafDark, _leaf);
        }
        var c = Vector3.Create(0.01, h, 0.0);
        Vector3 petal = cave ? Vector3.Create(0.86, 0.66, 0.98) : Vector3.Create(0.82, 0.95, 0.88);
        Vector3 heart = cave ? Vector3.Create(0.98, 0.9, 1.0) : Vector3.Create(0.95, 0.95, 0.7);
        long petals = cave ? 6L : 5L;
        double reach = cave ? 0.12 : 0.07;
        for (long i = 0; i < petals; i++)
        {
            double t = (i * 2 * System.Math.PI) / petals;
            var d = Vector3.Create(System.Math.Cos(t), 0.0, System.Math.Sin(t));
            var side = Vector3.Create(-d.Z, 0.0, d.X);
            var tip = c + (d * reach) + Vector3.Create(0.0, 0.035, 0.0);
            double wide = cave ? 0.04 : 0.025;
            glow.Tri2(c, tip + (side * wide), tip - (side * wide), heart, petal, petal);
        }
        return (Body: body, Glow: glow);
    }

    /// <summary>Helecho de luz: 5 frondas arqueadas; el último tercio brilla.</summary>
    public static (MeshArrays Body, MeshArrays Glow) _fern()
    {
        var body = new MeshArrays();
        var glow = new MeshArrays();
        var tipCol = Vector3.Create(0.6, 0.9, 0.55);
        for (long i = 0; i < 5; i++)
        {
            double t = ((i * 2 * System.Math.PI) / 5L) + 0.3;
            var d = Vector3.Create(System.Math.Cos(t), 0.0, System.Math.Sin(t));
            var side = Vector3.Create(-d.Z, 0.0, d.X);
            Vector3 at(double u)
            {
                return (d * (0.24 * u)) + Vector3.Create(0.0, 0.22 * System.Math.Sin(u * 2.2) * (1L - u * 0.35), 0.0);
            }
            for (long k = 0; k < 4; k++)
            {
                double u0 = (double)k / 4;
                double u1 = (double)(k + 1) / 4;
                double w0 = 0.035 * (1L - u0 * 0.7);
                double w1 = 0.035 * (1L - u1 * 0.7);
                var a = at(u0);
                var b = at(u1);
                MeshArrays @out = (k == 3) ? glow : body;
                Vector3 col = (k == 3) ? tipCol : (D.IsEven(k) ? _leaf : _leafDark);
                @out.Tri2(a - (side * w0), b - (side * w1), b + (side * w1), col, col, col);
                @out.Tri2(a - (side * w0), b + (side * w1), a + (side * w0), col, col, col);
            }
        }
        return (Body: body, Glow: glow);
    }

    public static void _prism(MeshArrays m, Vector3 a, Vector3 b, double r, long sides, Vector3 c)
    {
        var dark = c * 0.8;
        for (long k = 0; k < sides; k++)
        {
            double t0 = (k * 2 * System.Math.PI) / sides;
            double t1 = ((k + 1) * 2 * System.Math.PI) / sides;
            var p = Vector3.Create(System.Math.Cos(t0) * r, 0.0, System.Math.Sin(t0) * r);
            var q = Vector3.Create(System.Math.Cos(t1) * r, 0.0, System.Math.Sin(t1) * r);
            Vector3 s = D.IsEven(k) ? c : dark;
            m.Tri(a + p, b + q, b + p, s, s, s);
            m.Tri(a + p, a + q, b + q, s, s, s);
        }
    }
}
