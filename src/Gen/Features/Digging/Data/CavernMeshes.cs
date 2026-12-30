// Traducido de features/digging/data/cavern_meshes.dart.
#nullable disable
namespace Worldloom.Features.Digging.Data;


/// <summary>Una malla suelta (arreglos planos, sin motor): colores de a 4.</summary>
public partial class CavernMesh
{
    /// <summary>Lo demás va relativo a este punto (para encogerla al borrarse).</summary>
    public readonly Vector3 Origin;
    public readonly float[] Positions;
    public readonly float[] Normals;
    public readonly float[] Colors;
    public readonly float[] Uvs;
    public readonly uint[] Indices;

    public CavernMesh(Vector3 origin, float[] positions, float[] normals, float[] colors, float[] uvs, uint[] indices)
    {
        this.Origin = origin;
        this.Positions = positions;
        this.Normals = normals;
        this.Colors = colors;
        this.Uvs = uvs;
        this.Indices = indices;
    }
}

/// <summary>Las mallas de la poza y la cascada de una caverna (`picar.md` §15.3).</summary>
public static partial class CavernMeshes
{
    /// <summary>
    /// La cascada de la caverna mide unas pocas u (4–8): las bandas de
    /// `waterfall.fmat` (pensadas para cascadas de decenas de u) corren así
    /// a buen ritmo.
    /// </summary>
    public const double FallUvScale = 6.0;
    /// <summary>Lados y anillos del disco de la poza.</summary>
    public const long PoolSides = 32;
    /// <summary>Lados y anillos del disco de la poza.</summary>
    public const long PoolRings = 4;
    /// <summary>Columnas de cada lámina de la cascada.</summary>
    public const long FallColumns = 5;
    /// <summary>
    /// La cascada es más angosta arriba (sale de la grieta) y se abre al
    /// caer: × el ancho, arriba y abajo.
    /// </summary>
    public const double FallTopWidth = 0.5;
    /// <summary>
    /// La cascada es más angosta arriba (sale de la grieta) y se abre al
    /// caer: × el ancho, arriba y abajo.
    /// </summary>
    public const double FallFootWidth = 1.8;
    /// <summary>Lo que se corre al azar cada borde, por fila (× el ancho).</summary>
    public const double FallEdgeJitter = 0.24;
    /// <summary>Nubes de niebla y salpicaduras al pie.</summary>
    public const long MistCards = 3;
    /// <summary>Nubes de niebla y salpicaduras al pie.</summary>
    public const long Splashes = 7;

    /// <summary>
    /// La poza: un disco de [poolSides] lados y [poolRings] anillos para
    /// `lake.fmat`. uv = el punto en el plano de la poza (÷ [caveWaterSpan]); color: r
    /// = radio / 8, g y b = el pie de la cascada en el plano (/ 8 × ½ + ½),
    /// a = distancia al centro / radio (0 al medio, 1 en la orilla).
    /// </summary>
    public static CavernMesh Pool(CavernDecor d)
    {
        (Vector3 Center, double Radius) p = d.Pool.Value;
        var up = p.Center.Normalized();
        var (e1, e2) = CavernDecor.Axes(up);
        double fx = 0.0;
        double fz = 0.0;
        if (d.Fall.IsNotEmpty)
        {
            var f = ((Vector3)(object)d.Fall.Last) - p.Center;
            fx = f.Dot(e1);
            fz = f.Dot(e2);
        }
        DartList<double> pos = new DartList<double>();
        DartList<double> nor = new DartList<double>();
        DartList<double> col = new DartList<double>();
        DartList<double> uv = new DartList<double>();
        void vertex(double x, double z)
        {
            var v = (e1 * x) + (e2 * z);
            pos.AddAll(DartList<double>.Of(new double[] { v.X, v.Y, v.Z }));
            nor.AddAll(DartList<double>.Of(new double[] { up.X, up.Y, up.Z }));
            col.AddAll(DartList<double>.Of(new double[]
            {
                p.Radius / 8L,
                (fx / 16L) + 0.5,
                (fz / 16L) + 0.5,
                System.Math.Sqrt(x * x + z * z) / p.Radius,
            }));
            uv.AddAll(DartList<double>.Of(new double[] { x / CaveFieldLib.CaveWaterSpan, z / CaveFieldLib.CaveWaterSpan }));
        }
        vertex(0.0, 0.0);
        for (long k = 1; k <= PoolRings; k++)
        {
            double rho = (p.Radius * k) / PoolRings;
            for (long i = 0; i < PoolSides; i++)
            {
                double a = (i * 2 * System.Math.PI) / PoolSides;
                vertex(System.Math.Cos(a) * rho, System.Math.Sin(a) * rho);
            }
        }
        DartList<long> idx = new DartList<long>();
        long at(long ring, long i)
        {
            return (ring == 0) ? 0L : 1 + (ring - 1) * PoolSides + (D.Mod(i, PoolSides));
        }
        for (long i = 0; i < PoolSides; i++)
        {
            idx.AddAll(DartList<long>.Of(new long[] { 0L, at(1L, i), at(1L, i + 1) }));
        }
        for (long k = 1; k < PoolRings; k++)
        {
            for (long i = 0; i < PoolSides; i++)
            {
                long a = at(k, i);
                long b = at(k, i + 1);
                long c = at(k + 1, i + 1);
                long e = at(k + 1, i);
                idx.AddAll(DartList<long>.Of(new long[] { a, e, c, a, c, b }));
            }
        }
        return new CavernMesh(p.Center, DartTyped.Float32ListFromList(pos), DartTyped.Float32ListFromList(nor), DartTyped.Float32ListFromList(col), DartTyped.Float32ListFromList(uv), DartTyped.Uint32ListFromList(idx));
    }

    /// <summary>
    /// La cascada: dos láminas curvas (la de atrás más angosta, para que
    /// tenga cuerpo) que se abren al caer, con el borde irregular; al pie,
    /// [mistCards] tarjetas cruzadas de niebla y [splashes] salpicaduras
    /// chicas en un anillo (color.g = 1, como `waterfall.fmat`; color.b =
    /// la fase de cada una).
    /// </summary>
    public static CavernMesh Fall(CavernDecor d)
    {
        var pts = d.Fall;
        var foot = ((Vector3)(object)pts.Last);
        var up = foot.Normalized();
        var hall = d.Hall.Center;
        var rnd = new DartRandom(CavernDecor.HashOf(hall) ^ 0x5A17);
        double w = d.FallWidth;
        DartList<double> pos = new DartList<double>();
        DartList<double> nor = new DartList<double>();
        DartList<double> col = new DartList<double>();
        DartList<double> uv = new DartList<double>();
        DartList<long> idx = new DartList<long>();
        long count = 0;
        void vertex(Vector3 p, Vector3 n, double g, double b, double u, double v)
        {
            var q = p - foot;
            pos.AddAll(DartList<double>.Of(new double[] { q.X, q.Y, q.Z }));
            nor.AddAll(DartList<double>.Of(new double[] { n.X, n.Y, n.Z }));
            col.AddAll(DartList<double>.Of(new double[] { 1.0, g, b, 1.0 }));
            uv.AddAll(DartList<double>.Of(new double[] { u, v }));
            count++;
        }
        // Hacia el centro de la sala (la cara que se ve).
        var inward = (hall - foot);
        inward.Sub(up * (hall - foot).Dot(up));
        if (inward.Length2 < 1e-8)
        {
            inward.SetFrom(CavernDecor.Axes(up).Item1);
        }
        inward.Normalize();
        var side = inward.Cross(up);
        side.Normalize();
        // El borde de cada lado, corrido al azar y suavizado entre filas.
        DartList<double> left = new DartList<double>();
        DartList<double> right = new DartList<double>();
        double l = 0.0;
        double r = 0.0;
        for (long i = 0; i < pts.Length; i++)
        {
            l = l * 0.5 + (rnd.NextDouble() * 2L - 1L) * FallEdgeJitter * 0.5;
            r = r * 0.5 + (rnd.NextDouble() * 2L - 1L) * FallEdgeJitter * 0.5;
            left.Add((i == 0) ? 0.0 : l);
            right.Add((i == 0) ? 0.0 : r);
        }
        foreach (var it1_ in DartList<(long, double, double, double)>.Unmodifiable(new (long, double, double, double)[]
        {
            (0L, 1.0, 0.0, 0.0),
            (1L, 0.7, 0.14, 3.7),
        }))
        {
            long sheet = it1_.Item1;
            double scale = it1_.Item2;
            double back = it1_.Item3;
            double vShift = it1_.Item4;
            double along = 0.0;
            DartList<long> rows = new DartList<long>();
            for (long i = 0; i < pts.Length; i++)
            {
                var c = pts[i];
                if (i > 0)
                {
                    along += (c - pts[i - 1]).Length;
                }
                double f = (double)i / (pts.Length - 1);
                double half = w * 0.5 * scale * (FallTopWidth + (FallFootWidth - FallTopWidth) * D.Pow(f, 0.8));
                // Abajo la lámina se adelanta un poco (el agua se abre al caer).
                var spill = inward * (0.22 * f * f - back);
                rows.Add(count);
                for (long k = 0; k < FallColumns; k++)
                {
                    double across = (double)k / (FallColumns - 1);
                    double edge = (sheet == 0) ? ((k == 0) ? -left[i] : ((k == (FallColumns - 1)) ? right[i] : 0.0)) : 0.0;
                    double x = (across - 0.5) * 2L * half + edge * w;
                    // Curva: el medio, más adelante que los bordes.
                    double bulge = 0.1 * w * System.Math.Sin(across * System.Math.PI);
                    vertex(c + (side * x) + (inward * bulge) + spill, inward, 0.0, 0.0, across, (along + vShift) * FallUvScale);
                }
            }
            for (long i = 0; i < rows.Length - 1; i++)
            {
                for (long k = 0; k < FallColumns - 1; k++)
                {
                    long a = rows[i] + k;
                    long b = rows[i] + k + 1;
                    long c = rows[i + 1] + k + 1;
                    long e = rows[i + 1] + k;
                    idx.AddAll(DartList<long>.Of(new long[] { a, b, c, a, c, e }));
                }
            }
        }
        void card(Vector3 center, Vector3 s, double size2, double seed)
        {
            long first = count;
            foreach (var it2_ in DartList<(double, double)>.Unmodifiable(new (double, double)[]
            {
                (0.0, 0.0),
                (1.0, 0.0),
                (1.0, 1.0),
                (0.0, 1.0),
            }))
            {
                double u = it2_.Item1;
                double v = it2_.Item2;
                vertex(center + (s * ((u - 0.5) * 2L * size2)) + (up * ((v - 0.5) * size2)), up, 1.0, seed, u, v);
            }
            idx.AddAll(DartList<long>.Of(new long[] { first, first + 1, first + 2, first, first + 2, first + 3 }));
        }
        // Niebla al pie: tarjetas cruzadas, del ancho de la cascada abajo.
        double size = w * FallFootWidth * 0.95;
        var (t1, _) = CavernDecor.Axes(up);
        for (long k = 0; k < MistCards; k++)
        {
            var s = Quaternion.AxisAngle(up, (k * System.Math.PI) / MistCards).Rotated(t1);
            card(foot + (up * (size * 0.3)), s, size, (double)k / MistCards);
        }
        // Salpicaduras: puffs chicos en un anillo, a distintas alturas.
        for (long k = 0; k < Splashes; k++)
        {
            double a = ((k + rnd.NextDouble() * 0.6) * 2L * System.Math.PI) / Splashes;
            var @out = (side * System.Math.Cos(a)) + (inward * System.Math.Sin(a));
            double ring = w * (0.55 + 0.45 * rnd.NextDouble());
            double puff = w * (0.18 + 0.16 * rnd.NextDouble());
            double lift = w * (0.05 + 0.5 * rnd.NextDouble());
            var face = up.Cross(@out);
            face.Normalize();
            card(foot + (@out * ring) + (up * lift), face, puff, rnd.NextDouble());
        }
        return new CavernMesh(foot, DartTyped.Float32ListFromList(pos), DartTyped.Float32ListFromList(nor), DartTyped.Float32ListFromList(col), DartTyped.Float32ListFromList(uv), DartTyped.Uint32ListFromList(idx));
    }
}
