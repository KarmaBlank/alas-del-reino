// Traducido de test/features/race/gate_meshes_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Race;

public static partial class GateMeshesTestLib
{

    /// <summary>`carreras_tierra_agua.md` §7: mallas chicas, facetadas y bien armadas.</summary>
    public static void MainOf()
    {
        void expectSound(MeshArraysOfMeshArrays m)
        {
            for (long t = 0; t < m.TriangleCount; t++)
            {
                var r1_ = D.Build(new DartList<long>(), l2_ =>
                {
                    for (long k = 0; k < 3; k++)
                    {
                        l2_.Add((long)m.Indices[t * 3 + k]);
                    }
                });
                long a = r1_[0];
                long b = r1_[1];
                long c = r1_[2];
                var n = m.Normal(a);
                Comprobar.Expect(n.Length, Comprobar.CloseTo(1L, 1e-4));
                var face = (m.Position(b) - m.Position(a)).Cross(m.Position(c) - m.Position(a));
                // El orden de los vértices y la normal dicen lo mismo.
                Comprobar.Expect(face.Dot(n), Comprobar.GreaterThan(0L));
            }
        }
        Comprobar.Test("arco de piedra: ≤ 160 triángulos, deja pasar el aro", () =>
        {
            const double lift = 1.6;
            var m = GateMeshes.Arch(lift: lift);
            Comprobar.Expect(m.TriangleCount, Comprobar.LessThanOrEqualTo(160L));
            expectSound(m);
            for (long i = 0; i < m.VertexCount; i++)
            {
                var p = m.Position(i);
                if (System.Math.Abs(p.X) < RaceRing.Radius - 0.9)
                {
                    // Solo el dintel cruza el paso, y por encima del aro.
                    Comprobar.Expect(p.Y, Comprobar.GreaterThan(lift + RaceRing.Radius));
                }
            }
        });
        Comprobar.Test("boyas, poste, muelle y arena: chicos y bien armados", () =>
        {
            var buoys = GateMeshes.Buoys();
            Comprobar.Expect(buoys.TriangleCount, Comprobar.LessThanOrEqualTo(120L));
            expectSound(buoys);
            expectSound(GateMeshes.Post());
            expectSound(GateMeshes.Dock());
            var arena = GateMeshes.Arena(radius: 14.0, banner: Vector3.Create(0.8, 0.2, 0.2));
            expectSound(arena);
            Comprobar.Expect(arena.TriangleCount, Comprobar.LessThanOrEqualTo(400L));
        });
    }
}
