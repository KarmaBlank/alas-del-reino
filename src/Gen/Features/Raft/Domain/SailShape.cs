// Traducido de features/raft/domain/sail_shape.dart.
#nullable disable
namespace Worldloom.Features.Raft.Domain;


/// <summary>
/// La vela por fórmula (`balsa_y_viento.md` §4): un paño que cuelga de la
/// verga; el viento lo infla como una parábola en los dos sentidos y una
/// onda corre hacia abajo cuando hay poco aire. Marco: x a lo largo de la
/// verga, y arriba, z hacia donde sopla; el origen, el pie del mástil (u).
/// </summary>
public static partial class SailShape
{
    public const double Top = 1.95;
    public const double Height = 1.35;
    public const double Half = 0.62;
    public const long Columns = 6;
    public const long Rows = 7;

    /// <summary>
    /// El punto en [a] (−1..1 a lo ancho) y [b] (0 la verga, 1 abajo), con
    /// la vela izada [open] (0..1), llena [fill] (0..1) al tiempo [t].
    /// </summary>
    public static Vector3 Point(double a, double b, double open, double fill, double t)
    {
        double drop = b * Height * (0.06 + 0.94 * open);
        double belly = (1L - a * a * 0.75) * System.Math.Sin(System.Math.PI * (0.12 + 0.8 * b));
        double flap = 0.035 * open * (1L - 0.7 * fill) * b * System.Math.Sin(t * 5.5 - b * 5L + a * 1.7);
        // Recogida, queda en un rollo bajo la verga.
        double roll = (1L - open) * 0.045 * System.Math.Sin(b * System.Math.PI * 4L);
        return Vector3.Create(a * Half * (0.86 + 0.14 * b * open), Top - drop, 0.03 + 0.42 * fill * open * belly + flap + roll);
    }
}
