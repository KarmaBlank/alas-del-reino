#nullable disable
namespace Worldloom.Test.Features.Colossi;

/// <summary>Los titanes no dejan huecos entre sus partes (`colosales.md` §12.6.5).</summary>
public static class TitanUnionesTestLib
{
    public static void MainOf() => Comprobar.Test("cuello, cola y patas nacen dentro del torso en todo titán generado", () =>
    {
        for (long seed = 1; seed <= 12; seed++)
        {
            TitanForms.Active = TitanForms.Generate(seed);
            foreach (var k in ColossusKind.Values)
            {
                if (!TitanForms.Active.ContainsKey(k)) continue;
                var m = new ColossusMesh(reduced: true, kind: k);
                Comprobar.Expect(m.PartNames.Contains("uniones"), Comprobar.IsTrue);
                Comprobar.Expect(m.SkyThroughRim() == 0, Comprobar.IsTrue, reason: $"{seed} {k.EnumName}: cielo por dentro del borde");
                foreach (var at in m.Rim)
                    Comprobar.Expect(m.InTorso(m.UnderRim(at)) < 0.97, Comprobar.IsTrue, reason: $"{seed} {k.EnumName} borde del lomo");
                foreach (var (part, at, r) in m.Roots())
                {
                    var root = m.Root(at, r);
                    Comprobar.Expect(m.InTorso(root.At) < 0.97, Comprobar.IsTrue, reason: $"{seed} {k.EnumName} {part}");
                }
            }
        }
    });
}
