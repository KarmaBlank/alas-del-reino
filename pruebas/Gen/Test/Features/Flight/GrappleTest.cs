// Traducido de test/features/flight/grapple_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Flight;


/// <summary>Suelo plano y, desde x = [wallAt], una meseta de [wallHeight] u.</summary>
public partial class GrappleTestWorld : FlightWorld
{
    public readonly double WallAt;
    public readonly double WallHeight;

    public GrappleTestWorld(double wallAt = 1000000000.0, double wallHeight = 0.0)
    {
        this.WallAt = wallAt;
        this.WallHeight = wallHeight;
    }

    public double SeaRadius
    {
        get => GrappleTestLib.RadiusOf - 100L;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return GrappleTestLib.RadiusOf + ((d.X * GrappleTestLib.RadiusOf > WallAt) ? (double)(WallHeight) : (double)(0L));
    }

    public double FloorRadius(Vector3 d)
    {
        return SurfaceRadius(d);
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
public static partial class GrappleTestLib
{
    /// <summary>El planeta de verdad: con uno chico, 40 u ya son otra vertical.</summary>
    public const double RadiusOf = 12500.0;

    /// <summary>El gancho y el planeo a pie (`santuarios_y_mazmorras.md` §3.1–3.2).</summary>
    public static void MainOf()
    {
        var t = FlightTuning.Traveler;
        var up = Vector3.Create(0.0, 1.0, 0.0);
        var east = Vector3.Create(1.0, 0.0, 0.0);
        FlightPhysics walker(FlightWorld w = null)
        {
            var o1_ = new FlightPhysics(world: w ?? new GrappleTestWorld(), tuning: t, canFly: false);
            o1_.FootGlide = ((GlideLevel)(object)FootGlide.Levels.First);
            return o1_;
        }
        FlightState at(double height2, double speed = 0.0, double climb = 0.0)
        {
            return new FlightState(position: up * (GrappleTestLib.RadiusOf + t.GroundOffset + height2), forward: east.Clone(), speed: speed, climb: climb, mode: (height2 > 0L) ? MotionMode.Falling : MotionMode.Grounded);
        }
        double height(FlightState s)
        {
            return s.Position.Length - GrappleTestLib.RadiusOf - t.GroundOffset;
        }
        GrappleLine line(Vector3 to, FlightState s, long level = 1)
        {
            return new GrappleLine(() => to, to.DistanceTo(s.Position), reel: GrappleTuning.Level(level).Reel);
        }
        Comprobar.Group("gancho", () =>
        {
            Comprobar.Test("desde el suelo te levanta y llega al ancla", () =>
            {
                var p = walker();
                var s = at(0.0);
                p.Grapple = line(s.Position + (east * 25.0) + (up * 15.0), s);
                double time = 0.0;
                while ((!p.GrappleArrived) && time < 6L)
                {
                    p.Step(s, FlightInput.None, (double)1L / 120L);
                    time += (double)1L / 120L;
                }
                Comprobar.Expect(p.GrappleArrived, Comprobar.IsTrue);
                Comprobar.Expect(time, Comprobar.LessThan(3L));
                Comprobar.Expect(p.Grapple, Comprobar.IsNull);
                Comprobar.Expect(s.Climb, Comprobar.GreaterThan(2L), reason: "un saltito para subir el borde");
            });
            Comprobar.Test("el tirón entra suave, sin golpe", () =>
            {
                var p = walker();
                var s = at(0.0);
                p.Grapple = line(s.Position + (east * 25.0) + (up * 15.0), s);
                p.Step(s, FlightInput.None, (double)1L / 120L);
                var before = s.Velocity;
                for (long i = 0; i < 60; i++)
                {
                    p.Step(s, FlightInput.None, (double)1L / 120L);
                    Comprobar.Expect(s.Velocity.DistanceTo(before), Comprobar.LessThan(0.5));
                    before = s.Velocity;
                }
            });
            Comprobar.Test("al soltarlo se conserva el impulso", () =>
            {
                var p = walker();
                var s = at(20.0);
                p.Grapple = line(s.Position + (east * 40.0) + (up * 10.0), s);
                for (long i = 0; i < 120; i++)
                {
                    p.Step(s, FlightInput.None, (double)1L / 120L);
                }
                double before = s.Velocity.Length;
                Comprobar.Expect(before, Comprobar.GreaterThan(12L));
                p.ReleaseGrapple(s);
                Comprobar.Expect(s.Fling, Comprobar.IsTrue);
                Comprobar.Expect(s.Velocity.Length, Comprobar.CloseTo(before, 1e-6));
                double flat = s.Speed;
                for (long i = 0; i < 60; i++)
                {
                    p.Step(s, FlightInput.None, (double)1L / 120L);
                }
                Comprobar.Expect(s.Speed, Comprobar.GreaterThan(flat * 0.94), reason: "medio segundo después");
            });
            Comprobar.Test("el hilo no se estira: quien se aleja se columpia", () =>
            {
                var p = walker();
                var s = at(30.0, speed: 14.0);
                var to = s.Position + (up * 12.0);
                p.Grapple = line(to, s);
                double most = 0.0;
                for (long i = 0; i < 40; i++)
                {
                    p.Step(s, FlightInput.None, (double)1L / 120L);
                    most = (most > s.Position.DistanceTo(to)) ? most : s.Position.DistanceTo(to);
                }
                Comprobar.Expect(most, Comprobar.LessThan(12.05));
                Comprobar.Expect(s.Velocity.Length, Comprobar.GreaterThan(12L), reason: "no pierde rapidez");
            });
            Comprobar.Test("igual a 30 que a 120 pasos por segundo", () =>
            {
                Vector3 run(long hz)
                {
                    var p = walker();
                    var s = at(20.0, speed: 6.0);
                    p.Grapple = line(s.Position + (east * 30.0) + (up * 14.0), s);
                    for (long i = 0; i < hz; i++)
                    {
                        p.Step(s, FlightInput.None, (double)1 / hz);
                    }
                    return s.Position;
                }
                Comprobar.Expect(run(60L).DistanceTo(run(240L)), Comprobar.LessThan(0.5));
            });
            Comprobar.Test("contra una pared trepa y queda arriba", () =>
            {
                var p = walker(new GrappleTestWorld(wallAt: 12.0, wallHeight: 10.0));
                var s = at(0.0);
                p.Grapple = line(s.Position + (east * 13.0) + (up * 10.0), s);
                for (long i = 0; i < 480 && (!p.GrappleArrived); i++)
                {
                    p.Step(s, new FlightInput(walk: east), (double)1L / 120L);
                }
                Comprobar.Expect(p.GrappleArrived, Comprobar.IsTrue);
                for (long i = 0; i < 180; i++)
                {
                    p.Step(s, new FlightInput(walk: east, pitch: 1.0), (double)1L / 120L);
                }
                Comprobar.Expect(height(s), Comprobar.GreaterThan(9.5));
            });
            Comprobar.Test("persigue un ancla que se mueve (tu criatura)", () =>
            {
                var p = walker();
                var s = at(10.0);
                var to = s.Position + (east * 20.0);
                p.Grapple = new GrappleLine(() => to, 20.0, arrive: 1.2);
                for (long i = 0; i < 600 && (!p.GrappleArrived); i++)
                {
                    to.AddScaled(east, (double)6L / 120L);
                    p.Step(s, FlightInput.None, (double)1L / 120L);
                }
                Comprobar.Expect(p.GrappleArrived, Comprobar.IsTrue);
            });
        });
        Comprobar.Group("planeo a pie", () =>
        {
            var open = new FlightInput(action: true);
            Comprobar.Test("solo baja, y despacio", () =>
            {
                var p = walker();
                var s = at(30.0);
                p.Step(s, FlightInput.None, (double)1L / 120L);
                double last = 1e9;
                for (long i = 0; i < 1200; i++)
                {
                    p.Step(s, open, (double)1L / 120L);
                    Comprobar.Expect(height(s), Comprobar.LessThanOrEqualTo(last + 1e-6));
                    last = height(s);
                }
                Comprobar.Expect(s.Gliding, Comprobar.IsTrue);
                Comprobar.Expect(s.Climb, Comprobar.CloseTo(-1.3, 0.05));
                Comprobar.Expect(30L - height(s), Comprobar.InInclusiveRange(11L, 16L));
            });
            Comprobar.Test("frena una caída larga y no pega", () =>
            {
                var p = walker();
                var s = at(30.0, climb: -18.0);
                p.Step(s, FlightInput.None, (double)1L / 120L);
                for (long i = 0; i < 120; i++)
                {
                    p.Step(s, open, (double)1L / 120L);
                }
                Comprobar.Expect(s.Climb, Comprobar.GreaterThan(-1.6));
                Comprobar.Expect(height(s), Comprobar.GreaterThan(20L));
            });
            Comprobar.Test("sin el hilo de Viento, Espacio no hace nada", () =>
            {
                var p = walker();
                p.FootGlide = null;
                var s = at(30.0);
                p.Step(s, FlightInput.None, (double)1L / 120L);
                p.Step(s, open, (double)1L / 120L);
                Comprobar.Expect(s.Gliding, Comprobar.IsFalse);
            });
            Comprobar.Test("un salto normal no lo abre", () =>
            {
                var p = walker();
                var s = at(0.2);
                p.Step(s, FlightInput.None, (double)1L / 120L);
                p.Step(s, open, (double)1L / 120L);
                Comprobar.Expect(s.Gliding, Comprobar.IsFalse);
            });
            Comprobar.Test("soltar Espacio la cierra y sigues con tu impulso", () =>
            {
                var p = walker();
                var s = at(40.0, speed: 7.0);
                p.Step(s, FlightInput.None, (double)1L / 120L);
                for (long i = 0; i < 120; i++)
                {
                    p.Step(s, open, (double)1L / 120L);
                }
                double v = s.Speed;
                p.Step(s, FlightInput.None, (double)1L / 120L);
                Comprobar.Expect(s.Gliding, Comprobar.IsFalse);
                Comprobar.Expect(s.Speed, Comprobar.CloseTo(v, 0.1));
            });
            Comprobar.Test("cada nivel llega más lejos", () =>
            {
                double reach(long level)
                {
                    var p = walker();
                    p.FootGlide = FootGlide.Level(level);
                    var s = at(20.0);
                    p.Step(s, FlightInput.None, (double)1L / 120L);
                    var from = s.Position.Clone();
                    for (long i = 0; i < 6000 && s.IsFalling; i++)
                    {
                        p.Step(s, new FlightInput(action: true, pitch: 1.0, walk: east), (double)1L / 120L);
                    }
                    return s.Position.DistanceTo(from);
                }
                double a = reach(1L);
                double b = reach(2L);
                double c = reach(3L);
                Comprobar.Expect(a, Comprobar.InInclusiveRange(90L, 130L));
                Comprobar.Expect(b, Comprobar.GreaterThan(a * 1.3));
                Comprobar.Expect(c, Comprobar.GreaterThan(b * 1.3));
            });
        });
    }
}
