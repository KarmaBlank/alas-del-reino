// Traducido de features/map/domain/map_projection.dart.
#nullable disable
namespace Worldloom.Features.Map.Domain;


/// <summary>
/// Proyección azimutal equidistante alrededor de [center]
/// (`mapa_y_marcas.md` §4): las distancias desde el centro son reales.
///
/// El plano tiene x a la derecha (este) e y hacia arriba (norte, o hacia
/// [heading] si se da), en unidades del mundo sobre la superficie de un
/// planeta de radio [radius].
/// </summary>
public partial class MapProjection
{
    public readonly Vector3 Up;
    public readonly double Radius;
    /// <summary>«Arriba» del mapa, tangente en [up].</summary>
    public Vector3 North;
    /// <summary>Derecha del mapa.</summary>
    public Vector3 East;

    public MapProjection(Vector3 center, double radius, Vector3 heading = null)
    {
        this.Radius = radius;
        this.Up = center.Normalized();
        North = _northOf(Up, heading);
        // Igual que la cámara y el radar: derecha = arriba × adelante.
        East = Up.Cross(North);
    }

    /// <summary>
    /// El norte del planeta es +Y (§4). Con [heading], arriba es esa
    /// dirección (el minimapa: hacia donde miras).
    /// </summary>
    public static Vector3 _northOf(Vector3 up, Vector3 heading)
    {
        var n = heading ?? Vector3.Create(0.0, 1.0, 0.0);
        n = n - (up * n.Dot(up));
        if (n.Length2 < 1e-10)
        {
            // En el polo: cualquier tangente.
            Vector3 a = (System.Math.Abs(up.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 0.0, 1.0);
            n = a - (up * a.Dot(up));
        }
        n.Normalize();
        return n;
    }

    /// <summary>(x, y) en u de la dirección [d].</summary>
    public (double X, double Y) ToPlane(Vector3 d)
    {
        var p = d.Normalized();
        double c = D.Clamp((double)p.Dot(Up), -1.0, 1.0);
        double ang = System.Math.Acos(c);
        var t = p - (Up * c);
        double tl = t.Length;
        if (tl < 1e-12)
        {
            return (X: 0.0, Y: 0.0);
        }
        double dist = ang * Radius;
        return (X: (t.Dot(East) / tl) * dist, Y: (t.Dot(North) / tl) * dist);
    }

    /// <summary>La dirección unitaria de (x, y) en u.</summary>
    public Vector3 ToSphere(double x, double y)
    {
        double dist = System.Math.Sqrt(x * x + y * y);
        if (dist < 1e-9)
        {
            return Up.Clone();
        }
        double ang = dist / Radius;
        var dir = (East * (x / dist)) + (North * (y / dist));
        var o1_ = ((Up * System.Math.Cos(ang)) + (dir * System.Math.Sin(ang)));
        o1_.Normalize();
        return o1_;
    }

    /// <summary>
    /// La rumbo de [v] (tangente) en el plano, en radianes desde arriba,
    /// positivo hacia la derecha.
    /// </summary>
    public double BearingOf(Vector3 v)
    {
        return System.Math.Atan2(v.Dot(East), v.Dot(North));
    }
}
