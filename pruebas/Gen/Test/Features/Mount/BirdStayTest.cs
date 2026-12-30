// Traducido de test/features/mount/bird_stay_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Mount;

public static partial class BirdStayTestLib
{
    public const double _dt = 0.008333333333333333;
    public static readonly BirdGenome _genome = BirdGenome.FromSeed(3L);

    /// <summary>Viajero en el polo; el ave posada a [flat] u sobre el suelo (en +z).</summary>
    public static RideState _scene(double flat)
    {
        var rider = new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 1L + 0.12, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0));
        var dir = Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf, flat).Normalized();
        return new RideState(rider: rider, bird: new BirdState(genome: BirdStayTestLib._genome, body: new FlightState(position: dir * (FlightPhysicsTestLib.RadiusOf + 1L + BirdStayTestLib._genome.GroundOffset), forward: Vector3.Create(1.0, 0.0, 0.0))));
    }

    public static double _flat(RideState r)
    {
        var up = r.Rider.Position.Normalized();
        var d = r.Bird.Body.Position - r.Rider.Position;
        return (d - (up * d.Dot(up))).Length;
    }

    public static double _alt(FlightState s)
    {
        return s.Position.Length - (FlightPhysicsTestLib.RadiusOf + 1L);
    }

    public static void _run(Ride ride, RideState r, double seconds, System.Action<double> each = null)
    {
        for (long i = 0; i < seconds * 120L; i++)
        {
            if (each is { } t1_) t1_(i * BirdStayTestLib._dt);
            ride.Step(r, FlightInput.None, BirdStayTestLib._dt);
        }
    }

    /// <summary>
    /// Lleva al viajero (sin física: como si caminara) a [flat] u del polo
    /// hacia −x, a [speed] u/s.
    /// </summary>
    public static void _walkTo(RideState r, double x)
    {
        var dir = Vector3.Create(x, FlightPhysicsTestLib.RadiusOf, 0.0).Normalized();
        r.Rider.Position = dir * (FlightPhysicsTestLib.RadiusOf + 1L + 0.12);
    }

    /// <summary>`mount.md` §15: radio de estancia, escolta por arriba y llamada.</summary>
    public static void MainOf()
    {
        Comprobar.Test("dentro del radio se queda quieta donde está", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStayTestLib._genome);
            var r = BirdStayTestLib._scene(10.0);
            var before = r.Bird.Body.Position.Clone();
            BirdStayTestLib._run(ride, r, 20.0);
            Comprobar.Expect(r.Bird.Mode, BirdMode.Waiting);
            Comprobar.Expect(r.Bird.Body.Position.DistanceTo(before), Comprobar.LessThan(1e-6));
        });
        Comprobar.Test("nunca se pega a ti: posada no te sigue a la par", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStayTestLib._genome);
            var r = BirdStayTestLib._scene(3.0);
            var before = r.Bird.Body.Position.Clone();
            // Te alejas 7 u: sigue dentro del radio y no te va detrás.
            BirdStayTestLib._walkTo(r, -7.0);
            BirdStayTestLib._run(ride, r, 10.0);
            Comprobar.Expect(r.Bird.Mode, BirdMode.Waiting);
            Comprobar.Expect(r.Bird.Body.Position.DistanceTo(before), Comprobar.LessThan(1e-6));
        });
        Comprobar.Test("si sales del radio se acerca con un vuelo corto, sin pegarse", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStayTestLib._genome);
            var r = BirdStayTestLib._scene(20.0);
            BirdStayTestLib._run(ride, r, 0.1);
            Comprobar.Expect(r.Bird.Mode, BirdMode.Landing);
            BirdStayTestLib._run(ride, r, 15.0);
            Comprobar.Expect(r.Bird.Mode, BirdMode.Waiting);
            Comprobar.Expect(r.Bird.Body.IsGrounded, Comprobar.IsTrue);
            Comprobar.Expect(BirdStayTestLib._flat(r), Comprobar.InInclusiveRange(Ride.RestDistance - 1L, Ride.StayRadius));
            Comprobar.Expect(ride.CanMount(r), Comprobar.IsFalse, reason: "no queda a la par");
        });
        Comprobar.Test("muy lejos te sigue por arriba y, quieto, baja cerca", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStayTestLib._genome);
            var r = BirdStayTestLib._scene(80.0);
            BirdStayTestLib._run(ride, r, 0.1);
            Comprobar.Expect(r.Bird.Mode, BirdMode.Escort);
            // Caminas: va arriba de ti, bien alto.
            double x = 0.0;
            BirdStayTestLib._run(ride, r, 12.0, (double t) =>
            {
                x -= 4L * BirdStayTestLib._dt;
                BirdStayTestLib._walkTo(r, x);
                r.Rider.Speed = 4.0;
            });
            Comprobar.Expect(r.Bird.Mode, BirdMode.Escort);
            Comprobar.Expect(BirdStayTestLib._flat(r), Comprobar.LessThan(Ride.EscortRadius + 6L));
            Comprobar.Expect(BirdStayTestLib._alt(r.Bird.Body), Comprobar.GreaterThan(Ride.EscortHeight * 0.7));
            // Te quedas quieto: a los 5 s baja a posarse cerca.
            r.Rider.Speed = 0.0;
            BirdStayTestLib._run(ride, r, 25.0);
            Comprobar.Expect(r.Bird.Mode, BirdMode.Waiting);
            Comprobar.Expect(BirdStayTestLib._flat(r), Comprobar.InInclusiveRange(Ride.RestDistance - 1L, Ride.StayRadius));
        });
        Comprobar.Test("X la llama desde arriba: llega rapidito a tu lado", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStayTestLib._genome);
            var r = BirdStayTestLib._scene(80.0);
            BirdStayTestLib._run(ride, r, 3.0);
            Comprobar.Expect(r.Bird.Mode, BirdMode.Escort);
            ride.Call(r);
            Comprobar.Expect(r.Bird.Mode, BirdMode.Coming);
            double t = 0.0;
            while ((r.Bird.Mode == BirdMode.Coming) && t < 20L)
            {
                ride.Step(r, FlightInput.None, BirdStayTestLib._dt);
                t += BirdStayTestLib._dt;
            }
            Comprobar.PrintOnFailure($"llegó en {D.ToStringAsFixed(t, 1L)} s");
            Comprobar.Expect(r.Bird.Mode, BirdMode.Waiting);
            Comprobar.Expect(t, Comprobar.LessThan(8L));
            Comprobar.Expect(ride.CanMount(r), Comprobar.IsTrue);
        });
        Comprobar.Test("montado, la X no hace nada", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStayTestLib._genome);
            var r = BirdStayTestLib._scene(1.5);
            ride.MountNow(r);
            ride.Call(r);
            Comprobar.Expect(r.Bird.Mode, BirdMode.Mounted);
        });
        Comprobar.Test("la decisión no depende de los FPS (paso fijo)", () =>
        {
            Vector3 at(double fps)
            {
                var ride = new Ride(world: new FakeWorld(), genome: BirdStayTestLib._genome);
                var r = BirdStayTestLib._scene(20.0);
                var clock = new FixedStep();
                for (long i = 0; i < fps * 6L; i++)
                {
                    long n = clock.Advance(1L / fps);
                    for (long k = 0; k < n; k++)
                    {
                        ride.Step(r, FlightInput.None, clock.Step);
                    }
                }
                return r.Bird.Body.Position;
            }
            Comprobar.Expect(at(30.0).DistanceTo(at(144.0)), Comprobar.LessThan(1e-6));
        });
        Comprobar.Test("llamada desde lo alto: entra a tu altura, no a ras del suelo", () =>
        {
            // En el lomo de un titán del cielo (`colosales.md` §12.6.1).
            var ride = new Ride(world: new FakeWorld(), genome: BirdStayTestLib._genome);
            var r = BirdStayTestLib._scene(10.0);
            r.Rider.Position = Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 700L, 0.0);
            ride.Call(r);
            Comprobar.Expect(r.Bird.Mode, BirdMode.Coming);
            Comprobar.Expect(r.Bird.Body.Position.Length, Comprobar.GreaterThan(r.Rider.Position.Length));
            Comprobar.Expect(BirdStayTestLib._flat(r), Comprobar.InInclusiveRange(300.0, Ride.FarCall));
        });
    }
}
