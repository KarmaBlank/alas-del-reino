// Traducido de test/features/planet/far_terrain_group_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Planet;

public static partial class FarTerrainGroupTestLib
{

    public static void MainOf()
    {
        Comprobar.Test(("los índices del grupo apuntan a los vértices de su parche " + "(rendimiento.md §9.10)"), () =>
        {
            const long res = 8;
            const long verts = 113;
            uint[] one = TerrainPatchBuilderLib.TerrainPatchIndices(res);
            uint[] all = FarTerrainGroup.RepeatedIndices(one, verts, 3L);
            Comprobar.Expect(all.Length, one.Length * 3);
            for (long pLoop = 0; pLoop < 3; pLoop++)
            {
                long p = pLoop;
                uint[] part = DartTyped.Uint32ListSublistView(all, p * one.Length, (p + 1) * one.Length);
                for (long i = 0; i < one.Length; i++)
                {
                    Comprobar.Expect((long)part[i], (long)one[i] + p * verts);
                }
                Comprobar.Expect(D.Wide(part).Every((long v) => v >= p * verts && v < (p + 1) * verts), Comprobar.IsTrue);
            }
        });
    }
}
