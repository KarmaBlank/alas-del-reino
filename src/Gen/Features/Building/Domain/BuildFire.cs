// Traducido de features/building/domain/build_fire.dart.
#nullable disable
namespace Worldloom.Features.Building.Domain;


/// <summary>
/// El modo obra completo solo cerca de una fogata (`construccion_v3.md`
/// §7.1): la cámara libre (B), seleccionar (V), mover (M), copiar y
/// pegar (Ctrl+C / Ctrl+V) y guardar planos (Ctrl+S) piden una fogata a
/// menos de [reach] u. Poner y quitar piezas a mano, no.
/// </summary>
public static partial class BuildFire
{
    /// <summary>El radio de la esfera alrededor del centro de la fogata.</summary>
    public const double Reach = 40.0;
    /// <summary>El aviso de las teclas del modo obra fuera del radio.</summary>
    public const string Warning = "Necesitas una fogata cerca para el modo obra";

    /// <summary>La fogata más cercana a [at] dentro de [reach] (null si no hay).</summary>
    public static Vector3 Nearest(IEnumerable<Vector3> fires, Vector3 at)
    {
        Vector3 best = default;
        double bestD = Reach * Reach;
        foreach (var f in fires)
        {
            double d = f.DistanceToSquared(at);
            if (d <= bestD)
            {
                bestD = d;
                best = f;
            }
        }
        return best;
    }

    /// <summary>
    /// [p] llevado a la esfera de la fogata [fire] (si ya está adentro,
    /// igual). La cámara libre no sale de ahí.
    /// </summary>
    public static Vector3 ClampToSphere(Vector3 fire, Vector3 p)
    {
        var off = p - fire;
        double d = off.Length;
        if (d <= Reach)
        {
            return p.Clone();
        }
        return fire + (off * (Reach / d));
    }
}
