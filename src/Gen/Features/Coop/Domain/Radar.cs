// Traducido de features/coop/domain/radar.dart.
#nullable disable
namespace Worldloom.Features.Coop.Domain;


public static partial class Radar
{
    /// <summary>Unidades del mundo que caben del centro al borde.</summary>
    public const double Range = 600.0;
    /// <summary>Diferencia de altura que ya marca ▲ / ▼.</summary>
    public const double HeightStep = 15.0;
    /// <summary>1 u ≈ 8,5 m (el viajero mide 0,2 u ≈ 1,7 m).</summary>
    public const double MetersPerUnit = 8.5;

    /// <summary>
    /// Coloca a [others] alrededor de [me] (planeta centrado en el origen),
    /// con [heading] hacia arriba del radar.
    /// </summary>
    public static DartList<(double Distance, bool Edge, long Height, long Id, string Name, double X, double Y)> Blips(Vector3 me, Vector3 heading, DartList<(Vector3 At, long Id, string Name)> others)
    {
        double r = me.Length;
        if (r < 1e-6)
        {
            return new DartList<(double Distance, bool Edge, long Height, long Id, string Name, double X, double Y)>();
        }
        var up = me / r;
        var forward = heading - (up * heading.Dot(up));
        if (forward.Length2 < 1e-9)
        {
            // Mirando justo arriba o abajo: cualquier dirección tangente.
            forward = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
            if (forward.Length2 < 1e-9)
            {
                forward = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
            }
        }
        forward.Normalize();
        // Igual que la cámara (`FollowCamera.project`): derecha = arriba × adelante.
        var right = up.Cross(forward);
        DartList<(double Distance, bool Edge, long Height, long Id, string Name, double X, double Y)> @out = new DartList<(double Distance, bool Edge, long Height, long Id, string Name, double X, double Y)>();
        foreach ((Vector3 At, long Id, string Name) o in others)
        {
            var q = o.At;
            double ql = q.Length;
            if (ql < 1e-6)
            {
                continue;
            }
            double angle = System.Math.Acos(D.Clamp((double)(up.Dot(q / ql)), -1.0, 1.0));
            double distance = angle * r;
            var d = q - me;
            var t = d - (up * d.Dot(up));
            double x = 0.0;
            double y = 0.0;
            if (t.Length2 > 1e-12)
            {
                t = t.Normalized();
                double scale = System.Math.Min(distance / Range, 1.0);
                x = t.Dot(right) * scale;
                y = t.Dot(forward) * scale;
            }
            double dh = ql - r;
            @out.Add((Distance: distance, Edge: distance > Range, Height: (dh > HeightStep) ? 1L : ((dh < (-HeightStep)) ? -1L : 0L), Id: o.Id, Name: o.Name, X: x, Y: y));
        }
        return @out;
    }

    /// <summary>«120 m», «3,4 km».</summary>
    public static string FormatDistance(double units)
    {
        double m = units * MetersPerUnit;
        if (m < 1000L)
        {
            return $"{D.Round((m / 10L)) * 10} m";
        }
        double km = m / 1000L;
        string s = (km < 10L) ? D.ToStringAsFixed(km, 1L) : D.ToStringAsFixed(km, 0L);
        return $"{DartString.ReplaceAll(s, ".", ",")} km";
    }
}
