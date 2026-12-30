// Traducido de features/creatures/domain/codex.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>Nivel de una entrada del Códice (§8.1). Nunca baja.</summary>
public sealed partial class CodexLevel : DartEnum
{
    public static readonly CodexLevel Unknown = new("unknown", 0);
    public static readonly CodexLevel Seen = new("seen", 1);
    public static readonly CodexLevel Known = new("known", 2);
    public static readonly CodexLevel Bonded = new("bonded", 3);

    public static readonly DartList<CodexLevel> Values = DartList<CodexLevel>.Unmodifiable(new CodexLevel[] { Unknown, Seen, Known, Bonded });

    private CodexLevel(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Lo que un jugador sabe de una especie.</summary>
public partial class CodexEntryProgress
{
    public CodexLevel Level;
    /// <summary>Dónde la vio por primera vez (x, y, z) y en qué día del mundo.</summary>
    public DartList<double> FirstSeenAt;
    public long FirstSeenDay;
    public bool FavoriteKnown;
    public bool RareSeen;
    public long BondedCount;
    /// <summary>
    /// Las tareas de investigación hechas, un bit por [CodexTask]
    /// (`codice_v2.md` §1).
    /// </summary>
    public long Tasks;

    public CodexEntryProgress(CodexLevel level = null, DartList<double> firstSeenAt = null, long firstSeenDay = 0, bool favoriteKnown = false, bool rareSeen = false, long bondedCount = 0, long tasks = 0)
    {
        level ??= CodexLevel.Unknown;
        this.Level = level;
        this.FirstSeenAt = firstSeenAt;
        this.FirstSeenDay = firstSeenDay;
        this.FavoriteKnown = favoriteKnown;
        this.RareSeen = rareSeen;
        this.BondedCount = bondedCount;
        this.Tasks = tasks;
    }

    public static CodexEntryProgress FromJson(DartMap<string, object> j)
    {
        return new CodexEntryProgress(level: CodexLevel.Values[((D.NumOrNull(j["l"])) is { } t1_ ? D.ToInt(t1_) : default(long?)) ?? 0], firstSeenAt: ((D.AsList<object>(j["at"])) is { } t2_ ? t2_.Map((object e) => (D.Num(e))).ToList() : default(DartList<double>)), firstSeenDay: ((D.NumOrNull(j["d"])) is { } t3_ ? D.ToInt(t3_) : default(long?)) ?? 0, favoriteKnown: D.Eq(j["f"], true), rareSeen: D.Eq(j["r"], true), bondedCount: ((D.NumOrNull(j["b"])) is { } t4_ ? D.ToInt(t4_) : default(long?)) ?? 0, tasks: ((D.NumOrNull(j["t"])) is { } t5_ ? D.ToInt(t5_) : default(long?)) ?? 0);
    }

    public bool Done(CodexTask t)
    {
        return (Tasks & (D.Shl(1L, t.Index))) != 0;
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l6_ =>
        {
            l6_["l"] = Level.Index;
            if (FirstSeenAt is not null)
            {
                l6_["at"] = FirstSeenAt;
            }
            l6_["d"] = FirstSeenDay;
            l6_["f"] = FavoriteKnown;
            l6_["r"] = RareSeen;
            l6_["b"] = BondedCount;
            if (Tasks != 0)
            {
                l6_["t"] = Tasks;
            }
        });
    }
}

/// <summary>El Códice de un jugador (`criaturas.md` §8). Se guarda en su PC.</summary>
public partial class Codex
{
    public const long Total = 151;
    public static readonly DartList<long> Milestones = DartList<long>.Unmodifiable(new long[] { 10L, 25L, 50L, 100L, 151L });
    /// <summary>Distancia para marcarla «vista» y para «conocida» (§8.1).</summary>
    public const double SeenRadius = 60.0;
    public const double KnownRadius = 8.0;
    public readonly DartMap<long, CodexEntryProgress> _entries = new DartMap<long, CodexEntryProgress>();
    /// <summary>Ya vio el aviso de cómo se doma (§17.10.1): sale una vez.</summary>
    public bool TameIntroSeen = false;
    /// <summary>Los hitos de investigación ya cobrados (sus puntos).</summary>
    public readonly DartSet<long> Claimed = new DartSet<long>();

    public Codex()
    {
    }

    public static Codex FromJson(DartMap<string, object> j)
    {
        var c = new Codex();
        c.TameIntroSeen = D.Eq(j["i"], true);
        foreach (var h in (D.AsList<object>(j["h"])) ?? new DartList<object>())
        {
            c.Claimed.Add(D.ToInt((D.Num(h))));
        }
        var m = (D.AsMap<object, object>(j["e"])) ?? new DartMap<object, object>();
        foreach (var e in m.Entries)
        {
            c._entries[DartInt.Parse((string)e.Key)] = CodexEntryProgress.FromJson((D.AsMap<object, object>(e.Value)).Cast<string, object>());
        }
        return c;
    }

    public CodexEntryProgress Entry(long number)
    {
        return _entries[number] ?? new CodexEntryProgress();
    }

    public CodexLevel LevelOf(long number)
    {
        return (_entries[number] is { } t7_ ? t7_.Level : default(CodexLevel)) ?? CodexLevel.Unknown;
    }

    public long CountAtLeast(CodexLevel level)
    {
        return _entries.Values.Where((CodexEntryProgress e) => e.Level.Index >= level.Index).Length;
    }

    public long BondedSpecies
    {
        get => CountAtLeast(CodexLevel.Bonded);
    }

    /// <summary>La vio (en su pantalla o cerca de un amigo, a &lt; 60 u, 1 s).</summary>
    public bool MarkSeen(long number, DartList<double> at = null, long day = 0, bool rare = false)
    {
        var e = _entries.PutIfAbsent(number, (() => new CodexEntryProgress()));
        if (rare)
        {
            e.RareSeen = true;
        }
        if (e.Level.Index >= CodexLevel.Seen.Index)
        {
            return false;
        }
        e.Level = CodexLevel.Seen;
        e.FirstSeenAt = at;
        e.FirstSeenDay = day;
        return true;
    }

    /// <summary>
    /// Se acercó a &lt; 8 u, la vio comer o peleó con ella. Conocerla ya dice
    /// su comida favorita (§17.10.4).
    /// </summary>
    public bool MarkKnown(long number, bool sawEating = false)
    {
        MarkSeen(number);
        var e = _entries[number];
        e.FavoriteKnown = true;
        if (e.Level.Index >= CodexLevel.Known.Index)
        {
            return false;
        }
        e.Level = CodexLevel.Known;
        return true;
    }

    /// <summary>La domó. Devuelve el hito alcanzado (10, 25, …) o null.</summary>
    public long? MarkBonded(long number)
    {
        MarkKnown(number);
        var e = _entries[number];
        e.BondedCount++;
        if (e.Level == CodexLevel.Bonded)
        {
            return null;
        }
        e.Level = CodexLevel.Bonded;
        long n = BondedSpecies;
        return Milestones.Contains(n) ? (long?)(n) : (long?)(null);
    }

    /// <summary>Puntos de investigación: una por tarea hecha.</summary>
    public long Points
    {
        get
        {
            long n = 0;
            foreach (var e in _entries.Entries)
            {
                var s = CreatureFamilyLib.SpeciesByNumber(D.L(e.Key));
                if (s is null)
                {
                    continue;
                }
                foreach (var t in CodexResearch.TasksOf(s))
                {
                    if (((CodexEntryProgress)(object)e.Value).Done(t))
                    {
                        n++;
                    }
                }
            }
            return n;
        }
    }

    /// <summary>Todas sus tareas hechas.</summary>
    public bool Studied(long number)
    {
        var s = CreatureFamilyLib.SpeciesByNumber(number);
        var e = _entries[number];
        if ((s is null) || (e is null))
        {
            return false;
        }
        var ts = CodexResearch.TasksOf(s);
        return ts.IsNotEmpty && ts.Every(e.Done);
    }

    public long StudiedCount
    {
        get => _entries.Keys.Where(Studied).Length;
    }

    /// <summary>
    /// Cumple la tarea [t] de la especie [number]. Null si no la tiene o ya
    /// estaba hecha. Vincularla también la marca vista.
    /// </summary>
    public (DartList<(long Points, ResearchReward Reward)> Milestones, SpeciesDef Species, bool Studied, CodexTask Task)? CompleteTask(long number, CodexTask t)
    {
        var s = CreatureFamilyLib.SpeciesByNumber(number);
        if ((s is null) || (!CodexResearch.TasksOf(s).Contains(t)))
        {
            return null;
        }
        var e = _entries.PutIfAbsent(number, (() => new CodexEntryProgress()));
        if (e.Done(t))
        {
            return null;
        }
        e.Tasks |= D.Shl(1L, t.Index);
        if (e.Level == CodexLevel.Unknown)
        {
            e.Level = CodexLevel.Seen;
        }
        return D.Let<(SpeciesDef, CodexTask, bool, DartList<(long Points, ResearchReward Reward)>), (DartList<(long Points, ResearchReward Reward)> Milestones, SpeciesDef Species, bool Studied, CodexTask Task)>((s, t, Studied(number), ClaimDue()), static r_ => (Milestones: r_.Item4, Species: r_.Item1, Studied: r_.Item3, Task: r_.Item2));
    }

    /// <summary>
    /// Partida de antes de las tareas: lo vinculado ya cumple «vincularla»
    /// (`codice_v2.md` §5). No cobra hitos ([claimDue] los cobra).
    /// </summary>
    public void Backfill()
    {
        foreach (var e in _entries.Entries)
        {
            var s = CreatureFamilyLib.SpeciesByNumber(D.L(e.Key));
            if ((s is null) || (((CodexEntryProgress)(object)e.Value).Level != CodexLevel.Bonded))
            {
                continue;
            }
            if (CodexResearch.TasksOf(s).Contains(CodexTask.Bond))
            {
                ((CodexEntryProgress)(object)e.Value).Tasks |= D.Shl(1L, CodexTask.Bond.Index);
            }
        }
    }

    /// <summary>
    /// Cobra los hitos que ya alcanzó y no cobró, en orden (también al
    /// cargar una partida de antes).
    /// </summary>
    public DartList<(long Points, ResearchReward Reward)> ClaimDue()
    {
        long p = Points;
        DartList<(long Points, ResearchReward Reward)> @out = new DartList<(long Points, ResearchReward Reward)>();
        foreach ((long Points, ResearchReward Reward) m in CodexResearch.Milestones)
        {
            if (p >= m.Points && Claimed.Add(m.Points))
            {
                @out.Add(m);
            }
        }
        return @out;
    }

    public bool HasReward(ResearchReward r)
    {
        return CodexResearch.Milestones.Any(((long Points, ResearchReward Reward) m) => (m.Reward == r) && Claimed.Contains(m.Points));
    }

    /// <summary>Qué se muestra de una entrada (§8.2): «???» si está reservada.</summary>
    public static string DisplayName(SpeciesDef s, CodexLevel level)
    {
        return ((!s.Implemented) || (level == CodexLevel.Unknown)) ? "???" : s.Name;
    }

    /// <summary>
    /// La pista de la ficha (`criaturas.md` §8.2.1): las montables dicen,
    /// aunque no las hayas visto, qué montura son y dónde viven; las de
    /// agua y las anfibias, además, con qué se doman. Así el Códice da un
    /// camino claro a la montura acuática. Las reservadas no dicen nada.
    /// </summary>
    public static DartList<string> Hints(SpeciesDef s)
    {
        if ((!s.Implemented) || (!s.Rideable))
        {
            return new DartList<string>();
        }
        var kind = $"Se monta: {s.Ways.Label}";
        var where = s.Habitats.Map(HabitatLabel).Join(", ");
        return D.Build(new DartList<string>(), l8_ =>
        {
            l8_.Add(DartString.IsEmpty(where) ? kind : $"{kind} · vive en {where}");
            if ((s.Mount == MountKind.Water) || (s.Mount == MountKind.Amphibious))
            {
                l8_.Add((s.Favorite == Food.Fish) ? "Se doma con peces (pesca con caña)" : "Le gusta lo que da el agua; acepta peces o bayas (más lento)");
            }
        });
    }

    /// <summary>
    /// Si se monta, en una línea con forma y texto (§19.4, §20.2):
    /// «✓ Se monta: tierra · planea» o «No se monta».
    /// </summary>
    public static string RideLabel(SpeciesDef s)
    {
        return s.Rideable ? $"✓ Se monta: {s.Ways.Label}" : "No se monta";
    }

    /// <summary>Qué pide para dejarse montar (`progreso_doma.md` §1), o null.</summary>
    public static string NeedsLabel(SpeciesDef s)
    {
        var c = MountClass.Of(s);
        if (c is null)
        {
            return null;
        }
        long reins = Reins.Needed(s);
        var needs = D.Build(new DartList<string>(), l9_ =>
        {
            if (reins > 0)
            {
                l9_.Add(Reins.NameOf(reins));
            }
            if (TameDiet.MealFor(s) is { } t10_) l9_.Add(t10_);
        });
        return needs.IsEmpty ? c.Label : $"{c.Label}: pide {needs.Join(" y ")}";
    }

    /// <summary>La comida, en palabras del jugador (§17.10.4).</summary>
    public static string FoodLabel(Food f)
    {
        return ((string)(f switch
        {
            var c11_ when c11_ == Food.Berries => "bayas",
            var c12_ when c12_ == Food.Fruit => "fruta",
            var c13_ when c13_ == Food.Fish => "peces",
            var c14_ when c14_ == Food.Seeds => "semillas",
            var c15_ when c15_ == Food.Kelp => "algas",
            var c16_ when c16_ == Food.Mushrooms => "hongos",
            var c17_ when c17_ == Food.Honey => "miel",
        }));
    }

    /// <summary>Dónde vive, en palabras del jugador (§16.2).</summary>
    public static string HabitatLabel(Habitat h)
    {
        return ((string)(h switch
        {
            var c18_ when c18_ == Habitat.Forest => "bosques",
            var c19_ when c19_ == Habitat.Peaks => "picos",
            var c20_ when c20_ == Habitat.ShallowSea => "mar poco hondo de la costa",
            var c21_ when c21_ == Habitat.Bay => "bahías",
            var c22_ when c22_ == Habitat.Meadow => "praderas",
            var c23_ when c23_ == Habitat.Dryland => "tierra seca",
            var c24_ when c24_ == Habitat.Frost => "tierras frías",
            var c25_ when c25_ == Habitat.Wetland => "pantanos y orillas",
            var c26_ when c26_ == Habitat.Rocky => "rocas y colinas",
        }));
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l27_ =>
        {
            l27_["v"] = 1L;
            if (TameIntroSeen)
            {
                l27_["i"] = true;
            }
            if (Claimed.IsNotEmpty)
            {
                l27_["h"] = (D.Also(Claimed.ToList(), o28_ => { o28_.Sort(); }));
            }
            l27_["e"] = D.Build(new DartMap<string, DartMap<string, object>>(), l29_ =>
            {
                foreach (var e in _entries.Entries)
                {
                    l29_[$"{D.L(e.Key)}"] = ((CodexEntryProgress)(object)e.Value).ToJson();
                }
            });
        });
    }
}
