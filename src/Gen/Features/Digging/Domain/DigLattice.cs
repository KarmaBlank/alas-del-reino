// Traducido de features/digging/domain/dig_lattice.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>
/// La retícula del parche fino del terreno (`picar.md` §2, §5): los
/// vértices de los parches más finos caen cada [uvStep] en (u, v) de cada
/// cara, y cada celda se parte en dos triángulos por la diagonal
/// (1, 0)–(0, 1) (como `buildTerrainPatch`). La superficie natural del
/// picado es la interpolación en esos triángulos: así lo re-mallado calza
/// con lo que se ve. Dart puro.
/// </summary>
public partial class DigLattice
{
    /// <summary>Celdas por lado de cara.</summary>
    public readonly long Steps;

    /// <summary>
    /// [maxLevel] y [patchResolution] de `PlanetConfig`: el parche más fino
    /// tiene `2^maxLevel · patchResolution` celdas por lado de cara.
    /// </summary>
    public DigLattice(long maxLevel, long patchResolution)
    {
        this.Steps = (D.Shl(1L, maxLevel)) * patchResolution;
    }

    public double UvStep
    {
        get => (double)2 / Steps;
    }

    /// <summary>La coordenada u del vértice [a].</summary>
    public double UOf(long a)
    {
        return (-1L) + a * UvStep;
    }

    /// <summary>La celda que contiene [u] y la fracción adentro (0..1).</summary>
    public (long, double) Locate(double u)
    {
        double x = (u + 1L) / UvStep;
        long a = System.Math.Min(Steps - 1, System.Math.Max(0L, D.Floor(x)));
        return (a, x - a);
    }

    /// <summary>
    /// El valor en (s, t) de la celda con esquinas [h00] (0,0), [h10] (1,0),
    /// [h01] (0,1) y [h11] (1,1), en sus dos triángulos.
    /// </summary>
    public static double Interp(double h00, double h10, double h01, double h11, double s, double t)
    {
        if (s + t <= 1L)
        {
            return h00 + s * (h10 - h00) + t * (h01 - h00);
        }
        return h11 + (1L - s) * (h01 - h11) + (1L - t) * (h10 - h11);
    }

    /// <summary>
    /// Pesos de las cuatro esquinas (00, 10, 01, 11) en (s, t): los de
    /// [interp] (para mezclar colores).
    /// </summary>
    public static (double, double, double, double) Weights(double s, double t)
    {
        if (s + t <= 1L)
        {
            return (1L - s - t, s, t, 0.0);
        }
        return (0.0, 1L - t, 1L - s, s + t - 1L);
    }
}
