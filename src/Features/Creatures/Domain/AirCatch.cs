#nullable disable
namespace Worldloom.Features.Creatures.Domain;

/// <summary>
/// Llamar a una que vuela estando en el aire (`criaturas.md` §7.1.1): viene de atrás y
/// de abajo, y llega bajo ti. Aquí, cuánto tarda y por dónde va, medido desde ti.
/// </summary>
public static class AirCatch
{
    /// <summary>Más bajo que esto sobre el suelo (u) es un salto: sale en el suelo, como siempre.</summary>
    public const double Low = 4.0;

    /// <summary>Cuánto tarda (s): menos si vas a tocar el suelo antes.</summary>
    public static double Time(double height, double falling) =>
        D.Clamp(falling > 0.1 ? 0.6 * height / falling : 0.9, 0.3, 0.9);

    /// <summary>
    /// Dónde está respecto de tu silla cuando pasó la parte [k] (0–1) del camino: atrás
    /// (x), al costado (y) y abajo (z), en u. Arranca rápida y llega sin golpe.
    /// </summary>
    public static (double Back, double Side, double Down) At(double k, double size, double height)
    {
        double left = System.Math.Pow(1 - D.Clamp(k, 0.0, 1.0), 2);
        double down = System.Math.Min(7.0, System.Math.Max(0.0, height - 2.0 - size));
        return ((12.0 + 2 * size) * left, 3.5 * left * (1 - left) * 2, down * left);
    }
}
