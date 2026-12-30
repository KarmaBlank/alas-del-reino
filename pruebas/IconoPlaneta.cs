#nullable disable
namespace Worldloom.Test;

/// <summary>
/// `Pruebas.exe --icono <archivo> [semilla] [giro]`: un planeta del generador
/// del juego visto de frente, 256×256 colores (con 255 de alfa la tierra), para `tools/icono.py`.
/// </summary>
public static class IconoPlaneta
{
    public static int Run(string[] a)
    {
        long seed = a.Length > 2 ? long.Parse(a[2]) : 1;
        double turn = a.Length > 3 ? double.Parse(a[3]) * System.Math.PI / 180 : 0;
        var sampler = new TerrainSampler(new PlanetConfig(seed: seed));
        const int n = 256;
        var rows = new string[n];
        System.Threading.Tasks.Parallel.For(0, n, j =>
        {
            var mine = new TerrainSampler(new PlanetConfig(seed: seed));
            var s = new System.Text.StringBuilder();
            for (var i = 0; i < n; i++)
            {
                double x = (i + 0.5) / n * 2 - 1, y = 1 - (j + 0.5) / n * 2, q = x * x + y * y;
                if (q >= 1) { var k = 1 / System.Math.Sqrt(q); x *= k; y *= k; q = 1; }
                double z = System.Math.Sqrt(1 - q);
                var t = mine.Sample(x * System.Math.Cos(turn) + z * System.Math.Sin(turn), y, z * System.Math.Cos(turn) - x * System.Math.Sin(turn));
                double r, g, b;
                if (t.Elevation < 0)
                {
                    var d = 0.35 + 0.65 * System.Math.Clamp(-t.Elevation / 40, 0, 1);
                    (r, g, b) = (MapColors._shallow.R + (MapColors._deep.R - MapColors._shallow.R) * d, MapColors._shallow.G + (MapColors._deep.G - MapColors._shallow.G) * d, MapColors._shallow.B + (MapColors._deep.B - MapColors._shallow.B) * d);
                }
                else (r, g, b) = (MapColors._toSrgb(t.Color.R), MapColors._toSrgb(t.Color.G), MapColors._toSrgb(t.Color.B));
                s.Append($"{(int)(r * 255):x2}{(int)(g * 255):x2}{(int)(b * 255):x2}{(t.Elevation < 0 ? 0 : 255):x2}");
            }
            rows[j] = s.ToString();
        });
        System.IO.File.WriteAllLines(a[1], rows);
        return 0;
    }
}
