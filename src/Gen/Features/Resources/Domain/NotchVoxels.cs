// Traducido de features/resources/domain/notch_voxels.dart.
#nullable disable
namespace Worldloom.Features.Resources.Domain;


/// <summary>
/// La franja de voxels del corte (`primera_persona.md` §5.3): un anillo de
/// cubitos en el tronco a la altura del tajo, [around] alrededor × [rows]
/// de alto × [layers] de hondo. Con cada golpe faltan más, siempre desde
/// el lado golpeado y de afuera hacia adentro; al último queda la bisagra
/// del lado opuesto. Determinista por id del árbol. Dart puro.
/// </summary>
public static partial class NotchVoxels
{
    public const long Around = 12;
    public const long Rows = 3;
    public const long Layers = 2;
    public const long Count = 72;

    public static long Index(long a, long row, long layer)
    {
        return (layer * Rows + row) * Around + a;
    }

    public static long AroundOf(long i)
    {
        return D.Mod(i, Around);
    }

    public static long RowOf(long i)
    {
        return D.Mod((D.DivInt(i, Around)), Rows);
    }

    /// <summary>0 la capa de afuera (corteza), 1 la de adentro (madera).</summary>
    public static long LayerOf(long i)
    {
        return D.DivInt(i, (Around * Rows));
    }

    /// <summary>Ángulo del cubito alrededor del tronco (rad), como `angleAround`.</summary>
    public static double AngleOf(long i)
    {
        return (AroundOf(i) * 2 * System.Math.PI) / Around;
    }

    /// <summary>
    /// Qué tan tarde se va el cubito [i] con el corte del lado [side]: 0
    /// el primero; la bisagra (lado opuesto, adentro) pasa de 1.
    /// </summary>
    public static double Order(long i, double side, long seed)
    {
        double d = D.Mod(System.Math.Abs((AngleOf(i) - side)), (2L * System.Math.PI));
        if (d > System.Math.PI)
        {
            d = 2L * System.Math.PI - d;
        }
        long row = System.Math.Abs((RowOf(i) - 1));
        return (d / System.Math.PI) + 0.3 * LayerOf(i) + 0.08 * row + 0.1 * _jitter(seed, i);
    }

    /// <summary>Falta el cubito [i] con hondura [depth] (0..1) desde [side].</summary>
    public static bool Missing(long i, double depth, double side, long seed)
    {
        return depth > 0L && Order(i, side, seed) < depth;
    }

    public static long MissingCount(double depth, double side, long seed)
    {
        long n = 0;
        for (long i = 0; i < Count; i++)
        {
            if (Missing(i, depth, side, seed))
            {
                n++;
            }
        }
        return n;
    }

    /// <summary>Ruido 0..1 por árbol y cubito (el mismo en todas las PCs).</summary>
    public static double _jitter(long seed, long i)
    {
        long h = (seed * 0x9E3779B1L + i * 0x85EBCA77L) & 0xffffffffL;
        h ^= D.Shr(h, 15);
        h = (h * 0x2C1B3C6D) & 0xffffffffL;
        h ^= D.Shr(h, 12);
        return (double)(h & 0xffff) / 0xffff;
    }
}
