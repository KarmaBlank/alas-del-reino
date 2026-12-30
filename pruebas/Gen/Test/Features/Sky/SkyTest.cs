// Traducido de test/features/sky/sky_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Sky;

public static partial class SkyTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("CloudField", () =>
        {
            var @field = new CloudField(seaRadius: 2500.0, seed: 42L);
            var rng = new DartRandom(3L);
            Vector3 randomDir()
            {
                while (true)
                {
                    var v = Vector3.Create(rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L);
                    if (v.Length2 > 0.01 && v.Length2 < 1L)
                    {
                        return v.Normalized();
                    }
                }
            }
            Comprobar.Test("fuera de la capa no hay nube", () =>
            {
                for (long i = 0; i < 200; i++)
                {
                    var d = randomDir();
                    Comprobar.Expect(@field.Density(d * (2500L + 20.0), 0.0), 0L);
                    Comprobar.Expect(@field.Density(d * (2500L + 185.0), 0.0), 0L);
                }
            });
            Comprobar.Test("cielo medio cubierto: hay nube y hay claros", () =>
            {
                long cloudy = 0;
                const long n = 3000;
                for (long i = 0; i < n; i++)
                {
                    var d = randomDir();
                    // A cualquier altura de la capa (las torres no llegan todas arriba).
                    double h = 55L + rng.NextDouble() * 60L;
                    if (@field.Density(d * (2500L + h), 0.0) > 0.05)
                    {
                        cloudy++;
                    }
                }
                double fraction = (double)cloudy / n;
                Comprobar.Expect(fraction, Comprobar.InExclusiveRange(0.04, 0.6));
            });
            Comprobar.Test("el viento mueve las nubes y es determinista", () =>
            {
                var p = randomDir() * 2575.0;
                Comprobar.Expect(@field.Density(p, 10.0), @field.Density(p, 10.0));
                long changed = 0;
                for (long i = 0; i < 300; i++)
                {
                    var q = randomDir() * 2575.0;
                    if (System.Math.Abs((@field.Density(q, 0.0) - @field.Density(q, 60.0))) > 0.01)
                    {
                        changed++;
                    }
                }
                Comprobar.Expect(changed, Comprobar.GreaterThan(10L));
            });
            Comprobar.Test("el ruido queda en [0, 1]", () =>
            {
                for (long i = 0; i < 500; i++)
                {
                    var p = randomDir() * 40.0 * rng.NextDouble();
                    Comprobar.Expect(CloudField.Noise(p), Comprobar.InInclusiveRange(0L, 1L));
                }
            });
        });
        Comprobar.Group("CloudWakes", () =>
        {
            var @field = new CloudField(seaRadius: 2500.0);
            var up = Vector3.Create(0.0, 1.0, 0.0);
            Comprobar.Test("solo anota dentro de la capa y el hueco se cierra solo", () =>
            {
                var wakes = new CloudWakes(heal: 8.0);
                wakes.Update(DartList<(object Id, Vector3 Position, double Size)>.Of(new (object Id, Vector3 Position, double Size)[]
                {
                    (Id: "a", Position: Vector3.Create(0.0, 2510.0, 0.0), Size: 1.0),
                }), 0.0, @field);
                // bajo la capa
                Comprobar.Expect(wakes.Count, 0L);
                var p = Vector3.Create(0.0, 2580.0, 0.0);
                wakes.Update(DartList<(object Id, Vector3 Position, double Size)>.Of(new (object Id, Vector3 Position, double Size)[]
                {
                    (Id: "a", Position: p, Size: 1.0),
                }), 0.0, @field);
                var segs = wakes.Segments(p, 0.0);
                Comprobar.Expect(segs, Comprobar.IsNotEmpty);
                var drift = CloudField.Wind * 4.0;
                // Recién abierto, el centro es hueco.
                Comprobar.Expect(CloudWakes.Carve(p, up, segs).Item1, Comprobar.CloseTo(0L, 1e-6));
                // A los 4 s sigue abierto (viajó con el viento) y a los 8 se cerró.
                Comprobar.Expect(CloudWakes.Carve(p - drift, up, wakes.Segments(p, 4.0)).Item1, Comprobar.LessThan(0.5));
                wakes.Update(new DartList<(object Id, Vector3 Position, double Size)>(), 8.1, @field);
                Comprobar.Expect(wakes.Count, 0L);
            });
            Comprobar.Test("es un tubo: entre dos puntos lejanos no hay nube", () =>
            {
                var wakes = new CloudWakes();
                var a = Vector3.Create(0.0, 2580.0, 0.0);
                for (double t = 0.0; t <= wakes.Interval + 0.01; t += 0.05)
                {
                    // 40 u/s: puntos fijos a más de 60 u.
                    var drift = CloudField.Wind * t;
                    wakes.Update(DartList<(object Id, Vector3 Position, double Size)>.Of(new (object Id, Vector3 Position, double Size)[]
                    {
                        (Id: "ave", Position: a + Vector3.Create(40.0 * t, 0.0, 0.0) - drift, Size: 1.2),
                    }), t, @field);
                }
                double now = wakes.Interval + 0.01;
                var mid = a + Vector3.Create((40.0 * now) / 2L, 0.0, 0.0) - (CloudField.Wind * now);
                Comprobar.Expect(CloudWakes.Carve(mid, up, wakes.Segments(mid, now)).Item1, Comprobar.LessThan(0.2));
            });
            Comprobar.Test("el ¡pum! abre más al principio y amontona nube en el borde", () =>
            {
                Comprobar.Expect(CloudWakes.Radius(1.0, 1.0), Comprobar.CloseTo(6.5 * 1.5, 1e-9));
                Comprobar.Expect(CloudWakes.Radius(0.5, 1.0), Comprobar.CloseTo(6.5 * 0.7071, 1e-3));
                (Vector4 A, Vector4 B, double Size) seg = (A: Vector4.Create(0.0, 0.0, 0.0, 1.0), B: Vector4.Create(0.0, 0.0, 0.0, 1.0), Size: 1.0);
                double r = CloudWakes.Radius(1.0, 1.0);
                var c = up * (r * CloudWakes.Lift(1.0));
                var (keep, rim) = CloudWakes.Carve(c + Vector3.Create(r, 0.0, 0.0), up, DartList<(Vector4 A, Vector4 B, double Size)>.Of(new (Vector4 A, Vector4 B, double Size)[] { seg }));
                Comprobar.Expect(keep, Comprobar.CloseTo(1L, 1e-9));
                Comprobar.Expect(rim, Comprobar.CloseTo(1L, 1e-9));
            });
            Comprobar.Test("viajero y ave por separado; montado solo el ave", () =>
            {
                var wakes = new CloudWakes();
                var p = Vector3.Create(0.0, 2580.0, 0.0);
                wakes.Update(DartList<(object Id, Vector3 Position, double Size)>.Of(new (object Id, Vector3 Position, double Size)[]
                {
                    (Id: "viajero", Position: p, Size: 0.8),
                    (Id: "ave", Position: p + Vector3.Create(30.0, 0.0, 0.0), Size: 1.2),
                    (Id: "otro jugador", Position: p + Vector3.Create(0.0, 0.0, 30.0), Size: 0.8),
                }), 0.0, @field);
                Comprobar.Expect(wakes.Count, 3L);
            });
            Comprobar.Test("manda como mucho 12 tubos, los más cercanos", () =>
            {
                var wakes = new CloudWakes();
                for (double t = 0.0; t < 6L; t += 0.1)
                {
                    wakes.Update(D.Build(new DartList<(object Id, Vector3 Position, double Size)>(), l1_ =>
                    {
                        for (long i = 0; i < 4; i++)
                        {
                            l1_.Add((Id: i, Position: Vector3.Create(i * 50.0 + t * 30L, 2580.0, 0.0), Size: 1.0));
                        }
                    }), t, @field);
                }
                var segs = wakes.Segments(Vector3.Create(0.0, 2580.0, 0.0), 6.0);
                Comprobar.Expect(segs.Length, CloudWakes.MaxSegments);
                var b = CloudWakes.Bounds(segs);
                foreach ((Vector4 A, Vector4 B, double Size) s in segs)
                {
                    Comprobar.Expect(s.A.Xyz.DistanceTo(b.Xyz), Comprobar.LessThanOrEqualTo(b.W));
                }
            });
        });
        Comprobar.Group("DayCycle", () =>
        {
            var cycle = new DayCycle();
            Comprobar.Test("un día completo vuelve al mismo sol", () =>
            {
                var a = cycle.SunDirection(100.0);
                var b = cycle.SunDirection(100L + cycle.DayLength);
                Comprobar.Expect(a.DistanceTo(b), Comprobar.LessThan(1e-5));
            });
            Comprobar.Test("a mediodía el sol queda en el meridiano de referencia", () =>
            {
                double noon = ((12L - cycle.StartHour) / 24L) * cycle.DayLength;
                double midnight = noon + (cycle.DayLength / 2L);
                var sunNoon = cycle.SunDirection(noon);
                var sunMidnight = cycle.SunDirection(midnight);
                // El mismo punto: de día en uno, de noche en el otro.
                Comprobar.Expect(sunNoon.Dot(sunMidnight), Comprobar.CloseTo(-1L, 1e-6));
                Comprobar.Expect(cycle.HourAt(noon), Comprobar.CloseTo(12L, 1e-9));
            });
            Comprobar.Test("al arrancar es de mañana donde aparece el viajero", () =>
            {
                var spawn = cycle.SunDirection(((12L - cycle.StartHour) / 24L) * cycle.DayLength);
                double elevation = cycle.SunDirection(0.0).Dot(spawn);
                Comprobar.Expect(elevation, Comprobar.InExclusiveRange(0.3, 0.8));
            });
        });
    }
}
