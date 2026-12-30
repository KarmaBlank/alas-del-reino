// Traducido de features/weather/domain/snow_ground.dart.
#nullable disable
namespace Worldloom.Features.Weather.Domain;


/// <summary>
/// La nieve en el suelo (`clima.md` §10.8), lo mismo que dibuja el shader
/// del terreno: la fresca cubre sobre la cota de nieve; la de siempre (la
/// de las cimas) viene del color del terreno.
/// </summary>
public static partial class SnowGround
{
    /// <summary>Ancho (u) de la transición alrededor de la cota (igual que el shader).</summary>
    public const double Band = 8.0;
    /// <summary>Cuánto frena la nieve honda al caminar (1 = honda del todo).</summary>
    public const double Slowdown = 0.3;
    /// <summary>
    /// La nieve de siempre cuenta como esta parte de honda (es nieve vieja,
    /// apretada: se camina mejor).
    /// </summary>
    public const double OldDepth = 0.5;

    /// <summary>Nieve fresca (0..1) a [altitude] u sobre el mar con el clima [w].</summary>
    public static double Fresh(WeatherSample w, double altitude)
    {
        return w.SnowCover * _smooth(w.SnowLine - Band, w.SnowLine + Band, altitude);
    }

    /// <summary>Qué tan honda es la nieve (0..1): la fresca o la de siempre [old].</summary>
    public static double Depth(WeatherSample w, double altitude, double old = 0.0)
    {
        return System.Math.Max(Fresh(w, altitude), old * OldDepth);
    }

    /// <summary>
    /// La nieve de siempre según el color del terreno (el blanco de las
    /// cimas, `BiomePalette.snow`): el canal más bajo.
    /// </summary>
    public static double OldFromColor(double r, double g, double b)
    {
        return _smooth(0.76, 0.86, System.Math.Min(r, System.Math.Min(g, b)));
    }

    /// <summary>Rapidez al caminar en nieve de [depth].</summary>
    public static double WalkScale(double depth)
    {
        return 1L - Slowdown * D.Clamp((double)depth, 0.0, 1.0);
    }

    public static double _smooth(double e0, double e1, double x)
    {
        double t = D.Clamp((double)((x - e0) / (e1 - e0)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }
}
