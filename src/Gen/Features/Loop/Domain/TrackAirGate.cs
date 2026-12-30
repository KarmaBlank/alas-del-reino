// Traducido de features/loop/domain/track_air_gate.dart.
#nullable disable
namespace Worldloom.Features.Loop.Domain;


/// <summary>
/// El **arco de vuelo** de una pista del atlas (`coop_loop.md` §3.2): un
/// aro dorado parado sobre el sitio `track`. Cruzarlo volando, montado,
/// larga la carrera aérea de esa pista (como el rayo de un santuario).
/// </summary>
public static partial class TrackAirGate
{
    /// <summary>Radio del aro (u): grande, para pasarlo en el ave sin frenar.</summary>
    public const double Radius = 6.0;
    /// <summary>Alto del borde de abajo del aro sobre lo más alto del suelo (u).</summary>
    public const double Clearance = 8.0;
    /// <summary>Se dibuja y se puede cruzar a ≤ esto (u).</summary>
    public const double ShowRange = 1500.0;
    /// <summary>Lejos del aro para volver a armarse tras usarlo (u).</summary>
    public const double Rearm = 30.0;
    /// <summary>Cuánto se perdona al cruzarlo (u).</summary>
    public const double Slack = 1.0;
    public const double _golden = 0.6180339887;

    /// <summary>
    /// El rumbo de la carrera de la pista [id] (el mismo que usaba la
    /// salida de la pista, `worldgen.md` §14).
    /// </summary>
    public static Vector3 ForwardOf(long id, Vector3 up)
    {
        Vector3 @ref = (System.Math.Abs(up.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 0.0, 1.0);
        var a = up.Cross(@ref);
        a.Normalize();
        var b = up.Cross(a);
        b.Normalize();
        double angle = (D.Mod((id * _golden), 1.0)) * 2L * System.Math.PI;
        return (a * System.Math.Cos(angle)) + (b * System.Math.Sin(angle));
    }

    /// <summary>
    /// El aro de [site]: de pie (su eje es el rumbo de la carrera), con el
    /// borde de abajo [clearance] u sobre lo más alto del suelo o del agua
    /// bajo él ([surfaceRadius] da la superficie en una dirección).
    /// </summary>
    public static ShrineGate Of(Site site, System.Func<Vector3, double> surfaceRadius)
    {
        var up = site.Direction.Normalized();
        var forward = ForwardOf(site.Id, up);
        var side = up.Cross(forward);
        side.Normalize();
        double top = surfaceRadius(up);
        double r = top;
        // El suelo bajo el aro y un poco más allá: dos anillos de 8 muestras.
        foreach (double reach in DartList<double>.Unmodifiable(new double[] { Radius * 0.5, Radius + 2L }))
        {
            for (long k = 0; k < 8; k++)
            {
                double a = (k * System.Math.PI) / 4L;
                var p = up + (((forward * System.Math.Cos(a)) + (side * System.Math.Sin(a))) * (reach / System.Math.Max(r, (double)1L)));
                top = System.Math.Max(top, surfaceRadius(p.Normalized()));
            }
        }
        var center = up * (top + Clearance + Radius);
        return new ShrineGate(center, forward, Radius, ground: up * surfaceRadius(up));
    }

    /// <summary>La salida de la carrera aérea de ese aro: su centro, hacia su eje.</summary>
    public static (Vector3 At, Vector3 Forward) Start(ShrineGate gate)
    {
        return (At: gate.Center.Clone(), Forward: gate.Axis.Clone());
    }
}
