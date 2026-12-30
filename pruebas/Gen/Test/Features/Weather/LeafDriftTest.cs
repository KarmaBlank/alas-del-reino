// Traducido de test/features/weather/leaf_drift_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Weather;


/// <summary>
/// Planeta de prueba: suelo a radio [r]; agua (a ese mismo radio) donde
/// x &gt; 0 cerca de la cámara, con corriente fija.
/// </summary>
public partial class LeafDriftTestWorld : LeafWorld
{
    public const double R = 12500.0;
    public readonly bool Water;
    public readonly Vector3 Current;
    public long Samples = 0;

    public LeafDriftTestWorld(bool water = false, Vector3 current = null)
    {
        this.Water = water;
        this.Current = current ?? new Vector3(default(Vector3.CtorZero));
    }

    public double SurfaceRadius(Vector3 dir)
    {
        Samples++;
        // Algo de trabajo, como el ruido del terreno.
        double h = 0.0;
        for (long i = 0; i < 40; i++)
        {
            h += 1e-9 * (dir.X * i + dir.Z);
        }
        return R + h;
    }

    public bool IsWater(Vector3 dir)
    {
        return Water;
    }

    public Vector3 CurrentAt(Vector3 p)
    {
        return Current;
    }
}
public static partial class LeafDriftTestLib
{
    public static readonly Vector3 _cam = Vector3.Create(0.0, LeafDriftTestWorld.R + 0.15, 0.0);

    public static DartList<LeafSource> _trees()
    {
        return D.Build(new DartList<LeafSource>(), l1_ =>
        {
            for (long i = 0; i < 6; i++)
            {
                l1_.Add(new LeafSource(Vector3.Create(i * 1.2 - 3L, LeafDriftTestWorld.R, 1.5), Vector3.Create(0.0, 1.0, 0.0), 0.9));
            }
        });
    }

    public static WindSample _wind(double @base, double gust)
    {
        return new WindSample(direction: WindField.Direction, @base: @base, gust: gust);
    }

    /// <summary>Corre [seconds] a 60 cuadros por segundo con viento fijo.</summary>
    public static LeafDrift _run(double seconds, WindSample wind, LeafDriftTestWorld world = null, LeafDrift drift = null, double gustAt = -1.0)
    {
        var d = drift ?? new LeafDrift();
        var w = world ?? new LeafDriftTestWorld();
        for (long i = 0; i < seconds * 60L; i++)
        {
            d.Update((double)1L / 60L, camera: LeafDriftTestLib._cam, world: w, sources: LeafDriftTestLib._trees(), wind: wind, gustAt: (Vector3 _1) => (gustAt < 0L) ? wind.Gust : gustAt);
        }
        return d;
    }

    public static void MainOf()
    {
        Comprobar.Test("en calma casi no vuelan hojas; con tormenta, muchas", () =>
        {
            long calm = LeafDriftTestLib._run(30.0, LeafDriftTestLib._wind(0.0, 0.0)).Active;
            long storm = LeafDriftTestLib._run(30.0, LeafDriftTestLib._wind(1.0, 0.8)).Active;
            Comprobar.Expect(calm, Comprobar.LessThan(14L));
            Comprobar.Expect(storm, Comprobar.GreaterThan(calm * 4));
        });
        Comprobar.Test("caen y se quedan en el suelo, y después se desvanecen", () =>
        {
            var d = LeafDriftTestLib._run(40.0, LeafDriftTestLib._wind(0.4, 0.3), gustAt: 0.0);
            var ground = d.Leaves.Where((Leaf l) => l.Mode == LeafMode.Ground).ToList();
            Comprobar.Expect(ground, Comprobar.IsNotEmpty);
            foreach (var l in ground)
            {
                Comprobar.Expect(l.Pos.Length, Comprobar.CloseTo(LeafDriftTestWorld.R + 0.002, 0.01));
                Comprobar.Expect(l.Alpha, Comprobar.GreaterThan(0L));
            }
            // Sin viento ni árboles, pasado su tiempo ya no queda ninguna.
            for (long i = 0; i < 300L * 10L; i++)
            {
                d.Update(0.1, camera: LeafDriftTestLib._cam, world: new LeafDriftTestWorld(), sources: new DartList<LeafSource>(), wind: LeafDriftTestLib._wind(0.0, 0.0), gustAt: (Vector3 _1) => 0.0);
            }
            Comprobar.Expect(d.Resting, 0L);
        });
        Comprobar.Test("en el agua flotan en la superficie y las lleva la corriente", () =>
        {
            var world = new LeafDriftTestWorld(water: true, current: Vector3.Create(0.05, 0.0, 0.0));
            var d = LeafDriftTestLib._run(30.0, LeafDriftTestLib._wind(0.4, 0.3), world: world, gustAt: 0.0);
            var wet = d.Leaves.Where((Leaf l) => l.Mode == LeafMode.Water).ToList();
            Comprobar.Expect(wet, Comprobar.IsNotEmpty);
            var before = D.Build(new DartList<double>(), l2_ =>
            {
                foreach (var l in wet)
                {
                    l2_.Add(l.Pos.X);
                }
            });
            LeafDriftTestLib._run(10.0, LeafDriftTestLib._wind(0.0, 0.0), world: world, drift: d);
            long moved = 0;
            for (long i = 0; i < wet.Length; i++)
            {
                var l = wet[i];
                if (l.Mode != LeafMode.Water)
                {
                    continue;
                }
                Comprobar.Expect(l.Pos.Length, Comprobar.CloseTo(LeafDriftTestWorld.R, 0.004));
                if (l.Pos.X - before[i] > 0.2)
                {
                    moved++;
                }
            }
            Comprobar.Expect(moved, Comprobar.GreaterThan(0L));
        });
        Comprobar.Test("tope de hojas quietas cerca de la cámara", () =>
        {
            var d = new LeafDrift();
            d.MaxResting = 20L;
            LeafDriftTestLib._run(120.0, LeafDriftTestLib._wind(1.0, 0.6), drift: d);
            // Las que pasan el tope se van en 2 s (no cuentan).
            Comprobar.Expect(d.Resting, Comprobar.LessThanOrEqualTo(21L));
        });
        Comprobar.Test("las briznas de pasto salen solo con ráfaga", () =>
        {
            long calm = LeafDriftTestLib._run(20.0, LeafDriftTestLib._wind(0.5, 0.0), drift: new LeafDrift()).Leaves.Where((Leaf l) => l.Grass && (l.Mode != LeafMode.Off)).Length;
            Comprobar.Expect(calm, 0L);
            var gust = new LeafDrift();
            long seen = 0;
            for (long i = 0; i < 20L * 60L; i++)
            {
                gust.Update((double)1L / 60L, camera: LeafDriftTestLib._cam, world: new LeafDriftTestWorld(), sources: new DartList<LeafSource>(), wind: LeafDriftTestLib._wind(0.5, 0.8), gustAt: (Vector3 _1) => 0.8);
                seen = (gust.Leaves.Where((Leaf l) => l.Grass && (l.Mode != LeafMode.Off)).Length > seen) ? gust.Leaves.Where((Leaf l) => l.Grass && (l.Mode != LeafMode.Off)).Length : seen;
            }
            Comprobar.Expect(seen, Comprobar.GreaterThan(3L));
        });
        Comprobar.Test("el pool no pasa de su tope (calidad Baja)", () =>
        {
            var d = new LeafDrift();
            d.MaxActive = 48L;
            LeafDriftTestLib._run(60.0, LeafDriftTestLib._wind(1.0, 1.0), drift: d);
            Comprobar.Expect(d.Active, Comprobar.LessThanOrEqualTo(48L));
        });
        Comprobar.Test("con tormenta vuelan sueltas, nunca en bandada (§11.6.1)", () =>
        {
            var d = new LeafDrift();
            long maxAir = 0;
            long maxBlades = 0;
            long maxCrowd = 0;
            DartList<double> spreads = new DartList<double>();
            for (long i = 0; i < 90L * 60L; i++)
            {
                d.Update((double)1L / 60L, camera: LeafDriftTestLib._cam, world: new LeafDriftTestWorld(), sources: LeafDriftTestLib._trees(), wind: LeafDriftTestLib._wind(1.0, 1.0), gustAt: (Vector3 _1) => 1.0);
                if (((D.Mod(i, 30)) != 0) || i < 10L * 60L)
                {
                    continue;
                }
                var air = D.Build(new DartList<Vector3>(), l3_ =>
                {
                    foreach (var l in d.Leaves)
                    {
                        if ((l.Mode == LeafMode.Air) && (!l.Grass))
                        {
                            l3_.Add(l.Pos.Clone());
                        }
                    }
                });
                maxAir = (air.Length > maxAir) ? air.Length : maxAir;
                maxBlades = (d.Blades > maxBlades) ? d.Blades : maxBlades;
                // Cuántas hojas en el aire caben a 0,25 u de una cualquiera.
                foreach (var p in air)
                {
                    long n = air.Where((Vector3 q) => q.DistanceTo(p) < 0.25).Length - 1;
                    if (n > maxCrowd)
                    {
                        maxCrowd = n;
                    }
                }
                // Lo separadas que van: la distancia media al centro del grupo.
                if (air.Length > 3)
                {
                    var c = air.Fold(new Vector3(default(Vector3.CtorZero)), (System.Func<Vector3, Vector3, Vector3>)((Vector3 a, Vector3 b) => a + b)) / (double)air.Length;
                    spreads.Add(air.Map((Vector3 p) => p.DistanceTo(c)).Reduce((double a, double b) => a + b) / air.Length);
                }
            }
            double spread = spreads.Reduce((double a, double b) => a + b) / spreads.Length;
            D.Print(($"aire {maxAir}, briznas {maxBlades}, apiñadas {maxCrowd}, " + $"separación {D.ToStringAsFixed(spread, 2L)} u"));
            Comprobar.Expect(maxAir, Comprobar.LessThanOrEqualTo(d.MaxAir));
            Comprobar.Expect(maxBlades, Comprobar.LessThanOrEqualTo(d.MaxBlades));
            Comprobar.Expect(maxCrowd, Comprobar.LessThanOrEqualTo(4L));
            Comprobar.Expect(spread, Comprobar.GreaterThan(1.5));
        });
        Comprobar.Test("cada hoja con su peso: el viento no las lleva a todas igual", () =>
        {
            var d = LeafDriftTestLib._run(20.0, LeafDriftTestLib._wind(1.0, 0.6));
            var drags = D.Build(new DartSet<long>(), l4_ =>
            {
                foreach (var l in d.Leaves)
                {
                    if ((l.Mode != LeafMode.Off) && (!l.Grass))
                    {
                        l4_.Add(D.Round((l.Drag * 100L)));
                    }
                }
            });
            Comprobar.Expect(drags.Length, Comprobar.GreaterThan(5L));
        });
        Comprobar.Test("el vaivén no acelera con el viento (frecuencia fija)", () =>
        {
            // Con más viento cambia cuánto se mueve, no a qué ritmo: la fase solo
            // depende de la edad de la hoja.
            Comprobar.Expect(LeafDrift.FlutterHz, 0.9);
        });
        Comprobar.Test("cuesta poco: pool lleno en menos de 0,3 ms por cuadro", () =>
        {
            var d = new LeafDrift();
            var w = new LeafDriftTestWorld();
            // Llenarlo.
            LeafDriftTestLib._run(60.0, LeafDriftTestLib._wind(1.0, 1.0), drift: d, world: w);
            var sw = new DartStopwatch();
            sw.Start();
            const long frames = 600;
            for (long i = 0; i < frames; i++)
            {
                d.Update((double)1L / 60L, camera: LeafDriftTestLib._cam, world: w, sources: LeafDriftTestLib._trees(), wind: LeafDriftTestLib._wind(1.0, 1.0), gustAt: (Vector3 p) => 0.8);
            }
            sw.Stop();
            double ms = ((double)sw.ElapsedMicroseconds / 1000) / frames;
            D.Print($"hojas: {d.Active} vivas, {D.ToStringAsFixed(ms, 3L)} ms por cuadro");
            Comprobar.Expect(ms, Comprobar.LessThan(0.3));
        });
    }
}
