// Traducido de features/creatures/domain/creature_upgrades.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>Lo que se le sube a una compañera (`criaturas.md` §17.6).</summary>
public sealed partial class CreatureStat : DartEnum
{
    /// <summary>Aguante en pelea y estamina de montura.</summary>
    public static readonly CreatureStat Vigor = new("vigor", 0);
    /// <summary>Daño de sus técnicas.</summary>
    public static readonly CreatureStat Strength = new("strength", 1);
    /// <summary>Resta daño recibido.</summary>
    public static readonly CreatureStat Guard = new("guard", 2);
    /// <summary>Rapidez al correr y montada, y la carga de la habilidad.</summary>
    public static readonly CreatureStat Speed = new("speed", 3);

    public static readonly DartList<CreatureStat> Values = DartList<CreatureStat>.Unmodifiable(new CreatureStat[] { Vigor, Strength, Guard, Speed });

    private CreatureStat(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Rangos por stat (0–5) y sus reglas. Serializable.</summary>
public partial class CreatureUpgrades
{
    public const long MaxRank = 5;
    /// <summary>Cuánto suma cada rango.</summary>
    public const double PerRank = 0.05;
    public readonly DartMap<CreatureStat, long> _ranks;

    public CreatureUpgrades(DartMap<CreatureStat, long> ranks = null)
    {
        this._ranks = D.Build(new DartMap<CreatureStat, long>(), l1_ =>
        {
            if (ranks is { } s2_) l1_.AddAll(s2_);
        });
    }

    public static CreatureUpgrades FromJson(DartMap<string, object> j)
    {
        var @out = new CreatureUpgrades();
        if (j is null)
        {
            return @out;
        }
        foreach (var s in CreatureStat.Values)
        {
            var v = j[s.EnumName];
            if (D.IsNum(v))
            {
                @out._ranks[s] = D.Clamp(D.ToInt(D.Num(v)), 0L, MaxRank);
            }
        }
        return @out;
    }

    public long Rank(CreatureStat s)
    {
        return _ranks.Get(s) ?? 0;
    }

    /// <summary>Puntos gastados en total.</summary>
    public long Spent
    {
        get => _ranks.Values.Fold(0L, (long a, long b) => a + b);
    }

    /// <summary>Puntos que da [level] (uno por nivel desde el 2).</summary>
    public static long PointsAt(long level)
    {
        return (level < 1) ? 0L : level - 1;
    }

    /// <summary>Puntos libres a [level].</summary>
    public long Points(long level)
    {
        return PointsAt(level) - Spent;
    }

    /// <summary>Hasta qué rango puede subir con [bond] (los corazones, mínimo 1).</summary>
    public static long CapFor(double bond)
    {
        return D.Clamp(Hearts.Of(bond), 1L, MaxRank);
    }

    /// <summary>Si [s] puede subir un rango a [level] con [bond].</summary>
    public bool CanRaise(CreatureStat s, long level, double bond)
    {
        return Points(level) > 0 && Rank(s) < CapFor(bond);
    }

    /// <summary>Sube [s] un rango. Devuelve si se pudo.</summary>
    public bool Raise(CreatureStat s, long level, double bond)
    {
        if (!CanRaise(s, level, bond))
        {
            return false;
        }
        _ranks[s] = Rank(s) + 1;
        return true;
    }

    /// <summary>Nombre y qué sube, para el menú.</summary>
    public static string Label(CreatureStat s)
    {
        return ((string)(s switch
        {
            var c3_ when c3_ == CreatureStat.Vigor => "Vida",
            var c4_ when c4_ == CreatureStat.Strength => "Fuerza",
            var c5_ when c5_ == CreatureStat.Guard => "Defensa",
            var c6_ when c6_ == CreatureStat.Speed => "Rapidez",
        }));
    }

    public static string Describe(CreatureStat s)
    {
        return ((string)(s switch
        {
            var c7_ when c7_ == CreatureStat.Vigor => "Aguante en pelea y estamina montada",
            var c8_ when c8_ == CreatureStat.Strength => "Daño de sus técnicas",
            var c9_ when c9_ == CreatureStat.Guard => "Recibe menos daño",
            var c10_ when c10_ == CreatureStat.Speed => "Corre más y carga antes la habilidad",
        }));
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l11_ =>
        {
            foreach (var e in _ranks.Entries)
            {
                if (D.L(e.Value) > 0)
                {
                    l11_[((CreatureStat)(object)e.Key).EnumName] = D.L(e.Value);
                }
            }
        });
    }
}
