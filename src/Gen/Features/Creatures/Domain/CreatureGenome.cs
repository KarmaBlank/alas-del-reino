// Traducido de features/creatures/domain/creature_genome.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// Un individuo (`criaturas.md` §2.1): su especie más una semilla. Todo lo
/// demás sale de ahí, igual en cualquier máquina. Se guarda en 6 bytes
/// (número del Códice y semilla), nunca la malla.
/// </summary>
public partial class CreatureGenome
{
    /// <summary>Cuánto más larga la columna de los de pezuña.</summary>
    public const double HoofLength = 1.35;
    /// <summary>La grupa de los de pezuña, en radios del pecho.</summary>
    public const double HoofRump = 0.85;
    public readonly SpeciesDef Species;
    public readonly long Seed;
    /// <summary>Tamaño (u) dentro del rango de la especie.</summary>
    public readonly double Size;
    /// <summary>Variación chica del individuo (±8 %): nunca cambia la silueta grande.</summary>
    public readonly double LengthScale;
    /// <summary>Variación chica del individuo (±8 %): nunca cambia la silueta grande.</summary>
    public readonly double GirthScale;
    /// <summary>Variación chica del individuo (±8 %): nunca cambia la silueta grande.</summary>
    public readonly double LegScale;
    /// <summary>Variación chica del individuo (±8 %): nunca cambia la silueta grande.</summary>
    public readonly double TailScale;
    /// <summary>Corrimiento de tono (vueltas, ±0,03).</summary>
    public readonly double HueShift;
    /// <summary>Dónde caen las manchas y franjas (0–1).</summary>
    public readonly double PatternPhase;
    public readonly global::Worldloom.Features.Creatures.Domain.Temperament Temperament;
    public readonly bool Rare;
    /// <summary>
    /// Luce el pelaje raro sin serlo (premio del Códice, `codice_v2.md`
    /// §2). No cambia [rare] (el Códice y el coop siguen viendo la de
    /// verdad).
    /// </summary>
    public readonly bool Coat;
    /// <summary>Cuánto creció (0,4–1; 1 = adulta). [size] ya lo incluye.</summary>
    public readonly double Growth;
    /// <summary>Con qué probabilidad salió rara (para rearmarla igual).</summary>
    public readonly double RareOdds;
    /// <summary>
    /// Potencial (1–5) de rapidez, aguante, apetito y brío (§4.6 del
    /// paraguas). Vacío si no se monta.
    /// </summary>
    public readonly DartList<long> StatPotentials;
    /// <summary>
    /// Proporciones creíbles (§19.2): cuánto se alargan las patas, se afina
    /// el torso y engordan las patas.
    /// </summary>
    private BodyFit FitLate;
    private bool FitLateSet;
    public BodyFit Fit
    {
        get
        {
            if (!FitLateSet) { FitLate = BodyFit.Of(Species, radii: _rawSpineRadii(), spineLength: SpineLength, legLength: _rawLegLength); FitLateSet = true; }
            return FitLate;
        }
        set { FitLate = value; FitLateSet = true; }
    }

    public struct CtorPrivate { }
    public CreatureGenome(CtorPrivate _, SpeciesDef species, long seed, double size, double lengthScale, double girthScale, double legScale, double tailScale, double hueShift, double patternPhase, global::Worldloom.Features.Creatures.Domain.Temperament temperament, bool rare, DartList<long> statPotentials, double growth, double rareOdds, bool coat = false)
    {
        this.Species = species;
        this.Seed = seed;
        this.Size = size;
        this.LengthScale = lengthScale;
        this.GirthScale = girthScale;
        this.LegScale = legScale;
        this.TailScale = tailScale;
        this.HueShift = hueShift;
        this.PatternPhase = patternPhase;
        this.Temperament = temperament;
        this.Rare = rare;
        this.StatPotentials = statPotentials;
        this.Growth = growth;
        this.RareOdds = rareOdds;
        this.Coat = coat;
    }

    /// <summary>
    /// [growth] (0,4–1): tamaño de cría (§16.5); [rareOdds], la
    /// probabilidad de la variante rara (las crías la sacan más seguido).
    /// </summary>
    public static CreatureGenome Create(SpeciesDef species, long seed, double growth = 1.0, double rareOdds = 0.00390625, bool coat = false)
    {
        var r = new DartRandom(CreatureGenomeLib.MixSeed(species.Number, seed, 0x5eedL));
        double vary(double amount)
        {
            return 1L + (r.NextDouble() * 2L - 1L) * amount;
        }
        double size = (species.MinSize + (species.MaxSize - species.MinSize) * r.NextDouble()) * growth;
        // 70 % el temperamento típico de la especie; si no, otro al azar.
        bool typical = r.NextDouble() < 0.7;
        var other = global::Worldloom.Features.Creatures.Domain.Temperament.Values[r.NextInt(global::Worldloom.Features.Creatures.Domain.Temperament.Values.Length)];
        bool rare = r.NextDouble() < rareOdds;
        var stats = D.Build(new DartList<long>(), l1_ =>
        {
            for (long i = 0; i < 4; i++)
            {
                l1_.Add(1 + r.NextInt(5L));
            }
        });
        return new CreatureGenome(default(CreatureGenome.CtorPrivate), species: species, seed: seed, size: size, lengthScale: vary(0.08), girthScale: vary(0.08), legScale: vary(0.06), tailScale: vary(0.08), hueShift: (r.NextDouble() * 2L - 1L) * 0.03, patternPhase: r.NextDouble(), temperament: typical ? species.Temperament : other, rare: rare, statPotentials: species.Rideable ? stats : new DartList<long>(), growth: growth, rareOdds: rareOdds, coat: coat);
    }

    /// <summary>Qué tan cría es (1 recién nacida, 0 adulta).</summary>
    public double Youth
    {
        get => D.Clamp((double)((1L - Growth) / 0.6), 0.0, 1.0);
    }

    /// <summary>
    /// La cría tiene la cabeza y los ojos más grandes (§16.5): +30 % la
    /// cabeza y +20 % los ojos al nacer, nada de adulta.
    /// </summary>
    public double HeadScale
    {
        get => 1L + 0.3 * Youth;
    }

    public double EyeScale
    {
        get => 1L + 0.2 * Youth;
    }

    /// <summary>Se monta si la especie se monta y ya es adulta (§16.5).</summary>
    public bool Rideable
    {
        get => Species.Rideable && Growth >= 1L;
    }

    public CreaturePalette Palette
    {
        get
        {
            if ((!Rare) && (!Coat))
            {
                return Species.Palette;
            }
            return Species.RarePalette ?? _derivedRare(Species.Palette);
        }
    }

    /// <summary>
    /// Variante rara sin paleta propia (§16.4): la base y las marcas se
    /// cambian por tonos claros y brillantes (un «albino dorado»).
    /// </summary>
    public static CreaturePalette _derivedRare(CreaturePalette p)
    {
        long lift(long hex, double k, long towards)
        {
            long ch(long s)
            {
                return (D.Shr(hex, s)) & 255;
            }
            long to(long s)
            {
                return (D.Shr(towards, s)) & 255;
            }
            long mix(long s)
            {
                return D.Clamp(D.Round((ch(s) + (to(s) - ch(s)) * k)), 0L, 255L);
            }
            return ((D.Shl(mix(16L), 16)) | (D.Shl(mix(8L), 8))) | mix(0L);
        }
        return new CreaturePalette(@base: lift(p.Base, 0.7, 0xf4ecd8L), belly: lift(p.Belly, 0.5, 0xffffffL), marks: lift(p.Marks, 0.75, 0xe8b040L), eye: p.Eye, glow: p.Glow ?? 0xffe08a);
    }

    /// <summary>Largo de la columna (u), de la nariz a la base de la cola.</summary>
    public double SpineLength
    {
        get => Size * Species.BodyLength * LengthScale * ((Species.Foot == FootStyle.Hoof) ? (double)(HoofLength) : (double)(1L));
    }

    /// <summary>
    /// Largo total de una pata (muslo + pierna), ya con las proporciones
    /// creíbles (§19.2).
    /// </summary>
    public double LegLength
    {
        get => _rawLegLength * Fit.LegFactor;
    }

    public double _rawLegLength
    {
        get => Size * Species.LegLength * LegScale;
    }

    /// <summary>
    /// Radio de la pata (u), el de la malla del muslo y la canilla: sostiene
    /// el peso del torso (§19.2).
    /// </summary>
    public double LegRadius
    {
        get => Fit.LegRadius;
    }

    public double TailLength
    {
        get => Size * Species.TailLength * TailScale;
    }

    /// <summary>
    /// Radio de cada eslabón de la columna, interpolando el perfil (§2.3),
    /// con el torso que las patas aguantan (§19.2).
    /// </summary>
    public DartList<double> SpineRadii()
    {
        double k = Fit.GirthFactor;
        return D.Build(new DartList<double>(), l2_ =>
        {
            foreach (double r in _rawSpineRadii())
            {
                l2_.Add(r * k);
            }
        });
    }

    public DartList<double> _rawSpineRadii()
    {
        var raw = _profileRadii();
        if ((Species.Foot != FootStyle.Hoof) || raw.Length < 3)
        {
            return raw;
        }
        // Los de pezuña: grupa llena, casi tan alta como el pecho; la cola
        // nace de ella, no del torso que se afina (`fauna_por_planeta.md` §6).
        double big = 0.0;
        foreach (double r in raw)
        {
            big = System.Math.Max(big, r);
        }
        long half = D.DivInt(raw.Length, 2);
        return D.Build(new DartList<double>(), l3_ =>
        {
            for (long i = 0; i < raw.Length; i++)
            {
                l3_.Add((i < half) ? raw[i] : System.Math.Max(raw[i], big * HoofRump));
            }
        });
    }

    public DartList<double> _profileRadii()
    {
        long n = Species.SpineCount;
        var p = Species.SpineProfile;
        return D.Build(new DartList<double>(), l4_ =>
        {
            for (long iLoop = 0; iLoop < n; iLoop++)
            {
                long i = iLoop;
                l4_.Add(((System.Func<double>)(() =>
                {
                    double t = (n == 1) ? 0.0 : ((double)i / (n - 1)) * (p.Length - 1);
                    long k = D.Clamp(D.Floor(t), 0L, p.Length - 2);
                    double f = t - k;
                    return (p[k] * (1L - f) + p[k + 1] * f) * Size * GirthScale * 0.5;
                }))());
            }
        });
    }

    /// <summary>Bytes que identifican al individuo: número del Códice y semilla.</summary>
    public override bool Equals(object other)
    {
        return (other is CreatureGenome) && (((CreatureGenome)other).Species.Number == Species.Number) && (((CreatureGenome)other).Seed == Seed);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(Species.Number, Seed));
    }

    public static bool operator ==(CreatureGenome a, CreatureGenome b) => D.Eq(a, b);
    public static bool operator !=(CreatureGenome a, CreatureGenome b) => !D.Eq(a, b);
}
public static partial class CreatureGenomeLib
{
    /// <summary>Probabilidad de la variante rara de color (§2.1).</summary>
    public const double RareChance = 0.00390625;

    /// <summary>
    /// Mezcla de enteros de 32 bits, igual en cualquier máquina (no depende de
    /// `hashCode`). Base de todas las semillas de criaturas (§2.1, §5.1).
    /// </summary>
    public static long MixSeed(long a, long b = 0, long c = 0, long d = 0)
    {
        long h = 0x9e3779b9L;
        foreach (long v in DartList<long>.Of(new long[] { a, b, c, d }))
        {
            h ^= v & 0xffffffffL;
            h = (h * 0x85ebca6bL) & 0xffffffffL;
            h ^= D.Shr(h, 13);
            h = (h * 0xc2b2ae35L) & 0xffffffffL;
            h ^= D.Shr(h, 16);
        }
        return h;
    }
}
