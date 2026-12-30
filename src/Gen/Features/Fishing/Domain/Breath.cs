// Traducido de features/fishing/domain/breath.dart.
#nullable disable
namespace Worldloom.Features.Fishing.Domain;


/// <summary>
/// Oxígeno bajo el agua (`pesca_y_cocina.md` §5.3): baja buceando, se
/// llena arriba y, vacío, duele poco a poco ([drownPerSec]).
/// </summary>
public partial class Breath
{
    public const double BaseSec = 30.0;
    public const double RefillSec = 3.0;
    /// <summary>Vida por segundo que se pierde sin oxígeno (de 100: 25 s).</summary>
    public const double DrownPerSec = 4.0;
    /// <summary>
    /// Barra (§5.3): fundido de entrada y salida (1/s) y cuánto sigue a la
    /// vista después de llenarse (s).
    /// </summary>
    public const double FadeRate = 6.0;
    /// <summary>
    /// Barra (§5.3): fundido de entrada y salida (1/s) y cuánto sigue a la
    /// vista después de llenarse (s).
    /// </summary>
    public const double LingerSec = 1.0;
    /// <summary>Visibilidad de la barra (0–1).</summary>
    public double Shown = 0.0;
    public double _fullFor = LingerSec;
    /// <summary>Segundos que quedan.</summary>
    public double Left = BaseSec;
    /// <summary>Máximo actual (con la sopa del pescador, el doble).</summary>
    public double Max = BaseSec;

    /// <summary>
    /// Daño de este paso de [dt]: [drownPerSec]·dt si está vacío bajo el
    /// agua (y no [free]), si no 0.
    /// </summary>
    public static double DrownDamage(double dt, bool underwater, bool empty, bool free = false)
    {
        return (underwater && empty && (!free)) ? DrownPerSec * dt : 0.0;
    }

    /// <summary>Sin aliento: hay que subir.</summary>
    public bool Empty
    {
        get => Left <= 0L;
    }

    /// <summary>0..1 para el arco de burbujas.</summary>
    public double Fraction
    {
        get => (Max <= 0L) ? 0.0 : D.Clamp((double)(Left / Max), 0.0, 1.0);
    }

    public bool Full
    {
        get => Left >= Max;
    }

    /// <summary>
    /// Avanza [dt]: bajo el agua gasta (salvo [free], montado); arriba se
    /// llena en [refillSec]. [multiplier] es el del plato (1 o 2).
    /// </summary>
    public void Step(double dt, bool underwater, bool free = false, double multiplier = 1.0)
    {
        double newMax = BaseSec * multiplier;
        if (newMax != Max)
        {
            // Comer la sopa bajo el agua también da el aliento extra.
            Left = (Left / Max) * newMax;
            Max = newMax;
        }
        if (underwater && (!free))
        {
            Left = D.Clamp((double)(Left - dt), 0.0, Max);
        }
        else
        {
            Left = D.Clamp((double)(Left + (Max / RefillSec) * dt), 0.0, Max);
        }
        _fullFor = Full ? _fullFor + dt : 0.0;
        double want = (_fullFor < LingerSec) ? 1.0 : 0.0;
        Shown += (want - Shown) * (1L - System.Math.Exp((-FadeRate) * dt));
    }
}
