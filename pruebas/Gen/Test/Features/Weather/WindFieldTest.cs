// Traducido de test/features/weather/wind_field_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Weather;

public static partial class WindFieldTestLib
{

    public static void MainOf()
    {
        var here = Vector3.Create(12500.0, 0.0, 0.0);
        // Cuántos segundos de [seconds] hay ráfaga (> 0,1) en [p] con [base].
        double gustyShare(Vector3 p, double @base, double seconds = 6000.0)
        {
            long on = 0;
            long n = 0;
            for (double t = 0.0; t < seconds; t += 0.5, n++)
            {
                if (WindField.GustAt(p, t, @base) > 0.1)
                {
                    on++;
                }
            }
            return (double)on / n;
        }
        Comprobar.Test("pocas ráfagas en calma (§11.7); seguidas en tormenta", () =>
        {
            double calm = gustyShare(here, 0.0);
            double breeze = gustyShare(here, 0.3);
            double storm = gustyShare(here, 1.0);
            Comprobar.Expect(calm, Comprobar.LessThan(0.1));
            Comprobar.Expect(calm, Comprobar.GreaterThan(0.01));
            Comprobar.Expect(breeze, Comprobar.GreaterThan(calm));
            Comprobar.Expect(storm, Comprobar.GreaterThan(breeze * 2L));
            Comprobar.Expect(storm, Comprobar.GreaterThan(0.2));
        });
        Comprobar.Test("con mal tiempo, más fuertes", () =>
        {
            double strongest(double @base)
            {
                double best = 0.0;
                for (double t = 0.0; t < 3000L; t += 0.25)
                {
                    double g = WindField.GustAt(here, t, @base);
                    if (g > best)
                    {
                        best = g;
                    }
                }
                return best;
            }
            Comprobar.Expect(strongest(1.0), Comprobar.GreaterThan(strongest(0.3)));
            Comprobar.Expect(strongest(1.0), Comprobar.LessThanOrEqualTo(1L));
        });
        Comprobar.Test("una ráfaga sube, llega a su cumbre y baja sin saltos", () =>
        {
            double prev = 0.0;
            double maxJump = 0.0;
            for (double t = 0.0; t < 2000L; t += 0.05)
            {
                double g = WindField.GustAt(here, t, 0.8);
                maxJump = (System.Math.Abs((g - prev)) > maxJump) ? System.Math.Abs((g - prev)) : maxJump;
                prev = g;
            }
            Comprobar.Expect(maxJump, Comprobar.LessThan(0.1));
        });
        Comprobar.Test("el frente avanza con el viento", () =>
        {
            // Lo que pasa aquí pasa 80 u más adelante 10 s después.
            var ahead = here + (WindField.Direction * 80.0);
            for (double t = 100.0; t < 400L; t += 1.3)
            {
                Comprobar.Expect(WindField.GustAt(ahead, t + (80L / WindField.FrontSpeed), 0.9), Comprobar.CloseTo(WindField.GustAt(here, t, 0.9), 1e-3));
            }
        });
        Comprobar.Test("de costado cubre franjas, no todo", () =>
        {
            var f = WindField.Front(3L, 1.0);
            long inside = 0;
            for (double s = 0.0; s < WindField.SidePeriod; s += 1L)
            {
                if (f.Lateral(s) > 0.5)
                {
                    inside++;
                }
            }
            Comprobar.Expect(inside, Comprobar.GreaterThan(20L));
            Comprobar.Expect(inside, Comprobar.LessThan(WindField.SidePeriod));
        });
        Comprobar.Test("determinista (coop): la misma semilla, el mismo viento", () =>
        {
            foreach (double t in DartList<double>.Of(new double[] { 10.0, 777.0, 4321.5 }))
            {
                Comprobar.Expect(WindField.GustAt(here, t, 0.6, seed: 5L), WindField.GustAt(here, t, 0.6, seed: 5L));
            }
        });
        Comprobar.Test("los frentes cercanos incluyen la ráfaga del jugador", () =>
        {
            for (double t = 0.0; t < 3000L; t += 3.7)
            {
                double g = WindField.GustAt(here, t, 0.9);
                if (g <= 0L)
                {
                    continue;
                }
                var fronts = WindField.FrontsNear(here, t, 0.9);
                double tau = WindField.FrontTime(here, t);
                double side = here.Dot(WindField.SideAxis);
                double best = fronts.Map((GustFront f) => f.At(tau, side)).Fold(0.0, (double a, double b) => (a > b) ? a : b);
                Comprobar.Expect(best, Comprobar.CloseTo(g, 1e-9));
            }
        });
        Comprobar.Test("el fondo sigue al clima y a veces sopla con sol", () =>
        {
            var storm = WeatherField.FromIntensity(1.0);
            var clear = WeatherField.FromIntensity(0.0);
            Comprobar.Expect(WindField.BaseAt(storm, here, 0.0), 1L);
            long windyClear = 0;
            long calmClear = 0;
            for (long i = 0; i < 400; i++)
            {
                var p = Vector3.Create(12500.0, i * 397.0, i * 211.0);
                double b = WindField.BaseAt(clear, p, i * 300.0);
                if (b > 0.3)
                {
                    windyClear++;
                }
                if (b < 0.15)
                {
                    calmClear++;
                }
            }
            Comprobar.Expect(windyClear, Comprobar.GreaterThan(10L));
            Comprobar.Expect(calmClear, Comprobar.GreaterThan(100L));
            Comprobar.Expect(WindField.Sample(storm, here, 0.0).Label, "tormenta");
        });
    }
}
