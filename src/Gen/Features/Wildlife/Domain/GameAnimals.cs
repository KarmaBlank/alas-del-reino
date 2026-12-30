// Traducido de features/wildlife/domain/game_animals.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Domain;


/// <summary>Dónde vive cada especie (§3.1). [edge]: el borde del bosque (§13.1).</summary>
public sealed partial class AnimalHabitat : DartEnum
{
    public static readonly AnimalHabitat Forest = new("forest", 0);
    public static readonly AnimalHabitat Meadow = new("meadow", 1);
    public static readonly AnimalHabitat Beach = new("beach", 2);
    public static readonly AnimalHabitat Edge = new("edge", 3);

    public static readonly DartList<AnimalHabitat> Values = DartList<AnimalHabitat>.Unmodifiable(new AnimalHabitat[] { Forest, Meadow, Beach, Edge });

    private AnimalHabitat(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Las cuatro del final son de granja (`granja.md` §5): no salen como
/// caza (no están en [Animals.all]); las arma la granja.
/// </summary>
public sealed partial class AnimalKind : DartEnum
{
    public static readonly AnimalKind Rabbit = new("rabbit", 0);
    public static readonly AnimalKind Deer = new("deer", 1);
    public static readonly AnimalKind Boar = new("boar", 2);
    public static readonly AnimalKind Pheasant = new("pheasant", 3);
    public static readonly AnimalKind Crab = new("crab", 4);
    public static readonly AnimalKind Aurochs = new("aurochs", 5);
    public static readonly AnimalKind Fox = new("fox", 6);
    public static readonly AnimalKind Hen = new("hen", 7);
    public static readonly AnimalKind Sheep = new("sheep", 8);
    public static readonly AnimalKind Goat = new("goat", 9);
    public static readonly AnimalKind Pig = new("pig", 10);

    public static readonly DartList<AnimalKind> Values = DartList<AnimalKind>.Unmodifiable(new AnimalKind[] { Rabbit, Deer, Boar, Pheasant, Crab, Aurochs, Fox, Hen, Sheep, Goat, Pig });

    private AnimalKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Cuándo anda despierta una especie (§13.4).</summary>
public sealed partial class AnimalActivity : DartEnum
{
    public static readonly AnimalActivity Day = new("day", 0);
    public static readonly AnimalActivity Night = new("night", 1);
    public static readonly AnimalActivity Always = new("always", 2);

    public static readonly DartList<AnimalActivity> Values = DartList<AnimalActivity>.Unmodifiable(new AnimalActivity[] { Day, Night, Always });

    private AnimalActivity(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Una especie de fauna común: no se doma ni pelea, huye.</summary>
public partial class AnimalDef
{
    public readonly AnimalKind Kind;
    public readonly string Name;
    /// <summary>
    /// Largo del cuerpo (u), a la escala del viajero (0,2 u). Del largo
    /// salen el alto del rig, el paso, el alcance del golpe y la trampa.
    /// </summary>
    public readonly double Length;
    public readonly DartSet<AnimalHabitat> Habitats;
    public readonly long GroupMin;
    public readonly long GroupMax;
    /// <summary>Distancia de alerta (u); la mitad si el jugador va despacio.</summary>
    public readonly double Alert;
    public readonly double FleeSpeed;
    public readonly double WalkSpeed;
    /// <summary>Golpes de hacha para cazarlo.</summary>
    public readonly long Hits;
    /// <summary>Botín seguro (objeto → cantidad).</summary>
    public readonly DartMap<string, long> Loot;
    /// <summary>Probabilidad de un huevo además del botín.</summary>
    public readonly double EggChance;
    /// <summary>Colores (RGB hex): base, segundo y acento.</summary>
    public readonly DartList<long> Colors;
    /// <summary>Cabe en una trampa (§3.5).</summary>
    public readonly bool Small;
    /// <summary>De día, de noche o siempre (§13.4).</summary>
    public readonly AnimalActivity Activity;

    public AnimalDef(AnimalKind kind, string name, double length, DartSet<AnimalHabitat> habitats, long groupMin, long groupMax, double alert, double fleeSpeed, double walkSpeed, long hits, DartMap<string, long> loot, DartList<long> colors, double eggChance = 0.0, bool small = false, AnimalActivity activity = null)
    {
        activity ??= AnimalActivity.Always;
        this.Kind = kind;
        this.Name = name;
        this.Length = length;
        this.Habitats = habitats;
        this.GroupMin = groupMin;
        this.GroupMax = groupMax;
        this.Alert = alert;
        this.FleeSpeed = fleeSpeed;
        this.WalkSpeed = walkSpeed;
        this.Hits = hits;
        this.Loot = loot;
        this.Colors = colors;
        this.EggChance = eggChance;
        this.Small = small;
        this.Activity = activity;
    }
}

public static partial class Animals
{
    public static readonly AnimalDef Rabbit = new AnimalDef(kind: AnimalKind.Rabbit, name: "Conejo", length: 0.19, habitats: DartSet<AnimalHabitat>.Of(new AnimalHabitat[] { AnimalHabitat.Forest, AnimalHabitat.Meadow, AnimalHabitat.Edge }), groupMin: 1L, groupMax: 2L, alert: 2.5, fleeSpeed: 2.8, walkSpeed: 0.5, hits: 1L, loot: new DartMap<string, long> { { "carne", 1L }, { "cuero", 1L } }, colors: DartList<long>.Unmodifiable(new long[] { 0x9c8268L, 0xe8dccbL, 0x5a4636L }), small: true);
    public static readonly AnimalDef Deer = new AnimalDef(kind: AnimalKind.Deer, name: "Ciervo", length: 0.509, habitats: DartSet<AnimalHabitat>.Of(new AnimalHabitat[] { AnimalHabitat.Edge, AnimalHabitat.Forest }), groupMin: 2L, groupMax: 4L, alert: 4.0, fleeSpeed: 3.8, walkSpeed: 0.7, hits: 2L, loot: new DartMap<string, long> { { "carne", 3L }, { "cuero", 2L }, { "hueso", 2L } }, colors: DartList<long>.Unmodifiable(new long[] { 0xa8703eL, 0xe9d3b0L, 0x4a3524L }), activity: AnimalActivity.Day);
    public static readonly AnimalDef Boar = new AnimalDef(kind: AnimalKind.Boar, name: "Jabalí", length: 0.446, habitats: DartSet<AnimalHabitat>.Of(new AnimalHabitat[] { AnimalHabitat.Forest }), groupMin: 1L, groupMax: 2L, alert: 3.0, fleeSpeed: 2.8, walkSpeed: 0.55, hits: 3L, loot: new DartMap<string, long> { { "carne", 3L }, { "cuero", 1L }, { "hueso", 1L } }, colors: DartList<long>.Unmodifiable(new long[] { 0x5b4636L, 0x7a6352L, 0xe9e2cfL }));
    public static readonly AnimalDef Pheasant = new AnimalDef(kind: AnimalKind.Pheasant, name: "Faisán", length: 0.215, habitats: DartSet<AnimalHabitat>.Of(new AnimalHabitat[] { AnimalHabitat.Meadow, AnimalHabitat.Edge }), groupMin: 1L, groupMax: 3L, alert: 2.5, fleeSpeed: 1.8, walkSpeed: 0.45, hits: 1L, loot: new DartMap<string, long> { { "carne", 1L }, { "pluma", 3L } }, eggChance: 0.5, colors: DartList<long>.Unmodifiable(new long[] { 0xb4552fL, 0x2f6b55L, 0xd9b23fL }), small: true, activity: AnimalActivity.Day);
    public static readonly AnimalDef Crab = new AnimalDef(kind: AnimalKind.Crab, name: "Cangrejo", length: 0.0675, habitats: DartSet<AnimalHabitat>.Of(new AnimalHabitat[] { AnimalHabitat.Beach }), groupMin: 2L, groupMax: 4L, alert: 1.2, fleeSpeed: 0.5, walkSpeed: 0.25, hits: 1L, loot: new DartMap<string, long> { { "carne", 1L }, { "concha", 1L } }, colors: DartList<long>.Unmodifiable(new long[] { 0xd0573aL, 0xf0a070L, 0x3a2a22L }), small: true);
    /// <summary>Uro: el herbívoro grande de las praderas, en manada (§13.1).</summary>
    public static readonly AnimalDef Aurochs = new AnimalDef(kind: AnimalKind.Aurochs, name: "Uro", length: 0.675, habitats: DartSet<AnimalHabitat>.Of(new AnimalHabitat[] { AnimalHabitat.Meadow }), groupMin: 4L, groupMax: 7L, alert: 5.0, fleeSpeed: 3.0, walkSpeed: 0.45, hits: 4L, loot: new DartMap<string, long> { { "carne", 4L }, { "cuero", 3L }, { "hueso", 2L } }, colors: DartList<long>.Unmodifiable(new long[] { 0x6b4a33L, 0xcdb59aL, 0xe6dcc4L }), activity: AnimalActivity.Day);
    /// <summary>Zorro: de noche, en el bosque y su borde (§13.1).</summary>
    public static readonly AnimalDef Fox = new AnimalDef(kind: AnimalKind.Fox, name: "Zorro", length: 0.3, habitats: DartSet<AnimalHabitat>.Of(new AnimalHabitat[] { AnimalHabitat.Forest, AnimalHabitat.Edge }), groupMin: 1L, groupMax: 1L, alert: 3.0, fleeSpeed: 3.2, walkSpeed: 0.6, hits: 2L, loot: new DartMap<string, long> { { "carne", 1L }, { "cuero", 2L } }, colors: DartList<long>.Unmodifiable(new long[] { 0xc8642aL, 0xf2e8d8L, 0x2e2420L }), activity: AnimalActivity.Night);
    public static readonly DartList<AnimalDef> All = DartList<AnimalDef>.Unmodifiable(new AnimalDef[] { Rabbit, Deer, Boar, Pheasant, Crab, Aurochs, Fox });
    // ── Granja (`granja.md` §5.1): mansos, de día, mueren de un golpe ──
    public static readonly AnimalDef Hen = new AnimalDef(kind: AnimalKind.Hen, name: "Gallina de monte", length: 0.191, habitats: DartSet<AnimalHabitat>.Of(new AnimalHabitat[] { AnimalHabitat.Meadow, AnimalHabitat.Edge }), groupMin: 2L, groupMax: 4L, alert: 1.6, fleeSpeed: 1.4, walkSpeed: 0.4, hits: 1L, loot: new DartMap<string, long> { { "carne", 1L }, { "pluma", 2L } }, colors: DartList<long>.Unmodifiable(new long[] { 0xf2ece0L, 0xd9a441L, 0xd8382fL }), small: true, activity: AnimalActivity.Day);
    public static readonly AnimalDef Sheep = new AnimalDef(kind: AnimalKind.Sheep, name: "Oveja de pradera", length: 0.353, habitats: DartSet<AnimalHabitat>.Of(new AnimalHabitat[] { AnimalHabitat.Meadow }), groupMin: 2L, groupMax: 4L, alert: 2.0, fleeSpeed: 1.9, walkSpeed: 0.45, hits: 1L, loot: new DartMap<string, long> { { "carne", 2L }, { "lana", 2L } }, colors: DartList<long>.Unmodifiable(new long[] { 0xefe8d6L, 0x3b3330L, 0xd9c2b0L }), activity: AnimalActivity.Day);
    public static readonly AnimalDef Goat = new AnimalDef(kind: AnimalKind.Goat, name: "Cabra de risco", length: 0.375, habitats: DartSet<AnimalHabitat>.Of(new AnimalHabitat[] { AnimalHabitat.Edge, AnimalHabitat.Forest }), groupMin: 1L, groupMax: 3L, alert: 2.4, fleeSpeed: 2.2, walkSpeed: 0.55, hits: 1L, loot: new DartMap<string, long> { { "carne", 2L }, { "cuero", 1L } }, colors: DartList<long>.Unmodifiable(new long[] { 0xd8cbb2L, 0x7c6a58L, 0x4a3f36L }), activity: AnimalActivity.Day);
    public static readonly AnimalDef Pig = new AnimalDef(kind: AnimalKind.Pig, name: "Cerdo trufero", length: 0.485, habitats: DartSet<AnimalHabitat>.Of(new AnimalHabitat[] { AnimalHabitat.Forest, AnimalHabitat.Edge }), groupMin: 1L, groupMax: 3L, alert: 2.0, fleeSpeed: 1.7, walkSpeed: 0.45, hits: 1L, loot: new DartMap<string, long> { { "carne", 3L }, { "cuero", 1L } }, colors: DartList<long>.Unmodifiable(new long[] { 0xc98a76L, 0x6e4a3aL, 0xe8a898L }), activity: AnimalActivity.Day);
    /// <summary>Los de granja, en el orden de su [AnimalKind].</summary>
    public static readonly DartList<AnimalDef> Farm = DartList<AnimalDef>.Unmodifiable(new AnimalDef[] { Hen, Sheep, Goat, Pig });

    /// <summary>Va en manada: al huir uno, huyen los de su grupo (§13.3).</summary>
    public static bool Herds(AnimalDef a)
    {
        return (a.Kind == AnimalKind.Aurochs) || (a.Kind == AnimalKind.Deer);
    }

    public static AnimalDef Of(AnimalKind k)
    {
        return (k.Index < All.Length) ? All[k.Index] : Farm[k.Index - All.Length];
    }

    /// <summary>Las que viven en [h].</summary>
    public static DartList<AnimalDef> LivingIn(AnimalHabitat h)
    {
        return D.Build(new DartList<AnimalDef>(), l1_ =>
        {
            foreach (var a in All)
            {
                if (a.Habitats.Contains(h))
                {
                    l1_.Add(a);
                }
            }
        });
    }

    /// <summary>
    /// El botín de un animal cazado: lo seguro más un huevo con
    /// [AnimalDef.eggChance] ([roll] en [0, 1)).
    /// </summary>
    public static DartMap<string, long> LootOf(AnimalDef a, double roll)
    {
        return D.Build(new DartMap<string, long>(), l2_ =>
        {
            l2_.AddAll(a.Loot);
            if (roll < a.EggChance)
            {
                l2_["huevo"] = 1L;
            }
        });
    }

    /// <summary>
    /// Hábitat por la altura del suelo sobre el mar (u) y un número de la
    /// celda en [0, 1) que elige pradera (&lt; 0,30), borde del bosque
    /// (0,30–0,45) o bosque (§13.1). Null: ahí no hay fauna (agua o picos).
    /// </summary>
    public static AnimalHabitat HabitatAt(double heightAboveSea, double cellRoll)
    {
        if (heightAboveSea <= 0L)
        {
            return null;
        }
        if (heightAboveSea <= 1.5)
        {
            return AnimalHabitat.Beach;
        }
        if (heightAboveSea > 140L)
        {
            return null;
        }
        if (cellRoll < 0.30)
        {
            return AnimalHabitat.Meadow;
        }
        return (cellRoll < 0.45) ? AnimalHabitat.Edge : AnimalHabitat.Forest;
    }

    /// <summary>
    /// Despierta con la noche en [night] (0 día, 1 noche) y el umbral propio
    /// del individuo [threshold] (0,35–0,65, §13.4).
    /// </summary>
    public static bool Awake(AnimalDef a, double night, double threshold)
    {
        return ((bool)(a.Activity switch
        {
            var c3_ when c3_ == AnimalActivity.Always => true,
            var c4_ when c4_ == AnimalActivity.Day => night < threshold,
            var c5_ when c5_ == AnimalActivity.Night => night >= threshold,
        }));
    }
}
