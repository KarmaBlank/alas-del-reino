// Traducido de test/features/resources/resource_meshes_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Resources;

public static partial class ResourceMeshesTestLib
{

    /// <summary>Fracción de caras que miran hacia afuera de [center] (piezas convexas).</summary>
    public static double _outward(MeshArrays m, Vector3 center)
    {
        float[] p = m.Positions;
        uint[] idx = m.Indices;
        float[] n = m.Normals;
        long good = 0;
        for (long k = 0; k < idx.Length; k += 3L)
        {
            long i = (long)idx[k];
            var c = new Vector3(default(Vector3.CtorZero));
            for (long j = 0; j < 3; j++)
            {
                long v = (long)idx[k + j];
                c.Add(Vector3.Create((double)p[v * 3], (double)p[v * 3 + 1], (double)p[v * 3 + 2]));
            }
            c.Scale((double)1L / 3L);
            var nn = Vector3.Create((double)n[i * 3], (double)n[i * 3 + 1], (double)n[i * 3 + 2]);
            if (nn.Dot(c - center) > 0L)
            {
                good++;
            }
        }
        return good / ((double)idx.Length / 3);
    }

    public static void MainOf()
    {
        Comprobar.Test("tronco y guijarro con las caras hacia afuera (recursos.md §5)", () =>
        {
            Comprobar.Expect(ResourceMeshesTestLib._outward(ResourceMeshes.Log(), new Vector3(default(Vector3.CtorZero))), 1L);
            var peb = ResourceMeshes.Pebble();
            Comprobar.Expect(ResourceMeshesTestLib._outward(peb, Vector3.Create(0.0, 0.015, 0.0)), 1L);
            Comprobar.Expect(ResourceMeshesTestLib._outward(ResourceMeshes.Flame(), Vector3.Create(0.0, 0.1, 0.0)), 1L);
        });
        Comprobar.Test("cada objeto tiene malla", () =>
        {
            foreach (var d in Items.All)
            {
                Comprobar.Expect(ResourceMeshes.Item(d.Id).TriangleCount, Comprobar.GreaterThan(0L), reason: d.Id);
            }
            Comprobar.Expect(ResourceMeshes.Campfire().TriangleCount, Comprobar.GreaterThan(50L));
            Comprobar.Expect(ResourceMeshes.Bed().TriangleCount, Comprobar.GreaterThan(20L));
        });
    }
}
