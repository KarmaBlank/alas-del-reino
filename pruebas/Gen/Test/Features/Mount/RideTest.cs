// Traducido de test/features/mount/ride_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Mount;

public static partial class RideTestLib
{
    public const double _dt = 0.008333333333333333;
    /// <summary>Un ave grande (semilla fija) para que las pruebas no dependan del azar.</summary>
    public static readonly BirdGenome _genome = BirdGenome.FromSeed(3L);

    public static RideState _onGround(Vector3 birdAt = null)
    {
        var rider = new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 1L + 0.12, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0));
        // Al lado: su cuerpo a 0,4 u (`mount.md` §15.7).
        var birdPos = (birdAt ?? Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf, 0.8 * RideTestLib._genome.BodyRadius + 0.4)).Normalized();
        var bird = new BirdState(genome: RideTestLib._genome, body: new FlightState(position: birdPos * (FlightPhysicsTestLib.RadiusOf + 1L + RideTestLib._genome.GroundOffset), forward: Vector3.Create(1.0, 0.0, 0.0)));
        return new RideState(rider: rider, bird: bird);
    }

    public static double _altitude(FlightState s)
    {
        return s.Position.Length - (FlightPhysicsTestLib.RadiusOf + 1L);
    }

    public static void _run(Ride ride, RideState r, double seconds, FlightInput input = null)
    {
        input ??= FlightInput.None;
        for (long i = 0; i < seconds * 120L; i++)
        {
            ride.Step(r, input, RideTestLib._dt);
        }
    }

    public static void MainOf()
    {
        Comprobar.Test("caída libre: ~12 u/s abierto, ~30 en picada (W)", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: RideTestLib._genome);
            var r = RideTestLib._onGround();
            var o1_ = r.Rider;
            o1_.Position = Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 900L, 0.0);
            o1_.Mode = MotionMode.Falling;
            RideTestLib._run(ride, r, 6.0);
            Comprobar.Expect(-r.Rider.Climb, Comprobar.CloseTo(12L, 0.5));
            RideTestLib._run(ride, r, 10.0, new FlightInput(pitch: 1.0));
            Comprobar.Expect(-r.Rider.Climb, Comprobar.CloseTo(30L, 1L));
            Comprobar.Expect(r.Rider.PitchAngle, Comprobar.LessThan(-1.1));
            // de cabeza
        });
        Comprobar.Test("el viajero salta ~0,7 y no aletea", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: RideTestLib._genome);
            var r = RideTestLib._onGround(birdAt: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf, 30.0));
            ride.Step(r, new FlightInput(action: true), RideTestLib._dt);
            Comprobar.Expect(r.Rider.Mode, MotionMode.Falling);
            double top = 0.0;
            for (long i = 0; i < 240; i++)
            {
                // Espacio otra vez en el aire: no aletea ni sube.
                ride.Step(r, new FlightInput(action: i > 30), RideTestLib._dt);
                double a = RideTestLib._altitude(r.Rider);
                if (a > top)
                {
                    top = a;
                }
            }
            Comprobar.Expect(top - 0.12, Comprobar.CloseTo(0.7, 0.12));
            Comprobar.Expect(r.Rider.IsGrounded, Comprobar.IsTrue);
        });
        Comprobar.Test("saltar caminando con W no pone al viajero de cabeza", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: RideTestLib._genome);
            var r = RideTestLib._onGround(birdAt: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf, 30.0));
            var w = new FlightInput(pitch: 1.0, action: true);
            ride.Step(r, w, RideTestLib._dt);
            Comprobar.Expect(r.Rider.Mode, MotionMode.Falling);
            double lowest = 0.0;
            for (long i = 0; i < 240 && (!r.Rider.IsGrounded); i++)
            {
                ride.Step(r, new FlightInput(pitch: 1.0), RideTestLib._dt);
                if (r.Rider.PitchAngle < lowest)
                {
                    lowest = r.Rider.PitchAngle;
                }
            }
            Comprobar.Expect(lowest, Comprobar.GreaterThan(-0.2));
        });
        Comprobar.Test("sin alas: Espacio cayendo no frena la caída", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: RideTestLib._genome);
            var r = RideTestLib._onGround(birdAt: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf, 30.0));
            var o2_ = r.Rider;
            o2_.Position = Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 60L, 0.0);
            o2_.Mode = MotionMode.Falling;
            RideTestLib._run(ride, r, 3.0, new FlightInput(action: true));
            Comprobar.Expect(-r.Rider.Climb, Comprobar.GreaterThan(10L));
        });
        Comprobar.Test("caer fuerte da una voltereta, sin daño", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: RideTestLib._genome);
            var r = RideTestLib._onGround(birdAt: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf, 30.0));
            var o3_ = r.Rider;
            o3_.Position = Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 30L, 0.0);
            o3_.Mode = MotionMode.Falling;
            bool tumbled = false;
            for (long i = 0; i < 600 && (!tumbled); i++)
            {
                ride.Step(r, FlightInput.None, RideTestLib._dt);
                tumbled = r.Rider.Tumble > 0L;
            }
            Comprobar.Expect(tumbled, Comprobar.IsTrue);
            Comprobar.Expect(r.Rider.IsGrounded, Comprobar.IsTrue);
            RideTestLib._run(ride, r, 1.0);
            Comprobar.Expect(r.Rider.Tumble, 0L);
        });
        Comprobar.Test("en el suelo camina hacia donde dice la cámara", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: RideTestLib._genome);
            var r = RideTestLib._onGround(birdAt: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf, 30.0));
            var walk = Vector3.Create(0.0, 0.0, 1.0);
            // a la "derecha" del que mira a +x
            RideTestLib._run(ride, r, 1.5, new FlightInput(pitch: 1.0, walk: walk));
            Comprobar.Expect(r.Rider.Forward.Dot(walk), Comprobar.GreaterThan(0.95));
            Comprobar.Expect(r.Rider.Position.Z, Comprobar.GreaterThan(1.5));
        });
        Comprobar.Test("montar con E junto al ave, en ~0,4 s y por el costado", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: RideTestLib._genome);
            var r = RideTestLib._onGround();
            Comprobar.Expect(ride.CanMount(r), Comprobar.IsTrue);
            // Con Espacio en el mismo paso: igual se sube (no salta).
            ride.Step(r, new FlightInput(interact: true, action: true), RideTestLib._dt);
            Comprobar.Expect(r.Mounting, Comprobar.IsTrue);
            RideTestLib._run(ride, r, 0.45);
            Comprobar.Expect(r.Mounted, Comprobar.IsTrue);
            Comprobar.Expect(r.Bird.Mode, BirdMode.Mounted);
            Comprobar.Expect(r.Rider.Position.DistanceTo(r.Bird.Saddle), Comprobar.LessThan(1e-6));
        });
        Comprobar.Test("montado vuela rápido; E en el aire te suelta en caída libre", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: RideTestLib._genome);
            var r = RideTestLib._onGround();
            ride.MountNow(r);
            ride.Step(r, new FlightInput(action: true), RideTestLib._dt);
            for (long i = 0; i < 600; i++)
            {
                ride.Step(r, new FlightInput(action: (D.Mod(i, 40)) == 0, boost: true), RideTestLib._dt);
            }
            Comprobar.Expect(r.Bird.Body.Mode, MotionMode.Airborne);
            Comprobar.Expect(r.Bird.Body.Speed, Comprobar.GreaterThan(7L));
            var v = r.Bird.Body.Velocity;
            ride.Step(r, new FlightInput(interact: true), RideTestLib._dt);
            Comprobar.Expect(r.Mounted, Comprobar.IsFalse);
            Comprobar.Expect(r.Rider.Mode, MotionMode.Falling);
            Comprobar.Expect(r.Rider.Velocity.DistanceTo(v), Comprobar.LessThan(0.5));
            Comprobar.Expect(r.Bird.Mode, BirdMode.Circling);
        });
        Comprobar.Test("llamada en el suelo: el ave viene y se posa a tu lado", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: RideTestLib._genome);
            var r = RideTestLib._onGround(birdAt: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf, 40.0));
            ride.Step(r, new FlightInput(interact: true), RideTestLib._dt);
            Comprobar.Expect(r.Bird.Mode, BirdMode.Coming);
            RideTestLib._run(ride, r, 20.0);
            Comprobar.Expect(r.Bird.Mode, BirdMode.Waiting);
            Comprobar.PrintOnFailure(($"ave a {D.S(r.Bird.Body.Position.DistanceTo(r.Rider.Position))} " + $"alt {D.S(RideTestLib._altitude(r.Bird.Body))}"));
            // A un paso: su cuerpo dentro del alcance de montar, sin quedar
            // pegada (`mount.md` §15.7).
            Comprobar.Expect(Ride.BodyGap(r.Rider.Position, r.Bird), Comprobar.InInclusiveRange(0.15, Ride.MountGap));
            Comprobar.Expect(ride.CanMount(r), Comprobar.IsTrue);
        });
        // Soltarse a 60 u y llamarla: te atrapa antes del suelo, igual a
        // cualquier FPS (`mount.md` §11).
        RideState dropAndCall(double fps)
        {
            var ride = new Ride(world: new FakeWorld(), genome: RideTestLib._genome);
            var r = RideTestLib._onGround(birdAt: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf, 5.0));
            var o4_ = r.Rider;
            o4_.Position = Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 61L, 0.0);
            o4_.Mode = MotionMode.Falling;
            o4_.Speed = 6.0;
            var clock = new FixedStep();
            bool called = false;
            for (long i = 0; i < fps * 8L && (!r.Mounted); i++)
            {
                long n = clock.Advance(1L / fps);
                for (long k = 0; k < n && (!r.Mounted); k++)
                {
                    ride.Step(r, new FlightInput(interact: !called, pitch: 1.0), clock.Step);
                    called = true;
                }
            }
            return r;
        }
        Comprobar.Test("el ave atrapa al viajero que cae en picada", () =>
        {
            var r = dropAndCall(60.0);
            Comprobar.Expect(r.Mounted, Comprobar.IsTrue);
            Comprobar.Expect(RideTestLib._altitude(r.Bird.Body), Comprobar.GreaterThan(0L));
        });
        Comprobar.Test("la atrapada da lo mismo a 30 y a 144 FPS", () =>
        {
            var a = dropAndCall(30.0);
            var b = dropAndCall(144.0);
            Comprobar.Expect(a.Mounted && b.Mounted, Comprobar.IsTrue);
            Comprobar.Expect(a.Bird.Body.Position.DistanceTo(b.Bird.Body.Position), Comprobar.LessThan(1e-6));
        });
    }
}
