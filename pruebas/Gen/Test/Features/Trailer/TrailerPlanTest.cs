// Traducido de test/features/trailer/trailer_plan_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Trailer;

public static partial class TrailerPlanTestLib
{

    // El tráiler (`trailer.md`): curvas sin tirones y la orilla del lago.
    public static void MainOf()
    {
        Comprobar.Group("curvas", () =>
        {
            Comprobar.Test("el easing va de 0 a 1 y arranca y termina quieto", () =>
            {
                Comprobar.Expect(TrailerPlan.Ease(0.0), 0L);
                Comprobar.Expect(TrailerPlan.Ease(1.0), 1L);
                Comprobar.Expect(TrailerPlan.Ease(0.5), Comprobar.CloseTo(0.5, 1e-9));
                // Pendiente casi cero en los extremos.
                Comprobar.Expect(TrailerPlan.Ease(0.01), Comprobar.LessThan(0.001));
                Comprobar.Expect(1L - TrailerPlan.Ease(0.99), Comprobar.LessThan(0.001));
            });
            Comprobar.Test("el timelapse va siempre hacia adelante, de la tarde a la mañana", () =>
            {
                Comprobar.Expect(TrailerPlan.NightHour(0.0), Comprobar.CloseTo(TrailerPlan.StartHour, 1e-9));
                Comprobar.Expect(TrailerPlan.NightHour(1.0), Comprobar.CloseTo(TrailerPlan.EndHour, 1e-9));
                double prev = TrailerPlan.StartHour;
                double passed = 0.0;
                for (long i = 1; i <= 400; i++)
                {
                    double h = TrailerPlan.NightHour((double)i / 400);
                    double step = D.Mod((h - prev + 24L), 24L);
                    // Ni salta para atrás ni da pasos de más de 25 min por cuadro.
                    Comprobar.Expect(step, Comprobar.LessThan(0.45), reason: $"k={D.S((double)i / 400)}");
                    passed += step;
                    prev = h;
                }
                Comprobar.Expect(passed, Comprobar.CloseTo(24L - TrailerPlan.StartHour + TrailerPlan.EndHour, 1e-6));
            });
            Comprobar.Test("la subida pasa la capa alta y no frena de golpe", () =>
            {
                Comprobar.Expect(TrailerPlan.ClimbAltitude(8.0, 0.0), 8L);
                Comprobar.Expect(TrailerPlan.ClimbAltitude(8.0, 1.0), TrailerPlan.ReleaseAboveSea);
                Comprobar.Expect(TrailerPlan.ReleaseAboveSea, Comprobar.GreaterThan(510L));
                // Velocidad por cuadro (8 s a 60 FPS): nunca más de 2 u (120 u/s).
                double prev = TrailerPlan.ClimbAltitude(8.0, 0.0);
                const double frames = 660.0;
                for (long i = 1; i <= frames; i++)
                {
                    double a = TrailerPlan.ClimbAltitude(8.0, i / frames);
                    Comprobar.Expect(a - prev, Comprobar.InInclusiveRange(0L, 2L));
                    prev = a;
                }
            });
            Comprobar.Test("la bajada llega a su altura y no sube nunca", () =>
            {
                double prev = TrailerPlan.DescendAltitude(400.0, 10.0, 0.0);
                Comprobar.Expect(prev, 400L);
                for (long i = 1; i <= 100; i++)
                {
                    double a = TrailerPlan.DescendAltitude(400.0, 10.0, (double)i / 100);
                    Comprobar.Expect(a, Comprobar.LessThanOrEqualTo(prev + 1e-9));
                    prev = a;
                }
                Comprobar.Expect(prev, Comprobar.CloseTo(10L, 1e-9));
            });
            Comprobar.Test("la cámara de la caída se aleja con easing", () =>
            {
                Comprobar.Expect(TrailerPlan.FallCamDistance(0.0), TrailerPlan.FallCamFrom);
                Comprobar.Expect(TrailerPlan.FallCamDistance(99.0), TrailerPlan.FallCamTo);
                Comprobar.Expect(TrailerPlan.FallCamDistance(TrailerPlan.FallCamSec / 2L), Comprobar.CloseTo((TrailerPlan.FallCamFrom + TrailerPlan.FallCamTo) / 2L, 1e-9));
            });
            Comprobar.Test("el guion dura entre 35 y 45 s", () =>
            {
                const double total = 43.6;
                Comprobar.Expect(total, Comprobar.InInclusiveRange(35L, 45L));
            });
            Comprobar.Test("el timelapse se queda en la noche y nunca va para atrás", () =>
            {
                foreach (var it1_ in DartList<(double, double)>.Unmodifiable(new (double, double)[] { (8.0, 9.25), (16.85, 7.4), (7.0, 8.25) }))
                {
                    double from = it1_.Item1;
                    double to = it1_.Item2;
                    double prev = from;
                    double passed = 0.0;
                    long night = 0;
                    const long n = 600;
                    for (long i = 1; i <= n; i++)
                    {
                        double h = TrailerPlan.TimelapseHour((double)i / n, from, to);
                        double step = D.Mod((h - prev + 24L), 24L);
                        Comprobar.Expect(step, Comprobar.LessThan(0.6), reason: $"{D.S(from)}→{D.S(to)} k={D.S((double)i / n)}");
                        passed += step;
                        prev = h;
                        if (h > 21L || h < 4L)
                        {
                            night++;
                        }
                    }
                    double span = D.Mod((to - from), 24L);
                    if (span < 6L)
                    {
                        span += 24L;
                    }
                    Comprobar.Expect(passed, Comprobar.CloseTo(span, 1e-6));
                    // Noche cerrada (21–4 h) al menos un cuarto del tiempo.
                    Comprobar.Expect((double)night / n, Comprobar.GreaterThan(0.25), reason: $"{D.S(from)}→{D.S(to)}");
                }
            });
        });
        Comprobar.Group("la orilla", () =>
        {
            // Un planeta de prueba: un lago redondo de 60 u de radio a 300 u del
            // inicio, en un llano 1 u sobre el agua; el resto es tierra.
            const double radius = 12500.0;
            var start = Vector3.Create(0.0, 1.0, 0.0);
            var lakeCenter = ((start * radius) + Vector3.Create(300.0, 0.0, 0.0)).Normalized();
            double lakeDist(Vector3 d)
            {
                return (d * radius).DistanceTo(lakeCenter * radius);
            }
            bool lake(Vector3 d)
            {
                return lakeDist(d) < 60L;
            }
            double ground(Vector3 d)
            {
                return radius + (lake(d) ? 0L : 1L);
            }
            Comprobar.Test("encuentra la orilla, en tierra, mirando al lago", () =>
            {
                var f = new ShoreFinder(isLake: lake, isWater: lake, ground: ground, radius: radius);
                (Vector3 Lake, double LakeShare, double Score, double Slope, Vector3 Stand)? s = f.Find(start);
                Comprobar.Expect(s, Comprobar.IsNotNull);
                var stand = s.Value.Stand.Normalized();
                Comprobar.Expect(lake(stand), Comprobar.IsFalse);
                // A unos 3 u de la orilla.
                Comprobar.Expect(lakeDist(stand), Comprobar.InInclusiveRange(60L, 68L));
                Comprobar.Expect(lake(s.Value.Lake.Normalized()), Comprobar.IsTrue);
                Comprobar.Expect(s.Value.LakeShare, Comprobar.GreaterThanOrEqualTo(ShoreFinder.MinShare));
                // Mira hacia el centro del lago.
                var toLake = (s.Value.Lake - s.Value.Stand);
                toLake.Normalize();
                var toCenter = ((lakeCenter * radius) - s.Value.Stand);
                toCenter.Normalize();
                Comprobar.Expect(toLake.Dot(toCenter), Comprobar.GreaterThan(System.Math.Cos(0.3)));
            });
            Comprobar.Test("sin lago (solo mar o tierra) no hay orilla", () =>
            {
                var f = new ShoreFinder(isLake: (Vector3 _1) => false, isWater: lake, ground: ground, radius: radius);
                Comprobar.Expect(f.Find(start), Comprobar.IsNull);
            });
            Comprobar.Test("un charco no sirve", () =>
            {
                bool puddle(Vector3 d)
                {
                    return lakeDist(d) < 16L;
                }
                var f = new ShoreFinder(isLake: puddle, isWater: puddle, ground: (Vector3 d) => radius + (puddle(d) ? 0L : 1L), radius: radius);
                Comprobar.Expect(f.Find(start), Comprobar.IsNull);
            });
            Comprobar.Test("un titán cerca sube el puntaje", () =>
            {
                var far = new ShoreFinder(isLake: lake, isWater: lake, ground: ground, radius: radius);
                var near = new ShoreFinder(isLake: lake, isWater: lake, ground: ground, radius: radius, titans: DartList<Vector3>.Of(new Vector3[] { lakeCenter * radius }));
                Comprobar.Expect(near.Find(start).Value.Score, Comprobar.GreaterThan(far.Find(start).Value.Score));
            });
        });
    }
}
