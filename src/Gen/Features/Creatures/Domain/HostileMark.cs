// Traducido de features/creatures/domain/hostile_mark.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// La marca de las que te pueden atacar (`criaturas.md` §5.2.3): un
/// rombo chico y apagado sobre la cabeza de las salvajes territoriales
/// (de noche, también las nocturnas que cazan). Sale solo cerca o cuando
/// te notan, con fundido, y nunca más de [maxShown] a la vez. Dart puro.
/// </summary>
public static partial class HostileMark
{
    /// <summary>Cerca: se ve aunque no te haya notado (u).</summary>
    public const double Near = 12.0;
    /// <summary>Te notó (advierte o te caza): se ve hasta acá (u).</summary>
    public const double NoticedReach = 28.0;
    /// <summary>Tope de marcas a la vez (las más cercanas).</summary>
    public const long MaxShown = 6;
    /// <summary>Qué tan rápido aparece y se va (1/s).</summary>
    public const double FadeIn = 3.0;
    /// <summary>Qué tan rápido aparece y se va (1/s).</summary>
    public const double FadeOut = 1.5;
    /// <summary>Opacidad a pleno: sutil, no un cartel.</summary>
    public const double Opacity = 0.7;
    /// <summary>Ocre rojizo apagado (rgb 0..1).</summary>
    public static readonly (double, double, double) Color = (0.86, 0.38, 0.24);

    /// <summary>
    /// Si puede atacarte: salvaje territorial; las nocturnas, solo de
    /// noche ([night] 0..1).
    /// </summary>
    public static bool CanAttack(bool territorial, bool nocturnal, double night)
    {
        return territorial && ((!nocturnal) || night > 0.5);
    }

    /// <summary>Cuánto debería verse ahora (0 o 1).</summary>
    public static double Target(bool canAttack, double distance, bool noticed)
    {
        if (!canAttack)
        {
            return 0.0;
        }
        if (distance < Near)
        {
            return 1.0;
        }
        return (noticed && distance < NoticedReach) ? 1.0 : 0.0;
    }

    /// <summary>Un paso del fundido desde [was] hacia [want].</summary>
    public static double Step(double was, double want, double dt)
    {
        double k = 1L - System.Math.Exp((-((want > was) ? FadeIn : FadeOut)) * dt);
        return was + (want - was) * k;
    }

    /// <summary>
    /// Lado del rombo (u) para una criatura de tamaño [size]: chico aun
    /// sobre las grandes.
    /// </summary>
    public static double Side(double size)
    {
        return 0.07 + 0.03 * System.Math.Min(size, (double)3L);
    }

    /// <summary>Altura sobre la coronilla (u).</summary>
    public static double Lift(double size)
    {
        return 0.22 + 0.12 * System.Math.Min(size, (double)3L);
    }
}
