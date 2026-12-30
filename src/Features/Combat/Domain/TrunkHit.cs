#nullable disable
namespace Worldloom.Features.Combat.Domain;

/// <summary>
/// La flecha contra un árbol (`combate.md` §18.30): se clava en la madera que
/// se ve. El tronco es un cono desde el pie hasta la punta; las hojas de la
/// copa no la frenan.
/// </summary>
public static class TrunkHit
{
    /// <summary>
    /// En qué fracción de [from]→[to] toca el tronco que va de [foot] a [top],
    /// con radio [low] abajo y [high] arriba. Null si no lo toca.
    /// </summary>
    public static double? Along(Vector3 from, Vector3 to, Vector3 foot, Vector3 top, double low, double high)
    {
        var axis = top - foot;
        var tall = axis.Length;
        if (tall < 1e-6) return null;
        axis.Scale(1 / tall);
        Vector3 a = from - foot, d = to - from;
        // |a + d·t − eje·h| = radio(h), con h = (a + d·t)·eje.
        double ah = a.Dot(axis), dh = d.Dot(axis), slope = (high - low) / tall;
        a = a - axis * ah;
        d = d - axis * dh;
        double r0 = low + slope * ah, r1 = slope * dh;
        double qa = d.Length2 - r1 * r1, qb = a.Dot(d) - r0 * r1, qc = a.Length2 - r0 * r0;
        if (qc <= 0 && ah >= 0 && ah <= tall) return 0;
        if (System.Math.Abs(qa) < 1e-12) return null;
        var disc = qb * qb - qa * qc;
        if (disc < 0) return null;
        var t = (-qb - System.Math.Sqrt(disc)) / qa;
        var h = ah + dh * t;
        return t is >= 0 and <= 1 && h >= 0 && h <= tall ? t : null;
    }
}
