#nullable disable
namespace Worldloom.Features.Digging.Domain;

/// <summary>
/// El suelo para un cuerpo ancho sobre lo picado (`picar.md` §6.2). El suelo
/// de lo picado es una altura por punto: con un solo punto, un cuerpo se metía
/// en un hueco más angosto que él y saltaba de golpe en cada canto. Aquí se
/// apoya una bola del ancho del cuerpo: si no cabe, queda sobre el borde.
/// </summary>
public static class DugFooting
{
    /// <summary>Lo más que un pie sube sin saltar (`picar.md` §6).</summary>
    public const double Step = 0.35;
    /// <summary>Lo más rápido que lo picado sube o baja a quien camina (u/s).</summary>
    public const double Rise = 5.0, Sink = 8.0;

    static readonly double[] Rings = [0.55, 0.92];
    const int Sides = 8;

    /// <summary>
    /// Dónde queda la planta de un cuerpo de radio [r] en [dir], con los pies
    /// a [feet]; [ground] da el suelo en una dirección. Lo que está a más de
    /// un escalón sobre los pies es pared, no apoyo.
    /// </summary>
    public static double Stand(System.Func<Vector3, double> ground, Vector3 dir, double feet, double r)
    {
        double best = ground(dir);
        double len = System.Math.Max(best, 1.0);
        var a = dir.Cross(System.Math.Abs(dir.Y) < 0.9 ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0)).Normalized();
        var b = dir.Cross(a);
        foreach (double ring in Rings)
        {
            double drop = r * (1 - System.Math.Sqrt(1 - ring * ring));
            for (int i = 0; i < Sides; i++)
            {
                double t = (i + (ring > 0.6 ? 0.5 : 0.0)) * System.Math.Tau / Sides;
                var d = (dir + (a * (System.Math.Cos(t) * ring * r / len)) + (b * (System.Math.Sin(t) * ring * r / len))).Normalized();
                double h = ground(d);
                if (h <= feet + Step && h - drop > best) best = h - drop;
            }
        }
        return best;
    }

    /// <summary>
    /// [Stand] para los animales, que preguntan cientos de veces por cuadro: con cuatro
    /// puntos del borde se ve si el suelo es parejo (una loma, no un canto ni un hueco), y
    /// entonces el centro [at] alcanza. Si no, la cuenta entera.
    /// </summary>
    public static double StandQuick(System.Func<Vector3, double> ground, Vector3 dir, double feet, double r, double at)
    {
        double len = System.Math.Max(at, 1.0), k = 0.92 * r / len;
        var a = dir.Cross(System.Math.Abs(dir.Y) < 0.9 ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0)).Normalized();
        var b = dir.Cross(a);
        foreach (var s in new[] { a, b })
        {
            double up = ground((dir + s * k).Normalized()), down = ground((dir - s * k).Normalized());
            if (!(System.Math.Abs(up + down - 2 * at) < Even) || !(System.Math.Abs(up - down) < 2.4 * r)) return Stand(ground, dir, feet, r);
        }
        return at;
    }
    /// <summary>Hasta cuánto se dobla el suelo entre los bordes del cuerpo y sigue parejo (u).</summary>
    public const double Even = 0.06;

    /// <summary>La altura de este paso: hacia [want] desde [now], sin golpes.</summary>
    public static double Ease(double now, double want, double dt) =>
        want > now ? System.Math.Min(want, now + Rise * dt) : System.Math.Max(want, now - Sink * dt);
}
