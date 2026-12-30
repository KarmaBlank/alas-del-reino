// Traducido de test/features/weather/snow_and_gust_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Weather;

public static partial class SnowAndGustTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("nieve acumulada (clima.md §10.8)", () =>
        {
            Comprobar.Test("sin nada que caiga no hay nieve", () => { Comprobar.Expect(WeatherField.SnowFrom((double _1) => 0.0), 0L); });
            Comprobar.Test("nevada plena: cubre en pocos minutos y se derrite despacio", () =>
            {
                // Cayó todo el rato.
                Comprobar.Expect(WeatherField.SnowFrom((double _1) => 1.0), 1L);
                // Solo los últimos 3 min: ya cubre bastante.
                double fresh = WeatherField.SnowFrom((double age) => (age < 180L) ? 1.0 : 0.0);
                Comprobar.Expect(fresh, Comprobar.GreaterThan(0.7));
                // Paró hace 15 min (lo que cayó fue 4 min antes): queda menos.
                double old = WeatherField.SnowFrom((double age) => (age >= 900L && age < 1140L) ? 1.0 : 0.0);
                Comprobar.Expect(old, Comprobar.LessThan(fresh));
                Comprobar.Expect(old, Comprobar.GreaterThan(0.1));
                // Paró hace más de 45 min: nada.
                Comprobar.Expect(WeatherField.SnowFrom((double age) => (age > 2800L) ? 1.0 : 0.0), 0L);
            });
            Comprobar.Test("la cota de nieve baja con el frío", () =>
            {
                Comprobar.Expect(WeatherField.SnowLineFor(-0.3), 0L);
                Comprobar.Expect(WeatherField.SnowLineFor(0.2), Comprobar.CloseTo(0.25 / WeatherField.Lapse, 1e-6));
                Comprobar.Expect(WeatherField.SnowLineFor(0.4), Comprobar.GreaterThan(WeatherField.SnowLineFor(0.2)));
            });
            Comprobar.Test("en una región helada, después de una tormenta hay nieve", () =>
            {
                var f = new WeatherField(seed: 3L, region: new UniformWeatherRegion(humidity: 1.0, temperature: -0.4));
                var p = Vector3.Create(12500.0, 0.0, 0.0);
                double seen = 0.0;
                for (double t = 0.0; t < 6L * 3600L; t += 120L)
                {
                    var w = f.Sample(p, t);
                    seen = (seen > w.SnowCover) ? seen : w.SnowCover;
                    Comprobar.Expect(w.SnowLine, 0L);
                }
                Comprobar.Expect(seen, Comprobar.GreaterThan(0.5));
            });
            Comprobar.Test("la misma semilla da la misma nieve (coop)", () =>
            {
                var a = new WeatherField(seed: 9L);
                var b = new WeatherField(seed: 9L);
                var p = Vector3.Create(12500.0, 40.0, 7.0);
                foreach (double t in DartList<double>.Of(new double[] { 100.0, 5000.0, 33333.0 }))
                {
                    Comprobar.Expect(a.Sample(p, t).SnowCover, b.Sample(p, t).SnowCover);
                }
            });
            Comprobar.Test("nevada forzada: se junta con el tiempo y trae su frío", () =>
            {
                var f = new WeatherField(seed: 1L);
                var s = new WeatherState(seed: 1L);
                s.Force(0.62, 0.0, temperature: WeatherState.ColdTemperature);
                var p = Vector3.Create(12500.0, 0.0, 0.0);
                double early = s.Sample(f, p, 30.0).SnowCover;
                double later = s.Sample(f, p, 600.0).SnowCover;
                Comprobar.Expect(later, Comprobar.GreaterThan(early));
                Comprobar.Expect(later, Comprobar.GreaterThan(0.6));
                Comprobar.Expect(s.Sample(f, p, 600.0).Snow, Comprobar.GreaterThan(0.3));
                Comprobar.Expect(s.Sample(f, p, 600.0).SnowLine, 0L);
            });
            Comprobar.Test("la temperatura forzada viaja en el JSON", () =>
            {
                var o = new WeatherOverride(intensity: 0.6, from: 1.0, until: 2.0, temperature: -0.5);
                var back = WeatherOverride.FromJson(o.ToJson());
                Comprobar.Expect(back.Temperature, -0.5);
                var plain = new WeatherOverride(intensity: 0.6, from: 1.0, until: 2.0);
                Comprobar.Expect(WeatherOverride.FromJson(plain.ToJson()).Temperature, Comprobar.IsNull);
            });
        });
        Comprobar.Group("nieve en el suelo", () =>
        {
            var snowing = new WeatherSample(intensity: 0.6, cloudCover: 0.7, cloudLower: 0.5, rain: 0.0, snow: 0.6, storm: 0.0, wind: 0.3, waves: 0.3, gloom: 0.4, wetness: 0.0, snowCover: 1.0, snowLine: 60.0);
            Comprobar.Test("solo sobre la cota", () =>
            {
                Comprobar.Expect(SnowGround.Fresh(snowing, 20.0), 0L);
                Comprobar.Expect(SnowGround.Fresh(snowing, 60.0), Comprobar.CloseTo(0.5, 1e-9));
                Comprobar.Expect(SnowGround.Fresh(snowing, 100.0), 1L);
            });
            Comprobar.Test("la nieve honda frena al caminar", () =>
            {
                Comprobar.Expect(SnowGround.WalkScale(0.0), 1L);
                Comprobar.Expect(SnowGround.WalkScale(1.0), Comprobar.CloseTo(0.7, 1e-9));
                // La nieve de siempre frena menos.
                Comprobar.Expect(SnowGround.Depth(snowing, 0.0, old: 1.0), SnowGround.OldDepth);
            });
            Comprobar.Test("el blanco de las cimas cuenta como nieve de siempre", () =>
            {
                Comprobar.Expect(SnowGround.OldFromColor(0.87, 0.91, 0.95), 1L);
                Comprobar.Expect(SnowGround.OldFromColor(0.3, 0.5, 0.2), 0L);
            });
        });
        Comprobar.Group("huellas", () =>
        {
            Vector3 at(double x, double z = 0.0)
            {
                return Vector3.Create(x, 100.0, z);
            }
            Comprobar.Test("caminar en línea recta deja tramos de hasta 1,2 u", () =>
            {
                var t = new SnowTrails();
                for (long k = 0; k <= 50; k++)
                {
                    t.Step("a", at(k * 0.1), width: 0.06, touching: true, time: k * 0.1);
                }
                Comprobar.Expect(t.Trails.Length, Comprobar.GreaterThanOrEqualTo(4L));
                foreach (var s in t.Trails)
                {
                    Comprobar.Expect(s.Length, Comprobar.LessThanOrEqualTo(SnowTrails.MaxLength + 1e-9));
                }
                // Se pisó donde se caminó, no al costado.
                Comprobar.Expect(t.PressedAt(at(2.5), 5.0), Comprobar.GreaterThan(0.9));
                Comprobar.Expect(t.PressedAt(at(2.5, 0.5), 5.0), 0L);
            });
            Comprobar.Test("al doblar empieza otro tramo", () =>
            {
                var t = new SnowTrails();
                for (long k = 0; k <= 5; k++)
                {
                    t.Step("a", at(k * 0.1), width: 0.06, touching: true, time: 0.0);
                }
                long before = t.Trails.Length;
                for (long k = 1; k <= 5; k++)
                {
                    t.Step("a", at(0.5, k * 0.1), width: 0.06, touching: true, time: 0.0);
                }
                Comprobar.Expect(t.Trails.Length, before + 1);
            });
            Comprobar.Test("volar o un salto largo no deja huella", () =>
            {
                var t = new SnowTrails();
                t.Step("a", at(0.0), width: 0.06, touching: true, time: 0.0);
                t.Step("a", at(0.3), width: 0.06, touching: false, time: 0.0);
                t.Step("a", at(5.0), width: 0.06, touching: true, time: 0.0);
                Comprobar.Expect(t.PressedAt(at(2.5), 0.0), 0L);
            });
            Comprobar.Test("hay tope y se rellenan con el tiempo (más rápido si nieva)", () =>
            {
                var t = new SnowTrails();
                for (long k = 0; k < 200; k++)
                {
                    // Zigzag: cada paso dobla.
                    t.Step("a", at(k * 0.1, D.IsEven(k) ? 0.0 : 0.1), width: 0.06, touching: true, time: 0.0);
                }
                Comprobar.Expect(t.Trails.Length, SnowTrails.Capacity);
                var s = ((SnowTrail)(object)t.Trails.Last);
                Comprobar.Expect(SnowTrails.Freshness(s, 60.0), Comprobar.GreaterThan(0L));
                Comprobar.Expect(SnowTrails.Freshness(s, 60.0, snowing: 1.0), 0L);
                t.Prune(SnowTrails.Refill + 1L, at(0.0));
                Comprobar.Expect(t.Trails, Comprobar.IsEmpty);
            });
            Comprobar.Test("se olvidan las que quedan lejos de la cámara", () =>
            {
                var t = new SnowTrails();
                t.Step("a", at(0.0), width: 0.15, touching: true, time: 0.0);
                t.Step("a", at(0.5), width: 0.15, touching: true, time: 0.0);
                t.Prune(1.0, at(100.0));
                Comprobar.Expect(t.Trails, Comprobar.IsEmpty);
            });
        });
        Comprobar.Group("ráfagas de tormenta (clima.md §10.9)", () =>
        {
            var up = Vector3.Create(0.0, 1.0, 0.0);
            var wind = Vector3.Create(3.2, 0.0, 1.1);
            Comprobar.Test("sin tormenta no sopla", () =>
            {
                Comprobar.Expect(StormGust.At(10.0, up, wind, 0.0).Length, 0L);
                Comprobar.Expect(StormGust.At(10.0, up, wind, StormGust.From).Length, 0L);
            });
            Comprobar.Test("con tope y, en promedio, a favor del viento", () =>
            {
                var dir = (wind - (up * wind.Dot(up))).Normalized();
                double along = 0.0;
                for (double t = 0.0; t < 600L; t += 0.37)
                {
                    var g = StormGust.At(t, up, wind, 1.0);
                    var flat = g - (up * g.Dot(up));
                    Comprobar.Expect(flat.Length, Comprobar.LessThanOrEqualTo(StormGust.MaxSpeed + 1e-6));
                    Comprobar.Expect(System.Math.Abs(g.Dot(up)), Comprobar.LessThanOrEqualTo(StormGust.MaxLift + 1e-6));
                    along += g.Dot(dir);
                }
                Comprobar.Expect(along, Comprobar.GreaterThan(0L));
            });
            Comprobar.Test("es la misma en cada PC (función del reloj)", () =>
            {
                Comprobar.Expect(StormGust.At(123.4, up, wind, 0.9), StormGust.At(123.4, up, wind, 0.9));
            });
            Comprobar.Test("empuja al que vuela y no al que camina", () =>
            {
                var calm = new FlightPhysics(world: new FakeWorld());
                var windy = new FlightPhysics(world: new FakeWorld());
                windy.Gust = Vector3.Create(1.0, 0.0, 0.0);
                var a = FlightPhysicsTestLib.Airborne();
                var b = FlightPhysicsTestLib.Airborne();
                FlightPhysicsTestLib.Run(calm, a, FlightInput.None, 2.0);
                FlightPhysicsTestLib.Run(windy, b, FlightInput.None, 2.0);
                Comprobar.Expect(b.Position.X - a.Position.X, Comprobar.CloseTo(2L, 0.05));
                var c = FlightPhysicsTestLib.Standing();
                var d = FlightPhysicsTestLib.Standing();
                FlightPhysicsTestLib.Run(calm, c, FlightInput.None, 1.0);
                FlightPhysicsTestLib.Run(windy, d, FlightInput.None, 1.0);
                Comprobar.Expect(d.Position.X, Comprobar.CloseTo(c.Position.X, 1e-9));
            });
            Comprobar.Test("volar en tormenta cansa: se van los aleteos", () =>
            {
                var tired = new FlightPhysics(world: new FakeWorld());
                tired.AirDrain = 0.5;
                var s = FlightPhysicsTestLib.Airborne(altitude: 30.0, charges: 2L);
                FlightPhysicsTestLib.Run(tired, s, FlightInput.None, 2.0);
                Comprobar.Expect(s.Charges, Comprobar.CloseTo(1L, 0.05));
            });
            Comprobar.Test("la nieve honda frena al caminar", () =>
            {
                var normal = new FlightPhysics(world: new FakeWorld());
                var snowy = new FlightPhysics(world: new FakeWorld());
                snowy.GroundSpeedScale = SnowGround.WalkScale(1.0);
                var a = FlightPhysicsTestLib.Standing();
                var b = FlightPhysicsTestLib.Standing();
                var walk = new FlightInput(pitch: 1.0);
                FlightPhysicsTestLib.Run(normal, a, walk, 3.0);
                FlightPhysicsTestLib.Run(snowy, b, walk, 3.0);
                Comprobar.Expect(b.Speed, Comprobar.CloseTo(a.Speed * 0.7, 0.05));
            });
        });
    }
}
