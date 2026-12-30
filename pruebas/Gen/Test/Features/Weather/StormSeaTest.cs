// Traducido de test/features/weather/storm_sea_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Weather;

public static partial class StormSeaTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("con calma, el mar de siempre", () =>
        {
            var w = SeaWaves.Calm();
            for (long i = 0; i < w.Waves.Length; i++)
            {
                Comprobar.Expect(w.AmplitudeOf(i), w.Waves[i].Amplitude);
            }
        });
        Comprobar.Test("con tormenta las olas crecen, las largas mucho más", () =>
        {
            var w = SeaWaves.Calm();
            double calm = w.MaxHeight;
            w.Storm = 1.0;
            Comprobar.Expect(w.MaxHeight, Comprobar.GreaterThan(calm * 1.8));
            Comprobar.Expect(w.MaxHeight, Comprobar.LessThan(2.5));
            // ~7 viajeros: grande, no absurdo
            double first = w.AmplitudeOf(0L) / w.Waves[0].Amplitude;
            double last = w.AmplitudeOf(7L) / w.Waves[7].Amplitude;
            Comprobar.Expect(first, Comprobar.GreaterThan(last));
        });
        Comprobar.Test("flotar sigue al dibujo: la altura usa las amplitudes del clima", () =>
        {
            var w = SeaWaves.Calm();
            var p = Vector3.Create(12500.0, 3.0, 7.0);
            double calm = 0.0;
            double storm = 0.0;
            for (double t = 0.0; t < 60L; t += 0.37)
            {
                calm += System.Math.Abs(w.Height(p, t));
            }
            w.Storm = 1.0;
            for (double t = 0.0; t < 60L; t += 0.37)
            {
                storm += System.Math.Abs(w.Height(p, t));
            }
            Comprobar.Expect(storm, Comprobar.GreaterThan(calm * 1.6));
        });
        Comprobar.Group("olas de mar abierto (water.md §19)", () =>
        {
            // El agua de un punto quieto y a dónde la lleva la ola: lo mismo que
            // hace el vértice de `water.fmat`.
            (Vector3, double) moved(SeaWaves w, Vector3 p, double t, double calm, double open)
            {
                var up = p.Normalized();
                var at = p.Clone();
                double h = 0.0;
                for (long i = 0; i < SeaWaves.Count; i++)
                {
                    var v = w.Waves[i];
                    var d = v.Direction;
                    double a = v.K * d.Dot(p) - v.Omega * t + v.Phase;
                    double big = w.OpenAmplitudeOf(i);
                    h += calm * (w.AmplitudeOf(i) * (1L - open) + big * open) * System.Math.Sin(a);
                    at.Add((d - (up * d.Dot(up))) * (calm * ((w.CoastSlide / v.K) * (1L - open) + big * w.OpenSlide * open) * System.Math.Cos(a)));
                }
                return (at, h);
            }
            Comprobar.Test("lo que flota está donde se dibuja el agua (< 0,02 u)", () =>
            {
                var w = SeaWaves.Calm();
                var r = new DartRandom(4L);
                foreach (double storm in DartList<double>.Of(new double[] { 0.0, 1.0 }))
                {
                    w.Storm = storm;
                    double worst = 0.0;
                    for (long n = 0; n < 4000; n++)
                    {
                        var d = Vector3.Create(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5);
                        d.Normalize();
                        double open = D.IsEven(n) ? 1.0 : r.NextDouble();
                        double calm = ((D.Mod(n, 3)) == 0) ? r.NextDouble() : 1.0;
                        double t = r.NextDouble() * 500L;
                        var (at, h) = moved(w, d * 12500.0, t, calm, open);
                        double f = w.Surface(at, t, calm: calm, open: open);
                        worst = System.Math.Max(worst, System.Math.Abs((f - h)));
                    }
                    Comprobar.Expect(worst, Comprobar.LessThan(0.02), reason: $"tormenta {D.S(storm)}");
                }
            });
            Comprobar.Test("más altas que en la costa, y la cresta junta el agua", () =>
            {
                var w = SeaWaves.Calm();
                var r = new DartRandom(9L);
                double coast = 0.0;
                double open = 0.0;
                double highest = 0.0;
                for (long n = 0; n < 6000; n++)
                {
                    var d = Vector3.Create(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5);
                    d.Normalize();
                    double t = r.NextDouble() * 500L;
                    coast += System.Math.Abs(w.Surface(d * 12500.0, t));
                    double h = w.Surface(d * 12500.0, t, open: 1.0);
                    open += System.Math.Abs(h);
                    highest = System.Math.Max(highest, h);
                }
                Comprobar.Expect(open, Comprobar.GreaterThan(coast * 1.7));
                Comprobar.Expect(highest, Comprobar.LessThan(2.7));
                // Crestas afiladas: con el corrimiento, el agua pasa más tiempo abajo
                // del nivel que arriba.
                long below = 0;
                for (long n = 0; n < 6000; n++)
                {
                    var d = Vector3.Create(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5);
                    d.Normalize();
                    if (w.Surface(d * 12500.0, n * 0.7, open: 1.0) < 0L)
                    {
                        below++;
                    }
                }
                Comprobar.Expect(below, Comprobar.GreaterThan(3150L));
            });
            Comprobar.Test("en lo bajo no hay olas de mar abierto", () =>
            {
                Comprobar.Expect(SeaWaves.OpenAt(0.0), 0L);
                Comprobar.Expect(SeaWaves.OpenAt(5.0), 0L);
                Comprobar.Expect(SeaWaves.OpenAt(14.0), 1L);
                var w = SeaWaves.Calm();
                Comprobar.Expect(w.Surface(Vector3.Create(12500.0, 0.0, 0.0), 3.0, calm: 0.0, open: 1.0), 0L);
            });
        });
    }
}
