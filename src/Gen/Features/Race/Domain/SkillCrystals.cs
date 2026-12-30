// Traducido de features/race/domain/skill_crystals.dart.
#nullable disable
namespace Worldloom.Features.Race.Domain;


/// <summary>
/// Los cristales de habilidad (`carreras_tierra_agua.md` §4). El nombre
/// del valor va al guardado: no renombrar.
/// </summary>
public sealed partial class SkillCrystal : DartEnum
{
    public static readonly SkillCrystal Chispa = new("chispa", 0, "Cristal de chispa", "Largas con una Ráfaga en la mano");
    public static readonly SkillCrystal Escudo = new("escudo", 1, "Cristal de escudo", "Largas con un Escudo de viento");
    public static readonly SkillCrystal Estela = new("estela", 2, "Cristal de estela", "Rebufo desde 1,5 × más lejos");
    public static readonly SkillCrystal Puerta = new("puerta", 3, "Cristal de puerta", "+25 % de impulso en cada puerta");
    public static readonly SkillCrystal Brisa = new("brisa", 4, "Cristal de brisa", "Viento a favor cada 3 puertas");
    public static readonly SkillCrystal Calma = new("calma", 5, "Cristal de calma", "Los poderes ajenos te frenan la mitad");

    public static readonly DartList<SkillCrystal> Values = DartList<SkillCrystal>.Unmodifiable(new SkillCrystal[] { Chispa, Escudo, Estela, Puerta, Brisa, Calma });
    public readonly string Label;
    public readonly string Effect;

    public SkillCrystal(string enumName, long enumIndex, string label, string effect) : base(enumName, enumIndex)
    {
        this.Label = label;
        this.Effect = effect;
    }

    public static SkillCrystal ByName(object name)
    {
        foreach (var c in Values)
        {
            if (D.Eq(c.EnumName, name))
            {
                return c;
            }
        }
        return null;
    }
}

/// <summary>
/// Lo que cambia en una carrera con un cristal puesto (§4). Sin cristal,
/// todo neutro.
/// </summary>
public partial class RaceEffects
{
    public static readonly RaceEffects None = new RaceEffects();
    /// <summary>Poder en la mano al largar.</summary>
    public readonly RacePower StartPower;
    /// <summary>Escudo de viento puesto al largar.</summary>
    public readonly bool StartShield;
    /// <summary>
    /// Por cuánto se multiplica el alcance del rebufo y el impulso de cada
    /// puerta.
    /// </summary>
    public readonly double DraftRange;
    /// <summary>
    /// Por cuánto se multiplica el alcance del rebufo y el impulso de cada
    /// puerta.
    /// </summary>
    public readonly double RingBoost;
    /// <summary>Cada cuántas puertas llega un Viento a favor (null: nunca).</summary>
    public readonly long? TailwindEvery;
    /// <summary>Por cuánto se multiplica el tiempo que te frena un poder ajeno.</summary>
    public readonly double HitTime;

    public RaceEffects(RacePower startPower = null, bool startShield = false, double draftRange = 1.0, double ringBoost = 1.0, long? tailwindEvery = default, double hitTime = 1.0)
    {
        this.StartPower = startPower;
        this.StartShield = startShield;
        this.DraftRange = draftRange;
        this.RingBoost = ringBoost;
        this.TailwindEvery = tailwindEvery;
        this.HitTime = hitTime;
    }

    public static RaceEffects Of(SkillCrystal c)
    {
        return ((RaceEffects)(c switch
        {
            null => None,
            var c1_ when c1_ == SkillCrystal.Chispa => new RaceEffects(startPower: RacePower.Gust),
            var c2_ when c2_ == SkillCrystal.Escudo => new RaceEffects(startShield: true),
            var c3_ when c3_ == SkillCrystal.Estela => new RaceEffects(draftRange: 1.5),
            var c4_ when c4_ == SkillCrystal.Puerta => new RaceEffects(ringBoost: 1.25),
            var c5_ when c5_ == SkillCrystal.Brisa => new RaceEffects(tailwindEvery: 3L),
            var c6_ when c6_ == SkillCrystal.Calma => new RaceEffects(hitTime: 0.5),
        }));
    }
}

/// <summary>
/// Lo que el jugador lleva de las carreras (§4, §8): cristales, cuáles
/// van en cada montura, pistas terminadas y mejores tiempos. Dart puro,
/// con JSON de ida y vuelta (`jugador_carreras.json`).
/// </summary>
public partial class RaceCrystals
{
    /// <summary>Repetidos de un mismo cristal, como mucho.</summary>
    public const long MaxEach = 9;
    /// <summary>Cada cuántas carreras terminadas llega uno al azar.</summary>
    public const long EveryFinishes = 3;
    /// <summary>Clave de montura del ave.</summary>
    public const string BirdKey = "ave";
    public readonly DartMap<SkillCrystal, long> Owned = new DartMap<SkillCrystal, long>();
    /// <summary>Montura ('ave' o el id de la compañera) → cristal puesto.</summary>
    public readonly DartMap<string, SkillCrystal> Equipped = new DartMap<string, SkillCrystal>();
    /// <summary>Pistas terminadas alguna vez ('semilla:pista').</summary>
    public readonly DartSet<string> FinishedTracks = new DartSet<string>();
    /// <summary>Mejor tiempo por pista ('semilla:pista').</summary>
    public readonly DartMap<string, double> Bests = new DartMap<string, double>();
    /// <summary>Pistas abiertas por un altar ('semilla:pista').</summary>
    public readonly DartSet<string> Opened = new DartSet<string>();
    /// <summary>Carreras terminadas en total (de cualquier tipo).</summary>
    public long Finishes = 0;

    public long Count(SkillCrystal c)
    {
        return Owned.Get(c) ?? 0;
    }

    /// <summary>El cristal de una pista: siempre el mismo, por su clave.</summary>
    public static SkillCrystal OfTrack(string trackKey)
    {
        return SkillCrystal.Values[D.Mod(_hash(trackKey), SkillCrystal.Values.Length)];
    }

    /// <summary>
    /// Terminaste una carrera en [time] s. [trackKey] es la pista ('semilla:
    /// id'), o null si no es de una pista (santuario, altar). Devuelve los
    /// cristales ganados.
    /// </summary>
    public DartList<SkillCrystal> Finish(double time, string trackKey = null)
    {
        DartList<SkillCrystal> won = new DartList<SkillCrystal>();
        if (trackKey is not null)
        {
            if (FinishedTracks.Add(trackKey))
            {
                won.Add(OfTrack(trackKey));
            }
            double? best = Bests.Get(trackKey);
            if ((best is null) || time < best.Value)
            {
                Bests[trackKey] = time;
            }
        }
        Finishes++;
        if ((D.Mod(Finishes, EveryFinishes)) == 0)
        {
            won.Add(SkillCrystal.Values[D.Mod(_hash($"carrera:{Finishes}"), SkillCrystal.Values.Length)]);
        }
        foreach (var c in won)
        {
            Owned[c] = D.Clamp((Count(c) + 1), 0L, MaxEach);
        }
        return won;
    }

    /// <summary>
    /// Pone [c] en la montura [mount], o lo saca si ya estaba. False si no
    /// lo tienes.
    /// </summary>
    public bool Toggle(string mount, SkillCrystal c)
    {
        if (Equipped[mount] == c)
        {
            Equipped.Remove(mount);
            return true;
        }
        if (Count(c) <= 0)
        {
            return false;
        }
        Equipped[mount] = c;
        return true;
    }

    public RaceEffects EffectsFor(string mount)
    {
        return RaceEffects.Of(Equipped[mount]);
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "v", 1L },
            { "tiene", D.Build(new DartMap<string, long>(), l7_ =>
            {
                foreach (var e in Owned.Entries)
                {
                    l7_[((SkillCrystal)(object)e.Key).EnumName] = D.L(e.Value);
                }
            }) },
            { "puestos", D.Build(new DartMap<string, string>(), l8_ =>
            {
                foreach (var e in Equipped.Entries)
                {
                    l8_[((string)(object)e.Key)] = ((SkillCrystal)(object)e.Value).EnumName;
                }
            }) },
            { "pistas", D.Also(FinishedTracks.ToList(), o9_ => { o9_.Sort(); }) },
            { "mejores", Bests },
            { "abiertas", D.Also(Opened.ToList(), o10_ => { o10_.Sort(); }) },
            { "terminadas", Finishes },
        };
    }

    public static RaceCrystals FromJson(object j)
    {
        var @out = new RaceCrystals();
        if (!(D.IsMap(j)))
        {
            return @out;
        }
        var has = D.AsMap<object, object>(j)["tiene"];
        if (D.IsMap(has))
        {
            foreach (var e in D.AsMap<object, object>(has).Entries)
            {
                var c = SkillCrystal.ByName(e.Key);
                var n = e.Value;
                if ((c is not null) && (D.IsNum(n)))
                {
                    @out.Owned[c] = D.Clamp(D.ToInt(D.Num(n)), 0L, MaxEach);
                }
            }
        }
        var eq = D.AsMap<object, object>(j)["puestos"];
        if (D.IsMap(eq))
        {
            foreach (var e in D.AsMap<object, object>(eq).Entries)
            {
                var c = SkillCrystal.ByName(e.Value);
                if ((c is not null) && (e.Key is string))
                {
                    @out.Equipped[(string)e.Key] = c;
                }
            }
        }
        foreach (var t in (D.AsList<object>(D.AsMap<object, object>(j)["pistas"])) ?? new DartList<object>())
        {
            if (t is string)
            {
                @out.FinishedTracks.Add(((string)t));
            }
        }
        var b = D.AsMap<object, object>(j)["mejores"];
        if (D.IsMap(b))
        {
            foreach (var e in D.AsMap<object, object>(b).Entries)
            {
                if ((e.Key is string) && (D.IsNum(e.Value)))
                {
                    @out.Bests[(string)e.Key] = (D.Num(e.Value));
                }
            }
        }
        foreach (var t in (D.AsList<object>(D.AsMap<object, object>(j)["abiertas"])) ?? new DartList<object>())
        {
            if (t is string)
            {
                @out.Opened.Add(((string)t));
            }
        }
        var f = D.AsMap<object, object>(j)["terminadas"];
        if (D.IsNum(f))
        {
            @out.Finishes = D.ToInt(D.Num(f));
        }
        return @out;
    }

    /// <summary>FNV-1a de 32 bits: igual en cualquier máquina.</summary>
    public static long _hash(string s)
    {
        long h = 0x811c9dc5L;
        foreach (long c in DartString.CodeUnits(s))
        {
            h ^= c;
            h = (h * 0x01000193) & 0xffffffffL;
        }
        return h;
    }
}
