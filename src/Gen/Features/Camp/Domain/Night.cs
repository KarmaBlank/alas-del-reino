// Traducido de features/camp/domain/night.dart.
#nullable disable
namespace Worldloom.Features.Camp.Domain;


/// <summary>La noche y el dormir (`recursos.md` §9.1, §9.3). Dart puro.</summary>
public static partial class Night
{
    /// <summary>Es de noche con el sol a menos de −3° del horizonte local.</summary>
    public const double SunBelow = -0.05235987755982988;
    /// <summary>Hora a la que se despierta.</summary>
    public const double WakeHour = 6.0;

    /// <summary>Altura del sol (rad) para quien tiene "arriba" en [up].</summary>
    public static double SunElevation(DayCycle cycle, Vector3 up, double seconds)
    {
        var s = cycle.SunDirection(seconds);
        return System.Math.Asin(D.Clamp((double)s.Dot(up.Normalized()), -1.0, 1.0));
    }

    public static bool IsNight(DayCycle cycle, Vector3 up, double seconds)
    {
        return SunElevation(cycle, up, seconds) < SunBelow;
    }

    /// <summary>
    /// 0 de día, 1 de noche, con una transición de ±8° de sol (unos 20 s
    /// reales al atardecer y al amanecer).
    /// </summary>
    public static double Factor(DayCycle cycle, Vector3 up, double seconds)
    {
        double e = SunElevation(cycle, up, seconds);
        double k = D.Clamp((double)((SunBelow + ((4L * System.Math.PI) / 180L) - e) / ((8L * System.Math.PI) / 180L)), 0.0, 1.0);
        return k * k * (3L - 2L * k);
    }

    /// <summary>
    /// El tiempo del mundo al despertar: las próximas 6:00 locales en [up]
    /// (siempre hacia adelante).
    /// </summary>
    public static double WakeTime(DayCycle cycle, Vector3 up, double seconds)
    {
        double hour = cycle.LocalHour(up, seconds);
        double delta = D.Mod((WakeHour - hour), 24L);
        if (delta < 0L)
        {
            delta += 24L;
        }
        return seconds + (delta / 24L) * cycle.DayLength;
    }
}

/// <summary>
/// Quién está acostado en la sala (§9.3): la noche pasa cuando **todos**
/// lo están.
/// </summary>
public partial class SleepVote
{
    public readonly DartSet<string> InBed = new DartSet<string>();

    public void Set(string player, bool lying)
    {
        if (lying)
        {
            InBed.Add(player);
        }
        else
        {
            InBed.Remove(player);
        }
    }

    public void Forget(string player)
    {
        InBed.Remove(player);
    }

    /// <summary>Todos los de [room] (incluido uno mismo) están acostados.</summary>
    public bool Everyone(IEnumerable<string> room)
    {
        bool any = false;
        foreach (var p in room)
        {
            any = true;
            if (!InBed.Contains(p))
            {
                return false;
            }
        }
        return any;
    }

    public long Count(IEnumerable<string> room)
    {
        return room.Where(((a0) => InBed.Contains(a0))).Length;
    }
}
