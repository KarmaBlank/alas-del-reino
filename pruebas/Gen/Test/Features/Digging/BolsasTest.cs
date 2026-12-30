// Traducido de test/features/digging/bolsas_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class BolsasTestLib
{

    /// <summary>
    /// Minería simple (`picar.md` §15.2): bolsas de mena en cada trozo, para
    /// no andar minando horas.
    /// </summary>
    public static void MainOf()
    {
        const double r0 = 12500.0;
        double depthOf(double x, double y, double z)
        {
            return r0 - System.Math.Sqrt(x * x + y * y + z * z);
        }
        // El marco de una parcela de 16 × 16 u en la dirección [d].
        (Vector3, Vector3, Vector3) frame(Vector3 d)
        {
            var up = d.Normalized();
            Vector3 helper = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
            var e1 = up.Cross(helper);
            e1.Normalize();
            var e2 = up.Cross(e1);
            e2.Normalize();
            return (up, e1, e2);
        }
        // Las bolsas con mena cuyo centro cae en la parcela de [d], entre 0,9
        // y 6 u de hondura.
        DartList<(DigMaterial Ore, double R, double X, double Y, double Z)> parcel(long seed, Vector3 d)
        {
            var (up, e1, e2) = frame(d);
            var c = up * (r0 - 3.5);
            const double half = 8.0;
            // La caja que encierra la parcela (con su hondura) en celdas.
            var lo = Vector3.All(DartDouble.Infinity);
            var hi = Vector3.All(-DartDouble.Infinity);
            foreach (double a in DartList<double>.Of(new double[] { -half, half }))
            {
                foreach (double b in DartList<double>.Of(new double[] { -half, half }))
                {
                    foreach (double h in DartList<double>.Of(new double[] { -3.0, 3.0 }))
                    {
                        var p = c + (e1 * a) + (e2 * b) + (up * h);
                        Vector3.Min(lo, p, lo);
                        Vector3.Max(hi, p, hi);
                    }
                }
            }
            long cell(double v)
            {
                return D.Floor((v / DigOres.PocketCell));
            }
            DartList<(DigMaterial Ore, double R, double X, double Y, double Z)> @out = new DartList<(DigMaterial Ore, double R, double X, double Y, double Z)>();
            for (long i = cell(lo.X); i <= cell(hi.X); i++)
            {
                for (long j = cell(lo.Y); j <= cell(hi.Y); j++)
                {
                    for (long k = cell(lo.Z); k <= cell(hi.Z); k++)
                    {
                        foreach ((DigMaterial Ore, double R, double X, double Y, double Z) p in DigOres.PocketsOf(seed, i, j, k, depthOf))
                        {
                            var v = Vector3.Create(p.X, p.Y, p.Z) - c;
                            double dep = depthOf(p.X, p.Y, p.Z);
                            if (System.Math.Abs(v.Dot(e1)) <= half && System.Math.Abs(v.Dot(e2)) <= half && dep >= 0.9 && dep <= 6L)
                            {
                                @out.Add(p);
                            }
                        }
                    }
                }
            }
            return @out;
        }
        Vector3 randomDir(DartRandom r)
        {
            while (true)
            {
                var v = Vector3.Create(r.NextDouble() * 2L - 1L, r.NextDouble() * 2L - 1L, r.NextDouble() * 2L - 1L);
                if (v.Length2 > 0.05 && v.Length2 < 1L)
                {
                    return v.Normalized();
                }
            }
        }
        Comprobar.Test("igual por semilla", () =>
        {
            var d = Vector3.Create(0.3, 0.8, 0.5).Normalized();
            Comprobar.Expect(parcel(4L, d).Map(((DigMaterial Ore, double R, double X, double Y, double Z) p) => (p.X, p.Ore)).ToList(), parcel(4L, d).Map(((DigMaterial Ore, double R, double X, double Y, double Z) p) => (p.X, p.Ore)).ToList());
        });
        Comprobar.Test("la tabla: nada arriba de 0,9 u; hierro y cristal desde 2 u", () =>
        {
            for (long k = 0; k < 200; k++)
            {
                double roll = (double)k / 200;
                Comprobar.Expect(DigOres.PocketOre(0.5, roll), Comprobar.IsNull);
                Comprobar.Expect(DigOres.PocketOre(1.5, roll), Comprobar.AnyOf(Comprobar.IsNull, DigMaterial.Copper));
            }
        });
        Comprobar.Test("cada parcela de 16 × 16 u tiene sus bolsas (§15.2)", () =>
        {
            var r = new DartRandom(11L);
            long total = 0;
            long least = D.Shl(1L, 30);
            var kinds = new DartMap<DigMaterial, long>();
            const long n = 40;
            for (long k = 0; k < n; k++)
            {
                var ps = parcel(1 + k, randomDir(r));
                total += ps.Length;
                least = System.Math.Min(least, ps.Length);
                foreach ((DigMaterial Ore, double R, double X, double Y, double Z) p in ps)
                {
                    kinds[p.Ore] = (kinds.Get(p.Ore) ?? 0) + 1;
                }
            }
            double mean = (double)total / n;
            Comprobar.Expect(least, Comprobar.GreaterThanOrEqualTo(8L), reason: $"promedio {D.S(mean)}");
            Comprobar.Expect(mean, Comprobar.InInclusiveRange(12L, 18L));
            Comprobar.Expect((double)kinds.Get(DigMaterial.Copper).Value / n, Comprobar.GreaterThan(6L));
            Comprobar.Expect((double)kinds.Get(DigMaterial.Iron).Value / n, Comprobar.GreaterThan(3.5));
            Comprobar.Expect((double)kinds.Get(DigMaterial.Crystal).Value / n, Comprobar.GreaterThan(1.2));
        });
        Comprobar.Test(("un pozo de 2 u de ancho y 4 u de hondo en cualquier lado suele " + "dar con una mena"), () =>
        {
            var r = new DartRandom(5L);
            long hits = 0;
            const long n = 60;
            for (long k = 0; k < n; k++)
            {
                var (up, e1, e2) = frame(randomDir(r));
                var c = (up * r0) + (e1 * (r.NextDouble() * 8L)) + (e2 * (r.NextDouble() * 8L));
                // Lo que deja al aire un pozo de 2 u de ancho: el centro y dos
                // anillos de 8 puntos a 0,5 y 1 u.
                var ring = DartList<(double, double)>.Of(new (double, double)[] { (0.0, 0.0) });
                foreach (double rr in DartList<double>.Unmodifiable(new double[] { 0.5, 1.0 }))
                {
                    for (long q = 0; q < 8; q++)
                    {
                        double a = (q * System.Math.PI) / 4L;
                        ring.Add((rr * System.Math.Cos(a), rr * System.Math.Sin(a)));
                    }
                }
                bool found = false;
                for (double dep = 0.9; dep <= 4L && (!found); dep += 0.15)
                {
                    foreach (var it1_ in ring)
                    {
                        double a = it1_.Item1;
                        double b = it1_.Item2;
                        var p = c - (up * dep) + (e1 * a) + (e2 * b);
                        if (DigOres.At(3 + k, p.X, p.Y, p.Z, dep) is not null)
                        {
                            found = true;
                            break;
                        }
                    }
                }
                if (found)
                {
                    hits++;
                }
            }
            Comprobar.Expect((double)hits / n, Comprobar.GreaterThanOrEqualTo(0.65), reason: $"{hits} de {n}");
        });
    }
}
