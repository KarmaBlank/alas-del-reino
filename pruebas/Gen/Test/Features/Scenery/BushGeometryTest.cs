// Traducido de test/features/scenery/bush_geometry_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class BushGeometryTestLib
{

    public static void MainOf()
    {
        // vegetacion_matematica.md §3.14: el arbusto de rosetas, barato.
        Comprobar.Test("arbusto de rosetas: presupuesto y matas que miran a la cámara", () =>
        {
            (MeshArraysOfMeshArrays Lod0, MeshArraysOfMeshArrays Lod1) b = BushGeometryLib.BuildRosetteBush(1L, height: 0.8);
            Comprobar.Expect(b.Lod0.TriangleCount, Comprobar.LessThanOrEqualTo(480L));
            Comprobar.Expect(b.Lod1.TriangleCount, Comprobar.LessThanOrEqualTo(160L));
            long cards = 0;
            for (long i = 0; i < b.Lod0.VertexCount; i++)
            {
                double a = (double)b.Lod0.Colors[i * 4 + 3];
                if (System.Math.Abs((a - SurfaceMark.CardLeaves)) < 1e-3)
                {
                    cards++;
                }
            }
            Comprobar.Expect(cards, Comprobar.GreaterThan(100L));
        });
        Comprobar.Test("arbusto de rosetas: redondo visto de frente (como la referencia)", () =>
        {
            // La silueta: las matas abiertas hacia quien mira desde +z.
            var m = LeafAtlasLib.ExpandBillboards(BushGeometryLib.BuildRosetteBush(3L, height: 1.0).Lod0, Vector3.Create(0.0, 0.0, 1.0), BushGeometryLib.RosetteClumpAtlas.Tiles);
            System.ValueTuple<MeshArraysOfMeshArrays> b = System.ValueTuple.Create(m);
            double minY = 1e9;
            double maxY = -1e9;
            double maxR = 0.0;
            for (long i = 0; i < b.Item1.VertexCount; i++)
            {
                var p = b.Item1.Position(i);
                minY = (p.Y < minY) ? p.Y : minY;
                maxY = (p.Y > maxY) ? p.Y : maxY;
                double r = System.Math.Abs(p.X);
                maxR = (r > maxR) ? r : maxR;
            }
            Comprobar.Expect((2L * maxR) / (maxY - minY), Comprobar.InInclusiveRange(1.0, 1.45));
        });
    }
}
