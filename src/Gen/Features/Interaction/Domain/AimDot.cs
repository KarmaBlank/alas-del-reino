// Traducido de features/interaction/domain/aim_dot.dart.
#nullable disable
namespace Worldloom.Features.Interaction.Domain;


/// <summary>
/// El punto de mira (`recursos.md` §5.1.1). Dart puro: cuándo se ve, cómo
/// se ve y dónde cae el golpe sobre su rayo.
/// </summary>
public static partial class AimDot
{
    /// <summary>Lado del punto (px a 1080p) y su borde oscuro.</summary>
    public const double Size = 4.0;
    public const double Border = 1.0;
    /// <summary>Con acción a tu alcance: crece a esto y pasa a dorado.</summary>
    public const double ActionSize = 6.0;

    /// <summary>Si el punto se ve. Todo lo que lo esconde va aquí (§5.1.1).</summary>
    public static bool Visible(bool inWorld, bool captured, bool menuOpen, bool bowAiming, bool frontView)
    {
        return inWorld && captured && (!menuOpen) && (!bowAiming) && (!frontView);
    }

    /// <summary>Lado del punto según haya acción bajo él.</summary>
    public static double SizeFor(bool action)
    {
        return action ? ActionSize : Size;
    }

    /// <summary>
    /// Dónde cae un golpe sin objetivo: sobre el rayo de la cámara
    /// ([eye], [look] unitario) por el centro de la pantalla, [ahead] u
    /// más allá del punto del rayo que queda junto al pecho del viajero
    /// ([chest]). En 1.ª persona es casi `eye + look * ahead`; en 3.ª, el
    /// rayo pasa por encima del hombro y el golpe cae delante del viajero,
    /// donde apunta el punto.
    /// </summary>
    public static Vector3 StrikePoint(Vector3 eye, Vector3 look, Vector3 chest, double ahead = 0.22)
    {
        double t = (chest - eye).Dot(look);
        return eye + (look * ((t < 0L) ? ahead : t + ahead));
    }
}
