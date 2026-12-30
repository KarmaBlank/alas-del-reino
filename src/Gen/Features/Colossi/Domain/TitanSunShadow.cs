// Traducido de features/colossi/domain/titan_sun_shadow.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Domain;


/// <summary>
/// La gran sombra del titán del cielo en el suelo, proyectada por el sol
/// (`colosales.md` §12.3). Dart puro: la usan el controlador (dónde va la
/// mancha y cuánto tapa el sol en la cámara) y las pruebas; los `.fmat`
/// del suelo dibujan la misma elipse (`TitanGroundShadow`).
/// </summary>
public static partial class TitanSunShadow
{
    /// <summary>El corrimiento se topa en esto × el alto del cuerpo sobre el suelo.</summary>
    public const double MaxShift = 4.0;
    /// <summary>
    /// Con el sol más bajo que esto (seno de la altura) la mancha ya no
    /// está; se funde desde [fadeFrom].
    /// </summary>
    public const double FadeTo = 0.05;
    /// <summary>
    /// Con el sol más bajo que esto (seno de la altura) la mancha ya no
    /// está; se funde desde [fadeFrom].
    /// </summary>
    public const double FadeFrom = 0.15;

    /// <summary>
    /// Dónde toca el suelo el rayo del sol que pasa por [body] (el centro
    /// del cuerpo): dirección unitaria. [sun]: hacia el sol (unitario).
    /// [surface]: radio del suelo en una dirección. Con el sol bajo el
    /// horizonte, justo debajo.
    /// </summary>
    public static Vector3 GroundPoint(Vector3 body, Vector3 sun, System.Func<Vector3, double> surface)
    {
        var up = body.Normalized();
        double height = body.Length - surface(up);
        var s = sun.Normalized();
        double elevation = s.Dot(up);
        if (height <= 0L || elevation <= 0.01)
        {
            return up;
        }
        // Sobre el plano tangente bajo el cuerpo: el rayo baja `height` y se
        // corre `height / tan`; topado.
        var flat = s - (up * elevation);
        double along = flat.Length;
        if (along < 1e-9)
        {
            return up;
        }
        double shift = System.Math.Min((height * along) / elevation, height * MaxShift);
        var ground = (up * surface(up)) - ((flat / along) * shift);
        return ground.Normalized();
    }

    /// <summary>
    /// Cuánto queda de la mancha con el sol a [elevation] (seno de su
    /// altura sobre el horizonte): 1 alto, 0 al ponerse.
    /// </summary>
    public static double SunFade(double elevation)
    {
        double t = D.Clamp((double)((elevation - FadeTo) / (FadeFrom - FadeTo)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }

    /// <summary>
    /// Lo que oscurece la mancha en [p] (posición): la misma elipse que los
    /// `.fmat` (`TitanGroundShadow`): [center] dirección unitaria, [radius]
    /// en u, 1,25 veces más larga por [forward], [strength] en el centro.
    /// </summary>
    public static double Amount(Vector3 p, Vector3 center, double radius, Vector3 forward, double strength)
    {
        if (radius <= 0L || strength <= 0L)
        {
            return 0.0;
        }
        var n = p.Normalized();
        double c = n.Dot(center);
        if (c <= 0L)
        {
            return 0.0;
        }
        var t = (n - (center * c)) * p.Length;
        var r = center.Cross(forward);
        double x = t.Dot(r) / radius;
        double z = t.Dot(forward) / (radius * 1.25);
        double q = System.Math.Max(1.0 - (x * x + z * z), 0.0);
        // Núcleo lleno hasta el 80 % del radio, borde suave (smoothstep de
        // 0 a 0,36 en q).
        double k = D.Clamp((double)(q / 0.36), 0.0, 1.0);
        return strength * k * k * (3L - 2L * k);
    }
}
