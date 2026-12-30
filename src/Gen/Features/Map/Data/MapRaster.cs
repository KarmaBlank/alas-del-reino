// Traducido de features/map/data/map_raster.dart.
#nullable disable
namespace Worldloom.Features.Map.Data;


/// <summary>
/// Dibuja lo cartografiado como píxeles RGBA (`mapa_y_marcas.md` §3.3–3.4,
/// §4): un cuadrado de [size]² centrado en la proyección [p], con
/// [range] u del centro al borde. Lo blanco es papel; el borde de lo
/// cartografiado se corre suave (≈1 celda), como acuarela.
/// </summary>
public static partial class MapRaster
{

    public static byte[] Render(MapGrid grid, MapProjection p, long size, double range)
    {
        long n = size * size;
        uint[] colors = new uint[n];
        float[] mask = new float[n];
        double half = (double)size / 2;
        double perPx = range / half;
        // Cerca (≤ 0,1 rad) basta el plano tangente: p ≈ arriba + derecha·x/R
        // + norte·y/R (gnomónica, error < 0,1 %); más lejos, la exacta.
        bool small = (range / p.Radius) < 0.1;
        var up = p.Up;
        var e = p.East;
        var no = p.North;
        double inv = 1L / p.Radius;
        for (long py = 0; py < size; py++)
        {
            double y = (half - py - 0.5) * perPx;
            for (long px = 0; px < size; px++)
            {
                double x = (px + 0.5 - half) * perPx;
                double dx = default;
                double dy = default;
                double dz = default;
                if (small)
                {
                    dx = up.X + (e.X * x + no.X * y) * inv;
                    dy = up.Y + (e.Y * x + no.Y * y) * inv;
                    dz = up.Z + (e.Z * x + no.Z * y) * inv;
                }
                else
                {
                    var d = p.ToSphere(x, y);
                    dx = d.X;
                    dy = d.Y;
                    dz = d.Z;
                }
                // Mezcla de las 4 celdas más cercanas (como acuarela, sin
                // bloques): solo las pintadas, con su peso.
                (long Face, double Fi, double Fj) f = MapGrid.CoordsOfXyz(dx, dy, dz);
                double gx = f.Fi - 0.5;
                double gy = f.Fj - 0.5;
                long i0 = D.Floor(gx);
                long j0 = D.Floor(gy);
                double tx = gx - i0;
                double ty = gy - j0;
                double r = 0.0;
                double g = 0.0;
                double b = 0.0;
                double w = 0.0;
                for (long q = 0; q < 4; q++)
                {
                    long ii = D.Clamp((i0 + (q & 1)), 0L, MapGrid.N - 1);
                    long jj = D.Clamp((j0 + (D.Shr(q, 1))), 0L, MapGrid.N - 1);
                    long c = grid.ColorOf((Face: f.Face, I: ii, J: jj));
                    if (c == 0)
                    {
                        continue;
                    }
                    double wq = (((q & 1) == 1) ? tx : 1L - tx) * (((D.Shr(q, 1)) == 1) ? ty : 1L - ty);
                    r += ((D.Shr(c, 16)) & 0xFF) * wq;
                    g += ((D.Shr(c, 8)) & 0xFF) * wq;
                    b += (c & 0xFF) * wq;
                    w += wq;
                }
                long k = py * size + px;
                if (w > 1e-6)
                {
                    colors[k] = (uint)(((0xFF000000L | (D.Shl(D.Round((r / w)), 16))) | (D.Shl(D.Round((g / w)), 8))) | D.Round((b / w)));
                }
                mask[k] = (float)(w);
            }
        }
        // Borde suave: el bit desenfocado ~1 celda.
        double cellPx = (((System.Math.PI / 2L) / MapGrid.N) * p.Radius) / perPx;
        long rad = D.Round(D.Clamp((double)cellPx, 1.0, 4.0));
        float[] soft = _blur(_blur(mask, size, rad, true), size, rad, false);
        byte[] @out = new byte[n * 4];
        (long B, long G, long R) pr = MapColors.Paper;
        for (long k = 0; k < n; k++)
        {
            long c = (long)colors[k];
            // Sin color en el píxel pero dentro del borde suave: el del vecino
            // más cercano no se busca; se queda en papel con un poco de tinta.
            double a = (c == 0) ? 0.0 : D.Clamp((double)(double)soft[k], 0.0, 1.0);
            if (c == 0)
            {
                c = 0xFFD9CDB0L;
            }
            long r = (D.Shr(c, 16)) & 0xFF;
            long g = (D.Shr(c, 8)) & 0xFF;
            long b = c & 0xFF;
            @out[k * 4] = (byte)(D.Round((pr.R + (r - pr.R) * a)));
            @out[k * 4 + 1] = (byte)(D.Round((pr.G + (g - pr.G) * a)));
            @out[k * 4 + 2] = (byte)(D.Round((pr.B + (b - pr.B) * a)));
            @out[k * 4 + 3] = (byte)(255L);
        }
        return @out;
    }

    /// <summary>Caja de [r] píxeles en una dirección (suma corrida).</summary>
    public static float[] _blur(float[] src, long size, long r, bool rows)
    {
        float[] @out = new float[src.Length];
        long w = 2 * r + 1;
        for (long aLoop = 0; aLoop < size; aLoop++)
        {
            long a = aLoop;
            double sum = 0.0;
            long at(long b)
            {
                return rows ? a * size + b : b * size + a;
            }
            for (long b = -r; b <= r; b++)
            {
                sum += (double)src[at(D.Clamp(b, 0L, size - 1))];
            }
            for (long b = 0; b < size; b++)
            {
                @out[at(b)] = (float)(sum / w);
                sum += (double)src[at(D.Clamp((b + r + 1), 0L, size - 1))] - (double)src[at(D.Clamp((b - r), 0L, size - 1))];
            }
        }
        return @out;
    }
}
