#nullable disable
using System.Linq;
namespace Worldloom.Test;

/// <summary>
/// `Pruebas.exe --titanes [carpeta]`: qué partes del cuerpo de cada titán
/// generado nacen fuera del torso y dejan un hueco (`colosales.md` §12.6.5).
/// </summary>
public static class RevisionTitanes
{
    /// <summary>
    /// `--titanes foto <archivo>`: los de caparazón desde abajo, en gris, uno por
    /// renglón (PPM), para ver huecos sin abrir el juego.
    /// </summary>
    static void Photo(string file)
    {
        const int W = 400, H = 260, Views = 4, Rows = 6;
        var img = new byte[W * Views * H * Rows * 3];
        var row = 0;
        for (long seed = 1; seed <= 40 && row < Rows; seed++)
        {
            TitanForms.Active = TitanForms.Generate(seed);
            foreach (var k in ColossusKind.Values)
            {
                if (row == Rows || !TitanForms.Active.ContainsKey(k) || !new ColossusMesh(reduced: true, kind: k)._shellBack) continue;
                var v = new ColossusMesh(kind: k).Arrays.Interleaved();
                System.Console.WriteLine($"{row}: semilla {seed} {k.EnumName} {k.Realm.EnumName}");
                for (var view = 0; view < Views; view++)
                {
                    // Desde adelante y abajo, de tres cuartos y de costado.
                    double yaw = new[] { 0, 0.6, 1.57, 3.14 }[view], el = new[] { -0.5, -0.6, -0.5, -0.5 }[view];
                    System.Numerics.Vector3 dir = new((float)(System.Math.Sin(yaw) * System.Math.Cos(el)), (float)System.Math.Sin(el), (float)(System.Math.Cos(yaw) * System.Math.Cos(el)));
                    var right = System.Numerics.Vector3.Normalize(System.Numerics.Vector3.Cross(System.Numerics.Vector3.UnitY, dir));
                    var up = System.Numerics.Vector3.Cross(dir, right);
                    var z = new float[W * H];
                    System.Array.Fill(z, -1e9f);
                    for (long t = 0; t + 77 < v.Length; t += 78)
                    {
                        System.Numerics.Vector3 P(long o) { System.Numerics.Vector3 p = new((float)v[t + o], (float)v[t + o + 1] - 90, (float)v[t + o + 2]); return new(W / 2 + System.Numerics.Vector3.Dot(p, right) * 0.95f, H / 2 - System.Numerics.Vector3.Dot(p, up) * 0.95f, System.Numerics.Vector3.Dot(p, dir)); }
                        System.Numerics.Vector3 a = P(0), b = P(26), c = P(52);
                        var area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
                        // Como en el juego: la cara de atrás no se dibuja.
                        if (area > -1e-6f) continue;
                        var n = System.Numerics.Vector3.Normalize(System.Numerics.Vector3.Cross(new System.Numerics.Vector3((float)(v[t + 26] - v[t]), (float)(v[t + 27] - v[t + 1]), (float)(v[t + 28] - v[t + 2])), new System.Numerics.Vector3((float)(v[t + 52] - v[t]), (float)(v[t + 53] - v[t + 1]), (float)(v[t + 54] - v[t + 2]))));
                        var tone = (byte)(70 + 150 * System.Math.Abs(System.Numerics.Vector3.Dot(n, System.Numerics.Vector3.Normalize(new(0.3f, 0.8f, 0.5f)))));
                        for (var y = System.Math.Max(0, (int)System.Math.Min(a.Y, System.Math.Min(b.Y, c.Y))); y <= System.Math.Min(H - 1, System.Math.Max(a.Y, System.Math.Max(b.Y, c.Y))); y++)
                            for (var x = System.Math.Max(0, (int)System.Math.Min(a.X, System.Math.Min(b.X, c.X))); x <= System.Math.Min(W - 1, System.Math.Max(a.X, System.Math.Max(b.X, c.X))); x++)
                            {
                                float u = ((b.X - x) * (c.Y - y) - (b.Y - y) * (c.X - x)) / area, w = ((c.X - x) * (a.Y - y) - (c.Y - y) * (a.X - x)) / area, q = 1 - u - w;
                                if (u < 0 || w < 0 || q < 0) continue;
                                var d = u * a.Z + w * b.Z + q * c.Z;
                                if (d <= z[y * W + x]) continue;
                                z[y * W + x] = d;
                                var o = ((row * H + y) * W * Views + view * W + x) * 3;
                                img[o] = img[o + 1] = img[o + 2] = tone;
                            }
                    }
                    for (var i = 0; i < W * H; i++)
                        if (z[i] < -1e8f) { var o = ((row * H + i / W) * W * Views + view * W + i % W) * 3; img[o] = 60; img[o + 1] = 150; img[o + 2] = 255; }
                }
                row++;
            }
        }
        using var f = System.IO.File.Create(file);
        f.Write(System.Text.Encoding.ASCII.GetBytes($"P6 {W * Views} {H * Rows} 255\n"));
        f.Write(img);
    }

    public static int Run()
    {
        var args = System.Environment.GetCommandLineArgs();
        if (System.Array.IndexOf(args, "foto") is > 0 and var shot) { Photo(args[shot + 1]); return 0; }
        var worst = new Dictionary<string, (double Out, string Who)>();
        int kinds = 0, open = 0;
        for (long seed = 1; seed <= 40; seed++)
        {
            TitanForms.Active = TitanForms.Generate(seed);
            foreach (var k in ColossusKind.Values)
            {
                if (!TitanForms.Active.ContainsKey(k)) continue;
                var form = k.Form;
                var m = new ColossusMesh(kind: k);
                kinds++;
                foreach (var (part, at, r) in m.Roots())
                {
                    var gap = (m.Root(at, r).At - at).Length;
                    if (gap > 0.5) open++;
                    if (!worst.TryGetValue(part + " " + form.Archetype, out var w) || gap > w.Out) worst[part + " " + form.Archetype] = (gap, $"{seed} {k.EnumName}");
                }
            }
        }
        System.Console.WriteLine($"{kinds} titanes, {open} uniones abiertas");
        foreach (var (p, w) in worst.OrderByDescending(e => e.Value.Out)) System.Console.WriteLine($"  {p}: {w.Out:0.0} u afuera ({w.Who})");
        return 0;
    }
}
