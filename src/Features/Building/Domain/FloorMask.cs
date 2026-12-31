#nullable disable
namespace Worldloom.Features.Building.Domain;

/// <summary>
/// Qué suelo tiene una pieza encima y a qué alto (`grass_v2.md`, «Bajo los
/// pisos»): un cuadro de celdas alrededor de una obra. La placa lo lee mata por
/// mata y no dibuja la que atravesaría la pieza.
/// </summary>
public class FloorMask
{
    public const int Cells = 512;
    /// <summary>Lado de una celda (un cuarto del piso) y de todo el cuadro.</summary>
    public const double Cell = BaseRules.Cell / 4;
    public const double Span = Cells * Cell;
    /// <summary>Más alto que esto no lo toca ninguna mata.</summary>
    public const double Tallest = 1.2;
    /// <summary>Enterrada más que esto, la hierba crece por encima.</summary>
    public const double Buried = 0.15;
    /// <summary>Lo que se corta de más alrededor de la pieza.</summary>
    public const double Margin = 0.06;

    /// <summary>0: libre; si no, el hueco bajo la pieza (1: ras del suelo; 255: <see cref="Tallest"/>).</summary>
    public readonly byte[] Map = new byte[Cells * Cells];

    /// <summary>Las piezas que tapan el suelo: pisos, bloques, escaleras y caminos.</summary>
    public static bool Covers(PieceDef d) => d.Snap == Snap.Cell && d.Layer != CellLayer.Roof;

    public static byte Encode(double gap) => (byte)(1 + System.Math.Round(System.Math.Clamp(gap / Tallest, 0, 1) * 254));
    public static double Decode(byte v) => v == 0 ? double.PositiveInfinity : (v - 1) / 254.0 * Tallest;

    public void Clear() => System.Array.Clear(Map);

    /// <summary>
    /// Marca una pieza: su centro y sus dos medios lados en el plano del cuadro, y
    /// el hueco bajo cada esquina (−−, +−, −+, ++).
    /// </summary>
    public void Paint(double x, double z, (double X, double Z) a, (double X, double Z) b, double[] gaps)
    {
        double half = System.Math.Sqrt(a.X * a.X + a.Z * a.Z), side = System.Math.Sqrt(b.X * b.X + b.Z * b.Z), grow = 1 + Margin / half;
        double r = (System.Math.Abs(a.X) + System.Math.Abs(b.X)) * grow, q = (System.Math.Abs(a.Z) + System.Math.Abs(b.Z)) * grow;
        int i0 = At(x - r), i1 = At(x + r), j0 = At(z - q), j1 = At(z + q);
        for (int j = System.Math.Max(j0, 0); j <= j1 && j < Cells; j++)
        {
            for (int i = System.Math.Max(i0, 0); i <= i1 && i < Cells; i++)
            {
                double dx = (i + 0.5) * Cell - Span / 2 - x, dz = (j + 0.5) * Cell - Span / 2 - z;
                double u = (dx * a.X + dz * a.Z) / (half * half), v = (dx * b.X + dz * b.Z) / (side * side);
                if (System.Math.Abs(u) > grow || System.Math.Abs(v) > grow) continue;
                double s = System.Math.Clamp(u * 0.5 + 0.5, 0, 1), t = System.Math.Clamp(v * 0.5 + 0.5, 0, 1);
                double gap = (gaps[0] * (1 - s) + gaps[1] * s) * (1 - t) + (gaps[2] * (1 - s) + gaps[3] * s) * t;
                if (gap < -Buried || gap >= Tallest) continue;
                ref byte m = ref Map[j * Cells + i];
                byte e = Encode(gap);
                if (m == 0 || e < m) m = e;
            }
        }
    }

    public static int At(double v) => (int)System.Math.Floor((v + Span / 2) / Cell);
    /// <summary>El hueco sobre el suelo en (x, z); infinito si no hay pieza.</summary>
    public double GapAt(double x, double z)
    {
        int i = At(x), j = At(z);
        return i < 0 || j < 0 || i >= Cells || j >= Cells ? double.PositiveInfinity : Decode(Map[j * Cells + i]);
    }
}
