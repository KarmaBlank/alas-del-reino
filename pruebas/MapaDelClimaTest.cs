#nullable disable
namespace Worldloom.Test.Features.Weather;

/// <summary>El clima alrededor, para que cada nube use el de su lugar (`clouds.md` §15).</summary>
public static class MapaDelClimaTestLib
{
    public static void MainOf()
    {
        var eye = Vector3.Create(3, 12520, -40);
        var field = new WeatherField(7);
        double At(Vector3 p, double t) => field.IntensityAt(p, t);

        Comprobar.Test("el mapa dice lo mismo que el clima de cada lugar", () =>
        {
            var map = new WeatherMap(At);
            map.Update(eye, 900);
            for (var k = 0; k < 40; k++)
            {
                double a = k * 0.7, far = k * 75;
                var p = eye + map.X * (far * System.Math.Cos(a)) + map.Y * (far * System.Math.Sin(a));
                p = p.Normalized() * eye.Length;
                Comprobar.Expect(map.Read(p), Comprobar.CloseTo(At(p, 900), 0.04));
            }
        });

        Comprobar.Test("cambia de a poco: ningún cuadro salta, ni caminando ni al renovarse", () =>
        {
            var map = new WeatherMap(At);
            var p = eye.Clone();
            map.Update(p, 0);
            var place = (eye + map.X * 1500.0).Normalized() * eye.Length;
            double last = map.Read(place);
            for (var k = 1; k < 60 * 60; k++)
            {
                p = p + map.X * 0.05;
                map.Update(p, k / 60.0);
                var now = map.Read(place);
                Comprobar.Expect(System.Math.Abs(now - last), Comprobar.LessThan(0.012));
                last = now;
            }
            Comprobar.Expect(map.Version, Comprobar.GreaterThan(20));
        });

        Comprobar.Test("es función de semilla, hora y lugar: dos máquinas ven lo mismo", () =>
        {
            WeatherMap a = new(At), b = new(At);
            a.Update(eye, 500);
            for (var t = 0.0; t <= 500; t += 0.5) b.Update(eye, t);
            var p = (eye + a.X * 900.0).Normalized() * eye.Length;
            Comprobar.Expect(a.Read(p), Comprobar.CloseTo(b.Read(p), 0.01));
        });

        Comprobar.Test("con cielo limpio la capa y el alcance son los de siempre", () =>
        {
            Comprobar.Expect(CloudWeather.Top(170, 0.3), Comprobar.CloseTo(170, 1e-9));
            Comprobar.Expect(CloudWeather.Reach(0.4), Comprobar.CloseTo(1200, 1e-9));
            Comprobar.Expect(CloudWeather.Reach(0.8), Comprobar.CloseTo(3600, 1e-9));
        });
    }
}
