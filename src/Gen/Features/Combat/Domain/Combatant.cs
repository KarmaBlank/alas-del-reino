// Traducido de features/combat/domain/combatant.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>Bando de una criatura en la pelea.</summary>
public sealed partial class Side : DartEnum
{
    public static readonly Side Wild = new("wild", 0);
    public static readonly Side Party = new("party", 1);

    public static readonly DartList<Side> Values = DartList<Side>.Unmodifiable(new Side[] { Wild, Party });

    private Side(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Una criatura dentro de una pelea (`combate.md` §6): stats, Pulso,
/// quiebre y estados. Dart puro y serializable (viaja en la sala).
/// </summary>
public partial class Combatant
{
    // ── Pulso (Ecos: máx 5, empieza en 1) ──
    public const long PulseMax = 5;
    // ── Pulso (Ecos: máx 5, empieza en 1) ──
    public const long PulseStart = 1;
    public readonly string Id;
    public readonly global::Worldloom.Features.Combat.Domain.Side Side;
    public readonly long Species;
    public readonly long Seed;
    public readonly long Level;
    public readonly DartList<CreatureElement> Elements;
    public readonly long MaxHp;
    public readonly double Atk;
    public readonly double Def;
    public readonly double Spd;
    public readonly DartList<string> Techniques;
    public readonly string Owner;
    public readonly string Name;
    public readonly bool Aquatic;
    public double Hp;
    public long Pulse = PulseStart;
    // ── Defender ──
    public bool Defending = false;
    // ── Defender ──
    public bool GuardStreak = false;
    // ── Quiebre ──
    public double BreakGauge = 0.0;
    public long Breaks = 0;
    public bool Fissured = false;
    public bool BreakSkip = false;
    /// <summary>
    /// Turnos que le quedan de vulnerable (salvaje quebrada) o de ×1,25
    /// (compañera quebrada).
    /// </summary>
    public long Vulnerable = 0;
    /// <summary>Base del umbral de las salvajes (lo fija la batalla al empezar).</summary>
    public double BreakBase = 12.0;
    /// <summary>Estados: pilas o turnos.</summary>
    public readonly DartMap<Status, long> Statuses = new DartMap<Status, long>();
    /// <summary>Turnos sin poder enlodarse (tras Quebradiza) y Quebradiza.</summary>
    public long MudImmune = 0;
    public bool Brittle = false;
    /// <summary>Sumergida más allá del pecho (zona de agua, terrestre).</summary>
    public bool Sunk = false;
    /// <summary>En una zona de agua y terrestre: lenta.</summary>
    public bool SlowInWater = false;

    public Combatant(string id, global::Worldloom.Features.Combat.Domain.Side side, long species, long seed, long level, DartList<CreatureElement> elements, long maxHp, double atk, double def, double spd, DartList<string> techniques, string owner = "", string name = "", bool aquatic = false, double? hp = default)
    {
        this.Id = id;
        this.Side = side;
        this.Species = species;
        this.Seed = seed;
        this.Level = level;
        this.Elements = elements;
        this.MaxHp = maxHp;
        this.Atk = atk;
        this.Def = def;
        this.Spd = spd;
        this.Techniques = techniques;
        this.Owner = owner;
        this.Name = name;
        this.Aquatic = aquatic;
        this.Hp = hp ?? (double)maxHp;
    }

    /// <summary>Desde el genoma (§6.1). [owner]: jugador dueño (compañeras).</summary>
    public static Combatant FromGenome(string id, global::Worldloom.Features.Combat.Domain.Side side, CreatureGenome g, long level, string owner = "", string name = null)
    {
        var p = g.StatPotentials;
        // Sin potenciales (no es montura): de la semilla, igual de 0,9 a 1,1.
        double f(long i)
        {
            return (i < p.Length) ? 0.9 + 0.05 * (p[i] - 1) : 0.9 + 0.05 * (D.Mod(System.Math.Abs((D.Shr(g.Seed, (i * 3)))), 5));
        }
        double sizeK = 0.8 + 0.2 * System.Math.Min(3.0, g.Size);
        var el = g.Species.Elements;
        return new Combatant(id: id, side: side, species: g.Species.Number, seed: g.Seed, level: level, elements: el, maxHp: D.Round(((30 + 6 * level) * f(0L) * sizeK)), atk: (8 + 2 * level) * f(1L), def: (2L + 0.8 * level) * f(2L), spd: (6L + 0.5 * level) * f(3L), techniques: D.Build(new DartList<string>(), l1_ =>
        {
            foreach (var t in global::Worldloom.Features.Combat.Domain.Techniques.Loadout(el, level))
            {
                l1_.Add(t.Id);
            }
        }), owner: owner, name: name ?? g.Species.Name, aquatic: g.Species.Aquatic);
    }

    public static Combatant FromJson(DartMap<string, object> j)
    {
        double d(string k)
        {
            return (D.Num(j[k]));
        }
        long i(string k)
        {
            return D.ToInt((D.Num(j[k])));
        }
        var c = new Combatant(id: (string)j["id"], side: global::Worldloom.Features.Combat.Domain.Side.Values[i("sd")], species: i("n"), seed: i("s"), level: i("lv"), elements: D.Build(new DartList<CreatureElement>(), l2_ =>
        {
            foreach (var e in (D.AsList<object>(j["el"])))
            {
                l2_.Add(CreatureElement.Values[D.ToInt((D.Num(e)))]);
            }
        }), maxHp: i("mh"), atk: d("a"), def: d("d"), spd: d("v"), techniques: (D.AsList<object>(j["t"])).Cast<string>(), owner: ((string)j["o"]) ?? "", name: ((string)j["nm"]) ?? "", aquatic: D.Eq(j["aq"], true), hp: d("hp"));
        c.Pulse = i("p");
        c.Defending = D.Eq(j["df"], true);
        c.GuardStreak = D.Eq(j["gs"], true);
        c.BreakGauge = d("bg");
        c.Breaks = i("bk");
        c.Fissured = D.Eq(j["fi"], true);
        c.BreakSkip = D.Eq(j["bs"], true);
        c.Vulnerable = i("vu");
        c.BreakBase = d("bb");
        c.MudImmune = i("mi");
        c.Brittle = D.Eq(j["br"], true);
        c.Sunk = D.Eq(j["su"], true);
        c.SlowInWater = D.Eq(j["sw"], true);
        var st = (D.AsMap<object, object>(j["st"])) ?? new DartMap<object, object>();
        foreach (var e in st.Entries)
        {
            c.Statuses[Status.Values[DartInt.Parse((string)e.Key)]] = D.ToInt((D.Num(e.Value)));
        }
        return c;
    }

    public bool Tired
    {
        get => Hp <= 0L;
    }

    /// <summary>Umbral de quiebre (Ecos: crece 25 % por quiebre, tope ×2).</summary>
    public double BreakMax
    {
        get => (Side == global::Worldloom.Features.Combat.Domain.Side.Wild) ? BreakBase * D.Clamp((double)(1L + 0.25 * Breaks), 1.0, 2.0) : 100L * D.Clamp((double)(1L + 0.25 * Breaks), 1.0, 2.0);
    }

    /// <summary>Rapidez efectiva: −6 % por pila de Enlodado, −30 % lenta en agua.</summary>
    public double Speed
    {
        get
        {
            double s = Spd * (1L - 0.06 * (Statuses.Get(Status.Mud) ?? 0));
            if (SlowInWater)
            {
                s *= 0.7;
            }
            return s;
        }
    }

    /// <summary>% de defensa (Ecos: tope 60 %).</summary>
    public double DefensePercent
    {
        get => System.Math.Min(0.6, Def * 0.03);
    }

    public void GainPulse(long n = 1)
    {
        Pulse = System.Math.Min(PulseMax, Pulse + n);
    }

    public DartList<Technique> Loadout
    {
        get => D.Build(new DartList<Technique>(), l3_ =>
        {
            foreach (var id in Techniques)
            {
                if (global::Worldloom.Features.Combat.Domain.Techniques.ById(id) is { } t4_) l3_.Add(t4_);
            }
        });
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "id", Id },
            { "sd", Side.Index },
            { "n", Species },
            { "s", Seed },
            { "lv", Level },
            { "el", D.Build(new DartList<long>(), l5_ =>
            {
                foreach (var e in Elements)
                {
                    l5_.Add(e.Index);
                }
            }) },
            { "mh", MaxHp },
            { "a", Atk },
            { "d", Def },
            { "v", Spd },
            { "t", Techniques },
            { "o", Owner },
            { "nm", Name },
            { "aq", Aquatic },
            { "hp", Hp },
            { "p", Pulse },
            { "df", Defending },
            { "gs", GuardStreak },
            { "bg", BreakGauge },
            { "bk", Breaks },
            { "fi", Fissured },
            { "bs", BreakSkip },
            { "vu", Vulnerable },
            { "bb", BreakBase },
            { "st", D.Build(new DartMap<string, long>(), l6_ =>
            {
                foreach (var e in Statuses.Entries)
                {
                    l6_[$"{((Status)(object)e.Key).Index}"] = D.L(e.Value);
                }
            }) },
            { "mi", MudImmune },
            { "br", Brittle },
            { "su", Sunk },
            { "sw", SlowInWater },
        };
    }
}
