#nullable disable
namespace Worldloom.Test;
using Worldloom.Features.Planet.Domain;

/// <summary>`MAPA_SOMBRA=carpeta`: el relieve visto de arriba con luz de costado, terreno 1 y 2, y lo que cuesta (`worldgen.md` §22).</summary>
public static class MapaSombraTestLib
{
    public static void MainOf()
    {
        var dir = System.Environment.GetEnvironmentVariable("MAPA_SOMBRA");
        if (string.IsNullOrEmpty(dir)) return;
        Comprobar.Test("mapa", () =>
        {
            long seed = long.Parse(System.Environment.GetEnvironmentVariable("MAPA_SEMILLA") ?? "42");
            double span = double.Parse(System.Environment.GetEnvironmentVariable("MAPA_ANCHO") ?? "9000");
            foreach (long t in new long[] { 1, 2 })
            {
                var cfg = MassifPlace.Put(new PlanetConfig(seed: seed, terrain: t));
                const int n = 900; double step = span / n; var h = new double[n * n]; var c = new byte[n * n * 3];
                var at = TerrainSampler.StartDirection; if (System.Environment.GetEnvironmentVariable("MAPA_MOVER") is { Length: > 0 } mv) { var q0 = mv.Split(','); var a0 = at.Cross(Vector3.Create(0.0, 1.0, 0.0)).Normalized(); at = (at * 12500.0 + a0 * double.Parse(q0[0]) + at.Cross(a0) * double.Parse(q0[1])).Normalized(); } var a = at.Cross(Vector3.Create(0.0, 1.0, 0.0)).Normalized(); var b = at.Cross(a);
                double top = 0; int high = 0, land = 0;
                var col = new LinearColor[n * n];
                System.Threading.Tasks.Parallel.For(0, 6, k =>
                {
                    var s = new TerrainSampler(cfg);
                    for (int j = k; j < n; j += 6) for (int i = 0; i < n; i++)
                    {
                        var d = (at * 12500.0 + a * ((i - n / 2) * step) + b * ((j - n / 2) * step)).Normalized();
                        var q = s.Sample(d.X, d.Y, d.Z); h[j * n + i] = q.Elevation * cfg.MaxElevation; col[j * n + i] = q.Color;
                    }
                });
                foreach (var v in h) { top = System.Math.Max(top, v); if (v > 0) land++; if (v > 60) high++; }
                for (int j = 0; j < n - 1; j++) for (int i = 0; i < n - 1; i++)
                {
                    int o = j * n + i; double dx = (h[o + 1] - h[o]) / step, dy = (h[o + n] - h[o]) / step;
                    double l = h[o] < 0 ? 0.8 : System.Math.Max(0.12, (0.62 + 0.6 * dx + 0.35 * dy) / System.Math.Sqrt(1 + dx * dx + dy * dy));
                    byte P(double v) => (byte)System.Math.Clamp(System.Math.Pow(System.Math.Max(0, v) * l * 1.3, 1 / 2.2) * 255, 0, 255);
                    c[o * 3] = P(col[o].R); c[o * 3 + 1] = P(col[o].G); c[o * 3 + 2] = P(col[o].B);
                }
                using var f = System.IO.File.Create($"{dir}/mapa_{seed}_{t}.ppm");
                f.Write(System.Text.Encoding.ASCII.GetBytes($"P6 {n} {n} 255\n")); f.Write(c);
                var one = new TerrainSampler(cfg); var w = System.Diagnostics.Stopwatch.StartNew(); int m = 0;
                for (int i = 0; i < n * n; i += 7) { if (h[i] < 60) continue; var d = (at * 12500.0 + a * ((i % n - n / 2) * step) + b * ((i / n - n / 2) * step)).Normalized(); one.Sample(d.X, d.Y, d.Z); m++; }
                double alto = w.Elapsed.TotalMilliseconds * 1000 / System.Math.Max(1, m); w.Restart(); int m2 = 0;
                for (int i = 0; i < n * n; i += 9) { if (h[i] > 20 || h[i] < 1) continue; var d = (at * 12500.0 + a * ((i % n - n / 2) * step) + b * ((i / n - n / 2) * step)).Normalized(); one.Sample(d.X, d.Y, d.Z); m2++; }
                System.IO.File.AppendAllText($"{dir}/datos.txt", $"semilla {seed} terreno {t}: tope {top:0} u · tierra {100.0 * land / n / n:0} % · más de 60 u {100.0 * high / n / n:0.0} % · muestra alta {alto:0.00} µs, llana {w.Elapsed.TotalMilliseconds * 1000 / System.Math.Max(1, m2):0.00} µs · montañas {cfg.Massifs?.Length ?? 0}\n");
            }
        });
    }
}
