// Traducido de test/features/liquid/liquid_mesh_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Liquid;

public static partial class LiquidMeshTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("un laguito: tapas arriba y nada de cascada", () =>
        {
            var t = new ToyTerrain();
            for (long i = 0; i < 3; i++)
            {
                for (long j = 0; j < 3; j++)
                {
                    t.Dug.Add(ToyTerrainLib.CellOf(i, j, 0L));
                }
            }
            var s = new LiquidSim(t);
            s.Pour(ToyTerrainLib.CellOf(1L, 1L, 0L), 9L * 64L);
            s.RunTicks(50L);
            var m = LiquidMesherLib.BuildLiquidMesh(LiquidSim.ChunkOf(ToyTerrainLib.CellOf(0L, 0L, 0L)), s, 12500.0);
            Comprobar.Expect(m.IsEmpty, Comprobar.IsFalse);
            long tops = 0;
            long falls = 0;
            for (long v = 3; v < m.Colors.Length; v += 4L)
            {
                if ((double)m.Colors[v] == LiquidFace.Top)
                {
                    tops++;
                }
                if ((double)m.Colors[v] == LiquidFace.Fall)
                {
                    falls++;
                }
            }
            Comprobar.Expect(tops, 9L * 4L);
            // 9 tapas de 4 vértices
            Comprobar.Expect(falls, 0L);
            Comprobar.Expect(m.Feet, Comprobar.IsEmpty);
            // Relativa al origen: nada lejos (precisión a radio 12 500).
            foreach (double x in m.Positions)
            {
                Comprobar.Expect(System.Math.Abs(x), Comprobar.LessThan(5L));
            }
        });
        Comprobar.Test("agua que cae: cortina de cascada con pie", () =>
        {
            var t = new ToyTerrain();
            t.Stone = true;
            for (long l = 1; l <= 5; l++)
            {
                t.Placed.Add(ToyTerrainLib.CellOf(0L, 0L, l));
            }
            var s = new LiquidSim(t);
            s.Pour(ToyTerrainLib.CellOf(1L, 0L, 5L), 64L);
            s.RunTicks(1L);
            // a medio caer
            var m = LiquidMesherLib.BuildLiquidMesh(LiquidSim.ChunkOf(ToyTerrainLib.CellOf(1L, 0L, 4L)), s, 12500.0);
            long falls = 0;
            for (long v = 3; v < m.Colors.Length; v += 4L)
            {
                if ((double)m.Colors[v] == LiquidFace.Fall)
                {
                    falls++;
                }
            }
            Comprobar.Expect(falls, Comprobar.GreaterThan(0L));
        });
        Comprobar.Test("el planeta: el mar es fuente y la tierra firme no", () =>
        {
            var sampler = new TerrainSampler(new PlanetConfig(seed: 7L));
            var t = new PlanetLiquidTerrain(sampler, (long _1) => null);
            long sea = 0;
            long land = 0;
            for (long k = 0; k < 400; k++)
            {
                long col = VoxelGrid.ColumnKey(D.Mod(k, 6), 3000 + (D.Mod((k * 317), 120000)), 9000 + (D.Mod((k * 7919), 110000)));
                long? st = t.SourceTop(col);
                long top = t.NaturalTop(col);
                if (st is not null)
                {
                    sea++;
                    Comprobar.Expect(t.Soaks(VoxelGrid.CellKey(col, top)), Comprobar.IsFalse);
                }
                else
                {
                    land++;
                    // Lo de arriba de lo natural es aire; lo de abajo, sólido.
                    Comprobar.Expect(t.Solid(VoxelGrid.CellKey(col, top)), Comprobar.IsTrue);
                    Comprobar.Expect(t.Solid(VoxelGrid.CellKey(col, top + 1)), Comprobar.IsFalse);
                }
            }
            Comprobar.Expect(sea, Comprobar.GreaterThan(0L));
            Comprobar.Expect(land, Comprobar.GreaterThan(0L));
        });
    }
}
