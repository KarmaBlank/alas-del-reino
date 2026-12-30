// Traducido de test/features/weather/weather_clouds_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Weather;

public static partial class WeatherCloudsTestLib
{

    public static void MainOf()
    {
        var @base = new CloudField(seaRadius: 12500.0, seed: 3L);
        Comprobar.Test("copyWith solo cambia cobertura y base", () =>
        {
            var c = @base.CopyWith(coverage: 0.8, bottom: 32.0);
            Comprobar.Expect(c.Coverage, 0.8);
            Comprobar.Expect(c.Bottom, 32L);
            Comprobar.Expect(c.Top, @base.Top);
            Comprobar.Expect(c.SeedOffset, @base.SeedOffset);
            Comprobar.Expect(c.CoverageScale, @base.CoverageScale);
        });
        Comprobar.Test("con el clima cargado hay más nube en el cielo", () =>
        {
            var storm = @base.CopyWith(coverage: WeatherField.FromIntensity(0.95).CloudCover, bottom: 32.0);
            double clear = 0.0;
            double dark = 0.0;
            for (long i = 0; i < 400; i++)
            {
                var p = Vector3.Create(i * 37.0, 12500L + 60L + (D.Mod(i, 7)) * 12.0, i * 11.0);
                clear += @base.Density(p, 0.0);
                dark += storm.Density(p, 0.0);
            }
            Comprobar.Expect(dark, Comprobar.GreaterThan(clear * 1.5));
        });
        Comprobar.Test("cielo limpio: la capa de siempre", () => { Comprobar.Expect(WeatherField.FromIntensity(0.0).CloudCover, @base.Coverage); });
    }
}
