// Traducido de features/creatures/domain/planet_names.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// La fonotáctica de una cultura (`fauna_por_planeta.md` §6): qué
/// sílabas suenan en una región de un planeta. Sale de la semilla, así
/// cada planeta (y cada región) tiene su propio «idioma» de nombres.
/// Dart puro y determinista.
/// </summary>
public partial class Phonotactics
{
    // Todo lo que se puede elegir, legible en español.
    public static readonly DartList<string> _allOnsets = DartList<string>.Unmodifiable(new string[]
    {
        "b",
        "c",
        "d",
        "f",
        "g",
        "h",
        "j",
        "k",
        "l",
        "m",
        "n",
        "p",
        "r",
        "s",
        "t",
        "v",
        "z",
        "ch",
        "ll",
        "ñ",
        "y",
        "w",
        "x",
        "br",
        "dr",
        "gr",
        "kr",
        "tr",
        "pl",
        "gl",
        "fl",
        "th",
        "sh",
        "ts",
        "qu",
    });
    public static readonly DartList<string> _allVowels = DartList<string>.Unmodifiable(new string[]
    {
        "a",
        "e",
        "i",
        "o",
        "u",
        "ai",
        "au",
        "ei",
        "ia",
        "io",
        "ua",
        "ue",
        "oa",
    });
    public static readonly DartList<string> _allCodas = DartList<string>.Unmodifiable(new string[] { "n", "l", "r", "s", "m", "x", "k", "th" });
    public static readonly DartList<string> _allEndings = DartList<string>.Unmodifiable(new string[] { "", "", "", "a", "o", "i", "n", "r", "l", "s" });
    public readonly DartList<string> Onsets;
    public readonly DartList<string> Vowels;
    public readonly DartList<string> Codas;
    public readonly DartList<string> Endings;
    public readonly long MinSyllables;
    public readonly long MaxSyllables;
    public readonly double CodaChance;

    public struct CtorPrivate { }
    public Phonotactics(CtorPrivate _, DartList<string> onsets, DartList<string> vowels, DartList<string> codas, long minSyllables, long maxSyllables, double codaChance, DartList<string> endings)
    {
        this.Onsets = onsets;
        this.Vowels = vowels;
        this.Codas = codas;
        this.MinSyllables = minSyllables;
        this.MaxSyllables = maxSyllables;
        this.CodaChance = codaChance;
        this.Endings = endings;
    }

    /// <summary>La de la región [region] del planeta [planetSeed].</summary>
    public static Phonotactics Of(long planetSeed, long region)
    {
        var r = new DartRandom(PlanetNamesLib._mix(planetSeed, 0x5a11ab + region * 7919));
        DartList<string> pick(DartList<string> from, long n)
        {
            return (D.Also(D.Build(new DartList<string>(), l2_ =>
            {
                l2_.AddAll(from);
            }), o1_ => { o1_.Shuffle(r); })).Take(n).ToList();
        }
        var onsets = pick(_allOnsets, 7 + r.NextInt(6L));
        // Siempre alguna vocal simple, para que se pueda leer.
        var vowels = D.Build(new DartSet<string>(), l3_ =>
        {
            l3_.AddAll(pick(DartList<string>.Unmodifiable(new string[] { "a", "e", "i", "o", "u" }), 2 + r.NextInt(2L)));
            l3_.AddAll(pick(_allVowels, 1 + r.NextInt(3L)));
        }).ToList();
        var codas = pick(_allCodas, r.NextInt(4L));
        long min = 2;
        long max = 2 + r.NextInt(2L);
        return new Phonotactics(default(Phonotactics.CtorPrivate), onsets, vowels, codas, min, max, codas.IsEmpty ? 0.0 : 0.15 + 0.35 * r.NextDouble(), pick(_allEndings, 3L));
    }

    /// <summary>Un nombre nuevo con [r]. Nunca el de un animal real.</summary>
    public string Name(DartRandom r)
    {
        for (long tries = 0; tries < 300; tries++)
        {
            long n = MinSyllables + r.NextInt(MaxSyllables - MinSyllables + 1);
            var b = new DartStringBuffer();
            for (long i = 0; i < n; i++)
            {
                // A veces la primera sílaba empieza en vocal.
                // Tras una coda, solo un comienzo simple: se lee de corrido.
                bool afterCoda = b.IsNotEmpty && (!_isVowel(DartString.CodeUnitAt(D.S(b), b.Length - 1)));
                if (!((i == 0) && r.NextDouble() < 0.15))
                {
                    DartList<string> pool = afterCoda ? Onsets.Where((string o) => (DartString.Length(o) == 1) && (o != "ñ") && (o != "h")).ToList() : Onsets;
                    if (pool.IsNotEmpty)
                    {
                        b.Write(pool[r.NextInt(pool.Length)]);
                    }
                }
                b.Write(Vowels[r.NextInt(Vowels.Length)]);
                if (i < n - 1 && Codas.IsNotEmpty && r.NextDouble() < CodaChance)
                {
                    b.Write(Codas[r.NextInt(Codas.Length)]);
                }
            }
            b.Write(Endings[r.NextInt(Endings.Length)]);
            var s = _tidy(D.S(b));
            // Final legible: sin dos consonantes al cierre.
            if (DartString.Length(s) > 2 && (!_isVowel(DartString.CodeUnitAt(s, DartString.Length(s) - 1))) && (!_isVowel(DartString.CodeUnitAt(s, DartString.Length(s) - 2))))
            {
                s = DartString.Substring(s, 0L, DartString.Length(s) - 1);
            }
            // Ni «hh», «thh», «shh»: la h detrás de consonante no se lee.
            if (new DartRegExp("[^aeiouc]h").HasMatch(DartString.ReplaceAll(s, new DartRegExp("th|sh"), "T")))
            {
                continue;
            }
            if (DartString.Length(s) < 4 || DartString.Length(s) > 10)
            {
                continue;
            }
            if (!Pronounceable(s))
            {
                continue;
            }
            if (RealAnimals.Matches(s))
            {
                continue;
            }
            return $"{DartString.ToUpperCase(DartString.At(s, 0L))}{DartString.Substring(s, 1L)}";
        }
        return "Sinnombre";
    }

    /// <summary>
    /// El filtro de pronunciación (`fauna_por_planeta.md` §6): 2 o 3
    /// sílabas, nunca más de 2 consonantes seguidas ni 3 vocales, y a lo más
    /// un par de consonantes juntas (las sílabas cerradas no se siguen).
    /// </summary>
    public static bool Pronounceable(string name)
    {
        var s = DartString.ToLowerCase(name);
        if (new DartRegExp("[^aeiou]{3,}").HasMatch(s))
        {
            return false;
        }
        if (new DartRegExp("[aeiou]{3,}").HasMatch(s))
        {
            return false;
        }
        if (new DartRegExp("([aeiou])\\1").HasMatch(s))
        {
            return false;
        }
        long syllables = new DartRegExp("[aeiou]+").AllMatches(s).Length;
        if (syllables < 2 || syllables > 3)
        {
            return false;
        }
        if (new DartRegExp("[^aeiou]{2}").AllMatches(s).Length > 1)
        {
            return false;
        }
        // Diptongo y consonante doble juntos se traban («Theithdei»).
        if (new DartRegExp("[aeiou]{2}[^aeiou]{2}").HasMatch(s))
        {
            return false;
        }
        return true;
    }

    public static bool _isVowel(long c)
    {
        return DartString.CodeUnits("aeiou").Contains(c);
    }

    /// <summary>Quita las letras triples y las vocales cuádruples.</summary>
    public static string _tidy(string s)
    {
        return DartString.ReplaceAllMapped(DartString.ReplaceAllMapped(s, new DartRegExp("(.)\\1\\1+"), (DartMatch m) => $"{D.S(m[1L])}{D.S(m[1L])}"), new DartRegExp("[aeiou]{3,}"), (DartMatch m) => DartString.Substring(m[0L], 0L, 2L));
    }
}

/// <summary>
/// Nombres de animales reales: ninguna especie inventada se llama así
/// (`fauna_por_planeta.md` §6).
/// </summary>
public static partial class RealAnimals
{
    public static readonly DartSet<string> Words = DartSet<string>.Of(new string[] { "perro", "gato", "lobo", "oso", "zorro", "ciervo", "vaca", "toro", "buey", "cerdo", "oveja", "cabra", "gallina", "pato", "ganso", "caballo", "burro", "mula", "llama", "alpaca", "camello", "tigre", "leon", "puma", "jaguar", "pantera", "lince", "mono", "rata", "raton", "conejo", "liebre", "ardilla", "castor", "nutria", "foca", "morsa", "ballena", "delfin", "tiburon", "atun", "salmon", "trucha", "carpa", "raya", "manta", "pulpo", "calamar", "cangrejo", "rana", "sapo", "tortuga", "lagarto", "iguana", "serpiente", "boa", "cobra", "vibora", "piton", "aguila", "halcon", "buho", "loro", "cuervo", "paloma", "cisne", "garza", "grulla", "pavo", "faisan", "emu", "kiwi", "koala", "panda", "canguro", "tapir", "hiena", "chacal", "bisonte", "alce", "reno", "yak", "gacela", "cebra", "jirafa", "topo", "erizo", "abeja", "avispa", "hormiga", "mosca", "gamo", "corzo", "lama", "vicuna", "guanaco", "coati", "tejon", "marta", "visón", "vison", "gorila", "orca", "nandu", "ibis", "gnu", "okapi", "ocelote", "yegua", "potro", "wolf", "bear", "fox", "deer", "cow", "bull", "pig", "sheep", "goat", "hen", "duck", "horse", "lion", "tiger", "cat", "dog", "rat", "mouse", "lynx", "mole", "seal", "eel", "ray", "koi", "moose", "elk", "boar", "hare", "otter", "swan", "crow", "owl", "hawk", "eagle", "shark", "whale", "snake", "frog", "toad", "newt", "crab", "squid", "zebra" });

    /// <summary>[name] es (o contiene, si la palabra es larga) un animal real.</summary>
    public static bool Matches(string name)
    {
        var n = _plain(name);
        foreach (var w in Words)
        {
            if (n == w)
            {
                return true;
            }
            if (DartString.Length(w) >= 4 && DartString.Contains(n, w))
            {
                return true;
            }
        }
        return false;
    }

    public static string _plain(string s)
    {
        return DartString.ReplaceAll(DartString.ReplaceAll(DartString.ReplaceAll(DartString.ReplaceAll(DartString.ReplaceAll(DartString.ToLowerCase(s), new DartRegExp("[áà]"), "a"), new DartRegExp("[éè]"), "e"), new DartRegExp("[íì]"), "i"), new DartRegExp("[óò]"), "o"), new DartRegExp("[úù]"), "u");
    }
}
public static partial class PlanetNamesLib
{

    /// <summary>Mezcla dos enteros en una semilla (32 bits, igual en toda máquina).</summary>
    public static long _mix(long a, long b)
    {
        long h = (a * 0x27d4eb2d) ^ (b * 0x165667b1);
        h = (h ^ (D.Shr(h, 15))) & 0x7fffffff;
        h = (h * 0x2c1b3c6d) & 0x7fffffff;
        return h ^ (D.Shr(h, 12));
    }

    /// <summary>Para los otros generadores.</summary>
    public static long MixSeed(long a, long b)
    {
        return PlanetNamesLib._mix(a, b);
    }
}
