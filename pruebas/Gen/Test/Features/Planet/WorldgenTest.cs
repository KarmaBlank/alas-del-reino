// Traducido de test/features/planet/worldgen_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Planet;

public static partial class WorldgenTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("TerrainSpline", () =>
        {
            var flat = new CubicSpline(0L, DartList<SplinePoint>.Of(new SplinePoint[]
            {
                new SplinePoint(default(SplinePoint.CtorV), 0.0, 1.0),
                new SplinePoint(default(SplinePoint.CtorV), 1.0, 3.0),
            }));
            Comprobar.Test("pasa por sus puntos y se queda entre ellos", () =>
            {
                Comprobar.Expect(flat.At(DartList<double>.Of(new double[] { 0.0 })), 1L);
                Comprobar.Expect(flat.At(DartList<double>.Of(new double[] { 1.0 })), 3L);
                Comprobar.Expect(flat.At(DartList<double>.Of(new double[] { 0.5 })), Comprobar.CloseTo(2L, 1e-9));
                for (double x = 0.0; x <= 1L; x += 0.05)
                {
                    Comprobar.Expect(flat.At(DartList<double>.Of(new double[] { x })), Comprobar.InInclusiveRange(1L, 3L));
                }
            });
            Comprobar.Test("fuera del rango sigue la pendiente del extremo", () =>
            {
                var s = new CubicSpline(0L, DartList<SplinePoint>.Of(new SplinePoint[]
                {
                    new SplinePoint(default(SplinePoint.CtorV), 0.0, 0.0, 2.0),
                    new SplinePoint(default(SplinePoint.CtorV), 1.0, 1.0),
                }));
                Comprobar.Expect(s.At(DartList<double>.Of(new double[] { -1.0 })), Comprobar.CloseTo(-2L, 1e-9));
                Comprobar.Expect(s.At(DartList<double>.Of(new double[] { 2.0 })), 1L);
            });
            Comprobar.Test("un punto puede ser otra curva sobre otro eje", () =>
            {
                var nested = new CubicSpline(0L, DartList<SplinePoint>.Of(new SplinePoint[]
                {
                    new SplinePoint(default(SplinePoint.CtorV), 0.0, 0.0),
                    new SplinePoint(1.0, new CubicSpline(1L, DartList<SplinePoint>.Of(new SplinePoint[]
                    {
                        new SplinePoint(default(SplinePoint.CtorV), 0.0, 10.0),
                        new SplinePoint(default(SplinePoint.CtorV), 1.0, 20.0),
                    }))),
                }));
                Comprobar.Expect(nested.At(DartList<double>.Of(new double[] { 1.0, 0.0 })), 10L);
                Comprobar.Expect(nested.At(DartList<double>.Of(new double[] { 1.0, 1.0 })), 20L);
            });
        });
        Comprobar.Group("Generador v2", () =>
        {
            var config = new PlanetConfig(seed: 42L);
            var sampler = new TerrainSampler(config);
            // Puntos repartidos por toda la esfera (espiral de Fibonacci).
            DartList<Vector3> points = new DartList<Vector3>();
            const long n = 6000;
            double golden = System.Math.PI * (3L - System.Math.Sqrt(5L));
            for (long i = 0; i < n; i++)
            {
                double y = 1L - ((i + 0.5) / n) * 2L;
                double r = System.Math.Sqrt(1L - y * y);
                points.Add(Vector3.Create(System.Math.Cos(golden * i) * r, y, System.Math.Sin(golden * i) * r));
            }
            Comprobar.Test("mitad tierra, mitad mar, y muchos biomas", () =>
            {
                long land = 0;
                var biomes = new DartSet<Biome>();
                foreach (var d in points)
                {
                    var s = sampler.Sample(d.X, d.Y, d.Z);
                    Comprobar.Expect(s.Elevation, Comprobar.InInclusiveRange(-1L, 1L));
                    if (s.Elevation > 0L)
                    {
                        land++;
                    }
                    biomes.Add(s.Biome);
                }
                Comprobar.Expect((double)land / n, Comprobar.InExclusiveRange(0.35, 0.65));
                Comprobar.Expect(biomes, Comprobar.ContainsAll(DartList<object>.Of(new object[]
                {
                    Biome.DeepSea,
                    Biome.ShallowSea,
                    Biome.Meadow,
                    Biome.Forest,
                    Biome.Snow,
                    Biome.ColdForest,
                    Biome.DryGrass,
                })));
            });
            Comprobar.Test("hay cordilleras altas y llanuras", () =>
            {
                var heights = D.Build(new DartList<double>(), l1_ =>
                {
                    foreach (var d in points)
                    {
                        l1_.Add(sampler.Elevation(d.X, d.Y, d.Z));
                    }
                }).Where((double e) => e > 0L).ToList();
                heights.Sort();
                // En unidades del mundo: cordilleras de más de 70, llanuras de < 6.
                double top = config.MaxElevation;
                double high = (double)heights.Where((double e) => e * top > 70L).Length / heights.Length;
                double low = (double)heights.Where((double e) => e * top < 6L).Length / heights.Length;
                Comprobar.Expect(high, Comprobar.InExclusiveRange(0.02, 0.3), reason: "montañas");
                Comprobar.Expect(low, Comprobar.GreaterThan(0.3), reason: "llanuras");
            });
            Comprobar.Test("hay ríos: agua quieta tierra adentro", () =>
            {
                // Un río es agua (bajo el mar) cuya forma grande es tierra firme, en
                // el fondo de un valle (rareza cerca de cero).
                long rivers = 0;
                foreach (var d in points)
                {
                    var c = sampler.Climate(d.X, d.Y, d.Z);
                    if (System.Math.Abs(c.Weirdness) > 0.05)
                    {
                        continue;
                    }
                    double e = sampler.Elevation(d.X, d.Y, d.Z);
                    if (e < 0L && (sampler.Swell(d.X, d.Y, d.Z) == 0))
                    {
                        rivers++;
                    }
                }
                Comprobar.Expect(rivers, Comprobar.GreaterThan(5L));
            });
            Comprobar.Test("determinista por semilla", () =>
            {
                var other = new TerrainSampler(config);
                var different = new TerrainSampler(config.CopyWith(seed: 7L));
                long differs = 0;
                foreach (var d in points.Take(200L))
                {
                    Comprobar.Expect(other.Elevation(d.X, d.Y, d.Z), sampler.Elevation(d.X, d.Y, d.Z));
                    if (different.Elevation(d.X, d.Y, d.Z) != sampler.Elevation(d.X, d.Y, d.Z))
                    {
                        differs++;
                    }
                }
                Comprobar.Expect(differs, Comprobar.GreaterThan(150L));
            });
            Comprobar.Test("una muestra completa tarda menos de 15 µs", () =>
            {
                // Calentar el JIT antes de medir.
                foreach (var d in points.Take(1000L))
                {
                    sampler.Sample(d.X, d.Y, d.Z);
                }
                // Lo mejor de tres vueltas: con los demás tests corriendo en
                // paralelo, una sola medida sale ruidosa.
                double best = DartDouble.Infinity;
                for (long run = 0; run < 3; run++)
                {
                    var watch = new DartStopwatch();
                    watch.Start();
                    foreach (var d in points)
                    {
                        sampler.Sample(d.X, d.Y, d.Z);
                    }
                    watch.Stop();
                    best = (best < watch.ElapsedMicroseconds) ? best : (double)watch.ElapsedMicroseconds;
                }
                double perSample = best / n;
                D.Print($"muestra del generador: {D.ToStringAsFixed(perSample, 2L)} µs");
                Comprobar.Expect(perSample, Comprobar.LessThan(15L));
            });
        });
    }
}
