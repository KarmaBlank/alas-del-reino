// Traducido de test/features/weather/weather_field_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Weather;

public static partial class WeatherFieldTestLib
{

    /// <summary>Reparto de etapas a lo largo de [hours] horas en un punto.</summary>
    public static DartMap<WeatherStage, double> Stages(WeatherField f, Vector3 p, double hours = 40.0, double humidity = 0.6)
    {
        var @out = D.Build(new DartMap<WeatherStage, double>(), l1_ =>
        {
            foreach (var s in WeatherStage.Values)
            {
                l1_[s] = 0.0;
            }
        });
        const double step = 10.0;
        long n = D.Round(((hours * 3600L) / step));
        for (long k = 0; k < n; k++)
        {
            double i = f.IntensityAt(p, k * step, humidity: humidity);
            @out[WeatherField.StageOf(i)] = @out.Get(WeatherField.StageOf(i)).Value + ((double)1 / n);
        }
        return @out;
    }

    public static void MainOf()
    {
        var p = Vector3.Create(12500.0, 300.0, -800.0);
        Comprobar.Test("misma semilla, tiempo y lugar: el mismo clima", () =>
        {
            var a = new WeatherField(seed: 42L);
            var b = new WeatherField(seed: 42L);
            foreach (double t in DartList<double>.Of(new double[] { 0.0, 333.3, 5000.0, 123456.0 }))
            {
                Comprobar.Expect(a.Sample(p, t).Intensity, b.Sample(p, t).Intensity);
                Comprobar.Expect(a.Sample(p, t).Wetness, b.Sample(p, t).Wetness);
            }
        });
        Comprobar.Test("otra semilla, otro clima", () =>
        {
            var a = new WeatherField(seed: 1L);
            var b = new WeatherField(seed: 2L);
            double diff = 0.0;
            for (double t = 0.0; t < 20000L; t += 500L)
            {
                diff += System.Math.Abs((a.IntensityAt(p, t) - b.IntensityAt(p, t)));
            }
            Comprobar.Expect(diff, Comprobar.GreaterThan(1L));
        });
        Comprobar.Test("pasa por todas las etapas y casi siempre está despejado o nublado", () =>
        {
            var s = WeatherFieldTestLib.Stages(new WeatherField(seed: 7L), p, humidity: 0.85);
            foreach (var st in WeatherStage.Values)
            {
                Comprobar.Expect(s.Get(st), Comprobar.GreaterThan(0.01), reason: $"{D.S(st)}: {D.S(s)}");
            }
            Comprobar.Expect(s.Get(WeatherStage.Clear).Value + s.Get(WeatherStage.Cloudy).Value, Comprobar.GreaterThan(0.6), reason: $"{D.S(s)}");
        });
        Comprobar.Test("el desierto no llega a llover", () =>
        {
            var s = WeatherFieldTestLib.Stages(new WeatherField(seed: 7L), p, humidity: 0.0);
            Comprobar.Expect(s.Get(WeatherStage.Rain).Value + s.Get(WeatherStage.Storm).Value, 0L);
        });
        Comprobar.Test("los cambios son suaves: en 1 s la intensidad casi no se mueve", () =>
        {
            var f = new WeatherField(seed: 3L);
            for (double t = 0.0; t < 30000L; t += 37L)
            {
                Comprobar.Expect(System.Math.Abs((f.IntensityAt(p, t + 1L) - f.IntensityAt(p, t))), Comprobar.LessThan(0.01));
            }
        });
        Comprobar.Test("en el espacio no hay bordes: a 20 u el clima casi no cambia", () =>
        {
            var f = new WeatherField(seed: 3L);
            var q = p + Vector3.Create(14.0, 0.0, 14.0);
            for (double t = 0.0; t < 30000L; t += 211L)
            {
                Comprobar.Expect(System.Math.Abs((f.IntensityAt(p, t) - f.IntensityAt(q, t))), Comprobar.LessThan(0.03));
            }
        });
        Comprobar.Test("la tormenta oscurece, cubre, sube las olas y llueve", () =>
        {
            var s = WeatherField.FromIntensity(0.95);
            Comprobar.Expect(s.Stage, WeatherStage.Storm);
            Comprobar.Expect(s.CloudCover, Comprobar.GreaterThan(0.8));
            Comprobar.Expect(s.Rain, Comprobar.CloseTo(1L, 0.01));
            Comprobar.Expect(s.Storm, Comprobar.GreaterThan(0.9));
            Comprobar.Expect(s.Waves, Comprobar.GreaterThan(0.9));
            Comprobar.Expect(s.Gloom, Comprobar.GreaterThan(0.9));
            var c = WeatherField.FromIntensity(0.0);
            Comprobar.Expect(c.CloudCover, WeatherField.ClearCover);
            Comprobar.Expect(c.Rain + c.Storm + c.Waves + c.Gloom, 0L);
        });
        Comprobar.Test("con frío, nieva en vez de llover", () =>
        {
            var s = WeatherField.FromIntensity(0.8, temperature: -0.5);
            Comprobar.Expect(s.Snow, Comprobar.GreaterThan(0.9));
            Comprobar.Expect(s.Rain, Comprobar.LessThan(0.01));
        });
        Comprobar.Test("el suelo se moja al llover y se seca despacio al parar", () =>
        {
            var f = new WeatherField(seed: 11L);
            // Busca un momento con lluvia y luego uno despejado poco después.
            double? rainy = default;
            for (double t2 = 0.0; t2 < 200000L; t2 += 30L)
            {
                if (f.Sample(p, t2).Rain > 0.9)
                {
                    rainy = t2;
                    break;
                }
            }
            Comprobar.Expect(rainy, Comprobar.IsNotNull);
            double wet = f.Sample(p, rainy.Value).Wetness;
            Comprobar.Expect(wet, Comprobar.GreaterThan(0.85));
            // Avanza hasta que pare de llover.
            double t = rainy.Value;
            while (f.Sample(p, t).Rain > 0L)
            {
                t += 30L;
            }
            double justAfter = f.Sample(p, t + 120L).Wetness;
            double later = f.Sample(p, t + 20L * 60L).Wetness;
            Comprobar.Expect(justAfter, Comprobar.GreaterThan(0.3));
            Comprobar.Expect(later, Comprobar.LessThan(justAfter));
        });
        Comprobar.Group("estado (coop)", () =>
        {
            Comprobar.Test("ida y vuelta por JSON", () =>
            {
                var s = new WeatherState(seed: 9L);
                s.Force(0.95, 100.0, seconds: 300.0);
                var back = WeatherState.FromJson(s.ToJson());
                Comprobar.Expect(back.Seed, 9L);
                Comprobar.Expect(back.Override.Intensity, 0.95);
                Comprobar.Expect(back.Override.Until, 400L);
            });
            Comprobar.Test("el clima forzado entra con fundido y moja", () =>
            {
                var f = new WeatherField(seed: 5L, region: new UniformWeatherRegion(humidity: 0.0));
                var s = new WeatherState(seed: 5L);
                s.Force(0.95, 1000.0, seconds: 600.0);
                Comprobar.Expect(s.Sample(f, p, 999.0).Rain, 0L);
                Comprobar.Expect(s.Sample(f, p, 1000L + WeatherState.Fade).Rain, Comprobar.CloseTo(1L, 0.01));
                Comprobar.Expect(s.Sample(f, p, 1000L + 120.0).Wetness, Comprobar.GreaterThan(0.9));
                // Después del fundido de salida vuelve el clima de siempre (desierto).
                Comprobar.Expect(s.Sample(f, p, 1600L + WeatherState.Fade + 1L).Rain, 0L);
            });
        });
        Comprobar.Test("el seguidor suaviza y mide cada medio segundo", () =>
        {
            var f = new WeatherField(seed: 5L, region: new UniformWeatherRegion(humidity: 0.0));
            var st = new WeatherState(seed: 5L);
            var tr = new WeatherTracker(f, st);
            tr.Update((double)1L / 60L, p, 0.0);
            st.Force(1.0, 0.0, seconds: 1e6);
            double last = tr.Current.Intensity;
            for (long k = 1; k < 600; k++)
            {
                double now = tr.Update((double)1L / 60L, p, ((double)k / 60) + WeatherState.Fade).Intensity;
                Comprobar.Expect(now - last, Comprobar.LessThan(0.05));
                last = now;
            }
            Comprobar.Expect(last, Comprobar.GreaterThan(0.9));
        });
    }
}
