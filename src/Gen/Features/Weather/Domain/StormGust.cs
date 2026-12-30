// Traducido de features/weather/domain/storm_gust.dart.
#nullable disable
namespace Worldloom.Features.Weather.Domain;


/// <summary>
/// Ráfagas de tormenta en el vuelo (`clima.md` §10.9): un empujón que
/// sopla con el viento de las nubes, sube y baja a golpes y no pasa de
/// [maxSpeed]. Función pura del reloj del mundo: en coop todos sienten la
/// misma ráfaga al mismo tiempo (cada PC mueve lo suyo).
/// </summary>
public static partial class StormGust
{
    /// <summary>
    /// Tope de la ráfaga (u/s). El crucero del ave es 4,5 u/s: empuja y se
    /// nota, pero siempre se puede volar contra ella.
    /// </summary>
    public const double MaxSpeed = 1.3;
    /// <summary>Tope de lo que sube o baja (u/s): bandazos, no caídas.</summary>
    public const double MaxLift = 0.45;
    /// <summary>Desde esta tormenta (0..1) empiezan las ráfagas; plenas en [full].</summary>
    public const double From = 0.15;
    /// <summary>Desde esta tormenta (0..1) empiezan las ráfagas; plenas en [full].</summary>
    public const double Full = 0.85;
    /// <summary>
    /// Aleteos por segundo que cuesta volar en tormenta plena (el ave tiene
    /// 2–4): uno cada ~12 s de más.
    /// </summary>
    public const double Drain = 0.08;

    /// <summary>
    /// La ráfaga en el punto de arriba [up] (normalizado) al tiempo [t], con
    /// el viento de las nubes [wind] (u/s, mundo) y la tormenta [storm].
    /// </summary>
    public static Vector3 At(double t, Vector3 up, Vector3 wind, double storm)
    {
        double k = _smooth(From, Full, storm);
        if (k <= 0L)
        {
            return new Vector3(default(Vector3.CtorZero));
        }
        // Rumbo del viento en el plano del suelo (si sopla vertical, uno fijo).
        var along = wind - (up * wind.Dot(up));
        if (along.Length2 < 1e-8)
        {
            along = up.Cross(Vector3.Create(0.0, 0.0, 1.0));
            if (along.Length2 < 1e-8)
            {
                along = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
            }
        }
        along.Normalize();
        var side = up.Cross(along);
        side.Normalize();
        // Golpes: sumas de senos de períodos que no se repiten seguido; la
        // parte positiva da ráfagas con respiros entre medio.
        double burst = System.Math.Max(0.0, 0.55 * System.Math.Sin(t * 0.71 + 1.3) + 0.35 * System.Math.Sin(t * 1.93 + 0.4) + 0.25 * System.Math.Sin(t * 3.7 + 2.1));
        const double steady = 0.3;
        double push = System.Math.Min(1.0, steady + burst) * MaxSpeed * k;
        double sway = 0.3 * System.Math.Sin(t * 1.27 + 0.8) * MaxSpeed * k;
        double lift = D.Clamp((double)(0.7 * System.Math.Sin(t * 1.11 + 2.6) + 0.3 * System.Math.Sin(t * 2.9)), -1.0, 1.0) * MaxLift * k;
        var g = (along * push) + (side * sway) + (up * lift);
        var flat = g - (up * g.Dot(up));
        if (flat.Length > MaxSpeed)
        {
            return (flat.Normalized() * MaxSpeed) + (up * lift);
        }
        return g;
    }

    public static double _smooth(double e0, double e1, double x)
    {
        double t = D.Clamp((double)((x - e0) / (e1 - e0)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }
}
