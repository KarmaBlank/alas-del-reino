// Traducido de features/planet/domain/worldgen/terrain_spline.dart.
#nullable disable
namespace Worldloom.Features.Planet.Domain.Worldgen;


/// <summary>
/// Coordenadas del "clima" del terreno que leen las curvas. El orden es el
/// índice en el arreglo que recibe [TerrainSpline.at].
/// </summary>
public static partial class ClimateAxis
{
    public const long Continentalness = 0;
    public const long Erosion = 1;
    public const long PeaksValleys = 2;
    public const long Count = 3;
}

/// <summary>
/// Curva editable que convierte valores de ruido en forma del terreno.
///
/// Es una curva por tramos (Hermite cúbica) sobre un eje del clima; el
/// valor de cada punto puede ser un número o **otra curva** sobre otro eje.
/// Así se escribe, por ejemplo, "tierra adentro, la altura depende de la
/// erosión, y en terreno poco erosionado depende de picos y valles".
/// </summary>
public abstract partial class TerrainSpline
{

    public TerrainSpline()
    {
    }

    public abstract double At(DartList<double> climate);
}

/// <summary>Un valor fijo.</summary>
public partial class ConstSpline : TerrainSpline
{
    public readonly double Value;

    public ConstSpline(double value)
    {
        this.Value = value;
    }

    public override double At(DartList<double> climate)
    {
        return Value;
    }
}

/// <summary>Un punto de la curva: en [location] vale [value] con pendiente [slope].</summary>
public partial class SplinePoint
{
    public readonly double Location;
    public readonly TerrainSpline Value;
    public readonly double Slope;

    public SplinePoint(double location, TerrainSpline value, double slope = 0.0)
    {
        this.Location = location;
        this.Value = value;
        this.Slope = slope;
    }

    /// <summary>Atajo para un valor fijo.</summary>
    public struct CtorV { }
    public SplinePoint(CtorV _, double location, double value, double slope = 0.0)
    {
        this.Location = location;
        this.Slope = slope;
        this.Value = new ConstSpline(value);
    }
}

public partial class CubicSpline : TerrainSpline
{
    /// <summary>Qué coordenada del clima recorre (ver [ClimateAxis]).</summary>
    public readonly long Axis;
    public readonly DartList<SplinePoint> Points;

    public CubicSpline(long axis, DartList<SplinePoint> points)
    {
        this.Axis = axis;
        this.Points = points;
    }

    public static bool _sorted(DartList<SplinePoint> p)
    {
        for (long i = 1; i < p.Length; i++)
        {
            if (p[i].Location <= p[i - 1].Location)
            {
                return false;
            }
        }
        return true;
    }

    public override double At(DartList<double> climate)
    {
        double x = climate[Axis];
        var first = ((SplinePoint)(object)Points.First);
        var last = ((SplinePoint)(object)Points.Last);
        // Fuera del rango: recta con la pendiente del extremo.
        if (x <= first.Location)
        {
            return first.Value.At(climate) + first.Slope * (x - first.Location);
        }
        if (x >= last.Location)
        {
            return last.Value.At(climate) + last.Slope * (x - last.Location);
        }
        long i = 1;
        while (Points[i].Location < x)
        {
            i++;
        }
        var a = Points[i - 1];
        var b = Points[i];
        double span = b.Location - a.Location;
        double t = (x - a.Location) / span;
        double va = a.Value.At(climate);
        double vb = b.Value.At(climate);
        // Hermite escrita como recta + corrección: con pendientes 0 queda una
        // "S" suave entre los dos valores (mesetas planas en los puntos).
        double p = a.Slope * span - (vb - va);
        double q = (-b.Slope) * span + (vb - va);
        return va + (vb - va) * t + t * (1L - t) * (p + (q - p) * t);
    }
}
