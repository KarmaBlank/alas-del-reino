// Traducido de features/villages/domain/legendaries.dart.
#nullable disable
namespace Worldloom.Features.Villages.Domain;


/// <summary>
/// Ciclo de la luna: 8 días del mundo, llena el día 4 de cada ciclo
/// (`aldeas_y_liga.md` §9.1).
/// </summary>
public partial class Moon
{
    public const long Cycle = 8;
    public const long FullDay = 4;

    public static bool IsFull(long day)
    {
        return (D.Mod(day, Cycle)) == FullDay;
    }

    /// <summary>Días hasta la próxima luna llena (0 si es hoy).</summary>
    public static long DaysToFull(long day)
    {
        return D.Mod((FullDay - (D.Mod(day, Cycle)) + Cycle), Cycle);
    }
}

/// <summary>Qué hace falta para que aparezca (§9).</summary>
public sealed partial class LegendCondition : DartEnum
{
    public static readonly LegendCondition FullMoon = new("fullMoon", 0);
    public static readonly LegendCondition Melody = new("melody", 1);
    public static readonly LegendCondition CloudyNight = new("cloudyNight", 2);
    public static readonly LegendCondition LeagueWon = new("leagueWon", 3);
    public static readonly LegendCondition Companion = new("companion", 4);
    public static readonly LegendCondition Codex = new("codex", 5);

    public static readonly DartList<LegendCondition> Values = DartList<LegendCondition>.Unmodifiable(new LegendCondition[] { FullMoon, Melody, CloudyNight, LeagueWon, Companion, Codex });

    private LegendCondition(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Lo que mira una condición. Lo arma el controlador cada segundo.</summary>
public partial class LegendContext
{
    public readonly long Day;
    /// <summary>Hora local en su hogar (0–24).</summary>
    public readonly double Hour;
    /// <summary>Cobertura de nubes sobre su hogar (0–1).</summary>
    public readonly double CloudCover;
    public readonly bool LeagueWon;
    public readonly DartSet<string> Learned;
    /// <summary>Familia (`CreatureFamilyId.name`) de la compañera que está afuera.</summary>
    public readonly string CompanionFamily;
    public readonly long BondedSpecies;

    public LegendContext(long day, double hour, double cloudCover = 0.0, bool leagueWon = false, DartSet<string> learned = null, string companionFamily = null, long bondedSpecies = 0)
    {
        learned ??= new DartSet<string>();
        this.Day = day;
        this.Hour = hour;
        this.CloudCover = cloudCover;
        this.LeagueWon = leagueWon;
        this.Learned = learned;
        this.CompanionFamily = companionFamily;
        this.BondedSpecies = bondedSpecies;
    }

    public bool Night
    {
        get => Hour >= 20L || Hour < 5L;
    }

    public bool Dusk
    {
        get => Hour >= 17.5 && Hour < 20L;
    }

    public bool Noon
    {
        get => Hour >= 11L && Hour < 14L;
    }

    public bool Daytime
    {
        get => Hour >= 7L && Hour < 18L;
    }
}

/// <summary>
/// Un legendario: su especie (con cuerpo procedural de la fase 5) y su
/// condición.
/// </summary>
public partial class Legend
{
    public readonly SpeciesDef Species;
    public readonly LegendCondition Condition;
    /// <summary>Para [LegendCondition.codex].</summary>
    public readonly long BondedNeeded;

    public Legend(SpeciesDef species, LegendCondition condition, long bondedNeeded = 50)
    {
        this.Species = species;
        this.Condition = condition;
        this.BondedNeeded = bondedNeeded;
    }

    public long Number
    {
        get => Species.Number;
    }

    /// <summary>Id de su melodía (la enseña un sabio, §7).</summary>
    public string Melody
    {
        get => $"melodia_{Species.Number}";
    }

    public bool Met(LegendContext c)
    {
        return ((bool)(Condition switch
        {
            var c1_ when c1_ == LegendCondition.FullMoon => c.Night && Moon.IsFull(c.Day),
            var c2_ when c2_ == LegendCondition.Melody => c.Dusk && c.Learned.Contains(Melody),
            var c3_ when c3_ == LegendCondition.CloudyNight => c.Night && c.CloudCover >= 0.5,
            var c4_ when c4_ == LegendCondition.LeagueWon => c.Noon && c.LeagueWon,
            var c5_ when c5_ == LegendCondition.Companion => c.Daytime && (c.CompanionFamily == Species.Family.EnumName),
            var c6_ when c6_ == LegendCondition.Codex => c.BondedSpecies >= BondedNeeded,
        }));
    }

    /// <summary>La pista del Códice cuando ya lo viste.</summary>
    public string Clue
    {
        get => ((string)(Condition switch
        {
            var c7_ when c7_ == LegendCondition.FullMoon => "Sale en las noches de luna llena.",
            var c8_ when c8_ == LegendCondition.Melody => "Responde a una melodía al atardecer.",
            var c9_ when c9_ == LegendCondition.CloudyNight => "Se deja ver en noches muy nubladas.",
            var c10_ when c10_ == LegendCondition.LeagueWon => "Solo baja ante quien ganó la liga.",
            var c11_ when c11_ == LegendCondition.Companion => "Se acerca de día a quien anda con una de los suyos.",
            var c12_ when c12_ == LegendCondition.Codex => $"Busca a quien se vinculó con {BondedNeeded} especies.",
        }));
    }
}

/// <summary>Dónde vive cada uno (lo coloca `VillagePlanner`).</summary>
public partial class LegendHome
{
    public readonly long Number;
    public readonly double X;
    public readonly double Y;
    public readonly double Z;
    public readonly double Height;
    /// <summary>La aldea cuyo sabio enseña su melodía (o null).</summary>
    public readonly long? TeacherVillage;

    public LegendHome(long number, double x, double y, double z, double height, long? teacherVillage = default)
    {
        this.Number = number;
        this.X = x;
        this.Y = y;
        this.Z = z;
        this.Height = height;
        this.TeacherVillage = teacherVillage;
    }

    public Vector3 Direction
    {
        get => Vector3.Create(X, Y, Z);
    }
}
public static partial class LegendariesLib
{
    public const long _glowGold = 16770720;
    public const long _glowJade = 10158016;
    public const long _glowSky = 10541311;
    /// <summary>Los 8 fijos del modo clásico.</summary>
    public static readonly DartList<Legend> ClassicLegends = DartList<Legend>.Of(new Legend[]
    {
        new Legend(new SpeciesDef(number: 144L, name: "Ciervo del Albor", mythIdea: "ciervo blanco que trae la primera luz", family: CreatureFamilyId.FoxSpirits, plan: BodyPlan.Quadruped, elements: DartList<CreatureElement>.Unmodifiable(new CreatureElement[]
        {
            CreatureElement.Light,
            CreatureElement.Plant,
        }), minSize: 2.8, maxSize: 3.0, spineCount: 6L, spineProfile: DartList<double>.Unmodifiable(new double[] { 0.28, 0.5, 0.45, 0.2 }), legLength: 0.75, legThickness: 0.07, tailSegments: 4L, tailLength: 0.3, tailStiffness: 0.7, neckLength: 0.45, snout: 0.35, ears: EarStyle.Pointed, palette: new CreaturePalette(@base: 0xf2eee4L, belly: 0xffffffL, marks: 0xd8b860L, eye: 0x2a2014L, glow: LegendariesLib._glowGold), pattern: SkinPattern.ShrineMarks, temperament: Temperament.Shy, active: ActiveTime.Night), LegendCondition.FullMoon),
        new Legend(new SpeciesDef(number: 145L, name: "Lobo de las Cumbres", mythIdea: "lobo de viento que corre sobre la nieve", family: CreatureFamilyId.FoxSpirits, plan: BodyPlan.Quadruped, elements: DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { CreatureElement.Wind, CreatureElement.Stone }), minSize: 3.0, maxSize: 3.2, spineCount: 6L, spineProfile: DartList<double>.Unmodifiable(new double[] { 0.4, 0.62, 0.5, 0.3 }), legLength: 0.6, legThickness: 0.1, tailSegments: 7L, tailLength: 0.9, tailStiffness: 0.4, tailTip: TailTip.Tuft, neckLength: 0.25, snout: 0.45, ears: EarStyle.Pointed, palette: new CreaturePalette(@base: 0x9aa8b8L, belly: 0xeef2f6L, marks: 0x3a4a6aL, eye: 0x9ad8ffL, glow: LegendariesLib._glowSky), pattern: SkinPattern.Stripes, temperament: Temperament.Territorial, active: ActiveTime.Night), LegendCondition.FullMoon),
        new Legend(new SpeciesDef(number: 146L, name: "León de Arena", mythIdea: "león guardián de las puertas del desierto", family: CreatureFamilyId.FoxSpirits, plan: BodyPlan.Quadruped, elements: DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { CreatureElement.Earth, CreatureElement.Fire }), minSize: 3.2, maxSize: 3.4, spineCount: 6L, spineProfile: DartList<double>.Unmodifiable(new double[] { 0.55, 0.7, 0.55, 0.3 }), legLength: 0.55, legThickness: 0.13, tailSegments: 6L, tailLength: 0.8, tailTip: TailTip.Tuft, neckLength: 0.2, snout: 0.3, ears: EarStyle.Round, palette: new CreaturePalette(@base: 0xd8a860L, belly: 0xf0dcb0L, marks: 0x8a4a1aL, eye: 0xffc040L, glow: LegendariesLib._glowGold), pattern: SkinPattern.Rings, temperament: Temperament.Territorial, active: ActiveTime.Dusk), LegendCondition.Melody),
        new Legend(new SpeciesDef(number: 147L, name: "Serpiente de Jade", mythIdea: "serpiente que duerme bajo las ruinas y canta", family: CreatureFamilyId.Reef, plan: BodyPlan.Serpent, elements: DartList<CreatureElement>.Unmodifiable(new CreatureElement[]
        {
            CreatureElement.Plant,
            CreatureElement.Light,
        }), minSize: 5.2, maxSize: 5.6, spineCount: 18L, spineProfile: DartList<double>.Unmodifiable(new double[] { 0.09, 0.11, 0.09, 0.03 }), bodyLength: 2.2, tailCount: 0L, finCount: 4L, neckLength: 0.1, snout: 0.5, ears: EarStyle.None, whiskers: 2L, palette: new CreaturePalette(@base: 0x2a8a5aL, belly: 0xd8f0c8L, marks: 0xe8d890L, eye: 0xfff0a0L, glow: LegendariesLib._glowJade), pattern: SkinPattern.ZigzagBands, temperament: Temperament.Sleepy, active: ActiveTime.Dusk), LegendCondition.Melody),
        new Legend(new SpeciesDef(number: 148L, name: "Manta de Tormenta", mythIdea: "manta inmensa que nada entre las nubes bajas", family: CreatureFamilyId.Reef, plan: BodyPlan.Manta, elements: DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { CreatureElement.Water, CreatureElement.Wind }), minSize: 5.6, maxSize: 6.0, spineCount: 4L, spineProfile: DartList<double>.Unmodifiable(new double[] { 0.3, 0.35, 0.25, 0.1 }), tailCount: 1L, tailSegments: 9L, tailLength: 1.3, tailStiffness: 0.2, ears: EarStyle.None, palette: new CreaturePalette(@base: 0x2a3448L, belly: 0xdce4eeL, marks: 0xa0d8ffL, eye: 0x0a0a0aL, glow: LegendariesLib._glowSky), pattern: SkinPattern.ZigzagBands, temperament: Temperament.Curious, active: ActiveTime.Night), LegendCondition.CloudyNight),
        new Legend(new SpeciesDef(number: 149L, name: "Toro de Bronce", mythIdea: "toro de metal que guarda el estadio de los campeones", family: CreatureFamilyId.FoxSpirits, plan: BodyPlan.Quadruped, elements: DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { CreatureElement.Stone, CreatureElement.Fire }), minSize: 3.4, maxSize: 3.6, spineCount: 6L, spineProfile: DartList<double>.Unmodifiable(new double[] { 0.6, 0.8, 0.65, 0.3 }), legLength: 0.5, legThickness: 0.15, tailSegments: 5L, tailLength: 0.5, tailStiffness: 0.6, tailTip: TailTip.Tuft, neckLength: 0.15, snout: 0.35, ears: EarStyle.Droopy, palette: new CreaturePalette(@base: 0xa8703aL, belly: 0xd8a060L, marks: 0x4a2a14L, eye: 0xff8030L, glow: 0xffb060L), pattern: SkinPattern.ShrineMarks, temperament: Temperament.Territorial), LegendCondition.LeagueWon),
        new Legend(new SpeciesDef(number: 150L, name: "Zorra de los Nueve Cielos", mythIdea: "zorra de nueve colas que guía a los suyos", family: CreatureFamilyId.FoxSpirits, plan: BodyPlan.Quadruped, elements: DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { CreatureElement.Fire, CreatureElement.Light }), minSize: 2.6, maxSize: 2.8, spineCount: 6L, spineProfile: DartList<double>.Unmodifiable(new double[] { 0.32, 0.5, 0.45, 0.25 }), legLength: 0.5, legThickness: 0.08, tailCount: 9L, tailSegments: 6L, tailLength: 1.1, tailStiffness: 0.35, tailTip: TailTip.Lantern, neckLength: 0.25, snout: 0.45, ears: EarStyle.Pointed, palette: new CreaturePalette(@base: 0xf0e0c8L, belly: 0xffffffL, marks: 0xe8603aL, eye: 0xffd040L, glow: 0xffa050L), pattern: SkinPattern.ShrineMarks, temperament: Temperament.Curious), LegendCondition.Companion),
        new Legend(new SpeciesDef(number: 151L, name: "Serpiente del Mundo", mythIdea: "serpiente que rodea el mar y guarda el último secreto", family: CreatureFamilyId.Reef, plan: BodyPlan.Serpent, elements: DartList<CreatureElement>.Unmodifiable(new CreatureElement[]
        {
            CreatureElement.Water,
            CreatureElement.Earth,
        }), minSize: 5.8, maxSize: 6.0, spineCount: 20L, spineProfile: DartList<double>.Unmodifiable(new double[] { 0.1, 0.12, 0.1, 0.04 }), bodyLength: 2.4, tailCount: 0L, finCount: 6L, neckLength: 0.1, snout: 0.6, ears: EarStyle.None, whiskers: 2L, palette: new CreaturePalette(@base: 0x1a3a5aL, belly: 0xc8d8e8L, marks: 0xf0d890L, eye: 0xffffffL, glow: LegendariesLib._glowGold), pattern: SkinPattern.Rings, temperament: Temperament.Sleepy, active: ActiveTime.Always), LegendCondition.Codex),
    });

    /// <summary>
    /// Los 8 legendarios (#144–#151, `loop_criaturas.md` §7.5). Nombres e
    /// ideas inventados, inspirados en mitos.
    /// Los del planeta cargado (`fauna_por_planeta.md` §6): los fijos en
    /// modo clásico o los 8 generados por la semilla.
    /// </summary>
    public static DartList<Legend> Legends
    {
        get => PlanetCodex.Active.Legends;
    }

    public static Legend LegendByNumber(long n)
    {
        foreach (var l in LegendariesLib.Legends)
        {
            if (l.Number == n)
            {
                return l;
            }
        }
        return null;
    }
}
