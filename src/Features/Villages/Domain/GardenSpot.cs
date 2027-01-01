#nullable disable
using Worldloom.Features.Farm.Domain;
using M = System.Math;
namespace Worldloom.Features.Villages.Domain;

/// <summary>
/// Dónde siembra un pueblo (`granja.md` §4.8): en tierra que también tú podrías arar. Si el lugar
/// que salió está en cuesta, busca uno cerca; no gasta azar, así no se corre nada más del pueblo.
/// </summary>
public static class GardenSpot
{
    const double C = BaseRules.Cell;

    /// <summary>Cuántas celdas de la huerta se pueden arar ahí.</summary>
    public static int Arable(double u, double v, double yaw, double width, double depth, System.Func<double, double, double> ground, int enough = int.MaxValue)
    {
        int wide = (int)M.Max(1, M.Floor(width / C)), deep = (int)M.Max(1, M.Floor(depth / C)), n = 0;
        double cy = M.Cos(yaw), sy = M.Sin(yaw);
        var h = new double[wide + 1, deep + 1];
        for (int i = 0; i <= wide; i++)
            for (int j = 0; j <= deep; j++)
            {
                double x = (i - wide / 2.0) * C, z = (j - deep / 2.0) * C;
                h[i, j] = ground(u + z * cy - x * sy, v + z * sy + x * cy);
            }
        for (int i = 0; i < wide; i++)
            for (int j = 0; j < deep; j++)
                if (!PlotRules.TooSteep(h[i, j], h[i + 1, j], h[i, j + 1], h[i + 1, j + 1])) n++;
        return n;
    }

    /// <summary>[b], o la misma huerta en el mejor lugar cercano. [free]: si ahí cabe algo de ese radio.</summary>
    public static Building Seat(Building b, double k, System.Func<double, double, double> ground, System.Func<double, double, bool> wet, System.Func<double, double, double, bool> free)
    {
        int all = (int)(M.Floor(b.Width / C) * M.Floor(b.Depth / C));
        int best = Arable(b.U, b.V, b.Yaw, b.Width, b.Depth, ground);
        if (best >= all) return b;
        double turn = M.Atan2(b.V, b.U), r0 = M.Sqrt(b.Width * b.Width + b.Depth * b.Depth) / 2;
        var o = b;
        for (int ring = 0; ring < 6 && best < all; ring++)
            for (int a = 0; a < 20 && best < all; a++)
            {
                double ang = turn + (a + 1) / 2 * (a % 2 == 0 ? 1 : -1) * M.PI / 10, r = (3.4 + ring * 0.7) * k;
                double u = M.Cos(ang) * r, v = M.Sin(ang) * r, yaw = M.Atan2(-v, -u);
                // Barato primero: la cuesta del medio.
                double at = ground(u, v), gu = ground(u + C, v) - at, gv = ground(u, v + C) - at;
                if (M.Sqrt(gu * gu + gv * gv) / C > M.Tan(PlotRules.MaxSlope) || !free(u, v, r0) || wet(u, v)) continue;
                int n = Arable(u, v, yaw, b.Width, b.Depth, ground);
                if (n <= best) continue;
                // Apoyada en todo su borde y en seco, como cualquier edificio (§14.11).
                double lo = at, hi = at, cy = M.Cos(yaw), sy = M.Sin(yaw);
                bool dry = true;
                for (int p = -1; p <= 1; p++)
                    for (int q = -1; q <= 1; q++)
                    {
                        double f = p * (b.Depth / 2 + 0.05 * k), x = q * (b.Width / 2 + 0.05 * k), pu = u + f * cy - x * sy, pv = v + f * sy + x * cy;
                        dry &= !wet(pu, pv);
                        double g = ground(pu, pv);
                        lo = M.Min(lo, g); hi = M.Max(hi, g);
                    }
                if (!dry) continue;
                best = n;
                o = new Building(b.Kind, u, v, yaw, b.Width, b.Depth, b.Height, lo - 0.3 * k, hi + 0.05 * k, b.Windows, b.Color);
            }
        return o;
    }
}
