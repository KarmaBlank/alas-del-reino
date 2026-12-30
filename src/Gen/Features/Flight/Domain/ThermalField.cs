// Traducido de features/flight/domain/thermal_field.dart.
#nullable disable
namespace Worldloom.Features.Flight.Domain;


/// <summary>
/// Una columna de aire caliente que sube. Te eleva gratis y recarga tus
/// aleteos: es la forma "natural" de ganar altura sin habilidades.
/// </summary>
public partial class Thermal
{
    /// <summary>Dónde está en el planeta (dirección unitaria desde el centro).</summary>
    public readonly Vector3 Direction;
    /// <summary>Radio horizontal de la columna.</summary>
    public readonly double Radius;
    /// <summary>Velocidad de subida en el centro de la columna.</summary>
    public readonly double Strength;
    /// <summary>Distancia del centro del planeta al pie de la columna (el suelo).</summary>
    public readonly double BaseRadius;
    /// <summary>Altura de la columna sobre su pie; arriba se desvanece.</summary>
    public readonly double Height;

    public Thermal(Vector3 direction, double radius, double strength, double baseRadius, double height)
    {
        this.Direction = direction;
        this.Radius = radius;
        this.Strength = strength;
        this.BaseRadius = baseRadius;
        this.Height = height;
    }
}

/// <summary>
/// Todas las corrientes ascendentes del planeta. Deterministas por semilla:
/// todos los jugadores las ven en el mismo lugar.
/// </summary>
public partial class ThermalField
{
    public readonly DartList<Thermal> Thermals;

    public ThermalField(DartList<Thermal> thermals)
    {
        this.Thermals = thermals;
    }

    /// <summary>
    /// Reparte [count] corrientes sobre tierra firme, preferentemente en
    /// colinas y laderas (donde el sol calienta la roca).
    /// </summary>
    public static ThermalField Generate(long seed, System.Func<Vector3, double> elevationAt, System.Func<Vector3, double> surfaceRadius, long count = 420)
    {
        var rng = new DartRandom(seed ^ 0x7e3a);
        DartList<Thermal> list = new DartList<Thermal>();
        long attempts = 0;
        while (list.Length < count && attempts < count * 60)
        {
            attempts++;
            var d = Vector3.Create(rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L);
            if (d.Length2 < 0.01 || d.Length2 > 1L)
            {
                continue;
            }
            d.Normalize();
            double e = elevationAt(d);
            // Tierra firme, más probable cuanto más alta (colinas y montes).
            if (e < 0.05)
            {
                continue;
            }
            if (rng.NextDouble() > 0.35 + e)
            {
                continue;
            }
            list.Add(new Thermal(direction: d, radius: 3L + rng.NextDouble() * 3L, strength: 3L + rng.NextDouble() * 1.5, baseRadius: surfaceRadius(d), height: 30L + rng.NextDouble() * 35L));
        }
        return new ThermalField(list);
    }

    /// <summary>
    /// Subida en [position]: máxima en el eje de la columna, suave en el
    /// borde, y se apaga al acercarse a la cima.
    /// </summary>
    public double Lift(Vector3 position)
    {
        double r = position.Length;
        if (r == 0)
        {
            return 0.0;
        }
        var dir = position / r;
        double best = 0.0;
        foreach (var t in Thermals)
        {
            double cos = dir.Dot(t.Direction);
            if (cos < 0.995)
            {
                continue;
            }
            // descarte rápido: lejos (>5,7° de arco)
            double horizontal = r * System.Math.Acos(D.Clamp((double)cos, -1.0, 1.0));
            if (horizontal >= t.Radius)
            {
                continue;
            }
            double altitude = r - t.BaseRadius;
            if (altitude < (-1L) || altitude > t.Height)
            {
                continue;
            }
            double across = 1L - (horizontal / t.Radius);
            double top = 1L - _smooth(t.Height * 0.7, t.Height, altitude);
            double v = t.Strength * across * across * (3L - 2L * across) * top;
            if (v > best)
            {
                best = v;
            }
        }
        return best;
    }

    public static double _smooth(double e0, double e1, double x)
    {
        double t = D.Clamp((double)((x - e0) / (e1 - e0)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }
}
