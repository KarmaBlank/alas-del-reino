// Traducido de test/features/flight/foot_momentum_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Flight;


/// <summary>Una loma recta: baja [grade] u por cada u hacia +x (− sube).</summary>
public partial class Slope : FlightWorld
{
    public readonly double Grade;

    public Slope(double grade)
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
public static partial class FootMomentumTestLib
{

    /// <summary>El viajero a pie con inercia (`flight.md` «Momentum a pie»).</summary>
    public static void MainOf()
    {
        const double dt = 0.016666666666666666;
        var t = FlightTuning.Traveler;
        FlightPhysics walker(double grade = 0.0, FlightTuning tuning = null)
        {
            tuning ??= t;
            return new FlightPhysics(world: new Slope(grade), tuning: tuning, canFly: false);
        }
        FlightState standing(FlightPhysics p)
        {
            var d = Vector3.Create(0.0, 1.0, 0.0);
            return new FlightState(position: d * (p.World.SurfaceRadius(d) + t.GroundOffset), forward: Vector3.Create(1.0, 0.0, 0.0));
        }
        var east = Vector3.Create(1.0, 0.0, 0.0);
        var north = Vector3.Create(0.0, 0.0, 1.0);
        FlightInput go(Vector3 w, bool run = true, bool jump = false)
        {
            return new FlightInput(walk: w, boost: run, action: jump);
        }
        double secondsTo(FlightPhysics p, FlightState s, FlightInput input, System.Func<bool> done)
        {
            for (long i = 1; i < 600; i++)
            {
                p.Step(s, input, dt);
                if (done())
                {
                    return i * dt;
                }
            }
            return DartDouble.Infinity;
        }
        Comprobar.Group("curva de arranque y frenada", () =>
        {
            Comprobar.Test("de quieto a correr: nada instantáneo, 90 % en ~0,5 s", () =>
            {
                var p = walker();
                var s = standing(p);
                p.Step(s, go(east), dt);
                Comprobar.Expect(s.Speed, Comprobar.LessThan(0.2), reason: "un paso no llega a nada");
                double sec = secondsTo(p, s, go(east), () => s.Speed >= 0.9 * t.RunSpeed);
                Comprobar.Expect(sec, Comprobar.InInclusiveRange(0.35, 0.7));
            });
            Comprobar.Test("caminar llega al 90 % en menos de 0,45 s (preciso para pelear)", () =>
            {
                var p = walker();
                var s = standing(p);
                double sec = secondsTo(p, s, go(east, run: false), () => s.Speed >= 0.9 * t.WalkSpeed);
                Comprobar.Expect(sec, Comprobar.LessThan(0.45));
            });
            Comprobar.Test("al soltar corriendo resbala un poco y se para firme", () =>
            {
                var p = walker();
                var s = standing(p);
                for (long i = 0; i < 120; i++)
                {
                    p.Step(s, go(east), dt);
                }
                var from = s.Position.Clone();
                double sec = secondsTo(p, s, FlightInput.None, () => s.Speed == 0);
                double slid = s.Position.DistanceTo(from);
                Comprobar.Expect(sec, Comprobar.LessThan(0.75));
                Comprobar.Expect(slid, Comprobar.InInclusiveRange(0.3, 0.8));
            });
            Comprobar.Test("soltar Shift baja al paso enseguida (no arrastra la carrera)", () =>
            {
                var p = walker();
                var s = standing(p);
                for (long i = 0; i < 120; i++)
                {
                    p.Step(s, go(east), dt);
                }
                double sec = secondsTo(p, s, go(east, run: false), () => s.Speed <= t.WalkSpeed * 1.1);
                Comprobar.Expect(sec, Comprobar.LessThan(0.3));
            });
            Comprobar.Test("la curva nunca se pasa del objetivo", () =>
            {
                double v = 0.0;
                for (long i = 0; i < 200; i++)
                {
                    v = FootMomentum.Approach(v, 4.2, dt);
                    Comprobar.Expect(v, Comprobar.LessThanOrEqualTo(4.2));
                }
                for (long i = 0; i < 200; i++)
                {
                    v = FootMomentum.Approach(v, 0.0, dt);
                    Comprobar.Expect(v, Comprobar.GreaterThanOrEqualTo(0L));
                }
                Comprobar.Expect(v, 0L);
            });
        });
        Comprobar.Group("giro corriendo", () =>
        {
            Comprobar.Test("gira más ancho corriendo que caminando", () =>
            {
                Comprobar.Expect(FootMomentum.TurnRate(1.0), 10L);
                Comprobar.Expect(FootMomentum.TurnRate(4.2), Comprobar.InInclusiveRange(4.5, 6.5));
            });
            Comprobar.Test("un giro de 90° derrapa: sigue un poco hacia donde iba", () =>
            {
                var p = walker();
                var s = standing(p);
                for (long i = 0; i < 120; i++)
                {
                    p.Step(s, go(east), dt);
                }
                double x0 = s.Position.X;
                for (long i = 0; i < 30; i++)
                {
                    p.Step(s, go(north), dt);
                }
                // Sin inercia apenas seguiría al este (gira a 10 rad/s); con ella,
                // el derrape lo lleva más allá.
                var mp = walker(tuning: new FlightTuning(swimDepth: 0.3));
                var m = standing(mp);
                for (long i = 0; i < 120; i++)
                {
                    mp.Step(m, go(east), dt);
                }
                double m0 = m.Position.X;
                for (long i = 0; i < 30; i++)
                {
                    mp.Step(m, go(north), dt);
                }
                Comprobar.Expect(s.Position.X - x0, Comprobar.GreaterThan((m.Position.X - m0) + 0.15));
                // Y el derrape se apaga solo.
                for (long i = 0; i < 40; i++)
                {
                    p.Step(s, go(north), dt);
                }
                Comprobar.Expect(s.Drift.Length, Comprobar.LessThan(0.1));
                Comprobar.Expect(s.Forward.Dot(north), Comprobar.GreaterThan(0.99));
            });
            Comprobar.Test("media vuelta corriendo: frena, se da vuelta y sale", () =>
            {
                var p = walker();
                var s = standing(p);
                for (long i = 0; i < 120; i++)
                {
                    p.Step(s, go(east), dt);
                }
                var west = -east;
                double sec = secondsTo(p, s, go(west), () => s.Forward.Dot(west) > 0.99 && s.Velocity.Dot(west) > 2L);
                Comprobar.Expect(sec, Comprobar.InInclusiveRange(0.4, 1.4));
            });
        });
        Comprobar.Group("laderas", () =>
        {
            Comprobar.Test("cuesta abajo gana rapidez; cuesta arriba pierde", () =>
            {
                double steady(double grade)
                {
                    var p = walker(grade: grade);
                    var s = standing(p);
                    for (long i = 0; i < 180; i++)
                    {
                        p.Step(s, go(east), dt);
                    }
                    return s.Speed;
                }
                Comprobar.Expect(steady(0.0), Comprobar.CloseTo(t.RunSpeed, 0.05));
                Comprobar.Expect(steady(0.5), Comprobar.GreaterThan(t.RunSpeed * 1.2));
                Comprobar.Expect(steady(-0.5), Comprobar.LessThan(t.RunSpeed * 0.9));
            });
            Comprobar.Test("lo ganado bajando se lleva un rato al llano", () =>
            {
                var down = walker(grade: 0.6);
                var s = standing(down);
                for (long i = 0; i < 180; i++)
                {
                    down.Step(s, go(east), dt);
                }
                double fast = s.Speed;
                Comprobar.Expect(fast, Comprobar.GreaterThan(t.RunSpeed * 1.25));
                // Mismo estado, ahora en llano.
                var flat = walker();
                var d = s.Position.Normalized();
                s.Position = d * (flat.World.SurfaceRadius(d) + t.GroundOffset);
                for (long i = 0; i < 30; i++)
                {
                    flat.Step(s, go(east), dt);
                }
                Comprobar.Expect(s.Speed, Comprobar.GreaterThan(t.RunSpeed * 1.1), reason: "medio segundo después sigue más rápido que correr");
            });
        });
        Comprobar.Group("saltar y aterrizar", () =>
        {
            Comprobar.Test("saltando corriendo se conserva la rapidez en el aire", () =>
            {
                var p = walker();
                var s = standing(p);
                for (long i = 0; i < 120; i++)
                {
                    p.Step(s, go(east), dt);
                }
                double v0 = s.Speed;
                p.Step(s, go(east, jump: true), dt);
                Comprobar.Expect(s.IsFalling, Comprobar.IsTrue);
                double air = 0.0;
                while (s.IsFalling && air < 3L)
                {
                    p.Step(s, go(east), dt);
                    air += dt;
                }
                Comprobar.Expect(air, Comprobar.GreaterThan(0.5));
                // Aterriza y sigue corriendo sin frenar de golpe.
                Comprobar.Expect(s.IsGrounded, Comprobar.IsTrue);
                Comprobar.Expect(s.Speed, Comprobar.GreaterThan(0.9 * v0));
            });
            Comprobar.Test("una caída fuerte cuesta rapidez al aterrizar, no la corta", () =>
            {
                Comprobar.Expect(FootMomentum.LandKeep(3.0), 1L);
                Comprobar.Expect(FootMomentum.LandKeep(8.0), Comprobar.CloseTo(0.8, 1e-9));
                Comprobar.Expect(FootMomentum.LandKeep(40.0), Comprobar.CloseTo(0.6, 1e-9));
            });
        });
        Comprobar.Test("las monturas siguen con su resorte (sin inercia a pie)", () =>
        {
            var mount = new FlightTuning(groundResponse: 8.0, groundBrake: 8.0);
            Comprobar.Expect(mount.FootMomentum, Comprobar.IsFalse);
            var p = walker(tuning: mount);
            var s = standing(p);
            for (long i = 0; i < 18; i++)
            {
                p.Step(s, go(east), dt);
            }
            // 0,3 s con resorte 8: ~91 % de correr, como antes.
            Comprobar.Expect(s.Speed, Comprobar.CloseTo(t.RunSpeed * 0.91, 0.05));
            Comprobar.Expect(s.Drift.Length, 0L);
        });
    }
}
