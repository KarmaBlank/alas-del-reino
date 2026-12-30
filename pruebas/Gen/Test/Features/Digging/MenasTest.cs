// Traducido de test/features/digging/menas_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class MenasTestLib
{

    /// <summary>
    /// Las menas (`picar.md` §14): vetas de cobre y hierro y racimos de
    /// cristal en la piedra, iguales en todas las máquinas, más ricas hondo y
    /// junto a las cuevas.
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Test("los códigos que se guardan no cambian", () =>
        {
            Comprobar.Expect(DigMaterial.Clay.Index, 7L);
            Comprobar.Expect(DigMaterial.Copper.Index, 8L);
            Comprobar.Expect(DigMaterial.Iron.Index, 9L);
            Comprobar.Expect(DigMaterial.Crystal.Index, 10L);
            var op = DigOp.Add(Vector3.Create(0.0, 12500.0, 0.0), DigMaterial.Crystal);
            Comprobar.Expect(DigOp.FromList(op.ToList()), op);
        });
        Comprobar.Test("golpes, lo que dan y color propio", () =>
        {
            Comprobar.Expect(DigRules.Hits(DigMaterial.Copper), 4L);
            Comprobar.Expect(DigRules.Hits(DigMaterial.Iron), 5L);
            Comprobar.Expect(DigRules.Hits(DigMaterial.Crystal), 3L);
            Comprobar.Expect(DigRules.YieldOf(DigMaterial.Copper), "mena_cobre");
            Comprobar.Expect(DigRules.YieldOf(DigMaterial.Iron), "mena_hierro");
            Comprobar.Expect(DigRules.YieldOf(DigMaterial.Crystal), "cristal");
            var top = new LinearColor(0.2, 0.4, 0.1);
            (double, double, double) stone = DigRules.Color(DigMaterial.Stone, top);
            foreach (var m in DartList<DigMaterial>.Of(new DigMaterial[] { DigMaterial.Copper, DigMaterial.Iron, DigMaterial.Crystal }))
            {
                Comprobar.Expect(DigRules.IsRock(m), Comprobar.IsTrue);
                (double, double, double) c = DigRules.Color(m, top);
                double diff = System.Math.Abs((c.Item1 - stone.Item1)) + System.Math.Abs((c.Item2 - stone.Item2)) + System.Math.Abs((c.Item3 - stone.Item3));
                Comprobar.Expect(diff, Comprobar.GreaterThan(0.2), reason: $"{D.S(m)} se confunde con la piedra");
            }
            Comprobar.Expect(DigRules.IsRock(DigMaterial.Soil), Comprobar.IsFalse);
        });
        Comprobar.Test("deterministas por semilla y punto", () =>
        {
            long same = 0;
            long differ = 0;
            for (long k = 0; k < 2000; k++)
            {
                double x = k * 0.37;
                double y = 12500.0 + (D.Mod(k, 7));
                double z = k * 0.11;
                var a = DigOres.At(7L, x, y, z, 6.0);
                Comprobar.Expect(DigOres.At(7L, x, y, z, 6.0), a);
                if (a == DigOres.At(8L, x, y, z, 6.0))
                {
                    same++;
                }
                else
                {
                    differ++;
                }
            }
            Comprobar.Expect(differ, Comprobar.GreaterThan(50L));
            Comprobar.Expect(same, Comprobar.GreaterThan(differ));
        });
        Comprobar.Test("ninguna arriba; más ricas hondo; hierro y cristal solo hondo", () =>
        {
            foreach (var m in DartList<DigMaterial>.Of(new DigMaterial[] { DigMaterial.Copper, DigMaterial.Iron, DigMaterial.Crystal }))
            {
                Comprobar.Expect(DigOres.Share(7L, m, 0.5), 0L);
            }
            // Hierro y cristal: bolsas con el centro desde 2 u (§15.2) y radio
            // ≤ 0,9 u; las vetas de hierro, desde 4 u.
            Comprobar.Expect(DigOres.Share(7L, DigMaterial.Iron, 1.05), 0L);
            Comprobar.Expect(DigOres.Share(7L, DigMaterial.Crystal, 1.05), 0L);
            double copper2 = DigOres.Share(7L, DigMaterial.Copper, 2.0);
            double copper11 = DigOres.Share(7L, DigMaterial.Copper, 11.0);
            Comprobar.Expect(copper2, Comprobar.InInclusiveRange(0.02, 0.08));
            Comprobar.Expect(copper11, Comprobar.GreaterThan(copper2));
            double iron10 = DigOres.Share(7L, DigMaterial.Iron, 10.0);
            Comprobar.Expect(iron10, Comprobar.InInclusiveRange(0.04, 0.14));
            // El cristal, más raro que el metal.
            double crystal10 = DigOres.Share(7L, DigMaterial.Crystal, 10.0);
            Comprobar.Expect(crystal10, Comprobar.InInclusiveRange(0.01, 0.07));
            Comprobar.Expect(crystal10, Comprobar.LessThan(iron10));
        });
        Comprobar.Test("junto a una cueva hay más", () =>
        {
            long plain = 0;
            long cave = 0;
            for (long k = 0; k < 6000; k++)
            {
                double x = k * 0.53;
                double y = 12500.0 + (D.Mod(k, 31)) * 0.4;
                double z = k * 0.29;
                if (DigOres.At(3L, x, y, z, 5.0) is not null)
                {
                    plain++;
                }
                if (DigOres.At(3L, x, y, z, 5.0, cave: 1.0) is not null)
                {
                    cave++;
                }
            }
            Comprobar.Expect(cave, Comprobar.GreaterThan(plain * 1.3));
        });
        Comprobar.Test("solo la piedra natural es mena: lo sumado y la tierra no", () =>
        {
            bool found = false;
            for (long k = 0; k < 4000 && (!found); k++)
            {
                double x = k * 0.41;
                double y = 12500.0;
                double z = k * 0.17;
                var m = DigOres.Refine(7L, DigMaterial.Stone, false, x, y, z, 8.0);
                if (m != DigMaterial.Stone)
                {
                    found = true;
                    Comprobar.Expect(DigOres.Refine(7L, DigMaterial.Stone, true, x, y, z, 8.0), DigMaterial.Stone);
                    Comprobar.Expect(DigOres.Refine(7L, DigMaterial.Soil, false, x, y, z, 8.0), DigMaterial.Soil);
                }
            }
            Comprobar.Expect(found, Comprobar.IsTrue);
        });
        Comprobar.Test("las vetas se ven en la pared de un pozo hondo", () =>
        {
            var @base = DigBase.Of(new PlanetConfig(seed: 42L));
            long chunk = VoxelGrid.ChunkKey(2L, 3000L, 3100L);
            long face = VoxelGrid.FaceOfChunk(chunk);
            long i = VoxelGrid.CiOf(chunk) * VoxelGrid.Chunk + 8;
            long j = VoxelGrid.CjOf(chunk) * VoxelGrid.Chunk + 8;
            var dir = VoxelGrid.ColumnDirection(VoxelGrid.ColumnKey(face, i, j));
            (long Face, double U, double V) f = VoxelGrid.FaceUv(dir);
            double top = @base.RadiusAt(f.Face, f.U, f.V);
            // Un pozo de 1,1 u de radio hasta 10 u.
            var ops = D.Build(new DartList<DigOp>(), l1_ =>
            {
                for (long k = 0; k < 40; k++)
                {
                    l1_.Add(DigOp.Carve(dir * (top - 0.3 - 0.25 * k), radius: 1.1));
                }
            });
            var m = DigChunkMesherLib.BuildDigChunk(@base, chunk, ops, 0L);
            var colors = D.Build(new DartMap<DigMaterial, (double, double, double)>(), l2_ =>
            {
                foreach (var o in DartList<DigMaterial>.Of(new DigMaterial[] { DigMaterial.Copper, DigMaterial.Iron, DigMaterial.Crystal }))
                {
                    l2_[o] = DigRules.Color(o, new LinearColor(0.0, 0.0, 0.0));
                }
            });
            long ore = 0;
            for (long k = 0; k < (D.DivInt(m.Colors.Length, 4)); k++)
            {
                (double, double, double) c = ((double)m.Colors[k * 4], (double)m.Colors[k * 4 + 1], (double)m.Colors[k * 4 + 2]);
                foreach ((double, double, double) o in colors.Values)
                {
                    if (System.Math.Abs((c.Item1 - o.Item1)) < 1e-3 && System.Math.Abs((c.Item2 - o.Item2)) < 1e-3 && System.Math.Abs((c.Item3 - o.Item3)) < 1e-3)
                    {
                        ore++;
                    }
                }
            }
            Comprobar.Expect(ore, Comprobar.GreaterThan(5L));
        });
    }
}
