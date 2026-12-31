#nullable disable
namespace Worldloom.Features.Flight.Domain;

/// <summary>
/// Picar mirando (`mount.md` §23): en 1.ª persona sobre una montura que vuela,
/// mirar abajo baja la nariz. Un poco abajo todavía es mirar el paisaje.
/// </summary>
public static class DiveLook
{
    /// <summary>Desde qué ángulo bajo el horizonte pica, y desde cuál la nariz va justo adonde miras (rad).</summary>
    public const double From = 0.4, Full = 0.9;

    /// <summary>Adónde va la nariz (rad bajo el horizonte, 0: no pica) mirando [down] rad abajo.</summary>
    public static double Of(double down)
    {
        if (down <= From) return 0;
        var k = System.Math.Clamp((down - From) / (Full - From), 0, 1);
        return down * k * k * (3 - 2 * k);
    }
}
