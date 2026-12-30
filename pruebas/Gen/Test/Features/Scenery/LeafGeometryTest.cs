// Traducido de test/features/scenery/leaf_geometry_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class LeafGeometryTestLib
{

    /// <summary>Etapa 1 de la vegetación matemática (`scenery_v2.md` §26.1).</summary>
    public static void MainOf()
    {
        Comprobar.Group("hoja paramétrica (§26.1)", () =>
        {
            Comprobar.Test("cuesta pocos triángulos por especie", () =>
            {
                Comprobar.Expect(LeafGeometryLib.BuildLeaf(LeafParams.Oak).TriangleCount, 28L);
                Comprobar.Expect(LeafGeometryLib.BuildLeaf(LeafParams.Pointed).TriangleCount, 20L);
                Comprobar.Expect(LeafGeometryLib.BuildLeaf(LeafParams.Needle, petiole: 0.0).TriangleCount, 8L);
            });
            Comprobar.Test("el contorno nace y termina en punta, y es más ancho al medio", () =>
            {
                foreach (var k in LeafKind.Values)
                {
                    var p = LeafParams.Of(k);
                    Comprobar.Expect(p.HalfWidth(0.0), 0L, reason: k.EnumName);
                    Comprobar.Expect(p.HalfWidth(1.0), 0L, reason: k.EnumName);
                    Comprobar.Expect(p.HalfWidth(0.5), Comprobar.GreaterThan(p.HalfWidth(0.05)), reason: k.EnumName);
                }
            });
            Comprobar.Test("el roble tiene lóbulos: el borde sube y baja", () =>
            {
                var p = LeafParams.Oak;
                long turns = 0;
                double? last = default;
                for (long i = 1; i < 100; i++)
                {
                    double d = p.HalfWidth((double)(i + 1) / 100) - p.HalfWidth((double)i / 100);
                    if ((last is not null) && (D.Sign(d) != D.Sign(last.Value)) && System.Math.Abs(d) > 1e-6)
                    {
                        turns++;
                    }
                    last = d;
                }
                // Tres crestas: subir, bajar, subir… (5 cambios o más).
                Comprobar.Expect(turns, Comprobar.GreaterThanOrEqualTo(5L));
                var pointed = LeafParams.Pointed;
                Comprobar.Expect(pointed.HalfWidth(0.3) > pointed.HalfWidth(0.9), Comprobar.IsTrue);
            });
            Comprobar.Test("la cara de arriba mira arriba y la mitad simétrica", () =>
            {
                foreach (var k in LeafKind.Values)
                {
                    var m = LeafGeometryLib.BuildLeaf(LeafParams.Of(k));
                    double left = 0.0;
                    double right = 0.0;
                    for (long i = 0; i < m.VertexCount; i++)
                    {
                        Comprobar.Expect(m.Normal(i).Y, Comprobar.GreaterThan(0L), reason: k.EnumName);
                        double z = m.Position(i).Z;
                        if (z < 0L)
                        {
                            left -= z;
                        }
                        if (z > 0L)
                        {
                            right += z;
                        }
                        // Largo 1 desde el origen (más el pecíolo).
                        Comprobar.Expect(m.Position(i).X, Comprobar.InInclusiveRange(-0.2, 1.0001));
                    }
                    Comprobar.Expect(left, Comprobar.CloseTo(right, 1e-4), reason: k.EnumName);
                }
            });
            Comprobar.Test("el pliegue del nervio: las dos mitades inclinadas en V", () =>
            {
                var m = LeafGeometryLib.BuildLeaf(LeafParams.Pointed, petiole: 0.0);
                // Mismo punto del nervio, una normal por mitad, inclinadas hacia
                // lados opuestos.
                bool opposite = false;
                for (long i = 0; i < m.VertexCount && (!opposite); i++)
                {
                    for (long j = i + 1; j < m.VertexCount; j++)
                    {
                        if (m.Position(i).DistanceTo(m.Position(j)) < 1e-6 && m.Normal(i).Z * m.Normal(j).Z < (-0.01))
                        {
                            opposite = true;
                            break;
                        }
                    }
                }
                Comprobar.Expect(opposite, Comprobar.IsTrue);
            });
            Comprobar.Test("los triángulos miran arriba (orden antihorario)", () =>
            {
                foreach (var k in LeafKind.Values)
                {
                    var m = LeafGeometryLib.BuildLeaf(LeafParams.Of(k));
                    for (long t = 0; t < m.Indices.Length; t += 3L)
                    {
                        var a = m.Position((long)m.Indices[t]);
                        var b = m.Position((long)m.Indices[t + 1]);
                        var c = m.Position((long)m.Indices[t + 2]);
                        Comprobar.Expect((b - a).Cross(c - a).Y, Comprobar.GreaterThanOrEqualTo(-1e-9), reason: k.EnumName);
                    }
                }
            });
        });
    }
}
