#nullable disable
using V = System.Numerics.Vector3;
namespace Worldloom.Test;

/// <summary>
/// `Pruebas.exe --copas archivo.ppm`: los árboles de hoja vistos desde abajo y
/// de lado, sin abrir el juego (`vegetacion_matematica.md` §3.18). Un sol y un
/// ambiente simples, con la luz que atraviesa la hoja.
/// </summary>
public static class RevisionCopas
{
    public static int Run(string[] a)
    {
        const int W = 520, H = 560;
        var kinds = new[] { PlantKind.Oak, PlantKind.TallForest, PlantKind.Birch, PlantKind.Willow };
        var img = new byte[W * kinds.Length * H * 3 * 3];
        var sun = V.Normalize(new V(0.45f, 0.75f, -0.35f));
        for (var k = 0; k < kinds.Length; k++)
        {
            var p = PlantGeneratorLib.BuildPlant(kinds[k], 7, 0);
            System.Console.WriteLine($"{kinds[k].EnumName}: cerca {p.Lod0.TriangleCount} triángulos, {(p.Lod0.VertexCount * 48 + p.Lod0.Indices.Length * 4) / 1024} KB; lejos {p.Lod1.TriangleCount}");
            float h = (float)p.Height;
            for (var view = 0; view < 3; view++)
            {
                // Al pie mirando arriba, de lado a unos pasos, y el de lejos igual.
                V eye = view == 0 ? new V(h * 0.16f, h * 0.07f, h * 0.2f) : new V(0, h * 0.3f, h * 1.25f), at = view == 0 ? new V(0, h * 0.75f, 0) : new V(0, h * 0.55f, 0);
                Draw(view == 2 ? p.Lod1 : p.Lod0, eye, at, view == 0 ? 0.85f : 1.15f, img, k * W, view * H, W, H, W * kinds.Length, sun);
            }
        }
        using var f = System.IO.File.Create(a[1]);
        f.Write(System.Text.Encoding.ASCII.GetBytes($"P6 {W * kinds.Length} {H * 3} 255\n"));
        f.Write(img);
        return 0;
    }

    static void Draw(MeshArraysOfMeshArrays m, V eye, V at, float zoom, byte[] img, int ox, int oy, int W, int H, int row, V sun)
    {
        V fwd = V.Normalize(at - eye), right = V.Normalize(V.Cross(fwd, V.UnitY)), up = V.Cross(right, fwd);
        var z = new float[W * H];
        for (var i = 0; i < z.Length; i++) { z[i] = 1e9f; var o = ((oy + i / W) * row + ox + i % W) * 3; img[o] = 168; img[o + 1] = 196; img[o + 2] = 212; }
        V P(long i) => new((float)m.Positions[i * 3], (float)m.Positions[i * 3 + 1], (float)m.Positions[i * 3 + 2]);
        V N(long i) => new((float)m.Normals[i * 3], (float)m.Normals[i * 3 + 1], (float)m.Normals[i * 3 + 2]);
        for (var t = 0; t + 2 < m.Indices.Length; t += 3)
        {
            long ia = (long)m.Indices[t], ib = (long)m.Indices[t + 1], ic = (long)m.Indices[t + 2];
            V wa = P(ia), wb = P(ib), wc = P(ic), n = V.Cross(wb - wa, wc - wa);
            if (n.LengthSquared() < 1e-14f || V.Dot(n, eye - wa) <= 0) continue;
            n = V.Normalize(n);
            V S(V w) { var d = w - eye; float q = V.Dot(d, fwd); return new(W / 2 + V.Dot(d, right) / q * W * zoom, H / 2 - V.Dot(d, up) / q * W * zoom, q); }
            V sa = S(wa), sb = S(wb), sc = S(wc);
            if (sa.Z < 0.05f || sb.Z < 0.05f || sc.Z < 0.05f) continue;
            var area = (sb.X - sa.X) * (sc.Y - sa.Y) - (sb.Y - sa.Y) * (sc.X - sa.X);
            if (System.Math.Abs(area) < 1e-6f) continue;
            var leaf = System.Math.Abs((double)m.Colors[ia * 4 + 3] - SurfaceMark.FacetLeaves) < 0.004;
            var env = V.Normalize(N(ia) + N(ib) + N(ic) + new V(0, 1e-4f, 0));
            var face = V.Dot(n, env) < 0 ? -n : n;
            var ln = leaf ? V.Normalize(env + face + new V(0, 1e-4f, 0)) : n;
            float lit = System.Math.Clamp(V.Dot(ln, sun) * 1.4f + 0.25f, 0, 1), through = leaf ? System.Math.Clamp(-V.Dot(n, sun), 0, 1) * 0.8f : 0;
            var tone = 0.75f + 1.5f * lit;
            for (var y = System.Math.Max(0, (int)System.Math.Min(sa.Y, System.Math.Min(sb.Y, sc.Y))); y <= System.Math.Min(H - 1, System.Math.Max(sa.Y, System.Math.Max(sb.Y, sc.Y))); y++)
                for (var x = System.Math.Max(0, (int)System.Math.Min(sa.X, System.Math.Min(sb.X, sc.X))); x <= System.Math.Min(W - 1, System.Math.Max(sa.X, System.Math.Max(sb.X, sc.X))); x++)
                {
                    float u = ((sb.X - x) * (sc.Y - y) - (sb.Y - y) * (sc.X - x)) / area, v = ((sc.X - x) * (sa.Y - y) - (sc.Y - y) * (sa.X - x)) / area, w = 1 - u - v;
                    if (u < 0 || v < 0 || w < 0) continue;
                    var d = u * sa.Z + v * sb.Z + w * sc.Z;
                    if (d >= z[y * W + x]) continue;
                    z[y * W + x] = d;
                    V C(long i) => new((float)m.Colors[i * 4], (float)m.Colors[i * 4 + 1], (float)m.Colors[i * 4 + 2]);
                    var c = C(ia) * u + C(ib) * v + C(ic) * w;
                    c = c * tone + c * new V(0.85f, 1, 0.42f) * (through * 1.6f);
                    var o = ((oy + y) * row + ox + x) * 3;
                    byte B(float q) => (byte)(255 * System.MathF.Pow(System.Math.Clamp(q, 0, 1), 0.4545f));
                    img[o] = B(c.X); img[o + 1] = B(c.Y); img[o + 2] = B(c.Z);
                }
        }
    }
}
