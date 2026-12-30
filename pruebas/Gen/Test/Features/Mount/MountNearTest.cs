// Traducido de test/features/mount/mount_near_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Mount;

public static partial class MountNearTestLib
{

    /// <summary>
    /// `mount.md` §15.7: montar se mide al cuerpo del ave (≤ [Ride.mountGap])
    /// y solo si es el objetivo bajo el punto de mira.
    /// </summary>
    public static void MainOf()
    {
        // El ave de costado al viajero, con su cuerpo a [gap] de él.
        RideState near(BirdGenome g, double gap)
        {
            var rider = new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 1L + 0.12, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0));
            double flat = gap + 0.8 * g.BodyRadius;
            var dir = Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf, flat).Normalized();
            return new RideState(rider: rider, bird: new BirdState(genome: g, body: new FlightState(position: dir * (FlightPhysicsTestLib.RadiusOf + 1L + g.GroundOffset), forward: Vector3.Create(1.0, 0.0, 0.0))));
        }
        Comprobar.Test("a 0,4 u de su cuerpo, mirándola, la E monta (todos los tamaños)", () =>
        {
            foreach (long seed in DartList<long>.Of(new long[] { 1L, 2L, 3L, 4L, 5L, 6L, 7L, 8L }))
            {
                var g = BirdGenome.FromSeed(seed);
                var ride = new Ride(world: new FakeWorld(), genome: g);
                var r = near(g, 0.4);
                Comprobar.Expect(Ride.BodyGap(r.Rider.Position, r.Bird), Comprobar.CloseTo(0.4, 0.02));
                Comprobar.Expect(ride.CanMount(r), Comprobar.IsTrue, reason: $"semilla {seed}");
                ride.Aimed = true;
                ride.Step(r, new FlightInput(interact: true), (double)1L / 120L);
                Comprobar.Expect(r.Mounting, Comprobar.IsTrue);
            }
        });
        Comprobar.Test("a 0,7 u de su cuerpo ya no hay «E Montar»", () =>
        {
            foreach (long seed in DartList<long>.Of(new long[] { 1L, 4L, 8L }))
            {
                var g = BirdGenome.FromSeed(seed);
                var ride = new Ride(world: new FakeWorld(), genome: g);
                Comprobar.Expect(ride.CanMount(near(g, 0.7)), Comprobar.IsFalse, reason: $"semilla {seed}");
            }
        });
        Comprobar.Test("sin mirarla, la E no la monta ni la trae a tu lado", () =>
        {
            // El caso de v0.4.0: intentabas recoger algo y el ave, detrás,
            // se quedaba con la E.
            var g = BirdGenome.FromSeed(1L);
            var ride = new Ride(world: new FakeWorld(), genome: g);
            ride.Aimed = false;
            foreach (double gap in DartList<double>.Of(new double[] { 0.3, 3.0, 10.0 }))
            {
                var r = near(g, gap);
                ride.Step(r, new FlightInput(interact: true), (double)1L / 120L);
                Comprobar.Expect(r.Mounting, Comprobar.IsFalse, reason: $"{D.S(gap)}");
                Comprobar.Expect(r.Bird.Mode, BirdMode.Waiting, reason: $"{D.S(gap)}");
            }
        });
        Comprobar.Test("sin mirarla y lejos, la E la sigue llamando", () =>
        {
            var g = BirdGenome.FromSeed(1L);
            var ride = new Ride(world: new FakeWorld(), genome: g);
            ride.Aimed = false;
            var r = near(g, Ride.LeaveRadius + 2L);
            ride.Step(r, new FlightInput(interact: true), (double)1L / 120L);
            Comprobar.Expect(r.Bird.Mode, BirdMode.Coming);
        });
        Comprobar.Test("mirándola pero lejos, la E la llama", () =>
        {
            var g = BirdGenome.FromSeed(1L);
            var ride = new Ride(world: new FakeWorld(), genome: g);
            var r = near(g, 3.0);
            ride.Step(r, new FlightInput(interact: true), (double)1L / 120L);
            Comprobar.Expect(r.Mounting, Comprobar.IsFalse);
            Comprobar.Expect(r.Bird.Mode, BirdMode.Coming);
        });
    }
}
