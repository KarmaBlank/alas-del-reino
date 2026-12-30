// Traducido de features/resources/domain/chop_aim.dart.
#nullable disable
namespace Worldloom.Features.Resources.Domain;


/// <summary>
/// A dónde va el tajo del hacha (`recursos.md` §5.18): el punto de la
/// corteza que cruza la mira y el paso corto para que el filo llegue. El
/// aviso y el tajo preguntan aquí, así cada clic que el aviso ofrece pega.
/// Dart puro.
/// </summary>
public static partial class ChopAim
{
    /// <summary>Lo más lejos del ojo que llega el filo estirando el brazo (u).</summary>
    public const double Reach = 0.68;
    /// <summary>Entre cuánto y cuánto queda el ojo de la corteza tras el paso (u).</summary>
    public const double Near = 0.3;
    /// <summary>Entre cuánto y cuánto queda el ojo de la corteza tras el paso (u).</summary>
    public const double Far = 0.55;
    /// <summary>Lo más que se mueve el viajero hacia el tronco y hacia atrás (u).</summary>
    public const double StepMax = 0.5;
    /// <summary>Lo más que se mueve el viajero hacia el tronco y hacia atrás (u).</summary>
    public const double BackMax = 0.15;
    /// <summary>
    /// Cuánto sigue el brazo al blanco si giras durante el tajo (u); más
    /// allá, el filo pasa de largo.
    /// </summary>
    public const double Follow = 0.3;

    /// <summary>
    /// El punto de la corteza del tronco [a]–[b] de [radius] frente a [eye],
    /// a la altura del eje más cercana a [aim].
    /// </summary>
    public static Vector3 Bark(Vector3 a, Vector3 b, double radius, Vector3 aim, Vector3 eye)
    {
        var ab = b - a;
        double l2 = ab.Length2;
        double t = (l2 < 1e-12) ? 0.0 : D.Clamp((double)((aim - a).Dot(ab) / l2), 0.0, 1.0);
        var axis = a + (ab * t);
        var @out = eye - axis;
        if (l2 > 1e-12)
        {
            @out.Sub(ab * (@out.Dot(ab) / l2));
        }
        if (@out.Length2 < 1e-10)
        {
            return axis;
        }
        return axis + (@out.Normalized() * radius);
    }

    /// <summary>
    /// Cuánto se mueve el viajero (u, + hacia el tronco) para que [bark]
    /// quede cómodo a [eye]; null si ni así llega el filo.
    /// </summary>
    public static double? Step(Vector3 eye, Vector3 bark, Vector3 up)
    {
        var v = bark - eye;
        double y = v.Dot(up);
        double flat = System.Math.Sqrt(System.Math.Max(0.0, v.Length2 - y * y));
        double flatFor(double d)
        {
            return System.Math.Sqrt(System.Math.Max(0.0, d * d - y * y));
        }
        double lo = flatFor(Near);
        double hi = flatFor(Far);
        double s = (flat > hi) ? System.Math.Min(flat - hi, StepMax) : (flat < lo) ? System.Math.Max(flat - lo, -BackMax) : 0.0;
        double left = flat - s;
        return (System.Math.Sqrt(left * left + y * y) > Reach) ? (double?)(null) : (double?)(s);
    }
}
