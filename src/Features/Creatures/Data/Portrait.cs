#nullable disable
namespace Worldloom.Features.Creatures.Data;

/// <summary>
/// El retrato de una criatura (`inventario.md` §2.3): su misma malla en reposo,
/// de tres cuartos, pintada en memoria con luz de arriba. Sin placa: se hace una
/// vez, en otro hilo.
/// </summary>
public static class Portrait
{
    /// <summary>Lado del retrato y puntos por lado de cada punto (bordes suaves).</summary>
    public const int Side = 160, Fine = 3;

    /// <summary>Un montón de triángulos: 9 números por vértice (posición, normal, color).</summary>
    public sealed class Soup
    {
        public readonly System.Collections.Generic.List<float> V = [];
        public void Add(Vector3 p, Vector3 n, double r, double g, double b)
        {
            V.Add((float)p.X); V.Add((float)p.Y); V.Add((float)p.Z);
            V.Add((float)n.X); V.Add((float)n.Y); V.Add((float)n.Z);
            V.Add((float)r); V.Add((float)g); V.Add((float)b);
        }
    }

    public static byte[] Of(CreatureGenome g) => Draw(SoupOf(g));

    /// <summary>Su malla en reposo: mira hacia +Z.</summary>
    public static Soup SoupOf(CreatureGenome g)
    {
        var m = new CreatureMesh(g, reduced: true);
        var s = new Soup();
        foreach (var (v, idx) in new[] { (m.Main.Interleaved(), m.Main.Indices()), (m.Glow.Interleaved(), m.Glow.Indices()) })
            foreach (var i in idx)
            {
                long o = System.Convert.ToInt64(i) * 26;
                s.Add(Vector3.Create(v[o], v[o + 1], v[o + 2]), Vector3.Create(v[o + 3], v[o + 4], v[o + 5]), v[o + 10], v[o + 11], v[o + 12]);
            }
        return s;
    }

    public static byte[] Of(BirdGenome g)
    {
        var m = new BirdMesh(g);
        var s = new Soup();
        void Part(BirdPart part, Matrix4 parent, Vector3 pivot = null, Quaternion turn = null)
        {
            var at = parent.Multiplied(Matrix4.Compose(pivot ?? part.Pivot, turn ?? part.Rest, Vector3.Create(1, 1, 1)));
            foreach (var a in new[] { part.Main, part.Glow })
                foreach (var i in a._i)
                {
                    var p = at.Transformed3(Vector3.Create(a._p[i * 3], a._p[i * 3 + 1], a._p[i * 3 + 2]));
                    var n = at.Rotated3(Vector3.Create(a._n[i * 3], a._n[i * 3 + 1], a._n[i * 3 + 2]));
                    s.Add(p, n, a._c[i * 4], a._c[i * 4 + 1], a._c[i * 4 + 2]);
                }
        }
        var id = Matrix4.Identity();
        Part(m.Body, id);
        Part(m.Neck, id);
        Part(m.Head, Matrix4.Compose(m.Neck.Pivot, m.Neck.Rest, Vector3.Create(1, 1, 1)), m.HeadPivot);
        Part(m.Tail, id);
        for (int k = 0; k < 2; k++)
        {
            // Las alas en alto, para que no tapen el cuerpo.
            var up = Quaternion.AxisAngle(Vector3.Create(0, 0, 1), k == 0 ? -0.9 : 0.9);
            Part(m.Arms[k], id, null, up);
            Part(m.Hands[k], Matrix4.Compose(m.Arms[k].Pivot, up, Vector3.Create(1, 1, 1)));
            Part(m.Legs[k], id);
        }
        return Draw(s);
    }

    /// <summary>Pinta la sopa desde [a] rad hacia un costado y [e] hacia arriba (de tres cuartos), en [w]×[h] puntos. Color RGBA, con el fondo vacío.</summary>
    public static byte[] Draw(Soup soup, int w = Side, int h = Side, double a = 0.96, double e = 0.22)
    {
        var v = soup.V;
        int n = v.Count / 9, big = w * Fine, tall = h * Fine;
        var right = Vector3.Create(System.Math.Cos(a), 0, -System.Math.Sin(a));
        var back = Vector3.Create(System.Math.Sin(a) * System.Math.Cos(e), System.Math.Sin(e), System.Math.Cos(a) * System.Math.Cos(e));
        var up = back.Cross(right);
        var light = Vector3.Create(0.35, 0.8, 0.5).Normalized();
        var x = new double[n]; var y = new double[n]; var z = new double[n];
        double x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9;
        for (int i = 0; i < n; i++)
        {
            double px = v[i * 9], py = v[i * 9 + 1], pz = v[i * 9 + 2];
            x[i] = px * right.X + py * right.Y + pz * right.Z;
            y[i] = px * up.X + py * up.Y + pz * up.Z;
            z[i] = px * back.X + py * back.Y + pz * back.Z;
            x0 = System.Math.Min(x0, x[i]); x1 = System.Math.Max(x1, x[i]);
            y0 = System.Math.Min(y0, y[i]); y1 = System.Math.Max(y1, y[i]);
        }
        double k = 0.94 * System.Math.Min(big / System.Math.Max(1e-6, x1 - x0), tall / System.Math.Max(1e-6, y1 - y0)), cx = (x0 + x1) / 2, cy = (y0 + y1) / 2;
        var depth = new float[big * tall];
        System.Array.Fill(depth, float.NegativeInfinity);
        var col = new float[big * tall * 3];
        for (int t = 0; t + 2 < n; t += 3)
        {
            double ax = (x[t] - cx) * k + big / 2.0, ay = tall / 2.0 - (y[t] - cy) * k;
            double bx = (x[t + 1] - cx) * k + big / 2.0, by = tall / 2.0 - (y[t + 1] - cy) * k;
            double qx = (x[t + 2] - cx) * k + big / 2.0, qy = tall / 2.0 - (y[t + 2] - cy) * k;
            double area = (bx - ax) * (qy - ay) - (by - ay) * (qx - ax);
            if (System.Math.Abs(area) < 1e-9) continue;
            int left = System.Math.Max(0, (int)System.Math.Min(ax, System.Math.Min(bx, qx))), top = System.Math.Max(0, (int)System.Math.Min(ay, System.Math.Min(by, qy)));
            int rgt = System.Math.Min(big - 1, (int)System.Math.Max(ax, System.Math.Max(bx, qx))), bot = System.Math.Min(tall - 1, (int)System.Math.Max(ay, System.Math.Max(by, qy)));
            for (int py = top; py <= bot; py++)
                for (int px = left; px <= rgt; px++)
                {
                    double sx = px + 0.5, sy = py + 0.5;
                    double wb = ((sx - ax) * (qy - ay) - (sy - ay) * (qx - ax)) / area;
                    double wc = ((bx - ax) * (sy - ay) - (by - ay) * (sx - ax)) / area;
                    double wa = 1 - wb - wc;
                    if (wa < 0 || wb < 0 || wc < 0) continue;
                    float d = (float)(wa * z[t] + wb * z[t + 1] + wc * z[t + 2]);
                    int at = py * big + px;
                    if (d <= depth[at]) continue;
                    depth[at] = d;
                    double Mix(int c) => wa * v[t * 9 + c] + wb * v[(t + 1) * 9 + c] + wc * v[(t + 2) * 9 + c];
                    // La luz en tres tonos, como en el mundo.
                    double nl = Mix(3) * light.X + Mix(4) * light.Y + Mix(5) * light.Z;
                    double lit = 0.62 + 0.24 * Step(nl, -0.05) + 0.22 * Step(nl, 0.45);
                    for (int c = 0; c < 3; c++) col[at * 3 + c] = (float)System.Math.Min(1, Mix(6 + c) * lit);
                }
        }
        var o = new byte[w * h * 4];
        for (int py = 0; py < h; py++)
            for (int px = 0; px < w; px++)
            {
                double r = 0, g = 0, b = 0; int hit = 0;
                for (int j = 0; j < Fine; j++)
                    for (int i = 0; i < Fine; i++)
                    {
                        int at = (py * Fine + j) * big + px * Fine + i;
                        if (float.IsNegativeInfinity(depth[at])) continue;
                        hit++; r += col[at * 3]; g += col[at * 3 + 1]; b += col[at * 3 + 2];
                    }
                if (hit == 0) continue;
                int q = (py * w + px) * 4;
                o[q] = (byte)(255 * r / hit); o[q + 1] = (byte)(255 * g / hit); o[q + 2] = (byte)(255 * b / hit);
                o[q + 3] = (byte)(255 * hit / (Fine * Fine));
            }
        return o;
    }

    static double Step(double x, double at) { var t = System.Math.Clamp((x - at + 0.12) / 0.24, 0, 1); return t * t * (3 - 2 * t); }
}
