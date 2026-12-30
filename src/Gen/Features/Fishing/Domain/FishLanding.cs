// Traducido de features/fishing/domain/fish_landing.dart.
#nullable disable
namespace Worldloom.Features.Fishing.Domain;


/// <summary>
/// El pez sacado que vuela a la cámara (`pesca_y_cocina.md` §4.2.5):
/// sale del agua en parábola, se queda un momento coleteando delante de
/// la vista y se desvanece. Solo tiempos y curva; la vista pone los
/// puntos.
/// </summary>
public static partial class FishLanding
{
    /// <summary>Vuelo, quieto a la vista y desvanecerse (s).</summary>
    public const double FlySec = 0.7;
    /// <summary>Vuelo, quieto a la vista y desvanecerse (s).</summary>
    public const double HoldSec = 1.3;
    /// <summary>Vuelo, quieto a la vista y desvanecerse (s).</summary>
    public const double FadeSec = 0.3;
    /// <summary>
    /// Alto del arco (u) y dónde queda: delante de la cámara y un poco
    /// abajo del centro.
    /// </summary>
    public const double ArcHeight = 0.5;
    /// <summary>
    /// Alto del arco (u) y dónde queda: delante de la cámara y un poco
    /// abajo del centro.
    /// </summary>
    public const double Ahead = 0.45;
    /// <summary>
    /// Alto del arco (u) y dónde queda: delante de la cámara y un poco
    /// abajo del centro.
    /// </summary>
    public const double Below = 0.08;
    public const double TotalSec = 2.3;
    /// <summary>
    /// Brillo del cuerpo y la panza del pez a la vista (§4.2.8): más claro
    /// que bajo el agua, para que no se lea como piedra.
    /// </summary>
    public const double Shade = 1.3;

    /// <summary>Avance del vuelo 0–1 a los [t] s (suave al llegar).</summary>
    public static double Travel(double t)
    {
        double x = D.Clamp((double)(t / FlySec), 0.0, 1.0);
        return 1L - (1L - x) * (1L - x);
    }

    /// <summary>Altura extra del arco (u) a los [t] s: 0 al salir y al llegar.</summary>
    public static double Lift(double t)
    {
        double x = D.Clamp((double)(t / FlySec), 0.0, 1.0);
        return 4L * ArcHeight * x * (1L - x);
    }

    /// <summary>Opacidad 0–1: entero hasta que empieza a desvanecerse.</summary>
    public static double Alpha(double t)
    {
        if (t <= FlySec + HoldSec)
        {
            return 1.0;
        }
        return D.Clamp((double)(1L - ((t - FlySec - HoldSec) / FadeSec)), 0.0, 1.0);
    }

    /// <summary>Giro del pez en el aire (rad) y su coleteo quieto.</summary>
    public static double Spin(double t)
    {
        return (t < FlySec) ? 2L * System.Math.PI * 1.5 * Travel(t) : 0.0;
    }

    public static bool Done(double t)
    {
        return t >= TotalSec;
    }
}
