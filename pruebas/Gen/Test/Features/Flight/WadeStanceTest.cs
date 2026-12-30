// Traducido de test/features/flight/wade_stance_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Flight;


/// <summary>
/// Un fondo que depende de dónde estás: [floorAt] da la altura del fondo
/// (negativa: bajo el agua) según la distancia recorrida en x.
/// </summary>
public partial class WadeStanceTestShore : FakeWorld
{
    public readonly System.Func<double, double> FloorAt;

    public WadeStanceTestShore(System.Func<double, double> floorAt)
    {
        this.FloorAt = floorAt;
    }

    public double _g(Vector3 d)
    {
        return FloorAt(d.X * FlightPhysicsTestLib.RadiusOf);
    }

    public override double SurfaceRadius(Vector3 d)
    {
        return FlightPhysicsTestLib.RadiusOf + System.Math.Max(_g(d), (double)0L);
    }

    public override double FloorRadius(Vector3 d)
    {
        return FlightPhysicsTestLib.RadiusOf + _g(d);
    }

    public override bool IsWater(Vector3 d)
    {
        return _g(d) <= 0L;
    }
}
public static partial class WadeStanceTestLib
{

    /// <summary>Vadear (`pesca_y_cocina.md` §5.4.2).</summary>
    public static void MainOf()
    {
        const double dt = 0.016666666666666666;
        var t = FlightTuning.Traveler;
        FlightPhysics physics(System.Func<double, double> floor)
        {
            return new FlightPhysics(world: new WadeStanceTestShore(floor), tuning: t, canFly: false);
        }
        FlightState at(double x, double floor)
        {
            var p = Vector3.Create(x, FlightPhysicsTestLib.RadiusOf, 0.0);
            p.Normalize();
            p.Scale(FlightPhysicsTestLib.RadiusOf + System.Math.Max(floor, (double)0L) + t.GroundOffset);
            return new FlightState(position: p, forward: Vector3.Create(1.0, 0.0, 0.0));
        }
        void run(FlightPhysics p, FlightState s, FlightInput input, double sec, System.Action each = null)
        {
            for (long i = 0; i < D.Round((sec / dt)); i++)
            {
                p.Step(s, input, dt);
                if (each is { } t1_) t1_();
            }
        }
        Comprobar.Group("la regla", () =>
        {
            Comprobar.Test("tres estados por hondura, con histéresis", () =>
            {
                Comprobar.Expect(WadeRule.Next(WaterStance.Walk, 0.05, 1.0), WaterStance.Walk);
                Comprobar.Expect(WadeRule.Next(WaterStance.Walk, 0.15, 1.0), WaterStance.Wade);
                Comprobar.Expect(WadeRule.Next(WaterStance.Wade, 0.30, 1.0), WaterStance.Wade);
                Comprobar.Expect(WadeRule.Next(WaterStance.Wade, 0.35, 1.0), WaterStance.Swim);
                // Bajando, sale más abajo de lo que entró.
                Comprobar.Expect(WadeRule.Next(WaterStance.Swim, 0.29, 1.0), WaterStance.Swim);
                Comprobar.Expect(WadeRule.Next(WaterStance.Swim, 0.24, 1.0), WaterStance.Wade);
                Comprobar.Expect(WadeRule.Next(WaterStance.Wade, 0.095, 1.0), WaterStance.Wade);
                Comprobar.Expect(WadeRule.Next(WaterStance.Wade, 0.07, 1.0), WaterStance.Walk);
            });
            Comprobar.Test("se queda un tiempo mínimo en cada estado", () =>
            {
                Comprobar.Expect(WadeRule.Next(WaterStance.Walk, 0.5, 0.1), WaterStance.Walk);
                Comprobar.Expect(WadeRule.Next(WaterStance.Walk, 0.5, WadeRule.MinHold), WaterStance.Swim);
            });
        });
        Comprobar.Group("en el agua", () =>
        {
            Comprobar.Test("bajo la rodilla camina casi igual, en seco para el arma", () =>
            {
                var p = physics((double x) => -0.05);
                var s = at(0.0, -0.05);
                run(p, s, new FlightInput(pitch: 1.0), 2.0);
                Comprobar.Expect(s.InWater, Comprobar.IsTrue);
                Comprobar.Expect(s.Stance, WaterStance.Walk);
                Comprobar.Expect(s.Afloat, Comprobar.IsFalse);
            });
            Comprobar.Test("de la rodilla al pecho vadea: por el fondo, más lento, sin flotar", () =>
            {
                var p = physics((double x) => -0.2);
                var s = at(0.0, -0.2);
                run(p, s, FlightInput.None, 1.5);
                Comprobar.Expect(s.Stance, WaterStance.Wade);
                Comprobar.Expect(s.Wading, Comprobar.IsTrue);
                Comprobar.Expect(s.Afloat, Comprobar.IsFalse);
                Comprobar.Expect(s.Position.Length, Comprobar.CloseTo(FlightPhysicsTestLib.RadiusOf - 0.2 + t.GroundOffset, 1e-3));
                run(p, s, new FlightInput(pitch: 1.0), 2.0);
                double wade = s.Speed;
                var dry = physics((double x) => 1.0);
                var d = at(0.0, 1.0);
                run(dry, d, new FlightInput(pitch: 1.0), 2.0);
                Comprobar.Expect(wade, Comprobar.CloseTo(d.Speed * WadeRule.WadeSpeed, 0.05));
            });
            Comprobar.Test("sobre el pecho nada (y recién ahí guarda el arma)", () =>
            {
                var p = physics((double x) => -0.5);
                var s = at(0.0, -0.5);
                run(p, s, FlightInput.None, 1.5);
                Comprobar.Expect(s.Stance, WaterStance.Swim);
                Comprobar.Expect(s.Afloat, Comprobar.IsTrue);
            });
            Comprobar.Test("al caer en agua honda nada en el acto, sin tocar el fondo", () =>
            {
                var p = physics((double x) => -2.0);
                var s = at(0.0, -2.0);
                s.Position.Scale((FlightPhysicsTestLib.RadiusOf + 0.12) / (FlightPhysicsTestLib.RadiusOf + 0.12));
                double lowest = 1e9;
                run(p, s, FlightInput.None, 1.0, () => { lowest = System.Math.Min(lowest, s.Position.Length); });
                Comprobar.Expect(s.Afloat, Comprobar.IsTrue);
                Comprobar.Expect(lowest, Comprobar.GreaterThan(FlightPhysicsTestLib.RadiusOf - 1L));
            });
        });
        Comprobar.Group("orilla despareja", () =>
        {
            // Serrucho: el fondo sube y baja [amp] alrededor de [mid] cada
            // [period] u.
            System.Func<double, double> saw(double mid, double amp, double period)
            {
                return (double x) =>
                {
                    double f = D.Mod((x / period), 1L);
                    return mid + amp * ((f < 0.5) ? 4L * f - 1L : 3L - 4L * f);
                };
            }
            long changes(double mid, double amp)
            {
                var p = physics(saw(mid, amp, 0.4));
                var s = at(0.0, mid);
                run(p, s, FlightInput.None, 1.5);
                long n = 0;
                var last = s.Stance;
                bool lastAfloat = s.Afloat;
                run(p, s, new FlightInput(pitch: 1.0), 8.0, () =>
                {
                    if (s.Stance != last)
                    {
                        n++;
                    }
                    if (s.Afloat != lastAfloat)
                    {
                        n++;
                    }
                    last = s.Stance;
                    lastAfloat = s.Afloat;
                });
                return n;
            }
            Comprobar.Test("en el borde rodilla/vadeo no cambia de estado", () => { Comprobar.Expect(changes(-WadeRule.Knee, 0.06), 0L); });
            Comprobar.Test("en el borde vadeo/nado no cambia de estado (ni salta)", () => { Comprobar.Expect(changes(-WadeRule.Chest, 0.08), 0L); });
            Comprobar.Test("al entrar despacio al agua cambia una vez por borde", () =>
            {
                // Rampa de seco a 1 u de hondo en 10 u, con un serrucho encima.
                System.Func<double, double> ramp = saw(0.0, 0.05, 0.3);
                var p = physics((double x) => 0.1 - x * 0.1 + ramp(x));
                var s = at(0.0, 0.1);
                var seen = DartList<WaterStance>.Of(new WaterStance[] { s.Stance });
                run(p, s, new FlightInput(pitch: 1.0), 20.0, () =>
                {
                    if (s.Stance != ((WaterStance)(object)seen.Last))
                    {
                        seen.Add(s.Stance);
                    }
                });
                Comprobar.Expect(seen, DartList<WaterStance>.Of(new WaterStance[] { WaterStance.Walk, WaterStance.Wade, WaterStance.Swim }));
            });
        });
    }
}
