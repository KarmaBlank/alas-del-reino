// Traducido de test/features/mount/bird_store_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Mount;

public static partial class BirdStoreTestLib
{
    /// <summary>`criaturas.md` §7.1.1: guardar e invocar al ave con V.</summary>
    public static readonly BirdGenome _genome = BirdGenome.FromSeed(3L);
    public const double _dt = 0.008333333333333333;

    public static RideState _scene(double birdZ = 6.0)
    {
        var rider = new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 1L + 0.12, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0));
        var birdPos = Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf, birdZ).Normalized();
        return new RideState(rider: rider, bird: new BirdState(genome: BirdStoreTestLib._genome, body: new FlightState(position: birdPos * (FlightPhysicsTestLib.RadiusOf + 1L + BirdStoreTestLib._genome.GroundOffset), forward: Vector3.Create(1.0, 0.0, 0.0))));
    }

    public static void _run(Ride ride, RideState r, double s, FlightInput i = null)
    {
        i ??= FlightInput.None;
        for (long k = 0; k < (s / BirdStoreTestLib._dt); k++)
        {
            ride.Step(r, i, BirdStoreTestLib._dt);
        }
    }

    public static void MainOf()
    {
        Comprobar.Test("guardarla la quita al momento; la E ya no la monta ni la llama", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStoreTestLib._genome);
            var r = BirdStoreTestLib._scene();
            Comprobar.Expect(ride.Store(r), Comprobar.IsTrue);
            Comprobar.Expect(r.Status, BirdStatus.Resting);
            Comprobar.Expect(Ride.Hidden(r), Comprobar.IsTrue);
            BirdStoreTestLib._run(ride, r, 1.0, new FlightInput(interact: true));
            Comprobar.Expect(r.Mounting, Comprobar.IsFalse);
            Comprobar.Expect(r.Status, BirdStatus.Resting);
        });
        Comprobar.Test("montada no se guarda; salvaje tampoco", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStoreTestLib._genome);
            var r = BirdStoreTestLib._scene();
            ride.MountNow(r);
            Comprobar.Expect(ride.Store(r), Comprobar.IsFalse);
            Comprobar.Expect(r.Status, BirdStatus.Tame);
            var w = BirdStoreTestLib._scene();
            w.Status = BirdStatus.Wild;
            Comprobar.Expect(ride.Store(w), Comprobar.IsFalse);
        });
        Comprobar.Test("invocarla en el suelo: posada donde se pidió, lista para montar", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStoreTestLib._genome);
            var r = BirdStoreTestLib._scene();
            ride.Store(r);
            // Delante, con su cuerpo a un paso.
            var at = Vector3.Create(0.9, FlightPhysicsTestLib.RadiusOf, 0.0).Normalized() * (FlightPhysicsTestLib.RadiusOf + 1L);
            Comprobar.Expect(ride.Summon(r, at, Vector3.Create(0.0, 0.0, 1.0)), Comprobar.IsTrue);
            Comprobar.Expect(r.Status, BirdStatus.Tame);
            Comprobar.Expect(Ride.Hidden(r), Comprobar.IsFalse);
            Comprobar.Expect(r.Bird.Mode, BirdMode.Waiting);
            BirdStoreTestLib._run(ride, r, 0.5);
            var flat = (r.Bird.Body.Position.Normalized() * (FlightPhysicsTestLib.RadiusOf + 1L)) - at;
            Comprobar.Expect(flat.Length, Comprobar.LessThan(0.05));
            Comprobar.Expect(r.Bird.Body.IsGrounded, Comprobar.IsTrue);
        });
        Comprobar.Test("cayendo, invocarla la trae a atraparte", () =>
        {
            var ride = new Ride(world: new FakeWorld(), genome: BirdStoreTestLib._genome);
            var r = BirdStoreTestLib._scene();
            ride.Store(r);
            var o1_ = r.Rider;
            o1_.Position = Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 61L, 0.0);
            o1_.Mode = MotionMode.Falling;
            o1_.Speed = 6.0;
            var at = Vector3.Create(3.0, FlightPhysicsTestLib.RadiusOf + 61L, 0.0);
            Comprobar.Expect(ride.Summon(r, at, Vector3.Create(1.0, 0.0, 0.0), air: true), Comprobar.IsTrue);
            double t = 0.0;
            while ((!r.Mounted) && t < 8L)
            {
                ride.Step(r, new FlightInput(pitch: 1.0), BirdStoreTestLib._dt);
                t += BirdStoreTestLib._dt;
            }
            Comprobar.Expect(r.Mounted, Comprobar.IsTrue);
        });
    }
}
