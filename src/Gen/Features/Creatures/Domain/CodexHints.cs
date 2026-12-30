// Traducido de features/creatures/domain/codex_hints.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>De qué habla una pista (`codice_v2.md` §3).</summary>
public sealed partial class HintKind : DartEnum
{
    public static readonly HintKind Species = new("species", 0);
    public static readonly HintKind Task_ = new("task", 1);
    public static readonly HintKind Legend = new("legend", 2);

    public static readonly DartList<HintKind> Values = DartList<HintKind>.Unmodifiable(new HintKind[] { Species, Task_, Legend });

    private HintKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Una pista suave del Códice: una línea. No marca ningún lugar.</summary>
public partial class CodexHint
{
    public readonly HintKind Kind;
    public readonly string Text;

    public CodexHint(HintKind kind, string text)
    {
        this.Kind = kind;
        this.Text = text;
    }

    public override bool Equals(object other)
    {
        return (other is CodexHint) && (((CodexHint)other).Kind == Kind) && (((CodexHint)other).Text == Text);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(Kind, Text));
    }

    public static bool operator ==(CodexHint a, CodexHint b) => D.Eq(a, b);
    public static bool operator !=(CodexHint a, CodexHint b) => !D.Eq(a, b);
}

/// <summary>
/// Las pistas cercanas (`codice_v2.md` §3). Lógica pura y determinista:
/// sale de la posición, el mundo (hábitat y continente en un punto) y lo
/// hecho en el Códice.
/// </summary>
public static partial class CodexHints
{
    public const long Max = 3;
    /// <summary>Distancias a las que se busca una especie sin ver (u) y rumbos.</summary>
    public static readonly DartList<double> Rings = DartList<double>.Unmodifiable(new double[] { 400.0, 900.0, 1500.0 });
    public const long Bearings = 8;
    public static readonly DartList<string> _bearingNames = DartList<string>.Unmodifiable(new string[]
    {
        "al norte",
        "al noreste",
        "al este",
        "al sureste",
        "al sur",
        "al suroeste",
        "al oeste",
        "al noroeste",
    });
    /// <summary>
    /// Lo fácil primero (§3): con las tuyas, darle su favorita, montarla y
    /// pelear con ella; con las que viste, verla, darle de comer y
    /// vincularla.
    /// </summary>
    public static readonly DartList<CodexTask> _mineOrder = DartList<CodexTask>.Unmodifiable(new CodexTask[]
    {
        CodexTask.Favorite,
        CodexTask.Ride,
        CodexTask.Fight,
        CodexTask.Sight,
    });
    public static readonly DartList<CodexTask> _seenOrder = DartList<CodexTask>.Unmodifiable(new CodexTask[] { CodexTask.Sight, CodexTask.Favorite, CodexTask.Bond });

    /// <summary>
    /// Un punto a [distance] u de [me] por la superficie, hacia el rumbo
    /// [bearing] (0 norte, en octavos de vuelta, el norte es +Y).
    /// </summary>
    public static Vector3 Toward(Vector3 me, double distance, long bearing)
    {
        double r = me.Length;
        var up = me / r;
        var north = Vector3.Create(0.0, 1.0, 0.0) - (up * up.Y);
        if (north.Length2 < 1e-8)
        {
            north = Vector3.Create(0.0, 0.0, 1.0) - (up * up.Z);
        }
        north.Normalize();
        var east = north.Cross(up);
        east.Normalize();
        double b = (bearing * System.Math.PI) / 4L;
        double a = distance / r;
        var dir = (up * System.Math.Cos(a)) + (((north * System.Math.Cos(b)) + (east * System.Math.Sin(b))) * System.Math.Sin(a));
        return dir.Normalized() * r;
    }

    /// <summary>En palabras: «al este» (de [from] hacia [to]).</summary>
    public static string BearingName(Vector3 from, Vector3 to)
    {
        var up = from.Normalized();
        var north = Vector3.Create(0.0, 1.0, 0.0) - (up * up.Y);
        if (north.Length2 < 1e-8)
        {
            north = Vector3.Create(0.0, 0.0, 1.0) - (up * up.Z);
        }
        north.Normalize();
        var east = north.Cross(up);
        east.Normalize();
        var d = to - from;
        double ang = System.Math.Atan2(d.Dot(east), d.Dot(north));
        long i = D.Mod(((D.Mod(D.Round((ang / (System.Math.PI / 4L))), 8)) + 8), 8);
        return _bearingNames[i];
    }

    /// <summary>«~900 u» redondeado a la centena (a la decena si es poco).</summary>
    public static string DistanceLabel(double d)
    {
        return (d < 100L) ? $"~{D.Round((d / 10L)) * 10} u" : $"~{D.Round((d / 100L)) * 100} u";
    }

    /// <summary>
    /// La especie sin ver más cercana: el primer anillo y rumbo donde el
    /// hábitat y el continente dan alguna que no viste.
    /// </summary>
    public static CodexHint UnseenSpecies(Vector3 me, Codex codex, System.Func<Vector3, Habitat> habitatAt, System.Func<Vector3, CultureId> cultureAt)
    {
        foreach (double d in Rings)
        {
            for (long b = 0; b < Bearings; b++)
            {
                var p = Toward(me, d, b);
                var h = habitatAt(p);
                if (h is null)
                {
                    continue;
                }
                var c = cultureAt(p);
                bool night = true;
                bool any = false;
                foreach (var phase in DayPhase.Values)
                {
                    foreach (var it1_ in SpawnTable.Candidates(h, phase, c))
                    {
                        var s = it1_.Item1;
                        double w = it1_.Item2;
                        if (w <= 0L || (codex.LevelOf(s.Number) != CodexLevel.Unknown))
                        {
                            continue;
                        }
                        any = true;
                        if (phase != DayPhase.Night)
                        {
                            night = false;
                        }
                    }
                }
                if (!any)
                {
                    continue;
                }
                return new CodexHint(HintKind.Species, ($"Te falta ver una especie que vive en {Codex.HabitatLabel(h)}" + $"{(night ? " · sale de noche" : "")}"));
            }
        }
        return null;
    }

    /// <summary>
    /// Hasta [count] tareas pendientes: de [mine] (las del grupo) primero
    /// y luego de las vistas, la que viste más cerca de [me] primero.
    /// </summary>
    public static DartList<CodexHint> PendingTasks(Vector3 me, Codex codex, IEnumerable<long> mine, long count = 1)
    {
        DartList<CodexHint> @out = new DartList<CodexHint>();
        var used = new DartSet<long>();
        void add(SpeciesDef s, DartList<CodexTask> order)
        {
            if (@out.Length >= count || (!used.Add(s.Number)))
            {
                return;
            }
            var ts = CodexResearch.TasksOf(s);
            var e = codex.Entry(s.Number);
            foreach (var t in order)
            {
                if ((!ts.Contains(t)) || e.Done(t))
                {
                    continue;
                }
                @out.Add(new CodexHint(HintKind.Task_, $"{s.Name}: {DartString.ToLowerCase(CodexResearch.Label(s, t))}"));
                return;
            }
        }
        foreach (long n in mine)
        {
            var s = CreatureFamilyLib.SpeciesByNumber(n);
            if (s is not null)
            {
                add(s, _mineOrder);
            }
        }
        if (@out.Length >= count)
        {
            return @out;
        }
        DartList<(double, SpeciesDef)> seen = new DartList<(double, SpeciesDef)>();
        foreach (var s in CreatureFamilyLib.CodexSpecies)
        {
            if (codex.LevelOf(s.Number) == CodexLevel.Unknown)
            {
                continue;
            }
            if (codex.Studied(s.Number) || used.Contains(s.Number))
            {
                continue;
            }
            var at = codex.Entry(s.Number).FirstSeenAt;
            double d = ((at is null) || (at.Length != 3)) ? DartDouble.Infinity : Vector3.Create(at[0], at[1], at[2]).DistanceTo(me);
            seen.Add((d, s));
        }
        seen.Sort(((double, SpeciesDef) a, (double, SpeciesDef) b) =>
        {
            long c = D.Compare(a.Item1, b.Item1);
            return (c != 0) ? c : D.Compare(a.Item2.Number, b.Item2.Number);
        });
        foreach (var it2_ in seen)
        {
            var s = it2_.Item2;
            add(s, _seenOrder);
            if (@out.Length >= count)
            {
                break;
            }
        }
        return @out;
    }

    /// <summary>El lugar más cercano de [places] (null si no hay).</summary>
    public static CodexHint NearestPlace(Vector3 me, DartList<(Vector3 At, string Text)> places, HintKind kind)
    {
        (Vector3 At, string Text)? best = default;
        double bd = DartDouble.Infinity;
        foreach ((Vector3 At, string Text) p in places)
        {
            double d = p.At.DistanceTo(me);
            if (d < bd)
            {
                bd = d;
                best = p;
            }
        }
        if (best is null)
        {
            return null;
        }
        return new CodexHint(kind, $"{best.Value.Text} {BearingName(me, best.Value.At)} ({DistanceLabel(bd)})");
    }

    /// <summary>
    /// Las 3 pistas (§3): una especie sin ver, una tarea, y el legendario
    /// (con su hito); si falta alguna, se completa con otra tarea. Nunca
    /// dos iguales, y ningún lugar sin visitar.
    /// </summary>
    public static DartList<CodexHint> Pick(Vector3 me, Codex codex, IEnumerable<long> mine, System.Func<Vector3, Habitat> habitatAt, System.Func<Vector3, CultureId> cultureAt, DartList<(Vector3 At, string Text)> legends = null)
    {
        legends ??= new DartList<(Vector3 At, string Text)>();
        var species = UnseenSpecies(me: me, codex: codex, habitatAt: habitatAt, cultureAt: cultureAt);
        var tasks = PendingTasks(me: me, codex: codex, mine: mine, count: 3L);
        CodexHint legend = codex.HasReward(ResearchReward.LegendHint) ? (CodexHint)(NearestPlace(me, legends, HintKind.Legend)) : (CodexHint)(null);
        var order = D.Build(new DartList<CodexHint>(), l3_ =>
        {
            l3_.Add(species);
            if (tasks.IsNotEmpty)
            {
                l3_.Add(((CodexHint)(object)tasks.First));
            }
            l3_.Add(legend);
            l3_.AddAll(tasks.Skip(1L));
        });
        DartList<CodexHint> @out = new DartList<CodexHint>();
        foreach (var h in order)
        {
            if ((h is not null) && (!@out.Contains(h)))
            {
                @out.Add(h);
            }
            if (@out.Length == Max)
            {
                break;
            }
        }
        return @out;
    }
}
