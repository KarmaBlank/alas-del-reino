// Traducido de features/combat/domain/blade_sweep.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// El tajo del jugador se resuelve por contacto (`combate.md` §18.8): la
/// hoja visible, extendida a su alcance de juego, barre entre dos pasos y
/// toca o no la esfera del blanco. Dart puro.
/// </summary>
public static partial class BladeSweep
{
    /// <summary>Dónde empieza la hoja en el rayo de la mano (u desde el ojo).</summary>
    public const double Near = 0.35;
    /// <summary>Grosor de la hoja (radio, u).</summary>
    public const double Thickness = 0.08;
    /// <summary>Posiciones intermedias entre un paso y el siguiente.</summary>
    public const long Substeps = 4;

    /// <summary>
    /// La hoja en el mundo: de `eye + hand * near` a `eye + tip * reach`
    /// ([hand] y [tip]: direcciones desde el ojo, normalizadas).
    /// </summary>
    public static (Vector3, Vector3) Segment(Vector3 eye, Vector3 hand, Vector3 tip, double reach)
    {
        return (eye + (hand * Near), eye + (tip * reach));
    }

    /// <summary>
    /// El primer contacto del barrido de la hoja (de [hand0]/[tip0] a
    /// [hand1]/[tip1]) con la esfera [center]/[radius]: el punto de la hoja
    /// más cercano al centro, o null si no llega.
    /// </summary>
    public static Vector3 Sweep(Vector3 eye, Vector3 hand0, Vector3 tip0, Vector3 hand1, Vector3 tip1, double reach, Vector3 center, double radius)
    {
        var h = new Vector3(default(Vector3.CtorZero));
        var t = new Vector3(default(Vector3.CtorZero));
        for (long i = 0; i <= Substeps; i++)
        {
            double k = (double)i / Substeps;
            _lerpDir(hand0, hand1, k, h);
            _lerpDir(tip0, tip1, k, t);
            var (a, b) = Segment(eye, h, t, reach);
            var p = ClosestOnSegment(a, b, center);
            if (p.DistanceTo(center) <= radius + Thickness)
            {
                return p;
            }
        }
        return null;
    }

    public static void _lerpDir(Vector3 a, Vector3 b, double k, Vector3 @out)
    {
        @out.SetValues(a.X + (b.X - a.X) * k, a.Y + (b.Y - a.Y) * k, a.Z + (b.Z - a.Z) * k);
        if (@out.Length2 < 1e-12)
        {
            @out.SetFrom(b);
        }
        @out.Normalize();
    }

    /// <summary>El punto de [a]–[b] más cercano a [p].</summary>
    public static Vector3 ClosestOnSegment(Vector3 a, Vector3 b, Vector3 p)
    {
        var ab = b - a;
        double len2 = ab.Length2;
        if (len2 < 1e-12)
        {
            return a.Clone();
        }
        double k = D.Clamp((double)((p - a).Dot(ab) / len2), 0.0, 1.0);
        return a + (ab * k);
    }
}
