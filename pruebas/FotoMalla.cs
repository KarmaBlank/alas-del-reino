#nullable disable
using V = System.Numerics.Vector3;
namespace Worldloom.Test;

/// <summary>Dibuja mallas de picado en un `.ppm`, sin abrir el juego: para mirar formas.</summary>
public sealed class FotoMalla(int n, Vector3 up, Vector3 h, Vector3 s)
{
    const int W = 900, H = 700;
    readonly int _n = n; Vector3 _up = up, _h = h, _s = s;
    public void Mira(Vector3 up, Vector3 h, Vector3 s) => (_up, _h, _s) = (up, h, s);
    readonly byte[] img = new byte[W * n * H * 3];
    static V N(Vector3 v) => new((float)v.X, (float)v.Y, (float)v.Z);

    public void Toma(int which, System.Collections.Generic.IEnumerable<DigChunkMesh> meshes, Vector3 eye, Vector3 to)
    {
        int ox = which * W;
        var f = (to - eye).Normalized(); var r = f.Cross(_up).Normalized(); var u2 = r.Cross(f); var z = new float[W * H]; System.Array.Fill(z, 1e9f);
        V F = N(f), R = N(r), U = N(u2), sun = V.Normalize(N(_up) * 1.2f + N(_s) * .7f + N(_h) * .3f);
        foreach (var m in meshes)
        {
            var o = N(m.Origin - eye);
            V P(uint i) => new V(m.Positions[i * 3], m.Positions[i * 3 + 1], m.Positions[i * 3 + 2]) + o;
            for (int i = 0; i < m.Indices.Length; i += 3)
            {
                uint ia = m.Indices[i], ib = m.Indices[i + 1], ic = m.Indices[i + 2]; V a = P(ia), bb = P(ib), c = P(ic);
                float za = V.Dot(a, F), zb = V.Dot(bb, F), zc = V.Dot(c, F); if (za < .1f || zb < .1f || zc < .1f) continue;
                float k = W * .55f; float X(V p, float d) => W / 2 + V.Dot(p, R) / d * k; float Y(V p, float d) => H / 2 - V.Dot(p, U) / d * k;
                float ax = X(a, za), ay = Y(a, za), bx = X(bb, zb), by = Y(bb, zb), cx = X(c, zc), cy = Y(c, zc);
                float area = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax); if (System.MathF.Abs(area) < 1e-6f) continue;
                int x0 = (int)System.Math.Max(0, System.Math.Min(ax, System.Math.Min(bx, cx))), x1 = (int)System.Math.Min(W - 1, System.Math.Max(ax, System.Math.Max(bx, cx)) + 1), y0 = (int)System.Math.Max(0, System.Math.Min(ay, System.Math.Min(by, cy))), y1 = (int)System.Math.Min(H - 1, System.Math.Max(ay, System.Math.Max(by, cy)) + 1);
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                {
                    float w1 = ((x - ax) * (cy - ay) - (y - ay) * (cx - ax)) / area, w2 = ((bx - ax) * (y - ay) - (by - ay) * (x - ax)) / area, w0 = 1 - w1 - w2;
                    if (w0 < 0 || w1 < 0 || w2 < 0) continue;
                    float d = 1 / (w0 / za + w1 / zb + w2 / zc); if (d >= z[y * W + x]) continue; z[y * W + x] = d;
                    V n = V.Normalize(w0 * new V(m.Normals[ia * 3], m.Normals[ia * 3 + 1], m.Normals[ia * 3 + 2]) + w1 * new V(m.Normals[ib * 3], m.Normals[ib * 3 + 1], m.Normals[ib * 3 + 2]) + w2 * new V(m.Normals[ic * 3], m.Normals[ic * 3 + 1], m.Normals[ic * 3 + 2]));
                    float lit = .3f + .25f * (V.Dot(n, N(_up)) * .5f + .5f) + .75f * System.MathF.Max(0, V.Dot(n, sun));
                    for (int q = 0; q < 3; q++) img[(y * W * _n + ox + x) * 3 + q] = (byte)System.Math.Clamp(255 * System.MathF.Pow(lit * (w0 * m.Colors[ia * 4 + q] + w1 * m.Colors[ib * 4 + q] + w2 * m.Colors[ic * 4 + q]), .4545f), 0, 255);
                }
            }
        }
    }

    public void Guardar(string file)
    {
        using var fs = System.IO.File.Create(file); fs.Write(System.Text.Encoding.ASCII.GetBytes($"P6 {W * _n} {H} 255\n")); fs.Write(img);
    }
}
