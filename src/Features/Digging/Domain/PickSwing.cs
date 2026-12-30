#nullable disable
namespace Worldloom.Features.Digging.Domain;

/// <summary>
/// A qué le pega el pico (`picar.md` §7): a lo que toca su punta en el tajo.
/// Primero, lo que está en la mira; si ahí hay aire, lo primero que roza la
/// punta al bajar de arriba abajo, con el ancho de la cabeza a los lados.
/// </summary>
public static class PickSwing
{
    /// <summary>El arco de la punta: cuánto empieza sobre la mira y cuánto termina bajo ella.</summary>
    public const double Above = 0.7, Below = 0.6;
    /// <summary>Lo que abarca la cabeza a cada lado (rad).</summary>
    public const double Half = 0.16;
    /// <summary>Cuánto tiempo aguanta la piedra lo ya golpeado y hasta dónde cuenta como el mismo lugar.</summary>
    public const double Remember = 8.0, SamePlace = 0.32;

    /// <summary>
    /// El punto que toca desde [eye] mirando a [look] (unitarios los dos), con
    /// [cast] (origen, dirección, alcance → punto o null). Null: al aire.
    /// </summary>
    public static Vector3 Touch(Vector3 eye, Vector3 look, Vector3 up, double reach, System.Func<Vector3, Vector3, double, Vector3> cast)
    {
        if (cast(eye, look, reach) is { } seen) return seen;
        var side = look.Cross(up);
        if (side.Length2 < 1e-8) return null;
        side.Normalize();
        var rise = side.Cross(look).Normalized();
        Vector3 best = null;
        var least = double.PositiveInfinity;
        // Lo más cercano a la mira primero: el tajo pasa por todo, pero uno
        // espera romper lo que está mirando.
        for (var i = 0; i <= 12; i++)
            for (var j = -1; j <= 1; j++)
            {
                double a = Above - (Above + Below) * i / 12, b = Half * j;
                var off = System.Math.Abs(a) + System.Math.Abs(b) * 0.5;
                if (off >= least) continue;
                var way = (look * System.Math.Cos(a) + rise * System.Math.Sin(a) + side * System.Math.Tan(b)).Normalized();
                if (cast(eye, way, reach) is { } hit) (best, least) = (hit, off);
            }
        return best;
    }

    /// <summary>El golpe anterior que cuenta para [at]: el más cercano, o null.</summary>
    public static Vector3 Same(Vector3 at, IEnumerable<Vector3> hit)
    {
        Vector3 best = null;
        var least = SamePlace;
        foreach (var h in hit)
            if (h.DistanceTo(at) is var d && d < least) (best, least) = (h, d);
        return best;
    }
}
