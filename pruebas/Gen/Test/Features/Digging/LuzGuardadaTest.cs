// Traducido de test/features/digging/luz_guardada_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class LuzGuardadaTestLib
{

    /// <summary>
    /// `rendimiento.md` §10.13: guardar la densidad de las celdas de luz entre
    /// trabajos no cambia ninguna malla, y armar secciones vecinas cuesta menos.
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Test("las mallas salen idénticas y más baratas", () =>
        {
            var config = new PlanetConfig(seed: 42L);
            var @base = DigBase.Shared(config);
            var @field = CaveV3SwitchLib.CaveFieldOf(config, @base);
            double sea = config.Radius;
            Vector3 up = default;
            for (long a = 20; a < 40 && (up is null); a++)
            {
                double u = (-1L) + (((a + 0.5) * 2L) / 48L);
                double v = (-1L) + ((25.5 * 2L) / 48L);
                if (@base.RadiusAt(0L, u, v) > sea + 20L)
                {
                    up = VoxelGrid.Direction(0L, u, v);
                }
            }
            var e1 = up.Cross(Vector3.Create(0.0, 0.0, 1.0)).Normalized();
            DartList<long> keys = new DartList<long>();
            for (long a = -10; a <= 10; a++)
            {
                var dir = ((up * sea) + (e1 * (a * 2.4))).Normalized();
                (long Face, double U, double V) f = VoxelGrid.FaceUv(dir);
                long k = VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
                double g = @base.RadiusAt(f.Face, f.U, f.V);
                foreach (long s in DigChunkMesherLib.SectionsBetween(sea, g - 60L, g - 20L))
                {
                    keys.Add(VoxelGrid.SectionKey(k, s));
                }
            }
            long solid = 0;
            foreach (long stride in DartList<long>.Of(new long[] { 4L, 2L }))
            {
                var slow = new DartStopwatch();
                slow.Start();
                var alone = D.Build(new DartList<DigChunkMesh>(), l1_ =>
                {
                    foreach (long k in keys)
                    {
                        l1_.Add(DigChunkMesherLib.WithLightCells<DigChunkMesh>(() => DigChunkMesherLib.BuildDigSection(@base, @field, k, new DartList<DigOp>(), 15L, stride: stride)));
                    }
                });
                slow.Stop();
                var fast = new DartStopwatch();
                fast.Start();
                var kept = D.Build(new DartList<DigChunkMesh>(), l2_ =>
                {
                    foreach (long k in keys)
                    {
                        l2_.Add(((DigChunkMesh)(object)DigChunkMesherLib.BuildDigChunks((Caves: true, Chunks: DartList<(bool Cave, DartList<DartList<double>> Ops, long Section, long Sides, long Skirt, long Stride)>.Of(new (bool Cave, DartList<DartList<double>> Ops, long Section, long Sides, long Skirt, long Stride)[]
                        {
                            (Cave: false, Ops: new DartList<DartList<double>>(), Section: k, Sides: 15L, Skirt: 0L, Stride: stride),
                        }), Config: config)).Single));
                    }
                });
                fast.Stop();
                for (long i = 0; i < keys.Length; i++)
                {
                    var a = alone[i];
                    var b = kept[i];
                    Comprobar.Expect(b.Positions, a.Positions);
                    Comprobar.Expect(b.Normals, a.Normals);
                    Comprobar.Expect(b.Colors, a.Colors);
                    Comprobar.Expect(b.Uvs, a.Uvs);
                    Comprobar.Expect(b.Indices, a.Indices);
                    Comprobar.Expect(b.Spots, a.Spots);
                    if (!a.IsEmpty)
                    {
                        solid++;
                    }
                }
                D.Print(($"x{stride}: {keys.Length} secciones, " + $"{D.Round(((double)slow.ElapsedMicroseconds / keys.Length))} µs → " + $"{D.Round(((double)fast.ElapsedMicroseconds / keys.Length))} µs"));
            }
            Comprobar.Expect(solid, Comprobar.GreaterThan(20L));
        });
    }
}
