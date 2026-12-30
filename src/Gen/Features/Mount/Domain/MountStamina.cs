// Traducido de features/mount/domain/mount_stamina.dart.
#nullable disable
namespace Worldloom.Features.Mount.Domain;


/// <summary>Lo que el equipo cambia de la estamina (1 = nada).</summary>
public partial class StaminaGear
{
    public static readonly StaminaGear None = new StaminaGear();
    /// <summary>× de la máxima.</summary>
    public readonly double Max;
    /// <summary>× de lo que gasta el boost.</summary>
    public readonly double Cost;
    /// <summary>× de la recarga.</summary>
    public readonly double Regen;

    public StaminaGear(double max = 1.0, double cost = 1.0, double regen = 1.0)
    {
        this.Max = max;
        this.Cost = cost;
        this.Regen = regen;
    }
}

public partial class MountStamina
{
    /// <summary>Máxima sin equipo ni comida.</summary>
    public const double Base = 100.0;
    /// <summary>Lo que gasta el boost por segundo.</summary>
    public const double DrainPerSec = 25.0;
    /// <summary>Lo que recarga por segundo sin boost.</summary>
    public const double RegenPerSec = 14.0;
    /// <summary>Segundos sin boost antes de recargar.</summary>
    public const double RegenDelay = 0.6;
    /// <summary>Al vaciarse, el boost vuelve recién con esto.</summary>
    public const double ResumeAt = 20.0;
    /// <summary>Un bocado recarga esto de golpe.</summary>
    public const double Bite = 30.0;
    /// <summary>Lo que baja por segundo si sobra al terminar la comida (fundido 1 s).</summary>
    public const double OverflowFadePerSec = 60.0;
    /// <summary>Tope del alargue del arco con comida (+50 %).</summary>
    public const double MaxArcScale = 1.5;
    public double Value = Base;
    /// <summary>La máxima de ahora (la pone [step]).</summary>
    public double Max = Base;
    /// <summary>Si está vacía y esperando llegar a [resumeAt].</summary>
    public bool Exhausted = false;
    public double _sinceBoost = RegenDelay;
    /// <summary>Si boosteó en el último paso.</summary>
    public bool Boosting = false;

    /// <summary>0..1 de la máxima de ahora.</summary>
    public double Fraction
    {
        get => (Max <= 0L) ? 0.0 : D.Clamp((double)(Value / Max), 0.0, 1.0);
    }

    /// <summary>La máxima en relación a la base (para alargar el arco).</summary>
    public double ArcScale
    {
        get => D.Clamp((double)(Max / Base), 1.0, MaxArcScale);
    }

    public bool CanBoost
    {
        get => (!Exhausted) && Value > 0L;
    }

    /// <summary>
    /// Un paso de [dt] s. [wantsBoost]: Shift montado y avanzando de verdad.
    /// [mealBonus]: fracción de la comida (0,25 = +25 %). Devuelve si el
    /// boost vale en este paso.
    /// </summary>
    public bool Step(double dt, bool wantsBoost, double mealBonus = 0.0, StaminaGear gear = null)
    {
        gear ??= StaminaGear.None;
        double meal = 1L + System.Math.Max(0.0, mealBonus);
        double newMax = Base * gear.Max * meal;
        Max = newMax;
        bool ok = wantsBoost && CanBoost;
        Boosting = ok;
        if (ok)
        {
            Value -= DrainPerSec * gear.Cost * dt;
            _sinceBoost = 0.0;
            if (Value <= 0L)
            {
                Value = 0.0;
                Exhausted = true;
            }
        }
        else
        {
            _sinceBoost += dt;
            if (Value > Max)
            {
                Value = System.Math.Max(Max, Value - OverflowFadePerSec * dt);
            }
            else if (_sinceBoost >= RegenDelay)
            {
                Value = System.Math.Min(Max, Value + RegenPerSec * gear.Regen * meal * dt);
            }
        }
        if (Exhausted && Value >= ResumeAt)
        {
            Exhausted = false;
        }
        return ok;
    }

    /// <summary>La montura comió algo: recarga [bite] de golpe.</summary>
    public void Eat(double amount = 30.0)
    {
        Value = System.Math.Min(Max, Value + amount);
        if (Exhausted && Value >= ResumeAt)
        {
            Exhausted = false;
        }
    }

    /// <summary>Llena (al montar otra montura o reaparecer).</summary>
    public void Fill()
    {
        Value = Max;
        Exhausted = false;
    }
}

/// <summary>
/// Lo que muestra el arco de la estamina (igualdad por valor: el HUD se
/// redibuja solo si cambia).
/// </summary>
public partial class MountStaminaHud
{
    /// <summary>0..1 de la máxima de ahora.</summary>
    public readonly double Fraction;
    /// <summary>Largo del arco respecto del de la base (1..1,5).</summary>
    public readonly double ArcScale;
    /// <summary>Con el efecto de comida (dorado).</summary>
    public readonly bool Buffed;
    /// <summary>Vacía y recargando hasta 20 (parpadea).</summary>
    public readonly bool Exhausted;

    public MountStaminaHud(double fraction, double arcScale, bool buffed, bool exhausted)
    {
        this.Fraction = fraction;
        this.ArcScale = arcScale;
        this.Buffed = buffed;
        this.Exhausted = exhausted;
    }

    public override bool Equals(object other)
    {
        return (other is MountStaminaHud) && (((MountStaminaHud)other).Fraction == Fraction) && (((MountStaminaHud)other).ArcScale == ArcScale) && (((MountStaminaHud)other).Buffed == Buffed) && (((MountStaminaHud)other).Exhausted == Exhausted);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(Fraction, ArcScale, Buffed, Exhausted));
    }

    public static bool operator ==(MountStaminaHud a, MountStaminaHud b) => D.Eq(a, b);
    public static bool operator !=(MountStaminaHud a, MountStaminaHud b) => !D.Eq(a, b);
}
