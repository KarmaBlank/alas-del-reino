// Traducido de features/flight/domain/stick.dart.
#nullable disable
namespace Worldloom.Features.Flight.Domain;

public static partial class StickLib
{

    /// <summary>
    /// Zona muerta radial de un stick (`flight.md`, control): bajo [dead] es
    /// cero (los sticks gastados derivan) y de ahí a 1 se reescala para que
    /// no haya un salto. Devuelve (x, y) con largo ≤ 1.
    /// </summary>
    public static (double, double) StickDeadzone(double x, double y, double dead = 0.18)
    {
        double len = System.Math.Sqrt(x * x + y * y);
        if (len <= dead)
        {
            return (0.0, 0.0);
        }
        double @out = System.Math.Min(1.0, (len - dead) / (1L - dead));
        return ((x / len) * @out, (y / len) * @out);
    }
}
