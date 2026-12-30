// Traducido de features/planet/domain/view_cone.dart.
#nullable disable
namespace Worldloom.Features.Planet.Domain;


/// <summary>
/// Lo que la cámara puede ver, como un cono (`rendimiento.md` §10.15): para
/// no mover hueso por hueso un cuerpo que nadie ve. Cuenta también la
/// cámara reflejada en el agua (la misma mirada con el alto al revés).
/// </summary>
public partial class ViewCone
{
    /// <summary>Lo que puede girar la cámara en el cuadro, más la sacudida (rad).</summary>
    public const double Margin = 0.17453292519943295;
    public readonly Vector3 Eye;
    public readonly Vector3 _forward;
    public Vector3 _mirrored;
    public readonly double _half;

    /// <summary>[half]: la media diagonal de la pantalla (rad).</summary>
    public ViewCone(Vector3 eye, Vector3 forward, double half)
    {
        this.Eye = eye;
        this._forward = forward.Normalized();
        this._half = half + Margin;
        var up = Eye.Normalized();
        _mirrored = _forward - (up * (2L * _forward.Dot(up)));
    }

    /// <summary>Si una bola de radio [radius] en [center] queda entera fuera.</summary>
    public bool Hides(Vector3 center, double radius)
    {
        var to = center - Eye;
        double d = to.Length;
        if (d <= radius * 1.5)
        {
            return false;
        }
        double limit = _half + System.Math.Asin(radius / d);
        if (limit >= System.Math.PI)
        {
            return false;
        }
        double c = System.Math.Cos(limit) * d;
        return to.Dot(_forward) < c && to.Dot(_mirrored) < c;
    }
}
