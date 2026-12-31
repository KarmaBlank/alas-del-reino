#nullable disable
using Worldloom.Features.Building.Domain;
namespace Worldloom.Test;

/// <summary>El pasto bajo los pisos (`grass_v2.md`, «Bajo los pisos»).</summary>
public static class FloorMaskTestLib
{
    static void True(bool ok, string why) => Comprobar.Expect(ok, true, reason: why);

    public static void MainOf()
    {
        const double h = BaseRules.Cell / 2;
        Comprobar.Test("tapa justo la pieza, derecha o girada", () =>
        {
            foreach (var yaw in new[] { 0.0, 0.4, System.Math.PI / 4, 2.0 })
            {
                var m = new FloorMask();
                double c = System.Math.Cos(yaw), s = System.Math.Sin(yaw);
                m.Paint(3.1, -7.4, (c * h, s * h), (-s * h, c * h), [0.1, 0.1, 0.1, 0.1]);
                for (var u = -2.0; u <= 2; u += 0.1)
                    for (var v = -2.0; v <= 2; v += 0.1)
                    {
                        double gap = m.GapAt(3.1 + (u * c - v * s) * h, -7.4 + (u * s + v * c) * h), far = System.Math.Max(System.Math.Abs(u), System.Math.Abs(v));
                        if (far < 0.75) True(gap < 0.11, $"adentro ({u}, {v}) giro {yaw}: {gap}");
                        if (far > 1.6) True(double.IsInfinity(gap), $"afuera ({u}, {v}) giro {yaw}: {gap}");
                    }
            }
        });
        Comprobar.Test("el hueco sigue la ladera, manda la pieza más baja y lo enterrado no corta", () =>
        {
            var m = new FloorMask();
            m.Paint(0, 0, (h, 0), (0, h), [0, 1, 0, 1]);
            True(m.GapAt(-0.2, 0) < m.GapAt(0.2, 0), "más hueco cuesta abajo");
            m.Paint(0, 0, (h, 0), (0, h), [0.05, 0.05, 0.05, 0.05]);
            True(m.GapAt(0.2, 0) < 0.06, "la más baja");
            m.Paint(5, 0, (h, 0), (0, h), [-0.3, -0.3, -0.3, -0.3]);
            m.Paint(9, 0, (h, 0), (0, h), [2, 2, 2, 2]);
            True(double.IsInfinity(m.GapAt(5, 0)) && double.IsInfinity(m.GapAt(9, 0)), "enterrada o muy alta, libre");
            m.Paint(FloorMask.Span / 2, 900, (h, 0), (0, h), [0, 0, 0, 0]);
            m.Clear();
            True(double.IsInfinity(m.GapAt(0, 0)), "limpio");
        });
        Comprobar.Test("tapan pisos y caminos; no los techos ni las paredes", () =>
        {
            True(FloorMask.Covers(Pieces.Of(Pieces.Suelo)) && FloorMask.Covers(Pieces.Of(Pieces.SueloPiedra)), "pisos");
            True(!FloorMask.Covers(Pieces.Of(Pieces.Techo)) && !FloorMask.Covers(Pieces.Of(Pieces.Cerca)), "techo y cerca no");
        });
    }
}
