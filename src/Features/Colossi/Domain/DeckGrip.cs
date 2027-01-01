#nullable disable
namespace Worldloom.Features.Colossi.Domain;

/// <summary>
/// Cuánto lleva un titán consigo lo que va por encima de su lomo
/// (`colosales.md` §12.6.5): entero cerca, y se suelta de a poco al subir. Así un
/// salto cae donde empezó y quien se va volando no siente un tirón.
/// </summary>
public static class DeckGrip
{
    /// <summary>Lo que tarda en soltarse, por encima de lo que lleva entero (u).</summary>
    public const double Fade = 14.0;

    /// <summary>De 1 (va con él) a 0 (suelto), a <paramref name="over"/> u sobre el lomo.</summary>
    public static double Of(double over, double full)
    {
        double t = System.Math.Clamp((over - full) / Fade, 0.0, 1.0);
        return 1.0 - t * t * (3.0 - 2.0 * t);
    }
}
