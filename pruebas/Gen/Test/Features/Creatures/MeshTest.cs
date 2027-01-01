// Traducido de test/features/creatures/mesh_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class MeshTestLib
{

    public static void MainOf()
    {
        foreach (var s in CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s2) => s2.Implemented && (s2.Plan != BodyPlan.Bird)))
        {
            Comprobar.Test($"#{s.Number} {s.Name}: malla dentro del presupuesto (§10.2)", () =>
            {
                foreach (long seed in DartList<long>.Of(new long[] { 0L, 7L, 99L }))
                {
                    var g = CreatureGenome.Create(s, seed);
                    var a = new CreatureMesh(g);
                    var b = new CreatureMesh(g, reduced: true);
                    long tris = a.Main.TriangleCount + a.Glow.TriangleCount;
                    Comprobar.Expect(tris, Comprobar.InInclusiveRange(900L, CreatureMesh.Budget(s.Number)));
                    Comprobar.Expect(b.Main.TriangleCount + b.Glow.TriangleCount, Comprobar.LessThan(tris + 1));
                    long joints = a.Body.Joints.Length;
                    Comprobar.Expect(a.Main.JointOfVertex.Every((long j) => j >= 0 && j < joints), Comprobar.IsTrue);
                    Comprobar.Expect(a.Main.Positions.Every((double v) => double.IsFinite(v)), Comprobar.IsTrue);
                    float[] inter = a.Main.Interleaved();
                    Comprobar.Expect(inter.Length, a.Main.VertexCount * 26);
                }
            });
        }
    }
}
