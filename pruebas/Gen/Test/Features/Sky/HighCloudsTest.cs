// Traducido de test/features/sky/high_clouds_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Sky;

public static partial class HighCloudsTestLib
{

    public static void MainOf()
    {
        const double sea = 12500.0;
        var low = new CloudField(seaRadius: sea, seed: 4L);
        var high = low.High;
        // Puntos en una grilla sobre el planeta a la altura [h].
        IEnumerable<Vector3> at(double h)
        {
            for (long i = 0; i < 60; i++)
            {
                for (long j = 0; j < 60; j++)
                {
                    var dir = Vector3.Create(1.0, (i - 30) * 0.004, (j - 30) * 0.004);
                    dir.Normalize();
                    yield return dir * (sea + h);
                }
            }
        }
        Comprobar.Test("fuera de su cáscara y apagada no hay nube", () =>
        {
            Comprobar.Expect(high.Density(Vector3.Create(sea + 300L, 0.0, 0.0), 0.0), 0L);
            Comprobar.Expect(high.Density(Vector3.Create(sea + 700L, 0.0, 0.0), 0.0), 0L);
            var off = new HighClouds(seaRadius: sea, coverage: 0.0);
            Comprobar.Expect(at(450.0).Every((Vector3 p) => off.Density(p, 0.0) == 0), Comprobar.IsTrue);
        });
        Comprobar.Test("más rala que la capa baja", () =>
        {
            double share(System.Func<Vector3, double> d, double h)
            {
                var all = at(h).ToList();
                return (double)all.Where((Vector3 p) => d(p) > 0.05).Length / all.Length;
            }
            double lowShare = 0.0;
            double highShare = 0.0;
            foreach (double h in DartList<double>.Of(new double[] { 80.0, 110.0, 140.0 }))
            {
                lowShare += share((Vector3 p) => low.Density(p, 0.0), h);
            }
            foreach (double h in DartList<double>.Of(new double[] { 420.0, 460.0, 500.0 }))
            {
                highShare += share((Vector3 p) => high.Density(p, 0.0), h);
            }
            Comprobar.Expect(highShare, Comprobar.GreaterThan(0L));
            Comprobar.Expect(highShare, Comprobar.LessThan(lowShare));
        });
        Comprobar.Test("a la altura de los titanes: unas nubes abajo y otras arriba", () =>
        {
            // Cada mancha flota a su altura: hay bases bajo los 450 u y sobre ellos.
            // La cima de un domo llega a ~82 % del alto.
            long below = 0;
            long above = 0;
            for (long i = 0; i < 400; i++)
            {
                var q = Vector3.Create(i * 37.0, i * 11.0, i * 23.0);
                double @base = 450L - HighClouds.HeightIn(q, 450.0) * HighClouds.Thickness;
                if (@base + HighClouds.Thickness * 0.82 < 450L)
                {
                    below++;
                }
                if (@base > 455L)
                {
                    above++;
                }
            }
            Comprobar.Expect(below, Comprobar.GreaterThan(20L));
            Comprobar.Expect(above, Comprobar.GreaterThan(20L));
            // Y nunca se salen de la cáscara.
            Comprobar.Expect(HighClouds.BaseLow + HighClouds.BaseSpan + HighClouds.Thickness, Comprobar.LessThanOrEqualTo(HighClouds.Top));
        });
        Comprobar.Test("la misma semilla y hora, la misma nube (coop)", () =>
        {
            var other = new CloudField(seaRadius: sea, seed: 4L);
            foreach (var p in at(460.0).Take(200L))
            {
                Comprobar.Expect(other.High.Density(p, 1234.0), high.Density(p, 1234.0));
            }
        });
        Comprobar.Test("sigue al clima, a la mitad", () =>
        {
            Comprobar.Expect(HighClouds.CoverageFor(0.45), Comprobar.CloseTo(HighClouds.BaseCoverage, 1e-9));
            Comprobar.Expect(HighClouds.CoverageFor(0.85), Comprobar.GreaterThan(HighClouds.BaseCoverage));
            Comprobar.Expect(HighClouds.CoverageFor(0.1), Comprobar.GreaterThanOrEqualTo(0.25));
            Comprobar.Expect(low.CopyWith(coverage: 0.85).High.Coverage, HighClouds.CoverageFor(0.85));
        });
    }
}
