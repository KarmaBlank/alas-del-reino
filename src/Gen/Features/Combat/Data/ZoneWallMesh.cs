// Traducido de features/combat/data/zone_wall_mesh.dart.
#nullable disable
namespace Worldloom.Features.Combat.Data;


/// <summary>
/// Arreglos planos de una malla (posiciones, normales, color RGBA e
/// índices), sin motor: se prueban y se arman en cualquier lado.
/// </summary>
public partial class WallArrays
{
    public readonly DartList<double> Pos = new DartList<double>();
    public readonly DartList<double> Nrm = new DartList<double>();
    public readonly DartList<double> Col = new DartList<double>();
    public readonly DartList<long> Idx = new DartList<long>();

    public float[] Positions
    {
        get => DartTyped.Float32ListFromList(Pos);
    }

    public float[] Normals
    {
        get => DartTyped.Float32ListFromList(Nrm);
    }

    public float[] Colors
    {
        get => DartTyped.Float32ListFromList(Col);
    }

    public long Triangles
    {
        get => D.DivInt(Idx.Length, 3);
    }

    public void _quad(DartList<double> a, DartList<double> b, DartList<double> c, DartList<double> d, double alphaLow, double alphaHigh, double glow)
    {
        // Facetado: cada cara con su normal; por las dos caras.
        foreach (bool flip in DartList<bool>.Of(new bool[] { false, true }))
        {
            long o = D.DivInt(Pos.Length, 3);
            DartList<DartList<double>> vs = flip ? DartList<DartList<double>>.Of(new DartList<double>[] { b, a, d, c }) : DartList<DartList<double>>.Of(new DartList<double>[] { a, b, c, d });
            double ux = vs[1][0] - vs[0][0];
            double uy = vs[1][1] - vs[0][1];
            double uz = vs[1][2] - vs[0][2];
            double vx = vs[3][0] - vs[0][0];
            double vy = vs[3][1] - vs[0][1];
            double vz = vs[3][2] - vs[0][2];
            double nx = uy * vz - uz * vy;
            double ny = uz * vx - ux * vz;
            double nz = ux * vy - uy * vx;
            double l = System.Math.Sqrt(nx * nx + ny * ny + nz * nz);
            if (l > 1e-12)
            {
                nx /= l;
                ny /= l;
                nz /= l;
            }
            for (long k = 0; k < 4; k++)
            {
                Pos.AddAll(vs[k]);
                Nrm.AddAll(DartList<double>.Of(new double[] { nx, ny, nz }));
                bool high = k >= 2;
                Col.AddAll(DartList<double>.Of(new double[] { glow, glow, glow, high ? alphaHigh : alphaLow }));
            }
            Idx.AddAll(DartList<long>.Of(new long[] { o, o + 1, o + 2, o, o + 2, o + 3 }));
        }
    }
}

/// <summary>
/// La pared de luz de una zona (`combate.md` §3.5), en coordenadas
/// locales (Y arriba, centro en el origen). 32 caras alrededor, en 4
/// filas; algunas caras son **runas** (más brillantes), elegidas por
/// [seed]. El alfa baja hacia arriba: nace del suelo y se pierde.
/// </summary>
public static partial class ZoneWallMesh
{
    public const long Sides = 32;
    public const long Rows = 4;

    /// <summary>
    /// Tierra: [ground] trae la altura del suelo (sobre el centro) en cada
    /// uno de los [sides] puntos del borde; la pared sube [height] desde ahí.
    /// </summary>
    public static WallArrays Ring(double radius, double height, DartList<double> ground, long seed = 1)
    {
        return _band(radius, height, (long i) => ground[D.Mod(i, Sides)] - 0.3, seed);
    }

    /// <summary>Agua: cilindro desde [bottom] (negativo) hasta [top].</summary>
    public static WallArrays Cylinder(double radius, double bottom, double top, long seed = 1)
    {
        return _band(radius, top - bottom, (long _1) => bottom, seed);
    }

    public static WallArrays _band(double radius, double height, System.Func<long, double> @base, long seed)
    {
        var m = new WallArrays();
        var r = new DartRandom(seed);
        for (long i = 0; i < Sides; i++)
        {
            double a0 = (i * 2 * System.Math.PI) / Sides;
            double a1 = ((i + 1) * 2 * System.Math.PI) / Sides;
            double x0 = System.Math.Cos(a0) * radius;
            double z0 = System.Math.Sin(a0) * radius;
            double x1 = System.Math.Cos(a1) * radius;
            double z1 = System.Math.Sin(a1) * radius;
            double b0 = @base(i);
            double b1 = @base(i + 1);
            for (long row = 0; row < Rows; row++)
            {
                double h0 = (height * row) / Rows;
                double h1 = (height * (row + 1)) / Rows;
                double f0 = 1L - ((double)row / Rows);
                double f1 = 1L - ((double)(row + 1) / Rows);
                bool rune = row < 2 && r.NextDouble() < 0.18;
                double k = rune ? 2.2 : 1.0;
                m._quad(DartList<double>.Of(new double[] { x0, b0 + h0, z0 }), DartList<double>.Of(new double[] { x1, b1 + h0, z1 }), DartList<double>.Of(new double[] { x1, b1 + h1, z1 }), DartList<double>.Of(new double[] { x0, b0 + h1, z0 }), System.Math.Min(1.0, 0.32 * f0 * f0 * k), System.Math.Min(1.0, 0.32 * f1 * f1 * k), rune ? 1.6 : 1.0);
            }
        }
        return m;
    }

    /// <summary>
    /// Aire: esfera facetada (16 × 10) de radio [radius]; runas en el
    /// ecuador.
    /// </summary>
    public static WallArrays Sphere(double radius, long seed = 1)
    {
        var m = new WallArrays();
        var r = new DartRandom(seed);
        const long lon = 16;
        const long lat = 10;
        DartList<double> p(long i, long j)
        {
            double th = (j * System.Math.PI) / lat;
            double ph = (i * 2 * System.Math.PI) / lon;
            return DartList<double>.Of(new double[]
            {
                System.Math.Sin(th) * System.Math.Cos(ph) * radius,
                System.Math.Cos(th) * radius,
                System.Math.Sin(th) * System.Math.Sin(ph) * radius,
            });
        }
        for (long j = 0; j < lat; j++)
        {
            for (long i = 0; i < lon; i++)
            {
                double eq = System.Math.Abs((j - ((double)lat / 2) + 0.5)) / ((double)lat / 2);
                bool rune = eq < 0.3 && r.NextDouble() < 0.25;
                double a = (0.08 + 0.16 * (1L - eq)) * (rune ? (double)(2.2) : (double)(1L));
                m._quad(p(i, j), p(i + 1, j), p(i + 1, j + 1), p(i, j + 1), a, a, rune ? 1.6 : 1.0);
            }
        }
        return m;
    }

    /// <summary>
    /// Disco plano de radio 1 (marcas en el suelo): centro opaco, borde
    /// suave.
    /// </summary>
    public static WallArrays Disk(long segments)
    {
        var m = new WallArrays();
        m.Pos.AddAll(DartList<double>.Of(new double[] { 0.0, 0.0, 0.0 }));
        m.Nrm.AddAll(DartList<double>.Of(new double[] { 0.0, 1.0, 0.0 }));
        m.Col.AddAll(DartList<double>.Of(new double[] { 1.0, 1.0, 1.0, 0.55 }));
        for (long k = 0; k < segments; k++)
        {
            double t = (k * 2 * System.Math.PI) / segments;
            m.Pos.AddAll(DartList<double>.Of(new double[] { System.Math.Cos(t), 0.0, System.Math.Sin(t) }));
            m.Nrm.AddAll(DartList<double>.Of(new double[] { 0.0, 1.0, 0.0 }));
            m.Col.AddAll(DartList<double>.Of(new double[] { 1.0, 1.0, 1.0, 0.9 }));
        }
        for (long k = 0; k < segments; k++)
        {
            long n = D.Mod((k + 1), segments);
            m.Idx.AddAll(DartList<long>.Of(new long[] { 0L, 1 + n, 1 + k }));
        }
        return m;
    }

    /// <summary>
    /// Anillo plano de radio 1 (el impacto de un hechizo, `combate.md`
    /// §18.31): de [inner] a 1, opaco en el medio de la banda y suave en
    /// los dos bordes.
    /// </summary>
    public static WallArrays FlatRing(long segments, double inner)
    {
        var m = new WallArrays();
        double mid = (1L + inner) / 2L;
        for (long k = 0; k < segments; k++)
        {
            double t = (k * 2 * System.Math.PI) / segments;
            double c = System.Math.Cos(t);
            double s = System.Math.Sin(t);
            foreach (var it1_ in DartList<(double, double)>.Of(new (double, double)[] { (inner, 0.0), (mid, 1.0), (1.0, 0.0) }))
            {
                double r = it1_.Item1;
                double a = it1_.Item2;
                m.Pos.AddAll(DartList<double>.Of(new double[] { c * r, 0.0, s * r }));
                m.Nrm.AddAll(DartList<double>.Of(new double[] { 0.0, 1.0, 0.0 }));
                m.Col.AddAll(DartList<double>.Of(new double[] { 1.0, 1.0, 1.0, a }));
            }
        }
        for (long k = 0; k < segments; k++)
        {
            long a = k * 3;
            long b = (D.Mod((k + 1), segments)) * 3;
            for (long j = 0; j < 2; j++)
            {
                // Las dos caras: se ve desde arriba y desde abajo.
                m.Idx.AddAll(DartList<long>.Of(new long[] { a + j, b + j, a + j + 1, b + j, b + j + 1, a + j + 1 }));
                m.Idx.AddAll(DartList<long>.Of(new long[] { a + j, a + j + 1, b + j, b + j, a + j + 1, b + j + 1 }));
            }
        }
        return m;
    }
}
