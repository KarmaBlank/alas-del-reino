// Traducido de features/liquid/domain/pour_arc.dart.
#nullable disable
namespace Worldloom.Features.Liquid.Domain;


/// <summary>
/// El chorro del balde (`water.md` §12.12): el agua sale de la boca
/// inclinada, cae en una parábola hasta donde se echa y recién al llegar
/// moja (el charco nace donde cae el chorro, no al hacer clic). Dart puro.
/// </summary>
public static partial class PourArc
{
    /// <summary>
    /// Desde el clic hasta que el agua asoma por la boca (s): el balde ya
    /// pasó la mitad de su inclinación (`HangPose.tilt`).
    /// </summary>
    public const double Delay = 0.14;
    /// <summary>
    /// Cuánto tiempo sigue saliendo agua (s): el balde vuelve después. Es
    /// lo más que tarda en caer ([fallTime]): así hay un momento en que el
    /// chorro va entero de la boca al suelo.
    /// </summary>
    public const double Flow = 0.6;
    /// <summary>Gravedad del chorro (u/s²).</summary>
    public const double Gravity = 9.0;
    /// <summary>Radio del chorro al llegar al suelo (u).</summary>
    public const double LandRadius = 0.03;

    /// <summary>
    /// Lo que tarda el agua en caer de la boca al suelo, [drop] u más abajo
    /// (entre 0,12 y 0,6 s: de cerca se ve igual que cae).
    /// </summary>
    public static double FallTime(double drop)
    {
        return D.Clamp((double)System.Math.Sqrt((2L * D.Clamp((double)System.Math.Abs(drop), 0.05, 20.0)) / Gravity), 0.12, 0.6);
    }

    /// <summary>Cuándo toca el suelo la punta del chorro (s desde el clic).</summary>
    public static double LandAt(double fall)
    {
        return Delay + fall;
    }

    /// <summary>Cuándo termina todo (s desde el clic): la cola ya cayó.</summary>
    public static double EndAt(double fall)
    {
        return Delay + Flow + fall;
    }

    /// <summary>
    /// El tramo del chorro a [t] s del clic, como fracciones de la curva
    /// (0 boca, 1 suelo): de la cola a la punta. Vacío (cola = punta) antes
    /// de salir y después de caer.
    /// </summary>
    public static (double, double) Span(double t, double fall)
    {
        double head = D.Clamp((double)((t - Delay) / fall), 0.0, 1.0);
        double tail = D.Clamp((double)((t - Delay - Flow) / fall), 0.0, 1.0);
        return (tail, head);
    }

    /// <summary>
    /// El punto [s] (0..1) del chorro de [mouth] a [land] con el arriba
    /// [up]: sale casi de lado y cae cada vez más parado (lo de lado avanza
    /// parejo, lo de arriba abajo crece con s²).
    /// </summary>
    public static Vector3 Point(Vector3 mouth, Vector3 land, Vector3 up, double s)
    {
        var u = up.Normalized();
        var d = land - mouth;
        double drop = d.Dot(u);
        var side = d - (u * drop);
        return mouth + (side * s) + (u * (drop * s * s));
    }

    /// <summary>
    /// El grosor del chorro (radio, u) en [s]: en la boca, lo que mide la
    /// boca que se ve [mouth] × 0,7 (en 1.ª persona el balde de la vista está
    /// pegado al ojo y es chico en el mundo); abajo, [landRadius].
    /// </summary>
    public static double Radius(double s, double mouth)
    {
        double k = D.Clamp((double)s, 0.0, 1.0);
        double m = mouth * 0.7;
        return m + (LandRadius - m) * System.Math.Sqrt(k);
    }

    /// <summary>En las fotos el chorro se queda a media caída: así se ve entero.</summary>
    public static double HeldAt(double fall)
    {
        return Delay + Flow;
    }
}
