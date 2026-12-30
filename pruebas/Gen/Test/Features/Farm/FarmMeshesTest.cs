// Traducido de test/features/farm/farm_meshes_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Farm;

public static partial class FarmMeshesTestLib
{

    public static void MainOf()
    {
        void check(MeshArraysOfMeshArrays m, double half)
        {
            Comprobar.Expect(m.TriangleCount, Comprobar.GreaterThan(10L));
            for (long i = 0; i < m.VertexCount; i++)
            {
                Comprobar.Expect(m.Normal(i).Length, Comprobar.CloseTo(1L, 1e-4));
                var p = m.Position(i);
                Comprobar.Expect(System.Math.Abs(p.X), Comprobar.LessThanOrEqualTo(half + 1e-6));
                Comprobar.Expect(System.Math.Abs(p.Z), Comprobar.LessThanOrEqualTo(half + 1e-6));
            }
        }
        Comprobar.Test("la tierra arada entra en su celda y mira hacia arriba", () =>
        {
            var m = FarmMeshes.Soil();
            check(m, BaseRules.Cell / 2L);
            // Las caras de arriba de los surcos tienen normal hacia arriba.
            long up = 0;
            for (long i = 0; i < m.VertexCount; i++)
            {
                if (m.Normal(i).Y > 0.9)
                {
                    up++;
                }
            }
            Comprobar.Expect(up, Comprobar.GreaterThan(12L));
        });
        Comprobar.Test("la jaula es chica", () => { check(FarmMeshes.Cage(), 0.17); });
        Comprobar.Test("el cantero asoma sobre el suelo (no lo tapa el terreno)", () =>
        {
            var m = FarmMeshes.Soil();
            double top = -1.0;
            for (long i = 0; i < m.VertexCount; i++)
            {
                top = (top > m.Position(i).Y) ? top : m.Position(i).Y;
            }
            Comprobar.Expect(top, Comprobar.GreaterThanOrEqualTo(FarmMeshes.SoilTop + 0.02));
            Comprobar.Expect(FarmMeshes.SoilTop, Comprobar.GreaterThanOrEqualTo(0.04));
        });
        Comprobar.Test("el cantero es tierra lisa y oscura, con talud y no escalón", () =>
        {
            var m = FarmMeshes.Soil();
            for (long i = 0; i < m.VertexCount; i++)
            {
                // Marca lisa (alfa 1): sin vetas de piedra.
                Comprobar.Expect((double)m.Colors[i * 4 + 3], 1.0);
                // Oscura pero no negra: ni tostado claro (#5a3d26 tal cual) ni casi
                // 0 (en lineal salía negra en pantalla).
                Comprobar.Expect((double)m.Colors[i * 4], Comprobar.LessThanOrEqualTo(FarmMeshes.SoilColor.X * 1.09 + 1e-6));
                Comprobar.Expect((double)m.Colors[i * 4], Comprobar.InInclusiveRange(0.12, 0.3));
                // Sobre el suelo no hay paredes verticales: solo taludes.
                var p = m.Position(i);
                var n = m.Normal(i);
                if (System.Math.Abs(n.Y) < 0.05)
                {
                    bool onClod = p.Y > 0.02 && System.Math.Abs(p.X) < (BaseRules.Cell / 2L) - 0.06;
                    bool onRidge = p.Y > 0.02 && System.Math.Abs(p.X) >= (BaseRules.Cell / 2L) - 0.07;
                    Comprobar.Expect(p.Y <= 1e-6 || onClod || onRidge, Comprobar.IsTrue, reason: $"pared en {D.S(p)}");
                }
            }
            Comprobar.Expect(FarmMeshes.WetTint.X, Comprobar.InInclusiveRange(0.5, 0.75));
        });
    }
}
