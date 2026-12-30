// Traducido de features/villages/domain/folk.dart.
#nullable disable
namespace Worldloom.Features.Villages.Domain;


/// <summary>Dónde le gusta vivir a una raza (`aldeas_y_liga.md` §14.2).</summary>
public sealed partial class FolkHome : DartEnum
{
    public static readonly FolkHome Plains = new("plains", 0);
    public static readonly FolkHome Mountains = new("mountains", 1);
    public static readonly FolkHome Forest = new("forest", 2);
    public static readonly FolkHome Coast = new("coast", 3);
    public static readonly FolkHome Peaks = new("peaks", 4);

    public static readonly DartList<FolkHome> Values = DartList<FolkHome>.Unmodifiable(new FolkHome[] { Plains, Mountains, Forest, Coast, Peaks });

    private FolkHome(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Viva y común, rara (pocos caseríos) o extinta (solo ruinas) (§14.1).</summary>
public sealed partial class FolkFate : DartEnum
{
    public static readonly FolkFate Living = new("living", 0);
    public static readonly FolkFate Rare = new("rare", 1);
    public static readonly FolkFate Extinct = new("extinct", 2);

    public static readonly DartList<FolkFate> Values = DartList<FolkFate>.Unmodifiable(new FolkFate[] { Living, Rare, Extinct });

    private FolkFate(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Una raza: todas originales. Cambia el cuerpo de su gente (escala y
/// tinte de la instancia), la escala de sus casas y lo que cuentan.
/// </summary>
public partial class Folk
{
    /// <summary>Índice en [FolkRoster.all].</summary>
    public readonly long Id;
    /// <summary>En plural: «Roqueños».</summary>
    public readonly string Name;
    public readonly FolkHome Home;
    public readonly FolkFate Fate;
    /// <summary>Escala del cuerpo: alto (0,78–1,3) y ancho (0,8–1,3).</summary>
    public readonly double Height;
    /// <summary>Escala del cuerpo: alto (0,78–1,3) y ancho (0,8–1,3).</summary>
    public readonly double Girth;
    /// <summary>Color de la piel (0xRRGGBB): tiñe la cabeza.</summary>
    public readonly long Skin;
    /// <summary>Qué eran o qué son: «herreros que tallan la roca».</summary>
    public readonly string Trait;
    /// <summary>Una costumbre: «cantan a la luna antes de dormir».</summary>
    public readonly string Custom;
    /// <summary>Sílabas para nombres de sus héroes y ciudades viejas.</summary>
    public readonly (DartList<string>, DartList<string>) Syllables;
    /// <summary>Escala de sus casas (Roqueños más bajas, Celestes más altas).</summary>
    public readonly double HouseScale;
    /// <summary>Una de las cinco de siempre (`mundo_vivo.md` §6.1).</summary>
    public readonly bool Base;

    public Folk(long id, string name, FolkHome home, FolkFate fate, double height, double girth, long skin, string trait, string custom, (DartList<string>, DartList<string>) syllables, double houseScale = 1.0, bool @base = false)
    {
        this.Id = id;
        this.Name = name;
        this.Home = home;
        this.Fate = fate;
        this.Height = height;
        this.Girth = girth;
        this.Skin = skin;
        this.Trait = trait;
        this.Custom = custom;
        this.Syllables = syllables;
        this.HouseScale = houseScale;
        this.Base = @base;
    }

    public bool Alive
    {
        get => Fate != FolkFate.Extinct;
    }

    /// <summary>«de los Roqueños».</summary>
    public string OfThem
    {
        get => $"de los {Name}";
    }

    /// <summary>Un nombre con sus sílabas («Odrenal»).</summary>
    public string NameWith(DartRandom rng, bool @long = false)
    {
        var (a, b) = Syllables;
        var s = new DartStringBuffer(a[rng.NextInt(a.Length)]);
        if (@long || rng.NextBool())
        {
            s.Write(a[rng.NextInt(a.Length)]);
        }
        s.Write(b[rng.NextInt(b.Length)]);
        var t = D.S(s);
        return DartString.ToUpperCase(DartString.At(t, 0L)) + DartString.Substring(t, 1L);
    }
}

/// <summary>Las razas de un mundo, por semilla (§14.1).</summary>
public partial class FolkRoster
{
    [System.ThreadStatic] static DartMap<long, FolkRoster> _cacheOwn; [System.ThreadStatic] static bool _cacheHas;
    public static DartMap<long, FolkRoster> _cache
    {
        get { if (!_cacheHas) { _cacheOwn = new DartMap<long, FolkRoster>(); _cacheHas = true; } return _cacheOwn; }
        set { _cacheOwn = value; _cacheHas = true; }
    }
    // ---------------------------------------------------------------------
    public static readonly DartList<(string, FolkHome, double, double, long, string, string, (DartList<string>, DartList<string>), double)> _baseFolk = DartList<(string, FolkHome, double, double, long, string, string, (DartList<string>, DartList<string>), double)>.Unmodifiable(new (string, FolkHome, double, double, long, string, string, (DartList<string>, DartList<string>), double)[]
    {
        ("Llaneros", FolkHome.Plains, 1.0, 1.0, 0xdcb08eL, "granjeros y jinetes de las praderas", "celebran la siega con una feria de tres días", (DartList<string>.Unmodifiable(new string[] { "al", "bren", "cor", "den", "mar", "tal" }), DartList<string>.Unmodifiable(new string[] { "ric", "wen", "dor", "ane" })), 1.0),
        ("Roqueños", FolkHome.Mountains, 0.82, 1.25, 0xb89478L, "herreros que tallan ciudades en la roca", "escuchan la montaña con la oreja en la piedra", (DartList<string>.Unmodifiable(new string[] { "dur", "kar", "gor", "bal", "dun", "thor" }), DartList<string>.Unmodifiable(new string[] { "ak", "grim", "dun", "or" })), 0.85),
        ("Silvanos", FolkHome.Forest, 1.15, 0.85, 0xc8b88eL, "cuidadores y sanadores de criaturas, con casas en los árboles", "plantan un árbol por cada niño que nace", (DartList<string>.Unmodifiable(new string[] { "ae", "lin", "syl", "thi", "el", "ny" }), DartList<string>.Unmodifiable(new string[] { "wen", "thil", "ra", "lis" })), 1.0),
        ("Mareños", FolkHome.Coast, 0.95, 1.1, 0x8fb7a8L, "pescadores y jinetes de las criaturas del mar", "cantan para llamar a las mantas al amanecer", (DartList<string>.Unmodifiable(new string[] { "ma", "cor", "nau", "pel", "sa", "ola" }), DartList<string>.Unmodifiable(new string[] { "ril", "mo", "ena", "ua" })), 1.0),
        ("Celestes", FolkHome.Peaks, 1.1, 0.9, 0xeadfd6L, "jinetes de aves que guardan los santuarios del cielo", "dejan una pluma en cada cumbre que visitan", (DartList<string>.Unmodifiable(new string[] { "ai", "ze", "cie", "lu", "vá", "pir" }), DartList<string>.Unmodifiable(new string[] { "ra", "lio", "nae", "el" })), 1.1),
    });
    public static readonly DartList<string> _starts = DartList<string>.Unmodifiable(new string[]
    {
        "mus",
        "tej",
        "orn",
        "vel",
        "qui",
        "za",
        "ilv",
        "bru",
        "nim",
        "to",
        "fen",
        "cal",
        "ub",
        "yel",
    });
    public static readonly DartList<string> _mids = DartList<string>.Unmodifiable(new string[] { "e", "a", "i", "o", "al", "ur", "en" });
    public static readonly DartList<string> _ends = DartList<string>.Unmodifiable(new string[]
    {
        "garros",
        "luces",
        "vanos",
        "ditas",
        "mires",
        "olos",
        "ninos",
        "dalos",
        "quenos",
        "barios",
        "rines",
    });
    public static readonly DartList<string> _nameEnds = DartList<string>.Unmodifiable(new string[] { "an", "el", "or", "ith", "un", "ar", "is", "ova" });
    public static readonly DartList<string> _oldEnds = DartList<string>.Unmodifiable(new string[] { "eldos", "arcos", "imos", "antes", "ores" });
    public static readonly DartList<string> _traits = DartList<string>.Unmodifiable(new string[]
    {
        "tejedores que hilan seda de luciérnaga",
        "pastores de caracoles gigantes",
        "cantores que hablan con el viento",
        "alfareros del barro que respira",
        "guardianes de los hongos que brillan",
        "nómadas que siguen a las nubes bajas",
        "carpinteros de raíces vivas",
        "astrónomos que leen las estrellas en el agua",
    });
    public static readonly DartList<string> _customs = DartList<string>.Unmodifiable(new string[]
    {
        "se saludan tocándose la frente",
        "nunca cortan una flor sin pedir permiso",
        "guardan silencio la primera hora del día",
        "pintan sus puertas con el color de su criatura",
        "cuentan los años por las lunas llenas",
        "regalan una piedra lisa a quien llega",
    });
    public static readonly DartList<string> _oldTraits = DartList<string>.Unmodifiable(new string[]
    {
        "constructores de torres que tocaban las nubes",
        "sabios que escribían en piedra todo lo que veían",
        "domadores de colosales",
        "músicos que hacían cantar a las montañas",
    });
    public static readonly DartList<long> _skins = DartList<long>.Unmodifiable(new long[]
    {
        0xc9a78aL,
        0x8fb39aL,
        0xb7a3c9L,
        0xd9c27aL,
        0x9fb6c9L,
        0x7d5d4aL,
        0xe3d2c3L,
    });
    public readonly DartList<Folk> All;

    public struct CtorPrivate { }
    public FolkRoster(CtorPrivate _, DartList<Folk> all)
    {
        this.All = all;
    }

    /// <summary>Siempre la misma lista para la misma semilla.</summary>
    public static FolkRoster Of(long seed)
    {
        var hit = _cache[seed];
        if (hit is not null)
        {
            return hit;
        }
        if (_cache.Length > 8)
        {
            _cache.Clear();
        }
        return _cache[seed] = _build(seed);
    }

    public IEnumerable<Folk> Living
    {
        get => All.Where((Folk f) => f.Fate == FolkFate.Living);
    }

    public IEnumerable<Folk> Rare
    {
        get => All.Where((Folk f) => f.Fate == FolkFate.Rare);
    }

    public IEnumerable<Folk> Extinct
    {
        get => All.Where((Folk f) => f.Fate == FolkFate.Extinct);
    }

    /// <summary>La raza común de [home] (puede estar extinta: entonces no hay nadie).</summary>
    public Folk CommonOf(FolkHome home)
    {
        return All.FirstWhere((Folk f) => f.Base && (f.Home == home));
    }

    /// <summary>Las raras que viven en [home] (o todas las raras si ninguna).</summary>
    public DartList<Folk> RareOf(FolkHome home)
    {
        var r = Rare.ToList();
        var here = D.Build(new DartList<Folk>(), l1_ =>
        {
            foreach (var f in r)
            {
                if (f.Home == home)
                {
                    l1_.Add(f);
                }
            }
        });
        return here.IsEmpty ? r : here;
    }

    public static FolkRoster _build(long seed)
    {
        var rng = new DartRandom(seed * 8053 + 29);
        DartList<Folk> @out = new DartList<Folk>();
        // Con 35 %, una de las cinco (nunca los Llaneros) ya no existe.
        long goneBase = (rng.NextDouble() < 0.35) ? 1 + rng.NextInt(4L) : -1L;
        for (long i = 0; i < _baseFolk.Length; i++)
        {
            (string, FolkHome, double, double, long, string, string, (DartList<string>, DartList<string>), double) b = _baseFolk[i];
            @out.Add(new Folk(id: i, name: b.Item1, home: b.Item2, fate: (i == goneBase) ? FolkFate.Extinct : FolkFate.Living, height: b.Item3, girth: b.Item4, skin: b.Item5, trait: b.Item6, custom: b.Item7, syllables: b.Item8, houseScale: b.Item9, @base: true));
        }
        var used = new DartSet<string>();
        string invent(DartList<string> ends)
        {
            for (; ; )
            {
                var s = new DartStringBuffer(_starts[rng.NextInt(_starts.Length)]);
                if (rng.NextBool())
                {
                    s.Write(_mids[rng.NextInt(_mids.Length)]);
                }
                s.Write(ends[rng.NextInt(ends.Length)]);
                var t = D.S(s);
                var n = DartString.ToUpperCase(DartString.At(t, 0L)) + DartString.Substring(t, 1L);
                if (used.Add(n))
                {
                    return n;
                }
            }
        }
        (DartList<string>, DartList<string>) syllables()
        {
            var a = D.Build(new DartList<string>(), l2_ =>
            {
                for (long k = 0; k < 5; k++)
                {
                    l2_.Add(_starts[rng.NextInt(_starts.Length)]);
                }
            });
            var b = D.Build(new DartList<string>(), l3_ =>
            {
                for (long k = 0; k < 3; k++)
                {
                    l3_.Add(_nameEnds[rng.NextInt(_nameEnds.Length)]);
                }
            });
            return (a, b);
        }
        // Razas nuevas y raras: 2 o 3.
        long rareCount = 2 + rng.NextInt(2L);
        var traits = D.Build(new DartList<string>(), l4_ =>
        {
            l4_.AddAll(_traits);
        });
        traits.Shuffle(rng);
        var customs = D.Build(new DartList<string>(), l5_ =>
        {
            l5_.AddAll(_customs);
        });
        customs.Shuffle(rng);
        for (long k = 0; k < rareCount; k++)
        {
            @out.Add(new Folk(id: @out.Length, name: invent(_ends), home: FolkHome.Values[rng.NextInt(FolkHome.Values.Length)], fate: FolkFate.Rare, height: 0.78 + rng.NextDouble() * 0.52, girth: 0.8 + rng.NextDouble() * 0.5, skin: _skins[rng.NextInt(_skins.Length)], trait: traits[D.Mod(k, traits.Length)], custom: customs[D.Mod(k, customs.Length)], syllables: syllables(), houseScale: 0.85 + rng.NextDouble() * 0.3));
        }
        // La raza antigua que existió y ya no está.
        @out.Add(new Folk(id: @out.Length, name: invent(_oldEnds), home: FolkHome.Values[rng.NextInt(FolkHome.Values.Length)], fate: FolkFate.Extinct, height: 1.0 + rng.NextDouble() * 0.3, girth: 0.85 + rng.NextDouble() * 0.3, skin: _skins[rng.NextInt(_skins.Length)], trait: _oldTraits[rng.NextInt(_oldTraits.Length)], custom: customs[D.Mod((rareCount + 1), customs.Length)], syllables: syllables(), houseScale: 1.2));
        return new FolkRoster(default(FolkRoster.CtorPrivate), @out);
    }

    public Folk this[long id]
    {
        get
        {
            return All[D.Clamp(id, 0L, All.Length - 1)];
        }
    }
}
