// Traducido de features/combat/domain/body_contact.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// Los cuerpos no se atraviesan (`combate.md` §18.10): el jugador (una
/// cápsula vertical de radio [playerRadius], de los pies a los ojos)
/// contra las esferas de una criatura. Dart puro.
/// </summary>
public static partial class BodyContact
{
    /// <summary>
    /// Radio del jugador a pie (u) y margen extra para que la cámara (en sus
    /// ojos) nunca entre en la malla.
    /// </summary>
    public const double PlayerRadius = 0.3;
    /// <summary>
    /// Radio del jugador a pie (u) y margen extra para que la cámara (en sus
    /// ojos) nunca entre en la malla.
    /// </summary>
    public const double CameraMargin = 0.12;
    /// <summary>
    /// La cápsula del viajero desde su centro físico: hasta los pies
    /// ([below]) y hasta los ojos con margen ([above]); así una criatura a
    /// la altura de la cámara también lo empuja.
    /// </summary>
    public const double Below = 0.12;
    /// <summary>
    /// La cápsula del viajero desde su centro físico: hasta los pies
    /// ([below]) y hasta los ojos con margen ([above]); así una criatura a
    /// la altura de la cámara también lo empuja.
    /// </summary>
    public const double Above = 0.45;
    /// <summary>
    /// Las esferas del cuerpo se agrandan esto para cubrir la malla que se
    /// ve (el pelaje, la piel sobre la columna).
    /// </summary>
    public const double VisibleScale = 1.15;

    /// <summary>
    /// Cuánto hay que correr al jugador en [me] (en el plano del suelo,
    /// según [up]) para que salga de la esfera [center]/[radius]. El
    /// jugador es el segmento de [me] − [down] a [me] + [rise] (según [up])
    /// con radio [myRadius]. Cero si no la toca o si está muy arriba o
    /// abajo (vuela, salta encima). [fallback]: hacia dónde sale si los
    /// centros coinciden.
    /// </summary>
    public static Vector3 Push(Vector3 me, double myRadius, Vector3 center, double radius, Vector3 up, Vector3 fallback = null, double down = 0.0, double rise = 0.0)
    {
        var off = me - center;
        double h0 = off.Dot(up);
        // El punto del segmento más cercano a la altura de la esfera.
        double h = (h0 - down > 0L) ? h0 - down : ((h0 + rise < 0L) ? h0 + rise : 0.0);
        double reach = radius + myRadius;
        // Por encima o por debajo de la esfera: no hay choque de costado.
        if (h > reach || h < (-reach))
        {
            return new Vector3(default(Vector3.CtorZero));
        }
        var flat = off - (up * h0);
        // El radio de la esfera a esa altura (un corte horizontal).
        double r2 = reach * reach - h * h;
        if (r2 <= 0L)
        {
            return new Vector3(default(Vector3.CtorZero));
        }
        double need = System.Math.Sqrt(r2);
        double d = flat.Length;
        if (d >= need)
        {
            return new Vector3(default(Vector3.CtorZero));
        }
        Vector3 dir = default;
        if (d > 1e-5)
        {
            dir = flat / d;
        }
        else
        {
            var f = fallback ?? Vector3.Create(1.0, 0.0, 0.0);
            dir = f - (up * f.Dot(up));
            if (dir.Length2 < 1e-10)
            {
                dir = Vector3.Create(0.0, 0.0, 1.0) - (up * up.Z);
            }
            dir.Normalize();
        }
        return dir * (need - d);
    }

    /// <summary>
    /// La suma de [push] contra varias esferas, en hasta 3 pasadas (salir de
    /// una puede meterte en otra).
    /// </summary>
    public static Vector3 PushAll(Vector3 me, double myRadius, DartList<(Vector3, double)> spheres, Vector3 up, Vector3 fallback = null, double down = 0.0, double rise = 0.0)
    {
        var total = new Vector3(default(Vector3.CtorZero));
        var p = me.Clone();
        for (long pass = 0; pass < 3; pass++)
        {
            bool moved = false;
            foreach (var it1_ in spheres)
            {
                var c = it1_.Item1;
                double r = it1_.Item2;
                var d = Push(p, myRadius, c, r, up, fallback: fallback, down: down, rise: rise);
                if (d.Length2 > 0L)
                {
                    p.Add(d);
                    total.Add(d);
                    moved = true;
                }
            }
            if (!moved)
            {
                break;
            }
        }
        return total;
    }

    /// <summary>
    /// Hasta dónde llega un cuerpo desde su [center], medido sobre el suelo
    /// ([up]): la esfera más lejana más su radio (con [visibleScale]). Una
    /// salvaje larga frena a esto del jugador, no a su radio nominal, para
    /// que la cabeza no le pase por encima.
    /// </summary>
    public static double Extent(Vector3 center, IEnumerable<(Vector3, double)> spheres, Vector3 up)
    {
        double far = 0.0;
        foreach (var it2_ in spheres)
        {
            var c = it2_.Item1;
            double r = it2_.Item2;
            var off = c - center;
            double d = (off - (up * off.Dot(up))).Length + r * VisibleScale;
            if (d > far)
            {
                far = d;
            }
        }
        return far;
    }
}
