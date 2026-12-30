#nullable disable
namespace Worldloom.Test;

/// <summary>`Pruebas.exe --troncos`: el grosor que se ve del tronco en pie contra el que cae (`recursos.md` §5.11.7).</summary>
public static class RevisionTroncos
{
    public static int Run()
    {
        foreach (var kind in PlantKind.Values.Where((PlantKind k) => k.IsTree))
            for (long v = 0; v < PlantGeneratorLib.PlantVariantsOf(kind); v++)
            {
                var p = PlantGeneratorLib.BuildPlant(kind, 7, v); var t = new TreeTrunk(p.Lod0);
                var share = PlantGeneratorLib.PlantStemShare(7, PlantGeneratorLib.PlantPrototype(kind, v));
                var s = $"{kind.EnumName} v{v}: alto {p.Height:0.00}, fuste {share * p.Height:0.00}, radio dicho {p.TrunkRadius:0.000}; visto";
                foreach (var f in new[] { 0.03, 0.06, 0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8, 0.9 })
                {
                    var l = Worldloom.Features.Scenery.Data.TreeStem.At(t, f * p.Height, p.TrunkRadius);
                    s += l == null ? " -" : $" {l.Value.Radius:0.000}";
                }
                var tint = new Vector3(default(Vector3.CtorZero)); var n = 0;
                for (long i = 0; i < p.Lod0.VertexCount; i++) if (TreeCutter._isBark(p.Lod0.Colors[i * 4 + 3]) && p.Lod0.Position(i).Y < share * p.Height) { tint.Add(Vector3.Create(p.Lod0.Colors[i * 4], p.Lod0.Colors[i * 4 + 1], p.Lod0.Colors[i * 4 + 2])); n++; }
                s += $"; corteza {tint.X / n:0.00} {tint.Y / n:0.00} {tint.Z / n:0.00}";
                var clock = System.Diagnostics.Stopwatch.StartNew(); var stem = Worldloom.Features.Scenery.Data.TreeStem.Of(p.Lod0, 0.3, share * p.Height, p.TrunkRadius);
                s += $"; malla {stem.Indices.Length / 3} caras de {p.Lod0.Indices.Length / 3}, {clock.Elapsed.TotalMilliseconds:0.0} ms";
                System.Console.WriteLine(s);
            }
        return 0;
    }
}
