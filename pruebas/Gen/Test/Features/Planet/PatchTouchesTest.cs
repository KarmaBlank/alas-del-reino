// Traducido de test/features/planet/patch_touches_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Planet;

public static partial class PatchTouchesTestLib
{

    /// <summary>
    /// Buscar los trozos de un parche da lo mismo que recorrerlos todos
    /// (`rendimiento.md` §4.9).
    /// </summary>
    public static void MainOf()
    {
        bool slow(PatchKey k, DartSet<long> chunks)
        {
            const double w = 0.000244140625;
            return chunks.Any((long c) =>
            {
                double u = (-1L) + VoxelGrid.CiOf(c) * w;
                double v = (-1L) + VoxelGrid.CjOf(c) * w;
                return (VoxelGrid.FaceOfChunk(c) == k.Face) && u + w > k.U0 && u < k.U0 + k.Size && v + w > k.V0 && v < k.V0 + k.Size;
            });
        }
        Comprobar.Test("al azar y en los bordes de la cara", () =>
        {
            var rnd = new DartRandom(3L);
            const long n = 8192;
            long yes = 0;
            long no = 0;
            for (long round = 0; round < 400; round++)
            {
                long ci = DartList<long>.Of(new long[] { 0L, n - 1, rnd.NextInt(n) })[D.Mod(round, 3)];
                long cj = DartList<long>.Of(new long[] { n - 1, rnd.NextInt(n), 0L })[D.Mod(round, 3)];
                long spread = 1 + rnd.NextInt(40L);
                var chunks = D.Build(new DartSet<long>(), l1_ =>
                {
                    for (long i = 0; i < 1 + rnd.NextInt(300L); i++)
                    {
                        l1_.Add(VoxelGrid.ChunkKey((rnd.NextInt(8L) == 0) ? 3L : 2L, D.Clamp((ci + rnd.NextInt(2 * spread) - spread), 0L, n - 1), D.Clamp((cj + rnd.NextInt(2 * spread) - spread), 0L, n - 1)));
                    }
                });
                for (long level = 0; level < 10; level++)
                {
                    long side = D.Shl(1L, level);
                    long x = D.DivInt((ci * side), n);
                    long y = D.DivInt((cj * side), n);
                    for (long dx = -2; dx <= 2; dx++)
                    {
                        var k = new PatchKey(2L, level, D.Clamp((x + dx), 0L, side - 1), D.Clamp((y + rnd.NextInt(5L) - 2), 0L, side - 1));
                        bool want = slow(k, chunks);
                        if (want)
                        {
                            yes++;
                        }
                        else
                        {
                            no++;
                        }
                        Comprobar.Expect(TerrainRenderer.PatchTouches(k, chunks), want);
                    }
                }
            }
            Comprobar.Expect(yes, Comprobar.GreaterThan(1000L));
            Comprobar.Expect(no, Comprobar.GreaterThan(1000L));
        });
    }
}
