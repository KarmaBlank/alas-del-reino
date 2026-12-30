#nullable disable
using Worldloom.Features.Planet.Data;

namespace Worldloom.Test.Features.Planet;

/// <summary>La malla con que el suelo hace sombra (`rendimiento.md` §10.23).</summary>
public static class SombraDelSueloTestLib
{
    const int Res = 32, Side = Res + 1;

    // Un parche de mentira con lomas y pozos, y su falda.
    static (float[] At, uint[] Tri) Patch(System.Func<int, int, bool> hole = null)
    {
        var at = new List<float>();
        void Put(int x, int y, double down)
        {
            var r = 1000 + 1.5 * System.Math.Sin(x * 1.7) * System.Math.Cos(y * 1.3) - down;
            double a = (x - Res / 2) * 6e-4, b = (y - Res / 2) * 6e-4, l = System.Math.Sqrt(a * a + b * b + 1);
            at.AddRange([(float)(a / l * r), (float)(r / l), (float)(b / l * r)]);
        }
        for (var y = 0; y < Side; y++) for (var x = 0; x < Side; x++) Put(x, y, 0);
        for (var i = 0; i < 4 * Res; i++) Put(0, 0, 3);
        var tri = new List<uint>();
        for (var y = 0; y < Res; y++)
            for (var x = 0; x < Res; x++)
            {
                if (hole?.Invoke(x, y) == true) continue;
                uint v = (uint)(y * Side + x);
                tri.AddRange([v, v + 1, v + Side, v + 1, v + Side + 1, v + Side]);
            }
        return (at.ToArray(), tri.ToArray());
    }

    static double Lift(float[] at, int v) => System.Math.Sqrt((double)at[v * 3] * at[v * 3] + (double)at[v * 3 + 1] * at[v * 3 + 1] + (double)at[v * 3 + 2] * at[v * 3 + 2]);

    public static void MainOf()
    {
        const int n = Res / TerrainShade.Step;
        Comprobar.Test("Con 16 veces menos triángulos, nunca pasa por encima del suelo", () =>
        {
            var (at, tri) = Patch();
            var (low, shade) = TerrainShade.Of(at, tri, Res, true);
            Comprobar.Expect(shade.Length, n * n * 6 + n * 4 * 12);
            var worst = 0.0;
            for (var y = 0; y <= Res; y++)
                for (var x = 0; x <= Res; x++)
                {
                    int i = System.Math.Min(x / 4, n - 1), j = System.Math.Min(y / 4, n - 1), v = j * (n + 1) + i;
                    double a = (x - i * 4) / 4.0, b = (y - j * 4) / 4.0;
                    double h00 = Lift(low, v), h10 = Lift(low, v + 1), h01 = Lift(low, v + n + 1), h11 = Lift(low, v + n + 2);
                    var h = a + b <= 1 ? h00 + (h10 - h00) * a + (h01 - h00) * b : h11 + (h01 - h11) * (1 - a) + (h10 - h11) * (1 - b);
                    worst = System.Math.Max(worst, h - Lift(at, y * Side + x));
                }
            Comprobar.Expect(worst < 0.001, true);
        });
        Comprobar.Test("Un hoyo sigue siendo un hoyo: por ahí entra el sol", () =>
        {
            bool Hole(int x, int y) => x is >= 9 and < 12 && y is >= 9 and < 12;
            var (at, tri) = Patch(Hole);
            var (_, shade) = TerrainShade.Of(at, tri, Res, false);
            // La celda gruesa del hoyo va con sus 16 finas menos las 9 que faltan.
            Comprobar.Expect(shade.Length, (n * n - 1) * 6 + (16 - 9) * 6 + n * 4 * 12);
        });
    }
}
