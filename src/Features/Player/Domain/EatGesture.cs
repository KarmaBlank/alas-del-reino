#nullable disable
namespace Worldloom.Features.Player.Domain;

/// <summary>
/// Comer (`primera_persona.md` §13): la mano sube a la boca, tres mordiscos y
/// baja. La comida se achica con cada uno y solo cuenta en el último.
/// </summary>
public static class EatGesture
{
    public const double Duration = 1.6;
    static readonly double[] _bites = [0.42, 0.78, 1.14];
    public static int Bites => _bites.Length;
    /// <summary>Cuándo se traga: ahí se gasta y llena.</summary>
    public static double Swallow => _bites[^1];

    static double Ease(double x) { x = System.Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }

    /// <summary>Cuánto está la mano en la boca (0..1).</summary>
    public static double Lift(double t) => t < 0 || t >= Duration ? 0 : Ease(t / 0.34) * Ease((Duration - t) / 0.36);

    /// <summary>El tirón de cada mordisco (0..1).</summary>
    public static double Bite(double t)
    {
        double most = 0;
        foreach (var b in _bites) most = System.Math.Max(most, 1 - System.Math.Abs(t - b) / 0.11);
        return Ease(most);
    }

    /// <summary>Cuántos mordiscos van.</summary>
    public static int Taken(double t)
    {
        var n = 0;
        foreach (var b in _bites) if (t >= b) n++;
        return n;
    }

    /// <summary>Lo que queda de la comida (1 entera, 0 nada).</summary>
    public static double Left(double t)
    {
        if (t < 0) return 1;
        double left = 1;
        foreach (var b in _bites) left -= Ease((t - b) / 0.09) / _bites.Length;
        // De a poco menos: la mitad sigue leyéndose como lo que era.
        return System.Math.Pow(System.Math.Max(0, left), 0.7);
    }
}
