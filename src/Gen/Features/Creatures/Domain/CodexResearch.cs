// Traducido de features/creatures/domain/codex_research.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// Las tareas cortas de cada especie (`codice_v2.md` §1). El índice es
/// el bit que se guarda: no reordenar.
/// </summary>
public sealed partial class CodexTask : DartEnum
{
    public static readonly CodexTask Sight = new("sight", 0);
    public static readonly CodexTask Favorite = new("favorite", 1);
    public static readonly CodexTask Bond = new("bond", 2);
    public static readonly CodexTask Ride = new("ride", 3);
    public static readonly CodexTask Egg = new("egg", 4);
    public static readonly CodexTask Fight = new("fight", 5);

    public static readonly DartList<CodexTask> Values = DartList<CodexTask>.Unmodifiable(new CodexTask[] { Sight, Favorite, Bond, Ride, Egg, Fight });

    private CodexTask(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Cómo hay que verla para la tarea 1 (§1).</summary>
public sealed partial class SightKind : DartEnum
{
    public static readonly SightKind Habitat = new("habitat", 0);
    public static readonly SightKind Night = new("night", 1);
    public static readonly SightKind Dusk = new("dusk", 2);

    public static readonly DartList<SightKind> Values = DartList<SightKind>.Unmodifiable(new SightKind[] { Habitat, Night, Dusk });

    private SightKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Los premios de los hitos de investigación (§2). Ninguno supone que
/// el jugador tiene ave (dueño, 2026-12-14): antes los de 5 y 80 eran
/// plumas para el ave.
/// </summary>
public sealed partial class ResearchReward : DartEnum
{
    public static readonly ResearchReward CopperPick = new("copperPick", 0);
    public static readonly ResearchReward AmuletRecipes = new("amuletRecipes", 1);
    public static readonly ResearchReward RareCoat = new("rareCoat", 2);
    public static readonly ResearchReward IronFarmTools = new("ironFarmTools", 3);
    public static readonly ResearchReward LegendHint = new("legendHint", 4);

    public static readonly DartList<ResearchReward> Values = DartList<ResearchReward>.Unmodifiable(new ResearchReward[] { CopperPick, AmuletRecipes, RareCoat, IronFarmTools, LegendHint });

    private ResearchReward(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Tareas, puntos e hitos del Códice v2 (`codice_v2.md` §1–§2). Lógica
/// pura: las tareas salen de la especie, nunca del azar.
/// </summary>
public static partial class CodexResearch
{
    public const long MaxTasks = 5;
    /// <summary>Hitos por puntos de investigación, en orden (§2).</summary>
    public static readonly DartList<(long Points, ResearchReward Reward)> Milestones = DartList<(long Points, ResearchReward Reward)>.Unmodifiable(new (long Points, ResearchReward Reward)[]
    {
        (Points: 5L, Reward: ResearchReward.CopperPick),
        (Points: 20L, Reward: ResearchReward.AmuletRecipes),
        (Points: 45L, Reward: ResearchReward.RareCoat),
        (Points: 80L, Reward: ResearchReward.IronFarmTools),
        (Points: 130L, Reward: ResearchReward.LegendHint),
    });
    [System.ThreadStatic] static DartSet<long> _eggLineOwn; [System.ThreadStatic] static bool _eggLineHas;
    public static DartSet<long> _eggLine
    {
        get { if (!_eggLineHas) { _eggLineOwn = new DartSet<long>(); _eggLineHas = true; } return _eggLineOwn; }
        set { _eggLineOwn = value; _eggLineHas = true; }
    }
    [System.ThreadStatic] static long _codexGenOwn; [System.ThreadStatic] static bool _codexGenHas;
    public static long _codexGen
    {
        get { if (!_codexGenHas) { _codexGenOwn = -1; _codexGenHas = true; } return _codexGenOwn; }
        set { _codexGenOwn = value; _codexGenHas = true; }
    }
    [System.ThreadStatic] static DartMap<long, DartList<CodexTask>> _cacheOwn; [System.ThreadStatic] static bool _cacheHas;
    public static DartMap<long, DartList<CodexTask>> _cache
    {
        get { if (!_cacheHas) { _cacheOwn = new DartMap<long, DartList<CodexTask>>(); _cacheHas = true; } return _cacheOwn; }
        set { _cacheOwn = value; _cacheHas = true; }
    }

    /// <summary>Los cachés valen para el Códice activo (§6: cambia por planeta).</summary>
    public static void _fresh()
    {
        if (_codexGen == PlanetCodex.Generation)
        {
            return;
        }
        _codexGen = PlanetCodex.Generation;
        _cache.Clear();
        _eggLine = D.Build(new DartSet<long>(), l1_ =>
        {
            foreach (var s in EggNests.Hatchable)
            {
                l1_.Add(s.Number);
            }
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Adult is not null)
                {
                    l1_.Add(s.Number);
                }
            }
        });
    }

    /// <summary>Si la especie tiene huevo o etapa de cría (tarea 5).</summary>
    public static bool HasEggOrYoung(SpeciesDef s)
    {
        _fresh();
        return _eggLine.Contains(s.Number);
    }

    /// <summary>
    /// Las tareas de [s] en el orden de §1, de 3 a 5. Vacío para los
    /// legendarios y lo que todavía no existe en el juego.
    /// </summary>
    public static DartList<CodexTask> TasksOf(SpeciesDef s)
    {
        _fresh();
        return (_cache[s.Number] ??= _build(s));
    }

    public static DartList<CodexTask> _build(SpeciesDef s)
    {
        if ((!s.Implemented) || s.Number > CreatureFamilyLib.CodexSpecies.Length)
        {
            return new DartList<CodexTask>();
        }
        return D.Build(new DartList<CodexTask>(), l2_ =>
        {
            l2_.Add(CodexTask.Sight);
            l2_.Add(CodexTask.Favorite);
            l2_.Add(CodexTask.Bond);
            if (s.Rideable)
            {
                l2_.Add(CodexTask.Ride);
            }
            if (HasEggOrYoung(s))
            {
                l2_.Add(CodexTask.Egg);
            }
            l2_.Add(CodexTask.Fight);
        }).Take(MaxTasks).ToList(growable: false);
    }

    public static SightKind SightOf(SpeciesDef s)
    {
        return ((SightKind)(s.Active switch
        {
            var c3_ when c3_ == ActiveTime.Night => SightKind.Night,
            var c4_ when c4_ == ActiveTime.Dusk => SightKind.Dusk,
            _ => SightKind.Habitat,
        }));
    }

    /// <summary>
    /// Si verla ahora cumple la tarea 1: en uno de sus hábitats, o con la
    /// luz que le toca ([nightness]: 0 día, 1 noche).
    /// </summary>
    public static bool SightCounts(SpeciesDef s, Habitat habitat, double nightness)
    {
        return ((bool)(SightOf(s) switch
        {
            var c6_ when c6_ == SightKind.Night => nightness >= 0.5,
            var c7_ when c7_ == SightKind.Dusk => nightness >= 0.2 && nightness <= 0.8,
            var c8_ when c8_ == SightKind.Habitat => (habitat is not null) && s.Habitats.Contains(habitat),
        }));
    }

    /// <summary>La tarea en palabras del jugador («Darle bayas»).</summary>
    public static string Label(SpeciesDef s, CodexTask t)
    {
        return ((string)(t switch
        {
            var c9_ when c9_ == CodexTask.Sight => ((string)(SightOf(s) switch
            {
                var c10_ when c10_ == SightKind.Night => "Verla de noche",
                var c11_ when c11_ == SightKind.Dusk => "Verla al atardecer",
                var c12_ when c12_ == SightKind.Habitat => s.Habitats.IsEmpty ? "Verla en su hogar" : $"Verla en {Codex.HabitatLabel(((Habitat)(object)s.Habitats.First))}",
            })),
            var c13_ when c13_ == CodexTask.Favorite => $"Darle {Codex.FoodLabel(s.Favorite)}",
            var c14_ when c14_ == CodexTask.Bond => "Vincularla",
            var c15_ when c15_ == CodexTask.Ride => "Montarla",
            var c16_ when c16_ == CodexTask.Egg => "Ver un huevo o una cría",
            var c17_ when c17_ == CodexTask.Fight => "Ganar una pelea con ella a tu lado",
        }));
    }

    /// <summary>Lo que se dice al cumplirla («le diste su favorita»).</summary>
    public static string DoneLine(SpeciesDef s, CodexTask t)
    {
        return ((string)(t switch
        {
            var c18_ when c18_ == CodexTask.Sight => ((string)(SightOf(s) switch
            {
                var c19_ when c19_ == SightKind.Night => "la viste de noche",
                var c20_ when c20_ == SightKind.Dusk => "la viste al atardecer",
                var c21_ when c21_ == SightKind.Habitat => "la viste en su hábitat",
            })),
            var c22_ when c22_ == CodexTask.Favorite => "le diste su favorita",
            var c23_ when c23_ == CodexTask.Bond => "se vinculó contigo",
            var c24_ when c24_ == CodexTask.Ride => "la montaste",
            var c25_ when c25_ == CodexTask.Egg => "viste su huevo o su cría",
            var c26_ when c26_ == CodexTask.Fight => "ganaron una pelea juntas",
        }));
    }

    /// <summary>Lo que da un hito, en una línea.</summary>
    public static string RewardLabel(ResearchReward r)
    {
        return ((string)(r switch
        {
            var c27_ when c27_ == ResearchReward.CopperPick => "Un pico de cobre: ya pica hierro",
            var c28_ when c28_ == ResearchReward.AmuletRecipes => "Recetas de los amuletos de montura",
            var c29_ when c29_ == ResearchReward.RareCoat => "Pelaje raro: T en «Tus criaturas» lo pone y lo quita",
            var c30_ when c30_ == ResearchReward.IronFarmTools => "Azada y regadera de hierro",
            var c31_ when c31_ == ResearchReward.LegendHint => "Pista de los legendarios: el Diario dice dónde viven",
        }));
    }

    /// <summary>El próximo hito sin cobrar (null: todos cobrados).</summary>
    public static (long Points, ResearchReward Reward)? Next(DartSet<long> claimed)
    {
        foreach ((long Points, ResearchReward Reward) m in Milestones)
        {
            if (!claimed.Contains(m.Points))
            {
                return m;
            }
        }
        return null;
    }

    /// <summary>Las tareas posibles en todo el Códice (para el Diario).</summary>
    public static long TotalTasks
    {
        get => CreatureFamilyLib.CodexSpecies.Fold(0L, (long n, SpeciesDef s) => n + TasksOf(s).Length);
    }
}
