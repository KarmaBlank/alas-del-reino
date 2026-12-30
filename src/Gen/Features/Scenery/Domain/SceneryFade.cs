// Traducido de features/scenery/domain/scenery_fade.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Domain;


/// <summary>Distancias de los fundidos (en u, desde la cámara), calidad Media.</summary>
public static partial class SceneryFade
{
    /// <summary>Piedras: LOD0 → LOD1 entre estas dos distancias.</summary>
    public const double RockLodStart = 24.0;
    public const double RockLodEnd = 30.0;
    /// <summary>Piedras chicas (&lt; [bigRockWidth] de ancho): se van entre estas dos.</summary>
    public const double SmallRockOutStart = 100.0;
    public const double SmallRockOutEnd = 120.0;
    /// <summary>
    /// Peñones: se van antes del borde de los parches (620 u desde su
    /// centro; un parche mide ~77 u), así nunca se ven desaparecer de golpe.
    /// </summary>
    public const double BigRockOutStart = 480.0;
    public const double BigRockOutEnd = 560.0;
    /// <summary>Ancho desde el que una piedra cuenta como peñón.</summary>
    public const double BigRockWidth = 1.8;
    /// <summary>Segundos que tarda en aparecer lo de un parche nuevo.</summary>
    public const double EntrySeconds = 0.5;

    /// <summary>0 antes de [start], 1 después de [end], lineal entre medio.</summary>
    public static double Ramp(double x, double start, double end)
    {
        return D.Clamp((double)((x - start) / (end - start)), 0.0, 1.0);
    }

    /// <summary>
    /// Cobertura del nivel [lod] (0 o 1) de una piedra a [distance] u, que
    /// se va entre [outStart] y [outEnd], nacida hace [age] segundos.
    /// </summary>
    public static double RockCoverage(long lod, double distance, double outStart, double outEnd, double age = 1000000000.0)
    {
        double entry = Ramp(age, 0.0, EntrySeconds);
        double w = 1L - Ramp(distance, RockLodStart, RockLodEnd);
        double c = default;
        if (lod == 0)
        {
            c = w;
        }
        else if (w > 0L)
        {
            c = -(1L - w);
        }
        else
        {
            c = 1L - Ramp(distance, outStart, outEnd);
        }
        return c * entry;
    }

    /// <summary>Fracción de píxeles que se ven con la cobertura [c].</summary>
    public static double Visible(double c)
    {
        return D.Clamp((double)System.Math.Abs(c), 0.0, 1.0);
    }
}
