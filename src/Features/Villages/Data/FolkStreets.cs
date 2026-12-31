#nullable disable
using Worldloom.Features.Villages.Domain;
using M = System.Math;
namespace Worldloom.Features.Villages.Data;

/// <summary>
/// La superficie de las calles de un pueblo (`aldeas_y_liga.md` §19.6): una
/// sola para todas, así en los cruces no queda escalón.
/// </summary>
public sealed class FolkStreets
{
    readonly List<(double Au, double Av, double Bu, double Bv, float[] Ground, int At)> _segs = [];
    readonly double _half, _k;

    const int Across = Domain.Village.StreetAcross;

    /// <summary>El suelo en ese punto de la fila que empieza en [at]; [e], de −1 a 1 a lo ancho.</summary>
    static double Row(float[] g, int at, double e)
    {
        double x = M.Clamp((e + 1) / 2 * (Across - 1), 0, Across - 1);
        var i = M.Min((int)x, Across - 2);
        return g[at + i] + (g[at + i + 1] - g[at + i]) * (x - i);
    }

    public FolkStreets(Domain.Village v)
    {
        _half = v.StreetWidth / 2;
        _k = v.Scale;
        for (var n = 0; n < v.Streets.Length; n++)
        {
            var l = v.Streets[n];
            for (var i = 0; i + 5 < l.Length; i += 3) _segs.Add((l[i], l[i + 1], l[i + 3], l[i + 4], v.StreetGround[n], i / 3 * Across));
        }
    }

    /// <summary>Altura de la calle en (u, v), y qué tan al borde está (0 centro, 1 orilla).</summary>
    public (double H, double Edge) At(double u, double v)
    {
        double sum = 0, all = 0, edge = 1;
        foreach (var s in _segs)
        {
            double du = s.Bu - s.Au, dv = s.Bv - s.Av, l2 = du * du + dv * dv;
            if (l2 < 1e-9) continue;
            double t = M.Clamp(((u - s.Au) * du + (v - s.Av) * dv) / l2, 0, 1), x = u - s.Au - du * t, y = v - s.Av - dv * t, d2 = x * x + y * y;
            if (d2 > _half * _half * 1.0001) continue;
            double e = M.Sqrt(d2) / _half, side = (y * du - x * dv) / M.Sqrt(l2) / _half;
            double a = Row(s.Ground, s.At, side), b = Row(s.Ground, s.At + Across, side), h = a + (b - a) * t + 0.04 * _k;
            // Cada calle pesa menos hacia su orilla: en un cruce se pasa de una
            // altura a la otra sin escalón.
            double w = (1.001 - e) * (1.001 - e);
            sum += h * w;
            all += w;
            edge = M.Min(edge, e);
        }
        // La orilla cae hacia el pasto; el paso marca dos huellas.
        return (sum / all - M.Max(0, (edge - 0.78) / 0.22) * 0.1 * _k - 0.012 * _k * M.Exp(-M.Pow((edge - 0.45) / 0.14, 2)), edge);
    }
}

public partial class VillageMeshBuilder
{
    static double Speck(double u, double v)
    {
        var n = (uint)((int)M.Floor(u * 2.7) * 73856093 ^ (int)M.Floor(v * 2.7) * 19349663);
        n = (n ^ n >> 13) * 1274126177u;
        return ((n ^ n >> 16) & 1023) / 1023.0;
    }

    /// <summary>Las calles: tierra pisada con dos huellas, orilla que baja al pasto y piedras sueltas.</summary>
    void Streets(Domain.Village v, Culture c, System.Func<VillageMeshBuilderBuilder> next)
    {
        if (v.Streets.IsEmpty || v.StreetWidth <= 0) return;
        var top = Mix(Hex(0xb49c78), Hex(c.Trim), 0.15);
        Vector3 soil = Mix(top, Hex(0x6e5a44), 0.5), stone = Hex(0x9a948a);
        var road = new FolkStreets(v);
        double half = v.StreetWidth / 2, k = v.Scale;
        double[] cross = [-1, -0.78, -0.45, 0, 0.45, 0.78, 1];
        foreach (var line in v.Streets)
        {
            for (var i = 0; i + 5 < line.Length; i += 3)
            {
                double au = line[i], av = line[i + 1], du = line[i + 3] - au, dv = line[i + 4] - av, len = M.Sqrt(du * du + dv * dv);
                if (len < 1e-6) continue;
                var o = next();
                o.Begin(new Frame(v.Direction * PlanetRadius, v.Basis.Item1, v.Basis.Item2, v.Direction, k: k, h0: 0), Surf.Dirt);
                double su = -dv / len * half, sv = du / len * half;
                (double U, double V, double H, double E) P(int step, int x)
                {
                    double t = step / 2.0, u = au + du * t, w = av + dv * t, e = cross[x];
                    if (M.Abs(e) == 1) e *= 0.99 - 0.09 * Speck(u + x * 3, w - x);
                    u += su * e; w += sv * e;
                    var (h, edge) = road.At(u, w);
                    return (u, w, h, edge);
                }
                Vector3 W((double U, double V, double H, double E) p, double down = 0) => v.At(p.U, p.V, PlanetRadius) * (PlanetRadius + p.H - down);
                var up = v.At(au + du / 2, av + dv / 2, PlanetRadius);
                for (var s = 0; s < 2; s++)
                {
                    for (var x = 0; x + 1 < cross.Length; x++)
                    {
                        var (a, b, d, e) = (P(s, x), P(s, x + 1), P(s + 1, x), P(s + 1, x + 1));
                        double mu = (a.U + e.U) / 2, mv = (a.V + e.V) / 2, rim = M.Clamp(((a.E + b.E + d.E + e.E) / 4 - 0.6) / 0.35, 0, 1);
                        var col = Mix(top, soil, rim * 0.7) * (0.965 + 0.06 * Speck(mu, mv));
                        o.Face(DartList<Vector3>.Of(new[] { W(a), W(b), W(e) }), up, col);
                        o.Face(DartList<Vector3>.Of(new[] { W(a), W(e), W(d) }), up, col);
                    }
                    foreach (var x in new[] { 0, cross.Length - 1 })
                    {
                        var (a, b) = (P(s, x), P(s + 1, x));
                        // Dentro de otra calle no hay orilla.
                        if (a.E < 0.8 && b.E < 0.8) continue;
                        var side = v.At(au + su * 9, av + sv * 9, PlanetRadius) - v.At(au, av, PlanetRadius);
                        o.Face(DartList<Vector3>.Of(new[] { W(a), W(b), W(b, 0.5 * k), W(a, 0.5 * k) }), x == 0 ? -side : side, soil);
                        double luck = Speck(a.U * 1.7 + 5, a.V * 1.7 - 9);
                        if (luck > 0.4 || a.E < 0.85) continue;
                        var at = W(a, 0.03 * k);
                        var f = v.At(au + du, av + dv, PlanetRadius) - v.At(au, av, PlanetRadius);
                        f = f - up * f.Dot(up);
                        f.Normalize();
                        var r = up.Cross(f);
                        r.Normalize();
                        double size = 0.03 + 0.1 * luck;
                        o.Lathe(new Frame(at, f, r, up, k: k), 0, 0, [(size, 0), (size * 0.85, size * 0.6), (0, size * 0.85)], 5, stone * (0.85 + luck * 0.5), turn: luck * 9);
                    }
                }
            }
        }
    }

    /// <summary>
    /// El empedrado de la plaza del pozo: media celda por losa, cada una
    /// inclinada con su suelo, así en ladera no se entierra ni sale del piso.
    /// </summary>
    void Paving(Domain.Village v, Culture c, VillageMeshBuilderBuilder o)
    {
        if (v.PlazaGround is not { } g) return;
        const int side = Domain.Village.PlazaSide, mid = side / 2;
        const double step = FolkHouses.C / 2, gap = 0.018, thick = 0.12;
        var road = new FolkStreets(v);
        o.Begin(new Frame(v.Direction * PlanetRadius, v.Basis.Item1, v.Basis.Item2, v.Direction, h0: 0), Surf.Stone);
        double High(int i, int j)
        {
            var on = road.At((i - mid) * step, (j - mid) * step).H;
            return M.Max(g[i * side + j] + 0.05, double.IsNaN(on) ? double.NegativeInfinity : on + 0.03);
        }
        var stone = Mix(Hex(0xb0a898), Hex(c.Wall), 0.25);
        for (var i = 0; i < side - 1; i++)
        {
            for (var j = 0; j < side - 1; j++)
            {
                // Ahí va el pozo.
                if (i / 2 == 2 && j / 2 == 2) continue;
                double u0 = (i - mid) * step, v0 = (j - mid) * step, luck = Speck(i * 3.1 + 7, j * 2.3 - 4);
                double a = High(i, j), b = High(i + 1, j), d = High(i + 1, j + 1), e = High(i, j + 1);
                Vector3 P(double x, double y, double down)
                {
                    var h = (a * (1 - x) + b * x) * (1 - y) + (e * (1 - x) + d * x) * y;
                    double u = u0 + gap + x * (step - 2 * gap), w = v0 + gap + y * (step - 2 * gap);
                    return v.At(u, w, PlanetRadius) * (PlanetRadius + h - down + 0.012 * luck);
                }
                var up = v.At(u0 + step / 2, v0 + step / 2, PlanetRadius);
                var col = stone * (0.88 + 0.16 * luck);
                var top = new[] { P(0, 0, 0), P(1, 0, 0), P(1, 1, 0), P(0, 1, 0) };
                var low = new[] { P(0, 0, thick), P(1, 0, thick), P(1, 1, thick), P(0, 1, thick) };
                o.Face(DartList<Vector3>.Of(new[] { top[0], top[1], top[2] }), up, col);
                o.Face(DartList<Vector3>.Of(new[] { top[0], top[2], top[3] }), up, col);
                var center = (top[0] + top[2]) * 0.5;
                for (var n = 0; n < 4; n++)
                {
                    var m = (n + 1) % 4;
                    o.Face(DartList<Vector3>.Of(new[] { top[n], top[m], low[m], low[n] }), (top[n] + top[m]) * 0.5 - center, col * 0.8);
                }
            }
        }
    }
}
