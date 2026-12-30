// Traducido de features/scenery/domain/rock_hull.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Domain;


/// <summary>
/// Forma de choque **exacta** de las piedras (`scenery_v2.md` §20.6): cada
/// variante es un poliedro convexo (un bloque cortado con planos), así que
/// su sólido son esos mismos planos. Antes era un elipsoide que en la base
/// quedaba más chico que la malla: en una losa grande sobraban ~0,6 u de
/// piedra por fuera y el viajero (0,2 u) y la cámara se metían adentro.
///
/// Una piedra va en el mismo registro de `Obstacle` (9 números) que las
/// cápsulas: centro = el suelo bajo la piedra, arriba = su "arriba"
/// (inclinado), radio = su ancho, media longitud = cuánto se aleja como
/// mucho del suelo (para descartar rápido) y el achatado **negativo**
/// guarda la variante y el giro: `-(1 + variante + giro/2π)`.
/// </summary>
public static partial class RockHull
{
    /// <summary>
    /// Cuánto se aleja (en anchos) cualquier punto de la piedra de su suelo,
    /// sin contar el radio: con el radio (1 ancho) suma 1,6, más que el
    /// 1,55 de la peor esquina posible de un bloque de 2 × 0,7 × 1,9.
    /// </summary>
    public const double ReachBeyondWidth = 0.6;

    /// <summary>El achatado que marca una piedra de la [variant] girada [yaw].</summary>
    public static double Tag(long variant, double yaw)
    {
        double turn = D.Mod((yaw / (2L * System.Math.PI)), 1.0);
        return -(1 + variant + turn * 0.999);
    }

    public static bool IsRock(double squash)
    {
        return squash < 0L;
    }

    public static long VariantOf(double squash)
    {
        return D.Floor((-squash)) - 1;
    }

    public static double YawOf(double squash)
    {
        return (((-squash) - D.Floor((-squash))) / 0.999) * 2L * System.Math.PI;
    }

    /// <summary>Un eje de lado para [up] (el mismo que usa la piedra al armarse).</summary>
    public static Vector3 Tangent(Vector3 up)
    {
        var t = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        t.Normalize();
        return t;
    }

    /// <summary>El eje x de la piedra (el z es `x × up`).</summary>
    public static Vector3 SideAxis(Vector3 up, double yaw)
    {
        var r1 = Tangent(up);
        var r2 = up.Cross(r1);
        return (r1 * System.Math.Cos(yaw)) + (r2 * System.Math.Sin(yaw));
    }

    /// <summary>
    /// Cuánto mover una esfera de radio [r] en [p] para sacarla de la piedra
    /// de planos [planes] (nx, ny, nz, d por plano, en el marco de la
    /// variante, ancho 1), o null si no la toca.
    ///
    /// [extra]: más planos (los cortes del pico, `recursos.md` §5.12), en el
    /// mismo marco: la piedra picada es la variante ∩ esos medios espacios.
    ///
    /// Toca si está a menos de [r] por dentro de **todos** los planos (en
    /// las aristas eso es un poco más que la distancia real: la piedra se
    /// ve igual y el choque queda del lado seguro). Sale por la cara más
    /// cercana, nunca por la de abajo (bajo tierra).
    /// </summary>
    public static Vector3 Push(Vector3 p, double r, double gx, double gy, double gz, double ux, double uy, double uz, double width, double squash, DartList<float[]> hulls, float[] extra = null)
    {
        double dx = p.X - gx;
        double dy = p.Y - gy;
        double dz = p.Z - gz;
        double reach = width * (1L + ReachBeyondWidth) + r;
        if (dx * dx + dy * dy + dz * dz > reach * reach)
        {
            return null;
        }
        long v = VariantOf(squash);
        if (v < 0 || v >= hulls.Length)
        {
            return null;
        }
        float[] planes = hulls[v];
        var up = Vector3.Create(ux, uy, uz);
        var x = SideAxis(up, YawOf(squash));
        var z = x.Cross(up);
        double inv = 1L / width;
        double lx = (dx * x.X + dy * x.Y + dz * x.Z) * inv;
        double ly = (dx * ux + dy * uy + dz * uz) * inv;
        double lz = (dx * z.X + dy * z.Y + dz * z.Z) * inv;
        double rl = r * inv;
        double best = DartDouble.NegativeInfinity;
        long bi = -1;
        float[] bp = default;
        foreach (var list in D.Build(new DartList<float[]>(), l1_ =>
        {
            l1_.Add(planes);
            if (extra is { } t2_) l1_.Add(t2_);
        }))
        {
            for (long i = 0; i + 3 < list.Length; i += 4L)
            {
                double s = (double)list[i] * lx + (double)list[i + 1] * ly + (double)list[i + 2] * lz - (double)list[i + 3];
                if (s >= rl)
                {
                    return null;
                }
                // La base no empuja (sacaría hacia abajo, bajo tierra).
                if ((double)list[i + 1] < (-0.5))
                {
                    continue;
                }
                if (s > best)
                {
                    best = s;
                    bi = i;
                    bp = list;
                }
            }
        }
        if (bi < 0 || (bp is null))
        {
            return null;
        }
        double k = (rl - best) * width;
        double nx = (double)bp[bi];
        double ny = (double)bp[bi + 1];
        double nz = (double)bp[bi + 2];
        return Vector3.Create((x.X * nx + ux * ny + z.X * nz) * k, (x.Y * nx + uy * ny + z.Y * nz) * k, (x.Z * nx + uz * ny + z.Z * nz) * k);
    }
}
