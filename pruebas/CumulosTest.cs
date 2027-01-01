#nullable disable
using Worldloom.Features.Sky.Domain;
using V = System.Numerics.Vector3;
namespace Worldloom.Test.Features.Sky;

/// <summary>Los cúmulos gigantes del horizonte (`clouds.md` §18).</summary>
public static class CumulosTestLib
{
    const double Sea = 12500;

    public static void MainOf()
    {
        Comprobar.Test("aparecen y se van de a poco, mires cuando mires", () =>
        {
            var eye = new V(300, 12510, -40);
            var was = new Dictionary<int, double>();
            for (double t = 0; t < 4000; t += 0.5)
            {
                var now = new Dictionary<int, double>();
                foreach (var c in CloudTowers.Around(eye, Sea, 77, t)) now[c.Spot] = c.Show;
                if (t > 0)
                {
                    foreach (var (k, v) in now) Comprobar.Expect(System.Math.Abs(v - was.GetValueOrDefault(k)) < 0.02, true, reason: $"lugar {k} a los {t} s");
                    foreach (var (k, v) in was) if (!now.ContainsKey(k)) Comprobar.Expect(v < 0.02, true, reason: $"se fue el {k} a los {t} s");
                }
                was = now;
            }
        });

        Comprobar.Test("acercarse los deshace antes de llegar, sin saltos", () =>
        {
            var spot = System.Linq.Enumerable.MaxBy(CloudTowers.Around(new V(0, 12510, 0), Sea, 5, 500), c => c.Show);
            var from = V.Normalize(new V(0, 1, 0)); var to = V.Normalize(spot.At);
            double last = spot.Show;
            for (var k = 0f; k <= 1; k += 0.002f)
            {
                var eye = V.Normalize(V.Lerp(from, to, k)) * 12510;
                var found = System.Linq.Enumerable.FirstOrDefault(CloudTowers.Around(eye, Sea, 5, 500), c => c.Spot == spot.Spot);
                Comprobar.Expect(System.Math.Abs(found.Show - last) < 0.05, true);
                last = found.Show;
            }
            Comprobar.Expect(last, 0.0);
        });

        Comprobar.Test("en todas partes: a veces muchos, a veces pocos, y los mismos para todos", () =>
        {
            int least = 99, most = 0;
            for (var i = 0; i < 300; i++)
            {
                var eye = V.Normalize(new V(System.MathF.Sin(i * 1.7f), System.MathF.Cos(i * 0.9f), System.MathF.Sin(i * 2.9f + 1))) * 12505;
                var a = CloudTowers.Around(eye, Sea, 123, i * 60);
                Comprobar.Expect(System.Linq.Enumerable.SequenceEqual(a, CloudTowers.Around(eye, Sea, 123, i * 60)), true);
                (least, most) = (System.Math.Min(least, a.Count), System.Math.Max(most, a.Count));
            }
            Comprobar.Expect(least >= 1 && most <= 26, true, reason: $"de {least} a {most}");
        });

        Comprobar.Test("cada forma tiene cuerpo, se deshace abajo y no toca los bordes de su cuadro", () =>
        {
            var map = CloudTowers.Bake();
            int w = CloudTowers.Width, h = CloudTowers.Height, row = w * CloudTowers.Columns;
            for (var s = 0; s < CloudTowers.Shapes; s++)
            {
                int ox = s % CloudTowers.Columns * w, oy = s / CloudTowers.Columns * h, full = 0;
                int A(int x, int y) => map[((oy + y) * row + ox + x) * 4 + 3];
                for (var y = 0; y < h; y++) { Comprobar.Expect(A(0, y) + A(w - 1, y), 0); for (var x = 0; x < w; x++) if (A(x, y) > 250) full++; }
                for (var x = 0; x < w; x++) Comprobar.Expect(A(x, 0), 0);
                Comprobar.Expect(full > w * h / 6, true, reason: $"forma {s}: {full}");
            }
        });
    }
}
