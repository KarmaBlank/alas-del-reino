// Traducido de features/creatures/domain/creature_family.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// Plano de cuerpo (`criaturas.md` §2.2): decide qué cadenas tiene el
/// esqueleto y cómo se mueve.
/// </summary>
public sealed partial class BodyPlan : DartEnum
{
    public static readonly BodyPlan Bird = new("bird", 0);
    public static readonly BodyPlan Quadruped = new("quadruped", 1);
    public static readonly BodyPlan Biped = new("biped", 2);
    public static readonly BodyPlan Serpent = new("serpent", 3);
    public static readonly BodyPlan Fish = new("fish", 4);
    public static readonly BodyPlan Manta = new("manta", 5);
    public static readonly BodyPlan Tentacled = new("tentacled", 6);

    public static readonly DartList<BodyPlan> Values = DartList<BodyPlan>.Unmodifiable(new BodyPlan[] { Bird, Quadruped, Biped, Serpent, Fish, Manta, Tentacled });

    private BodyPlan(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

public sealed partial class CreatureFamilyId : DartEnum
{
    /// <summary>Aves míticas (Asia oriental). Usan el genoma de `mount/`.</summary>
    public static readonly CreatureFamilyId Birds = new("birds", 0, "Aves míticas", "Asia oriental");
    /// <summary>Zorros y espíritus del bosque (Japón).</summary>
    public static readonly CreatureFamilyId FoxSpirits = new("foxSpirits", 1, "Zorros y espíritus del bosque", "Japón");
    /// <summary>Mantas, guardianes y peces del arrecife (Polinesia).</summary>
    public static readonly CreatureFamilyId Reef = new("reef", 2, "Mantas, guardianes y peces del arrecife", "Polinesia");
    // ── Fase 10 (§16.1) ──
    public static readonly CreatureFamilyId Frost = new("frost", 3, "Lobos, renos y cabras de escarcha", "Nórdica");
    public static readonly CreatureFamilyId Jade = new("jade", 4, "Jaguares y serpientes de jade", "Mesoamérica");
    public static readonly CreatureFamilyId Sun = new("sun", 5, "Gatos, chacales y escarabajos del sol", "Egipto");
    public static readonly CreatureFamilyId Bronze = new("bronze", 6, "Caballos alados, grifos y toros de bronce", "Grecia");
    public static readonly CreatureFamilyId Moss = new("moss", 7, "Ciervos de musgo, selkies y perros de colina", "Celta");
    public static readonly CreatureFamilyId Andes = new("andes", 8, "Llamas, vizcachas y osos de anteojos", "Andina");
    public static readonly CreatureFamilyId Savanna = new("savanna", 9, "Tortugas, camaleones y antílopes", "África occidental");
    public static readonly CreatureFamilyId Temple = new("temple", 10, "Elefantes, tigres y nāgas", "India");
    public static readonly CreatureFamilyId River = new("river", 11, "Carpas-dragón, kappas y qilin", "China y Japón");
    public static readonly CreatureFamilyId Winged = new("winged", 12, "Leones y toros alados", "Persia");

    public static readonly DartList<CreatureFamilyId> Values = DartList<CreatureFamilyId>.Unmodifiable(new CreatureFamilyId[] { Birds, FoxSpirits, Reef, Frost, Jade, Sun, Bronze, Moss, Andes, Savanna, Temple, River, Winged });
    public readonly string Label;
    public readonly string Culture;

    public CreatureFamilyId(string enumName, long enumIndex, string label, string culture) : base(enumName, enumIndex)
    {
        this.Label = label;
        this.Culture = culture;
    }
}

public sealed partial class CreatureElement : DartEnum
{
    public static readonly CreatureElement Fire = new("fire", 0);
    public static readonly CreatureElement Wind = new("wind", 1);
    public static readonly CreatureElement Water = new("water", 2);
    public static readonly CreatureElement Plant = new("plant", 3);
    public static readonly CreatureElement Earth = new("earth", 4);
    public static readonly CreatureElement Stone = new("stone", 5);
    public static readonly CreatureElement Light = new("light", 6);

    public static readonly DartList<CreatureElement> Values = DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { Fire, Wind, Water, Plant, Earth, Stone, Light });

    private CreatureElement(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Temperamento (§5 del paraguas): cambia cómo reacciona y cómo se doma.</summary>
public sealed partial class Temperament : DartEnum
{
    public static readonly Temperament Shy = new("shy", 0);
    public static readonly Temperament Curious = new("curious", 1);
    public static readonly Temperament Territorial = new("territorial", 2);
    public static readonly Temperament Sleepy = new("sleepy", 3);

    public static readonly DartList<Temperament> Values = DartList<Temperament>.Unmodifiable(new Temperament[] { Shy, Curious, Territorial, Sleepy });

    private Temperament(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

public sealed partial class ActiveTime : DartEnum
{
    public static readonly ActiveTime Day = new("day", 0);
    public static readonly ActiveTime Night = new("night", 1);
    public static readonly ActiveTime Dusk = new("dusk", 2);
    public static readonly ActiveTime Always = new("always", 3);

    public static readonly DartList<ActiveTime> Values = DartList<ActiveTime>.Unmodifiable(new ActiveTime[] { Day, Night, Dusk, Always });

    private ActiveTime(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Qué tipo de montura es (o ninguna): por dónde va en el suelo o el
/// agua. El aire de una montura de tierra va aparte, en [AirStyle]
/// (`criaturas.md` §20.2); [MountKind.air] es el ave del jugador.
/// </summary>
public sealed partial class MountKind : DartEnum
{
    public static readonly MountKind None = new("none", 0);
    public static readonly MountKind Air = new("air", 1);
    public static readonly MountKind Land = new("land", 2);
    public static readonly MountKind Water = new("water", 3);
    public static readonly MountKind Amphibious = new("amphibious", 4);

    public static readonly DartList<MountKind> Values = DartList<MountKind>.Unmodifiable(new MountKind[] { None, Air, Land, Water, Amphibious });

    private MountKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Cómo usa el aire una montura (`criaturas.md` §20.2): no lo usa, planea
/// (no despega del suelo, §20.4) o vuela con jinete (§20.3).
/// </summary>
public sealed partial class AirStyle : DartEnum
{
    public static readonly AirStyle None = new("none", 0);
    public static readonly AirStyle Glide = new("glide", 1);
    public static readonly AirStyle Fly = new("fly", 2);

    public static readonly DartList<AirStyle> Values = DartList<AirStyle>.Unmodifiable(new AirStyle[] { None, Glide, Fly });

    private AirStyle(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// La parte del cuerpo con que planea (`criaturas.md` §20.4): membrana
/// entre las patas (bosque), alas cortas (pradera, cumbres) o vela de
/// costillas (meseta seca). Las que vuelan usan sus alas ([SpeciesDef.wings]).
/// </summary>
public sealed partial class GlidePart : DartEnum
{
    public static readonly GlidePart None = new("none", 0);
    public static readonly GlidePart Membrane = new("membrane", 1);
    public static readonly GlidePart ShortWings = new("shortWings", 2);
    public static readonly GlidePart RibSail = new("ribSail", 3);

    public static readonly DartList<GlidePart> Values = DartList<GlidePart>.Unmodifiable(new GlidePart[] { None, Membrane, ShortWings, RibSail });

    private GlidePart(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Por dónde se monta una especie (`criaturas.md` §20.2): tierra, agua y
/// aire, en combinaciones de 1, 2 o 3. Sale de la especie (y la especie,
/// de la semilla): no se guarda.
/// </summary>
public partial class MountWays
{
    public readonly bool Ground;
    public readonly bool Water;
    public readonly AirStyle Air;

    public MountWays(bool ground = false, bool water = false, AirStyle air = null)
    {
        air ??= AirStyle.None;
        this.Ground = ground;
        this.Water = water;
        this.Air = air;
    }

    /// <summary>
    /// Los medios de [s]: [SpeciesDef.mount] más su [SpeciesDef.airStyle].
    /// El ave del jugador vuela y se posa en el agua (`loop_criaturas.md`
    /// §4.4).
    /// </summary>
    public static MountWays Of(SpeciesDef s)
    {
        return ((MountWays)(s.Mount switch
        {
            var c1_ when c1_ == MountKind.None => new MountWays(),
            var c2_ when c2_ == MountKind.Air => new MountWays(water: true, air: AirStyle.Fly),
            // La alada que se monta por su cuerpo planea, como todas (§17.13).
            var c3_ when c3_ == MountKind.Land => new MountWays(ground: true, air: (s.MountByBody && s.Wings && (s.AirStyle == AirStyle.None)) ? AirStyle.Glide : s.AirStyle),
            var c4_ when c4_ == MountKind.Water => new MountWays(water: true, air: s.AirStyle),
            var c5_ when c5_ == MountKind.Amphibious => new MountWays(ground: true, water: true, air: s.AirStyle),
        }));
    }

    public bool Any
    {
        get => Ground || Water || (Air != AirStyle.None);
    }

    public bool Flies
    {
        get => Air == AirStyle.Fly;
    }

    public bool Glides
    {
        get => Air == AirStyle.Glide;
    }

    /// <summary>
    /// En palabras (§20.2): «tierra · vuela», «tierra y agua», «agua ·
    /// vuela»… Vacío si no se monta.
    /// </summary>
    public string Label
    {
        get
        {
            // «agua y tierra», como siempre se dijo de las anfibias.
            var where = D.Build(new DartList<string>(), l6_ =>
            {
                if (Water)
                {
                    l6_.Add("agua");
                }
                if (Ground)
                {
                    l6_.Add("tierra");
                }
            });
            string @base = where.IsEmpty ? "" : (where.Length == 1) ? ((string)(object)where.First) : $"{where[0]} y {where[1]}";
            string sky = ((string)(Air switch
            {
                var c7_ when c7_ == AirStyle.None => "",
                var c8_ when c8_ == AirStyle.Glide => "planea",
                var c9_ when c9_ == AirStyle.Fly => "vuela",
            }));
            if (DartString.IsEmpty(sky))
            {
                return @base;
            }
            if (DartString.IsEmpty(@base))
            {
                return (sky == "vuela") ? "aire" : sky;
            }
            return $"{@base} · {sky}";
        }
    }
}

public sealed partial class GroupStyle : DartEnum
{
    public static readonly GroupStyle Solitary = new("solitary", 0);
    public static readonly GroupStyle Pair = new("pair", 1);
    public static readonly GroupStyle Pack = new("pack", 2);
    public static readonly GroupStyle School = new("school", 3);

    public static readonly DartList<GroupStyle> Values = DartList<GroupStyle>.Unmodifiable(new GroupStyle[] { Solitary, Pair, Pack, School });

    private GroupStyle(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// [fan]: abanico de plumas (alto y corto en la gallina, largo en el
/// faisán).
/// </summary>
public sealed partial class TailTip : DartEnum
{
    public static readonly TailTip Plain = new("plain", 0);
    public static readonly TailTip Lantern = new("lantern", 1);
    public static readonly TailTip Tuft = new("tuft", 2);
    public static readonly TailTip Fin = new("fin", 3);
    public static readonly TailTip Fan = new("fan", 4);

    public static readonly DartList<TailTip> Values = DartList<TailTip>.Unmodifiable(new TailTip[] { Plain, Lantern, Tuft, Fin, Fan });

    private TailTip(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>[flop]: caídas hacia adelante, sobre los ojos (cerdo).</summary>
public sealed partial class EarStyle : DartEnum
{
    public static readonly EarStyle None = new("none", 0);
    public static readonly EarStyle Pointed = new("pointed", 1);
    public static readonly EarStyle Round = new("round", 2);
    public static readonly EarStyle Droopy = new("droopy", 3);
    public static readonly EarStyle Flop = new("flop", 4);

    public static readonly DartList<EarStyle> Values = DartList<EarStyle>.Unmodifiable(new EarStyle[] { None, Pointed, Round, Droopy, Flop });

    private EarStyle(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Pelaje de los de pezuña (`fauna_por_planeta.md` §6): corto o lana (un
/// volumen redondo que cubre torso y cuello; cara y patas oscuras).
/// </summary>
public sealed partial class CoatStyle : DartEnum
{
    public static readonly CoatStyle Short = new("short", 0);
    public static readonly CoatStyle Wool = new("wool", 1);

    public static readonly DartList<CoatStyle> Values = DartList<CoatStyle>.Unmodifiable(new CoatStyle[] { Short, Wool });

    private CoatStyle(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Punta del hocico: lisa o disco chato (cerdo, jabalí).</summary>
public sealed partial class SnoutTip : DartEnum
{
    public static readonly SnoutTip Plain = new("plain", 0);
    public static readonly SnoutTip Disc = new("disc", 1);

    public static readonly DartList<SnoutTip> Values = DartList<SnoutTip>.Unmodifiable(new SnoutTip[] { Plain, Disc });

    private SnoutTip(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// El pie (`fauna_por_planeta.md` §6, F3a): almohadilla con dedos, o
/// pezuña con la pata de tres huesos (muslo, pierna con corvejón y caña).
/// [talon]: ave de corral (gallina, faisán): bípeda, pata de tres huesos
/// con la caña escamosa y cuatro dedos, pico y plumas.
/// </summary>
public sealed partial class FootStyle : DartEnum
{
    public static readonly FootStyle Paw = new("paw", 0);
    public static readonly FootStyle Hoof = new("hoof", 1);
    public static readonly FootStyle Talon = new("talon", 2);

    public static readonly DartList<FootStyle> Values = DartList<FootStyle>.Unmodifiable(new FootStyle[] { Paw, Hoof, Talon });

    private FootStyle(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Patrón de la piel; los dos últimos son motivos de cultura (§2.4).</summary>
public sealed partial class SkinPattern : DartEnum
{
    public static readonly SkinPattern Gradient = new("gradient", 0);
    public static readonly SkinPattern Stripes = new("stripes", 1);
    public static readonly SkinPattern Spots = new("spots", 2);
    public static readonly SkinPattern Rings = new("rings", 3);
    public static readonly SkinPattern ShrineMarks = new("shrineMarks", 4);
    public static readonly SkinPattern ZigzagBands = new("zigzagBands", 5);

    public static readonly DartList<SkinPattern> Values = DartList<SkinPattern>.Unmodifiable(new SkinPattern[] { Gradient, Stripes, Spots, Rings, ShrineMarks, ZigzagBands });

    private SkinPattern(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Dónde vive (§3.2 y §16.2: desde el bioma del planeta).</summary>
public sealed partial class Habitat : DartEnum
{
    public static readonly Habitat Forest = new("forest", 0);
    public static readonly Habitat Peaks = new("peaks", 1);
    public static readonly Habitat ShallowSea = new("shallowSea", 2);
    public static readonly Habitat Bay = new("bay", 3);
    /// <summary>Pradera verde.</summary>
    public static readonly Habitat Meadow = new("meadow", 4);
    /// <summary>Pradera seca y meseta.</summary>
    public static readonly Habitat Dryland = new("dryland", 5);
    /// <summary>Bosque frío, tundra y nieve.</summary>
    public static readonly Habitat Frost = new("frost", 6);
    /// <summary>Pantano y orillas de lago.</summary>
    public static readonly Habitat Wetland = new("wetland", 7);
    /// <summary>Colinas, roca y acantilados.</summary>
    public static readonly Habitat Rocky = new("rocky", 8);

    public static readonly DartList<Habitat> Values = DartList<Habitat>.Unmodifiable(new Habitat[] { Forest, Peaks, ShallowSea, Bay, Meadow, Dryland, Frost, Wetland, Rocky });

    private Habitat(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Cuernos (§16.3).</summary>
public sealed partial class HornStyle : DartEnum
{
    public static readonly HornStyle None = new("none", 0);
    public static readonly HornStyle Nubs = new("nubs", 1);
    public static readonly HornStyle Curved = new("curved", 2);
    public static readonly HornStyle Straight = new("straight", 3);
    public static readonly HornStyle Antlers = new("antlers", 4);

    public static readonly DartList<HornStyle> Values = DartList<HornStyle>.Unmodifiable(new HornStyle[] { None, Nubs, Curved, Straight, Antlers });

    private HornStyle(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Melena alrededor del cuello o púas en el lomo (§16.3).</summary>
public sealed partial class ManeStyle : DartEnum
{
    public static readonly ManeStyle None = new("none", 0);
    public static readonly ManeStyle Mane = new("mane", 1);
    public static readonly ManeStyle Spikes = new("spikes", 2);

    public static readonly DartList<ManeStyle> Values = DartList<ManeStyle>.Unmodifiable(new ManeStyle[] { None, Mane, Spikes });

    private ManeStyle(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Comidas (`loop_criaturas.md` §4.3). La favorita suma mucho al domar.</summary>
public sealed partial class Food : DartEnum
{
    public static readonly Food Berries = new("berries", 0);
    public static readonly Food Fruit = new("fruit", 1);
    public static readonly Food Fish = new("fish", 2);
    public static readonly Food Seeds = new("seeds", 3);
    public static readonly Food Kelp = new("kelp", 4);
    public static readonly Food Mushrooms = new("mushrooms", 5);
    public static readonly Food Honey = new("honey", 6);

    public static readonly DartList<Food> Values = DartList<Food>.Unmodifiable(new Food[] { Berries, Fruit, Fish, Seeds, Kelp, Mushrooms, Honey });

    private Food(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Paleta de una especie: base, vientre, marcas, ojos y brillo (hex RGB).</summary>
public partial class CreaturePalette
{
    public readonly long Base;
    public readonly long Belly;
    public readonly long Marks;
    public readonly long Eye;
    public readonly long? Glow;

    public CreaturePalette(long @base, long belly, long marks, long eye, long? glow = default)
    {
        this.Base = @base;
        this.Belly = belly;
        this.Marks = marks;
        this.Eye = eye;
        this.Glow = glow;
    }
}

/// <summary>
/// Una especie del Códice. Los rasgos son rangos o valores de la especie;
/// el individuo varía dentro de ellos (§2.1).
/// </summary>
public partial class SpeciesDef
{
    /// <summary>Número fijo del Códice (#001–#151).</summary>
    public readonly long Number;
    public readonly string Name;
    public readonly CreatureFamilyId Family;
    public readonly BodyPlan Plan;
    public readonly DartList<CreatureElement> Elements;
    /// <summary>Falso: reservada para la fase 10 (en el Códice sale «???»).</summary>
    public readonly bool Implemented;
    public readonly string MythIdea;
    /// <summary>Tamaño (u): largo del lomo, del pecho a la cadera.</summary>
    public readonly double MinSize;
    /// <summary>Tamaño (u): largo del lomo, del pecho a la cadera.</summary>
    public readonly double MaxSize;
    /// <summary>
    /// Eslabones de la columna (cabeza incluida) y su perfil de radios
    /// (cuello, pecho, cadera, base de la cola), relativos al tamaño.
    /// </summary>
    public readonly long SpineCount;
    public readonly DartList<double> SpineProfile;
    /// <summary>Largo de la columna relativo al tamaño.</summary>
    public readonly double BodyLength;
    /// <summary>Patas: largo total (muslo + pierna) y grosor, relativos al tamaño.</summary>
    public readonly double LegLength;
    /// <summary>Patas: largo total (muslo + pierna) y grosor, relativos al tamaño.</summary>
    public readonly double LegThickness;
    /// <summary>Colas: cuántas, eslabones, largo relativo, rigidez (0 suelta, 1 tiesa).</summary>
    public readonly long TailCount;
    /// <summary>Colas: cuántas, eslabones, largo relativo, rigidez (0 suelta, 1 tiesa).</summary>
    public readonly long TailSegments;
    public readonly double TailLength;
    public readonly double TailStiffness;
    public readonly global::Worldloom.Features.Creatures.Domain.TailTip TailTip;
    public readonly double NeckLength;
    public readonly double Snout;
    public readonly EarStyle Ears;
    /// <summary>
    /// × del largo de las orejas (las del desierto, grandes:
    /// `fauna_por_planeta.md` §6).
    /// </summary>
    public readonly double EarSize;
    public readonly long Whiskers;
    public readonly long FinCount;
    public readonly CreaturePalette Palette;
    /// <summary>Variante rara (1 de cada 256, §2.1).</summary>
    public readonly CreaturePalette RarePalette;
    public readonly SkinPattern Pattern;
    public readonly global::Worldloom.Features.Creatures.Domain.Temperament Temperament;
    public readonly ActiveTime Active;
    public readonly GroupStyle Group;
    public readonly long GroupMin;
    public readonly long GroupMax;
    public readonly Food Favorite;
    public MountKind Mount { get; private set; }
    /// <summary>
    /// Se monta por la regla del cuerpo (`MountRule`) y no por su papel: en los
    /// mundos que ya existían no se montaba. Dónde y cuánto sale, y la clase de
    /// las otras, no cambian por ella.
    /// </summary>
    public bool MountByBody { get; private set; }
    public readonly DartList<Habitat> Habitats;
    /// <summary>Para las aves: índice del linaje en `BirdLineage` (usa ese genoma).</summary>
    public readonly long? BirdLineage;
    /// <summary>Silueta (§16.3): cuernos, melena o púas, caparazón y alas de plumas.</summary>
    public readonly HornStyle Horns;
    public readonly ManeStyle Mane;
    public readonly bool Shell;
    public readonly bool Wings;
    /// <summary>El aire de una montura de tierra o agua (`criaturas.md` §20).</summary>
    public readonly global::Worldloom.Features.Creatures.Domain.AirStyle AirStyle;
    /// <summary>Con qué planea (§20.4).</summary>
    public readonly global::Worldloom.Features.Creatures.Domain.GlidePart GlidePart;
    /// <summary>Anda a saltos: traseras juntas y delanteras juntas (§16.3).</summary>
    public readonly bool Bounds;
    /// <summary>La etapa siguiente en el Códice (la cría crece hacia ella, §16.5).</summary>
    public readonly long? Adult;
    /// <summary>Almohadilla o pezuña (con caña y corvejón).</summary>
    public readonly FootStyle Foot;
    public readonly CoatStyle Coat;
    public readonly global::Worldloom.Features.Creatures.Domain.SnoutTip SnoutTip;
    /// <summary>Colmillos que salen de la boca hacia arriba (jabalí).</summary>
    public readonly bool Tusks;
    /// <summary>Giba en la cruz (0–1); null: sale de la pesadez (`BodyFit`).</summary>
    public readonly double? Hump;
    /// <summary>Cresta y barbilla rojas (gallina).</summary>
    public readonly bool Comb;

    public SpeciesDef(long number, string name, CreatureFamilyId family, BodyPlan plan, DartList<CreatureElement> elements, bool implemented = true, string mythIdea = "", double minSize = 1.0, double maxSize = 1.0, long spineCount = 6, DartList<double> spineProfile = null, double bodyLength = 1.0, double legLength = 0.5, double legThickness = 0.08, long tailCount = 1, long tailSegments = 6, double tailLength = 0.8, double tailStiffness = 0.5, global::Worldloom.Features.Creatures.Domain.TailTip tailTip = null, double neckLength = 0.25, double snout = 0.3, EarStyle ears = null, double earSize = 1.0, long whiskers = 0, long finCount = 0, CreaturePalette palette = null, CreaturePalette rarePalette = null, SkinPattern pattern = null, global::Worldloom.Features.Creatures.Domain.Temperament temperament = null, ActiveTime active = null, GroupStyle group = null, long groupMin = 1, long groupMax = 1, Food favorite = null, MountKind mount = null, DartList<Habitat> habitats = null, long? birdLineage = default, HornStyle horns = null, ManeStyle mane = null, bool shell = false, bool wings = false, global::Worldloom.Features.Creatures.Domain.AirStyle airStyle = null, global::Worldloom.Features.Creatures.Domain.GlidePart glidePart = null, bool bounds = false, long? adult = default, FootStyle foot = null, CoatStyle coat = null, global::Worldloom.Features.Creatures.Domain.SnoutTip snoutTip = null, bool tusks = false, double? hump = default, bool comb = false)
    {
        spineProfile ??= DartList<double>.Unmodifiable(new double[] { 0.5, 0.8, 0.75, 0.4 });
        tailTip ??= global::Worldloom.Features.Creatures.Domain.TailTip.Plain;
        ears ??= EarStyle.Pointed;
        palette ??= new CreaturePalette(@base: 0x888888L, belly: 0xccccccL, marks: 0x444444L, eye: 0x111111L);
        pattern ??= SkinPattern.Gradient;
        temperament ??= global::Worldloom.Features.Creatures.Domain.Temperament.Curious;
        active ??= ActiveTime.Day;
        group ??= GroupStyle.Solitary;
        favorite ??= Food.Berries;
        mount ??= MountKind.None;
        habitats ??= DartList<Habitat>.Unmodifiable(new Habitat[] { Habitat.Forest });
        horns ??= HornStyle.None;
        mane ??= ManeStyle.None;
        airStyle ??= global::Worldloom.Features.Creatures.Domain.AirStyle.None;
        glidePart ??= global::Worldloom.Features.Creatures.Domain.GlidePart.None;
        foot ??= FootStyle.Paw;
        coat ??= CoatStyle.Short;
        snoutTip ??= global::Worldloom.Features.Creatures.Domain.SnoutTip.Plain;
        this.Number = number;
        this.Name = name;
        this.Family = family;
        this.Plan = plan;
        this.Elements = elements;
        this.Implemented = implemented;
        this.MythIdea = mythIdea;
        this.MinSize = minSize;
        this.MaxSize = maxSize;
        this.SpineCount = spineCount;
        this.SpineProfile = spineProfile;
        this.BodyLength = bodyLength;
        this.LegLength = legLength;
        this.LegThickness = legThickness;
        this.TailCount = tailCount;
        this.TailSegments = tailSegments;
        this.TailLength = tailLength;
        this.TailStiffness = tailStiffness;
        this.TailTip = tailTip;
        this.NeckLength = neckLength;
        this.Snout = snout;
        this.Ears = ears;
        this.EarSize = earSize;
        this.Whiskers = whiskers;
        this.FinCount = finCount;
        this.Palette = palette;
        this.RarePalette = rarePalette;
        this.Pattern = pattern;
        this.Temperament = temperament;
        this.Active = active;
        this.Group = group;
        this.GroupMin = groupMin;
        this.GroupMax = groupMax;
        this.Favorite = favorite;
        this.Mount = mount;
        this.Habitats = habitats;
        this.BirdLineage = birdLineage;
        this.Horns = horns;
        this.Mane = mane;
        this.Shell = shell;
        this.Wings = wings;
        this.AirStyle = airStyle;
        this.GlidePart = glidePart;
        this.Bounds = bounds;
        this.Adult = adult;
        this.Foot = foot;
        this.Coat = coat;
        this.SnoutTip = snoutTip;
        this.Tusks = tusks;
        this.Hump = hump;
        this.Comb = comb;
    }

    /// <summary>La misma especie, que se monta por su cuerpo.</summary>
    public SpeciesDef WithBodyMount(MountKind kind)
    {
        var s = (SpeciesDef)MemberwiseClone();
        s.Mount = kind;
        s.MountByBody = true;
        return s;
    }

    /// <summary>
    /// Por dónde se monta (§20.2).
    /// Vuela con jinete (`criaturas.md` §20.3): tiene alas de volador de
    /// tres tramos (§17.13.1, portadas de 61528a68).
    /// </summary>
    public bool FliesMounted
    {
        get => (Mount == MountKind.Land) && (AirStyle == global::Worldloom.Features.Creatures.Domain.AirStyle.Fly);
    }

    public MountWays Ways
    {
        get => MountWays.Of(this);
    }

    public bool Rideable
    {
        get => Mount != MountKind.None;
    }

    public bool Aquatic
    {
        get => (Plan == BodyPlan.Fish) || (Plan == BodyPlan.Manta) || (Plan == BodyPlan.Serpent) && Habitats.Contains(Habitat.Bay);
    }

    /// <summary>Cuántas patas tiene el plano.</summary>
    public long LegCount
    {
        get => ((long)(Plan switch
        {
            var c10_ when c10_ == BodyPlan.Quadruped => 4L,
            var c11_ when (c11_ == BodyPlan.Biped || c11_ == BodyPlan.Bird) => 2L,
            _ => 0L,
        }));
    }
}
public static partial class CreatureFamilyLib
{
    public static readonly CreaturePalette _fireFox = new CreaturePalette(@base: 0xd9712cL, belly: 0xf4e2c4L, marks: 0xc0281eL, eye: 0xf6d24aL, glow: 0x7fd6ffL);
    public static readonly CreaturePalette _whiteFox = new CreaturePalette(@base: 0xeeeae2L, belly: 0xffffffL, marks: 0xd02a24L, eye: 0xe9a93aL, glow: 0xffd57aL);
    /// <summary>El Códice fijo de siempre (#001–#143): el del «modo clásico».</summary>
    public static readonly DartList<SpeciesDef> ClassicSpecies = MountRule.GrantAll(D.Build(new DartList<SpeciesDef>(), l13_ =>
    {
        l13_.Add(new SpeciesDef(number: 1L, name: "Pichón de brasa", mythIdea: "cría del fénix", family: CreatureFamilyId.Birds, plan: BodyPlan.Bird, elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Fire }), minSize: 0.5, maxSize: 0.6, mount: MountKind.Air, habitats: DartList<Habitat>.Of(new Habitat[] { Habitat.Peaks }), favorite: Food.Fruit, birdLineage: 0L));
        l13_.Add(new SpeciesDef(number: 2L, name: "Fénix de cintas", mythIdea: "Fenghuang / Hō-ō", family: CreatureFamilyId.Birds, plan: BodyPlan.Bird, elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Fire }), minSize: 0.65, maxSize: 1.15, mount: MountKind.Air, habitats: DartList<Habitat>.Of(new Habitat[] { Habitat.Peaks }), favorite: Food.Fruit, temperament: Temperament.Shy, birdLineage: 0L));
        l13_.Add(new SpeciesDef(number: 3L, name: "Pichón de corona", mythIdea: "cría de garuda", family: CreatureFamilyId.Birds, plan: BodyPlan.Bird, elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Wind }), minSize: 0.5, maxSize: 0.6, mount: MountKind.Air, habitats: DartList<Habitat>.Of(new Habitat[] { Habitat.Peaks }), favorite: Food.Fish, birdLineage: 1L));
        l13_.Add(new SpeciesDef(number: 4L, name: "Garuda", mythIdea: "rey de las aves", family: CreatureFamilyId.Birds, plan: BodyPlan.Bird, elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Wind }), minSize: 0.65, maxSize: 1.15, mount: MountKind.Air, habitats: DartList<Habitat>.Of(new Habitat[] { Habitat.Peaks }), favorite: Food.Fish, temperament: Temperament.Territorial, birdLineage: 1L));
        l13_.Add(new SpeciesDef(number: 5L, name: "Hamsa", family: CreatureFamilyId.Birds, plan: BodyPlan.Bird, elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Water }), implemented: false, mount: MountKind.Air, birdLineage: 2L));
        l13_.Add(new SpeciesDef(number: 6L, name: "Adarna", family: CreatureFamilyId.Birds, plan: BodyPlan.Bird, elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Light }), implemented: false, mount: MountKind.Air, birdLineage: 3L));
        foreach (long n in DartList<long>.Of(new long[] { 7L, 8L, 9L, 10L, 11L }))
        {
            l13_.Add(new SpeciesDef(number: n, name: "???", family: CreatureFamilyId.Birds, plan: BodyPlan.Bird, elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Wind }), implemented: false));
        }
        l13_.Add(new SpeciesDef(number: 12L, name: "Brote", mythIdea: "espíritu de árbol (kodama)", family: CreatureFamilyId.FoxSpirits, plan: BodyPlan.Biped, elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Plant }), minSize: 0.13, maxSize: 0.17, spineCount: 3L, spineProfile: DartList<double>.Of(new double[] { 0.9, 0.55, 0.5, 0.3 }), bodyLength: 0.8, legLength: 0.45, legThickness: 0.12, tailCount: 0L, neckLength: 0.05, snout: 0.0, ears: EarStyle.None, palette: new CreaturePalette(@base: 0xd8e4c4L, belly: 0xeef3e2L, marks: 0x2b3324L, eye: 0x1a1f18L, glow: 0xc7ff9aL), rarePalette: new CreaturePalette(@base: 0xf0d2e6L, belly: 0xfff0faL, marks: 0x3a2434L, eye: 0x1a1018L, glow: 0xffb3e8L), temperament: Temperament.Shy, active: ActiveTime.Dusk, group: GroupStyle.Pack, groupMin: 3L, groupMax: 6L, favorite: Food.Mushrooms));
        l13_.Add(new SpeciesDef(number: 13L, name: "Colafarol", mythIdea: "zorro joven de una cola con fuego frío", family: CreatureFamilyId.FoxSpirits, plan: BodyPlan.Quadruped, elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Fire }), minSize: 0.32, maxSize: 0.38, spineCount: 6L, spineProfile: DartList<double>.Of(new double[] { 0.32, 0.42, 0.36, 0.2 }), legLength: 0.75, legThickness: 0.09, tailCount: 1L, tailSegments: 7L, tailLength: 1.2, tailStiffness: 0.35, tailTip: TailTip.Lantern, neckLength: 0.35, snout: 0.5, whiskers: 2L, palette: CreatureFamilyLib._fireFox, rarePalette: CreatureFamilyLib._whiteFox, pattern: SkinPattern.ShrineMarks, temperament: Temperament.Curious, active: ActiveTime.Night, favorite: Food.Berries));
        l13_.Add(new SpeciesDef(number: 14L, name: "Trifarol", mythIdea: "zorro de tres colas", family: CreatureFamilyId.FoxSpirits, plan: BodyPlan.Quadruped, elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Fire }), minSize: 0.65, maxSize: 0.75, spineCount: 7L, spineProfile: DartList<double>.Of(new double[] { 0.3, 0.4, 0.34, 0.2 }), legLength: 0.78, legThickness: 0.08, tailCount: 3L, tailSegments: 8L, tailLength: 1.3, tailStiffness: 0.4, tailTip: TailTip.Lantern, neckLength: 0.38, snout: 0.55, whiskers: 2L, palette: CreatureFamilyLib._fireFox, rarePalette: CreatureFamilyLib._whiteFox, pattern: SkinPattern.ShrineMarks, temperament: Temperament.Shy, active: ActiveTime.Night, group: GroupStyle.Pair, groupMin: 1L, groupMax: 2L, favorite: Food.Berries));
        l13_.Add(new SpeciesDef(number: 15L, name: "Nuevefaroles", mythIdea: "zorro sabio de nueve colas", family: CreatureFamilyId.FoxSpirits, plan: BodyPlan.Quadruped, elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Fire, CreatureElement.Light }), minSize: 1.2, maxSize: 1.4, spineCount: 8L, spineProfile: DartList<double>.Of(new double[] { 0.28, 0.4, 0.34, 0.22 }), legLength: 0.8, legThickness: 0.08, tailCount: 9L, tailSegments: 5L, tailLength: 1.25, tailStiffness: 0.45, tailTip: TailTip.Lantern, neckLength: 0.4, snout: 0.55, whiskers: 4L, palette: CreatureFamilyLib._whiteFox, rarePalette: new CreaturePalette(@base: 0x2c2a3aL, belly: 0x4a4660L, marks: 0xb48cffL, eye: 0xd8c8ffL, glow: 0xb48cffL), pattern: SkinPattern.ShrineMarks, temperament: Temperament.Territorial, active: ActiveTime.Night, favorite: Food.Honey, mount: MountKind.Land));
        l13_.Add(new SpeciesDef(number: 16L, name: "Tamborín", mythIdea: "tanuki barrigón que tamborilea", family: CreatureFamilyId.FoxSpirits, plan: BodyPlan.Quadruped, elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Earth }), minSize: 0.45, maxSize: 0.55, spineCount: 5L, spineProfile: DartList<double>.Of(new double[] { 0.42, 0.7, 0.62, 0.3 }), legLength: 0.45, legThickness: 0.12, tailCount: 1L, tailSegments: 5L, tailLength: 0.6, tailStiffness: 0.6, tailTip: TailTip.Tuft, neckLength: 0.2, snout: 0.3, ears: EarStyle.Round, palette: new CreaturePalette(@base: 0x7a5a3aL, belly: 0xd8c09aL, marks: 0x2a1e14L, eye: 0x140e0aL), rarePalette: new CreaturePalette(@base: 0xb8b0a0L, belly: 0xf0ead8L, marks: 0x4a4038L, eye: 0x140e0aL), pattern: SkinPattern.Rings, temperament: Temperament.Sleepy, active: ActiveTime.Dusk, favorite: Food.Fruit));
        l13_.Add(new SpeciesDef(number: 17L, name: "Guardasantuario", mythIdea: "perro-león guardián de los templos (komainu)", family: CreatureFamilyId.FoxSpirits, plan: BodyPlan.Quadruped, elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Stone }), minSize: 1.3, maxSize: 1.5, spineCount: 6L, spineProfile: DartList<double>.Of(new double[] { 0.45, 0.6, 0.48, 0.28 }), legLength: 0.7, legThickness: 0.14, tailCount: 1L, tailSegments: 5L, tailLength: 0.7, tailStiffness: 0.75, tailTip: TailTip.Tuft, neckLength: 0.22, snout: 0.28, ears: EarStyle.Droopy, palette: new CreaturePalette(@base: 0x9a968cL, belly: 0xc8c2b4L, marks: 0x3f6a52L, eye: 0xe8b84aL), rarePalette: new CreaturePalette(@base: 0xc89a3aL, belly: 0xe8cc80L, marks: 0x7a2a1aL, eye: 0x1a1a1aL), pattern: SkinPattern.Spots, temperament: Temperament.Territorial, favorite: Food.Seeds, mount: MountKind.Land));
        l13_.AddAll(CodexPhase10Lib.FoxSpiritsRest);
        l13_.Add(new SpeciesDef(number: 23L, name: "Chispa de arrecife", mythIdea: "peces que van en cardumen", family: CreatureFamilyId.Reef, plan: BodyPlan.Fish, elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Water }), minSize: 0.11, maxSize: 0.14, spineCount: 6L, spineProfile: DartList<double>.Of(new double[] { 0.35, 0.45, 0.3, 0.12 }), tailCount: 0L, finCount: 2L, snout: 0.15, ears: EarStyle.None, palette: new CreaturePalette(@base: 0x2a9ad8L, belly: 0xe8f4ffL, marks: 0xf6c23aL, eye: 0x101010L), rarePalette: new CreaturePalette(@base: 0xe85a8aL, belly: 0xfff0f4L, marks: 0xffffffL, eye: 0x101010L), pattern: SkinPattern.Stripes, temperament: Temperament.Shy, active: ActiveTime.Always, group: GroupStyle.School, groupMin: 10L, groupMax: 20L, favorite: Food.Kelp, habitats: DartList<Habitat>.Of(new Habitat[] { Habitat.ShallowSea })));
        l13_.Add(new SpeciesDef(number: 24L, name: "Raya de marea", mythIdea: "manta joven", family: CreatureFamilyId.Reef, plan: BodyPlan.Manta, elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Water }), minSize: 0.75, maxSize: 0.85, spineCount: 4L, spineProfile: DartList<double>.Of(new double[] { 0.3, 0.35, 0.25, 0.1 }), tailCount: 1L, tailSegments: 6L, tailLength: 1.0, tailStiffness: 0.2, ears: EarStyle.None, palette: new CreaturePalette(@base: 0x2a3a5aL, belly: 0xf2f4f6L, marks: 0x6ad0e0L, eye: 0x0a0a0aL), pattern: SkinPattern.ZigzagBands, temperament: Temperament.Curious, active: ActiveTime.Always, group: GroupStyle.Pair, groupMin: 1L, groupMax: 3L, favorite: Food.Kelp, habitats: DartList<Habitat>.Of(new Habitat[] { Habitat.ShallowSea })));
        l13_.Add(new SpeciesDef(number: 25L, name: "Manta del velo", mythIdea: "manta grande que lleva a los navegantes", family: CreatureFamilyId.Reef, plan: BodyPlan.Manta, elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Water, CreatureElement.Wind }), minSize: 2.2, maxSize: 2.6, spineCount: 4L, spineProfile: DartList<double>.Of(new double[] { 0.3, 0.35, 0.25, 0.1 }), tailCount: 1L, tailSegments: 8L, tailLength: 1.1, tailStiffness: 0.2, ears: EarStyle.None, palette: new CreaturePalette(@base: 0x1c2638L, belly: 0xf2f4f6L, marks: 0x7ae0d0L, eye: 0x0a0a0aL, glow: 0x7ae0d0L), rarePalette: new CreaturePalette(@base: 0xe8e8eeL, belly: 0xffffffL, marks: 0x3a6ad8L, eye: 0x0a0a0aL, glow: 0x8ab0ffL), pattern: SkinPattern.ZigzagBands, temperament: Temperament.Curious, active: ActiveTime.Always, favorite: Food.Fish, mount: MountKind.Water, habitats: DartList<Habitat>.Of(new Habitat[] { Habitat.ShallowSea })));
        l13_.Add(new SpeciesDef(number: 26L, name: "Honu anciana", mythIdea: "tortuga sabia que guía a los navegantes", family: CreatureFamilyId.Reef, plan: BodyPlan.Quadruped, elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Water, CreatureElement.Earth }), minSize: 1.1, maxSize: 1.3, spineCount: 5L, spineProfile: DartList<double>.Of(new double[] { 0.22, 0.62, 0.58, 0.15 }), bodyLength: 0.9, legLength: 0.35, legThickness: 0.16, tailCount: 1L, tailSegments: 3L, tailLength: 0.25, tailStiffness: 0.8, neckLength: 0.35, snout: 0.2, ears: EarStyle.None, palette: new CreaturePalette(@base: 0x4f6a3aL, belly: 0xd8c890L, marks: 0xa8783aL, eye: 0x101010L), pattern: SkinPattern.ZigzagBands, temperament: Temperament.Sleepy, active: ActiveTime.Always, favorite: Food.Kelp, mount: MountKind.Amphibious, habitats: DartList<Habitat>.Of(new Habitat[] { Habitat.ShallowSea })));
        l13_.Add(new SpeciesDef(number: 27L, name: "Guardián de la bahía", mythIdea: "guardián de agua (taniwha)", family: CreatureFamilyId.Reef, plan: BodyPlan.Serpent, elements: DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Water }), minSize: 3.2, maxSize: 3.8, spineCount: 18L, spineProfile: DartList<double>.Of(new double[] { 0.09, 0.1, 0.08, 0.03 }), bodyLength: 2.2, tailCount: 0L, finCount: 6L, neckLength: 0.1, snout: 0.6, ears: EarStyle.None, whiskers: 2L, palette: new CreaturePalette(@base: 0x1f5a5aL, belly: 0xc8e0c8L, marks: 0xe8d8a0L, eye: 0xff9a3aL, glow: 0x9affe0L), rarePalette: new CreaturePalette(@base: 0x5a1f2aL, belly: 0xe8c8c0L, marks: 0xf0c060L, eye: 0x9affe0L, glow: 0xffb070L), pattern: SkinPattern.ZigzagBands, temperament: Temperament.Territorial, active: ActiveTime.Always, favorite: Food.Fish, mount: MountKind.Water, habitats: DartList<Habitat>.Of(new Habitat[] { Habitat.Bay })));
        l13_.AddAll(CodexPhase10Lib.ReefRest);
        l13_.AddAll(CodexPhase10Lib.Phase10Families);
    }));

    /// <summary>
    /// Las especies del Códice: las de la fase 5 (`implemented`) y las
    /// reservadas (§3.1). Ordenadas por número.
    /// El Códice del planeta cargado: el fijo en modo clásico o el generado
    /// por la semilla (`fauna_por_planeta.md` §6).
    /// </summary>
    public static DartList<SpeciesDef> CodexSpecies
    {
        get => PlanetCodex.Active.Species;
    }

    /// <summary>La especie con ese número (o null si no está en la lista todavía).</summary>
    public static SpeciesDef SpeciesByNumber(long number)
    {
        foreach (var s in CreatureFamilyLib.CodexSpecies)
        {
            if (s.Number == number)
            {
                return s;
            }
        }
        // Los legendarios (#144–#151): fase 11 o los del planeta.
        foreach (var l in LegendariesLib.Legends)
        {
            if (l.Number == number)
            {
                return l.Species;
            }
        }
        return null;
    }
}
