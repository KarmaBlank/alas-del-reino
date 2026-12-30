// Traducido de app/loom_animation.dart.
#nullable disable
namespace Worldloom.App;


/// <summary>
/// La animación del telar de la pantalla de carga (`mundos.md` §8): siete
/// hilos que ondulan de borde a borde de la ventana y una lanzadera que
/// los cruza. La misma fórmula la usa el runner de Windows
/// (`windows/runner/loading_window.cpp`, `Paint`) y la carga de Flutter
/// del cambio de mundo ([LoadingScreen]); si se cambia aquí, se cambia
/// allá.
///
/// Dart puro: todo en fracciones del ancho y del alto de la ventana.
/// </summary>
public static partial class LoomAnimation
{
    /// <summary>Cuántos hilos.</summary>
    public const long Threads = 7;
    /// <summary>Altura del hilo del medio (fracción del alto).</summary>
    public const double CenterY = 0.56;
    /// <summary>Separación entre hilos y amplitud de la onda (fracción del alto).</summary>
    public const double Gap = 0.022;
    /// <summary>Separación entre hilos y amplitud de la onda (fracción del alto).</summary>
    public const double Amplitude = 0.03;
    /// <summary>
    /// Ondas a lo ancho de la ventana (antes 1,6 en el 76 % del ancho: el
    /// mismo largo de onda, ahora en el ancho entero).
    /// </summary>
    public const double Waves = 2.1;
    /// <summary>
    /// Cuánto se mueve la onda en los bordes (0: quieta, 1: como en el
    /// medio). Los hilos llegan al borde y ahí todavía ondulan.
    /// </summary>
    public const double EdgeFloor = 0.35;
    /// <summary>Hasta dónde llega la lanzadera (fracción del ancho desde cada borde).</summary>
    public const double ShuttleMargin = 0.03;
    /// <summary>Fracción del ancho de la ventana que ocupan los hilos.</summary>
    public static readonly (double, double) Span = (0.0, 1.0);

    public static double _edge(double u)
    {
        return EdgeFloor + (1L - EdgeFloor) * D.Pow(System.Math.Sin(System.Math.PI * u), 0.7);
    }

    public static double _phase(long i, double t)
    {
        return i * 0.9 + t * (0.9 + 0.12 * i);
    }

    /// <summary>La x del punto [u] (0..1) de un hilo, en fracción del ancho.</summary>
    public static double X(double u)
    {
        return Span.Item1 + (Span.Item2 - Span.Item1) * u;
    }

    /// <summary>
    /// La y del hilo [i] en [u] (0..1) al tiempo [t] (s), en fracción del
    /// alto.
    /// </summary>
    public static double Y(long i, double u, double t)
    {
        return CenterY + (i - ((double)(Threads - 1) / 2)) * Gap + Amplitude * _edge(u) * System.Math.Sin(u * 2L * System.Math.PI * Waves + _phase(i, t));
    }

    /// <summary>Dónde está la lanzadera (u del hilo del medio) al tiempo [t].</summary>
    public static double ShuttleU(double t)
    {
        return 0.5 + (0.5 - ShuttleMargin) * System.Math.Sin(t * 1.3);
    }

    /// <summary>Transparencia (0..255) del hilo [i].</summary>
    public static long Alpha(long i)
    {
        return 90 + 20 * (D.Mod(i, 3));
    }
}
