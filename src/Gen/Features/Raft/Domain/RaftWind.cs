// Traducido de features/raft/domain/raft_wind.dart.
#nullable disable
namespace Worldloom.Features.Raft.Domain;


/// <summary>Cuánto empuja el viento una vela (`balsa_y_viento.md` §4). Dart puro.</summary>
public static partial class RaftWind
{
    /// <summary>En el agua siempre hay algo de brisa.</summary>
    public const double SeaBreeze = 0.2;
    /// <summary>Con viento de tormenta y de atrás (u/s).</summary>
    public const double TopSpeed = 7.0;
    /// <summary>A menos de este ángulo del viento de frente la vela no empuja.</summary>
    public const double DeadAngle = 0.6981317007977318;
    /// <summary>A menos de este ángulo del viento de frente la vela no empuja.</summary>
    public const double FullAngle = 1.3962634015954636;

    /// <summary>
    /// 0..1: lo que aprovecha la vela con [along] = proa · viento (1: el
    /// viento viene de atrás; −1: de frente).
    /// </summary>
    public static double Efficiency(double along)
    {
        double off = System.Math.Acos(D.Clamp((double)(-along), -1.0, 1.0));
        double t = D.Clamp((double)((off - DeadAngle) / (FullAngle - DeadAngle)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }

    /// <summary>La rapidez a la que llega una vela con viento [strength] (0..1).</summary>
    public static double Speed(double strength, double along)
    {
        return TopSpeed * D.Pow(D.Clamp((double)strength, 0.0, 1.0), 0.7) * Efficiency(along);
    }

    /// <summary>Lo que suman [n] velas: 1, 1,6, 2,1…</summary>
    public static double Sails(long n)
    {
        return (n <= 0) ? 0.0 : D.Pow(n, 0.68);
    }
}
