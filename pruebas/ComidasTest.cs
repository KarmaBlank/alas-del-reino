#nullable disable
namespace Worldloom.Test;

/// <summary>Lo que se enseña que come cada una es verdad (`criaturas.md` §17.10.10).</summary>
public static class ComidasTestLib
{
    public static void MainOf()
    {
        Comprobar.Test("lo que se muestra le encanta de verdad, y lo otro lo acepta", () =>
        {
            int seen = 0;
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (!s.Implemented) continue;
                foreach (var grown in new[] { true, false })
                {
                    var (best, also) = Meals.Of(s, grown);
                    if (TameDiet.Taste(s, best, grown) != Taste.Loved) throw new System.Exception($"{s.Name}: {best} es {TameDiet.Taste(s, best, grown)}");
                    if (also is not null && TameDiet.Taste(s, also, grown) == Taste.Refused) throw new System.Exception($"{s.Name} rechaza {also}");
                }
                seen++;
            }
            if (seen < 50) throw new System.Exception($"solo {seen}");
        });
    }
}
