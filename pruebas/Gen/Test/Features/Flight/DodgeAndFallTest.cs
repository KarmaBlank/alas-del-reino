// Traducido de test/features/flight/dodge_and_fall_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Flight;

public static partial class DodgeAndFallTestLib
{
    public const double Dt = 0.008333333333333333;

    public static FlightState Standing(FlightPhysics p)
    {
        return new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 1L + p.Tuning.GroundOffset, 0.0), forward: Vector3.Create(0.0, 0.0, 1.0));
    }

    /// <summary>Distancia sobre la superficie entre dos puntos (cerca uno del otro).</summary>
    public static double FlatOf(Vector3 a, Vector3 b)
    {
        var up = a.Normalized();
        var d = b - a;
        return (d - (up * d.Dot(up))).Length;
    }

    public static void MainOf()
    {
        Comprobar.Group("Esquiva (loop_criaturas.md §14)", () =>
        {
            Comprobar.Test("sin dirección: paso atrás de ~2 u en 0,35 s, sin girarse", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld(), canFly: false);
                var s = DodgeAndFallTestLib.Standing(p);
                var start = s.Position.Clone();
                p.Step(s, new FlightInput(dodge: true), DodgeAndFallTestLib.Dt);
                Comprobar.Expect(s.Dodge, Comprobar.GreaterThan(0L));
                Comprobar.Expect(p.Invulnerable(s), Comprobar.IsTrue);
                double t = DodgeAndFallTestLib.Dt;
                while (s.Dodge > 0L)
                {
                    p.Step(s, new FlightInput(), DodgeAndFallTestLib.Dt);
                    t += DodgeAndFallTestLib.Dt;
                }
                Comprobar.Expect(t, Comprobar.CloseTo(p.Tuning.DodgeTime, 2L * DodgeAndFallTestLib.Dt));
                Comprobar.Expect(DodgeAndFallTestLib.FlatOf(start, s.Position), Comprobar.CloseTo(p.Tuning.DodgeDistance, 0.1));
                // Fue hacia atrás: mira igual que antes.
                Comprobar.Expect(s.Forward.Z, Comprobar.CloseTo(1L, 1e-3));
                Comprobar.Expect((s.Position - start).Z, Comprobar.LessThan(0L));
            });
            Comprobar.Test("con dirección: gira hacia ella y rueda hacia allá", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld(), canFly: false);
                var s = DodgeAndFallTestLib.Standing(p);
                var start = s.Position.Clone();
                var walk = Vector3.Create(1.0, 0.0, 0.0);
                p.Step(s, new FlightInput(dodge: true, walk: walk), DodgeAndFallTestLib.Dt);
                Comprobar.Expect(s.Forward.X, Comprobar.CloseTo(1L, 1e-6));
                while (s.Dodge > 0L)
                {
                    p.Step(s, new FlightInput(walk: walk), DodgeAndFallTestLib.Dt);
                }
                Comprobar.Expect((s.Position - start).X, Comprobar.GreaterThan(1.8));
            });
            Comprobar.Test("solo es invulnerable al principio y hay que esperar para repetir", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld(), canFly: false);
                var s = DodgeAndFallTestLib.Standing(p);
                p.Step(s, new FlightInput(dodge: true), DodgeAndFallTestLib.Dt);
                for (long i = 0; i < 30; i++)
                {
                    p.Step(s, new FlightInput(), DodgeAndFallTestLib.Dt);
                    // 0,25 s
                }
                Comprobar.Expect(p.Invulnerable(s), Comprobar.IsFalse);
                while (s.Dodge > 0L)
                {
                    p.Step(s, new FlightInput(), DodgeAndFallTestLib.Dt);
                }
                // Recién terminó: Ctrl no hace nada todavía.
                p.Step(s, new FlightInput(dodge: true), DodgeAndFallTestLib.Dt);
                Comprobar.Expect(s.Dodge, 0L);
                for (long i = 0; i < 0.6 * 120L; i++)
                {
                    p.Step(s, new FlightInput(), DodgeAndFallTestLib.Dt);
                }
                p.Step(s, new FlightInput(dodge: true), DodgeAndFallTestLib.Dt);
                Comprobar.Expect(s.Dodge, Comprobar.GreaterThan(0L));
            });
            Comprobar.Test("en el agua no se esquiva", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld(ground: -2.0), canFly: false);
                var s = new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + p.Tuning.GroundOffset, 0.0), forward: Vector3.Create(0.0, 0.0, 1.0), inWater: true);
                p.Step(s, new FlightInput(dodge: true), DodgeAndFallTestLib.Dt);
                Comprobar.Expect(s.Dodge, 0L);
            });
        });
        Comprobar.Group("Impacto al aterrizar (para el daño por caída, §14.1)", () =>
        {
            Comprobar.Test("un salto aterriza suave", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld(), canFly: false);
                var s = DodgeAndFallTestLib.Standing(p);
                p.Step(s, new FlightInput(action: true), DodgeAndFallTestLib.Dt);
                double impact = 0.0;
                for (long i = 0; i < 400 && (!s.IsGrounded); i++)
                {
                    p.Step(s, new FlightInput(), DodgeAndFallTestLib.Dt);
                    impact = (s.Impact > 0L) ? s.Impact : impact;
                }
                Comprobar.Expect(s.IsGrounded, Comprobar.IsTrue);
                Comprobar.Expect(impact, Comprobar.LessThan(5L));
            });
            Comprobar.Test("caer desde muy alto en picada golpea fuerte", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld(), canFly: false);
                var s = new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 200L, 0.0), forward: Vector3.Create(0.0, 0.0, 1.0), mode: MotionMode.Falling);
                double impact = 0.0;
                for (long i = 0; i < 120L * 30L && (!s.IsGrounded); i++)
                {
                    p.Step(s, new FlightInput(pitch: 1.0), DodgeAndFallTestLib.Dt);
                    if (s.Impact > 0L)
                    {
                        impact = s.Impact;
                    }
                }
                Comprobar.Expect(impact, Comprobar.GreaterThan(20L));
                // El valor dura un solo paso.
                p.Step(s, new FlightInput(), DodgeAndFallTestLib.Dt);
                Comprobar.Expect(s.Impact, 0L);
            });
            Comprobar.Test("caer al agua no golpea", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld(ground: 0.0), canFly: false);
                var s = new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 100L, 0.0), forward: Vector3.Create(0.0, 0.0, 1.0), mode: MotionMode.Falling);
                for (long i = 0; i < 120L * 30L && s.IsFalling; i++)
                {
                    p.Step(s, new FlightInput(pitch: 1.0), DodgeAndFallTestLib.Dt);
                    Comprobar.Expect(s.Impact, 0L);
                }
            });
        });
        Comprobar.Group("Paracaídas o caída normal (§14)", () =>
        {
            Comprobar.Test("un salto es caída normal", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld(), canFly: false);
                var s = DodgeAndFallTestLib.Standing(p);
                var pose = new FallPose();
                p.Step(s, new FlightInput(action: true), DodgeAndFallTestLib.Dt);
                bool ever = false;
                for (long i = 0; i < 400 && (!s.IsGrounded); i++)
                {
                    p.Step(s, new FlightInput(), DodgeAndFallTestLib.Dt);
                    pose.Update(s);
                    ever |= pose.Skydiving;
                }
                Comprobar.Expect(ever, Comprobar.IsFalse);
            });
            Comprobar.Test("desde más de 3 u pasa a paracaídas y vuelve al tocar suelo", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld(), canFly: false);
                var s = new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 1L + 10L, 0.0), forward: Vector3.Create(0.0, 0.0, 1.0), mode: MotionMode.Falling);
                var pose = new FallPose();
                double dropWhenOn = -1.0;
                while (!s.IsGrounded)
                {
                    p.Step(s, new FlightInput(), DodgeAndFallTestLib.Dt);
                    pose.Update(s);
                    if (pose.Skydiving && dropWhenOn < 0L)
                    {
                        dropWhenOn = pose.Drop;
                    }
                }
                Comprobar.Expect(dropWhenOn, Comprobar.CloseTo(3L, 0.2));
                Comprobar.Expect(pose.Skydiving, Comprobar.IsFalse);
            });
            Comprobar.Test("montado nunca es paracaídas", () =>
            {
                var s = new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 50L, 0.0), forward: Vector3.Create(0.0, 0.0, 1.0), mode: MotionMode.Falling);
                var pose = new FallPose();
                pose.Update(s, riding: true);
                s.Position = Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 40L, 0.0);
                pose.Update(s, riding: true);
                Comprobar.Expect(pose.Skydiving, Comprobar.IsFalse);
            });
        });
    }
}
