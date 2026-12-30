// Traducido de test/features/digging/cuevas_lod4_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class CuevasLod4TestLib
{

    /// <summary>
    /// La cuarta resolución de las bocas y barrancos lejanos
    /// (`cuevas_v2.md` §13.10).
    /// </summary>
    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L);
        var @base = DigBase.Of(config);
        double sea = config.Radius;
        var @field = new CaveField(42L, sea);
        double ground(Vector3 d)
        {
            (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
            return @base.RadiusAt(f.Face, f.U, f.V);
        }
        // Tierra alta (como en cuevas_v2_test).
        Vector3 up = default;
        {
            Vector3 found = default;
            for (long a = 20; a < 40 && (found is null); a++)
            {
                double u = (-1L) + (((a + 0.5) * 2L) / 48L);
                double v = (-1L) + ((25.5 * 2L) / 48L);
                if (@base.RadiusAt(0L, u, v) > sea + 20L)
                {
                    found = VoxelGrid.Direction(0L, u, v);
                }
            }
            up = found;
        }
        var e1 = up.Cross(Vector3.Create(0.0, 0.0, 1.0)).Normalized();
        DartList<Vector3> points(DigChunkMesh m)
        {
            return D.Build(new DartList<Vector3>(), l1_ =>
            {
                for (long v = 0; v < (D.DivInt(m.Positions.Length, 3)); v++)
                {
                    l1_.Add(Vector3.Create((double)m.Positions[v * 3], (double)m.Positions[v * 3 + 1], (double)m.Positions[v * 3 + 2]) + m.Origin);
                }
            });
        }
        Comprobar.Test(("cuarta resolución: ~4 veces menos triángulos que la media, " + "y la misma forma"), () =>
        {
            long half = 0;
            long quarter = 0;
            for (long a = -8; a <= 8; a += 2L)
            {
                var dir = ((up * sea) + (e1 * (a * 3.0))).Normalized();
                (long Face, double U, double V) f = VoxelGrid.FaceUv(dir);
                long k = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
                double g = ground(dir);
                foreach (long s in DigChunkMesherLib.SectionsBetween(sea, g - 70L, g - 16L))
                {
                    long key = VoxelGrid.SectionKey(k, s);
                    var m2 = DigChunkMesherLib.BuildDigSection(@base, @field, key, new DartList<DigOp>(), 15L, stride: 2L);
                    var m4 = DigChunkMesherLib.BuildDigSection(@base, @field, key, new DartList<DigOp>(), 15L, stride: 4L);
                    half += m2.TriangleCount;
                    quarter += m4.TriangleCount;
                    foreach (var p in points(m4).Take(400L))
                    {
                        double gp = ground(p.Normalized());
                        Comprobar.Expect(System.Math.Abs(@field.Density(p.X, p.Y, p.Z, gp)), Comprobar.LessThan(1.4));
                    }
                }
            }
            Comprobar.Expect(half, Comprobar.GreaterThan(300L));
            Comprobar.Expect((double)quarter / half, Comprobar.InInclusiveRange(0.12, 0.4));
        });
        Comprobar.Test("entre media y cuarta, el faldón de la cuarta tapa la rendija", () =>
        {
            long @checked = 0;
            for (long a = -20; a <= 20 && @checked < 20; a += 2L)
            {
                var dir = ((up * sea) + (e1 * (a * 3.0))).Normalized();
                (long Face, double U, double V) f = VoxelGrid.FaceUv(dir);
                long k = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
                double g = ground(dir);
                var list = DigChunkMesherLib.SectionsBetween(sea, g - 70L, g - 16L).ToList();
                for (long i = 0; i + 1 < list.Length && @checked < 20; i++)
                {
                    var low = DigChunkMesherLib.BuildDigSection(@base, @field, VoxelGrid.SectionKey(k, list[i]), new DartList<DigOp>(), 15L, stride: 2L);
                    var high = DigChunkMesherLib.BuildDigSection(@base, @field, VoxelGrid.SectionKey(k, list[i + 1]), new DartList<DigOp>(), 15L, stride: 4L, skirt: DigSides.Low);
                    if (low.IsEmpty || high.IsEmpty)
                    {
                        continue;
                    }
                    if ((low.Touches & DigSides.High) == 0)
                    {
                        continue;
                    }
                    double top = sea + (list[i + 1] * VoxelGrid.SectionLayers) * VoxelGrid.Layer;
                    var hp = points(high);
                    foreach (var p in points(low))
                    {
                        if (System.Math.Abs((p.Length - top)) > 0.35)
                        {
                            continue;
                        }
                        double best = DartDouble.Infinity;
                        foreach (var c in hp)
                        {
                            best = System.Math.Min(best, c.DistanceTo(p));
                        }
                        Comprobar.Expect(best, Comprobar.LessThan(0.9));
                        @checked++;
                    }
                }
            }
            Comprobar.Expect(@checked, Comprobar.GreaterThan(5L));
        });
    }
}
