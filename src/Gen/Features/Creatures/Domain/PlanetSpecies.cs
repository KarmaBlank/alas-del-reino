// Traducido de features/creatures/domain/planet_species.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>Dónde vive una especie: tierra, agua o aire (`fauna_por_planeta.md` §6).</summary>
public sealed partial class Realm : DartEnum
{
    public static readonly Realm Land = new("land", 0);
    public static readonly Realm Water = new("water", 1);
    public static readonly Realm Air = new("air", 2);

    public static readonly DartList<Realm> Values = DartList<Realm>.Unmodifiable(new Realm[] { Land, Water, Air });

    private Realm(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Qué papel tiene en el planeta.</summary>
public sealed partial class NicheRole : DartEnum
{
    public static readonly NicheRole Mount = new("mount", 0);
    public static readonly NicheRole Companion = new("companion", 1);
    public static readonly NicheRole Fauna = new("fauna", 2);

    public static readonly DartList<NicheRole> Values = DartList<NicheRole>.Unmodifiable(new NicheRole[] { Mount, Companion, Fauna });

    private NicheRole(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>El nicho de una especie: bioma × reino × rol.</summary>
public partial class Niche
{
    public readonly Habitat Biome;
    public readonly global::Worldloom.Features.Creatures.Domain.Realm Realm;
    public readonly NicheRole Role;

    public Niche(Habitat biome, global::Worldloom.Features.Creatures.Domain.Realm realm, NicheRole role)
    {
        this.Biome = biome;
        this.Realm = realm;
        this.Role = role;
    }
}

/// <summary>
/// El gusto de la fauna de un planeta (§6): lo que tienen en común sus
/// especies, además del bioma. Es lo que hace que dos planetas no se
/// parezcan aunque compartan biomas. Sale solo de la semilla.
/// </summary>
public partial class PlanetFaunaStyle
{
    /// <summary>Giro del tono de todas sus especies (vueltas) y su saturación.</summary>
    public readonly double HueShift;
    /// <summary>Giro del tono de todas sus especies (vueltas) y su saturación.</summary>
    public readonly double Saturation;
    /// <summary>Los 2–3 tonos base del planeta (vueltas), armónicos entre sí.</summary>
    public readonly DartList<double> BaseHues;
    /// <summary>Cuánto le gustan los cuernos (0–1) y de qué tipo.</summary>
    public readonly double Horns;
    public readonly HornStyle HornKind;
    /// <summary>Sesgos del cuello, las patas y la masa, y × del largo de cola.</summary>
    public readonly double Neck;
    /// <summary>Sesgos del cuello, las patas y la masa, y × del largo de cola.</summary>
    public readonly double Legs;
    /// <summary>Sesgos del cuello, las patas y la masa, y × del largo de cola.</summary>
    public readonly double Heft;
    /// <summary>Sesgos del cuello, las patas y la masa, y × del largo de cola.</summary>
    public readonly double Tail;
    /// <summary>Eslabones de más o de menos.</summary>
    public readonly long Spine;
    /// <summary>Sus dos dibujos de piel preferidos.</summary>
    public readonly DartList<SkinPattern> Patterns;
    /// <summary>Sus orejas típicas (fuera del frío y el desierto).</summary>
    public readonly EarStyle Ears;
    public readonly bool Whiskers;
    /// <summary>Probabilidad de crin y de que una especie de tierra sea bípeda.</summary>
    public readonly double Mane;
    /// <summary>Probabilidad de crin y de que una especie de tierra sea bípeda.</summary>
    public readonly double Biped;
    /// <summary>Tono de las marcas respecto de la base (vueltas).</summary>
    public readonly double MarkHue;

    public struct CtorPrivate { }
    public PlanetFaunaStyle(CtorPrivate _, double hueShift, double saturation, DartList<double> baseHues, double horns, HornStyle hornKind, double neck, double legs, double tail, long spine, double heft, DartList<SkinPattern> patterns, EarStyle ears, bool whiskers, double mane, double biped, double markHue)
    {
        this.HueShift = hueShift;
        this.Saturation = saturation;
        this.BaseHues = baseHues;
        this.Horns = horns;
        this.HornKind = hornKind;
        this.Neck = neck;
        this.Legs = legs;
        this.Tail = tail;
        this.Spine = spine;
        this.Heft = heft;
        this.Patterns = patterns;
        this.Ears = ears;
        this.Whiskers = whiskers;
        this.Mane = mane;
        this.Biped = biped;
        this.MarkHue = markHue;
    }

    public static PlanetFaunaStyle Of(long planetSeed)
    {
        var r = new DartRandom(PlanetNamesLib.MixSeed(planetSeed, 0xfa0aL));
        double around(double spread)
        {
            return (r.NextDouble() * 2L - 1L) * spread;
        }
        var patterns = DartList<SkinPattern>.Of(new SkinPattern[]
        {
            SkinPattern.Gradient,
            SkinPattern.Stripes,
            SkinPattern.Spots,
            SkinPattern.Rings,
            SkinPattern.ZigzagBands,
        });
        patterns.Shuffle(r);
        var ears = DartList<EarStyle>.Of(new EarStyle[] { EarStyle.Pointed, EarStyle.Round, EarStyle.Droopy });
        ears.Shuffle(r);
        return new PlanetFaunaStyle(default(PlanetFaunaStyle.CtorPrivate), hueShift: around(0.22), saturation: 0.55 + 0.35 * r.NextDouble(), baseHues: _harmony(r), horns: r.NextDouble(), hornKind: DartList<HornStyle>.Of(new HornStyle[]
        {
            HornStyle.Curved,
            HornStyle.Straight,
            HornStyle.Antlers,
            HornStyle.Nubs,
        })[r.NextInt(4L)], neck: around(0.15), legs: around(0.14), tail: 0.55 + 0.9 * r.NextDouble(), spine: r.NextInt(3L) - 1, heft: around(0.25), patterns: patterns.Take(2L).ToList(), ears: ((EarStyle)(object)ears.First), whiskers: r.NextDouble() < 0.4, mane: r.NextDouble() * 0.6, biped: r.NextDouble() * 0.25, markHue: around(0.5));
    }

    public static DartList<double> _harmony(DartRandom r)
    {
        double h0 = r.NextDouble();
        double step = 0.06 + 0.1 * r.NextDouble();
        long n = 2 + r.NextInt(2L);
        // Análogos, y a veces uno opuesto suave.
        var @out = D.Build(new DartList<double>(), l1_ =>
        {
            for (long i = 0; i < n; i++)
            {
                l1_.Add(D.Mod((h0 + step * i), 1.0));
            }
        });
        if (r.NextDouble() < 0.35)
        {
            @out[n - 1] = D.Mod((h0 + 0.5), 1.0);
        }
        return @out;
    }
}

/// <summary>
/// El generador de especies por semilla (`fauna_por_planeta.md` §6). Una
/// especie sale de (semilla del planeta, ranura, nicho): el mismo
/// planeta da siempre la misma. Dart puro.
/// </summary>
public static partial class PlanetSpecies
{
    /// <summary>Los nichos de la foto temprana (§6): uno por bioma y papel típico.</summary>
    public static readonly DartList<Niche> Sampler = DartList<Niche>.Unmodifiable(new Niche[]
    {
        new Niche(Habitat.Meadow, Realm.Land, NicheRole.Mount),
        new Niche(Habitat.Frost, Realm.Land, NicheRole.Mount),
        new Niche(Habitat.Dryland, Realm.Land, NicheRole.Companion),
        new Niche(Habitat.Forest, Realm.Land, NicheRole.Fauna),
        new Niche(Habitat.Wetland, Realm.Land, NicheRole.Companion),
        new Niche(Habitat.Peaks, Realm.Air, NicheRole.Mount),
        new Niche(Habitat.Bay, Realm.Water, NicheRole.Mount),
    });

    /// <summary>La región (cultura de nombres) de cada bioma.</summary>
    public static long RegionOf(Habitat h)
    {
        return ((long)(h switch
        {
            var c2_ when (c2_ == Habitat.Frost || c2_ == Habitat.Peaks) => 0L,
            var c3_ when (c3_ == Habitat.Dryland || c3_ == Habitat.Rocky) => 1L,
            var c4_ when (c4_ == Habitat.Forest || c4_ == Habitat.Wetland) => 2L,
            var c5_ when c5_ == Habitat.Meadow => 3L,
            var c6_ when (c6_ == Habitat.ShallowSea || c6_ == Habitat.Bay) => 4L,
        }));
    }

    public static SpeciesDef Make(long planetSeed, long slot, Niche niche)
    {
        var style = PlanetFaunaStyle.Of(planetSeed);
        var r = new DartRandom(PlanetNamesLib.MixSeed(planetSeed, 0x51e5 + slot * 104729));
        double u(double a, double b2)
        {
            return a + (b2 - a) * r.NextDouble();
        }
        bool chance(double p)
        {
            return r.NextDouble() < p;
        }
        var b = niche.Biome;
        bool cold = b == Habitat.Frost;
        bool dry = b == Habitat.Dryland;
        bool wet = b == Habitat.Wetland;
        bool high = (b == Habitat.Peaks) || (b == Habitat.Rocky);
        bool mount = niche.Role == NicheRole.Mount;
        // ── El plan ──
        BodyPlan plan = ((BodyPlan)(niche.Realm switch
        {
            var c7_ when c7_ == Realm.Water => mount ? (chance(0.5) ? BodyPlan.Manta : BodyPlan.Serpent) : (chance(0.55) ? BodyPlan.Quadruped : BodyPlan.Serpent),
            var c8_ when c8_ == Realm.Air => BodyPlan.Quadruped,
            var c9_ when c9_ == Realm.Land => ((!mount) && chance(style.Biped)) ? BodyPlan.Biped : (((!mount) && (!cold) && chance(0.08)) ? BodyPlan.Serpent : BodyPlan.Quadruped),
        }));
        bool swimmer = niche.Realm == Realm.Water;
        // ── Masa y patas (las reglas del bioma, §6) ──
        double heft = D.Clamp((double)(u(0.0, 1.0) + style.Heft + (cold ? (double)(0.35) : (double)(0L)) + (dry ? (double)(-0.3) : (double)(0L)) + (high ? (double)(0.1) : (double)(0L)) + (mount ? (double)(-0.15) : (double)(0L))), 0.0, 1.0);
        bool hoof = (plan == BodyPlan.Quadruped) && (!swimmer) && chance((((b == Habitat.Meadow) || dry || high || cold) ? 0.55 : 0.25) + (mount ? (double)(0.15) : (double)(0L)));
        double legs = u(0.4, 0.95) + style.Legs + (dry ? (double)(0.2) : (double)(0L)) + (wet ? (double)(0.1) : (double)(0L)) + (cold ? (double)(-0.1) : (double)(0L)) - 0.2 * heft;
        if (hoof)
        {
            legs = System.Math.Max(legs, u(0.78, 1.0));
        }
        if (swimmer)
        {
            legs *= 0.55;
        }
        legs = D.Clamp((double)legs, 0.25, 1.2);
        double neck = D.Clamp((double)(u(0.08, 0.42) + style.Neck + (hoof ? (double)(0.12) : (double)(0L)) + (wet ? (double)(0.1) : (double)(0L))), 0.05, 0.6);
        // ── Tamaño ──
        double size = ((double)(niche.Role switch
        {
            var c10_ when c10_ == NicheRole.Mount => u(1.1, 1.9),
            var c11_ when c11_ == NicheRole.Companion => u(0.3, 0.9),
            var c12_ when c12_ == NicheRole.Fauna => u(0.15, 1.1),
        })) * (cold ? (double)(1.12) : (double)(1L)) * ((plan == BodyPlan.Serpent) ? (double)(1.4) : (double)(1L));
        // Las acuáticas domables son nadadoras grandes, no peces (§6).
        double swimSize = swimmer ? System.Math.Max(size, u(0.9, 1.3)) : size;
        // ── Cola, cabeza, orejas ──
        double tailLength = D.Clamp((double)(u(0.15, 1.0) * style.Tail * (cold ? (double)(0.6) : (double)(1L)) * (hoof ? (double)(0.6) : (double)(1L))), 0.08, 1.4);
        TailTip tip = swimmer ? TailTip.Fin : (hoof && chance(0.6)) ? TailTip.Tuft : (((b == Habitat.Forest) && chance(0.15)) ? TailTip.Lantern : TailTip.Plain);
        EarStyle ears = swimmer ? EarStyle.None : cold ? EarStyle.Round : dry ? EarStyle.Pointed : ((hoof && chance(0.5)) ? EarStyle.Droopy : style.Ears);
        double earSize = dry ? u(1.6, 2.2) : cold ? u(0.6, 0.8) : u(0.8, 1.3);
        // ── Silueta ──
        double hornsP = style.Horns * (high ? (double)(1.5) : (double)(1L)) * (hoof ? 1.6 : 0.5) * (mount ? (double)(1.2) : (double)(1L));
        HornStyle horns = ((!swimmer) && chance(hornsP)) ? (hoof ? style.HornKind : HornStyle.Nubs) : HornStyle.None;
        ManeStyle mane = ((!swimmer) && chance(style.Mane * (mount ? 1.4 : 0.6))) ? ManeStyle.Mane : ManeStyle.None;
        CoatStyle coat = (cold && (!swimmer) && (heft > 0.55 || chance(0.4))) ? CoatStyle.Wool : CoatStyle.Short;
        bool wings = niche.Realm == Realm.Air;
        // ── Columna ──
        long spineCount = ((long)(plan switch
        {
            var c13_ when c13_ == BodyPlan.Serpent => 10 + r.NextInt(4L),
            var c14_ when c14_ == BodyPlan.Manta => 5L,
            var c15_ when c15_ == BodyPlan.Biped => 3L,
            _ => D.Clamp((5 + r.NextInt(3L) + style.Spine), 4L, 9L),
        }));
        double h = heft;
        DartList<double> profile = ((DartList<double>)(plan switch
        {
            var c17_ when c17_ == BodyPlan.Serpent => DartList<double>.Of(new double[] { 0.45, 0.6, 0.55, 0.3 }),
            var c18_ when c18_ == BodyPlan.Manta => DartList<double>.Of(new double[] { 0.4, 1.0, 0.9, 0.3 }),
            var c19_ when c19_ == BodyPlan.Biped => DartList<double>.Of(new double[] { 0.85, 0.55 + 0.2 * h, 0.5 + 0.2 * h, 0.3 }),
            _ => DartList<double>.Of(new double[] { 0.42 + 0.3 * h, 0.7 + 0.35 * h, 0.64 + 0.3 * h, 0.3 + 0.2 * h }),
        }));
        // ── Color (§6): el bioma da el tono, el planeta lo gira ──
        var palette = _palette(r, b, style);
        SkinPattern pattern = (cold && chance(0.6)) ? SkinPattern.Gradient : (((b == Habitat.Forest) && chance(0.5)) ? SkinPattern.Stripes : style.Patterns[r.NextInt(2L)]);
        // ── Nombre (§6) ──
        long region = RegionOf(b);
        var name = Phonotactics.Of(planetSeed, region).Name(r);
        var def = new SpeciesDef(number: slot, name: name, family: _family(b), plan: plan, elements: _elements(b, r), minSize: swimSize * 0.88, maxSize: swimSize * 1.12, spineCount: spineCount, spineProfile: profile, bodyLength: (plan == BodyPlan.Serpent) ? u(1.8, 2.6) : u(0.85, 1.3), legLength: legs, legThickness: hoof ? 0.05 + 0.04 * h : 0.06 + 0.08 * h, tailCount: 1L, tailSegments: (plan == BodyPlan.Serpent) ? 4L : 3 + r.NextInt(6L), tailLength: tailLength, tailStiffness: u(0.3, 0.8), tailTip: tip, neckLength: neck, snout: hoof ? u(0.35, 0.5) : u(0.15, 0.5), ears: ears, earSize: earSize, whiskers: (style.Whiskers && (!hoof)) ? 2 + r.NextInt(2L) : 0L, finCount: swimmer ? 2 + r.NextInt(3L) : 0L, palette: palette, pattern: pattern, temperament: Temperament.Values[r.NextInt(Temperament.Values.Length)], active: chance(0.25) ? ActiveTime.Night : ActiveTime.Day, group: (mount || chance(0.4)) ? GroupStyle.Pack : GroupStyle.Solitary, groupMin: mount ? 2L : 1L, groupMax: mount ? 4L : 3L, favorite: _food(b, r), mount: (!mount) ? MountKind.None : swimmer ? MountKind.Water : MountKind.Land, habitats: (swimmer && (plan == BodyPlan.Serpent)) ? DartList<Habitat>.Unmodifiable(new Habitat[] { Habitat.Bay, Habitat.ShallowSea }) : (chance(0.35) ? DartList<Habitat>.Of(new Habitat[] { b, _neighbor(b) }) : DartList<Habitat>.Of(new Habitat[] { b })), horns: horns, mane: mane, wings: wings, foot: hoof ? FootStyle.Hoof : FootStyle.Paw, coat: coat);
        // Manda el cuerpo (`criaturas.md` §19.4): la grande con lomo se monta
        // aunque su papel sea otro.
        def = MountRule.Grant(def);
        return Copy(def, mythIdea: Describe(def, niche));
    }

    /// <summary>
    /// El descriptor que va debajo del nombre (§6): «de pradera, pelaje
    /// denso · se monta».
    /// </summary>
    public static string Describe(SpeciesDef s, Niche n)
    {
        string role = s.Rideable ? "se monta" : ((string)(n.Role switch
        {
            var c21_ when c21_ == NicheRole.Mount => "se monta",
            var c22_ when c22_ == NicheRole.Companion => "te acompaña",
            var c23_ when c23_ == NicheRole.Fauna => "fauna",
        }));
        string where = ((string)(n.Biome switch
        {
            var c24_ when c24_ == Habitat.Forest => "de bosque",
            var c25_ when c25_ == Habitat.Peaks => "de cumbres",
            var c26_ when c26_ == Habitat.ShallowSea => "de mar somero",
            var c27_ when c27_ == Habitat.Bay => "de bahía",
            var c28_ when c28_ == Habitat.Meadow => "de pradera",
            var c29_ when c29_ == Habitat.Dryland => "de meseta seca",
            var c30_ when c30_ == Habitat.Frost => "de tundra",
            var c31_ when c31_ == Habitat.Wetland => "de pantano",
            var c32_ when c32_ == Habitat.Rocky => "de roquedal",
        }));
        string trait = (s.Coat == CoatStyle.Wool) ? "pelaje denso" : s.Wings ? "alada, planea" : (s.Plan == BodyPlan.Serpent) ? "cuerpo de serpiente" : (s.Plan == BodyPlan.Manta) ? "nada con alas de aleta" : (s.FinCount > 0) ? "con aletas" : (s.EarSize > 1.5) ? "orejas grandes" : (s.Horns != HornStyle.None) ? "cornuda" : (s.LegLength > 0.95) ? "patas largas" : (s.NeckLength > 0.45) ? "cuello largo" : (s.Plan == BodyPlan.Biped) ? "anda en dos patas" : "pelo corto";
        return $"{where}, {trait} · {role}";
    }

    /// <summary>Una copia de [s] con lo que cambie (los legendarios, §6).</summary>
    public static SpeciesDef Copy(SpeciesDef s, long? number = default, string mythIdea = null, double? minSize = default, double? maxSize = default, CreaturePalette palette = null, Temperament temperament = null, ActiveTime active = null, GroupStyle group = null, DartList<Habitat> habitats = null, bool? wings = default, AirStyle airStyle = null, GlidePart glidePart = null)
    {
        var copy = new SpeciesDef(number: number ?? s.Number, name: s.Name, family: s.Family, plan: s.Plan, elements: s.Elements, mythIdea: mythIdea ?? s.MythIdea, minSize: minSize ?? s.MinSize, maxSize: maxSize ?? s.MaxSize, spineCount: s.SpineCount, spineProfile: s.SpineProfile, bodyLength: s.BodyLength, legLength: s.LegLength, legThickness: s.LegThickness, tailCount: s.TailCount, tailSegments: s.TailSegments, tailLength: s.TailLength, tailStiffness: s.TailStiffness, tailTip: s.TailTip, neckLength: s.NeckLength, snout: s.Snout, ears: s.Ears, earSize: s.EarSize, whiskers: s.Whiskers, finCount: s.FinCount, palette: palette ?? s.Palette, pattern: s.Pattern, temperament: temperament ?? s.Temperament, active: active ?? s.Active, group: group ?? s.Group, groupMin: s.GroupMin, groupMax: s.GroupMax, favorite: s.Favorite, mount: s.Mount, habitats: habitats ?? s.Habitats, horns: s.Horns, mane: s.Mane, wings: wings ?? s.Wings, airStyle: airStyle ?? s.AirStyle, glidePart: glidePart ?? s.GlidePart, foot: s.Foot, coat: s.Coat);
        return s.MountByBody ? copy.WithBodyMount(s.Mount) : copy;
    }

    /// <summary>Un bioma vecino donde también se la ve.</summary>
    public static Habitat _neighbor(Habitat h)
    {
        return ((Habitat)(h switch
        {
            var c33_ when c33_ == Habitat.Frost => Habitat.Peaks,
            var c34_ when c34_ == Habitat.Peaks => Habitat.Rocky,
            var c35_ when c35_ == Habitat.Rocky => Habitat.Dryland,
            var c36_ when c36_ == Habitat.Dryland => Habitat.Meadow,
            var c37_ when c37_ == Habitat.Meadow => Habitat.Forest,
            var c38_ when c38_ == Habitat.Forest => Habitat.Wetland,
            var c39_ when c39_ == Habitat.Wetland => Habitat.Meadow,
            var c40_ when c40_ == Habitat.Bay => Habitat.Wetland,
            var c41_ when c41_ == Habitat.ShallowSea => Habitat.Bay,
        }));
    }

    public static CreatureFamilyId _family(Habitat h)
    {
        return ((CreatureFamilyId)(h switch
        {
            var c42_ when c42_ == Habitat.Frost => CreatureFamilyId.Frost,
            var c43_ when c43_ == Habitat.Dryland => CreatureFamilyId.Sun,
            var c44_ when c44_ == Habitat.Forest => CreatureFamilyId.Jade,
            var c45_ when c45_ == Habitat.Meadow => CreatureFamilyId.Moss,
            var c46_ when c46_ == Habitat.Peaks => CreatureFamilyId.Andes,
            var c47_ when c47_ == Habitat.Wetland => CreatureFamilyId.River,
            var c48_ when c48_ == Habitat.Rocky => CreatureFamilyId.Bronze,
            var c49_ when (c49_ == Habitat.ShallowSea || c49_ == Habitat.Bay) => CreatureFamilyId.Reef,
        }));
    }

    public static DartList<CreatureElement> _elements(Habitat h, DartRandom r)
    {
        DartList<CreatureElement> pool = ((DartList<CreatureElement>)(h switch
        {
            var c50_ when c50_ == Habitat.Frost => DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Water, CreatureElement.Stone }),
            var c51_ when c51_ == Habitat.Dryland => DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Fire, CreatureElement.Earth }),
            var c52_ when c52_ == Habitat.Forest => DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Plant, CreatureElement.Light }),
            var c53_ when c53_ == Habitat.Meadow => DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Wind, CreatureElement.Plant }),
            var c54_ when c54_ == Habitat.Peaks => DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Wind, CreatureElement.Stone }),
            var c55_ when c55_ == Habitat.Wetland => DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Water, CreatureElement.Plant }),
            var c56_ when c56_ == Habitat.Rocky => DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Stone, CreatureElement.Earth }),
            var c57_ when (c57_ == Habitat.ShallowSea || c57_ == Habitat.Bay) => DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Water, CreatureElement.Light }),
        }));
        return (r.NextDouble() < 0.35) ? pool : DartList<CreatureElement>.Of(new CreatureElement[] { pool[r.NextInt(2L)] });
    }

    public static Food _food(Habitat h, DartRandom r)
    {
        return ((Food)(h switch
        {
            var c58_ when (c58_ == Habitat.ShallowSea || c58_ == Habitat.Bay) => Food.Kelp,
            var c59_ when c59_ == Habitat.Wetland => r.NextBool() ? Food.Fish : Food.Kelp,
            var c60_ when c60_ == Habitat.Forest => r.NextBool() ? Food.Mushrooms : Food.Berries,
            var c61_ when (c61_ == Habitat.Meadow || c61_ == Habitat.Dryland) => Food.Seeds,
            _ => r.NextBool() ? Food.Berries : Food.Fruit,
        }));
    }

    /// <summary>Tono (vueltas), saturación y valor del bioma.</summary>
    public static (double, double, double) _biomeHsv(Habitat h)
    {
        return (((double, double, double))(h switch
        {
            var c63_ when c63_ == Habitat.Frost => (0.58, 0.14, 0.88),
            var c64_ when c64_ == Habitat.Dryland => (0.08, 0.55, 0.78),
            var c65_ when c65_ == Habitat.Forest => (0.24, 0.45, 0.48),
            var c66_ when c66_ == Habitat.Meadow => (0.1, 0.5, 0.62),
            var c67_ when c67_ == Habitat.Peaks => (0.05, 0.32, 0.58),
            var c68_ when c68_ == Habitat.Wetland => (0.17, 0.45, 0.45),
            var c69_ when c69_ == Habitat.Rocky => (0.62, 0.22, 0.52),
            var c70_ when (c70_ == Habitat.ShallowSea || c70_ == Habitat.Bay) => (0.52, 0.55, 0.58),
        }));
    }

    public static CreaturePalette _palette(DartRandom r, Habitat h, PlanetFaunaStyle st)
    {
        // La paleta del planeta (§6): 2–3 tonos base armónicos; el bioma
        // solo tira un poco del tono y da la luz. Saturación de acuarela,
        // nunca neón (Ghibli/BotW).
        var (h0, s0, v0) = _biomeHsv(h);
        double j(double a)
        {
            return (r.NextDouble() * 2L - 1L) * a;
        }
        double planetHue = st.BaseHues[r.NextInt(st.BaseHues.Length)];
        double hue = D.Mod((_lerpHue(planetHue, h0, 0.3) + j(0.02)), 1.0);
        double sat = D.Clamp((double)(st.Saturation * (0.45 + s0) + j(0.05)), 0.12, 0.68);
        double val = D.Clamp((double)(v0 + j(0.08)), 0.3, 0.92);
        long @base = _hsv(hue, sat, val);
        long belly = _hsv(hue, sat * 0.4, System.Math.Min(1.0, val + 0.3));
        long marks = _hsv(D.Mod((hue + st.MarkHue * 0.3), 1.0), sat * 1.1, val * 0.45);
        return new CreaturePalette(@base: @base, belly: belly, marks: marks, eye: _hsv(D.Mod((hue + 0.5), 1.0), 0.6, 0.25));
    }

    /// <summary>Mezcla de tonos por el camino corto del círculo.</summary>
    public static double _lerpHue(double a, double b, double t)
    {
        double d = D.Mod((b - a), 1.0);
        if (d > 0.5)
        {
            d -= 1L;
        }
        return D.Mod((a + d * t), 1.0);
    }

    public static long _hsv(double h, double s, double v)
    {
        long i = D.Mod(D.Floor((h * 6L)), 6);
        double f = h * 6L - D.Floor((h * 6L));
        double p = v * (1L - s);
        double q = v * (1L - f * s);
        double t = v * (1L - (1L - f) * s);
        var (rr, gg, bb) = (((double, double, double))(i switch
        {
            0 => (v, t, p),
            1 => (q, v, p),
            2 => (p, v, t),
            3 => (p, q, v),
            4 => (t, p, v),
            _ => (v, p, q),
        }));
        long c(double x)
        {
            return D.Round((D.Clamp((double)x, 0.0, 1.0) * 255L));
        }
        return ((D.Shl(c(rr), 16)) | (D.Shl(c(gg), 8))) | c(bb);
    }
}
