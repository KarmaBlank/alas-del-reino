// Traducido de test/features/digging/vadose_canyon_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class VadoseCanyonTestLib
{

    /// <summary>`cuevas_v3.md` §4 y §7, etapa 3: el cañón vadoso y la cerradura.</summary>
    public static void MainOf()
    {
        const double sea = 12500.0;
        var geo = new CaveGeology(42L, sea);
        var o = (D.Also(Vector3.Create(1.0, 0.12, -0.3), o1_ => { o1_.Normalize(); })) * (sea - 25L);
        var gal = new PhreaticGallery(geo, o.X, o.Y, o.Z);
        var can = new VadoseCanyon(gal);
        var key = new KeyholeCave(gal, can);
        var e1 = Vector3.Create(gal.E1.Item1, gal.E1.Item2, gal.E1.Item3);
        var e2 = Vector3.Create(gal.E2.Item1, gal.E2.Item2, gal.E2.Item3);
        var n = Vector3.Create(gal.Normal.Item1, gal.Normal.Item2, gal.Normal.Item3);
        var dir = (e1 * gal.Dir.Item1) + (e2 * gal.Dir.Item2);
        var side = (e1 * (-gal.Dir.Item2)) + (e2 * gal.Dir.Item1);
        // El punto a [a] a lo largo, [b] de costado y [t] desde el techo.
        Vector3 at(double a, double b, double t)
        {
            var p = o + (dir * a) + (side * b);
            for (long i = 0; i < 2; i++)
            {
                p = p + (n * (gal.Ceiling + t - geo.StrataHeight(p.X, p.Y, p.Z)));
            }
            return p;
        }
        Comprobar.Test("las medidas del spec: 0,8–2 u de ancho, 3–6 u bajo el tubo", () =>
        {
            Comprobar.Expect(can.HalfWidth, Comprobar.InInclusiveRange(0.4, 1.0));
            Comprobar.Expect(can.Depth, Comprobar.InInclusiveRange(3.0, 6.0));
            Comprobar.Expect(can.Amplitude, Comprobar.GreaterThanOrEqualTo(1.0));
        });
        Comprobar.Test("cerradura: el cañón abre el piso del tubo y baja hasta el fondo", () =>
        {
            long through = 0;
            long n2 = 0;
            for (double aLoop = -30.0; aLoop <= 30L; aLoop += 3L)
            {
                double a = aLoop;
                n2++;
                bool airAt(double t)
                {
                    for (double b = -5.0; b < 5L; b += 0.05)
                    {
                        var p = at(a, gal.MeanderAt(a) + b, t);
                        if (key.Distance(p.X, p.Y, p.Z) < 0L)
                        {
                            return true;
                        }
                    }
                    return false;
                }
                // Bajo el piso de sedimento hay aire (el cañón lo abrió), y también
                // casi en el fondo; y en el tubo, sobre el piso.
                if (airAt(gal.FloorAt(a) + 0.3) && airAt(gal.FloorAt(a) - 0.5) && airAt(can.FloorAt(a) + 0.3))
                {
                    through++;
                }
            }
            Comprobar.Expect(through, n2);
        });
        Comprobar.Test("el cañón es angosto: a media altura, el aire mide 0,6–2,6 u", () =>
        {
            for (double a = -20.0; a <= 20L; a += 4L)
            {
                double t = (gal.FloorAt(a) + can.FloorAt(a)) / 2L;
                double first = DartDouble.Nan;
                double last = DartDouble.Nan;
                for (double b = -8.0; b < 8L; b += 0.02)
                {
                    var p = at(a, gal.MeanderAt(a) + b, t);
                    if (can.Distance(p.X, p.Y, p.Z) < 0L)
                    {
                        if (double.IsNaN(first))
                        {
                            first = b;
                        }
                        last = b;
                    }
                }
                Comprobar.Expect(double.IsNaN(first), Comprobar.IsFalse, reason: $"a={D.S(a)}");
                Comprobar.Expect(last - first, Comprobar.InInclusiveRange(0.6, 2.6), reason: $"a={D.S(a)}");
            }
        });
        Comprobar.Test("serpentea y migra con la profundidad", () =>
        {
            double centre(double a, double t)
            {
                double sum = 0.0;
                long k = 0;
                for (double b = -8.0; b < 8L; b += 0.05)
                {
                    var p = at(a, gal.MeanderAt(a) + b, t);
                    if (can.Distance(p.X, p.Y, p.Z) < 0L)
                    {
                        sum += b;
                        k++;
                    }
                }
                return (k == 0) ? DartDouble.Nan : sum / k;
            }
            double lo = DartDouble.Infinity;
            double hi = -DartDouble.Infinity;
            double moved = 0.0;
            long m = 0;
            for (double a = -30.0; a <= 30L; a += 1L)
            {
                double low = centre(a, can.FloorAt(a) + 0.3);
                double top = centre(a, gal.FloorAt(a) - 0.3);
                if (double.IsNaN(low) || double.IsNaN(top))
                {
                    continue;
                }
                lo = System.Math.Min(lo, low);
                hi = System.Math.Max(hi, low);
                moved += System.Math.Abs((top - low));
                m++;
            }
            // Serpentea: el fondo va de lado a lado ≥ 2 u.
            Comprobar.Expect(hi - lo, Comprobar.GreaterThanOrEqualTo(2.0));
            // Migra: arriba y abajo no están uno sobre el otro.
            Comprobar.Expect(moved / m, Comprobar.GreaterThan(0.1));
        });
        Comprobar.Test("es un SDF: |∇| entre 0,9 y 1,1 en el 99 % cerca de la pared", () =>
        {
            var r = new DartRandom(5L);
            long ok = 0;
            long cnt = 0;
            // Paso chico: con uno de 0,01 la diferencia cruza las aristas de
            // las uniones (nichos, tubo y cañón) y mide de menos.
            const double e = 0.002;
            double d(Vector3 p)
            {
                return key.Distance(p.X, p.Y, p.Z);
            }
            while (cnt < 12000)
            {
                double a = r.NextDouble() * 70L - 35L;
                var p = at(a, gal.MeanderAt(a) + r.NextDouble() * 10L - 5L, can.FloorAt(a) - 1L + r.NextDouble() * ((-can.FloorAt(a)) + 2L));
                double v = d(p);
                if (System.Math.Abs(v) > 3L)
                {
                    continue;
                }
                double g = Vector3.Create(d(p + Vector3.Create(e, 0.0, 0.0)) - d(p - Vector3.Create(e, 0.0, 0.0)), d(p + Vector3.Create(0.0, e, 0.0)) - d(p - Vector3.Create(0.0, e, 0.0)), d(p + Vector3.Create(0.0, 0.0, e)) - d(p - Vector3.Create(0.0, 0.0, e))).Length / (2L * e);
                if (g >= 0.9 && g <= 1.1)
                {
                    ok++;
                }
                cnt++;
            }
            D.Print($"|∇| en rango: {D.ToStringAsFixed(((double)(100 * ok) / cnt), 2L)} %");
            Comprobar.Expect((double)ok / cnt, Comprobar.GreaterThanOrEqualTo(0.99));
        });
        Comprobar.Test("costo por punto", () =>
        {
            var r = new DartRandom(9L);
            var ps = D.Build(new DartList<Vector3>(), l2_ =>
            {
                for (long i = 0; i < 20000; i++)
                {
                    l2_.Add(at(r.NextDouble() * 70L - 35L, r.NextDouble() * 8L - 4L, (-r.NextDouble()) * 10L));
                }
            });
            foreach (var p in ps.Take(2000L))
            {
                key.Distance(p.X, p.Y, p.Z);
            }
            var sw = new DartStopwatch();
            sw.Start();
            double acc = 0.0;
            foreach (var p in ps)
            {
                acc += key.Distance(p.X, p.Y, p.Z);
            }
            double us = (double)sw.ElapsedMicroseconds / ps.Length;
            D.Print($"cerradura: {D.ToStringAsFixed(us, 2L)} µs por punto ({D.S(acc)})");
            Comprobar.Expect(us, Comprobar.LessThan(6L));
        });
    }
}
