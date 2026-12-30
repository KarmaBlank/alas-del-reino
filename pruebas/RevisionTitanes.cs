#nullable disable
using System.Linq;
namespace Worldloom.Test;

/// <summary>
/// `Pruebas.exe --titanes [carpeta]`: qué partes del cuerpo de cada titán
/// generado nacen fuera del torso y dejan un hueco (`colosales.md` §12.6.5).
/// </summary>
public static class RevisionTitanes
{
    public static int Run()
    {
        var worst = new Dictionary<string, (double Out, string Who)>();
        int kinds = 0, open = 0;
        for (long seed = 1; seed <= 40; seed++)
        {
            TitanForms.Active = TitanForms.Generate(seed);
            foreach (var k in ColossusKind.Values)
            {
                if (!TitanForms.Active.ContainsKey(k)) continue;
                var form = k.Form;
                var m = new ColossusMesh(kind: k);
                kinds++;
                foreach (var (part, at, r) in m.Roots())
                {
                    var gap = (m.Root(at, r).At - at).Length;
                    if (gap > 0.5) open++;
                    if (!worst.TryGetValue(part + " " + form.Archetype, out var w) || gap > w.Out) worst[part + " " + form.Archetype] = (gap, $"{seed} {k.EnumName}");
                }
            }
        }
        System.Console.WriteLine($"{kinds} titanes, {open} uniones abiertas");
        foreach (var (p, w) in worst.OrderByDescending(e => e.Value.Out)) System.Console.WriteLine($"  {p}: {w.Out:0.0} u afuera ({w.Who})");
        return 0;
    }
}
