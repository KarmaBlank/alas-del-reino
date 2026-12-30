// Traducido de test/features/flight/foot_slide_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Flight;


/// <summary>Una loma recta: baja [grade] u por cada u hacia +x.</summary>
public partial class FootSlideTestSlope : FlightWorld
{
    public readonly double Grade;

    public FootSlideTestSlope(double grade)
    {
        this.Grade = grade;
    }

    public double SeaRadius
    {
        get => FlightPhysicsTestLib.RadiusOf;
    }

    public double _h(Vector3 d)
    {
        return 20L - Grade * d.X * FlightPhysicsTestLib.RadiusOf;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return FlightPhysicsTestLib.RadiusOf + _h(d);
    }

    public double FloorRadius(Vector3 d)
    {
        return FlightPhysicsTestLib.RadiusOf + _h(d);
    }

    public bool IsWater(Vector3 d)
    {
        return false;
    }

    public double Updraft(Vector3 p)
    {
        return 0.0;
    }

    public Vector3 ObstaclePush(Vector3 p, double r)
    {
        return null;
    }
}
public static partial class FootSlideTestLib
{

    /// <summary>Deslizarse con C (`flight.md` «Deslizarse con C»).</summary>
    public static void MainOf()
    {
        const double dt = 0.016666666666666666;
        var t = FlightTuning.Traveler;
        var east = Vector3.Create(1.0, 0.0, 0.0);
        FlightPhysics walker(FlightWorld w)
        {
            return new FlightPhysics(world: w, tuning: t, canFly: false);
        }
        FlightState runningOn(FlightPhysics p)
        {
            var d = Vector3.Create(0.0, 1.0, 0.0);
            var s = new FlightState(position: d * (p.World.SurfaceRadius(d) + t.GroundOffset), forward: Vector3.Create(1.0, 0.0, 0.0));
            for (long i = 0; i < 120; i++)
            {
                p.Step(s, new FlightInput(walk: east, boost: true), dt);
            }
            return s;
        }
        FlightInput slide(bool c = true, bool jump = false)
        {
            return new FlightInput(walk: east, boost: true, descend: c, action: jump);
        }
        Comprobar.Test("corriendo con C se desliza y pierde rapidez de a poco en llano", () =>
        {
            var p = walker(new FootSlideTestSlope(0.0));
            var s = runningOn(p);
            double v0 = s.Speed;
            p.Step(s, slide(), dt);
            Comprobar.Expect(s.Sliding, Comprobar.IsTrue);
            for (long i = 0; i < 60; i++)
            {
                p.Step(s, slide(), dt);
            }
            // Un segundo después: bajó lo del roce (1,3 u/s²), no se frenó.
            Comprobar.Expect(s.Speed, Comprobar.CloseTo(v0 - ((FootSlide.Friction * 61L) / 60L), 0.05));
            // Y al final se levanta solo.
            double sec = 0.0;
            while (s.Sliding && sec < 6L)
            {
                p.Step(s, slide(), dt);
                sec += dt;
            }
            Comprobar.Expect(s.Sliding, Comprobar.IsFalse);
            Comprobar.Expect(sec, Comprobar.LessThan(3L));
        });
        Comprobar.Test("caminando, C no desliza (es agacharse)", () =>
        {
            var p = walker(new FootSlideTestSlope(0.0));
            var d = Vector3.Create(0.0, 1.0, 0.0);
            var s = new FlightState(position: d * (p.World.SurfaceRadius(d) + t.GroundOffset), forward: Vector3.Create(1.0, 0.0, 0.0));
            for (long i = 0; i < 120; i++)
            {
                p.Step(s, new FlightInput(walk: east, descend: true), dt);
            }
            Comprobar.Expect(s.Sliding, Comprobar.IsFalse);
        });
        Comprobar.Test("en pendiente gana rapidez mientras mantienes C", () =>
        {
            var p = walker(new FootSlideTestSlope(0.4));
            var s = runningOn(p);
            p.Step(s, slide(), dt);
            double v0 = s.Speed;
            for (long i = 0; i < 90; i++)
            {
                p.Step(s, slide(), dt);
            }
            Comprobar.Expect(s.Sliding, Comprobar.IsTrue);
            Comprobar.Expect(s.Speed, Comprobar.GreaterThan(v0 + 0.5));
        });
        Comprobar.Test("soltar C lo levanta y sigue corriendo", () =>
        {
            var p = walker(new FootSlideTestSlope(0.0));
            var s = runningOn(p);
            for (long i = 0; i < 20; i++)
            {
                p.Step(s, slide(), dt);
            }
            p.Step(s, slide(c: false), dt);
            Comprobar.Expect(s.Sliding, Comprobar.IsFalse);
            Comprobar.Expect(s.Speed, Comprobar.GreaterThan(3L));
        });
        Comprobar.Test("saltar deslizando conserva el impulso", () =>
        {
            var p = walker(new FootSlideTestSlope(0.4));
            var s = runningOn(p);
            for (long i = 0; i < 60; i++)
            {
                p.Step(s, slide(), dt);
            }
            double v = s.Speed;
            p.Step(s, slide(jump: true), dt);
            Comprobar.Expect(s.IsFalling, Comprobar.IsTrue);
            Comprobar.Expect(s.Sliding, Comprobar.IsFalse);
            Comprobar.Expect(s.Speed, Comprobar.GreaterThan(v * 0.98));
        });
        Comprobar.Test("solo corrige un poco la dirección", () =>
        {
            var p = walker(new FootSlideTestSlope(0.0));
            var s = runningOn(p);
            p.Step(s, slide(), dt);
            var north = Vector3.Create(0.0, 0.0, 1.0);
            for (long i = 0; i < 30; i++)
            {
                p.Step(s, new FlightInput(walk: north, boost: true, descend: true), dt);
            }
            // Medio segundo a 1,2 rad/s: ~0,6 rad, no se da vuelta.
            Comprobar.Expect(s.Forward.Dot(east), Comprobar.GreaterThan(0.75));
        });
        Comprobar.Test("en el agua C sigue buceando (no desliza)", () =>
        {
            var p = walker(new FakeWorld(ground: -5.0));
            var s = new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + t.GroundOffset, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0));
            for (long i = 0; i < 120; i++)
            {
                p.Step(s, FlightInput.None, dt);
            }
            s.Speed = 4.0;
            p.Step(s, new FlightInput(descend: true), dt);
            Comprobar.Expect(s.Sliding, Comprobar.IsFalse);
            Comprobar.Expect(s.IsDiving, Comprobar.IsTrue);
        });
    }
}
