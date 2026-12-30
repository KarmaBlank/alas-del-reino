// Traducido de features/trailer/domain/climb_path.dart.
#nullable disable
namespace Worldloom.Features.Trailer.Domain;


/// <summary>
/// La subida del tráiler v2 (`trailer.md` §3): sale tierra adentro, sube
/// atravesando nubes, en lo alto da la vuelta y queda mirando al lago,
/// encima de una nube alta (la caída la cruza). En el plano, una curva de
/// Bézier cuadrática; en alto, la curva de [TrailerPlan.climbAltitude].
/// </summary>
public partial class ClimbPath
{
    /// <summary>Puntos de control en el planeta (a nivel del mar).</summary>
    public readonly Vector3 P0;
    /// <summary>Puntos de control en el planeta (a nivel del mar).</summary>
    public readonly Vector3 P1;
    /// <summary>Puntos de control en el planeta (a nivel del mar).</summary>
    public readonly Vector3 P2;
    public readonly double FromAlt;
    public readonly double ToAlt;
    public readonly double Radius;

    public ClimbPath(Vector3 p0, Vector3 p1, Vector3 p2, double fromAlt, double radius, double toAlt = 720.0)
    {
        this.P0 = p0;
        this.P1 = p1;
        this.P2 = p2;
        this.FromAlt = fromAlt;
        this.Radius = radius;
        this.ToAlt = toAlt;
    }

    /// <summary>Dónde va el ave con [k] 0..1.</summary>
    public Vector3 At(double k)
    {
        double s = _along(k);
        var dir = ((P0 * ((1L - s) * (1L - s))) + (P1 * (2L * (1L - s) * s)) + (P2 * (s * s))).Normalized();
        return dir * (Radius + Altitude(k));
    }

    public double Altitude(double k)
    {
        return FromAlt + (ToAlt - FromAlt) * TrailerPlan.Smooth(k);
    }

    /// <summary>El avance por la curva: arranca y termina suave, como la altura.</summary>
    public static double _along(double k)
    {
        double c = D.Clamp((double)k, 0.0, 1.0);
        return 0.5 * c + 0.5 * TrailerPlan.Smooth(c);
    }

    /// <summary>Hacia dónde va en el plano con [k] (unitario).</summary>
    public Vector3 Heading(double k)
    {
        var a = At(System.Math.Max(0.0, k - 0.01));
        var b = At(System.Math.Min(1.0, k + 0.01));
        var up = At(k).Normalized();
        var d = b - a;
        var f = d - (up * d.Dot(up));
        if (f.Length2 < 1e-10)
        {
            var o1_ = ((P1 - P0) - (up * (P1 - P0).Dot(up)));
            o1_.Normalize();
            return o1_;
        }
        f.Normalize();
        return f;
    }

    /// <summary>
    /// La mejor subida desde [start] (en el mundo): entre rumbos tierra
    /// adentro ([away], lo contrario de donde mira el lago), la que más
    /// nube cruza subiendo y deja más nube alta debajo del punto donde se
    /// suelta, un poco a favor del sol ([sunFlat], unitario). [low] y
    /// [high]: densidad de las dos capas en un punto a un tiempo (segundos
    /// desde ahora).
    /// </summary>
    public static (double Below, double Clouds, ClimbPath Path) Plan(Vector3 start, Vector3 away, Vector3 sunFlat, double radius, double seconds, System.Func<Vector3, double, double> low, System.Func<Vector3, double, double> high)
    {
        var up = start.Normalized();
        var e1 = _tangent(up);
        var e2 = up.Cross(e1);
        e2.Normalize();
        var @base = up * radius;
        double fromAlt = start.Length - radius;
        (double Below, double Clouds, ClimbPath Path)? best = default;
        double bestScore = -1e9;
        for (long i = 0; i < 24; i++)
        {
            double a = ((double)i / 24) * 2L * System.Math.PI;
            var h = (e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a));
            if (h.Dot(away) < 0.35)
            {
                continue;
            }
            var side = up.Cross(h);
            side.Normalize();
            foreach (double reach in DartList<double>.Unmodifiable(new double[] { 260.0, 360.0, 460.0 }))
            {
                foreach (double turn in DartList<double>.Unmodifiable(new double[] { -1.0, 1.0 }))
                {
                    var path = new ClimbPath(p0: @base, p1: @base + (h * (reach * 1.15)), p2: @base + (h * (reach * 0.55)) + (side * (reach * 0.45 * turn)), fromAlt: fromAlt, radius: radius);
                    double clouds = 0.0;
                    for (long s = 1; s <= 40; s++)
                    {
                        double k = (double)s / 40;
                        var p = path.At(k);
                        double t = k * seconds;
                        clouds += System.Math.Max(low(p, t), high(p, t));
                    }
                    // Lo que cruza al caer: la columna bajo donde se suelta.
                    var top = path.At(1.0);
                    var dir = top.Normalized();
                    double below = 0.0;
                    for (double alt = 360.0; alt <= 640L; alt += 20L)
                    {
                        below += high(dir * (radius + alt), seconds + 2L);
                    }
                    for (double alt = 60.0; alt <= 170L; alt += 15L)
                    {
                        below += 0.5 * low(dir * (radius + alt), seconds + 6L);
                    }
                    double sun = System.Math.Max(0.0, h.Dot(sunFlat));
                    double score = clouds + 1.2 * below + 1.5 * sun;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = (Below: below, Clouds: clouds, Path: path);
                    }
                }
            }
        }
        return best.Value;
    }

    public static Vector3 _tangent(Vector3 up)
    {
        Vector3 a = (System.Math.Abs(up.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 1.0, 0.0);
        var o2_ = (a - (up * a.Dot(up)));
        o2_.Normalize();
        return o2_;
    }
}
