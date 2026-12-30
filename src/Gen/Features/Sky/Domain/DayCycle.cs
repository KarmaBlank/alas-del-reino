// Traducido de features/sky/domain/day_cycle.dart.
#nullable disable
namespace Worldloom.Features.Sky.Domain;


/// <summary>
/// El ciclo de día y noche (`lighting.md` §2).
///
/// El sol gira alrededor del planeta con un reloj determinista: el mismo
/// tiempo del mundo da el mismo sol para todos los jugadores.
/// </summary>
public partial class DayCycle
{
    /// <summary>Segundos que dura un día completo.</summary>
    public readonly double DayLength;
    /// <summary>
    /// Hora (0–24) con la que empieza el mundo, en el meridiano de
    /// referencia (donde aparece el viajero).
    /// </summary>
    public readonly double StartHour;
    /// <summary>Inclinación del eje: el sol no pasa siempre por el ecuador.</summary>
    public readonly double AxialTilt;

    public DayCycle(double dayLength = 1440.0, double startHour = 7.4, double axialTilt = 0.35)
    {
        this.DayLength = dayLength;
        this.StartHour = startHour;
        this.AxialTilt = axialTilt;
    }

    /// <summary>
    /// Dirección (unitaria) hacia el sol al tiempo [seconds], vista desde el
    /// centro del planeta.
    /// </summary>
    public Vector3 SunDirection(double seconds)
    {
        double hours = StartHour + (seconds / DayLength) * 24L;
        // A las 12 el sol está sobre el meridiano de referencia (+X); a las 0,
        // del otro lado.
        double angle = ((hours - 12L) / 24L) * 2L * System.Math.PI;
        var d = Vector3.Create(System.Math.Cos(angle), 0.0, System.Math.Sin(angle));
        var o1_ = Quaternion.AxisAngle(Vector3.Create(0.0, 0.0, 1.0), AxialTilt).Rotated(d);
        o1_.Normalize();
        return o1_;
    }

    /// <summary>Hora del día (0–24) en el meridiano de referencia.</summary>
    public double HourAt(double seconds)
    {
        return D.Mod((StartHour + (seconds / DayLength) * 24L), 24L);
    }

    /// <summary>
    /// Hora local (0–24) para quien está parado con su "arriba" en [up]: las
    /// 12 cuando el sol pasa por su meridiano.
    /// </summary>
    public double LocalHour(Vector3 up, double seconds)
    {
        // Se deshace la inclinación del eje: el sol gira en el plano XZ.
        var u = Quaternion.AxisAngle(Vector3.Create(0.0, 0.0, 1.0), -AxialTilt).Rotated(up);
        double place = System.Math.Atan2(u.Z, u.X);
        double sun = ((StartHour + (seconds / DayLength) * 24L - 12L) / 24L) * 2L * System.Math.PI;
        return D.Mod((12L + ((sun - place) / (2L * System.Math.PI)) * 24L), 24L);
    }

    /// <summary>
    /// El tiempo del mundo más cercano a [seconds] en que en [up] son las
    /// [hour] (para el selector de hora: se mueve lo menos posible).
    /// </summary>
    public double SecondsForLocalHour(Vector3 up, double seconds, double hour)
    {
        double delta = D.Mod((hour - LocalHour(up, seconds)), 24L);
        if (delta > 12L)
        {
            delta -= 24L;
        }
        return seconds + (delta / 24L) * DayLength;
    }
}
