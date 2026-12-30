// Traducido de features/combat/domain/posture.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// La estamina del jugador (`combate.md` §4.1, cambio del 2026-12-07:
/// antes era postura, como Sekiro). La gastan atacar, esquivar y
/// bloquear; el parry la devuelve. Agotado (en 0) no ataca ni esquiva
/// hasta volver a [recoverAt]; un golpe bloqueado sin nada rompe la
/// guardia.
/// </summary>
public partial class PlayerStamina
{
    public const double Max = 100.0;
    public const double LightCost = 10.0;
    public const double ThrustCost = 12.0;
    public const double HeavyBase = 16.0;
    public const double HeavyPerCharge = 8.0;
    public const double DodgeCost = 20.0;
    public const double BlockCost = 14.0;
    public const double ParryRefund = 10.0;
    public const double RegenDelay = 0.7;
    public const double Regen = 35.0;
    /// <summary>
    /// Lo que se gasta por segundo (§4.1): cargar el fuerte, mantener el
    /// bloqueo y tensar el arco. Soltar la flecha cuesta [bowRelease].
    /// Correr a pie no gasta (dueño, 2026-12-09).
    /// </summary>
    public const double HeavyHold = 12.0;
    /// <summary>
    /// Lo que se gasta por segundo (§4.1): cargar el fuerte, mantener el
    /// bloqueo y tensar el arco. Soltar la flecha cuesta [bowRelease].
    /// Correr a pie no gasta (dueño, 2026-12-09).
    /// </summary>
    public const double BlockHold = 3.0;
    /// <summary>
    /// Lo que se gasta por segundo (§4.1): cargar el fuerte, mantener el
    /// bloqueo y tensar el arco. Soltar la flecha cuesta [bowRelease].
    /// Correr a pie no gasta (dueño, 2026-12-09).
    /// </summary>
    public const double BowHold = 5.0;
    /// <summary>
    /// Lo que se gasta por segundo (§4.1): cargar el fuerte, mantener el
    /// bloqueo y tensar el arco. Soltar la flecha cuesta [bowRelease].
    /// Correr a pie no gasta (dueño, 2026-12-09).
    /// </summary>
    public const double BowRelease = 3.0;
    /// <summary>Agotado: se camina al 70 % (§4.1).</summary>
    public const double ExhaustedWalk = 0.7;
    public const double RecoverAt = 30.0;
    public const double BrokenStagger = 1.0;
    public double Value = Max;
    /// <summary>Llegó a 0 y todavía no volvió a [recoverAt].</summary>
    public bool Exhausted = false;
    public double _quiet = RegenDelay;

    public double Fraction
    {
        get => D.Clamp((double)(Value / Max), 0.0, 1.0);
    }

    /// <summary>Puede atacar o esquivar (con lo que quede, §4.1).</summary>
    public bool CanAct
    {
        get => (!Exhausted) && Value > 0L;
    }

    /// <summary>Gasta [cost] (hasta 0; en 0 queda agotado).</summary>
    public void Spend(double cost)
    {
        if (cost <= 0L)
        {
            return;
        }
        Value = System.Math.Max(0.0, Value - cost);
        _quiet = 0.0;
        if (Value <= 0L)
        {
            Exhausted = true;
        }
    }

    /// <summary>
    /// Gasta [perSecond] durante [dt] (lo que se mantiene: tensar,
    /// cargar, correr, bloquear). Mientras, no se recupera.
    /// </summary>
    public void Drain(double perSecond, double dt)
    {
        if (perSecond <= 0L || dt <= 0L)
        {
            return;
        }
        Value = System.Math.Max(0.0, Value - perSecond * dt);
        _quiet = 0.0;
        if (Value <= 0L)
        {
            Exhausted = true;
        }
    }

    /// <summary>No se recupera en este paso (cargar un hechizo, §4.1).</summary>
    public void Hold()
    {
        _quiet = 0.0;
    }

    /// <summary>El costo del fuerte con [charge] (0–1).</summary>
    public static double HeavyCost(double charge)
    {
        return HeavyBase + HeavyPerCharge * D.Clamp((double)charge, 0.0, 1.0);
    }

    /// <summary>
    /// Un golpe bloqueado de [weight]. [relief]: 0,3 con la Pluma ligera.
    /// Devuelve true si rompió la guardia (no quedaba estamina).
    /// </summary>
    public bool Block(double weight, double relief = 0.0)
    {
        bool empty = Value <= 0L;
        Spend(BlockCost * weight * (1L - relief));
        return empty;
    }

    public void Parry()
    {
        Value = System.Math.Min(Max, Value + ParryRefund);
    }

    /// <summary>Avanza [dt]; [blocking]: mantener el bloqueo gasta [blockHold].</summary>
    public void Step(double dt, bool blocking = false)
    {
        if (blocking)
        {
            Drain(BlockHold, dt);
        }
        _quiet += dt;
        if (_quiet >= RegenDelay)
        {
            Value = System.Math.Min(Max, Value + Regen * dt);
        }
        if (Exhausted && Value >= RecoverAt)
        {
            Exhausted = false;
        }
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object> { { "v", Value }, { "q", _quiet }, { "x", Exhausted } };
    }

    public void ReadJson(DartMap<string, object> j)
    {
        Value = ((D.NumOrNull(j["v"])) is { } t1_ ? t1_ : default(double?)) ?? Max;
        _quiet = ((D.NumOrNull(j["q"])) is { } t2_ ? t2_ : default(double?)) ?? RegenDelay;
        Exhausted = D.Eq(j["x"], true);
    }
}

/// <summary>
/// La postura de una salvaje (su barra de quiebre, §4.1): los golpes la
/// llenan; llena, queda quebrada 2 s y su tope sube 25 % (máx. ×2).
/// </summary>
public partial class WildPosture
{
    public const double ParryPoise = 25.0;
    public const double DecayDelay = 1.5;
    public const double Decay = 6.0;
    public const double BrokenTime = 2.0;
    public readonly long Level;
    public double Value = 0.0;
    public long Breaks = 0;
    public double _quiet = 0.0;

    public WildPosture(long level)
    {
        this.Level = level;
    }

    public double Max
    {
        get => (30 + 4 * Level) * System.Math.Min(2.0, 1L + 0.25 * Breaks);
    }

    public double Fraction
    {
        get => D.Clamp((double)(Value / Max), 0.0, 1.0);
    }

    /// <summary>Suma [poise]. Devuelve true si la quebró (vuelve a 0 y el tope sube).</summary>
    public bool Add(double poise)
    {
        if (poise <= 0L)
        {
            return false;
        }
        Value += poise;
        _quiet = 0.0;
        if (Value >= Max)
        {
            Value = 0.0;
            Breaks++;
            return true;
        }
        return false;
    }

    public void Step(double dt)
    {
        _quiet += dt;
        if (_quiet >= DecayDelay)
        {
            Value = System.Math.Max(0.0, Value - Decay * dt);
        }
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object> { { "v", Value }, { "b", Breaks }, { "q", _quiet } };
    }

    public void ReadJson(DartMap<string, object> j)
    {
        Value = ((D.NumOrNull(j["v"])) is { } t3_ ? t3_ : default(double?)) ?? 0.0;
        Breaks = ((D.NumOrNull(j["b"])) is { } t4_ ? D.ToInt(t4_) : default(long?)) ?? 0;
        _quiet = ((D.NumOrNull(j["q"])) is { } t5_ ? t5_ : default(double?)) ?? 0.0;
    }
}
