#nullable disable
namespace Worldloom.Features.Creatures.Domain;

/// <summary>
/// Darle de comer (`criaturas.md` §17.10.8): la comida va de tu mano a ella, la
/// toma, tres mordiscos, y recién ahí se llenan los corazones. Tiempos puros.
/// </summary>
public static class FeedGesture
{
    /// <summary>Lo que tarda en llegar, cuando la toma con la boca y cuando termina (s).</summary>
    public const double Toss = 0.45, Take = 0.85, End = 2.15;
    static readonly double[] _bites = [1.05, 1.45, 1.85];
    /// <summary>Los corazones se llenan en este tiempo desde <see cref="End"/>, y se quedan a la vista.</summary>
    public const double FillTime = 0.8, Shown = 5.2;
    public static int Bites => _bites.Length;

    static double Ease(double x) { x = System.Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }

    /// <summary>Por dónde va el tiro (0 tu mano, 1 delante de su boca) y cuánto se arquea.</summary>
    public static (double Way, double Arc) Flight(double t) { var x = System.Math.Clamp(t / Toss, 0, 1); return (x, 4 * x * (1 - x)); }

    /// <summary>Cuánto la tiene ya en la boca (0 en el suelo, 1 tomada).</summary>
    public static double Held(double t) => Ease((t - Take + 0.15) / 0.2);

    /// <summary>Baja la cabeza a buscarla.</summary>
    public static bool Reaches(double t) => t > Toss * 0.6 && t < Take;

    public static int Taken(double t) { var n = 0; foreach (var b in _bites) if (t >= b) n++; return n; }

    /// <summary>El tirón de cada mordisco (0–1).</summary>
    public static double Bite(double t)
    {
        double most = 0;
        foreach (var b in _bites) most = System.Math.Max(most, 1 - System.Math.Abs(t - b) / 0.14);
        return Ease(most);
    }

    /// <summary>Lo que queda (1 entera, 0 nada).</summary>
    public static double Left(double t)
    {
        double left = 1;
        foreach (var b in _bites) left -= Ease((t - b) / 0.09) / _bites.Length;
        return System.Math.Pow(System.Math.Max(0, left), 0.7);
    }

    /// <summary>La confianza que se dibuja: la de antes hasta que traga, y sube a la de ahora.</summary>
    public static double Fill(double t, double before, double after) => before + (after - before) * Ease((t - End) / FillTime);

    /// <summary>Cuánto se ve el aviso (0–1): entra al darle y se va con fundido.</summary>
    public static double Alpha(double t) => Ease(t / 0.25) * Ease((Shown - t) / 0.4);
}
