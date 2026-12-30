// Traducido de features/creatures/domain/trust.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>Lo que la criatura percibe de un jugador para la confianza (§6.1).</summary>
public partial class TrustContext
{
    public readonly double Distance;
    public readonly bool Crouched;
    /// <summary>A sus espaldas (fuera del cono de 220°): la asusta, no suma.</summary>
    public readonly bool Behind;
    /// <summary>Corre, vuela o salta cerca.</summary>
    public readonly bool Abrupt;
    /// <summary>Ventana de calma tras perder una pelea (fase 6): todo ×4.</summary>
    public readonly bool CalmWindow;
    /// <summary>Canto de la adarna o una melodía que calma, a &lt; 20 u.</summary>
    public readonly bool Song;
    public readonly bool Asleep;

    public TrustContext(double distance, bool crouched = false, bool behind = false, bool abrupt = false, bool calmWindow = false, bool song = false, bool asleep = false)
    {
        this.Distance = distance;
        this.Crouched = crouched;
        this.Behind = behind;
        this.Abrupt = abrupt;
        this.CalmWindow = calmWindow;
        this.Song = song;
        this.Asleep = asleep;
    }
}

/// <summary>
/// Cómo reacciona a un susto: nada, huye (tímida), advierte
/// (territorial) o se aparta un poco (curiosa, §17.10.3).
/// </summary>
public sealed partial class TrustReaction : DartEnum
{
    public static readonly TrustReaction None = new("none", 0);
    public static readonly TrustReaction Flee = new("flee", 1);
    public static readonly TrustReaction Warn = new("warn", 2);
    public static readonly TrustReaction BackOff = new("backOff", 3);

    public static readonly DartList<TrustReaction> Values = DartList<TrustReaction>.Unmodifiable(new TrustReaction[] { None, Flee, Warn, BackOff });

    private TrustReaction(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Confianza de **un jugador** con **una criatura** (§6.1).</summary>
public partial class TrustState
{
    public double Value;
    /// <summary>Piso que recuerda (30 si alguna vez llegó a 70).</summary>
    public double Memory;
    public double _foodCooldown = 0.0;
    public double _petCooldown = 0.0;
    public double _scareCooldown = 0.0;
    /// <summary>Lo que le queda de alterada tras tirarte (s): no te deja subir.</summary>
    public double Upset = 0.0;
    /// <summary>
    /// Segundos que aún te sigue tras darle de comer (`criaturas.md` §17.2).
    /// No se guarda: dura segundos.
    /// </summary>
    public double Follow = 0.0;

    public TrustState(double value = 0.0, double memory = 0.0)
    {
        this.Value = value;
        this.Memory = memory;
    }

    public static TrustState FromJson(DartMap<string, object> j)
    {
        return new TrustState(value: ((D.NumOrNull(j["v"])) is { } t1_ ? t1_ : default(double?)) ?? 0.0, memory: ((D.NumOrNull(j["m"])) is { } t2_ ? t2_ : default(double?)) ?? 0.0);
    }

    /// <summary>Ya se puede domar: 3 corazones (§17.1).</summary>
    public bool Ready
    {
        get => Value >= TrustRules.TameAt;
    }

    /// <summary>Se deja domar ahora: confía y no está alterada por tirarte.</summary>
    public bool Willing
    {
        get => Ready && Upset <= 0L;
    }

    /// <summary>Corazones llenos (0–5) y lo que lleva del siguiente (0–1).</summary>
    public long Hearts
    {
        get => global::Worldloom.Features.Creatures.Domain.Hearts.Of(Value);
    }

    public double HeartProgress
    {
        get => global::Worldloom.Features.Creatures.Domain.Hearts.Progress(Value);
    }

    /// <summary>Te sigue ahora (le diste de comer hace poco).</summary>
    public bool Following
    {
        get => Follow > 0L;
    }

    /// <summary>
    /// Se deja acariciar ahora: 1 ♥ o más y pasó [TrustRules.petCooldown]
    /// desde la última vez (§17.10.5).
    /// </summary>
    public bool CanPet
    {
        get => Hearts >= 1 && _petCooldown <= 0L;
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object> { { "v", Value }, { "m", Memory } };
    }
}

/// <summary>
/// Confianza y vínculo se ven como 5 corazones de 20 (`criaturas.md`
/// §17.1).
/// </summary>
public static partial class Hearts
{
    public const long Max = 5;
    public const double Each = 20.0;

    /// <summary>Corazones llenos de un valor 0–100.</summary>
    public static long Of(double value)
    {
        return D.Clamp(D.Floor((value / Each)), 0L, Max);
    }

    /// <summary>Lo que lleva del siguiente corazón (1 si están todos).</summary>
    public static double Progress(double value)
    {
        if (value >= Max * Each)
        {
            return 1.0;
        }
        return D.Clamp((double)((D.Mod(value, Each)) / Each), 0.0, 1.0);
    }
}

/// <summary>Reglas de la doma (`criaturas.md` §6.1 y §17), con sus números.</summary>
public static partial class TrustRules
{
    public const double ShowRadius = 12.0;
    public const double CalmRadius = 8.0;
    public const double ShyMinDistance = 3.0;
    public const double ScareRadius = 10.0;
    public const double ForgetRadius = 30.0;
    public const double SongRadius = 20.0;
    public const double HandRadius = 2.0;
    /// <summary>La favorita: un corazón (§17.2; antes 25).</summary>
    public const double FavoriteGain = 20.0;
    public const double OtherFoodGain = 5.0;
    public const double HalfGain = 10.0;
    public const double FoodCooldown = 10.0;
    /// <summary>Si llegó a 2 corazones, la próxima vez empieza en 1 (§17.1).</summary>
    public const double RememberAt = 40.0;
    public const double Remembered = 20.0;
    /// <summary>
    /// Un susto cuenta una vez cada tanto (s). Antes restaba en cada tick:
    /// correr medio segundo a su lado borraba tres corazones.
    /// </summary>
    public const double ScareCooldown = 4.0;
    /// <summary>
    /// Tras tirarte, lo que tarda en dejarte subir otra vez (s). Una comida
    /// la calma ya (`doma_ganada.md` §2).
    /// </summary>
    public const double UpsetTime = 12.0;
    /// <summary>Se doma desde aquí: 3 corazones (§17.1; antes 100).</summary>
    public const double TameAt = 60.0;
    /// <summary>Segundos que te sigue cada comida (§17.2).</summary>
    public const double FollowTime = 45.0;
    /// <summary>Te sigue a esta distancia más su tamaño (u).</summary>
    public const double FollowGap = 2.5;
    /// <summary>
    /// Mantén H: a esta distancia (u) del **borde de su cuerpo**, en 3D
    /// (§6.1.1). Antes eran 3 u al centro: la acuática grande, a media
    /// agua, nunca quedaba a tiro.
    /// </summary>
    public const double BondReach = 2.5;
    /// <summary>Darle comida: a esta distancia de su cuerpo (§6.1.1).</summary>
    public const double FeedReach = 8.0;
    /// <summary>
    /// Acariciar (§17.10.5): cuánto suma, cada cuánto y a qué distancia
    /// del borde de su cuerpo (u).
    /// </summary>
    public const double PetGain = 4.0;
    /// <summary>
    /// Acariciar (§17.10.5): cuánto suma, cada cuánto y a qué distancia
    /// del borde de su cuerpo (u).
    /// </summary>
    public const double PetCooldown = 8.0;
    /// <summary>
    /// Acariciar (§17.10.5): cuánto suma, cada cuánto y a qué distancia
    /// del borde de su cuerpo (u).
    /// </summary>
    public const double PetReach = 1.5;
    /// <summary>
    /// Nadando en la superficie, hasta esta rapidez (u/s) es acercarse con
    /// calma (como agachado en tierra); buceando, hasta [calmDive]
    /// (§6.1.1). Más rápido es caminar: no suma pero no asusta.
    /// </summary>
    public const double CalmSwim = 1.6;
    /// <summary>
    /// Nadando en la superficie, hasta esta rapidez (u/s) es acercarse con
    /// calma (como agachado en tierra); buceando, hasta [calmDive]
    /// (§6.1.1). Más rápido es caminar: no suma pero no asusta.
    /// </summary>
    public const double CalmDive = 1.8;

    /// <summary>
    /// Cómo se ve al que nada a [speed] u/s (§6.1.1): quieto, con calma
    /// (cuenta como agachado) o caminando. Nunca brusco.
    /// </summary>
    public static PlayerMotion SwimMotion(double speed, bool diving = false)
    {
        if (speed < 0.3)
        {
            return PlayerMotion.Still;
        }
        return (speed < (diving ? CalmDive : CalmSwim)) ? PlayerMotion.Crouched : PlayerMotion.Walking;
    }

    /// <summary>
    /// Lo que queda de [me] al borde del eslabón más cercano de la columna
    /// ([pos] x, y, z por eslabón; [radii]), en 3D (§6.1.1).
    /// </summary>
    public static double BodyGap(double[] pos, double[] radii, Vector3 me)
    {
        double gap = DartDouble.Infinity;
        for (long i = 0; i < radii.Length; i++)
        {
            double dx = pos[i * 3] - me.X;
            double dy = pos[i * 3 + 1] - me.Y;
            double dz = pos[i * 3 + 2] - me.Z;
            double g = System.Math.Sqrt(dx * dx + dy * dy + dz * dz) - radii[i];
            if (g < gap)
            {
                gap = g;
            }
        }
        return gap;
    }

    /// <summary>Cuánto suma por segundo acercarse con calma según el temperamento.</summary>
    public static double CalmRate(Temperament t, bool asleep = false)
    {
        return ((double)(t switch
        {
            var c3_ when c3_ == Temperament.Curious => 3.0,
            var c4_ when c4_ == Temperament.Shy => 1.5,
            var c5_ when c5_ == Temperament.Territorial => 2.0,
            var c6_ when c6_ == Temperament.Sleepy => asleep ? 4.0 : 2.0,
        }));
    }

    /// <summary>Un tick de confianza de [dt] segundos. Devuelve si se asusta.</summary>
    public static TrustReaction Tick(TrustState s, Temperament t, TrustContext c, double dt)
    {
        s._foodCooldown = D.Clamp((double)(s._foodCooldown - dt), 0.0, FoodCooldown);
        s._petCooldown = D.Clamp((double)(s._petCooldown - dt), 0.0, PetCooldown);
        s._scareCooldown = System.Math.Max(0.0, s._scareCooldown - dt);
        s.Upset = System.Math.Max(0.0, s.Upset - dt);
        s.Follow = (c.Distance > ForgetRadius) ? 0.0 : System.Math.Max(0.0, s.Follow - dt);
        double mult = c.CalmWindow ? 4.0 : 1.0;
        var reaction = TrustReaction.None;
        // La que te sigue o ya confía no se asusta de que corras (§6.1).
        bool scared = c.Abrupt && c.Distance < ScareRadius && (!c.CalmWindow) && (!s.Following) && (!s.Ready);
        if (scared && s._scareCooldown <= 0L)
        {
            s._scareCooldown = ScareCooldown;
            switch (t)
            {
                case var c7_ when c7_ == Temperament.Shy:
                    _add(s, -15.0);
                    s.Follow = 0.0;
                    reaction = TrustReaction.Flee;
                    break;
                case var c8_ when c8_ == Temperament.Curious:
                    _add(s, -5.0);
                    s.Follow = 0.0;
                    reaction = TrustReaction.BackOff;
                    break;
                case var c9_ when c9_ == Temperament.Territorial:
                    reaction = TrustReaction.Warn;
                    break;
                case var c10_ when c10_ == Temperament.Sleepy:
                    break;
                default: throw new DartStateError("switch");
            }
        }
        else if ((!scared) && c.Crouched && c.Distance < CalmRadius && (!c.Behind))
        {
            bool tooClose = (t == Temperament.Shy) && c.Distance < ShyMinDistance;
            if (!tooClose)
            {
                _add(s, CalmRate(t, asleep: c.Asleep) * mult * dt);
            }
        }
        if (c.Song && c.Distance < SongRadius)
        {
            _add(s, 1L * mult * dt);
        }
        if (c.Distance > ForgetRadius)
        {
            Away(s, dt);
        }
        return reaction;
    }

    /// <summary>
    /// Lejos se enfría lo que lleva del corazón a medias; los llenos no se
    /// pierden por alejarse (§17.1).
    /// </summary>
    public static void Away(TrustState s, double dt)
    {
        double keep = System.Math.Max(s.Memory, s.Hearts * Hearts.Each);
        s.Value = System.Math.Max(keep, s.Value - 0.5 * dt);
    }

    /// <summary>
    /// La que alguien se está ganando no se va por la hora ni por el cambio
    /// de grupo (§17.2): con un corazón o siguiéndote, mientras estés a
    /// menos de dos veces [forgetRadius]; o [claimed] por otro de la sala.
    /// </summary>
    public static bool Stays(TrustState s, double distance, bool claimed = false)
    {
        return claimed || (s.Hearts >= 1 || s.Following) && distance < 2L * ForgetRadius;
    }

    /// <summary>
    /// Le da o le lanza comida. Devuelve lo que sumó (0 si aún no tiene
    /// hambre de nuevo: la favorita vale una vez cada 10 s).
    /// </summary>
    public static double Feed(TrustState s, Food given, Food favorite, bool calmWindow = false, bool? loved = default, double? gives = default)
    {
        if (s._foodCooldown > 0L)
        {
            return 0.0;
        }
        // [loved]: la comida que pide (`TameDiet.taste`, §17.12); si no, la
        // del tipo favorito.
        double gain = (gives ?? ((loved ?? (given == favorite)) ? FavoriteGain : OtherFoodGain)) * (calmWindow ? 4L : 1L);
        _add(s, gain);
        s._foodCooldown = FoodCooldown;
        var o11_ = s;
        o11_.Follow = FollowTime;
        o11_.Upset = 0.0;
        return gain;
    }

    /// <summary>
    /// La acaricia (§17.10.5). Devuelve lo que sumó: 0 sin corazones o si
    /// aún no pasaron [petCooldown] s.
    /// </summary>
    public static double Pet(TrustState s)
    {
        if (!s.CanPet)
        {
            return 0.0;
        }
        _add(s, PetGain);
        s._petCooldown = PetCooldown;
        return PetGain;
    }

    public static void _add(TrustState s, double d)
    {
        s.Value = D.Clamp((double)(s.Value + d), s.Memory, 100.0);
        if (s.Value >= RememberAt && s.Memory < Remembered)
        {
            s.Memory = Remembered;
        }
    }
}

/// <summary>
/// Lo que se ve al subir un corazón (§17.10.2): el salto con brillo dura
/// [time] s desde que subió; al bajar no salta. La primera lectura no
/// salta (la que ya tenía corazones de antes).
/// </summary>
public partial class HeartPulse
{
    public const double Time = 0.6;
    public long _last = -1;
    /// <summary>Reloj (s) de cuando subió el último, o null si nunca.</summary>
    public double? At;
    /// <summary>Cuál subió (0–4), o -1.</summary>
    public long Which = -1;

    /// <summary>
    /// Mira los corazones de ahora ([now]: el reloj, en s); true si acaba de
    /// subir uno.
    /// </summary>
    public bool Update(long hearts, double now)
    {
        bool up = _last >= 0 && hearts > _last;
        if (up)
        {
            At = now;
            Which = hearts - 1;
        }
        _last = hearts;
        return up;
    }

    /// <summary>0–1 del salto en [now] (0 si no salta).</summary>
    public double T(double now)
    {
        double? a = At;
        if (a is null)
        {
            return 0.0;
        }
        double d = now - a.Value;
        return (d >= 0L && d < Time) ? d / Time : 0.0;
    }

    /// <summary>La escala del corazón que subió: 1 → 1,7 → 1.</summary>
    public double Scale(double now)
    {
        double x = T(now);
        return (x > 0L) ? 1L + 0.7 * System.Math.Sin(System.Math.PI * x) : 1.0;
    }
}
