// Traducido de features/resources/domain/drop_magnet.dart.
#nullable disable
namespace Worldloom.Features.Resources.Domain;


/// <summary>
/// El imán de los objetos sueltos (`recursos.md` §6.2, pedido del dueño
/// 2026-12-09: «paso por encima y no los puedo agarrar»). Se mide contra
/// el **cuerpo** del viajero (un segmento de los pies al pecho), no contra
/// su centro: así lo que está en el suelo, rodando, en una pendiente o
/// medio enterrado se recoge igual al pasar por encima o al lado. La
/// posición del objeto es **la que se ve** (la de su caída, §6.1), no
/// donde lo soltó el anfitrión. Dart puro.
/// </summary>
public static partial class DropMagnet
{
    /// <summary>A esta distancia del cuerpo se recoge.</summary>
    public const double PickRadius = 0.3;
    /// <summary>A esta distancia empieza a volar hacia el pecho.</summary>
    public const double PullRadius = 0.6;

    /// <summary>
    /// Distancia de [item] al cuerpo del viajero con centro [center] y
    /// "arriba" [up]: al segmento de los pies (un poco hundidos, por la
    /// pendiente) al pecho.
    /// </summary>
    public static double Distance(Vector3 item, Vector3 center, Vector3 up)
    {
        var a = center - (up * (TravelerBody.FeetBelowCenter + 0.04));
        var b = center + (up * TravelerBody.ChestAboveCenter);
        var ab = b - a;
        double t = D.Clamp((double)((item - a).Dot(ab) / ab.Length2), 0.0, 1.0);
        return (a + (ab * t)).DistanceTo(item);
    }

    /// <summary>Cuánto tira (0 lejos, 1 pegado al cuerpo).</summary>
    public static double Pull(double distance)
    {
        return D.Clamp((double)(1L - (distance / PullRadius)), 0.0, 1.0);
    }

    public static bool Picks(double distance)
    {
        return distance <= PickRadius;
    }
}
