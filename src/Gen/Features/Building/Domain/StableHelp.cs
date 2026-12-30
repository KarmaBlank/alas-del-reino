// Traducido de features/building/domain/stable_help.dart.
#nullable disable
namespace Worldloom.Features.Building.Domain;


/// <summary>Lo que hace una compañera del establo (`construccion.md` §9).</summary>
public sealed partial class HelpJob : DartEnum
{
    public static readonly HelpJob Berries = new("berries", 0);
    public static readonly HelpJob Water = new("water", 1);
    public static readonly HelpJob Light = new("light", 2);
    public static readonly HelpJob Stones = new("stones", 3);
    public static readonly HelpJob Feathers = new("feathers", 4);

    public static readonly DartList<HelpJob> Values = DartList<HelpJob>.Unmodifiable(new HelpJob[] { Berries, Water, Light, Stones, Feathers });

    private HelpJob(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Las ayudas del establo: Dart puro, repetibles por tirada.</summary>
public static partial class StableHelp
{
    /// <summary>Cada cuánto (s del reloj del mundo) ayuda cada compañera.</summary>
    public const double Interval = 120.0;
    /// <summary>Máximo de compañeras que pasean a la vez por la base.</summary>
    public const long MaxWalking = 4;
    /// <summary>Radio del paseo alrededor del establo (u).</summary>
    public const double Roam = 6.0;
    /// <summary>Más lejos que esto del dueño, la base «duerme».</summary>
    public const double AwakeReach = 2000.0;

    public static DartSet<HelpJob> JobsFor(IEnumerable<CreatureElement> elements)
    {
        return D.Build(new DartSet<HelpJob>(), l1_ =>
        {
            foreach (var e in elements)
            {
                l1_.Add(((HelpJob)(e switch
                {
                    var c2_ when c2_ == CreatureElement.Plant => HelpJob.Berries,
                    var c3_ when c3_ == CreatureElement.Water => HelpJob.Water,
                    var c4_ when (c4_ == CreatureElement.Fire || c4_ == CreatureElement.Light) => HelpJob.Light,
                    var c5_ when (c5_ == CreatureElement.Earth || c5_ == CreatureElement.Stone) => HelpJob.Stones,
                    var c6_ when c6_ == CreatureElement.Wind => HelpJob.Feathers,
                })));
            }
        });
    }

    /// <summary>
    /// Lo que trae una vuelta de [jobs] (al primer cofre). [roll] decide las
    /// cosas que salen «a veces». Regar y dar luz no traen nada.
    /// </summary>
    public static DartMap<string, long> Trip(DartSet<HelpJob> jobs, long roll)
    {
        var @out = new DartMap<string, long>();
        void add(string id, long n)
        {
            @out[id] = (@out.Get(id) ?? 0) + n;
        }
        if (jobs.Contains(HelpJob.Berries))
        {
            add("baya", 3L);
            if ((D.Mod(roll, 3)) == 0)
            {
                add(Plants.Pick(D.DivInt(roll, 3)).Seed, 1L);
            }
        }
        // Las piedras ahora son «Minar», con el nivel y el vínculo de cada
        // compañera: las trae la granja (`granja.md` §9, `HelperJobs`).
        if (jobs.Contains(HelpJob.Feathers))
        {
            add("pluma", 1L);
        }
        // Acicalarse: todas, a veces.
        if ((D.Mod((D.DivInt(roll, 31)), 4)) == 0)
        {
            add("pluma", 1L);
        }
        return @out;
    }

    /// <summary>Cuántas vueltas tocan entre [from] y [to] (s del mundo).</summary>
    public static long TripsBetween(double from, double to)
    {
        if (to <= from)
        {
            return 0;
        }
        return D.Floor((to / Interval)) - D.Floor((from / Interval));
    }
}
