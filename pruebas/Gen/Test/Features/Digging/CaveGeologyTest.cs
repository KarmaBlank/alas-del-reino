// Traducido de test/features/digging/cave_geology_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class CaveGeologyTestLib
{

    /// <summary>`cuevas_v3.md` §3: estratos y fracturas desde la semilla.</summary>
    public static void MainOf()
    {
        double sea = new PlanetConfig(seed: 42L).Radius;
        var geo = new CaveGeology(42L, sea);
        // Puntos de prueba repartidos por la cara 0, a 10–60 u del mar.
        DartList<Vector3> points(long n)
        {
            var r = new DartRandom(7L);
            return D.Build(new DartList<Vector3>(), l1_ =>
            {
                for (long i = 0; i < n; i++)
                {
                    l1_.Add(VoxelGrid.Direction(0L, r.NextDouble() * 1.8 - 0.9, r.NextDouble() * 1.8 - 0.9) * (sea + 10L + 50L * r.NextDouble()));
                }
            });
        }
        Comprobar.Test("es determinista por semilla", () =>
        {
            var again = new CaveGeology(42L, sea);
            var other = new CaveGeology(43L, sea);
            long differ = 0;
            foreach (var p in points(200L))
            {
                (double Along, bool Hard, long Layer, double Thickness) a = geo.StratumAt(p.X, p.Y, p.Z);
                (double Along, bool Hard, long Layer, double Thickness) b = again.StratumAt(p.X, p.Y, p.Z);
                Comprobar.Expect(a.Layer, b.Layer);
                Comprobar.Expect(geo.FractureAt(p.X, p.Y, p.Z).Distance, again.FractureAt(p.X, p.Y, p.Z).Distance);
                if (other.StratumAt(p.X, p.Y, p.Z).Layer != a.Layer)
                {
                    differ++;
                }
            }
            Comprobar.Expect(differ, Comprobar.GreaterThan(150L));
        });
        Comprobar.Test("los estratos miden de 2 a 6 u y alternan duros y blandos", () =>
        {
            long hard = 0;
            long n = 0;
            foreach (var p in points(2000L))
            {
                (double Along, bool Hard, long Layer, double Thickness) s = geo.StratumAt(p.X, p.Y, p.Z);
                Comprobar.Expect(s.Thickness, Comprobar.InInclusiveRange(2.0, 6.0));
                Comprobar.Expect(s.Along, Comprobar.InInclusiveRange(0.0, 1.0));
                if (s.Hard)
                {
                    hard++;
                }
                n++;
            }
            Comprobar.Expect((double)hard / n, Comprobar.InInclusiveRange(0.35, 0.65));
        });
        Comprobar.Test("la inclinación de los estratos queda en 0–12°", () =>
        {
            // |∇h| = 1/cos(inclinación): el gradiente completo, en 3D.
            double most = 0.0;
            double sum = 0.0;
            long n = 0;
            foreach (var p in points(3000L))
            {
                // Paso de 2 u: la escala del pliegue (el ruido tiene saltos ínfimos
                // que con pasos chicos dan picos falsos).
                const double e = 2.0;
                double d(Vector3 a)
                {
                    return geo.StrataHeight(p.X + a.X * e, p.Y + a.Y * e, p.Z + a.Z * e) - geo.StrataHeight(p.X - a.X * e, p.Y - a.Y * e, p.Z - a.Z * e);
                }
                double gx = d(Vector3.Create(1.0, 0.0, 0.0));
                double gy = d(Vector3.Create(0.0, 1.0, 0.0));
                double gz = d(Vector3.Create(0.0, 0.0, 1.0));
                double grad = System.Math.Sqrt(gx * gx + gy * gy + gz * gz) / (2L * e);
                double g = System.Math.Sqrt(System.Math.Max(0.0, grad * grad - 1L));
                double deg = (System.Math.Atan(g) * 180L) / System.Math.PI;
                most = System.Math.Max(most, deg);
                sum += deg;
                n++;
            }
            D.Print($"inclinación: máx {D.ToStringAsFixed(most, 1L)}°, media {D.ToStringAsFixed((sum / n), 1L)}°");
            Comprobar.Expect(most, Comprobar.LessThanOrEqualTo(CaveGeology.MaxDip));
            Comprobar.Expect(sum / n, Comprobar.GreaterThan(1.5));
            // no todo plano
        });
        Comprobar.Test("hay 2–3 familias de fracturas verticales a 8–30 u", () =>
        {
            Comprobar.Expect(geo.Families.Length, Comprobar.InInclusiveRange(2L, 3L));
            foreach (((double, double, double) E1, (double, double, double) E2, (double, double, double) Pole, double Presence, double Spacing) f in geo.Families)
            {
                Comprobar.Expect(f.Spacing, Comprobar.InInclusiveRange(8.0, 30.0));
            }
            // Verticales: subir 20 u casi no corre la distancia al plano.
            double worst = 0.0;
            foreach (var p in points(500L))
            {
                (double Distance, long Family) a = geo.FractureAt(p.X, p.Y, p.Z);
                var q = p.Normalized() * (p.Length + 20L);
                (double Distance, long Family) b = geo.FractureAt(q.X, q.Y, q.Z);
                if (a.Family == b.Family)
                {
                    worst = System.Math.Max(worst, System.Math.Abs((a.Distance - b.Distance)));
                }
            }
            Comprobar.Expect(worst, Comprobar.LessThan(1.0));
            // Cortadas: no cruzan todo (no una cuadrícula), pero hay en casi todas
            // partes a menos de una separación.
            long none = 0;
            long near = 0;
            foreach (var p in points(3000L))
            {
                double d = geo.FractureAt(p.X, p.Y, p.Z).Distance;
                if (d >= CaveGeology.NoFracture)
                {
                    none++;
                }
                if (d < 1L)
                {
                    near++;
                }
            }
            Comprobar.Expect((double)none / 3000, Comprobar.LessThan(0.1));
            Comprobar.Expect((double)near / 3000, Comprobar.InInclusiveRange(0.03, 0.3));
        });
        Comprobar.Test("una familia manda y las otras son ralas, en tramos", () =>
        {
            var near = DartList<long>.Filled(geo.Families.Length, 0L);
            foreach (var p in points(6000L))
            {
                (double Distance, long Family) f = geo.FractureAt(p.X, p.Y, p.Z);
                if (f.Distance < 1L)
                {
                    near[f.Family]++;
                }
            }
            for (long i = 1; i < near.Length; i++)
            {
                Comprobar.Expect(near[0], Comprobar.GreaterThan(near[i] * 2));
            }
            Comprobar.Expect(((((double, double, double) E1, (double, double, double) E2, (double, double, double) Pole, double Presence, double Spacing))(object)geo.Families.First).Spacing, Comprobar.LessThanOrEqualTo(CaveGeology.MainMaxSpacing));
        });
        // Corre ~1,3 µs solo; el umbral deja margen para la carga de correr
        // toda la carpeta en paralelo.
        Comprobar.Test("es barato: menos de 3 µs por consulta", () =>
        {
            var ps = points(20000L);
            foreach (var p in ps.Take(2000L))
            {
                geo.StratumAt(p.X, p.Y, p.Z);
                geo.FractureAt(p.X, p.Y, p.Z);
            }
            var sw = new DartStopwatch();
            sw.Start();
            double acc = 0.0;
            foreach (var p in ps)
            {
                acc += geo.StratumAt(p.X, p.Y, p.Z).Along;
                acc += geo.FractureAt(p.X, p.Y, p.Z).Distance;
            }
            double us = (double)sw.ElapsedMicroseconds / ps.Length;
            D.Print($"geología: {D.ToStringAsFixed(us, 2L)} µs por punto (estrato + fractura) {D.S(acc)}");
            Comprobar.Expect(us, Comprobar.LessThan(3.0));
        });
    }
}
