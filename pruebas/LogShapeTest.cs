#nullable disable
namespace Worldloom.Test.Features.Resources;
using Worldloom.Features.Resources.Domain;
using Worldloom.Features.Scenery.Data;

/// <summary>El tronco caído es el del árbol en pie, sin ramas ni hojas (`recursos.md` §5.11.7).</summary>
public static class LogShapeTestLib
{
    public static void MainOf()
    {
        foreach (var kind in PlantKind.Values.Where((PlantKind k) => k.IsTree))
            Comprobar.Test($"{kind.EnumName}: el tronco caído tiene el grosor del que estaba en pie", () =>
            {
                for (long v = 0; v < PlantGeneratorLib.PlantVariantsOf(kind); v++)
                {
                    var p = PlantGeneratorLib.BuildPlant(kind, 7, v); var trunk = new TreeTrunk(p.Lod0);
                    var stem = p.Height * PlantGeneratorLib.PlantStemShare(7, PlantGeneratorLib.PlantPrototype(kind, v));
                    var shape = LogShape.Of(kind == PlantKind.Pine ? 0 : kind.Index + 1);
                    var foot = TreeStem.At(trunk, 0.45, p.TrunkRadius); var top = TreeStem.At(trunk, stem * 0.9, p.TrunkRadius);
                    Comprobar.Expect(p.TrunkRadius * shape.Foot, Comprobar.CloseTo(foot.Value.Radius, foot.Value.Radius * 0.15));
                    if (top is { } t) Comprobar.Expect(p.TrunkRadius * shape.Top, Comprobar.CloseTo(t.Radius, t.Radius * 0.25));
                    var m = TreeStem.Of(p.Lod0, 0.5, stem, p.TrunkRadius);
                    Comprobar.Expect(m.Indices.Length, Comprobar.GreaterThan(30));
                    for (long i = 0; i < m.VertexCount; i++)
                    {
                        var q = m.Position(i);
                        Comprobar.Expect(q.Y, Comprobar.LessThan(stem + 0.01)); Comprobar.Expect(q.Y, Comprobar.GreaterThan(0.49));
                        Comprobar.Expect(TreeCutter._isLeaf(m.Colors[i * 4 + 3]), Comprobar.IsFalse);
                    }
                }
            });
    }
}
