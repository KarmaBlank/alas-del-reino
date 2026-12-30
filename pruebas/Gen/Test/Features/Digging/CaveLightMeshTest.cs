// Traducido de test/features/digging/cave_light_mesh_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class CaveLightMeshTestLib
{

    /// <summary>La luz horneada en las mallas de cueva (`cuevas_v2.md` §13.2).</summary>
    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L);
        var @base = DigBase.Of(config);
        double sea = config.Radius;
        var @field = new CaveField(42L, sea);
        var up = Vector3.Create(1.0, 0.1, 0.05).Normalized();
        (long Face, double U, double V) f = VoxelGrid.FaceUv(up);
        DartList<long> keys = new DartList<long>();
        for (long a = 0; a < 3; a++)
        {
            long k = VoxelGrid.ChunkAtUv(f.Face, f.U + a * 0.0004, f.V);
            double g = @base.RadiusAt(f.Face, f.U, f.V);
            for (double depth = 16.0; depth < 60L; depth += 9.6)
            {
                keys.Add(VoxelGrid.SectionKey(k, VoxelGrid.SectionOfLayer(VoxelGrid.LayerAt(sea, g - depth))));
            }
        }
        Comprobar.Test("la densidad guardada por trabajo no cambia la luz ni los puntos", () =>
        {
            var alone = D.Build(new DartList<DigChunkMesh>(), l1_ =>
            {
                foreach (long k in keys)
                {
                    l1_.Add(DigChunkMesherLib.BuildDigSection(@base, @field, k, new DartList<DigOp>(), 15L));
                }
            });
            var shared = DigChunkMesherLib.WithLightCells<DartList<DigChunkMesh>>(() => D.Build(new DartList<DigChunkMesh>(), l2_ =>
            {
                foreach (long k in keys)
                {
                    l2_.Add(DigChunkMesherLib.BuildDigSection(@base, @field, k, new DartList<DigOp>(), 15L));
                }
            }));
            for (long i = 0; i < keys.Length; i++)
            {
                Comprobar.Expect(shared[i].Uvs, alone[i].Uvs);
                Comprobar.Expect(shared[i].Spots, alone[i].Spots);
            }
        });
        Comprobar.Test("la roca de cueva lleva la luz en uv (cielo, bloque, por el AO)", () =>
        {
            long rock = 0;
            long lit = 0;
            foreach (long k in keys)
            {
                var m = DigChunkMesherLib.BuildDigSection(@base, @field, k, new DartList<DigOp>(), 15L);
                for (long v = 0; v < (D.DivInt(m.Colors.Length, 4)); v++)
                {
                    if ((double)m.Colors[v * 4 + 3] >= 0.8)
                    {
                        continue;
                    }
                    rock++;
                    double s = (double)m.Uvs[v * 2];
                    double b = (double)m.Uvs[v * 2 + 1] - DigChunkMesherLib.BakedMark;
                    // uv.y de 2 a 3: la marca (sin alfombra de copas, que va con 10).
                    Comprobar.Expect(s, Comprobar.InInclusiveRange(0.0, 1.0));
                    Comprobar.Expect(b, Comprobar.InInclusiveRange(0.0, 1.0));
                    if (s > 0L || b > 0L)
                    {
                        lit++;
                    }
                }
            }
            Comprobar.Expect(rock, Comprobar.GreaterThan(0L));
            // Algo de luz llega (hongos o cielo), pero no a todo.
            Comprobar.Expect(lit, Comprobar.GreaterThan(0L));
            Comprobar.Expect(lit, Comprobar.LessThan(rock));
        });
    }
}
