// Traducido de test/features/vegetation/grass_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Vegetation;

public static partial class GrassTestLib
{

    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L);
        var sampler = new TerrainSampler(config);
        long res = config.PatchResolution;
        long level = config.MaxLevel;
        // Un parche fino en medio de un prado, y otro en el mar.
        PatchKey find(System.Func<Biome, bool> wanted)
        {
            var rng = new DartRandom(5L);
            long n = D.Shl(1L, level);
            while (true)
            {
                var k = new PatchKey(rng.NextInt(6L), level, rng.NextInt(n), rng.NextInt(n));
                var d = k.CenterDirection;
                if (wanted(sampler.Sample(d.X, d.Y, d.Z).Biome))
                {
                    return k;
                }
            }
        }
        var meadow = find((Biome b) => b == Biome.Meadow);
        var sea = find((Biome b) => b == Biome.DeepSea);
        var mesh = GrassPatchBuilderLib.BuildGrassPatch(sampler, meadow, res);
        Comprobar.Test("un prado tiene hierba tupida; el mar, nada", () =>
        {
            Comprobar.Expect(D.DivInt(mesh.Indices.Length, 3), Comprobar.GreaterThan(500L));
            Comprobar.Expect(GrassPatchBuilderLib.BuildGrassPatch(sampler, sea, res).IsEmpty, Comprobar.IsTrue);
        });
        Comprobar.Test("cada brizna sale del suelo y crece hacia arriba", () =>
        {
            float[] p = mesh.Positions;
            for (long v = 0; v < mesh.VertexCount; v++)
            {
                if ((double)mesh.Uvs[v * 2] != 0)
                {
                    continue;
                }
                // solo las bases
                double x = (double)p[v * 3];
                double y = (double)p[v * 3 + 1];
                double z = (double)p[v * 3 + 2];
                double r = System.Math.Sqrt(x * x + y * y + z * z);
                double ground = config.Radius + sampler.Elevation(x / r, y / r, z / r) * config.MaxElevation;
                // Sobre el triángulo dibujado, que se aparta poco del relieve real.
                Comprobar.Expect(System.Math.Abs((r - ground)), Comprobar.LessThan(0.3));
            }
            // Las puntas, más arriba que las bases de su brizna.
            for (long t = 0; t < mesh.Indices.Length; t += 6L)
            {
                long @base = (long)mesh.Indices[t];
                long tip = (long)mesh.Indices[t + 2];
                if ((double)mesh.Uvs[@base * 2] != 0)
                {
                    continue;
                }
                // flores
                double len(long v)
                {
                    return System.Math.Sqrt((double)p[v * 3] * (double)p[v * 3] + (double)p[v * 3 + 1] * (double)p[v * 3 + 1] + (double)p[v * 3 + 2] * (double)p[v * 3 + 2]);
                }
                Comprobar.Expect(len(tip), Comprobar.GreaterThan(len(@base) + 0.015));
            }
        });
        Comprobar.Test("la misma semilla da la misma hierba", () =>
        {
            var again = GrassPatchBuilderLib.BuildGrassPatch(sampler, meadow, res);
            Comprobar.Expect(again.Positions, mesh.Positions);
        });
        Comprobar.Test("el rastro: solo sobre la hierba y se levanta solo", () =>
        {
            var trail = new GrassTrail(recover: 1.2);
            trail.Record(Vector3.Create(0.0, 2500.0, 0.0), 0.0, touching: false);
            Comprobar.Expect(trail.Active(0.0).Every((Vector4 t) => t.W == 0), Comprobar.IsTrue);
            trail.Record(Vector3.Create(0.0, 2500.0, 0.0), 0.0, touching: true);
            trail.Record(Vector3.Create(0.05, 2500.0, 0.0), 0.1, touching: true);
            // muy cerca
            Comprobar.Expect(trail.Active(0.0).Where((Vector4 t) => t.W > 0L).Length, 1L);
            Comprobar.Expect(((Vector4)(object)trail.Active(0.0).Last).W, 1L);
            Comprobar.Expect(((Vector4)(object)trail.Active(0.6).Last).W, Comprobar.CloseTo(0.25, 1e-9));
            Comprobar.Expect(((Vector4)(object)trail.Active(1.3).Last).W, 0L);
            Comprobar.Expect(trail.Active(0.0).Length, trail.Capacity);
        });
    }
}
