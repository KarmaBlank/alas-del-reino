#nullable disable
namespace Worldloom.Features.Creatures.Domain;

/// <summary>
/// La fuerza de una criatura sale de su cuerpo (`companeras_v2.md` §4): su clase,
/// lo grande que es dentro de su especie y lo que le falta por crecer. No sube, no
/// se muestra como número y vale igual salvaje que tuya.
/// </summary>
public static class BodyGrade
{
    /// <summary>La más chica y la más grande de una especie; cada clase suma.</summary>
    public const double Small = 2, Large = 8, PerClass = 3;

    /// <summary>0 la más chica de su especie, 1 la más grande (ya crecida).</summary>
    public static double SizeInSpecies(CreatureGenome g)
    {
        double span = g.Species.MaxSize - g.Species.MinSize;
        return span < 1e-6 ? 0.5 : D.Clamp((g.Size / System.Math.Max(0.1, g.Growth) - g.Species.MinSize) / span, 0.0, 1.0);
    }

    public static long Of(CreatureGenome g)
    {
        double grown = Small + (Large - Small) * SizeInSpecies(g) + PerClass * (MountClass.Of(g.Species)?.Index ?? 0);
        return System.Math.Max(1, D.Round(1 + (grown - 1) * (1 - g.Youth)));
    }

    /// <summary>Las técnicas no se ganan con peleas: una adulta sabe las suyas; la cría, la básica.</summary>
    public static long Knows(CreatureGenome g, long grade) => System.Math.Max(grade, g.Youth <= 0 ? 10 : 1);
}

public partial class Companion
{
    /// <summary>
    /// Con cuánta fuerza cuenta: la de su cuerpo o, si venía de cuando había
    /// niveles, la que ya tenía (nadie pierde nada, §6).
    /// </summary>
    public long Strength => System.Math.Max(Level, BodyGrade.Of(Genome));
}
