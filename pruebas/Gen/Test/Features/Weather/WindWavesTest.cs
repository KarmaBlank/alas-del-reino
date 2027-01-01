// Traducido de test/features/weather/wind_waves_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Weather;

public static partial class WindWavesTestLib
{

    // Las olas de la brisa (clima.md §11.7).
    public static void MainOf()
    {
        const double radius = 12500.0;
        var wind = Vector3.Create(3.2, 0.0, 1.1);
        // Un lugar donde el viento del mundo apunta casi hacia arriba (como el
        // de aparición): ahí el viejo `dot(posición, rumbo)` daba ~0.
        var up = Vector3.Create(0.94, 0.34, 0.0).Normalized();
        var cam = up * radius;
        Comprobar.Test("la ola corre a favor del viento a 6 u/s", () =>
        {
            var w = new WindWaves();
            w.Advance(cam, 100.0, wind);
            var before = new double[60];
            for (long i = 0; i < 60; i++) before[i] = w.At(w.Axis * (double)i);
            // Medio segundo después, el mismo dibujo está 3 u más adelante.
            w.Advance(cam, 100.5, wind);
            for (long i = 0; i < 60; i++)
                Comprobar.Expect(w.At(w.Axis * (i + WindWaves.Speed * 0.5)), Comprobar.CloseTo(before[i], 1e-5));
        });
        Comprobar.Test("cambia de un lugar a otro del prado (no todo a la vez)", () =>
        {
            var w = new WindWaves();
            w.Advance(cam, 50.0, wind);
            var values = D.Build(new DartList<double>(), l1_ =>
            {
                for (double s = 0.0; s < WindWaves.Long * 5; s += 1L)
                {
                    l1_.Add(w.At(w.Axis * s));
                }
            });
            double lo = values.Reduce((double a, double b) => (a < b) ? a : b);
            double hi = values.Reduce((double a, double b) => (a > b) ? a : b);
            Comprobar.Expect(hi - lo, Comprobar.GreaterThan(0.3));
            Comprobar.Expect(lo, Comprobar.GreaterThanOrEqualTo(0L));
            Comprobar.Expect(hi, Comprobar.LessThanOrEqualTo(1L));
        });
        Comprobar.Test("moviendo la cámara, la ola de un punto fijo no salta", () =>
        {
            var w = new WindWaves();
            w.Advance(cam, 10.0, wind);
            var spot = cam + (w.Axis * 6.0) + (w.Side * 3.0);
            double before = w.At(spot - cam);
            // La cámara anda 8 u de costado y 5 a favor, en el mismo instante.
            var c = cam.Clone();
            for (long i = 0; i < 40; i++)
            {
                c = (c + (w.Side * 0.2) + (w.Axis * 0.125)).Normalized() * radius;
                w.Advance(c, 10.0, wind);
            }
            double after = w.At(spot - c);
            Comprobar.Expect(System.Math.Abs((after - before)), Comprobar.LessThan(0.03));
        });
        Comprobar.Test("con viento de fondo se nota más; en calma igual corre", () =>
        {
            Comprobar.Expect(WindWaves.Amplitude(0.0), Comprobar.GreaterThan(0.4));
            Comprobar.Expect(WindWaves.Amplitude(0.7), Comprobar.CloseTo(1L, 1e-9));
        });
    }
}
