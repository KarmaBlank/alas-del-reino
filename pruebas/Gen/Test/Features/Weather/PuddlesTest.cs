// Traducido de test/features/weather/puddles_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Weather;

public static partial class PuddlesTestLib
{

    public static void MainOf()
    {
        double m(double dip = 0.05, double flat = 1.0, double h = 5.0, double x = 0.0)
        {
            return Puddles.Mask(dip: dip, cell: 0.6, flatness: flat, height: h, x: x, y: 12500.0, z: 0.0, seed: 1L);
        }
        Comprobar.Test("sin charcos en pendientes ni bajo el agua", () =>
        {
            Comprobar.Expect(m(flat: 0.9), 0L);
            Comprobar.Expect(m(h: 0.1), 0L);
        });
        Comprobar.Test("los hoyos juntan más agua que las lomas", () =>
        {
            double hole = 0.0;
            double hill = 0.0;
            for (long i = 0; i < 200; i++)
            {
                hole += m(dip: 0.03, x: i * 1.3);
                hill += m(dip: -0.03, x: i * 1.3);
            }
            Comprobar.Expect(hole, Comprobar.GreaterThan(hill * 2L));
        });
        Comprobar.Test("ida y vuelta por el alfa, y el alfa sigue siendo «terreno»", () =>
        {
            foreach (double v in DartList<double>.Of(new double[] { 0.0, 0.3, 1.0 }))
            {
                double a = Puddles.Encode(v);
                Comprobar.Expect(a, Comprobar.GreaterThan(0.8));
                Comprobar.Expect(Puddles.Decode(a), Comprobar.CloseTo(v, 1e-9));
            }
        });
        Comprobar.Test("seco nunca hay charco; empapado, en los hoyos", () =>
        {
            Comprobar.Expect(Puddles.WetAt(1.0, 0.0), Comprobar.IsFalse);
            Comprobar.Expect(Puddles.WetAt(0.5, 1.0), Comprobar.IsTrue);
            Comprobar.Expect(Puddles.WetAt(0.0, 1.0), Comprobar.IsFalse);
        });
        Comprobar.Test("los parches traen la máscara en el alfa (y algunos charcos)", () =>
        {
            var sampler = new TerrainSampler(new PlanetConfig(seed: 42L));
            long puddled = 0;
            long land = 0;
            // Parches finos (nivel 10) repartidos por una cara.
            var rnd = new DartRandom(3L);
            for (long k = 0; k < 40; k++)
            {
                var key = new PatchKey(rnd.NextInt(6L), 10L, rnd.NextInt(1024L), rnd.NextInt(1024L));
                var mesh = TerrainPatchBuilderLib.BuildTerrainPatch(sampler, key, 16L);
                for (long v = 0; v < mesh.VertexCount; v++)
                {
                    double a = (double)mesh.Colors[v * 4 + 3];
                    Comprobar.Expect(a, Comprobar.InInclusiveRange(1L - Puddles.AlphaRange - 1e-6, 1.0));
                    double x = (double)mesh.Positions[v * 3];
                    double y = (double)mesh.Positions[v * 3 + 1];
                    double z = (double)mesh.Positions[v * 3 + 2];
                    if (System.Math.Sqrt(x * x + y * y + z * z) > 12500.5)
                    {
                        land++;
                    }
                    if (Puddles.Decode(a) > 0.3)
                    {
                        puddled++;
                    }
                }
            }
            // Semilla 42: ~5 % de los vértices de tierra con máscara > 0,3.
            Comprobar.Expect(land, Comprobar.GreaterThan(0L));
            // Charcos sí, pero no todo el suelo.
            Comprobar.Expect(puddled, Comprobar.GreaterThan(0L));
            Comprobar.Expect(puddled, Comprobar.LessThan(land * 0.5));
        });
    }
}
