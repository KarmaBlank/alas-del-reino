// Traducido de features/resources/domain/pickup_feedback.dart.
#nullable disable
namespace Worldloom.Features.Resources.Domain;


/// <summary>
/// Lo que se ve al recoger (`recursos.md` §5.9, `primera_persona.md`
/// §11): el objeto vuela en arco a la mano, se achica al llegar y ahí
/// late un destello; en 1.ª persona la mano hace el gesto de agarrar.
/// Fórmulas puras (Dart puro, sin reservar).
/// </summary>
public static partial class PickupFlight
{
    /// <summary>Lo que tarda el vuelo (s).</summary>
    public const double Duration = 0.38;
    /// <summary>Alto del arco sobre la recta (u, a la escala del viajero).</summary>
    public const double Arc = 0.12;

    /// <summary>
    /// Posición en [t] s del vuelo de [from] a [to] (que puede moverse:
    /// la mano), con [up] arriba. Sale suave y llega rápido (se «chupa»).
    /// </summary>
    public static void Position(double t, Vector3 from, Vector3 to, Vector3 up, Vector3 @out)
    {
        double k = D.Clamp((double)(t / Duration), 0.0, 1.0);
        double e = k * k * (3L - 2L * k) * 0.4 + k * k * 0.6;
        var o1_ = @out;
        o1_.SetFrom(from);
        o1_.Scale(1L - e);
        o1_.AddScaled(to, e);
        o1_.AddScaled(up, Arc * 4L * e * (1L - e));
    }

    /// <summary>Escala del objeto: crece un poco al despegar y se achica al llegar.</summary>
    public static double Scale(double t)
    {
        double k = D.Clamp((double)(t / Duration), 0.0, 1.0);
        double pop = 1L + 0.25 * System.Math.Sin(System.Math.Min(1.0, k / 0.3) * System.Math.PI);
        double shrink = (k < 0.6) ? 1.0 : 1L - _smooth((k - 0.6) / 0.4) * 0.85;
        return pop * shrink;
    }

    /// <summary>Terminó (en ese cuadro late el destello y suena el enganche).</summary>
    public static bool Done(double t)
    {
        return t >= Duration;
    }

    public static double _smooth(double u)
    {
        double x = D.Clamp((double)u, 0.0, 1.0);
        return x * x * (3L - 2L * x);
    }
}

/// <summary>
/// El gesto de agarrar en 1.ª persona: la mano se estira hacia lo que
/// tomas, cierra el puño y vuelve. [reach] 0..1 (cuánto se estira),
/// [close] 0..1 (puño cerrado).
/// </summary>
public static partial class GrabGesture
{
    public const double Duration = 0.6;
    /// <summary>Cuando se cierra la mano: el objeto llega ahí ([PickupFlight]).</summary>
    public const double CloseAt = 0.36;

    public static double Reach(double t)
    {
        if (t < 0L || t >= Duration)
        {
            return 0.0;
        }
        if (t < CloseAt)
        {
            return _smooth(t / CloseAt);
        }
        return 1L - _smooth((t - CloseAt) / (Duration - CloseAt));
    }

    public static double Close(double t)
    {
        if (t < 0L || t >= Duration)
        {
            return 0.0;
        }
        double up = _smooth((t - CloseAt * 0.7) / 0.08);
        double down = _smooth((t - Duration + 0.1) / 0.1);
        return up * (1L - down);
    }

    public static double _smooth(double u)
    {
        double x = D.Clamp((double)u, 0.0, 1.0);
        return x * x * (3L - 2L * x);
    }
}
