// Traducido de features/sky/domain/air_haze.dart.
#nullable disable
namespace Worldloom.Features.Sky.Domain;


/// <summary>
/// La neblina del aire que baja con la altura (`lighting.md`, «Neblina que
/// baja con la altura»). La niebla del motor es pareja: este factor dice
/// cuánto de la densidad de siempre usar este cuadro, según la altura de
/// la cámara y hacia dónde mira.
/// </summary>
public static partial class AirHaze
{
    /// <summary>Escala de altura del aire (u): la densidad cae a 1/e cada [scale].</summary>
    public const double Scale = 160.0;
    /// <summary>Largo del rayo típico de la vista (u).</summary>
    public const double Reach = 600.0;
    /// <summary>
    /// Lo que se ignora de la altura de la cámara (a pie, montado y en vuelo
    /// bajo no cambia nada).
    /// </summary>
    public const double Slack = 20.0;
    /// <summary>Nunca menos que esto de la densidad de siempre.</summary>
    public const double Floor = 0.12;

    /// <summary>
    /// El factor (de [floor] a 1) con la cámara a [height] u del suelo o del
    /// mar, mirando con una elevación [elevation] (rad, + arriba) y un campo
    /// de visión vertical [fovY] (rad).
    /// </summary>
    public static double Factor(double height, double elevation, double fovY)
    {
        double h = System.Math.Max(0.0, height - Slack);
        double s = System.Math.Sin(elevation - 0.25 * fovY);
        double x = (Reach * s) / Scale;
        // g(x) = (1 − e^(−x)) / x, con g(0) = 1.
        double g = (System.Math.Abs(x) < 1e-4) ? 1.0 - 0.5 * x : (1L - System.Math.Exp(-x)) / x;
        return D.Clamp((double)(System.Math.Exp((-h) / Scale) * g), Floor, 1.0);
    }
}
