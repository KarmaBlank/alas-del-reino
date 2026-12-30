// Traducido de features/creatures/domain/planet_diary.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// El nombre del planeta (`codice_v2.md` §4): dos o tres sílabas
/// inventadas que salen de la semilla, siempre las mismas.
/// </summary>
public static partial class PlanetNames
{
    public static readonly DartList<string> _start = DartList<string>.Unmodifiable(new string[]
    {
        "Al",
        "Bre",
        "Ca",
        "Del",
        "E",
        "Fa",
        "Gal",
        "Il",
        "Lu",
        "Mi",
        "Nor",
        "O",
        "Pe",
        "Ri",
        "Sa",
        "Tue",
        "Va",
        "Ye",
    });
    public static readonly DartList<string> _middle = DartList<string>.Unmodifiable(new string[]
    {
        "bo",
        "ra",
        "le",
        "mi",
        "na",
        "ro",
        "si",
        "ta",
        "vi",
        "lo",
        "de",
        "ne",
    });
    public static readonly DartList<string> _end = DartList<string>.Unmodifiable(new string[]
    {
        "ra",
        "nia",
        "mar",
        "dor",
        "lis",
        "ven",
        "ria",
        "tal",
        "lun",
        "sa",
        "nel",
        "via",
    });

    public static string Of(long seed)
    {
        var r = new DartRandom(CreatureGenomeLib.MixSeed(seed, 0x9a3eL, 0x17L));
        var a = _start[r.NextInt(_start.Length)];
        string mid = (r.NextInt(3L) == 0) ? _middle[r.NextInt(_middle.Length)] : "";
        var b = _end[r.NextInt(_end.Length)];
        return $"{a}{mid}{b}";
    }
}

/// <summary>
/// Qué especies pueden vivir en este planeta (`codice_v2.md` §4): se
/// muestrea la esfera poco a poco ([step], fuera del cuadro) mirando qué
/// hábitats y continentes hay; con eso, `SpawnTable.candidates` dice las
/// especies, más sus etapas (cría y adulta) y las aves de esos hábitats.
/// </summary>
public partial class PlanetSurvey
{
    public readonly long Samples;
    public long _done = 0;
    public readonly DartSet<(Habitat, CultureId)> _pairs = new DartSet<(Habitat, CultureId)>();
    public DartSet<long> _possible;

    public PlanetSurvey(long samples = 1024)
    {
        this.Samples = samples;
    }

    public bool Finished
    {
        get => _done >= Samples;
    }

    public double Progress
    {
        get => (double)_done / Samples;
    }

    /// <summary>Mira [count] puntos más. Devuelve si terminó.</summary>
    public bool Step(long count, System.Func<Vector3, Habitat> habitatAt, System.Func<Vector3, CultureId> cultureAt)
    {
        long end = System.Math.Min(Samples, _done + count);
        for (; _done < end; _done++)
        {
            var p = Fibonacci(_done, Samples);
            var h = habitatAt(p);
            if (h is not null)
            {
                _pairs.Add((h, cultureAt(p)));
            }
        }
        if (Finished)
        {
            _possible ??= _species();
        }
        return Finished;
    }

    /// <summary>
    /// Los puntos repartidos parejo en la esfera unidad (espiral de
    /// Fibonacci).
    /// </summary>
    public static Vector3 Fibonacci(long i, long n)
    {
        double y = 1L - ((2L * (i + 0.5)) / n);
        double r = System.Math.Sqrt(System.Math.Max((double)0L, 1L - y * y));
        double a = i * System.Math.PI * (3L - System.Math.Sqrt(5L));
        return Vector3.Create(System.Math.Cos(a) * r, y, System.Math.Sin(a) * r);
    }

    /// <summary>Los números de las especies posibles (null hasta terminar).</summary>
    public DartSet<long> Possible
    {
        get => _possible;
    }

    public DartSet<long> _species()
    {
        var @out = new DartSet<long>();
        var habitats = D.Build(new DartSet<Habitat>(), l1_ =>
        {
            foreach (var it2_ in _pairs)
            {
                var h = it2_.Item1;
                l1_.Add(h);
            }
        });
        foreach (var it3_ in _pairs)
        {
            var h = it3_.Item1;
            var c = it3_.Item2;
            foreach (var phase in DayPhase.Values)
            {
                foreach (var it4_ in SpawnTable.Candidates(h, phase, c))
                {
                    var s = it4_.Item1;
                    double w = it4_.Item2;
                    if (w > 0L)
                    {
                        @out.Add(s.Number);
                    }
                }
            }
        }
        // Las aves no salen de la tabla: cuentan si hay su hábitat.
        foreach (var s in CreatureFamilyLib.CodexSpecies)
        {
            if (s.Implemented && (s.Plan == BodyPlan.Bird) && s.Habitats.Any(((a0) => habitats.Contains(a0))))
            {
                @out.Add(s.Number);
            }
        }
        // Sus etapas: la adulta de una cría y la cría de una adulta.
        bool grew = true;
        while (grew)
        {
            grew = false;
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                long? a = s.Adult;
                if (a is null)
                {
                    continue;
                }
                if (@out.Contains(s.Number) && @out.Add(a.Value))
                {
                    grew = true;
                }
                if (@out.Contains(a.Value) && @out.Add(s.Number))
                {
                    grew = true;
                }
            }
        }
        return @out;
    }
}
