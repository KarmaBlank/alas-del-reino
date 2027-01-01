#nullable disable
namespace Worldloom.Features.Player.Domain;

/// <summary>
/// Las manos al nadar vistas desde los ojos (`primera_persona.md` §3.5), con la misma fase
/// que el cuerpo (`SwimPose`): la brazada que se ve en 3.ª persona es la que se ve aquí.
/// Antes se dibujaban los brazos del cuerpo, que va acostado con la cabeza en los ojos: el
/// hombro quedaba pegado a la cámara y el brazo cruzaba la vista como un tablón.
/// </summary>
public static class SwimHands
{
    /// <summary>Una mano: a la derecha del ojo [X] (en espejo para la izquierda), arriba [Y] y adelante [Z] (u), y hacia dónde sigue el antebrazo.</summary>
    public readonly record struct Hand(double X, double Y, double Z, double ForeX, double ForeY, double ForeZ);

    static double Ease(double a, double b, double x) { x = System.Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    static Hand Mix(Hand a, Hand b, double k) => new(a.X + (b.X - a.X) * k, a.Y + (b.Y - a.Y) * k, a.Z + (b.Z - a.Z) * k, a.ForeX + (b.ForeX - a.ForeX) * k, a.ForeY + (b.ForeY - a.ForeY) * k, a.ForeZ + (b.ForeZ - a.ForeZ) * k);

    // Por dónde pasa la mano: entra adelante, tira hasta la cadera (fuera de la vista) y vuelve por el costado.
    static readonly Hand[] Crawl =
    [
        new(0.09, -0.075, 0.44, -0.05, 0.05, 1), new(0.10, -0.17, 0.36, -0.1, -0.45, 1), new(0.16, -0.32, 0.20, -0.1, -0.9, 0.5), new(0.27, -0.40, 0.08, 0, -0.9, 0.3),
        new(0.38, -0.30, 0.10, -0.1, -0.2, 0.9), new(0.36, -0.10, 0.24, -0.5, 0.1, 0.9), new(0.22, -0.035, 0.37, -0.3, 0.15, 1), new(0.12, -0.05, 0.43, -0.1, 0.05, 1),
    ];
    // Braza: las dos juntas adelante, se abren, tiran y vuelven pegadas al pecho; después, deslizar.
    static readonly Hand[] Breast =
    [
        new(0.045, -0.10, 0.44, 0.0, 0.05, 1), new(0.17, -0.10, 0.40, 0.45, 0.05, 1), new(0.31, -0.14, 0.27, 0.6, -0.1, 0.8), new(0.26, -0.28, 0.17, 0.1, -0.4, 0.8),
        new(0.11, -0.29, 0.17, -0.3, 0.1, 0.9), new(0.05, -0.19, 0.29, -0.15, 0.15, 1), new(0.045, -0.115, 0.42, 0.0, 0.05, 1), new(0.045, -0.10, 0.44, 0.0, 0.05, 1),
    ];

    /// <summary>Un camino cerrado por [k], parejo y sin esquinas (Catmull-Rom).</summary>
    static Hand Along(Hand[] k, double u)
    {
        u = (u - System.Math.Floor(u)) * k.Length;
        int i = (int)u, n = k.Length; double t = u - i, t2 = t * t, t3 = t2 * t;
        Hand a = k[(i + n - 1) % n], b = k[i % n], c = k[(i + 1) % n], d = k[(i + 2) % n];
        double F(double p, double q, double r, double s) => 0.5 * (2 * q + (r - p) * t + (2 * p - 5 * q + 4 * r - s) * t2 + (3 * q - p - 3 * r + s) * t3);
        return new(F(a.X, b.X, c.X, d.X), F(a.Y, b.Y, c.Y, d.Y), F(a.Z, b.Z, c.Z, d.Z), F(a.ForeX, b.ForeX, c.ForeX, d.ForeX), F(a.ForeY, b.ForeY, c.ForeY, d.ForeY), F(a.ForeZ, b.ForeZ, c.ForeZ, d.ForeZ));
    }

    /// <summary>La mano [i] (0 izquierda, 1 derecha) con la fase [phase]; [move] y [underMove] 0–1; [under]: cuánto bajo el agua.</summary>
    public static Hand At(int i, double phase, double move, double underMove, double under)
    {
        // Quieto: reman abajo, abiertas.
        double scull = System.Math.Sin(phase + (i == 0 ? 0 : System.Math.PI));
        Hand still = new(0.20 + 0.05 * scull, -0.20 + 0.012 * System.Math.Cos(phase * 2), 0.30 + 0.02 * scull, 0.15 * scull, 0.05, 1);
        double turn = phase / (2 * System.Math.PI);
        var top = Mix(still, Along(Crawl, turn + (i == 0 ? 0 : 0.5)), SwimPose.CrawlWeight(move));
        return under <= 0 ? top : Mix(top, Mix(still, Along(Breast, turn), Ease(0.05, 0.4, underMove)), under);
    }
}
