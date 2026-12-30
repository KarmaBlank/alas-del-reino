// Traducido de features/map/domain/spy_ray.dart.
#nullable disable
namespace Worldloom.Features.Map.Domain;

public static partial class SpyRayLib
{

    /// <summary>
    /// El rayo del catalejo (`mapa_y_marcas.md` §6.2): desde [eye] por
    /// [view] hasta el primer punto bajo el suelo o el agua, a lo sumo
    /// [reach] u. [ground] da el radio del suelo o del agua (el mayor) en una
    /// dirección unitaria. Devuelve el punto (en el suelo) o null.
    /// </summary>
    public static Vector3 SpyRay(Vector3 eye, Vector3 view, System.Func<Vector3, double> ground, double reach = 4000.0)
    {
        var v = view.Normalized();
        bool below(Vector3 p)
        {
            double l = p.Length;
            return l < 1e-6 || l <= ground(p / l);
        }
        if (below(eye))
        {
            return null;
        }
        double t = 0.0;
        double prev = 0.0;
        while (t < reach)
        {
            // Paso que crece con la distancia: fino cerca, ~1 % lejos.
            double step = System.Math.Max(1.0, t * 0.01);
            prev = t;
            t = System.Math.Min(t + step, reach);
            if (below(eye + (v * t)))
            {
                // Afina entre el último punto arriba y este.
                double lo = prev;
                double hi = t;
                for (long k = 0; k < 16; k++)
                {
                    double mid = (lo + hi) / 2L;
                    if (below(eye + (v * mid)))
                    {
                        hi = mid;
                    }
                    else
                    {
                        lo = mid;
                    }
                }
                var p = eye + (v * hi);
                var d = p.Normalized();
                return d * ground(d);
            }
        }
        return null;
    }
}
