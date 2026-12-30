#nullable disable
using Worldloom.Features.Sky.Domain;
namespace Worldloom.Test;

/// <summary>Las nubes pintadas (`clouds.md` §16).</summary>
public static class NubesPintadasTestLib
{
    public static void MainOf()
    {
        const double sea = 12500;
        var field = new CloudField(seaRadius: sea, seed: 7);
        System.Collections.Generic.IEnumerable<Vector3> At(double h)
        {
            for (var i = 0; i < 70; i++) for (var j = 0; j < 70; j++)
                yield return Vector3.Create(1.0, (i - 35) * 0.004, (j - 35) * 0.004).Normalized() * (sea + h);
        }
        double Share(System.Func<Vector3, double> d, double h)
        {
            var n = 0; var all = 0;
            foreach (var p in At(h)) { all++; if (d(p) > 0.05) n++; }
            return n / (double)all;
        }

        Comprobar.Test("el cubo de bollos se repite sin costura", () =>
        {
            var worst = 0.0;
            for (var i = 0; i < 400; i++)
            {
                double y = i * 0.137, z = i * 0.0713;
                for (var c = 0; c < 2; c++)
                {
                    worst = System.Math.Max(worst, System.Math.Abs(CloudPuffs.Read(-1e-4, y, z, c) - CloudPuffs.Read(1e-4, y, z, c)));
                    worst = System.Math.Max(worst, System.Math.Abs(CloudPuffs.Read(0.31, y, z, c) - CloudPuffs.Read(5.31, y - 3, z + 2, c)));
                }
            }
            Comprobar.Expect(worst < 0.01, true, reason: $"{worst}");
        });
        Comprobar.Test("base limpia, torres que se afinan y nada fuera de la capa", () =>
        {
            double Low(Vector3 p) => PaintedClouds.Low(field, p, 0);
            Comprobar.Expect(Share(Low, field.Bottom - 5), 0.0);
            Comprobar.Expect(Share(Low, field.Top + 5), 0.0);
            double low = Share(Low, field.Bottom + 25), high = Share(Low, field.Bottom + 100);
            Comprobar.Expect(low > 0.05 && low < 0.75, true, reason: $"abajo {low}");
            Comprobar.Expect(high < low * 0.7, true, reason: $"arriba {high}, abajo {low}");
        });
        Comprobar.Test("la capa alta es más rala", () =>
        {
            double low = 0, high = 0;
            foreach (var h in new[] { 80.0, 110, 140 }) low += Share(p => PaintedClouds.Low(field, p, 0), h);
            foreach (var h in new[] { 420.0, 460, 500 }) high += Share(p => PaintedClouds.High(field.High, p, 0), h);
            Comprobar.Expect(high > 0 && high < low, true, reason: $"alta {high}, baja {low}");
        });
        Comprobar.Test("al cargarse el aire se funden con las de humo", () =>
        {
            Comprobar.Expect(PaintedClouds.Share(0.3), 1.0);
            Comprobar.Expect(PaintedClouds.Share(0.65), 0.0);
            var before = 1.0;
            for (var c = 0.3; c < 0.65; c += 0.01)
            {
                var now = PaintedClouds.Share(c);
                Comprobar.Expect(before - now is >= 0 and < 0.08, true, reason: $"{c}");
                before = now;
            }
        });
    }
}
