// Traducido de features/creatures/domain/companion_reach.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>Por dónde puede seguirte una compañera (`criaturas.md` §7.3.6).</summary>
public sealed partial class CompanionMedium : DartEnum
{
    /// <summary>Solo agua: peces, mantas, serpientes de bahía.</summary>
    public static readonly CompanionMedium Water = new("water", 0);
    /// <summary>Solo tierra: no cruza agua honda.</summary>
    public static readonly CompanionMedium Land = new("land", 1);
    /// <summary>Te sigue por donde vayas: anfibias y las que vuelan.</summary>
    public static readonly CompanionMedium Any = new("any", 2);

    public static readonly DartList<CompanionMedium> Values = DartList<CompanionMedium>.Unmodifiable(new CompanionMedium[] { Water, Land, Any });

    private CompanionMedium(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Si te vas por un medio que la compañera no puede seguir, vuelve a
/// descansar sola (`criaturas.md` §7.3.9). Dart puro.
/// </summary>
public static partial class CompanionReach
{
    /// <summary>
    /// Su radio de seguimiento (u): mientras estés más cerca, te espera en
    /// la orilla; más lejos, se guarda.
    /// </summary>
    public const double RestAfter = 40.0;

    public static CompanionMedium MediumOf(SpeciesDef s)
    {
        if (s.Aquatic || (s.Mount == MountKind.Water))
        {
            return CompanionMedium.Water;
        }
        if ((s.Mount == MountKind.Amphibious) || (s.Mount == MountKind.Air) || CreatureFlight.CanFly(s))
        {
            return CompanionMedium.Any;
        }
        return CompanionMedium.Land;
    }

    /// <summary>
    /// Si la compañera de [s] a [dist] u de ti se guarda sola: tú estás
    /// sobre agua ([overWater], nadando, buceando o volando encima) o sobre
    /// tierra, y ella no puede ir ahí.
    /// </summary>
    public static bool Rests(SpeciesDef s, bool overWater, double dist)
    {
        if (dist <= RestAfter)
        {
            return false;
        }
        return ((bool)(MediumOf(s) switch
        {
            var c1_ when c1_ == CompanionMedium.Water => !overWater,
            var c2_ when c2_ == CompanionMedium.Land => overWater,
            var c3_ when c3_ == CompanionMedium.Any => false,
        }));
    }
}
